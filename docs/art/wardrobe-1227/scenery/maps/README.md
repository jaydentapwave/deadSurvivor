# 들판 1-1 · 전투 맵 시안

[미리보기](../../../../../output/direction/wardrobe-1227/index.html#maps) · [대원과 적](../../../../../output/direction/wardrobe-1227/maps/wave.jpg) · [배경만](../../../../../output/direction/wardrobe-1227/maps/empty.jpg) · [PNG 4장](../../../../../output/direction/wardrobe-1227/maps/stage-1-1.zip)

- [직전 HD-2D](../../../../../output/direction/wardrobe-1227/maps/before.jpg)와 [새 들판](../../../../../output/direction/wardrobe-1227/maps/party.jpg)의 네 대원을 비교한다. 새 버전은 가로와 세로가 각각 이전의 40%다. 한 명 보기에도 전장 크기를 사용한다. 의상실의 확대 화면은 유지한다.
- [풍차 들판](meadow_path.png), [개울 돌다리](stream_bridge.png), [바위 숲](rocky_grove.png), [붉은 야영지](camp_flags.png). 각각 1672×941 PNG 한 장이다. 생성 지시문은 같은 이름의 txt에 있다. 큰 물체와 전경을 상하단으로 옮겨 중앙에 평지를 확보했다.
- [게임 설정](../../../../../Assets/Game/03.Resources/Resources/Data/Stage/stage_1_1.json)에서 본길 네 구역의 배경 이름, 길이와 대형 간격을 읽는다. 샛길은 3구역의 바위 숲을 공유한다. 적 포함은 [본길 마지막 웨이브](../../../../../Assets/Game/03.Resources/Resources/Data/Lab/classless_rules.json)의 종류와 수에 맞춘 정지 배치다. 적 위치와 화면 투영은 예시이고 우두머리는 기존 멧돼지를 키워 표시한다. 바닥을 누르거나 WASD로 대형 전체를 옮긴다. 지역을 다시 고르면 초기화된다.

## 작업과 검증

2026-12-27 KST · 1b39bc64 · [소스와 결과 지문](../../../../../output/direction/wardrobe-1227/maps/SHA256)

- PASS · 설정 확인, Node 구문과 단일 HTML 빌드, 후보 4장, ZIP 검사, Chrome의 이전 HD-2D와 전투 맵 전환, 네 명·적 포함·배경만·모아보기, [다리 아래 경계](../../../../../output/direction/wardrobe-1227/maps/edge.jpg)에서 WASD 이동 및 지역 초기화.
- FAIL → PASS · 최초 접속에서 이전 페이지가 표시돼 빌드별 주소로 다시 열었다. 브라우저 자동화의 캔버스 입력이 중앙으로 들어가 경계를 검사하지 못했다. 키보드 입력을 추가하고 이동 전후 캡처를 비교했다. 워크플로우 갱신 후보를 이 절에 반영했다. 다음에는 같은 주소 재시도와 중앙 클릭 반복을 생략하고 버전별 주소와 위치가 다른 두 화면으로 확인한다.
- NOT_RUN · 임의 위치 마우스 입력의 정확도, 모바일 실기, Unity 적용, 실제 전투와 HUD, 충돌·길 찾기. 기존 게임 자산은 읽기만 했다.
- 20시 23분 22초~20시 30분 20초 약 6분 58초. 자료와 생성 3분 19초, 화면 연결 1분 5초, 브라우저 확인·조작 개선 2분 11초, 패키지·기록 23초. session_time.py의 10시 42분 별도 세션은 제외했다. 본체 토큰 미집계, 하위 에이전트 없음.
