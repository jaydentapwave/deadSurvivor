#!/usr/bin/env python3
"""리뷰 에이전트의 일을 Codex에 넘기고 Codex의 판정을 돌려준다. Codex를 쓸 수 없으면 "Claude가 직접 리뷰하라"고 답한다.

리뷰 에이전트(.claude/agents/<역할>.md)는 받은 브리핑을 이 도구에 넘기고, 도구가 낸 답을 그대로 돌려준다.
역할 지침(무엇을 어떻게 리뷰하나)은 .ai/reviewers/<역할>.md 한 곳에 있다. Codex에 넘길 때는 이 도구가 그 글을
붙이고, Claude가 직접 리뷰할 때는 에이전트가 같은 파일을 읽는다. 모든 역할이 같이 쓰는 지적 종류와 판정 기준
(.ai/reviewers/finding-kinds.md)도 있으면 지시문에 붙인다. 이 파일은 역할이 아니다. 판정 기록 훅은 에이전트 답의 VERDICT 줄을 읽으므로
어느 쪽이 리뷰해도 디렉터 관문은 그대로 돈다.

  codex_review.py start --role <역할> [--brief-file <파일>] [--made-by codex|claude]
        브리핑은 파일이나 표준 입력으로 받는다. Codex에 넘겼으면 "JOB <id>"(exit 0).
  codex_review.py wait <id> [--max 540]
        --max 초까지 기다린다(Bash 호출 하나가 10분을 넘지 않게). exit 0: Codex의 답(첫 줄이 VERDICT 줄),
        exit 3: 아직 도는 중("RUNNING <초>s"). 같은 명령을 다시 부른다.
  codex_review.py selftest
        가짜 codex로 전체 흐름을 시험한다. Codex가 없는 컴퓨터에서도 돈다.

종료 코드: 0 답을 냈다, 2 쓰는 법이 틀렸다(역할 지침 없음, 빈 브리핑, 모르는 job), 3 아직 도는 중,
4 Codex를 쓰지 않는다("USE-CLAUDE <이유>"와 판정 줄에 붙일 표시를 낸다. 에이전트가 같은 역할 지침으로 직접 리뷰한다).

Codex를 쓰지 않는 경우(exit 4):
  - 설정이 Claude 리뷰다(config.json의 reviewer가 "claude").
  - 리뷰할 것을 Codex가 만들었다(--made-by codex, 또는 환경 변수 DIRECTOR_MADE_BY=codex. 디렉터의 Codex 실행기가
    리뷰 세션에 넣는다). 같은 모델 계열이 자기 일을 검토하지 않게 한다.
  - codex 명령이 없거나 응답하지 않는다.
  - Codex 실행이 판정 없이 끝났다(로그인 안 됨, 용량 초과가 재시도 뒤에도 계속, 시간 상한, 답에 VERDICT 줄 없음).

설정(.ai/reviewers/config.json, 없으면 기본값). 모델 이름과 추론 강도는 코드에 없다:
  reviewer            "auto"(기본: Codex를 쓸 수 있으면 Codex, 아니면 Claude) | "claude"(항상 Claude)
  codex.command       codex 명령(기본 "codex")
  codex.model         Codex 모델. 비우면 그 컴퓨터 Codex 설정의 기본 모델(-m을 붙이지 않는다)
  codex.effort        추론 강도(model_reasoning_effort: low, medium, high 등). 비우면 Codex 설정값
  codex.limit_seconds 리뷰 하나의 전체 시간 상한(재시도 포함, 기본 2400)
  codex.retries       용량 초과·요청 한도로 실패했을 때 다시 해 보는 횟수(기본 1)
  codex.retry_wait_seconds  다시 하기 전에 기다리는 초(기본 30)

Codex는 레포를 읽기 전용으로 본다(-s read-only). 역할 지침 첫머리에 `<!-- codex-sandbox: scratch -->`가 있는 역할
(코드를 떼어 내 실제로 돌려 보는 역할)은 레포 밖 시험 폴더에서 쓰기를 허용한다(-s workspace-write).

환경 변수: CODEX_REVIEW_CODEX(codex 명령. 설정보다 우선, 시험에서 가짜를 쓴다), CODEX_REVIEW_JOBS(작업 폴더, 기본은 임시 폴더).
표준 라이브러리만 쓴다.
"""
import argparse
import json
import os
import re
import shutil
import signal
import subprocess
import sys
import tempfile
import time
import uuid
from pathlib import Path

ROLES_DIR = Path(__file__).resolve().parent
ROOT = ROLES_DIR.parents[1]
CONFIG = ROLES_DIR / "config.json"
JOBS = Path(os.environ.get("CODEX_REVIEW_JOBS") or Path(tempfile.gettempdir()) / "studio-kit-codex-review")
DEFAULTS = {"reviewer": "auto",
            "codex": {"command": "codex", "model": "", "effort": "", "limit_seconds": 2400, "retries": 1,
                      "retry_wait_seconds": 30}}
VERDICT = re.compile(r"^[\s`*>#-]*VERDICT:\s*(PASS|FAIL|NOT ASSESSED)\b.*$", re.M)
CAPACITY = re.compile(r"at capacity|over capacity|overloaded|rate.?limit|too many requests|\b429\b|\b529\b", re.I)
SCRATCH_MARK = "<!-- codex-sandbox: scratch -->"
KINDS = "finding-kinds"  # 모든 역할이 같이 쓰는 지적 종류·판정 기준(.ai/reviewers/finding-kinds.md). 역할이 아니다
USE_CLAUDE, RUNNING = 4, 3


class BadConfig(Exception):
    pass


def load_config(path=None):
    """설정 사전. 파일이 없으면 기본값. 모양이 틀리면 BadConfig."""
    path = path or CONFIG
    cfg = {"reviewer": DEFAULTS["reviewer"], "codex": dict(DEFAULTS["codex"])}
    if not path.is_file():
        return cfg
    try:
        data = json.loads(path.read_text(encoding="utf-8"))
    except (OSError, ValueError) as e:
        raise BadConfig(f"{path.name}을 읽지 못했다({e})")
    if not isinstance(data, dict) or not isinstance(data.get("codex", {}), dict):
        raise BadConfig(f"{path.name}의 모양이 틀리다")
    if data.get("reviewer", "auto") not in ("auto", "claude"):
        raise BadConfig(f'{path.name}: reviewer는 "auto" 또는 "claude"다')
    cfg["reviewer"] = data.get("reviewer", "auto")
    for key, default in DEFAULTS["codex"].items():
        value = data.get("codex", {}).get(key, default)
        if isinstance(default, str):
            good = isinstance(value, str) and (key != "effort" or re.fullmatch(r"[a-z]*", value)) \
                and (key != "command" or value.strip())
        else:
            good = isinstance(value, (int, float)) and not isinstance(value, bool) and value >= 0
        if not good:
            raise BadConfig(f"{path.name}: codex.{key} 값이 틀리다({value!r})")
        cfg["codex"][key] = value.strip() if isinstance(value, str) else value
    return cfg


def role_text(role):
    return (ROLES_DIR / (role + ".md")).read_text(encoding="utf-8")


def kinds_text():
    """지적 종류·판정 기준 글. 없으면(옛 설치) 빈 문자열."""
    path = ROLES_DIR / (KINDS + ".md")
    return path.read_text(encoding="utf-8").strip() if path.is_file() else ""


def build_prompt(role, brief, scratch):
    rules = role_text(role).replace(SCRATCH_MARK, "")
    kinds = kinds_text()
    where = ("- 쓰기는 지금 작업 폴더(레포 밖 시험용 폴더)에서만 한다. 레포 파일은 절대 경로로 읽기만 한다."
             if scratch else "- 이 실행은 읽기 전용이다. 파일을 고치지 않는다.")
    return "\n".join([
        f'너는 이 레포의 `{role}` 리뷰 담당이다. 아래 "역할 지침"을 따르고 "이번 리뷰 브리핑"을 검토한다.',
        f"- 레포 루트: {ROOT}",
        where,
        "- 리뷰는 새 맥락에서 한다. 브리핑이 가리키는 파일·diff·기준만 보고 판단한다. 레포의 CLAUDE.md·AGENTS.md·.ai/rules/는 필요하면 읽는다.",
        "- 역할 지침에 Read·Grep·Glob 같은 도구 이름이 나오면 같은 일을 하는 셸 명령으로 한다.",
        "- 답의 첫 줄은 반드시 다음 중 하나다: `VERDICT: PASS`, `VERDICT: FAIL`, `VERDICT: NOT ASSESSED — <이유>`.",
        ('  지적은 아래 "지적 종류와 판정"대로 가른다. FAIL은 고치면 닫히는 필수 지적이 있을 때만이고, 고쳐도 닫히지 않는 것은 "열린 지적"으로 적는다. '
         '파일:줄과 근거를 적고, 실행하지 않은 확인을 통과로 적지 않는다.' if kinds else
         '  그 아래에 지적을 "필수 수정"과 "후속 제안"으로 나눠 파일:줄과 근거를 적는다. 실행하지 않은 확인을 통과로 적지 않는다.'),
        "",
        "## 역할 지침",
        "",
        rules.strip(),
        "",
        *(["## 지적 종류와 판정", "", kinds, ""] if kinds else []),
        "## 이번 리뷰 브리핑",
        "",
        brief.strip(),
        "",
    ])


def codex_label(codex):
    return "Codex" + (f" {codex['model']}" if codex.get("model") else "") + (f", 추론 {codex['effort']}" if codex.get("effort") else "")


def normalize(answer, label):
    """VERDICT 줄을 첫 줄로 올리고 누가 리뷰했는지 붙인다. VERDICT 줄이 없으면 None."""
    m = VERDICT.search(answer or "")
    if not m:
        return None
    line = m.group(0).replace("**", "").replace("`", "").strip().lstrip(">#- ").rstrip()
    # 답이 스스로 붙인 표시는 떼고 하나만 붙인다(출처: 판정 줄이 "(리뷰: Codex design-reviewer) (리뷰: Codex)"로 남았다)
    line = re.sub(r"(\s*\(리뷰:[^()]*\))+$", "", line)
    rest = (answer[:m.start()] + answer[m.end():]).strip()
    return f"{line} (리뷰: {label})\n\n{rest}\n"


def use_claude(role, why, short=None):
    """Codex를 쓰지 않는다. 에이전트가 읽을 안내를 내고 exit 4."""
    print(f"USE-CLAUDE {why}")
    print(f"역할 지침 .ai/reviewers/{role}.md 를 읽고 그 지침대로 직접 리뷰한다. 답 첫 줄(VERDICT 줄) 끝에 이 표시를 붙인다:")
    print(f"(리뷰: Claude — {short or why})")
    return USE_CLAUDE


def one_line(text, limit=300):
    return " / ".join(str(text).strip().splitlines()[-3:])[:limit]


def start(args):
    role = args.role
    if not re.fullmatch(r"[A-Za-z0-9][A-Za-z0-9_-]*", role) or not (ROLES_DIR / (role + ".md")).is_file():
        print(f"역할 지침이 없다: {ROLES_DIR / (role + '.md')}", file=sys.stderr)
        return 2
    brief = Path(args.brief_file).read_text(encoding="utf-8") if args.brief_file else sys.stdin.read()
    if not brief.strip():
        print("브리핑이 비어 있다", file=sys.stderr)
        return 2
    try:
        cfg = load_config()
    except BadConfig as e:
        return use_claude(role, f"리뷰 설정을 읽지 못했다: {e}", "Codex 못 씀: 리뷰 설정 오류")
    if cfg["reviewer"] == "claude":
        return use_claude(role, "설정이 Claude 리뷰다(.ai/reviewers/config.json의 reviewer)", "설정")
    made_by = (args.made_by or os.environ.get("DIRECTOR_MADE_BY", "")).strip().lower()
    if made_by == "codex":
        return use_claude(role, "리뷰할 것을 Codex가 만들었다. 같은 모델 계열이 자기 일을 검토하지 않는다", "만든 쪽이 Codex")
    codex = dict(cfg["codex"])
    binary = shutil.which(os.environ.get("CODEX_REVIEW_CODEX") or codex["command"])
    if not binary:
        return use_claude(role, "codex 명령이 없다", "Codex 못 씀: codex 명령 없음")
    try:
        r = subprocess.run([binary, "--version"], stdin=subprocess.DEVNULL, capture_output=True, text=True, timeout=20)
        if r.returncode:
            return use_claude(role, f"codex 명령이 응답하지 않는다(exit {r.returncode}): {one_line(r.stdout + r.stderr)}",
                              "Codex 못 씀: codex 명령이 응답하지 않음")
    except (OSError, subprocess.TimeoutExpired) as e:
        return use_claude(role, f"codex 명령이 응답하지 않는다({type(e).__name__})", "Codex 못 씀: codex 명령이 응답하지 않음")

    job = time.strftime("%Y%m%d-%H%M%S-") + uuid.uuid4().hex[:6]
    d = JOBS / job
    d.mkdir(parents=True)
    scratch = SCRATCH_MARK in role_text(role)
    cwd = d / "work" if scratch else ROOT
    if scratch:
        cwd.mkdir()
    (d / "prompt.md").write_text(build_prompt(role, brief, scratch), encoding="utf-8")
    meta = {"role": role, "started": time.time(), "root": str(ROOT), "cwd": str(cwd), "binary": binary,
            "sandbox": "workspace-write" if scratch else "read-only", "codex": codex}
    (d / "meta.json").write_text(json.dumps(meta, ensure_ascii=False), encoding="utf-8")
    proc = subprocess.Popen([sys.executable, "-B", str(Path(__file__).resolve()), "_run", job],
                            stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL,
                            start_new_session=True, env={**os.environ, "CODEX_REVIEW_JOBS": str(JOBS)})
    (d / "runner.pid").write_text(str(proc.pid))
    print("JOB " + job)
    print(f"({codex_label(codex)}에 넘겼다. 이어서: codex_review.py wait {job})")
    return 0


def codex_command(meta, out):
    codex = meta["codex"]
    cmd = [meta["binary"], "exec", "-s", meta["sandbox"], "-C", meta["cwd"]]
    if codex.get("model"):
        cmd += ["-m", codex["model"]]
    if codex.get("effort"):
        cmd += ["-c", f'model_reasoning_effort="{codex["effort"]}"']
    cmd += ["-o", str(out)]
    if meta["sandbox"] != "read-only":
        cmd.append("--skip-git-repo-check")  # 시험 폴더는 git 레포가 아니다
    return cmd


def run_job(job):
    """뒤에서 도는 러너. Codex를 돌리고(용량 초과면 다시) result.json을 남긴다. 표준 입력은 닫는다(열려 있으면 Codex가 기다린다)."""
    d = JOBS / job
    meta = json.loads((d / "meta.json").read_text(encoding="utf-8"))
    codex, out, log = meta["codex"], d / "out.md", d / "log.txt"
    deadline = meta["started"] + codex["limit_seconds"]
    result = {"ok": False, "attempts": 0, "exit": None, "reason": ""}
    try:
        prompt = (d / "prompt.md").read_text(encoding="utf-8")
        while True:
            left = deadline - time.time()
            if left <= 0:
                result["reason"] = f"시간 상한({int(codex['limit_seconds'])}초)에 걸렸다"
                break
            result["attempts"] += 1
            out.unlink(missing_ok=True)
            mark = log.stat().st_size if log.exists() else 0
            with open(log, "ab") as lf:
                p = subprocess.Popen(codex_command(meta, out) + [prompt], cwd=meta["cwd"], stdin=subprocess.DEVNULL,
                                     stdout=lf, stderr=subprocess.STDOUT, start_new_session=True)
                try:
                    rc = p.wait(timeout=left)
                except subprocess.TimeoutExpired:
                    for sig in (signal.SIGTERM, signal.SIGKILL):
                        try:
                            os.killpg(p.pid, sig)
                            p.wait(timeout=5)
                            break
                        except (OSError, subprocess.TimeoutExpired):
                            continue
                    rc = 124
            result["exit"] = rc
            answer = out.read_text(encoding="utf-8", errors="replace") if out.exists() else ""
            if VERDICT.search(answer):
                result["ok"] = True
                break
            with open(log, "rb") as lf:
                lf.seek(mark)
                said = lf.read().decode("utf-8", errors="replace")
            if rc == 124:
                result["reason"] = f"시간 상한({int(codex['limit_seconds'])}초)에 걸렸다"
                break
            if CAPACITY.search(said + answer):
                if result["attempts"] <= codex["retries"]:
                    time.sleep(max(0, min(codex["retry_wait_seconds"], deadline - time.time())))
                    continue
                result["reason"] = f"용량 초과·요청 한도가 {result['attempts']}번 시도 뒤에도 계속됐다: {one_line(said)}"
                break
            if answer.strip():
                result["reason"] = f"Codex 답에 VERDICT 줄이 없다(exit {rc})"
            else:
                result["reason"] = f"Codex가 답 없이 끝났다(exit {rc}): {one_line(said) or '로그 없음'}"
            break
    except Exception as e:  # noqa: BLE001  러너가 죽어도 결과는 남긴다
        result["reason"] = f"러너 오류: {type(e).__name__}: {e}"
    tmp = d / "result.json.tmp"
    tmp.write_text(json.dumps(result, ensure_ascii=False), encoding="utf-8")
    tmp.replace(d / "result.json")
    return 0


def alive(pid):
    try:
        os.kill(pid, 0)
    except ProcessLookupError:
        return False
    except OSError:
        return True
    return True


def wait(args):
    d = JOBS / args.job
    if not re.fullmatch(r"[A-Za-z0-9-]+", args.job) or not (d / "meta.json").is_file():
        print(f"모르는 job: {args.job}", file=sys.stderr)
        return 2
    meta = json.loads((d / "meta.json").read_text(encoding="utf-8"))
    role, codex = meta["role"], meta["codex"]
    try:
        pid = int((d / "runner.pid").read_text())
    except (OSError, ValueError):
        pid = None
    end = time.time() + args.max
    result_file, gone = d / "result.json", 0
    while not result_file.exists() and time.time() < end:
        # 러너가 결과 없이 사라졌으면(컴퓨터가 잠들었다 깸, 강제 종료) 기다리지 않는다. 막 뜬 러너를 놓치지 않게 두 번 본다
        gone = gone + 1 if pid is not None and not alive(pid) else 0
        if gone >= 2:
            break
        time.sleep(float(os.environ.get("CODEX_REVIEW_POLL", "2")))
    elapsed = int(time.time() - meta["started"])
    where = f"job {args.job}, 로그 {d / 'log.txt'}"
    if not result_file.exists():
        if gone >= 2:
            return use_claude(role, f"Codex 러너가 결과 없이 끝났다({where})", "Codex 못 씀: 러너가 결과 없이 끝남")
        if elapsed > codex["limit_seconds"] + 120:
            return use_claude(role, f"시간 상한({int(codex['limit_seconds'])}초)을 넘겼는데 끝나지 않았다({where})", "Codex 못 씀: 시간 상한")
        print(f"RUNNING {elapsed}s (job {args.job}) — 같은 wait 명령을 다시 부른다")
        return RUNNING
    result = json.loads(result_file.read_text(encoding="utf-8"))
    answer = (d / "out.md").read_text(encoding="utf-8", errors="replace") if (d / "out.md").exists() else ""
    text = normalize(answer, codex_label(codex)) if result.get("ok") else None
    if text is None:
        why = result.get("reason") or "Codex 답에 VERDICT 줄이 없다"
        short = "Codex 못 씀: " + re.split(r"[:(]", why)[0].strip()
        return use_claude(role, f"{why} ({where})", short)
    print(text, end="")
    print(f"\n({codex_label(codex)}, {meta['sandbox']}, {elapsed}초, 시도 {result.get('attempts', 1)}회, {where})")
    return 0


FAKE_CODEX = r'''#!/usr/bin/env python3
import json, os, sys, time
if sys.argv[1:] == ["--version"]:
    sys.exit(int(os.environ.get("FAKE_VERSION_EXIT", "0")))
state = os.environ["FAKE_STATE"]
calls = json.load(open(state)) if os.path.exists(state) else []
calls.append(sys.argv[1:-1])
json.dump(calls, open(state, "w"))
mode = os.environ.get("FAKE_MODE", "pass")
out = sys.argv[sys.argv.index("-o") + 1]
if mode == "capacity" or (mode == "capacity-once" and len(calls) == 1):
    print("ERROR: Selected model is at capacity. Please try a different model.")
    sys.exit(1)
if mode == "login":
    print("ERROR: Not logged in. Run codex login.")
    sys.exit(1)
if mode == "slow":
    time.sleep(30)
if mode == "no-verdict":
    open(out, "w").write("looks fine to me")
    sys.exit(0)
assert "## 역할 지침" in sys.argv[-1] and "브리핑 내용" in sys.argv[-1]
assert "## 지적 종류와 판정" in sys.argv[-1] and "고쳐도 닫히지 않는 것은 열린 지적이다" in sys.argv[-1]
open(out, "w").write("검토했다.\n**VERDICT: FAIL** — AC2 누락\n\n필수 수정\n- A.cs:3 — 이유")
'''


def selftest(_args):
    """가짜 codex로 start → 러너 → wait를 실제로 돌린다. Codex가 없어도 된다."""
    checks = []

    def check(name, good, detail=""):
        checks.append(bool(good))
        print(("OK  " if good else "BAD ") + name + (f" — {detail}" if detail and not good else ""))

    for path in sorted(ROLES_DIR.glob("*.md")):
        if path.stem == KINDS:
            continue
        prompt = build_prompt(path.stem, "브리핑 내용", SCRATCH_MARK in path.read_text(encoding="utf-8"))
        check(f"역할 지침 {path.name}로 지시문을 만든다", "브리핑 내용" in prompt and "VERDICT: PASS" in prompt and SCRATCH_MARK not in prompt)
        if kinds_text():
            check(f"{path.name} 지시문에 지적 종류 기준이 붙는다", "## 지적 종류와 판정" in prompt and "열린 지적" in prompt
                  and prompt.index("## 지적 종류와 판정") < prompt.index("## 이번 리뷰 브리핑"))
    cases = {"VERDICT: PASS\nok": "VERDICT: PASS (리뷰: Codex)",
             "VERDICT: FAIL (리뷰: Codex design-reviewer)\n필수 수정": "VERDICT: FAIL (리뷰: Codex)",
             "intro\n**VERDICT: FAIL** — x\nmore": "VERDICT: FAIL — x (리뷰: Codex)",
             "> VERDICT: NOT ASSESSED — diff 없음": "VERDICT: NOT ASSESSED — diff 없음 (리뷰: Codex)",
             # 고쳐도 닫히지 않는 지적만 남은 답: 판정은 PASS, 열린 지적 수는 판정 줄에 남는다
             "VERDICT: PASS — 열린 지적 2건\n열린 지적:\n- [사람 확인] 손맛": "VERDICT: PASS — 열린 지적 2건 (리뷰: Codex)",
             # 필수 지적과 열린 지적이 섞인 답은 FAIL이다
             "VERDICT: FAIL — 필수 1건, 열린 지적 1건\n필수 수정:\n- A.cs:3": "VERDICT: FAIL — 필수 1건, 열린 지적 1건 (리뷰: Codex)"}
    for text, want in cases.items():
        got = normalize(text, "Codex").splitlines()[0]
        check(f"판정 줄 정리 {text[:18]!r}", got == want, got)
    check("VERDICT 없는 답은 판정이 아니다", normalize("no verdict here", "Codex") is None and normalize("", "Codex") is None)
    check("열린 지적만 남은 답은 PASS로 읽는다", VERDICT.search("VERDICT: PASS — 열린 지적 1건").group(1) == "PASS")
    check("필수 지적이 섞인 답은 FAIL로 읽는다", VERDICT.search("x\nVERDICT: FAIL — 필수 1건, 열린 지적 3건").group(1) == "FAIL")

    with tempfile.TemporaryDirectory(prefix="codex-review-selftest-") as tmp:
        tmp = Path(tmp).resolve()
        roles = tmp / "repo" / ".ai" / "reviewers"
        roles.mkdir(parents=True)
        tool = roles / "codex_review.py"
        shutil.copy(Path(__file__).resolve(), tool)
        (roles / "demo-reviewer.md").write_text("# demo\n\n바뀐 것만 본다.\n", encoding="utf-8")
        (roles / "demo-runner.md").write_text(SCRATCH_MARK + "\n# demo\n\n떼어 내 돌려 본다.\n", encoding="utf-8")
        (roles / (KINDS + ".md")).write_text("# 지적 종류\n\n고쳐도 닫히지 않는 것은 열린 지적이다.\n", encoding="utf-8")
        fake = tmp / "codex"
        fake.write_text(FAKE_CODEX, encoding="utf-8")
        fake.chmod(0o755)
        state = tmp / "calls.json"

        def run(*argv, mode="pass", config=None, brief="브리핑 내용", codex=str(fake), **env):
            (roles / "config.json").unlink(missing_ok=True)
            if config is not None:
                (roles / "config.json").write_text(config if isinstance(config, str) else json.dumps(config), encoding="utf-8")
            state.unlink(missing_ok=True)
            base = {k: v for k, v in os.environ.items() if k != "DIRECTOR_MADE_BY"}  # 이 시험을 부른 세션의 값을 물려받지 않는다
            full = {**base, "CODEX_REVIEW_CODEX": codex, "CODEX_REVIEW_JOBS": str(tmp / "jobs"), "FAKE_STATE": str(state),
                    "FAKE_MODE": mode, "CODEX_REVIEW_POLL": "0.05", **env}
            r = subprocess.run([sys.executable, "-B", str(tool), *argv], input=brief, capture_output=True, text=True, env=full)
            if argv[0] == "start" and r.returncode == 0:
                job = r.stdout.split()[1]
                r = subprocess.run([sys.executable, "-B", str(tool), "wait", job, "--max", "20"], capture_output=True, text=True, env=full)
            calls = json.loads(state.read_text()) if state.exists() else []
            return r.returncode, r.stdout + r.stderr, calls

        rc, out, calls = run("start", "--role", "demo-reviewer")
        check("Codex가 답하면 그 판정을 첫 줄로 낸다", rc == 0 and out.startswith("VERDICT: FAIL — AC2 누락 (리뷰: Codex)\n") and "A.cs:3" in out, out)
        check("모델·강도를 정하지 않으면 붙이지 않는다(Codex 기본값)", len(calls) == 1 and "-m" not in calls[0] and "-c" not in calls[0], str(calls))
        check("읽기 전용, 레포 루트에서 돈다", calls and calls[0][:5] == ["exec", "-s", "read-only", "-C", str(tmp / "repo")], str(calls))
        rc, out, calls = run("start", "--role", "demo-reviewer", config={"codex": {"model": "demo-model", "effort": "medium"}})
        flat = calls[0] if calls else []
        check("설정한 모델·강도를 넘기고 판정 줄에 적는다", rc == 0 and flat[flat.index("-m") + 1] == "demo-model"
              and 'model_reasoning_effort="medium"' in flat and "(리뷰: Codex demo-model, 추론 medium)" in out.splitlines()[0], out)
        rc, out, calls = run("start", "--role", "demo-runner")
        check("시험 폴더 역할은 레포 밖에서 쓰기 허용으로 돈다", rc == 0 and calls[0][1:3] == ["-s", "workspace-write"]
              and str(tmp / "repo") not in calls[0][4] and "--skip-git-repo-check" in calls[0], str(calls))
        rc, out, calls = run("start", "--role", "demo-reviewer", mode="capacity-once", config={"codex": {"retry_wait_seconds": 0}})
        check("용량 초과는 한 번 다시 해서 통과한다", rc == 0 and len(calls) == 2 and "시도 2회" in out, out)
        rc, out, calls = run("start", "--role", "demo-reviewer", mode="capacity", config={"codex": {"retry_wait_seconds": 0}})
        check("용량 초과가 계속되면 Claude 리뷰로 돌린다", rc == USE_CLAUDE and len(calls) == 2 and out.startswith("USE-CLAUDE 용량 초과")
              and "(리뷰: Claude — Codex 못 씀: 용량 초과" in out, out)
        rc, out, calls = run("start", "--role", "demo-reviewer", mode="login")
        check("로그인 안 된 Codex는 Claude 리뷰로 돌린다", rc == USE_CLAUDE and len(calls) == 1 and "Not logged in" in out, out)
        rc, out, _ = run("start", "--role", "demo-reviewer", mode="no-verdict")
        check("VERDICT 없는 답은 Claude 리뷰로 돌린다", rc == USE_CLAUDE and "VERDICT 줄이 없다" in out, out)
        rc, out, _ = run("start", "--role", "demo-reviewer", mode="slow", config={"codex": {"limit_seconds": 1}})
        check("시간 상한을 넘기면 멈추고 Claude 리뷰로 돌린다", rc == USE_CLAUDE and "시간 상한(1초)" in out, out)
        rc, out, calls = run("start", "--role", "demo-reviewer", codex=str(tmp / "no-such-codex"))
        check("codex 명령이 없으면 Claude 리뷰로 돌린다", rc == USE_CLAUDE and not calls and "codex 명령이 없다" in out
              and ".ai/reviewers/demo-reviewer.md" in out, out)
        rc, out, calls = run("start", "--role", "demo-reviewer", FAKE_VERSION_EXIT="1")
        check("codex 명령이 응답하지 않으면 Claude 리뷰로 돌린다", rc == USE_CLAUDE and not calls, out)
        rc, out, calls = run("start", "--role", "demo-reviewer", config={"reviewer": "claude"})
        check("설정이 claude면 Codex를 부르지 않는다", rc == USE_CLAUDE and not calls and "(리뷰: Claude — 설정)" in out, out)
        rc, out, calls = run("start", "--role", "demo-reviewer", DIRECTOR_MADE_BY="codex")
        check("Codex가 만든 것은 Codex가 리뷰하지 않는다(환경 변수)", rc == USE_CLAUDE and not calls and "(리뷰: Claude — 만든 쪽이 Codex)" in out, out)
        rc, out, calls = run("start", "--role", "demo-reviewer", "--made-by", "codex")
        check("Codex가 만든 것은 Codex가 리뷰하지 않는다(--made-by)", rc == USE_CLAUDE and not calls, out)
        rc, out, calls = run("start", "--role", "demo-reviewer", config="{not json")
        check("깨진 설정은 Claude 리뷰로 돌린다", rc == USE_CLAUDE and not calls and "리뷰 설정" in out, out)
        rc, out, _ = run("start", "--role", "demo-reviewer", config={"codex": {"model": 3}})
        check("틀린 설정 값을 알린다", rc == USE_CLAUDE and "codex.model" in out, out)
        rc, out, _ = run("start", "--role", "no-such-role")
        check("역할 지침이 없으면 쓰는 법 오류다", rc == 2 and "역할 지침이 없다" in out, out)
        rc, out, _ = run("start", "--role", "demo-reviewer", brief="  \n")
        check("빈 브리핑은 쓰는 법 오류다", rc == 2, out)
        rc, out, _ = run("wait", "20000101-000000-abcdef")
        check("모르는 job은 쓰는 법 오류다", rc == 2, out)
    print("SELFTEST", "PASS" if all(checks) else "FAIL", f"({sum(checks)}/{len(checks)})")
    return 0 if all(checks) else 1


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = ap.add_subparsers(dest="cmd", required=True)
    s = sub.add_parser("start")
    s.add_argument("--role", required=True)
    s.add_argument("--brief-file")
    s.add_argument("--made-by", choices=["codex", "claude"], help="리뷰할 것을 만든 쪽. codex면 Codex에 넘기지 않는다")
    w = sub.add_parser("wait")
    w.add_argument("job")
    w.add_argument("--max", type=int, default=540)
    r = sub.add_parser("_run")
    r.add_argument("job")
    sub.add_parser("selftest")
    args = ap.parse_args()
    if args.cmd == "_run":
        return run_job(args.job)
    return {"start": start, "wait": wait, "selftest": selftest}[args.cmd](args)


if __name__ == "__main__":
    sys.exit(main())
