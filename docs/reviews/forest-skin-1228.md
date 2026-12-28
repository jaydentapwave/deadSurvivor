# 숲길 원정 UI 적용 기록

2026-12-28 KST · 9f6d9c59 작업 트리 · [변경 전후 13개 화면](../features/forest-ui-1228/design.html#battle) · [첫 구역 분배](../features/forest-ui-1228/design.html#loot)

## 바꾼 내용

- FP1 숲길의 어두운 바닥과 초록 잎, 등불을 참고해 공통 판과 버튼에 픽셀 모서리와 황동 테두리를 적용했다. 큰 판에는 위쪽 두 모서리에만 잎을 올렸다. 체력과 선택은 연두 계열, 진행은 황동색, 포기와 삭제는 주홍 계열이다.
- 출정·전투·분배·결과에 같은 대원 원화를 사용한다. 숲길 전투 상단에서 웨이브, 처치, 획득량, 남은 적을 숨기고 스테이지와 현재 구역은 유지했다. 정산과 데이터 계산은 바꾸지 않았다.
- 전리품 분배 시 숲길 전투의 대기 동작을 재사용하고 선두 무기를 함께 보여 준다. 이전 배낭 정비와 범위 표시 기능은 다시 넣지 않았다.
- 화면 비교 문서는 현재 게임을 기본으로 연다. 이전 캡처는 변경 전 기록이며 조작 시안은 별도의 정보 구성 예시다.

## 확인

[로컬 확인 자료](../../output/verification/forest-skin-1228/) 아래에 소스 지문 SHA256, 최종 화면별 원본 경로와 지문 captures.tsv, 실행 결과를 보관한다.

- PASS · Unity 6000.4.3f1 컴파일 오류 0건, CS0618 경고 115건. 최종 Play 종료 콘솔 오류 0건과 경고 9건. final-compile.log, final-console.log 참조.
- PASS · EditMode 15/15건. FieldLootLayoutTests 1, SkillButtonPresenterTests 8, BattleHudPresenterTests 1, ResultPresenterTests 5.
- PASS · 임시 저장 1920×1080 최종 Play 17/17단계. 출정과 대원 정보, 전투 중 배낭, 패시브, 분배와 장착·이동, 미분배 확인, 지도, 두 번째 전투와 정산 복귀를 확인했다. [실행 결과](../../output/verification/forest-skin-1228/final/report.json)
- PASS · 브라우저 너비 1440px와 390px에서 13개 장면의 게임 적용·이전 캡처·조작 시안을 열었다. 이미지·링크, 배낭과 분배 입력, 지도와 원정 종료를 확인했다. [문서 확인](../../output/verification/forest-skin-1228/qa.log)
- NOT_RUN · 전체 EditMode, 실기기 및 다른 게임 화면비, 숲길 이외의 캠페인 전체 진행. 기존 패시브 아이콘과 글꼴은 유지한다.

## 놓친 점과 워크플로우 갱신 후보

첫 컴파일의 지도 체력 라벨 변수명이 연결선 인덱스와 겹쳐 이름을 고쳤다. 첫 Play에서 예전 캐릭터의 손 위치에 맞춘 무기가 대원의 손에서 떨어져 보여 새 원화 기준으로 위치를 조정하고 장비 선택 즉시 표시가 바뀌게 했다. 최종 분배와 장비 이동 화면으로 대조했다. 같은 경로에서 장비 이동 전후를 비교하고 대원별 재출전을 생략하는 방법을 [2D 확인 범위](../workflows/2D-확인-범위.md)에 반영했다.

## 작업 시간

- 16:06:38~16:08:35 · 프로젝트·스킬·숲길 캡처와 기존 화면 연결 조사.
- 16:08:35~16:11:13 · 공통 표면과 각 화면 수정, 컴파일과 첫 경로 준비.
- 16:11:13~16:12:48 · 첫 Play와 HTML 비교 화면 병행, 첫 결과 판독.
- 16:12:48~16:14:16 · 대원 정보, 무기 위치, 포기 창과 결과 보완 및 재컴파일.
- 16:14:16~16:15:41 · 최종 Play, HTML 검사 준비, 실제 지도와 장비 화면 판독.
- 16:15:41~16:16:40 · 관련 EditMode와 문서 조작 확인, 지문 및 기록 정리. 전체 약 10분 2초.
- Tools/Harness/session_time.py 집계가 이전 10:42 요청만 반환해 이번 Codex의 토큰 수는 미집계다. 하위 에이전트는 쓰지 않았다. 가장 오래 걸린 편집기 촬영은 13개 화면을 한 경로로 모아 별도 실행 횟수를 줄였다.

기존 uGUI 구조 확인에는 Unity의 create-ui, ugui-skill, ui-visual-design, unity-cli-commands, common-workflows, playmode-verification-loop 안내와 설치된 패키지의 Basic Layout, Rect Transform, Image, Button, Horizontal Layout Group 문서를 참고했다.
