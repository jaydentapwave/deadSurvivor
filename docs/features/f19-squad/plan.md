# F19 원정대 편성 기획서

> **2026-12-17 개정안 · 구현 전** 출전 전 해금한 직업과 해당 계열 무기를 고른다. 무료 전직 시 레벨과 개인 배낭을 보존하고 현재 레벨로 주력 능력치와 스킬을 갱신한다. 출전 후에는 이번 원정의 직업과 무기를 고정한다. [전직과 스킬](../class-advancement/notes.md)과 [구역 상점](../f15-shop/zone-shop.md)이 기준이다. 아래 이전 설계의 데이터·코드·검증 이력은 구판 기준이다.

- 상태: 초안 r3 (2026-11-30, 설계 검토 r001의 D01~D07·S01~S03, 수정 확인 fix-r001의 D03-R1·D05-R1·S04 반영 — 디렉터 재승인 대기)
- 코드 기준: F18 구현 커밋 `b9ddfb4e`(지도 지역 표시) 뒤의 코드. F18·F17이 같은 시기에 바뀌므로 구현 시작 때 "기존 테스트" 절의 grep과 아래 "F18과 겹치는 파일"을 지금 코드로 다시 본다(S03)
- 서버 필요: 아니오
- 관련 문서: 게임 기획서 `docs/game/gdd.md` v4 — 7절 F19(S8, V8), 1절 P3, 2절 L4, 4절 S5·S11·S16, 6절 V6·V8·V3·V2, 8절 G2(지도 → 편성 → 출전)·G3·G5·G7, 11절 A1·A3(이 기능으로 없어짐)·A14. 앞 기능 기획서 `docs/features/f16-map/plan.md`(지도 → 출전), `f15-shop/plan.md`(배낭 저장·상점 대원 탭·임시 저장 경로), `f14-stage/plan.md`(V3 정비), `f12-command/plan.md`(하단 대원 카드)
- 판정 명령: `python3 -B ./tools/playable.py` (경로 `tools/playable/route.json`)
- 작업 규모: **L2** — 세이브 형식에 칸을 더하고(`lastSquadIdList`), 원정대(`PartyModel`)가 "언제나 4명 전원"에서 "편성한 2~4명"으로 바뀐다(상태 소유권 변경). `.ai/rules/work-levels.md` 표 L2 "세이브 형식 변경". 구현 전 `design-reviewer` 1회. 마감 리뷰에 `algorithm-tester` 포함(편성 인원 경계·저장 복구 규칙 = 상태 전이·경계값).

## 목표
지도에서 스테이지를 고른 뒤 바로 싸우지 않고, 나오는 적을 보고 대원 2~4명을 골라 직업·무기·주력 능력치와 스킬을 확인하고 배낭을 정비한 뒤 출전한다(P3 "상대할 적을 보고 2~4명을 고르고"). 출전하지 않은 대원은 배낭·레벨이 그대로 남는다.

## 참고 분석 요약
편성 인원은 11월 판을 유지한다. 직업과 무기 선택은 [게임 기획서 v6](../../game/gdd-v6.md) S21~S23을 따른다.

## 적용안

### 1. 흐름 (바뀌는 곳만)

| 지금 | F19 뒤 |
|---|---|
| V6 지도 `출전`/`다시 하기` → 바로 전투(같은 스테이지) 또는 장면 다시 열기(다른 스테이지) | V6 지도 `출전`/`다시 하기` → **V8 편성**(장면 그대로, 새 단계 `RunPhase.Squad`) |
| — | V8 `출전` → 배낭·편성 저장 → 지금의 출전 처리(`StageMapService.Depart()` 그대로: 같은 스테이지면 바로 `StartRun`, 다르면 다시 열기) |
| — | V8 `지도로` → 배낭·편성 저장 → V6(편성에 들어갈 때의 지역·칸으로 복원, 8절) |
| — | V8 `출전`·`지도로`의 저장이 `Saved`가 아니면 편성 화면에 남는다(4절) |
| `RunService.StartRun`이 언제나 4명으로 `CreateParty()` | `StartRun`이 저장된 편성(`lastSquadIdList`)으로 `CreateParty(ids)` |

- 지도 버튼 글자(`출전`·`다시 하기`)와 눌림 조건(`StageMapSlot.CanDepart`)은 그대로다. 누르면 편성으로 간다(V6 "출전(→ 편성) 버튼").
- 다른 스테이지로 출전할 때 장면을 다시 여는 지금 방식은 그대로다. 편성은 저장에 먼저 쓰고 출전하므로 다시 연 장면의 `StageDepartStarter → StartRun`이 저장에서 읽는다(정적 변수로 넘기지 않는다).
- 판정·테스트의 진입점 `PlayableProbe.PressDepart()`는 지도 → 편성 → 출전을 한 번에 누른다(저장된 편성 그대로). 그래서 G2·G7 밖의 다른 경로 파일(`f1-flows`·`f3-combat-flows`·`f6-feedback-flows`·`f14-balance`·`hd2d-light-flows`·`hd2d-terrain-baseline-flows`)은 고치지 않는다.

### 2. 편성 화면 V8

화면(`UI_SquadView`, 안전 영역 판넬 기준 앵커, 배경은 화면 끝까지):

| 영역 | 내용 |
|---|---|
| 위: 스테이지 정보 | 스테이지 이름(`StageData.label`, 예 `1-1`), `적 ` + 나오는 적 이름(`MonsterRepository.NamesInZones(stage.zones)` — 지도 정보 판넬과 같은 글), 권장 레벨(`recommendedLevel` > 0일 때만 `권장 Lv N`) |
| 가운데: 대원 카드 4장 | 캐릭터 데이터 순서(`order`). 카드마다 이름, `Lv N`, 역할 표시(`근접`·`원거리`·`회복`), 고름 표시(✓ + 테두리). 탭하면 고름/뺌 |
| 아래: 배낭 4개 | 네 대원의 4×4 배낭(V3와 같은 배낭 칸·아이템 정보 판넬). 빠진 대원의 배낭은 어둡게 칠하고 머리에 `대기`를 붙이되 옮기기는 된다 |
| 버튼 | `출전`(인원이 2~4명일 때만 눌림), `지도로`. 상태 글 `편성 N/4`(거절·저장 결과 글이 있으면 그 글) |

- 스테이지 정보는 고른 칸의 스테이지 데이터(`StageRepository.Get(id)`)에서 읽는다. 지금 장면에 올라온 스테이지(`StageData` 주입)가 아니다. 스테이지 개수·id를 코드에 쓰지 않는다(F17이 1-2~1-10을 더한다).
- 역할 표시는 캐릭터 데이터의 새 칸 `squadRole`에서 읽는다(전사 `근접`, 궁수 `원거리`, 마법사 `원거리`, 사제 `회복`). 코드에 직업 이름 → 역할 표를 두지 않는다.

### 3. 고르기 규칙

- 인원 하한·상한은 데이터(`run_rules.json`의 `squadMinSize = 2`, `squadMaxSize = 4`). 상한은 `min(squadMaxSize, 대원 수)`.
- 고르지 않은 카드를 탭: 인원 < 상한이면 고른다. 상한이면 바뀌지 않고 상태 글 `최대 N명`.
- 고른 카드를 탭: 인원 > 하한이면 뺀다. 하한이면 바뀌지 않고 상태 글 `최소 N명`.
- `출전` 눌림 = 하한 ≤ 인원 ≤ 상한. (규칙상 하한 아래로 못 내려가지만, 저장 복구 실패에 대비해 버튼도 같은 조건으로 본다.)
- 원정대 순서(대원 번호, 하단 카드·배낭·상점 탭 순서)는 고른 순서가 아니라 **캐릭터 데이터 순서**다. 예: 사제·전사 순으로 골라도 원정대는 [브루노, 볼트].
- 편성 화면에 들어올 때 고름 = 저장된 `lastSquadIdList`(6절 복구를 지난 값).


### 4. 편성 화면의 배낭 정비와 저장 (D02·D03)

**편성 화면은 전투용 상태를 건드리지 않는다.** `PartyModel`·공유 `BagModel`(DI)·`CombatModel`은 지도(`StageMap`)에서 그대로다(지금 `RunService.LeaveRun`이 지도로 갈 때 `ClearParty`·`BagService.Clear`로 비운다). 그래서 월드 대원 뷰·전투 상태 개수가 편성 때문에 어긋나지 않는다.

- 편성 배낭 = `SquadModel.Bags`: 공유 DI `BagModel`과 **다른** `BagModel` 인스턴스(편성 화면이 소유, 저장하지 않음). 대원 번호 = 캐릭터 데이터 순서(4개), 각 배낭 = 저장(`ProgressModel`)의 그 대원 배낭, `NextUid` = 저장 값. `SquadService.Open`이 만들고 편성 화면을 떠날 때 버린다.
- 옮기기는 모델을 인자로 받는 기존 함수 `BagService.TryDrop`/`TryApply`/`CanPlace(편성 배낭, …)`로 한다(같은 배낭 다른 칸, 다른 대원 — 빠진 대원 포함 — 빈칸, 회전, 같은 실패 이유). **메모리만 바뀌고 저장 쓰기는 0회.** 공유 모델을 쓰는 `BagService.Drop`/`Apply`(Prep은 메모리, 다른 단계는 즉시 저장)는 부르지 않으며 그 허용 단계(`CanEdit`: Prep·Shop)에 `Squad`를 더하지 않는다.
- `BagService.CanChange(member)`는 단계가 `Squad`면 `Shop`처럼 참이다(편성 화면에는 쓰러진 대원이 없고, `PartyModel`이 비어 있어 대원 번호로 읽으면 범위를 벗어난다).
- **배낭 대상 묶음(D03-R1).** 지금 `BagPresenter`는 집기(`OnItemPressed`의 `_partyModel.MemberList[owner].IsAlive`)와 추가 효과 설명(`GetBonusStateText`의 `_partyModel.MemberList[owner]`)에서 `PartyModel`을 읽고, `BagPreviewService.Preview`는 공유 `BagModel`을 복사하고 `PartyModel`로 대원 이름·능력치를 계산한다. 편성 중에는 `PartyModel`이 비어 있고 아이템이 편성 배낭에 있으므로 그대로 쓰면 첫 집기에서 범위 밖 예외, 미리보기에서 아이템 없음이 난다. 그래서 집기·놓기·설명·미리보기가 모두 **같은 대상 묶음**(`BagContext`, `Features/Bag/Model/`)만 읽는다:

| 칸 | V3(정비) | 편성 |
|---|---|---|
| 배낭 모델 | 공유 `BagModel` | `SquadModel.Bags` |
| 대원 번호 → 캐릭터 id·레벨 | `PartyModel.MemberList[i]`의 `CharacterId`·`Level` | 캐릭터 데이터 순서 id, 레벨 = `ProgressModel.Hero(id).level` |
| 조작 가능 여부 `CanChange(i)` | 지금 규칙(`Shop` 또는 살아 있는 대원) | 언제나 참 |
| 장착 목록(추가 효과 설명) | `PartyMember.EquippedItemIdList` | 그 배낭의 아이템 id 순서(A2 규칙과 같음) |
| 칸 뷰·정보 판넬 | `UI_PrepView` | `UI_SquadView` |
| 적용 함수 | `BagService.Apply`(공유, Prep은 메모리) | `BagService.TryApply(SquadModel.Bags, …)`(메모리만) |

  - `BagPresenter`의 `OnItemPressed`·`OnTargetTapped`·`OnItemDragged`·`OnItemDropped`·설명(`GetBonusStateText` 포함)은 `_partyModel`·`_bagModel`을 직접 읽지 않고 지금 묶음을 읽는다. `BagPreviewService.Preview`·`CalculateSheet`는 묶음(모델·대원 id·레벨)을 인자로 받아 그 모델을 복사한다. `BagService.TryDrop`/`CanPlace`의 `CanChange`도 묶음의 조작 가능 여부를 쓴다(아래 `CanChange` 줄의 `Squad` 분기는 이 묶음 값으로 대신해도 된다).
  - 새 배낭 규칙 코드는 만들지 않는다. V3의 동작·글은 그대로다(기존 `BagPreviewTests`·`BagServiceTests` 기대 불변).
  - 확인: AC6b — 편성 Presenter 입력으로 "빠진 대원 아이템 집기 → 다른 대원 빈칸 미리보기 → 같은 칸 다시 탭으로 적용 → 저장 쓰기 0회".
- **떠날 때 한 번 저장**(`출전`·`지도로`): `ProgressService.SetSquad(편성 배낭, 캐릭터 데이터 순서 id, 고른 id)` — 스냅샷 하나에 네 대원 배낭·`nextUid`·`lastSquadIdList`를 쓴다 — → `ProgressService.Commit` 1회.

| 저장 결과 | 편성 화면 |
|---|---|
| `Saved` | 진행: `출전`이면 `StageMapService.Depart()`, `지도로`면 8절 복귀 |
| `SaveFailed` | 편성 화면에 남는다. 편성 배낭·고름을 그대로 두고 상태 글 `저장하지 못했습니다`. 다시 누르면 같은 내용으로 다시 저장 |
| `ReloadedExisting` | 편성 화면에 남는다. `ProgressService`가 디스크 값으로 복원한 진행에서 편성 배낭·고름을 **다시 만들고**(옛 편성 배낭을 버림) 상태 글 `저장을 다시 읽었습니다`. 다음 저장은 복원된 배낭 위에서 한다(복원 진행을 옛 배낭으로 덮지 않음) |

- 출전(`Saved` 뒤) → `StartRun`: `CreateParty(저장 편성)` → `BagService.ResetRun()`이 저장에서 그 대원들의 배낭만 만든다(지금 코드 그대로 — 대원 번호 = 원정대 순서).

**월드·전투 상태 읽기 계약(D02).** 원정대 수가 판마다 2~4로 바뀌므로(2명 판 → 지도 → 4명 판, 4명 → 2명), 대원 번호로 `CombatModel.MemberStateList`·`PartyModel.MemberList`를 읽는 프레임 코드는 번호가 두 목록 길이 안일 때만 읽는다. `WorldPresenter`(지금 `LateTick` → `UpdateMemberViews`, 비전투 프레임에 `MemberStateList[i]`를 읽는 자리 포함)는 원정대 수 밖의 대원 뷰를 숨기고 그 뷰의 전투 상태를 읽지 않는다. `Squad`·`StageMap` 단계에서는 대원 뷰를 그리지 않는다(지도와 같음). 확인은 AC9.

### 5. 출전하지 않은 대원

| 항목 | 규칙 | 근거 |
|---|---|---|
| 배낭·아이템 레벨 | 저장에 그대로 남는다. 판 안에서 옮기거나 팔 수 없다. 상점에서 그 대원이 가진 종류를 사면 그 아이템의 레벨이 오른다(아래) | S11, S17, R1 |
| 영웅 레벨·경험치 | 받지 않는다(그대로) | `SettleRun`은 원정대만 돈다(지금 코드). P3 "고른 대원이 싸운다" |
| 상점 대원 탭 | 출전한 대원만 보인다. 탭은 2~4개이며 직업별 상품 할당은 없다. | S16, 공용 보조품만 진열 |
| 전투 HUD 하단 대원 카드 | 원정대 수만큼만 보인다, 나머지 칸은 숨김 | 지금 `BattleHudPresenter`의 `hasMember` |
| 구역 사이 정비 V3 | 원정대 배낭만 보인다(대원끼리 옮기기는 원정대 안에서만) | 지금 `BagPresenter.RenderBags`의 `hasBag`, A14 |
| 야영지 V1 대원 카드 | 그대로 4장(레벨 표시) | V1 |
| 생존 수·패배 | 원정대 수 기준(2명 편성이면 2명 모두 0 HP면 패배) | R2 |

**상점의 소유 판정은 원정대 전체(네 대원의 저장 배낭) 기준이다(D01).** 게임 기획서 R1 "아이템 종류당 1개"와 S17(중복은 아이템 레벨)은 원정대 전체 기준이고, 저장 복구(`SaveRepairUtils.Restore`)도 모든 영웅을 통틀어 같은 종류의 두 번째를 버린다. 출전 대원 배낭만 보고 새 아이템으로 넣으면 다시 불러올 때 하나가 사라진다.

- 소유 = 출전 대원의 편성 배낭(공유 `BagModel`) + 출전하지 않은 대원의 저장 배낭(`ProgressModel`). `ShopService.Owned`·전설 제외(A29, `Open`의 진열 제외 목록)가 이 둘을 함께 본다.
- 빠진 대원이 가진 종류를 사면: 진열에서 빼지 않는다. **그 아이템(빠진 대원 배낭 안)의 레벨이 오른다**(`ItemLevelMath.AddDuplicate`, 결과 `LevelUp`). 저장 스냅샷 = `SetBags(출전 대원)` 뒤 그 대원 `HeroSaveData.items`의 해당 아이템에 레벨업을 적용 → `Commit` 1회. 공유 `BagModel`은 바뀌지 않는다.
- 결과 글은 지금 `LevelUp` 글에 주인 이름을 붙인다(예 `숫돌 레벨 업 (미라)`). 판매·대원 사이 옮기기는 지금처럼 고른 탭(출전 대원)의 배낭만.
- 확인: AC8 — 빠진 대원이 가진 종류 구매 → 저장 → 다시 불러오기에서 그 종류가 하나뿐이고 레벨이 올라 있다.

### 6. 마지막 편성 기억 (저장)

- 새 칸 `SaveData.lastSquadIdList`(문자열 목록). 쓰는 쪽: 편성 화면의 `출전`·`지도로`(4절 한 스냅샷). 읽는 쪽: 편성 화면 시작 고름, `RunService.StartRun`.
- 복구(`SaveRepairUtils.Restore`): 알 수 없는 id·빈 값·중복을 빼고 캐릭터 데이터 순서로 정렬. 남은 수가 하한 미만이거나 상한 초과면 **기본값 = 캐릭터 데이터 순서로 앞에서 상한 명**(지금 4명 전원).
  - 칸이 없는 옛 파일과 `"lastSquadIdList":[]`는 `JsonUtility`가 똑같이 빈 목록으로 읽으므로 같은 규칙이다: 기본값, **경고 없음**(우리 코드는 빈 목록을 쓰지 않으므로 빈 목록 = 옛 저장으로 본다). 둘 다 실제 읽기 경로(`SaveService.Load` → `ProgressService.Load`)로 따로 시험한다(S02, AC11).
  - 목록이 비어 있지 않은데 고쳐야 했으면 경고 `편성 복구` 한 줄(지금 복구 경고와 같은 목록).
- `version`은 1 그대로(칸 더하기만, 옛 파일은 위 규칙으로 읽힌다).
- 판정·테스트는 F15의 임시 저장 경로 계약을 그대로 쓴다(사람 저장을 건드리지 않는다).

### 7. 기존 시스템과의 관계
확장. 새 도메인 폴더 `Features/Squad/`(편성 고르기 모델·서비스·화면)를 더하고, 배낭 규칙(`BagService`의 모델 인자 함수)·출전 처리(`StageMapService.Depart`)·정산(`ProgressService.SettleRun`)·상점은 다시 쓴다. 원정대 만들기는 이미 `PartyService.CreateParty(IReadOnlyList<string>)`가 있다.

### 8. 편성에서 지도로 돌아올 때의 고른 칸 (D04)

지금 지도는 단계가 `StageMap`이 될 때마다 `StageMapPresenter`가 `StageMapService.Refresh()`를 부르고, F18의 `Refresh`는 보이는 지역 = 나타난 지역 중 가장 뒤, 고른 칸 = `StageMapMath.DefaultSelection`으로 다시 고른다(F18 기획서 C·D절, AC7·AC8). 편성 `지도로`는 이 일반 진입과 다르게 **들어가기 전 지역·칸으로 복원**한다.

- `StageMapModel`에 메모리 칸 `ReturnStageId`(저장 안 함). `SquadService.BackToMap`이 단계를 `StageMap`으로 바꾸기 **전에** 편성 중인 스테이지 id를 넣는다.
- `StageMapService.Refresh()`는 F18 규칙(칸 상태·나타난 지역 수·가장 뒤 지역·기본 칸)을 그대로 끝낸 뒤, `ReturnStageId`가 있으면: 그 칸의 지역 번호가 나타난 지역 수보다 작으면 그 지역을 보이고(`ShowRegion`) 그 칸을 고른다. 없거나 지역이 안 나타났으면 F18 기본 그대로. 어느 쪽이든 `ReturnStageId`를 비운다(한 번만 쓰임).
- 야영지 → 지도, 상점 → 지도, 장면 다시 열기 → 지도는 `ReturnStageId`가 비어 있으므로 F18 동작 그대로(F18 AC7·AC8 기대 불변).
- 확인: AC12 — 실제 `StageMapPresenter`의 단계 구독을 거쳐(단계를 `Squad` → `StageMap`으로 바꿔) 앞 지역의 칸이 복원된다.

## 데이터 스키마

| 위치 | 이름 | 필드 | 타입 | 키/기본값 | 쓰는 쪽 → 읽는 쪽 |
|---|---|---|---|---|---|
| 데이터 JSON | `Data/Character/<id>.json` | `squadRole` | string | 새 칸. bruno `근접`, lena `원거리`, mira `원거리`, bolt `회복` | 기획 → `CharacterData.SquadRole` → 편성 카드 |
| 데이터 JSON | `Data/Run/run_rules.json` | `squadMinSize`, `squadMaxSize` | int | 새 칸. 2, 4 | 기획 → `RunRulesData` → `SquadService`, 저장 복구 |
| 세이브 | `progress.json` (`SaveData`) | `lastSquadIdList` | List<string> | 새 칸. 빈 목록 = 옛 저장 → 복구가 기본값(데이터 순서 앞 상한 명) | 편성 화면 → `ProgressService` → 편성 화면·`StartRun` |

데이터 검사: 캐릭터 데이터 로드 테스트에 "모든 캐릭터의 `squadRole`이 비어 있지 않다", 규칙 로드 테스트에 "2 ≤ `squadMinSize` ≤ `squadMaxSize`"를 더한다.


## 클라 변경
- `Features/Run/Model/RunPhase.cs` — `Squad` 추가.
- `Features/Squad/Model/SquadModel.cs` (신규) — 고른 id 목록(R3 `ReadOnlyReactiveProperty`), 편성 중인 스테이지 id, 상태 글, 편성 배낭 `Bags`(4절, 공유 DI `BagModel`과 다른 인스턴스).
- `Features/Squad/Service/SquadService.cs` (신규) — `Open(stageId)`(편성 배낭을 저장에서 만들고, 고름 = 저장 편성, 단계 `Squad`. `PartyModel`·공유 `BagModel`·`CombatModel`은 건드리지 않음), `Toggle(characterId)`(3절), `CanDepart`, `Depart()`·`BackToMap()`(4절 한 스냅샷 저장 → 결과 표대로. `BackToMap`은 `StageMapModel.ReturnStageId`를 넣은 뒤 단계 `StageMap`).
- `Features/Squad/Utils/SquadRules.cs` (신규, 순수) — 고르기 토글 결과와 저장 복구 정리(데이터 순서 정렬·기본값)를 엔진 없이 시험할 수 있는 함수로.
- `Features/Squad/Presenter/SquadPresenter.cs`, `Features/Squad/View/UI_SquadView.cs`, `UI_SquadMemberCardView.cs` (신규) — 2절 화면. `UpdateUI(...)` 하나.
- `Features/Bag/Model/BagContext.cs` (신규), `Features/Bag/Presenter/BagPresenter.cs`, `Features/Bag/Service/BagPreviewService.cs` — 4절 배낭 대상 묶음(D03-R1): 집기·놓기·설명·미리보기가 묶음의 모델·대원 id·레벨·조작 가능 여부·장착 목록만 읽는다. V3와 편성 둘에 쓴다. 규칙 코드는 그대로.
- `Features/Bag/Service/BagService.cs` — `CanChange`: 단계 `Squad`면 참(4절). `CanEdit`(공유 모델 `Drop`/`Apply`)은 그대로 Prep·Shop만.
- `Features/Shop/Service/ShopService.cs` — 5절 D01: `Owned`·전설 제외를 출전 대원 배낭 + 빠진 대원 저장 배낭으로, 빠진 대원 소유 종류 구매 = 저장 스냅샷에서 그 아이템 레벨업. `Features/Shop/Presenter/ShopPresenter.cs` — `LevelUp` 결과 글에 주인 이름.
- `Features/Field/Presenter/WorldPresenter.cs` — 4절 월드·전투 상태 읽기 계약(원정대 수 밖의 대원 뷰 숨김, 번호가 `MemberStateList`·`MemberList` 길이 안일 때만 읽기, `Squad`·`StageMap`에서 대원 뷰 안 그림).
- `Features/StageMap/Model/StageMapModel.cs`, `Service/StageMapService.cs` — 8절 `ReturnStageId`와 `Refresh` 끝의 복원.
- `Features/StageMap/Presenter/StageMapPresenter.cs` — 지도 `출전` 버튼 → `SquadService.Open(선택 id)`. `StageMapService.Depart()`는 그대로 두고 편성의 출전이 부른다.
- `Features/Run/Service/RunService.cs` — `StartRun` 허용 단계에 `Squad` 추가, `CreateParty(저장 편성)`으로.
- `Features/Progress/Data/SaveData.cs`, `Utils/SaveRepairUtils.cs`, `Service/ProgressService.cs` — 6절 칸·복구, `SetSquad(편성 배낭, 데이터 순서 id, 고른 id)`(4절 한 스냅샷), 빠진 대원 아이템 레벨업을 스냅샷에 적용하는 함수(5절).
- `Features/Party/Data/CharacterData.cs`, `Features/Run/Data/RunRulesData.cs` — 새 데이터 칸.
- `UI/ScreenPresenter.cs` — `Squad` 단계에서 편성 화면만 보이기. 단계별 화면 루트 목록(야영지·전투 HUD·지도·상점·구역 맵·정비·결과·편성)을 읽기 전용으로 내보낸다(`ScreenRoots`, D05-R1).
- `App/GameSceneLifetimeScope.cs` — Squad 등록 줄(`UI_SquadView` 장면 참조 포함).
- `Editor/MainSceneSquadMigration.cs` (신규, D05) — `MainSceneBuilder.Build`는 `Main.unity`가 있으면 아무것도 쓰지 않으므로(첫 생성 전용, 그대로 둔다), 기존 `MainSceneStageMapMigration` 방식으로 **이미 있는 `Main.unity`**에 편성 화면(`UI_SquadView`, 카드 4, 배낭 4, 정보 판넬, 버튼)과 `GameSceneLifetimeScope`의 직렬화 참조를 더한다. 다시 실행해도 하나만 남는다(있으면 참조만 맞추고 새로 만들지 않음). 메뉴 `DeadSurvivor/Squad/Apply squad screen`. F18의 지도 장면 이행(커밋 `b9ddfb4e`) 뒤에 한 번 실행하고 장면을 저장한다. 장면에 쓰는 것은 이 이행 하나뿐이다.
- `App/PlayableProbe*.cs` — `Screen == "Squad"`, `SquadSelectedIds`(쉼표 문자열), `SquadCardCount`, `TapSquadCard(id)`, `IsSquadBagBenched(id)`(그 대원 배낭이 `대기` 표시로 어둡다), `SquadStatusText`, `CanPressSquadDepart`, `PressSquadDepart()`, `PressSquadToMap()`, `SquadStageLabel`, `SquadEnemiesText`, `IsSquadInsideSafeArea`, `SquadElementsOverlap`, `MemberCount`(원정대 수), `VisibleMemberCardCount`(HUD), `ActiveScreenRoots`(`ScreenPresenter.ScreenRoots` 중 `activeInHierarchy`인 루트의 단계 이름을 `RunPhase` 순서로 쉼표로 이은 글 — `Screen`은 `RunModel.Phase` 글이라 화면 두 개가 함께 켜져도 참이 되므로 따로 둔다, D05-R1). `PressDepart()`는 지도 → 편성 → `PressSquadDepart()`. `PressToLobby`의 단계 처리에 `case RunPhase.Squad: PressSquadToMap(); break;`(D06). `ArmBagSnapshot`·`BagMatchesArmedSnapshot`은 대원 번호가 아니라 **캐릭터 id별** 기대 배낭으로 비교한다(원정대 대원의 `CharacterId`로 찾음, S01).
- `App/PlayableNavigationPlan.cs` — `Squad`에서 야영지로: `[Squad, StageMap]`.
- `tools/playable/route.json` — 아래 표.
- 데이터: `Data/Character/*.json` 4개, `Data/Run/run_rules.json`.

### 판정 경로 변경 (`tools/playable/route.json`)

| 단계 | 지금 | 바꿈 |
|---|---|---|
| `G2-squad` (새, `G2` 앞) | — | `do: UseRunSettings(101, 1f); TapStageMapSlot("stage_1_1"); PressStageMapDepart();` → `wait: Screen == "Squad"` → `expect: SquadStageLabel == "1-1" && SquadEnemiesText == "적 " + <지도 정보와 같은 이름> && SquadCardCount == 4 && SquadSelectedIds == "bruno,lena,mira,bolt" && CanPressSquadDepart && !IsSquadBagBenched("mira")`, `capture: all`, `per_size: { do: RefreshLayout(); expect: IsSquadInsideSafeArea && !SquadElementsOverlap }` |
| `G2-squad-bench` (새, D07) | — | `do: TapSquadCard("mira");` → `expect: SquadSelectedIds == "bruno,lena,bolt" && IsSquadBagBenched("mira") && !IsSquadBagBenched("bruno") && SquadStatusText == "편성 3/4" && CanPressSquadDepart`, `capture: all`(빠진 대원 배낭이 구분되는 캡처 — AC20) |
| `G2-squad-lobby` (새, D06) | — | `do: TapSquadCard("mira"); PressToLobby();` → `wait: Screen == "Lobby"` → `expect: PlayableProbe.IsTempSave` |
| `G2-squad-again` (새) | — | `do: PressLobbyToMap(); TapStageMapSlot("stage_1_1"); PressStageMapDepart();` → `wait: Screen == "Squad"` → `expect: SquadSelectedIds == "bruno,lena,mira,bolt"`(떠날 때 저장된 4명) |
| `G2` | `do`에서 `TapStageMapSlot`·`PressStageMapDepart` | `do: ArmSceneLoadCount(); PressSquadDepart(); ArmCommandTargetFreeze(0);` — `wait`는 그대로(생존 4명 포함) |
| `G7` | `TapStageMapSlot("stage_1_1"); PressStageMapDepart();` | 뒤에 `PressSquadDepart();`를 붙인다. `wait`·`expect`(배낭 아이템 남음 — S01의 캐릭터 id별 비교) 그대로 |
| G3·G5·G6, F18 단계 | — | 그대로(`G5-depart`의 `PressDepart()`가 편성을 지난다) |
| 화면 첫 진입 단계(`G1`, `G2-map`, `G2-squad`, `G2`, `G3-map`, G3의 정비를 여는 단계, `G4`, `G5-shop`, `G6`) | — | `expect` 끝에 `&& PlayableProbe.ActiveScreenRoots == PlayableProbe.Screen` 더함(AC14, D05-R1). 기존 조건은 그대로 |

판정은 4명 편성으로 끝까지 돈다. 2명 편성 한 판은 EditMode(AC7~AC9)로 본다.

## 서버 변경과 API 계약
없음 — 기기 안 저장만 쓴다(CLAUDE.md "서버 없음").

## 수용 기준

| 번호 | 기준 (확인할 수 있는 문장) | 확인 방법 | 확인 절차 |
|---|---|---|---|
| AC1 | 지도에서 열린 칸을 고르고 `출전`을 누르면 전투가 시작되지 않고 단계가 `Squad`가 되며, 편성 화면이 고른 칸의 스테이지 이름·적 이름(지도 정보와 같은 글)을 보인다. 장면에 올라온 스테이지와 다른 칸을 골라도 그 칸의 데이터로 보인다. 이때 `PartyModel`·공유 `BagModel`·`CombatModel`은 바뀌지 않는다 | 자동 테스트 | EditMode `SquadServiceTests.MapDepartOpensSquadWithStageInfo`(`RunCount` 0, 다시 열기 0, 원정대·공유 배낭 개수 그대로) + 시험용 스테이지 두 개로 `SquadPresenterTests.ShowsSelectedStageNotLoadedStage` |
| AC2 | 편성 화면의 처음 고름은 저장된 편성이다. 저장이 없으면 네 명 전원(데이터 순서) | 자동 테스트 | `SquadServiceTests.OpenUsesSavedSquad` |
| AC3 | 고르기 경계: 4명에서 하나 빼면 3명, 2명에서 빼기는 거절(고름 그대로, 상태 글 `최소 2명`), 상한에서 더하기는 거절(`최대 4명`). `출전`은 2~4명일 때만 눌린다 | 자동 테스트 | `SquadRulesTests`(케이스: 4→3, 3→2, 2→거절, 2→3 더하기, 상한 더하기 거절, 하한 미만 목록에서 `CanDepart` false) |
| AC4 | 원정대 순서는 고른 순서가 아니라 캐릭터 데이터 순서다(볼트 → 브루노 순으로 골라도 원정대 [bruno, bolt]) | 자동 테스트 | `SquadRulesTests.OrderFollowsCharacterData` |
| AC5 | 카드마다 역할이 데이터에서 나온다: 브루노 `근접`, 레나 `원거리`, 미라 `원거리`, 볼트 `회복`. 모든 캐릭터 데이터에 `squadRole`이 있다 | 자동 테스트 | `DataLoadTests`에 `squadRole` 칸 검사, `SquadPresenterTests.CardShowsRoleLevelAndCheck` |
| AC6 | 편성 화면 배낭 정비는 V3와 같은 규칙이다(같은 배낭 다른 칸, 빠진 대원 포함 다른 대원 빈칸, 겹침은 같은 실패 이유로 거절). 옮기는 동안 저장 쓰기는 0회이고, 떠날 때 배낭·편성이 한 번에 저장된다 | 자동 테스트 | `SquadServiceTests.BagMoveIsMemoryOnlyUntilLeave`(가짜 `ISaveFileSystem`의 쓰기 수: 첫 이동 뒤 0, `지도로` 뒤 1, 다시 불러온 저장에 옮긴 자리와 편성), `SquadServiceTests.OverlapRejectedLikePrep` |
| AC6b | 편성 화면에서 Presenter 입력으로 빠진 대원(미라)의 아이템을 집으면 예외 없이 집히고 설명(추가 효과 상태 포함)이 보이며, 브루노 배낭 빈칸을 탭하면 미리보기 칸·능력치 줄이 편성 배낭 기준으로 나오고, 같은 칸을 다시 탭하면 아이템이 `SquadModel.Bags`의 브루노 배낭으로 옮겨진다. 그동안 공유 `BagModel`·`PartyModel`은 바뀌지 않고 저장 쓰기는 0회다. V3에서 같은 입력의 결과·글은 지금과 같다 | 자동 테스트 | `SquadPresenterTests.BenchedItemPickPreviewApplyWithoutWrite`(장면 `UI_SquadView`·실제 `BagPresenter` 입력 `OnItemPressed` → `OnTargetTapped` ×2, 가짜 `ISaveFileSystem` 쓰기 수 0, `LogAssert.NoUnexpectedReceived`), 기존 `BagPreviewTests`·`BagServiceTests` 통과 |
| AC7 | 2명(브루노·볼트) 편성으로 출전하면 원정대·배낭이 2개, 각 배낭은 그 대원의 저장 배낭, 생존 수 2, 전투 HUD 대원 카드는 2장만 보이고, 구역 사이 정비(V3)도 배낭 2개만 보인다 | 자동 테스트 | `SquadRunTests.TwoHeroRunBuildsTwoMembersAndBags`(`StartRun` 뒤 `PartyModel`·`BagModel`·`AliveCount`, `BattleHudPresenter`·`BagPresenter`로 보이는 칸 수) |
| AC8 | 2명 편성으로 이긴 정산: 출전한 두 명만 경험치를 받고 빠진 두 명의 레벨·경험치는 그대로다. 상점 대원 탭은 2개이고 진열에는 공용 보조품만 나온다. 빠진 대원(미라)이 가진 종류를 사면 진열에 그대로 나왔던 그 칸이 `LevelUp`으로 처리되어, 저장 → 다시 불러오기 뒤 그 종류가 네 배낭 통틀어 하나이고 미라 배낭 안에서 레벨이 올라 있다. 빠진 대원이 전설로 가진 종류는 진열에 나오지 않는다 | 자동 테스트 | `SquadRunTests.BenchedHeroesKeepLevelAfterWin`, `SquadRunTests.ShopTabsAndRolesFollowSquad`, `SquadRunTests.BuyKindOwnedByBenchedHeroLevelsItUpAfterReload`(`SaveService.Load` 실제 읽기 경로), `SquadRunTests.BenchedLegendaryExcludedFromShelf` |
| AC9 | 원정대 수가 바뀌어도 프레임 처리에서 예외가 없다: (a) 편성 화면(`Squad`) 프레임, (b) 2명 판 → 지도 → 편성 → 4명 판의 첫 프레임들, (c) 4명 판 → 2명 판의 첫 프레임들에서 `WorldPresenter.LateTick`이 예외 없이 돌고, 원정대 수 밖의 대원 뷰는 숨겨진다. 2명 편성으로 모두 쓰러지면 패배다 | 자동 테스트 | `SquadRunTests.WorldFramesSurviveSquadSizeChanges`(장면의 `WorldPresenter`로 각 경우 `LateTick` 여러 번, `LogAssert.NoUnexpectedReceived`, 보이는 대원 뷰 수), `SquadRunTests.TwoHeroWipeIsDefeat` |
| AC10 | 편성 저장 결과별 동작: `Saved`면 진행, `SaveFailed`면 편성 화면에 남고 편성 배낭·고름이 그대로, `ReloadedExisting`이면 편성 화면에 남고 편성 배낭·고름을 복원된 진행에서 다시 만들어, 다음 저장이 복원된 배낭(옛 편성 배낭이 아님)을 쓴다. 다른 스테이지로 출전할 때는 장면 다시 열기 전에 저장이 끝나 있고 다시 연 장면의 첫 판이 저장된 편성으로 시작한다 | 자동 테스트 | `SquadServiceTests.SaveResultBranches`(가짜 파일 시스템으로 세 결과, 복구 뒤 다시 누른 저장의 내용이 디스크 원본 배낭과 같음), `SquadServiceTests.DepartToOtherStageSavesSquadBeforeReload` + 새 `TestRunContext`로 `StartRun` → 원정대 = 저장 편성 |
| AC11 | 저장 복구: 알 수 없는 id·중복은 빠지고 데이터 순서로 정렬된다. 남은 수가 2 미만이거나 4 초과면 기본값(전원)으로, 경고 `편성 복구` 한 줄. 칸 없는 옛 파일과 `"lastSquadIdList":[]` 파일은 둘 다 기본값이고 경고가 없다 | 자동 테스트 | `SaveRepairTests.SquadRepair`(케이스: `[x, bruno]` → 기본값+경고, `[bolt, bolt, lena]` → `[lena, bolt]`+경고, `[bolt, bruno]` → `[bruno, bolt]` 경고 없음), `SaveRepairTests.MissingAndEmptySquadFieldLoadAsDefault`(두 파일을 `SaveService.Load` 실제 읽기 경로로 각각) |
| AC12 | 편성 화면 `지도로`는 지도로 돌아가 편성에 들어갈 때의 지역·칸을 고른 채 보이고(앞 지역의 칸이어도), 전투가 시작되지 않는다. 야영지·상점에서 지도로 올 때는 F18 기본(가장 뒤 지역·기본 칸) 그대로다 | 자동 테스트 | `SquadServiceTests.BackToMapRestoresRegionAndSlot`(가짜 저장소 지역 2곳, 1지역 칸에서 편성 → 실제 `StageMapPresenter` 단계 구독을 거쳐 `Squad` → `StageMap` → 보이는 지역 1·고른 칸 그대로), 같은 테스트에서 이어서 `Lobby` → `StageMap` → 가장 뒤 지역 |
| AC13 | 판정용 야영지 복귀가 편성 화면에서도 된다(`PressToLobby`가 `Squad` → 지도 → 야영지) | 플레이 | 판정 경로 `G2-squad-lobby` 통과 + `PlayableNavigationPlan` EditMode 케이스 1개 |
| AC14 | 장면 이행: 지금 `Main.unity`에 이행을 실행하면 편성 화면이 하나 생기고 `GameSceneLifetimeScope`가 `UI_SquadView`를 해석한다. 이행을 두 번 실행해도 편성 화면은 하나다. 다시 연 장면에서 단계마다 켜진 화면 루트가 그 단계의 루트 **한 개뿐**이다(`ActiveScreenRoots == Screen` — 지도·편성이 함께 켜지면 실패) | 에디터 + 플레이 | 이행 메뉴 2회 실행 → 장면 저장·다시 열기 → 에디터 명령으로 `UI_SquadView` 수 1, `GameSceneLifetimeScope` 해석 확인. 판정 경로에서 각 화면에 처음 들어가는 단계(`G1` 야영지, `G2-map` 지도, `G2-squad` 편성, `G2` 전투, `G3-map` 구역 맵, G3의 정비를 여는 단계, `G4` 결과, `G5-shop` 상점, `G6` 지도 복귀)의 `expect` 끝에 `&& PlayableProbe.ActiveScreenRoots == PlayableProbe.Screen`을 더해 통과 |
| AC15 | 판정 경로 G2까지 통과(지도 → 편성 → 한 명 빼고 캡처 → 다시 넣기 → 야영지 → 다시 편성 → 출전, 4명 편성, 생존 4명) | 플레이 | `python3 -B ./tools/playable.py` — `G2-squad`~`G2` 통과 |
| AC16 | 판정 경로 G3까지 통과(편성을 지난 판에서 구역 사이 정비의 배낭 옮기기) | 플레이 | `python3 -B ./tools/playable.py` — `G3` 계열 통과 |
| AC17 | 판정 경로 G5까지 통과(`PressDepart()`가 편성을 지나 시험 스테이지 출전 → 승리·상점) | 플레이 | `python3 -B ./tools/playable.py` — `G5` 계열 통과 |
| AC18 | 판정 경로 G7까지 통과(다시 출전이 편성을 지나고 배낭 아이템이 캐릭터 id별로 남음), F18 단계 포함 전체 PASS. 사람 저장은 건드리지 않는다(G1 `IsTempSave`) | 플레이 | `python3 -B ./tools/playable.py` — 전체 PASS |
| AC19 | 노치 기기에서 편성 화면의 가장자리 UI(스테이지 정보, 버튼)가 가려지지 않고, 9:19.5·9:21·3:4 화면에서 카드·배낭·버튼이 잘리거나 겹치지 않는다 | 플레이 | 판정 경로 `G2-squad`의 `per_size`(1920×1080, 2340×1080, 2520×1080, 2048×1536) `IsSquadInsideSafeArea && !SquadElementsOverlap` + 크기별 캡처 |
| AC20 | 편성 화면에서 적을 보고 대원을 고르는 흐름이 한눈에 읽힌다(고른 대원·역할·빠진 대원 배낭의 `대기` 표시가 구분된다) | 사람 | `G2-squad`(4명)·`G2-squad-bench`(3명, 미라 대기) 캡처를 사용자가 본다 |

### 기존 테스트
기대가 바뀌는 기존 테스트 없음(경로 파일 두 단계 제외) — 대조한 것:
- `StageMapServiceTests.DepartBranches`·`ReloadFailureRestoresSelection`·`ArbitraryRegionSizeReadinessAndDefaultSelection`(`StageMapTests.cs`), F18의 `ShownRegionAndDefaultSelection`·`RegionPaging`: `StageMapService.Depart()`의 동작은 그대로이고 편성의 출전이 그것을 부른다. `Refresh`의 F18 규칙도 그대로이며 `ReturnStageId`가 비어 있을 때(이 테스트들 전부) 끝 기대(다시 열기 횟수·`RunCount`·단계·`StageSelection`·보이는 지역·고른 칸) 그대로. `StartRun` 허용 단계에 `Squad`를 **더할** 뿐 `StageMap`을 빼지 않는다.
- `StageMapScreenTests`: 지도 출전 버튼의 글자·눌림만 본다 — 그대로. 버튼을 눌러 전투를 기대하는 테스트는 없다(grep `Depart.onClick` 0건). **`StageMapPresenter` 생성자를 직접 부르는 줄(115·182줄 부근)은 생성자에 `SquadService`가 더해지면 인자만 더한다(준비 코드 이행, 끝 기대 변경 아님 — S03).**
- `StartRun`을 부르는 테스트(`RunServiceTests`, `PartyServiceTests`, `CombatWaveTests`, `CommandServiceTests`, `ZoneMapServiceTests`, `BossPatternTests`, `CombatDeterminismTests`, `MonsterBehaviorTests`, `PlaceholderCombatTests`): 저장 없음 → 편성 기본값 = 4명 전원이라 원정대 4명·생존 4 기대 그대로.
- `ShopProgressTests`의 저장 스냅샷 비교(291·573·616줄): 앞뒤 같은 `SaveData` 비교라 칸이 더해져도 같음. 698줄 옛 저장 파일 테스트는 기본값, 기존 칸 기대 그대로. 상점 소유 판정 확장(D01)은 원정대가 4명 전원일 때(기존 테스트 전부) 빠진 대원이 없어 결과가 같다.
- `BagServiceTests`·`BagPreviewTests`: `Drop`/`Apply`/`CanEdit`은 그대로, `CanChange`는 `Squad` 단계에서만 달라짐 — 기존 테스트는 그 단계를 쓰지 않는다.
- 판정 경로 파일 6개(`f1-flows` 등)는 `PressDepart()`만 쓰므로 그대로.
- **F18과 겹치는 파일(S03)**: `StageMapPresenter.cs`, `StageMapService.cs`, `StageMapModel.cs`, `ProgressService.cs`, `PlayableProbe.StageMap.cs`, `tools/playable/route.json`, `Main.unity`, `StageMapScreenTests.cs`. F18은 커밋 `b9ddfb4e`로 들어왔고 이 기획서는 그 코드를 기준으로 썼다. **구현 단계는 시작할 때 지금 코드로 `grep -rln "Depart()\|StartRun(\|PressStageMapDepart\|RunPhase.StageMap\|CreateParty\|new StageMapPresenter\|ShowRegion\|DefaultSelection" Assets/Game/Tests tools/playable Assets/Game/02.Scripts`를 다시 돌려, 위에 없는데 끝 기대가 달라지는 테스트·경로가 나오면 멈추고 보고한다.** F17이 같은 시기에 데이터를 더하므로 스테이지 개수·id에 기대는 테스트를 새로 쓰지 않는다.

기대 변경 허용(이 목록에 있는 것만 구현 단계가 기대값을 고칠 수 있다):

| 테스트 | 지금 기대(끝 상태·값) | 새 기대 | 이유(기획서 절) |
|---|---|---|---|
| `tools/playable/route.json` `G2` | `do`에서 지도 칸 탭 + 지도 출전 → 바로 전투 | 편성 단계(`G2-squad`~`G2-squad-again`)를 지난 뒤 `PressSquadDepart()`로 전투. `wait` 그대로 | 판정 경로 변경 표, 게임 기획서 8절 G2 |
| `tools/playable/route.json` `G7` | 지도 출전 → 바로 전투 | 지도 출전 → `PressSquadDepart()` → 전투. `wait`·`expect` 그대로 | 판정 경로 변경 표 |

## 열린 질문
- 없음(작은 갈림길은 핸드오프 `claims`에 inferred로 적었다).

## L2 소비처·어셈블리 계약 (L2에서만)

게임 코드는 한 어셈블리(`Game`)다(F15 표와 같음). 장면 이행은 `Game.Editor`. 순수 함수(`SquadRules`)도 `Game` 안 `Utils/` — `GameLogger`를 부르지 않고 결과(거절 이유)를 돌려준다.

| 파일·줄(기존/신규) | 현재 계약 | 변경 후 계약 | 소속 asmdef/모듈 | 허용 참조 → 호출할 로거·DI·서비스 | 경계에서 할 일·반례 |
|---|---|---|---|---|---|
| `Features/Run/Service/RunService.cs:60-76`(`StartRun`) | 단계 `Lobby`·`StageMap`만, `CreateParty()` 전원 | 허용 단계에 `Squad`, `CreateParty(저장 편성)` | Game | Run → Progress(읽기), Party | 저장 편성이 복구를 지난 값인지(빈 목록이면 원정대 0명 — 반례 테스트) |
| `Features/Run/Service/RunService.cs:272-291`(`LeaveRun`) | 지도로 갈 때 원정대·공유 배낭 비움 | 그대로. 편성은 이 상태 위에서 열린다 | Game | — | 편성 중 `PartyModel` 0명(AC1, AC9 a) |
| `Features/StageMap/Service/StageMapService.cs`(`Depart`, F18 뒤) | 같은 스테이지 → `StartRun`, 다르면 `StageSelection.Request` + 다시 열기 | 그대로. 부르는 쪽이 편성 `출전`(저장 `Saved` 뒤) | Game | Squad → StageMap(한 방향) | 저장이 끝나기 전에 다시 열기가 일어나지 않는가(AC10) |
| `Features/StageMap/Service/StageMapService.cs`(`Refresh`·`ShowRegion`, F18 뒤), `Model/StageMapModel.cs` | 들어올 때마다 가장 뒤 지역·기본 칸 | 끝에 `ReturnStageId` 복원 1회(8절) | Game | Squad → StageMapModel(쓰기는 `ReturnStageId`만) | 안 나타난 지역의 칸, 비어 있는 경우 F18 그대로(AC12) |
| `Features/StageMap/Presenter/StageMapPresenter.cs`(출전 구독, 단계 구독) | 출전 → `_service.Depart()`, `StageMap` 단계마다 `Refresh` | 출전 → `SquadService.Open(선택 id)`. 단계 구독 그대로 | Game | StageMap Presenter → Squad Service | `SquadService`가 `StageMapPresenter`를 참조하지 않는다(순환 금지) |
| `Features/Bag/Service/BagService.cs:60-80`(`Drop`/`Apply`) | Prep은 메모리, 그 밖 단계는 즉시 저장 | 그대로. 편성은 부르지 않는다 | Game | — | 편성 첫 이동 뒤 저장 쓰기 0회(AC6) |
| `Features/Bag/Service/BagService.cs:88-140`(`TryDrop`/`TryApply`/`CanPlace`), `:144`(`CanChange`) | 모델 인자, `CanChange` = Shop 또는 살아 있는 대원(`PartyModel` 번호로 읽음) | 편성 배낭 사본에 그대로 씀. `CanChange`는 `Squad`면 참 | Game | Squad → BagService | 편성 중 `PartyModel` 0명에서 번호로 읽지 않는가 |
| `Features/Bag/Presenter/BagPresenter.cs:106-127`(`OnItemPressed`), `:482-489`(`GetBonusStateText`), `Features/Bag/Service/BagPreviewService.cs:34-60,102-116`(`Preview`·`CalculateSheet`) | 공유 `BagModel`·`PartyModel`·`UI_PrepView` 고정 | 배낭 대상 묶음(`BagContext`: 모델, 대원 id·레벨, 조작 가능 여부, 장착 목록, 칸 뷰, 정보 판넬, 적용 함수)만 읽음. V3·편성 둘 | Game | Bag Presenter·Preview → `BagContext`. 묶음은 Squad·Run이 만들어 넘김(Bag이 Squad를 참조하지 않음) | 편성 중 `PartyModel` 0명에서 집기·설명·미리보기(AC6b), V3 기대 불변 |
| `Features/Shop/Service/ShopService.cs:37-38,84-96,124-140`(`Open`·`Owned`·`TryBuy`) | 소유·전설 = 공유 `BagModel`(출전 대원)만 | 출전 대원 배낭 + 빠진 대원 저장 배낭. 빠진 대원 소유 = 저장 스냅샷에서 레벨업 | Game | Shop → Progress(읽기, 스냅샷 쓰기는 `ProgressService`로만) | 구매 → 다시 불러오기에서 종류 1개·레벨 오름(AC8) |
| `Features/Field/Presenter/WorldPresenter.cs`(`LateTick` → `UpdateMemberViews`, 비전투 프레임의 `MemberStateList[i]`) | 대원 뷰 번호로 전투 상태를 읽음 | 번호가 두 목록 길이 안일 때만, 원정대 밖 뷰 숨김, `Squad`·`StageMap`에서 안 그림 | Game | — | 2명↔4명 전환 프레임(AC9) |
| `Features/Progress/Data/SaveData.cs`, `Utils/SaveRepairUtils.cs:8-15` | 칸: 지갑·Uid·영웅·깬 스테이지, `version = 1` | `lastSquadIdList` 추가·복구(6절), `version` 1 | Game | Progress 안, 규칙 값은 `RunRulesData` | 옛 파일·빈 목록·알 수 없는 id·중복·하한 미만(AC11) |
| `Features/Progress/Service/ProgressService.cs:36-62`(`Commit`·`SetBags`) | 원정대 대원 배낭만 스냅샷에, `ReloadedExisting`이면 복원 | 그대로 + `SetSquad`(네 대원 배낭·`nextUid`·편성 한 스냅샷), 빠진 대원 아이템 레벨업 적용 | Game | Progress | 복원 뒤 편성 배낭을 다시 만들어 덮어쓰지 않는가(AC10) |
| `Features/Progress/Service/ProgressService.cs:66-90`(`SettleRun`) | 원정대 대원만 경험치 | 그대로 | Game | — | 빠진 대원 레벨·경험치 그대로(AC8) |
| `App/PlayableProbe.cs:727-732`(`PressDepart`), `:1286-1299`(`PressToLobby`), `App/PlayableProbe.StageMap.cs:41-60`(`ArmBagSnapshot`·`BagMatchesArmedSnapshot`) | 지도 출전이 끝, 단계 처리에 `Squad` 없음, 대원 번호로 비교 | 끝에 `PressSquadDepart()`, `Squad → PressSquadToMap()`, 캐릭터 id별 비교 | Game(에디터 전용 진입점) | — | 다른 경로 파일 6개 그대로 통과, 편성에서 야영지 복귀(AC13) |
| `UI/ScreenPresenter.cs:38-47`(`OnPhaseChanged`), `App/PlayableProbe.cs:31-37`(`Screen`) | 단계마다 루트 켜고 끔, `Screen` = `RunModel.Phase` 글 | 편성 루트 추가, `ScreenRoots` 읽기 전용 노출, 새 `ActiveScreenRoots` | Game | Probe → ScreenPresenter(읽기) | 화면 두 개가 함께 켜진 장면에서 실패(AC14) |
| `App/PlayableNavigationPlan.cs:6-15` | `Squad` 없음(예외) | `Squad → [Squad, StageMap]` | Game | — | AC13 |
| 신규 `Editor/MainSceneSquadMigration.cs` | `MainSceneBuilder`는 장면이 있으면 아무것도 안 씀 | 기존 장면에 편성 화면·직렬화 참조 더함, 다시 실행 가능 | Game.Editor | Editor → Game | 두 번 실행해도 1개(AC14) |
| 신규 `Features/Squad/*` | — | 2~4절 | Game | Squad → StageMap(Service·Model)·Bag·Progress·Party(읽기 없음)·MonsterRepository(이름). 역방향 참조 없음 | VContainer 등록이 `StageMapPresenter ↔ SquadService` 순환을 만들지 않는가 |
