# 시험판 명령 전투 반자동 시험

2026-12-24 KST · [1-1 기획 F절](../features/lab-1-1/plan.md#f-두-전투-방식) · [공격선 화면](../../output/verification/semi-command-1224/command.png)

사용자는 근처 적을 자동 공격하면서 원할 때 직접 조작하는 방식을 요청했다. 이번 L1 시험에서는 대원을 배치한 자리가 유지되도록 자동 접근을 넣지 않았다. 명령이 없거나 이동을 마치면 기본 사거리 안에서 공격 가능한 가장 가까운 적을 고른다. 공격·호위·치유와 스킬, 본 게임과 자동 전투는 기존 규칙을 유지한다. 이미 준비 중인 공격을 취소하거나 대기 시간을 초기화하지 않는다.

## 확인

기준 커밋 `03f7c373`. [변경분](../../output/verification/semi-command-1224/changes.diff) SHA-256 `282a66e5aed62f733f73ad163776fa72f514eff6618d7dc715745cf0aa725018`. [검사 파일 지문](../../output/verification/semi-command-1224/files.sha256). 원본의 미저장 장면을 보존하고 프로젝트 내부 검증 사본에서 임시 저장으로 시험했다. 이후 다른 세션에서 CombatService의 연출 코드를 수정했다. 원본과 사본에서 표적 선택 부분과 규칙·테스트가 일치하는 것을 확인했다.

- PASS · 14:40~14:41 사본 컴파일, [명령 전투 4건](../../output/verification/semi-command-1224/CommandBattle.log), [기본 공격 11건](../../output/verification/semi-command-1224/BasicAttackTests.log), [자동 전투 7건](../../output/verification/semi-command-1224/AutoBattleRuleTests.log).
- PASS · 14:42~14:43 [1920×1080 첫 교전](../../output/verification/semi-command-1224/play.log). 전원 무명령 상태에 레나 4회·미라 7회 기본 공격. 기존 입력 경로로 적 3번 지정, 표적 소멸 시 명령 해제, 가상 터치로 레나 이동과 도착 확인. 14:44 [마우스 드래그](../../output/verification/semi-command-1224/mouse.log)로 1번 적을 지정했다. 장치와 임시 저장을 정리했다.
- PASS · 14:43 [원본 컴파일 상태](../../output/verification/semi-command-1224/original.json)와 변경한 메서드 로드 확인. 원본과 [사본](../../output/verification/semi-command-1224/end.json) 콘솔 오류 0.
- PASS · 14:43~14:44 [Claude 마감 검토](../../output/verification/semi-command-1224/validator-r001.md)와 [Codex 규칙 추적](../../output/verification/semi-command-1224/algorithm-r001.md). 필수 수정 없음. 시험용 CounterAttackCount에는 명령 없이 동료를 돕는 기본 공격도 집계되므로 자신을 노리는 적에게만 반격했다는 근거로 쓰지 않는다.
- NOT_RUN · 전체 경로와 실기기, 구역별 난이도와 손맛 비교. 다음 플레이에서 근접 대원을 전진시킬 때와 원거리 대원을 뒤로 뺄 때 직접 조작이 충분한지 본다.

## 놓친 점과 시간

14:41 첫 가상 마우스 시험은 공격선을 누른 상태로 기다리다 8초 시간 초과로 FAIL이었다. 미리보기와 놓은 뒤 입력을 하나의 대기 조건에 의존한 것이 확인 절차의 문제였다. 미표시 원인은 확정하지 않았다. 표적을 고정한 미리보기와 놓은 뒤 대상 확인으로 분리해 각각 통과했다. 워크플로우 갱신 후보는 [2D 확인 범위](../workflows/2D-확인-범위.md)에 반영했다. 기존 입력 경로를 쓰면 누른 상태로 기다리는 시도를 뺄 수 있다.

14:38~14:39:36 조사와 사본 준비, 14:39:36~14:40:15 구현과 테스트 작성, 14:40:15~14:41:10 컴파일과 테스트, 14:41:10~14:43:25 입력 확인, 14:43:25~14:44:40 마감 검토와 마우스 재확인, 이후 14:46경까지 정리·기록. 약 8분. Codex 규칙 검토 20,541토큰. Claude 검토 입력 14·출력 3,428·캐시 읽기 515,238·쓰기 76,423토큰. session_time.py --markdown은 다른 시각의 Claude 세션만 집계해 메인 Codex 사용량은 미집계다.

Unity 안내는 unity-cli의 common-workflows.md, playmode-verification-loop.md와 unity-pipeline의 scripts.md, build-and-compilation.md, editor-lifecycle-and-observability.md, runtime.md, capture.md를 참고했다.
