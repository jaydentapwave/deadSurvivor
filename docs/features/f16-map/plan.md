# F16 스테이지 지도·야영지 기획서

> **2026-12-17 개정안 · 구현 전** 로비에서 대원의 직업과 주력 능력치를 확인한다. 중간 상점 뒤에는 현재 원정을 유지한다. 마지막 상점을 닫은 뒤에만 원정을 끝낸다. [전직과 스킬](../class-advancement/notes.md)과 [구역 상점](../f15-shop/zone-shop.md)이 기준이다. 아래 이전 설계의 데이터·코드·검증 이력은 구판 기준이다.

- 상태: 초안 r2 (2026-11-30, 디렉터 실행 20261130-f16-map 1단계 시도 3 — 설계 검토 f16-design-r001·수정 확인 f16-design-fix-r001 반영, 끝 절)
- 서버 필요: 아니오
- 관련 문서: 게임 기획서 `docs/game/gdd.md` v3 — F16(S8·S14, V1·V6, C7), 판정 단계 G1·G2·G4(패배 뒤 길)·G6·G7, 가정 A3·A13·A15·A20·A30·A33. 앞 기능 `docs/features/f15-shop/plan.md`(승인 — `ProgressModel.ClearedStageIdList` 자리, 상점 `지도로` 버튼 자리), `f14-stage/plan.md`(승인 — `RunPhase.Map`·`PlayableStageOverride`·시험판), `f11-sideview/plan.md`(C1·C7 형식). 참고 분석 없음(배틀하트식 한 줄 지도는 gdd E7에 사용자 답으로 옮겨져 있다)
- 작업 규모: **L2** — 장면 단위로 한 번 정해지던 스테이지(`GameSceneLifetimeScope.cs:44`, `run_rules.stageId`)를 "지도에서 고른 스테이지"로 바꾸고, 그 값이 장면을 다시 열어도 남는 새 상태(장면 밖 스테이지 고르기 저장소)가 생긴다(`.ai/rules/work-levels.md` L2 "이미 있는 시스템의 상태 소유권·DI 구조 변경"). F14의 `PlayableStageOverride`를 이것으로 바꾼다. 결과가 달라지는 계산은 둘(상태 전이: 새 단계 `StageMap`과 출전 갈림, 수치 규칙: 해금·다시 하기 경험치)이다. **구현 전 `design-reviewer` 설계 검토 1회**, 마감 리뷰: `spec-reviewer`·`validator-client`·`algorithm-tester`(해금 상태 계산, 기본 선택, 출전 갈림, 다시 하기 경험치, 깬 목록 복구)

## 목표

야영지에서 대원 4명의 성장을 보고 지도로 나가, 지역 3곳 × 스테이지 10칸의 한 줄 길에서 열린 스테이지를 골라 출전하고, 깬 스테이지는 표시되고 다시 할 수 있다. 스테이지를 깨면 다음 칸이 열리고 이 진행이 기기에 남는다. 첫 판(F11~F16)의 판정 경로 G1~G7 전체가 한 번에 돈다.

## 참고 분석 요약

- 없음. 지도 구조(지역 3곳 × 10, 한 줄 길, 앞을 깨면 다음, 다시 하기, 지역 10번째 보스, 아레나는 별도 장소, 야영지가 시작점)는 사용자 답 gdd E7·S14 그대로다. 수치는 아래 우리 초안 값이다.

## 적용안

### A. 상태의 주인 (확장 — F15 진행 모델을 채운다)

| 상태 | 주인(쓰는 쪽) | 살아 있는 동안 |
|---|---|---|
| 깬 스테이지 목록 `ClearedStageIdList`(F15 자리) | `ProgressModel`(`ProgressService`만 쓴다). F16은 승리 정산 스냅숏에 넣는다 | 저장 파일 |
| 지도 칸 상태(잠김·열림·깸, 준비됨), 고른 칸 | **새 `StageMapModel`**(`StageMapService`만 쓴다). 칸 상태는 저장하지 않고 들어올 때마다 계산한다 | `StageMap` 단계에 있는 동안 |
| 장면을 열 때 쓸 스테이지 id, 열자마자 출전할지 | **새 `StageSelection`**(`Core/Utils/`, 정적 저장소 — 장면을 다시 열어도 남아야 해서. architecture 규칙상 바뀌는 정적 상태는 `Utils`·`Const`에만 둔다). 쓰는 쪽: `StageMapService.Depart`(다른 스테이지로 출전), 판정 `PlayableProbe.ReloadWithStage`. 읽는 쪽: `GameSceneLifetimeScope`(스테이지 등록), `StageDepartStarter`(열자마자 출전) | 앱 프로세스. `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]`에서 비운다(도메인 다시 읽기를 끈 에디터에서 지난 Play 값이 남지 않게) |
| 이번 판이 다시 하기인가 `IsReplay` | `RunModel` 새 칸(`RunService.StartRun`이 정한다) | 한 판 |

- 왜 장면 다시 열기인가: 스테이지가 지형·배치·`JudgmentTerrain`·`MeadowHillMath` 등록을 정하고(`GameSceneLifetimeScope.cs:44-50`), 이 모두가 장면 범위 한 번 만들기다. 판 중간에 바꾸려면 등록 구조 전체를 고쳐야 한다. 그래서 **지금 열린 장면의 스테이지와 다른 스테이지로 출전할 때만** 그 id로 장면을 다시 연다. 같은 스테이지면 장면 안에서 바로 출전한다(첫 판에서 들어갈 수 있는 스테이지는 1-1뿐이라 보통 이 길이다). 진행은 결과 진입·상점 거래 때 이미 저장되므로(F15) 다시 열어도 잃는 것이 없다.
- 시험판(F14 A33 `stage_1_1_trial`): 새 칸 `trialOf: "stage_1_1"`. **지도 칸 id** `MapStageId` = `trialOf`가 비어 있지 않으면 그 값, 아니면 자기 `id`. 지도·깬 목록·출전 갈림은 모두 `MapStageId`로 본다. 그래서 판정이 시험판을 연 장면에서 지도의 1-1을 고르면 장면 안에서 시험판으로 출전하고, 이기면 1-1이 깬 것으로 남는다(G5 → G6). 빌드에는 시험판을 여는 길이 없다(`ReloadWithStage`는 `#if UNITY_EDITOR`).

### B. 화면 흐름 (`RunPhase`에 `StageMap`을 더한다)

F14·F15: `Lobby`, `Battle`, `Map`(구역 맵 V7), `Prep`, `Result`, `Shop`. F16 새 단계 **`StageMap`**(V6 스테이지 지도 — F14의 `Map`(맵 안 구역 고르기)과 다른 화면이라 이름을 나눈다). `PlayableProbe.Screen`은 `"StageMap"`.

| 지금 | 누름(사람 입력) | 다음 | 서비스 |
|---|---|---|---|
| Lobby(V1) | `지도로` | StageMap | `RunService.OpenStageMap` |
| StageMap(V6) | `야영지로` | Lobby | `RunService.ReturnToLobby` |
| StageMap | `출전`/`다시 하기`(고른 칸이 출전 가능할 때만 눌림) | 같은 스테이지: Battle(시작 구역 웨이브 1) / 다른 스테이지: 장면 다시 열기 → 열자마자 Battle | `StageMapService.Depart` |
| Result 승리 | `상점으로` | Shop | F15 그대로 |
| Result 패배·포기, F15 `ReloadedExisting` | `지도로`(F15 `로비로`를 바꿈) | StageMap | `RunService.OpenStageMap` |
| 중간 Shop | 다음 구역 | Map | 전투 진행과 배낭 유지 |
| 마지막 Shop | 지도로 | StageMap | 지역 보상 도입 시 지역 보스만 보상 화면으로 |

- `OpenStageMap`은 Lobby·Result·마지막 Shop에서 받는다. Result에서는 F15 정산이 저장되기 전(미결 정산이 남음)이면 경고 로그 뒤 바꾸지 않는다(F15 버튼 잠금과 같은 조건). Result·마지막 Shop에서 떠날 때는 지금 `ReturnToLobby`가 하는 판 정리(`BagService.Clear`, 명령·선택 비우기 등 — F15 그대로)를 같은 함수(`LeaveRun`, private)로 한다.
- `ReturnToLobby`는 지금처럼 Result·Shop에서도 받고(기존 테스트가 쓰는 길 — 기존 테스트 절), StageMap에서도 받는다(판 정리 없음 — 판이 없다).
- `StartRun(seed, scale)`은 Lobby(기존 테스트 42곳이 쓰는 길)와 StageMap에서 받는다. 사람 화면에는 Lobby에서 바로 출전하는 버튼이 더는 없다.
- 다른 단계에서 부르면 경고 로그를 남기고 상태를 바꾸지 않는다(F14 방식).
- 패배 뒤: 지도에서 같은 칸이 그대로 열려 있어 바로 다시 출전할 수 있다(깬 목록에 넣지 않는다).
- 출전 전 정비(gdd 핵심 루프의 "출전 전 정비", V6 → V3)는 F16 범위(S8·S14·V1·V6·C7)에 없어 넣지 않는다. 배낭은 상점(F15)과 구역 맵 정비(F14)에서 고친다 — 열린 질문 1.

### C. 지도 칸 상태 (해금)

- 칸 순서: 지역을 `order` 오름차순, 지역 안은 `stages` 배열 순서 → 줄 하나(첫 판 데이터 30칸). 칸 번호 k = 0 … 29.
- 상태(순수 계산 `StageMapMath.ResolveStates(slotIdList, clearedSet)`):
  - `Cleared`: 그 id가 깬 목록에 있다
  - `Open`: 깨지 않았고 k == 0이거나 칸 k−1이 `Cleared`
  - `Locked`: 그 밖
  - 그래서 지역 10번째(지역 보스 칸)를 깨면 다음 지역 첫 칸이 열린다(S14). 깬 칸은 앞 칸 상태와 상관없이 `Cleared`이고 늘 다시 할 수 있다.
- 준비됨 `IsReady`: 그 id의 스테이지 데이터 파일이 있다(`StageRepository.Has(id)`). 상태와 따로 본다 — 1-1을 깨면 1-2는 `Open`이지만 데이터가 없어 `IsReady` 거짓 → 칸에 `준비 중`, 출전 버튼이 눌리지 않는다(A20). 1-2 데이터 파일을 넣으면 코드 변경 없이 출전할 수 있다.
- 출전 가능 = 고른 칸이 `Locked`가 아니고 `IsReady`.
- 지도에 들어올 때 기본으로 고른 칸: `Locked`가 아니고 `IsReady`인 칸 중 k가 가장 큰 칸(첫 실행: 1-1, 1-1을 깨고 1-2가 준비 중이면 1-1, 1-2 데이터가 생기면 1-2). 그런 칸이 없으면 고른 칸 없음 + 경고 로그(데이터 검사가 막는 상태).
- 잠긴 칸·준비 중 칸도 눌러 고를 수 있다(정보만 보이고 출전 버튼이 꺼진다).
- 깬 목록에 지역에 없는 id가 있으면 칸 계산에서 무시한다(경고 로그 한 번, 목록에서는 지우지 않는다 — 나중에 데이터가 바뀌어도 진행을 잃지 않게).

### D. 출전 갈림

`StageMapService.Depart()`(출전 가능일 때만, 아니면 경고 로그·그대로):
1. 고른 칸 id `s`, 지금 장면의 스테이지 `loaded = StageData.MapStageId`.
2. `s == loaded` → `RunService.StartRun(runSettings.Seed, runSettings.EnemyCountScale)` (장면 안, 지금 F15 출전 그대로: 배낭은 `ProgressModel`에서).
3. 아니면 `previous = StageSelection.Request(s, departOnLoad: true)` → `ISceneReloader.TryReloadActiveScene()`. 거짓(실패)이면 `StageSelection.Restore(previous)`(직전 id·출전 표시로)만 하고 StageMap에 그대로 남는다. **실패 로그는 재로더 한 곳**(실패 원인을 아는 쪽 — 아래 계약)이 남기고 `Depart()`는 로그를 남기지 않는다(복구만). 새 장면의 `GameSceneLifetimeScope`가 `StageSelection.StageId`로 스테이지를 등록하고, `StageDepartStarter`(`IStartable` — 모든 `Initialize` 뒤, 즉 F15 `ProgressService.Load`와 로비 그리기 뒤)가 `StageSelection.ConsumeDepartOnLoad()`가 참이면 Lobby에서 `StartRun`을 부른다.
- **장면 다시 열기 계약(D01)**: 에디터 Play에서는 지금 장면의 경로로 다시 연다(`EditorSceneManager.LoadSceneInPlayMode(SceneManager.GetActiveScene().path, new LoadSceneParameters(LoadSceneMode.Single))` — 빌드 목록과 상관없이 `Main.unity`가 열린다). 플레이어 빌드에서는 빌드 목록의 Main을 연다(`SceneManager.LoadScene(active.buildIndex)`). 2026-12-27부터 `ProjectSettings/EditorBuildSettings.asset`에는 `Assets/Game/01.Scene/Main.unity` 한 장면만 활성 상태로 둔다. 본편과 시험판은 모두 이 장면을 다시 연다. 실패(`buildIndex < 0`, 예외)는 숨기지 않고 **재로더가** 원인을 담은 오류 로그 1줄(`[SceneReloader] …`)을 남긴 뒤 거짓을 돌려준다. 부르는 쪽(`StageMapService.Depart`, 판정 `ReloadWithStage`)은 같은 실패를 다시 기록하지 않는다.
- 갈림 판단은 순수 함수 `StageDepartPlanner.Decide(selectedId, loadedMapStageId) → InScene | Reload`로 둔다.
- 장면 등록(`GameSceneLifetimeScope.cs:44`): 스테이지 id = `StageSelection.StageId`가 비어 있지 않으면 그것, 아니면 `run_rules.stageId`. F14의 `#if UNITY_EDITOR PlayableStageOverride.StageId` 분기와 `App/PlayableStageOverride.cs`는 지운다 — 판정의 `ReloadWithStage(id)`도 `StageSelection.Request(id, departOnLoad: false)` + 같은 `ISceneReloader`를 탄다(한 길, 실패면 같은 복구 뒤 예외).
- `StageSelection.Request`는 다시 열기 직전에만 부른다. 다시 연 뒤에도 값을 지우지 않는다(같은 장면을 또 다시 열 때 같은 스테이지 — F15 판정 `G5` 재로딩과 같은 뜻).

### E. 정산에 더하는 것 (F15 C절 정산 위에)

- 판 시작(`StartRun`): `RunModel.IsReplay` = 지금 스테이지의 `MapStageId`가 깬 목록에 있다.
- 경험치(A15 뒷부분, F15가 F16에 남긴 자리): 순서는 ① F15 그대로 `runExp = Kills × expPerKill + (승리면 stage.exp, 아니면 0)` ② 다시 하기면 `runExp = runExp × run_rules.replayExpPercent / 100`(정수, 내림) ③ F15 그대로 승리 `expGain = runExp`, 패배·포기 `expGain = runExp / 2`(내림). 영혼석은 줄이지 않는다(gdd L4 "깬 스테이지를 다시 해 영혼석·경험치를 모은다" — 영혼석은 처치에서 온다).
- 승리: 미결 정산 스냅숏의 `clearedStageIdList`에 `MapStageId`가 없으면 끝에 더한다(저장 성공 때 F15 규칙대로 반영 — 보상과 같은 한 번의 쓰기). 패배·포기는 더하지 않는다.
- F15 `ReloadedExisting`(다시 읽은 진행으로 바꾸고 이번 판 보상 없음)이면 깬 표시도 더하지 않는다(스냅숏을 버리므로 같이 버려진다).

### F. 불러오기 복구 (F15 G절 복구에 더함)

- `clearedStageIdList`: 빈 문자열·중복은 빠진다(처음 나온 것만 남는다). 지역에 없는 id는 남긴다(C절). 순서는 그대로.

### G. 화면

글자와 배치는 기존 HD-2D UI 그림(F15 상점·결과 판넬, 버튼 틀, F14 구역 맵의 ✓·자물쇠 표시)을 재사용한다. 새 그림 없음.

- **야영지 V1**(지금 `UI_LobbyView`): 대원 카드 4장(`이름 Lv N`·직업·HP/공격/방어 — 레벨 반영 값, F15), 시작 아이템 줄 그대로, **새 줄 `경험치 e/n`**(최대 레벨이면 `경험치 MAX`, `ProgressModel`과 영웅 레벨 표). 아래 가운데 버튼 글자 `출발` → **`지도로`**(같은 버튼 자리). 편성은 4명 고정(A3) — 고르기 없음.
- **지도 V6**(새 `UI_StageMapView`, `SafeArea` 아래, 기준 해상도는 지금 CanvasScaler 그대로):
  - 위 왼쪽 제목 `지도`.
  - 왼쪽 약 2/3: 지역 줄 3개(위에서 아래로 `order` 순). 줄마다 왼쪽 지역 이름(`들판`, 잠긴 지역은 `숲길 — 잠김`: 그 지역 첫 칸이 `Locked`), 칸 버튼 10개를 선 하나로 잇는다. 칸 글자 `1-1`(스테이지 `label`, 데이터가 없는 칸은 지역 `order`-칸 번호로 만든 `2-3` 형식), 상태 표시: 깸 ✓, 잠김 자물쇠 + 어둡게, 열림 밝게, 준비 중 `준비 중` 작은 글자, 10번째 칸은 큰 틀 + `보스`. 고른 칸은 테두리 강조. 칸은 모두 누를 수 있다.
  - 오른쪽 약 1/3 정보 판넬: `1-1 · 들판`, 상태 글자(`열림` / `깸 ✓` / `잠김 — 앞 스테이지를 깨면 열립니다` / `준비 중`), `적 슬라임·멧돼지 우두머리`(그 스테이지 모든 구역 웨이브의 몬스터를 처음 나온 순서로 중복 없이 — F14 구역 맵 미리보기의 적 유형 글자 함수를 재사용, 준비 중·데이터 없음이면 줄 숨김), `추천 레벨 N`(스테이지 새 칸 `recommendedLevel`, 데이터 없으면 숨김), 버튼 `출전`(고른 칸이 깬 칸이면 글자 `다시 하기`, 출전 가능이 아니면 `interactable` 거짓).
  - 아래 왼쪽 `야영지로`, 아래 오른쪽 `아레나 — 준비 중`(누를 수 없음, S15 자리만).
- 화면비(screen-layout): 1920×1080 기준, 2340×1080·2520×1080(노치 가로)·2048×1536(3:4)에서 지역 줄·칸·정보 판넬·버튼이 안전 영역 안이고 서로 겹치지 않는다. 3:4에서는 칸 사이 간격을 줄여 10칸이 한 줄에 든다(칸 버튼 터치 크기는 F14 구역 맵 칸과 같은 최소값 이상).

### H. 옛 코드 정리 (A31)

| 지우는 것·바꾸는 것 | 이유 |
|---|---|
| `LobbyPresenter.OnDepartClicked`(로비 → 바로 `StartRun`) | 로비에서 바로 출전하는 길이 없어진다. `OnToMapClicked`(→ `OpenStageMap`)로 바꾼다 |
| `App/PlayableStageOverride.cs`와 `GameSceneLifetimeScope`의 그 분기(F14) | D절 `StageSelection` 한 길로 |
| 장면의 로비 버튼 글자 `출발`(`Main.unity`) | `지도로` — 새 이행 도구(클라 변경 "장면 이행")가 바꾼다. `Editor/MainSceneBuilder.cs`는 장면이 이미 있으면 아무것도 쓰지 않고 돌아가므로(38행) 고치지 않는다 |
| F15 결과·상점의 `로비로`/`지도로(임시 로비)` 연결 | B절 표 |
| `RegionData.bossStage` 빈 값 | 지역 10번째 칸 id |

## 데이터 스키마

| 위치 | 이름 | 필드 | 타입 | 키/기본값 | 쓰는 쪽 → 읽는 쪽 |
|---|---|---|---|---|---|
| JSON `Data/Region/meadow.json`(지금) | 지역 1 | `stages` | string[10] | `stage_1_1` … `stage_1_10`(지금 1개 → 10개) | 기획 → `RegionRepository`·`StageMapService` |
| 〃 | 〃 | `bossStage` | string | `stage_1_10` (= `stages[9]`) | 기획 → 지도 보스 칸 표시 |
| JSON `Data/Region/forest.json`(새) | 지역 2 | `id` `forest`, `name` `숲길`, `order` 2, `background` `meadow_far`, `light` `day`, `stages` `stage_2_1`…`stage_2_10`, `bossStage` `stage_2_10` | 지금 형식 | 원경·빛은 S12(나중)까지 지역 1 값을 빌린다 | 〃 |
| JSON `Data/Region/highland.json`(새) | 지역 3 | `id` `highland`, `name` `밤의 고원`, `order` 3, 나머지 같은 규칙(`stage_3_*`) | 지금 형식 | 〃 | 〃 |
| JSON `Data/Stage/stage_1_1.json` | 스테이지 | `recommendedLevel` | int ≥ 1 | 1 | 기획 → 지도 정보 판넬 |
| 〃 | 〃 | `trialOf` | string | `""`(시험판만 값) | 기획 → `StageData.MapStageId` |
| JSON `Data/Stage/stage_1_1_trial.json`(F14) | 시험판 | `trialOf` | string | `stage_1_1` | 〃 |
| 〃 | 〃 | `recommendedLevel` | int ≥ 1 | 1 | 〃 |
| JSON `Data/Run/run_rules.json` | 판 규칙 | `replayExpPercent` | int 0~100 | 50 (A15 가정) | 기획 → `RunService` 정산 |
| 세이브 `progress.json`(F15) | 진행 | `clearedStageIdList` | string[] | 빈 목록. 승리 때 `MapStageId`를 끝에 더함, 중복 없음 | `ProgressService`(정산) → `StageMapService`, `RunService`(`IsReplay`) |

- 형식 버전은 F15 `version: 1` 그대로(칸이 이미 있다 — 형식 변경 아님).
- 데이터 검사(`tools/check_data.py`) 바뀌는 규칙:
  - 지역: 파일 1~3개, `order` 중복 없음·1부터 연속, `stages` 정확히 10개, 모든 지역을 합쳐 id 중복 없음, `bossStage == stages[9]`, `background`·`light`는 알려진 값(지금 `meadow_far`·`day`).
  - 지역 `stages`의 id에 스테이지 파일이 **없어도 된다**(준비 중 칸). 있으면 그 파일의 `region`·`order`가 지역과 칸 번호(1부터)와 같다. 첫 지역의 첫 칸은 파일이 있어야 한다.
  - 스테이지: `isTrial` 거짓이면 `trialOf == ""`이고 정확히 한 지역의 `stages`에 있다. `isTrial` 참이면 `trialOf`가 있는 스테이지 파일 id이고 같은 `region`·`order`이며 지역 `stages`에 없다. `recommendedLevel`은 1 이상 영웅 최대 레벨 이하.
  - `run_rules.replayExpPercent` 0~100 정수.
  - 지금 규칙 중 `bossStage != ""`이면 실패, `stages` 모든 id가 파일 있어야 함은 위로 바뀐다.

## 클라 변경

새 파일:
- `Core/Utils/StageSelection.cs` — 정적 저장소: `StageId`, `ShouldDepartOnLoad`, `Request(id, departOnLoad)`(직전 값을 돌려준다), `Restore(previous)`, `ConsumeDepartOnLoad()`, `Clear()`, `SubsystemRegistration`에서 `Clear`
- `Core/Scene/ISceneReloader.cs`, `Core/Scene/SceneReloader.cs` — 지금 장면 다시 열기(D절 "장면 다시 열기 계약"). 테스트는 가짜로 바꾼다
- `ProjectSettings/EditorBuildSettings.asset` — 장면 목록 끝에 `Assets/Game/01.Scene/Main.unity`(enabled) 더함. 예전 3D 장면 두 줄은 그대로(D01)
- `Features/StageMap/Model/StageMapModel.cs` — 칸 목록(id·지역·라벨·상태·준비됨·보스 칸), 고른 칸 `ReadOnlyReactiveProperty<string>`
- `Features/StageMap/Model/StageMapSlotState.cs` — `Locked`·`Open`·`Cleared`
- `Features/StageMap/Utils/StageMapMath.cs` — C절 상태 계산, 기본 고른 칸(순수)
- `Features/StageMap/Utils/StageDepartPlanner.cs` — D절 갈림(순수)
- `Features/StageMap/Service/StageMapService.cs` — `Refresh`(StageMap에 들어올 때), `Select(id)`, `CanDepart`, `Depart()`
- `Features/StageMap/Service/StageDepartStarter.cs` — `IStartable`, D절 3
- `Features/StageMap/Presenter/StageMapPresenter.cs` — 버튼 연결(`OnSlotClicked`, `OnDepartClicked`, `OnToLobbyClicked`), `UI_StageMapView.UpdateUI(...)` 한 번으로 갱신
- `Features/StageMap/View/UI_StageMapView.cs`, `UI_StageMapSlotView.cs`

수정:
- `App/GameSceneLifetimeScope.cs` — 44행 스테이지 id(D절), 새 등록(`StageMapModel`·`StageMapService`·`StageMapPresenter`·`UI_StageMapView`·`StageDepartStarter`·`ISceneReloader`), `PlayableStageOverride` 분기 지움
- `Features/Run/Model/RunPhase.cs`(`StageMap`), `RunModel.cs`(`IsReplay`), `Service/RunService.cs`(`OpenStageMap`, `ReturnToLobby`의 StageMap 허용, `StartRun`의 StageMap 허용과 `IsReplay`, E절 정산), `Data/RunRulesData.cs`(`replayExpPercent`), `Presenter/ResultPresenter.cs`·`View/UI_ResultView.cs`(패배·포기·`ReloadedExisting` 버튼 `지도로` → `OpenStageMap`)
- F15 상점 Presenter(`ShopPresenter`) — `지도로` → `OpenStageMap`
- `Features/Progress/Service/ProgressService.cs`(F15) — 정산 스냅숏에 깬 id, F절 복구
- `Features/Stage/Data/StageData.cs`(`recommendedLevel`, `trialOf`, `MapStageId`), `Data/RegionData.cs`(그대로 — 값만), `Registry/RegionRepository.cs`(`RegionDataList` — `LoadAllJson("Data/Region")`, `order` 순), `Registry/StageRepository.cs`(`Has(id)`), `Core/Resource/ResourceService.cs`(`HasJson(path)` — `Resources.Load<TextAsset>` 결과가 있는가)
- `Features/Party/Presenter/LobbyPresenter.cs`(`OnToMapClicked`, 경험치 줄), `View/UI_LobbyView.cs`·`UI_CharacterCardView.cs`(경험치 줄, 버튼 이름 `ToMapButton`)
- `UI/ScreenPresenter.cs` — `StageMap` 판넬 켜고 끄기
- **장면 이행(D02)**: 새 `Editor/MainSceneStageMapMigration.cs` — 지금 이행 도구(`MainSceneHudUiMigration`: Play 중이면 예외, `EditorSceneManager.OpenScene("Assets/Game/01.Scene/Main.unity")` → 캔버스마다 `ApplyToCanvas(canvas)` → `MarkSceneDirty`·`SaveScene`, 메뉴 `DeadSurvivor/…`) 방식을 따른다. `ApplyToCanvas`는 `SafeArea` 아래 `StageMapView`를 이름으로 찾아 **있으면 그것을 고치고 없을 때만 만든다**(칸 30개·지역 줄 3개·정보 판넬·버튼·자물쇠·✓ 자식도 이름으로 찾기 → 없을 때만 만들기). `UI_StageMapView`·`UI_StageMapSlotView`의 직렬화 참조를 `SerializedObject`로 채우고, `LobbyView`의 버튼 글자를 `지도로`로 바꾼다. **로비 카드 4장(`UI_CharacterCardView`)마다 경험치 `Text`(이름 `ExpText`)를 이름으로 찾아 없을 때만 만들고, 카드의 새 직렬화 칸(`expText`)에 연결한다**(G절 `경험치 e/n` 줄). 글자 모양은 `MainSceneHudUiMigration`의 글꼴·색 상수를 쓴다. 기존 장면의 다른 자식은 건드리지 않는다. `Main.unity`는 이 도구를 한 번 돌려 저장한다(손으로 고치지 않는다). F15가 상점 판넬을 같은 방식의 이행 도구로 더했으면 그 파일 옆에 둔다. `MainSceneBuilder.cs`는 고치지 않는다
- `App/PlayableProbe.cs` — 판정 경로 절 진입점
- `tools/check_data.py` — 데이터 스키마 절 규칙과 자체 시험 반례
- `tools/playable/route.json` — 판정 경로 절
- 데이터: 위 표

## 서버 변경과 API 계약

없음 — 진행은 기기 안 저장(gdd "서버 없음", F15 저장 그대로). 재화·순위·치팅 방지가 걸리지 않는다.

## 판정 경로

`tools/playable/route.json`의 G 번호는 게임 기획서 8절 그대로다. **F16이 마지막 기능이라 `python3 -B ./tools/playable.py`(옵션 없이)가 종료 코드 0으로 끝나야 한다** — `NotImplemented` 단계가 남지 않는다. 버튼은 모두 사람이 누르는 같은 길(버튼 `onClick`, 누를 수 없으면 예외 — playable-check)이다. 저장은 F15 임시 폴더 계약 그대로(실행기가 Play 전에 `SessionState`에 넣고 끝나면 지운다). 기대는 앞 값과 비교하는 상대 값이다.

| 단계 | 바꾸는 것 | 비고 |
|---|---|---|
| G1 | `name`을 `시작: 야영지, 대원 카드 4장, 지도로 버튼이 눌리는 상태`로. `wait`에 `&& PlayableProbe.LobbyMainButtonText == "지도로"` 더함(F15 `IsTempSave`·`SoulStones == 0` 그대로). `CanDepart`는 "로비 아래 버튼이 눌린다"로 뜻만 바뀐다 | 고침 |
| `G2-map`(새) | `do: PlayableProbe.PressLobbyToMap();` → `wait: Screen == "StageMap"` → `expect: PlayableProbe.StageMapRegionCount == 3 && PlayableProbe.StageMapSlotCount == 30 && PlayableProbe.StageMapState("stage_1_1") == "Open" && PlayableProbe.StageMapState("stage_1_2") == "Locked" && PlayableProbe.StageMapState("stage_2_1") == "Locked" && !PlayableProbe.IsMapSlotLockVisible("stage_1_1") && PlayableProbe.IsMapSlotLockVisible("stage_1_2") && PlayableProbe.IsMapSlotLockVisible("stage_1_3") && !PlayableProbe.IsMapSlotChecked("stage_1_1") && PlayableProbe.SelectedMapStage == "stage_1_1" && PlayableProbe.CanPressStageMapDepart && PlayableProbe.StageMapDepartText == "출전" && !PlayableProbe.IsArenaButtonInteractable` → `capture: "all"` → `per_size: {"do": "PlayableProbe.RefreshLayout();", "expect": "PlayableProbe.IsStageMapInsideSafeArea && !PlayableProbe.StageMapElementsOverlap"}` | 새로 |
| G2 | `do`를 `PlayableProbe.ArmSceneLoadCount(); PlayableProbe.TapStageMapSlot("stage_1_1"); PlayableProbe.PressStageMapDepart();`로. `wait`의 지금 조건(전투·`stage_1_1`·구역 1·웨이브 1·생존 4·F14 남은 적) 그대로 + `&& PlayableProbe.SceneLoadCount == PlayableProbe.ArmedSceneLoadCount`(장면 안 출전) | 고침 |
| G3…G4 | 그대로(F14·F15). G4 끝 `expect`의 `ResultButtonText == "로비로"`(F15) → `== "지도로"` | 고침 |
| `G4-map`(새) | `do: PlayableProbe.PressResultNext();` → `wait: Screen == "StageMap"` → `expect: PlayableProbe.StageMapState("stage_1_1") == "Open" && PlayableProbe.SelectedMapStage == "stage_1_1"`(패배는 깬 표시가 없고 같은 칸을 다시 고를 수 있다) | 새로 |
| `G5-reload` | F14 그대로(`ReloadWithStage("stage_1_1_trial")` → Lobby). 이제 `StageSelection` 길 | 진입점 속만 바뀜 |
| `G5-depart` | `PressDepart()`가 로비 `지도로` → 지도에서 `LoadedMapStage`(시험판이면 `stage_1_1`) 칸 누름 → `출전`을 차례로 누른다(옛 경로 파일도 그대로 돈다). `wait`에 `&& PlayableProbe.StageId == "stage_1_1_trial"` 더함 | 진입점 속만 바뀜 |
| G5-…G5-sell | 그대로(F14·F15) | — |
| `G5-tolobby`(F15) | **지운다** — 상점에서 나가는 길은 G6가 본다 | 지움 |
| `G5`(F15 재로딩 단계) | 내용을 `G7-reload`로 옮기고, `G5`는 `expect: PlayableProbe.Screen == "Shop" && PlayableProbe.LastSellPrice > 0 && PlayableProbe.HasItem(PlayableProbe.LastBoughtItemId)`만 남긴다(G5 묶음의 끝 표시) | 고침 |
| G6 | `do: PlayableProbe.ArmSceneLoadCount(); PlayableProbe.PressShopToMap();` → `wait: Screen == "StageMap"`, `timeout` 10 → `expect: PlayableProbe.SceneLoadCount == PlayableProbe.ArmedSceneLoadCount && PlayableProbe.StageMapState("stage_1_1") == "Cleared" && PlayableProbe.IsMapSlotChecked("stage_1_1") && PlayableProbe.StageMapState("stage_1_2") == "Open" && !PlayableProbe.IsMapSlotLockVisible("stage_1_2") && PlayableProbe.IsMapSlotReadyLabelVisible("stage_1_2") && !PlayableProbe.IsStageReady("stage_1_2") && PlayableProbe.StageMapState("stage_1_3") == "Locked" && PlayableProbe.IsMapSlotLockVisible("stage_1_3") && !PlayableProbe.IsMapSlotLockVisible("stage_1_1") && PlayableProbe.IsStageClearedInProgress("stage_1_1") && PlayableProbe.SelectedMapStage == "stage_1_1" && PlayableProbe.StageMapDepartText == "다시 하기"` → `capture: "all"` → `per_size` G2-map과 같음 | `NotImplemented` → 채움 |
| `G6-next`(새) | `do: PlayableProbe.TapStageMapSlot("stage_1_2");` → `expect: PlayableProbe.SelectedMapStage == "stage_1_2" && !PlayableProbe.CanPressStageMapDepart && PlayableProbe.StageMapInfoStateText == "준비 중"` → `capture: "all"` | 새로 — **1-2 데이터가 없을 때 "1-2가 열려 있다"는 칸 상태 `Open` + 준비 중 표시 + 출전 버튼 꺼짐으로 본다** |
| `G7-lobby`(새, F15 `G5-tolobby`의 카드 검사를 옮김) | `do: PlayableProbe.ArmSceneLoadCount(); PlayableProbe.PressStageMapToLobby();`(버튼 `onClick`) → `wait: Screen == "Lobby"`, `timeout` 10 → `expect: PlayableProbe.SceneLoadCount == PlayableProbe.ArmedSceneLoadCount && PlayableProbe.LobbyCardName(0) == PlayableProbe.ExpectedLobbyCardName(0) && PlayableProbe.LobbyMainButtonText == "지도로"`(장면을 다시 열지 않고 버튼만으로 야영지에 왔고, 카드는 진행 모델 이름·레벨로 만든 기대값과 같다) | 새로 |
| `G7-reload`(새, F15 `G5` 내용) | `do: PlayableProbe.ArmPersistCheck(); PlayableProbe.ReloadWithStage("stage_1_1");`(로비에서 — F15 그대로 `ArmedExpectedLobbyCardName(0)` 보관) → `wait`·`expect` F15 `G5` 그대로 + `&& PlayableProbe.IsStageClearedInProgress("stage_1_1")`(다시 연 장면에서도 깬 목록이 남음) | F15 단계 옮김 |
| `G7-map`(새) | `do: PlayableProbe.PressLobbyToMap();` → `wait: Screen == "StageMap"` → `expect: PlayableProbe.StageMapState("stage_1_1") == "Cleared" && PlayableProbe.StageMapState("stage_1_2") == "Open"`(저장에서 다시 계산) | 새로 |
| G7 | `do: PlayableProbe.ArmBagSnapshot(); PlayableProbe.ArmSceneLoadCount(); PlayableProbe.TapStageMapSlot("stage_1_1"); PlayableProbe.PressStageMapDepart();`(`ArmBagSnapshot` = 출전 직전 `ProgressModel`에서 대원별 배낭을 **목록 순서 그대로** `uid`·`itemId`·`grade`·`exp`·`rotation`·`x`·`y`로 보관 — 읽기만) → `wait: Screen == "Battle" && StageId == "stage_1_1" && ZoneOrder == 1 && Wave == 1`, `timeout` 30 → `expect: PlayableProbe.Kills == 0 && PlayableProbe.AliveCount == 4 && PlayableProbe.IsReplay && PlayableProbe.BagMatchesArmedSnapshot && PlayableProbe.ArmedBagItemCount > 0 && PlayableProbe.HasItem(PlayableProbe.LastBoughtItemId) && PlayableProbe.SceneLoadCount == PlayableProbe.ArmedSceneLoadCount` → `capture: "all"` | `NotImplemented` → 채움. 경로 끝 |

- 새 진입점(`#if UNITY_EDITOR`): `LobbyMainButtonText`, `PressLobbyToMap()`(로비 버튼 `onClick`), `StageMapRegionCount`, `StageMapSlotCount`, `StageMapState(id)`(`"Locked"`·`"Open"`·`"Cleared"`), `IsStageReady(id)`, `IsMapSlotChecked(id)`(칸의 ✓가 보인다), `IsMapSlotLockVisible(id)`(그 칸 버튼 아래 실제 자물쇠 `Image`의 `isActiveAndEnabled` — 칸 상태 값이 아니라 화면에 그려지는 것. 오브젝트가 켜져 있어도 컴포넌트가 꺼져 있으면 거짓), `IsMapSlotReadyLabelVisible(id)`(`준비 중` 글자 `Text`의 `isActiveAndEnabled`), `SelectedMapStage`, `TapStageMapSlot(id)`(칸 버튼 `onClick`), `CanPressStageMapDepart`, `StageMapDepartText`, `StageMapInfoStateText`, `PressStageMapDepart()`, `PressStageMapToLobby()`, `IsArenaButtonInteractable`, `IsStageMapInsideSafeArea`, `StageMapElementsOverlap`, `IsStageClearedInProgress(id)`(`ProgressModel` 깬 목록), `LoadedMapStage`, `IsReplay`, `ArmBagSnapshot()`, `ArmedBagItemCount`, `BagMatchesArmedSnapshot`, `LobbyCardName(i)`·`ExpectedLobbyCardName(i)`·`ArmPersistCheck()`(F15 그대로).
- `BagMatchesArmedSnapshot`(D04): 전투 진입 뒤 **실제 판 안 `BagModel`** 을 대원별로 읽어 보관값과 대원마다 개수·순서·`uid`·`itemId`·`grade`·`rotation`·`x`·`y`가 모두 같고, `exp`도 전투 쪽은 늘 판 안 `BagItem.Exp`(F15가 더한 칸)를 읽어 보관값과 같아야 참이다(진행 모델에서 다시 읽는 분기는 없다 — 다르면 거짓). 다른 대원 가방에 있거나 순서가 바뀌어도 거짓. 실패하면 어긋난 첫 항목(대원·순서·칸 이름·두 값)을 경고 로그로 남긴다.
- 바뀌는 진입점: `PressDepart()`(위 표), `ReloadWithStage(id)`(D절 길), `PressToLobby()`(옛 경로용 — 아래).
- **`PressToLobby()`(D06)**: 지금 화면에서 야영지까지 실제 버튼을 차례로 누른다. 순서는 순수 함수 `PlayableNavigationPlan.ToLobby(phase, outcome, isReloadedExisting)`가 정한다: 승리 결과 → `상점으로` → 상점 `지도로` → 지도 `야영지로`, 패배·포기 결과와 `ReloadedExisting` 결과 → `지도로` → `야영지로`, Shop → `지도로` → `야영지로`, StageMap → `야영지로`, Lobby → 누르지 않음, Battle·Map·Prep → 예외. 단계마다 버튼이 눌릴 수 없으면(F15 미결 정산 잠금 포함) 예외, 끝에 `Screen == "Lobby"`가 아니면 예외. 그래서 `f1-flows.json:64`처럼 승리 결과 직후 `PressToLobby(); PressDepart();`도 상점을 거쳐 이어진다.
- 실행 시간: G7은 다시 하기 첫 웨이브 진입까지만이라 F15 경로보다 짧게 늘어난다(재로딩 1회 — F15에도 있던 것).

## 수용 기준

| 번호 | 기준 (확인할 수 있는 문장) | 확인 방법 | 확인 절차 |
|---|---|---|---|
| AC1 | 판정 경로 G1까지 통과: Play를 켜면 야영지에 대원 카드 4장이 보이고 아래 버튼 글자가 `지도로`이며 누를 수 있다. 첫 파일 접근부터 임시 저장 폴더다(F15) | 플레이 | `python3 -B ./tools/playable.py` 같은 실행의 G1 pass |
| AC2 | 판정 경로 G2까지 통과: `지도로`를 누르면 지도에 지역 3줄·칸 30개, 1-1 열림·고름·`출전` 눌림·자물쇠 없음, 1-2와 숲길 첫 칸 잠김(1-2·1-3 칸에 자물쇠가 실제로 보임), 아레나 버튼은 꺼져 있고, 1-1을 눌러 `출전`하면 장면을 다시 열지 않고 1-1 구역 1 웨이브 1 전투(생존 4)가 된다 | 플레이 | 같은 실행의 G2-map·G2 pass |
| AC3 | 패배 뒤 흐름: 패배 결과 버튼 글자가 `지도로`이고 누르면 지도에서 1-1이 깨지 않은 열림 칸으로 다시 골라져 있다 | 플레이 | 같은 실행의 G4·G4-map pass |
| AC4 | 판정 경로 G6까지 통과: 시험판으로 이긴 뒤 상점의 `지도로` 버튼만으로(장면 다시 열기 없음) 지도에 오면 1-1은 깸(✓)·고름·버튼 `다시 하기`, 1-2는 열림(같은 칸 버튼의 자물쇠가 G2와 달리 사라지고 `준비 중` 글자가 보임)이지만 준비 중(1-2를 고르면 상태 글자 `준비 중`, `출전` 꺼짐), 1-3은 잠김(자물쇠가 계속 보임)이고, 진행 모델의 깬 목록에 `stage_1_1`이 있다 | 플레이 | 같은 실행의 G6·G6-next pass |
| AC5 | 판정 경로 G7까지 통과(경로 전체): 지도에서 `야영지로` 버튼만으로(장면 다시 열기 없음) 야영지에 오면 카드 글자가 진행 모델 기대값과 같고, 장면을 다시 열어도 지갑·산 아이템·영웅 레벨·카드 글자(F15)와 깬 목록이 남고, 지도에서 1-1을 `다시 하기`로 출전하면 구역 1 웨이브 1·처치 0·생존 4·다시 하기 판이고 실제 판 안 가방이 출전 직전 진행 모델과 대원별 순서·`uid`·`itemId`·`grade`·`exp`·`rotation`·`x`·`y`까지 같다(아이템 1개 이상). 판정은 사람 저장 폴더를 읽거나 쓰지 않는다 | 플레이 | `python3 -B ./tools/playable.py`(옵션 없이) **종료 코드 0**, G7-lobby·G7-reload·G7-map·G7 pass, 실행 전후 `persistentDataPath/save/` 파일 목록·수정 시각이 같음과 실행 뒤 `SessionState.GetString("Playable.SaveDir", "") == ""`를 보고에 적는다 |
| AC6 | 지도 칸 상태: 깬 목록 [] → 1-1만 열림·나머지 잠김. [1-1] → 1-1 깸, 1-2 열림. [1-1 … 1-10] → 2-1 열림, 2-2 잠김. `[1-1, 1-3]` (앞이 빈 저장) → 1-1·1-3 깸, 1-2 열림, 1-4 열림. 지역에 없는 id `stage_9_9`가 섞여도 칸 상태가 같다(목록에서 지우지 않음) | 자동 테스트 | `StageMapMathTests`(케이스 5개) |
| AC7 | 준비됨과 기본 고른 칸: 데이터 파일이 있는 칸만 `IsReady`. 기본 고른 칸 = 잠기지 않고 준비된 칸 중 가장 뒤 — [] → 1-1, [1-1]이고 1-2 파일 없음 → 1-1, [1-1]이고 1-2 파일 있음(가짜 저장소) → 1-2. 잠긴 칸·준비 중 칸을 고르면 `CanDepart` 거짓, `Depart()`는 경고 로그 뒤 아무것도 하지 않는다 | 자동 테스트 | `StageMapServiceTests`(가짜 `StageRepository.Has`) |
| AC8 | 출전 갈림: 고른 칸 == 지금 장면의 `MapStageId`이면 `StartRun`(Battle, 다시 열기 호출 0회). 다르면 `StageSelection` = (그 id, 열자마자 출전)이고 가짜 `ISceneReloader` 호출 1회, `StartRun` 0회. 시험판 장면(`trialOf` = 1-1)에서 1-1을 고르면 장면 안. 새 장면에서 `StageDepartStarter.Start`는 출전 표시가 참일 때만 `StartRun`을 한 번 부르고 표시를 지운다(두 번째 `Start`는 출전하지 않음). 장면 등록은 `StageSelection.StageId`가 있으면 그 스테이지, 없으면 `run_rules.stageId` | 자동 테스트 | `StageDepartPlannerTests`, `StageMapServiceTests.DepartBranches`, `StageDepartStarterTests`, `StageSelectionTests`(비우기 포함). `StageSelection`을 건드리는 픽스처는 모두 `[SetUp]`·`[TearDown]`에서 `StageSelection.Clear()`를 불러 기본 스테이지 사례가 실행 순서와 상관없이 같다(S01) |
| AC9 | 단계 전이: Lobby → `OpenStageMap` → StageMap, StageMap → `ReturnToLobby` → Lobby, StageMap → `StartRun` → Battle, 패배·포기 Result → `OpenStageMap` → StageMap(가방 정리 — `BagModel` 비움), Shop → `OpenStageMap` → StageMap, 승리 Result에서 미결 정산이 남았으면 `OpenStageMap`이 거절(경고, 단계 그대로). Battle·Map·Prep에서 `OpenStageMap`은 경고·그대로. StageMap에서 다시 출전하면 첫 구역 웨이브 1·처치 0·이번 판 영혼석 0이고 가방은 진행 모델 그대로 | 자동 테스트 | `StageMapFlowTests` |
| AC10 | 깬 표시와 다시 하기 경험치: 첫 승리 → 저장된 깬 목록에 `MapStageId`가 한 번 들어간다(시험판 승리도 `stage_1_1`). 같은 스테이지 두 번째 승리 → 목록 그대로(중복 없음), 그 판 `IsReplay` 참, 경험치는 E절 순서(예: `expPerKill` 1, `stage.exp` 20 — 첫 승리 처치 10 → 10 + 20 = 30, 다시 하기 승리 처치 10 → 30 × 50 / 100 = 15, 다시 하기 패배 처치 7 → 7 × 50 / 100 = 3 → `/2` = 1, 첫 판 패배 처치 7 → 7 / 2 = 3). 영혼석은 다시 하기에도 그대로. 패배·포기는 깬 목록에 넣지 않는다. 정산 저장이 실패하면(F15 가짜 파일 시스템) 깬 목록도 메모리·디스크 모두 그대로이고 `다시 저장` 성공 때 한 번만 들어간다. `ReloadedExisting`이면 들어가지 않는다 | 자동 테스트 | `ProgressSettleTests`에 케이스 더함(`ClearedStageAddedOnceOnWin`, `ReplayExpIsHalved`, `LoseDoesNotClear`, `SaveFailureKeepsClearedList`, `ReloadedExistingDoesNotClear`) |
| AC11 | 불러오기 복구: `clearedStageIdList` ["stage_1_1", "", "stage_1_1", "stage_9_9"] → ["stage_1_1", "stage_9_9"], 저장 → 불러오기 뒤 같다 | 자동 테스트 | `SaveLoadRecoveryTests`(F15 파일)에 케이스 더함 |
| AC12 | 야영지 카드: 카드마다 `이름 Lv N`·직업·레벨 반영 HP/공격/방어·시작 아이템·`경험치 e/n`(최대 레벨이면 `경험치 MAX`)이 진행 모델 값대로 나오고, 아래 버튼 글자가 `지도로`다 | 자동 테스트 | `LobbyPresenterTests`(View에 넘기는 `UpdateUI` 인자 비교 — 레벨 1·경험치 0, 레벨 2·경험치 3, 최대 레벨) |
| AC13 | 지도 글자: 칸 라벨(`1-1`, 데이터 없는 칸 `2-3`), ✓·자물쇠·`준비 중`·`보스`(10번째), 지역 이름과 잠긴 지역 `숲길 — 잠김`, 정보 판넬 `1-1 · 들판`·상태 글자 4종·`적 …`(처음 나온 순서, 중복 없음)·`추천 레벨 1`(데이터 없으면 숨김)·버튼 `출전`/`다시 하기`가 상태대로 | 자동 테스트 | `StageMapPresenterTests`(`UpdateUI` 인자 비교) |
| AC14 | 노치 기기에서 가장자리 UI가 가려지지 않고, 9:19.5·9:21·3:4 화면에서 지도 칸 30개·정보 판넬·버튼이 잘리거나 겹치지 않는다(가로 게임이므로 2340×1080·2520×1080·2048×1536) | 플레이 | 마감 실행의 G2-map·G6 `per_size`(4크기) pass + 캡처 4장을 직접 열어 본 목록을 보고에 적는다 |
| AC15 | 데이터 검사가 지역 3개·칸 10개·`bossStage`·준비 중 칸·시험판 `trialOf`·`recommendedLevel`·`replayExpPercent`를 보고 지금 데이터에서 통과하고, 반례(칸 9개, 두 지역에 같은 id, `bossStage`가 10번째가 아님, 첫 칸 파일 없음, 파일 있는 칸의 `order`가 칸 번호와 다름, 시험판 `trialOf`가 없는 스테이지, 일반 스테이지가 어느 지역에도 없음, `replayExpPercent` 101)에서 0이 아닌 종료 코드 | 자동 테스트 | `python3 -B ./tools/check_data.py` exit 0, `python3 -B ./tools/check_data.py --self-test` exit 0(반례 8개를 자체 시험에 더함) |
| AC16 | 스테이지 하나를 더 넣는 일이 데이터 파일 추가로 끝난다: 코드에 지역·스테이지 id, 칸 수 10, 지역 수 3이 없다 | 자동 테스트 | `grep -rnE --exclude='PlayableProbe*.cs' 'stage_[0-9]|"meadow"|"forest"|"highland"' Assets/Game/02.Scripts` 0줄(Probe는 경로 파일이 넘긴 id만 받는다) + `StageMapServiceTests`에 가짜 저장소로 지역 2개 × 칸 4개 케이스 |
| AC18 | 장면 다시 열기 실패: 가짜 `ISceneReloader`가 거짓을 돌려주면 `StageSelection`의 id·출전 표시가 요청 전 값(빈 값·거짓, 또는 `stage_1_1_trial`·거짓)으로 돌아가고 단계는 StageMap 그대로이고 `StageMapService`가 남기는 로그는 0줄(가짜 재로더는 로그를 남기지 않으므로 `LogAssert.NoUnexpectedReceived` 통과 — 실패 로그 주인은 `SceneReloader` 하나). `EditorBuildSettings`의 장면 목록에 `Assets/Game/01.Scene/Main.unity`가 enabled로 있고 예전 3D 장면 2개도 그대로 있다 | 자동 테스트 | `StageMapServiceTests.ReloadFailureRestoresSelection`, `BuildSettingsTests.MainSceneInBuildList`(`EditorBuildSettings.scenes` 읽기) |
| AC19 | 장면 이행: `MainSceneStageMapMigration.ApplyToCanvas`를 같은 캔버스 복사본에 두 번 돌려도 `StageMapView`·칸 30개·지역 줄 3개가 한 벌뿐이고, `UI_StageMapView`의 직렬화 참조가 모두 채워져 있고, 로비 버튼 글자가 `지도로`이며, 로비 카드 4장마다 `ExpText`가 하나뿐이고 그 카드의 `expText` 칸에 연결돼 있다. 저장된 `Main.unity`에도 같은 것이 한 벌 있고(카드마다 연결된 경험치 줄 하나) 다른 판넬(`LobbyView`·`BattleHudView`·`PrepView`·`ResultView`, F15 상점)이 그대로 있다 | 자동 테스트 | `StageMapMigrationTests`(캔버스 복사본에 두 번 적용 — `UiArtLayoutTests`의 캔버스 복사 방식, `Main.unity` 열어 개수·참조 확인) |
| AC20 | `PressToLobby()` 순서: 승리 결과 → 상점 → 지도 → 야영지, 패배·포기·`ReloadedExisting` 결과 → 지도 → 야영지, 상점·지도에서 시작해도 야영지에서 끝난다. 순서대로 같은 Presenter 메서드를 부르면 두 출발 상태(승리 결과, 패배 결과) 모두 Lobby에서 끝난다. Battle에서 부르면 예외 | 자동 테스트 | `PlayableNavigationPlanTests`(계획 표 비교 + 테스트 판 문맥에서 계획의 단계마다 버튼과 같은 Presenter 메서드를 불러 끝 단계 Lobby) |
| AC17 | 지도에서 칸을 고르고 출전하는 흐름이 손으로도 막힘 없이 읽힌다(잠긴 칸·준비 중 칸이 왜 못 들어가는지 보인다) | 사람 | 디렉터가 사용자 플레이 확인에 넘긴다 |

### 기존 테스트

F14·F15가 아직 구현되지 않아(지금 `RunPhase`에 `Map`·`Shop`이 없다, 커밋 `4686a6ee`) 그 기능의 새 테스트는 열어 볼 수 없다(7-4). 아래는 지금 테스트를 `grep -rln "Lobby\|ReturnToLobby\|ScreenPresenter\|RegionData\|RegionRepository\|bossStage\|DepartButton\|OnDepartClicked\|PlayableStageOverride"`(`Assets/Game/Tests/EditMode`)로 찾아 열고 마지막 기대를 새 흐름과 대조한 결과와, F14·F15 기획서가 만들기로 한 테스트를 기획서 문장으로 대조한 결과다. **구현 단계는 F15가 합쳐진 뒤 같은 grep에 `"로비로"\|RunPhase.Shop\|ResultButtonText\|ShopToMap\|clearedStageIdList\|PlayableStageOverride`를 더해 다시 돌려, 아래 표에 없는데 기대가 달라지는 테스트가 나오면 멈추고 보고한다.**

기대가 그대로인 것(지금 코드에서 열어 대조함): `RunServiceTests.ReturnToLobbyThenNewRunStartsFresh`·`CommandServiceTests.ReturnAndNewRunResetSelectionAndCommands`·`CombatWaveTests.NewRunStartsWithZeroCooldownsCountsAndFullHp`·`BagServiceTests.ClearOnLobby`(Result → `ReturnToLobby` → Lobby → `StartRun` — B절에서 두 호출 모두 그 단계에서 그대로 받는다), `DQRenderBoundaryIntegrationTests`(`SetPhase(RunPhase.Lobby)` 직접 세팅), `HudUiSceneTests.LobbyMeetsTextTouchAndArtContract`(로비 판넬의 글자·터치·마스크 계약 — 버튼 글자 값은 보지 않는다), `StageDataLoadTests` 14행(1-1이 지역 `stages`에 있다 — 10개가 돼도 참), `UiArtLayoutTests`의 판넬 이름 네 개 단언(그대로 있다 — 아래 표에서 하나를 더한다).

기대 변경 허용(이 목록에 있는 것만 구현 단계가 기대값을 고칠 수 있다):

| 테스트 | 지금 기대(끝 상태·값) | 새 기대 | 이유(기획서 절) |
|---|---|---|---|
| `UiArtLayoutTests`(안전 영역 아래 판넬 이름 목록, 260행) | `LobbyView`·`BattleHudView`·`PrepView`·`ResultView`가 `SafeArea` 아래 | 목록에 `StageMapView` 더함(F14·F15가 더한 판넬 이름은 그대로) | G절 지도 |
| `tools/check_data.py --self-test`의 지역 반례 `없는 스테이지`(`stages`에 `missing` 추가) | `stages` 참조 오류로 실패 | 칸 수 11개로 실패(여전히 0이 아닌 종료, 실패 문구의 칸 이름 `stages` 그대로) | 데이터 스키마 — 없는 파일 허용 |
| `tools/check_data.py`의 지역 규칙(`bossStage != ""`이면 실패, 모든 id 파일 필요) | 지금 규칙 | 데이터 스키마 절 규칙 | 데이터 스키마 |
| `ResultPresenterTests`(F14가 만들고 F15가 케이스를 더함)의 패배·포기 버튼 글자 | `로비로` | `지도로` | B절 |
| 〃 결과 버튼을 누른 뒤 단계를 보는 케이스(F15 패배 → Lobby) | Lobby | StageMap | B절 |
| `ProgressSettleTests.RereadExistingDiscardsPendingSnapshot`(F15)의 결과 버튼 글자 단언(있으면) | `로비로`만 | `지도로`만 | B절 |
| `ShopPresenterTests`·`ShopFlowTests`(F15)에서 `지도로` 버튼을 누른 뒤 단계 단언(있으면) | Lobby | StageMap. `ReturnToLobby`를 직접 부르는 케이스는 그대로 Lobby | B절 |
| F15 `SaveLoadRecoveryTests`·`SaveRoundTripTests`에서 `clearedStageIdList`의 빈 문자열·중복을 그대로 남긴다고 단언하는 것(있으면) | 읽은 그대로 | F절 복구 뒤 값 | F절 |
| F14 `StageDataLoadTests`·`RunStageFlowTests`에서 로비 출전을 `LobbyPresenter.OnDepartClicked`로 부르는 준비 코드(있으면) | — | 준비 코드만 `RunService.StartRun` 직접 호출로(끝 기대 그대로) | H절 |
| F15 판정 경로 `G5-tolobby`(F15 AC1: 상점 `지도로` 버튼만으로 로비, 장면 다시 열기 수 그대로, `LobbyCardName(0) == ExpectedLobbyCardName(0)`) | 상점 → Lobby | 지움. 버튼만으로·다시 열기 없음은 **G6**(상점 → 지도), 카드 글자 대조와 버튼만으로 야영지는 **G7-lobby**(지도 → 야영지)가 맡는다 | B절, 판정 경로 |
| F15 판정 경로 `G5`(F15 AC2: 재로딩 뒤 지갑·산 아이템·판 아이템 없음·영웅 레벨·카드 글자, `IsTempSave`) | `G5` 단계에서 재로딩 | **G7-reload**로 옮김(같은 `wait`·`expect` + 깬 목록). `G5`는 상점 사고팔기 끝 표시만. F15 AC1의 `--until G5`는 이제 G5-sell까지와 그 끝 표시를 뜻하고, F15 AC1·AC2 전체는 F16 AC5(옵션 없는 실행 종료 코드 0)가 덮는다 | 판정 경로 |
| F14 `PlayableStageOverride`를 쓰는 테스트(있으면) | 덮어쓰기 id로 장면 등록 | 같은 기대를 `StageSelection.Request(id, false)`로 준비 | D절 |

## 열린 질문

1. 출전 전 정비(gdd 핵심 루프 "출전 전 정비", V6 → V3, V1 → V3)를 지도나 야영지에 열지: F16 범위(gdd 7절 F16 = S8·S14·V1·V6·C7)에 V3가 없어 넣지 않았다. 지금은 상점과 구역 맵에서만 배낭을 고친다. 필요하면 다음 묶음에서 버튼 하나로 연다.
2. 다시 하기 경험치 50%(A15 "줄인다"의 값)와 영혼석은 줄이지 않는 것 — 가정 값이다.
3. 숲길·밤의 고원의 원경·빛은 지역별 빛(S12, 나중)까지 들판 값을 빌린다(스테이지 데이터도 없어 화면에 쓰이지 않는다).

## L2 소비처·어셈블리 계약

`Assets/Game/02.Scripts`는 지금 어셈블리 하나(Game)다(테스트는 EditMode 어셈블리). 새 폴더도 같은 어셈블리. 참조 방향: App → Features·Core, Features → Core, Core는 Features를 모른다.

| 파일·줄(기존/신규) | 현재 계약 | 변경 후 계약 | 소속 | 허용 참조 → 호출 | 경계에서 할 일·반례 |
|---|---|---|---|---|---|
| `App/GameSceneLifetimeScope.cs:44` | `StageRepository.Get(run_rules.stageId)`(F14: 에디터 덮어쓰기 우선) | `StageSelection.StageId`가 비어 있지 않으면 그것, 아니면 `run_rules.stageId`. 덮어쓰기 분기 지움 | Game(App) | App → Core/Scene | 값이 있는데 파일이 없으면 `ResourceService.LoadJson`의 지금 오류 그대로(숨기지 않음). 반례: 지난 Play 값이 남지 않음(`SubsystemRegistration` 비우기) |
| 신규 `Core/Utils/StageSelection.cs` | — | 정적 `StageId`·출전 표시. `Request`(직전 값 반환)·`Restore`·`ConsumeDepartOnLoad`·`Clear` | Game(Core) | 참조 없음(UnityEngine만) | `ConsumeDepartOnLoad`는 한 번만 참. 다시 열기 실패 뒤 직전 값으로 돌아감 |
| 신규 `Core/Scene/SceneReloader.cs` | — | `ISceneReloader.TryReloadActiveScene()` — 에디터: `EditorSceneManager.LoadSceneInPlayMode(active.path, Single)`, 플레이어: `SceneManager.LoadScene(active.buildIndex)`(Main이 빌드 목록에 있다) | Game(Core) | UnityEngine.SceneManagement, (에디터만) `UnityEditor.SceneManagement`, `GameLogger` | `buildIndex < 0`(플레이어)·예외 → 오류 로그 + 거짓. 테스트는 가짜 |
| `ProjectSettings/EditorBuildSettings.asset:7` | 예전 3D 장면 2개(`Map046_Full`, `DeadSurvivor`)만 | 끝에 `Assets/Game/01.Scene/Main.unity`(enabled) 더함. 예전 두 줄은 그대로 | 프로젝트 설정 | — | 플레이어 빌드에서 Main을 다시 열 수 있다 |
| `Features/Run/Service/RunService.cs`(`StartRun`·`ReturnToLobby`, F15 정산) | Lobby에서 출전, Result·Shop에서 로비 | B절 단계 표, E절 `IsReplay`·경험치·깬 id | Game | Features/Run → Progress(F15 그대로 받기), Stage 데이터 | 미결 정산 중 `OpenStageMap` 거절, 다시 하기 판의 경험치 내림 |
| `Features/Progress/Service/ProgressService.cs`(F15) | 깬 목록 읽은 그대로 | 승리 스냅숏에 `MapStageId`(중복 없음), F절 복구 | Game | Progress는 Run·StageMap을 참조하지 않는다(값만 받는다 — F15 방향 그대로) | 저장 실패 시 목록 그대로 |
| 신규 `Features/StageMap/Service/StageMapService.cs` | — | 칸 계산·고르기·출전 | Game | StageMap → Run(`RunService.StartRun`), Progress(읽기), Stage 저장소, Core/Scene | 순환 의존 없음: Run·Progress·Stage는 StageMap을 모른다 |
| 신규 `Features/StageMap/Service/StageDepartStarter.cs` | — | `IStartable` | Game | → `RunService`, `RunSettingsModel`, Core/Scene | `Start`가 `ProgressService.Load`(F15 장면 시작 진입점) 뒤에 돈다 — VContainer `IInitializable` 전부 뒤 `IStartable` |
| `App/PlayableProbe.cs`(`ReloadWithStage`) | F14: 덮어쓰기 정적 값 + 장면 다시 열기 | `StageSelection.Request(id, false)` + `ISceneReloader` | Game(App, `#if UNITY_EDITOR`) | App → 모두 읽기, 버튼 `onClick` | 버튼이 `!interactable`이면 예외 |

## 설계 검토 반영 (f16-design-r001, FAIL → r1)

검토 파일: `.director/evidence/20261130-f16-map/reviews/f16-design-r001.md`.

| 지적 | 고친 곳 | 고친 내용 |
|---|---|---|
| D01 `Main.unity`가 빌드 목록에 없어 `buildIndex`로 다시 열 수 없음, 실패 뒤 복구 없음 | D절 "장면 다시 열기 계약"·출전 3번, 클라 변경, L2 표(`SceneReloader`·`EditorBuildSettings.asset`), AC18 | 에디터는 지금 장면 경로로 `LoadSceneInPlayMode`, 플레이어는 빌드 목록의 Main. `EditorBuildSettings.asset`에 Main을 더하고 예전 3D 장면 둘은 그대로. 실패하면 직전 `StageSelection` id·출전 표시로 되돌리고 StageMap에 남는다 |
| D02 `MainSceneBuilder`는 장면이 있으면 아무것도 쓰지 않음 | H절 표, 클라 변경 "장면 이행", AC19 | 새 `MainSceneStageMapMigration`이 `MainSceneHudUiMigration` 방식(장면 열기 → 캔버스마다 적용 → 저장)으로 이름으로 찾아 없을 때만 만들고 직렬화 참조를 채운다. 두 번 돌려도 한 벌. `MainSceneBuilder`는 고치지 않는다 |
| D03 재로딩 전 야영지 카드 검사가 빠짐 | 판정 경로 `G7-lobby`·`G7-reload`, AC5, 기대 변경 표 | `G7-lobby`를 독립 단계로: 버튼만으로 야영지, 장면 로드 수 그대로, `LobbyCardName(0) == ExpectedLobbyCardName(0)`. 그 뒤 `G7-reload`에서 `ArmPersistCheck()` → 재로딩. F15 `G5-tolobby`·`G5` 검사가 G6·G7-lobby·G7-reload로 옮겨진 것을 기대 변경 표에 적음 |
| D04 가방 비교가 id·등급만, 진행 모델끼리 | 판정 경로 G7·`BagMatchesArmedSnapshot` 정의, AC5 | 출전 직전 `ProgressModel`과 전투 진입 뒤 실제 `BagModel`을 대원별 순서·`uid`·`itemId`·`grade`·`exp`·`rotation`·`x`·`y`로 대조, 아이템 1개 이상 |
| D05 해금 표시가 틀려도 통과 | 판정 경로 G2-map·G6, 새 진입점 `IsMapSlotLockVisible`·`IsMapSlotReadyLabelVisible`, AC2·AC4 | 같은 칸 버튼의 실제 자물쇠: G2-map에서 1-2·1-3 보임, G6에서 1-2 숨김(준비 중 글자 보임)·1-3 계속 보임·1-1 없음 |
| D06 `PressToLobby()`가 승리 결과에서 끊김 | 판정 경로 절 `PressToLobby()`, AC20 | `PlayableNavigationPlan.ToLobby`가 승리(결과 → 상점 → 지도 → 야영지)와 패배·포기·`ReloadedExisting`(결과 → 지도 → 야영지)을 나누고, 두 출발 상태에서 끝이 Lobby인지 자동 테스트 |
| S01(후속) `StageSelection` 정적 값이 테스트 사이에 남음 | AC8 절차 | `StageSelection`을 건드리는 픽스처는 `[SetUp]`·`[TearDown]`에서 `Clear()` |
| (스스로) 바뀌는 정적 상태의 자리 | A절, 클라 변경, L2 표 | architecture 규칙(바뀌는 `static`은 `Utils`·`Const`에만)에 맞춰 `StageSelection`을 `Core/Utils/`로 옮김 |
| fix-r001 D01 실패 로그가 재로더와 `Depart()` 두 곳(AC18 한 줄과 충돌) | D절 출전 3번·"장면 다시 열기 계약", AC18 | 로그 주인은 `SceneReloader`(원인을 아는 쪽) 하나. `Depart()`·`ReloadWithStage`는 복구만, 로그 없음. AC18은 가짜 재로더에서 `StageMapService` 로그 0줄 |
| fix-r001 D02 로비 카드 경험치 `Text` 생성·연결 이행이 빠짐 | 클라 변경 "장면 이행", AC19 | 이행 도구가 카드 4장마다 `ExpText`를 없을 때만 만들고 `expText` 칸에 연결. 두 번 적용·저장된 Main에서 카드마다 연결된 줄 하나 |
| fix-r001 D04 전투 가방 `exp`를 진행 모델에서 읽는 분기 | 판정 경로 `BagMatchesArmedSnapshot` | 전투 쪽은 늘 `BagItem.Exp`, 다르면 거짓 |
| fix-r001 D05 자물쇠·`준비 중`을 `activeInHierarchy`로 봄 | 새 진입점 `IsMapSlotLockVisible`·`IsMapSlotReadyLabelVisible` | `Image`·`Text`의 `isActiveAndEnabled` |
| fix-r001 S02(후속) 경험치가 F15 공식(처치 × `expPerKill` + 승리 보너스)과 어긋남 | E절, AC10 | F15 `runExp`를 먼저 계산 → 다시 하기 50% → 패배·포기 절반. AC10 예시를 그 순서로 |
