#!/usr/bin/env python3
"""EditMode 테스트를 열려 있는 에디터에서 돌리고 한 줄 판정을 낸다.

  python3 -B <유니티 프로젝트>/tools/run_tests.py                  전체
  python3 -B <유니티 프로젝트>/tools/run_tests.py --filter <이름>   이름에 이 글자가 든 테스트만(대소문자 무시)
  python3 -B <유니티 프로젝트>/tools/run_tests.py --names           판정 뒤에 걸린 테스트 이름·상태·메시지를 모두 낸다
  python3 -B <유니티 프로젝트>/tools/run_tests.py --self-test       응답 읽기 자체 시험(에디터를 건드리지 않는다)

`unity command test run`의 응답에는 합계가 없다(통과하면 테스트별 목록, 실패하면 오류 문장). 이 도구가 세어
"TESTS: PASS 286/286" 또는 "TESTS: FAIL 2/18"과 실패한 이름을 낸다.
첫 줄은 "RUN: <시각> commit <짧은 해시>[ +미커밋 N]"이다. 출력을 증거 파일로 남기면 어느 커밋에서 돌렸는지 함께 남는다.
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
from pathlib import Path

UNITY = os.environ.get("PLAYABLE_UNITY", "unity")


def read(out):
    """(판정, 통과 수, 전체 수, 실패한 이름들). 판정: pass | fail | cannot-run"""
    try:
        doc = json.loads(out)
    except ValueError:
        doc = None
    if isinstance(doc, dict) and isinstance(doc.get("data"), dict) and "result" in doc["data"]:
        doc = doc["data"]["result"]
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


def names(out):
    """--names용: (이름, 상태, 메시지) 목록. 목록 응답이 아니면 빈 목록."""
    try:
        doc = json.loads(out)
    except ValueError:
        return []
    if isinstance(doc, dict) and isinstance(doc.get("data"), dict) and "result" in doc["data"]:
        doc = doc["data"]["result"]
    if not (isinstance(doc, list) and all(isinstance(t, dict) and "status" in t for t in doc)):
        return []
    return [(str(t.get("fullName")), str(t["status"]), " ".join(str(t.get("message") or "").split())) for t in doc]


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
    assert re.match(r"RUN: \d{4}-\d\d-\d\dT[\d:+-]+ commit \S+", stamp(Path(__file__).resolve().parent))
    print("run_tests self-test ok")
    return 0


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
    print(stamp(args.project))
    cmd = [UNITY, "--json", "--non-interactive", "--no-banner", "command", "test", "run", "--project-path", args.project,
           "--result-only", "--timeout", str(args.timeout)]
    if args.filter:
        cmd += ["--filter", args.filter]
    try:
        r = subprocess.run(cmd, capture_output=True, text=True, timeout=args.timeout + 60)
        out = r.stdout + r.stderr
    except (OSError, subprocess.TimeoutExpired) as exc:
        out = str(exc)
    verdict, good, total, failed = read(out)
    if verdict == "cannot-run":
        print("TESTS: CANNOT-RUN" + (f" (filter {args.filter!r}에 걸린 테스트 없음?)" if args.filter else ""))
        print("\n".join(str(out).strip().splitlines()[-8:]))
        return 2
    print(f"TESTS: {verdict.upper()} {good}/{total}" + (f" (filter {args.filter!r})" if args.filter else ""))
    for name in failed:
        print("  failed: " + name)
    if args.names:
        for name, status, text in names(out):
            print(f"  {status}: {name}" + (f" — {text}" if text else ""))
    return 0 if verdict == "pass" else 1


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
