# 구역 상점 새로고침 검증

## 최종 규칙 · 무료 새로고침

2026-12-24 19:48 KST 사용자 요청에 따라 모든 회차에서 영혼석 차감과 잔액 검사를 제거했다. 일반 상점과 기존 직업 상점에서는 새로고침으로 저장을 실행하지 않는다. 자유 편성에서만 진열 무기 기록을 갱신한다. [설계와 확인 절차](../features/shop-reroll/plan.md)

- 기준 7270e1ae. [검증 사본과 일치한 소스 7개 및 입력 스크립트](../../output/verification/free-reroll-1224/source.sha256) 목록 SHA-256 `af02df913ad65c5e128a051b92bb43246c96a45a7e11b808a8c7be44385d1368`.
- PASS [Unity 컴파일](../../output/verification/free-reroll-1224/compile.json) 오류 0건, 변경 파일 경고 0건. [무료 리롤 테스트](../../output/verification/free-reroll-1224/ShopRerollTests.log) 7개와 배치 5개, 표시 1개로 총 13/13. 잔액 0·1·66에서 6회 연속 사용과 잔액 보존, 구매 완료 칸 교체, 장비·공용함 유지, 구역 전환, 보너스 칸, 자유 편성 저장 실패와 재시도를 확인했다.
- PASS 무료 전환분 Codex 독립 정적 검토 두 건(validator-client, algorithm-tester). 필수 지적 없음.
- PASS [장검 구매 후 2회 연속 클릭](../../output/verification/free-reroll-1224/first-play.log)에서 36→36→36, 공용함 1칸, 기존 장착 유지. 상세 해제 및 무료 표시 확인.
- BLOCKED 첫 실행의 잔액 0 준비 단계. 검증 스크립트가 기본 저장 경로만 허용해 반자동 하위 폴더에서 중지했다. 게임 코드는 유지하고 검증 입력에서 임시 루트와 실제 모드별 경로를 대조하도록 고쳤다.
- PASS [반자동 1-1 재검증](../../output/verification/free-reroll-1224/play.log)에서 임시 저장에 영혼석 0개를 설정하고 두 번 클릭했다. 0→0→0, 매번 다른 상품 6개, 버튼 활성, [무료 표시](../../output/verification/free-reroll-1224/shop.png), 임시 경로 복원, [플레이 중 오류 0건](../../output/verification/free-reroll-1224/errors.json).
- NOT_RUN 전체 테스트·실기기 빌드. 이번 변경은 가격과 표시, 저장 동작에 닿는 범위만 다시 확인했다.

19:47:41~19:48 치트 커밋과 범위 정리, 19:48~19:48:53 무료 전환, 19:48:53~19:49:25 컴파일·테스트, 19:49:25~19:51:36 입력·경로 수정·재확인 및 독립 검토, 19:52 정리. 이번 변경 약 4분 20초. 집계에 현재 세션이 없어 Codex 토큰은 미측정, Claude 호출 없음. 워크플로우 갱신 후보로 모드별 임시 경로 대조를 설계의 확인 절차에 반영했다. 재실행은 잔액 0 확인에 집중했다.

## 이전 시안 · 비용이 있던 버전의 검증 이력

아래 수치와 지문은 무료 전환 전 기록에만 해당한다.

2026-12-24 KST · L1 · [설계와 확인 절차](../features/shop-reroll/plan.md) · [실행 자료](../../output/verification/shop-reroll-1224/)

기준 0ffa75c4와 시작 당시 미커밋 변경을 포함해 프로젝트 안에 사본을 만들었다. [코드·테스트·입력 스크립트 지문](../../output/verification/shop-reroll-1224/source.sha256) SHA-256 `dc7e79091da1954fd8cd25666f87273e6d94cc21b595a205943986002471ad0f`. 변경 파일 7개와 검증 사본 일치.

- PASS 사전 검사와 Unity 6000.4.3f1 컴파일. 변경 파일의 오류·경고 0개.
- PASS EditMode 14/14. ShopRerollTests 7개(비용 상한, 구역 초기화, 보너스, 구매품 보존, 예약 기록, 저장 실패와 재시도, 잔액 경계 포함), ShopLayoutTests 5개, ShopPresenterTests와 ClasslessChoiceTests 각 1개.
- PASS [반자동 1-1 화면](../../output/verification/shop-reroll-1224/shop.png) 1920×1080. [마우스 입력](../../output/verification/shop-reroll-1224/play.log)으로 장검 구매 66→36, 다른 상품 상세를 열고 새로고침 36→36→31→21→6. 툴팁과 선택이 해제되고 판매된 칸도 채워졌다. 공용 인벤토리 한 칸과 기존 장착 장검 유지. 잔액 6일 때 비용 15 버튼 비활성, 재클릭 후 진열과 잔액 동일. 임시 저장 경로 복원.
- FAIL 콘솔 오류 0건 조건. 플레이 시작 직후 19:44:38 [Unity 검색 초기화 예외](../../output/verification/shop-reroll-1224/errors.json) 한 건이 SearchDatabase.cs 445행에서 발생했다. 이전 치트 검증에서도 같은 위치에 발생했다. 상점 진입 이후 새 예외는 없었다.
- NOT_RUN 전체 테스트, 기기 빌드, 다른 비율과 다른 모드의 실제 화면은 이번 확인 범위 밖이다.

## 시간과 회고

19:40:50~19:42 설계와 사본 준비, 19:42~19:44 구현과 테스트 작성, 19:43~19:44:25 컴파일·관련 테스트 병행, 19:44:28~19:46:03 입력과 캡처, 이후 검토·자료 정리. Tools/Harness/session_time.py --markdown 집계에는 이번 요청이 없어 Codex 본체와 독립 검토 토큰은 미측정. Claude 호출 없음.

첫 진열과 리롤에서 같은 예약을 적용하지 않도록 추첨을 분리했다. 미리 확인한 위험은 진열 교체 후 이전 슬롯의 상세가 남는 경우다. 워크플로우 갱신 후보인 구매→상세 열기→리롤 연속 입력을 위 설계의 확인 절차에 반영했다. 입력 대기 시간이 길어 구매품 보존과 선택 해제는 같은 실행에 묶고 각각의 재실행은 생략한다.

19:46~19:47 독립 마감 검토 PASS. 사용 가능한 독립 Codex 검토자 두 명이 validator-client와 algorithm-tester를 맡았다. 필수 지적 없음. 19:47 사본 종료 및 정리. 총 약 6분 30초.
