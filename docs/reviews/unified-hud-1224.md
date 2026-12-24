# 1-1 자동·명령 전투의 대원 카드 통일

2026-12-24 KST · L1 · [전투 방식 기획](../features/lab-1-1/plan.md#f-두-전투-방식)

[명령 전투](../../output/verification/unified-hud-1224/picked.png)와 [자동 전투](../../output/verification/unified-hud-1224/auto.png)는 4인 초상화, 체력, 무기 아이콘, 준비·대상 없음·시전·발동·충전 상태와 패시브 안내를 공유한다. 명령에서 초상화와 체력은 대원 선택, 아래 스킬 행은 해당 대원의 스킬 사용이다. 다른 대원에게 명령을 내리려고 고른 상태에서도 선택을 바꾸지 않고 스킬을 쓸 수 있다. 자동에서는 카드 전체로 발동한다. 본 게임의 기존 선택형 UI는 그대로 둔다.

## 확인

03f7c373 기준 작업 시작 시 이미 있던 전투 연출과 반자동 실험 변경을 유지했다. 같은 시각 별도 세션의 전투 판단 변경은 이번 검증 사본에 추가로 옮기지 않았다. [이번 코드 변경](../../output/verification/unified-hud-1224/changes.diff)과 [기획 변경](../../output/verification/unified-hud-1224/plan.diff)을 분리했다. [최종 소스 6개 지문](../../output/verification/unified-hud-1224/files.sha256)의 SHA-256은 6ed74100a4d4ea1ebeee104db83998302755459408d5c71538e1daaf73f7c8da다.

- PASS · 14:58~14:59 [명령 전투](../../output/verification/unified-hud-1224/command.log)에서 네 스킬이 보이고 기존 아이템 행은 숨었다. 가상 마우스로 미라 초상화를 누르자 스킬 없이 미라가 선택됐다. 레나의 하단 버튼을 누르자 레나의 스킬이 1회 발동하고 미라 선택이 유지됐다. 이후 브루노에서 3번 적까지 드래그해 공격 명령을 확인했다.
- PASS · 14:59~15:00 [자동 전투](../../output/verification/unified-hud-1224/auto.log)에서 네 카드와 볼트의 대상 없음 표시, 선긋기 차단, 레나 얼굴 클릭으로 스킬 1회 발동, 선택 없음과 재사용 대기시간을 확인했다.
- PASS · 15:00 [최종 컴파일](../../output/verification/unified-hud-1224/compile2.json), [스킬 버튼 5건](../../output/verification/unified-hud-1224/SkillButtonPresenterTests.json), [초상화 상태 1건](../../output/verification/unified-hud-1224/PortraitSkillFeedbackTests.json), [명령 입력 4건](../../output/verification/unified-hud-1224/CommandInputPresenterTests.json).
- PASS · 15:01 [명령 전투 재촬영](../../output/verification/unified-hud-1224/picked.log)에서 미라의 체력 영역 클릭으로 미라가 선택됐다. 선택 표식이 금색 준비 표시와 동시에 보인다. [사본 콘솔](../../output/verification/unified-hud-1224/after.json) 현재 오류 0건, 경고 9건. 세 번 모두 임시 저장과 입력 장치를 정리했다.
- NOT_RUN · [2D 확인 범위](../workflows/2D-확인-범위.md)에 따라 전체 테스트·전체 진행·다른 화면비·실기기는 확인하지 않았다. 사용자 작업 중인 원본 에디터에는 명령을 보내지 않았다.
- PASS · 15:02 [마감 검토](../../output/verification/unified-hud-1224/review.json) 필수 수정 없음. 스킬 입력 범위에 관한 후속 의견을 실제 배치와 대조했다. 카드 하단 기준 스킬 입력은 0~18, 체력 막대는 21~24, 체력 글자는 23~35이므로 두 조작이 겹치지 않는다.

## 놓친 점과 작업 시간

[첫 촬영](../../output/verification/unified-hud-1224/command-look.png)에서는 금색 준비 테두리와 민트색 선택 표시가 겹쳐 선택이 잘 보이지 않았다. 민트 실선과 좌우 꺾쇠를 붙이고 [다시 확인](../../output/verification/unified-hud-1224/picked-look.png)했다. 워크플로우 갱신 후보를 [스킬 연출 확인](../workflows/스킬-연출-확인.md)에 반영했다. 스킬 준비와 선택을 한 화면에서 비교해 초기 진입 횟수를 줄인다.

14:55:08~14:56:10 조사와 사본 준비, 14:56:10~14:58:00 공통 카드와 테스트 구현, 14:58~15:00:10 두 모드의 입력과 촬영, 15:00:10~15:01:38 선택 표시 수정 검증, 이후 15:02:45까지 마감 검토와 정리로 약 7분 37초가 걸렸다. Opus 5.5 검토 입력 2, 캐시 읽기 2,610, 캐시 생성 66,606, 출력 2,931토큰. 전체 흐름 대신 입력 부분의 변경과 실행 기록만 검토했다. Tools/Harness/session_time.py는 Claude 세션 로그용으로 메인과 구현 Codex의 토큰 수는 집계되지 않았다.
