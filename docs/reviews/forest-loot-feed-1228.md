# 전투 중 전리품 수집과 분배 · 2026-12-28

[실제 전투와 분배 비교](../../output/verification/forest-loot-feed-1228/loot.png) · [기준](../features/field-loot/plan.md) · [단계 기록](../../output/verification/forest-loot-feed-1228/brief.md)

첫 웨이브 종료 때 무기 한 점을 얻고 전체 웨이브 수의 절반을 처음 넘기면 보조품 한 점을 얻는다. 4웨이브는 1·3번째, 7웨이브는 1·4번째, 8웨이브는 1·5번째다. 전투 중 왼쪽에서 아이콘과 이름을 확인할 수 있다. 추가된 행은 왼쪽에서 들어오며 잠시 밝아진다. 등급이 일반보다 높으면 이름 앞에 등급도 나온다. 같은 장비가 두 번 나오면 각각 한 줄로 표시한다.

일반 처치마다 4%로 추가 장비를 얻는다. 일반 구역에서는 추가 네 점, 보스 구역에서는 추가 세 점과 보스 고급 한 점까지 모은다. 구역당 최대 여섯 점이다. 추첨 시점이 바뀌어 같은 시드의 과거 결과와는 다를 수 있다. 마지막 처치와 화면 전환이 같은 순간이면 그때 얻은 장비는 분배에서 확인한다. 구역 승리 후 기존 방식으로 분배하고 패배·포기하면 이번 구역 장비는 잃는다. 자동 장착과 저장 형식은 바꾸지 않았다.

## 검증과 인계

KST, L1 단일 Unity 후속 작업. 기존 2D 확인 범위 적용. 시작 f52ad784, 도중 별도 체력 조정 커밋 8227b922 반영. [첫 확인 지문 목록](../../output/verification/forest-loot-feed-1228/first.sha256)의 SHA-256은 7403d31520b4a3aa980d6ccccbe962a9d468b53e7746566c37c97114ea8fa77f다.

- 20:43:41–20:45:07. 사전 검사 configured. 다른 검증이 Play를 종료한 뒤 작업했다. 기존 ShopRerollTests 8/8 PASS. 기존 수집 경로와 숨겨진 상단 개수 확인.
- 20:45:07–20:48:34. 전투 수집·왼쪽 목록·테스트 구현. 분리된 RunService의 출발 초기화에 옛 변수명이 남아 컴파일 FAIL. 해당 참조를 수정한 뒤 첫 재컴파일은 120초 시간 초과로 BLOCKED. 편집기 포커스를 돌려 컴파일 PASS.
- 20:48:34–20:49:53. 첫 검사 9/10 FAIL. 정산 후 지도에서 포기할 때 같은 추천을 다시 차감했다. 정산하면 사용한 추천 참조를 비웠다. [재컴파일](../../output/verification/forest-loot-feed-1228/recompile.json) 오류 0·경고 22. [수집과 분배](../../output/verification/forest-loot-feed-1228/ShopRerollTests.log) 10/10, [선택과 보스](../../output/verification/forest-loot-feed-1228/ClasslessChoiceTests.log) 5/5, [저장과 복구](../../output/verification/forest-loot-feed-1228/ClasslessSaveTests.log) 7/7 PASS. 일반 처치 1만 건으로 추가 상한 4점을 채운 후 웨이브별로 5→5→6점, 저장 전 미지급, 분배 시 서로 다른 식별자 6개와 획득 순서 일치를 확인했다.
- 20:49:57–20:52:00. 첫 Play는 출정 대기 중 이미 전투 장면이어서 FAIL. 원인 미확인. 같은 임시 저장 절차와 경로로 [Play](../../output/verification/forest-loot-feed-1228/pass1/report.json) 8/8 PASS, 62.1초. 1920×1080에서 단궁·치유 성물·전투 장갑을 순서대로 대조했다. 전리품의 터치 차단 없음, 패시브 창에서 숨김, 다음 구역 초기화 확인. [콘솔](../../output/verification/forest-loot-feed-1228/end.json) 오류 0·경고 5. 비교 시트 상단의 NOT MEASURED는 소품에 대한 자동 미술 판정이 없다는 뜻이다. 다른 비율·실기기·전체 회귀·최대 여섯 줄 화면은 NOT_RUN.
- 20:52:07–20:53:15. [계산 검토](../../output/verification/forest-loot-feed-1228/algorithm-result.md) PASS. [클라이언트 검토](../../output/verification/forest-loot-feed-1228/review-first.md) FAIL. 전리품 제목을 직접 적고 뷰에서 등급을 붙였다. 기존 LabCatalog의 번역 경로를 적용하고 표시할 이름을 BattleHudPresenter가 구성하도록 수정했다.
- 20:53:15–20:54:24. [최종 입력 지문](../../output/verification/forest-loot-feed-1228/inputs.sha256) SHA-256 716bd05f2db1b52fce0622e4a761dbd93cb4225e6d2c0ed1a0eb079ede07f017. [컴파일](../../output/verification/forest-loot-feed-1228/final.json) 오류 0·경고 115. [HUD 검사](../../output/verification/forest-loot-feed-1228/hud-tests.log) 9/9 PASS. 번역 키 중복 없음과 고급 단궁 조합 확인.
- 20:54:24–20:55:35. [수정 검토](../../output/verification/forest-loot-feed-1228/review.md) PASS. 일반 등급명 생략은 최초 구현부터 유지한 의도이며 두 캡처 모두 동일하다. [최종 Play](../../output/verification/forest-loot-feed-1228/play/report.json) 8/8 PASS, 63.3초. 같은 세 장비와 분배 순서 재확인, [콘솔](../../output/verification/forest-loot-feed-1228/final-console.json) 오류 0·경고 5. 전체 경로는 24단계 형식만 확인했다.
- 약 12분. session_time.py --markdown에서 10:42의 별개 요청만 반환해 메인 Codex 토큰은 미집계다. 계산 검토 Codex 30,488토큰, Opus 5.5 검토와 수정 확인 합계 입력 4·출력 5,402·캐시 읽기 5,220·캐시 생성 119,815. 지적이 한 항목이면 해당 부분만 보내는 방식으로 수정 검토의 입력을 줄였다.
- 워크플로우 갱신 후보인 전투 중 포기와 지도 포기의 구분, 한 전투에서 분배까지 비교를 [2D 확인 범위](../workflows/2D-확인-범위.md)에 반영했다. 문구는 기존 번역 키와 프리젠터를 먼저 확인한다. Unity CLI의 integration-advanced.md, build-run-test.md, playmode-verification-loop.md를 참고했다.
