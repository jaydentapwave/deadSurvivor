# 대원 능력치와 장비 보정 검증

2026-12-27 KST · Unity 6000.4.3f1 · 기준 커밋 1b39bc64의 작업 트리. [구현 명세](../features/attributes/plan.md) · [계산기](../features/attributes/index.html)

## 판정과 근거

- PASS · 기획과 클라이언트 사전 진단 configured. 기획서 기준표와 게임 기획서 구조 검사 통과. 저장 형식을 유지하는 L1로 수동 단계 기록을 남겼다. 사용자 요청의 무기별 비율을 적용하고 명시하지 않은 카드 배분과 최대 HP는 첫 구현값으로 정했다.
- PASS · AC1. [Unity 컴파일](../../output/verification/attributes-1227/compile2.json) 오류 0. 기존 사용 중단 API 경고가 있다. [데이터](../../output/verification/attributes-1227/data-final.log) 및 [변조 85건](../../output/verification/attributes-1227/data-self.log) 통과. 단계당 합계 3점과 무기당 합계 100% 검사는 기존 데이터 검사에 통합했다. 독립적인 합계 전용 실행은 추가하지 않았다.
- PASS · AC2~4. 필터 [Classless 31건](../../output/verification/attributes-1227/Classless.log), [ExpeditionCatalogTests 1건](../../output/verification/attributes-1227/ExpeditionCatalogTests.log), [BagPreviewTests 5건](../../output/verification/attributes-1227/BagPreviewTests.log). 패시브 미습득, 확정·재로드·승급, 주인별 차이, 등급, 치유, 추가 공격과 체력 반영 확인. 저장 복구는 LabCatalog.RestoreRanks에서 미등록 ID를 제외한다.
- PASS · AC5. [임시 저장 플레이](../../output/verification/attributes-1227/finish/report.json) 1920×1080에서 이번 범위 7단계 통과. [대원 정보](../../output/verification/attributes-1227/finish/02-Details-1920x1080.png) → [첫 카드](../../output/verification/attributes-1227/finish/05-Lab-choice-1920x1080.png) → [정밀 사격과 첫 장궁](../../output/verification/attributes-1227/finish/07-Attributes-1920x1080.png). 장궁은 힘 30%, 민첩 70%. 브루노의 민첩 3은 +2.1%이며 원거리 보너스 20%까지 합쳐 27.02다. 레나는 22.05다. 전체 경로는 7/25에서 의도적으로 종료한 부분 실행이다.
- PASS · [계산 검토](../../output/verification/attributes-1227/deadsurvivor-codex-review/20261227-220306-309dd1/out.md) 독립 C# 5사례와 [마감 검토](../../output/verification/attributes-1227/review.json). 검토자가 보지 못한 BagPreviewService의 FreePower 호출은 디렉터가 대조했다. HTML은 1920·390px에서 무기 20행, 아이콘, 초기화와 카드별 위력 변화, 본문 가로 넘침 없음을 확인했다.
- NOT_RUN · 전체 회귀와 한 판 완주, 정비 화면 직접 입력, 실기·배포, 장기 성장의 난이도 측정. 원정 기록은 임시 저장으로 검증했다.

## 발견과 조치

1. 첫 상점에서 첫 무기와 첫 상품이 같은 칸이라고 가정해 전투 장갑을 열었다. 장궁 화면 판독은 FAIL로 분리하고 실제 장궁을 눌러 확인했다. 민첩 70%가 두 줄로 갈라져 표제를 줄인 뒤 한 줄 표시를 확인했다. 워크플로우 갱신 후보인 상품 이름·수치 대조를 [2D 확인 범위](../workflows/2D-확인-범위.md)에 반영했다. 순번만 보는 확인을 대신한다.
2. 22:06:04 Play 종료 중 [Unity DefaultScenario 상태 단언 1건](../../output/verification/attributes-1227/errors.json). 편집기 내부 Stopping과 Idle 불일치로 기록됐으며 원인은 확정하지 않았다. [원정 준비·상세 재진입 후 종료](../../output/verification/attributes-1227/stop-check/report.json)에서 재현되지 않았고 [종료 후 오류 0](../../output/verification/attributes-1227/error-stop.json)과 ready를 확인했다. 기존 콘솔 확인으로 검출되어 별도 검사 추가 없음.

## 시각과 지문

21:54:17~21:57:10 조사와 설계 2분 53초, ~21:59:28 코드·테스트 2분 18초, ~22:02:44 편집기 확인·계산기 작성 3분 16초, ~22:06:47 UI 수정·확인·리뷰와 문서 반영 4분 3초. 마지막 실행까지 합계 12분 30초. 계산 검토 Codex medium 26,335토큰, Claude Opus 5.5 medium 입력 2·출력 3,124·캐시 읽기 2,610·생성 90,753. 디렉터 요청별 집계에 대응하는 Claude 세션 로그가 없어 주 세션 토큰은 미집계다. 확인 비용은 장궁을 보기 위한 반복 출전이 가장 컸다.

- 런타임·테스트·데이터 검사 변경 14개 파일을 경로 순으로 경로명·NUL·본문을 연결한 SHA-256 `7d303467082ce085fc965a7a46a7dd2223a3e75fd183d685ab3a64218aa6b882`
- 기획서 SHA-256 `e20a74de6a516dcd00be054a24345fbdc3ec5638f22161cee2abdecc3663fa55`
- 계산기 SHA-256 `38b38e548292698395d05d9105bfc7eef5e44057f432e47917f83ddea77eb396`
