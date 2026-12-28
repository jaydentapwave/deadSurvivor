# 숲의 문턱 · 아침빛

[제작 목표](brief.md) · [이전 시안](../forest3d/README.md) · [장면](../../../../Assets/Game/01.Scene/ForestLight.unity) · [빌더](../../../../Assets/Game/02.Scripts/Editor/ForestLightBuilder.cs)

## 직접 비교하기

출력은 프로젝트의 `output/direction/wardrobe-1227/forestlight/`에 있다. forest-light.zip을 풀고 index.html을 열면 된다. 전후 비교에서 경계선을 끌거나 이전·반반·아침빛을 선택한다. 전투, 마을 전경, 건물 확대, 물레방아 확대, 4인 구도는 같은 시점과 시간에서 양쪽을 비교한다. 영상은 12초 1080p, 카메라 조작은 대형별 61개 정지 화면이다.

실제 장면은 ForestLight.unity를 단독으로 열고 Play에서 확인한다. 1·2·4로 배경과 대형을, 좌우 키와 드래그로 시점을 바꾼다. 휠은 확대, Space는 일시정지, R은 자동 카메라 복귀다. 본편 전투·세이브·기존 시안은 변경하지 않았다.

## 달라진 점과 남은 한계

- 건물은 지붕 널의 깊이와 간격을 달리하고 처마의 서까래, 현관 금속 장식, 창틀과 화분, 담쟁이를 배치했다. 등불의 밝기가 가까운 기둥과 계단에 거리에 따라 번진다. 확대하면 반복되는 목재 무늬와 각진 창가 식물이 남는다.
- 자연물은 큰 가지, 덩굴, 꽃이 핀 관목, 뿌리와 버섯, 돌길과 흩어진 낙엽으로 층을 만들었다. 전투 띠 중앙은 낮은 소품만 남겼다. 잎은 바람에 반응하는 면을 조합했다.
- 빛은 [공유 계산](../../../../Assets/Game/03.Resources/Art/ForestLight/Canopy.hlsl)으로 시선과 광선이 가장 가까워지는 지점을 구하고, 보이는 표면까지의 거리로 안개 빛을 제한한다. [숲](../../../../Assets/Game/03.Resources/Art/ForestLight/Woodland.shader)과 [대원](../../../../Assets/Game/03.Resources/Art/ForestLight/Rim.shader)은 같은 햇빛 좌표를 사용한다. 등불과 산란은 셰이더로 근사했다. 대원은 정지 스프라이트이고 발밑 그림자는 기울인 타원이다. 물체별 실제 투영 그림자와 잎 사이 빛의 가림을 완전히 모사하지 않는다.

|측정 항목|이전|아침빛|
|---|---:|---:|
|배경 삼각형|84,412|106,304|
|메시 바이트|6,058,756|7,587,148|
|2인 Play 드로우 콜|24|24|
|2인 Play 삼각형|128,806|163,190|
|그림자 생성 렌더러|2|2|

UnityStats는 에디터 한 프레임의 참고치다. 배경 삼각형은 25.9% 증가했다. 실기기에서는 잎의 중복 렌더링과 광선 계산의 GPU 시간을 먼저 재고, 필요하면 먼 덩굴의 밀도와 광선 수를 줄인다.

## 다시 만들기

1. 이전 [FormFrame 변환 모듈](../forest3d/geometry.py)과 캐시를 사용한다. 루트에서 `python3 -B docs/art/wardrobe-1227/forestlight/forest.py`로 [건물·지형](forest.py)과 [추가 식생](dressing.py)을 합쳐 Glade.bytes를 만든다. Blender나 유료 생성 API는 사용하지 않았다.
2. Unity에서 에셋을 읽은 다음 DeadSurvivor → Forest Light → Compare를 실행한다. 장면 참조 재생성이 필요하면 시험 장면을 닫은 뒤 Build isolated scene을 먼저 실행한다. 이전 장면에서 대원 텍스처 참조만 공유한다.
3. ForestLightBuilder.Render(0,288)을 48장씩 나눠 호출하고 출력 폴더에서 `ffmpeg -framerate 24 -i frames/%04d.jpg -c:v libx264 -pix_fmt yuv420p -crf 15 -preset veryfast -movflags +faststart -an morning.mp4`로 인코딩한다. Render(0,61,false,n)에서 n은 0, 2, 4다. [뷰어](index.html)를 출력 폴더에 둔다.

## 검증과 인수인계

2026-12-27 KST · b55984ae · Unity 6000.4.3f1 · 지문과 출력 증거는 로컬 결과 폴더의 SHA256, compile.json, console.json, live.png, webFinal.jpg, orbitCheck.jpg에 있다.

- PASS · 환경 점검 configured, 컴파일 오류 0, 기존 경고 93개 중 ForestLight 0개. 에디터 콘솔 오류 0. 저장한 장면을 다시 열어 셰이더와 참조, 메시 5종의 유한값·인덱스와 파일 끝을 확인했다.
- PASS · Play 회전 116.68° → 137.40°, 4인·배경·2인 전환, 일시정지 174.25° 유지, 오른쪽 이동 0.60° → 8.55°와 R 복귀를 확인했다. OutGame과 이전 시작 설정을 복원했다.
- PASS · 24fps 288프레임 전체 디코딩과 압축 무결성, 시점 파일 183장, 브라우저 양 끝과 전환, 비교 슬라이더와 고정 확대를 확인했다.
- NOT_RUN · 모바일, FPS·GPU 프로파일, 휠·드래그 실입력, 전체 회귀와 독립 검토.
- 워크플로우 갱신 후보 반영 · 1차의 앞쪽 관목이 뒷발에 겹쳐 바깥으로 옮기고 등불의 면을 금속 격자로 나눴다. 확대 렌더 때 이전 버전의 화면 고정 빛줄기가 이동해서 비교 뷰어는 같은 정면 프레임을 같은 비율로 확대한다. 별도 확대 재촬영은 비교 판정에서 제외한다.
- 작업 기록 · 22시 16분 20초~17분 21초 확인과 빌더, 17분 21초~19분 45초 형상과 광원, 19분 45초~21분 03초 수정과 Play, 21분 03초~22분 40초 영상·브라우저 비교·검증, 이후 약 40초 기록. 약 7분 소요. Tools/Harness/session_time.py에는 다른 세션 기록만 있어 해당 Codex 토큰 미집계. 하위 세션 없음. 직전 3d-art-produce 시안과 using-unity의 unity-cli, unity-pipeline, scripts, runtime, capture 절차를 재사용했다.
