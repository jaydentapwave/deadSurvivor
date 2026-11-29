#!/usr/bin/env python3
"""프로젝트가 명시한 asmdef 직접 참조 금지 방향을 확인한다. 0 통과, 1 위반, 2 판정 불가."""
import argparse
import json
import re
import sys
from pathlib import Path


def read_object(path):
    try:
        data = json.loads(path.read_text(encoding="utf-8-sig"))
    except (ValueError, UnicodeError) as exc:
        raise ValueError(f"{path}: {exc}") from exc
    if not isinstance(data, dict):
        raise ValueError(f"{path}: JSON 객체가 필요하다")
    return data


def names(values):
    return isinstance(values, list) and all(isinstance(v, str) and v.strip() for v in values)


def check(root):
    config = root / ".ai" / "asmdef-rules.json"
    if not config.exists():
        raise ValueError(f"미설정: {config}")
    # 키가 참조하는 쪽, 값이 그 어셈블리에서 직접 참조할 수 없는 대상이다.
    rules = read_object(config)
    if not rules or any(not src.strip() or not names(dsts) or not dsts for src, dsts in rules.items()):
        raise ValueError(f"{config}: 금지 방향을 하나 이상 적는다 (어셈블리 이름 → 대상 이름 목록)")
    pairs = sorted({(src, dst) for src, dsts in rules.items() for dst in dsts})
    required = {name for pair in pairs for name in pair}

    definitions = {}
    guid_names = {}
    for folder in ("Assets", "Packages"):
        for path in sorted((root / folder).rglob("*.asmdef")):
            data = read_object(path)
            name, references = data.get("name"), data.get("references", [])
            if not isinstance(name, str) or not name.strip() or not names(references):
                raise ValueError(f"{path}: name 또는 references 형식 오류")
            if name in definitions:
                raise ValueError(f"{path}: 중복 어셈블리 {name} ({definitions[name][0]})")
            definitions[name] = (path.relative_to(root), references)
            meta = path.with_suffix(".asmdef.meta")
            if not meta.is_file() and name not in required:
                continue
            if not meta.is_file():
                raise ValueError(f"{meta}: {name}의 GUID 파일이 없다")
            match = re.search(r"^guid:[ \t]*([0-9a-fA-F]{32})[ \t]*$", meta.read_text(encoding="utf-8-sig"), re.M)
            if not match:
                if name in required:
                    raise ValueError(f"{meta}: {name}의 GUID를 읽을 수 없다")
                continue
            guid = match.group(1).lower()
            if guid in guid_names:
                raise ValueError(f"{meta}: {name}과 {guid_names[guid]}의 GUID가 같다")
            guid_names[guid] = name

    missing = required.difference(definitions)
    if missing:
        raise ValueError(f"{config}: 찾을 수 없는 어셈블리 {', '.join(sorted(missing))}")

    targets = {}
    unresolved = 0
    for src in rules:
        path, references = definitions[src]
        targets[src] = set()
        for ref in references:
            if ref.startswith("GUID:"):
                guid = ref[5:].lower()
                if not re.fullmatch(r"[0-9a-f]{32}", guid):
                    raise ValueError(f"{path}: 잘못된 GUID 참조 {ref}")
                if guid not in guid_names:
                    unresolved += 1
                    continue
                ref = guid_names[guid]
            targets[src].add(ref)

    violations = [f"{definitions[src][0]}: {src} → {dst}" for src, dst in pairs if dst in targets[src]]
    for message in violations:
        print(message)
    print(f"검사 {len(definitions)}개, 규칙 적용 {len(pairs)}개, 위반 {len(violations)}개, 미해결 GUID 참조 {unresolved}개")
    return 1 if violations else 0


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path(__file__).resolve().parents[1], help="Unity 프로젝트 폴더")
    try:
        sys.exit(check(parser.parse_args().root))
    except (OSError, ValueError) as error:
        print(f"판정 불가: {error}", file=sys.stderr)
        sys.exit(2)
