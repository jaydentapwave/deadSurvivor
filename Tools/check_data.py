#!/usr/bin/env python3
"""게임 데이터 검사(에디터 없이). 스키마: docs/features/f1-skeleton/plan.md·f2-movement/plan.md·f3-combat/plan.md·f4-monsters/plan.md·f5-bag/plan.md·f6-feedback/plan.md·f14-stage/plan.md "데이터 스키마".

  python3 -B ./tools/check_data.py              지금 데이터를 검사한다. 문제가 있으면 줄마다 출력하고 exit 1
  python3 -B ./tools/check_data.py --root <폴더> 다른 데이터 폴더를 검사한다(Character/ Item/ Stage/ Run/ Monster/ Spawn/ 이 있는 곳)
  python3 -B ./tools/check_data.py --art-root <폴더> 그림 폴더(AIGenerated/가 있는 곳). 기본은 데이터 폴더 기준 ../../Art
  python3 -B ./tools/check_data.py --self-test  변조 사례가 검사에서 거부되는지 확인한다.

캐릭터·아이템·전투·웨이브·가방·피드백·그림과 장식, 스테이지(C1)·지역(C7)의 형식과 참조를 확인한다.
종료 코드: 0 통과, 1 문제 있음, 2 실행할 수 없음(데이터 폴더 없음).
"""
import json
import re
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

DEFAULT_ROOT = Path(__file__).resolve().parent.parent / "Assets" / "Game" / "03.Resources" / "Resources" / "Data"
CHARACTER_COUNT = 4
ITEM_RANGE = (4, 40)
MODES = ("melee", "sweep", "projectile", "explosion", "chain", "heal", "healArea", "passive")
BASE_EFFECTS = ("attack", "def", "hp", "heal", "haste", "range")
BONUS_EFFECTS = BASE_EFFECTS + ("shield", "startShield", "radius", "pierce", "extraShots", "chain", "pulse", "share")
COUNT_EFFECTS = ("pierce", "extraShots", "chain")
BONUS_TARGETS = ("", "attack") + tuple(m for m in MODES if m != "passive")
SHAPE_SIZE = 4
SHAPE_MAX_CELLS = 16
MONSTER_RANGE = (1, 20)
COLOR = re.compile(r"#[0-9a-fA-F]{6}")
SPRITE_KEY = re.compile(r"[a-z0-9_]*")
MOVE_STYLES = ("squash", "hop")


def is_int(v):
    return isinstance(v, int) and not isinstance(v, bool)


def is_num(v):
    return isinstance(v, (int, float)) and not isinstance(v, bool)


def is_text(v):
    return isinstance(v, str) and v.strip() != ""


def load_kind(root, kind, problems):
    """종류 폴더의 (파일 이름 줄기, 내용) 목록. 형식이 틀린 파일은 문제에 적고 뺀다."""
    folder = root / kind
    if not folder.is_dir():
        problems.append(f"{kind}/: 폴더가 없다")
        return []
    entries = []
    for path in sorted(folder.glob("*.json")):
        try:
            data = json.loads(path.read_text(encoding="utf-8"))
        except ValueError as e:
            problems.append(f"{kind}/{path.name}: JSON 형식 오류: {e}")
            continue
        if not isinstance(data, dict):
            problems.append(f"{kind}/{path.name}: 최상위가 객체가 아니다")
            continue
        entries.append((path.stem, data))
    return entries


def check_fields(label, data, spec, problems):
    for name, (test, wording) in spec.items():
        if name not in data:
            problems.append(f"{label}: '{name}' 칸이 없다")
        elif not test(data[name]):
            problems.append(f"{label}: '{name}' = {data[name]!r} — {wording}")


def check_ids(kind, entries, problems):
    """id = 파일 이름, id 중복. 고유한 id 집합을 돌려준다."""
    seen = {}
    for stem, data in entries:
        cid = data.get("id")
        if not is_text(cid):
            continue
        if cid != stem:
            problems.append(f"{kind}/{stem}.json: id '{cid}'가 파일 이름과 다르다")
        if cid in seen:
            problems.append(f"{kind}: id '{cid}' 중복 ({seen[cid]}.json, {stem}.json)")
        else:
            seen[cid] = stem
    return set(seen)


def default_art_root(root):
    """데이터 폴더(…/03.Resources/Resources/Data) 기준 ../../Art."""
    return root.parent.parent / "Art"


def check(root, art_root=None):
    """문제 목록과 요약 줄 목록."""
    problems, notes = [], []
    art_root = default_art_root(root) if art_root is None else art_root

    items = load_kind(root, "Item", problems)
    for stem, data in items:
        check_fields(f"Item/{stem}.json", data, {
            "id": (is_text, "글자여야 한다"),
            "name": (is_text, "글자여야 한다"),
        }, problems)
        check_item_combat(f"Item/{stem}.json", data, problems)
    item_ids = check_ids("Item", items, problems)
    item_modes = {d.get("id"): d.get("mode") for _, d in items}
    if not ITEM_RANGE[0] <= len(items) <= ITEM_RANGE[1]:
        problems.append(f"Item: {len(items)}개 — {ITEM_RANGE[0]}~{ITEM_RANGE[1]}개여야 한다")
    missing_modes = [m for m in MODES if m not in item_modes.values()]
    if missing_modes:
        problems.append(f"Item: 발동 방식 {missing_modes}인 아이템이 없다 — 8가지가 모두 한 번 이상 있어야 한다")
    notes.append(f"아이템 {len(items)}개, 발동 방식 {len(MODES) - len(missing_modes)}/{len(MODES)}가지")

    characters = load_kind(root, "Character", problems)
    for stem, data in characters:
        label = f"Character/{stem}.json"
        check_fields(label, data, {
            "id": (is_text, "글자여야 한다"),
            "order": (is_int, "정수여야 한다"),
            "name": (is_text, "글자여야 한다"),
            "role": (is_text, "글자여야 한다"),
            "hp": (lambda v: is_int(v) and v > 0, "0보다 큰 정수여야 한다"),
            "atk": (lambda v: is_num(v) and v > 0, "0보다 큰 수여야 한다"),
            "def": (lambda v: is_num(v) and 0 <= v <= 0.8, "0~0.8이어야 한다"),
            "startItem": (is_text, "Item id여야 한다"),
            "color": (lambda v: isinstance(v, str) and COLOR.fullmatch(v), "#rrggbb여야 한다"),
            "sprite": (lambda v: isinstance(v, str) and SPRITE_KEY.fullmatch(v), "비거나 [a-z0-9_]+여야 한다(비면 임시 도형)"),
        }, problems)
        start = data.get("startItem")
        if is_text(start) and start not in item_ids:
            problems.append(f"{label}: startItem '{start}'인 Item이 없다")
        elif is_text(start) and item_modes.get(start) == "passive":
            problems.append(f"{label}: startItem '{start}'의 발동 방식이 passive다 — 시작 아이템은 발동 아이템이어야 한다")
    check_combat_roles(root, characters, items, problems)
    check_ids("Character", characters, problems)
    if len(characters) != CHARACTER_COUNT:
        problems.append(f"Character: {len(characters)}개 — {CHARACTER_COUNT}개여야 한다(원정대 4명 고정, 기획서 A3)")
    orders = sorted(d["order"] for _, d in characters if is_int(d.get("order")))
    if orders != list(range(1, len(characters) + 1)):
        problems.append(f"Character: order {orders} — 1..{len(characters)} 중복·빈칸 없이여야 한다")

    monsters = dict(load_kind(root, "Monster", problems))
    check_monsters(root, monsters, problems)
    check_sprites(art_root, characters, monsters.items(), problems, notes)

    rules_path = root / "Run" / "run_rules.json"
    rules = load_single(rules_path, problems)
    if rules is not None:
        check_fields("Run/run_rules.json", rules, {
            "simStep": (lambda v: is_num(v) and 0 < v <= 0.1, "0보다 크고 0.1 이하인 초여야 한다"),
            "waveGapSeconds": (lambda v: is_num(v) and v > 0, "0보다 큰 초여야 한다"),
            "speedOptions": (lambda v: isinstance(v, list) and v and all(is_num(n) and n > 0 for n in v),
                             "0보다 큰 수의 목록이어야 한다"),
            "defaultSeed": (lambda v: is_int(v) and v >= 0, "0 이상 정수여야 한다(0 = 시작 시각에서 뽑음)"),
            "defaultEnemyCountScale": (lambda v: is_num(v) and v >= 0, "0 이상이어야 한다"),
            "unitScale": (lambda v: is_num(v) and v > 0, "0보다 커야 한다"),
            "fieldCells": (lambda v: is_int(v) and v > 0, "0보다 큰 정수여야 한다"),
        }, problems)

        for field in ("burningStartRatio", "burningSeconds"):
            if field in rules:
                problems.append(f"Run/run_rules.json: 지운 칸 {field}가 남아 있다")

    combat_path = root / "Run" / "placeholder_combat.json"
    combat = load_single(combat_path, problems)
    if combat is not None:
        label = "Run/placeholder_combat.json"
        if "memberSpots" in combat:
            problems.append(f"{label}: 'memberSpots' 칸이 남아 있다 — 스테이지 partySpots가 대원 자리를 정한다")
        if "weapon" in combat:
            problems.append(f"{label}: 'weapon' 칸이 남아 있다 — F3이 지웠다(아이템 발동 전투)")

    rules = load_single(root / "Combat" / "combat_rules.json", problems)
    if rules is not None:
        positive = (lambda v: is_num(v) and v > 0, "0보다 커야 한다")
        spec = {name: positive for name in ("rangeUnit", "hasteCap", "healPeriod", "shieldPeriod", "meleeHalfAngle",
                                            "sweepHalfAngle", "projectileSpeed", "projectileSpread", "explosionRadius",
                                            "explosionTriggerGap", "chainHopRange", "firedSeconds", "tauntSeconds")}
        spec["maxSkillSlots"] = (lambda v: is_int(v) and v == 2, "카드 버튼 수 2와 같아야 한다")
        spec["defCap"] = (lambda v: is_num(v) and 0 < v <= 1, "0보다 크고 1 이하여야 한다")
        spec["chainBaseHits"] = (lambda v: is_int(v) and v > 0, "0보다 큰 정수여야 한다")
        check_fields("Combat/combat_rules.json", rules, spec, problems)

    check_command(root, characters, problems)
    shops = check_shop_progress(root, characters, problems)
    check_stages(root, len(characters), monsters, problems, notes, shops)

    check_bag(root, items, characters, problems, notes)
    check_feedback(root, problems)
    check_field_decor(root, art_root, problems, notes)
    check_lab(root, problems, monsters)
    return problems, notes


def check_lab(root, problems, monsters):
    catalog = load_single(root / "Lab/classless_passives.json", problems) or {}
    table = load_single(root / "Localization/lab_texts.json", problems) or {}
    rules = load_single(root / "Lab/classless_rules.json", problems) or {}
    stage = load_single(root / "Stage/stage_1_1.json", problems) or {}
    kinds = {z["id"]: z["kind"] for z in stage.get("zones", []) if isinstance(z, dict) and is_text(z.get("id")) and "kind" in z}
    battles = rules.get("battles")
    if (not isinstance(battles, list) or len(battles) != len(kinds)
            or {b.get("id") for b in battles if isinstance(b, dict) and is_text(b.get("id"))} != set(kinds)):
        problems.append("Lab/classless_rules: 구역별 전투 구성 누락 또는 중복")
    else:
        for battle in battles:
            zone = battle["id"]
            check_zone_waves(f"Lab/classless_rules/{zone}", dict(battle, kind=kinds[zone]), False, monsters, problems, lab=True)
    heroes = {"bruno", "lena", "mira", "bolt"}
    texts = {row.get("key"): row.get("ko") for row in table.get("entries", [])}
    for key in ("shieldAmount", "itemLevelUp", "free.noAttack", "out.start", "ask", "recordRank", "recordSkills", "recordDown", "noneChosen", "gain", "expGain", "duration", "won", "lost", "abandoned", "cleared", "kills"):
        if not texts.get(key):
            problems.append(f"Lab/localization: 결과 화면 키 누락 {key}")
    weapons = dict(load_kind(root, "Lab/Item", problems))
    existing = {key for key, data in load_kind(root, "Item", problems) if data.get("mode") != "passive"}
    rows = (load_single(root / "Lab/weapon_basics.json", problems) or {}).get("rows", [])
    if len(weapons) != 12 or len(rows) != 20 or {row.get("itemId") for row in rows} != existing.union(weapons):
        problems.append("Lab/weapon_basics: 무기 목록 불일치")
    offers = rules.get("offerItems", [])
    supports = {key for key, item in load_kind(root, "Item", problems) if item.get("mode") == "passive"}
    if (not isinstance(offers, list) or not all(is_text(k) for k in offers) or len(offers) != 13
            or len(set(offers)) != 13 or len(supports.intersection(offers)) != 6
            or len([row for row in rows if row.get("itemId") in offers and "heal" in row.get("tags", [])]) != 1
            or not set(offers) <= supports.union(existing, weapons)
            or not {"sword", "throwingknife", "shortbow", "relic", "firestaff"} <= set(offers)):
        problems.append("Lab/classless_rules: 원정 진열 목록 오류")
    for row in rows:
        if row.get("effect") not in existing or not all(is_num(row.get(k)) and row[k] > 0 for k in ("power", "range", "interval")):
            problems.append("Lab/weapon_basics: 효과 키 또는 기본 공격 수치 오류")
    for key, item in weapons.items():
        if item.get("id") != key or not texts.get(key + ".name") or not texts.get(key + ".skill"):
            problems.append("Lab/Item: 무기 이름 또는 스킬 키 누락")
        check_shape("Lab/Item/" + key, item.get("shape"), problems)
        check_item_combat("Lab/Item/" + key, item, problems)
    ids = set()
    for row in catalog.get("entries", []):
        key = row.get("id")
        if not key or key in ids or not is_int(row.get("order")) or row["order"] < 1 or row.get("kind") != key:
            problems.append("Lab/classless_passives: 스킬 키 중복 또는 순서 오류")
        ids.add(key)
        values = row.get("values")
        if not isinstance(values, list) or len(values) != 3 or not all(type(v) in (int, float) and v > 0 for v in values):
            problems.append("Lab/classless_passives: 단계별 수치 오류")
        if not texts.get(f"{key}.name") or "{0}" not in (texts.get(f"{key}.effect") or ""):
            problems.append("Lab/localization: 이름 또는 효과 키 누락")
    if len(ids) != 16:
        problems.append("Lab/classless_passives: 공용 패시브 16종 필요")
    if (not isinstance(rules.get("heroOrder"), list) or len(rules["heroOrder"]) != 4
            or set(rules["heroOrder"]) != heroes):
        problems.append("Lab/classless_rules: 고정 대원 4명 필요")
    if rules.get("stageId") != "stage_1_1" or not all(type(rules.get(k)) is int and rules[k] > 0 for k in
            ("expPerLevel", "zoneExp", "choiceCount", "maxRank", "shopSupportSlots", "shopWeaponSlots")):
        problems.append("Lab/classless_rules: 구역 또는 성장 규칙 오류")


def check_combat_roles(root, characters, items, problems):
    roles = ("전사", "궁수", "마법사", "사제")
    positive = (lambda v: is_num(v) and v > 0, "0보다 커야 한다")
    effects = load_single(root / "Combat/combat_effects.json", problems) or {}
    keys = [entry.get("itemId") for entry in effects.get("items", []) if isinstance(entry, dict)]
    item_roles = {stem: item.get("role") for stem, item in items}
    for stem, character in characters:
        label = f"Character/{stem}.json"
        role = character.get("role")
        if role not in roles or item_roles.get(character.get("startItem")) != role:
            problems.append(f"{label}: 시작 아이템 직업과 대원 직업 확인")
        attack = character.get("basicAttack")
        if not isinstance(attack, dict):
            problems.append(f"{label}: basicAttack 필요")
            continue
        check_fields(label + " basicAttack", attack, {
            "mode": (lambda v: v in ("melee", "projectile", "heal"), "기본 공격 방식"),
            "power": positive, "interval": positive, "range": positive,
            "effect": (lambda v: v in keys, "등록된 효과 키"),
            "taunt": (lambda v: v is (role == "전사"), "전사만 true"),
        }, problems)
    for stem, item in items:
        label = f"Item/{stem}.json"
        mode = item.get("mode")
        if mode == "passive":
            if item.get("role") != "공용" or "skill" in item:
                problems.append(f"{label}: 지속 아이템은 공용이며 skill을 가질 수 없다")
            continue
        if item.get("role") not in roles or item.get("role") not in [c.get("role") for _, c in characters]:
            problems.append(f"{label}: 발동 아이템 직업이 잘못됨")
        skill = item.get("skill")
        if not isinstance(skill, dict):
            problems.append(f"{label}: skill 필요")
            continue
        check_fields(label + " skill", skill, {"name": (is_text, "이름 필요"), "powerScale": positive,
                     "cooldown": positive}, problems)
        for key in ("rangeScale", "radiusScale"):
            value = skill.get(key, 1)
            if not positive[0](value) or (key == "radiusScale" and mode != "explosion" and value != 1):
                problems.append(f"{label}: skill.{key} 배율이 잘못됨")
        for key, allowed in (("extraShots", "projectile"), ("pierce", "projectile"), ("chain", "chain")):
            value = skill.get(key, 0)
            if not is_int(value) or value < 0 or (value and mode != allowed):
                problems.append(f"{label}: skill.{key} 횟수 또는 방식이 잘못됨")
        angle = skill.get("halfAngle", 0)
        if not is_num(angle) or not 0 <= angle <= 180 or (angle and mode not in ("melee", "sweep")):
            problems.append(f"{label}: skill.halfAngle 범위 또는 방식이 잘못됨")
        radius = skill.get("tauntRadius", 0)
        if not is_num(radius) or radius < 0 or not isinstance(skill.get("taunt", False), bool):
            problems.append(f"{label}: 스킬 도발 설정이 잘못됨")


def check_command(root, characters, problems):
    label = "Command/command_rules.json"
    data = load_single(root / label, problems)
    if data is None:
        return
    spec = {key: (lambda v: is_num(v) and 0 < v < float("inf"), "양수여야 한다") for key in
            ("memberPickHeight", "monsterPickHeight", "moveSpeed", "fallbackEngageMeters", "guardMeters", "markerSeconds")}
    for key in ("pickRadius", "targetRadius"):
        spec[key] = (lambda v: is_num(v) and 0 < v <= .2, "0보다 크고 0.2 이하여야 한다")
    spec["engageRatio"] = (lambda v: is_num(v) and 0 < v <= 1, "0보다 크고 1 이하여야 한다")
    spec["minDragFraction"] = (lambda v: is_num(v) and is_num(data.get("pickRadius")) and 0 < v < data["pickRadius"],
                               "0보다 크고 pickRadius보다 작아야 한다")
    check_fields(label, data, spec, problems)
    roles = {character.get("role") for _, character in characters if is_text(character.get("role"))}
    entries = data.get("allyCommands")
    if not isinstance(entries, list):
        problems.append(f"{label}: allyCommands는 목록이어야 한다")
        return
    seen = set()
    for entry in entries:
        if not isinstance(entry, dict):
            problems.append(f"{label}: allyCommands 항목은 객체여야 한다")
            continue
        role = entry.get("role")
        if not is_text(role) or role not in roles or role in seen:
            problems.append(f"{label}: allyCommands role 누락·중복·미등록")
        else:
            seen.add(role)
        if entry.get("command") not in ("heal", "guard"):
            problems.append(f"{label}: allyCommands command는 heal 또는 guard여야 한다")


def check_field_decor(root, art_root, problems, notes):
    """장식 T1: 배치 스키마·이름 참조·가장자리·흙길 여유. 실행 시 좌표를 고치거나 거르지 않는다."""
    label = "Field/decor.json"
    data = load_single(root / label, problems)
    rules = load_single(root / "Run/run_rules.json", problems)
    path = load_single(root / "Field/ground_path.json", problems)
    if data is None or rules is None or path is None:
        return
    cells = rules.get("fieldCells")
    band = data.get("edgeBandCells")
    if not is_int(cells) or not is_int(band) or not 0 < band < cells // 2:
        problems.append(f"{label}: edgeBandCells는 0보다 크고 들판 반폭보다 작은 정수여야 한다")
        return
    placements = data.get("placements")
    if not isinstance(placements, list) or not placements:
        problems.append(f"{label}: placements는 비지 않은 목록이어야 한다")
        return
    half = cells // 2
    path_cells = [(c["x"], c["y"]) for c in path["cells"]]
    seen = set()
    for i, placement in enumerate(placements):
        item_label = f"{label} placements[{i}]"
        if not isinstance(placement, dict):
            problems.append(f"{item_label}: 객체여야 한다")
            continue
        before = len(problems)
        check_fields(item_label, placement, {
            "sprite": (lambda v: is_text(v) and SPRITE_KEY.fullmatch(v), "[a-z0-9_]+여야 한다"),
            "x": (is_int, "칸 좌표 정수여야 한다"),
            "y": (is_int, "칸 좌표 정수여야 한다"),
            "isGround": (lambda v: isinstance(v, bool), "bool이어야 한다"),
            "isFlipped": (lambda v: isinstance(v, bool), "bool이어야 한다"),
            "pivotOffsetXPixels": (is_int, "정수 픽셀이어야 한다"),
        }, problems)
        if len(problems) != before:
            continue
        x, y = placement["x"], placement["y"]
        if not -half <= x < cells - half or not -half <= y < cells - half:
            problems.append(f"{item_label}: 들판 밖이다")
        elif min(x + half, y + half, cells - half - 1 - x, cells - half - 1 - y) >= band:
            problems.append(f"{item_label}: 가장자리 띠 밖이다")
        if any(max(abs(x - px), abs(y - py)) < 3 for px, py in path_cells):
            problems.append(f"{item_label}: 흙길과 3칸 이상 떨어져야 한다")
        if (x, y) in seen:
            problems.append(f"{item_label}: 같은 자리 중복이다")
        seen.add((x, y))
        if not (art_root / "AIGenerated/Decor" / (placement["sprite"] + ".png")).is_file():
            problems.append(f"{item_label}: 장식 그림이 없다")
    notes.append(f"장식 {len(placements)}개, 가장자리 띠 {band}칸")


def check_shop_progress(root, characters, problems):
    shops = dict(load_kind(root, "Shop", problems))
    check_ids("Shop", shops.items(), problems)
    nonnegative = lambda n: is_int(n) and n >= 0
    for key, table in shops.items():
        label = f"Shop/{key}"
        check_fields(label, table, {
            "id": (is_text, "id 필요"),
            "slotCount": (lambda n: is_int(n) and 4 <= n <= 8, "4~8칸"),
            "sellRatio": (lambda n: is_num(n) and 0 < n <= 1, "0 초과 1 이하"),
            "soulStonesPerKill": (nonnegative, "0 이상 정수"),
            "soulStonesPerBossKill": (nonnegative, "0 이상 정수"),
        }, problems)
        for field in ("gradeWeights", "bonusGradeWeights", "buyPrices"):
            values = table.get(field)
            if not isinstance(values, list) or len(values) != 5 or not all(map(nonnegative, values)):
                problems.append(f"{label}: {field} 등급별 정수 다섯 개 필요")
            elif field == "buyPrices":
                if values != sorted(values) or values[0] == 0:
                    problems.append(f"{label}: buyPrices 양수 오름차순 필요")
            elif not sum(values) or values[-1] or (field == "bonusGradeWeights" and any(values[:2])):
                problems.append(f"{label}: {field} 허용 등급 가중치 오류")
    levels = load_single(root / "Progress/hero_levels.json", problems) or {}
    maximum = levels.get("maxLevel")
    costs = levels.get("expToNext")
    if (not is_int(maximum) or maximum < 1 or not isinstance(costs, list) or len(costs) != maximum - 1
            or not all(is_int(n) and n > 0 for n in costs)):
        problems.append("Progress: maxLevel 또는 expToNext 오류")
    if not nonnegative(levels.get("expPerKill")):
        problems.append("Progress: expPerKill 음수 또는 형식 오류")
    for key, hero in characters:
        gain = hero.get("levelUp")
        if not isinstance(gain, dict) or not nonnegative(gain.get("hp")) or not all(
                is_num(gain.get(field)) and gain[field] >= 0 for field in ("atk", "def")):
            problems.append(f"Character/{key}: levelUp 오류")
    return shops


def check_stages(root, member_count, monsters, problems, notes, shops):
    stages = dict(load_kind(root, "Stage", problems))
    regions = dict(load_kind(root, "Region", problems))
    for kind, entries in (("Stage", stages), ("Region", regions)):
        check_ids(kind, entries.items(), problems)
    view = load_single(root / "View/view_rules.json", problems) or {}
    run = load_single(root / "Run/run_rules.json", problems) or {}
    fit = view.get("fitWidthMeters")
    if not is_num(fit) or fit <= 0:
        problems.append("View: fitWidthMeters 양수 필요")
        fit = 0
    if run.get("stageId") not in stages or not is_num(run.get("zoneTravelSpeed")) or run["zoneTravelSpeed"] <= 0:
        problems.append("Run: stageId 또는 zoneTravelSpeed 오류")

    percent = run.get("replayExpPercent")
    if not is_int(percent) or not 0 <= percent <= 100:
        problems.append("Run: replayExpPercent 범위 오류")
    levels = load_single(root / "Progress/hero_levels.json", problems) or {}
    max_level = levels.get("maxLevel")
    if not is_int(max_level):
        max_level = 0
    orders = [region.get("order") for region in regions.values()]
    if (not 1 <= len(regions) <= 3 or not all(is_int(value) for value in orders)
            or sorted(orders) != list(range(1, len(regions) + 1))):
        problems.append("Region: 지역 수 또는 order 연속성 오류")
    seen_slots = set()
    for key, region in regions.items():
        label = f"Region/{key}"
        if (region.get("id") != key or not is_text(region.get("name")) or not is_int(region.get("order"))
                or not 1 <= region["order"] <= 3):
            problems.append(f"{label}: id/name/order/bossStage 오류")
        if region.get("background") != "meadow_far" or region.get("light") != "day":
            problems.append(f"{label}: background/light 오류")
        ids = region.get("stages")
        if (not isinstance(ids, list) or len(ids) != 10 or not all(is_text(k) for k in ids)
                or len(ids) != len(set(ids)) or seen_slots.intersection(ids)):
            problems.append(f"{label}: stages 참조 오류")
            continue
        seen_slots.update(ids)
        if region.get("bossStage") != ids[-1]:
            problems.append(f"{label}: bossStage 마지막 칸 필요")
        if region.get("order") == 1 and ids[0] not in stages:
            problems.append(f"{label}: stages 첫 칸 파일 필요")
        for index, slot in enumerate(ids, 1):
            if slot in stages and (stages[slot].get("region"), stages[slot].get("order")) != (key, index):
                problems.append(f"{label}: stages {slot} region/order 오류")

    for key, stage in stages.items():
        label = f"Stage/{key}"
        region = stage.get("region")
        trial = stage.get("isTrial", False)
        level = stage.get("recommendedLevel")
        if not is_int(level) or not 1 <= level <= max_level:
            problems.append(f"{label}: recommendedLevel 오류")
        trial_of = stage.get("trialOf")
        original = stages.get(trial_of) if is_text(trial_of) else None
        if trial and (not original or original.get("isTrial") or
                      (original.get("region"), original.get("order")) != (region, stage.get("order"))):
            problems.append(f"{label}: trialOf 참조 오류")
        if not trial and trial_of != "":
            problems.append(f"{label}: trialOf 일반 스테이지는 빈 문자열 필요")
        listed = regions.get(region, {}).get("stages") if is_text(region) else None
        if not trial and is_text(region) and region in regions:
            expected = "regionBoss" if key == regions[region].get("bossStage") else "boss"
            if stage.get("bossKind") != expected:
                problems.append(f"{label}: bossKind는 {expected}여야 한다")
        if not isinstance(trial, bool) or not isinstance(listed, list) or (key in listed) == trial:
            problems.append(f"{label}: region 참조 오류")
        if (stage.get("id") != key or not is_text(stage.get("label")) or not is_int(stage.get("order"))
                or not 1 <= stage["order"] <= 10 or stage.get("bossKind") not in ("boss", "regionBoss")
                or not is_int(stage.get("exp")) or stage["exp"] <= 0):
            problems.append(f"{label}: 스테이지 기본 칸 오류")
        for field in ("layoutFile", "heightFile"):
            ref = stage.get(field)
            if (not is_text(ref) or not ref.startswith("Data/") or ".." in Path(ref).parts
                    or not (root.parent / (ref + ".json")).is_file()):
                problems.append(f"{label}: {field} 참조 오류")
        if not all(is_num(stage.get(k)) for k in ("xMin", "xMax", "laneZMin", "laneZMax")):
            problems.append(f"{label}: 길 범위 오류")
            continue
        low, high = stage["laneZMin"], stage["laneZMax"]
        if stage["xMin"] >= stage["xMax"] or low >= high:
            problems.append(f"{label}: 길 범위 오류")
        spots = stage.get("partySpots")
        if (not isinstance(spots, list) or len(spots) != member_count
                or not all(isinstance(p, dict) and is_num(p.get("x")) and is_num(p.get("z")) for p in spots)):
            problems.append(f"{label}: partySpots 수 또는 형식 오류")
            spots = []
        if len({(p["x"], p["z"]) for p in spots}) != len(spots):
            problems.append(f"{label}: partySpots 중복")
        zones = stage.get("zones")
        if not isinstance(zones, list) or not 1 <= len(zones) <= 8 or not all(isinstance(z, dict) for z in zones):
            problems.append(f"{label}: zones 형식 오류")
            continue
        table = stage.get("shopTable")
        if not isinstance(table, str) or table not in shops:
            problems.append(f"{label}: shopTable 참조 오류")
        else:
            bonus = sum(z["reward"]["shopBonusSlots"] for z in zones if isinstance(z.get("reward"), dict)
                        and is_int(z["reward"].get("shopBonusSlots")))
            slots = shops[table].get("slotCount")
            if is_int(slots) and slots + bonus > 8:
                problems.append(f"{label}: slotCount + 보너스가 8칸 초과")
        ids = [z.get("id") for z in zones]
        if not all(is_text(k) for k in ids) or len(set(ids)) != len(zones) or stage.get("startZone") not in ids:
            problems.append(f"{label}: 구역 id/startZone 오류")
            continue
        check_zone_graph(label, zones, stage["startZone"], problems)
        if sorted(z["order"] for z in zones if is_int(z.get("order"))) != list(range(1,len(zones)+1)):
            problems.append(f"{label}: 구역 order 오류")
        if sum(z.get("kind") == "boss" for z in zones) != 1:
            problems.append(f"{label}: 보스 수 오류")
        intervals = []
        for z in zones:
            kind, links = z.get("kind"), z.get("links")
            if kind not in ("main","deadend","boss") or z.get("background") not in ("meadow_path","stream_bridge","rocky_grove","camp_flags"):
                problems.append(f"{label}: 구역 종류/배경 오류")
            if (not isinstance(links, list) or any(k not in ids for k in links)
                    or (kind in ("boss", "deadend") and links) or (kind == "main" and not links)):
                problems.append(f"{label}: links 오류")
            if all(is_num(z.get(k)) for k in ("x","length","anchorX")):
                x, length = z["x"], z["length"]
                anchor = z["anchorX"] or length/2
                if not (0 < length <= fit and stage["xMin"] <= x < x+length <= stage["xMax"] and 0 < anchor < length):
                    problems.append(f"{label}: 구역 범위 오류")
                intervals.append((x,x+length))
                if any(not (0 <= anchor+p["x"] < length and low <= (low+high)/2+p["z"] <= high) for p in spots):
                    problems.append(f"{label}: 길 밖 자리")
            else:
                problems.append(f"{label}: 구역 좌표 형식 오류")
            reward = z.get("reward")
            if (not isinstance(reward, dict)
                    or any(not is_int(reward.get(k)) or reward[k] < 0 or (kind != "deadend" and reward[k] != 0)
                           for k in ("soulStones", "shopBonusSlots"))):
                problems.append(f"{label}: reward 오류")
            check_zone_waves(f"{label}/{z['id']}", z, trial, monsters, problems)
        intervals.sort()
        if any(first[1] > second[0] for first,second in zip(intervals,intervals[1:])):
            problems.append(f"{label}: 구역 겹침")
    notes.append(f"스테이지 {len(stages)}개, 지역 {len(regions)}개")


def check_zone_graph(label, zones, start, problems):
    by_id = {zone["id"]: zone for zone in zones}
    cells, edges = set(), set()
    for zone in zones:
        col, row = zone.get("mapCol"), zone.get("mapRow")
        if not (is_int(col) and 0 <= col <= 6 and is_int(row) and -1 <= row <= 1):
            problems.append(f"{label}/{zone['id']}: mapCol/mapRow 범위 오류")
        elif (col, row) in cells:
            problems.append(f"{label}/{zone['id']}: 맵 자리 중복")
        else:
            cells.add((col, row))
        links = zone.get("links")
        if isinstance(links, list):
            edges.update(tuple(sorted((zone["id"], other))) for other in links if is_text(other) and other in by_id)
    if len(edges) > 12:
        problems.append(f"{label}: 무방향 선 {len(edges)}개 — 12개 이하여야 한다")

    visited, pending = set(), [start]
    while pending:
        key = pending.pop()
        if key in visited:
            continue
        visited.add(key)
        zone = by_id[key]
        links = zone.get("links")
        if zone.get("kind") != "deadend" and isinstance(links, list):
            pending.extend(k for k in links if is_text(k) and k in by_id and k not in visited)
    if len(visited) != len(zones):
        problems.append(f"{label}: 시작점에서 갈 수 없는 구역 {sorted(by_id.keys() - visited)}")


def check_zone_waves(label, zone, trial, monsters, problems, lab=False):
    kind = zone.get("kind")
    lo, hi = (1, 3) if trial else (1, 2) if kind == "deadend" else (2, 3)
    if lab:
        lo = hi = {"z1": 4, "z2": 7, "z3": 8, "z4": 9, "d1": 8}.get(zone["id"], 0)
    for key in ("waveGapSeconds", "entryInterval"):
        if (lab or key in zone) and (not is_num(zone.get(key)) or not 0 < zone[key] < float("inf")):
            problems.append(f"{label}: {key}는 양수여야 한다")
    waves = zone.get("waves")
    if not isinstance(waves, list) or not lo <= len(waves) <= hi:
        expected = str(lo) if lo == hi else f"{lo}~{hi}"
        problems.append(f"{label}: 웨이브 수는 {expected}개여야 한다")
        return
    sides = ("threeSides",) if lab and zone["id"] == "z1" else ("left", "right", "both")
    for number, wave in enumerate(waves, 1):
        enemies = wave.get("enemies") if isinstance(wave, dict) else None
        if not isinstance(enemies, list) or not enemies:
            problems.append(f"{label}: enemies 형식 오류")
            continue
        count, has_boss = 0, False
        for enemy in enemies:
            if (not isinstance(enemy, dict) or not is_text(enemy.get("monster")) or enemy["monster"] not in monsters
                    or not is_int(enemy.get("count")) or enemy["count"] < 1 or enemy.get("side") not in sides
                    or any(not is_num(enemy.get(k)) or not 0 < enemy[k] < float("inf")
                           for k in ("hpScale", "damageScale"))):
                problems.append(f"{label} 웨이브 {number}: waves enemy 오류")
                continue
            count += enemy["count"]
            if "boss" in monsters[enemy["monster"]]:
                has_boss = True
        if not 3 <= count <= 12:
            problems.append(f"{label} 웨이브 {number}: 적 수 {count} — 3~12여야 한다")
        if kind != "boss" and has_boss:
            problems.append(f"{label}: 일반 구역에 보스 몬스터가 있다")
        if kind == "boss" and number < len(waves) and has_boss:
            problems.append(f"{label}: 마지막 웨이브 전에 보스가 있다")
        if kind == "boss" and number == len(waves) and not has_boss:
            problems.append(f"{label}: 보스 구역 마지막 웨이브에 보스가 없다")


def check_bag(root, items, characters, problems, notes):
    """F5: 등급 파일, 가방 규칙(4×4, 시작 칸, 아이템이 들어감), 등급 경험치."""
    grades = load_single(root / "Grade" / "grades.json", problems)
    if grades is not None:
        grade_list = grades.get("grades")
        if not isinstance(grade_list, list) or len(grade_list) != 5:
            problems.append("Grade/grades.json: 'grades' — 등급 5개의 목록이어야 한다")
        else:
            seen, prev_mult = set(), None
            for i, grade in enumerate(grade_list):
                label = f"Grade/grades.json grades[{i}]"
                if not isinstance(grade, dict):
                    problems.append(f"{label}: 객체여야 한다")
                    continue
                check_fields(label, grade, {
                    "id": (is_text, "글자여야 한다"),
                    "name": (is_text, "글자여야 한다"),
                    "color": (lambda v: isinstance(v, str) and COLOR.fullmatch(v), "#rrggbb여야 한다"),
                    "mult": (lambda v: is_num(v) and v > 0, "0보다 커야 한다"),
                }, problems)
                if not is_int(grade.get("dupExp")) or grade["dupExp"] <= 0:
                    problems.append(f"{label}: dupExp 양의 정수 필요")
                threshold = grade.get("expToNext")
                if not is_int(threshold) or (threshold != 0 if i == 4 else threshold <= 0):
                    problems.append(f"{label}: expToNext 오류")
                gid, mult = grade.get("id"), grade.get("mult")
                if is_text(gid) and gid in seen:
                    problems.append(f"Grade/grades.json: id '{gid}' 중복")
                seen.add(gid)
                if is_num(mult) and prev_mult is not None and mult <= prev_mult:
                    problems.append(f"{label}: 'mult' = {mult!r} — 앞 등급({prev_mult!r})보다 커야 한다")
                if is_num(mult):
                    prev_mult = mult
            notes.append(f"등급 {len(grade_list)}개")

    bag = load_single(root / "Bag" / "bag_rules.json", problems)
    if bag is not None:
        label = "Bag/bag_rules.json"
        check_fields(label, bag, {
            "bagWidth": (lambda v: v == SHAPE_SIZE and is_int(v), f"{SHAPE_SIZE}여야 한다(게임 기획서 S5 4×4)"),
            "bagHeight": (lambda v: v == SHAPE_SIZE and is_int(v), f"{SHAPE_SIZE}여야 한다(게임 기획서 S5 4×4)"),
            "startCell": (lambda v: isinstance(v, dict) and is_int(v.get("x")) and is_int(v.get("y")), "정수 {x, y}여야 한다"),
            "autoEquip": (lambda v: isinstance(v, dict) and is_num(v.get("hpWeight")) and v["hpWeight"] >= 0
                          and is_num(v.get("shieldWeight")) and v["shieldWeight"] >= 0,
                          "{hpWeight, shieldWeight} 0 이상 수여야 한다"),
        }, problems)
        width, height, start = bag.get("bagWidth"), bag.get("bagHeight"), bag.get("startCell")
        if is_int(width) and is_int(height) and isinstance(start, dict) and is_int(start.get("x")) and is_int(start.get("y")):
            sx, sy = start["x"], start["y"]
            if not (0 <= sx < width and 0 <= sy < height):
                problems.append(f"{label}: 'startCell' ({sx}, {sy}) — 가방({width}×{height}) 안이어야 한다")
            shapes = {d.get("id"): d.get("shape") for _, d in items}
            for item_id, shape in shapes.items():
                cells = shape_cells(shape)
                if cells is not None and any(x >= width or y >= height for x, y in cells):
                    problems.append(f"Item/{item_id}.json: 'shape' — 회전 0에서 가방({width}×{height})에 들어가지 않는다")
            for stem, data in characters:
                cells = shape_cells(shapes.get(data.get("startItem")))
                if cells is not None and any(not (0 <= sx + x < width and 0 <= sy + y < height) for x, y in cells):
                    problems.append(f"Character/{stem}.json: 시작 아이템 '{data.get('startItem')}'이 시작 칸 ({sx}, {sy})에서 "
                                    f"가방에 들어가지 않는다")

def shape_cells(shape):
    """정수 {x, y} 목록이면 (x, y) 목록, 아니면 None(형식 문제는 check_shape가 적는다)."""
    if not isinstance(shape, list) or not shape or not all(
            isinstance(c, dict) and is_int(c.get("x")) and is_int(c.get("y")) for c in shape):
        return None
    return [(c["x"], c["y"]) for c in shape]


def check_item_combat(label, data, problems):
    """F3 아이템 칸: mode, shape, power·interval·range, 효과, 대상, 파동 값, icon."""
    mode = data.get("mode")
    if mode not in MODES:
        problems.append(f"{label}: 'mode' = {mode!r} — {'·'.join(MODES)} 중 하나여야 한다")
    check_shape(label, data.get("shape"), problems)
    for name in ("power", "interval", "range"):
        v = data.get(name)
        if not is_num(v):
            problems.append(f"{label}: '{name}' = {v!r} — 수여야 한다")
        elif mode == "passive" and v != 0:
            problems.append(f"{label}: '{name}' = {v!r} — passive면 0이어야 한다")
        elif mode in MODES and mode != "passive" and v <= 0:
            problems.append(f"{label}: '{name}' = {v!r} — 발동 아이템은 0보다 커야 한다")
    check_effect(label, data, "baseEffect", "baseValue", BASE_EFFECTS, problems)
    bonus = data.get("bonusEffect")
    check_effect(label, data, "bonusEffect", "bonusValue", BONUS_EFFECTS, problems)
    if bonus in COUNT_EFFECTS and is_num(data.get("bonusValue")) and data["bonusValue"] != int(data["bonusValue"]):
        problems.append(f"{label}: 'bonusValue' = {data['bonusValue']!r} — {bonus}는 정수여야 한다")
    target = data.get("bonusTarget")
    if target not in BONUS_TARGETS:
        problems.append(f"{label}: 'bonusTarget' = {target!r} — \"\", attack, 발동 방식 이름(passive 제외) 중 하나여야 한다")
    elif bonus == "" and target != "":
        problems.append(f"{label}: 'bonusTarget' = {target!r} — bonusEffect가 비면 \"\"여야 한다")
    if not isinstance(data.get("bonusNeedsAdjacent"), bool):
        problems.append(f"{label}: 'bonusNeedsAdjacent' = {data.get('bonusNeedsAdjacent')!r} — true/false여야 한다")
    for name in ("effectInterval", "effectRadius"):
        v = data.get(name)
        if not is_num(v):
            problems.append(f"{label}: '{name}' = {v!r} — 수여야 한다")
        elif bonus == "pulse" and v <= 0:
            problems.append(f"{label}: '{name}' = {v!r} — pulse면 0보다 커야 한다")
        elif bonus != "pulse" and v != 0:
            problems.append(f"{label}: '{name}' = {v!r} — pulse가 아니면 0이어야 한다")
    if not isinstance(data.get("icon"), str):
        problems.append(f"{label}: 'icon' = {data.get('icon')!r} — 글자여야 한다(비면 이름 표시)")


def check_effect(label, data, kind_field, value_field, allowed, problems):
    kind, value = data.get(kind_field), data.get(value_field)
    if kind != "" and kind not in allowed:
        problems.append(f"{label}: '{kind_field}' = {kind!r} — \"\" 또는 {'·'.join(allowed)} 중 하나여야 한다")
    if not is_num(value):
        problems.append(f"{label}: '{value_field}' = {value!r} — 수여야 한다")
    elif kind == "" and value != 0:
        problems.append(f"{label}: '{value_field}' = {value!r} — {kind_field}가 비면 0이어야 한다")
    elif kind != "" and value <= 0:
        problems.append(f"{label}: '{value_field}' = {value!r} — 0보다 커야 한다")


def check_shape(label, shape, problems):
    """칸 1~16개, 0 ≤ x, y ≤ 3, 겹침 없음, 상하좌우로 이어짐."""
    if not isinstance(shape, list) or not shape or not all(
            isinstance(c, dict) and is_int(c.get("x")) and is_int(c.get("y")) for c in shape):
        problems.append(f"{label}: 'shape' — 정수 {{x, y}} 칸 1개 이상의 목록이어야 한다")
        return
    cells = [(c["x"], c["y"]) for c in shape]
    if len(cells) > SHAPE_MAX_CELLS:
        problems.append(f"{label}: 'shape' 칸 {len(cells)}개 — {SHAPE_MAX_CELLS}개 이하여야 한다")
    if any(not (0 <= x < SHAPE_SIZE and 0 <= y < SHAPE_SIZE) for x, y in cells):
        problems.append(f"{label}: 'shape' {cells} — 4×4 밖 칸이 있다(0 ≤ x, y ≤ 3)")
    if len(set(cells)) != len(cells):
        problems.append(f"{label}: 'shape' {cells} — 겹친 칸이 있다")
    seen, stack = {cells[0]}, [cells[0]]
    unique = set(cells)
    while stack:
        x, y = stack.pop()
        for n in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if n in unique and n not in seen:
                seen.add(n)
                stack.append(n)
    if seen != unique:
        problems.append(f"{label}: 'shape' {cells} — 상하좌우로 이어지지 않은(끊긴) 칸이 있다")


def check_monsters(root, monsters, problems):
    """일반 몬스터·우두머리 행동과 구역 웨이브 등장 규칙."""
    positive = (lambda v: is_num(v) and v > 0, "0보다 커야 한다")
    ratio = (lambda v: is_num(v) and 0 < v <= 1, "0보다 크고 1 이하여야 한다")
    count = (lambda v: is_int(v) and v >= 1, "1 이상 정수여야 한다")
    color = (lambda v: isinstance(v, str) and COLOR.fullmatch(v), "#rrggbb여야 한다")
    groups = {
        "contact": {"interval": positive},
        "projectile": {"range": positive, "approachRatio": ratio, "retreatRatio": ratio, "interval": positive,
                       "shotSpeed": positive, "shotTravelScale": positive, "shotHitRadius": positive, "shotColor": color},
        "charge": {"triggerRange": positive, "rallyRadius": positive, "rallyMax": count, "windupSeconds": positive,
                   "dashSeconds": positive, "dashSpeed": positive, "dashHitRadius": positive, "recoverSeconds": positive,
                   "cooldown": positive},
        "bomb": {"fuseDistance": positive, "fuseSeconds": positive, "blastRadius": positive, "swarmTriggerRange": positive,
                 "swarmSeconds": positive, "swarmSpeed": positive, "flockRadius": positive, "separationRadius": positive,
                 "cohesion": ratio, "alignment": ratio, "separation": positive, "steerRate": positive, "groupSize": count,
                 "groupSpread": positive},
    }
    group_of = {"contact": "contact", "armored": "contact", "projectile": "projectile", "charge": "charge", "bomb": "bomb"}

    for stem, data in monsters.items():
        label = f"Monster/{stem}.json"
        check_fields(label, data, {
            "id": (is_text, "글자여야 한다"),
            "name": (is_text, "글자여야 한다"),
            "behavior": (lambda v: is_text(v) and v in group_of, f"{'·'.join(group_of)} 중 하나여야 한다"),
            "hp": positive,
            "damage": (lambda v: is_num(v) and v >= 0, "0 이상이어야 한다"),
            "speed": positive,
            "radius": positive,
            "contactGap": (lambda v: is_num(v) and v >= 0, "0 이상이어야 한다"),
            "color": color,
        }, problems)
        if "viewScale" in data:
            check_fields(label, data, {"viewScale": positive}, problems)
        if "tint" in data:
            check_fields(label, data, {"tint": color}, problems)
        if "boss" in data:
            check_boss(label, data["boss"], monsters, problems)
        behavior = data.get("behavior")
        group = group_of.get(behavior) if is_text(behavior) else None
        if group is None:
            continue
        if not isinstance(data.get(group), dict):
            problems.append(f"{label}: 행동 '{data['behavior']}'에 필요한 '{group}' 칸 묶음이 없다")
            continue
        fields = groups[group]
        if group == "projectile" and data.get("id") in ("mushroom", "mushroom_chief"):
            # 두 버섯은 후퇴하지 않는다. 다른 투사체 적의 후퇴 비율은 계속 양수다.
            fields = dict(fields, retreatRatio=(lambda v: is_num(v) and v == 0, "후퇴를 끈 0이어야 한다"))
        check_fields(f"{label} {group}", data[group], fields, problems)
        if group == "projectile" and all(is_num(data[group].get(k)) for k in ("approachRatio", "retreatRatio")) \
                and data[group]["retreatRatio"] >= data[group]["approachRatio"]:
            problems.append(f"{label} projectile: retreatRatio가 approachRatio보다 작아야 한다")
    check_ids("Monster", monsters.items(), problems)
    if not MONSTER_RANGE[0] <= len(monsters) <= MONSTER_RANGE[1]:
        problems.append(f"Monster: {len(monsters)}개 — {MONSTER_RANGE[0]}~{MONSTER_RANGE[1]}개여야 한다")

    spawn = load_single(root / "Spawn" / "spawn_rules.json", problems)
    if spawn is None:
        return
    label = "Spawn/spawn_rules.json"
    check_fields(label, spawn, {
        "spawnMargin": (lambda v: is_num(v) and v >= 0, "0 이상이어야 한다"),
        "fieldEdgeMargin": (lambda v: is_num(v) and v >= 0, "0 이상이어야 한다"),
        "initialAttackDelay": (lambda v: is_num(v) and v >= 0, "0 이상인 초여야 한다"),
        "entryInterval": positive,
        "entryDepthMargin": positive,
    }, problems)
    for field in ("spawnEndGap", "burningIntervalScale", "burningSpread", "burningTypeWeights", "heading", "recycle"):
        if field in spawn:
            problems.append(f"{label}: 지운 칸 {field}가 남아 있다")


def check_boss(label, boss, monsters, problems):
    if not isinstance(boss, dict) or boss.get("kind") != "chief":
        problems.append(f"{label}: boss.kind는 chief여야 한다")
        return
    patterns = boss.get("patterns")
    if not isinstance(patterns, list) or not 1 <= len(patterns) <= 2:
        problems.append(f"{label}: boss.patterns는 1~2개여야 한다")
        return
    positive = (lambda v: is_num(v) and v > 0, "0보다 커야 한다")
    count = (lambda v: is_int(v) and v >= 1, "1 이상 정수여야 한다")
    for pattern in patterns:
        if not isinstance(pattern, dict) or pattern.get("type") not in ("roar", "summon"):
            problems.append(f"{label}: 보스 패턴 type 오류")
            continue
        fields = {"interval": positive, "windup": (lambda v: is_num(v) and v >= 0, "0 이상이어야 한다")}
        if pattern["type"] == "summon":
            fields.update(count=count, maxAlive=count, hpScale=positive, damageScale=positive)
            target = pattern.get("monster")
            if not is_text(target) or target not in monsters or "boss" in monsters[target]:
                problems.append(f"{label}: summon.monster는 등록된 일반 몬스터여야 한다")
        check_fields(f"{label} {pattern['type']}", pattern, fields, problems)


def check_sprites(art_root, characters, monsters, problems, notes):
    """그림 넣기 D절: 그림 키 형식, 키가 있으면 그림 파일, 몬스터 sprite 칸 필수와 moveStyle, AIGenerated/ PNG 이름 유일성."""
    generated = art_root / "AIGenerated"
    character_filled = 0
    for stem, data in characters:
        key = data.get("sprite")
        if not (isinstance(key, str) and SPRITE_KEY.fullmatch(key)) or key == "":
            continue
        character_filled += 1
        for side in ("front", "back"):
            path = generated / "Characters" / key / side / f"{key}_{side}.png"
            if not path.is_file():
                problems.append(f"Character/{stem}.json: sprite '{key}'의 그림 {path.relative_to(art_root)}이 없다")
        motion = data.get("motion")
        label = f"Character/{stem}.json: motion"
        if not isinstance(motion, dict):
            problems.append(f"{label}은 클립 fps·장 수·타격 프레임 묶음이어야 한다")
            continue
        valid = (is_int(motion.get("fps")) and motion["fps"] > 0
                 and is_int(motion.get("walkFrames")) and 6 <= motion["walkFrames"] <= 8
                 and is_int(motion.get("attackFrames")) and 4 <= motion["attackFrames"] <= 6)
        if not valid:
            problems.append(f"{label}: fps > 0, walkFrames 6~8, attackFrames 4~6 정수가 필요하다")
            continue
        for field in ("hitFront", "hitBack"):
            if not (is_int(motion.get(field)) and 0 <= motion[field] < motion["attackFrames"]):
                problems.append(f"{label}.{field}: 공격 프레임 범위 안 정수여야 한다(0부터)")
        for clip, count in (("walk", motion["walkFrames"]), ("attack", motion["attackFrames"])):
            for side in ("front", "back"):
                folder = generated / "Characters" / key / f"{clip}_{side}"
                expected = {f"{key}_{clip}_{side}_{i:02}.png" for i in range(count)}
                actual = {p.name for p in folder.glob("*.png")}
                if actual != expected:
                    problems.append(f"{label}: {clip}_{side} 프레임 목록이 데이터와 다르다")
    monster_filled = 0
    for stem, data in monsters:
        label = f"Monster/{stem}.json"
        if "sprite" not in data:
            problems.append(f"{label}: 'sprite' 칸이 없다(비면 임시 도형, 칸은 모든 몬스터 파일에 있어야 한다)")
        else:
            key = data["sprite"]
            if not (isinstance(key, str) and SPRITE_KEY.fullmatch(key)):
                problems.append(f"{label}: 'sprite' = {key!r} — 비거나 [a-z0-9_]+여야 한다")
            elif key != "":
                monster_filled += 1
                path = generated / "Monsters" / key / f"{key}.png"
                if not path.is_file():
                    problems.append(f"{label}: sprite '{key}'의 그림 {path.relative_to(art_root)}이 없다")
        if data.get("moveStyle") not in MOVE_STYLES:
            problems.append(f"{label}: 'moveStyle' = {data.get('moveStyle')!r} — {'·'.join(MOVE_STYLES)} 중 하나여야 한다")
    seen = {}
    for path in sorted(generated.rglob("*.png")) if generated.is_dir() else []:
        if path.name in seen:
            problems.append(f"AIGenerated: 그림 이름 '{path.name}' 중복 — {seen[path.name]}, {path.relative_to(art_root)}")
        else:
            seen[path.name] = path.relative_to(art_root)
    notes.append(f"그림 키 캐릭터 {character_filled}/{len(characters)}, 몬스터 {monster_filled}/{len(monsters)}")


FEEDBACK_BEHAVIORS = ("contact", "projectile", "charge", "armored", "bomb")


def check_feedback(root, problems):
    """Feedback/feedback_rules.json(F6 데이터 스키마): 칸 모두, 범위, 색 형식, alwaysShowBehaviors."""
    rules = load_single(root / "Feedback" / "feedback_rules.json", problems)
    if rules is None:
        return
    label = "Feedback/feedback_rules.json"
    positive = (lambda v: is_num(v) and v > 0, "0보다 커야 한다")
    non_negative = (lambda v: is_num(v) and v >= 0, "0 이상이어야 한다")
    color = (lambda v: isinstance(v, str) and COLOR.fullmatch(v), "#rrggbb여야 한다")
    groups = {
        "damageNumber": {
            "lifetime": positive, "risePx": non_negative,
            "fadeStartRatio": (lambda v: is_num(v) and 0 <= v <= 1, "0~1이어야 한다"),
            "offsetPx": (is_num, "수여야 한다"), "fontSizePx": positive,
            "maxActive": (lambda v: is_int(v) and 1 <= v <= 200, "1~200 정수여야 한다"),
            "textColor": color, "outlineColor": color,
        },
        "hpLoss": {"holdSeconds": non_negative, "shrinkSeconds": positive, "color": color},
        "shake": {"amplitudePx": (lambda v: is_int(v) and 0 <= v <= 4, "0~4 정수여야 한다"),
                  "seconds": non_negative, "minInterval": non_negative},
        "haptic": {"enabled": (lambda v: isinstance(v, bool), "true/false여야 한다"), "minInterval": non_negative},
        "monsterHp": {
            "alwaysShowBehaviors": (lambda v: isinstance(v, list) and all(isinstance(b, str) for b in v), "글자 목록이어야 한다"),
            "lingerSeconds": non_negative,
            "maxActive": (lambda v: is_int(v) and 0 <= v <= 400, "0~400 정수여야 한다"),
            "widthPx": (lambda v: is_int(v) and v > 0, "0보다 큰 정수여야 한다"),
            "heightPx": (lambda v: is_int(v) and v > 0, "0보다 큰 정수여야 한다"),
            "offsetPx": (is_num, "수여야 한다"), "fillColor": color, "backColor": color,
        },
    }
    for group, spec in groups.items():
        data = rules.get(group)
        if not isinstance(data, dict):
            problems.append(f"{label}: '{group}' 칸 묶음이 없다")
            continue
        check_fields(f"{label} {group}", data, spec, problems)
    behaviors = (rules.get("monsterHp") or {}).get("alwaysShowBehaviors")
    if isinstance(behaviors, list):
        for b in behaviors:
            if b not in FEEDBACK_BEHAVIORS:
                problems.append(f"{label} monsterHp: alwaysShowBehaviors '{b}' — {list(FEEDBACK_BEHAVIORS)} 중 하나여야 한다")
        if any(b not in behaviors for b in FEEDBACK_BEHAVIORS):
            problems.append(f"{label} monsterHp: 다섯 행동 모두 alwaysShowBehaviors에 있어야 한다")
        if len(set(b for b in behaviors if isinstance(b, str))) != len(behaviors):
            problems.append(f"{label} monsterHp: alwaysShowBehaviors {behaviors} — 중복이 없어야 한다")


def load_single(path, problems):
    label = f"{path.parent.name}/{path.name}"
    if not path.is_file():
        problems.append(f"{label}: 파일이 없다")
        return None
    try:
        data = json.loads(path.read_text(encoding="utf-8"))
    except ValueError as e:
        problems.append(f"{label}: JSON 형식 오류: {e}")
        return None
    if not isinstance(data, dict):
        problems.append(f"{label}: 최상위가 객체가 아니다")
        return None
    return data


def report(root, art_root):
    problems, notes = check(root, art_root)
    for line in notes:
        print(line)
    if problems:
        print(f"DATA: FAIL ({len(problems)}건)")
        for p in problems:
            print(f"  - {p}")
        return 1
    print("DATA: OK")
    return 0


def self_test(root, art_root):
    """틀린 데이터가 종류마다 실패하고, 지금 데이터는 통과하는지. 임시 폴더에 Resources/Data 사본과 Art/AIGenerated의 빈 PNG 자리를 만든다."""
    def edit_json(path, change):
        data = json.loads(path.read_text(encoding="utf-8"))
        change(data)
        path.write_text(json.dumps(data, ensure_ascii=False, indent=2), encoding="utf-8")

    def break_duplicate(d):
        shutil.copy(d / "Item" / "sword.json", d / "Item" / "sword_copy.json")

    def break_start_item(d):
        first = sorted((d / "Character").glob("*.json"))[0]
        edit_json(first, lambda data: data.update(startItem="no_such_item"))

    def break_character_count(d):
        sorted((d / "Character").glob("*.json"))[-1].unlink()

    def edit_item(d, name, change):
        edit_json(d / "Item" / f"{name}.json", change)

    def break_mode(d):
        edit_item(d, "sword", lambda data: data.update(mode="laser"))

    def break_interval(d):
        edit_item(d, "shortbow", lambda data: data.update(interval=0))

    def break_shape(d):
        edit_item(d, "wand", lambda data: data.update(shape=[{"x": 0, "y": 0}, {"x": 2, "y": 0}, {"x": 4, "y": 0}]))

    def break_effect(d):
        edit_item(d, "ironshield", lambda data: data.update(baseEffect="speed"))

    def break_passive_start(d):
        first = sorted((d / "Character").glob("*.json"))[0]
        edit_json(first, lambda data: data.update(startItem="ironshield"))


    def change_stage(change):
        return lambda d: edit_json(d / "Stage/stage_1_1.json", change)

    def change_region(change):
        return lambda d: edit_json(d / "Region/meadow.json", change)

    def break_member_spots(d):
        edit_json(d / "Run" / "placeholder_combat.json",
                  lambda data: data.update(memberSpots=[{"x": 0, "y": 0}] * 4))

    def break_behavior(d):
        edit_json(d / "Monster" / "slime.json", lambda data: data.update(behavior="fly"))

    def break_behavior_group(d):
        edit_json(d / "Monster" / "mushroom.json", lambda data: data.pop("projectile"))

    def break_monster_duplicate(d):
        shutil.copy(d / "Monster" / "slime.json", d / "Monster" / "slime_copy.json")

    def break_grade_mult(d):
        edit_json(d / "Grade" / "grades.json", lambda data: data["grades"][2].update(mult=1.2))

    def break_start_cell(d):
        edit_json(d / "Bag" / "bag_rules.json", lambda data: data.update(startCell={"x": 3, "y": 3}))

    def break_feedback_max(d):
        edit_json(d / "Feedback" / "feedback_rules.json", lambda data: data["damageNumber"].update(maxActive=0))

    def break_feedback_behavior(d):
        edit_json(d / "Feedback" / "feedback_rules.json", lambda data: data["monsterHp"].update(alwaysShowBehaviors=["boss"]))

    def break_feedback_color(d):
        edit_json(d / "Feedback" / "feedback_rules.json", lambda data: data["hpLoss"].update(color="red"))

    def tmp_art(d):
        return default_art_root(d) / "AIGenerated"

    def break_character_art(d):
        edit_json(d / "Character" / "bruno.json", lambda data: data.update(sprite="nobody"))

    def break_character_back(d):
        (tmp_art(d) / "Characters" / "lena" / "back" / "lena_back.png").unlink()

    def break_monster_art(d):
        edit_json(d / "Monster" / "slime.json", lambda data: data.update(sprite="ghost"))

    def break_sprite_key(d):
        edit_json(d / "Monster" / "slime.json", lambda data: data.update(sprite="../slime"))

    def break_monster_sprite_field(d):
        edit_json(d / "Monster" / "boar.json", lambda data: data.pop("sprite"))

    def break_move_style(d):
        edit_json(d / "Monster" / "puffer.json", lambda data: data.update(moveStyle="fly"))

    def change_command(change):
        return lambda d: edit_json(d / "Command/command_rules.json", change)

    def break_decor_center(d):
        edit_json(d / "Field/decor.json", lambda data: data["placements"][0].update(x=0, y=0))

    def break_decor_path(d):
        edit_json(d / "Field/decor.json", lambda data: data["placements"][0].update(
            json.loads((d / "Field/ground_path.json").read_text())["cells"][0]))

    def break_decor_sprite(d):
        edit_json(d / "Field/decor.json", lambda data: data["placements"][0].update(sprite="nobody_decor"))

    def break_decor_duplicate(d):
        edit_json(d / "Field/decor.json", lambda data: data["placements"].append(dict(data["placements"][0])))

    def break_motion_fps(d):
        edit_json(d / "Character" / "bruno.json", lambda data: data["motion"].update(fps=0))

    def break_motion_hit(d):
        edit_json(d / "Character" / "bruno.json", lambda data: data["motion"].update(hitBack=6))

    def break_motion_frames(d):
        (tmp_art(d) / "Characters/bruno/walk_front/bruno_walk_front_00.png").unlink()

    cases = [("id 중복", break_duplicate, "중복"), ("없는 startItem", break_start_item, "startItem"),
             ("캐릭터 수 4 아님", break_character_count, "Character: 3개"),
             ("구역 겹침", change_stage(lambda s: s["zones"][1].update(x=23)), "구역 겹침"),
             ("없는 link", change_stage(lambda s: s["zones"][0].update(links=["missing"])), "links"),
             ("보스 없음", change_stage(lambda s: next(z for z in s["zones"] if z["kind"] == "boss").update(kind="main")), "보스 수"),
             ("길 밖 자리", change_stage(lambda s: s["partySpots"][0].update(z=20)), "길 밖 자리"),
             ("자리 세 개", change_stage(lambda s: s["partySpots"].pop()), "partySpots"),
             ("없는 지역", change_stage(lambda s: s.update(region="missing")), "region"),
             ("없는 스테이지", change_region(lambda r: r["stages"].append("missing")), "stages"),
             ("없는 적", change_stage(lambda s: s["zones"][0]["waves"].append({"enemies": [
                 {"monster":"missing", "count":1, "hpScale":1, "damageScale":1, "side":"both"}]})), "waves enemy"),
             ("모르는 원경", change_region(lambda r: r.update(background="missing")), "background"),
             ("memberSpots 남음", break_member_spots, "memberSpots"),
             ("모르는 mode", break_mode, "'mode'"), ("interval 0인 발동 아이템", break_interval, "'interval'"),
             ("4×4 밖이거나 끊긴 shape", break_shape, "'shape'"), ("모르는 효과 종류", break_effect, "'baseEffect'"),
             ("passive 시작 아이템", break_passive_start, "passive"),
             ("다섯 밖의 행동", break_behavior, "'behavior' = 'fly'"),
             ("행동 칸 묶음 빠짐", break_behavior_group, "'projectile' 칸 묶음이 없다"),
             ("몬스터 id 중복", break_monster_duplicate, "Monster: id 'slime' 중복"),
             ("등급 배수 줄어듦", break_grade_mult, "'mult'"),
             ("전설 가중치", lambda d: edit_json(d / "Shop/shop_1_1.json",
                lambda row: row["gradeWeights"].__setitem__(4, 1)), "gradeWeights"),
             ("없는 진열표", lambda d: edit_json(d / "Stage/stage_1_1.json",
                lambda row: row.update(shopTable="missing")), "shopTable"),
             ("영웅 경험치 누락", lambda d: edit_json(d / "Progress/hero_levels.json",
                lambda row: row["expToNext"].pop()), "expToNext"),
             ("보너스 포함 9칸", lambda d: edit_json(d / "Shop/shop_1_1.json",
                lambda row: row.update(slotCount=8)), "8칸 초과"),
             ("시작 칸 (3, 3)", break_start_cell, "시작 칸 (3, 3)"),
             ("피해 숫자 maxActive 0", break_feedback_max, "damageNumber: 'maxActive'"),
             ("다섯 밖의 alwaysShowBehaviors", break_feedback_behavior, "alwaysShowBehaviors 'boss'"),
             ("색 형식 틀림", break_feedback_color, "hpLoss: 'color'"),
             ("그림 파일이 없는 캐릭터 키", break_character_art, "sprite 'nobody'의 그림"),
             ("뒤 그림만 없는 캐릭터 키", break_character_back, "lena_back.png이 없다"),
             ("그림 파일이 없는 몬스터 키", break_monster_art, "sprite 'ghost'의 그림"),
             ("형식이 틀린 키(../slime)", break_sprite_key, "'sprite' = '../slime'"),
             ("sprite 칸이 없는 몬스터", break_monster_sprite_field, "boar.json: 'sprite' 칸이 없다"),
             ("모르는 moveStyle", break_move_style, "'moveStyle' = 'fly'"),
             ("고르기 반경 0", change_command(lambda s: s.update(pickRadius=0)), "'pickRadius'"),
             ("최소 끌기 경계", change_command(lambda s: s.update(minDragFraction=s["pickRadius"])), "'minDragFraction'"),
             ("공격 거리 비율 초과", change_command(lambda s: s.update(engageRatio=1.5)), "'engageRatio'"),
             ("미등록 직업", change_command(lambda s: s["allyCommands"][0].update(role="없는 직업")), "allyCommands role"),
             ("미등록 명령", change_command(lambda s: s["allyCommands"][0].update(command="shield")), "allyCommands command"),
             ("중앙 장식", break_decor_center, "가장자리 띠 밖"),
             ("흙길 위 장식", break_decor_path, "흙길과 3칸"),
             ("없는 장식 그림", break_decor_sprite, "장식 그림이 없다"),
             ("장식 자리 중복", break_decor_duplicate, "같은 자리 중복"),
             ("동작 fps 0", break_motion_fps, "fps > 0"),
             ("동작 타격 프레임 범위 밖", break_motion_hit, "hitBack"),
             ("동작 프레임 빠짐", break_motion_frames, "walk_front 프레임 목록")]
    def change_file(path, change):
        return lambda root: edit_json(root / path, change)

    cases.extend([
        ("스킬 단계 수치 누락", change_file("Lab/classless_passives.json", lambda d: d["entries"][0].update(values=[])), "단계별 수치"),
        ("진열 중복", change_file("Lab/classless_rules.json", lambda d: d["offerItems"].__setitem__(0, d["offerItems"][1])), "원정 진열 목록"),
        ("무기 행 누락", change_file("Lab/weapon_basics.json", lambda d: d["rows"].pop()), "무기 목록 불일치"),
        ("무기 효과 오류", change_file("Lab/weapon_basics.json", lambda d: d["rows"][0].update(effect="unknown")), "효과 키 또는 기본 공격 수치 오류"),
        ("스킬 이름 누락", change_file("Localization/lab_texts.json", lambda d: d.update(entries=[row for row in d["entries"] if row["key"] != "instinct.name"])), "효과 키 누락"),
    ])

    def thirteen_edges(stage):
        # 6개 구역 중 본길 5곳에서 뒤쪽을 잇는다. 보스에서 나가는 선은 없다.
        from copy import deepcopy
        zones = stage["zones"]
        zones[:] = [z for z in zones if z["kind"] != "deadend"]
        for i in range(len(zones), 6):
            zone = deepcopy(zones[0])
            zone.update(id=f"extra{i}", order=i + 1, mapCol=i, x=80 + (i - 4) * 10, length=10)
            zones.append(zone)
        stage["xMax"] = 100
        zones[3]["length"] = 16
        ordered = [zones[i] for i in (0, 1, 2, 4, 5, 3)]
        for i, zone in enumerate(ordered):
            zone["links"] = [later["id"] for later in ordered[i + 1:]]
        del ordered[0]["links"][1:3]

    cases.extend([
        ("적 13마리", change_stage(lambda s: s["zones"][0]["waves"][0]["enemies"][0].update(count=13)), "적 수 13"),
        ("아홉 칸", change_region(lambda r: r["stages"].pop()), "stages"),
        ("지역 사이 중복", change_file("Region/forest.json", lambda r: r["stages"].__setitem__(0, "stage_1_1")), "stages"),
        ("지역 보스 종류", change_file("Stage/stage_1_10.json", lambda s: s.update(bossKind="boss")), "bossKind는 regionBoss"),
        ("맵 보스 종류", change_file("Stage/stage_1_5.json", lambda s: s.update(bossKind="regionBoss")), "bossKind는 boss"),
        ("보스 위치", change_region(lambda r: r.update(bossStage=r["stages"][0])), "bossStage"),
        ("첫 칸 파일 없음", change_region(lambda r: r["stages"].__setitem__(0, "missing")), "첫 칸 파일"),
        ("칸 순서 불일치", change_stage(lambda s: s.update(order=2)), "region/order"),
        ("시험판 원본 없음", change_file("Stage/stage_1_1_trial.json", lambda s: s.update(trialOf="missing")), "trialOf"),
        ("일반판 지역 누락", change_region(lambda r: r["stages"].__setitem__(0, "unlisted")), "region 참조"),
        ("다시 하기 비율 초과", change_file("Run/run_rules.json", lambda r: r.update(replayExpPercent=101)), "replayExpPercent"),
        ("추천 레벨 0", change_stage(lambda s: s.update(recommendedLevel=0)), "recommendedLevel"),
        ("막다른 구역 링크", change_file("Stage/stage_1_1_trial.json",
                                lambda s: next(z for z in s["zones"] if z["kind"] == "deadend").update(links=["z1"])), "links 오류"),
        ("일반 구역 보스", change_stage(lambda s: s["zones"][0]["waves"][0]["enemies"][0].update(monster="boar_chief")), "일반 구역에 보스"),
        ("버닝 칸 남음", change_file("Run/run_rules.json", lambda d: d.update(burningSeconds=10)), "지운 칸 burningSeconds"),
        ("배포 본길 웨이브 1개", change_stage(lambda s: s["zones"][0]["waves"].pop()), "웨이브 수는 2~3"),
        ("시험판 첫 구역 웨이브 누락", change_file("Lab/classless_rules.json", lambda r: r["battles"][0]["waves"].pop()), "웨이브 수는 4"),
        ("시험판 첫 구역 아래 등장 누락", change_file("Lab/classless_rules.json",
                                lambda r: r["battles"][0]["waves"][0]["enemies"][0].update(side="both")), "waves enemy"),
        ("버섯 후퇴 재활성화", change_file("Monster/mushroom.json",
                                lambda m: m["projectile"].update(retreatRatio=0.5)), "retreatRatio"),
        ("시험판 구역 누락", change_file("Lab/classless_rules.json", lambda r: r["battles"].pop()), "전투 구성 누락"),
        ("등장 간격 0", change_file("Lab/classless_rules.json", lambda r: r["battles"][1].update(entryInterval=0)), "entryInterval"),
        ("명령 전투 체력 누락", change_file("Lab/classless_rules.json", lambda r: r["battles"][0]["waves"][0]["enemies"][0].pop("hpScale")), "waves enemy"),
        ("자유 편성 반자동 피해 0", change_file("Lab/classless_rules.json",
                                lambda r: r["battles"][0]["waves"][0]["enemies"][0].update(damageScale=0)), "waves enemy"),
        ("무방향 선 13개", change_stage(thirteen_edges), "무방향 선 13개"),
        ("기본 공격 없음", change_file("Character/bruno.json", lambda d: d.pop("basicAttack")), "basicAttack 필요"),
        ("기본 공격 연쇄", change_file("Character/bruno.json", lambda d: d["basicAttack"].update(mode="chain")), "기본 공격 방식"),
        ("공용 장검", change_file("Item/sword.json", lambda d: d.update(role="공용")), "발동 아이템 직업"),
        ("지속 장비 스킬", change_file("Item/ironshield.json", lambda d: d.update(skill={})), "skill을 가질 수 없다"),
        ("스킬 쿨 0", change_file("Item/sword.json", lambda d: d["skill"].update(cooldown=0)), "'cooldown'"),
        ("시작 무기 직업", change_file("Character/bruno.json", lambda d: d.update(startItem="shortbow")), "시작 아이템 직업"),
        ("스킬 버튼 3개", change_file("Combat/combat_rules.json", lambda d: d.update(maxSkillSlots=3)), "'maxSkillSlots'"),
    ])
    failures = []
    base_problems, _ = check(root, art_root)
    if base_problems:
        failures.append("지금 데이터가 통과하지 않는다: " + "; ".join(base_problems))
    for name, breaker, expected in cases:
        with tempfile.TemporaryDirectory() as tmp:
            copy = Path(tmp) / "Resources" / "Data"
            shutil.copytree(root, copy, ignore=shutil.ignore_patterns("*.meta"))
            for png in (art_root / "AIGenerated").rglob("*.png"):
                place = tmp_art(copy) / png.relative_to(art_root / "AIGenerated")
                place.parent.mkdir(parents=True, exist_ok=True)
                place.touch()
            breaker(copy)
            problems, _ = check(copy)
            hit = [p for p in problems if expected in p]
            exit_code = subprocess.run([sys.executable, "-B", __file__, "--root", str(copy)],
                                       capture_output=True, text=True).returncode
            status = "실패함(맞음)" if hit and exit_code == 1 else "틀림"
            print(f"  {name}: exit {exit_code}, {status} — {hit[0] if hit else problems}")
            if not hit:
                failures.append(f"{name}: 기대한 문제('{expected}')가 나오지 않았다")
            if exit_code != 1:
                failures.append(f"{name}: exit {exit_code} — 1이어야 한다")
    if failures:
        print("SELF-TEST: FAIL")
        for f in failures:
            print(f"  - {f}")
        return 1
    print(f"SELF-TEST: PASS (지금 데이터 통과, 틀린 데이터 {len(cases)}종 모두 실패)")
    return 0


def main(argv):
    args = argv[1:]
    root = DEFAULT_ROOT
    art_root = None
    if "--art-root" in args:
        i = args.index("--art-root")
        if i + 1 >= len(args):
            print("--art-root 뒤에 폴더가 없다", file=sys.stderr)
            return 2
        art_root = Path(args[i + 1]).resolve()
        del args[i:i + 2]
    if "--root" in args:
        i = args.index("--root")
        if i + 1 >= len(args):
            print("--root 뒤에 폴더가 없다", file=sys.stderr)
            return 2
        root = Path(args[i + 1]).resolve()
        del args[i:i + 2]
    is_self_test = "--self-test" in args
    if is_self_test:
        args.remove("--self-test")
    if args:
        print(__doc__.strip(), file=sys.stderr)
        return 2
    if not root.is_dir():
        print(f"데이터 폴더가 없다: {root}", file=sys.stderr)
        return 2
    art_root = default_art_root(root) if art_root is None else art_root
    return self_test(root, art_root) if is_self_test else report(root, art_root)


if __name__ == "__main__":
    sys.exit(main(sys.argv))
