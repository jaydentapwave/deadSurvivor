# 숲의 문턱 · 숲속 마을 앞 전투 시안

[목표](brief.md) · [기존 원화](../scenery/hearth/clearing.png) · [Unity 장면](../../../../Assets/Game/01.Scene/ForestStudy.unity) · [장면 빌더](../../../../Assets/Game/02.Scripts/Editor/ForestStudyBuilder.cs) · [공유 카메라와 입력](../../../../Assets/Game/02.Scripts/Features/WindStudy/WindFieldStudy.cs)

## 감상과 조작

- 로컬 결과물은 프로젝트의 `output/direction/wardrobe-1227/forest3d/`에 있다. forest-preview.zip을 풀고 index.html을 열면 된다. 영상은 1920×1080, 24fps, 12초다. 배경만·2인·4인에서 좌우로 끌거나 슬라이더를 움직이면 Unity에서 미리 촬영한 −15°부터 +15°까지 0.5° 간격의 61개 시점을 볼 수 있다. 원화 비교는 정면 두 명을 기준으로 한다.
- Unity에서 ForestStudy.unity를 단독으로 열고 Play를 누른다. 편집 모드에는 장면을 조립할 루트가 있고 실행할 때 메시를 읽는다. 1은 배경, 2와 4는 대형 전환이다. 좌우 화살표 또는 드래그로 시점을 바꾸고 휠로 확대한다. Space는 일시정지, R은 줌 초기화와 자동 카메라 복귀다.
- [풍차 들판](../wind3d/README.md)의 카메라, 캐릭터와 접지 그림자를 공유한다. 2D 대원과 수호수는 크기와 가림을 확인하기 위한 정지 그림이다. 본편의 1-1 맵과 저장 데이터, 게임 규칙은 변경하지 않았다.

## 제작과 판단

FormFrame 76a1af7 로컬 CLI로 판재·기둥·줄기·돌·석재·원통 등 기본 형태를 생성했다. [변환](geometry.py)과 [배치](forest.py)에서 구조를 조립하고, 지형과 수풀을 생성한다. 앞쪽 아치형 현관과 박공지붕, 물레방아와 수로, 수레, 장작더미, 돌계단, 멀리 겹친 나무까지 시차가 있다. 안개 끝은 단색 면으로 닫았다. 배경 원화는 비교용으로만 사용했다. Blender나 유료 생성 API는 사용하지 않았다.

[숲 재질](../../../../Assets/Game/03.Resources/Art/ForestStudy/Woodland.shader)은 픽셀 단위 표면과 가지의 잘린 윤곽, 물결, 바람과 거리 안개를 표현한다. [아침빛](../../../../Assets/Game/03.Resources/Art/ForestStudy/Daybreak.shader)은 화면 위치에 따라 빛줄기, 먼지, 초점 흐림과 가장자리 명암을 합성한다. 실제 부피 안개나 깊이 버퍼 기반 심도는 아니다. 원화에 비해 수레와 지붕 선이 규칙적이고, 극단 시점에서 후열 대원이 앞줄과 가까워진다. 대원 동작과 전투 UI, 모바일 성능은 채택 전에 별도로 봐야 한다.

|항목|풍차 들판|숲의 문턱|
|---|---:|---:|
|배경 삼각형 수|121,246|84,412|
|메시 바이너리|8,100,820 B|6,058,756 B|
|2인 Play의 UnityStats 한 프레임|미측정|드로우 콜 24, 그림자 생성 렌더러 2, 삼각형 128,806|

최종 배경은 정적 소품 43,488, 물레방아 880, 지면 10,512, 식생과 물 29,530, 안개 끝 2다. 모델 삼각형 30.4% 감소는 전체 프레임 시간의 개선율과 다르다. 그림자 패스와 화면 합성은 별도 비용이다. 잎의 픽셀 중복 처리량, 후처리 GPU 시간과 실기기 FPS는 미측정이다.

## 재생성 순서

1. 프로젝트 루트에서 `python3 -B docs/art/wardrobe-1227/forest3d/forest.py`를 실행한다. [전 단계 변환기](../wind3d/models.py)를 재사용한다. FormFrame 경로는 기본 output/reference/formframe-1227/formframe 또는 FORMFRAME_BIN 절대 경로다.
2. Unity에서 에셋을 새로 읽고 DeadSurvivor → Forest Study → Capture를 선택한다. 참조를 다시 만들 때만 시험 장면을 닫고 Build isolated scene으로 재생성한다. 빌더는 저장한 파일을 별도 미리보기 장면으로 열어 촬영한다.
3. 영상은 ForestStudyBuilder.Render(0,288)을 48장씩 나눠 호출한 뒤 출력 폴더에서 `ffmpeg -framerate 24 -i frames/%04d.jpg -c:v libx264 -pix_fmt yuv420p -crf 15 -preset veryfast -movflags +faststart -an forest.mp4`로 인코딩했다.
4. 시점별 정지 화면은 출력 폴더의 orbit 디렉터리를 만든 후 [편집기 촬영 코드](orbit.cs.txt)의 PARTY를 0, 2, 4로 각각 치환해 Unity CLI script eval로 실행한다. [뷰어](index.html)와 이전 hearth/encounter.png를 각각 index.html과 original.png로 출력 폴더에 복사한다.

## 검증과 인수인계

2026-12-27 KST · 1b39bc64 · Unity 6000.4.3f1. 지문과 증거는 로컬 출력의 SHA256, compile.json, console.json, live.png, angles.jpg, site.jpg, compareWeb.png에 있다.

- PASS · 프로젝트 점검 configured. 컴파일 오류 0, 마지막 에디터 콘솔 오류 0. 기존 경고 2개가 남았다. 저장된 장면의 참조와 3개 셰이더, 5개 메시의 인덱스와 유한값 확인.
- PASS · Play에서 물레방아 회전 101.40° → 121.10°, 4인·배경·2인 표시, 일시정지 시 161.50° 유지, 오른쪽 이동 8.34° 및 R 복귀 확인. 원래의 OutGame 장면과 시작 설정을 복원했다.
- PASS · 288프레임 전체 디코딩, 183개 시점 출력, 브라우저 영상 재생과 각 대형 전환, 양 끝과 정면, 원화 경계선 50 → 51 → 50 및 압축 무결성 확인.
- NOT_RUN · 전체 회귀, 휴대폰, GPU 프로파일링, 휠·드래그 실입력, 독립 검토와 아트 채택.
- 워크플로우 갱신 후보 반영 · 첫 화면은 정면에서 드러나지 않았던 지형 끝이 최대 회전에서 보였다. 앞 지면을 연장하고 높이 변화를 제한했다. 빌더의 양 끝 캡처로 실제 조작 범위를 확인한다. 별도 반복 캡처는 생략한다. 과하게 밝은 꽃·창문과 수레 가림은 노출과 배치 수정 후 동일 구도로 대조했다.
- 사용 절차 · studio-kit 3d-art-produce 중 시안 경로, Unity using-unity와 unity-cli, unity-pipeline의 scripts, build-and-compilation, runtime, capture 절차를 재사용했다. FormFrame은 요청에 맞춘 로컬 대체 경로다.
- 시간 · 22시 04분 24초~05분 준비, 05분~08분 41초 형상과 렌더, 08분 41초~10분 15초 구도 수정, 10분 15초~11분 13초 Play와 촬영, 이후 뷰어·대조와 기록이다. 약 9분 소요. Tools/Harness/session_time.py에서 10시 42분의 별도 세션만 조회되어 이번 Codex 토큰은 미집계다. 하위 세션은 없다.
