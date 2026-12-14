#!/usr/bin/env python3
"""EditMode 테스트를 열려 있는 에디터에서 돌리고 한 줄 판정을 낸다.

  python3 -B <유니티 프로젝트>/tools/run_tests.py                  전체
  python3 -B <유니티 프로젝트>/tools/run_tests.py --filter <이름>   이름에 이 글자가 든 테스트만(대소문자 무시)
  python3 -B <유니티 프로젝트>/tools/run_tests.py --names           판정 뒤에 걸린 테스트 이름·상태·메시지를 모두 낸다
  python3 -B <유니티 프로젝트>/tools/run_tests.py --self-test       응답 읽기 자체 시험(에디터를 건드리지 않는다)

`unity command test run --mode editor`의 응답을 세어 "TESTS: PASS 286/286" 또는 "TESTS: FAIL 2/18"과 실패한 이름·단언
메시지를 낸다. 응답 꼴은 CLI 판마다 다르다(테스트별 목록, 맨 위 Results와 Summary, 실패 문장) — 셋 다 읽는다.
EditMode만 돌린다. mode를 주지 않으면 all로 도는 CLI가 있어 PlayMode 시험이 비동기로 떠 판정이 나오지 않고,
뒤이은 Play 진입(playable.py)이 막힌다.
첫 줄에 실행 시각, 커밋, 어셈블리 빌드 시각을 기록한다.
도메인 재로드를 쓰는 시험은 비동기 실행의 루트 집계로 판정한다. --names 목록은 재연결 후 수집분만 남을 수 있다.
CLI 응답에는 테스트가 찍은 출력(TestContext.Out, 로그)이 없다. 참고값을 증거로 남기려면 테스트가 파일로 쓰거나
단언 메시지에 넣는다(--names가 메시지를 낸다).
종료 코드: 0 전부 통과, 1 실패한 테스트가 있다, 2 돌리지 못했다(에디터 미연결, 컴파일 오류, 걸린 테스트 0개).
사람이 Play 중인 에디터에는 보내지 않는다(.ai/rules/test-before-claim.md). 먼저 editor_ready.py --check.
환경 변수: PLAYABLE_UNITY(unity 명령, 기본 unity).
"""
import argparse
import datetime
import json
import os
import re
import subprocess
import sys
import time
import tempfile
from pathlib import Path

from playable import Editor

UNITY = os.environ.get("PLAYABLE_UNITY", "unity")


def unwrap(doc):
    """응답에서 테스트 목록을 꺼낸다. --mode editor 응답은 맨 위 Results(대문자 키)다."""
    if isinstance(doc, dict) and doc.get("status") == "completed":
        doc = {"Results": doc["results"]}
    if isinstance(doc, dict) and isinstance(doc.get("Results"), list):
        return [{"fullName": t.get("FullName"), "status": t.get("Status"), "message": t.get("Message")}
                for t in doc["Results"] if isinstance(t, dict)]
    if isinstance(doc, dict) and isinstance(doc.get("data"), dict) and "result" in doc["data"]:
        return unwrap(doc["data"]["result"])
    return doc


def read(out):
    """(판정, 통과 수, 전체 수, 실패한 이름들). 판정: pass | fail | cannot-run"""
    try:
        doc = json.loads(out)
    except ValueError:
        doc = None
    if isinstance(doc, dict) and doc.get("status") == "completed":
        # 도메인 재로드 뒤 개별 콜백은 일부만 남을 수 있다. 루트 결과는 실행 전체를 집계한다.
        summary = doc["summary"]
        total, passed = summary["total"], summary["passed"]
        if total <= 0 or total != passed + summary["failed"] + summary["skipped"] + summary["inconclusive"]:
            return "cannot-run", 0, 0, []
        failed = [name for name, status, _ in names(out) if status != "Passed"]
        return ("pass" if total == passed and not failed else "fail"), passed, total, failed
    doc = unwrap(doc)
    if isinstance(doc, list) and all(isinstance(t, dict) and "status" in t for t in doc):
        failed = [str(t.get("fullName")) for t in doc if t["status"] not in ("Passed", "Skipped", "Inconclusive")]
        if not doc:
            return "cannot-run", 0, 0, []
        return ("fail" if failed else "pass"), sum(t["status"] == "Passed" for t in doc), len(doc), failed
    hit = re.search(r"Tests Failed: (\d+) of (\d+) tests failed: (.+?)(?:\"|$)", str(out), re.S)
    if hit:
        bad, total = int(hit.group(1)), int(hit.group(2))
        return "fail", total - bad, total, [n.strip() for n in hit.group(3).split(", ") if n.strip()]
    return "cannot-run", 0, 0, []


def stamp(project):
    """증거 머리 줄: 실행 시각과 커밋. git을 못 읽으면 commit unknown(통과·실패 판정과 무관)."""
    def git(*args):
        try:
            r = subprocess.run(["git", "-C", str(project), *args], capture_output=True, text=True, timeout=20)
            return r.stdout if r.returncode == 0 else None
        except (OSError, subprocess.TimeoutExpired):
            return None
    head = (git("rev-parse", "--short", "HEAD") or "").strip() or "unknown"
    dirty = git("status", "--porcelain", "--untracked-files=no")
    n = len([x for x in (dirty or "").splitlines() if x.strip()])
    now = datetime.datetime.now().astimezone().isoformat(timespec="seconds")
    return f"RUN: {now} commit {head}" + (f" +미커밋 {n}" if n else "")


def assembly_stamp(project):
    builds = []
    stale = False
    for name, source in (("Game", "02.Scripts"), ("Game.Tests.EditMode", "Tests/EditMode")):
        dll = project / "Library/ScriptAssemblies" / (name + ".dll")
        if not dll.exists():
            stale = True
            builds.append(name + "=없음")
            continue
        built = dll.stat().st_mtime
        date = datetime.datetime.fromtimestamp(built).astimezone().isoformat(timespec="seconds")
        source_root = project / "Assets/Game" / source
        newest = 0
        for directory, children, files in os.walk(source_root):
            if Path(directory) != source_root and any(f.endswith(".asmdef") for f in files):
                children.clear()
                continue
            for filename in files:
                if filename.endswith((".cs", ".asmdef")):
                    newest = max(newest, (Path(directory) / filename).stat().st_mtime)
        stale |= newest > built
        builds.append(f"{name}={date}" + (" (소스보다 오래됨)" if newest > built else ""))
    return " ".join(builds), stale


def compile_error(rc, output):
    try:
        doc = json.loads(output)
    except ValueError:
        return output.strip() or "컴파일 응답 없음"
    data = doc.get("data") or {}
    errors = data.get("errors") or doc.get("errors") or []
    if errors:
        first = errors[0]
        if isinstance(first, dict):
            first = first.get("raw") or first.get("message") or str(first)
        return first.splitlines()[0]
    if rc or not doc.get("success") or data.get("failed") or data.get("compilationFailed") or data.get("status") not in ("completed", "up_to_date"):
        return f"컴파일 완료 확인 실패 ({data.get('status')}, 종료 {rc})"
    return None


def wait_edit_mode(project):
    editor = Editor(str(project))
    deadline = time.monotonic() + 30
    while True:
        playing, response = editor.value("UnityEngine.Application.isPlaying")
        if playing is False:
            return None
        if playing is True:
            return "에디터가 Play 중"
        # 완료 파일은 새 도메인의 Pipeline 서버가 연결되기 직전에 기록될 수 있다.
        if time.monotonic() >= deadline or not any(code in response for code in
                ("EDITOR_NOT_RUNNING", "CONNECTION", "AMBIGUOUS_EDITOR", "ECONNREFUSED")):
            return "EditMode 확인 실패: " + response.strip()[:500]
        time.sleep(.5)


def refresh_build(project):
    # Pipeline의 recompile은 AssetDatabase.Refresh 후 컴파일 결과를 반환한다.
    error = wait_edit_mode(project)
    if error:
        return error
    r = subprocess.run([UNITY, "--json", "recompile", "--project-path", str(project), "--timeout", "120"],
                       capture_output=True, text=True, timeout=150)
    return compile_error(r.returncode, r.stdout + r.stderr) or wait_edit_mode(project)


def empty_filter_reason(project, pattern):
    for path in (project / "Assets/Game/Tests").rglob("*.cs"):
        source = path.read_text()
        namespace = re.search(r"\bnamespace\s+([\w.]+)", source)
        prefix = namespace.group(1) + "." if namespace else ""
        classes = re.split(r"\bclass\s+(\w+)", source)
        for name, body in zip(classes[1::2], classes[2::2]):
            methods = re.findall(r"\b(?:void|IEnumerator|Task|UniTask)\s+(\w+)\s*\(", body)
            if any(pattern.casefold() in f"{prefix}{name}.{method}".casefold() for method in methods):
                return "소스에 이름이 있으나 빌드에서 0개 — 빌드가 낡았는지 확인"
    return "소스에도 없음 — 이름을 확인"


def names(out):
    """--names용: (이름, 상태, 메시지) 목록. 목록 응답이 아니면 빈 목록."""
    try:
        doc = json.loads(out)
    except ValueError:
        return []
    doc = unwrap(doc)
    if not (isinstance(doc, list) and all(isinstance(t, dict) and "status" in t for t in doc)):
        return []
    return [(str(t.get("fullName")), str(t["status"]), " ".join(str(t.get("message") or "").split())) for t in doc]


def why_cannot_run(out, filtered):
    """CANNOT-RUN의 원인 한 줄. 에디터가 답하지 않은 것과 걸린 테스트가 없는 것은 할 일이 다르다."""
    text = str(out)
    if "playmode_running" in text:
        return "PlayMode 시험이 비동기로 떴다(mode all). 끝나기를 기다렸다가 Play가 꺼진 것을 확인하고 다시 돌린다"
    if re.search(r"EDITOR_NOT_RUNNING|socket hang up|ECONNREFUSED|ECONNRESET|No Unity Editor|not connected", text, re.I):
        return ("에디터가 답하지 않았다(걸린 테스트 수와 무관). 재컴파일 직후면 도메인을 다시 읽는 중일 수 있다 — "
                "editor_ready.py --check로 준비를 확인한 뒤 다시 돌린다")
    if re.search(r"timed? ?out|TimeoutExpired|시간 초과", text, re.I):
        return "시간 안에 응답이 오지 않았다. editor_ready.py --check로 에디터가 살아 있는지 먼저 본다"
    if re.search(r"error CS\d+|compilation (failed|error)|compile error", text, re.I):
        return "컴파일 오류로 보인다. 콘솔 오류를 먼저 고친다"
    if filtered:
        return ("filter에 걸린 테스트가 없다. 방금 테스트 파일을 더했으면 에디터가 아직 컴파일하지 않은 것이다 — "
                "unity recompile 뒤 준비를 확인하고 다시 돌린다")
    return "걸린 테스트가 없거나 응답을 읽지 못했다"


def self_test():
    passed = json.dumps([{"fullName": "A.x", "status": "Passed"}, {"fullName": "A.y", "status": "Passed"}])
    assert read(passed) == ("pass", 2, 2, [])
    assert read(json.dumps({"success": True, "data": {"result": json.loads(passed)}})) == ("pass", 2, 2, [])
    mixed = json.dumps([{"fullName": "A.x", "status": "Passed"}, {"fullName": "A.y", "status": "Failed"}])
    assert read(mixed) == ("fail", 1, 2, ["A.y"])
    message = json.dumps({"success": False, "errors": [{"message": "Tests Failed: 2 of 18 tests failed: A.x(1,2), B.y"}]})
    assert read(message) == ("fail", 16, 18, ["A.x(1,2)", "B.y"]), read(message)
    assert read("[]")[0] == "cannot-run"                      # 걸린 테스트가 없으면 통과가 아니다
    assert read('{"errors": [{"code": "EDITOR_NOT_RUNNING"}]}')[0] == "cannot-run"
    assert names(passed) == [("A.x", "Passed", ""), ("A.y", "Passed", "")]
    assert names(json.dumps([{"fullName": "A.x", "status": "Failed", "message": "기대 3\n실제 4"}])) == [("A.x", "Failed", "기대 3 실제 4")]
    assert names(message) == [] and names("x") == []
    editor = json.dumps({"Summary": {"Total": 2}, "Results": [{"FullName": "A.x", "Status": "Passed"}, {"FullName": "A.y", "Status": "Failed", "Message": "m"}], "result": None})
    assert read(editor) == ("fail", 1, 2, ["A.y"]), read(editor)
    assert names(editor)[1] == ("A.y", "Failed", "m")
    assert read(json.dumps({"Results": [], "result": None}))[0] == "cannot-run"
    running = json.dumps({"Mode": "All", "success": True, "result": "playmode_running"})
    assert read(running)[0] == "cannot-run" and "PlayMode" in why_cannot_run(running, False)
    assert "답하지" in why_cannot_run('{"errors": [{"code": "EDITOR_NOT_RUNNING"}]}', True)   # 필터 탓으로 읽지 않는다
    assert "recompile" in why_cannot_run("[]", True) and "recompile" not in why_cannot_run("[]", False)
    assert re.match(r"RUN: \d{4}-\d\d-\d\dT[\d:+-]+ commit \S+", stamp(Path(__file__).resolve().parent))
    resumed = {"status": "completed", "summary": {"total": 2, "passed": 1, "failed": 1, "skipped": 0, "inconclusive": 0},
               "results": [{"FullName": "A.x", "Status": "Passed"}]}
    assert read(json.dumps(resumed)) == ("fail", 1, 2, [])
    resumed["summary"].update(passed=2, failed=0)
    assert read(json.dumps(resumed)) == ("pass", 2, 2, [])
    assert "CS1061" in compile_error(1, json.dumps({"data": {"errors": [{"raw": "Game.cs: error CS1061"}]}}))
    assert compile_error(0, '{"success":true,"data":{"status":"completed","failed":true}}')
    assert compile_error(0, '{"success":true,"data":{"status":"up_to_date"}}') is None
    with tempfile.TemporaryDirectory() as tmp:
        root = Path(tmp)
        test = root / "Assets/Game/Tests/EditMode/New.cs"
        test.parent.mkdir(parents=True)
        test.write_text("namespace Fixture { class Example { [Test] public void Added() {} } }")
        dll = root / "Library/ScriptAssemblies/Game.Tests.EditMode.dll"
        dll.parent.mkdir(parents=True)
        dll.touch()
        os.utime(dll, (1, 1))
        stamp_text, stale = assembly_stamp(root)
        assert stale and "소스보다 오래됨" in stamp_text
        assert "빌드가 낡" in empty_filter_reason(root, "fixture.example.added")
        assert "이름을 확인" in empty_filter_reason(root, "Missing")
    # 실패한 컴파일 뒤 이전 어셈블리의 PASS를 읽으러 가지 않는다.
    from unittest.mock import patch
    from contextlib import redirect_stdout
    from io import StringIO
    with patch(__name__ + ".refresh_build", return_value="error CS1061"), patch(__name__ + ".wait_for_results") as test_results:
        output = StringIO()
        with redirect_stdout(output):
            assert main([]) == 2
        assert "TESTS: CANNOT-RUN — error CS1061" in output.getvalue()
        test_results.assert_not_called()
    print("run_tests self-test ok")
    return 0


def wait_for_results(start, project, deadline):
    """에디터가 Play 진입으로 재연결되는 동안에도 같은 비동기 실행의 완료를 기다린다."""
    try:
        response = json.loads(start)
    except ValueError:
        return start
    if not isinstance(response, dict) or not response.get("StatusPath"):
        return start
    path = Path(project) / response["StatusPath"]
    while time.monotonic() < deadline:
        try:
            status = json.loads(path.read_text())
        except (FileNotFoundError, json.JSONDecodeError):
            time.sleep(1)
            continue
        if status.get("status") == "completed":
            return json.dumps(status)
        if status.get("status") == "error":
            return str(status)
        time.sleep(1)
    return "비동기 테스트 완료 대기 시간 초과: " + str(path)


def main(argv):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--project", default=str(Path(__file__).resolve().parents[1]))
    ap.add_argument("--filter", default="")
    ap.add_argument("--timeout", type=int, default=600)
    ap.add_argument("--names", action="store_true")
    ap.add_argument("--self-test", action="store_true")
    args = ap.parse_args(argv)
    if args.self_test:
        return self_test()
    project = Path(args.project).resolve()
    try:
        error = refresh_build(project)
    except (OSError, subprocess.TimeoutExpired) as exc:
        error = str(exc)
    built, stale = assembly_stamp(project)
    print(stamp(project), built, flush=True)
    # 시각만 바뀐 파일(브랜치 전환 등)은 Unity가 다시 쓰지 않는다. 컴파일 완료가 확인됐으면 막지 않고 알리기만 한다
    if stale and not error:
        if not all((project / "Library/ScriptAssemblies" / (name + ".dll")).exists() for name in ("Game", "Game.Tests.EditMode")):
            error = "어셈블리가 없음"
        else:
            print("주의: 소스 수정 시각이 빌드보다 늦지만 컴파일 완료가 확인돼 그대로 돌린다")
    if error:
        print("TESTS: CANNOT-RUN — " + error)
        return 2
    cmd = [UNITY, "--json", "--non-interactive", "--no-banner", "command", "test", "run", "--project-path", args.project,
           "--mode", "editor", "--async_tests", "true", "--result-only", "--timeout", str(args.timeout)]
    if args.filter:
        cmd += ["--filter", args.filter]
    try:
        deadline = time.monotonic() + args.timeout + 60
        r = subprocess.run(cmd, capture_output=True, text=True, timeout=args.timeout + 60)
        out = wait_for_results(r.stdout + r.stderr, args.project, deadline)
    except (OSError, subprocess.TimeoutExpired) as exc:
        out = str(exc)
    verdict, good, total, failed = read(out)
    if verdict == "cannot-run":
        try:
            empty = unwrap(json.loads(out)) == []
        except ValueError:
            empty = False
        reason = empty_filter_reason(project, args.filter) if args.filter and empty else ""
        print("TESTS: CANNOT-RUN" + (f" (filter {args.filter!r})" if args.filter else ""))
        print("  원인: " + (reason or why_cannot_run(out, bool(args.filter))))
        print("\n".join(str(out).strip().splitlines()[-8:]))
        return 2
    print(f"TESTS: {verdict.upper()} {good}/{total}" + (f" (filter {args.filter!r})" if args.filter else ""))
    said = {name: text for name, status, text in names(out)}
    for name in failed:
        # 매개변수 테스트는 사례 이름과 단언 원문이 있어야 다시 돌리지 않고 가른다
        print("  failed: " + name + (f" — {said[name]}" if said.get(name) else ""))
    if args.names:
        for name, status, text in names(out):
            print(f"  {status}: {name}" + (f" — {text}" if text else ""))
    return 0 if verdict == "pass" else 1


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
