# 풍차 들판 · 잿빛 일식

[브라우저에서 비교](../../../../../output/direction/wardrobe-1227/index.html#eclipse) · [배경](../../../../../output/direction/wardrobe-1227/eclipse/field.png) · [대원 배치](../../../../../output/direction/wardrobe-1227/eclipse/battle.png) · [영상 12초](../../../../../output/direction/wardrobe-1227/eclipse/windmill.mp4)

1-1의 풍차 들판 한 구역을 다시 그린 후보다. [바탕](terrace.png)의 아래 절벽과 위쪽 밀밭을 높이로 구분하고 돌담 너머로 계곡이 보이게 했다. 갈라진 석조 고리와 [슬라임](slime.png)의 붉은 균열은 잿빛 일식의 흔적이다. [날개](sails.png)는 바탕에서 분리했다. 각 그림과 같은 이름의 txt에 생성 지시문을 보관한다.

- 대원 넷은 직전 전투 맵과 같은 크기와 초기 대형이다. 지역을 고른 뒤 기존 들판과 잿빛 일식을 번갈아 누를 수 있다. 이동 시 각 대원의 발을 지형 안에 두도록 위아래 경계를 선분으로 근사했다. 적 포함은 1구역 마지막 웨이브의 슬라임 6마리 배치다.
- [렌더링](../../mill.js)은 날개와 탑 그림자, 구름 그림자, 낙엽, 빛 알갱이, 석조 고리의 불씨와 폭포 물보라를 그린다. 전체 지형과 대원, 적 동작은 고정했다. 다른 전장과 의상실은 기존 그림을 사용한다.
- 프로젝트 루트에서 `node docs/art/wardrobe-1227/build.mjs`로 단일 HTML을 만든다. PNG와 영상은 `output/direction/wardrobe-1227/eclipse/render`에 @napi-rs/canvas 0.1.80을 로컬 설치한 뒤 `node docs/art/wardrobe-1227/render-mill.mjs --video`로 내보낸다. 영상에는 ffmpeg가 필요하다. 출력 시 대원은 예시 조합으로 고정한다.

## 확인 기록

2026-12-27 KST · 1b39bc64 · [지문](../../../../../output/direction/wardrobe-1227/eclipse/SHA256)

- PASS · JS 구문, 빌드, Chrome의 이전·신규 비교, 배경만·네 명·적 포함, 정지와 재생, WASD 오른쪽 위 이동과 초기화, PNG 두 장, MP4 1672×942 24fps 288프레임과 [네 시점](../../../../../output/direction/wardrobe-1227/eclipse/frames.png)을 확인했다. 원화 1672×941의 아래 한 줄은 영상 인코딩에 맞춰 덧댔다.
- FAIL → PASS · 회전축의 높이보다 날개의 세로 회전 반경이 커서 처음에 끝이 잘렸다. 축을 내려 (1366, 117)에 맞추고 세로 반경을 약 107px로 줄였다. 워크플로우 갱신 후보를 이 절에 반영했다. 대각선 정지 화면만 보는 확인을 빼고 기존 영상 확인에서 수직 날개의 상단 여유를 함께 본다.
- NOT_RUN · Unity 적용, 실제 경로 탐색과 충돌, 전투 동작 및 HUD·모바일 성능. 채택 여부는 미정이다.
- 20시 32분 14초~20시 38분 10초 약 5분 56초. 기획 대조와 세 원화 2분, 화면 구현 1분 44초, 판독과 회전 수정 및 영상 출력 1분 27초, 영상 확인과 기록 45초. session_time.py가 다른 세션을 반환해 제외했다. Codex 토큰 미집계, 하위 에이전트 없음.
