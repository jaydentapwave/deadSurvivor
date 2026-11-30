# F19 원정대 편성 기획서

- 상태: 초안 (2026-11-30, 디렉터 게임 단위 진행 — 승인 대기)
- 서버 필요: 아니오
- 관련 문서: 게임 기획서 `docs/game/gdd.md` v4 — 7절 F19(S8, V8), 1절 P3, 2절 L4, 4절 S5·S11·S16, 6절 V6·V8·V3·V2, 8절 G2(지도 → 편성 → 출전)·G3·G5·G7, 11절 A1·A3(이 기능으로 없어짐)·A14. 앞 기능 기획서 `docs/features/f16-map/plan.md`(지도 → 출전), `f15-shop/plan.md`(배낭 저장·상점 대원 탭·임시 저장 경로), `f14-stage/plan.md`(V3 정비), `f12-command/plan.md`(하단 대원 카드)
- 판정 명령: `python3 -B ./tools/playable.py` (경로 `tools/playable/route.json`)
- 작업 규모: **L2** — 세이브 형식에 칸을 더하고(`lastSquadIdList`), 원정대(`PartyModel`)가 "언제나 4명 전원"에서 "편성한 2~4명"으로 바뀐다(상태 소유권 변경). `.ai/rules/work-levels.md` 표 L2 "세이브 형식 변경". 구현 전 `design-reviewer` 1회. 마감 리뷰에 `algorithm-tester` 포함(편성 인원 경계·저장 복구 규칙 = 상태 전이·경계값).

## 목표
지도에서 스테이지를 고른 뒤 바로 싸우지 않고, 나오는 적을 보고 대원 2~4명을 골라 배낭을 정비한 뒤 출전한다(P3 "상대할 적을 보고 2~4명을 고르고"). 출전하지 않은 대원은 배낭·레벨이 그대로 남는다.

## 참고 분석 요약
참고 분석 문서 없음. 근거는 게임 기획서 v4(사용자 컨셉 PPT 11-30판을 옮긴 것)뿐이다.

## 적용안

### 1. 흐름 (바뀌는 곳만)

| 지금 | F19 뒤 |
|---|---|
| V6 지도 `출전`/`다시 하기` → 바로 전투(같은 스테이지) 또는 장면 다시 열기(다른 스테이지) | V6 지도 `출전`/`다시 하기` → **V8 편성**(장면 그대로, 새 단계 `RunPhase.Squad`) |
| — | V8 `출전` → 배낭·편성 저장 → 지금의 출전 처리(`StageMapService.Depart()` 그대로: 같은 스테이지면 바로 `StartRun`, 다르면 다시 열기) |
| — | V8 `지도로` → 배낭·편성 저장 → V6(고른 칸 그대로) |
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
| 아래: 배낭 4개 | 네 대원의 4×4 배낭(V3와 같은 배낭 칸·아이템 정보 판넬). 빠진 대원의 배낭은 어둡게 칠하되 옮기기는 된다 |
| 버튼 | `출전`(인원이 2~4명일 때만 눌림), `지도로`. 상태 글 `편성 N/4` |

- 스테이지 정보는 고른 칸의 스테이지 데이터(`StageRepository.Get(id)`)에서 읽는다. 지금 장면에 올라온 스테이지(`StageData` 주입)가 아니다. 스테이지 개수·id를 코드에 쓰지 않는다(F17이 1-2~1-10을 더한다).
- 역할 표시는 캐릭터 데이터의 새 칸 `squadRole`에서 읽는다(전사 `근접`, 궁수 `원거리`, 마법사 `원거리`, 사제 `회복`). 코드에 직업 이름 → 역할 표를 두지 않는다.

### 3. 고르기 규칙

- 인원 하한·상한은 데이터(`run_rules.json`의 `squadMinSize = 2`, `squadMaxSize = 4`). 상한은 `min(squadMaxSize, 대원 수)`.
- 고르지 않은 카드를 탭: 인원 < 상한이면 고른다. 상한이면 바뀌지 않고 상태 글 `최대 N명`.
- 고른 카드를 탭: 인원 > 하한이면 뺀다. 하한이면 바뀌지 않고 상태 글 `최소 N명`.
- `출전` 눌림 = 하한 ≤ 인원 ≤ 상한. (규칙상 하한 아래로 못 내려가지만, 저장 복구 실패에 대비해 버튼도 같은 조건으로 본다.)
- 원정대 순서(대원 번호, 하단 카드·배낭·상점 탭 순서)는 고른 순서가 아니라 **캐릭터 데이터 순서**다. 예: 사제·전사 순으로 골라도 원정대는 [브루노, 볼트].
- 편성 화면에 들어올 때 고름 = 저장된 `lastSquadIdList`(4절 복구를 지난 값).

### 4. 편성 화면의 배낭 정비

- 지금 정비(V3)의 규칙을 그대로 쓴다: `BagService.Drop`/`Apply`(같은 배낭 다른 칸, 다른 대원의 빈칸, 회전, 탭 두 번 확정, 실패 이유). 새 배낭 규칙 코드를 만들지 않는다.
- 편성 화면에서 `PartyModel`·`BagModel`은 **네 대원 전원**으로 만든다(`CreateParty()` 인자 없음 + `BagService.ResetRun()` — 저장 배낭에서). 그래서 빠진 대원의 배낭에서 출전하는 대원 배낭으로 아이템을 옮길 수 있다(빠진 대원의 장비를 넘겨주기).
- `BagService.CanEdit`의 허용 단계에 `Squad`를 더한다. 편성 화면의 대원은 모두 HP 최대라 `CanChangeEquipment`는 막지 않는다.
- 저장 시점: `출전`·`지도로`를 누를 때 한 번(`ProgressService.SetBags` + `lastSquadIdList` → `ProgressService.Commit`). 저장 결과 처리(`Saved`·`ReloadedExisting`·실패)는 지금 상점 저장과 같은 방식을 그대로 따른다(새 실패 처리를 만들지 않는다).
- 편성 화면 → 출전 → `StartRun`: `CreateParty(편성 ids)` → `BagService.ResetRun()`이 저장에서 그 대원들의 배낭만 만든다(지금 코드 그대로 — 대원 번호 = 원정대 순서).

### 5. 출전하지 않은 대원

| 항목 | 규칙 | 근거 |
|---|---|---|
| 배낭·아이템 레벨 | 저장에 그대로 남는다. 판 안에서 바뀌지 않는다 | S11, `SetBags`는 원정대 대원만 쓴다(지금 코드) |
| 영웅 레벨·경험치 | 받지 않는다(그대로) | `SettleRun`은 원정대만 돈다(지금 코드). P3 "고른 대원이 싸운다" |
| 상점 대원 탭 | 출전한 대원만 보인다(탭 2~4개). 진열의 "직업마다 최소 1칸"도 출전한 대원의 직업만 | S16 "출전한 대원의 직업마다 최소 1칸", 지금 `ShopService`·`ShopPresenter`가 `PartyModel`을 읽음 |
| 전투 HUD 하단 대원 카드 | 원정대 수만큼만 보인다, 나머지 칸은 숨김 | 지금 `BattleHudPresenter`의 `hasMember` |
| 구역 사이 정비 V3 | 원정대 배낭만 보인다(대원끼리 옮기기는 원정대 안에서만) | 지금 `BagPresenter.RenderBags`의 `hasBag`, A14 |
| 야영지 V1 대원 카드 | 그대로 4장(레벨 표시) | V1 |
| 생존 수·패배 | 원정대 수 기준(2명 편성이면 2명 모두 0 HP면 패배) | R2 |

### 6. 마지막 편성 기억 (저장)

- 새 칸 `SaveData.lastSquadIdList`(문자열 목록). 쓰는 쪽: 편성 화면의 `출전`·`지도로`. 읽는 쪽: 편성 화면 시작 고름, `RunService.StartRun`.
- 복구(`SaveRepairUtils.Restore`): 알 수 없는 id·빈 값·중복을 빼고 캐릭터 데이터 순서로 정렬. 남은 수가 하한 미만이거나 상한 초과면 **기본값 = 캐릭터 데이터 순서로 앞에서 상한 명**(지금 4명 전원).
  - 옛 저장(칸 없음 → 빈 목록)은 기본값으로 채우고 경고를 남기지 않는다(정상 이행).
  - 칸이 있는데 고쳐야 했으면 경고 `편성 복구` 한 줄(지금 복구 경고와 같은 목록).
- `version`은 1 그대로(칸 더하기만, 옛 파일은 위 규칙으로 읽힌다).
- 판정·테스트는 F15의 임시 저장 경로 계약을 그대로 쓴다(사람 저장을 건드리지 않는다).

### 7. 기존 시스템과의 관계
확장. 새 도메인 폴더 `Features/Squad/`(편성 고르기 모델·서비스·화면)를 더하고, 배낭 규칙(`BagService`)·출전 처리(`StageMapService.Depart`)·정산(`ProgressService.SettleRun`)·상점은 다시 쓴다. 원정대 만들기는 이미 `PartyService.CreateParty(IReadOnlyList<string>)`가 있다.

## 데이터 스키마

| 위치 | 이름 | 필드 | 타입 | 키/기본값 | 쓰는 쪽 → 읽는 쪽 |
|---|---|---|---|---|---|
| 데이터 JSON | `Data/Character/<id>.json` | `squadRole` | string | 새 칸. bruno `근접`, lena `원거리`, mira `원거리`, bolt `회복` | 기획 → `CharacterData.SquadRole` → 편성 카드 |
| 데이터 JSON | `Data/Run/run_rules.json` | `squadMinSize`, `squadMaxSize` | int | 새 칸. 2, 4 | 기획 → `RunRulesData` → `SquadService`, 저장 복구 |
| 세이브 | `progress.json` (`SaveData`) | `lastSquadIdList` | List<string> | 새 칸. 빈 목록 = 옛 저장 → 복구가 기본값(데이터 순서 앞 상한 명) | 편성 화면 → `ProgressService` → 편성 화면·`StartRun` |

데이터 검사: 캐릭터 데이터 로드 테스트에 "모든 캐릭터의 `squadRole`이 비어 있지 않다", 규칙 로드 테스트에 "2 ≤ `squadMinSize` ≤ `squadMaxSize`"를 더한다.

## 클라 변경
- `Features/Run/Model/RunPhase.cs` — `Squad` 추가.
- `Features/Squad/Model/SquadModel.cs` (신규) — 고른 id 목록(R3 `ReadOnlyReactiveProperty`), 편성 중인 스테이지 id, 상태 글.
- `Features/Squad/Service/SquadService.cs` (신규) — `Open(stageId)`(전원 원정대·배낭 만들기, 고름 = 저장 편성, 단계 `Squad`), `Toggle(characterId)`(3절 규칙), `CanDepart`, `Depart()`(저장 → `StageMapService.Depart()`), `BackToMap()`(저장 → 단계 `StageMap`, `BagService.Clear`·`PartyService.ClearParty`).
- `Features/Squad/Utils/SquadRules.cs` (신규, 순수) — 고르기 토글 결과와 저장 복구 정리(데이터 순서 정렬·기본값)를 엔진 없이 시험할 수 있는 함수로.
- `Features/Squad/Presenter/SquadPresenter.cs`, `Features/Squad/View/UI_SquadView.cs`, `UI_SquadMemberCardView.cs` (신규) — 2절 화면. `UpdateUI(...)` 하나.
- `Features/Bag/Presenter/BagPresenter.cs` — 지금 `UI_PrepView.BagViews`에만 붙는 배낭 조작을 편성 화면 배낭에도 붙인다(단계에 따라 보이는 화면의 배낭 목록 사용). 규칙 코드는 그대로.
- `Features/Bag/Service/BagService.cs` — `CanEdit` 허용 단계에 `Squad`.
- `Features/StageMap/Presenter/StageMapPresenter.cs` — 지도 `출전` 버튼 → `SquadService.Open(선택 id)`. `StageMapService.Depart()`는 그대로 두고 편성의 출전이 부른다.
- `Features/Run/Service/RunService.cs` — `StartRun` 허용 단계에 `Squad` 추가, `CreateParty(저장 편성)`으로.
- `Features/Progress/Data/SaveData.cs`, `Utils/SaveRepairUtils.cs`, `Service/ProgressService.cs` — 6절 칸·복구·`SetSquad`(스냅샷에 편성 쓰기).
- `Features/Party/Data/CharacterData.cs`, `Features/Run/Data/RunRulesData.cs` — 새 데이터 칸.
- `UI/ScreenPresenter.cs` — `Squad` 단계에서 편성 화면만 보이기.
- `App/GameSceneLifetimeScope.cs` — Squad 등록 줄.
- `App/PlayableProbe*.cs` — `Screen == "Squad"`, `SquadSelectedIds`(쉼표 문자열), `SquadCardCount`, `TapSquadCard(id)`, `CanPressSquadDepart`, `PressSquadDepart()`, `PressSquadToMap()`, `SquadStageLabel`, `SquadEnemiesText`, `IsSquadInsideSafeArea`, `SquadElementsOverlap`, `MemberCount`(원정대 수), `VisibleMemberCardCount`(HUD), `UseSquad(params string[] ids)`(판정용: 편성 화면에서 고름을 그 목록으로 맞춤). `PressDepart()`는 지도 → 편성 → `PressSquadDepart()`.
- `App/PlayableNavigationPlan.cs` — `Squad`에서 야영지로: `[Squad, StageMap]`(편성 `지도로` → 지도 `야영지로`).
- `Editor/MainSceneBuilder.cs` — 편성 화면 오브젝트를 장면에 만든다(지금 화면들과 같은 방식).
- `tools/playable/route.json` — 8절 G2·G7 변경(아래 표).
- 데이터: `Data/Character/*.json` 4개, `Data/Run/run_rules.json`.

### 판정 경로 변경 (`tools/playable/route.json`)

| 단계 | 지금 | 바꿈 |
|---|---|---|
| `G2-squad` (새, `G2` 앞) | — | `do: UseRunSettings(101, 1f); TapStageMapSlot("stage_1_1"); PressStageMapDepart();` → `wait: Screen == "Squad"` → `expect: SquadStageLabel == "1-1" && SquadEnemiesText == "적 " + <지도 정보와 같은 이름> && SquadCardCount == 4 && SquadSelectedIds == "bruno,lena,mira,bolt" && CanPressSquadDepart`, `capture: all`, `per_size: { do: RefreshLayout(); expect: IsSquadInsideSafeArea && !SquadElementsOverlap }` |
| `G2` | `do`에서 `TapStageMapSlot`·`PressStageMapDepart` | `do: ArmSceneLoadCount(); PressSquadDepart(); ArmCommandTargetFreeze(0);` — `wait`는 그대로(생존 4명 포함) |
| `G7` | `TapStageMapSlot("stage_1_1"); PressStageMapDepart();` | 뒤에 `PressSquadDepart();`를 붙인다(편성 화면을 지나 출전). `wait`·`expect`(배낭 아이템 남음)는 그대로 |
| G3·G5·G6 | — | 그대로(`G5-depart`의 `PressDepart()`가 편성을 지난다) |

## 서버 변경과 API 계약
없음 — 기기 안 저장만 쓴다(CLAUDE.md "서버 없음").

## 수용 기준

| 번호 | 기준 (확인할 수 있는 문장) | 확인 방법 | 확인 절차 |
|---|---|---|---|
| AC1 | 지도에서 열린 칸을 고르고 `출전`을 누르면 전투가 시작되지 않고 단계가 `Squad`가 되며, 편성 화면이 고른 칸의 스테이지 이름·적 이름(지도 정보와 같은 글)을 보인다. 장면에 올라온 스테이지와 다른 칸(F17 데이터 포함)을 골라도 그 칸의 데이터로 보인다 | 자동 테스트 | EditMode `SquadServiceTests.MapDepartOpensSquadWithStageInfo`(지도 → 편성, `RunCount` 0, 다시 열기 호출 0) + 시험용 스테이지 두 개로 `SquadPresenterTests.ShowsSelectedStageNotLoadedStage` |
| AC2 | 편성 화면의 처음 고름은 저장된 편성이다. 옛 저장(칸 없음)은 네 명 전원(데이터 순서)으로 시작하고 경고가 없다 | 자동 테스트 | `SaveRepairTests.OldSaveWithoutSquadDefaultsToAllHeroes`, `SquadServiceTests.OpenUsesSavedSquad` |
| AC3 | 고르기 경계: 4명에서 하나 빼면 3명, 2명에서 빼기는 거절(고름 그대로, 상태 글 `최소 2명`), 상한에서 더하기는 거절(`최대 4명`). `출전`은 2~4명일 때만 눌린다 | 자동 테스트 | `SquadRulesTests`(케이스: 4→3, 3→2, 2→거절, 2→3 더하기, 상한 더하기 거절, 하한 미만 목록에서 `CanDepart` false) |
| AC4 | 원정대 순서는 고른 순서가 아니라 캐릭터 데이터 순서다(볼트 → 브루노 순으로 골라도 원정대 [bruno, bolt]) | 자동 테스트 | `SquadRulesTests.OrderFollowsCharacterData` |
| AC5 | 카드마다 역할이 데이터에서 나온다: 브루노 `근접`, 레나 `원거리`, 미라 `원거리`, 볼트 `회복`. 모든 캐릭터 데이터에 `squadRole`이 있다 | 자동 테스트 | `DataLoadTests`에 `squadRole` 칸 검사, `SquadPresenterTests.CardShowsRoleLevelAndCheck` |
| AC6 | 편성 화면에서 배낭 정비는 V3와 같은 규칙이다: 같은 배낭 다른 칸, 다른 대원(빠진 대원 포함)의 빈칸으로 옮기기가 되고, 겹치는 자리는 같은 실패 이유로 거절된다. 옮긴 결과는 `출전`·`지도로` 뒤 저장에 남는다 | 자동 테스트 | `SquadServiceTests.BagMoveToBenchedHeroIsSaved`, `SquadServiceTests.OverlapRejectedLikePrep`, `SquadServiceTests.BackToMapSavesBagsAndSquad` |
| AC7 | 2명(브루노·볼트) 편성으로 출전하면 원정대·배낭이 2개, 각 배낭은 그 대원의 저장 배낭, 생존 수 2, 전투 HUD 대원 카드는 2장만 보이고, 구역 사이 정비(V3)도 배낭 2개만 보인다 | 자동 테스트 | `SquadRunTests.TwoHeroRunBuildsTwoMembersAndBags`(`StartRun` 뒤 `PartyModel`·`BagModel`·`AliveCount`), HUD·V3 표시는 같은 테스트에서 `BattleHudPresenter`·`BagPresenter`로 보이는 칸 수 확인 |
| AC8 | 2명 편성으로 이긴 정산: 출전한 두 명만 경험치를 받고, 빠진 두 명의 레벨·경험치·배낭은 바이트 단위로 그대로다. 상점 대원 탭은 2개이고 진열의 직업 최소 칸은 전사·사제만 따진다 | 자동 테스트 | `SquadRunTests.BenchedHeroesUnchangedAfterWin`(정산 전후 `HeroSaveData` JSON 비교), `SquadRunTests.ShopTabsAndRolesFollowSquad` |
| AC9 | 2명 편성으로 원정대가 모두 쓰러지면 패배로 끝난다(빠진 대원은 생존 수에 들지 않음) | 자동 테스트 | `SquadRunTests.TwoHeroWipeIsDefeat` |
| AC10 | 편성은 저장되어 다시 열어도 남는다. 다른 스테이지로 출전해 장면을 다시 열면 다시 연 장면의 첫 판이 저장된 편성으로 시작한다 | 자동 테스트 | `SquadServiceTests.DepartToOtherStageSavesSquadBeforeReload`(다시 열기 호출 시점에 저장 편성이 이미 바뀜) + 새 `TestRunContext`로 `StartRun` → 원정대 = 저장 편성 |
| AC11 | 저장 복구: 알 수 없는 id·중복은 빠지고 데이터 순서로 정렬된다. 남은 수가 2 미만이거나 4 초과면 기본값(전원)으로, 경고 `편성 복구` 한 줄 | 자동 테스트 | `SaveRepairTests.SquadRepair`(케이스: `[x, bruno]` → 기본값+경고, `[bolt, bolt, lena]` → `[lena, bolt]`+경고, `[bolt, bruno]` → `[bruno, bolt]` 경고 없음) |
| AC12 | 편성 화면 `지도로`는 지도로 돌아가고 고른 칸이 그대로이며, 전투가 시작되지 않는다. 지도 → 야영지 이동 계획에 `Squad`가 있다 | 자동 테스트 | `SquadServiceTests.BackToMapKeepsSelection`, `PlayableNavigationPlan` 케이스 1개 |
| AC13 | 판정 경로 G2까지 통과(지도 → 편성 → 출전, 4명 편성, 생존 4명) | 플레이 | `python3 -B ./tools/playable.py` — `G2-squad`, `G2` 통과 |
| AC14 | 판정 경로 G3까지 통과(편성을 지난 판에서 구역 사이 정비의 배낭 옮기기) | 플레이 | `python3 -B ./tools/playable.py` — `G3` 계열 통과 |
| AC15 | 판정 경로 G5까지 통과(`PressDepart()`가 편성을 지나 시험 스테이지 출전 → 승리·상점) | 플레이 | `python3 -B ./tools/playable.py` — `G5` 계열 통과 |
| AC16 | 판정 경로 G7까지 통과(다시 출전이 편성을 지나고 배낭 아이템이 남음) | 플레이 | `python3 -B ./tools/playable.py` — `G7` 통과, 전체 PASS |
| AC17 | 노치 기기에서 편성 화면의 가장자리 UI(스테이지 정보, 버튼)가 가려지지 않고, 9:19.5·9:21·3:4 화면에서 카드·배낭·버튼이 잘리거나 겹치지 않는다 | 플레이 | 판정 경로 `G2-squad`의 `per_size`(1920×1080, 2340×1080, 2520×1080, 2048×1536) `IsSquadInsideSafeArea && !SquadElementsOverlap` + 크기별 캡처 |
| AC18 | 판정·테스트는 사람 저장을 건드리지 않는다(임시 저장) | 플레이 | 판정 경로 G1 `IsTempSave` 그대로 통과, 편성 테스트는 `TestRunContext`의 임시 폴더 |
| AC19 | 편성 화면에서 적을 보고 대원을 고르는 흐름이 한눈에 읽힌다(고른 대원·역할·빠진 배낭이 구분된다) | 사람 | 편성 화면 캡처(`G2-squad`)를 사용자가 본다 |

### 기존 테스트
기대가 바뀌는 기존 테스트 없음 — 대조한 것:
- `StageMapServiceTests.DepartBranches`·`ReloadFailureRestoresSelection`·`ArbitraryRegionSizeReadinessAndDefaultSelection`(`StageMapTests.cs`): `StageMapService.Depart()`의 동작(같은 스테이지 → `StartRun`, 다르면 다시 열기, 실패면 복원)을 바꾸지 않고 편성의 출전이 그것을 부르므로 끝 기대(다시 열기 횟수·`RunCount`·단계 `Battle`/`StageMap`·`StageSelection`) 그대로. `StartRun` 허용 단계에 `Squad`를 **더할** 뿐 `StageMap`을 빼지 않는다.
- `StageMapScreenTests`(105~150줄): 지도 출전 버튼의 글자(`출전`/`다시 하기`)·눌림만 본다 — 그대로. 버튼을 눌러 전투를 기대하는 테스트는 없다(grep `Depart.onClick` 0건).
- `StartRun`을 부르는 테스트(`RunServiceTests`, `PartyServiceTests`, `CombatWaveTests`, `CommandServiceTests`, `ZoneMapServiceTests`, `BossPatternTests`, `CombatDeterminismTests`, `MonsterBehaviorTests`, `PlaceholderCombatTests` — grep `AliveCount|MemberList.Count`): 저장 없음 → 편성 기본값 = 4명 전원이라 원정대 4명·생존 4 기대 그대로.
- `ShopProgressTests`의 저장 스냅샷 비교(291·573·616줄): 앞뒤가 같은 `SaveData`를 비교하므로 칸이 더해져도 같음. 698줄 옛 저장 파일 쓰기 테스트는 `lastSquadIdList` 없는 파일 → 기본값, 기존 칸 기대 그대로.
- 판정 경로 파일 6개(`f1-flows` 등)는 `PressDepart()`만 쓰므로 그대로.
- F17·F18이 같은 시기에 설계 중이라 그 기능의 새 테스트는 열어 볼 수 없다(7-4). **구현 단계는 시작할 때 `grep -rln "Depart()\|StartRun(\|PressStageMapDepart\|RunPhase.StageMap\|CreateParty" Assets/Game/Tests tools/playable`을 다시 돌려, 위에 없는데 끝 기대가 달라지는 테스트·경로가 나오면 멈추고 보고한다.**

기대 변경 허용(이 목록에 있는 것만 구현 단계가 기대값을 고칠 수 있다):

| 테스트 | 지금 기대(끝 상태·값) | 새 기대 | 이유(기획서 절) |
|---|---|---|---|
| `tools/playable/route.json` `G2` | `do`에서 지도 칸 탭 + 지도 출전 → 바로 전투 | 편성 단계 `G2-squad`를 지난 뒤 `PressSquadDepart()`로 전투. `wait` 그대로 | 판정 경로 변경 표, 게임 기획서 8절 G2 |
| `tools/playable/route.json` `G7` | 지도 출전 → 바로 전투 | 지도 출전 → `PressSquadDepart()` → 전투. `wait`·`expect` 그대로 | 판정 경로 변경 표 |

## 열린 질문
- 없음(작은 갈림길은 핸드오프 `claims`에 inferred로 적었다: 빠진 대원 경험치 없음, 빠진 대원 배낭도 편성 화면에서 옮기기 가능, 원정대 순서 = 데이터 순서, 저장 시점 = 편성 화면을 떠날 때, 세이브 `version` 1 유지).

## L2 소비처·어셈블리 계약 (L2에서만)

모든 게임 코드는 한 어셈블리(`Game`)다(F15 표와 같음). 순수 함수(`SquadRules`)도 `Game` 안 `Utils/` — `GameLogger`를 부르지 않고 결과(거절 이유)를 돌려준다.

| 파일·줄(기존/신규) | 현재 계약 | 변경 후 계약 | 소속 asmdef/모듈 | 허용 참조 → 호출할 로거·DI·서비스 | 경계에서 할 일·반례 |
|---|---|---|---|---|---|
| `Features/Run/Service/RunService.cs:60-76`(`StartRun`) | 단계 `Lobby`·`StageMap`만, `CreateParty()` 전원 | 허용 단계에 `Squad`, `CreateParty(_progress 저장 편성)` | Game | Run → Progress(읽기), Party | 저장 편성이 복구를 지난 값인지(빈 목록이 오면 원정대 0명 — 반례 테스트) |
| `Features/StageMap/Service/StageMapService.cs:65-81`(`Depart`) | 같은 스테이지 → `StartRun`, 다르면 `StageSelection.Request` + 다시 열기 | 그대로. 부르는 쪽이 지도 버튼 → `SquadService.Depart` | Game | Squad → StageMap(한 방향) | `SquadService`가 저장을 먼저 끝낸 뒤 부르는가(다시 열기 뒤 편성이 옛 값이면 실패) |
| `Features/StageMap/Presenter/StageMapPresenter.cs:30` | 출전 버튼 → `_service.Depart()` | 출전 버튼 → `SquadService.Open(선택 id)` | Game | StageMap Presenter → Squad Service | 잠긴 칸에서 버튼이 눌리지 않는 기존 조건 그대로 |
| `Features/Bag/Service/BagService.cs:144-156`(`CanChange`·`CanEdit`) | `Prep`·`Shop`에서만 편집 | `Squad` 추가 | Game | 그대로 | `Battle`·`Map`에서 편집 거절 그대로(반례 1개) |
| `Features/Bag/Service/BagService.cs:31-41`(`ResetRun`) | 원정대 대원마다 저장 배낭 | 그대로(편성 화면은 전원, 전투는 편성 대원) | Game | Bag → Progress(읽기) | 편성 화면에서 옮긴 뒤 `ResetRun`을 다시 부르면 저장 전 변경이 사라짐 — 저장 후에만 출전 |
| `Features/Progress/Data/SaveData.cs:6-14`, `Utils/SaveRepairUtils.cs:8-15` | 칸: 지갑·Uid·영웅·깬 스테이지, `version = 1` | `lastSquadIdList` 추가·복구(6절), `version` 1 | Game | Progress 안, 규칙 값은 `RunRulesData` | 옛 파일·빈 목록·알 수 없는 id·중복·하한 미만(AC11) |
| `Features/Progress/Service/ProgressService.cs:51-62`(`SetBags`) | 원정대 대원 배낭만 스냅샷에 | 그대로 + 편성 칸을 쓰는 `SetSquad(next, ids)` | Game | Progress | 편성 화면에서 `SetBags`는 전원 원정대라 4명 모두 씀 |
| `Features/Progress/Service/ProgressService.cs:66-90`(`SettleRun`) | 원정대 대원만 경험치 | 그대로 | Game | — | 빠진 대원 바이트 동일(AC8) |
| `Features/Shop/Service/ShopService.cs:37-38` | 진열 직업 = `PartyModel` 대원 직업 | 그대로 | Game | — | 2명 편성 진열(AC8) |
| `Features/Run/Presenter/BattleHudPresenter.cs:67-71`, `Features/Bag/Presenter/BagPresenter.cs:329-342` | 원정대 수 밖의 칸 숨김 | 그대로. `BagPresenter`는 편성 화면 배낭 목록도 받음 | Game | Bag Presenter → `UI_SquadView`(새 SerializeField 또는 주입) | 4칸 모두 보여야 하는 편성 화면과 2칸만 보이는 V3가 섞이지 않는가 |
| `App/PlayableProbe.cs:727-732`(`PressDepart`) | 야영지 → 지도 → 칸 → 출전 | 끝에 `PressSquadDepart()` | Game(에디터 전용 진입점) | — | 다른 경로 파일 6개가 그대로 통과 |
| `App/PlayableNavigationPlan.cs:6-15` | `Squad` 없음(예외) | `Squad → [Squad, StageMap]` | Game | — | 편성 화면에서 판정이 야영지로 갈 때 |
| 신규 `Features/Squad/*` | — | 2~4절 | Game | Squad → StageMap·Bag·Party·Progress·MonsterRepository(이름). 역방향 참조 없음(순환 금지) | VContainer 등록이 `StageMapPresenter ↔ SquadService` 순환을 만들지 않는가 |
