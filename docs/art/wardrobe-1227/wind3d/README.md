# 풍차 들판 · FormFrame과 Unity

[원화와 목표](brief.md) · [독립 장면](../../../../Assets/Game/01.Scene/WindStudy.unity) · [런타임](../../../../Assets/Game/02.Scripts/Features/WindStudy/WindFieldStudy.cs) · [빌더](../../../../Assets/Game/02.Scripts/Editor/WindStudyBuilder.cs)

## 확인 방법

Unity에서 WindStudy.unity를 단독으로 열고 Play를 누른다. 시작할 때 저장된 메시를 읽어 장면을 구성한다. 편집 모드에서 루트만 보이는 것이 정상이다. 다른 장면의 진행이나 세이브를 사용하지 않는다. 메인 게임과 빌드 목록은 변경하지 않았다.

|입력|화면|
|---|---|
|1 / 2 / 4|배경만 / 2인 / 4인|
|← → 또는 마우스 드래그|자동 이동을 끄고 좌우 회전|
|마우스 휠|확대와 축소|
|Space|시간 멈춤과 재개|
|R|줌 초기화와 자동 카메라 복귀|

로컬 산출물은 `output/direction/wardrobe-1227/wind3d/`에 있다. windmill-preview.zip을 풀고 index.html을 열면 12초 영상과 원화를 비교할 수 있다. 브라우저에서는 녹화와 정지 화면을 본다. 정면에서 원화와 맞춘 2인 구도, 왼쪽 7도에서 간격을 보는 4인 구도다.

## 제작 경계와 비용

- [풍차](mill.mm)와 [침엽수](spruce.mm)는 직접 설계했다. FormFrame 76a1af7을 로컬에서 호출해 몸체, 날개, 침엽수, 나머지 조립용 기본 도형을 GLB로 출력했다. 모델링 도구 본체는 게임에 포함하지 않았다. 이번 시험에서 Blender와 외부 유료 생성 API 사용은 없다.
- [모델 변환](models.py)과 [장면 배치](land.py)가 형상과 재질 이름을 읽어 색상 태그를 붙이고 벽·울타리·농가·나무를 배치한다. 지형과 풀잎은 좌표로 생성한다. 정적 소품 63,862, 회전 날개 720, 지면 13,904, 식생 42,758, 원경 2로 총 121,246삼각형이고 Valley.bytes는 약 7.7 MiB다. 스프라이트와 발밑 그림자는 별도다.
- Unity URP에서 색면, 질감, 햇빛과 안개, 바람, 화면 위치에 따른 초점 흐림을 처리한다. 설산은 [기존 원화](../scenery/road/mill.png)의 상단 일부다. [수호수](../scenery/hearth/guardian.png)와 [의상 조합](actors.mjs)으로 만든 대원은 카메라를 보는 2D 그림이다. 현재 이동·타격 동작과 전투 규칙은 없다.
- 원화보다 나무와 지붕의 윤곽이 각지고 밀밭의 높이 변화가 단순하다. 반복 가능한 건축물의 형상 제작은 효과적이었다. 자연물의 실루엣, 재질과 조명은 추가 작업이 필요하다. 1080p 고정 렌더 타깃과 다중 샘플 후처리의 휴대폰 비용은 실측 전이다.

## 다시 만들기

기존 장면 재생에는 FormFrame과 Node가 필요 없다. 원본 수정 시 프로젝트 루트에서 다음을 사용한다.

1. `python3 -B docs/art/wardrobe-1227/wind3d/land.py`를 실행한다. 기본 실행 파일은 output/reference/formframe-1227/formframe이며 FORMFRAME_BIN으로 절대 경로를 지정할 수 있다. GLB 캐시는 출력 폴더의 build에 있다. 실행 파일 버전을 바꾸면 새 캐시를 쓴다.
2. 의상을 바꿀 때만 `node docs/art/wardrobe-1227/wind3d/actors.mjs`를 실행한다. 기존 eclipse/render의 @napi-rs/canvas 설치를 사용한다. 배경과 수호수 원본은 각각 Alpine.png, Guardian.png로 사용했다.
3. Unity에서 에셋을 새로 읽고 DeadSurvivor → Wind Study → Capture study를 선택한다. 장면 참조를 바꾼 경우에만 장면을 닫고 Build isolated scene으로 시험 장면을 다시 만든다.
4. 영상은 WindStudyBuilder.Render(0,288)를 48장씩 나누어 호출한 뒤 출력 폴더에서 `ffmpeg -framerate 24 -i frames/%04d.jpg -c:v libx264 -pix_fmt yuv420p -crf 15 -preset veryfast -movflags +faststart -an windmill.mp4`로 인코딩했다. [뷰어](index.html)를 같은 폴더로 복사하고 이전 road/encounter/mill.png를 original.png로 둔다.

## 확인 기록

2026-12-27 KST · 1b39bc64 · Unity 6000.4.3f1 · CLI 1.0.1. 지문과 캡처는 로컬 출력 폴더의 SHA256, live.png, angles.jpg, cmpcheck.jpg에 보관한다.

- PASS · 5개 메시의 정점 유한값, 인덱스 범위, 파일 끝과 회전 중심 확인. 셰이더 3개와 장면 참조를 읽고 4개 구도를 렌더했다. compile3.json에서 컴파일 오류 0개, 기존 경고 115개, WindStudy 경고 0개다.
- PASS · 두 번째 Play에서 자동 회전 82.14° → 103.05°, 4인과 배경만, 2인으로 전환했다. 일시정지 시 228.05° 유지, 오른쪽 방향키로 시점 −4.46° → 5.18°, R로 복귀했다. 깨끗한 OutGame 장면과 이전 시작 설정으로 돌아왔다.
- PASS · ffprobe 1920×1080, 24 fps, 288프레임, 12초. 전체 디코딩과 네 시점 확인. 로컬 브라우저에서 영상 재생, 네 화면 전환, 슬라이더 50 → 51 → 50 확인.
- 별도 작업 로그 · 같은 에디터에서 LabPresenter의 일시적 컴파일 오류 한 건과 저장 실패 시험 로그 네 건을 확인했다. WindStudy 호출은 없었고 이후 console 상태는 compilationFailed=false였다. 해당 작업 파일은 변경하지 않았다.
- NOT_RUN · 본편 전체 회귀, 휴대폰 FPS·메모리·드로우 콜, 터치 조작, 휠·드래그 실입력, 독립 리뷰와 정식 채택.
- 워크플로우 갱신 후보 반영 · 첫 화면은 높은 숲이 설산을, 왼쪽 수관이 날개를 가렸다. 언덕과 수관을 낮추거나 옮겨 양쪽 회전 구도도 확인했다. 첫 Play는 OnGUI를 거치며 색이 밝아져 Canvas와 RawImage로 교체했다. 앞으로 이 장면에서는 편집기 렌더와 실제 Play를 한 쌍으로 확인한다. 기존 양각 캡처를 재사용하고 같은 구도의 중복 캡처를 줄인다.
- 작업 시간 · 21시 47분 42초부터 21시 49분까지 준비, 21시 54분까지 모델과 장면, 21시 57분 33초까지 구도 수정, 21시 59분 10초까지 Play와 출력 수정, 이후 렌더와 비교 화면 및 기록. Tools/Harness/session_time.py에는 별도 10시 42분 기록만 있었다. 해당 Codex 토큰은 미집계이며 하위 세션은 없다.
- 참조한 Unity 절차 · using-unity, unity-cli.md, unity-pipeline.md, common-workflows.md, integration-advanced.md, build-run-test.md, scripts.md, connectivity.md, editor-lifecycle-and-observability.md, build-and-compilation.md, runtime.md, capture.md.

종료 기록은 22시 01분 25초 기준 약 13분 43초다. 마지막 렌더와 비교 화면 및 기록에 약 2분 15초를 썼다.
