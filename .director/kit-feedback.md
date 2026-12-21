# 킷에 돌려줄 것

실행이 끝날 때 핸드오프의 `kit_feedback`을 모은 것이다. 킷에 옮길 때 이 파일을 근거로 쓰고,
반영된 줄 끝에는 "반영됨(버전)"을 적는다. 줄을 지우지 않는다.

## 20261130-dq-merge

- [1단계 시도 1] run_tests.py가 unity test run을 mode 지정 없이(all) 불러 PlayMode 비동기 실행이 어셈블리를 다시 읽고 다음 호출이 socket hang up으로 끝나 실행이 겹쳤다. --mode editor를 기본으로 주면 된다 — 고칠 자리: tools/run_tests.py — 근거: .director/evidence/20261130-dq-merge/1/1/tests-af2e8b30.txt — 반영됨(킷 0.35.0, PR #49: --mode editor와 Results 읽기. 비동기 실행 기다리기는 옮기지 않음)

## game
- tools/run_tests.py: `unity command test run` 기본 mode가 all이라 전체 실행이 PlayMode 시험을 비동기로 띄우고 "playmode_running"으로 끝나 판정이 CANNOT-RUN이 되고, 뒤이은 playable.py Play 진입이 "This cannot be used during play mode"로 실패했다. `--mode editor`를 붙여 고침(11-30 묶음 확인). 킷 원본에도 반영할 것. — 반영됨(킷 0.35.0, PR #49: --mode editor와 Results 읽기. 비동기 실행 기다리기는 옮기지 않음)
- tools/run_tests.py: --mode editor 응답은 맨 위 Results(대문자 FullName·Status)라 옛 해석기가 전부 CANNOT-RUN으로 읽었다. unwrap 추가·자체 시험 반례 추가(11-30). — 반영됨(킷 0.35.0, PR #49: --mode editor와 Results 읽기. 비동기 실행 기다리기는 옮기지 않음)

- [디렉터] tools/editor_ready.py: 에디터를 새로 열면(10:32·10:55 두 번) Main.unity가 디스크는 그대로인데 저장 안 한 상태로 떠서 환경 막힘 → Codex 단계 시작 실패(20261201-test-speed 시도 1). 디렉터가 디스크에서 장면을 다시 읽어(OpenScene Single) 풀었다 — 고칠 자리: 도구가 스스로 연 에디터이고 git에서 장면 파일이 깨끗하면 다시 읽기, 또는 여는 중 장면을 더럽히는 에디터 스크립트 찾기 — 남음
- [디렉터] tools/run_tests.py·playable.py·stage_balance.py(20261201-test-speed, 86d733bd·3f8e2c2b·dcaa9d6a): 테스트 전 recompile·빌드 시각 표시·필터 0개 원인 가르기, playable 기본 한 크기·--all-sizes, wait 식이 문자열을 내면 그 이유로 바로 실패, EditMode 난이도 측정(sim). 킷 원본에 옮길 것 — 남음
## 20261130-zone-map-ppt
- [디렉터] Codex 실행기 단계에서 리뷰 세션이 돌았는데(review_verdicts 기록) <핸드오프>.agents.jsonl이 생기지 않아 verify-step이 FIX를 냄 — 고칠 자리: codex-step.py 리뷰 세션의 훅 기록 경로 또는 verify-step이 결과 JSON review_verdicts를 근거로 인정 — 근거: logs/1-1.json — 남음(킷 0.35.0: 원인 미확인, 킷 docs/project-feedback-2026-12-01.md "남은 것")

## 20261219-lab-1-1
- [디렉터] editor_ready.py의 프로세스 목록 읽기가 UTF-8이 아닌 바이트에서 죽어 단계가 환경 막힘으로 끝났다(codex-step.py -p로 넘긴 긴 한글 지시문이 ps 출력에서 글자 중간에 잘림, 두 번 재현. 지시문을 파일로 두고 경로만 넘겨 피함). — 고칠 자리: unity 팩 tools/editor_ready.py:101 subprocess.run에 encoding="utf-8", errors="replace" — 근거: .director/runs/20261219-lab-1-1/logs/2-2-env.json
- [1단계 시도 1] 디렉터의 단계별 마감 리뷰 이월을 verify-step에서도 인식해야 한다. state는 디렉터리 심볼릭 링크 자체를 해시해야 한다. — 고칠 자리: director-handoff check.py 및 treestate.py — 근거: .director/evidence/20261219-lab-1-1/1/1/verified/state.log
- [4단계 시도 1] 디렉터리 링크는 대상 파일을 열지 않고 링크 문자열의 Git blob을 계산해야 한다. — 고칠 자리: director-handoff/lib/treestate.py — 근거: .director/evidence/20261219-lab-1-1/4/1/state.yaml

## 20261220-shop-bags
- [디렉터] 확인 반복: 규모 규칙은 "전체 확인은 마감에 한 번"인데 지시문 양식은 "커밋 전에 돌린 것은 커밋 뒤 다시 돌린다"라, 마감에서 고칠 때마다 전체 테스트·플레이·네 화면비가 처음부터 다시 돈다(46분 중 코드 7분, 확인 23분). — 고칠 자리: director-run references/step-brief.md "진행 방식", runner.md "이어서 실행 때 무엇을 다시 도는가"를 고친 곳에 닿는 확인만으로 — 근거: docs/workflows/2D-확인-범위.md — 남음
- [디렉터] run_tests.py가 건너뛴 테스트를 실패처럼 "FAIL 1128/1129"로 낸다 — 고칠 자리: tools/run_tests.py 판정 줄에 실패·건너뜀을 나눠 표시 — 근거: .director/evidence/20261220-shop-bags/1/1/tests-53e6c18d.log — 남음
