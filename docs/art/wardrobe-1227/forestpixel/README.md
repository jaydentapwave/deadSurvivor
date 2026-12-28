# 숲의 문턱 · 픽셀 재질

[전체 개발 기록](../아트-개발기록.md) · [비교 기준](../forestlight/README.md) · [Unity 장면](../../../../Assets/Game/01.Scene/ForestPixel.unity) · [장면 빌더](../../../../Assets/Game/02.Scripts/Editor/ForestPixelBuilder.cs)

## 원본과 적용 방식

[도트 생성 코드](atlas.mjs)는 재료마다 정한 팔레트, 직접 지정한 픽셀 무늬와 고정 시드를 사용한다. 128×128 타일 여덟 개를 512×256 PNG 한 장에 넣었다. 원본은 [Palette.png](../../../../Assets/Game/03.Resources/Art/ForestPixel/Palette.png)다. 확대는 Point 필터이며 압축과 밉맵을 껐다. 셰이더에서 색을 섞은 뒤 선형값으로 변환하므로 입력은 sRGB 변환을 끈다.

![왼쪽부터 위는 판재, 석벽, 기와, 나무껍질이고 아래는 나이테, 회벽, 석재와 흙이다](../../../../Assets/Game/03.Resources/Art/ForestPixel/Palette.png)

- **나무**는 긴 면을 따라 옹이와 결을 놓았다. 물레방아에는 물체의 로컬 좌표를 사용했다. 나무껍질은 세로 갈라짐을, 장작 단면은 나이테와 방사형 균열을 쓴다.
- **돌**은 단마다 폭이 바뀌는 줄눈, 위쪽 모서리의 한 픽셀 밝은 선과 아래쪽 그림자로 구분한다. 문 둘레는 쌓은 벽 무늬 대신 개별 돌의 테두리와 깨진 조각을 드러냈다.
- **지붕**은 둥글게 닳은 끝선과 층마다 엇갈리는 기와, 녹색 이끼를 넣었다. 회벽의 벗겨진 부분과 다진 흙의 조약돌은 혼합 강도를 낮췄다.

[재질 좌표와 색](../../../../Assets/Game/03.Resources/Art/ForestPixel/MaterialTiles.hlsl) · [표면 셰이더](../../../../Assets/Game/03.Resources/Art/ForestPixel/PixelSurface.shader)

기존 아침빛과 배경 메시, 대원과 수호수, 대원 셰이더와 후처리를 공유한다. 건물 확대와 현관, 기와, 돌계단은 같은 시각과 투영 행렬로 양쪽을 각각 렌더했다. 타일의 반복이 보일 수 있고 일부 돌과 천은 기존 메시의 색과 위치를 이용해 구분한다. 다른 마을에 쓸 때는 재질 태그를 따로 부여하는 편이 좋다. 화면에서 멀어지면 무늬 강도를 낮추지만 실제 모바일에서 잔떨림과 GPU 비용은 미측정이다.

## 재현과 확인

1. 프로젝트 루트에서 Node 25.9.0으로 `node docs/art/wardrobe-1227/forestpixel/atlas.mjs`를 실행한다. 기존 이미지 입력 없이 PNG를 생성한다.
2. Unity에서 새 장면을 닫고 DeadSurvivor → Forest Pixel → Build isolated scene을 실행한다. 직접 재생할 때는 ForestPixel.unity를 열고 Play를 누른다. 같은 참조에서 두 버전을 다시 찍을 때는 Compare를 사용한다.
3. ForestPixelBuilder.Render(0,288)을 48장씩 나누어 호출한다. Render(0,61,false,n)에서 n은 0, 2, 4다. [브라우저 파일](index.html)과 Palette.png 사본인 atlas.png를 출력 폴더에 두고 `ffmpeg -framerate 24 -i frames/%04d.jpg -c:v libx264 -pix_fmt yuv420p -crf 15 -preset veryfast -movflags +faststart -an textures.mp4`로 인코딩한다.
4. 로컬 결과는 `output/direction/wardrobe-1227/forestpixel/`에 있다. 전후 비교는 경계선을 당기거나 아침빛·반반·픽셀 재질을 선택한다. 브라우저 시점 조작은 대형별 정지 화면 61개를 사용한다.

## 작업 기록

2026-12-27 KST · b55984ae · Unity 6000.4.3f1. 로컬 결과의 SHA256, compile.json, console.json, live.png, webcheck.jpg와 orbitCheck.jpg가 근거다.

- PASS · 프로젝트 점검 configured. 컴파일 오류 0개, 기존 경고 93개 중 ForestPixel 0개. 에디터 콘솔 오류 0개. 원본과 공유한 8개 참조 일치. Play에서 Palette 512, Point 및 ForestPixel/Surface 확인. 2인 에디터 드로우 콜 24, 프레임 삼각형 163,190, 그림자 생성 렌더러 2. 배경 원본은 106,304삼각형이다.
- PASS · 4인 캡처 후 배경만·2인 전환, 물레방아 220.22° → 239.42°, 오른쪽 이동과 R 복귀를 확인했다. 기존 OutGame과 시작 설정을 복원했다. 12초 24fps 영상 전체 디코딩 및 브라우저 비교, ±15도 확인.
- NOT_RUN · 모바일 성능과 FPS, 전체 회귀, 독립 리뷰, 실기기 터치와 정식 채택.
- 워크플로우 갱신 후보 반영 · 첫 출력 경로가 docs 아래를 가리켜 원본 생성 경로를 수정하고 잘못 생긴 사본을 제거했다. 미리보기 장면은 저장할 수 없어 별도 장면에 원본 참조를 복사했다. 세로로 늘어난 기와와 아치·수레의 공용 재질 문제를 수정했다. 다음 비교에서도 같은 시점의 근접 렌더를 쓰며 수동 재확대는 생략한다.
- 워크플로우 갱신 후보 추가 반영 · [오프라인 기록 생성기](journal.py)의 괄호 오류를 고친 후 문서 링크와 이미지 로드를 확인했다. 두 Markdown 문서의 링크 검사를 한 번으로 합쳤다. 기록 생성은 프로젝트 루트에서 `python3 -B docs/art/wardrobe-1227/forestpixel/journal.py`로 실행한다. HTML에 사진 8장을 넣었으며 비교와 영상 링크는 같은 폴더의 출력물을 연다.
- 시간 · 22시 24분 29초~25분 28초 자료 확인과 문서, 25분 28초~27분 42초 빌더와 타일, 27분 42초~29분 47초 셰이더와 수정, 29분 47초~31분 21초 Play와 영상 및 뷰어, 이후 약 1분 40초 문서와 검증. 총 약 8분 30초. Tools/Harness/session_time.py는 기존 10시 42분 기록만 보여 이번 Codex 토큰 미집계. 하위 세션 없음. 기존 시안의 studio-kit 3d-art-produce, Unity using-unity, unity-cli, unity-pipeline의 scripts·runtime·capture 절차를 재사용했다.
