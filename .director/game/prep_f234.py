"""F1 뒤 F2·F3·F4 구현 준비: 지시문 자리 채우기, run.yaml 2단계 칸, worktree·inbox.
사용: python3 prep_f234.py <start_commit> [기능 이름 …]   (계획 브랜치 합친 뒤 HEAD)
"""
import os
import shutil
import subprocess
import sys

sys.path.insert(0, os.path.expanduser("~/.claude/skills/director-handoff/lib"))
import yaml  # noqa: E402

ROOT = "/Users/hyeongwoo/Desktop/Workspace/Deadsurvivor"
RUNS = f"{ROOT}/.director/runs"
START = sys.argv[1]

COMMON_GATES = [
    "agent: design-reviewer",
    "evidence: 컴파일 에러 0개 (unity recompile 후 콘솔·Editor.log)",
    "evidence: EditMode 테스트 통과",
    "agent: spec-reviewer",
    "agent: validator-client",
    "agent: algorithm-tester",
    "evidence: 플레이 모드 진입 후 예외 0개, 기획서의 플레이 확인 기준",
    "evidence: Play Mode 스크린샷",
    "cmd: python3 -B ./tools/playable.py --until G2",
    "cmd: python3 -B ./tools/playable.py --route tools/playable/f1-flows.json",
]

FEATS = {
    "f2-movement": {"wt": True, "extra": ["cmd: python3 -B ./tools/playable.py --route tools/playable/f2-movement-flows.json"]},
    "f3-combat": {"wt": False, "extra": ["cmd: python3 -B ./tools/playable.py --route tools/playable/f3-combat-flows.json"]},
    "f5-bag": {"wt": True, "extra": [
        "cmd: python3 -B ./tools/playable.py --route tools/playable/f3-combat-flows.json",
        "cmd: python3 -B ./tools/playable.py --route tools/playable/f5-bag-flows.json",
    ]},
    "f4-monsters": {"wt": True, "extra": [
        "cmd: python3 -B ./tools/playable.py --route tools/playable/f4-monsters-flows.json",
        "cmd: python3 -B ./tools/wave_targets.py --waves 1,3,6",
    ]},
}


def git(*args, cwd=ROOT):
    return subprocess.run(["git", *args], cwd=cwd, check=True, capture_output=True, text=True).stdout.strip()


ONLY = sys.argv[2:]
for name, cfg in FEATS.items():
    if ONLY and name not in ONLY:
        continue
    run_id = f"20261115-{name}"
    run_dir = f"{RUNS}/{run_id}"
    run_path = f"{run_dir}/run.yaml"
    with open(run_path, encoding="utf-8") as f:
        run = yaml.safe_load(f)

    # 승인된 기획서 경로를 루트로 (합친 뒤 같은 내용인지 해시로 확인)
    plan_root = f"{ROOT}/docs/features/{name}/plan.md"
    import hashlib
    sha = hashlib.sha256(open(plan_root, "rb").read()).hexdigest()
    if sha != run["approved_plan"]["sha256"]:
        raise SystemExit(f"{name}: plan sha mismatch {sha} != {run['approved_plan']['sha256']}")
    run["approved_plan"]["path"] = plan_root

    exec_dir = ROOT
    branch = "claude/pack-expedition-2d"
    if cfg["wt"]:
        exec_dir = f"{ROOT}/.director/worktrees/{run_id}-2"
        branch = f"claude/pack-expedition-2d-{name}-2"
        if not os.path.isdir(exec_dir):
            git("worktree", "add", exec_dir, "-b", branch, START)
    inbox = f"{exec_dir}/.director/inbox"
    os.makedirs(inbox, exist_ok=True)
    os.makedirs(f"{exec_dir}/.director/outbox", exist_ok=True)
    step1_handoff = run["steps"][0]["handoff"]
    shutil.copy(step1_handoff, f"{inbox}/{run_id}-1.md")
    shutil.copy(f"{ROOT}/.director/outbox/20261115-f1-skeleton-2-r2.md", f"{inbox}/20261115-f1-skeleton-2.md")

    for extra_in in ("20261115-f3-combat-2.md", "feedback-20261115-f3-combat-2.md"):
        src = f"{ROOT}/.director/outbox/{extra_in}" if not extra_in.startswith("feedback") else f"{ROOT}/.director/inbox/{extra_in}"
        if name == "f5-bag":
            shutil.copy(src, f"{inbox}/{extra_in}")
    brief_path = f"{run_dir}/steps/2-Deadsurvivor.md"
    brief = open(brief_path, encoding="utf-8").read()
    brief = brief.replace("{{START}}", START).replace("{{WT}}", exec_dir).replace("{{BRANCH}}", branch)
    if "{{" in brief:
        raise SystemExit(f"{name}: placeholder left")
    open(brief_path, "w", encoding="utf-8").write(brief)

    step = run["steps"][1]
    step["work_level"] = "L2"
    step["gates"] = COMMON_GATES + cfg["extra"]
    step["status"] = "running"
    step["attempts"] = 1
    step["start_commit"] = START
    step.pop("condition", None)
    if cfg["wt"]:
        step["worktree"] = exec_dir
        step.setdefault("notes", []).append(
            "시도 1은 worktree에서 코드·테스트만(에디터 관문 blocked, partial 예정). 합친 뒤 루트에서 새 세션으로 장면 연결·에디터 관문·spec/validator 리뷰 (runner.md 유니티 묶음 방법 2, game.yaml D4)")
    run["status"] = "running"
    run["next_action"] = f"2단계 실행 띄움(시도 1, 로그 logs/2-1.json{', worktree ' + exec_dir if cfg['wt'] else ', 루트 에디터'}) — 끝나면 결과 수집, verify-step"
    with open(run_path, "w", encoding="utf-8") as f:
        yaml.safe_dump(run, f, allow_unicode=True, sort_keys=False, width=1000)
    r = subprocess.run(["python3", os.path.expanduser("~/.claude/skills/director-handoff/scripts/check.py"), "run", run_path], capture_output=True, text=True)
    print(name, exec_dir, branch, "check:", (r.stdout or r.stderr).strip().splitlines()[:3])
