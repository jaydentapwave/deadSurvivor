# 1-1 숲길 프랍 7장 · Unity 본편

2026-12-28 KST · 기준 8f21be31 + 작업 트리 · [제작과 반영](../art/direction/forest-props-1228/README.md#unity-본편) · [로컬 증거](../../output/verification/forest-props-unity-1228/) · [Unity 전투 화면](../../output/verification/forest-props-unity-1228/index.html)

## 작업과 판정

- 17:40~17:42 기존 배경의 고정 구간, 전투 시계와 시트 소유권을 확인했다. L0 시각 연출 수정으로 진행했다. 저장·전투 규칙, 다른 작업의 HUD 변경은 범위 밖이다. Project Doctor와 대상 프로젝트 확인 PASS. 프로젝트별 CLI 결과만 사용했다.
- 17:42~17:44:20 시안의 동작을 전용 PNG 7장으로 만들고 기존 스프라이트 관리와 렌더러에 연결했다. Unity 6000.4.3f1 컴파일 PASS. 오류 0건, 경고 115건이며 변경한 C# 네 파일에서 나온 경고는 없었다. [컴파일](../../output/verification/forest-props-unity-1228/compile.json)
- 17:44:20~17:45:05 단독 unity test는 에디터가 열려 있어 BLOCKED. 에디터 연결 방식으로 [ForestCast 13/13](../../output/verification/forest-props-unity-1228/ForestCast.log)과 [H1SpriteTests 10/10](../../output/verification/forest-props-unity-1228/H1SpriteTests.log) PASS. 같은 전투 시각, 시간 경과, 16초 반복, 프레임의 고정점과 구역 재진입, 전리품 화면, 기존 Windroad 경로를 확인했다.
- 17:45:09~17:47:34 임시 원정에서 [첫 Play 경로](../../output/verification/forest-props-unity-1228/play/report.json) 11/11 PASS, 화면 판독 FAIL. 수차 주변의 빛이 사각형으로 잘렸고 폐광의 운반통이 구역 표시 아래로 들어갔다. 촬영본 전체를 쓰는 HTML과 상단을 잘라 쓰는 실제 카메라의 차이를 놓쳤다.
- 17:46~17:47:53 첫 플레이와 병행해 가장자리의 빛을 감쇠시키고 운반통의 이동 범위를 128픽셀 내렸다. 첫 출력에서 시트 식별자가 렌더 함수에 전달되지 않아 중간 알파 픽셀이 0개였다. 인수 전달을 고치고 [생성 결과](../../output/verification/forest-props-unity-1228/blend.log)에서 수차 첫 프레임의 중간 알파 5,221픽셀과 맨 위 행 완전 투명을 확인했다. 7장 모두 반복 시작과 끝의 채널 평균 절대차가 0.006/255 미만이다. 바뀐 다섯 PNG를 다시 임포트했다. [임포트 결과](../../output/verification/forest-props-unity-1228/reimport.json)

- 17:47:59~17:50:23 [수정 후 Play](../../output/verification/forest-props-unity-1228/final/report.json) PASS 11/11, 144.4초. 네 구역의 수정본 확인에 필요한 분기 경로에서 각 시트 연결과 1920×1080 화면을 함께 확인했다. 숲길에서 수차 조명의 사각 경계가 사라지고 폐광의 통이 구역 표시 아래에 보였다. 고목 성소 수정의 왼쪽 위 일부는 구역 표시와 겹친다. 구역 표시와 배경 구도는 유지했다. 17:50:30 [콘솔](../../output/verification/forest-props-unity-1228/console.json) 오류 0건, 경고 5건. 캡처 페이지의 버튼 5개와 시안 링크 확인 PASS.
- NOT_RUN. 전체 회귀, 실기기 메모리·성능, 다른 화면비, 보스 처치와 이후 진행. 전투 승패나 저장 규칙은 이번 작업 판정 밖이다.

## 기록과 워크플로우 갱신

17:40~17:51 약 11분. Codex 단독 진행. Claude 및 하위 에이전트 사용 없음. session_time.py --markdown에는 10:42의 다른 요청만 집계되어 이번 토큰 수는 집계 불가다. [소스 지문](../../output/verification/forest-props-unity-1228/final.sha256). Unity CLI의 unity-cli.md, common-workflows.md, build-run-test.md와 playmode-verification-loop.md를 참고했다.

가장 오래 걸린 구간은 두 번의 구역 전환 플레이였다. 워크플로우 갱신 후보인 원본에서 시트를 자를 때의 빛 경계와 실제 구역 표시의 가림 확인을 [숲 픽셀 절차](../workflows/forest-pixel.md)에 반영했다. 별도 배경 단독 플레이는 생략한다.
