# 1-1 스킬 사용 연출 적용 결과

2026-12-24 KST · [제안](skill-fx-1224.md) · [시작 무기 네 개의 전투 화면](../../output/verification/skill-fx-1224/index.html) · [치유 대상이 없을 때](../../output/verification/skill-fx-1224/no-target.png)

## 구현

- 1-1에서는 무기 20종의 발동 효과와 패시브 24종의 발동 표시를 전투 판정에 연결했다. 기존 전신 컷과 무기 레이어를 사용한다. 준비 자세를 유지하는 시간, 휘두르는 각도, 타격 뒤 자세를 무기마다 조절한다. 새 전신 원화나 컷인은 추가하지 않았다.
- 스킬 준비 중 평타와 같은 타격 시계를 쓴다. 기본 공격에 스킬이 늦게 합류해도 다시 처음부터 동작하지 않는다. 전장 효과는 재사용하는 메시 하나에 그리고 실제 탄, 명중점, 도발 대상, 회복 대상에서 효과를 만든다. 스킬 수치와 저장 형식은 유지했다.
- 자동 전투의 초상화에는 터치와 발동, 대상 없음, 실제 회복 구간과 대기 시간 환급을 표시한다. 명령 전투는 기존 대원 선택과 버튼을 유지한다.

## 확인

작업 시작 시 다른 세션에서 저장한 `50fa626b`를 기준으로 삼았다. [소스 지문](../../output/verification/skill-fx-1224/sources.sha256) 37개가 검증 사본과 일치했다. 목록의 SHA-256은 `9e0ab9ffa75ec606274afafc9db0d6698dc830d6beda67e029a40c6b877fb4df`다. 이후 다른 세션의 몬스터 진입과 피해 숫자 수정은 사본에 가져오지 않았다.

| 판정 | 범위 | 근거 |
|---|---|---|
| PASS | Unity 6000.4.3f1, 원본 14:25:29 컴파일 완료 및 콘솔 오류 0건 | [최종 상태](../../output/verification/skill-fx-1224/original-final.json) · [콘솔](../../output/verification/skill-fx-1224/original-end.json) |
| PASS | 검증 사본의 EditMode 126건. 수정한 부분만 재실행하고 중복 제외 | [스킬 70](../../output/verification/skill-fx-1224/checked.log) · [패시브 전투 39](../../output/verification/skill-fx-1224/PassiveCombatTests.log) · [공격 동작 15](../../output/verification/skill-fx-1224/MemberAttackMotionTests.log) · [장비 2](../../output/verification/skill-fx-1224/SeolhwaEquipmentTests.log) |
| PASS | 1920×1080 자동 전투, 시험판 진입부터 첫 교전까지. 검증용 임시 저장으로 초상화 버튼을 호출하고 발동 시점에 시간을 늦춰 촬영했다. 큰 치유 확인 때만 브루노 체력을 176으로 내려 224까지 회복한 것을 확인했다. | [첫 네 스킬](../../output/verification/skill-fx-1224/play.log) · [수정한 세 스킬](../../output/verification/skill-fx-1224/final.log) · [전원 최대 체력에서 치유 거절](../../output/verification/skill-fx-1224/hud.log) |
| PASS | 마감 검토에서 표적 좌표와 현지화 수정, 기본 완드 공격과 무기 연쇄 구분 확인 | [첫 검토 FAIL](../../output/verification/skill-fx-1224/review.json) · [수정 확인 PASS](../../output/verification/skill-fx-1224/review-fixed.json) |
| NOT_RUN | 전 스킬 개별 화면, 명령 전투 화면, 전체 경로, 실기기 성능과 다른 화면비 | 기능 범위에 맞춘 확인만 수행 |

## 문제와 수정

- 실제 전투에서 단궁 궤적이 겹치고 화염이 바닥에 낮게 보였다. 검광도 짧았다. 발사 섬광 간격과 꼬리 폭, 불길의 높이와 색, 검광 호를 조정했다. 인접한 대원끼리 가리는 상황은 남는다.
- 첫 실행의 전투 진입 중 Unity에서 FMOD 출력 전환 오류가 한 번 발생했다. 오디오 설정은 변경하지 않았다. 후속 전투와 안내 확인 동안 [콘솔 커서 298~482](../../output/verification/skill-fx-1224/end-errors.json)에서 추가 오류는 0건이었다.
- 검증 사본의 처음 실행은 연결되지 않아 동일 버전의 에디터 실행 파일로 재시작했다. 사본의 저장 대화상자만 저장 없이 닫았고 원본 장면은 닫거나 저장하지 않았다. 컴파일은 설치된 Pipeline의 완료 상태로 확인했다. 재로드 도중 연결 오류가 발생한 표시 테스트는 사본 경로를 다시 확인해 [2건 통과](../../output/verification/skill-fx-1224/canvas.json)했다.
- 첫 확인에서 임시 저장 루트만 비교해 출발 뒤 false가 나왔다. 실제 저장은 임시 루트의 lab-auto 아래에 있었고 두 번째부터 해당 하위 폴더까지 대조했다. 분할 작성 중이던 소스의 중괄호 오류가 원본에 남아 있어 완성된 소스를 다시 컴파일했다.
- 워크플로우 갱신 후보인 실제 발동 시점 캡처와 모드별 저장 경로, 마지막 컴파일 판정은 [2D 확인 범위](../workflows/2D-확인-범위.md)에 반영했다. 별도 반복 캡처를 줄인다.

## 시간과 사용량

14:11~14:26 약 15분. 사전 확인과 역할 분담 2분, 구현과 검증 사본 준비 병행 4분, 컴파일과 테스트 2분, 전투 촬영과 연출 보완 4분, 검토 수정과 재확인 및 정리 3분이다. Claude Opus 5.5 검토는 44초와 11초, 입력 4·출력 5,330·캐시 읽기 3,259·생성 159,355토큰이다. Codex 메인 및 구현 세션 7개의 직접 사용량은 session_time.py 집계 대상 로그가 없어 미확인이다. 수정 확인에서는 검토 입력을 지적된 메서드와 호출부로 좁혔다.

Unity 명령은 unity-cli.md, projects-templates.md, unity-pipeline.md와 설치된 패키지의 scripts.md, build-and-compilation.md, capture.md, editor-lifecycle-and-observability.md를 참고했다. 검증용 에디터는 정상 종료했으며 사본은 정리했다.
