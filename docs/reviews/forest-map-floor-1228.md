# 숲길 너머 지면 · 2026-12-28 KST

[제작 기록](../art/forest-maps-1228/v03/README.md) · [검증 폴더](../../output/verification/forest-maps-1228-floor/) · [최종 지문](../../output/verification/forest-maps-1228-floor/final.sha256) · a56e83d3 및 작업 트리.

- 15:33~15:34. 입력과 Unity 포트 7800 확인. doctor configured, before.log 일치. 지난 판에서 중경 소품을 중심으로 확인해 네 지역이 같은 흙길을 쓰는 점을 놓쳤다.
- 15:34~15:36. 지면 셰이더와 비교 화면. compile.json PASS 오류 0건, 경고 93건. shader.json 진단 0건. material-pass.png에서 돌 틈이 짙고 확대 영역에 뒷줄 대원 머리가 잘렸다. 틈과 판자 대비를 낮추고 342픽셀 높이로 잘라 다시 확인했다.
- 15:36~15:37. 가장자리 입체 소품과 바닥 확대 수정. dressed.json PASS 네 장면과 16컷. console.json 시작 커서 7960 이후 새 오류 0건. 과거 오류 카운터 1건은 남아 있다. v02 촬영본, 장면과 메시 GUID 및 공용 FP1 셰이더 지문 유지.
- 15:37~15:39. tests.log 기존 ForestCast 회귀 13/13 PASS. browser.log 전후·대원 표시·정면과 좌우·일시정지·390px 폭 PASS. grid.png, floor.png, detail.png 확인. Chrome에서 #floor 탭 열기 확인. 본편 연결과 플레이, 실기기 성능은 NOT_RUN. 연구 장면의 메시와 셰이더 비용은 모바일 기준으로 검증하지 않았다.
- 약 5분 30초. session_time.py --markdown에는 10:42 작업만 있어 해당 요청 토큰은 미집계. 하위 에이전트와 Claude 실행 없음. 기존 정면 캡처를 잘라 캐릭터 표시를 전환하고 별도 확대 촬영을 줄이는 후보를 [작업 순서](../workflows/forest-pixel.md)에 반영했다.
