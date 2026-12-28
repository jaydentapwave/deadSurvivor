# 여행자의 옷장

[설계](plan.md) · [브라우저용 단일 파일](../../../../output/direction/wardrobe-1227/clover-parts/closet.html) · [Unity 플레이 캡처](../../../../output/direction/wardrobe-1227/clover-parts/closet.png) · [검사 지문](SHA256)

## 사용

1. Unity에서 [숲 마을](../../../../Assets/Game/01.Scene/ForestPixel.unity) 또는 Pixel로 시작하는 8개 장면 중 하나를 열고 Play를 누른다. 오른쪽 위 옷장 버튼이나 C로 연다. 옷장이 열려 있는 동안 네 명이 정면 카메라에 보인다.
2. 대원 01~04를 고른 뒤 부위별 화살표로 바꾼다. 초기화는 선택한 대원의 네 부위만 되돌린다. 취소, Esc, C는 이번에 바꾼 모든 대원을 저장 전 모습으로 돌린다.
3. 적용하고 닫기를 누르면 네 대원 외형이 WindStudy.Clover.Parts.v1 키에 저장된다. 맵을 바꿔도 유지된다. 브라우저에서는 그림을 누르고 조합 저장을 누른다. 브라우저와 Unity 저장 공간은 독립적이다.

## 조합과 제작

네 부위에 네 선택지씩 한 대원당 256가지다. 머리는 얼굴과 머리 모양을 함께 교체한다. 가방과 팔은 상의에 딸리며 현재 전장용 한 방향 정지 시안이다. 본편 Main과 OutGame, 전투 수치, 전리품과 인벤토리는 건드리지 않는다.

- [원본과 윤곽](../../../../Assets/Game/03.Resources/Resources/Art/Clover/)은 앞선 마을 옷, 원정복, 새 여행복 PNG를 그대로 담은 bytes와 patterns.json으로 구성한다. 각 조각은 원본 스트립의 x 오프셋을 더한 396 × 724 영역에서 좌상단 기준 다각형을 사용한다. 0~3 머리, 4~7 상의, 8~11 하의, 12~15 신발, 16~18 양말과 허리 보충이다. [그리기](../../../../Assets/Game/02.Scripts/Features/WindStudy/View/CloverParts.cs)와 [웹 시안](rig.js)은 같은 기준점을 쓴다. 양말, 허리, 하의, 신발, 상의, 머리 순으로 겹친다. 브라우저와 엔진의 경계 픽셀 처리에는 차이가 있다.
- 웹 재조립은 프로젝트 안에 기존 clover-mix/ForestPixel.png 렌더가 있을 때 이 폴더의 pack.py를 실행한다. 결과물은 output/direction/wardrobe-1227/clover-parts/closet.html이다.

## 확인 기록

2026-12-28 KST · d65adaa4에서 시작 · L1 · 실행 20261228-clover-parts

- PASS [컴파일](../../../../output/direction/wardrobe-1227/clover-parts/compile2.json) 및 [관련 EditMode 6건](../../../../output/direction/wardrobe-1227/clover-parts/test.json). 256가지 조합의 값, 취소, 초기화, 잘못된 저장 처리 포함. 모든 조합의 외형을 일일이 검수한 것은 아니다.
- PASS 숲 마을 게임 프레임에서 EventSystem 레이캐스트 후 버튼 클릭으로 [변경과 취소·적용](../../../../output/direction/wardrobe-1227/clover-parts/changed.txt), 종료 뒤 달빛 호수 [복원](../../../../output/direction/wardrobe-1227/clover-parts/restored.txt). 저장 키가 없던 시작 상태로 원복했다. 최초 종료 중 Unity DefaultScenario의 Stopping/Idle 상태 단언 1건이 있었다. 원인을 확정하지 못했으며 다음 두 종료에서 재현되지 않았다. 최종 [콘솔](../../../../output/direction/wardrobe-1227/clover-parts/lastconsole.json) 추가 오류 0건, OutGame 복귀.
- 독립 마감 검토는 Claude 인증 불가로 같은 계열 Codex 검토자가 수행했다. 첫 판정 FAIL. 옷장 누름이 자동 회전에 간섭하고 우측 노치가 고려되지 않았다. [풍차 들판 수정 확인](../../../../output/direction/wardrobe-1227/clover-parts/input-safe.txt) PASS. 포인터 시작 위치와 드래그·해제를 분리하고 1920 × 1080 중 우측 200px을 제외한 모의 안전 영역에서 패널 끝 1678px을 확인했다. 실제 기기와 나머지 여섯 맵의 개별 Play는 NOT_RUN.
- PASS 브라우저의 부위별 선택, 대원 전환, 초기화, 취소, 저장과 다시 열기. 테스트에서 확인한 발목 공백, 허리 이중 벨트와 블라우스 옆선은 조각별 접점 및 양말과 허리 받침으로 보완했다. 확대 시 원본 옷 일부가 가느다랗게 보이는 조합이 있다.
- 워크플로우 갱신 반영. 다음 선택지 추가 시 최고·최저 부츠와 긴 코트, 치마를 교차해 먼저 본다. 전체 경우의 중복 캡처를 대신한다. 에디터 콜백에서는 다른 뷰의 크기를 읽을 수 있으므로 실제 게임 프레임에서 열기 다음 프레임에 클릭한다. CLI 인자는 연결된 에디터의 도움말에서 확인한다. 이번 설치본은 save_path, async_tests, enable을 사용한다. 화면 검증은 unity-cli.md, common-workflows.md, playmode-verification-loop.md, unity-cli-commands.md, uGUI의 Canvas, Canvas Scaler, Basic Layout, Rect Transform, Event System, Input Modules, Graphic Raycaster 지침을 참고했다.
- 약 13분 20초. 01시 37분 16초부터 범위와 준비 93초, 파츠 설계와 시착 156초, Unity 연결 132초, 컴파일과 두 장면 검증 165초, 브라우저와 피드백 수정 및 확인 177초, 정리 약 77초. session_time.py --markdown에 이번 실행의 Codex 토큰과 하위 검토 1건이 잡히지 않아 미집계다. Claude 인증 시도는 출력 0토큰이다. 다음에는 임시 캡처와 인자 오류를 줄이기 위해 CLI 도움말 확인을 먼저 한다.
