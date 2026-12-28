# 여덟 곳의 전장 · FP1 지역 시안 v01

[비교 페이지](../../../../output/direction/wardrobe-1227/regions/index.html) · [32초 영상](../../../../output/direction/wardrobe-1227/regions/regions.mp4) · [오프라인 묶음](../../../../output/direction/wardrobe-1227/regions/FP1-Regions.zip) · [원화와 의도](brief.md) · [기준](../../아트-기준서.md#fp1)

같은 FP1 카메라와 2D 대원, 수호수, 접지, 렌즈를 두고 [원정 지도 8곳](../scenery/road/README.md)의 지역별 인상을 입체 무대에 옮겼다. 큰 건물과 산맥·폭포·배는 원화 상단을 고정된 원경 평면에 투영한다. 원화 전체의 바이트를 보존하고 화면에서 상단만 사용한다. 바닥과 근경 소품은 FormFrame 도형과 직접 만든 메시다. 카메라를 돌리면 난간과 나무가 원경 앞에서 움직인다. 바닥과 소품에 따라 흙·슬레이트·판재를 선택하며 FP1 도트 팔레트를 공유한다.

|Unity 독립 장면|정면 2인|입체 배치와 연출|배경 삼각형¹|
|---|---|---|---:|
|[PixelMill](../../../../Assets/Game/01.Scene/PixelMill.unity)|[풍차 들판](../../../../output/direction/wardrobe-1227/regions/mill/duel.png)|회전 날개, 밀밭, 울타리, 양귀비|39,052|
|[PixelBridge](../../../../Assets/Game/01.Scene/PixelBridge.unity)|[개울 돌다리](../../../../output/direction/wardrobe-1227/regions/bridge/duel.png)|석재 난간, 푸른 깃발, 물 위 반짝임|30,112|
|[PixelGrove](../../../../Assets/Game/01.Scene/PixelGrove.unity)|[바위 숲](../../../../output/direction/wardrobe-1227/regions/grove/duel.png)|이끼 기둥, 부서진 아치, 계단|30,152|
|[PixelCamp](../../../../Assets/Game/01.Scene/PixelCamp.unity)|[붉은 야영지](../../../../output/direction/wardrobe-1227/regions/camp/duel.png)|목책, 군기, 불꽃과 불티|21,040|
|[PixelPass](../../../../Assets/Game/01.Scene/PixelPass.unity)|[수정 샛길](../../../../output/direction/wardrobe-1227/regions/pass/duel.png)|각진 보라 수정, 청록 버섯 군락|28,878|
|[PixelLake](../../../../Assets/Game/01.Scene/PixelLake.unity)|[달빛 호수](../../../../output/direction/wardrobe-1227/regions/lake/duel.png)|회전 고리, 등나무와 수면 반짝임|32,292|
|[PixelMaple](../../../../Assets/Game/01.Scene/PixelMaple.unity)|[단풍 산사](../../../../output/direction/wardrobe-1227/regions/maple/duel.png)|난간, 단풍, 낙엽과 돌바닥|35,014|
|[PixelHarbor](../../../../Assets/Game/01.Scene/PixelHarbor.unity)|[설원 항구](../../../../output/direction/wardrobe-1227/regions/harbor/duel.png)|부두, 밧줄, 짐과 눈발|21,502|

¹ 메시 파일의 다섯 묶음 합계. 원경 평면 2개 삼각형, 인물, 그림자와 후처리는 제외했다. 본편 1-1, 스테이지 데이터, 저장, 빌드 목록은 이 작업의 변경 범위 밖이다. 대원은 정지 카드다. 자동 회전 범위에서 보는 것을 권장한다. 수동 회전 끝에서 원경 가장자리가 어두워지고 늘어나며 먼 구조물 내부에 시차가 없다. 지역별 바닥과 발광은 달리했지만 대원 윤곽광은 공통이다. 다음 개선은 야간 인물색과 양쪽 원경 확장부터 본다.

## 열기와 재현

- 비교 페이지에서 지역과 2인·4인·배경만·좌우 끝·원화 비교·움직임을 고른다. 원화 비교는 새 배경 단독 화면과 비교한다. ZIP은 풀고 index.html을 연다.
- Unity에서 위 장면 하나를 열고 Play. 1 / 2 / 4는 배경만 / 2인 / 4인, 좌우·드래그는 시점, 휠은 배율, Space는 정지, R은 자동 이동 복귀다.
- 루트에서 `python3 -B docs/art/wardrobe-1227/regions/regions.py`로 지역 메시를 갱신한다. [생성기](regions.py)는 [형상 라이브러리](../forest3d/geometry.py)와 기존 FormFrame 캐시를 사용한다. 시드는 122700에 표 순번(0부터)을 더한다. [원경](../../../../Assets/Game/03.Resources/Art/PixelRegions/Horizon.shader)과 [무대](../../../../Assets/Game/03.Resources/Art/PixelRegions/Regions.shader)는 별도 재질이다. 기존 FP1을 수정하지 않는다.
- 신규 버전은 작업 폴더와 장면 경로를 먼저 분리한다. 이번 버전 재구성은 편집 모드에서 지역 장면을 닫고 DeadSurvivor → Pixel Regions → Build isolated scenes. [소유 빌더](../../../../Assets/Game/02.Scripts/Editor/PixelRegionsBuilder.cs)가 장면을 다시 열어 참조를 검사한다. 기존 v01 경로를 다시 쓴다.
- 같은 빌더의 Front(), Render(0,8,1), 지역 i마다 Render(i,i+1,2)를 순서대로 실행한다. 24fps 96프레임씩 만든 뒤 `python3 -B docs/art/wardrobe-1227/regions/export.py`로 [영상과 ZIP](export.py)을 내보낸다. 페이지 소스는 [index.html](index.html)이고 출력 폴더에 이미지와 같이 복사해야 작동한다.

## 작업과 확인 기록

2026-12-27 KST · 시작 HEAD b55984ae · [입력·장면 82개 지문](SHA256) · [출력과 확인 파일 60개 지문](../../../../output/direction/wardrobe-1227/regions/SHA256). 현재 시안은 사용자 선택 대기다.

- PASS · 22시 53~59분 project-doctor configured, Unity 6000.4.3f1, CLI 1.4.0 프로젝트 내부 사본. 컴파일 오류 0, 경고 93 중 이번 빌더 0. 지문 목록 c2530baa88b2922ca7a62d33e29806f628e83c4982dc988241a123da4b72ab2c. FP1 지문 59개 유지. 8개 원화와 가져온 파일 일치. 메시 인덱스 및 크기 확인. 별도 지역용 EditMode 테스트는 찾지 못했다.
- PASS · 23시 02~05분 각 지역 duel, wide, four, left, right 총 40장과 [32초 영상 표본](../../../../output/direction/wardrobe-1227/regions/decoded.jpg)을 열어 대형, 좌우 가림, 소품과 카메라 움직임을 확인했다. 전체 768프레임 디코딩, 지역별 3프레임 판독. [페이지](../../../../output/direction/wardrobe-1227/regions/webcheck.jpg)에서 8개 미리보기, 호수·항구 영상 4초, 비교선 50→51%, ZIP 무결성을 확인했다.
- PASS · 23시 04분 [풍차 Play](../../../../output/direction/wardrobe-1227/regions/playcheck.jpg) 프레임 682→2686, 날개 69.17°→277.06°, 입력 4로 Hero0과 네 대원 표시. 에디터 2인 한 프레임 드로우 콜 25, 총 50,652삼각형, 그림자 생성 렌더러 2. 과거 숲의 문턱 24, 163,190, 2. 4인 29, 50,660. 시작 설정과 OutGame 복원, 종료 콘솔 오류 0.
- NOT_RUN · 나머지 7곳의 개별 Play, 본편 전투, 실기기 FPS와 메모리, 독립 리뷰, 전체 회귀. 유료 생성 0. 사용한 Unity 절차는 unity-cli, integration-advanced, playmode-verification-loop, unity-pipeline의 scripts, build-and-compilation, runtime, editor-lifecycle-and-observability, capture, wait다.
- 워크플로우 갱신 후보 반영 · 원화에 이미 있는 고리와 아치를 재조립해 겹쳤다. 고리 중심을 맞추고 새 아치를 반대편에 배치했다. 끝 시점의 거울 반복을 완화했다. 다음 지역도 원화 속 랜드마크와 새 메시의 실루엣을 비교하고 기존 좌우 끝 캡처를 재사용한다. 별도 궤도 전수 렌더는 생략한다.
- 실행 중 다른 세션의 본편 Play와 리로드로 렌더가 중단됐다. 다른 작업이 끝난 것을 확인하고 없는 마지막 세 지역만 재개했다. 초기에 본편 저장 실패 모의 테스트 로그 6개와 테스트 중 생성된 빌더 파일 경고가 있었다. 종료 시점과 구분했다. 캡처 명령이 Assets/output 아래에 만든 이번 캡처와 메타 파일은 프로젝트의 출력 폴더로 옮겼다. 다음 동시 작업은 편집 모드와 테스트 상태를 확인하고 지역별 중단 지점부터 재개한다.
- 시간 · 22시 53분 53초~55분 39초 원화와 환경, ~58분 48초 형상·재질, ~23시 00분 첫 빌드, ~02분 05초 화면 수정, ~04분 06초 연속 렌더·비교 페이지, ~05분 32초 Play와 내보내기 확인, 이후 약 1분 기록. 총 약 12분 30초. Tools/Harness/session_time.py --markdown은 다른 10시 42분 세션만 반환해 이번 Codex 토큰 미집계. 하위 세션·Claude 호출 없음.
