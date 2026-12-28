# 숲길 너머 네 곳 · 2026-12-28

[작업과 재현](../art/forest-maps-1228/v01/README.md) · [로컬 검사 기록](../../output/verification/forest-maps-1228/) · [소스와 출력 지문](../../output/verification/forest-maps-1228/final.sha256) · HEAD a56e83d3 및 작업 트리

- 15:06~15:08 KST. 현황 및 입력 확인 2분. project-doctor configured, 에디터 프로젝트 경로 7800 확인. 기존 baseline.log 지문 대조 FAIL 1건. 의상실 처리가 들어간 WindFieldStudy.cs만 이전 기록과 다르다. 기존 지문은 유지했다. wide.png와 전투용 fp_road.png는 동일하며 [작업 전 입력](../art/forest-maps-1228/v01/inputs.sha256)은 종료 시에도 일치한다.
- 15:08~15:12. 생성기와 편집기 빌더 약 4분. compile.json PASS. 콘솔 점검에서 15:09:44 DefaultScenario Stopping/Idle Assert 1건 확인(errors.json). 촬영 전 에디터 초기화 시점이다. 원인 해결 여부는 미확인이다.
- 15:12~15:14. 장면 저장, 재개방, 구도 및 수정 약 2분. 초기 4곳 중 두 곳에 기존 집의 조명만 남았고 광차 앞에 관목이 겹쳤다. 1차에서 등불과 길 가장자리 배치 수정, 2차에서 성소 담쟁이 지지 가지와 모닥불 높이 보완. final.json PASS, 네 장면 16컷 생성. 기존 전투 연결 회귀 검사 editmode.log PASS 13/13. 새 장면 검증은 별도 촬영 결과에 근거한다.
- 15:14~15:16. HTML 비교 및 기록 약 2분. 첫 확인 스크립트의 URL 함수명을 pathToFileURL로 고쳐 재실행했다. browser.log PASS. 정면 4개 대기 모션 및 정지, 배경 전환, 좌우, 확대, 기준 복귀와 모바일 너비 확인. grid.png 판독 후 Chrome 로컬 탭 확인. 본편 새 구역 Play, 실기기 성능, 25d-art 자동 관문은 NOT_RUN. 별도 25d-art 도구 폴더가 없어 프로젝트 FP1 비교 절차를 적용했다. 미채택 독립 장면이다.
- 총 약 10분. session_time.py --markdown은 10:42 기록만 반환해 이번 요청의 토큰은 집계 불가. 별도 하위 에이전트와 Claude 사용 없음. 공용 광원과 소품 가림을 첫 캡처에서 함께 확인하고 별도 광원 캡처를 빼는 후보를 [워크플로우](../workflows/forest-pixel.md)에 반영했다.
