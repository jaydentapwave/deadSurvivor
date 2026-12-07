"""들판 데이터, 설계 문서 및 시드별 실제 전투 결과를 검사한다."""
import argparse
import copy
import json
import re
import sys
import tempfile
import time

from playable import Editor
from run_tests import refresh_build
from decimal import Decimal
from pathlib import Path
from statistics import mean

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / "Assets/Game/03.Resources/Resources/Data"
ROUTE = ROOT / "Tools/playable/f17-balance.json"
SEEDS = (101, 202, 303)
SIDES = {"왼": "left", "오": "right", "양": "both"}
KINDS = {"구역": "main", "막다른 구역": "deadend", "☠ 보스": "boss"}


def read(path):
    return json.loads(path.read_text())


def stage_ids():
    return read(DATA / "Region/meadow.json")["stages"]


def check_stage(stage, monsters, previous):
    zones = stage["zones"]
    start = next(z for z in zones if z["id"] == stage["startZone"])
    base = start["waves"][0]["enemies"][0]["hpScale"]
    errors = []
    main = 3 if stage["order"] <= 4 else 5
    for kind, count in (("main", main), ("boss", 1), ("deadend", 1 if main == 3 else 2)):
        if sum(z["kind"] == kind for z in zones) != count:
            errors.append("A13 " + kind)
    if base <= previous:
        errors.append("M4 기준 체력 증가")
    for z in zones:
        kind = z["kind"]
        first = z == start
        middle = not first and kind == "main"
        mixed = both = False
        if kind == "deadend" and (z["reward"]["soulStones"] <= 0 or z["reward"]["shopBonusSlots"] != 1):
            errors.append("막다른 구역 보물")
        for index, w in enumerate(z["waves"], 1):
            entries = w["enemies"]
            label = f'{z["id"]}/{index}'
            behaviors = [monsters[e["monster"]]["behavior"] for e in entries]
            if sum(b in ("charge", "bomb") for b in behaviors) > 1:
                errors.append(label + " S3 위험 행동")
            if first and len({e["monster"] for e in entries}) != 1:
                errors.append(label + " S3 첫 구역")
            if kind == "deadend":
                continue
            low, high, hmin, hmax = (3, 5, 1, 1) if first else (5, 8, 1.3, 1.6) if middle else (8, 12, 1.8, 2)
            if not low <= sum(e["count"] for e in entries) <= high:
                errors.append(label + " M6 마리 수")
            for e in entries:
                if "boss" not in monsters[e["monster"]] and not hmin <= round(e["hpScale"] / base, 2) <= hmax:
                    errors.append(label + " M6 체력 배수")
            mixed |= "projectile" in behaviors and any(b != "projectile" for b in behaviors)
            both |= any(e["side"] == "both" for e in entries)
        if middle and not (mixed and both):
            errors.append(z["id"] + " M6 혼합·양옆")
    return base, errors


def doc_rows(body):
    zones, waves = [], []
    for line in re.findall(r"^\| [zd]\d+ \|.*$", body, re.M):
        cells = [v.strip().strip("`") for v in line.strip("|").split("|")]
        zone = cells[0]
        if len(cells) == 8:
            _, kind, position, links, x, length, bg, reward = cells
            col, row = map(int, re.fullmatch(r"\((\d+), (\d+)\)", position).groups())
            gold, slots = map(int, reward.split("/"))
            zones.append((zone, KINDS[kind], col, row, [] if links == "—" else links.split(", "),
                          int(x), int(length), bg, gold, slots))
        else:
            _, num, enemies, total, _, _ = cells
            entries = []
            for entry in enemies.split(", "):
                monster, count, side = re.fullmatch(r"(\w+) × (\d+) \(([왼오양])\)", entry).groups()
                entries.append((monster, int(count), SIDES[side]))
            if sum(e[1] for e in entries) != int(total):
                raise ValueError(line)
            waves.append((zone, int(num), entries))
    return zones, waves


def data(doc=None):
    monsters = {m["id"]: m for m in map(read, (DATA / "Monster").glob("*.json"))}
    sections = {}
    if doc:
        parts = re.split(r"^### (1-\d+)\b[^\n]*", doc.read_text(), flags=re.M)
        sections = dict(zip(parts[1::2], parts[2::2]))
    errors = []
    previous = 0
    for sid in stage_ids():
        stage = read(DATA / "Stage" / (sid + ".json"))
        previous, problems = check_stage(stage, monsters, previous)
        if doc:
            actual, waves = [], []
            for z in stage["zones"]:
                actual.append((z["id"], z["kind"], z["mapCol"], z["mapRow"], z["links"], z["x"], z["length"],
                               z["background"], z["reward"]["soulStones"], z["reward"]["shopBonusSlots"]))
                for i, wave in enumerate(z["waves"], 1):
                    waves.append((z["id"], i, [(e["monster"], e["count"], e["side"]) for e in wave["enemies"]]))
            if (actual, waves) != doc_rows(sections[stage["label"]]):
                problems.append("설계 문서 구역 또는 웨이브 불일치")
        errors.extend(f"{sid}: {p}" for p in problems)
    print("\n".join(errors) if errors else "DATA: OK (들판 전체)")
    return int(bool(errors))


def route(ids, seeds, scale):
    steps = [dict(id="G1", name="판정용 임시 저장 확인", wait='PlayableProbe.Screen == "Lobby" && PlayableProbe.IsTempSave')]
    # 봇은 Update에서 명령을 내린다. 배속만 올리면 한 입력 사이에 여러 전투 걸음이
    # 진행된다. Unity의 캡처 시계로 입력마다 같은 게임 시간을 주고 Play 종료 시 복원한다.
    step = read(DATA / "Run/run_rules.json")["simStep"]
    hz = round(1 / step)
    setup = f"""
var oldRate = UnityEngine.Application.targetFrameRate;
var oldDelta = UnityEngine.Time.captureDeltaTime;
var oldInterval = UnityEngine.Rendering.OnDemandRendering.renderFrameInterval;
System.Action<UnityEditor.PlayModeStateChange> restore = null;
restore = state => {{
    if (state != UnityEditor.PlayModeStateChange.ExitingPlayMode) return;
    UnityEngine.Application.targetFrameRate = oldRate;
    UnityEngine.Rendering.OnDemandRendering.renderFrameInterval = oldInterval;
    UnityEngine.Time.captureDeltaTime = oldDelta;
    UnityEditor.EditorApplication.playModeStateChanged -= restore;
}};
UnityEditor.EditorApplication.playModeStateChanged += restore;
UnityEngine.Application.targetFrameRate = {max(1, round(hz * scale))};
UnityEngine.Rendering.OnDemandRendering.renderFrameInterval = {max(1, round(scale))};
UnityEngine.Time.captureDeltaTime = {step:.10f}f / {scale:.8f}f;
""".strip()
    steps.append(dict(id="Clock", name="한 입력 프레임에 전투 한 걸음", **{
        "do": setup, "wait": f"UnityEngine.Mathf.Abs(UnityEngine.Time.deltaTime - {step:.10f}f) < 0.0001f"}))
    for sid in ids:
        for seed in seeds:
            prefix = f"{sid}_{seed}"
            quoted = json.dumps(sid)
            def add(key, name, **fields):
                steps.append(dict(id=prefix + "_" + key, name=name, **fields))
            add("load", "스테이지 준비", **{"do": f"PlayableProbe.StopBot(); PlayableProbe.ReloadWithStage({quoted});",
                "wait": f'PlayableProbe.Screen == "Lobby" && PlayableProbe.StageId == {quoted} && PlayableProbe.IsTempSave'})
            add("map", "추천 레벨로 지도 열기", **{"do": f"PlayableProbe.UseMeasureProgress({quoted}); PlayableProbe.UseRunSettings({seed}, 1f); PlayableProbe.PressLobbyToMap();",
                "wait": 'PlayableProbe.Screen == "StageMap"', "expect": f'PlayableProbe.StageMapState({quoted}) == "Open" && PlayableProbe.IsStageReady({quoted})'})
            add("depart", "열린 칸에서 출전", **{"do": f"PlayableProbe.TapStageMapSlot({quoted}); PlayableProbe.PressStageMapDepart(); PlayableProbe.PressSquadDepart(); PlayableProbe.StartBot(PlayableProbe.BotMode.Command | PlayableProbe.BotMode.Map);",
                "wait": f'PlayableProbe.Screen == "Battle" && PlayableProbe.StageId == {quoted} && PlayableProbe.ZoneOrder == 1 && PlayableProbe.Wave == 1 && PlayableProbe.RunSeed == {seed}'})
            add("battle", "전투 결과 기다리기", wait='PlayableProbe.Screen == "Result"', timeout=900)
            record = 'stage={PlayableProbe.StageId} seed={PlayableProbe.RunSeed} outcome={PlayableProbe.Outcome} battleSeconds={PlayableProbe.BattleSeconds:F3} aliveCount={PlayableProbe.AliveCount} hpSum={PlayableProbe.PartyHpSum:R} maxHpSum={PlayableProbe.PartyMaxHpSum:R}'
            add("record", "결과 기록", **{"do": f'System.IO.Directory.CreateDirectory("Logs/playable"); System.IO.File.WriteAllText("Logs/playable/f17-balance-{sid}-{seed}.txt", System.FormattableString.Invariant($"{record}"));'})
    return dict(schema=1, scene="Assets/Game/01.Scene/Main.unity", size=[1920, 1080], time_scale=scale, steps=steps)


def results(folder, ids):
    rows = []
    for sid in ids:
        wins, ratios = [], []
        for seed in SEEDS:
            path = folder / f"f17-balance-{sid}-{seed}.txt"
            num = r"(\d+(?:\.\d+)?(?:[Ee][+-]?\d+)?)"
            pattern = rf"stage={re.escape(sid)} seed={seed} outcome=(Win|Lose) battleSeconds={num} aliveCount=([0-4]) hpSum={num} maxHpSum={num}"
            match = re.fullmatch(pattern, path.read_text().strip())
            if not match:
                raise ValueError(path)
            outcome, seconds, alive, hp, maximum = match.groups()
            hp, maximum, seconds = map(Decimal, (hp, maximum, seconds))
            if maximum <= 0 or hp > maximum or seconds <= 0:
                raise ValueError(path)
            if outcome == "Win":
                wins.append(seconds)
            ratios.append(hp / maximum if outcome == "Win" else Decimal(0))
        rows.append((sid, len(wins), mean(wins) if wins else None, mean(ratios)))
    return rows


def judge(folder, ids, verbose=True):
    try:
        rows = results(folder, ids)
    except (OSError, ValueError) as error:
        if verbose:
            print("CANNOT-RUN:", error)
        return 2
    failed = False
    prior = None
    for sid, n, seconds, ratio in rows:
        checks = {"M3": n >= 2, "M1": seconds is not None and 240 <= seconds <= 420}
        if prior is not None:
            checks["M4"] = ratio <= Decimal(".95") * prior
        if verbose:
            print(sid, f"승리={n}/3 평균초={seconds} HP비율={ratio:.6f}", *(f"{k}={'OK' if v else 'FAIL'}" for k,v in checks.items()))
        failed |= not all(checks.values())
        prior = ratio
    return int(failed)


def self_test():
    ids = stage_ids()
    stage = read(DATA / "Stage" / (ids[0] + ".json"))
    monsters = {m["id"]: m for m in map(read, (DATA / "Monster").glob("*.json"))}
    def mutant(change, signal, previous=0):
        sample = copy.deepcopy(stage)
        change(sample["zones"])
        assert any(signal in p for p in check_stage(sample, monsters, previous)[1]), signal
    mutant(lambda z: z.pop(), "A13")
    mutant(lambda z: z[0]["waves"][0]["enemies"].append(dict(z[0]["waves"][0]["enemies"][0], monster="mushroom")), "S3 첫")
    base = stage["zones"][0]["waves"][0]["enemies"][0]["hpScale"]
    mutant(lambda z: z[1]["waves"][0]["enemies"][0].update(hpScale=base*1.7), "M6 체력")
    mutant(lambda z: z[3]["waves"][1]["enemies"][0].update(count=12), "M6 마리")
    mutant(lambda z: z[1]["waves"][0]["enemies"][0].update(monster="puffer"), "S3 위험")
    mutant(lambda z: z[3]["waves"][1]["enemies"][0].update(monster="boar"), "S3 위험")
    mutant(lambda z: z[-1]["reward"].update(soulStones=0), "보물")
    mutant(lambda z: None, "M4", base)
    with tempfile.TemporaryDirectory() as temp:
        folder = Path(temp)
        def write(sid, seed, hp=90, outcome="Win", seconds=240):
            (folder / f"f17-balance-{sid}-{seed}.txt").write_text(f"stage={sid} seed={seed} outcome={outcome} battleSeconds={seconds} aliveCount=4 hpSum={hp} maxHpSum=100")
        sample = ids[:2]
        assert judge(folder, sample, False) == 2
        for sid, hp in zip(sample, (100, 95)):
            for seed in SEEDS:
                write(sid, seed, hp)
        assert judge(folder, sample, False) == 0
        for seed in SEEDS[:2]:
            write(sample[1], seed, outcome="Lose")
        assert judge(folder, sample, False) == 1
        for seed in SEEDS:
            write(sample[1], seed, seconds=421)
        assert judge(folder, sample, False) == 1
        for seed in SEEDS:
            write(sample[1], seed, hp=96)
        assert judge(folder, sample, False) == 1
        next(folder.iterdir()).write_text("invalid")
        assert judge(folder, sample, False) == 2
    print("SELF-TEST: OK")
    return 0


def main(argv):
    parser = argparse.ArgumentParser(description=__doc__)
    commands = parser.add_subparsers(dest="command", required=True)
    commands.add_parser("data").add_argument("--doc", type=Path)
    commands.add_parser("judge").add_argument("folder", type=Path)
    commands.add_parser("self-test")
    build = commands.add_parser("route")
    sim = commands.add_parser("sim", help="EditMode에서 같은 봇 정책으로 측정")
    sim.add_argument("--output", type=Path, default=ROOT / "Logs/balance-sim")
    for sub in (sim, build):
        sub.add_argument("--stages", nargs="+", default=stage_ids(), metavar="ID[,ID...]",
                       help="측정할 스테이지 ID를 쉼표 또는 공백으로 구분한다")
        sub.add_argument("--seeds", nargs="+", type=int, choices=SEEDS, default=SEEDS)
    build.add_argument("--time-scale", type=float, default=24)
    build.add_argument("--output", type=Path, default=ROUTE)
    args = parser.parse_args(["self-test"] if argv == ["--self-test"] else argv)
    if args.command == "data":
        return data(args.doc)
    if args.command == "judge":
        return judge(args.folder, stage_ids())
    if args.command == "self-test":
        return self_test()
    selected = [sid.strip() for group in args.stages for sid in group.split(",")]
    unknown = set(selected).difference(stage_ids())
    if unknown:
        build.error(f"알 수 없는 스테이지: {sorted(unknown)}")
    if len(set(selected)) != len(selected):
        build.error("같은 스테이지는 한 번만 지정해야 한다")
    if args.command == "sim":
        began = time.monotonic()
        editor = Editor(str(ROOT))
        error = refresh_build(ROOT)
        if error:
            raise ValueError(error)
        args.output.mkdir(parents=True, exist_ok=True)
        for sid in selected:
            for seed in args.seeds:
                # 테스트 어셈블리는 CLI eval의 기본 참조 목록 밖에 있다.
                expr = ('System.Type.GetType("StageBalanceSimulation, Game.Tests.EditMode", true)'
                        '.GetMethod("Measure").Invoke(null, new object[]{' + json.dumps(sid) + ', ' + str(seed) + '})')
                row, response = editor.value(expr)
                if not isinstance(row, str) or not row.startswith(f"stage={sid} seed={seed} "):
                    raise ValueError(response)
                path = args.output / f"f17-balance-{sid}-{seed}.txt"
                path.write_text(row + "\n")
                print(row, flush=True)
        print(f"EditMode {time.monotonic() - began:.1f}초")
        return 0
    args.output.write_text(json.dumps(route(selected, args.seeds, args.time_scale), ensure_ascii=False, indent=2) + "\n")
    return 0


if __name__ == "__main__":
    try:
        sys.exit(main(sys.argv[1:]))
    except (OSError, ValueError, KeyError, AttributeError) as error:
        print("CANNOT-RUN:", error)
        sys.exit(2)
