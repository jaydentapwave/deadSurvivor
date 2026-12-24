# 1-1 전투 화면의 탐지 범위

2026-12-24 KST · [기준](../features/lab-1-1/plan.md#f-두-전투-방식) · [실제 맵 비교](../features/lab-1-1/detection-map/index.html)

상단 범위 버튼을 켜면 반자동은 대원별 원, 자동은 구역 경계가 보인다. 둘 다 기존 판단에 쓰는 사거리와 구역 수치를 쓴다. 카메라 투영과 시각 지형을 따라가며 공격과 이동을 바꾸지 않는다. 합류와 추적은 첫 탐지 밖에서도 가능하다. 초기 표시를 끄고 선택 전에는 레나를 보여 주기로 했다.

## 확인

시작 커밋 `fc27696e`. 기존 장면과 FieldGate.py 작업은 그대로 뒀다. [원본·사본 일치 소스 9개](../../output/verification/range-map-1224/files.sha256)의 지문 목록은 SHA-256 `b47f5124ac8f9826bf0371c6ae18534daf994b4753d72feb8dfd4e37aad31722`이다. 검증은 프로젝트 안의 사본에서 임시 저장으로 했다.

- PASS · 15:35~15:37 [Unity 컴파일](../../output/verification/range-map-1224/compile.json). 동시 재시작으로 포트가 바뀌며 원본 재컴파일 명령은 401을 반환했다. 대상 경로로 다시 조회해 [최종 메서드 로드](../../output/verification/range-map-1224/original-loaded.log)와 [현재 컴파일·콘솔 오류 0건](../../output/verification/range-map-1224/original-final-console.json)을 확인했다.
- PASS · 15:32 [명령 19건, 자동 8건, 반자동 12건](../../output/verification/range-map-1224/tests.log). 이후 번역과 뷰 생성만 수정하고 15:36 [입력 4건, 카드와 스킬 5건](../../output/verification/range-map-1224/newtests.log)을 확인했다.
- FAIL · 15:33 [HUD 장면 검사 18/19](../../output/verification/range-map-1224/HudUiSceneTests.log). 작업 전부터 수정된 장면 `fdfb96bd`에서 MemberStatus1의 저장 크기는 0×0이다. 15:38:45 사본에서 장면만 `fc27696e`의 `a7a44333`으로 교체하면 [동일 검사 1/1 PASS](../../output/verification/range-map-1224/head-scene.log). 사본은 다시 현재 장면으로 복구했다. 원본 장면을 덮어쓰지 않았다.
- PASS · 15:36~15:37 [반자동](../../output/verification/range-map-1224/Command.log)에서 범위 버튼과 브루노·미라·볼트 카드의 실제 가상 마우스 입력을 확인했다. 레나 5.70m, 브루노 1.78m, 미라 4.98m, 볼트는 회복 2.85m만 보였다.
- PASS · 15:37~15:40 [자동 최종 촬영](../../output/verification/range-map-1224/Auto.log). 범위 버튼, 이름 전환, 끄기를 확인했다. 가상 마우스로 [미라·볼트 전환](../../output/verification/range-map-1224/auto-attempt/Auto.log)과 최종 브루노 전환을 확인했다. 최종 촬영에서 미라·볼트 전환에는 버튼의 클릭 이벤트를 직접 호출했다. 두 모드 모두 콘솔 오류 0건, 기기와 임시 저장 복구 확인. [미리보기 10개 조합과 해상도 검사](../../output/verification/range-map-1224/view-test.log)는 로컬 스크립트에서 실행했다.
- NOT_RUN · 전체 진행, 전수 검사, 다른 화면비와 실기기. [2D 확인 범위](../workflows/2D-확인-범위.md)에 맞췄다.

## 놓친 점과 기록

[독립 검토](../../output/verification/range-map-1224/validator.md)에서 표시 문구를 뷰에 직접 넣은 점을 지적했다. 기존 번역 표에 키 7개를 두고 Presenter에서 조합하도록 수정해 [해당 지적 재검토 PASS](../../output/verification/range-map-1224/recheck.md). 기존 문구 관리 규칙을 적용했다.

첫 가상 입력은 에디터 창 크기를 분모로 써서 빗나갔다. Game 뷰의 1920×1080을 기준으로 바꿨다. 워크플로우 갱신 후보를 [2D 확인 범위](../workflows/2D-확인-범위.md)에 반영했다. 자동 전투 촬영 중 클릭이 들어간 뒤에도 볼트 이름이 남은 프레임을 발견했다. 검증 스크립트에서 촬영 전에 대원 이름을 읽도록 했다. 별도 전체 플레이 없이 바뀐 표시를 기존 클릭에서 확인한다.

15:27:34~15:29:36 자료와 투영 조사, 15:29:36~15:31:56 구현, 15:31:56~15:34:29 사본·검사·첫 입력과 검토, 15:34:29~15:35:58 수정·컴파일, 15:35:58~15:38:41 카드 확인과 비교 페이지, 15:38:41~15:40:04 장면 대조·자동 재촬영·열기, 이후 15:40경 정리까지 약 13분. 창 크기와 촬영 이름 착오가 재촬영 비용을 늘렸다. 마감과 재확인은 Claude Opus 5.5 합계 입력 30, 출력 8,950, 캐시 읽기 1,103,499, 생성 141,706토큰. 재검토는 지적된 세 파일에 한정했다. `session_time.py --markdown`은 이 Codex 세션을 직접 집계하지 못하므로 메인 토큰은 미집계다.
