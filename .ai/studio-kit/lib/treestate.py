"""레포의 코드 상태 찍기와 대조. 표준 라이브러리와 git 명령만 쓴다. 읽기만 한다(객체를 쓰지 않는다).

상태 = {"commit": HEAD, "dirty": {경로: 블롭 해시 | "-"(지움)}}
  dirty는 HEAD와 다른 파일(추적 파일의 변경, 무시되지 않는 새 파일)이다. `.director/` 아래(핸드오프, 증거,
  판정 기록)는 넣지 않는다. 그래서 핸드오프나 증거만 고친 이어서 실행은 상태가 같다.
두 상태를 대조할 때는 파일 내용(블롭 해시)을 본다. 바뀐 파일을 커밋만 하면 같은 상태다.

같은 계산을 base 하네스의 리뷰 판정 기록 훅(.claude/hooks/hooklib.py tree_state)이 한다. 바꾸면 둘을 함께 고친다.
"""
import os
import subprocess

EXCLUDE = (".director/",)


def _git(root, *args, stdin=None):
    try:
        r = subprocess.run(["git", "-c", "core.quotepath=false", *args], cwd=root, input=stdin,
                           capture_output=True, text=True, timeout=60)
    except (OSError, subprocess.TimeoutExpired):
        return None
    return r.stdout if r.returncode == 0 else None


def toplevel(path):
    out = _git(path, "rev-parse", "--show-toplevel")
    return out.strip() if out else None


def _skip(path):
    return any(path == e.rstrip("/") or path.startswith(e) for e in EXCLUDE)


def tree_state(path):
    """지금 상태. git 레포가 아니거나 읽지 못하면 None."""
    root = toplevel(path)
    if not root:
        return None
    head = _git(root, "rev-parse", "HEAD")
    status = _git(root, "status", "--porcelain=v1", "-z", "--untracked-files=all")
    if head is None or status is None:
        return None
    paths, tokens = [], status.split("\0")
    i = 0
    while i < len(tokens):
        entry = tokens[i]
        i += 1
        if len(entry) < 4:
            continue
        xy, p = entry[:2], entry[3:]
        paths.append(p)
        if "R" in xy or "C" in xy:  # 이름 바꿈: 다음 칸이 옛 경로
            if i < len(tokens) and tokens[i]:
                paths.append(tokens[i])
            i += 1
    dirty = {}
    present = []
    for p in dict.fromkeys(paths):
        if _skip(p):
            continue
        if os.path.isfile(os.path.join(root, p)) or os.path.islink(os.path.join(root, p)):
            present.append(p)
        elif not os.path.exists(os.path.join(root, p)):
            dirty[p] = "-"
    if present:
        out = _git(root, "hash-object", "--stdin-paths", stdin="\n".join(present) + "\n")
        if out is None:
            return None
        for p, blob in zip(present, out.split()):
            dirty[p] = blob
    return {"commit": head.strip(), "dirty": dict(sorted(dirty.items()))}


def _blobs_at(root, commit, paths):
    """commit 안의 경로별 블롭. 없는 경로는 "-". 읽지 못하면 None."""
    if not paths:
        return {}
    out = _git(root, "ls-tree", "-r", "-z", commit, "--", *paths)
    if out is None:
        return None
    found = {}
    for line in out.split("\0"):
        if "\t" in line:
            meta, p = line.split("\t", 1)
            found[p] = meta.split()[2]
    return {p: found.get(p, "-") for p in paths}


def changed_between(path, a, b):
    """상태 a와 b 사이에 내용이 바뀐 파일(정렬된 목록). 대조하지 못하면 None(예: 커밋이 사라짐)."""
    root = toplevel(path)
    if not root or not isinstance(a, dict) or not isinstance(b, dict) or not a.get("commit") or not b.get("commit"):
        return None
    da, db = a.get("dirty") or {}, b.get("dirty") or {}
    candidates = set(da) | set(db)
    if a["commit"] != b["commit"]:
        out = _git(root, "diff", "--name-only", "-z", "--no-renames", a["commit"], b["commit"])
        if out is None:
            return None
        candidates |= {p for p in out.split("\0") if p}
    candidates = sorted(p for p in candidates if not _skip(p))
    at_a = _blobs_at(root, a["commit"], [p for p in candidates if p not in da])
    at_b = _blobs_at(root, b["commit"], [p for p in candidates if p not in db])
    if at_a is None or at_b is None:
        return None
    return [p for p in candidates if da.get(p, at_a.get(p)) != db.get(p, at_b.get(p))]
