# 대원 상세 제거와 출정 전환

2026-12-28 KST · 기준 5df330ce 및 직전 아웃게임 수정본 · [실제 화면](../features/forest-ui-1228/live.html#member) · [소스 지문](../../output/verification/outgame-cards-1228/source.sha256)

- 19:25:43~19:27. 상세 패널에 패시브 편집 진입점이 하나뿐이었다. 대원 카드를 표시 전용으로 바꾸고 패시브를 배운 경우에만 정비 버튼을 붙였다. 편집 및 저장 규칙은 유지했다.
- 19:27~19:28. 출정 저장 성공 후 전용 캔버스에서 0.22초 동안 어둡게 덮고 장면 로드 뒤 0.34초 동안 밝힌다. 게임 속도와 무관하며 중복 출정 입력을 막는다. 로드 거부 시 기존 오류 표시로 돌아가고 전환 캔버스는 finally에서 제거한다.
- 19:28~19:29. PASS. 프로젝트 경로 지정 컴파일 오류 0건, 경고 115건. ExpeditionCatalogTests 1/1, LabProgressTests 90/90. 1920×1080 [임시 원정](../../output/verification/outgame-cards-1228/play/report.json) 13/13, 50.1초. 첫 출정 입력 두 번에 전환 캔버스 하나를 확인했다. 출정·복귀·재출정, 초기화 취소, 패시브 정비 저장과 취소 및 복귀가 통과했다.
- 19:29~19:30. PASS. [렌더 직전 불투명도](../../output/verification/outgame-cards-1228/alpha.csv) 174개 표본. 출정 준비 77개 표본에서 0.1315부터 1까지 증가하고 전투 97개 표본에서 1부터 0.0001까지 감소했다. [어두워지는 구간](../../output/verification/outgame-cards-1228/fade0.png), [장면 전환 직전](../../output/verification/outgame-cards-1228/fade1.png), [전투 진입](../../output/verification/outgame-cards-1228/fade2.png)과 패시브 정비 버튼 위치를 판독했다. 콘솔 오류 0건, 경고 18건. 비교 페이지의 패시브 정비 캡처 로딩 확인.
- NOT_RUN. 실제 로드 실패 강제 재현, 모바일 실기기, 다른 비율, 전체 회귀. 정상 출정 외 실패 처리 흐름은 코드로 확인했다.

약 5분. Codex 단독, Claude·하위 에이전트 없음. session_time.py가 10:42 이전 기록만 반환해 이번 토큰 수는 집계 불가. 패널 제거 시 하위 기능이 끊길 위험을 사전에 확인했다. 워크플로우 갱신 후보인 하위 기능의 복귀 경로와 전환 시점 확인을 [2D 확인 범위](../workflows/2D-확인-범위.md)에 반영했다.
