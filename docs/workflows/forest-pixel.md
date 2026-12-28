# 숲의 문턱에서 다음 지역으로

2026-12-27 · **[FP1 미술 기준](../art/아트-기준서.md#fp1) → [화면 비교](../art/wardrobe-1227/forestpixel/guide.html) → [작업 양식](../templates/forest-pixel.md)** · [이번 정리와 검증](../reviews/forest-pixel-workflow-1227.md)

사용자가 Unity에서 확인한 **ForestPixel**을 다음 HD-2D 전투 배경의 출발점으로 삼는다. FP1에 형태·수치와 적용 범위를 두고 이 문서에서는 작업 순서를 관리한다. **처음에는 같은 거리에서 새 지역이 읽히는지 한 장만 본다.** 본편 교체·공격 동작·모바일 최적화는 각각 따로 판정한다.

다음 작업을 시작할 때 아래처럼 지역과 변경점만 지정해도 된다.

> FP1 기준으로 개울 돌다리 v01을 만들어줘. 카메라와 대원, 아침빛은 고정하고 물레방아 집을 낮은 돌 아치로 바꿔줘. 배경 단독과 2인 정면을 같은 구도로 먼저 보여줘. 본편은 그대로 둬.

## 1. 무엇이 남았나

|과정|이번에 얻은 것|다시 쓸 때|
|---|---|---|
|[대원 그림체](../art/reference/hd-pixel-1227/README.md) → [의상실](../art/wardrobe-1227/README.md)|전신 4명에서 남성 8명을 추가했다. 얼굴 12종과 의상 15벌을 조합하고 머리·눈·의상을 염색한다.|웹 시제품이다. 새 옷은 같은 인물의 얼굴과 목선을 고정한다.|
|[배경 8곳](../art/wardrobe-1227/scenery/road/README.md) → [구도 비교](../art/reference/octopath-battles-1227/전투-관찰.md)|작은 대원과 큰 적을 함께 읽는 숲속 마을 입구 구도를 골랐다.|다른 지역 원화는 장소와 소재를 찾을 때 쓴다. 원화 픽셀 좌표는 Unity에 이식하지 않는다.|
|[풍차 들판](../art/wardrobe-1227/wind3d/README.md) → [입체 숲](../art/wardrobe-1227/forest3d/README.md)|FormFrame 소품, Python 지형·식생, Unity의 시차·회전과 2D 카드 배치를 연결했다.|바람·회전축과 깊이 분리는 재사용한다. 풍차의 먼 설산은 원화 일부다.|
|[아침빛](../art/wardrobe-1227/forestlight/README.md) → [픽셀 재질](../art/wardrobe-1227/forestpixel/README.md)|집의 두께, 식생 층, 등불과 공간 기준 햇빛을 만들고 같은 입체 배경 위에 재질별 도트를 얹었다.|최종 비교 원본은 ForestPixel이다. ForestLight는 재질을 빼고 원인을 찾을 때 쓴다.|

[과정 전체와 과거 측정](../art/wardrobe-1227/아트-개발기록.md) · [비용 검토](../research/hd2d-budget-1227.html) · [Unity 독립 장면](../../Assets/Game/01.Scene/ForestPixel.unity)

현재 Play에서는 **1 / 2 / 4**로 배경만·2인·4인, **좌우 / 드래그**로 회전, **휠**로 확대, **Space**로 일시정지, **R**로 자동 이동 복귀를 확인한다. 대원은 정지 카드다. 실제 전투와 저장을 거치는 장면은 별도다.

## 2. 다음 작업의 첫 5분

1. [확인 범위](2D-확인-범위.md)를 먼저 읽는다. Git 상태와 최근 커밋, 작업 대상 폴더를 확인한다. 기준을 재사용할 때 아래 지문을 확인한다. 차이가 나면 해당 입력과 원인을 기록하고 원본을 자동 복구하거나 지문을 갱신하지 않는다.
2. [정면 전투](../art/wardrobe-1227/forestpixel/baseline/duel.png)를 먼저 보고 [빈 무대](../art/wardrobe-1227/forestpixel/baseline/wide.png)에서 발 아래 길과 얼굴 뒤 여백을 짚는다. 4인 정면은 **four-front.jpg**다. squad.png는 비스듬한 연출 컷이다.
3. 양식을 새 작업 폴더로 복사한다. 장소·목적·바꿀 한 가지와 유지할 입력을 먼저 적는다. 예를 들어 돌다리의 실루엣을 고르는 동안에는 시간대와 대원을 그대로 둔다. 비교 대상끼리 이름과 저장 경로를 분리한다.

```sh
# 프로젝트 루트에서 읽기 전용으로 확인
shasum -a 256 -c docs/art/wardrobe-1227/forestpixel/baseline/SHA256
```

|작업|입력 순서|첫 결과와 판정|
|---|---|---|
|배경 원화|wide → 지역 원화(소재만) → 필요한 경우 재질 확대 한 장. duel은 크기 비교용이다.|인물·고정 발그림자·UI 없는 배경을 만들고 같은 대원을 별도 레이어로 올려 전투 거리에서 본다.|
|대원·의상|[대원 D와 재현 절차](../art/wardrobe-1227/party-dot/guide.md) → 같은 인물의 전신 → 변경할 옷 또는 얼굴 특징 한 가지|[조립 좌표](../art/wardrobe-1227/parts.js)의 목·홍채·앞머리를 확인한다. 긴 머리와 높은 깃, 원색과 크게 다른 염색을 한 화면에서 검사하고 전투 크기로 줄인다.|
|일반 몬스터|[몬스터 기획 초안](../game/monster-concepts.md)에서 장소·행동·대응을 먼저 정한다. 첫 실루엣은 기존 대원이나 적 시트를 입력하지 않고 만든다.|후보가 나온 뒤 같은 전투 거리에서 대원과 밝기·크기를 비교한다. 같은 종의 다른 자세는 향후 그 종의 채택된 기본형으로 시작한다.|
|Unity 지역|FP1 카메라·카드 → 지역 실루엣 → 표면 → 빛과 동작|같은 시각의 정면 2인으로 시작한다. 건물만 고를 때는 잎의 잔떨림과 후처리를 판정에서 뺀다.|

## 3. 3D 장면 제작 순서

|단계|작업|어긋나면 먼저 고칠 것|
|---|---|---|
|구도 FP1-A/B|카메라와 대원을 그대로 두고 전경·전투 바닥·중경 구조물·원경을 큰 덩어리로 배치한다.|대원 머리에 처마가 닿거나 수호수 발이 가리면 배경 높이와 깊이를 바꾼다.|
|건물과 자연 FP1-C|FormFrame에서 반복 소품과 움직이는 부품을 분리한다. Python에서 각도·크기·군락 간격을 조절한다.|지붕 두께와 아치의 빈 공간부터 읽는다. 큰 나무에 작은 덤불을 일렬로 반복하지 않는다.|
|표면 FP1-D|재료별 팔레트와 무늬 축을 정한다. 새 메시에는 재질 식별자를 부여하고 매핑을 기록한다.|기존 [재질 선택 코드](../../Assets/Game/03.Resources/Art/ForestPixel/MaterialTiles.hlsl)는 위치·색도 본다. 다른 지역에서 천이나 수레에 돌 무늬가 생기면 분류를 먼저 확인한다.|
|광원과 동작 FP1-E/F|접지와 대원의 밝기를 지면에 맞춘 다음 국소광과 안개를 조절한다. 회전 부품에는 로컬 좌표를 쓴다.|카메라가 돌 때 밝은 반점이나 나뭇결이 미끄러지면 좌표계를 확인한다. 대원 눈 뒤의 빛과 과한 입자부터 줄인다.|

**새 지역**은 `docs/art/<지역>-<날짜>/v01/`에 설계·지시문·입력 지문을, `output/direction/<지역>-<날짜>/v01/`에 시안을 둔다. Unity 작업은 프로젝트 사전 점검과 Unity CLI 대상 확인 후 진행한다. `Assets/Game/01.Scene/<지역>.unity`, `02.Scripts/Editor/<지역>Builder.cs`, `03.Resources/Art/<지역>/`를 분리한다. 생성기 출력 경로, 빌더의 SceneFile·Art·Output, 셰이더 이름·include, 메시·팔레트 참조를 쓰기 전에 확인한다. 공통 파일은 읽기 전용으로 재사용한다. 새 지역을 기존 빌더에 그대로 넣으면 ForestLight 메시가 다시 연결된다. 3D 팩을 쓸 때는 `KIT3D_CONFIG=3dkit.hd2d.config.json`을 확인한다.

[대원 합성 코드](../art/wardrobe-1227/wind3d/actors.mjs)는 의상실에서 0부터 세어 인물 1·9·8·11번을 Hero0~3으로 만든다. 마지막 대원만 0번 옷을 입는다. 정면 2인은 Hero1과 Hero3이다. 대원을 교체할 때는 새 옷의 밑단과 신발을 보고 Feet 값을 다시 잰다. 수호수는 별도의 Guardian.png다.

### 원본을 복원할 때만

- **보기만 할 때**는 기존 장면을 열거나 보관한 화면을 쓴다. [생성기](../art/wardrobe-1227/wind3d/models.py)와 GLB 캐시, FormFrame 도구 위치는 [풍차 기록](../art/wardrobe-1227/wind3d/README.md)을 따른다. [형상](../art/wardrobe-1227/forest3d/geometry.py)·[장면](../art/wardrobe-1227/forestlight/forest.py)·[장식](../art/wardrobe-1227/forestlight/dressing.py)·[팔레트](../art/wardrobe-1227/forestpixel/atlas.mjs) 난수 시작값은 순서대로 1227, 157, 2475, 27122026이다. 생성 순서도 보존한다.
- **다시 만들 때**는 격리한 사본에서만 실행한다. 프로젝트 루트 기준 `python3 -B docs/art/wardrobe-1227/forestlight/forest.py`는 공용 Glade.bytes를, `node docs/art/wardrobe-1227/forestpixel/atlas.mjs`는 Palette.png를 덮어쓴다. 기준 환경은 Unity 6000.4.3f1, Node 25.9.0이다. 대원 원본 → ForestStudy → ForestLight → ForestPixel 순으로 누락된 의존성만 복구한다.
- **비교용 렌더**는 편집 모드에서 한다. [빌더](../../Assets/Game/02.Scripts/Editor/ForestPixelBuilder.cs)의 Build isolated scene은 장면을 다시 저장하고 Compare까지 실행한다. Compare는 기존 출력과 before를 갱신해 ForestLight와 ForestPixel을 비교한다. 새 지역과의 비교에는 아래 보관본을 쓴다. 원래 빌더의 `Render(30,31,false,4)`는 정면 4인, `Render(0,1,false,2)`와 `Render(60,61,false,2)`는 좌우 끝 한 장씩이다.

## 4. 같은 조건에서 판정하고 인계하기

1. [비교 페이지](../art/wardrobe-1227/forestpixel/guide.html)에서 같은 구도의 보관본을 선택한다. 새 화면을 불러오고 경계선을 옮겨 얼굴·발·적 윤곽, 배경 층, 빛 순으로 본다. 표시된 십자는 투영한 바닥 위치다. 픽셀 허용 오차나 자동 합격선으로 쓰지 않는다.
2. 화면 수정은 컴파일·관련 테스트·변경 화면 한 장으로 확인한다. 가림이나 시점이 바뀔 때만 Play에서 4인과 양끝을 본다. 재질을 바꿨을 때만 같은 투영의 확대를 쓴다. 동작은 입력과 경과를 실제로 확인한다. 기존 보관본으로 충분하면 영상·전 구간 렌더를 생략한다. 새 기능과 묶음 검증은 [확인 범위](2D-확인-범위.md)를 따른다.
3. 가려짐 → 광량 → 표면 순으로 원인을 하나씩 좁혀 실패한 조건만 다시 본다. 같은 지적의 수정이 두 차례 실패하면 멈추고 각 시도와 남은 차이를 보여 준다. 취향은 사용자가 고른다. 수치 추정만으로 재생성을 반복하지 않는다.
4. 양식에 유지·변경·미해결과 근거를 적는다. 채택 전에는 항상 FP1에서 다시 시작한다. 새 선택이 생기면 해당 범위만 새 버전으로 고정하고 기준서에 이유와 근거를 연결한다. 이전 사진과 지문은 보존한다. 같은 설명을 써도 생성 이미지는 달라질 수 있어 실제 입력·설정과 선택한 결과를 함께 남긴다.


### 비교 페이지 보관

[원본 HTML](../art/wardrobe-1227/forestpixel/guide.html)은 옆의 baseline 폴더와 함께 연다. 한 파일로 다시 묶으려면 루트에서 `python3 -B docs/art/wardrobe-1227/forestpixel/pack_guide.py`를 실행한다. [생성기](../art/wardrobe-1227/forestpixel/pack_guide.py)는 지문을 검사하고 10장과 기준·절차·작업지 본문을 `output/direction/wardrobe-1227/forestpixel/guide.html`에 넣는다. 이미지와 본문은 오프라인에서 쓸 수 있고 내려받은 Markdown의 소스 링크는 프로젝트의 원래 문서 위치를 기준으로 한다.
