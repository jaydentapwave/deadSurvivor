"""Shared helpers for this project's Claude Code hooks (python3 only, no third-party packages).

Every hook reads the hook input JSON from stdin and, when it has something to say,
prints one JSON object on stdout. Hooks never raise: on unexpected input they stay silent,
except guards, which ask the user instead of silently allowing.
"""
import json
import os
import re
import shlex
import sys

PROJECT_DIR = os.environ.get("CLAUDE_PROJECT_DIR") or os.getcwd()


def read_input():
    try:
        return json.load(sys.stdin)
    except Exception:  # noqa: BLE001
        return {}


def decide(decision, reason):
    """PreToolUse permission decision: 'deny' or 'ask'."""
    print(json.dumps({"hookSpecificOutput": {
        "hookEventName": "PreToolUse", "permissionDecision": decision,
        "permissionDecisionReason": reason}}, ensure_ascii=False))
    sys.exit(0)


def add_context(event, text):
    print(json.dumps({"hookSpecificOutput": {"hookEventName": event, "additionalContext": text}},
                     ensure_ascii=False))
    sys.exit(0)


_SPLIT = re.compile(r"&&|\|\||;|\||\n")


def segments(cmd):
    """Split a shell command line into simple-command segments, tracking a leading `cd`.

    Yields (cwd, tokens) where cwd is the directory the segment runs in (best effort) and
    tokens are shlex tokens with leading VAR=value assignments removed.
    """
    cwd = PROJECT_DIR
    for raw in _SPLIT.split(cmd):
        raw = raw.strip().lstrip("(").rstrip(")").strip()
        if not raw:
            continue
        try:
            toks = shlex.split(raw)
        except ValueError:
            toks = raw.split()
        while toks and re.match(r"^[A-Za-z_][A-Za-z0-9_]*=", toks[0]):
            toks = toks[1:]
        if not toks:
            continue
        if toks[0] == "cd" and len(toks) > 1:
            cwd = resolve(toks[1], cwd)
            continue
        yield cwd, toks


def resolve(path, base):
    path = os.path.expanduser(path)
    if not os.path.isabs(path):
        path = os.path.join(base, path)
    return os.path.realpath(path)


def inside_project(path):
    proj = os.path.realpath(PROJECT_DIR)
    path = os.path.realpath(path)
    return path == proj or path.startswith(proj + os.sep)


def git_args(cwd, toks):
    """If tokens are a git invocation, return (effective_cwd, args_after_global_options); else None."""
    if not toks or os.path.basename(toks[0]) != "git":
        return None
    i = 1
    while i < len(toks) and toks[i].startswith("-"):
        if toks[i] == "-C" and i + 1 < len(toks):
            cwd = resolve(toks[i + 1], cwd)
            i += 2
            continue
        if toks[i] in ("-c", "--git-dir", "--work-tree", "--namespace") and i + 1 < len(toks):
            i += 2
            continue
        i += 1
    return cwd, toks[i:]


def is_review_agent(agent_type):
    """A review agent is one whose definition (.claude/agents/<name>.md) asks for a `VERDICT:` line.
    Derived from the repo so new reviewers are covered without editing hooks."""
    name = (agent_type or "").split(":")[-1]
    if not name or "/" in name or "\\" in name:
        return False
    path = os.path.join(PROJECT_DIR, ".claude", "agents", f"{name}.md")
    try:
        with open(path, encoding="utf-8") as f:
            return "VERDICT:" in f.read()
    except OSError:
        return False


def tree_state(path):
    """The code state for director verdict records: {"commit": HEAD, "dirty": {path: blob | "-"}}.
    dirty = files that differ from HEAD (changed tracked files, new non-ignored files), without `.director/`.
    Read only. None when this is not a git repo or git fails. The director's check.py compares two states by
    file content (director-handoff/lib/treestate.py computes the same thing; change both together)."""
    import subprocess

    def git(*args, stdin=None):
        try:
            r = subprocess.run(["git", "-c", "core.quotepath=false", *args], cwd=root, input=stdin,
                               capture_output=True, text=True, timeout=20)
        except Exception:  # noqa: BLE001
            return None
        return r.stdout if r.returncode == 0 else None

    root = path
    top = git("rev-parse", "--show-toplevel")
    if not top:
        return None
    root = top.strip()
    head, status = git("rev-parse", "HEAD"), git("status", "--porcelain=v1", "-z", "--untracked-files=all")
    if head is None or status is None:
        return None
    paths, tokens, i = [], status.split("\0"), 0
    while i < len(tokens):
        entry = tokens[i]
        i += 1
        if len(entry) < 4:
            continue
        paths.append(entry[3:])
        if "R" in entry[:2] or "C" in entry[:2]:
            if i < len(tokens) and tokens[i]:
                paths.append(tokens[i])
            i += 1
    dirty, present = {}, []
    for p in dict.fromkeys(paths):
        if p == ".director" or p.startswith(".director/"):
            continue
        full = os.path.join(root, p)
        if os.path.isfile(full) or os.path.islink(full):
            present.append(p)
        elif not os.path.exists(full):
            dirty[p] = "-"
    if present:
        out = git("hash-object", "--stdin-paths", stdin="\n".join(present) + "\n")
        if out is None:
            return None
        dirty.update(zip(present, out.split()))
    return {"commit": head.strip(), "dirty": dict(sorted(dirty.items()))}
