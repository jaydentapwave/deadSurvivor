# 출정 준비 화면 정리

2026-12-28 KST · 기준 5df330ce + 작업 트리 · [실제 화면](../features/forest-ui-1228/frames/forest/entry-v2.png) · [검증 자료](../../output/verification/outgame-cleanup-1228/) · [소스 지문](../../output/verification/outgame-cleanup-1228/source.sha256)

아웃게임에서 배낭 비우기 버튼, 영혼석 수량, 글꼴 정보 버튼을 제거했다. 처음부터 다시는 기존대로 에디터와 개발 빌드에만 있다. 전투·상점과 영혼석 저장 및 보상 계산, 글꼴 라이선스 파일, 다른 로비에는 변경이 없다.

- 19:18~19:20 화면과 입력 경로 확인, 코드와 기획 문서 수정. 사용자가 플레이 중이어서 첫 에디터 확인은 BLOCKED. 플레이 종료 후 OutGame에서 검증했다.
- 19:20~19:21 PASS. 프로젝트 지정 Unity 컴파일 오류 0건, 경고 115건. ExpeditionCatalogTests 1/1과 LabSaveTests 1/1 통과.
- 19:21 [첫 플레이](../../output/verification/outgame-cleanup-1228/play/report.json) FAIL 2/10. 출정 후 네 무기는 보였으나 예전 손 무기 렌더러를 검색해 대기 시간이 지났다.
- 19:22 [재검사](../../output/verification/outgame-cleanup-1228/final/report.json) PASS 10/10, 41.6초. 출정 조건에서 네 대원의 현재 ForestWeapon0 렌더러와 스프라이트를 확인했다. 임시 저장에서 상세 정보, 출정과 복귀, 재출정, 처음부터 다시 취소 전후 저장 파일 일치와 버튼·문구 부재를 검사했다. 1920×1080 캡처 판독, 마지막 콘솔 오류 0건, 경고 15건. NOT_RUN 전체 회귀·다른 비율·기기 빌드.
- 19:23 기록 마무리. 총 약 5분. Codex 단독, Claude와 하위 에이전트 없음. session_time.py는 10:42 요청만 집계해 이번 토큰은 확인 불가.

기존 출정 검사가 이전 렌더러 위치에 의존해 플레이를 다시 실행했다. 워크플로우 갱신 후보인 출정 조건과 실제 무기 표시 위치 대조를 [2D 확인 범위](../workflows/2D-확인-범위.md)에 반영했다.
