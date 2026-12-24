# 한글 전직명 제안 확인

2026-12-17 01:19 KST · HEAD dce1189e · 전직표 구판 `job-names.html` · SHA-256 `4c538d266f8cd5ba3f7a830b0ad0fdb702384339f0653ae44aa77acc7d3c3fe8`

- PASS · design.write 사전 검사. 오프라인 Chrome에서 `node output/class-names-1217/qa.cjs`로 320·390·820·1280px의 1차 4종과 2차 8종, 이전 이름 12개 표시와 숨김, 가로 넘침 없음을 확인했다. 두 표시 방식 모두 A4 1쪽이다.
- 놓친 점 · 처음 모바일 화면에서 2차 전직 제목이 직업 설명과 같은 행 높이를 차지해 여백이 컸다. 모바일 행 높이를 내용에 맞추고 같은 검사를 재실행했다. 화면 근거는 output/class-names-1217/390.png와 1280.png다. 기존 모바일 화면 확인 절차로 발견해 워크플로우 추가 후보는 없다.
- NOT_RUN · Unity. 독립 HTML에만 이름을 제안했다.
- 약 2분 30초 중 현황 10초, 작성 70초, 브라우저 확인과 보완·기록 70초. session_time.py --markdown은 이전 Claude 요청만 집계해 이번 Codex 토큰은 집계 불가다. Claude 및 하위 에이전트 호출 없음.

12월 17일 통합 개정 전 자료의 보관 위치와 지문은 [개정 기록](skill-plan-20261217.md)에 남겼다. [현재 전직과 스킬](../features/class-advancement/notes.md)
