# 4×4 고정 방향 배낭의 게임 적용

2026-12-28 KST · a56e83d3 작업 트리 · L1 · [적용 기준](../features/forest-pack-roles/index.html#summary) · [게임 장비 설명](../game/notes.md#gear) · [소스 지문](../../output/verification/forest-pack-live/SHA256)

## 구현

- 기획에서 확정한 44종 크기와 4×4 방향 고정을 적용했다. 전투 값, 획득 목록, 계정별 소유 규칙과 합성은 유지한다. 중갑 시험과 HTML의 비교용 자동 정리 버튼은 게임에 추가하지 않았다. 이관 시에는 기존의 재배치 탐색을 고정 방향으로 실행한다.
- 데이터 28종과 아이콘 29종을 바꿨다. 칸당 16픽셀이다. 도안 출처는 각 source.txt에 남겼다. 수호 깃발은 기존 도안에서 아래쪽 두 칸이 투명해 [같은 팔레트로 깃천을 연장](../features/forest-pack-roles/banner.cjs)했다. [데이터 대조](../../output/verification/forest-pack-live/report-data.log)에서 44종 점유와 장비 효과 보존, 원정 도감 13종을 확인했다.
- 저장 파일 형식은 유지하고 배낭 개정값을 2로 올렸다. 0·1의 유효한 위치를 우선하고 고정 방향으로 맞지 않을 때 옛 규격으로 정상 장비를 확인한다. 공격 무기가 있으면 적어도 한 자루를 유지하며 재배치한다. 초과분은 빈 공용함 또는 대원별 대기 목록으로 보낸다. 기존 대기분도 함께 읽는다. 공용함이 꽉 찼을 때와 복구 후 다시 읽을 때를 확인했다.
- 사용자 저장을 직접 편집하지 않았다. UI 전환은 테스트 전용 임시 저장으로 확인했다.

## 검사와 수정

- PASS 설계에서 클라이언트로 넘어갈 때 프로젝트 사전 검사와 대상 에디터 확인. Unity CLI 1.0.1과 Unity 6000.4.3f1의 [컴파일](../../output/verification/forest-pack-live/compile.log)에 오류는 없으며 기존 API 사용 경고가 있다. 다른 프로젝트의 전역 에디터 로그는 사용하지 않았다.
- PASS [장비 표 32종](../../output/verification/forest-pack-live/table.log), [게임 데이터](../../output/verification/forest-pack-live/data.log), [아이콘 10건](../../output/verification/forest-pack-live/ItemIcon.log). 기준선은 배낭 80건을 실행했다. 열려 있는 에디터에 별도 테스트 프로세스를 연결할 수 없어 프로젝트의 run_tests.py를 사용했다. 여러 필터를 합치면 대상이 0건이라 각각 실행했다.
- 첫 시도 FAIL. 장검을 가로로 놓거나 회전 구매가 가능한 예시가 남아 있었다. 이행 전 필드 목록도 오래된 상태였다. 좌표, 회전 거절과 잔액, 저장 필드 검사를 갱신했다. 재검사 PASS [배낭 91건](../../output/verification/forest-pack-live/Bag.log), [상점 47건](../../output/verification/forest-pack-live/Shop.log), [진행 111건](../../output/verification/forest-pack-live/Progress.log), [저장 48건](../../output/verification/forest-pack-live/Save.log). 필터 간 중복이 있다.
- 독립 검토에서 손상된 항목이 하나라도 있으면 회전된 정상 장비도 버려지는 문제를 확인했다. 개별 유효성 검사로 수정했다. 수정 확인 중 잘못된 보조품이 먼저 저장되면 공격 무기를 가리는 사례가 추가로 발견돼 검을 먼저 검사하고 원래 순서로 복구했다. 같은 계열 독립 Codex 에이전트가 최종 변경점을 확인했다. [배낭 이관 21건](../../output/verification/forest-pack-live/BagShapeMigration.log) PASS.
- Play 첫 실행은 장비 획득·이동·장착까지 통과했다. 보관 서비스 검사에서 장비를 가진 대원의 선택이 누락되어 마지막 공격 무기 보호 단계에서 FAIL이었다. PlayableProbe에서 실제 소유자를 선택하고 같은 경로를 다시 실행했다.
- [워크플로우 갱신 후보](../workflows/2D-확인-범위.md) 반영 완료. 손상 항목의 순서와 고정 방향 거절, 대원 선택을 한 흐름에서 확인한다. 하나의 에디터를 쓰는 단계는 차례로 실행하고 중복 필터를 줄인다.
- 재실행에서 1920×1080 한 화면비로 구매·대원 간 이동·장착·마지막 공격 무기 보호·재장착까지 PASS. [전리품 분배 화면](../../output/verification/forest-pack-live/play/08-Gear-equip-1920x1080.png)에서 세로 장검, 단궁과 지팡이, 2×2 성물을 확인했다. [Play 경로](../../output/verification/forest-pack-live/play/report.json)는 Gear-rearm까지 10/12단계, 58.5초로 지정 구간 종료에 따른 PARTIAL(종료 코드 3)이다. [콘솔](../../output/verification/forest-pack-live/console.log)은 오류 0, 경고 7이다.
- PASS 최종 대조에서 44종 아이콘이 적용용 도안과 픽셀 단위로 일치했고, 칸당 16픽셀 규격과 [154개 파일 지문](../../output/verification/forest-pack-live/hash-check.log)을 확인했다. 변경 범위 git diff --check 통과.
- NOT_RUN 나머지 플레이 경로, 전체 EditMode, 다른 화면비와 실기기, 한 판의 난이도와 장비 조합 균형. 사용자 저장을 대상으로 한 이관은 실행하지 않았다.

## 작업 기록

12월 28일 13시 20분 01초부터 13시 35분까지 약 15분. 22분 46초까지 프로젝트와 기준선 확인, 23분 23초까지 도안 내보내기와 데이터 반영, 25분 40초까지 배치와 저장 이관, 30분 59초까지 관련 테스트와 문서 정리, 32분 20초까지 첫 Play와 독립 검토, 이후 공격 우선순위 수정 확인과 Play 재실행, 지문 대조를 진행했다. 같은 계열의 Codex 독립 검토 1명과 수정 확인을 진행했다. Claude 호출은 없었다. session_time.py --markdown 결과에서 이 요청의 토큰 수는 분리할 수 없었다.

Unity CLI 참조 문서는 unity-cli.md, common-workflows.md, build-run-test.md, playmode-verification-loop.md, integration-advanced.md이다.
