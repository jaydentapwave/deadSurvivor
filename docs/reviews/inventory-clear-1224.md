# 공용 인벤토리 비우기

2026-12-24 KST · b8648e53 작업 트리 · [범위](../features/inventory-clear/plan.md) · [검증 사본의 파일 목록](../../output/verification/inventory-clear-1224/files)

상점과 정비의 공용 인벤토리 제목 옆에 비우기를 추가했다. 보관 중인 미장착 아이템만 대상으로 한다. 빈칸뿐이면 비활성화한다. 확인창에 개수를 표시하고 삭제 시 환불·복구가 불가능함을 안내한다. 시험판 입구에서 모든 배낭을 기본 장비로 되돌리는 기존 버튼은 유지했다.

- PASS 19:06 Unity 6000.4.3f1 [사본 컴파일](../../output/verification/inventory-clear-1224/compile.json) 오류 0건, 경고 14건. 이번 변경 파일의 경고는 없다. 소스 및 메타 9개가 사본과 일치했다. [지문](../../output/verification/inventory-clear-1224/source.sha256)의 SHA-256은 292d1afbc65913aa3a66d73bdaa94c1e192e2f6ec7ece9171fc885b4cd8dd104. 같은 작업 폴더에 진행 중인 별도 직업 변경의 19:02 사본을 사용했다.
- PASS 19:06:20 [InventoryClearTests](../../output/verification/inventory-clear-1224/InventoryClearTests.log) 3/3. 무기와 보조품을 구매한 뒤 상점·정비에서 삭제하고 다시 로드한 전체 저장값을 비교했다. 재고·장착품 유지, 빈 상태·다른 화면·보관 상태 변경 시 실행 거절, 저장 실패 시 메모리와 파일 보존 확인.
- PASS 독립 검토는 같은 계열 Codex validator-client가 맡았다. 처음에는 확인창에서 방향키로 배경에 초점을 옮길 수 있었다. 취소와 삭제 사이의 명시적 방향 지정, 실패 시 닫기만 선택 가능하도록 수정하고 재검토했다.
- PASS 19:06:50~19:08:50 [반자동 Play 입력](../../output/verification/inventory-clear-1224/play.log) 1920×1080. [상점](../../output/verification/inventory-clear-1224/shop.png)에서 장검 구매 후 [확인창](../../output/verification/inventory-clear-1224/confirm.png) 취소 시 1개가 남았다. 삭제 후에는 0개, 영혼석 36, 장착 장검 그대로, 구매함 유지, 도착 표시 제거와 버튼 비활성 확인. 숫돌을 구매해 [정비](../../output/verification/inventory-clear-1224/prep.png)로 이동 후 선택한 채 삭제했다. 선택 해제, 저장된 공용 아이템 0개, 영혼석 6개, 장착 장검 유지와 두 화면에서 확인창의 버튼 탐색 범위를 확인했다.
- FAIL 첫 Play의 [콘솔 오류 0건 조건](../../output/verification/inventory-clear-1224/errors.json). 입력 시작 전 19:06:46에 UnityEditor.Search.SearchDatabase.cs 445행의 검색 인덱스 예외가 한 건 발생했다. 게임 코드의 예외는 없었다.
- NOT_RUN 실기기·실제 패드 입력, 다른 화면비, 전 구역 회귀, 다른 세션의 직업 변경 판정. 사용자 저장은 조작하지 않았다.

## 시간과 놓친 점

19:01:17~19:02:47 기존 초기화 범위와 동시 작업 확인, 19:02:47~19:05:14 설계·사본·구현·테스트 작성, 19:05:14~19:06:36 컴파일과 검토·포커스 수정. 사본의 Unity 연결 포트가 7803에서 7802로 바뀌는 동안 첫 컴파일 요청이 401로 실패했다. 대상 경로와 PID를 재확인한 뒤 재시도했다. 토큰 집계 도구에는 다른 세션만 나타나 Codex 본체·검토 토큰은 미측정이다. Claude 호출은 없었다.

워크플로우 갱신 후보는 확인창에 들어갔을 때 배경 동작으로 초점이 벗어나지 않는지 기존 입력 경로에 포함하는 것이다. [2D 확인 범위](../workflows/2D-확인-범위.md)에 반영했다.

19:06:36~19:08:56 실제 입력과 화면 확인, 19:08:56~19:09:45 시작 오류 분리·기록·사본 정리. 총 약 8분 28초. [시험판 입구까지만 연 재확인](../../output/verification/inventory-clear-1224/startup.log)에서도 19:09:12에 같은 [에디터 검색 예외 1건](../../output/verification/inventory-clear-1224/startup-errors.json)이 발생했다. 이때는 인벤토리 화면을 열지 않았다. 두 번 모두 콘솔 무오류 판정은 FAIL로 남기며 에디터 인덱스와 설정은 변경하지 않았다. 실제 입력에서 가장 많은 시간은 마우스 입력마다 에디터 응답을 기다리는 데 들었다.
