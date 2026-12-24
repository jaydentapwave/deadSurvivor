# 1-1 공용 인벤토리와 상품 툴팁 검증

2026-12-24 KST · fb6617fd 기반 작업 트리 · [설계](../features/shop-tooltip/plan.md) · [검증 파일](../../output/verification/shop-tooltip-1224/)

## 구현과 판정

- 1-1 자동·반자동의 공용 인벤토리는 보조품과 무기를 한 칸에 한 개씩 총 10개 보관한다. 기존 waitingWeapons 저장 키와 무기 위치를 유지한다. 보조품 중복은 기존 보유품 경험치 강화로 표시한다. 장착한 무기만 발동한다. 무기 합성 배율과 가격은 유지했다.
- PASS 18:20 Unity 6000.4.3f1 검증 사본 [컴파일](../../output/verification/shop-tooltip-1224/compile.json) 오류 0, 경고 111. 변경 파일의 경고는 없다. 변경한 C# 17개가 사본과 일치했다. 실행 스크립트를 포함한 [지문 목록](../../output/verification/shop-tooltip-1224/source.sha256)의 SHA-256은 bdad2126268652f7d76951241a83368cea5f91e2578f249482464fdcd2e934b9. [데이터 검사](../../output/verification/shop-tooltip-1224/data.log) 통과.
- PASS 18:15~18:20 EditMode 105개. [LabProgressTests](../../output/verification/shop-tooltip-1224/LabProgressTests.log) 86, BagServiceTests 8, BagPreviewTests 5, ShopPresenterTests 1, ShopLayoutTests 5. 만석 직접 합성, 잘못된 직업, 저장 실패 시 재화·재고·등급 보존, 보조품 강화 후 다른 대원 장착과 회수·저장·판매를 포함한다.
- PASS 같은 계열 Codex 독립 검토. 설계 검토 1명과 마감 validator-client, algorithm-tester가 각각 참여했다. 공용 보조품의 저장과 직업 조건, 만석 상태의 드래그를 설계에 반영했다. 두 마감 담당자가 최초 지적에 대한 수정을 재확인했다.
- PASS 18:22:26~18:23:33 [반자동 Play 입력](../../output/verification/shop-tooltip-1224/play.log), 1920×1080 임시 저장. [목록](../../output/verification/shop-tooltip-1224/layout.png)과 [장검 상세](../../output/verification/shop-tooltip-1224/tooltip.png)의 안전 영역·겹침 확인. 구매 66→36, [공용 1번 칸](../../output/verification/shop-tooltip-1224/inventory.png) 표식과 탭 후 판매 버튼 확인. 다른 직업은 거절하고 [브루노 장검 합성](../../output/verification/shop-tooltip-1224/merged.png) 성공. 숫돌을 상품에서 공용 9번 칸으로 직접 끌어 36→6. 대검 견본은 기존 검증 경로가 잔액을 46으로 맞춘 뒤 배낭에 직접 구매해 16이 됐다. 10번 칸으로 보관·재장착했다. [정비](../../output/verification/shop-tooltip-1224/prep.png)에서 숫돌을 레나에게 끌어 저장을 확인했다. [신규 콘솔 오류](../../output/verification/shop-tooltip-1224/errors.json)는 커서 737~745에서 0건이다. 이전 저장 실패 테스트 로그와 분리했다.
- NOT_RUN 자동 모드 별도 Play, 본편·전 구역 회귀, 실기기 멀티터치, 다른 화면비. 원본 에디터와 기존 장면·필드 작업은 건드리지 않았다.

## 놓친 점과 작업 기록

- 18:07:56~18:09 사전 확인·설계. 18:09~18:15 구매·저장·화면 구현. 18:15~18:18 관련 테스트와 플레이 경로 갱신. 보조품을 다른 대원의 배낭에서 다시 꺼내는 테스트가 실제 선택을 생략하고 장착 성공값을 기대해 85/86이었다. 재선택과 보관 결과 Stored를 확인하도록 고쳐 86/86을 확인했다.
- 18:18~18:20 독립 검토와 첫 입력. [첫 Play](../../output/verification/shop-tooltip-1224/play-1.log)는 셀에서 손을 떼면 상점 배경 클릭도 처리해 거절 사유가 지워졌다. 배경에서 누르고 뗀 경우만 닫고 드래그를 시작한 포인터만 종료할 수 있도록 했다. 직접 끌어 공용함에 넣은 상품도 NEW 표식을 켠다.
- 18:20~18:22 [두 번째 Play](../../output/verification/shop-tooltip-1224/play-2.log)에서 입력은 통과했지만 안전 영역 검사는 FAIL이었다. 실제 게임 화면 1920×1080에 Device Simulator의 2566×960 안전 영역이 적용됐다. 검증 사본의 Simulator 창만 닫아 일반 Game 뷰 좌표로 다시 측정했다.
- 워크플로우 갱신 후보를 [2D 확인 범위](../workflows/2D-확인-범위.md)에 반영했다. 셀을 눌렀다가 뗀 결과, 두 구매 경로의 도착 표시와 시뮬레이터의 크기를 기존 입력 경로에서 함께 확인한다. 별도 표식 확인용 Play는 생략한다. session_time.py --markdown에는 이번 세션 집계가 없어 Codex 본체와 하위 에이전트 토큰은 미측정이다. Claude 실행은 없었다.
- 18:22~18:24 최종 Play와 기록·정리. 전체 약 16분. 임시 저장과 입력을 복구하고 검증 사본만 [종료](../../output/verification/shop-tooltip-1224/close.log) 후 삭제했다. 검증 중 가장 긴 반복 작업은 화면 좌표 불일치로 인한 Play 재실행이었다.
