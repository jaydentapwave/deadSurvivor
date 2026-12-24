#!/usr/bin/env python3
"""플레이 가능 판정: 에디터 Play에서 판정 경로(route.json)를 처음부터 끝까지 밟아 본다.

"기능이 다 채택됐다"가 아니라 "켜서 한 판이 돈다"를 확인한다. 대기열의 회귀 검사(regress)와
게임 단위 진행의 종료 조건으로 쓴다. 손으로 돌려도 된다.

  python3 -B <유니티 프로젝트>/tools/playable.py                 경로 전체를 밟는다
  python3 -B <유니티 프로젝트>/tools/playable.py --check         경로 파일의 형식만 본다(에디터를 건드리지 않는다)
  python3 -B <유니티 프로젝트>/tools/playable.py --until <단계 id> 그 단계까지만 밟는다(예: --until G3. 순번 3이 아니라 경로 파일의 id다.
                                                              만드는 중에 쓴다. 통과해도 종료 코드 3 — 전체 판정이 아니다)
  python3 -B <유니티 프로젝트>/tools/playable.py --all-sizes     묶음 마감·화면 배치를 바꾼 경우에만 모든 화면비로 찍는다
  python3 -B <유니티 프로젝트>/tools/playable.py --one-size      기본 한 크기와 같은 호환 옵션
  python3 -B <유니티 프로젝트>/tools/playable.py --self-test     에디터 응답 읽기 자체 시험(에디터를 건드리지 않는다)

선택: --project <유니티 프로젝트>(기본: 이 파일의 윗폴더), --route <파일>(기본: tools/playable/route.json),
      --out <폴더>(기본: <프로젝트>/Logs/playable/latest. 캡처와 report.json이 생긴다)

route.json:
  {
    "schema": 1,
    "scene": "Assets/Game/01.Scene/Main.unity",   (선택) Play 전에 열 씬
    "size": [1080, 1920],                          (선택) 캡처 크기. 기본 1080x1920
    "sizes": [[1080, 1920], [1080, 2340]],         (선택) "capture": "all"일 때 찍을 크기들. 기본은 9:16, 9:19.5, 9:21, 3:4
    "time_scale": 1,                               (선택) Play 중 시간 배율
    "skip_console_errors": "<이유>",               (선택) 콘솔 오류 검사를 끈다. 이유를 꼭 적는다. 보고서에 남는다
    "steps": [
      {"id": "G1", "name": "시작 화면", "wait": "<C# bool 식>", "timeout": 20, "capture": "all"},
      {"id": "G2", "name": "한 판 시작", "do": "<C# 문장>", "wait": "<C# bool 식>"},
      {"id": "G3", "name": "점프", "key": "Space"},
      {"id": "G3b", "name": "대원 누르기(가상 마우스)", "device": {"click": [0.5, 0.4]}, "wait": "<C# bool 식>"},
      {"id": "G4", "name": "결과 화면", "wait": "<C# bool 식>", "timeout": 120, "expect": "<C# bool 식>", "capture": true}
    ]
  }

단계 하나는 적힌 것만 이 순서로 한다: do(C# 실행) → key(키 입력) → tap([가로, 세로] 0~1, 왼쪽 아래가 0,0) →
device(Input System 가상 장치 입력 — 아래) → sleep(초) → wait(식이 참이 될 때까지, timeout 초·기본 10) → expect(식이 지금 참인가) →
burst({"count": 2~60, "time_scale": 기본 0.05} — 시간을 늦추고 기본 크기로 이어서 찍는다. 발사체·휘두름처럼 짧은 움직임용) →
capture(true 또는 "all". 찍지 않으려면 키를 뺀다 — false는 형식 오류다).
expect는 capture가 화면 크기를 바꾸기 전에, 시작할 때의 Game 뷰 크기에서 한 번 본다. 화면비마다 달라지는 배치를 판정하려면
그 단계에 "per_size": {"do": "<C# 문장>", "expect": "<C# bool 식>"}를 더한다 — 크기를 바꿀 때마다 do를 돌리고
expect가 참이 되기를 기다린 뒤(PLAYABLE_VIEW_TIMEOUT 초) 찍는다. 참이 되지 않은 크기에서 그 단계가 끊긴다.
단계가 끝날 때마다 콘솔 오류 수를 본다. 늘었으면 그 단계에서 실패한다("allow_errors": true면 넘어간다).
오류 수를 읽지 못한 단계는 보고서 errors_unread에 남는다. 마지막 단계 뒤에도 읽지 못하면 오류 검사를 못 한 것이라
통과로 치지 않는다(종료 코드 4).

C# 식과 문장은 게임이 내놓는 판정용 진입점(.ai/rules/playable-check.md)을 부른다. 화면 좌표를 누르는 tap은
에디터 창이 OS 포커스를 잃으면 UI 버튼을 못 누르므로, 버튼은 do로 누른다.

device — 사람 손의 입력 길(입력 장치 → 게임의 입력 코드)을 지나는 단계. 진입점을 부르지 않고 Input System 가상 장치에
상태를 넣는다. 게임이 받는 입력 종류마다 경로에 한 단계는 이것으로 넣는다(Input System 패키지가 있어야 한다):
  {"device": {"click": [가로, 세로]}}                    마우스 왼쪽 누름·뗌. 0~1, 왼쪽 아래가 0,0. "button": "left|right|middle"
  {"device": {"key": "space"}}                           키 누름·뗌. Input System의 Key 이름(대소문자 무시: space, a, enter, escape)
  {"device": {"touch": [가로, 세로]}}                    손가락 하나 닿음·뗌
좌표를 쓰는 click·touch는 먼저 Game 뷰를 기본 크기(size)로 바꾼다 — 같은 비율이 어느 컴퓨터에서나 같은 것을 누르게.
옮기기 → 누름 → 뗌을 서로 다른 프레임에 넣는다(wasPressedThisFrame이 한 번 켜진다). 눌렸는지는 그 단계의 wait·expect로
본다 — 게임이 그 입력으로 한 일(고른 대원, 열린 화면)을 확인한다. 도구는 누름이 게임 쪽 갱신에 들어갔는지만 지켜본다:
들어가지 않았으면(에디터 갱신이 가져감) 다시 넣고, 세 번 모두 안 들어가면 그때의 창·장치 상태와 함께 그 단계가 끊긴다. 들어갔는데 그 순간 current가
가상 장치가 아니었으면(진짜 마우스가 움직이는 중) 단계 보고의 device_notes에 남는다 — wait가 끊겼을 때 이유에 함께 나온다.
판정 동안에는 입력이 포커스와 상관없이 게임으로 가게 Input System 설정 둘(editorInputBehaviorInPlayMode, backgroundBehavior)을
바꿔 둔다. 넣은 장치는 판정이 끝날 때 지우고, 그 설정과 진짜 장치를 되돌린다. 꺼진 채 남은 진짜 장치가 있으면 보고서 input_devices_off에 남는다
(사람이 플레이하기 전에 볼 것).

판정이 켠 Play는 끝나면 끈다. 이미 Play 중이거나 상태를 확인하지 못하면 판정을 시작하지 않는다.

종료 코드(보고서 result):
  0 pass        경로 전체를 밟았고 콘솔 오류도 확인했다. "한 판이 돈다"는 이것뿐이다
  1 fail        끊긴 단계가 있다(어느 단계에서 끊겼는지 출력)
  2 cannot-run  실행할 수 없음(unity 명령·프로젝트·경로 파일 문제, 에디터 미연결)
  3 partial     --until 단계까지 통과했다. 그 뒤 단계는 밟지 않았다(전체 판정이 아니다)
  4 unverified  단계는 끝까지 갔지만 콘솔 오류 수를 읽지 못해 오류 검사를 못 했다(CLI 응답 문제)
환경 변수: PLAYABLE_UNITY(unity 명령, 기본 unity), PLAYABLE_PLAY_TIMEOUT(Play 진입 대기 초, 기본 120),
          PLAYABLE_VIEW_TIMEOUT(캡처 전 Game 뷰가 새 해상도로 그려지기를 기다리는 초, 기본 10),
          PLAYABLE_FRAME_TIMEOUT(찍은 그림 파일을 기다리는 초, 기본 15).
"""
import json
import os
import re
import shutil
import struct
import subprocess
from contextlib import contextmanager
import tempfile
import sys
import time
from pathlib import Path

UNITY = os.environ.get("PLAYABLE_UNITY", "unity")
PLAY_TIMEOUT = int(os.environ.get("PLAYABLE_PLAY_TIMEOUT", "120"))
POLL = float(os.environ.get("PLAYABLE_POLL", "0.5"))
VIEW_TIMEOUT = float(os.environ.get("PLAYABLE_VIEW_TIMEOUT", "10"))
FRAME_TIMEOUT = float(os.environ.get("PLAYABLE_FRAME_TIMEOUT", "15"))
DEFAULT_SIZES = [[1080, 1920], [1080, 2340], [1080, 2520], [1536, 2048]]  # 9:16, 9:19.5, 9:21, 3:4
STEP_KEYS = {"id", "name", "do", "key", "tap", "device", "sleep", "wait", "timeout", "expect", "capture", "burst", "allow_errors", "per_size"}
ACTIONS = ("do", "key", "tap", "device", "sleep", "wait", "expect", "burst", "capture")
TOP_KEYS = {"schema", "scene", "size", "sizes", "time_scale", "skip_console_errors", "steps"}
EXIT = {"pass": 0, "fail": 1, "partial": 3, "unverified": 4}


# Game 뷰 해상도 바꾸기(캡처 화면비)에 쓰는 C# 조각. GameView는 공개 API가 없어 리플렉션으로 부른다
GAME_VIEW_TYPE = 'System.Type.GetType("UnityEditor.GameView,UnityEditor")'
GAME_VIEW_EXPR = "UnityEngine.Resources.FindObjectsOfTypeAll(" + GAME_VIEW_TYPE + ")"
FLAGS = ("System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public"
         " | System.Reflection.BindingFlags.NonPublic")

# 가상 장치 입력(device 단계)에 쓰는 C# 조각. eval은 using 없이 돌아 이름을 끝까지 적는다
INPUT = "UnityEngine.InputSystem."
LOW = INPUT + "LowLevel."
MAIN_VIEW_SIZE = ("(UnityEngine.Vector2)" + GAME_VIEW_TYPE + ".GetMethod(\"GetSizeOfMainGameView\", "
                  "System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic"
                  " | System.Reflection.BindingFlags.Public).Invoke(null, null)")
DEVICES = {"click": ("Mouse", "PlayableMouse"), "key": ("Keyboard", "PlayableKeyboard"),
           "touch": ("Touchscreen", "PlayableTouchscreen")}
MOUSE_BUTTONS = {"left": "Left", "right": "Right", "middle": "Middle"}
DEVICE_FRAMES = 2  # 상태를 넣은 뒤 게임이 읽도록 넘기는 프레임 수
DEVICE_TRIES = 3   # 누름이 게임 갱신에 들어가지 않았을 때 다시 넣는 횟수(들어가지 않은 누름은 게임이 보지 못했으니 겹치지 않는다)
DOMAIN = "System.AppDomain.CurrentDomain"
# 누름 지켜보기: 게임 쪽 갱신(에디터 갱신이 아닌 것)에서 그 장치의 누름이 켜졌는지, 그때 그 장치가 current였는지 적는다.
# 지켜보는 조각과 본 것은 AppDomain에 둔다(eval마다 새로 컴파일돼도 같은 것을 읽는다)
UNWATCH = (f"var oldWatch = {DOMAIN}.GetData(\"kit.playable.watch\") as System.Action; "
           f"if (oldWatch != null) {{ {INPUT}InputSystem.onAfterUpdate -= oldWatch; }} "
           f"{DOMAIN}.SetData(\"kit.playable.watch\", null); ")
PRESS_SEEN = f"(string){DOMAIN}.GetData(\"kit.playable.press\")"
# 판정 동안 입력을 포커스에 묶지 않는다: Input System 설정 둘을 함께 바꾼다(문서의 조합 — 에디터에서 입력은 늘 게임으로 +
# 포커스 변화 무시. 하나만 바꾸면 게임이 포커스를 잃었을 때 가상 장치의 입력이 버려진다). 원래 값은 SessionState에 두어,
# 판정이 중간에 죽어도 다음 판정이 끝날 때 되돌린다.
# 실제 에디터에서 본 것: Application.isFocused가 False인 동안(에디터가 뒤에 있고 Game 창이 아닌 창이 앞) 누름이 세 번 모두
# 게임 쪽 갱신에 들어가지 않았다. Game 창을 앞으로 올리는 것만으로는 늘 돌아오지 않았다
SETTINGS = f"{INPUT}InputSystem.settings"
SAVED = '"kit.playable.input_settings"'
ROUTE_TO_GAME = (
    f"if (UnityEditor.SessionState.GetInt({SAVED}, -1) < 0) {{ UnityEditor.SessionState.SetInt({SAVED}, "
    f"(int){SETTINGS}.editorInputBehaviorInPlayMode * 16 + (int){SETTINGS}.backgroundBehavior); }} "
    f"{SETTINGS}.editorInputBehaviorInPlayMode = {INPUT}InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; "
    f"{SETTINGS}.backgroundBehavior = {INPUT}InputSettings.BackgroundBehavior.IgnoreFocus;")
RESTORE_BEHAVIOR = (
    f"var savedInput = UnityEditor.SessionState.GetInt({SAVED}, -1); "
    f"if (savedInput >= 0) {{ {SETTINGS}.editorInputBehaviorInPlayMode = ({INPUT}InputSettings.EditorInputBehaviorInPlayMode)(savedInput / 16); "
    f"{SETTINGS}.backgroundBehavior = ({INPUT}InputSettings.BackgroundBehavior)(savedInput % 16); "
    f"UnityEditor.SessionState.EraseInt({SAVED}); }} ")
# 누름이 끝내 들어가지 않았을 때 이유에 붙이는 것: 에디터가 앞에 있는가, 어느 창이 앞인가, 가상 장치가 켜져 있는가
INPUT_STATE = (
    '"에디터 앱 앞=" + UnityEditorInternal.InternalEditorUtility.isApplicationActive'
    ' + ", Application.isFocused=" + UnityEngine.Application.isFocused'
    ' + ", 앞 창=" + (UnityEditor.EditorWindow.focusedWindow == null ? "없음" : UnityEditor.EditorWindow.focusedWindow.GetType().Name)'
    ' + ", 가상 장치=" + string.Join("·", System.Linq.Enumerable.Select(System.Linq.Enumerable.Where('
    f'{INPUT}InputSystem.devices, d => d.name.StartsWith("Playable")), d => d.name + (d.enabled ? "(켜짐)" : "(꺼짐)")))')


class CannotRun(Exception):
    """판정을 돌릴 수 없다(게임 탓이 아니다)."""


def is_size(v):
    return (isinstance(v, list) and len(v) == 2
            and all(isinstance(n, int) and not isinstance(n, bool) and 0 < n <= 4096 for n in v))


def is_number(v):
    return isinstance(v, (int, float)) and not isinstance(v, bool)


def check_route(route):
    """경로 파일의 형식 문제 목록. 비어 있으면 통과."""
    if not isinstance(route, dict):
        return ["최상위가 객체가 아니다"]
    problems = [f"모르는 키: {k}" for k in sorted(set(route) - TOP_KEYS)]
    if route.get("schema") != 1:
        problems.append("schema가 1이 아니다")
    if "scene" in route and not (isinstance(route["scene"], str) and route["scene"].endswith(".unity")):
        problems.append("scene은 .unity로 끝나는 경로여야 한다")
    if "size" in route and not is_size(route["size"]):
        problems.append("size는 [가로, 세로](1~4096 정수)여야 한다")
    if "sizes" in route and not (isinstance(route["sizes"], list) and route["sizes"]
                                 and all(is_size(s) for s in route["sizes"])):
        problems.append("sizes는 [가로, 세로]의 목록이어야 한다")
    if "time_scale" in route and not (is_number(route["time_scale"]) and 0 < route["time_scale"] <= 100):
        problems.append("time_scale은 0보다 크고 100 이하인 수여야 한다")
    if "skip_console_errors" in route and not (isinstance(route["skip_console_errors"], str)
                                               and route["skip_console_errors"].strip()):
        problems.append("skip_console_errors는 끄는 이유를 적은 문자열이어야 한다")
    steps = route.get("steps")
    if not isinstance(steps, list) or not steps:
        return problems + ["steps가 비어 있다"]
    ids = []
    for i, step in enumerate(steps, 1):
        if not isinstance(step, dict):
            problems.append(f"{i}번째 단계가 객체가 아니다")
            continue
        sid = step.get("id")
        label = sid if isinstance(sid, str) and sid else f"{i}번째 단계"
        if not (isinstance(sid, str) and re.fullmatch(r"[A-Za-z][A-Za-z0-9_-]*", sid)):
            problems.append(f"{label}: id가 없거나 모양이 틀리다(예: G1)")
        else:
            ids.append(sid)
        if not (isinstance(step.get("name"), str) and step["name"].strip()):
            problems.append(f"{label}: name이 없다")
        problems += [f"{label}: 모르는 키 {k}" for k in sorted(set(step) - STEP_KEYS)]
        if not any(k in step for k in ACTIONS):
            problems.append(f"{label}: 하는 일이 없다({', '.join(ACTIONS)} 중 하나 이상)")
        for k in ("do", "key", "wait", "expect"):
            if k in step and not (isinstance(step[k], str) and step[k].strip()):
                problems.append(f"{label}: {k}는 비어 있지 않은 문자열이어야 한다")
        if "tap" in step and not (isinstance(step["tap"], list) and len(step["tap"]) == 2
                                  and all(is_number(n) and 0 <= n <= 1 for n in step["tap"])):
            problems.append(f"{label}: tap은 [가로, 세로](0~1)여야 한다")
        if "device" in step:
            problems += [f"{label}: {p}" for p in check_device(step["device"])]
        for k in ("sleep", "timeout"):
            if k in step and not (is_number(step[k]) and 0 < step[k] <= 3600):
                problems.append(f"{label}: {k}는 0보다 크고 3600 이하인 초여야 한다")
        if "timeout" in step and "wait" not in step:
            problems.append(f"{label}: timeout은 wait와 함께 쓴다")
        if "capture" in step and step["capture"] not in (True, "all"):
            problems.append(f"{label}: capture는 true 또는 \"all\"이다")
        if "per_size" in step:
            per = step["per_size"]
            if ("capture" not in step or not isinstance(per, dict) or set(per) != {"do", "expect"}
                    or not all(isinstance(v, str) and v.strip() for v in per.values())):
                problems.append(f"{label}: per_size는 capture와 함께 쓰고 비어 있지 않은 do·expect가 필요하다")
        if "burst" in step:
            burst = step["burst"]
            if not (isinstance(burst, dict) and set(burst) <= {"count", "time_scale"}
                    and isinstance(burst.get("count"), int) and not isinstance(burst.get("count"), bool)
                    and 2 <= burst["count"] <= 60
                    and ("time_scale" not in burst or (is_number(burst["time_scale"]) and 0 < burst["time_scale"] <= 1))):
                problems.append(f"{label}: burst는 {{\"count\": 2~60, \"time_scale\": 0 초과 1 이하(기본 0.05)}}다")
        if "allow_errors" in step and not isinstance(step["allow_errors"], bool):
            problems.append(f"{label}: allow_errors는 true/false다")
    for dup in sorted({i for i in ids if ids.count(i) > 1}):
        problems.append(f"{dup}: id가 두 번 나온다")
    if not any(isinstance(s, dict) and ("wait" in s or "expect" in s) for s in steps):
        problems.append("확인(wait·expect)이 하나도 없다. 입력만 넣고 끝나는 경로는 판정이 아니다")
    return problems


def is_point(v):
    return isinstance(v, list) and len(v) == 2 and all(is_number(n) and 0 <= n <= 1 for n in v)


def check_device(dev):
    """device 단계의 형식 문제 목록."""
    if not isinstance(dev, dict):
        return ["device는 {\"click\": [가로, 세로]} · {\"key\": \"space\"} · {\"touch\": [가로, 세로]} 중 하나다"]
    kinds = [k for k in DEVICES if k in dev]
    if len(kinds) != 1:
        return ["device에는 click·key·touch 중 하나만 적는다"]
    kind = kinds[0]
    problems = [f"device의 모르는 키 {k}" for k in sorted(set(dev) - {kind} - ({"button"} if kind == "click" else set()))]
    if kind == "key":
        if not (isinstance(dev["key"], str) and re.fullmatch(r"[A-Za-z][A-Za-z0-9]*", dev["key"])):
            problems.append("device.key는 Input System의 Key 이름이다(예: space, a, enter)")
    elif not is_point(dev[kind]):
        problems.append(f"device.{kind}는 [가로, 세로](0~1)여야 한다")
    if "button" in dev and (not isinstance(dev["button"], str) or dev["button"] not in MOUSE_BUTTONS):
        problems.append("device.button은 left·right·middle이다")
    return problems


def device_code(dev, phase):
    """가상 장치에 상태 하나를 넣는 C# 문장. phase: move(마우스만) · down · up."""
    kind = next(k for k in DEVICES if k in dev)
    layout, name = DEVICES[kind]
    # Game 창이 에디터 안에서 앞에 있지 않으면(Scene 탭을 누른 뒤) Input System이 가상 장치의 입력도 에디터 쪽 갱신으로 보낸다.
    # 실제 에디터에서 확인: Scene 창이 앞일 때 키 누름 6건이 전부 에디터 갱신으로 갔다. 넣기 직전에 Game 창을 앞으로 올린다
    # 그래도 게임이 포커스를 잃은 채면(Application.isFocused == false — 에디터가 뒤에 있을 때 창 포커스가 늘 전해지지는 않았다)
    # EventSystem이 입력을 통째로 건너뛰어 uGUI 버튼이 눌리지 않는다. Game 창이 포커스를 받을 때 에디터가 부르는 것을 직접 부른다
    get = (f"UnityEditor.EditorWindow.FocusWindowIfItsOpen({GAME_VIEW_TYPE}); "
           "if (!UnityEngine.Application.isFocused) { var gameFocus = typeof(UnityEditorInternal.InternalEditorUtility).GetMethod("
           "\"OnGameViewFocus\", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public"
           " | System.Reflection.BindingFlags.NonPublic); if (gameFocus != null) { gameFocus.Invoke(null, new object[] { true }); } } "
           f"var device = {INPUT}InputSystem.GetDevice({cs_string(name)}) as {INPUT}{layout}"
           f" ?? {INPUT}InputSystem.AddDevice<{INPUT}{layout}>({cs_string(name)}); "
           f"if (!device.enabled) {{ {INPUT}InputSystem.EnableDevice(device); }} ")
    queue = f"{INPUT}InputSystem.QueueStateEvent(device, "
    if kind == "key":
        key = f"({INPUT}Key)System.Enum.Parse(typeof({INPUT}Key), {cs_string(dev['key'])}, true)"
        if phase != "down":
            return get + queue + f"new {LOW}KeyboardState());"
        return get + watch_code(f"device[{key}]", layout) + queue + f"new {LOW}KeyboardState({key}));"
    x, y = (repr(float(n)) + "f" for n in dev[kind])
    point = f"var size = {MAIN_VIEW_SIZE}; var point = new UnityEngine.Vector2(size.x * {x}, size.y * {y}); "
    watch = ""
    if kind == "click":
        state = f"new {LOW}MouseState {{ position = point }}"
        if phase == "down":
            button = MOUSE_BUTTONS[dev.get("button", "left")]
            state += f".WithButton({LOW}MouseButton.{button})"
            watch = watch_code(f"device.{button.lower()}Button", layout)
    else:
        touch_phase = "Began" if phase == "down" else "Ended"
        state = f"new {LOW}TouchState {{ touchId = 1, phase = {INPUT}TouchPhase.{touch_phase}, position = point }}"
        if phase == "down":
            watch = watch_code("device.primaryTouch.press", layout)
    return point + get + watch + queue + state + ");"


def watch_code(control, layout):
    """누름을 넣기 전에 거는 조각: 게임 쪽 갱신에서 control의 누름이 켜지면 seen(그 장치가 current가 아니면 seen-not-current)."""
    return (UNWATCH + f"{DOMAIN}.SetData(\"kit.playable.press\", \"pending\"); "
            "System.Action watch = null; watch = () => { "
            f"if ({LOW}InputState.currentUpdateType == {LOW}InputUpdateType.Editor || !{control}.wasPressedThisFrame) {{ return; }} "
            f"{DOMAIN}.SetData(\"kit.playable.press\", {INPUT}{layout}.current == device ? \"seen\" : \"seen-not-current\"); "
            f"{INPUT}InputSystem.onAfterUpdate -= watch; {DOMAIN}.SetData(\"kit.playable.watch\", null); }}; "
            f"{INPUT}InputSystem.onAfterUpdate += watch; {DOMAIN}.SetData(\"kit.playable.watch\", watch); ")


# 넣은 가상 장치를 지우고 진짜 장치를 다시 current로 올린다. 꺼진 채 남은 진짜 장치 이름을 쉼표로 돌려준다
RELEASE_DEVICES = (
    UNWATCH + RESTORE_BEHAVIOR +
    "foreach (var name in new[] { " + ", ".join('"' + n + '"' for _, n in DEVICES.values()) + " }) { "
    f"var added = {INPUT}InputSystem.GetDevice(name); if (added != null) {{ {INPUT}InputSystem.RemoveDevice(added); }} }} "
    "var off = new System.Collections.Generic.List<string>(); "
    f"foreach (var real in {INPUT}InputSystem.devices) {{ if (!real.native) {{ continue; }} "
    "if (real.enabled) { real.MakeCurrent(); } "
    f"else if (real is {INPUT}Pointer || real is {INPUT}Keyboard) {{ off.Add(real.displayName ?? real.name); }} }} "
    'return string.Join(", ", off);')


def unity(*args, timeout=60):
    """(종료 코드, 출력). CLI가 스스로 끝나지 않으면 124."""
    try:
        r = subprocess.run([UNITY, "--json", "--non-interactive", "--no-banner", *args],
                           capture_output=True, text=True, timeout=timeout)
    except subprocess.TimeoutExpired:
        return 124, f"unity {' '.join(args[:3])} 명령이 {timeout}초 안에 끝나지 않았다"
    return r.returncode, (r.stdout + r.stderr).strip()


def tail(text, n=8):
    return "\n".join(str(text).splitlines()[-n:])


def command_result(out):
    """unity --json command 응답에서 명령 결과(data.result) 사전. 못 읽으면 None.

    Unity CLI 1.0.0-beta.17은 응답 전체를 여러 줄 JSON 봉투({"success", "data": {"result": …}})로 낸다.
    봉투가 아니면(예전 형식) 마지막 줄의 JSON을 결과로 본다. 사전이 아닌 값(true, 목록)은 {"result": 값}으로 싼다."""
    try:
        doc = json.loads(out)
    except ValueError:
        try:
            doc = json.loads(str(out).splitlines()[-1])
        except (ValueError, IndexError):
            return None
        return doc if isinstance(doc, dict) else {"result": doc}
    if isinstance(doc, dict) and isinstance(doc.get("data"), dict) and "result" in doc["data"]:
        return doc["data"]["result"] if isinstance(doc["data"]["result"], dict) else {"result": doc["data"]["result"]}
    return doc if isinstance(doc, dict) else {"result": doc}


class Editor:
    def __init__(self, project):
        self.project = project
        self.routed_to_game = False  # device 단계를 위해 Input System의 에디터 보내기 설정을 바꿨는가(끝날 때 되돌린다)
        self.device_notes = []  # device 단계에서 본 것(다시 넣음, current가 아니었음). 단계 보고에 옮긴다

    def command(self, group, name, *args, timeout=60):
        return unity("command", group, name, "--project-path", self.project, *args, timeout=timeout)

    def eval(self, code, timeout=60):
        return self.command("script", "eval", "--code", code, "--result-only", "--timeout", str(int(timeout)), timeout=timeout + 30)

    def value(self, expr):
        """식의 값을 JSON으로. 못 얻으면 (None, 출력)."""
        rc, out = self.eval(f"return ({expr});")
        if rc:
            return None, out
        result = command_result(out)
        if result is None or "result" not in result:
            return None, out
        return result["result"], out

    def state(self):
        rc, out = unity("status", "--project-path", self.project, timeout=30)
        try:
            instances = (json.loads(out).get("data") or {}).get("instances") or []
        except ValueError:
            instances = []
        if instances:
            return instances[0].get("state")
        # 프로세스 목록이 제한된 호스트에서는 프로젝트의 Pipeline 연결로 직접 확인한다.
        rc, out = self.command("editor", "status", timeout=30)
        status = command_result(out) or {}
        if rc == 0 and status.get("projectPath") == self.project:
            return status.get("status")
        return None

    def errors(self):
        """콘솔 오류 수. 읽지 못하면 None."""
        rc, out = self.command("console", "status", timeout=30)
        try:
            return int((command_result(out).get("groundTruth") or {})["consoleErrors"])
        except (ValueError, KeyError, TypeError, AttributeError):
            return None

    def error_lines(self):
        rc, out = self.command("console", "get", "--level", "error", "--tail", "5", timeout=30)
        try:
            return [str(e.get("message") or e)[:300] for e in command_result(out).get("entries") or []]
        except (ValueError, AttributeError):
            return [tail(out, 5)]

    def wait_playing(self, want, timeout):
        end = time.monotonic() + timeout
        while time.monotonic() < end:
            v, _ = self.value("UnityEngine.Application.isPlaying")
            if v is want:
                return True
            time.sleep(POLL)
        return False

    def wait_frames(self, count):
        """게임 프레임이 count번 넘어가기를 기다린다. Play가 멈춰 있으면(포커스 없는 에디터) False."""
        start, _ = self.value("UnityEngine.Time.frameCount")
        if not isinstance(start, int):
            return False
        end = time.monotonic() + VIEW_TIMEOUT
        while time.monotonic() < end:
            now, _ = self.value("UnityEngine.Time.frameCount")
            if isinstance(now, int) and now >= start + count:
                return True
            time.sleep(min(POLL, 0.1))
        return False

    def device_input(self, dev, size):
        """가상 장치로 누름·뗌을 넣는다. 못 넣으면 (False, 이유)."""
        if "key" not in dev:
            # 좌표는 화면 비율이라 Game 뷰가 경로의 기본 크기일 때만 같은 것을 누른다(Free Aspect면 컴퓨터마다 다르다)
            ok, reason = self.set_game_view_resolution(size)
            if not ok:
                return False, "device 입력 전에 Game 뷰를 기본 크기로 바꾸지 못했다:\n" + reason
        if not self.routed_to_game:
            rc, out = self.eval(ROUTE_TO_GAME)
            if rc:
                hint = ("\nInput System 패키지(com.unity.inputsystem)가 없는 프로젝트에서는 device 단계를 쓸 수 없다"
                        if "InputSystem" in out and ("CS0234" in out or "CS0246" in out or "does not exist" in out) else "")
                return False, "device 입력 준비 실패:\n" + tail(out) + hint
            self.routed_to_game = True
        phases = ("move", "down", "up") if "click" in dev else ("down", "up")
        seen = None
        for attempt in range(1, DEVICE_TRIES + 1):
            for phase in phases:
                rc, out = self.eval(device_code(dev, phase))
                if rc:
                    return False, f"device 입력 실패({phase}):\n" + tail(out)
                if not self.wait_frames(DEVICE_FRAMES):
                    return False, f"device 입력 뒤 게임 프레임이 넘어가지 않았다({phase}). Play가 멈춰 있다"
                if phase == "down":
                    seen, _ = self.value(PRESS_SEEN)
            if seen != "pending":
                break
            self.device_notes.append(f"누름이 게임 갱신에 들어가지 않아 다시 넣었다({attempt}번째)")
        if seen == "pending":
            state, _ = self.value(INPUT_STATE)
            return False, (f"가상 장치의 누름이 {DEVICE_TRIES}번 모두 게임 쪽 갱신에 들어가지 않았다(에디터 쪽 갱신이 가져갔거나 "
                           f"장치가 꺼졌다). 그때 상태: {state if isinstance(state, str) else '읽지 못함'}")
        if seen == "seen-not-current":
            # 누름은 들어갔지만 그 순간 current는 다른 장치였다(진짜 마우스가 움직이는 중). Mouse.current를 읽는 게임은 놓친다
            self.device_notes.append("누름은 게임 갱신에 들어갔지만 그 순간 current 장치는 가상 장치가 아니었다"
                                     "(진짜 장치가 움직이는 중). <장치>.current를 읽는 게임 코드는 이 누름을 보지 못한다")
        elif seen != "seen":
            self.device_notes.append("누름이 게임 갱신에 들어갔는지 읽지 못했다")
        return True, ""

    def release_devices(self):
        """넣은 가상 장치를 지운다. 꺼진 채 남은 진짜 장치 이름 목록(읽지 못하면 None)."""
        rc, out = self.eval(RELEASE_DEVICES)
        result = command_result(out) if not rc else None
        if result is None or not isinstance(result.get("result"), str):
            return None
        return [n for n in result["result"].split(", ") if n]

    def game_view_size_indexes(self):
        """Game 뷰마다 지금 해상도 칸 번호(되돌리기용). 창이 여럿일 수 있고 어느 창이 Play를 그리는지 알 수 없어 모두 다룬다."""
        v, _ = self.value("System.Array.ConvertAll(" + GAME_VIEW_EXPR + ", view => (int)" + GAME_VIEW_TYPE
                          + ".GetProperty(\"selectedSizeIndex\", " + FLAGS + ").GetValue(view))")
        return v if isinstance(v, list) and all(isinstance(i, int) for i in v) else None

    def set_game_view_size_indexes(self, indexes):
        self.eval("var views = " + GAME_VIEW_EXPR + "; var indexes = new int[] { " + ", ".join(str(int(i)) for i in indexes)
                  + " }; for (var i = 0; i < views.Length && i < indexes.Length; i++) { " + GAME_VIEW_TYPE
                  + ".GetProperty(\"selectedSizeIndex\", " + FLAGS + ").SetValue(views[i], indexes[i]); }")

    def set_game_view_resolution(self, size):
        """모든 Game 뷰를 고정 해상도로 바꾸고 Play 화면이 그 크기로 그려질 때까지 기다린다. 못 바꾸면 (False, 이유)."""
        w, h = int(size[0]), int(size[1])
        rc, out = self.eval("var views = " + GAME_VIEW_EXPR + "; if (views.Length == 0) { throw new System.Exception(\"Game 뷰가 없다\"); } "
                            # 다른 탭(Scene 등)에 가려진 Game 뷰는 새 해상도로 그려지지 않는다. 먼저 앞으로 올린다
                            + "UnityEditor.EditorWindow.FocusWindowIfItsOpen(" + GAME_VIEW_TYPE + "); "
                            + "foreach (var view in views) { " + GAME_VIEW_TYPE + ".GetMethod(\"SetCustomResolution\", " + FLAGS
                            + f").Invoke(view, new object[] {{ new UnityEngine.Vector2({w}, {h}), \"playable\" }}); }}")
        if rc:
            return False, tail(out)
        # 명령은 Play 루프 밖에서 돌아 UnityEngine.Screen이 편집기 창 크기를 낸다. 주 Game 뷰 크기와 그린 프레임 수로 본다
        start_frame, _ = self.value("UnityEngine.Time.frameCount")
        end = time.monotonic() + VIEW_TIMEOUT
        while time.monotonic() < end:
            v, out = self.value("(UnityEngine.Vector2)" + GAME_VIEW_TYPE + ".GetMethod(\"GetSizeOfMainGameView\", "
                                + "System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic"
                                + f" | System.Reflection.BindingFlags.Public).Invoke(null, null) == new UnityEngine.Vector2({w}, {h})"
                                + f" && UnityEngine.Time.frameCount >= {int(start_frame or 0) + 2}")
            if v is True:
                return True, ""
            time.sleep(POLL)
        return False, f"Game 뷰가 {w}x{h}로 그려지지 않았다:\n" + tail(out, 3)

    def capture(self, path, size):
        """Game 뷰의 해상도를 바꾼 뒤 해당 크기로 실제 그린 PNG를 돌려준다."""
        ok, reason = self.set_game_view_resolution(size)
        if not ok:
            return 1, reason
        return self.capture_frame(path, size)

    def capture_frame(self, path, size):
        """렌더링이 끝난 프레임을 받아 이전 프레임이나 쓰는 중인 PNG가 증거로 남지 않게 한다."""
        path = Path(path).resolve()
        with tempfile.TemporaryDirectory(dir=path.parent) as folder:
            image = Path(folder) / "frame.png"
            rc, msg = self.eval("UnityEngine.ScreenCapture.CaptureScreenshot(" + cs_string(str(image)) + ");")
            if rc:
                return rc, msg
            deadline = time.monotonic() + FRAME_TIMEOUT
            while time.monotonic() < deadline:
                if image.is_file():
                    data = image.read_bytes()
                    if data.endswith(bytes.fromhex("49454e44ae426082")) and struct.unpack(">II", data[16:24]) == tuple(size):
                        image.replace(path)
                        return 0, ""
                time.sleep(.1)
        return 1, f"새 {size[0]}×{size[1]} PNG 프레임을 받지 못했다: {path}"


def cs_string(text):
    return '"' + text.replace("\\", "\\\\").replace('"', '\\"') + '"'


def run_step(ed, step, route, out_dir, index):
    """(통과 여부, 이유, 캡처 경로들)"""
    shots = []
    if not ed.routed_to_game and any(call in step.get("do", "") for call in (
            "PlayableProbe.StartDeviceDrag(", "PlayableProbe.BeginBagMouse(")):
        rc, out = ed.eval(ROUTE_TO_GAME)
        if rc:
            return False, "가상 드래그 입력 준비 실패:\n" + tail(out), shots
        ed.routed_to_game = True
    if "do" in step:
        rc, out = ed.eval(step["do"])
        if rc:
            return False, "do 실행 실패:\n" + tail(out), shots
    if "key" in step:
        rc, out = ed.command("runtime", "simulate_key", "--key", step["key"])
        if rc:
            return False, "key 입력 실패:\n" + tail(out), shots
    if "tap" in step:
        size, out = ed.value('new int[] { UnityEngine.Screen.width, UnityEngine.Screen.height }')
        if not (isinstance(size, list) and len(size) == 2):
            return False, "화면 크기를 읽지 못했다:\n" + tail(out), shots
        x, y = int(step["tap"][0] * size[0]), int(step["tap"][1] * size[1])
        rc, out = ed.command("runtime", "simulate_pointer", "--x", str(x), "--y", str(y))
        if rc:
            return False, "tap 입력 실패:\n" + tail(out), shots
    if "device" in step:
        ok, reason = ed.device_input(step["device"], route.get("size", DEFAULT_SIZES[0]))
        if not ok:
            return False, reason, shots
    if "sleep" in step:
        time.sleep(step["sleep"])
    if "wait" in step:
        limit = step.get("timeout", 10)
        end = time.monotonic() + limit
        last = ""
        while True:
            v, last = ed.value(step["wait"])
            if v is True:
                break
            if isinstance(v, str) and v:
                return False, v, shots
            if time.monotonic() >= end:
                return False, f"wait가 {limit}초 안에 참이 되지 않았다: {step['wait']}\n마지막 응답: {tail(last, 3)}", shots
            time.sleep(POLL)
    if "expect" in step:
        v, out = ed.value(step["expect"])
        if v is not True:
            return False, f"expect가 참이 아니다: {step['expect']}\n응답: {tail(out, 3)}", shots
    if "burst" in step:
        # 0.2~0.6초짜리 움직임(발사체, 휘두름)은 한 장으로 판정하지 못한다. 시간을 늦추고 이어서 찍는다
        w, h = route.get("size", DEFAULT_SIZES[0])
        ed.command("runtime", "set_time_scale", "--scale", str(step["burst"].get("time_scale", 0.05)))
        try:
            for k in range(1, step["burst"]["count"] + 1):
                path = out_dir / f"{index:02d}-{step['id']}-burst{k:02d}-{w}x{h}.png"
                rc, out = ed.capture(path, (w, h))
                if rc or not path.exists():
                    return False, f"연속 캡처 실패({k}번째):\n" + tail(out), shots
                shots.append(str(path))
        finally:
            ed.command("runtime", "set_time_scale", "--scale", str(route.get("time_scale", 1)))
    if "capture" in step:
        sizes = route.get("sizes", DEFAULT_SIZES) if step["capture"] == "all" else [route.get("size", DEFAULT_SIZES[0])]
        for w, h in sizes:
            path = out_dir / f"{index:02d}-{step['id']}-{w}x{h}.png"
            if "per_size" in step:
                # 화면비마다 달라지는 배치: 그 크기로 바꾼 뒤 do를 돌리고 expect가 참이 된 화면을 찍는다
                ok, reason = ed.set_game_view_resolution((w, h))
                if not ok:
                    return False, f"캡처 실패({w}x{h}):\n{reason}", shots
                rc, out = ed.eval(step["per_size"]["do"])
                if rc:
                    return False, f"{w}x{h} per_size.do 실패:\n" + tail(out), shots
                if not ed.wait_frames(2):
                    return False, f"{w}x{h}: 두 프레임 대기 실패", shots
                end = time.monotonic() + VIEW_TIMEOUT
                while ed.value(step["per_size"]["expect"])[0] is not True:
                    if time.monotonic() >= end:
                        return False, f"{w}x{h}에서 per_size.expect가 참이 아니다: {step['per_size']['expect']}", shots
                    time.sleep(POLL)
                rc, out = ed.capture_frame(path, (w, h))
            else:
                rc, out = ed.capture(path, (w, h))
            if rc or not path.exists():
                return False, f"캡처 실패({w}x{h}):\n" + tail(out), shots
            shots.append(str(path))
    return True, "", shots


def run_in_background(ed, on, report):
    """Run In Background 덮어쓰기를 켜고 끈다. 값 이름이 CLI 판마다 다르다(1.0.1은 --enabled, 그 전은 --enable).
    둘 다 거절되면 보고서에 남긴다 — 포커스 없는 에디터에서 Play 프레임이 멈춘 원인을 찾을 때 본다."""
    out = ""
    for flag in ("--enabled", "--enable"):
        rc, out = ed.command("editor.playmode", "set_run_in_background", flag, "true" if on else "false")
        if not rc and "has no parameter" not in out:
            return
    report["run_in_background"] = f"{'켜지' if on else '끄지'} 못했다: " + tail(out, 2)


@contextmanager
def temporary_save(ed):
    key = cs_string("Playable.SaveDir")

    def set_directory(path):
        operation = (f"UnityEditor.SessionState.SetString({key}, {cs_string(path)})" if path
                     else f"UnityEditor.SessionState.EraseString({key})")
        rc, output = ed.eval(operation + f'; return UnityEditor.SessionState.GetString({key}, "");')
        result = command_result(output) or {}
        if rc or result.get("result") != path:
            raise CannotRun("판정 저장 폴더 설정 또는 해제 실패: " + tail(output))

    with tempfile.TemporaryDirectory(prefix="deadsurvivor-playable-") as directory:
        try:
            set_directory("")
            set_directory(directory)
            yield
        finally:
            set_directory("")


def run(project, route, out_dir, until=None):
    """report 사전을 돌려준다. 돌릴 수 없으면 CannotRun."""
    if not shutil.which(UNITY):
        raise CannotRun(f"unity 명령이 없다 ({UNITY})")
    ed = Editor(project)
    st = ed.state()
    if st != "ready":
        raise CannotRun(f"에디터가 준비되지 않았다(상태: {st or '연결 없음'}). tools/editor_ready.py로 먼저 연다")
    if out_dir.exists():
        shutil.rmtree(out_dir)
    out_dir.mkdir(parents=True)

    report = {"schema": 1, "project": project, "started": time.strftime("%Y-%m-%dT%H:%M:%S%z"),
              "result": "fail", "broke_at": None, "reason": "", "steps": []}
    skip_errors = route.get("skip_console_errors")
    if skip_errors:
        report["console_errors"] = f"검사 안 함(경로 파일): {skip_errors}"
    unread = []  # 콘솔 오류 수를 읽지 못한 때(단계 id). 뒤에서 읽히면 그 사이 오류는 그 단계에서 잡힌다
    began = time.monotonic()
    playing, _ = ed.value("UnityEngine.Application.isPlaying")
    if playing is not False:
        raise CannotRun("에디터가 Play 중이거나 Play 상태를 확인하지 못했다")
    with temporary_save(ed):
        return run_in_editor(ed, route, out_dir, until, report, began, skip_errors, unread)


def run_in_editor(ed, route, out_dir, until, report, began, skip_errors, unread):
    original_size_indexes = None
    try:
        original_size_indexes = ed.game_view_size_indexes()
        # 포커스가 없는 에디터는 Run In Background가 꺼져 있으면 Play 프레임이 멈춘다. CLI의 덮어쓰기를 켜고,
        # 끝나면 false(덮어쓰기를 멈추고 프로젝트 자체 값으로 되돌린다, CLI 설명)로 끈다
        run_in_background(ed, True, report)
        if route.get("scene"):
            rc, out = ed.eval("UnityEditor.SceneManagement.EditorSceneManager.OpenScene("
                              + cs_string(route["scene"]) + ");")
            if rc:
                raise CannotRun(f"씬을 열지 못했다({route['scene']}):\n" + tail(out))
        ed.command("console", "clear")
        rc, out = ed.command("editor.playmode", "start", timeout=PLAY_TIMEOUT)
        if rc or not ed.wait_playing(True, PLAY_TIMEOUT):
            report.update(broke_at="(Play 진입)", reason="Play에 들어가지 못했다:\n" + tail(out))
            return report
        if route.get("time_scale", 1) != 1:
            ed.command("runtime", "set_time_scale", "--scale", str(route["time_scale"]))
        seen = None if skip_errors else ed.errors()
        if seen is None and not skip_errors:
            unread.append("(Play 진입)")
        if seen and not ed.error_lines():
            # 오류 수는 있는데 오류 줄이 없다: CLI가 내는 수는 조금 전에 잰 값이라 지우기 전의 수가 남아 있을 수 있다
            # (실제 에디터에서 한 번 봤다 — 줄은 0개, 잠시 뒤 수도 0). 한 번 다시 읽고, 그때도 남아 있으면 실패다
            time.sleep(min(1, POLL * 2))
            report["entry_errors_reread"] = seen
            reread = ed.errors()
            if reread is None:
                report.update(broke_at="(Play 진입)", reason=f"Play 진입 시 콘솔 오류 {seen}건, 오류 수 재확인 실패")
                return report
            seen = reread
        if seen:
            report.update(broke_at="(Play 진입)", reason="Play에 들어가자마자 콘솔 오류:\n" + "\n".join(ed.error_lines()))
            return report
        seen = seen or 0
        last_read = not unread

        for index, step in enumerate(route["steps"], 1):
            t0 = time.monotonic()
            ok, reason, shots = run_step(ed, step, route, out_dir, index)
            now = None if skip_errors else ed.errors()
            if now is None and not skip_errors:
                unread.append(step["id"])
            if ok and now is not None and now > seen and not step.get("allow_errors"):
                ok, reason = False, "콘솔 오류가 늘었다:\n" + "\n".join(ed.error_lines())
            seen = now if now is not None else seen
            last_read = now is not None
            notes, ed.device_notes = ed.device_notes, []
            if notes and not ok:
                reason += "\ndevice: " + " / ".join(notes)
            report["steps"].append({"id": step["id"], "name": step["name"], "result": "pass" if ok else "fail",
                                    "seconds": round(time.monotonic() - t0, 1), "captures": shots,
                                    **({"reason": reason} if reason else {}), **({"device_notes": notes} if notes else {})})
            if not ok:
                shot = out_dir / f"{index:02d}-{step['id']}-fail.png"
                size = route.get("size", DEFAULT_SIZES[0])
                if not ed.capture(shot, size)[0] and shot.exists():
                    report["steps"][-1]["captures"].append(str(shot))
                report.update(broke_at=step["id"], reason=reason)
                return report
            if until and step["id"] == until:
                report["partial_until"] = until
                break
        if unread:
            report["errors_unread"] = unread
        if not skip_errors and not last_read:
            # 마지막 단계 뒤 오류 수를 다시 한 번 읽어 본다. 그래도 못 읽으면 오류 검사를 못 한 실행이다
            now = ed.errors()
            if now is not None and now > seen and not route["steps"][len(report["steps"]) - 1].get("allow_errors"):
                report["steps"][-1].update(result="fail", reason="콘솔 오류가 늘었다:\n" + "\n".join(ed.error_lines()))
                report.update(broke_at=report["steps"][-1]["id"], reason=report["steps"][-1]["reason"])
                return report
            if now is None:
                report.update(result="unverified",
                              reason="콘솔 오류 수를 읽지 못했다(unity command console status 응답). 오류 검사를 못 한 실행이다")
                return report
        report["result"] = "partial" if report.get("partial_until") else "pass"
        return report
    finally:
        if ed.routed_to_game or any("device" in s for s in route["steps"]):
            # 사람이 이어서 플레이할 수 있게: 가상 장치를 지우고, 꺼진 채 남은 진짜 마우스·키보드를 보고서에 남긴다
            off = ed.release_devices()
            if off is None:
                report["input_devices_off"] = "확인 못 함(가상 장치 정리 응답을 읽지 못했다)"
            elif off:
                report["input_devices_off"] = off
        ed.command("editor.playmode", "stop")
        ed.wait_playing(False, 30)
        run_in_background(ed, False, report)
        if original_size_indexes:
            ed.set_game_view_size_indexes(original_size_indexes)
        report["seconds"] = round(time.monotonic() - began, 1)


def capture_route(route, all_sizes):
    if all_sizes:
        return route
    return dict(route, steps=[dict(s, capture=True) if s.get("capture") == "all" else s for s in route["steps"]])


def self_test():
    """응답 읽기 자체 시험(에디터 없이). 실패하면 AssertionError."""
    envelope = lambda result: json.dumps({"success": True, "command": "command",
                                          "data": {"command": "x", "result": result}}, indent=2)
    eval_true = envelope({"output": None, "diagnostics": [], "success": True, "result": True})
    assert command_result(eval_true)["result"] is True, "여러 줄 봉투의 eval 결과"
    assert command_result(envelope({"output": None, "success": True, "result": False}))["result"] is False
    assert command_result(envelope({"result": [1, 2]}))["result"] == [1, 2]
    status = envelope({"entries": [], "groundTruth": {"consoleErrors": 3}})
    assert command_result(status)["groundTruth"]["consoleErrors"] == 3, "콘솔 오류 수"
    assert command_result("log line\n{\"result\": true}")["result"] is True, "예전 형식(마지막 줄 JSON)"
    assert command_result("true")["result"] is True, "예전 형식(값 한 줄)"
    assert command_result("not json") is None, "JSON 아님"
    # 반례: 봉투의 마지막 줄("}")만 읽던 예전 동작은 None을 냈다
    assert command_result(eval_true.splitlines()[-1]) is None
    step = {"id": "G1", "name": "크기별 배치", "expect": "true", "capture": "all", "per_size": {"do": "Draw();", "expect": "Fits"}}
    assert not check_route({"schema": 1, "steps": [step]})
    assert check_route({"schema": 1, "steps": [dict(step, per_size={"expect": "Fits"})]}), "per_size에는 do와 expect가 다 있어야 한다"
    assert check_route({"schema": 1, "steps": [{k: v for k, v in step.items() if k != "capture"}]}), "per_size는 capture와 함께"
    # device 단계: 형식과 넣는 C#
    dev = lambda d: check_route({"schema": 1, "steps": [{"id": "G1", "name": "가상 입력", "device": d, "expect": "true"}]})
    assert not dev({"click": [0.5, 0.4]}) and not dev({"click": [0, 1], "button": "right"})
    assert not dev({"key": "space"}) and not dev({"touch": [0.5, 0.5]})
    assert dev({"click": [0.5, 0.4], "key": "space"}), "종류는 하나만"
    assert dev({"click": [2, 0]}) and dev({"key": "ctrl+a"}) and dev({"touch": [0.5]}) and dev("click") and dev({})
    assert dev({"key": "space", "button": "left"}), "button은 click에만"
    assert dev({"click": [0.5, 0.5], "button": "x"}) and dev({"click": [0.5, 0.5], "hold": 1})
    assert dev({"click": [0.5, 0.5], "button": []})
    down = device_code({"click": [0.5, 0.25], "button": "right"}, "down")
    assert "size.x * 0.5f, size.y * 0.25f" in down and "MouseButton.Right" in down and "PlayableMouse" in down
    assert "WithButton" not in device_code({"click": [0.5, 0.25]}, "up")
    assert 'Parse(typeof(UnityEngine.InputSystem.Key), "space", true)' in device_code({"key": "space"}, "down")
    assert "TouchPhase.Ended" in device_code({"touch": [0.1, 0.9]}, "up")
    assert "device.rightButton.wasPressedThisFrame" in down and "kit.playable.press" in down, "누름을 지켜본다"
    assert "kit.playable.press" not in device_code({"click": [0.5, 0.25]}, "up") + device_code({"click": [0.5, 0.25]}, "move")
    assert "Keyboard.current == device" in device_code({"key": "space"}, "down")
    assert "EnableDevice(device)" in down and "SessionState" in ROUTE_TO_GAME and "EraseInt" in RELEASE_DEVICES
    assert "OnGameViewFocus" in down
    assert all("FocusWindowIfItsOpen" in device_code({"key": "space"}, ph) for ph in ("down", "up")), "넣기 전에 Game 창을 앞으로"
    route = {"schema": 1, "steps": [step]}
    single = capture_route(route, False)["steps"][0]
    assert single["capture"] is True and single["per_size"] == step["per_size"]
    assert capture_route(route, True)["steps"][0]["capture"] == "all"
    del step["per_size"]["do"]
    assert check_route({"schema": 1, "steps": [step]})
    class Session:
        directory = "stale"

        def eval(self, expression):
            if "EraseString" in expression:
                self.directory = ""
            else:
                self.directory = json.loads(expression.split(", ", 1)[1].split(");", 1)[0])
            return 0, envelope({"result": self.directory})

    for interruption in (RuntimeError, KeyboardInterrupt):
        session = Session()
        try:
            with temporary_save(session):
                directory = Path(session.directory)
                assert directory.is_dir()
                raise interruption()
        except interruption:
            pass
        assert session.directory == "" and not directory.exists()
    print("playable.py self-test: OK")
    return 0


def main(argv):
    args = argv[1:]
    if args in (["--help"], ["-h"]):
        print(__doc__.strip())
        return 0
    if args == ["--self-test"]:
        return self_test()

    def take(flag):
        if flag in args:
            i = args.index(flag)
            if i + 1 >= len(args):
                raise CannotRun(f"{flag} 뒤에 값이 없다")
            value = args[i + 1]
            del args[i:i + 2]
            return value
        return None

    try:
        project_arg, route_arg, out_arg, until = take("--project"), take("--route"), take("--out"), take("--until")
        check_only = "--check" in args
        if check_only:
            args.remove("--check")
        one_size = "--all-sizes" not in args
        if not one_size:
            args.remove("--all-sizes")
        if "--one-size" in args:
            args.remove("--one-size")
        if args:
            print(__doc__.strip(), file=sys.stderr)
            return 2
        project = Path(project_arg or Path(__file__).resolve().parent.parent).resolve()
        route_path = Path(route_arg).resolve() if route_arg else project / "tools" / "playable" / "route.json"
        if not route_path.is_file():
            raise CannotRun(f"판정 경로 파일이 없다: {route_path}\n게임 기획서의 판정 경로를 route.json으로 옮긴다"
                            "(.ai/rules/playable-check.md)")
        try:
            route = json.loads(route_path.read_text(encoding="utf-8"))
        except ValueError as e:
            raise CannotRun(f"{route_path}: JSON 문법 오류: {e}")
        problems = check_route(route)
        if problems:
            raise CannotRun(f"{route_path}:\n" + "\n".join(f"  - {p}" for p in problems))
        if until and until not in [s["id"] for s in route["steps"]]:
            raise CannotRun(f"--until {until}: 그런 단계가 없다")
        if check_only:
            print(f"{route_path}: OK ({len(route['steps'])}단계)")
            return 0
        route = capture_route(route, not one_size)
        if not (project / "ProjectSettings").is_dir():
            raise CannotRun(f"유니티 프로젝트가 아니다: {project}")
        out_dir = Path(out_arg).resolve() if out_arg else project / "Logs" / "playable" / "latest"
        report = run(str(project), route, out_dir, until)
        report["one_size"] = one_size
        sizes = set()
        for step in report["steps"]:
            for path in step["captures"]:
                with open(path, "rb") as png:
                    sizes.add(struct.unpack(">II", png.read(24)[16:24]))
        report["capture_size_count"] = len(sizes)
    except CannotRun as e:
        print(f"PLAYABLE: CANNOT-RUN\n{e}")
        return 2

    (out_dir / "report.json").write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding="utf-8")
    done = sum(1 for s in report["steps"] if s["result"] == "pass")
    total = len(route["steps"])
    if report["result"] == "pass":
        print(f"PLAYABLE: PASS\n{done}/{total}단계 통과, {report['seconds']}초")
    elif report["result"] == "partial":
        print(f"PLAYABLE: PARTIAL\n{report['partial_until']}까지 {done}/{total}단계 통과, {report['seconds']}초. "
              "경로 전체 판정이 아니다(종료 코드 3)")
    elif report["result"] == "unverified":
        print(f"PLAYABLE: UNVERIFIED\n{done}/{total}단계를 밟았지만 {report['reason']} (종료 코드 4)")
    else:
        print(f"PLAYABLE: FAIL\n끊긴 곳: {report['broke_at']} ({done}/{total}단계 통과)\n{report['reason']}")
    if report.get("errors_unread"):
        print(f"콘솔 오류 수를 읽지 못한 때: {', '.join(report['errors_unread'])}")
    if report.get("console_errors"):
        print(f"콘솔 오류: {report['console_errors']}")
    if report.get("input_devices_off"):
        off = report["input_devices_off"]
        print("꺼진 채 남은 입력 장치: " + (off if isinstance(off, str) else ", ".join(off))
              + " — 사람이 플레이하기 전에 Game 탭을 누르고 입력이 들어오는지 본다")
    if report.get("one_size"):
        print("캡처: 기본 크기 한 장씩. 여러 화면비는 확인하지 않았다")
    print(f"보고서: {out_dir / 'report.json'}")
    return EXIT[report["result"]]

if __name__ == "__main__":
    sys.exit(main(sys.argv))
