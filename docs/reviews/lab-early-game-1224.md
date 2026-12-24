# 1-1 초반 난이도 조정

## 현재 적용본 · 첫 추가 무기 지급 제거

2026-12-24 17:17~17:20 KST. 사용자가 첫 추가 무기를 적용하지 말라고 정정했다. 대검 자동 지급, 장착 알림과 시험용 선매각을 제거했다. 기존 장비는 획득 경로가 저장되지 않으므로 그대로 보존했다. 난이도와 동료 지원 규칙은 유지했다. [소스 지문](../../output/verification/lab-no-gift-1224/source.sha256) SHA-256 e5ad3f2d8f15a0821fe6a67497c854fbef74ab3c336c13519109f4453e46a40c.

- PASS · 17:19 [원본 컴파일](../../output/verification/lab-no-gift-1224/original-compile.json), [데이터](../../output/verification/lab-no-gift-1224/data.log), [진행 테스트 71/71](../../output/verification/lab-no-gift-1224/LabProgressTests.log)와 [독립 검토](../../output/verification/lab-no-gift-1224/validator.json). 새 저장의 장검 한 자루와 기존 저장의 장검·대검이 각각 3웨이브와 정산 후 유지됐다.
- PASS · [첫 구역 측정](../../output/verification/lab-no-gift-1224/runs.csv)에서 아래와 같은 10개 시드씩 전원 생존, 대검 발동 0회, 영혼석 66개. 매 걸음 브루노의 배낭이 한 자루인지 확인했다. 첫 패시브 선택까지 평균 자동 107.2초, 반자동 109.1초다.
- PASS · 17:20 [반자동 화면](../../output/verification/lab-no-gift-1224/Command-no-gift.png)에서 3웨이브에 장검만 표시되고 지급 알림이 없었다. 고정 걸음을 모아 실행해 숫자가 겹친다. [실행 기록](../../output/verification/lab-no-gift-1224/play.log)에서 첫 구역 장검 67회, 대검 0회, 첫 상점까지 한 자루였다. 임시 저장에서 대검을 상점 견본으로 지정한 다음 구매 버튼을 누르자 두 자루가 저장됐다.
- FAIL · [원본 콘솔](../../output/verification/lab-no-gift-1224/original-errors.json) 오류 0 조건. 17:15의 기존 FMOD 출력 전환 오류와 17:19 재컴파일 시점의 Unity 에디터 DefaultScenario 정지 상태 불일치가 기록됐다. [검증 사본](../../output/verification/lab-no-gift-1224/editor.log)에는 기존 Unity 검색 인덱스 예외가 재현됐다.
- NOT_RUN · 지급 제거 후 후반 전 구역 재측정과 전체 테스트. 아래의 후반 측정값은 대검 자동 지급을 포함한다.

17:17~17:18 지급 제거와 테스트 수정, 17:18~17:20 검토와 확인. Claude 출력 1,230토큰, Codex 사용량은 집계되지 않았다. 난이도 완화 과정에서 영구 장비를 자동으로 주는 방식을 임의로 정한 점을 놓쳤다. 워크플로우 갱신 후보로 구역 전후의 배낭과 지급 근거를 함께 확인하는 내용을 2D 확인 범위에 반영했다.

## 이전 시험본 · 대검 자동 지급 포함

2026-12-24 KST · 시작 b0c7568d · [기획](../features/lab-1-1/plan.md) · [측정 폴더](../../output/verification/lab-early-game-1224/) · [소스 지문](../../output/verification/lab-early-game-1224/source.sha256) SHA-256 60db220861287bb832552cb95d1473cd61b602b5598bf5b5f6d1d88e0a816017

초반 완화 제안에 대한 사용자 진행 요청을 받아 1-1 자동·반자동에 적용했다. 세부 시험값으로 4웨이브, 2웨이브 직후 대검 무료 지급과 반자동 후속 구역 체력 배수를 정했다. 대검은 생존한 1레벨 브루노가 장검 한 자루만 가지고 있을 때 빈칸에 들어간다. 포기·패배를 포함한 구역 정산 때 저장한다. 상점까지 처치 수가 46에서 18로 줄어 새 저장의 첫 상점 잔액이 122에서 66으로 줄었다. 영혼석 단가, 경험치, 패시브 선택, 우두머리 체력은 유지했다.

### 전투 시간

[기존 측정](../../output/verification/lab-difficulty-1224/analysis.md)과 동일한 시드 101의 1~10배, 새 저장, 적 수 1배, 30Hz, 직접 명령 없음. 600초 제한. 첫 선택까지는 웨이브 대기 포함, 선택 조작 시간 제외. 이전 반자동 평균은 완료한 9판만 포함했다.

| 방식 | 이전 첫 선택 | 현재 첫 선택 | 대검 장착 | 첫 구역 완료 | 대원이 쓰러진 판 |
|---|---:|---:|---:|---:|---:|
| 자동 | 218.3초 | 96.8초 | 45.9초 | 10/10 → 10/10 | 0 → 0 |
| 반자동 | 352.7초 | 101.5초 | 47.1초 | 9/10 → 10/10 | 6 → 0 |

[시뮬레이션](../../output/verification/lab-early-game-1224/EarlyMeasure.cs)에서 패시브 시드 73, 매번 첫 선택, 상점 구매 없음. [본길](../../output/verification/lab-early-game-1224/runs.csv)과 [갈림길 경유](../../output/verification/lab-early-game-1224/detour.csv)에서 모드별 10판씩 모두 마지막 구역까지 전원 생존했다. 두 경로의 1·2구역은 같은 시드를 공유한다. [집계](../../output/verification/lab-early-game-1224/stats.log)의 아래 수치는 구역 간 이동과 웨이브 대기를 뺀 평균 초다.

| 방식 | 1 | 2 | 3 | 4 | 갈림길 자체 |
|---|---:|---:|---:|---:|---:|
| 자동 | 90.8 | 146.6 | 143.7 | 141.1 | 141.3 |
| 반자동 | 95.5 | 174.9 | 212.9 | 238.1 | 209.7 |

첫 구역 1~2분 목표는 충족했다. 이후 기존 180~240초 기준에는 자동 전 구역과 반자동 2구역이 짧다. 무구매 전원 생존 결과를 보면 후반까지 쉬울 수 있다. 자동 후반 체력을 올리는 조정은 하지 않았다.

### 확인

- PASS · 17:12 [원본 재컴파일](../../output/verification/lab-early-game-1224/original-compile.json), [콘솔](../../output/verification/lab-early-game-1224/original-console.json) 오류 0, 경고 22. 작업 중인 원본 장면을 저장하거나 재생하지 않았다.
- PASS · 별도 Unity 6000.4.3f1 사본에서 관련 EditMode 81/81. 17:10 [자동 규칙 8](../../output/verification/lab-early-game-1224/AutoBattleRuleTests.log), [저장 1](../../output/verification/lab-early-game-1224/LabSaveTests.log), 17:11 돌진 보완 후 [진행 72](../../output/verification/lab-early-game-1224/LabProgressTests.log)와 [경로 측정](../../output/verification/lab-early-game-1224/EarlyMeasure.log)을 실행했다.
- PASS · 17:11 [데이터](../../output/verification/lab-early-game-1224/data.log)와 [변조 82종](../../output/verification/lab-early-game-1224/data-self.log). 첫 구역 4웨이브와 세 방향 등장을 검사한다. 기존 50fa626b의 버섯 후퇴 해제에 맞춰 두 버섯은 후퇴 비율 0만 허용한다.
- PASS · 임시 저장 1920×1080. 17:12 [반자동](../../output/verification/lab-early-game-1224/play.log)은 전투를 고정 걸음으로 진행해 장검 56회, 대검 15회, 패시브 두 번 선택, 상점 구매와 맵 진입을 확인했다. [반자동 화면](../../output/verification/lab-early-game-1224/Command-starter.png)은 여러 걸음을 한 프레임에 처리해 피해 숫자가 겹친다. 17:13 [자동](../../output/verification/lab-early-game-1224/auto.log)은 에디터 시간 배율 4로 실제 프레임을 진행했다. [3웨이브 화면](../../output/verification/lab-early-game-1224/Auto-starter.png)에 대검 알림과 무기 두 개가 보인다. 장검 77회, 대검 21회, 첫 상점 진입과 양쪽 임시 저장 해제를 확인했다.
- FAIL · 검증 사본에서 Play 진입 시 [에디터 로그](../../output/verification/lab-early-game-1224/editor.log)의 UnityEditor.Search.SearchDatabase.cs 445행에 ArgumentOutOfRangeException이 두 모드에서 각각 한 번 발생했다. [사본 콘솔](../../output/verification/lab-early-game-1224/clone-console.json) 오류 0 조건은 충족하지 못했다. 두 번 같은 에디터 내부 문제가 나와 추가 재시도는 중단했다.
- PASS · [validator-client](../../output/verification/lab-early-game-1224/validator.json) Opus 5.5 medium 검토. 포기 때도 장비 정산, 여러 유휴 대원의 동시 합류 가능성은 유지한다. algorithm-tester 독립 Codex 검토는 돌진 지원과 2레벨 테스트가 처음 FAIL이었다. 두 건을 고쳐 같은 사례를 재검토한 결과 PASS다.
- NOT_RUN · 전체 테스트, 네 화면 비율, 전 구간 UI 조작. [2D 확인 범위](../workflows/2D-확인-범위.md)에 따라 이번 변경에 필요한 구간만 실행했다.

### 놓친 조건과 비용

첫 시도에는 마지막 한 마리만 지원해 반자동 1010의 슬라임 두 마리와 404의 원거리 버섯에서 멈췄다. [위치 기록](../../output/verification/lab-early-game-1224/trace.csv)을 보고 볼트를 노리는 적의 공격 가능 여부로 바꿨다. 검토에서 돌진 준비가 빠진 점도 보완했다. 2레벨 시험은 패시브를 선택하지 않아 출발 전에 멈췄다. [이전 결과](../../output/verification/lab-early-game-1224/level2-before.log)를 남기고 출발 조건을 맞췄다. 워크플로우 갱신 후보인 정체 시드 추적과 출발 전 단계 확인을 2D 확인 범위에 반영했다. 같은 원인을 확인하는 전체 재실행을 줄인다.

17:03~17:15 약 12분. 17:03~17:06 작업 확인과 사본 준비, 17:06~17:09 구현과 정체 원인 추적, 17:09~17:12 테스트·검토·보완, 17:12~17:15 화면과 기록 확인. 검토 75초, Claude 출력 6,410토큰. session_time.py --markdown은 10:42의 별도 세션을 집계해 제외했다. Codex 본 세션과 검토 에이전트의 토큰 수는 측정할 수 없었다.
