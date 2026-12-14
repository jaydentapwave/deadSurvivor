#!/usr/bin/env python3
"""유니티 에디터가 명령을 받을 수 있는지 확인하고, 꺼졌거나 멈췄으면 다시 연다. 에디터 환경도 점검한다.

대기열 러너의 준비 확인(queue.yaml의 ready)에 적어 쓴다. 디렉터가 에디터 단계를 띄우기 전에도 돌린다. 손으로 돌려도 된다.

  python3 -B <유니티 프로젝트>/tools/editor_ready.py [<유니티 프로젝트 경로>]           열고·기다리고·컴파일한 뒤 환경 점검
  python3 -B <유니티 프로젝트>/tools/editor_ready.py --check [<유니티 프로젝트 경로>]   환경 점검만(에디터를 열거나 바꾸지 않는다)
  python3 -B <유니티 프로젝트>/tools/editor_ready.py --help

순서(옵션 없이):
  1. 이 프로젝트를 연 에디터가 없으면 연다(unity open --until-ready).
     에디터 프로세스는 떠 있는데 unity status에 아직 안 나오면(처음 열 때 패키지 받기·가져오기에 몇 분 걸린다)
     꺼진 것으로 보지 않고 나올 때까지 기다린다. 상한(EDITOR_READY_OPEN_TIMEOUT)을 넘기면 실패로 끝낸다.
     가져오는 중인 에디터를 닫지 않는다.
  2. 있는데 준비가 안 됐으면 기다린다. 끝내 안 되면 닫고 다시 연다.
  3. 스크립트를 다시 컴파일해 오류가 0개인지 본다(unity recompile).
  4. 이 도구가 에디터를 열었거나 다시 열었으면, 저장된 창 배치에서 같이 열린 Simulator 창을 Game 창으로 바꾼다.
     이미 열려 있던 에디터의 창은 건드리지 않는다(사람이 쓰던 배치일 수 있다 — 주의로만 알린다).
  5. 환경 점검(아래). 막힘이 있으면 실패로 끝낸다.

컴파일 오류는 다시 열어도 고쳐지지 않으므로 다시 열지 않고 실패로 끝낸다.
다시 열기는 한 번만 한다. 저장하지 않은 씬 변경은 닫을 때 버려진다. 닫기 명령의 종료 코드와 출력, 닫은 뒤에도
에디터 프로세스가 남았는지를 출력한다(남은 프로세스가 프로젝트 잠금을 잡으면 다시 열기가 실패한다).

환경 점검: 줄마다 "ENV <ok|warn|fail|unknown> <무엇>: <본 것>"을 내고 끝에 한 줄로 모은다.
  fail(막힘)   이 프로젝트를 연 에디터가 없음(--check)·둘 이상, 에디터가 준비되지 않음·명령에 답하지 않음,
               저장하지 않은 장면(테스트 실행기가 저장 창을 띄워 멈춘다), Play 중(누가 켰는지 모른다)
  warn(주의)   다른 프로젝트를 연 에디터, Game 창 둘 이상, Simulator 창이 열림, 기본 Editor.log가 다른 프로젝트의 것,
               화면 잠김, 잠자기·화면 꺼짐 설정이 켜져 있음
  unknown      그 운영체제·도구로 볼 수 없었다. 통과가 아니다(화면 잠금·잠자기는 macOS에서만 본다)
  마지막 줄: ENVIRONMENT: BLOCKED | UNCHECKED(막힘은 없지만 확인 못 한 것이 있다) | WARN | OK
에디터에는 읽기만 하는 식 하나를 보낸다. 장면을 저장하거나 버리지 않고 Play를 끄지 않는다.

종료 코드: 0 준비됨(--check: 막힘 없음), 1 준비 안 됨·막힘(이유를 출력), 2 실행할 수 없음(unity 명령이나 프로젝트가 없음).
환경 변수: EDITOR_READY_UNITY(unity 명령, 기본 unity), EDITOR_READY_OPEN_TIMEOUT(초, 기본 600),
EDITOR_READY_COMPILE_TIMEOUT(초, 기본 300), EDITOR_READY_POLL(연결을 기다리며 다시 묻는 간격 초, 기본 5),
EDITOR_READY_PS(프로세스 목록 명령, 기본 ps -axo command=. 이 명령을 못 돌리는 환경에서는 프로세스 확인을 건너뛴다),
EDITOR_READY_EVAL_TIMEOUT(환경 점검 식의 응답 상한 초, 기본 30), EDITOR_READY_IOREG(기본 ioreg -n Root -d1),
EDITOR_READY_PMSET(기본 pmset -g), EDITOR_READY_PLATFORM(기본 이 컴퓨터. 시험용),
EDITOR_READY_LOG(기본 Editor.log 경로. 기본은 macOS ~/Library/Logs/Unity/Editor.log, Windows %LOCALAPPDATA%/Unity/Editor/Editor.log).
"""
import json
import os
import re
import shlex
import shutil
import subprocess
import sys
import time
from pathlib import Path

UNITY = os.environ.get("EDITOR_READY_UNITY", "unity")
OPEN_TIMEOUT = int(os.environ.get("EDITOR_READY_OPEN_TIMEOUT", "600"))
COMPILE_TIMEOUT = int(os.environ.get("EDITOR_READY_COMPILE_TIMEOUT", "300"))
POLL = float(os.environ.get("EDITOR_READY_POLL", "5"))
PS = shlex.split(os.environ.get("EDITOR_READY_PS", "ps -axo command="))
EVAL_TIMEOUT = int(os.environ.get("EDITOR_READY_EVAL_TIMEOUT", "30"))
EVAL_GRACE = float(os.environ.get("EDITOR_READY_EVAL_GRACE", "15"))
IOREG = shlex.split(os.environ.get("EDITOR_READY_IOREG", "ioreg -n Root -d1"))
PMSET = shlex.split(os.environ.get("EDITOR_READY_PMSET", "pmset -g"))
PLATFORM = os.environ.get("EDITOR_READY_PLATFORM", sys.platform)

# 환경 점검에서 에디터에 보내는 읽기 전용 식: Play 중인가, Game 창 수, 저장하지 않은 장면
PROBE = ('var dirty = new System.Collections.Generic.List<string>(); '
         'for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++) { '
         'var s = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i); '
         'if (s.isDirty) dirty.Add(string.IsNullOrEmpty(s.path) ? "(저장한 적 없는 새 장면)" : s.path); } '
         'var views = UnityEngine.Resources.FindObjectsOfTypeAll(System.Type.GetType("UnityEditor.GameView,UnityEditor")).Length; '
         'int sim = 0; foreach (var w in UnityEngine.Resources.FindObjectsOfTypeAll<UnityEditor.EditorWindow>()) '
         '{ if (w.GetType().Name == "SimulatorWindow") sim++; } '
         'return "playing=" + (UnityEngine.Application.isPlaying ? 1 : 0) + ";views=" + views + ";sim=" + sim + ";dirty=" + string.Join("|", dirty.ToArray());')


def unity(*args, timeout, grace=60):
    """(종료 코드, 출력). CLI가 스스로 끝나지 않으면 124."""
    try:
        r = subprocess.run([UNITY, "--json", "--non-interactive", "--no-banner", *args],
                           capture_output=True, text=True, timeout=timeout + grace)
    except subprocess.TimeoutExpired:
        return 124, f"unity {args[0]} 명령이 {timeout + grace:g}초 안에 끝나지 않았다"
    return r.returncode, (r.stdout + r.stderr).strip()


def tail(text, n=20):
    return "\n".join(text.splitlines()[-n:])


def state(project):
    """이 프로젝트를 연 에디터의 상태. 없으면 None."""
    _, out = unity("status", "--project-path", project, timeout=30)
    try:
        instances = (json.loads(out).get("data") or {}).get("instances") or []
    except ValueError:
        return None
    return instances[0].get("state") if instances else None


def process_up(project):
    """이 프로젝트를 연 에디터 프로세스가 떠 있는가(-projectPath <이 프로젝트>로 뜬 프로세스). 알 수 없으면 False."""
    try:
        r = subprocess.run(PS, capture_output=True, text=True, timeout=30)
    except (OSError, subprocess.TimeoutExpired):
        return False
    paths = {project.rstrip("/"), str(Path(project).resolve()).rstrip("/")}
    for line in r.stdout.splitlines():
        low = line.lower()
        at = low.find("-projectpath")
        if at < 0:
            continue
        rest = line[at + len("-projectpath"):].strip().strip("\"'")
        for p in paths:
            if rest == p or rest.startswith((p + " ", p + "/ ", p + '"', p + "'")) or rest == p + "/":
                return True
    return False


def wait_connect(project):
    """떠 있는 에디터가 unity status에 나올 때까지 기다린다. (상태, 프로세스가 아직 떠 있는가)."""
    deadline = time.monotonic() + OPEN_TIMEOUT
    while True:
        st = state(project)
        if st is not None:
            return st, True
        if not process_up(project):
            return None, False
        if time.monotonic() >= deadline:
            return None, True
        time.sleep(POLL)


def open_editor(project):
    return unity("open", project, "--until-ready", "--timeout", str(OPEN_TIMEOUT), timeout=OPEN_TIMEOUT)


def reopen(project):
    rc, out = unity("close", project, "--force", "--timeout", "30", timeout=60)
    # 출처: 복구에서 이전 에디터가 프로젝트 잠금을 계속 잡아 다시 열기가 실패했는데 닫기 결과가 어디에도 남지 않았다
    print(f"닫기: 종료 코드 {rc}" + (" — " + " ".join(tail(out, 2).split()) if out.strip() else ""))
    if process_up(project):
        print("닫기 뒤에도 이 프로젝트의 에디터 프로세스가 남아 있다(프로젝트 잠금을 잡고 있을 수 있다). "
              "다시 열기가 실패하면 사람이 그 에디터를 끈다 — 이 도구는 프로세스를 강제로 끝내지 않는다")
    return open_editor(project)


# 이 도구가 연 에디터에서만 쓴다: Simulator 창을 Game 창으로 바꾸고 바꾼 수를 돌려준다
TO_GAME_VIEW = ('int n = 0; foreach (var w in UnityEngine.Resources.FindObjectsOfTypeAll<UnityEditor.EditorWindow>()) '
                '{ if (w.GetType().Name == "SimulatorWindow") n++; } '
                'if (n > 0) UnityEditor.PlayModeWindow.SetViewType(UnityEditor.PlayModeWindow.PlayModeViewTypes.GameView); '
                'return "switched=" + n;')


def simulator_to_game_view(project):
    """이 도구가 연 에디터의 Simulator 창을 Game 창으로 바꾼다. 출처: 다시 연 에디터에 저장된 배치의 Simulator 창이
    함께 열려 판정 경로의 마우스 단계가 환경 때문에 끊겼다(두 실행에서 되풀이). 못 바꿔도 실패로 치지 않는다 — 환경 점검이 알린다."""
    rc, out = unity("command", "script", "eval", "--project-path", project, "--code", TO_GAME_VIEW,
                    "--timeout", str(EVAL_TIMEOUT), timeout=EVAL_TIMEOUT, grace=EVAL_GRACE)
    value = eval_value(out) if rc == 0 else None
    n = value.split("=", 1)[1] if isinstance(value, str) and value.startswith("switched=") else None
    if n and n != "0":
        print(f"이 도구가 연 에디터의 Simulator 창 {n}개를 Game 창으로 바꿨다(마우스 장치가 꺼지지 않게)")


def log_owner():
    """기본 Editor.log를 쓴 에디터의 프로젝트 경로. 파일이 없거나 읽지 못하면 None."""
    path = os.environ.get("EDITOR_READY_LOG")
    if not path:
        if PLATFORM == "darwin":
            path = str(Path.home() / "Library/Logs/Unity/Editor.log")
        elif PLATFORM.startswith("win") and os.environ.get("LOCALAPPDATA"):
            path = str(Path(os.environ["LOCALAPPDATA"]) / "Unity/Editor/Editor.log")
        else:
            return None
    try:
        with open(path, encoding="utf-8", errors="replace") as f:
            head = [next(f, "") for _ in range(120)]
    except OSError:
        return None
    for i, line in enumerate(head[:-1]):
        if line.strip().lower() == "-projectpath":
            return head[i + 1].strip() or None
    return None


def recompile(project):
    return unity("recompile", "--project-path", project, "--timeout", str(COMPILE_TIMEOUT), timeout=COMPILE_TIMEOUT)


def run_quiet(cmd, timeout=30):
    """(종료 코드, 출력). 명령을 못 돌리면 None."""
    try:
        r = subprocess.run(cmd, capture_output=True, text=True, timeout=timeout)
    except (OSError, subprocess.TimeoutExpired):
        return None
    return r.returncode, r.stdout


def same_path(a, b):
    return os.path.normcase(os.path.realpath(a.rstrip("/\\") or a)) == os.path.normcase(os.path.realpath(b.rstrip("/\\") or b))


def editor_projects():
    """대화형 유니티 에디터 프로세스가 연 프로젝트 경로들. 가져오기 작업 프로세스(-batchMode)는 뺀다. 목록을 못 읽으면 None."""
    got = run_quiet(PS)
    if got is None or got[0] != 0:
        return None
    found = []
    for line in got[1].splitlines():
        low = line.lower()
        at = low.find(" -projectpath")
        if at < 0 or "-batchmode" in low or "assetimportworker" in low:
            continue
        if not re.search(r"[/\\]unity(\.exe)?[\"']?$", line[:at].strip(), re.I):
            continue  # 유니티 에디터 실행 파일이 아니다(허브 도우미 등)
        rest = line[at + len(" -projectpath"):].strip()
        if rest[:1] in "\"'":
            path = rest[1:].split(rest[0], 1)[0]
        else:
            path = re.split(r"\s+-", rest, maxsplit=1)[0].strip()
        if path:
            found.append(path)
    return found


def eval_value(out):
    """unity --json command script eval 응답에서 식의 값. 못 읽으면 None."""
    try:
        doc = json.loads(out)
    except ValueError:
        try:
            doc = json.loads(str(out).splitlines()[-1])
        except (ValueError, IndexError):
            return None
    if isinstance(doc, dict) and isinstance(doc.get("data"), dict) and "result" in doc["data"]:
        doc = doc["data"]["result"]
    # Unity CLI 1.0.1은 봉투 없이 값만 낸다("playing=0;…"). 사전이 아니면 그 값이 결과다.
    return doc.get("result") if isinstance(doc, dict) else doc


def environment(project, connected=None):
    """환경 점검. [(상태, 무엇, 본 것)]. 상태: ok | warn | fail | unknown.
    connected: 이미 아는 에디터 상태(옵션 없이 돌 때). None이면 여기서 묻는다."""
    items = []
    add = lambda status, what, seen: items.append((status, what, seen))  # noqa: E731

    st = connected if connected is not None else state(project)
    projects = editor_projects()
    if projects is None:
        # 샌드박스 세션은 macOS에서도 ps가 막힌다. unity status로 본 것과 보지 못한 것(중복)을 나눠 적는다
        seen = (f"unity status로는 이 프로젝트의 에디터가 연결돼 있다({st}). " if st is not None else "")
        add("unknown", "같은 프로젝트를 연 에디터", seen + "프로세스 목록을 읽지 못해 둘 이상 떠 있는지는 보지 못했다"
            "(샌드박스가 ps를 막았거나 이 운영체제에서는 보지 않는다)")
        add("unknown", "다른 프로젝트를 연 에디터", "프로세스 목록을 읽지 못했다")
    else:
        mine = [p for p in projects if same_path(p, project)]
        others = sorted({p for p in projects if not same_path(p, project)})
        if len(mine) > 1:
            add("fail", "같은 프로젝트를 연 에디터", f"{len(mine)}개 — 하나만 남긴다(명령이 어느 에디터로 갈지 모르고 Library를 같이 쓴다)")
        elif len(mine) == 1:
            add("ok", "같은 프로젝트를 연 에디터", "1개")
        elif st is None:
            add("fail", "같은 프로젝트를 연 에디터", "없다 — 에디터가 열려 있지 않다. editor_ready.py(옵션 없이)로 연다")
        else:
            add("unknown", "같은 프로젝트를 연 에디터", "unity status에는 있는데 프로세스 목록에서 찾지 못했다")
        if others:
            add("warn", "다른 프로젝트를 연 에디터", ", ".join(others) + " — CPU를 나눠 시간 확인이 느려지고 포트가 겹칠 수 있다."
                " 명령마다 이 프로젝트 경로를 붙인다")
        else:
            add("ok", "다른 프로젝트를 연 에디터", "없음")

    probe_items = ("저장하지 않은 장면", "Play 중", "Game 창 수", "Simulator 창")
    if st is None:
        for what in probe_items:
            add("unknown", what, "에디터가 연결되지 않아 묻지 못했다")
    elif st != "ready":
        add("fail", "에디터 준비", f"준비되지 않았다({st}). editor_ready.py(옵션 없이)가 기다리거나 다시 연다")
        for what in probe_items:
            add("unknown", what, "에디터가 준비되지 않아 묻지 못했다")
    else:
        rc, out = unity("command", "script", "eval", "--project-path", project, "--code", PROBE,
                        "--timeout", str(EVAL_TIMEOUT), timeout=EVAL_TIMEOUT, grace=EVAL_GRACE)
        value = eval_value(out) if rc == 0 else None
        fields = dict(part.split("=", 1) for part in value.split(";") if "=" in part) if isinstance(value, str) else {}
        if rc == 124:
            add("fail", "에디터 응답", f"읽기만 하는 식에 {EVAL_TIMEOUT}초 안에 답하지 않는다 — 에디터에 창(저장·라이선스·오류)이 떠 있을 수 있다. 사람이 에디터 화면을 본다")
            for what in probe_items:
                add("unknown", what, "에디터가 답하지 않아 묻지 못했다")
        elif not {"playing", "views", "dirty"} <= set(fields):
            for what in probe_items:
                add("unknown", what, "에디터 응답을 읽지 못했다(unity command script eval)")
        else:
            dirty = [d for d in fields["dirty"].split("|") if d]
            add("fail" if dirty else "ok", "저장하지 않은 장면", (", ".join(dirty) + " — 테스트 실행기가 저장 창을 띄워 멈춘다."
                " 내가 바꾼 장면이 아니면 저장하거나 버리지 않고 사람에게 묻는다") if dirty else "없음")
            playing = fields["playing"] == "1"
            add("fail" if playing else "ok", "Play 중", "Play 중이다 — 내가 켠 Play가 아니면 끄지 않는다. 사람이 플레이 중이면 끝날 때까지 기다린다"
                if playing else "아님")
            views = int(fields["views"]) if fields["views"].isdigit() else -1
            if views < 0:
                add("unknown", "Game 창 수", "읽지 못했다")
            else:
                add("warn" if views > 1 else "ok", "Game 창 수", f"{views}개" + (" — 게임 시간이 느려진 사례가 있다. 하나만 남긴다" if views > 1 else ""))
            sim = fields.get("sim", "")
            if not sim.isdigit():
                add("unknown", "Simulator 창", "읽지 못했다")
            else:
                # 출처: 판정 경로는 전부 통과했는데 사람은 Simulator 탭에서 플레이해 마우스 클릭이 한 번도 들어가지 않았다
                add("warn" if int(sim) else "ok", "Simulator 창", f"{sim}개 — Simulator 탭에서는 마우스가 터치로 바뀌고 마우스 장치가 꺼진다."
                    " 판정 경로의 마우스 단계 전에, 그리고 사람에게 넘기기 전에 닫거나 Game 탭으로 바꾼다" if int(sim) else "없음")

    owner = log_owner()
    if owner and not same_path(owner, project):
        # 출처: 에디터 둘이 떠 있을 때 기본 Editor.log가 다른 프로젝트의 기록이라 컴파일 근거를 잘못 읽을 뻔했다(두 기능, 다섯 단계)
        add("warn", "기본 Editor.log", f"다른 프로젝트({owner})의 기록이다 — 컴파일·오류 근거로 쓰지 않는다. "
            "이 프로젝트 경로를 붙인 unity recompile 출력과 콘솔(unity command console)로 남긴다")
    elif owner:
        add("ok", "기본 Editor.log", "이 프로젝트의 기록")

    if PLATFORM != "darwin":
        add("unknown", "화면 잠금", f"이 운영체제({PLATFORM})에서는 보지 않는다")
        add("unknown", "잠자기·화면 꺼짐 설정", f"이 운영체제({PLATFORM})에서는 보지 않는다")
        return items
    got = run_quiet(IOREG)
    if got is None or got[0] != 0 or '"IOConsoleUsers"' not in got[1]:
        add("unknown", "화면 잠금", "ioreg로 읽지 못했다")
    elif re.search(r'"CGSSessionScreenIsLocked"\s*=\s*Yes', got[1]):
        add("warn", "화면 잠금", "잠겨 있다 — 잠긴 동안 게임 시계가 느려져 시간 확인이 실패한 사례가 있다. 시간에 기대는 확인 전에 푼다")
    else:
        add("ok", "화면 잠금", "잠겨 있지 않다")
    got = run_quiet(PMSET)
    settings = {}
    for line in (got[1] if got and got[0] == 0 else "").splitlines():
        m = re.match(r"\s*(sleep|displaysleep)\s+(\d+)(.*)$", line)
        if m:
            settings[m.group(1)] = (int(m.group(2)), "prevented" in m.group(3))
    if set(settings) != {"sleep", "displaysleep"}:
        add("unknown", "잠자기·화면 꺼짐 설정", "pmset -g로 읽지 못했다")
    else:
        on = [f"{'화면 꺼짐' if k == 'displaysleep' else '잠자기'} {v}분" for k, (v, held) in sorted(settings.items()) if v > 0 and not held]
        add("warn" if on else "ok", "잠자기·화면 꺼짐 설정", (", ".join(on) + " — 실행 중 화면이 꺼지면 잠긴다."
            " 오래 도는 실행은 caffeinate -dis로 감싼다") if on else "꺼져 있거나 다른 프로그램이 막고 있다")
    return items


def report(items):
    """줄마다 출력하고 마지막 한 줄을 낸다. 막힘이 있으면 True."""
    names = {"ok": "ok     ", "warn": "warn   ", "fail": "fail   ", "unknown": "unknown"}
    for status, what, seen in items:
        print(f"ENV {names[status]} {what}: {seen}")
    count = {s: sum(1 for x in items if x[0] == s) for s in names}
    if count["fail"]:
        print(f"ENVIRONMENT: BLOCKED (막힘 {count['fail']}, 주의 {count['warn']}, 확인 못 함 {count['unknown']})")
    elif count["unknown"]:
        print(f"ENVIRONMENT: UNCHECKED (막힘 없음, 주의 {count['warn']}, 확인 못 함 {count['unknown']} — 확인 못 한 것은 통과가 아니다)")
    elif count["warn"]:
        print(f"ENVIRONMENT: WARN (주의 {count['warn']})")
    else:
        print("ENVIRONMENT: OK")
    return bool(count["fail"])


def main():
    args = sys.argv[1:]
    if "-h" in args or "--help" in args:
        print(__doc__.strip())
        return 0
    check_only = "--check" in args
    args = [a for a in args if a != "--check"]
    if len(args) > 1 or any(a.startswith("-") for a in args):
        print("쓰는 법: editor_ready.py [--check] [<유니티 프로젝트 경로>] (도움말: --help)")
        return 2
    project = str(Path(args[0] if args else Path(__file__).resolve().parent.parent).resolve())
    if not (Path(project) / "ProjectSettings").is_dir():
        print(f"유니티 프로젝트가 아니다: {project}")
        return 2
    if not shutil.which(UNITY):
        print(f"unity 명령이 없다 ({UNITY})")
        return 2
    if check_only:
        return 1 if report(environment(project)) else 0

    reopened = False
    st = state(project)
    if st is None and process_up(project):
        print("에디터 프로세스는 떠 있는데 아직 연결되지 않았다(가져오는 중일 수 있다). 기다린다")
        st, alive = wait_connect(project)
        if st is None and alive:
            print(f"에디터가 {OPEN_TIMEOUT}초 안에 연결되지 않았다. 가져오기가 끝났는지, 창이 떠서 막혔는지 에디터를 본다")
            return 1
    if st is None:
        print("에디터가 꺼져 있다. 연다")
        rc, out = open_editor(project)
        reopened = True
    elif st != "ready":
        print(f"에디터가 준비되지 않았다({st}). 기다린다")
        rc, out = unity("status", "--project-path", project, "--until-ready", "--timeout", "300", timeout=300)
        if rc:
            print("기다려도 준비되지 않는다. 닫고 다시 연다")
            rc, out = reopen(project)
            reopened = True
    else:
        rc, out = 0, ""
    if rc:
        print("에디터를 열지 못했다(창이 떠서 막혔거나 시간이 넘었다):\n" + tail(out))
        return 1

    rc, out = recompile(project)
    if rc and not reopened and state(project) != "ready":
        # 에디터가 답하지 않아서 실패한 경우만 다시 연다. 답하는데 실패했으면 컴파일 오류다
        print("에디터가 답하지 않는다. 닫고 다시 연다")
        rc, out = reopen(project)
        if rc:
            print("에디터를 다시 열지 못했다:\n" + tail(out))
            return 1
        rc, out = recompile(project)
    if rc:
        print("컴파일이 통과하지 않는다:\n" + tail(out))
        return 1
    if reopened:
        simulator_to_game_view(project)
    if report(environment(project, connected="ready")):
        print("에디터는 열렸지만 환경이 막혔다. 위 fail 줄을 없앤 뒤 다시 돌린다")
        return 1
    print("에디터 준비됨")
    return 0


if __name__ == "__main__":
    sys.exit(main())
