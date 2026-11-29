#!/usr/bin/env python3
"""UserPromptSubmit: inject context-specific rule files only when the prompt mentions related keywords.

Each area CLAUDE.md always loads its core rules via @import. The rest are injected by this hook
according to .ai/inject.tsv (tab-separated, lines starting with # are comments):
    <rule file path from repo root>  <label>  <English regex>  <Korean regex>
English regexes are matched against the lower-cased prompt, Korean ones against the original.
Use "-" for an empty regex column. Area setups (/unity-setup etc.) append their own lines.

Rule text is inlined only up to a budget (BUDGET characters, env STUDIO_KIT_INJECT_BUDGET). Matching rules are
ranked by how many times their keywords occur in the prompt; the best matches are inlined while they fit and the
rest become one line each that names the file to read. Without a budget a long prompt (a director step brief)
matched seven rules at once, the host cut the oversized output down to a preview of the first rule, and the rules
the step actually needed were dropped.
"""
import os
import re
import sys
import tempfile

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import hooklib  # noqa: E402


# 사람이 쓴 입력이 아닌 것(백그라운드 작업 알림, 하위 에이전트 보고)에는 넣지 않는다. 보고 글에 "PR", "브랜치" 같은
# 낱말이 있다고 규칙 전문(수십 KB)을 넣으면 그 일에 필요 없는 글이 호출마다 다시 읽힌다.
NOT_A_REQUEST = ("[SYSTEM NOTIFICATION", "<task-notification>", "<system-reminder>")
# 한 번에 본문으로 넣는 글자 수 상한. 넘는 규칙은 "이 파일을 읽어라" 한 줄이 된다.
BUDGET = 8000


def budget():
    try:
        return max(0, int(os.environ.get("STUDIO_KIT_INJECT_BUDGET", BUDGET)))
    except ValueError:
        return BUDGET


def hits(pattern, text):
    if not pattern or pattern == "-":
        return 0
    return sum(1 for _ in re.finditer(pattern, text))


def seen_file(session):
    name = re.sub(r"[^A-Za-z0-9_-]", "", session)[:64]
    return os.path.join(tempfile.gettempdir(), f"studio-kit-inject-{name}.txt") if name else None


def main():
    data = hooklib.read_input()
    prompt = data.get("prompt") or ""
    table = os.path.join(hooklib.PROJECT_DIR, ".ai", "inject.tsv")
    if not prompt or not os.path.isfile(table):
        return
    if any(mark in prompt[:400] for mark in NOT_A_REQUEST):
        return
    # 같은 세션에서 이미 넣은 규칙은 두 번째부터 경로만 알린다(세션 id가 없으면 늘 전문).
    record = seen_file(str(data.get("session_id") or ""))
    seen = set()
    if record and os.path.isfile(record):
        with open(record, encoding="utf-8") as sf:
            seen = set(sf.read().split("\n"))
    lower = prompt.lower()
    matched = []                     # (걸린 횟수, 표의 순서, 경로, 라벨)
    with open(table, encoding="utf-8") as f:
        for order, line in enumerate(f):
            line = line.rstrip("\n")
            if not line.strip() or line.startswith("#"):
                continue
            cols = (line.split("\t") + ["", "", ""])[:4]
            path, label, en, ko = cols
            try:
                count = hits(en, lower) + hits(ko, prompt)
            except re.error:
                continue
            if count and os.path.isfile(os.path.join(hooklib.PROJECT_DIR, path)):
                matched.append((count, order, path, label or path))
    # 많이 걸린 규칙부터 본문으로 넣는다. 나오는 순서는 표의 순서를 지킨다.
    left = budget()
    inline = {}
    for count, order, path, label in sorted(matched, key=lambda m: (-m[0], m[1])):
        if path in seen:
            continue
        try:
            with open(os.path.join(hooklib.PROJECT_DIR, path), encoding="utf-8") as rf:
                text = rf.read()
        except (OSError, UnicodeError):
            continue
        if len(text) <= left:
            inline[path] = text
            left -= len(text)
    parts = []
    for count, order, path, label in sorted(matched, key=lambda m: m[1]):
        if path in seen:
            parts.append(f"[Auto-injected: {label} — already injected this session; re-read {path} if needed]")
        elif path in inline:
            seen.add(path)
            parts.append(f"[Auto-injected: {label} — prompt mentioned related keywords]\n{inline[path]}")
        else:
            # 본문을 넣지 않았으므로 "이미 넣음"으로 기록하지 않는다. 다음 입력에서 자리가 나면 본문이 들어간다.
            parts.append(f"[Auto-injected: {label} — applies to this request but was not inlined (size budget); "
                         f"read {path} before working on what it covers]")
    if record and parts:
        try:
            with open(record, "w", encoding="utf-8") as sf:
                sf.write("\n".join(sorted(seen)))
        except OSError:
            pass
    if parts:
        hooklib.add_context("UserPromptSubmit", "\n\n".join(parts))


if __name__ == "__main__":
    main()
