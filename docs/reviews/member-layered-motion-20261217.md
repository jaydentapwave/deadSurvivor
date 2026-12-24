# 대원 분리 모션 확인 · 2026-12-17 KST

요청은 앞으로 만드는 대원의 Idle·Walk·Attack에서 전신 그림과 장비 이미지를 따로 편집하는 것이다. [제작 절차](../art/대원-분리-모션.md)에 피벗, 가림, 등록 기준을 적었다. 예제는 브루노 Idle만 채웠다. 기존 전투 원화의 장비는 합쳐져 있으므로 대원 등록은 보류했다.

## 확인 범위

- 기준 커밋 dce1189e. 기존 미커밋 H1 작업을 보존하고 그 위에서 검사했다. 로컬 증거 경로는 output/verification/motion-1217 이다. 46개 파일 목록 sha256.txt의 SHA-256은 5c5d9b1d633c35a3b3c0cf465ede56aa4c63be5f026d7cdf3bfa9ab1bb58baaa.
- PASS. 사전 검사 configured, Unity 6000.4.3f1 컴파일 및 예제 생성 build.log, EditMode MemberViewSpriteTests와 H1SpriteTests 24/24 tests.xml. 미완성 검사, 재바인딩, 좌우 반전, 피격, 타격 시계, 가림 및 숨김, 전환 후 장비 유지 포함. Walk와 Attack에는 테스트용 그림을 썼다.
- PASS. 01:00:47~01:01:40에 새 장면 저장 없이 1920×1080 Play. Tools/playable.py의 G1~G2에 제작 프리팹을 일시 생성하는 3단계를 추가한 로컬 경로 play.json을 Motion-Loop까지 실행했다. 입력과 출전, 검 표시, 도끼 교체·반전·7번째 그림, 프레임 재생 재개 후 도끼 유지 확인. play/report.json의 10단계 통과, 전체는 PARTIAL(10/54, 종료 3). play/08-Motion-Idle 및 09-Motion-Swap 캡처에서 기존 네 대원과 구분되는 시안 하나가 확인된다. after.txt 오류 0, 경고 3. 로그에서 임시 저장 경로 경고 및 ChartRasterizerHardware 미지원 메시지 확인.
- PASS. 수정한 기존 파일의 git diff --check, 제작 절차의 상대 경로 및 지문 재확인. NOT_RUN. 실제 Walk·Attack 무기 없는 원화와의 합성 판독, 기기·전체 경로, 전투 정식 등록, 별도 독립 검토. 핵심 규칙 0절의 짧은 확인 범위를 따랐다.

## 과정과 다음 제작에 반영한 점

00:52:41~00:55:21 조사와 설계 2분 40초, ~00:57:58 구현과 예제 생성 2분 37초, ~00:59:11 예제 이동 및 테스트 1분 13초, ~01:01:40 에디터 준비·Play·문서화 2분 29초, ~01:02:50 판독과 마감 약 1분 10초. 합계 약 10분 9초. 실제 실행자는 Codex다. director-run의 기본 실행자 메타데이터는 도구 기본값이다. session_time.py는 Claude 로그 대상이라 이번 Codex 토큰은 미집계다. 하위 에이전트와 Claude 실행은 없었다.

처음에 기존 Characters 하위에 넣어 자동 패킹 대상에 들어갔다. 아틀라스가 상위 폴더를 수집한 것이 원인이다. 메타 파일을 유지해 밖으로 옮겼고 새 대원 제작 시 작업 폴더를 분리하는 절차를 .ai/rules/2d-animation.md에 반영했다. 에디터를 연 명령이 종료되면서 연결이 끊겨 같은 프로세스에서 준비부터 Play까지 이어서 실행했다. 에디터 재실행을 줄이기 위해 해당 호출 순서를 로컬 play.sh에 남겼다. 기본 Python의 XML 읽기는 expat 모듈이 없어 /usr/bin/python3로 다시 확인했다. 검사 추가·삭제 후보는 별도 전체 Play를 추가하지 않고 현재 두 편집 모드 사례와 짧은 재생을 유지하는 것이다.

Unity CLI 참조 문서는 unity-cli.md, common-workflows.md, build-run-test.md, projects-templates.md, integration-advanced.md, playmode-verification-loop.md다. 프로젝트 외 설치는 변경하지 않았다.
