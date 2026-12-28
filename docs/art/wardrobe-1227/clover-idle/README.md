# 대원 대기 모션

[움직이는 옷장](../../../../output/direction/wardrobe-1227/clover-idle/idle.html) · [숲 마을 확대 영상](../../../../output/direction/wardrobe-1227/clover-idle/Idle.mp4) · [기존 코스튬](../clover-parts/README.md)

네 대원의 대기 모션을 기존 전장 시안에 적용했다. 실제 1-1 본편의 보행이나 전투 판정은 대상 밖이다. 캐릭터를 선택하면 옷장에서 동작과 의상을 함께 볼 수 있다. 일시정지 중에도 교체할 수 있다. 브라우저와 Unity는 각자 기존 저장을 사용한다.

## 동작을 조절할 때

[타이밍](../../../../Assets/Game/03.Resources/Resources/Art/Clover/idle.json)을 Unity와 웹이 함께 쓴다. 초당 20틱에 호흡 한 번이 48·54·60·50틱이며 시작점을 서로 다르게 했다. 24개 키마다 상의, 두상, 배낭 뒤쪽의 가로·세로 위치를 원본 픽셀 단위로 기록한다. 양수는 오른쪽·아래쪽이다. 머리는 들숨 정점에서 상의보다 2px 더 올라가고 발은 고정된다. 눈은 12초에 각자 세 번, 한 번에 4틱 동안 반쯤 감기, 닫기 두 틱, 다시 뜨기 순서다. 블링크와 호흡은 독립적이다.

- [동작 선택](../../../../Assets/Game/02.Scripts/Features/WindStudy/Model/CloverIdle.cs)과 [전신 그리기](../../../../Assets/Game/02.Scripts/Features/WindStudy/View/CloverParts.cs). 기존 몸과 코스튬을 조합한 한 장을 전장, 그림자, 옷장에 공유한다. 키나 의상이 바뀔 때만 갱신한다. 무기를 그리지 않는다. 본편 전신 프레임 아틀라스 납품과 별개인 독립 시안이다.
- [눈꺼풀과 가림 영역](eyelids.cjs)은 원본에 손대지 않고 새로 그린 두 종류의 눈꺼풀과 손 뒤 옷감을 출력한다. @napi-rs/canvas가 있는 Node에서 출력 인자로 eyelids.bytes와 overlap.bytes 경로를 순서대로 넘긴다. 두 파일은 PNG 바이트다. 머리나 상·하의 원본을 바꾸면 접합을 재확인한다.
- [Stage.Background](Stage.cs)는 숲 마을 임시 씬에서 배경 한 장을 만든다. [pack.py](pack.py)는 배경과 조각, 설정, 재생 코드를 단일 HTML로 묶는다. [Film.Take](Film.cs)는 숲 마을 Play 중 3.52배 확대해 20fps로 RGB 240장을 기록하는 출력용 스크립트다. FFmpeg에서 1920×1080 rgb24 입력을 상하 반전하고 H.264 yuv420p로 저장했다. 12초 영상은 샘플이며 네 호흡 주기의 공통 반복점에서 자른 영상은 아니다.

## 검증과 다음 작업

2026-12-28 KST · d65adaa4 · [지문](SHA256). [컴파일](../../../../output/direction/wardrobe-1227/clover-idle/compile.json) PASS. [EditMode 8건](../../../../output/direction/wardrobe-1227/clover-idle/test.json) PASS. 256개 의상의 들숨과 날숨에서 발밑 80행 동일. 타이밍 및 깜빡임, 기존 코스튬 저장 검사 포함. 모든 조합의 모든 프레임을 육안 검수한 것은 아니다.

- PASS 숲 마을 [실제 Play](../../../../output/direction/wardrobe-1227/clover-idle/play.txt)에서 대원 03의 머리와 상의 교체 후 1.5초간 텍스처 12회 갱신, 신발 고정과 취소 확인. [새 오류 0건](../../../../output/direction/wardrobe-1227/clover-idle/end.json), 기존 OutGame 장면으로 복귀. [영상](../../../../output/direction/wardrobe-1227/clover-idle/video.json) 240프레임 디코딩과 깜빡임 캡처, 웹의 일반·절반 속도와 멈춤·교체 확인.
- NOT_RUN 나머지 8개 지역 개별 플레이와 기기별 성능 측정. 9개 독립 전장의 같은 옷장 코드를 사용한다. 브라우저는 정적 배경 위 확대 시안으로 Unity 광원과 차이가 난다.
- 워크플로우 갱신 반영. 첫 확대에서 단발 끝과 손목 아래에 잘린 부분이 보여 두상 좌우 여백 18px과 하의 안쪽 덧그림을 추가했다. 이후 전체 자세를 만들기 전에 들숨 최대와 눈 감기, 반쯤 감기를 확인한다. 같은 부위를 정지 상태에서 중복 확인하는 절차는 생략한다. 첫 정규식 테스트 필터가 0건을 반환해 Clover 단일 접두어로 다시 실행했다. 성공 응답과 함께 테스트 수를 확인한다.
- 약 8분 30초. 01시 57분 05초부터 원본 확인 및 눈 위치 분석 59초, 눈과 시착 99초, Unity 코드 및 테스트 145초, 플레이와 영상 출력 90초, 브라우저와 결과 확인 72초, 기록 약 45초. session_time.py --markdown에 이번 Codex 토큰이 잡히지 않아 미집계다. Claude와 하위 에이전트 호출 없음.
