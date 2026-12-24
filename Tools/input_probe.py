#!/usr/bin/env python3
"""입력 기록기: 사람이 "눌러도 안 된다"고 할 때, 게임 코드를 읽기 전에 입력이 게임까지 들어오는지부터 센다.

Play 중인 게임에 기록기를 심고, 사람이 몇 번 눌러 본 뒤 센 것을 읽는다. 게임 코드와 씬을 고치지 않는다
(에디터 안에서만 도는 조각이고 Play를 끄면 사라진다). Input System 패키지를 쓰는 프로젝트용이다.

  python3 -B <유니티 프로젝트>/tools/input_probe.py start       Play 중인 게임에 기록기를 심는다(센 것을 0으로)
  python3 -B <유니티 프로젝트>/tools/input_probe.py read        지금까지 센 것과 판단 한 줄
  python3 -B <유니티 프로젝트>/tools/input_probe.py stop        기록기를 뗀다
  python3 -B <유니티 프로젝트>/tools/input_probe.py --self-test 응답 읽기·판단 자체 시험(에디터를 건드리지 않는다)

선택: --project <유니티 프로젝트>(기본: 이 파일의 윗폴더)

순서: 사람이 Play를 켠다 → start → 사람에게 "평소처럼 서너 번 눌러 보세요" → read.
Play를 켜고 끄지 않는다. 사람이 플레이하는 에디터에 보내는 것은 이 세 명령뿐이다(테스트·장면 변경·컴파일을 보내지 않는다).
Play를 다시 켜면 기록기가 사라지니 start부터 다시 한다.

세는 것(게임 프레임마다, 게임 코드가 보는 것과 같은 값 wasPressedThisFrame):
  mouse   마우스 버튼 누름        key  키 누름        touch  터치 닿음
  누를 때 앞에 있던 에디터 창(GameView, SimulatorWindow, SceneView …), 지금 Mouse.current가 켜져 있는가

판단:
  세 가지 모두 0      입력이 게임까지 오지 않는다. 게임 규칙이 아니라 입력 길(창 포커스, 장치)의 문제다
  mouse 0, touch 1+   클릭이 터치로 들어온다. Simulator 창에서 플레이 중이다(마우스 장치가 꺼진다)
  mouse 1+            입력은 들어온다. 게임의 입력 처리(무엇이 눌렸다고 보는가, 그때의 상태)를 본다

종료 코드: 0 됨, 2 실행할 수 없음(unity 명령·에디터 연결·Play 중 아님·Input System 없음·기록기 없음).
환경 변수: INPUT_PROBE_UNITY(unity 명령, 기본 unity).
"""
import json
import os
import subprocess
import sys
from pathlib import Path

UNITY = os.environ.get("INPUT_PROBE_UNITY", "unity")
INPUT = "UnityEngine.InputSystem."
DATA = "System.AppDomain.CurrentDomain"
COUNTS = "System.Collections.Generic.Dictionary<string, int>"

# 기록기는 Input System이 한 번 갱신될 때마다(게임 프레임) 눌린 것을 센다. 에디터 쪽 갱신은 세지 않는다.
# 센 것과 기록기는 AppDomain에 둔다 — eval마다 새로 컴파일돼도 같은 것을 읽는다. Play를 다시 켜면(도메인 다시 읽기) 사라진다
STOP = (f"var old = {DATA}.GetData(\"kit.input_probe.handler\") as System.Action; "
        f"if (old != null) {{ {INPUT}InputSystem.onAfterUpdate -= old; }} "
        f"{DATA}.SetData(\"kit.input_probe.handler\", null); ")
START = (
    'if (!UnityEngine.Application.isPlaying) { throw new System.Exception("NOT_PLAYING"); } '
    + STOP
    + f"var counts = new {COUNTS}(); "
    f"{DATA}.SetData(\"kit.input_probe.counts\", counts); "
    f"{DATA}.SetData(\"kit.input_probe.started\", (double)UnityEngine.Time.realtimeSinceStartup); "
    "System.Action<string> add = key => { int n; counts.TryGetValue(key, out n); counts[key] = n + 1; }; "
    "System.Action handler = () => { "
    f"if ({INPUT}LowLevel.InputState.currentUpdateType == {INPUT}LowLevel.InputUpdateType.Editor) {{ return; }} "
    "var pressed = false; "
    f"foreach (var device in {INPUT}InputSystem.devices) {{ "
    f"var mouse = device as {INPUT}Mouse; "
    "if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame"
    " || mouse.middleButton.wasPressedThisFrame)) { add(\"mouse\"); pressed = true; } "
    f"var keyboard = device as {INPUT}Keyboard; "
    "if (keyboard != null && keyboard.anyKey.wasPressedThisFrame) { add(\"key\"); pressed = true; } "
    f"var touch = device as {INPUT}Touchscreen; "
    "if (touch != null && touch.primaryTouch.press.wasPressedThisFrame) { add(\"touch\"); pressed = true; } } "
    "if (pressed) { var window = UnityEditor.EditorWindow.focusedWindow; "
    "add(\"window:\" + (window == null ? \"none\" : window.GetType().Name)); } }; "
    f"{INPUT}InputSystem.onAfterUpdate += handler; "
    f"{DATA}.SetData(\"kit.input_probe.handler\", handler); "
    "return \"started\";")
READ = (
    f"var counts = {DATA}.GetData(\"kit.input_probe.counts\") as {COUNTS}; "
    f"if (counts == null || {DATA}.GetData(\"kit.input_probe.handler\") == null) {{ throw new System.Exception(\"NO_PROBE\"); }} "
    "var parts = new System.Collections.Generic.List<string>(); "
    "foreach (var pair in counts) { parts.Add(pair.Key + \"=\" + pair.Value); } "
    f"var current = {INPUT}Mouse.current; "
    "parts.Add(\"mouse_current=\" + (current == null ? \"none\" : (current.enabled ? \"on\" : \"off\"))); "
    f"parts.Add(\"seconds=\" + (int)(UnityEngine.Time.realtimeSinceStartup - (double){DATA}.GetData(\"kit.input_probe.started\"))); "
    "parts.Add(\"playing=\" + (UnityEngine.Application.isPlaying ? 1 : 0)); "
    "return string.Join(\";\", parts);")
STOP_CODE = STOP + "return \"stopped\";"


class CannotRun(Exception):
    pass


def result_of(out):
    """unity --json command 응답에서 결과 값. 못 읽으면 None(playable.py의 command_result와 같은 형식들)."""
    try:
        doc = json.loads(out)
    except ValueError:
        try:
            doc = json.loads(str(out).splitlines()[-1])
        except (ValueError, IndexError):
            return None
    if isinstance(doc, dict) and isinstance(doc.get("data"), dict) and "result" in doc["data"]:
        doc = doc["data"]["result"]
    if isinstance(doc, dict):
        doc = doc.get("result")
    return doc


def why(out):
    """실패한 응답을 사람이 할 일로 바꾼다."""
    if "NOT_PLAYING" in out:
        return "Play 중이 아니다. 사람이 Play를 켠 뒤에 start를 보낸다"
    if "NO_PROBE" in out:
        return "기록기가 없다. start를 먼저 보낸다(Play를 다시 켰으면 기록기가 사라진다)"
    if "InputSystem" in out and any(code in out for code in ("CS0234", "CS0246", "does not exist")):
        return "Input System 패키지(com.unity.inputsystem)가 없는 프로젝트다. 이 도구는 새 Input System만 센다"
    return "에디터가 답하지 않았다:\n" + "\n".join(str(out).splitlines()[-6:])


def parse(text):
    """'mouse=2;window:GameView=2;mouse_current=on;seconds=14' → (센 것, 창별 수, 그 밖)"""
    counts, windows, info = {"mouse": 0, "key": 0, "touch": 0}, {}, {}
    for part in str(text).split(";"):
        key, _, value = part.partition("=")
        if key.startswith("window:"):
            windows[key[len("window:"):]] = int(value)
        elif key in counts:
            counts[key] = int(value)
        elif key:
            info[key] = value
    return counts, windows, info


def judge(counts, windows, info):
    """판단 한 줄."""
    if not any(counts.values()):
        return ("입력이 한 건도 게임까지 오지 않았다 — 게임 규칙이 아니라 입력 길의 문제다. "
                "Game 탭을 한 번 눌러 포커스를 준 뒤 다시 눌러 보고, 그래도 0이면 Simulator 창·장치 설정을 본다")
    if not counts["mouse"] and counts["touch"]:
        return ("클릭이 터치로 들어온다 — Simulator 창에서 플레이 중이다(마우스 장치가 꺼진다). "
                "Game 탭에서 플레이하거나, 게임이 터치도 받게 한다")
    if not counts["mouse"]:
        return "키는 들어오는데 마우스 누름은 0건이다 — 마우스 장치가 꺼졌거나 다른 창이 클릭을 받는다"
    return (f"마우스 누름 {counts['mouse']}건이 게임까지 들어왔다 — 입력 길은 살아 있다. "
            "게임의 입력 처리(무엇이 눌렸다고 보는가, 그때의 상태)를 본다")


def report(text):
    counts, windows, info = parse(text)
    lines = [f"INPUT: {info.get('seconds', '?')}초 동안 마우스 {counts['mouse']} · 키 {counts['key']} · 터치 {counts['touch']}"]
    if windows:
        lines.append("누를 때 앞에 있던 창: " + ", ".join(
            ("없음(에디터가 다른 프로그램 뒤에 있다)" if name == "none" else name) + f" {n}" for name, n in sorted(windows.items())))
    current = {"on": "켜짐", "off": "꺼짐", "none": "없음"}.get(info.get("mouse_current"), "읽지 못함")
    lines.append(f"Mouse.current: {current}")
    if info.get("playing") == "0":
        lines.append("지금은 Play 중이 아니다(센 것은 Play를 끄기 전까지의 값이다)")
    lines.append("판단: " + judge(counts, windows, info))
    return "\n".join(lines)


def send(project, code):
    try:
        r = subprocess.run([UNITY, "--json", "--non-interactive", "--no-banner", "command", "script", "eval",
                            "--project-path", project, "--code", code, "--result-only", "--timeout", "30"],
                           capture_output=True, text=True, timeout=60)
    except FileNotFoundError:
        raise CannotRun(f"unity 명령이 없다 ({UNITY})")
    except subprocess.TimeoutExpired:
        raise CannotRun("에디터가 60초 안에 답하지 않았다")
    out = (r.stdout + r.stderr).strip()
    value = result_of(out) if r.returncode == 0 else None
    if not isinstance(value, str):
        raise CannotRun(why(out))
    return value


def self_test():
    assert result_of('"started"') == "started"
    assert result_of(json.dumps({"success": True, "data": {"result": {"result": "a=1", "success": True}}}, indent=2)) == "a=1"
    assert result_of("log\n{\"result\": \"a=1\"}") == "a=1" and result_of("not json") is None
    counts, windows, info = parse("mouse=2;key=1;window:GameView=3;mouse_current=on;seconds=14;playing=1")
    assert (counts, windows, info["seconds"]) == ({"mouse": 2, "key": 1, "touch": 0}, {"GameView": 3}, "14")
    assert "입력 길은 살아 있다" in judge(counts, windows, info)
    assert "Simulator" in judge(*parse("touch=4;window:SimulatorWindow=4;mouse_current=off;seconds=9"))
    assert "한 건도" in judge(*parse("mouse_current=on;seconds=30"))
    assert "마우스 누름은 0건" in judge(*parse("key=3;mouse_current=off;seconds=5"))
    text = report("touch=4;window:SimulatorWindow=4;mouse_current=off;seconds=9;playing=0")
    assert "터치 4" in text and "SimulatorWindow 4" in text and "Mouse.current: 꺼짐" in text and "Play 중이 아니다" in text
    assert "없음(에디터가 다른 프로그램 뒤에 있다) 2" in report("mouse=2;window:none=2;mouse_current=on;seconds=3;playing=1")
    assert "start를 먼저" in why("error: RUNTIME_EXCEPTION: NO_PROBE") and "Play를 켠 뒤" in why("NOT_PLAYING")
    assert "com.unity.inputsystem" in why("CS0234: The type or namespace name 'InputSystem' does not exist")
    print("input_probe.py self-test: OK")
    return 0


def main(argv):
    args = argv[1:]
    if args == ["--self-test"]:
        return self_test()
    project = Path(__file__).resolve().parent.parent
    if "--project" in args:
        i = args.index("--project")
        if i + 1 >= len(args):
            print(__doc__.strip(), file=sys.stderr)
            return 2
        project = Path(args[i + 1]).resolve()
        del args[i:i + 2]
    if len(args) != 1 or args[0] not in ("start", "read", "stop"):
        print(__doc__.strip(), file=sys.stderr)
        return 2
    try:
        if not (project / "ProjectSettings").is_dir():
            raise CannotRun(f"유니티 프로젝트가 아니다: {project}")
        if args[0] == "start":
            send(str(project), START)
            print("INPUT: 기록 시작. 사람이 평소처럼 서너 번 눌러 본 뒤 read로 읽는다")
        elif args[0] == "read":
            print(report(send(str(project), READ)))
        else:
            send(str(project), STOP_CODE)
            print("INPUT: 기록기를 뗐다")
    except CannotRun as e:
        print(f"INPUT: CANNOT-RUN\n{e}")
        return 2
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
