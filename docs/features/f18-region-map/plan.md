# F18 지도 고치기 — 지금 지역만 보이는 스테이지 지도 기획서

> **2026-12-17 개정안 · 구현 전** 지역 보스 승리 후 마지막 상점을 닫고 지역 보상을 정산한다. 회수 대상은 배낭의 보조품이다. 보유 무기와 직업, 레벨은 다음 지역에 이어진다. [전직과 스킬](../class-advancement/notes.md)과 [구역 상점](../f15-shop/zone-shop.md)이 기준이다. 아래 이전 설계의 데이터·코드·검증 이력은 구판 기준이다.

- 상태: 초안 (2026-11-30, 디렉터 실행 20261130-f18-region-map 1단계 시도 1)
- 서버 필요: 아니오
- 관련 문서: 게임 기획서 `docs/game/gdd.md` v4 — F18(S14 E15, V6), 0.1절 E7·E15, 2절 L4, 4절 S11·S14, 5절 C7, 8절 판정 단계 G1·G2·G6·G7, 11절 A35, 13절 첫 줄(지도 화면 모양 — 디렉터 시안). 앞 기능 `docs/features/f16-map/plan.md`(지금 지도·야영지·`StageMapMath`·판정 경로), `docs/features/f15-shop/plan.md`(저장·임시 저장 폴더 계약). 참고 분석 없음
- 작업 규모: **L1** — 이미 있는 `Features/StageMap` 안의 동작 변경(보이는 지역 고르기)과 지도 화면 배치 변경. 저장 형식·상태 소유권·DI 구조는 그대로다(`.ai/rules/work-levels.md` L1 "여러 부분에 영향을 주는 동작 변경"). 결과가 달라지는 계산은 둘(상태 계산: 나타난 지역·보이는 지역·기본 고른 칸 / 화면 처리: 한 줄 배치)이라 구현 전 설계 검토는 없다. 마감 리뷰: `spec-reviewer`·`validator-client`·`algorithm-tester`(나타난 지역 계산, 기본 고른 칸, 지역 넘기기)

## 목표

지도에 지금 지역 하나(스테이지 10칸)만 보인다. 처음에는 들판만 나오고, 들판 10번째(지역 보스)를 깨면 다음 지도 방문부터 숲길이 나온다. 잠긴 다음 지역은 이름도 칸도 미리 보이지 않는다. 이미 깬 지역은 화살표로 넘겨 다시 볼 수 있고 그 스테이지를 다시 할 수 있다.

## 참고 분석 요약

- 없음. 규칙은 사용자 답 gdd E15("들판이 처음이면 들판만 먼저 나오게끔하고, 들판을 모두 클리어하면 숲길이 나와야해")와 E7(깬 스테이지 다시 하기)이다. 화면 모양은 PPT에 없어(gdd 13절) 디렉터 시안이다: F16 지도의 지역 한 줄 모양을 그대로 쓰고 한 줄만 보인다.

## 적용안

### A. 기존 시스템과의 관계 — 확장

F16의 `StageMapModel`·`StageMapService`·`StageMapMath`·`UI_StageMapView`를 고친다. 새 도메인·새 저장 칸·새 DI 등록은 없다.

| 그대로 두는 것(F16) | 바꾸는 것 |
|---|---|
| 칸 상태 계산 `StageMapMath.ResolveStates` — 지역 3곳을 이은 **한 줄 전체**(30칸)로 계산. 지역 10번째를 깨면 다음 지역 첫 칸이 `Open` | 화면에는 **보이는 지역 한 곳의 칸만** 그린다 |
| `StageMapModel.Slots` = 모든 지역의 칸(30개, 상태 포함) | 모델에 `ShownRegionId`(보이는 지역)를 더한다 |
| 준비됨(`IsReady` = 스테이지 데이터 파일 있음), 출전 가능 = 잠기지 않고 준비됨, 출전 갈림(장면 안/다시 열기), 다시 하기 경험치 | 기본 고른 칸을 "보이는 지역 안"에서 고른다(C절) |
| 저장 `progress.json`의 `clearedStageIdList` | 없음 — 나타난 지역은 저장하지 않고 깬 목록에서 계산한다(B절) |

### B. 나타난 지역 (저장하지 않고 계산)

- 지역 순서: F16 그대로 `order` 오름차순. 지역 번호 r = 0, 1, 2.
- **지역 r이 나타났다** = r == 0이거나, 지역 r 첫 칸의 상태가 `Locked`가 아니다(= `Open` 또는 `Cleared`).
  - F16 상태 규칙상 지역 r 첫 칸은 앞 지역 마지막 칸(지역 보스)이 `Cleared`일 때 `Open`이 된다. 그래서 "지역 10번째를 깨면 다음 지역이 나타난다"(E15)와 같다.
  - 첫 칸이 이미 깬 칸이면(앞 보스를 깨지 않았는데 다음 지역 첫 칸이 깬 목록에 있는 비정상 저장, 또는 나중 데이터 변경) 그 지역도 나타난 것으로 본다. 깬 칸은 늘 다시 할 수 있어야 해서(F16 C절 "깬 칸은 앞 칸과 상관없이 Cleared") 그 칸이 화면에서 사라지지 않게 하려는 것이다.
- 순수 함수 `StageMapMath.RevealedRegionCount(regionFirstSlotIndexList, states)` → 나타난 지역 수 n. **앞에서부터 이어서** 센다: 지역 r이 나타나지 않으면 r+1 이후는 보지 않는다(n = 처음으로 나타나지 않은 r). 지역이 하나도 없으면 0.
  - 예: 깬 목록 [] → 1(들판). [1-1 … 1-9] → 1. [1-1 … 1-10] → 2(숲길). [1-1 … 1-10, 2-1 … 2-10] → 3. `[1-1, 2-1]` (비정상) → 2.
- 나타난 지역을 따로 저장하지 않는 이유: 같은 사실이 깬 목록에 이미 있고(S11 "지도 진행(깬 스테이지)"), 저장 칸을 더하면 두 값이 어긋날 수 있다. 그래서 **저장 형식 변경 없음, 옛 저장 이행 없음**. F16 시절 저장(예: 1-1만 깸)은 그대로 들판만 보인다.

### C. 보이는 지역과 기본 고른 칸

- 지도(`RunPhase.StageMap`)에 들어올 때마다(`StageMapService.Refresh`) **보이는 지역 = 나타난 지역 중 가장 뒤(n−1번째)**. 지도를 떠났다 오면 다시 가장 뒤 지역이다(보이는 지역도 저장하지 않는다).
- 기본 고른 칸 = 보이는 지역의 칸 중 출전 가능(`CanDepart`)한 칸 중 가장 뒤. 없으면 보이는 지역의 칸 중 `Locked`가 아닌 칸 중 가장 뒤(예: 숲길이 막 나타났는데 숲길 데이터가 없음 → `2-1`을 고르고 상태 글자 `준비 중`, `출전` 꺼짐). 그것도 없으면 고른 칸 없음 + 경고 로그(나타난 지역에는 늘 잠기지 않은 칸이 있으므로 데이터가 깨진 상태).
  - F16의 "출전 가능한 스테이지가 없습니다" 경고는 이 마지막 경우에만 남긴다. 숲길 데이터가 없어 출전할 칸이 없는 것은 정상 상태라 로그를 남기지 않는다.
- 순수 함수 `StageMapMath.DefaultSelection(slotsOfShownRegion)` — 위 두 단계 규칙. 지금 함수(전체 칸 중 출전 가능한 가장 뒤)를 이 규칙으로 바꾼다.
- `StageMapService.Select(id)`: 보이는 지역의 칸만 받는다. 다른 지역 칸 id나 없는 id는 경고 로그(`[StageMapService] 보이는 지역에 없는 칸: {id}`) 뒤 고른 칸 그대로.

### D. 지역 넘기기 — 깬 지역으로 돌아가는 길

- 지역 이름 줄 양옆에 화살표 버튼 `◀`·`▶`(기존 버튼 틀 그림 재사용, 글자만).
  - `◀` 이전 지역: 보이는 지역이 0번째가 아닐 때만 **보인다**(앞 지역은 늘 나타난 지역).
  - `▶` 다음 지역: 다음 지역이 나타났을 때만 **보인다**. 나타나지 않은 지역은 화살표도 보이지 않는다(E15 "잠긴 다음 지역을 미리 늘어놓지 않는다" — 꺼진 화살표도 "다음이 있다"를 알려 주므로 숨긴다).
- 누르면 `StageMapService.ShowPreviousRegion()`/`ShowNextRegion()` → 보이는 지역을 한 칸 옮기고 C절 기본 고른 칸 규칙으로 다시 고른다. 갈 수 없는 쪽이면(화면에서는 숨어 있어 누를 수 없음) 경고 로그 뒤 그대로.
- 숲길이 나타난 뒤 들판 1-3을 다시 하려면: 지도 → `◀` → 1-3 → `다시 하기`. 판이 끝나 지도로 돌아오면 다시 숲길이 보인다(C절 — 보이는 지역을 기억하지 않는 단순한 규칙. 열린 질문 2).

### E. 지역이 나타나는 순간의 표시

- 연출(지도 위 길이 이어지는 애니메이션, 알림 창)은 넣지 않는다. 1-10을 이긴 뒤 상점 → `지도로`를 누르면 그 방문에서 바로 숲길 줄이 보인다(나타난 지역이 C절 규칙으로 가장 뒤라서). 지역 이름 글자(`숲길`)가 바뀌는 것으로 알린다.
- 근거: gdd·PPT에 연출 언급이 없고 새 그림이 없는 단계다. 필요하면 나중 묶음의 연출 일로 둔다(열린 질문 3).

### F. 화면 (V6, F16 G절에서 바뀌는 것만)

글자·버튼·자물쇠·✓·`보스`·`준비 중`·정보 판넬·`야영지로`·`아레나 — 준비 중`은 F16 그대로다. 새 그림 없음.

- 왼쪽 약 2/3 영역: F16의 지역 줄 3개 대신 **지역 줄 하나**. 줄 모양(지역 이름 + 선으로 이은 칸 10개, 10번째 큰 틀 + `보스`)은 F16 한 줄과 같다. 줄은 왼쪽 영역 세로 가운데(F16 한 줄 높이 그대로 — 칸이 커지지 않는다).
- 지역 이름: `들판`·`숲길`·`밤의 고원`(지역 데이터 `name`). F16의 ` — 잠김` 꼬리는 없어진다(보이는 지역은 늘 나타난 지역).
- 지역 이름 왼쪽 `◀`, 오른쪽 `▶`(D절 규칙으로 보이거나 숨음). 터치 크기는 칸 버튼 최소값 이상.
- 칸 개수: 보이는 지역의 `stages` 개수만큼 칸을 켠다. 장면에는 칸 오브젝트를 "지역 중 가장 많은 `stages` 수"만큼 둔다(지금 데이터 10). 보이는 지역 칸 수보다 많은 칸 오브젝트는 끈다(`SetActive(false)`). 칸 오브젝트가 모자라면(데이터 검사가 막는 상태) 앞에서부터 그릴 수 있는 만큼 그리고 경고 로그.
- 화면비(screen-layout): 1920×1080 기준, 2340×1080·2520×1080·2048×1536에서 지역 이름·화살표·칸·정보 판넬·버튼이 안전 영역 안이고 서로 겹치지 않는다.

### G. 테스트용 치트(A35)와 지역 확인용 상태 만들기

- 지역 잠금은 **새 잠금 종류가 아니다** — 깬 스테이지(이미 있는 잠금, 저장 칸 `clearedStageIdList`)에서 계산된다. 그래서 치트에 더할 새 항목이 없다(`.ai/rules/test-cheats.md` "콘텐츠 개수만 느는 것은 고칠 것이 없다"와 같은 이유).
- 다만 A35 치트("지도 진행 잠금 풀기")는 **지금 코드에 없다**(`grep -rli cheat Assets/Game/02.Scripts` 결과 0줄 — F11에서 옛 치트를 지웠다). 치트를 처음 만드는 일은 F18 범위(S14 E15, V6)가 아니므로 이 기획서는 만들지 않는다 — 열린 질문 1.
- 확인에 필요한 "1-10을 깬 저장"은 판정용 진입점으로 만든다(사람용 치트 버튼이 아니다):
  - `PlayableProbe.SetClearedStagesForCheck(params string[] ids)`(`#if UNITY_EDITOR`): **판정용 임시 저장 폴더가 선택돼 있을 때만**(F15 `IsTempSave` 참) 동작하고 아니면 예외. `ProgressService`의 새 메서드 `ReplaceClearedStages(IReadOnlyList<string> ids)` → 진행 스냅숏의 `clearedStageIdList`를 주어진 목록으로 바꿔 `Commit`(F15 저장 한 입구 — 모델·파일을 직접 고치지 않는다). 저장이 `Saved`가 아니면 예외.
  - 이 진입점은 **기본 판정 경로(`route.json`)에서는 쓰지 않는다.** 지역 확인용 별도 경로 `tools/playable/f18-region-flows.json`에서만 쓴다.
  - `ReplaceClearedStages`는 진행 서비스 공개 메서드라 빌드에도 있지만 빌드에서 부르는 곳이 없다. 나중에 A35 치트를 만들면 같은 메서드를 부른다.

## 데이터 스키마

| 위치 | 이름 | 필드 | 타입 | 키/기본값 | 쓰는 쪽 → 읽는 쪽 |
|---|---|---|---|---|---|
| JSON `Data/Region/*.json` | 지역 | 바뀌는 칸 없음 | — | F16 그대로(지역 3개, `order` 1~3, `stages` 10개, `bossStage == stages[9]`) | 기획 → `RegionRepository` |
| 세이브 `progress.json` | 진행 | 바뀌는 칸 없음. `clearedStageIdList`에서 나타난 지역을 계산 | string[] | F15·F16 그대로 | `ProgressService` → `StageMapService` |
| 메모리(저장 안 함) | `StageMapModel.ShownRegionId` | 보이는 지역 id | `ReadOnlyReactiveProperty<string>` | 지도에 들어올 때 나타난 지역 중 가장 뒤 | `StageMapService` → `StageMapPresenter` |

- 저장 형식 버전 그대로(`version: 1`), 옛 저장 이행 없음(B절).
- 데이터 검사(`tools/check_data.py`) 변경 없음.

## 클라 변경

수정:
- `Features/StageMap/Utils/StageMapMath.cs` — `RevealedRegionCount(regionFirstSlotIndexList, states)` 새로(B절), `DefaultSelection`을 C절 두 단계 규칙으로(보이는 지역 칸 목록을 받는다)
- `Features/StageMap/Model/StageMapModel.cs` — `ShownRegionId`(`ReadOnlyReactiveProperty<string>`, `internal` 쓰기), `RevealedRegionCount`(int). `Slots`는 F16 그대로 모든 지역
- `Features/StageMap/Service/StageMapService.cs` — `Refresh`: 칸 상태 계산(그대로) 뒤 나타난 지역 수·보이는 지역(가장 뒤)·기본 고른 칸(보이는 지역 안). `ShownSlots`(보이는 지역 칸 목록), `CanShowPreviousRegion`·`CanShowNextRegion`, `ShowPreviousRegion()`·`ShowNextRegion()`(D절), `Select(id)` 보이는 지역 칸만(C절). 지역 id·개수를 코드에 쓰지 않는다
- `Features/StageMap/Presenter/StageMapPresenter.cs` — 화살표 버튼 연결(`OnPreviousRegionClicked`, `OnNextRegionClicked`), `ShownRegionId`가 바뀌면 다시 그림, `UpdateUI`에 보이는 지역 칸·지역 이름·화살표 보임 여부를 넘긴다
- `Features/StageMap/View/UI_StageMapView.cs` — 지역 이름 `Text` 하나(`regionName`), 화살표 `Button` 둘(`previousRegion`, `nextRegion`), 칸 배열은 한 줄 분량. `UpdateUI(shownSlots, regionName, canShowPrevious, canShowNext, selected, stateText, enemyNames)` 하나로 갱신: 보이는 칸 수만큼 칸을 켜고 나머지는 끈다(F절). `Elements`(겹침·안전 영역 확인 목록)에 지역 이름·화살표(켜진 것만) 포함
- `Features/StageMap/View/UI_StageMapSlotView.cs` — 바뀌는 것 없음(꺼진 칸은 `StageId`를 비운다 — 판정 진입점이 옛 id를 찾지 않게)
- `Features/Progress/Service/ProgressService.cs` — `ReplaceClearedStages(ids)`(G절, 빈 문자열·중복 제거는 F16 불러오기 복구 규칙과 같게 한 뒤 `Commit`)
- `Editor/MainSceneStageMapMigration.cs` — 지역 줄 3개(`Region1`~`Region3`) 대신 줄 하나(`RegionRow`: 이름 `Text`, `◀`·`▶` 버튼, 선, 칸 = 지역 중 가장 많은 `stages` 수). **이미 있는 `Region1`~`Region3` 줄은 지운다**(이 도구가 만든 것 — 이름으로 찾아 `DestroyImmediate`). `RegionRow`와 그 자식은 이름으로 찾아 있으면 고치고 없을 때만 만든다(두 번 돌려도 한 벌). `UI_StageMapView` 직렬화 참조를 새 칸으로 채운다. `Main.unity`는 이 도구를 한 번 돌려 저장한다(손으로 고치지 않는다). 다른 판넬은 건드리지 않는다
- `App/PlayableProbe.StageMap.cs` — 판정 경로 절 진입점. `SlotView(id)`는 **켜진** 칸 중에서 찾는다. `StageMapRegionCount`·`StageMapSlotCount`는 지운다(뜻이 없어짐 — 기대 변경 허용 표)
- `tools/playable/route.json` — 판정 경로 절
- 새 `tools/playable/f18-region-flows.json` — 지역 확인 경로(판정 경로 절)

새 파일: `tools/playable/f18-region-flows.json`뿐. 새 C# 파일 없음.

## 서버 변경과 API 계약

없음 — 진행은 기기 안 저장(gdd "서버 없음"). 재화·순위·치팅 방지가 걸리지 않는다.

## 판정 경로

기본 경로 `tools/playable/route.json`의 G 번호·통과 조건(gdd 8절)은 그대로다. G2 "지도에서 1-1을 고르고 출전", G6 "1-2가 열려 있고 1-1은 깬 표시", G7 "1-1을 다시 출전"은 들판 한 줄만 보여도 같은 버튼으로 통과한다. 바뀌는 것은 지역 3줄·칸 30개를 보던 확인뿐이다.

| 단계 | 바꾸는 것 |
|---|---|
| `G2-map` | `expect`에서 `PlayableProbe.StageMapRegionCount == 3 && PlayableProbe.StageMapSlotCount == 30`을 `PlayableProbe.StageMapShownRegionName == "들판" && PlayableProbe.StageMapVisibleSlotCount == 10 && !PlayableProbe.IsStageMapSlotVisible("stage_2_1") && !PlayableProbe.IsStageMapPreviousRegionVisible && !PlayableProbe.IsStageMapNextRegionVisible`로 바꾼다. 나머지(`StageMapState("stage_2_1") == "Locked"` 포함 — 모델은 모든 칸을 계산한다)와 `per_size` 그대로 |
| `G6` | `expect` 끝에 `&& PlayableProbe.StageMapShownRegionName == "들판" && !PlayableProbe.IsStageMapNextRegionVisible` 더함(1-1만 깨서 숲길은 아직 없다) |
| `G7-map` | `expect` 끝에 `&& PlayableProbe.StageMapShownRegionName == "들판"` 더함 |
| 나머지 단계 | 그대로 |

지역 확인 경로 `tools/playable/f18-region-flows.json`(새, 실행: `python3 -B ./tools/playable.py --route tools/playable/f18-region-flows.json`). 버튼은 모두 사람이 누르는 같은 길이고 저장은 F15 임시 폴더 계약 그대로다.

| 단계 | do | wait | expect | capture |
|---|---|---|---|---|
| `R1-seed` | `PlayableProbe.SetClearedStagesForCheck("stage_1_1","stage_1_2","stage_1_3","stage_1_4","stage_1_5","stage_1_6","stage_1_7","stage_1_8","stage_1_9","stage_1_10");`(야영지에서) | — | `PlayableProbe.IsTempSave && PlayableProbe.IsStageClearedInProgress("stage_1_10")` | — |
| `R2-forest` | `PlayableProbe.PressLobbyToMap();` | `Screen == "StageMap"` | `StageMapShownRegionName == "숲길" && StageMapVisibleSlotCount == 10 && IsStageMapSlotVisible("stage_2_1") && !IsStageMapSlotVisible("stage_1_1") && StageMapState("stage_2_1") == "Open" && StageMapState("stage_2_2") == "Locked" && SelectedMapStage == "stage_2_1" && !CanPressStageMapDepart && StageMapInfoStateText == "준비 중" && IsStageMapPreviousRegionVisible && !IsStageMapNextRegionVisible && !IsStageMapSlotVisible("stage_3_1")` | `all` + `per_size`(G2-map과 같음) |
| `R3-back` | `PlayableProbe.PressStageMapPreviousRegion();` | — | `StageMapShownRegionName == "들판" && IsStageMapSlotVisible("stage_1_10") && IsMapSlotChecked("stage_1_10") && StageMapState(SelectedMapStage) == "Cleared" && StageMapDepartText == "다시 하기" && CanPressStageMapDepart && !IsStageMapPreviousRegionVisible && IsStageMapNextRegionVisible` | `all` |
| `R4-next` | `PlayableProbe.PressStageMapNextRegion();` | — | `StageMapShownRegionName == "숲길" && SelectedMapStage == "stage_2_1"` | — |
| `R5-reload` | `PlayableProbe.ReloadWithStage("stage_1_1");` 뒤 `PlayableProbe.PressLobbyToMap();` | `Screen == "StageMap"` | `StageMapShownRegionName == "숲길"`(장면을 다시 열어도 저장에서 다시 계산) | — |

(표의 `expect`는 줄이려고 `PlayableProbe.` 앞머리를 뺐다. 파일에는 붙인다. 단계를 나누는 위치는 구현이 `playable.py` 형식에 맞춰 정해도 되지만 단계별 기대는 줄이지 않는다.)

- 새 진입점(`#if UNITY_EDITOR`): `StageMapShownRegionName`(보이는 지역 이름 글자 — 화면 `Text` 값), `StageMapVisibleSlotCount`(켜진 칸 수), `IsStageMapSlotVisible(id)`(그 id의 칸이 켜져 있다 — `isActiveAndEnabled`), `IsStageMapPreviousRegionVisible`·`IsStageMapNextRegionVisible`(화살표 버튼 `isActiveAndEnabled && IsInteractable()`), `PressStageMapPreviousRegion()`·`PressStageMapNextRegion()`(버튼 `onClick`, 누를 수 없으면 예외), `SetClearedStagesForCheck(params string[] ids)`(G절).
- 지우는 진입점: `StageMapRegionCount`, `StageMapSlotCount`.
- 기대값의 지역 이름·스테이지 id는 경로 파일에만 쓴다(코드에는 없다 — AC10).

## 수용 기준

| 번호 | 기준 (확인할 수 있는 문장) | 확인 방법 | 확인 절차 |
|---|---|---|---|
| AC1 | 판정 경로 G1까지 통과: Play를 켜면 야영지에 대원 카드 4장이 보이고 `지도로` 버튼을 누를 수 있다(F16 그대로) | 플레이 | `python3 -B ./tools/playable.py` 같은 실행의 G1 pass |
| AC2 | 판정 경로 G2까지 통과: 처음 지도에 오면 지역 이름 `들판`과 칸 10개만 보이고(숲길 칸·이름 없음), `◀`·`▶`가 보이지 않으며, 1-1 열림·고름·`출전` 눌림, 1-1을 출전하면 장면을 다시 열지 않고 구역 1 웨이브 1 전투가 된다 | 플레이 | 같은 실행의 G2-map·G2 pass |
| AC3 | 판정 경로 G6까지 통과: 1-1을 깨고 상점에서 `지도로`를 누르면 여전히 `들판`만 보이고 `▶`가 없으며, 1-1 깸(✓)·1-2 열림(준비 중)·1-3 잠김(F16 그대로) | 플레이 | 같은 실행의 G6·G6-next pass |
| AC4 | 판정 경로 G7까지 통과(경로 전체): 장면을 다시 열어도 지도에 `들판`만 보이고 1-1을 `다시 하기`로 출전한다. 판정은 사람 저장 폴더를 읽거나 쓰지 않는다 | 플레이 | `python3 -B ./tools/playable.py`(옵션 없이) **종료 코드 0**, G7-map·G7 pass, 실행 전후 `persistentDataPath/save/` 파일 목록·수정 시각이 같음을 보고에 적는다 |
| AC5 | 들판 10번째를 깬 저장으로 지도에 오면 `숲길` 한 줄(칸 10개, `2-1` 열림·고름·`준비 중`·`출전` 꺼짐, `2-2` 잠김)만 보이고 들판·밤의 고원 칸과 `▶`는 보이지 않으며 `◀`가 보인다. `◀`를 누르면 `들판` 줄이 보이고 1-10에 ✓, 고른 칸은 깬 칸이고 버튼 `다시 하기`가 눌리며 `▶`가 보인다. `▶`를 누르면 다시 숲길·`2-1`이다. 장면을 다시 열어도 지도는 숲길부터 보인다. 판정용 임시 저장에서만 돈다 | 플레이 | `python3 -B ./tools/playable.py --route tools/playable/f18-region-flows.json` 종료 코드 0(R1~R5 pass), R2·R3 캡처를 직접 열어 본 목록(경로와 본 것)을 보고에 적는다 |
| AC6 | 나타난 지역 수: 지역 3곳 × 칸 10개에서 깬 목록 [] → 1, [1-1 … 1-9] → 1, [1-1 … 1-10] → 2, [1-1 … 1-10, 2-1 … 2-10] → 3, `[1-1, 2-1]` (앞 보스를 안 깼는데 다음 지역 첫 칸이 깸) → 2, `[2-1 … 2-10, 3-1]` (들판 보스를 안 깼지만 숲길·밤의 고원 첫 칸이 깸) → 3 — 깬 칸이 화면에서 사라지지 않게(B절) | 자동 테스트 | `StageMapMathTests.RevealedRegionCount`(케이스 6개, `StageMapMath.ResolveStates` 결과를 넣어 계산) |
| AC7 | 기본 고른 칸(보이는 지역 안): 출전 가능한 칸 중 가장 뒤, 없으면 잠기지 않은 칸 중 가장 뒤, 그것도 없으면 없음 + 경고 로그 1줄. 예(가짜 저장소 지역 2곳 × 칸 4개 a~d·e~h, 준비된 칸 a·b): [] → 보이는 지역 1, 고름 a. [a, b, c, d] → 보이는 지역 2, 고름 e(준비 안 됨), `CanDepart` 거짓, 로그 0줄. [a, b, c, d]에서 e 데이터 준비됨 → 고름 e, `CanDepart` 참. [a, b] → 보이는 지역 1, 고름 b | 자동 테스트 | `StageMapServiceTests.ShownRegionAndDefaultSelection`(가짜 `RegionRepository`·`StageRepository`) |
| AC8 | 지역 넘기기: 나타난 지역 2곳에서 처음 보이는 지역은 2번째, `CanShowPreviousRegion` 참·`CanShowNextRegion` 거짓. `ShowPreviousRegion()` → 1번째, 고른 칸은 1번째 지역 규칙대로, `CanShowNextRegion` 참. 1번째에서 `ShowPreviousRegion()`·나타난 마지막 지역에서 `ShowNextRegion()`은 경고 로그 뒤 그대로. 보이지 않는 지역의 칸 id로 `Select`하면 경고 로그 뒤 고른 칸 그대로. 지도를 떠났다 다시 들어오면(`Refresh`) 다시 가장 뒤 지역 | 자동 테스트 | `StageMapServiceTests.RegionPaging`(가짜 저장소) |
| AC9 | 지도 화면 글자와 보임: 보이는 지역 이름(` — 잠김` 꼬리 없음), 켜진 칸 수 = 보이는 지역 `stages` 수이고 나머지 칸 오브젝트는 꺼져 있다, 켜진 칸의 라벨·✓·자물쇠·`준비 중`·`보스`·정보 판넬 글자·`출전`/`다시 하기`가 F16 규칙대로, `◀`·`▶`가 D절 규칙대로 보이거나 숨는다(들판만: 둘 다 숨음 / 숲길 나타남·숲길 보임: `◀`만 / 들판 보임: `▶`만). `◀`·`▶` 버튼 `onClick`이 지역을 바꾼다 | 자동 테스트 | `StageMapPresenterTests.LabelsAndVisibleControlsFollowSelectionAndClearHistory`(고침 — 기대 변경 허용) + `StageMapPresenterTests.RegionArrowsFollowRevealedRegions`(새) |
| AC10 | 지역이 늘거나 스테이지를 더하는 일이 데이터 파일로 끝난다: 코드에 지역·스테이지 id, 칸 수 10, 지역 수 3이 없다 | 자동 테스트 | `grep -rnE --exclude='PlayableProbe*.cs' 'stage_[0-9]|"meadow"|"forest"|"highland"|"들판"|"숲길"' Assets/Game/02.Scripts` 0줄 + AC7·AC8 가짜 저장소(지역 2곳 × 칸 4개) 케이스 통과 |
| AC11 | 저장 형식이 바뀌지 않는다: F16 시절 저장(`clearedStageIdList` ["stage_1_1"])을 불러오면 그대로 읽히고 지도는 들판만 보인다. `ReplaceClearedStages(["stage_1_1", "", "stage_1_1", "stage_1_10"])` → 진행 모델과 저장 → 다시 불러온 값이 모두 ["stage_1_1", "stage_1_10"]. 저장 실패(F15 가짜 파일 시스템)면 진행 모델 그대로 | 자동 테스트 | `ProgressSettleTests.ReplaceClearedStagesRoundTrip`, `ProgressSettleTests.ReplaceClearedStagesSaveFailureKeepsModel`(새 케이스) |
| AC12 | `SetClearedStagesForCheck`는 판정용 임시 저장 폴더가 선택돼 있지 않으면 예외를 내고 진행·저장을 바꾸지 않는다 | 자동 테스트 | `PlayableProbeCheckTests.SetClearedStagesRequiresTempSave`(새 — `SessionState`의 `Playable.SaveDir`(F15 `PlayTestSaveDirectory` 키)이 빈 값일 때 예외) |
| AC13 | 장면 이행: `MainSceneStageMapMigration.ApplyToCanvas`를 같은 캔버스 복사본에 두 번 돌려도 `RegionRow` 한 벌·지역 이름 `Text` 하나·`◀`·`▶` 하나씩·칸 10개이고 `Region1`~`Region3`이 없으며 `UI_StageMapView`의 직렬화 참조가 모두 채워져 있다. 저장된 `Main.unity`도 같고 다른 판넬(`LobbyView`·`BattleHudView`·`PrepView`·`ResultView`·상점)은 그대로다 | 자동 테스트 | `StageMapMigrationTests.StoredAndRepeatedMigrationHaveOneCompleteMap`(고침 — 기대 변경 허용) |
| AC14 | 노치 기기에서 가장자리 UI가 가려지지 않고, 9:19.5·9:21·3:4 화면에서 지역 이름·화살표·칸·정보 판넬·버튼이 잘리거나 겹치지 않는다(가로 게임: 2340×1080·2520×1080·2048×1536) | 플레이 | 기본 경로 G2-map·G6과 지역 경로 R2의 `per_size`(4크기) pass + R2 4크기 캡처를 직접 열어 본 목록을 보고에 적는다 |
| AC15 | 지도에서 지금 지역만 보이고, 숲길이 나타났을 때와 들판으로 돌아가 다시 하는 길이 손으로도 헷갈리지 않는다 | 사람 | 디렉터가 사용자 플레이 확인에 넘긴다 |

### 기존 테스트

이 기능이 건드리는 흐름(지도 칸 상태·기본 고른 칸·지도 화면·장면 이행·판정 진입점)의 테스트를 `grep -rln "StageMap\|RegionRepository\|StageMapState\|StageMapSlotCount\|StageMapRegionCount" Assets/Game/Tests tools/playable`(걸린 파일: StageMapTests.cs, StageMapScreenTests.cs, UiArtLayoutTests.cs, ShopProgressTests.cs, StageDataLoadTests.cs, route.json)로 찾아 열고 마지막 기대를 새 흐름과 대조했다.

기대가 그대로인 것(열어 대조함):
- `StageMapMathTests.Resolve`·`ClearingMeadowOpensForestEntrance` — `ResolveStates`는 바꾸지 않는다(30칸 한 줄 상태, 1-10 깸 → 칸 10 `Open`·칸 11 `Locked`).
- `StageMapServiceTests.DepartBranches`·`ReloadFailureRestoresSelection` — 가짜 지역 a~d(지역 1)·e~h(지역 2). 이 케이스들은 a를 깬 뒤 지역 1의 b를 고르거나 a를 고르므로 보이는 지역(지역 1) 안이다 — 출전 갈림·복구 기대 그대로. **구현 단계는 이 두 테스트를 열어 고르는 칸이 지역 1 안인지 다시 확인하고, 아니면 멈추고 보고한다.**
- `StageSelectionTests`, `StageDepartPlannerTests`, `StageDepartStarterTests.ConsumeOnlyOnce`, `StageMapFlowTests.CampLoseShopAndFreshDeparture`·`RefuseDuringRunOrPendingSettlement`, `BuildSettingsTests.MainSceneInBuildList` — 단계 전이·출전·장면 목록은 바뀌지 않는다.
- `LobbyPresenterTests.CardsReflectSavedPartyAndLevels`, `PlayableNavigationPlanTests` — 야영지·버튼 순서는 바뀌지 않는다.
- `UiArtLayoutTests`(안전 영역 아래 판넬 이름에 `StageMapView`) — 판넬 이름 그대로.
- `ShopProgressTests`(392행 `OpenStageMap` 호출), `StageDataLoadTests.StartingStageAndRegionAgree` — 지역 데이터·단계 전이 그대로.
- `tools/check_data.py`·`--self-test` — 데이터 규칙 변경 없음.

기대 변경 허용(이 목록에 있는 것만 구현 단계가 기대값을 고칠 수 있다):

| 테스트 | 지금 기대(끝 상태·값) | 새 기대 | 이유(기획서 절) |
|---|---|---|---|
| `StageMapServiceTests.ArbitraryRegionSizeReadinessAndDefaultSelection`(StageMapTests.cs 93행) | a를 깬 뒤 `Select("h")`(지역 2 보스 칸)가 받아들여지고 `CanDepart` 거짓 + 출전 경고 1줄 | `Select("h")`는 보이는 지역(지역 1)에 없는 칸이라 경고 `[StageMapService] 보이는 지역에 없는 칸: h` 뒤 고른 칸 그대로(`b`). 그 뒤 `Depart()`는 고른 칸 b가 준비 안 됨이라 F16과 같은 출전 경고. `_map.Slots.Count == 8`·라벨 `2-3`·`Slots[7].IsBoss`·기본 고름 `a`/`b`는 그대로 | C절 `Select` |
| `StageMapMigrationTests.StoredAndRepeatedMigrationHaveOneCompleteMap`(38~41행) | 칸 30개, `Regions` 3개, `Region` 이름 자식 3개 | 칸 10개(지역 중 가장 많은 `stages` 수), 지역 이름 `Text` 1개, `RegionRow` 1개·`Region1`~`Region3` 0개, `◀`·`▶` 버튼 하나씩. 직렬화 참조 모두 채워짐·로비 글자·카드 경험치 줄 그대로 | F절, 클라 변경(이행) |
| `StageMapPresenterTests.LabelsAndVisibleControlsFollowSelectionAndClearHistory`(124~125행) | `view.Regions[1].text == "숲길 — 잠김"`, `view.Slots[12]` 라벨 `2-3` | 지역 이름 글자 `들판`(꼬리 없음), 숲길 칸은 보이지 않으므로 `2-3` 단언 대신 켜진 칸 수 10·`Slots[9]` 보스(그대로). 그 밖의 정보 판넬·✓·자물쇠·`준비 중` 단언은 `view.Slots[0..9]` 그대로 | F절 |
| 판정 경로 `G2-map` `expect`의 `StageMapRegionCount == 3 && StageMapSlotCount == 30` | 지역 3줄·칸 30개 | 판정 경로 절의 `들판`·칸 10·숲길 칸 숨음·화살표 숨음 | F절, 판정 경로 |
| 판정 진입점 `PlayableProbe.StageMapRegionCount`·`StageMapSlotCount` | 장면의 지역 줄 수·칸 수 | 지움(`StageMapShownRegionName`·`StageMapVisibleSlotCount`로) | 판정 경로 |

## 열린 질문

1. **테스트용 치트(A35)가 아직 없다.** gdd 11절 A35는 "지도 진행(깬 스테이지) 잠금 풀기, 에디터에서만"인데 지금 코드에 치트가 없다. F18은 새 잠금 종류를 더하지 않아(지역은 깬 스테이지에서 계산) 치트를 만들지 않고, 확인은 판정용 진입점으로 한다. 사람이 뒤쪽 지역을 바로 보려면 A35 치트를 따로 기능으로 만들지(어느 묶음에 넣을지) 정해 주세요.
2. 지도를 떠났다 오면 늘 가장 뒤 지역이 보인다(들판 1-3을 다시 한 뒤에도 숲길이 보임). 마지막으로 본 지역을 기억하게 할지 — 지금은 단순한 쪽을 골랐다.
3. 새 지역이 나타나는 순간의 연출(길이 이어지는 애니메이션, "숲길이 열렸습니다" 알림)은 넣지 않았다. 필요하면 나중 연출 묶음에서.
4. 지도 화면 모양은 디렉터 시안(F16 한 줄 + 화살표)이다(gdd 13절). 그림을 주시면 그대로 바꾼다.
