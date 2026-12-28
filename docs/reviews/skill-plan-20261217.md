# 백팩 스쿼드 전직·무기·스킬 기획 통합 검증

2026-12-17 KST · HEAD `dce1189e` 및 작업 트리 · [게임 기획서 v6](../game/gdd-v6.md) · [전직 원본](../features/class-advancement/notes.md) · [PPT 45장](../game/백팩_스쿼드_콘셉트_기획서_20261217.pptx)

## 범위

기획 문서만 변경했다. 대원 4명, 1차 4종, 2차 8종과 주력 능력치별 스킬 16종을 대조했다. 출전 전 무료 변경, 현재 레벨로 성장치 재계산, 원정 중 직업과 무기 고정은 첫 적용안이다. 가격과 확률, 전직 레벨 및 스킬 수치는 미정이다.

## 검증

- PASS · 설계 사전 검사 `project-doctor.py --root . --host codex --summary --require design.write` configured.
- PASS · 원본 42장에 전직·스킬 3장을 추가했다. 45장 모두 LibreOffice로 렌더링하고 목차·쪽수·신규 표를 확인했다. PowerPoint 원본 표와 같은 편집 가능한 형식으로 추가했다. 표지 XML 보존, 패키지 무결성, 레이아웃과 Artifact Tool 재가져오기는 `output/skill-plan-1217/validation.json`에 기록했다. 편집한 상점과 정산 화면은 예시 표이며 실제 게임 화면은 아니다.
- PASS · 오프라인 Chrome에서 전직표 320·390·820·920·1280px, 스킬표 320·390·850·1280px. 무기 예시 켜기와 끄기, 가로 넘침과 인쇄를 확인했다. 두 표 모두 A4 1장이다. 증거는 `output/skill-plan-1217/weapons.log`와 `pairs.log`에 있다.
- PASS · 02:04 KST에 `output/skill-plan-1217/check.py`로 상대 링크 191개, PPT 45장, 8개 직업과 16개 스킬, 구판 파일 8개의 이동 지문을 확인했다. 오류 0건이다. 문서 `git diff --check`도 통과했다.
- NOT_RUN · Unity 빌드와 플레이, 실제 PowerPoint 앱에서의 재생, 별도 모델 검토. 이번 변경은 문서 범위다.

## 대체된 자료

데스크탑 `백팩 스쿼드 이전 기획_20261217` 폴더에 다음 원본을 프로젝트 상대 경로 그대로 옮겼다. 이전 검증 문서의 지문은 이 파일들을 가리킨다. 파일명만 유지한 notes.md와 weapon-tree.html의 현재 내용은 새 버전이다.

| 구판 경로 | 이동 전후 SHA-256 |
|---|---|
| `docs/features/class-advancement/index.html` | `a7f2e66c2b8273bfff4e4daecaa21592511da1d46f3332980f8dc11171f10308` |
| `docs/features/class-advancement/concepts.html` | `77adecb97ed58c873f5bd6eb50e1d1fe868c496665c2d1802adc898aeb6b9b2d` |
| `docs/features/class-advancement/job-names.html` | `4c538d266f8cd5ba3f7a830b0ad0fdb702384339f0653ae44aa77acc7d3c3fe8` |
| `docs/features/class-advancement/stat-skills.html` | `3644cfbb92d5c417df736381ab29b7fc6a937dd51247c81d0e2c656c54a6b7da` |
| `docs/features/class-advancement/weapon-inventory.html` | `2ee082225190811cf6ed4870e57835cc7ec142bc6442ac5d4875153d46fd4403` |
| `docs/features/class-advancement/notes.md` | `2a806021feaa86b269681ebbe86e3a6872e6f3dea2a685ab66f2ecd108973096` |
| `docs/features/class-advancement/weapon-tree.html` | `2ee2c59c9e367b08833ff8942652a7b6deb61e0ec838b7a589013afbc1b1fc72` |
| `docs/game/백팩_스쿼드_콘셉트_기획서_20261216.pptx` | `db3f11ae22caef167d4aa3a351f8a99a974c8ab2280004084f926ea1125a7e44` |

## 작업 기록

- 01:49경~01:53 · 기존 문서와 원본 PPT 확인, 원본 렌더링
- 01:53~01:59 · 슬라이드 작성, 본문과 노트 개정, 최종본 구조 및 화면 확인
- 01:59~02:02 · 기획서와 기능별 문서 반영, 구판 이동
- 02:02~02:04 · 연결 검사, 구판 시험 조건 보완, 보관 지문 확인
- 총 약 15분, Codex 단독 작업. `Tools/Harness/session_time.py --markdown`은 다른 세션 수치와 Codex 호출 0회를 반환했다. 이 요청의 실제 토큰 수는 집계할 수 없다. Claude 및 하위 에이전트 호출 없음.
- 발견과 조치 · 표 안의 직업 진열 보장과 시험 예시가 상단 요약 수정 후에도 남아 본문까지 정리했다. 지도 예시의 배열 바로 뒤 괄호가 상대 링크로 읽혀 배열을 코드로 구분했다. 원본 전체를 상세 추출하는 작업은 지연되어 중단하고 XML 대조와 최종본 재가져오기로 확인했다. 첫 레이아웃 검사에서 추가한 장수·글꼴 간격·부제 마침표를 지적받아 45장과 원본 서식을 명시하고 새 글자 크기와 부제를 고쳤다. 재가져오기 단계의 모듈 환경 변수 누락도 바로잡아 다시 검사했다.
- 워크플로우 갱신 후보 · 기획 통합 시 기능별 시험 조건 및 PPT 발표 노트까지 대조하고 재검사는 최종본 중심으로 한다. 이 작업의 검사에 반영했다. 별도 상시 검사 추가나 다른 프로젝트 절차 변경은 없다. 반복 비용이 큰 원본 전체 상세 추출은 다음 회차 생략 후보다.

## 현재 파일 지문

| 경로 | SHA-256 |
|---|---|
| `docs/features/class-advancement/notes.md` | `514010542379b939feae6cdae94f620c34ce427674237ea25d524cb3fd95d51f` |
| `docs/features/class-advancement/weapon-tree.html` | `7e54696c839cebf6f88a36e6d866fc73ffe0f211e982d9e7e9d1a1e5f7eb4b2c` |
| `docs/features/f15-shop/zone-shop.md` | `cabdd2e0b57f8c6dce8e4b4c2098249d4ab39ca66d38848fc47ecc619f598ff6` |
| `docs/game/gdd.md` | `1a1efaa92463e251e488f2f3edd0c01eb4a99020917183c55353dff70e302e43` |
| `docs/game/direction.md` | `2e394010e5751dbd7351d905936dfd0951e0de2c66d0ed2952c50d9653464704` |
| `docs/features/f5-bag/plan.md` | `b8146c54e4b451fb20230ee317302a00cf2ce064f34e851a8a4f84a4e1a133ec` |
| `docs/features/f13-combat/plan.md` | `09a38ab19dcd3e8491c1ffc1e80a343dabe51dd974f468d08edc422e9d65978f` |
| `docs/features/f14-stage/plan.md` | `5932a23efb1eae609c7b01c9f0a200e5090182a64c01766336c6b22704787963` |
| `docs/features/f15-shop/plan.md` | `6e7c129d295e2fb77b6f5c1f1ee71bc028f32ad3991e01f0eab988910539b7a2` |
| `docs/features/f16-map/plan.md` | `20ea605fe08f1f921946b817edf04deae233611c4c6464638d895327ebea1141` |
| `docs/features/f17-field-maps/plan.md` | `dd67cd68336a6e413baea669746ee341a219697d4b9c7635aca47cde4375661c` |
| `docs/features/f18-region-map/plan.md` | `daaec731a8539c1d9b86be8bc1e66bd8359d26b323805e91802bef6d312ea23e` |
| `docs/features/f19-squad/plan.md` | `fb0c4cf00b70e57291b9fc45cd69de787f4de966edbee9d984f2e3df62f92901` |
| `docs/game/maps/들판.md` | `6c8c60beeacd51f1e122f235dc4dab0e804754590da1f80cc70aef04ac9d4735` |
| `README.md` | `b860561361e922676c7a5ce47b34d396039b40a413086984a453b8c4610b616b` |
| `docs/현재상태.md` | `0d5724ed1ec9d93c5da9396214b33b6d813715f8b6ce4798a25474de9e2b1eeb` |
| `docs/reviews/class-concepts-20261217.md` | `05dfff5ddd9a3527a856387826758866d1649d22b47f18d2878119aacb650898` |
| `docs/reviews/class-advancement-20261217.md` | `c97618500098d294848754b8c539ecdc16ebaf555856e0f13cc1c7bfdc6341fe` |
| `docs/reviews/class-names-20261217.md` | `75ced3b1c8ad0ed6b91f2e4abed02a0e77b00fe2dd30b8d9aaf4be19461c4d67` |
| `docs/reviews/skill-pairs-20261217.md` | `96e6a495f8c06278627a8fc9cfa2be5153a522c494f71b89f272f9cd0534b241` |
| `docs/reviews/stat-skills-20261217.md` | `9237642c20bf51b8ea30294458ae7f3e26c89fc4edb7486dc72afbe8b863ac27` |
| `docs/reviews/class-weapons-20261217.md` | `e66b437b64f4d057fce7684ada8ab80ab6bcbf44f64ead163cffdec697367f21` |
| `docs/reviews/weapon-inventory-20261217.md` | `a184d7ac18c18e4b49568868a74bfe93df3319addeca71485ab0af2e6e788167` |
| `docs/features/class-advancement/skill-pairs.html` | `542cc7fec707ff623fdf4dfe03ecd29f4e4d322ff0abb5c4afe1ae4b765766cf` |
| `docs/game/백팩_스쿼드_콘셉트_기획서_20261217.pptx` | `49ee743c0ea11cfc8d70ac76ba7ebef29b58fb78af8ba9540f405c81bd5de2fd` |
