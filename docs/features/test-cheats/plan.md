# 테스트용 치트 기획서

## 2026-12-24 변경과 확인 절차

사용자가 요청한 [현재 구역 클리어와 영혼석 지급](../zone-cheats/plan.md)을 적용했다. 개별 영혼석 지급량은 1,000개다. 아래 상점 표 기준 계산은 전부 해금에만 적용한다. 전투 중 일시정지하면 해당 구역을 클리어할 수 있다.

[검증 기록](../../reviews/zone-cheats-1224.md)처럼 재화 상한 직전의 지급을 검사할 때 각 화면이 실제 지급량과 잔액을 함께 보여 주는지 확인한다. 기존 재화 상한 테스트와 표시 코드 검토에 포함하고, 동일한 숫자만 읽기 위한 별도 플레이는 생략한다.

## 최초 기획

- 상태: 초안 (2026-12-01, 시도 2 — 디렉터 답 `.director/inbox/feedback-20261201-test-cheats-1.md` 반영)
- 서버 필요: 아니오
- 관련 문서: 게임 기획서 `docs/game/gdd.md` v4 11절 A35(테스트용 치트, 에디터에서만), 4절 S11(저장)·S14(지도·지역 해금)·S16(상점), 6절 V1(야영지)·V6(지도), 8절 판정 경로 G1~G7. 방법 원본 `.ai/rules/test-cheats.md`. 앞 기능 기획서 `docs/features/f15-shop/plan.md`(저장 한 입구 `Commit`, 판정용 임시 저장 `IsTempSave`), `f16-map/plan.md`(칸 상태·준비 중), `f18-region-map/plan.md` G절(`ReplaceClearedStages`를 치트가 부른다)
- 작업 규모: **L1** (`.ai/rules/work-levels.md` — 새 기능, 공유 파일에는 등록 줄·메서드 한 줄만 더함. 세이브 형식·DI 구조·상태 소유권은 그대로라 L2 아님. 결과가 달라지는 계산은 "도달 가능한 깬 목록"(상태)과 "영혼석 더하기·상한"(수치) 둘이라 구현 전 설계 검토 조건(셋 이상)에 걸리지 않는다)

## 목표
사람이 에디터에서 들판 1-10이나 숲길처럼 뒤쪽 스테이지·지역을, 앞을 깨지 않고 바로 열어 보고 그 난이도로 해 볼 수 있게 한다. 야영지에 에디터에서만 보이는 "테스트 도구" 버튼을 두고, 잠금 종류마다 버튼 하나와 "전부 해금", 처음 상태로 돌아가는 "진행 지우기"를 둔다. 플레이어 빌드에는 코드·글자·버튼 모두 들어가지 않는다.

## 참고 분석 요약
참고 게임 분석 없음. 방법은 레포 규칙 `.ai/rules/test-cheats.md`(킷 0.28.0, 다른 2D 프로젝트에서 옮긴 것)를 그대로 따른다.

## 적용안

### A. 잠금 종류 (저장 칸과 해금 판정 코드를 읽어 정함)

저장 데이터 `Features/Progress/Data/SaveData.cs`의 칸: `soulStones`, `heroes[].level/exp/items`, `clearedStageIdList`, `nextUid`, `version`. 이 가운데 플레이로 쌓여 뒤쪽 콘텐츠를 막는 것만 치트 대상으로 둔다.

| 잠금 종류 | 저장 칸 | 해금 판정 코드 | 버튼 글자 | 누른 결과 | 저장 → 다시 불러온 뒤 같은가 (불러오기 복구 규칙 `SaveRepairUtils.Restore`) | 여러 번 눌러도 같은가 |
|---|---|---|---|---|---|---|
| 지도 진행(깬 스테이지 → 칸 열림·지역 보임) | `clearedStageIdList` | `StageMapMath.ResolveStates`(앞 칸이 깸이면 열림), `StageMapMath.RevealedRegionCount`(지역 첫 칸이 잠김이 아니면 그 지역이 보임), `StageMapService.Refresh` | `지도 전부 열기` | 깬 목록 = **도달 가능한 접두**(B절) + 지금 목록에서 접두에 없는 id를 원래 순서대로 뒤에 둔 목록 | 같다 — 복구 규칙은 빈 문자열·중복만 지운다. 치트 목록은 이미 빈 문자열·중복이 없다(`ReplaceClearedStages`가 같은 정리를 한다). 깬 스테이지에서 다른 값(보상 등)을 채워 넣는 복구 규칙은 없다(코드 확인) | 같다 — 접두는 데이터로만 정해지고, 두 번째에는 접두가 이미 앞에 있어 목록이 바뀌지 않는다 |
| 영웅 레벨 | `heroes[].level`, `heroes[].exp` | `HeroLevelMath.AddExperience`(경험치로 오름), 상한 `HeroLevelData.maxLevel`(`Data/Progress/hero_levels.json`, 지금 20) | `영웅 최고 레벨` | 캐릭터 데이터(`CharacterRepository.CharacterDataList`)의 모든 대원: `level = maxLevel`, `exp = 0`. 배낭·다른 칸은 그대로 | 같다 — 복구 규칙은 레벨을 `[1, maxLevel]`로 자르고 `maxLevel`이면 `exp = 0`으로 둔다. 치트 결과가 이미 그 값이다 | 같다 |
| 영혼석 | `soulStones` | 상점 구매(`ShopService` — 값보다 적으면 못 삼) | `영혼석 +N` (N은 계산값, 글자에 숫자를 넣는다) | `soulStones = min(상한, soulStones + N)` (C절) | 같다 — 복구 규칙은 음수만 0으로 만든다 | 상한에 닿으면 더 눌러도 상한 그대로. 넘침 없음 |
| 진행 지우기(되돌리기, 잠금 종류 아님) | 저장 전체 | — | `진행 지우기` | 저장 파일이 없을 때 첫 실행이 만드는 진행과 같은 값으로 바꾼다(A절 아래 "진행 지우기") | 같다 — 결과가 곧 불러오기 복구 규칙의 출력이다 | 같다 |
| 전부 해금 | 위 세 칸 | 위 셋 | `전부 해금` | 위 세 결과를 한 스냅숏에 모두 적용하고 **저장 한 번** | 같다 | 같다(영혼석은 상한까지 더해짐 — 위 행과 같은 규칙) |

넣지 않는 것(이유):
- 배낭 아이템·아이템 등급: 아이템은 상점 진열에서 무작위로 사는 소유물이지 "잠금"이 아니다. 저장에 열림 표시 칸이 없다. 등급을 올려 보는 일은 영혼석 치트로 상점에서 산다. 필요하면 후속 제안.
- 판마다 새로 시작하는 값(전투 중 체력·쿨다운·웨이브, `RunModel`): 규칙 "판마다 새로 시작하는 값은 대상이 아니다".
- 무적·배속·스테이지 건너뛰기: 사용자가 고르지 않았다 — 열린 질문의 후속 제안으로만 적는다.
- 플레이어용 진행 지우기(설정 화면): 게임 기획서 범위 밖이라 만들지 않는다(디렉터 답 2). 지금 게임에 진행 지우기 기능이 없어(코드 확인: `ProgressService`·로비·지도에 지우는 메서드·버튼 없음) 규칙 5의 "기존 진행 지우기"를 쓸 수 없으므로, **치트 판넬에 에디터 전용 `진행 지우기` 버튼**을 하나 둔다(아래).

#### 진행 지우기 (에디터 전용, 디렉터 답 2)
- 결과 = 저장 파일이 없을 때 첫 실행의 진행: 기존 불러오기 길과 같은 함수로 만든다 — `SaveRepairUtils.Restore(null, characters, items, bagRules, lastGrade, maxLevel, warnings)`(저장 파일이 없으면 `SaveService.Load()`가 `null`을 주고 `ProgressService.Restore`가 이 함수를 부른다). 새 값을 손으로 짜지 않는다. 결과: 영혼석 0, 깬 목록 빈 목록, 모든 대원 레벨 1·경험치 0, 대원마다 시작 아이템 하나(시작 칸), `nextUid` 계산값.
- 그 값을 기존 `Commit(next)`로 저장 한 번(파일을 지우지 않고 첫 진행 값으로 덮어쓴다 — 저장 한 입구, 손상 보관 파일도 만들지 않는다).
- `ProgressService.TestCheat.cs` 안 `CheatResetProgress()`(`#if UNITY_EDITOR`).
- 두 번 눌러도 같다(같은 입력에서 같은 함수 출력). 누른 직후 = 저장 → 다시 불러온 상태(복구 규칙의 출력을 다시 복구해도 같다).
- 누른 뒤 야영지 카드가 바로 다시 그려지고(레벨 1), 지도는 들어갈 때 다시 계산된다(E절과 같은 길).

### B. 도달 가능한 깬 목록(지도 전부 열기)

- 지역 순서 = `RegionRepository.RegionDataList`(`order` 오름차순), 지역 안 순서 = `RegionData.stages` 순서. 이 둘을 이은 목록이 지도 칸 순서다(`StageMapService.Refresh`와 같다).
- **접두** = 이 목록의 처음부터, 스테이지 데이터 파일이 있는 칸(`StageRepository.Has(id)`)이 이어지는 데까지. 데이터가 없는 칸을 처음 만나면 거기서 멈추고 그 칸은 넣지 않는다.
- 이유(규칙 2 "플레이해서 닿을 수 있는 상태"): 데이터가 없는 칸(`준비 중`)은 출전할 수 없어 플레이로는 깰 수 없다. 넣으면 `깸 ✓`인데 `준비 중`인 칸, 그 뒤 칸이 열리는 상태가 생겨 F16의 준비 중 계약(열림이지만 출전 꺼짐)과 다르다.
- 지금 데이터의 예: 들판 1-1~1-10 파일이 모두 있고 숲길 2-1 파일이 없으면 접두 = 1-1~1-10 → 지도에서 들판 10칸 모두 깸, 숲길이 보이고 2-1은 `열림`·`준비 중`, 2-2부터 잠김. F17이 들판 파일을 덜 넣은 상태(예: 1-5까지)면 1-1~1-5까지만 깸, 1-6 열림(파일이 있으면 출전 가능, 없으면 준비 중).
- 시험판(`trialOf`가 있는 `stage_1_1_trial`)은 지역 `stages`에 없으므로 넣지 않는다.
- 지금 목록에 접두 밖 id가 있으면(지도에 없는 id 등) 지우지 않고 뒤에 원래 순서로 둔다 — 치트가 진행 데이터를 잃게 하지 않는다. 지도는 지금처럼 경고 로그만 낸다.
- 경계: 데이터가 하나도 없거나 첫 칸 파일이 없으면 접두는 빈 목록(지금 목록 그대로, 경고 로그). 첫 칸 파일 없음은 데이터 검사(`tools/check_data.py`)가 이미 막는 상태다.

### C. 영혼석 한 번에 주는 양 N과 상한

- N = 모든 스테이지 데이터(지역 `stages` 중 파일이 있는 것)의 상점 표(`StageData.shopTable` → `ShopRulesRepository.Get`)마다 `(slotCount + 1) × max(buyPrices)`를 계산한 값의 최댓값. "+1"은 막다른 구역 보너스 칸(A26). 뜻: 한 번 누르면 가장 비싼 상점의 진열을 모두 살 수 있다. 지금 데이터(`shop_1_4`: 6칸, 최고 480)면 N = 3360.
- 상한 = 99,999 (`영혼석 {값}` 글자의 자릿수 안 — 상점 지갑 글자 `UI_ShopView.wallet`. 치트 코드 안 상수). 더하기는 넘침 없이: `soulStones >= 상한 - N`이면 상한.
- 경계: 상한 바로 아래(99,998)에서 누르면 99,999. 상한에서 누르면 99,999 그대로. 상점 표가 하나도 없으면 N = 0, 경고 로그, 값 그대로.
- 지금 값이 이미 상한보다 크면(플레이로는 닿기 어렵지만 저장에 있을 수 있음) 줄이지 않고 그대로 둔다.

### D. 상태를 바꾸는 입구(규칙 1)

- `ProgressService`에 partial 파일 `ProgressService.TestCheat.cs`(파일 전체 `#if UNITY_EDITOR`)를 더한다. 모든 치트는 `_model.Snapshot()` → 값 바꾸기 → 기존 `Commit(next)` 한 번. 화면·치트 화면 클래스는 모델·저장 파일을 직접 고치지 않는다. 지도 치트는 F18이 만든 `ReplaceClearedStages(ids)`를 부른다.
- 계산은 순수 정적 클래스 `TestCheatMath`(`#if UNITY_EDITOR`)에 둔다: `ReachableClearedStages(regions, hasStage)`, `SoulStoneGrant(shopRulesList)`, `AddSoulStones(current, grant, cap)`. 게임 규칙 코드 안에 치트 분기를 넣지 않는다.
- 저장이 `Saved`가 아니면(`SaveFailed`·`ReloadedExisting`) 진행 모델은 `Commit` 규칙대로(그대로 또는 다시 읽은 값) 두고, 치트 화면은 경고 로그를 낸다(`[TestCheatPresenter] 저장 실패 …`).
- 세이브 형식은 바꾸지 않는다(새 칸 없음, `version` 그대로).

### E. 화면 (V1 야영지, 규칙 6·자리)

- 설정 화면이 없다(코드 확인: 설정 View·Presenter 없음) → 시작 화면인 야영지(V1)에 둔다.
- **장면 파일을 고치지 않는다.** 치트 화면은 에디터에서 Play할 때 코드가 만들어 야영지의 안전 영역 판넬(`UI_SafeAreaPanel`, 로비 화면이 속한 것) 아래에 붙인다. 그래서 빌드에서는 야영지 배치·장면이 지금과 같다(만들 코드가 빌드에 없다).
- 모양: 접힌 상태에서 작은 버튼 `테스트 도구` 하나. 자리는 야영지의 대원 카드 4장·`지도로` 버튼과 겹치지 않는 모서리(1순위 오른쪽 위; 겹치면 구현이 다른 빈 모서리를 고르고 핸드오프에 적는다). 누르면 펼친 판넬: 세로로 `지도 전부 열기` · `영웅 최고 레벨` · `영혼석 +N` · `전부 해금` · `진행 지우기` · `닫기`. 펼친 판넬은 야영지 위에 덮이는 판넬이어서 겹침 검사에서 빠지되, 판넬 자체가 안전 영역 안이어야 한다.
- 기본은 접힘. 판정 경로(G1)의 `지도로` 누르기·카드 판정을 막지 않는다.
- 누른 뒤(규칙 6): 저장이 `Saved`면 야영지 카드를 바로 다시 그린다 — `LobbyPresenter`에 `#if UNITY_EDITOR` 메서드 `RefreshForCheat()` 한 줄(기존 `Render()` 호출)을 더한다. 지도는 들어갈 때마다 `StageMapService.Refresh()`가 진행 모델에서 다시 계산하므로(코드 확인: `StageMapPresenter`가 지도 단계에 들어올 때 `Refresh`) 따로 할 일이 없다. 영혼석은 야영지에 보이지 않고, 상점은 열릴 때 `ProgressModel.SoulStones`를 읽는다.
- 누른 직후 판넬 아래쪽에 결과 한 줄(`저장됨` / `저장 실패`)을 보인다.
- 글자는 문구 데이터 파일이 아니라 치트 코드 안 상수(빌드에 문자열이 남지 않게).
- 화면비: 프로젝트 판정 크기들(9:16·9:19.5·9:21·3:4의 가로 화면, `route.json`의 `sizes`)에서 버튼·판넬이 안전 영역 안이고 야영지 요소와 겹치지 않는다.

### F. 빌드에 없음

- `#if UNITY_EDITOR`로 감싸는 범위: `ProgressService.TestCheat.cs` 전체, `TestCheatMath.cs` 전체, 치트 화면(`UI_TestCheatView.cs`·`TestCheatPresenter.cs`) 전체, `LobbyPresenter.RefreshForCheat`, `GameSceneLifetimeScope`의 치트 등록 줄, `PlayableProbe.TestCheat.cs` 전체, 버튼·결과 글자 상수.
- 이름 규칙: 치트 형식·메서드 이름에 `Cheat`를 넣는다(가드 테스트가 이 낱말로 찾는다).
- scripting define 기호, 치트 넣은 빌드, 빌드 도구의 치트 선택지는 만들지 않는다.
- 가드 테스트(EditMode) 두 개: ① 소스(`Assets/Game/02.Scripts/**/*.cs`)에서 `Cheat`가 나오는 줄이 모두 `#if UNITY_EDITOR` … `#endif` 블록 안이다 ② `PlayerBuildInterface.CompilePlayerScripts`로 플레이어 스크립트를 임시 폴더에 컴파일하면 성공하고, 결과 어셈블리에 이름에 `Cheat`가 든 형식·메서드가 없다. 대상은 지금 활성 빌드 대상(바꾸지 않는다), 테스트 뒤 `EditorUserBuildSettings.activeBuildTarget`이 그대로인지 본다.

### G. 판정 경로와 판정용 진입점(규칙 7)

- 기본 판정 경로(`tools/playable/route.json`)는 바꾸지 않고 치트를 쓰지 않는다. 그대로 통과해야 한다.
- 캡처용 별도 경로 `tools/playable/test-cheats-flows.json`(새 파일)을 만든다. F18의 `f18-region-flows.json`과 같은 방식:
  1. 야영지(G1과 같은 대기) → `PlayableProbe.PressTestCheatToggle()` → 판넬 캡처(`capture: "all"`, `per_size`에서 안전 영역·겹침 확인)
  2. `PlayableProbe.PressTestCheat("UnlockAll")` → 기대: `IsTempSave`, 진행 모델 깬 목록 = 접두, 대원 레벨 = `maxLevel`, 영혼석 = min(상한, N)
  3. 지도로 → 기대: 접두 마지막 칸이 `Cleared`, 다음 지역이 보이고(접두가 지역 하나를 다 채웠으면) 그 첫 칸이 `Open` → 캡처
  4. 야영지로 → `PressTestCheatToggle()` → `PressTestCheat("ResetProgress")` → 기대: 깬 목록 비었음, 영혼석 0, 대원 레벨 1, 카드 글자 `Lv 1` → 캡처 → 지도로 → 1-1 `Open`·1-2 `Locked`, 들판만 보임 → 캡처
- 판정용 진입점 `PlayableProbe.TestCheat.cs`(`#if UNITY_EDITOR`): `PressTestCheatToggle()`, `PressTestCheat(string kind)`(`kind`: `OpenStageMap`·`MaxHeroLevels`·`AddSoulStones`·`UnlockAll`·`ResetProgress`), `IsTestCheatInsideSafeArea`, `TestCheatOverlapsLobby`, `TestCheatExpectedClearedStages`(접두 계산값). `PressTestCheatToggle`·`PressTestCheat`는 **`IsTempSave`가 참일 때만** 동작하고 아니면 예외(F18 `SetClearedStagesForCheck`와 같다). 버튼의 `onClick`을 눌러 사람과 같은 길로 간다.

## 데이터 스키마
| 위치 | 이름 | 필드 | 타입 | 키/기본값 | 쓰는 쪽 → 읽는 쪽 |
|---|---|---|---|---|---|
| 데이터 | (변경 없음) `Data/Region/*.json` | `order`, `stages` | int, string[] | — | 데이터 → `TestCheatMath.ReachableClearedStages` |
| 데이터 | (변경 없음) `Data/Stage/*.json` | 파일 있음, `shopTable` | string | — | 데이터 → 접두 계산, N 계산 |
| 데이터 | (변경 없음) `Data/Shop/*.json` | `slotCount`, `buyPrices` | int, int[] | — | 데이터 → N 계산 |
| 데이터 | (변경 없음) `Data/Progress/hero_levels.json` | `maxLevel` | int | — | 데이터 → 영웅 최고 레벨 |
| 세이브 | (형식 변경 없음) `SaveData` | `clearedStageIdList`, `heroes[].level`, `heroes[].exp`, `soulStones` | 그대로 | 그대로 | 치트(`ProgressService.Commit`) → 불러오기·지도·로비·상점 |

데이터·저장 형식 변경: **없음**.

## 클라 변경
- 새 `Assets/Game/02.Scripts/Features/Progress/Service/ProgressService.TestCheat.cs` (`#if UNITY_EDITOR`) — `CheatOpenStageMap(regions, hasStage)`, `CheatMaxHeroLevels()`, `CheatAddSoulStones(grant)`, `CheatUnlockAll(regions, hasStage, grant)`, `CheatResetProgress()`; 각각 `SaveResult` 반환, 저장 한 번
- 새 `Assets/Game/02.Scripts/Features/Progress/Utils/TestCheatMath.cs` (`#if UNITY_EDITOR`) — B·C절 순수 계산과 상한 상수 `SoulStoneCheatCap = 99999`
- 새 `Assets/Game/02.Scripts/Features/Progress/View/UI_TestCheatView.cs` (`#if UNITY_EDITOR`, MonoBehaviour) — 코드로 만든 토글 버튼·판넬·버튼 5개·결과 글자, `UpdateUI(grant, resultText, isOpen)` (버튼 6개: 치트 5개 + `닫기`)
- 새 `Assets/Game/02.Scripts/Features/Progress/Presenter/TestCheatPresenter.cs` (`#if UNITY_EDITOR`) — 시작할 때 야영지 안전 영역 판넬 아래에 `UI_TestCheatView`를 만들고 버튼을 서비스에 잇는다. `RegionRepository`·`StageRepository`·`ShopRulesRepository`·`ProgressService`·`LobbyPresenter`를 주입받는다
- 수정 `Assets/Game/02.Scripts/Features/Party/Presenter/LobbyPresenter.cs` — `#if UNITY_EDITOR public void RefreshForCheat() => Render();`
- 수정 `Assets/Game/02.Scripts/App/GameSceneLifetimeScope.cs` — `#if UNITY_EDITOR` 블록 안 `TestCheatPresenter` 등록 한 줄
- 새 `Assets/Game/02.Scripts/App/PlayableProbe.TestCheat.cs` (`#if UNITY_EDITOR`) — G절 진입점
- 새 `tools/playable/test-cheats-flows.json` — G절 캡처 경로
- 새 테스트 `Assets/Game/Tests/EditMode/TestCheatTests.cs`(항목별·되풀이·저장 왕복·개수 다른 데이터), `TestCheatBuildGuardTests.cs`(F절 가드 두 개)
- 폴더 `Features/Progress/View/`, `Features/Progress/Presenter/`가 없으면 만든다.

## 서버 변경과 API 계약
없음 — 서버가 없는 게임(기기 안 저장)이고 치트는 에디터 로컬 진행만 바꾼다.

## 수용 기준

| 번호 | 기준 (확인할 수 있는 문장) | 확인 방법 | 확인 절차 |
|---|---|---|---|
| AC1 | 지도 전부 열기: 지역 2개(첫 지역 칸 3개 모두 파일 있음, 둘째 지역 칸 2개 중 첫 칸 파일 없음)의 가짜 데이터에서 깬 목록 [] → [첫 지역 3칸]. 둘째 지역 첫 칸은 넣지 않는다. 지금 목록 ["x_unknown"]이면 [첫 지역 3칸, "x_unknown"]. 파일이 첫 지역 2번째에서 끊기면 [1번째]만 | 자동 테스트 | `python3 -B ./tools/run_tests.py --filter TestCheatTests` — `TestCheatTests.OpenStageMapClearsReachablePrefix`, `OpenStageMapKeepsUnknownIds`, `OpenStageMapStopsAtMissingStage` |
| AC2 | 영웅 최고 레벨: 레벨 1·5·maxLevel인 대원(경험치 있음)이 모두 `maxLevel`·경험치 0이 되고 배낭 아이템·uid·영혼석·깬 목록은 그대로 | 자동 테스트 | `TestCheatTests.MaxHeroLevelsSetsEveryHeroToDataMax` |
| AC3 | 영혼석: 상점 표 (6칸, 최고 480)·(4칸, 최고 900)이면 N = max(7×480, 5×900) = 4500. 0 → 4500, 99,998 → 99,999, 99,999 → 99,999, 150,000(저장에 이미 큰 값) → 150,000. 상점 표 없음 → N 0, 값 그대로 + 경고 로그 | 자동 테스트 | `TestCheatTests.SoulStoneGrantFromShopTables`, `AddSoulStonesStopsAtCap` |
| AC4 | 전부 해금: 일부만 진행한 저장(1-1·1-2 깸, 레벨 3, 영혼석 100)에서 누르면 세 결과가 한 번에 적용되고 저장 파일 쓰기가 한 번이다 | 자동 테스트 | `TestCheatTests.UnlockAllAppliesAllInOneSave`(가짜 파일 시스템의 쓰기 횟수) |
| AC5 | 여러 번 누르기: 지도·레벨·전부 해금을 두 번 누른 결과의 스냅숏 JSON이 한 번 누른 결과와 같다(영혼석은 상한 규칙대로만 다름) | 자동 테스트 | `TestCheatTests.CheatsAreIdempotent` |
| AC6 | 누른 직후 = 저장 → 다시 불러온 상태: 치트 5종(진행 지우기 포함) 각각 뒤 진행 모델 스냅숏 JSON과, 같은 임시 폴더에서 새 `ProgressService.Load()`로 불러온 스냅숏 JSON이 같다(불러오기 복구 규칙을 지난 뒤) | 자동 테스트 | `TestCheatTests.CheatStateSurvivesReload`(임시 저장 폴더) |
| AC7 | 저장 실패: 가짜 파일 시스템이 쓰기를 실패하면 치트가 `SaveFailed`를 돌려주고 진행 모델은 누르기 전과 같다 | 자동 테스트 | `TestCheatTests.CheatSaveFailureKeepsModel` |
| AC8 | 개수를 데이터에서 읽는다: 지역 1개·칸 2개, 지역 3개·칸 4개인 다른 가짜 데이터로 전부 해금을 돌리면 접두 길이가 각각 2, (파일 있는 칸 수)이고 레벨은 가짜 `maxLevel`(7)이 된다. 코드에 스테이지 id·개수·레벨 숫자가 없다 | 자동 테스트 | `TestCheatTests.UnlockAllReadsCountsFromData` |
| AC9 | 빌드에 없음 ①: 소스에서 `Cheat`가 나오는 모든 줄이 `#if UNITY_EDITOR` 블록 안이다 | 자동 테스트 | `python3 -B ./tools/run_tests.py --filter TestCheatBuildGuardTests` — `CheatCodeIsInsideEditorBlocks` |
| AC10 | 빌드에 없음 ②: 플레이어 스크립트 컴파일이 성공하고 결과 어셈블리에 `Cheat`가 든 형식·메서드가 없으며, 테스트 뒤 활성 빌드 대상이 그대로다 | 자동 테스트 | `TestCheatBuildGuardTests.PlayerAssemblyHasNoCheat` |
| AC11 | 저장 형식이 바뀌지 않는다: `SaveData`·`HeroSaveData`·`SavedItem`의 필드가 그대로이고, 치트를 넣기 전 저장(F18 시절 JSON)을 그대로 불러온다 | 자동 테스트 | `git diff` 시작 커밋 대비 `Features/Progress/Data/SaveData.cs` 변경 없음 + `TestCheatTests.OldSaveStillLoads` |
| AC12 | 치트 화면: 에디터 Play 야영지에 `테스트 도구` 버튼이 보이고, 누르면 버튼 5개(`지도 전부 열기`·`영웅 최고 레벨`·`영혼석 +N`(N 숫자)·`전부 해금`·`진행 지우기`)와 `닫기`가 보인다. 판정 크기 전부(9:16·9:19.5·9:21·3:4)에서 토글 버튼과 판넬이 안전 영역 안이고 토글 버튼이 대원 카드·`지도로` 버튼과 겹치지 않는다 | 플레이 | `python3 -B ./tools/playable.py --route tools/playable/test-cheats-flows.json`(옵션 없이 — 모든 크기 캡처) 첫 단계 pass(`IsTestCheatInsideSafeArea && !TestCheatOverlapsLobby`), 판넬 캡처를 열어 본다 |
| AC13 | 누른 뒤 화면이 새 값: `전부 해금` 직후 야영지 카드 글자가 `Lv {maxLevel}`·`경험치 MAX`로 바뀌고, 지도로 가면 접두 마지막 칸이 깸 ✓이고 다음 지역이 보여 그 첫 칸이 열림(파일 없으면 `준비 중`)이다. 이어서 `진행 지우기` 직후 카드가 `Lv 1`로 바뀌고, 지도로 가면 1-1 열림·1-2 잠김·들판만 보인다. 이 확인은 판정용 임시 저장에서만 돈다(`IsTempSave` 거짓이면 진입점이 예외) | 플레이 | 같은 실행의 2·3·4단계 pass + 누른 뒤 야영지·지도 캡처(전부 해금 뒤, 진행 지우기 뒤)를 열어 본다 |
| AC14 | 사람 저장을 건드리지 않는다: 위 실행 전후 `persistentDataPath/save/` 폴더의 파일 목록·수정 시각이 같다 | 플레이 | AC12 실행 전후 비교를 보고에 적는다 |
| AC15 | 판정 경로 G7까지 통과: 기본 경로가 치트 없이 그대로 통과한다(G1 영혼석 0, 치트 판넬은 접힌 채) | 플레이 | `python3 -B ./tools/playable.py`(기능 마감에 한 번. 작업 중엔 `--one-size`) |
| AC17 | 진행 지우기: 일부·전부 진행한 저장(깬 목록 [1-1..1-10], 레벨 maxLevel, 영혼석 5000, 배낭 아이템 여러 개)에서 누르면 진행 모델 스냅숏 JSON이 저장 파일 없이 `Load()`한 새 진행의 스냅숏과 같고, 두 번 눌러도 같고, 저장 → 다시 불러온 값도 같다. 저장 파일은 지워지지 않고 덮어써진다(손상 보관 파일 없음) | 자동 테스트 | `TestCheatTests.ResetProgressEqualsFreshLoad` |
| AC16 | 빌드 배치가 그대로: 장면 파일(`Assets/Game/01.Scene/*.unity`)과 프리팹이 시작 커밋 대비 바뀌지 않는다 | 에디터 | `git diff --stat <시작 커밋> -- Assets/Game/01.Scene` 빈 결과 + 컴파일 오류 0(`python3 -B ./tools/editor_ready.py`) |

### 기존 테스트
기대가 바뀌는 기존 테스트 없음 — 이 기능은 기존 흐름의 동작을 바꾸지 않고 에디터 전용 메서드·화면만 더한다. 건드리는 흐름의 테스트 `ShopProgressTests.ReplaceClearedStagesRoundTrip`(끝 기대: 모델·다시 불러온 값 ["stage_1_1", "stage_1_10"])·`ReplaceClearedStagesSaveFailureKeepsModel`(끝 기대: `SaveFailed`, 모델 그대로)을 열어 대조함 — 치트는 `ReplaceClearedStages`를 부르기만 하고 그 메서드를 바꾸지 않는다. `StageMapScreenTests`·`HudUiSceneTests`(장면 파일 검사)는 장면 파일을 바꾸지 않으므로 대상 흐름이 같다. 로비 화면은 `LobbyPresenter`에 에디터 메서드 한 줄을 더할 뿐 `Render` 동작이 같다.

기대 변경 허용(이 목록에 있는 것만 구현 단계가 기대값을 고칠 수 있다):

| 테스트 | 지금 기대(끝 상태·값) | 새 기대 | 이유(기획서 절) |
|---|---|---|---|
| (없음) | | | |

## 나중과 하지 않는 것
- 후속 제안(이번에 넣지 않음): 무적, 배속, 스테이지 바로 이기기, 아이템 등급 올리기.
- 플레이어용 진행 지우기(설정 화면) — 게임 기획서 범위 밖(디렉터 답 2).

## 열린 질문
없음. 시도 1의 질문은 디렉터 답(`.director/inbox/feedback-20261201-test-cheats-1.md`)으로 닫았다:
1. A35 범위 — 디렉터 답: 영웅 레벨·영혼석 버튼을 넣는다(test-cheats.md "잠금 종류마다 버튼 하나"). 게임 기획서는 고치지 않고 디렉터가 game.yaml 가정으로 적는다.
2. 되돌리기 — 디렉터 답: 플레이어용은 만들지 않고 치트 판넬에 에디터 전용 `진행 지우기`를 둔다(A절 "진행 지우기", AC17).
3. 후속 제안 — "나중과 하지 않는 것"으로 옮겼다.
