# F14 등장과 스테이지 진행 기획서

- 상태: 초안 r1 (2026-11-30, 승인 대기 — 디렉터가 게임 단위 진행 규칙으로 대신). r1: 구현 전 설계 검토 `f14-design-r001`(FAIL, 필수 D01~D10, 후속 S01·S02)을 반영 — 끝의 "설계 검토 반영 (r1)" 절
- 서버 필요: 아니오
- 관련 문서: [게임 기획서](../../game/gdd.md) v3 F14(S3 등장, S4, S7, S19 맵 끝 구역 보스, S20, C1·C3·C8 우두머리, V4, V7), 기둥 P1·P3, 0.1절 E1·E5·E6·E12, 3절 R2, 6절 V2·V3·V4·V7, 9절 M1~M3, 가정 A11·A13·A25~A28·A30·A31·A33. 판정 단계 G2(조건 한 줄)·G3·G4·G5(승리 부분까지 — "판정 경로" 절). 앞 기능 [F11](../f11-sideview/plan.md)(스테이지·구역 데이터, `ZoneTravelService`, F14로 넘긴 것), [F12](../f12-command/plan.md)(명령), [F13](../f13-combat/plan.md)(기본 공격·스킬·어그로 — 이 기획서는 F13 기획서대로 코드가 생긴다고 보고 쓴다). 참고 분석 `docs/research/battleheart-분석-2026-11-29.md`(읽기 전용, 비교 참고만)
- 구현 작업 규모: **L2** — 이유는 "작업 규모" 절. 구현 전 `design-reviewer` 설계 검토가 필요하다
- 구현: Codex(다음 단계는 이 기획서만 읽는다). 마감 리뷰: Opus
- 기준 코드: 커밋 `1ae92393`(F12 구현 끝). **F13 구현이 같은 레포에서 동시에 돈다** — F13이 바꾸는 이름(`MonsterTargetRule`, `Monster.AggroMember`·`TauntSeconds`, `BasicAttackMath`, `CommandModel.HasMovedThisStep`, `PlayableBot`의 스킬, `TestRunContext` 보조)은 F13 기획서의 이름으로 적었다. 실제 이름·줄이 다르면 구현 단계가 실제 이름으로 읽고 보고에 적는다(뜻은 바꾸지 않는다)

## 목표
적이 화면 양옆에서 몇 마리씩 들어오고, 웨이브를 다 잡으면 다음 웨이브, 구역을 다 깨면 맵(V7)에서 다음 구역을 골라 나아가 끝 구역 보스를 쓰러뜨리면 승리한다. 모두 쓰러지면 즉시 패배다.
v1의 대량 생성·시간 웨이브·버닝 타임·재배치·웨이브 끝 전리품·무료 부활을 지우고(A31), 스테이지 데이터의 구역 웨이브(C1)로 판이 돈다.

## 참고 분석 요약
- 한 스테이지는 몇 개의 웨이브로 되고, 적은 화면 양옆에서 걸어 들어온다 (기억 표기, 분석 문서). → 우리: 웨이브마다 등장 방향(`left`·`right`·`both`)을 데이터로.
- 적 수가 적고 하나하나가 단단해 "누구를 누구에게 붙일지"가 판단이 된다 (관찰·해석). → 우리: 웨이브당 3~12마리(M2), 체력 배수로 단단하게.
- 우두머리는 어그로를 흔들어 사람이 다시 개입해야 하는 순간을 만든다 (관찰·해석, F13 참고 요약에서 F14로 넘어옴). → 우리: 보스 패턴 `roar`(어그로 초기화).
- 참고 게임의 이름·그림·수치는 옮기지 않는다. 아래 수치는 우리 몬스터·대원 데이터에서 새로 정한 가정이다.

## 적용안

### 가져올 것 / 버릴 것 / 바꿀 것
- 가져올 것: 원근 화면 밖 놓기(`PerspectivePlacementMath`, `MonsterSpawnService.ResolvePlacement`의 방향 광선), 웨이브 배수로 HP·피해 곱하기(`AddMonster`), 판 시드에서 갈라 쓰는 난수(A11), 고정 걸음(`RunService.AdvanceFrame`), F11 구역 이동(`ZoneTravelService`), 지금 정비 화면(`UI_PrepView`·`BagPresenter`)과 결과 화면(`UI_ResultView`)
- 버릴 것: v1 정규·버닝 생성과 생성 방향 비율(`heading`), 재배치(`MonsterRecycleService`), 시간 웨이브(`Data/Wave/*.json`·`WaveRepository`·남은 시간·버닝), 웨이브 끝 전리품(`LootService`), 무료 부활(`ReviveService`), F11 임시 "다음 구역 ▶" 버튼 — "옛 코드 정리" 절
- 바꿀 것: 판의 단계에 `Map`(V7)을 더하고, 웨이브 끝은 "시간이 다 됨"이 아니라 "다 잡음", 판 끝은 "마지막 웨이브"가 아니라 "보스 구역 클리어"

### 기존 시스템과의 관계
확장 + 교체. 판 진행의 주인은 그대로 `RunService`(`RunModel`을 쓰는 유일한 곳). 구역 상태(잠김·열림·클리어)는 새 `Features/Stage/Model/ZoneMapModel` + `Service/ZoneMapService`가 가진다(Stage 도메인, `ZoneTravelModel` 옆). 등장은 `MonsterSpawnService`를 새 규칙으로 고쳐 쓴다(새 서비스를 만들지 않는다 — 생성·놓기·난수가 이미 여기 있다). 맵 화면은 새 `Features/Stage/Presenter/ZoneMapPresenter` + `View/UI_ZoneMapView`.

### A. 판의 단계와 넘어가는 길 (S4, S20)

`RunPhase`: `Lobby`, `Battle`, **`Map`(새로)**, `Prep`(V3 정비 — 이제 맵에서만 연다), `Result`. `PlayableProbe.Screen`은 이 이름 그대로다(`"Map"`).

| 지금 단계 | 일 | 다음 단계 | 하는 곳 |
|---|---|---|---|
| Lobby | 출전(`StartRun`) | Battle — 시작 구역 웨이브 1 | `RunService.StartRun` |
| Battle | 생존 0(⑥) | Result(패배) | `RunService.Step` |
| Battle | 웨이브 클리어, 구역에 다음 웨이브가 있다 | Battle — 쉼 `waveGapSeconds` 뒤 다음 웨이브 | `Step` ⑦⑧ |
| Battle | 구역의 마지막 웨이브 클리어, 구역 `kind` ≠ `boss` | Map | `Step` ⑦ |
| Battle | 보스 구역의 마지막 웨이브 클리어 | Result(승리) | `Step` ⑦ |
| Battle(일시정지 중) | 포기(일시정지 때만 보이는 "포기" 버튼) | Result(패배, 포기) | `RunService.Abandon` |
| Map | "배낭 정비" | Prep | `RunService.OpenPrep` |
| Prep | "맵으로"(지금 "다음 웨이브" 버튼 자리) | Map | `RunService.ReturnToMap` |
| Map | "출발"(고른 구역이 열림) | Battle — 이동 또는 바로 놓기 → 도착하면 웨이브 1 | `RunService.Depart(zoneId)` |
| Map | "포기" | Result(패배, 포기) | `RunService.Abandon` |
| Result | "상점으로" | Lobby (**F14 임시**: F15가 상점 V5로 바꾼다) | `RunService.ReturnToLobby` |

- 다른 단계에서 부르면 경고 로그를 남기고 상태를 바꾸지 않는다(지금 `NextWave`·`ReturnToLobby`와 같은 방식).
- 포기 = 패배와 같은 보상(A28·A16). F14에는 보상이 없으므로 결과 `Outcome = Lose`에 `IsAbandoned = true`만 남긴다(F15가 절반 보상에 쓴다).
- 맵·정비·결과에서는 걸음이 돌지 않는다(지금 `AdvanceFrame`의 Battle 조건 그대로). 맵에 들어갈 때 모든 명령을 `None`으로, 고르기를 해제한다(`CommandService.ResetForRun`과 같은 초기화 — 이름은 F12 실제 함수). **구역 클리어 걸음(⑦)에 아군 투사체·폭발(`CombatService.ClearProjectiles` — `CombatModel`만 비운다)과 몬스터·적 투사체(`MonsterService.ClearMonsters` → `MonsterModel.Clear`, 몬스터 목록과 `EnemyShotList`를 함께 비운다)를 둘 다 비운다.** 마지막 몬스터가 죽어도 적 탄환은 날고 있을 수 있어(⑤ `EnemyShotService.Tick`), 비우지 않으면 맵 뒤 출발한 이동 걸음에 대원을 맞힌다. 결과(⑥ 패배·보스 클리어 승리·포기)로 갈 때도 같은 둘을 비운다(지금 `EndRun`과 같다).
- **쓰러진 대원(S7·A30)**: 판 안에서는 살아나지 않는다(부활 길을 지운다). 맵·정비에서도 HP 0 그대로이고, 이동할 때는 F11 규칙대로 도착 걸음에 도착 자리로 옮겨진다. 스테이지가 끝나면(승리·패배·포기) 모두 돌아온다 — 다음 `StartRun`의 `CreateParty`가 HP를 채운다(지금 그대로). 구역 사이 HP는 차지 않는다(A25).

### B. 한 걸음의 순서 (Battle)

`RunService.Step(dt)` — 지금 ①②의 남은 시간·버닝 계산을 지우고 아래로 바꾼다.

1. ① 전투 시간: `TotalBattleSeconds += dt`(Battle 걸음만 — 이동·웨이브 쉼 포함, 일시정지·맵·정비 제외)
2. ② 등장: `!IsTraveling`이고 웨이브가 열려 있으면 `MonsterSpawnService.Tick(dt)`(C절)
3. ③ `CommandService.Step` → ③-1 `ZoneTravelService.Step` (이 걸음에 이동이 끝났으면 "도착" 표시)
4. ④⑤ 전투·몬스터(지금 `StepCombat` + F13) — 보스 패턴은 ⑤ 몬스터 행동 안(D절)
5. ⑥ 생존 0 → 패배. **같은 걸음에 웨이브 클리어와 겹쳐도 패배가 먼저**(지금 규칙 그대로)
6. ⑦ 웨이브 클리어 판정: 웨이브가 열려 있고 `SpawnTarget > 0`이고 `SpawnedCount == SpawnTarget`이고 살아 있는 몬스터 0 → 웨이브 닫음 → (A절 표) 다음 웨이브 쉼 시작 / Map / Result(승리)
7. ⑧ 쉼: **걸음 수로 센다.** 쉼을 시작할 때 `GapStepsLeft = max(1, round(waveGapSeconds × stepsPerSecond))`(`stepsPerSecond` = 지금 `AdvanceFrame`의 `Math.Round(1 / simStep)` = 30 → 2.0초 = 60, 정수. 양수 쉼이 0걸음으로 반올림되면(예: 0.01초 → 0) 1걸음 — 클리어 다음 걸음에 열린다). 쉼 중이면 걸음마다 `GapStepsLeft -= 1`, 0이 된 걸음에 다음 웨이브를 연다. **⑦에서 쉼을 시작한 걸음에는 ⑧을 건너뛴다** — 클리어 걸음을 0번이라 하면 60번째 걸음에 웨이브가 열리고 61번째 걸음 ②에서 첫 몬스터가 나온다. float 초를 빼서 0과 비교하지 않는다(float 잔차로 61번째에 열린다)
8. ⑨ 도착: ③-1에서 도착한 걸음이면 그 구역의 웨이브 1을 연다

- 웨이브를 "연다" = `Wave = n`, `MonsterSpawnService.BeginWave(zoneWave, enemyCountScale)`, `CombatService.PrepareWave()`(F13 초기화 자리 그대로). 첫 몬스터는 **연 걸음의 다음 걸음** ②에서 나온다(시계 0).
- **누적 걸음 보존**: 지금 `BeginWave`의 `_accumulatedSteps = 0d`(`RunService.cs:229`)를 지운다. Battle 안에서 웨이브를 여는 것(쉼 끝 ⑧, 도착 ⑨)은 `AdvanceFrame`의 반복 안에서 일어나므로, 그 프레임의 남은 걸음은 그대로 이어서 돈다. 누적은 `StartRun`과 Battle을 떠날 때(지금 `AdvanceFrame`의 "Battle이 아니면 버림")만 0이 된다. `Depart`(Map → Battle)는 이미 0인 상태에서 시작한다. 그래서 쉼 경계를 가로지르는 긴 프레임 하나와 같은 총 시간을 짧은 프레임 여럿으로 준 것이 같은 걸음 번호에 웨이브를 열고 첫 몬스터를 낸다(AC8).
- `SpawnTarget == 0`인 웨이브(시험의 `enemyCountScale` 0)는 끝나지 않는다 — 적 없이 다른 규칙을 시험하는 지금 EditMode 시험들(`StartRun(seed, 0)` 42곳)이 Battle에 머물게 하는 규칙이다. 실제 데이터는 `count ≥ 1`이라 생기지 않는다(데이터 검사).
- 이동 중 웨이브 끝 처리(F11이 넘긴 것): **이동 중에는 웨이브가 없다.** 이동은 맵의 "출발"에서만 시작하고, 그때 구역의 웨이브는 모두 끝났고 몬스터·투사체는 비어 있다. 도착 걸음에 다음 구역 웨이브 1이 열린다(⑨). 그래서 F11의 "v1 웨이브 시간이 이동 중에 끝나 정비로 가면 이동이 멈춘 채 남는다" 경우는 사라진다.

### C. 등장 (S3, C1, M2)

웨이브 데이터(F11이 만든 `zones[].waves[].enemies[]` 칸을 그대로 채운다): 적 항목마다 `monster`·`count`·`hpScale`·`damageScale`·`side`.

- **줄 세우기**: 항목 순서대로, 항목마다 `round(count × enemyCountScale)`마리를 줄에 넣는다. `SpawnTarget` = 줄 길이. 방향은 `left`·`right`는 그대로, `both`는 그 항목 안에서 0번째 오른쪽, 1번째 왼쪽, 번갈아.
- **간격**: 줄의 앞에서부터 `entryInterval`(spawn_rules, 0.6초)마다 한 마리. 쉼과 같이 **걸음 수로 센다**: `EntrySteps = max(1, round(entryInterval × stepsPerSecond))`(0.6초 = 18걸음). 웨이브를 연 다음 걸음(1번째)에 첫 마리, 그 뒤 `EntrySteps`걸음마다 한 마리(1, 19, 37, …번째 걸음). float 시계(`SpawnClock`)는 쓰지 않는다.
- **자리**: 깊이 z(바닥 단위) = 자리 난수(판 시드에서 갈라 쓰는 지금 `_positionRandom`)로 `[laneZMin + entryDepthMargin, laneZMax − entryDepthMargin]`(미터 ÷ `unitScale`) 안에서 고른다. x = 새 함수 `MonsterSpawnService.ResolveSideEntry(side, z)`: 원정대 기준점 `(PartyModel.Center.x, z)`에서 `side` 방향(±x) 광선을 지금 `PerspectivePlacementMath.Resolve`로 따라가 **몸 전체가 화면 밖**(여유 `spawnMargin`)인 첫 점. 그 방향 길 끝(`xMax`·`xMin`, `StageLaneMath.FloorBounds`)에 막혀 화면 밖이 안 되면 **그 방향 길 끝 점**(x = 길 끝, 끝값 포함)에 놓는다 — 반대쪽으로 뒤집지 않는다(방향은 데이터가 정한 것). 지금 `ResolvePlacement`의 반대 끝·옆면 후보 찾기는 새 등장에서 쓰지 않는다.
- HP·피해 = 몬스터 값 × 그 항목의 `hpScale`·`damageScale`(지금 `AddMonster` 그대로). 유형 난수(`_typeRandom`)는 유형이 데이터로 정해져 쓰지 않으므로 지운다(시드 → 자리 난수 갈래만).
- **남은 적** `EnemiesRemaining` = `(SpawnTarget − SpawnedCount) + 살아 있는 몬스터 수`(보스 소환 포함). 위 표시줄에 `남은 적 N`.
- 같은 시드·같은 데이터면 같은 등장(순서·방향·z·x) — 프레임 나눔과 상관없다(고정 걸음).

### D. 보스 — 우두머리 (S19, C8)

- 보스는 **몬스터 데이터의 한 종류**다: 몬스터 JSON에 `boss` 칸(선택)이 있으면 보스. 보스 구역 웨이브의 적 항목이 그 몬스터를 가리킨다. 첫 판은 1-1 끝 구역의 우두머리 하나(`boar_chief`).
- 그림: 새 그림 없음. `sprite`는 기존 몬스터 그림(`boar`), 새 칸 `viewScale`(몸 그림 배율, 기본 1)과 `tint`(곱하는 색, `#rrggbb`, 기본 없음 = 흰색)로 구분한다. 몬스터 HP 막대는 지금 몬스터 막대 그대로(F13 A7 — 모든 몬스터에 보임).
- 행동은 기존 `behavior` 그대로(우두머리는 `charge` — 돌진). 그 위에 **패턴 1~2개**(`boss.patterns[]`, 순서 = 우선순위):

| 패턴 `type` | 칸 | 하는 일 |
|---|---|---|
| `roar`(포효) | `interval`, `windup` | 예고 `windup`초 뒤, 살아 있는 **모든 몬스터**의 `AggroMember = −1`, `TauntSeconds = 0`(F13 D절의 칸을 지운다 — 전사가 다시 붙잡아야 한다) |
| `summon`(부르기) | `interval`, `windup`, `monster`, `count`, `hpScale`, `damageScale`, `maxAlive` | 예고 뒤 `min(count, maxAlive − 살아 있는 몬스터 수)`마리(0 이하면 없음)를 C절 등장 규칙(`both`, 오른쪽부터)으로 **바로** 놓는다. 이번 웨이브의 `SpawnTarget`·`SpawnedCount`에 같이 더한다(남은 적·클리어 판정에 든다) |

- 시계: 패턴마다 `PatternClock`(시작 = `interval`). ⑤ 몬스터 행동 걸음마다 보스가 살아 있으면 `−dt`. 0 이하가 된 패턴은 **보스가 돌진 단계가 아닐 때**(`ChargeBehavior`의 예고·돌진·회복이 아닐 때, F13 이후 실제 단계 이름) 시작한다. 둘 이상이 0 이하면 목록 앞 것부터, 한 번에 하나(예고 중인 패턴이 끝난 걸음 다음 걸음부터 다음 것). 시작하면 `PatternWindup = windup`, 보스는 그 동안 움직이지 않고 접촉 공격·돌진을 시작하지 않으며 예고 그림(지금 `warningSprite`)을 보인다. `PatternWindup`이 0 이하가 된 걸음에 효과가 나고 그 패턴 시계 = `interval`.
- 보스가 쓰러지면 패턴은 멈춘다. 남은 적을 다 잡아야 웨이브(= 보스 구역)가 끝난다.
- 계수: `BossPatternCount(type)`(판 누적, `MonsterModel`) — 판정·시험이 읽는다.

### E. 맵 화면 V7 (S20, E12)

구역 상태 `ZoneState`: `Locked`, `Open`, `Cleared`. 주인 `ZoneMapService`(쓰기), 모델 `ZoneMapModel`(구역 id → 상태, 고른 구역. 노출은 `ReadOnlyReactiveProperty`). **지금 구역은 `ZoneMapModel`에 두지 않고 `ZoneTravelModel.CurrentZone`을 읽는다**(주인 하나 — F11 `ZoneTravelService`).

| 일 | 상태 변화 |
|---|---|
| 판 시작(`StartRun` → `ZoneMapService.ResetForStage`) | `startZone` = Open, 나머지 Locked. 판의 ✓는 판마다 처음부터(A27) |
| 구역 Z 클리어 | Z = Cleared. Z의 `links`마다 Locked이면 Open(이미 Open·Cleared면 그대로) |
| 출발 가능 | 고른 구역이 Open이고 지금 구역(`ZoneTravelModel.CurrentZone`)이 아님. **순서 자유**: 어느 Cleared 구역에서 열렸든 Open이면 간다(지금 위치의 `links`가 아니어도) |

- `ZoneTravelService.TryBeginTravel(zoneId)` 조건을 "`Battle`이고 이동 중 아님이고 지금 구역의 `links`에 있음"에서 **"`Battle`이고 이동 중 아님이고 `ZoneMapModel`에서 그 구역이 Open"**으로 바꾼다. 부르는 곳은 `RunService.Depart` 하나(F11 자리 — 메서드 이름 그대로).
- **걸어가기 / 바로 놓기**(F11이 넘긴 것): 도착 구역이 지금 구역과 x로 맞닿으면(`to.x == from.x + from.length` 또는 `from.x == to.x + to.length`, 데이터 값 그대로 비교) F11대로 걸어간다. 아니면(막다른 구역으로 가거나 막다른 구역에서 돌아오기) **같은 호출 안에서** 살아 있는 대원·쓰러진 대원 모두 도착 구역 자리(`Spot(to, i)`)에 놓고 기준점을 도착 구역 기준점으로 바꾸고 `InZone(to)`로 들어간다(`Traveling`을 거치지 않음, `ZoneEntered` 이벤트는 같다). `Depart`는 그 뒤 곧바로 웨이브 1을 연다(B절 ⑨와 같은 일, 첫 몬스터는 다음 걸음).
- **`anchorX` = 0의 뜻**(F11이 넘긴 것): 그대로 둔다 — "구역 가운데(`length ÷ 2`)". 0이 아니면 구역 시작 `x`에서의 거리(`0 < anchorX < length`). 구역 시작점에 기준점을 두는 값은 없다(대원 자리가 구역 밖으로 나가므로 필요 없다). 데이터 검사 그대로.
- 화면 배치(새 데이터 칸 `mapCol`·`mapRow`): 구역 칸을 격자에 놓는다. `mapCol` 0..6(왼쪽부터), `mapRow` −1·0·1(0 = 본길 줄, ±1 = 갈래). `links`마다 두 칸 사이에 선(UI `Image`를 늘림). 칸에 종류 글자(`본길`·`막다른 길`·`보스`), 상태(Locked = 어둡게 + 자물쇠 글자, Open = 밝게, Cleared = ✓), 지금 위치 표시(`지금`). **11-30 개정(gdd E14·V7)**: 칸 글자는 번호·이름 없이 `구역` / `막다른 구역` + `정예 + 보물` / `☠ 보스`, 둘째 줄 `✓ 클리어`·`열림`·`잠김`. 색은 클리어 짙은 초록·열림 크림 + 금색 테두리·잠김 회색·보스 짙은 빨강. 막다른 구역은 본길 줄의 화면 위쪽에 놓고 세로 선으로 잇는다.
- 칸을 누르면 고른 구역이 되고 미리보기에 **적 유형**(그 구역 웨이브들에 나오는 몬스터의 `name`, 중복 없이 처음 나온 순서), **웨이브 수**, **보상**(`reward.soulStones` > 0이면 `영혼석 +N`, `shopBonusSlots` > 0이면 `상점 진열 +N` — 값은 F15가 쓴다)이 보인다. 잠긴 칸도 미리보기는 된다. 맵에 들어올 때 고른 구역 = Open 구역 중 **막다른 구역 먼저, 그다음 `order`가 가장 작은 것**(없으면 없음).
- 대원 4명의 남은 HP(이름, `HP 현재/최대` 또는 `쓰러짐`, HP 막대 — 지금 `PrepPresenter`가 만드는 줄과 같은 계산).
- 버튼: `배낭 정비`(→ Prep), `출발`(고른 구역이 Open일 때만 `interactable`), `포기`(→ Result 패배·포기).
- View: `UI_ZoneMapView`, 갱신은 `UpdateUI(...)` 하나(`code-style.md`). 칸은 장면에 미리 만든 **최대 8칸**(데이터 검사의 구역 수 상한 8과 같다)과 선 **최대 12개**를 켜고 끄며 쓴다(새 Instantiate 없음). 선 수 = `links`에서 중복을 뺀 무방향 쌍의 수(A→B와 B→A는 하나)이고, 데이터 검사가 스테이지마다 이 수 ≤ 12를 막는다(넘는 데이터는 검사에서 실패 — 화면에서 선을 빼먹지 않는다). 그림은 기존 HD-2D UI 그림(지금 `UI_PrepView`·`UI_ResultView`의 판넬·버튼·글자 그림)만 쓴다 — 새 그림 0.
- 화면 배치: 전체 화면 판넬. 배경 딤은 안전 영역 밖까지, 칸·미리보기·대원 HP·버튼은 안전 영역 판넬 안(`screen-layout.md` 1). 가로 게임이라 칸 격자는 화면 가운데 위쪽, 미리보기는 오른쪽, 대원 HP는 왼쪽 아래, 버튼은 오른쪽 아래. 16:9·19.5:9·21:9·4:3에서 잘리거나 겹치지 않는다(AC22). 누름 영역은 아트 기준서 3.13 모바일 규칙(지금 버튼과 같은 크기 이상).

### F. 전투·정비·결과 화면 바뀌는 것

- 위 표시줄(`UI_BattleHudView`): `waveText` = `웨이브 n/N`(지금 구역 안 웨이브 번호/그 구역 웨이브 수), `remainingText` = `남은 적 N`(C절). `threatText`·`burningLabel`·`waveNodes`(v1 10웨이브 점)는 장면과 View에서 지운다. 처치 수(`killsText`)·배속·일시정지는 그대로. 일시정지 중에만 보이는 `포기` 버튼을 더한다(위 표시줄 오른쪽, 일시정지 버튼 옆, 안전 영역 안).
- 구역 표시(`UI_ZoneHudView`): `1-1 · 구역 n/N` 그대로, 임시 "다음 구역 ▶" 버튼과 그 Presenter 줄을 지운다(F11이 정한 F14 몫).
- 정비(`UI_PrepView`, V3): 머리 글자 `정비`(지금 "웨이브 n 완료" 자리), `nextWaveButton` → `backToMapButton`(글자 `맵으로`). 부활 버튼(`UI_ReviveView` 4개)을 지운다. 가방·보관함·아이템 설명은 그대로(대원끼리 옮기기·보관함 정리는 F15 — V3).
- 결과(`UI_ResultView`, V4): 제목 `승리` / `패배`(포기면 `패배 — 포기`), `깬 구역 c/N`(Cleared 수/구역 수, 승리면 보스 포함), `처치 K`, `전투 시간 m:ss`(`TotalBattleSeconds`, 내림), `영혼석 —`, `경험치 —`(F15가 값을 채운다 — F14는 `—` 글자), 버튼 `상점으로`(F14 임시: 로비로. 지금 `ToLobbyButton` 자리·글자만 바꿈). "버틴 웨이브 n/10" 줄은 지운다.

## 데이터 스키마

| 위치 | 이름 | 필드 | 타입 | 키/기본값 | 쓰는 쪽 → 읽는 쪽 |
|---|---|---|---|---|---|
| JSON `Data/Stage/stage_1_1.json` | 구역 웨이브(F11 칸에 값) | `zones[].waves[].enemies[]`: `monster`, `count`, `hpScale`, `damageScale`, `side` | string(`Data/Monster` id), int ≥ 1, float > 0, float > 0, `left`\|`right`\|`both` | 배포 데이터는 본길·보스 구역 웨이브 2~3개, 막다른 구역 1~2개(S4). `isTrial` 시험판만 1~3개, 웨이브 적 수 합 3~12(M2) | 기획 → `MonsterSpawnService` |
| 〃 | 맵 자리(새) | `zones[].mapCol`, `zones[].mapRow` | int 0..6, int −1..1 | 같은 (col,row) 없음 | 기획 → `ZoneMapPresenter` |
| 〃 | 막다른 구역 보상(F11 칸) | `zones[].reward.soulStones`, `shopBonusSlots` | int ≥ 0 | 본길·보스 0. 막다른 구역은 값을 둘 수 있다(데이터 검사가 막다른 구역만 0 아닌 값 허용) | 기획 → 맵 미리보기, F15 |
| JSON `Data/Stage/stage_1_1_trial.json`(새) | 시험판(A33) | 1-1과 같은 형식 + `isTrial: true` | | 지역 `stages` 목록에 넣지 않는다 | 판정 G5 → `StageRepository` |
| 〃 | 스테이지 | `isTrial`(새) | bool | 기본 false. true면 지역 목록에 없어야 하고, false면 있어야 한다 | `check_data.py` |
| JSON `Data/Monster/*.json` | 이름(새) | `name` | string | 맵 미리보기 글자(슬라임·버섯·가시 바위·멧돼지·복어, 우두머리 `우두머리 멧돼지`) | 기획 → `ZoneMapPresenter` |
| 〃 | 그림 배율·색(새) | `viewScale`, `tint` | float > 0, string `#rrggbb` | 1, 없음 | → `MonsterViewFactory`·`MonsterView` |
| 〃 | 보스(새, 선택) | `boss`: `kind`(`chief` — 지역 보스는 나중), `patterns[]`(1~2개, D절 표의 칸) | | 없음 = 일반 몬스터 | → 보스 패턴(D절) |
| JSON `Data/Monster/boar_chief.json`(새) | 1-1 우두머리 | `behavior` `charge`, `sprite` `boar`, `viewScale` 1.6, `tint` `#ffb08a`, hp 1500, damage 14, speed 80, radius 30, `charge`는 `boar`와 같고 `cooldown` 4, `boss.patterns` = `roar`(interval 14, windup 1.0), `summon`(interval 18, windup 1.0, `slime` 2마리, hpScale 6, damageScale 1, maxAlive 6) | | 가정(아래 수치 절) | → 보스 구역 |
| JSON `Data/Spawn/spawn_rules.json` | 등장 규칙 | 새 `entryInterval` 0.6(s), `entryDepthMargin` 0.8(m). 남김 `spawnMargin`, `initialAttackDelay`, `fieldEdgeMargin`. **지움** `spawnEndGap`, `burningIntervalScale`, `burningSpread`, `burningTypeWeights`, `heading`, `recycle` | | | → `MonsterSpawnService` |
| JSON `Data/Run/run_rules.json` | 판 규칙 | 새 `waveGapSeconds` 2.0. **지움** `burningStartRatio`, `burningSeconds` | float | | → `RunService` |
| `Data/Wave/wave01~10.json`, `Data/Loot/loot_rules.json` | v1 | **지움**(.meta 포함) | | | — |
| 세이브 | 없음 | 판 안 상태(구역 ✓·남은 적·보스 시계)는 저장하지 않는다(A27) | | | — |

### 1-1 웨이브와 시험판 (가정 — A13·A33·M1·M2)

1-1(본길 3 + 보스 1, 막다른 구역 없음 — A13). `mapRow` 모두 0, `mapCol` = `order − 1`.

> **11-30 개정(gdd E14, PPT 26쪽 예시대로)**: 1-1은 짧은 맵 — 본길 3 + 보스 1 + 막다른 구역 1개(본길 2번째 구역에서 위로 갈라짐, 웨이브 1~2·정예, 보상 A26). 구역 웨이브는 gdd M6 곡선에 맞춘다. 아래 표는 개정 전 값이며 실행 `20261130-zone-map-ppt`가 데이터와 함께 고친다.

| 구역 | 웨이브 | 적(`monster` × `count` `side`, 배수 hp/dmg) | 합 |
|---|---|---|---|
| z1 | 1 | slime×3 right (6/1) | 3 |
| z1 | 2 | slime×2 both (6/1), mushroom×1 right (6/1) | 3 |
| z2 | 1 | slime×3 both (7/1.1), boar×1 left (7/1.1) | 4 |
| z2 | 2 | slime×2 both, mushroom×2 both, boar×1 right (모두 7/1.1) | 5 |
| z3 | 1 | slime×3 both (7.5/1.2), rock×1 right (4/1.2) | 4 |
| z3 | 2 | boar×2 both, mushroom×2 both (7.5/1.2), puffer×2 left (5/1.2) | 6 |
| z3 | 3 | slime×4 both (7.5/1.2), rock×1 left (4/1.2), mushroom×2 both (7.5/1.2) | 7 |
| z4(보스) | 1 | slime×4 both, mushroom×2 both (8/1.2) | 6 |
| z4(보스) | 2 | boar_chief×1 right (1/1), slime×2 both (8/1.2) | 3 |

- 근거(계산, 가정): 적 HP 합 약 8,400(우두머리 1,500 포함), F13 기본 공격 초당 피해 합 약 30~40 + 스킬 → 순수 깎는 시간 약 3.5~4.5분, 이동·쉼·다가가기를 더해 M1 4~7분 안. 웨이브당 3~7마리(M2 3~12, 뒤 구역일수록 늘어남). **구현 단계가 먼저 "수치 측정" 경로(판정 경로 절)로 M1·M3를 재고, 안 맞으면 `hpScale`·`damageScale`만 다시 잡는다**(규칙 코드는 바꾸지 않는다).
- 시험판 `stage_1_1_trial`(A33): 1-1과 같은 지형 파일·지역, 구역 z1 [6,20) · z2 [20,34) · z3 [34,48) · z4 보스 [48,62) · **d1 막다른 [66,84)**. `links`: z1→[z2], z2→[z3, d1], z3→[z4], d1→[], z4→[]. `mapCol`/`mapRow`: z1 0/0, z2 1/0, z3 2/0, z4 3/0, d1 2/1. 웨이브는 판정 시간을 줄이려 구역마다 1개(z1 slime×3, z2 slime×3, d1 slime×2·rock×1 정예(hp 6), z3 slime×3, z4 boar_chief×1 + slime×2, 일반 hpScale 3). d1 `reward` = soulStones 30, shopBonusSlots 1(A26, 값은 F15가 쓴다).

## 클라 변경

새로 만드는 것(`Assets/Game/02.Scripts/`, 모두 `Game.asmdef`):
- `Features/Stage/Model/ZoneState.cs`(enum), `Features/Stage/Model/ZoneMapModel.cs` — E절
- `Features/Stage/Service/ZoneMapService.cs` — `ResetForStage`, `MarkCleared(zone)`, `Select(zoneId)`, `CanDepart(zoneId)`, 처음 고를 구역(E절)
- `Features/Stage/Utils/ZoneLinkMath.cs` — 순수: 맞닿음(`IsAdjacent(from, to)`), 클리어 뒤 열 구역, 처음 고를 구역. float·string·배열만 받는다
- `Features/Stage/Presenter/ZoneMapPresenter.cs` + `Features/Stage/View/UI_ZoneMapView.cs`(+ 칸 `UI_ZoneMapCellView.cs`) — E절
- `Features/Monster/Data/MonsterBossData.cs`(`boss`·`patterns` 칸), `Features/Monster/Service/BossPatternService.cs` — D절(⑤ 안에서 `MonsterBehaviorService`가 부른다. 소환은 `MonsterSpawnService`의 등장 함수를 부른다)
- `Features/Monster/Utils/SideEntryMath.cs` — 순수: 줄 세우기(항목·수·배율 → 방향 목록), `both` 번갈아, 막혔을 때 같은 방향 길 끝(C절)
- `Resources/Data/Stage/stage_1_1_trial.json`, `Resources/Data/Monster/boar_chief.json`
- `App/PlayableStageOverride.cs`(`#if UNITY_EDITOR`, static `StageId`) — 판정 G5가 시험판을 고르는 자리(판정 경로 절)

고치는 것:
- `Features/Run/Model/RunPhase.cs` — `Map`
- `Features/Run/Model/RunModel.cs` — 지움: `WaveSeconds`·`RemainingSeconds`·`IsBurningTime`·`CompletedWave`·`WavesSurvived`. 새로: `WaveCount`(지금 구역 웨이브 수), `EnemiesRemaining`, `ClearedZoneCount`, `IsAbandoned`, `IsWaveGap`. `Wave`는 "지금 구역 안 웨이브 번호"로 뜻이 바뀐다. `ElapsedSeconds` 지움
- `Features/Run/Service/RunService.cs` — A·B절. 생성자에서 `WaveRepository`·`LootService` 빼고 `StageData`·`ZoneMapService`·`ZoneTravelModel` 받음. 새 `Depart`·`OpenPrep`·`ReturnToMap`·`Abandon`, `NextWave` 지움. `EndRun`에서 명령 초기화
- `Features/Run/Data/RunRulesData.cs`, `Features/Monster/Data/SpawnRulesData.cs` — 데이터 칸(지운 칸의 타입 `TypeWeightData` 등은 쓰는 곳이 없어지면 지움)
- `Features/Monster/Service/MonsterSpawnService.cs` — C절. `Tick(dt)`(인자에서 버닝 지움), `BeginWave(ZoneWave, float)`, `ResolveSideEntry`, 소환용 `SpawnNow(MonsterData, side, hpScale, damageScale)`. 지움: 버닝·`PickHeadingAngle`·자폭 무리 방향·유형 난수
- `Features/Monster/Service/MonsterService.cs` — `TickSpawn` 인자, 재배치 호출(85행 `UpdatePartyHeading` 등) 지움, `AliveCount`는 그대로
- `Features/Monster/Model/MonsterModel.cs` — 지움: `PartyHeading`·`IsPartyMoving`·버닝·자폭 무리 칸·종류별 생성 수(판정 기록기만 썼다). 새로: `BossPatternCount`, `Monster`에 `PatternClockList`·`PatternWindup`·`ActivePattern`. `ViewHalfExtent`는 새 등장이 쓰지 않으면 지운다(그러면 `MonsterService.SetViewHalfExtent`, `WorldPresenter` 507~514행, `ViewRulesData.GameplayHalfExtent`도 지움)
- `Features/Monster/Data/MonsterData.cs` — `name`, `viewScale`, `tint`, `boss`
- `Features/Monster/Service/MonsterBehaviorService.cs` — 보스 패턴 예고 중 이동·공격 멈춤, 패턴 시계(D절)
- `Features/Monster/Factory/MonsterViewFactory.cs`, `Features/Monster/View/MonsterView.cs` — `viewScale`·`tint`
- `Features/Stage/Data/ZoneData.cs` — `mapCol`, `mapRow`. `Features/Stage/Data/StageData.cs` — `isTrial`
- `Features/Stage/Service/ZoneTravelService.cs` — `TryBeginTravel` 조건(E절), 바로 놓기
- `Features/Stage/Presenter/ZoneHudPresenter.cs`, `Features/Stage/View/UI_ZoneHudView.cs` — 임시 버튼 지움
- `Features/Run/Presenter/BattleHudPresenter.cs`, `Features/Run/View/UI_BattleHudView.cs` — F절 위 표시줄, 포기 버튼
- `Features/Run/Presenter/PrepPresenter.cs`, `Features/Run/View/UI_PrepView.cs` — F절 정비(`OnBackToMapClicked`)
- `Features/Run/Presenter/ResultPresenter.cs`, `Features/Run/View/UI_ResultView.cs` — F절 결과(`WaveRepository` 의존 지움)
- `UI/ScreenPresenter.cs` — `Map`이면 맵 화면
- `Features/Field/Presenter/WorldPresenter.cs` — 335~336행의 "걸음이 돌았나" 판단을 `RemainingSeconds` 대신 `TotalBattleSeconds`로
- `Features/Bag/Service/BagService.cs` — 그대로(Prep에서만 고침). 쓰러진 대원 가방 잠금도 그대로(부활이 없으니 판 끝까지 잠김)
- `App/GameSceneLifetimeScope.cs` — 새 등록(`ZoneMapModel`·`ZoneMapService`·`BossPatternService`·`UI_ZoneMapView`·`ZoneMapPresenter`), 지운 것 등록 줄 지움, 44행 스테이지 id = (`#if UNITY_EDITOR` `PlayableStageOverride.StageId`가 있으면 그것) 아니면 `run_rules.stageId`
- 장면 `01.Scene/Main.unity`(또는 HUD를 만드는 `Editor/MainSceneBuilder.cs`·`MainSceneHudUiMigration.cs` — 370행 `NextWaveButton`, 300행) — 맵 판넬·칸 8·선 12, 위 표시줄 정리, 포기 버튼, 정비·결과 글자
- `App/PlayableProbe.cs` — 판정 경로 절의 진입점, `BotMode`
- `Editor/DQBackgroundVerification.cs` — 627행 `PressNextWave` 단계 지움, 654행 `PressNextZone` 투어는 "명령 봇 → 맵 대기 → `TapMapCell(다음)` → `PressMapDepart()`"로
- `tools/check_data.py` — 데이터 검사 절, v1 `Wave`·`Loot` 검사 지움(`WAVE_RANGE` 포함)
- `tools/playable/route.json` — 판정 경로 절. 새 `tools/playable/f14-balance.json`(수치 측정)
- 시험 준비 코드: `Tests/EditMode/TestRunContext.cs` — `BeginWaveOnly`·`SpawnWholeWave`를 구역 웨이브용으로, `WaveRepository`·`LootService`·`ReviveService` 빼고 `ZoneMapService` 넣기, 시험 스테이지를 받는 선택 인자(지금 시험 스테이지 JSON 방식). 준비 코드라 기대값 변경이 아니다

### 데이터 검사 (`tools/check_data.py`, exit ≠ 0이면 실패)
- 웨이브 수(S4): **배포 데이터(`isTrial` false)는 본길·보스 구역 2~3개, 막다른 구역 1~2개.** 시험판(`isTrial` true)만 예외로 모든 종류 1~3개(판정 시간을 줄이는 단축판). 웨이브마다 `enemies` 1개 이상, 웨이브 적 수 합 3~12(M2)는 둘 다
- 선 수: `links`의 무방향 쌍(중복 제거) ≤ 12, 구역 수 ≤ 8(지금 상한)
- `mapCol` 0..6·`mapRow` −1..1 정수, 스테이지 안 (col,row) 중복 없음
- `deadend`의 `links`는 빈 배열(막다른 길). 본길 구역은 `links` 1개 이상. `startZone`에서 `links`로 보스까지 막다른 구역 없이 가는 길이 있다. 모든 구역이 `startZone`에서 닿는다
- `reward`: 본길·보스는 0, 막다른 구역은 0 이상 정수
- 몬스터 `name` 비지 않은 글자, `viewScale` > 0, `tint`는 없거나 `#rrggbb`. `boss`가 있으면 `kind == "chief"`, `patterns` 1~2개, `type` ∈ {`roar`, `summon`}, `interval` > 0, `windup` ≥ 0, `summon`은 `monster`가 있는 몬스터이고 보스가 아니고 `count` ≥ 1·`maxAlive` ≥ 1·배수 > 0. 보스 몬스터는 보스 구역 웨이브에만 나온다, 보스 구역 마지막 웨이브에 보스가 1마리 이상
- 스테이지 `isTrial` 규칙(위 스키마). `spawn_rules`·`run_rules`의 새 칸이 양수, 지운 칸이 남아 있으면 실패

## 서버 변경과 API 계약
없음. 서버가 없는 게임이고(gdd 머리말), 구역 진행은 판 안 상태라 저장·재화와 상관없다(영혼석·저장은 F15).

## 옛 코드 정리 (A31)

| 코드 | F14에서 | 이유·대신 |
|---|---|---|
| `MonsterSpawnService`의 정규·버닝 생성, `PickHeadingAngle`, 자폭 무리 방향, 유형 난수, `ResolvePlacement`의 반대 끝·옆면 후보(`TryGetFallbackCandidate`·`TryGetViewSideCandidate`) | **지움·바꿈** | C절 양옆 등장(`ResolveSideEntry`) |
| `MonsterRecycleService` + 등록 줄 + `MonsterService`의 호출 | **지움** | E1 "멀어진 적 재배치" 삭제 |
| `Run/Data/WaveData.cs`, `Run/Registry/WaveRepository.cs`, `Data/Wave/*.json`, `Run/Utils/WaveProgressMath.cs`·`WaveNodeState`(v1 웨이브 점) + `WaveProgressMathTests` | **지움** | 웨이브는 구역 데이터(C1) |
| `RunModel`의 남은 시간·버닝·완료 웨이브·버틴 웨이브, `RunService`의 시간 웨이브(①②⑦)·`NextWave`·`FinishWave`의 전리품 | **지움** | B절 |
| `Loot/`(`LootService`·`LootRulesRepository`·`LootRulesData`), `loot_rules.json`, 등록 줄 | **지움** | D3·E9 — 웨이브 사이 전리품 없음, 아이템은 상점(F15). 아이템 데이터의 `lootWeight` 칸은 F15가 정한다(그대로) |
| `Combat/Service/ReviveService.cs`, `Combat/Presenter/RevivePresenter.cs`, `Combat/View/UI_ReviveView.cs`, `CombatService.ReviveMember`, `CombatModel.ReviveCount`·`LastRevivedMember` | **지움** | A30 |
| `Bag/Service/AutoEquipPlanner.cs`(판정 봇 `BotMode.Equip`만 씀) | **지움** | 보관함 전리품이 없어 봇이 할 일이 없다 |
| `App/PlayableMetricsRecorder.cs`와 Probe의 v1 웨이브 측정(`StartWaveMetrics`·`UseRealTimeAtWave`·`SpawnedCountOf`·`IsSpawnCountNear`·`FirstWaveOf`·`BurningFrameMsP95`·`MaxAliveEnemies`·`IsSpawnCountAsData`) | **지움** | v1 시간 웨이브 측정. M5(프레임)는 아트·UI를 다 넣은 뒤 마지막에 한 번 잰다(사용자 11-18) |
| Probe `CompletedWave`·`WaveSeconds`·`RemainingSeconds`·`IsBurningTime`·`WavesSurvived`·`CanRevive`·`LastRevivedMember`·`PressRevive`·`PressNextWave`·`PressNextZone`, `BotMode.Equip`·`AutoNext` | **지움** | 대신 판정 경로 절의 새 진입점 |
| F11 임시 "다음 구역 ▶" 버튼(`UI_ZoneHudView`·`ZoneHudPresenter`) | **지움** | 맵의 출발 |
| `UI_BattleHudView`의 `threatText`·`burningLabel`·`waveNodes`(+ 점 그림 칸) | **지움** | F절 |
| `tools/playable/f1-flows.json`·`f3-combat-flows.json`·`f6-feedback-flows.json`·`hd2d-light-flows.json` | 지운 진입점(`PressNextWave`·버닝·웨이브 측정)을 쓰는 단계를 지운다. 남는 단계로 `--check`가 통과하지 않으면 파일을 지운다 | v1 흐름 |
| `MonsterSpawnTests`의 `ResolvePlacement` 시험(시작 3개) | 남는 함수(`PerspectivePlacementMath.Resolve`)를 쓰는 시험은 `ResolveSideEntry`로 옮긴다 | "기존 테스트" 절 |

## 판정 경로

`tools/playable/route.json`의 G 번호는 게임 기획서 8절 그대로다. F14가 닿는 마지막 단계는 **`G5-win`**(G5의 "결과 승리"까지)이고 확인은 `python3 -B ./tools/playable.py --until G5-win`(종료 코드 3 = 그 단계까지 부분 통과)다. G5 조건 중 남는 것(영혼석 > 0, 상점에서 사고팔기 — V5)은 F15가 `G5` 단계에서 채운다(`G5`는 `NotImplemented("F15")` 그대로). 판정 버튼은 모두 사람이 누르는 같은 길(Presenter의 `On…Clicked` 또는 버튼 `onClick`)이다.

| 단계 | 하는 일 → 확인 | 남은 것(맡는 기능) |
|---|---|---|
| G1 | 그대로 | F16 |
| G2 | `wait` 끝에 `&& PlayableProbe.WaveCount == 2 && PlayableProbe.HudEnemiesText == "남은 적 " + PlayableProbe.EnemiesRemaining && PlayableProbe.EnemiesRemaining == 3`(1-1 z1 웨이브 1) | F16: 지도에서 1-1 고르기 |
| G3-cmd-*·G3-skill-*·G3-aggro(F12·F13) | 그대로 — 몬스터가 양옆에서 오므로 대기 조건은 그대로 성립한다(`timeout`만 등장 간격 0.6초를 넣어 필요하면 늘린다). 이 하위 단계들이 끝나기 전에 구역 1이 끝나 Map이 되면 그 단계들이 몬스터를 못 찾아 실패한다 — 구현 단계는 `--until G3`로 확인하고, 그러면 z1 `hpScale`만 올린다(데이터 값, 규칙 그대로) | — |
| G3-bot(F12·F13) | `wait`을 `PlayableProbe.Screen == "Map"`으로(봇으로 구역 1 웨이브 2개를 다 잡음), `timeout` 240. 앞 조건(`BotAcceptedCommandCount > 0`, `BotSkillUseCount > 0`)은 `expect`로 옮긴다. 봇(`BotMode.Command`)은 맵에서 아무것도 누르지 않는다(맵 처리는 `BotMode.Map`) | — |
| G3-map | `expect: PlayableProbe.ZoneState("z1") == "Cleared" && PlayableProbe.ZoneState("z2") == "Open" && PlayableProbe.ZoneState("z3") == "Locked" && PlayableProbe.Kills > 0 && PlayableProbe.MapVisibleCellCount == 4 && PlayableProbe.IsMapCellChecked("z1") && PlayableProbe.SelectedMapZone == "z2" && PlayableProbe.CanPressMapDepart && PlayableProbe.MapMemberHpLineCount == 4` → `capture: "all"` → `per_size: {"do": "PlayableProbe.RefreshLayout();", "expect": "PlayableProbe.IsMapInsideSafeArea && !PlayableProbe.MapElementsOverlap"}` | — |
| G3-prep | `do: PlayableProbe.PressMapPrep();` → `wait: PlayableProbe.Screen == "Prep"` | F15: 이 단계 뒤에 아이템 하나를 다른 대원 배낭으로 옮기는 하위 단계 |
| G3-prep-back | `do: PlayableProbe.PressPrepToMap();` → `wait: PlayableProbe.Screen == "Map" && PlayableProbe.ZoneState("z1") == "Cleared"` | — |
| G3-select | `do: PlayableProbe.TapMapCell("z3");` → `expect: PlayableProbe.SelectedMapZone == "z3" && !PlayableProbe.CanPressMapDepart && PlayableProbe.MapPreviewWaveCount == 3`(잠긴 칸도 미리보기는 되고 출발은 안 됨) | — |
| G3-travel(F11·F12) | `do`를 `PlayableProbe.StopBot(); PlayableProbe.TapMapCell("z2"); PlayableProbe.PressMapDepart(); PlayableProbe.ArmBoundaryFreeze(2);`로(`PressNextZone` 대신 — 지금 `route.json`의 구역 2 출발 전 `StopBot()`은 남긴다. 봇이 살아 있으면 도착 뒤 다시 명령을 준다, `PlayableProbe.cs:1179`). 나머지 그대로 | — |
| G3-boundary·G3-travel-input | 그대로 | — |
| G3 | 그대로 + `expect` 끝에 `&& PlayableProbe.Screen == "Battle" && PlayableProbe.Wave == 1` | F15(위 G3-prep) |
| G4-pause(G3 뒤, 구역 2 전투) | `do: PlayableProbe.PressPause();` → `wait: PlayableProbe.IsPaused && PlayableProbe.IsPauseAbandonVisible` → `capture: "all"` → `per_size: {"do": "PlayableProbe.RefreshLayout();", "expect": "PlayableProbe.IsPaused && PlayableProbe.IsPauseAbandonVisible && PlayableProbe.IsHudInsideSafeArea && !PlayableProbe.HudElementsOverlap"}`(일시정지 중 위 표시줄·포기 버튼·아래 카드가 네 화면비에서 안전 영역 안이고 서로 겹치지 않음) | — |
| G4-resume | `do: PlayableProbe.PressPause();`(같은 버튼으로 재개) → `wait: !PlayableProbe.IsPaused && !PlayableProbe.IsPauseAbandonVisible && PlayableProbe.Screen == "Battle"` | — |
| G4-idle | `do: PlayableProbe.StopBot();` → `expect: PlayableProbe.AreAllCommandsNone`(G3-travel에서 봇을 멈췄고 이동이 명령을 지웠으므로 집계 시작 직전 모든 대원 명령이 `None` — 남은 `Attack`이 있으면 여기서 실패. `StopBot()`은 봇 객체만 없애고 명령은 지우지 않는다, `PlayableProbe.cs:1042`) | — |
| G4 | `do: PlayableProbe.ArmCommandTally(); PlayableProbe.StartBot(PlayableProbe.BotMode.Circle);` → `wait: PlayableProbe.Screen == "Result"`, `timeout` 300 → `expect: PlayableProbe.CircleMoveAcceptedCount > 0 && PlayableProbe.CircleMovedMeters > 1f && PlayableProbe.AttackHealCommandsSinceArm == 0 && PlayableProbe.Outcome == "Lose" && PlayableProbe.AliveCount == 0 && !PlayableProbe.IsAbandoned && PlayableProbe.ResultTitle == "패배" && PlayableProbe.ResultClearedZonesText == "깬 구역 1/4"` → `capture: "all"` → `per_size: {"do": "PlayableProbe.RefreshLayout();", "expect": "PlayableProbe.IsResultInsideSafeArea"}` | — |
| G5-reload | `do: PlayableProbe.StopBot(); PlayableProbe.ReloadWithStage("stage_1_1_trial");` → `wait: PlayableProbe.Screen == "Lobby" && PlayableProbe.StageId == "stage_1_1_trial"`, `timeout` 30 | — |
| G5-depart | `do: PlayableProbe.UseRunSettings(5101, 1f); PlayableProbe.PressDepart(); PlayableProbe.StartBot(PlayableProbe.BotMode.Command \| PlayableProbe.BotMode.Map);` → `wait: PlayableProbe.Screen == "Battle" && PlayableProbe.ZoneOrder == 1 && PlayableProbe.RunSeed == 5101`(gdd G5 "고정 시드" — 지금 진입점 `UseRunSettings`(`PlayableProbe.cs:1029`)로 로비에서 0이 아닌 시드를 넣는다. `run_rules.defaultSeed` 0이면 시작 시각에서 뽑히므로 넣지 않으면 판마다 다르다) | — |
| G5-deadend | `wait: PlayableProbe.CurrentZoneKind == "deadend" && !PlayableProbe.IsTraveling`, `timeout` 240 → `expect: PlayableProbe.AreMembersInZone(PlayableProbe.ZoneOrder)`(바로 놓기로 도착) | — |
| G5-boss | `wait: PlayableProbe.CurrentZoneKind == "boss" && PlayableProbe.BossAliveCount == 1`, `timeout` 240 → `expect: PlayableProbe.ZoneState("d1") == "Cleared"` → `capture: true` | — |
| G5-pattern | `wait: PlayableProbe.BossPatternCount("roar") > 0`, `timeout` 120(결과 화면으로 가도 통과하지 않는다. 보스가 첫 포효(14초) 전에 쓰러지면 이 단계가 실패하고, 그러면 시험판 보스 웨이브의 `hpScale`만 올린다) | — |
| G5-win | `wait: PlayableProbe.Screen == "Result"`, `timeout` 300 → `expect: PlayableProbe.Outcome == "Win" && PlayableProbe.ResultTitle == "승리" && PlayableProbe.ResultClearedZonesText == "깬 구역 5/5" && PlayableProbe.Kills > 0 && PlayableProbe.BattleSeconds > 0f && PlayableProbe.BossPatternCount("roar") > 0`(`BossPatternCount`는 판마다 `StartRun`에서 0 — 이번 판의 실제 발동 수) → `capture: "all"` | — |
| G5 | 그대로 `NotImplemented("F15")` | F15 |
| G6·G7 | 그대로 `NotImplemented("F16")` | F16 |

- **봇**(`PlayableBot`, `#if UNITY_EDITOR`):
  - `BotMode.Command`(F12·F13): 그대로. 전투에서만 돈다.
  - `BotMode.Map`(새): `Screen == "Map"`이면 게임 시간과 상관없이 다음 `Update`에 E절 "처음 고를 구역"이 골라져 있으면 `PressMapDepart()`. 그래서 시험판에서는 z2 클리어 뒤 막다른 d1이 먼저 골라져 들르고, 그다음 z3 → z4. 고른 구역이 없으면 아무것도 하지 않는다.
  - `BotMode.Circle`(새, G4): 공격·회복 명령을 하나도 내리지 않는다. **매 프레임** 살아 있는 대원마다 지금 자리에서 1.5m 떨어진 땅(방향은 게임 시간 1초에 90°씩 돈다, 길 안으로 자름)에 사람과 같은 선 긋기 입력(`DragCommand`)으로 이동 명령을 다시 준다. **끝점은 사람 입력과 같은 판독으로 고른다**: `CommandInputPresenter.Resolve(i, 대원 화면 점, 후보 화면 점, false, …)`(`CommandInputPresenter.cs:106` — 끝점에 겹친 대원·적을 먼저 판독한다)가 `CommandPreview.Move`인 후보만 쓴다. 후보는 위 방향에서 시작해 45°씩 8방향, 처음 `Move`인 것. 8방향 모두 `Move`가 아니면 그 프레임에 그 대원은 건너뛴다. 셈: `ArmCommandTally()` 뒤 `CircleMoveAcceptedCount`(봇이 그은 선 중 그 대원 명령이 `Move`로 받아들여진 수), `CircleMovedMeters`(살아 있는 대원 좌표가 실제로 바뀐 거리 합, 미터), `AttackHealCommandsSinceArm`(그 뒤 `CommandModel`에 `Attack`·`Heal`·`Guard`가 들어간 수 — 봇·사람 모두). 목적지에 닿지 않아 F13 B절 "걸을 때"대로 기본 공격·회복이 나가지 않으므로 몬스터에게 진다. 게임 기획서 G4 "적에게서 먼 땅으로만 옮긴다"를 "공격 없이 걷기만 한다"로 바꿔 쓴 것이다(대원 이동 3m/s가 몬스터 0.7m/s보다 빨라 먼 땅으로 달아나면 지지 않는다 — 열린 질문 2).
  - 지움: `Equip`, `AutoNext`.
- 새 읽기·보조 진입점(`#if UNITY_EDITOR`): `WaveCount`, `EnemiesRemaining`, `HudEnemiesText`, `ZoneState(id)`(`"Locked"`·`"Open"`·`"Cleared"`), `CurrentZoneKind`, `MapVisibleCellCount`, `IsMapCellChecked(id)`, `SelectedMapZone`, `CanPressMapDepart`, `MapPreviewWaveCount`, `MapMemberHpLineCount`, `IsMapInsideSafeArea`, `MapElementsOverlap`, `TapMapCell(id)`(그 칸 버튼 `onClick`), `PressMapPrep()`, `PressPrepToMap()`, `PressMapDepart()`(`!interactable`이면 예외), `PressMapAbandon()`, `PressPauseAbandon()`, `IsAbandoned`, `ResultTitle`, `ResultClearedZonesText`, `IsResultInsideSafeArea`, `BattleSeconds`, `BossAliveCount`, `BossPatternCount(type)`, `ReloadWithStage(id)`(`PlayableStageOverride.StageId = id` 뒤 지금 장면을 다시 연다 — 장면의 `LifetimeScope`가 그 스테이지로 다시 만들어진다. 사람 길로는 F16 지도가 맡는다), `RunSeed`(이번 판 시드), `RefreshLayout()`(`Canvas.ForceUpdateCanvases()` 뒤 안전 영역 판넬을 지금 화면 크기·`Screen.safeArea`로 다시 맞춤 — 크기를 바꾼 뒤 배치를 읽기 전에 부른다), `PressPause()`(위 표시줄 일시정지 버튼 `onClick`), `IsPaused`, `IsPauseAbandonVisible`, `IsHudInsideSafeArea`, `HudElementsOverlap`, `ArmCommandTally()`, `CircleMoveAcceptedCount`, `CircleMovedMeters`, `AttackHealCommandsSinceArm`. 시드는 새 진입점을 만들지 않고 지금 `UseRunSettings(seed, enemyCountScale)`를 쓴다.
- **경로 형식**: `per_size`는 `do`·`expect`가 둘 다 있어야 한다(`tools/playable.py:150`). 실행기는 시작 전에 경로 전체를 검사하므로(`tools/playable.py:562`) 한 단계라도 틀리면 `--until G2`도 시작하지 못한다 — 경로를 고친 뒤 `python3 -B ./tools/playable.py --check`(그리고 `--route tools/playable/f14-balance.json --check`)를 먼저 통과시킨다(AC26).
- **수치 측정**(M1·M3, 새 `tools/playable/f14-balance.json`): G1 → `UseRunSettings(s, 1f)` → `PressDepart()` → `StartBot(Command | Map)` → `wait: Screen == "Result"`, `timeout` 600 → `expect: true`(기록만). 결과(`Outcome`, `BattleSeconds`, `AliveCount`)를 보고에 적는다. `python3 -B ./tools/playable.py --route tools/playable/f14-balance.json`을 시드 101·202·303으로 (경로 파일의 시드 줄만 바꿔) 세 번. 판정 경로가 아니라 측정이다(통과 조건은 AC20).

## 수용 기준

| 번호 | 기준 (확인할 수 있는 문장) | 확인 방법 | 확인 절차 |
|---|---|---|---|
| AC1 | 판정 경로 G2까지 통과: 출전하면 1-1 구역 1 웨이브 1/2, 생존 4명, 위 표시줄에 `남은 적 3` | 플레이 | `python3 -B ./tools/playable.py --until G2` 종료 코드 3 |
| AC2 | 판정 경로 G3까지 통과: 명령 봇으로 구역 1을 끝내면 맵이 뜨고 z1 ✓·z2 열림·z3 잠김·처치 > 0, 배낭 정비를 열었다 닫고, z2를 골라 출발하면 걸어서 도착해 웨이브 1이 시작된다 | 플레이 | `python3 -B ./tools/playable.py --until G3` 종료 코드 3, G3-map·G3-prep·G3-prep-back·G3-select·G3-travel·G3 pass |
| AC3 | 판정 경로 G4 통과: 일시정지하면 포기 버튼이 보이고 재개하면 숨는다. G4 집계 직전 모든 대원 명령이 `None`이고(G3-travel 출발 전 `StopBot()`), 봇이 사람 입력으로 그은 선이 `Move`로 받아들여져 대원이 실제로 걷고(`CircleMoveAcceptedCount > 0`, `CircleMovedMeters > 1`), 그동안 공격·회복·호위 명령이 0인 채 모두 쓰러져 결과가 패배, 생존 0, `깬 구역 1/4` | 플레이 | `python3 -B ./tools/playable.py --until G4` 종료 코드 3, G4-pause·G4-resume·G4-idle·G4 pass |
| AC4 | 판정 경로 G5의 승리 부분까지 통과: 시험판을 고정 시드 5101로 출전해, 막다른 구역 d1을 들른 뒤(바로 놓기 도착) 보스 구역으로 가 이번 판에 보스 패턴 `roar`가 실제로 한 번 이상 나고(결과 화면 도착으로는 통과하지 않음), 보스 구역을 깨면 결과가 승리·`깬 구역 5/5` | 플레이 | `python3 -B ./tools/playable.py --until G5-win` 종료 코드 3, G5-reload~G5-win pass |
| AC5 | 단계 전이(A절 표 11줄): 각 줄의 일이 그 단계에서만 일어나고, 다른 단계에서 부르면 경고 로그 + 상태 그대로 | 자동 테스트 | `python3 -B ./tools/run_tests.py --filter RunStageFlowTests` — 줄마다 한 케이스 + 잘못된 단계 호출 케이스 |
| AC6 | 웨이브 진행: 마지막 몬스터가 죽은 걸음(0번)에 웨이브가 닫히고, 정확히 60번째 걸음(`waveGapSeconds` 2.0 × 30)에 다음 웨이브가 열리며 61번째 걸음에 첫 몬스터가 나온다(59번째에는 안 열림). 등장은 1·19·37번째 걸음(`entryInterval` 0.6 = 18걸음). 구역 마지막 웨이브면 그 걸음에 Map, 보스 구역이면 그 걸음에 Result 승리 `waveGapSeconds` 0.01(30걸음/초에서 반올림 0)이면 쉼은 1걸음 — 클리어 다음 걸음에 다음 웨이브가 열린다 | 자동 테스트 | `RunStageFlowTests.WaveGapThenNextWave`, `TinyGapOpensNextStep`(시험 규칙 값 0.01), `LastWaveOpensMap`, `BossZoneClearWins` |
| AC7 | 같은 걸음에 생존 0과 웨이브 클리어가 겹치면 패배다. `SpawnTarget == 0`인 웨이브는 끝나지 않는다 | 자동 테스트 | `RunStageFlowTests.WipeAndClearSameStepIsLose`, `EmptyWaveNeverClears` |
| AC27 | 구역 클리어 때 날던 적 탄환이 남지 않는다: 마지막 몬스터가 죽는 걸음에 적 탄환이 대원 쪽으로 날고 있어도, Map에 들어간 뒤 `EnemyShotList`·아군 투사체·폭발이 0이고, `Depart` 뒤 이동 걸음들에서 대원 HP가 줄지 않는다 | 자동 테스트 | `RunStageFlowTests.ZoneClearClearsEnemyShots`(버섯 탄환을 띄운 채 마지막 몬스터를 죽임 → Map에서 수 0 → 출발 → 도착까지 HP 같음) |
| AC8 | 쉼·전투 시간은 프레임률에 기대지 않는다: 같은 시드로 웨이브 2개를 30·60·144fps 프레임 시간으로 돌려도 다음 웨이브가 열린 걸음 번호·첫 몬스터 걸음 번호·`TotalBattleSeconds`가 같고, **쉼 경계(60번째)를 가로지르는 긴 프레임 하나(예: 0.5초)와 같은 총 시간을 짧은 프레임으로 준 것도 같다**(웨이브를 열 때 남은 걸음이 버려지지 않는다). 일시정지 중에는 쉼·전투 시간이 줄거나 늘지 않는다 | 자동 테스트 | `RunStageFlowTests.GapAcrossFrameRates`, `LongFrameAcrossGapBoundary`, `PauseFreezesGap` |
| AC9 | 등장 줄 세우기: `count`·`enemyCountScale` 반올림, `both`는 항목 안에서 오른쪽부터 번갈아, `entryInterval`마다 한 마리(첫 마리는 웨이브를 연 다음 걸음), HP·피해는 항목 배수 | 자동 테스트 | `SideEntryMathTests`(항목 1개·2개·`both` 홀수·배율 0.5 반올림·배율 0 다섯 케이스), `MonsterSpawnTests.EntryIntervalAndScales` |
| AC10 | 등장 자리: 몸 전체가 화면 밖에서 시작하고 데이터 방향 쪽에 있다. 그 방향 길 끝에 막히면 그 길 끝 점(끝값 포함)에 놓이고 반대쪽으로 뒤집히지 않는다. z는 `[laneZMin + 0.8m, laneZMax − 0.8m]` 안 | 자동 테스트 | `MonsterSpawnTests.SideEntryOffScreen`, `SideEntryClampsToSameLaneEnd`(1-1 z1처럼 카메라가 길 왼끝에 붙은 경우), `SideEntryDepthInLane` |
| AC11 | 같은 시드·같은 데이터면 웨이브의 등장 순서·방향·자리가 같고, 다른 시드면 z가 다르다 | 자동 테스트 | `MonsterSpawnTests.SameSeedSameEntry` |
| AC12 | 구역 상태: 시작 구역만 Open, 클리어하면 Cleared + `links`의 Locked → Open, 순서 자유(다른 Cleared 구역에서 열린 Open 구역으로 출발 가능), Locked·Cleared·지금 위치로는 출발 거절. 판을 다시 시작하면 처음 상태(A27) | 자동 테스트 | `ZoneMapServiceTests`(시험판 데이터: z2 클리어 → z3·d1 Open, d1 클리어 뒤 z3 출발 가능, 다시 시작 초기화) |
| AC13 | 걸어가기·바로 놓기: x로 맞닿은 구역은 F11대로 걸어가고, 맞닿지 않은 구역(막다른 구역 오가기)은 같은 호출에서 모든 대원(쓰러진 대원 포함)이 도착 자리에 놓이고 `InZone(to)`, 그 뒤 웨이브 1이 열린다 | 자동 테스트 | `ZoneTravelServiceTests.NonAdjacentZonePlacesAtOnce`, `ZoneLinkMathTests`(맞닿음 오른쪽·왼쪽·떨어짐·겹침 없는 끝값) |
| AC14 | 이동 중에는 몬스터가 나오지 않고, 도착한 걸음에 웨이브 1이 열려 다음 걸음부터 나온다 | 자동 테스트 | `RunStageFlowTests.NoSpawnWhileTraveling` |
| AC15 | 쓰러진 대원은 판 안에서 살아나지 않는다(맵·정비에 부활 길이 없다, HP 0 유지, 가방 잠금 유지). 다음 판 시작에서 모든 대원 HP가 최대 | 자동 테스트 | `RunStageFlowTests.DownedStaysDownUntilNextRun` |
| AC16 | 포기: 맵과 일시정지 중 전투에서만 되고, 결과는 패배 + `IsAbandoned`. 일시정지가 아닌 전투·정비·결과에서는 거절 | 자동 테스트 | `RunStageFlowTests.AbandonFromMapAndPause` |
| AC17 | 보스 패턴: `roar`는 예고 뒤 모든 몬스터의 어그로·잠금을 지우고, `summon`은 `maxAlive`를 넘지 않게 양옆에 바로 놓고 남은 적에 더한다. 예고 중 보스는 움직이지·때리지 않는다. 돌진 중에는 시작하지 않고, 둘이 같이 차면 목록 앞부터 하나씩. 보스가 죽으면 멈춘다. 시계는 프레임률에 기대지 않는다 | 자동 테스트 | `BossPatternTests`(포효 효과, 소환 상한(살아 있는 수 5·상한 6이면 1마리), 돌진 중 대기, 동시 만기 순서, 보스 사망 정지, 30/144fps 같은 발동 걸음) |
| AC18 | 데이터: 1-1과 시험판이 검사를 통과하고, 웨이브 적 수 합이 3~12, 배포 데이터 본길·보스 웨이브 2~3·막다른 1~2(시험판만 1~3), 막다른 구역 `links` 빈 배열, 보스까지 막다른 구역 없이 가는 길, (col,row) 중복 없음, 무방향 선 ≤ 12. 잘못된 값(웨이브 적 13마리, 막다른 구역에 링크, 보스 아닌 구역에 보스 몬스터, 지운 칸 `burningSeconds`가 남음, **시험판과 같은 웨이브 1개짜리 본길을 `isTrial` false 스테이지에 둠**, 무방향 선 13개)은 실패 | 자동 테스트 | `python3 -B ./tools/check_data.py` exit 0, 그리고 `python3 -B ./tools/check_data.py --root <잘못된 사본>` exit ≠ 0(여섯 경우 — 검사 자체 시험 함수에 넣는다) |
| AC19 | 스테이지를 하나 더 넣는 일이 데이터 파일 추가로 끝난다: 코드에 `stage_1_1`·`z1`·`d1`·`boar_chief`·웨이브 수·구역 수가 없다 | 자동 테스트 | `StageDataLoadTests`에 시험판으로 `RunService` 한 판(막다른 구역 → 보스 → 승리, 적 체력을 시험값으로 낮춤) 케이스. `grep -rn 'stage_1_1\|"z1"\|"d1"\|boar_chief' Assets/Game/02.Scripts`가 0줄 |
| AC20 | 수치 측정: 1-1을 명령 봇으로 시드 101·202·303 세 번 돌린 결과(승패·전투 시간·남은 생존)를 보고에 적고, 승리 2회 이상(M3)·승리 판 전투 시간 4~7분(M1). 벗어나면 `hpScale`·`damageScale`만 고쳐 다시 잰다 | 플레이 | "판정 경로" 절 수치 측정 — `python3 -B ./tools/playable.py --route tools/playable/f14-balance.json` 세 번, 결과 줄 |
| AC21 | 맵·결과·위 표시줄 글자: 맵 칸 종류·상태(자물쇠·✓·지금), 미리보기(적 유형 이름·웨이브 수·보상), 대원 HP 4줄, 결과 제목·깬 구역·처치·전투 시간 `m:ss`·영혼석 `—`·경험치 `—`, 위 표시줄 `웨이브 n/N`·`남은 적 N`이 데이터대로 나온다 | 자동 테스트 | 새 시험 `ZoneMapPresenterTests`·`ResultPresenterTests`·`BattleHudPresenterTests`(View에 넘기는 `UpdateUI` 인자 비교) |
| AC22 | 노치 기기에서 가장자리 UI(맵 버튼·미리보기·대원 HP, 일시정지 중 위 표시줄의 포기 버튼, 결과 버튼)가 가려지지 않고, 9:19.5·9:21·3:4(가로 게임이라 19.5:9·21:9·4:3)와 16:9에서 맵·결과·표시줄이 잘리거나 겹치지 않는다 | 플레이 | G3-map(맵)·G4-pause(전투 중 일시정지 — 포기 버튼이 보이는 상태)·G4(결과) `capture: "all"`의 `per_size` 조건 통과 + 캡처 네 화면비를 직접 열어 본 목록(경로·본 것)을 보고에 적는다 |
| AC23 | 보스는 기존 멧돼지 그림을 `viewScale` 1.6 배·`tint` 색으로 그려 일반 멧돼지와 구별된다 | 사람 | G5-boss 캡처(`capture: true`)를 사용자가 본다. 새 그림 0 |
| AC24 | 양옆에서 몇 마리씩 들어오는 템포와 웨이브 사이 쉼이 늘어지지 않고, 맵에서 다음 구역을 고르는 흐름이 읽힌다(gdd 10절) | 사람 | 사용자가 Game 탭에서 Play → 1-1을 끝까지 해 본다. 간격·쉼은 데이터 값만 바꾼다 |
| AC25 | 컴파일 오류 0, EditMode 전체 통과(아래 "기대 변경 허용" 표의 것만 기대가 바뀜). 명령 종료 이유는 시점별로 맞다: 사망 직후 `ClearDowned()` 단위 시험에서 `MemberDown`·`AllyDown`, Map 진입 뒤 전원 None·`Reset`, 첫 이동 걸음 뒤 생존자 None·`Travel`·사망자 None·`MemberDown`, 도착 뒤 사제 `Heal` 미복원 | 에디터 | `python3 -B ./tools/editor_ready.py` 오류 0, `python3 -B ./tools/run_tests.py` `TESTS: PASS n/n`(그중 `CommandServiceTests.ClearDownedMarksMemberAndAllyDown`, `LastStepDeathIsNotRestoredAfterMapAndDepart`) |
| AC26 | 판정 경로 파일 전체와 수치 측정 경로가 실행기 형식 검사를 통과한다(모든 `per_size`에 `do`·`expect`) | 자동 테스트 | `python3 -B ./tools/playable.py --check` OK, `python3 -B ./tools/playable.py --route tools/playable/f14-balance.json --check` OK |

### 기존 테스트

건드리는 흐름(판 진행·웨이브·등장·재배치·부활·전리품·구역 이동)의 시험을 `grep -n "WaveRepository|WaveData|NextWave|RunPhase.Prep|RunPhase.Result|IsBurningTime|RemainingSeconds|WavesSurvived|CompletedWave|Revive|GrantWaveLoot|LootService|MonsterRecycle|BeginWave|TickSpawn|SpawnTarget|SpawnInterval|PickHeadingAngle|Burning|TryBeginTravel|FinishWave|Outcome|wave0|spawn_rules|SpawnRules"`(`Assets/Game/Tests/EditMode`, 커밋 `1ae92393`)로 전수 찾아 열어 마지막 기대를 새 흐름과 대조했다. 걸린 파일 22개 중 아래 표에 없는 것은 대조 결과 기대가 그대로다:
- `BagServiceTests`(`DownMemberEquipmentIsLockedUntilRevive` — 이름에만 Revive, 부활 호출 없음, 잠김 기대 그대로. `ClearOnLobby` — Prep·Result를 직접 세팅), `BagTestItems`(준비 코드), `HpLossTrailTests.HealOrReviveEndsLossAtOnce`(순수 계산, 이름에만 Revive), `MemberViewSpriteTests.DownedSwapsSpriteDimsAndRevives`(그림 상태만), `MonsterBehaviorTests.ContactApproachesThenHitsEveryInterval`(`InitialAttackDelay` 그대로 남는 칸), `CommandServiceTests.ReturnAndNewRunResetSelectionAndCommands`(Result 직접 세팅), `DataLoadTests.CharactersLoadInOrderWithStartItems`(캐릭터만). 위 표시줄 요소는 이름 글자(`"Threat"`)와 타입(`WaveProgressMath`·`WaveNodeState`)으로도 다시 찾았다(`grep -rn "Threat\|WaveProgressMath\|WaveNodeState\|Burning" Assets/Game/Tests`) — 걸린 `HudUiSceneTests.TabletTopLabelsDoNotOverlapTimer`·`WaveProgressMathTests`는 아래 표에 있다
- `StartRun(seed, 0)`을 쓰는 42곳은 B절 "`SpawnTarget == 0`인 웨이브는 끝나지 않는다"로 지금처럼 Battle에 머문다(아래 표의 것만 다른 이유로 바뀐다).
- F13 구현이 같은 시험 파일(`TestRunContext`, `CommandServiceTests`, `CombatWaveTests`, `MemberAttackMotionTests`)을 동시에 고친다. **F13이 끝난 뒤의 파일**에서 아래 표의 케이스를 찾아 고친다. F13이 더한 시험은 F14 흐름과 부딪히면(부활·웨이브 시간·`NextWave`를 쓰면) 이 표의 같은 이유로 고칠 수 있다 — 고친 이름을 보고에 적는다.

- **준비 코드 이행은 일반 규칙으로 허용한다(디렉터 결정)**: 끝 단언(기대값·끝 상태)은 그대로 두고 준비 부분(장착·입력·걸음 순서·상태 진입 — 예: Prep 대신 Map으로 들어가기, `NextWave` 대신 구역 웨이브를 여는 보조, 시험 스테이지·`ZoneMapService.MarkCleared`로 출발 조건 만들기, F13 보조 이름 따르기)만 새 흐름에 맞게 바꾸는 것은 아래 표에 없어도 된다. 바꾼 테스트 이름과 바꾼 준비를 보고에 적는다. 아래 표는 **끝 단언이 바뀌는 것**만 적는다.

기대 변경 허용(이 목록에 있는 것만 구현 단계가 기대값을 고칠 수 있다):

| 테스트 | 지금 기대(끝 상태·값) | 새 기대 | 이유(기획서 절) |
|---|---|---|---|
| `RunServiceTests` 전체(13개: `WaveScheduleAndWin`, `TimeEndAndWipeInSameStepIsLose`, `WipeMidWaveIsImmediateLose`, `WavesSurvivedOnLoseIsLostWaveMinusOne`, `BurningTimeWindow`, `PauseStopsTime`, `FrameRateDoesNotChangeStepCount`, `LongWaveSameStepCountForDifferentFrameSplits`, `SpeedDoubles`, `PhaseSubscribersSeeFinalValues`, `LeftoverFrameTimeIsDroppedAtWaveEnd`, `SameResultAcrossWavesForDifferentFrameSplits`, `ReturnToLobbyThenNewRunStartsFresh`) | 10웨이브 시간표, 시간 끝 → Prep·Win, 버틴 웨이브, 버닝 창, 남은 시간 | 시간 웨이브 케이스(`WaveScheduleAndWin`·`TimeEnd…`·`WavesSurvived…`·`BurningTimeWindow`·`LongWave…`·`LeftoverFrameTime…`·`SameResultAcrossWaves…`)는 **지운다**(AC5~AC8의 새 시험이 대신). `WipeMidWaveIsImmediateLose`·`PauseStopsTime`·`FrameRateDoesNotChangeStepCount`·`SpeedDoubles`·`PhaseSubscribersSeeFinalValues`·`ReturnToLobbyThenNewRunStartsFresh`는 남기되 `RemainingSeconds` 대신 `TotalBattleSeconds`·걸음 수로, Prep 대신 Map으로, 초기화 확인 항목은 새 `RunModel` 칸으로 | A·B절, 옛 코드 정리 |
| `MonsterSpawnTests` 전체(13개) | v1 정규·버닝 생성 수·간격·방향 비율·자폭 무리·`ResolvePlacement` 후보 | 버닝·방향·자폭 무리·실제 v1 웨이브 데이터 케이스(`RealDataCountsTypesAndFirstWaves`, `WaveScalesApplied`, `ZeroScaleSpawnsNothing`, `SpawnDistanceByVisibleArea`, `HeadingUniformWhenStill`, `HeadingFrontBiasedWhenMoving`, `BombsSpawnInGroups`, `BurningExtrasOnlyInWindow`, `BurningExtrasAlternateSidesAndTypes`, `SameSeedSameSpawnSequence`)는 지운다. 원근 화면 밖 케이스 3개(`B1B2SpawnClipsBoundaryFixtureButPreservesCentralDistance`, `FieldProjectionDoesNotSpawnInsideDetachedCameraView`, `FieldEdgeFallbackChecksEveryViewSideInPerspective`)는 `ResolveSideEntry`로 옮겨 "화면 밖 / 같은 방향 길 끝" 기대로(마지막 것의 "옆면 후보" 기대는 C절대로 "같은 방향 길 끝"이 된다) | C절 |
| `MonsterRecycleTests` 전체(5개) | 재배치 | 파일 지움 | E1, 옛 코드 정리 |
| `LootServiceTests` 전체(7개) | 웨이브 끝 전리품 | 파일 지움 | D3·E9 |
| `ReviveTests` 전체(5개) | `DownedMemberSlotsDoNotTick`·`DownedMemberIsNotHealedNorShareProviderNorReceiver`·`CanChangeEquipmentOnlyWhenAlive`: 쓰러진 대원 규칙. `ReviveInPrep…`·`ReviveIsRejected…`: 부활 | 부활 두 케이스 지움. 앞 세 케이스는 기대 그대로 두고 파일을 `DownedMemberTests`로 이름만 바꿀 수 있다(.meta 함께 `mv`) | A30 |
| `AutoEquipPlannerTests` 전체 | 보관함 자동 장착·부활 먼저 | 파일 지움 | 옛 코드 정리(`AutoEquipPlanner`) |
| `PlaceholderCombatTests.BurningTimeSpawnsExtra` | 버닝 추가 생성 수 | 지움 | E1 |
| `PlaceholderCombatTests.SameSeedSameResultAcrossFrameSplits` | 같은 시드 프레임 나눔에서 `RemainingSeconds`·v1 웨이브 생성이 같다 | `TotalBattleSeconds`·구역 웨이브 생성이 같다 | B·C절 |
| `PlaceholderCombatTests.NoEnemiesWhenEnemyCountScaleIsZero` | v1 웨이브에서 적 0 | 구역 웨이브에서 적 0이고 Battle 유지 | B절 빈 웨이브 |
| `CombatWaveTests.NewRunStartsWithZeroCooldownsCountsAndFullHp` | 결과 → 로비 → 새 판에서 `ReviveCount` 0·`LastRevivedMember` −1 포함 초기화 | 부활 두 줄 지움, 나머지 그대로. 결과로 가는 준비가 v1 웨이브 시간이면 생존 0으로 | A30, B절 |
| `CombatWaveTests.ProjectilesClearedWhenWaveEnds` | 웨이브 끝에 Prep, 투사체 0 | 구역 끝에 Map, 투사체·폭발 0 | A절(맵 들어갈 때 비움) |
| `CommandServiceTests.LastStepDeathThenReviveDoesNotRestoreCommand`(이름을 `LastStepDeathIsNotRestoredAfterMapAndDepart`로) | 마지막 걸음 사망 → Prep → 부활 → `NextWave` → 명령 None·`MemberDown`, 사제 `AllyDown` | 시점마다 따로 본다(종료 이유는 뒤 초기화가 덮어쓴다 — `CommandService.cs:46,64,78`, `RunService.cs:135`): ① **사망 직후는 `ClearDowned()` 단위 시험으로**(새 `CommandServiceTests.ClearDownedMarksMemberAndAllyDown`): 대원 1 HP 0 → `ClearDowned()` → 대원 1 None·`MemberDown`, 그를 향한 사제 `Heal`은 None·`AllyDown`, 고르기 −1 ② 통합 시험: 구역 마지막 몬스터를 잡는 걸음에 대원 1 사망 → Map 진입 뒤(`ResetForRun`) 모든 대원 None·`Reset`, 고르기 −1 ③ `Depart`로 맞닿은 구역 출발 → 첫 이동 걸음 뒤: 살아 있는 대원 None·`Travel`, 쓰러진 대원 1은 None·`MemberDown`(이동 시작의 `ClearAll(Travel)` 뒤 같은 `Step`의 `ClearDowned()`가 덮는다) ④ 도착 뒤 다음 걸음: 대원 1 HP 0·None, 사제 명령이 대원 1을 향한 `Heal`로 돌아오지 않음(None). 부활 단계 지움 | A30, A절 |
| `CommandServiceTests.TravelHasSolePositionOwnership` | Battle에서 `TryBeginTravel(links[0])` 받아들임 | 구역 1 클리어(또는 `ZoneMapService.MarkCleared`) 뒤 Map → `Depart`로 이동 시작. 좌표 주인 기대 그대로 | E절 |
| `ZoneTravelServiceTests.OnlyLinkedZonesCanBeEnteredOnceDuringBattle` | Battle 중 `links` 순서대로 매 구역 `TryBeginTravel` 받아들임, 링크 없는 곳 거절 | 이름 `OnlyOpenZonesCanBeEntered`로: Locked 구역 거절, 구역을 `MarkCleared`한 뒤 열린 구역만 받아들임, 이동 중 두 번째 거절, Cleared·지금 구역 거절. 도착 걸음 기대 그대로 | E절 |
| `ZoneTravelServiceTests.FixedStepsAndFallenMemberArrivalMatchAcrossFrameRates` | `StartRun` 뒤 바로 `TryBeginTravel(zones[1])` | 그 앞에 시작 구역 `MarkCleared`(시험 보조)만 더함. 걸음 수·도착 자리 기대 그대로 | E절 |
| `StageDataLoadTests.AlternativeThreeZoneStageCanTravelToItsDeadEnd` | `fork`(x 0, 길이 10) → `offshoot`(x 10, 맞닿음) 걸어가 x 14 | 시험 스테이지에서 `fork`를 Cleared로 둔 뒤 같은 기대(맞닿아 걸어감). 구역 `waves`가 비어 데이터 검사와 다르지만 이 시험은 `ZoneTravelService` 단위라 그대로 | E절 |
| `DataLoadTests.WavesLoadInOrder` | v1 웨이브 10개 순서·버닝 | 지움(1-1 구역 웨이브 읽기는 `StageDataLoadTests` 새 케이스) | 옛 코드 정리 |
| `DataLoadTests.RunRulesAndPlaceholderCombatLoad` | `SpawnMargin` 70, `BurningIntervalScale` 0.5, 웨이브 1 `SpawnCount` 98 | 뒤 두 줄 지움, `EntryInterval` 0.6·`WaveGapSeconds` 2.0 확인 더함 | 데이터 스키마 |
| `MonsterDataTests.WavesHaveSpawnFields` | v1 웨이브 칸 | 1-1 구역 웨이브 칸(몬스터 참조·수·배수·방향) | C1 |
| `MonsterDataTests.SpawnRulesLoad` | 버닝 유형 가중치 `slime`·`boar` | 새 칸 `entryInterval`·`entryDepthMargin` | 데이터 스키마 |
| `MonsterDataTests.FiveMonstersOnePerBehavior` | 몬스터 파일 5개, 행동마다 1개 | 보스가 아닌 몬스터 5개·행동마다 1개, 보스 1개(`boar_chief`) | D절 |
| `MemberAttackMotionTests.DownedBeforeHitCancelsDamageAndReviveStartsFresh` | 쓰러지면 대기 명중 취소, `ReviveMember` 뒤 모션 처음부터 | 부활 뒷부분 지움(취소 기대 그대로) | A30 |
| `DQRenderBoundaryIntegrationTests.MainCameraHitAndPresenterLifecycleBoundaries` | 원인 `revive`·`wave-start`·`run-start` 셋에서 그림 상태 초기화, Prep 세팅 | 원인 `revive` 지움(`wave-start`·`run-start` 그대로), Prep 세팅은 Map 또는 Prep 그대로(둘 다 Battle 아님) | A30 |
| `HudUiSceneTests.TabletTopLabelsDoNotOverlapTimer`(`HudUiSceneTests.cs:75~91`) | 태블릿 위 표시줄에서 `Wave`·`Kills`·`Threat` 글자 오른쪽 끝이 `Remaining`(남은 시간) 왼쪽 끝보다 왼쪽 | `Threat`를 목록에서 뺀다(요소 삭제). `Wave`(`웨이브 n/N`)·`Kills`(처치) 글자가 `Remaining`(이제 `남은 적 N`) 왼쪽 끝보다 왼쪽 — 같은 겹침 검사 유지 | F절 |
| `WaveProgressMathTests.NodesTrackOneBasedWave`(파일 전체, 6 케이스) | `WaveProgressMath.Resolve`·`WaveNodeState`(v1 10웨이브 점) | 파일 지움 — `Run/Utils/WaveProgressMath.cs`·`WaveNodeState`와 함께(웨이브 점 삭제, F절) | F절, 옛 코드 정리 |
| `HudUiSceneTests.PrepReflowsWithoutOverlappingBagAndStash` | 부활 버튼 사각형이 가방·보관함과 안 겹침 | 부활 버튼 비교 줄 지움, 나머지 그대로 | F절 |

## 열린 질문
1. 패배(전멸·포기)한 뒤 결과의 "상점으로"가 상점을 여는가, 지도로 가는가: gdd V4 나가는 길은 V5뿐이고 S16은 "몬스터를 모두 물리치면 열린다"라 패배 뒤 상점은 정해지지 않았다. F14는 승패 모두 같은 버튼(임시로 로비)으로 두고 F15가 정한다.
2. 게임 기획서 G4 "대원을 적에게서 먼 땅으로만 옮긴다"는 대원 이동(3m/s)이 몬스터(약 0.7m/s)보다 빨라 그대로 하면 지지 않는다. 판정은 "공격 없이 짧게 걷기만 한다"(`BotMode.Circle`)로 했다 — gdd 8절 G4 문장을 이렇게 바꿔도 되는지 디렉터가 정한다.
3. 1-1 웨이브 수치·우두머리 체력은 가정이다(위 표). AC20 측정 결과로 배수만 바꾼다.
4. 일시정지 중 "포기"는 확인 창 없이 한 번에 결과로 간다(A28 "포기할 수 있다"만 있음). 잘못 누름이 문제면 확인 창을 나중에 더한다.

## L2 소비처·어셈블리 계약

| 파일·줄(기존/신규) | 현재 계약 | 변경 후 계약 | 소속 asmdef | 허용 참조 → 호출할 로거·DI·서비스 | 경계에서 할 일·반례 |
|---|---|---|---|---|---|
| `Features/Run/Service/RunService.cs:102-152`(`Step`) | ① 남은 시간 자르기 ② 버닝 ③ 생성 ③-1 이동 ④⑤ 전투 ⑥ 패배 ⑦ 시간 끝 | B절 ①~⑨ | Game | Run → Monster·Stage·Command·Combat 서비스, `GameLogger` | 생존 0과 클리어 같은 걸음 = 패배, 쉼 시작 걸음 ⑧ 건너뜀, 빈 웨이브 안 끝남 |
| `Features/Run/Service/RunService.cs:225-269`(`BeginWave`·`FinishWave`·`EndRun`) | 웨이브 시간 세팅, Prep·전리품, 버틴 웨이브 | 구역 웨이브 열기, Map·Result, 명령·투사체 비우기 | Game | 같음 | Map 들어갈 때 명령 None, 결과에서 `IsAbandoned` |
| `Features/Stage/Service/ZoneTravelService.cs:39-51`(`TryBeginTravel`) | Battle·이동 아님·`from.links`에 있음 | Battle·이동 아님·`ZoneMapModel` Open, 맞닿지 않으면 바로 놓기 | Game | Stage → `ZoneMapModel`(읽기), Party 모델(쓰기 — 좌표 주인 그대로), `EventBus` | 순서 자유(d1 → z3), 쓰러진 대원도 바로 놓기 |
| 신규 `Features/Stage/Service/ZoneMapService.cs` | — | 구역 상태(잠김·열림·클리어·고른 구역)의 유일한 쓰는 곳. 지금 구역은 갖지 않고 `ZoneTravelModel.CurrentZone`을 읽는다 | Game | Stage → `ZoneMapModel`(쓰기), `ZoneTravelModel`(읽기), `StageData` | 이미 Open·Cleared인 링크는 그대로 |
| `Features/Run/Service/RunService.cs:225-232`(`BeginWave`의 `_accumulatedSteps = 0d`) | 웨이브를 열 때 누적 걸음 버림 | 버리지 않음(B절 누적 보존), 쉼·등장은 걸음 수 | Game | 같음 | 긴 프레임이 쉼 경계를 가로질러도 같은 걸음 번호 |
| `Features/Monster/Service/MonsterSpawnService.cs:38-180` | v1 생성·방향·`ResolvePlacement` 후보 | C절, `ResolveSideEntry`, `SpawnNow` | Game | Monster → `PerspectivePlacementMath`(HD2D 계산, float 인자), `StageLaneMath`, Party 모델(읽기) | 카메라가 길 끝에 붙은 구역에서 같은 방향 길 끝 |
| `Features/Monster/Service/MonsterBehaviorService.cs`(F13 이후 `Tick`) | 목표 고르기(F13 `MonsterTargetRule.Pick`)·행동 | 보스면 패턴 시계·예고 중 멈춤(`BossPatternService`) | Game | Monster 안 | 돌진 중 대기, 같은 걸음 두 패턴 |
| `App/GameSceneLifetimeScope.cs:44` | 스테이지 = `run_rules.stageId` | `#if UNITY_EDITOR` `PlayableStageOverride.StageId` 우선 | Game(App) | App → Stage 저장소 | 빌드에는 덮어쓰기가 없다(`#if`) |
| `App/PlayableProbe.cs`(`ReloadWithStage` 등) | — | 판정 진입점, 게임 코드는 Probe를 모른다 | Game(App, `#if UNITY_EDITOR`) | App → 모든 Presenter·Model 읽기, 버튼 `onClick` | 버튼이 `!interactable`이면 예외 |

## 작업 규모

`.ai/rules/work-levels.md` 대조: **L2**.
- 상태 소유권·구조 변경: 판의 단계 기계에 `Map`을 더하고 웨이브 끝 규칙(시간 → 전멸)과 판 끝 규칙(마지막 웨이브 → 보스 구역)을 바꾼다. 구역 상태의 새 주인(`ZoneMapService`)이 생기고 `ZoneTravelService.TryBeginTravel`의 조건 출처가 바뀐다.
- 데이터 스키마 변경: 스테이지(웨이브 값·`mapCol`·`mapRow`·`isTrial`), 몬스터(`name`·`viewScale`·`tint`·`boss`), 등장·판 규칙 칸 추가·삭제(콘텐츠 규칙 "스키마 변경은 L2").
- 결과가 달라지는 계산이 넷: 상태 전이(단계·웨이브·쉼), 기하(양옆 화면 밖 자리·길 끝), 시간(등장 간격·쉼·보스 패턴 시계), 수치 규칙(소환 상한, 남은 적). 셋 이상이라 **구현 전 `design-reviewer` 설계 검토가 필요하다.** 마감 리뷰는 `spec-reviewer`·`validator-client`·`algorithm-tester`(상태 전이·시간·등장 계산).
- 나누지 않은 이유: 등장·웨이브 끝·맵·보스가 한 단계 기계에 물려 있어(웨이브 끝 → 맵 → 출발 → 도착 → 웨이브) 나누면 중간 판이 돌지 않는다. 대신 변경 목록을 Run·Stage·Monster 셋으로 묶고 판정 경로의 하위 단계로 순서대로 확인한다.

## 설계 검토 반영 (r1)

`f14-design-r001`(FAIL) 지적 → 고친 곳.

| 지적 | 고친 절 | 수용 기준 |
|---|---|---|
| D01 `per_size`에 `do` 없음 | 판정 경로: G3-map·G4·새 G4-pause의 `per_size`에 `do: RefreshLayout()`, "경로 형식" 줄, 새 진입점 `RefreshLayout` | AC26(`--check` 전체), AC22 |
| D02 포효 없이도 통과 | 판정 경로 G5-pattern(결과로 통과 안 함), G5-win `expect`에 `BossPatternCount("roar") > 0`(판마다 0) | AC4 |
| D03 G5 시드 없음 | G5-depart에 `UseRunSettings(5101, 1f)`(지금 진입점)·`RunSeed == 5101`, 측정 경로도 `UseRunSettings` | AC4 |
| D04 G4가 패배만 봄 | `BotMode.Circle` 끝점을 `CommandInputPresenter.Resolve`가 `Move`인 후보로, 셈 `CircleMoveAcceptedCount`·`CircleMovedMeters`·`AttackHealCommandsSinceArm`, G4 `expect` | AC3 |
| D05 적 탄환 잔존 | A절: 구역 클리어·결과 때 `ClearProjectiles` + `ClearMonsters`(적 탄환 포함) | AC27 |
| D06 쉼 float 잔차·누적 걸음 소실 | B절 ⑧ 걸음 수 쉼, 누적 걸음 보존, C절 등장 간격도 걸음 수, L2 표 | AC6, AC8 |
| D07 `AllyDown` 기대가 덮어써짐 | 기대 변경 허용 `CommandServiceTests` 줄을 세 시점(①②③)으로 | AC25 |
| D08 시험 누락 | 기대 변경 허용에 `HudUiSceneTests.TabletTopLabelsDoNotOverlapTimer`·`WaveProgressMathTests`, 옛 코드 정리, "기존 테스트" grep 식 | AC25 |
| D09 웨이브 수 하한 불일치 | 데이터 스키마·데이터 검사: 배포 2~3/1~2, `isTrial`만 1~3 | AC18(1웨이브 본길 거절 사례) |
| D10 일시정지 포기 버튼 화면비 확인 없음 | 판정 경로 G4-pause·G4-resume | AC3, AC22 |
| S01 지금 구역 중복 소유 | E절·L2 표: `ZoneMapModel`에서 지금 위치 뺌, `ZoneTravelModel.CurrentZone` 읽기 | AC12 |
| S02 선 12개 고정 | E절 선 수 = 무방향 쌍, 데이터 검사 ≤ 12 | AC18 |

- 디렉터 피드백: 준비 코드 이행은 일반 규칙으로 허용("기존 테스트" 절), 표에는 끝 단언이 바뀌는 것만. F13 이름은 F13 기획서 기준이고 구현 단계가 실제 이름으로 읽는다(머리말 그대로).

### 수정 확인 반영 (fix-r001)

`f14-design-fix-r001`(FAIL — D04·D06·D07 남음), 디렉터 지정 수정 방향 그대로.

| 지적 | 고친 절 | 수용 기준 |
|---|---|---|
| fix-r001 D04 봇이 도착 뒤 다시 명령 | 판정 경로 G3-travel `do` 앞 `StopBot()` 복원, 새 G4-idle(`AreAllCommandsNone`) | AC3 |
| fix-r001 D06 양수 쉼이 0걸음 | B절 ⑧ `max(1, round(waveGapSeconds × stepsPerSecond))` | AC6(`TinyGapOpensNextStep`) |
| fix-r001 D07 첫 이동 걸음 뒤 사망자 이유 | 기대 변경 허용 `CommandServiceTests` 줄을 네 시점(①단위 ②Map ③첫 이동 걸음 ④도착)으로 | AC25 |
