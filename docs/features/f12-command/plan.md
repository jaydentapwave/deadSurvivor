# F12 명령 조작 기획서

- 상태: 초안 r1 (2026-11-30, 승인 대기 — 디렉터가 게임 단위 진행 규칙으로 대신). r1: 구현 전 L2 설계 검토 `f12-design-r001`(FAIL, 필수 D01~D08·후속 S01)을 반영 — 끝의 "설계 검토 반영" 절
- 서버 필요: 아니오
- 관련 문서: [게임 기획서](../../game/gdd.md) v3 F12(S1), 0.1절 E2·E3, 기둥 P1(v3), 2절 L1, 6절 V2, 가정 A19·A21·A30·A31. 판정 단계 G1·G2·G3(F12 몫까지, "판정 경로" 절). 앞 기능 [F11 기획서](../f11-sideview/plan.md) D절(기준점 원본·구역 이동), F절(아래 카드 줄). 참고 분석 `docs/research/battleheart-분석-2026-11-29.md`(읽기 전용, 조작 비교 참고만)
- 구현 작업 규모: **L2** — 대원 좌표(`PartyMember.Position`)를 쓰는 쪽이 F11의 `ZoneTravelService` 하나에서 둘(구역 안 = 새 `CommandService`, 이동 중 = `ZoneTravelService`)로 나뉜다(이미 있는 시스템의 상태 소유권 변경). 결과가 달라지는 계산이 넷(명령 상태 전이, 화면 좌표 고르기·땅 광선 기하, 고정 걸음 이동 시간 계산, 선 표시 화면 처리)이라 `work-levels.md` 기준으로도 **구현 전 `design-reviewer` 설계 검토가 필요하다.**
- 구현: Codex(다음 단계는 이 기획서만 읽는다). 마감 리뷰: Opus(모델 역할 분담)
- 기준 코드: 커밋 `750fb85d`(F11 끝). 줄 번호는 이 커밋 기준이다.

## 목표
대원 4명에게 하나씩 명령한다. 대원(또는 아래 대원 카드)을 탭해 고르고, 적에게 선을 그으면 그 적을 공격, 동료에게 그으면 회복(사제)·호위(그 밖), 땅에 그으면 그 자리로 걸어간다. 명령은 다음 명령이 올 때까지 유지된다(기둥 P1 v3).
F12는 "누구를 목표로 삼고 어디에 서는가"만 바꾼다. 무엇으로 어떻게 때리는가(직업 기본 공격, 스킬 버튼, 어그로)는 F13이다.

## 참고 분석 요약
- 영웅을 탭해 고르고 적·아군·땅으로 선을 그어 공격·회복·이동을 명령한다 (관찰, 분석 문서 28행). → 우리도 같은 세 갈래. 아군 선은 직업에 따라 회복·호위로 나눈다(gdd S1 "회복·보호(직업별)").
- 명령받은 영웅은 그 대상을 계속 자동으로 공격·회복한다 (관찰, 29행). → 명령 유지(아래 B절).
- 영웅을 고르면 화면 아래에 그 영웅의 스킬 버튼이 뜬다 (기억 표기, 30행). → F13 몫. F12는 "고른 대원" 값만 만든다.
- 비판: 캐릭터가 겹치면 고르기 어렵고 몇 픽셀 빗나가면 엉뚱한 대상에 붙는다 (관찰, 32행). → 우리: 겹치면 손가락에 가장 가까운 대원(A21), 아래 카드 탭으로도 고르기, 카드로 고른 뒤에는 화면 아무 곳에서 끌어도 그 대원의 선이 나간다, 선을 긋는 동안 놓으면 무엇이 될지 색으로 미리 보인다. (참고 대비 고르기 보조가 많다)
- 참고 게임의 이름·그림·수치는 옮기지 않는다. 아래 반경·속도는 우리 화면(F11 A절 계산, 1080줄 기준)과 손가락 크기에서 새로 정했다.

## 적용안

### 가져올 것 / 버릴 것 / 바꿀 것
- 가져올 것: F11 원근 스냅샷(`ViewRulesData.Frame` — `WorldPresenter`가 매 프레임 넣는 `PerspectiveFrame`), 판정 지형 격자(DI 타입 `JudgmentTerrain`, 값 `.Grid`)와 `PerspectiveViewMath.TryTerrain`·`PerspectiveFrame.TryPlane`(화면 → 땅), 고정 걸음 `RunService.Step`, 기존 EventSystem(`InputSystemUIInputModule`, `MainSceneBuilder.cs:179`), 아래 카드 줄 `UI_MemberStatusView` 4칸, 대원 방향 `SideFacingMath`(움직인 방향으로 이미 돈다)
- 버릴 것: 남은 조이스틱 계산 `PerspectiveFrame.InputDirection`과 그 시험, 에디터 도구의 `JoystickArea` 이름 예외("옛 코드 정리" 절)
- 바꿀 것: v1 자동 전투가 목표를 고르는 두 자리(`CombatService.StepAction`의 `FindNearestMonster`·`FindHealTargets`)에 "명령한 목표"를 먼저 넣는다. 공식·주기·사거리·발동 방식은 그대로(E절)

### 기존 시스템과의 관계
신규 도메인 `Features/Command/` + 기존 세 곳의 작은 연결(`RunService.Step` 한 줄, `CombatService` 목표 고르기, 아래 카드에 버튼). 대원 좌표의 주인 나누기는 A절.

### A. 대원 좌표의 주인 (상태 소유권)

| 값 | 원본(쓰는 쪽) | 읽는 쪽 | F11 → F12 |
|---|---|---|---|
| `ZoneTravelModel.AnchorX`(기준점, m), `PartyModel.Center`(사본) | `ZoneTravelService`만 | 카메라(`WorldPresenter`), 몬스터 생성·재배치 | 그대로. 명령 이동은 기준점을 바꾸지 않는다(카메라는 구역 기준점에 머문다 — 구역 길이 ≤ 20m = 화면 폭) |
| `PartyMember.Position`(바닥 단위) | `InZone`일 때 **`CommandService`만**, `Traveling`일 때 **`ZoneTravelService`만**. 판 시작 배치는 `ZoneTravelService.ResetForStage`(지금 그대로) | 전투, 몬스터 행동, 그림, 판정 | F11: `ZoneTravelService` 하나 → F12: 이동 상태로 나눔 |
| `CommandModel`(명령·고른 대원·끝난 이유) | `CommandService`만(입력 Presenter는 `CommandService.TrySetCommand`·`Select`를 부른다) | `CombatService`(목표), 선 표시, 판정 | 새로 |

- 나누는 규칙은 한 줄이다: `CommandService.Step(dt)`는 `ZoneTravelModel.IsTraveling`이면 **좌표를 쓰지 않는다**. `ZoneTravelService.Step`은 지금처럼 `Target == null`(InZone)이면 아무것도 하지 않는다. 그래서 한 걸음에 두 쪽이 같은 대원을 쓰는 일이 없다.
- 걸음 순서(`RunService.Step`): 지금 ③ 적 생성 → **③-0 `CommandService.Step(dt)`(새로)** → ③-1 `ZoneTravelService.Step(dt)` → ④·⑤ `StepCombat`. 명령 이동이 전투보다 앞이라, 같은 걸음의 전투는 움직인 뒤 자리에서 사거리를 잰다.
- `ZoneTravelService`는 `CommandService`를 모른다(의존 방향: Command → Stage 모델 읽기). 구역 이동이 시작되면 명령을 푸는 일은 `CommandService.Step`이 `IsTraveling`을 처음 본 걸음에 한다(B절).
- `PartyModel.cs` 머리 주석의 "쓰는 쪽" 목록에 `CommandService(구역 안 대원 좌표, F12)`를 더한다.

### B. 명령과 그 상태

명령 종류(`CommandKind`): `None`, `Move(목적지)`, `Attack(몬스터 Id, 그때의 PlacementVersion)`, `Heal(동료 번호)`, `Guard(동료 번호)`. 대원마다 하나. 판 시작은 모두 `None`.

| 지금 | 일 | 다음 | 끝난 이유(`CommandEndReason`) |
|---|---|---|---|
| 아무것 | 새 명령(선을 놓음) | 그 명령(앞 명령을 바꿔 씀) | — |
| `Move` | 목적지에 정확히 닿음(MoveTowards라 여유 값 없음) | `Move` 그대로(그 자리를 지킨다 — 명령 유지) | — |
| `Attack` | 대상이 목록에 없음, `!CanBeTargeted`, 또는 `PlacementVersion`이 명령 때와 다름(재배치로 다른 곳에 옮겨짐) | `None` | `TargetGone` |
| `Heal`·`Guard` | 대상 동료 `!IsAlive` | `None` | `AllyDown` |
| 아무것 | 명령받은 대원 `!IsAlive` | `None`(고른 대원이면 고르기도 풀림 → `-1`) | `MemberDown` |
| 아무것 | `IsTraveling`을 처음 본 걸음 | 모두 `None` | `Travel` |
| 아무것 | `RunService.StartRun`, `ReturnToLobby` | 모두 `None`, 고른 대원 `-1` | `Reset` |

- 확인 시점(두 곳): `CommandService.Step` 첫 줄(③-0)에서 대원 순서(`order`)대로 위 표를 본 뒤 이동한다. 그리고 **같은 걸음의 전투 직후** `RunService.Step`이 ④⑤ `StepCombat` 바로 다음, ⑥ 패배·⑦ 웨이브 끝 판정보다 앞에서 `CommandService.ClearDowned()`를 부른다: 그 걸음에 쓰러진 대원의 명령(`MemberDown`)과 고르기(−1), 그 대원을 향한 다른 대원의 `Heal`·`Guard`(`AllyDown`)를 그 걸음 안에서 지운다. 웨이브 마지막 걸음에 쓰러지고 곧바로 정비로 넘어가 다음 명령 걸음이 없는 경우에도, 정비 화면의 v1 무료 부활(`ReviveService.Revive` → `CombatService.ReviveMember`) 뒤 옛 명령·고르기·그를 향한 회복이 되살아나지 않는다. 전투(④) 중에 대상이 쓰러지면 그 걸음의 남은 공격 칸은 쏘지 않고(E절 — 다른 적으로 바꿔 쏘지 않는다) 명령은 다음 걸음 첫 줄에 `None`(`TargetGone`)이 되며 그 걸음부터 자동 조준한다.
- `None`인 대원: 서 있던 자리에 그대로 서고, 전투는 지금(v1) 자동 목표 고르기 그대로다. A19(다가와 때리는 적 맞받아치기)는 F13.
- v1 웨이브 끝(정비 화면)에서는 걸음이 돌지 않는다. 몬스터가 비워진 `Attack`은 다음 웨이브 첫 걸음에 `TargetGone`. `Move`·`Guard`·`Heal`은 남는다.
- 일시정지(`IsPaused`) 중에도 고르기와 선 긋기는 받는다(걸음이 돌지 않으니 움직이지 않고, 풀면 그 명령으로 움직인다).

### C. 대원 고르기와 선 긋기 (입력)

모든 화면 값은 **화면 세로 픽셀 H에 대한 비율**이다(가로 게임이라 세로가 짧은 변). 좌표는 uGUI `eventData.position`(왼쪽 아래 원점 픽셀) = `PerspectiveFrame.Project`의 픽셀과 같은 기준.

**고르기 판정 모양(캡슐)**: 대원·몬스터마다 화면 선분 하나 = 발(`Project(발 월드 좌표)`)에서 머리(`Project(발 + frame.Up × 높이)`)까지. 높이는 대원 `memberPickHeight` 1.167m(K50 56칸), 몬스터 `monsterPickHeight` 0.8m(몬스터 0.38~1.2m의 가운데 근처). 손가락 점과 선분의 최단 거리 `d`로 잰다. 순수 함수 `CommandPickMath.DistanceToSegment(point, a, b)`.

1. **누름(pointer down)** — 입력 층(`UI_CommandInputView`, 위·아래 UI 밑 화면 전체)에 눌렸을 때만. 위 표시·카드·버튼 위 누름은 그 UI가 먼저 받는다(uGUI 레이캐스트 순서).
   - 살아 있는 대원 중 `d ≤ pickRadius·H`인 대원이 있으면 `d`가 가장 작은 대원을 고르고(A21), 같은 `d`면 `order`가 작은 대원. 그 대원에서 선을 시작한다.
   - 없고 고른 대원이 있으면(카드로 골랐거나 앞서 고름) 그 대원에서 선을 시작한다(겹친 대원을 카드로 고른 뒤 아무 곳에서 끌기).
   - 둘 다 아니면 아무것도 하지 않는다.
   - `IsTraveling`이거나 `Phase != Battle`이면 선을 시작하지 않는다(고르기는 카드로만 가능, 아래).
2. **끌기(drag)** — 매 프레임 놓았을 때의 결과(3)를 미리 계산해 선 색으로 보인다. 선 시작점 = 그 대원의 발 화면 점(대원이 움직이면 따라간다).
3. **놓음(pointer up)** — 순서대로 처음 맞는 것:
   1. 누른 점에서 놓은 점까지 화면 거리 `< minDragFraction·H` → **탭**: 고르기만, 명령 없음.
   2. 놓은 점이 위 표시줄(`TopBar`)·아래 카드 줄(`BottomPanel`) 사각형 안 → **취소**.
   3. 후보 = 살아 있고 `CanBeTargeted`인 몬스터 + 살아 있는 대원(선의 주인 포함). `d ≤ targetRadius·H`인 후보 중 `d`가 가장 작은 것. 같은 `d`면 몬스터가 대원보다 앞, 같은 종류면 목록 앞(몬스터 목록 순서·대원 `order`).
      - 몬스터 → `Attack(Id, PlacementVersion)`
      - 선의 주인 자신 → **취소**(되돌아와 놓으면 취소)
      - 다른 대원 → 선 주인의 직업 `role`로 `command_rules.allyCommands`에서 `heal` 또는 `guard`(기본 `guard`) → `Heal(번호)`·`Guard(번호)`
   4. 후보가 없으면 땅: `PerspectiveViewMath.TryTerrain(frame, 놓은 점 ÷ (W, H), judgmentTerrain.Grid)`의 점(m). **격자는 반드시 `JudgmentTerrain.Grid`(판정 격자)다.** DI에 일반 `TerrainHeightGrid` 타입으로 등록된 값은 `MeadowHillMath.Build`로 언덕을 더한 **표시 격자**라(`GameSceneLifetimeScope.cs:47-49`) 땅 입력·목적지·판정 점에 쓰지 않는다 — 카메라 초점·몬스터 생성도 판정 격자를 쓴다(`WorldPresenter.cs:291-293`). 실패하면 `frame.TryPlane(viewport, 0)`. 둘 다 실패하면 **취소**. 얻은 점을 지금 구역 사각형 `x ∈ [zone.x, zone.x + zone.length]`, `z ∈ [laneZMin, laneZMax]`(닫힌 구간 — 경계 위 점은 그대로)으로 자른 뒤 `÷ unitScale`(바닥 단위) → `Move(목적지)`.
   - 끌기 중의 땅 미리보기 점은 매 프레임 `TryPlane(viewport, 0)`만 쓴다(값싼 계산). 놓을 때만 `TryTerrain`. 길 안 높낮이가 ±0.3m라 미리보기 고리와 실제 목적지는 조금 다를 수 있다(표시만의 차이).
4. **여러 손가락**: 선을 시작한 `pointerId` 하나만 따라간다. 선이 있는 동안 다른 손가락의 입력 층 누름은 무시한다. 카드 버튼은 따로 눌린다(고르기만 바뀌고 그리던 선은 그대로). 선이 있는 동안 **같은 `pointerId`의 누름이 다시 오면** 그 선을 버리고 새 누름으로 다시 시작한다(명령 없음 — 놓지 않았으므로).
5. **취소되는 다른 경우**: 선을 긋는 중에 `IsTraveling`이 되거나 `Phase != Battle`이 되거나 선 주인이 쓰러지면 그 프레임에 선을 지운다(명령 없음).
6. **카드 탭**: 아래 카드(`UI_MemberStatusView`)에 버튼을 더한다. 살아 있는 대원의 카드를 누르면 그 대원을 고른다(이미 고른 대원이면 그대로). 쓰러진 대원의 카드는 `interactable = false`. 이동 중에도 고르기는 된다(선만 못 긋는다).
7. **같은 프레임 순서**: 입력은 프레임(Update)에 들어와 바로 `CommandModel`에 적히고, 다음 시뮬 걸음부터 움직인다. 같은 프레임에 구역 이동 버튼과 선 놓음이 함께 오면 처리 순서와 상관없이 다음 걸음에서 `Travel`이 이긴다(놓음이 먼저면 명령이 적혔다가 그 걸음에 풀리고, 나중이면 `IsTraveling`이라 거절).

### D. 명령에 따른 걸음 (F12가 만드는 행동)

`CommandService.Step(dt)`, `InZone`일 때만, 대원 `order` 순, 살아 있는 대원만. 한 걸음 거리 `step = moveSpeed × dt ÷ unitScale`. 순수 함수 `CommandMoveMath`.

| 명령 | 목표 점 | 멈추는 거리 `stop` |
|---|---|---|
| `Move` | 목적지 | 0(정확히 닿음) |
| `Attack` | 대상 몬스터 위치 | 그 대원의 발동 공격 아이템(지속·회복 아닌 칸) 사거리(`EquipmentStatService.GetRange`) 중 가장 짧은 값 × `engageRatio`. 그런 칸이 없으면 `fallbackEngageMeters ÷ unitScale` |
| `Heal` | 대상 동료 위치 | 그 대원의 회복 아이템(`IsHealMode`) 사거리 중 가장 짧은 값 × `engageRatio`. 없으면 `fallbackEngageMeters ÷ unitScale` |
| `Guard` | 대상 동료 위치 | `guardMeters ÷ unitScale` |
| `None` | — | 움직이지 않음 |

- 거리 `dist = |목표 − pos|`. `dist ≤ stop`이면 움직이지 않는다(같으면 멈춤 — 닫힌 쪽). 아니면 `goal = 목표 + (pos − 목표).normalized × stop`을 구역 사각형(C절 3-4와 같은 사각형, 바닥 단위)으로 자르고 `pos = MoveTowards(pos, goal, step)`.
- 목표가 구역 사각형 밖이면(v1 몬스터는 길 사각형 전체에 있을 수 있다) 대원은 사각형 가장자리에서 멈춘다. 그 자리에서 사거리에 들면 공격한다.
- 대원끼리 부딪힘·밀어내기는 없다(겹칠 수 있다 — 고르기는 A21).
- 방향 그림은 지금 `WorldPresenter`가 움직인 `dx`로 `SideFacingMath`를 돌리는 것 그대로다(새 코드 없음).
- 이동 중 공격: 전투 규칙은 그대로라 걸어가는 동안에도 아이템은 쿨타임대로 나간다(E절 목표 규칙으로). 걷는 동안 공격을 멈출지는 F13이 직업 기본 공격과 함께 정한다.

### E. 전투가 목표를 고르는 자리 (전투 규칙은 그대로)

`CombatService`가 `CommandModel`을 읽기만 한다. `StepAction`의 두 자리만 바뀐다:
- 공격 칸(회복 모드가 아닌 칸): 대원 명령이 `Attack`이고 그 대상이 `CanBeTargeted`면 → 대상까지 거리 `≤ range`일 때 그 대상을 `nearest` 자리에 넣는다(더 가까운 적이 있어도). 거리 `> range`면 **이번 걸음은 쏘지 않는다**(지금 "사거리 안 적 없음 → return"과 같은 처리 — 쿨타임은 0 아래로 남아 사거리에 드는 걸음에 바로 나간다). 명령이 `Attack`으로 남아 있는 동안은 그 대상만 쏜다: 대상이 `!CanBeTargeted`이거나 목록에서 빠졌으면(이 걸음 안에 앞 대원이 쓰러뜨린 경우 포함) **그 걸음은 쏘지 않는다**(다른 적이 사거리 안에 있어도. 쿨타임은 0 아래로 남는다). 다음 걸음 첫 줄 B절 확인에서 `TargetGone → None`이 된 뒤부터 v1 자동 조준(가장 가까운 적)으로 쏜다. B절 표와 이 규칙이 하나다.
- 단일 회복 칸(`ItemMode.Heal`): 명령이 `Heal`이고 대상 동료가 살아 있으면 → 대상이 사거리 안이고 `Hp < MaxHp`일 때만 `[대상]`으로 쏜다. 아니면 쏘지 않는다. 범위 회복(`HealArea`)·지속(`Passive`)·보호막은 v1 그대로.
- 그 밖의 명령(`None`·`Move`·`Guard`)과 그 밖의 칸은 지금 코드 그대로. 피해·회복 공식, 주기, 연쇄·폭발·투사체 처리, 모션은 바꾸지 않는다.
- 명령이 모두 `None`이면 `StepAction`은 지금과 한 줄도 다르지 않게 돈다(기존 전투 테스트가 그대로인 근거).

### F. 선 표시 (V2의 F12 몫)

`UI_CommandLineView` 하나가 그린다. **`Image`가 아니라 `MaskableGraphic`을 물려받아 메시를 직접 만드는 그래픽**이다(`UiArtLayoutTests`가 캔버스의 모든 `Image`에 HD2D UI 그림을 요구하므로 그림 없는 `Image`를 더하지 않는다. 새 그림 0장).
- 선: 굵기 `0.008·H`, 끝에 고리(반지름 `targetRadius·H`의 0.5배). 색은 놓으면 될 결과: 공격 빨강 `#E05050`, 회복 초록 `#60D060`, 호위 파랑 `#60A0E0`, 이동 흰색 `#F0F0F0`, 취소·탭 회색 `#A0A0A0` 알파 0.5.
- **입력 판정과 표시 점을 나눈다**: 놓으면 될 결과(C절 3)는 늘 **손가락 점**으로 고른다. 선 시작점은 선 주인의 발 투영점이고, **선 끝과 고리 중심은 같은 한 점**이며 미리보기 결과로 정한다 — `Attack` = 그 몬스터의 발 투영점, `Heal`·`Guard` = 그 동료의 발 투영점, `Move` = 손가락 아래 땅 점을 구역 사각형으로 자른 목적지(미리보기는 `TryPlane` 점, C절 3-4)의 투영점, `Cancel`·`Tap` = 손가락 점. 그래서 손가락이 몸 가운데에 있어도 선은 대상 발에서 끝나고 고리도 거기 있다(캡슐 가운데로 끄는 판정 끌기도 같다). 발 투영점은 매 프레임 지금 스냅샷으로 다시 계산한다.
- 고른 대원: 발 밑 고리(흰색, 반지름 `0.03·H`, 선이 없어도 고른 동안 계속) + 그 카드의 테두리 강조(`UI_MemberStatusView.UpdateUI`에 `isSelected` 인자를 더한다 — 카드 그림은 지금 것, 색만).
- 명령이 걸린 순간: 목적지·대상 발에 고리를 `markerSeconds` 0.6초 보였다가 지운다. 시간은 `Time.deltaTime`(배율 적용)으로 줄인다 — 판정이 `Time.timeScale = 0`으로 멈추면 고리도 멈춰 화면비 네 장에 같은 상태로 남는다.
- 고른 대원의 명령 대상: 고른 동안 그 대원의 `Attack` 대상 발·`Heal`·`Guard` 동료 발·`Move` 목적지에 작은 고리(반지름 `0.02·H`, 명령 색)를 계속 보인다. 명령이 걸린 뒤 캡처는 이 고리로 본다(0.6초 고리에 기대지 않는다).
- 그리는 층: `UI_BattleHudView` 안 맨 아래(입력 층 바로 위, `TopBar`·`BottomPanel` 아래). **카드·위 표시·버튼과 `BattleHudView`의 부모(`SafeArea` 아래)는 그대로 둔다**(`HudUiSceneTests`·`UiArtLayoutTests`의 안전 영역 기대 유지). `BattleHudView`가 `SafeArea`의 자식이라 보통의 전체 앵커로는 안전 영역까지만 덮으므로, **입력 층과 선 층 두 오브젝트에만** 기존 `UI/UI_SafeAreaBleed`(네 변 `left·bottom·right·top` 모두 켬)를 붙여 화면 전체 사각형으로 넓힌다. `UI_SafeAreaBleed` 머리 주석("Decorative child only")에 "F12 입력 층·선 층은 예외 — 버튼·카드는 안전 영역 안"을 더한다. 노치 옆 여백의 땅에서도 선을 시작·끝낼 수 있게 하기 위해서다.
- 입력 층 `UI_CommandInputView`도 그리지 않는 `Graphic`(빈 메시, `raycastTarget = true`)에 붙인다. 같은 까닭으로 `Image`를 쓰지 않는다. **선 층 `UI_CommandLineView`는 `raycastTarget = false`**다 — 입력 층 위에 있어도 포인터는 아래 입력 층이 받는다.

### G. 판정이 진짜 터치를 대신하는 길

- 실제 입력: `UI_CommandInputView`(`IPointerDownHandler`·`IDragHandler`·`IPointerUpHandler`)는 `pointerId`와 `position`만 `CommandInputPresenter.OnPointerDown(int id, Vector2 px)`·`OnPointerMoved`·`OnPointerUp`으로 넘긴다(View는 판단하지 않는다). 카드 버튼 `onClick` → `CommandInputPresenter.OnMemberCardClicked(int member)`.
- 판정 진입점(`PlayableProbe`, `#if UNITY_EDITOR`)은 **같은 Presenter 메서드**를 부른다: `BeginCommandDrag(px)` = `OnPointerDown(0, px)`, `MoveCommandDrag(px)` = `OnPointerMoved(0, px)`, `EndCommandDrag()` = 마지막 `MoveCommandDrag` 점으로 `OnPointerUp(0, px)`, `DragCommand(from, to)` = 셋을 한 번에. 카드는 `TapMemberCard(i)` = 그 카드 `Button`이 `activeInHierarchy && interactable`인지 보고 `onClick.Invoke()`(아니면 예외). Presenter에 판정 전용 분기를 두지 않는다.
- 장치 길(사람 손 입력 길, `playable-check.md`): `StartDeviceDrag(string device, Vector2 from, Vector2 to)` — `device`가 `"touch"`면 `InputSystem.AddDevice<Touchscreen>()`, `"mouse"`면 `AddDevice<Mouse>()`. 6프레임에 걸쳐 1프레임 누름(from) → 2~5프레임 고르게 옮김 → 6프레임 뗌(to)을 `InputSystem.QueueStateEvent`로 넣는다. 그 상태가 EventSystem → `UI_CommandInputView` → Presenter로 간다. 끝나면 더한 장치를 지우고 `IsDeviceDragDone = true`. 판정 경로가 끝났을 때 더한 장치가 남지 않고 `Mouse.current`(있으면)가 켜져 있어야 한다.
- 화면 점 읽기는 Presenter가 고르기에 쓰는 **같은 계산**을 내놓는다: `MemberScreenPoint(i)`·`MonsterScreenPointById(id)` = 그 캡슐 선분의 가운데(지금 해상도·지금 프레임 스냅샷으로), `GroundScreenPoint(xMeters, zMeters)` = `Project((x, JudgmentTerrain.Grid의 그 점 높이, z))`(표시 격자 높이가 아니다).
- **대상으로 끄는 판정 끌기**: `MoveCommandDragToMonster(int id)`·`MoveCommandDragToMember(int i)`·`MoveCommandDragToGround(float x, float z)`는 그 대상의 **지금 해상도** 화면 점(위 읽기 함수)을 계산해 `OnPointerMoved(0, 점)`을 보내고 대상을 기억한다. `EndCommandDrag()`는 기억한 대상의 지금 해상도 점으로 `OnPointerUp`을 보낸다.
- **화면비마다 누름부터 다시**: `ReplayCommandDragToMonster(int member, int id)` = 지금 해상도에서 `OnPointerDown(0, MemberScreenPoint(member))` → `OnPointerMoved(0, MonsterScreenPointById(id))`. 같은 `pointerId` 재누름 규칙(C절 4)으로 앞 해상도의 선을 버리고 새로 시작하므로, 탭 판정(누른 점과 지금 점의 거리 `< minDragFraction·H`)도 그 해상도의 누름 점·이동 점·H로 한다. 판정 경로는 이 함수를 해상도마다 부른다(아래 판정 경로 절의 `per_size`).
- **명령할 수 있는 적 — 후보 함수 하나**: `CommandableMonsterIds(i)` = `CanBeTargeted`이고, 캡슐 가운데가 화면 안·위 표시줄과 아래 카드 줄 사각형 밖이며, 그 화면 점에서 C절 3의 `ResolveRelease`가 그 몬스터(`Attack`)를 돌려주는(어느 대원 캡슐도 더 가깝지 않은) 몬스터 Id를 대원 i까지의 바닥 거리 순(같으면 목록 앞)으로. 대기·고르기·봇이 모두 이 함수 하나를 쓴다: `NearestCommandableMonsterId(i)` = 그 첫 Id(없으면 −1).
- **멈추며 대상 고정**: `ArmCommandTargetFreeze(int i)` — 판정 보조가 `NearestCommandableMonsterId(i) >= 0`이 처음 참인 프레임에 `Time.timeScale = 0`으로 멈추고 그 Id를 `PinnedTargetId`에 적는다(F11 `ArmBoundaryFreeze`와 같은 방식). `IsCommandTargetFrozen` = 멈췄고 `PinnedTargetId >= 0`. `ReleaseTime()`이 되돌린다. 대기 조건과 고르는 대상이 같은 함수·같은 프레임에서 나온다.
- 시간 멈춤: `FreezeTime()`·`ReleaseTime()` — F11 `ArmBoundaryFreeze`와 같은 방식(`Time.timeScale`)으로 멈추고 되돌린다. 선을 그은 순간을 화면비 네 장으로 찍기 위해서다.
- 명령 봇: `BotMode.Command = 8`(새 칸). 시작할 때 `BotKillsAtStart = Kills`를 적고 `BotAcceptedCommandCount = 0`. 게임 시간 1초마다, 살아 있고 명령이 `None`인 대원에게: 사제는 HP 비율이 0.7 미만인 동료가 있으면 그중 가장 낮은 동료(같으면 `order` 작은 쪽)로 `Heal` 선, 없으면 공격 선. 나머지는 `NearestCommandableMonsterId(i)`(위 후보 함수)로 공격 선. 선은 `BeginCommandDrag(MemberScreenPoint(i))` → `MoveCommandDragToMonster(id)`(또는 `ToMember`) → `EndCommandDrag()` — 사람 입력과 같은 Presenter 메서드. 놓은 뒤 그 대원의 명령이 보낸 종류·대상과 같으면 `BotAcceptedCommandCount++`(받아들여진 명령만 센다). 스킬 사용은 F13이 더한다.
- 새 읽기 진입점: `SelectedMember`(int, 없으면 −1), `CommandKind(i)`(문자열 `None`·`Move`·`Attack`·`Heal`·`Guard`), `CommandEndReason(i)`, `CommandTargetMonsterId(i)`(없으면 −1), `CommandTargetMember(i)`(없으면 −1), `CommandDestinationX(i)`·`CommandDestinationZ(i)`(m), `MemberX(i)`·`MemberZ(i)`(m), `IsMemberAtDestination(i)`, `IsMemberEngaged(i)`(D절 `dist ≤ stop`을 같은 함수로), `IsCommandLineVisible`, `CommandLinePreview`(놓으면 될 결과 문자열 — `Attack`·`Heal`·`Guard`·`Move`·`Cancel`·`Tap`), `LinePreviewMonsterId`(지금 미리보기의 대상 Id, 없으면 −1), `NearestCommandableMonsterId(i)`, `PinnedTargetId`, `IsCommandTargetFrozen`, `BotKillsAtStart`, `BotAcceptedCommandCount`, `AreAllCommandsNone`, `IsDeviceDragDone`, `AddedInputDeviceCount`(판정이 더하고 아직 지우지 않은 장치 수).

## 데이터 스키마

| 위치 | 이름 | 필드 | 타입 | 키/기본값 | 쓰는 쪽 → 읽는 쪽 |
|---|---|---|---|---|---|
| JSON `Resources/Data/Command/command_rules.json`(새로) | 명령 규칙 | `pickRadius` | float(화면 세로 비율) | 0.065. `0 < 값 ≤ 0.2`. 1080줄에서 70px. 6.1인치 가로 폰(세로 약 65mm)에서 반지름 약 4.2mm — 손가락 접촉 지름 약 8~9mm | 기획 → `CommandInputPresenter` |
| 〃 | | `targetRadius` | float(화면 세로 비율) | 0.065, 범위 같음 | → `CommandInputPresenter` |
| 〃 | | `minDragFraction` | float(화면 세로 비율) | 0.04(1080줄 43px, 약 2.6mm). `0 < 값 < pickRadius` | → `CommandInputPresenter` |
| 〃 | | `memberPickHeight` | float(m) | 1.167(K50 56칸). `> 0` | → `CommandInputPresenter` |
| 〃 | | `monsterPickHeight` | float(m) | 0.8. `> 0` | → `CommandInputPresenter` |
| 〃 | | `moveSpeed` | float(m/s) | 3.0(F11 `zoneTravelSpeed`와 같은 걸음). `> 0` | → `CommandService` |
| 〃 | | `engageRatio` | float | 0.9. `0 < 값 ≤ 1` | → `CommandService` |
| 〃 | | `fallbackEngageMeters` | float(m) | 1.0. `> 0` | → `CommandService` |
| 〃 | | `guardMeters` | float(m) | 1.5. `> 0` | → `CommandService` |
| 〃 | | `markerSeconds` | float(s) | 0.6. `> 0` | → `UI_CommandLineView` |
| 〃 | | `allyCommands[]` | {`role`: string, `command`: `heal`\|`guard`} | `[{"role":"사제","command":"heal"}]`. `role`은 `Data/Character/*.json`의 `role` 값 중 하나, 중복 없음. 목록에 없는 직업은 `guard` | → `CommandInputPresenter` |
| 세이브 | 없음 | — | — | 명령은 판 안에서만 산다. 저장하지 않는다 | — |

- 실행 중 상태(저장 안 함) `CommandModel`: 대원마다 `Kind`·`DestinationFloor`(Vector2)·`TargetMonsterId`·`TargetPlacementVersion`·`TargetMember`·`EndReason`, `SelectedMember`(`ReadOnlyReactiveProperty<int>`, 화면 강조가 구독). 명령 값은 1/30초 걸음에서 읽히므로 R3로 감싸지 않는다(`PartyModel`과 같은 방식, 주석에 이유).
- 검사 명령: `tools/check_data.py`에 `command_rules.json`을 더한다(위 "키/기본값" 칸 규칙 전부, `allyCommands.role`과 캐릭터 파일 대조). `--self-test`에 틀린 데이터 5종(`pickRadius` 0, `minDragFraction ≥ pickRadius`, `engageRatio` 1.5, 없는 `role`, `command` `"shield"`)을 더한다.

## 클라 변경

새로 만드는 것(`Assets/Game/02.Scripts/`, 모두 `Game.asmdef`):
- `Features/Command/Data/CommandRulesData.cs` — 위 스키마(`ResourceService.LoadJson`)
- `Features/Command/Model/CommandModel.cs`, `CommandKind.cs`, `CommandEndReason.cs` — B절
- `Features/Command/Service/CommandService.cs` — `Select(int)`, `TrySetCommand(int member, …)`(살아 있음·`Battle`·`!IsTraveling` 확인, 거절은 경고 로그 없음 — 정상 흐름), `Step(float dt)`(B절 확인 → D절 이동), `ResetForRun()`
- `Features/Command/Utils/CommandPickMath.cs` — `DistanceToSegment`, `PickMember`(C절 1), `ResolveRelease`(C절 3의 1~3: 탭·UI 사각형·후보 고르기, 결과 종류와 번호), `ClampToZone`(닫힌 사각형). float·Vector2만 받는 순수 함수
- `Features/Command/Utils/CommandMoveMath.cs` — `StopDistance`, `StepToward(pos, target, stop, step, zoneRect)`, `IsEngaged`. 순수 함수
- `Features/Command/Presenter/CommandInputPresenter.cs` — 입력 받기, 매 프레임 캡슐 계산(`ViewRulesData.Frame`, 생성자로 받는 `JudgmentTerrain`(`.Grid`) — 일반 `TerrainHeightGrid`를 받지 않는다, `unitScale`), 선 미리보기, `UI_CommandLineView.UpdateUI(...)` 호출(`ILateTickable` — `WorldPresenter`가 그 프레임 스냅샷을 넣은 뒤에 읽도록 실행 순서를 맞춘다), 카드 고르기, 화면 점 읽기(판정과 같은 계산)
- `Features/Command/View/UI_CommandInputView.cs`, `UI_CommandLineView.cs` — F절·G절. `UpdateUI(...)` 하나
- 그리지 않는 입력용 `Graphic` 한 개(이름은 코드베이스 어휘를 grep해 정한다 — 같은 역할의 클래스가 이미 있으면 그것을 쓴다)
- `Resources/Data/Command/command_rules.json`

고치는 것:
- `App/GameSceneLifetimeScope.cs` — `CommandRulesData`·`CommandModel`·`CommandService` 등록, `CommandInputPresenter`를 진입점으로(`AsSelf`), View 컴포넌트 등록(지금 View 등록 방식 그대로)
- `Features/Run/Service/RunService.cs` — 생성자에 `CommandService`, `Step`의 ③-0 한 줄과 ④⑤ 직후 `ClearDowned()` 한 줄, `StartRun`·`ReturnToLobby`에서 `ResetForRun()`
- `Features/Combat/Service/CombatService.cs` — 생성자에 `CommandModel`(읽기만), `StepAction`의 E절 두 자리. 다른 줄은 그대로
- `Features/Run/View/UI_MemberStatusView.cs` — 카드 전체를 덮는 `Button`(지금 카드 크기 그대로라 `HudUiSceneTests`의 44px 조건을 넘는다), `UpdateUI`에 `isSelected` 인자. `Features/Run/Presenter/BattleHudPresenter.cs` — 그 인자를 넘긴다(고른 대원은 `CommandModel.SelectedMember` 구독)
- `Features/Party/Model/PartyModel.cs` — 머리 주석만(A절)
- 장면 `01.Scene/Main.unity`(또는 장면을 만드는 `Editor/MainSceneBuilder.cs`·`MainSceneHudUiMigration.cs` — 지금 HUD를 만드는 쪽): `BattleHudView` 맨 아래에 입력 층·선 층, 카드 버튼
- `App/PlayableProbe.cs` — G절 진입점, `BotMode.Command`, 장치 끌기 보조 `MonoBehaviour`
- `tools/playable/route.json` — "판정 경로" 절
- `tools/playable.py` — 단계에 `per_size`(선택, `{"do": "<C# 문장>", "expect": "<C# bool 식>"}`)를 더한다. 지금 실행기는 `do`·`wait`·`expect`를 한 번 평가한 뒤 크기마다 해상도만 바꿔 찍는다(`tools/playable.py:353-356`, `:370-377`). `per_size`가 있으면 `capture`의 크기마다 해상도를 바꾸고 새 프레임 2장을 기다린 뒤(`set_game_view_resolution` 그대로) `per_size.do`를 실행하고, 다시 새 프레임 2장을 기다린 뒤 `per_size.expect`가 참인지 보고 찍는다(거짓이면 그 크기 이름과 함께 단계 실패). `--one-size`면 기본 크기 한 번만. `--check`(경로 형식 검사)가 `per_size` 칸의 형식을 보고, `--self-test`에 `per_size` 형식 사례(맞음 1, 틀림 1)를 더한다. 파일 머리의 경로 형식 설명에도 한 줄 더한다.
- `tools/check_data.py` — 데이터 스키마 절. 그리고 F11에서 넘어온 기존 결함: `--self-test`의 "흙길 위 장식" 항목이 시작 커밋부터 실패한다(2026-11-30 확인: `기대한 문제('흙길과 3칸')가 나오지 않았다`, `exit 0 — 1이어야 한다`). 이 자체 시험을 고치거나, Main이 더는 읽지 않는 옛 들판 decor 검사라면 그 시험 항목을 지금 데이터 기준으로 바로잡는다(검사 기준을 낮추지 않는다 — 고친 이유를 보고에 적는다)
- 시험 준비 코드: `Tests/EditMode/TestRunContext.cs`(`CommandModel`·`CommandService`를 만들어 `CombatService`·`RunService`에 넘김), `DQCharacterMotionTests.cs:138`(`new CombatService(...)`에 `CommandModel` 인자). 생성자 인자만 더하는 것이라 기대값 변경이 아니다

## 서버 변경과 API 계약
없음. 서버가 없는 게임이고(gdd 머리말), 명령은 판 안의 입력 상태라 저장·재화·보상과 상관없다.

## 옛 코드 정리 (A31)

F11이 조이스틱·진형·이동 서비스를 이미 지웠다(F11 "옛 코드 정리"). F12가 지우는 남은 것:

| 코드 | F12에서 | 이유·대신 |
|---|---|---|
| `Effect/HD2DView/Utils/PerspectiveViewMath.cs:74` `PerspectiveFrame.InputDirection` | **지움** | 조이스틱 입력 방향(화면 → 바닥 방향)을 바꾸던 계산. 게임 코드에서 부르는 곳 0곳(시험만). 명령은 화면 점 → 땅 점(`TryTerrain`)이다 |
| `Tests/EditMode/DQPerspectiveTests.cs`의 `InputDirection` 시험 3개 | **지움** | 아래 "기대 변경 허용" |
| `Editor/UiArtSceneUtils.cs:194`의 `name == "JoystickArea"` 조건 | **뺌**(그 조건만) | 조이스틱 입력 영역이 없어졌다. 같은 줄의 다른 이름은 그대로 |
| `PlayableProbe.BotMode`의 `Equip`·`AutoNext` | 남김 | v1 정비 화면이 F14·F15까지 돈다 |
| v1 자동 목표 고르기 `FindNearestMonster`·`FindHealTargets` | 남김 | 명령이 없을 때와 명령 대상이 사라졌을 때 쓴다(E절) |

## 판정 경로

`tools/playable/route.json`의 G 번호는 게임 기획서 8절 그대로이고, F12는 **G3 안에** 하위 단계를 더한다(G2와 F11 `G3-travel` 사이, `G3-boundary`와 `G3` 사이). F12가 닿는 마지막 단계는 F11과 같은 **G3**이고, F12의 확인은 `python3 -B ./tools/playable.py --until G3`(종료 코드 3 = G3까지 부분 통과)다. F12 뒤 G3 조건 중 남는 것(구역 1 클리어 ✓·다음 구역 열림, V7 → V3 배낭 옮기기 → V7)은 F14·F15.

| 단계 | 하는 일 → 확인 | 남은 것(맡는 기능) |
|---|---|---|
| G1·G2 | 그대로(F11) | — |
| G3-cmd-select | `do: PlayableProbe.TapMemberCard(0);` → `wait: PlayableProbe.SelectedMember == 0` | F13: 그 대원의 스킬 버튼이 뜸 |
| G3-cmd-enemy | `do: PlayableProbe.ArmCommandTargetFreeze(0);` → `wait: PlayableProbe.IsCommandTargetFrozen`, `timeout` 20(명령할 수 있는 적이 처음 생긴 프레임에 멈추고 그 Id를 고정) | F14: 양옆 등장 |
| G3-cmd-line | `do: PlayableProbe.BeginCommandDrag(PlayableProbe.MemberScreenPoint(0)); PlayableProbe.MoveCommandDragToMonster(PlayableProbe.PinnedTargetId);` → `expect: UnityEngine.Time.timeScale == 0f && PlayableProbe.IsCommandLineVisible && PlayableProbe.CommandLinePreview == "Attack" && PlayableProbe.LinePreviewMonsterId == PlayableProbe.PinnedTargetId` → `per_size: {"do": "PlayableProbe.ReplayCommandDragToMonster(0, PlayableProbe.PinnedTargetId);", "expect": "UnityEngine.Time.timeScale == 0f && PlayableProbe.IsCommandLineVisible && PlayableProbe.CommandLinePreview == \"Attack\" && PlayableProbe.LinePreviewMonsterId == PlayableProbe.PinnedTargetId"}` → `capture: "all"`(선을 그은 순간. 해상도마다 같은 대원·고정 대상 Id로 누름·이동을 그 해상도 픽셀로 다시 하고, 캡처 직전에 미리보기를 다시 확인한다) | — |
| G3-cmd-attack | `do: PlayableProbe.EndCommandDrag();` → `expect: UnityEngine.Time.timeScale == 0f && PlayableProbe.CommandKind(0) == "Attack" && PlayableProbe.CommandTargetMonsterId(0) == PlayableProbe.PinnedTargetId && !PlayableProbe.IsCommandLineVisible && PlayableProbe.SelectedMember == 0` → `capture: "all"`(명령이 걸린 뒤 — 고른 대원의 대상 고리. 멈춘 상태라 네 장이 같은 상태) | — |
| G3-cmd-chase | `do: PlayableProbe.ReleaseTime();` → `wait: PlayableProbe.IsMemberEngaged(0) \|\| PlayableProbe.CommandEndReason(0) == "TargetGone"`, `timeout` 10 | — |
| G3-cmd-move-touch | `do: PlayableProbe.StartDeviceDrag("touch", PlayableProbe.MemberScreenPoint(1), PlayableProbe.GroundScreenPoint(PlayableProbe.ZoneAnchor(1) - 4f, -3f));` → `wait: PlayableProbe.IsDeviceDragDone && PlayableProbe.CommandKind(1) == "Move"` → `expect: UnityEngine.Mathf.Abs(PlayableProbe.CommandDestinationX(1) - (PlayableProbe.ZoneAnchor(1) - 4f)) < .05f && UnityEngine.Mathf.Abs(PlayableProbe.CommandDestinationZ(1) + 3f) < .05f`(땅 점을 같은 지형에서 투영하고 되돌린 값이라 픽셀 이하 차이만) | — |
| G3-cmd-arrive | `wait: PlayableProbe.IsMemberAtDestination(1)`, `timeout` 10 → `expect: PlayableProbe.CommandKind(1) == "Move"`(도착 뒤에도 유지) | — |
| G3-cmd-heal-mouse | `do: PlayableProbe.StartDeviceDrag("mouse", PlayableProbe.MemberScreenPoint(3), PlayableProbe.MemberScreenPoint(0));` → `wait: PlayableProbe.IsDeviceDragDone && PlayableProbe.CommandKind(3) == "Heal" && PlayableProbe.CommandTargetMember(3) == 0` | — |
| G3-cmd-cancel | `do: PlayableProbe.BeginCommandDrag(PlayableProbe.MemberScreenPoint(2)); PlayableProbe.MoveCommandDrag(PlayableProbe.GroundScreenPoint(PlayableProbe.ZoneAnchor(1), 3f)); PlayableProbe.MoveCommandDrag(PlayableProbe.MemberScreenPoint(2)); PlayableProbe.EndCommandDrag();` → `expect: PlayableProbe.CommandKind(2) == "None" && !PlayableProbe.IsCommandLineVisible && PlayableProbe.SelectedMember == 2`(되돌아와 놓으면 명령 없음. 탭·취소 경계는 AC5 자동 테스트가 본다) | — |
| G3-bot | `do: PlayableProbe.StartBot(PlayableProbe.BotMode.Command);` → `wait: PlayableProbe.BotAcceptedCommandCount > 0 && PlayableProbe.Kills > PlayableProbe.BotKillsAtStart`, `timeout` 60(봇의 선이 한 번 이상 받아들여지고, 봇을 켠 뒤 처치가 늘어야 통과) | F13: 봇의 스킬 사용, F14: 구역 1 전멸까지 |
| G3-travel | (F11) `do` 앞에 `PlayableProbe.StopBot();`를 더한다. 나머지 그대로 | F14: 부르는 쪽이 V7 출발 |
| G3-boundary | (F11) `expect` 끝에 `&& PlayableProbe.AreAllCommandsNone`를 더한다 | — |
| G3-travel-input | `do: PlayableProbe.DragCommand(PlayableProbe.MemberScreenPoint(1), PlayableProbe.GroundScreenPoint(PlayableProbe.ZoneAnchor(1), 0f));` → `expect: PlayableProbe.IsTraveling && PlayableProbe.CommandKind(1) == "None" && !PlayableProbe.IsCommandLineVisible`(이동 중 선 긋기는 무시) | — |
| G3 | (F11) `expect` 끝에 `&& PlayableProbe.Kills > 0`(gdd G3 "처치 > 0")와 `&& PlayableProbe.AddedInputDeviceCount == 0 && (UnityEngine.InputSystem.Mouse.current == null || UnityEngine.InputSystem.Mouse.current.enabled)`(AC12)를 더한다 | F14·F15(위) |
| G4~G7 | 그대로 `NotImplemented` | 각 기능 |

- 장치 끌기 두 단계(`touch`, `mouse`)가 입력 종류마다 한 번씩 사람 손의 길(Input System 장치 → EventSystem → View)을 지난다. 나머지는 Presenter 메서드를 직접 부른다(버튼과 판정이 같은 메서드).
- `G3-cmd-line`·`G3-cmd-attack`은 시간을 멈춘 채 찍는다. G3-cmd-line은 `per_size`로 해상도마다 누름·이동을 다시 하고 `Attack`·`LinePreviewMonsterId == PinnedTargetId`를 캡처 직전에 확인한다. 마지막 크기(4:3)에서 다시 그은 선이 열린 채 G3-cmd-attack의 `EndCommandDrag()`로 놓인다. G3-cmd-attack의 대상 고리는 고른 동안 계속 보이는 고리이고 명령 상태는 해상도와 상관없으므로 `per_size`가 필요 없다. 멈춘 시간은 `G3-cmd-chase`가 푼다.
- G3의 최종 조건 `Kills > 0`(gdd)은 그대로 두고, G3-bot은 봇 자신의 효과(받아들여진 명령 + 시작 뒤 처치 증가)를 따로 본다.
- 걷기 움직임을 연속 캡처로 볼 필요가 생기면 판정 경로가 아니라 짧은 경로 파일(`--route`)의 `burst`로 본다(F11과 같음). F12 마감에는 넣지 않는다.

## 수용 기준

판정 명령은 게임 기획서 머리의 `python3 -B ./tools/playable.py`, F12는 `--until G3`까지. 테스트는 `python3 -B ./tools/run_tests.py`(필터 `--filter Command`).

화면 확인: 이 기능은 전투 화면 위에 선·고리·카드 강조를 더한다. 노치 기기에서 아래 카드가 가려지지 않고, 19.5:9·21:9·4:3에서 선·카드가 잘리거나 겹치지 않는다(AC13).

| 번호 | 기준 (확인할 수 있는 문장) | 확인 방법 | 확인 절차 |
|---|---|---|---|
| AC1 | 판정 경로 G1·G2까지 통과(F11 조건 그대로) | 플레이 | `python3 -B ./tools/playable.py --until G3`의 report.json에서 G1·G2 pass |
| AC2 | 판정 경로 G3까지 통과(F12 조건): 카드로 고르기, 적에게 선 → 공격 명령과 대상 고정, 다가가 멈춤, 땅에 선(터치 장치) → 이동 명령·도착·유지, 동료에게 선(마우스 장치) → 사제 회복 명령, 자기에게 되돌아와 놓으면 명령 없음(누른 점과 놓은 점이 가까우면 탭, 멀면 취소 — 둘 다 명령이 안 걸린다), 명령 봇의 명령이 받아들여지고 봇 시작 뒤 처치가 늘어남, 구역 이동 시작 → 모든 명령 `None`, 이동 중 선 긋기 무시, 구역 2 도착 | 플레이 | 같은 실행이 종료 코드 3(`partial_until: G3`), G3-cmd-* 9단계·G3-bot·G3-travel·G3-boundary·G3-travel-input·G3 모두 pass |
| AC3 | 선을 그은 순간 캡처(G3-cmd-line)에 대원 0의 발에서 몬스터 발까지 빨간 선과 대상 고리가 보이고, 명령이 걸린 뒤 캡처(G3-cmd-attack)에 선은 없고 고른 대원의 대상 고리가 대상 발에 보인다. 네 화면비 장마다 선 끝과 고리 중심이 같은 점 — 그 장의 대상 몬스터 발 — 에 있다(몸 가운데에서 끝나지 않는다, F절 입력 판정과 표시 점). 캡처를 연 쪽이 본 것을 적는다 | 플레이 + 사람 | `Logs/playable/latest/`의 G3-cmd-line 네 크기·G3-cmd-attack 캡처를 열어 확인, 보고에 본 캡처 목록. 표시 점 규칙은 `CommandInputPresenterTests.LineEndMatchesRingAtTargetFoot`(손가락을 몬스터 캡슐 가운데·동료 캡슐 가운데·땅·취소 자리에 둘 때 선 끝 = 고리 중심 = 각각 몬스터 발·동료 발·잘린 목적지·손가락)로도 본다 |
| AC4 | 대원 고르기(A21): 손가락과 캡슐 선분 거리 `d ≤ pickRadius·H`인 대원 중 `d`가 가장 작은 대원, 같은 `d`면 `order`가 작은 대원. `d = pickRadius·H`는 고른다(닫힌 쪽), 조금 넘으면 고르지 않는다. 겹친 두 대원(선분이 겹침)에서 손가락에 가까운 쪽이 잡힌다 | 자동 테스트 | `CommandPickMathTests` — 한 명 안·밖, 경계 같음, 겹친 둘(가까운 쪽), 같은 거리 둘(`order` 작은 쪽), 쓰러진 대원 제외 6케이스 |
| AC5 | 놓음 판정 순서(C절 3): 짧은 끌기 = 탭(명령 없음), 위·아래 UI 사각형 안 = 취소, 후보 중 가장 가까운 것(몬스터 → 공격, 자신 → 취소, 다른 대원 → 직업별 회복·호위), 같은 거리면 몬스터가 앞, 후보 없으면 땅 이동, 땅 광선이 모두 실패하면 취소 | 자동 테스트 | `CommandPickMathTests.ResolveRelease` — 탭(`minDrag` 바로 아래·같음), UI 사각형, 몬스터, 자신, 사제→동료 `heal`, 전사→동료 `guard`, 몬스터·대원 같은 거리, 땅 8케이스 + `CommandInputPresenterTests`(광선 실패 → 취소) |
| AC6 | 땅 목적지는 판정 격자(`JudgmentTerrain.Grid`)와 광선의 교점에서 나오고, 지금 구역 사각형 `x ∈ [zone.x, zone.x+length]`, `z ∈ [laneZMin, laneZMax]`로 잘리며, 경계 위 점은 그대로 둔다. 다음 구역 쪽 땅에 놓아도 지금 구역 끝에 선다. 판정 격자와 표시 격자의 높이가 다른 점에 놓아도 목적지는 판정 격자 교점과 같다 | 자동 테스트 | `CommandPickMathTests.ClampToZone` — 안, 왼쪽·오른쪽 밖, 앞·뒤 밖, 경계 위 4케이스 + `CommandInputPresenterTests.GroundUsesJudgmentGrid` — 같은 점에서 높이가 0.5m 이상 다른 판정 격자·표시 격자 둘을 만들어, 판정 격자 위 점을 투영한 화면 점에 놓은 목적지가 그 점과 0.01m 안이고 표시 격자 교점과는 다르다 |
| AC7 | 명령 상태 전이(B절 표): 새 명령은 앞 명령을 바꿔 쓰고, `Move`는 도착 뒤에도 유지되며, `Attack`은 대상이 쓰러짐·`!CanBeTargeted`·`PlacementVersion` 바뀜일 때 다음 걸음 첫 줄에 `None`(`TargetGone`), `Heal`·`Guard`는 동료가 쓰러지면 `AllyDown`, 대원이 쓰러지면 `MemberDown`과 고르기 풀림, 구역 이동이 시작된 첫 걸음에 모두 `Travel`, `StartRun`·`ReturnToLobby`는 모두 `None`과 고르기 −1. 웨이브 마지막 걸음에 쓰러진 대원은 그 걸음 안에 명령·고르기와 그를 향한 `Heal`·`Guard`가 지워져, 정비에서 부활한 뒤 다음 웨이브 첫 걸음에 `None`이고 고르기 −1이며 그를 회복하던 사제도 `None`이다 | 자동 테스트 | `CommandServiceTests` — 표의 7행마다 한 케이스 + 바꿔 쓰기 1케이스 + `LastStepDeathThenReviveDoesNotRestoreCommand`(대원 1에 `Attack`·고르기, 사제에 `Heal(1)` → 웨이브 마지막 걸음 전투에서 대원 1 사망 → 정비 → `Revive(1)` → `NextWave` → 첫 걸음 뒤 대원 1 `None`·`MemberDown`, 고르기 −1, 사제 `None`·`AllyDown`) |
| AC8 | 명령 이동은 프레임률에 기대지 않는다: 같은 `Move`·`Attack`(움직이는 대상)을 30·60·144fps 프레임 시간으로 `RunService.AdvanceFrame`에 넣어도 도착 걸음 수와 좌표가 같다. 쫓기는 `dist ≤ stop`에서 멈추고(같으면 멈춤), 목표가 구역 밖이면 구역 가장자리에서 멈춘다. 쓰러진 대원은 움직이지 않는다 | 자동 테스트 | `CommandServiceTests` — 프레임률 3케이스, 멈춤 경계(같음·조금 넘음), 구역 밖 목표, 쓰러진 대원 |
| AC9 | 전투가 명령 목표를 쓴다(E절): `Attack` 대상이 사거리 안이면 더 가까운 적이 있어도 그 대상을 때리고, 사거리 밖이면 그 칸은 쏘지 않으며 사거리에 드는 걸음에 바로 나간다. 같은 걸음에 앞 대원이 대상을 쓰러뜨리면 그 걸음의 남은 공격 칸은 사거리 안에 다른 적이 있어도 쏘지 않고, 다음 걸음에 `None`이 된 뒤 v1처럼 가장 가까운 적을 쏜다. `Heal` 명령의 단일 회복은 그 동료가 사거리 안이고 HP가 덜 찼을 때만 나간다. 명령이 모두 `None`이면 결과가 F12 전과 같다 | 자동 테스트 | `CommandCombatTests` 5케이스(가까운 적 무시, 사거리 밖 대기→진입 걸음 발동, 같은 걸음 대상 소멸 → 그 걸음 발사 없음·쿨타임 0 아래 유지 → 다음 걸음 `None`·가장 가까운 적에 발사, 회복 대상 고정, 가득 찬 동료면 대기) + 기존 `CombatDeterminismTests`·`ItemActivationTests`가 기대값 그대로 통과 |
| AC10 | 좌표 주인 나누기(A절): `Traveling` 동안 `CommandService`는 대원 좌표를 쓰지 않고, `InZone` 동안 `ZoneTravelService`는 쓰지 않는다. 땅 이동 명령으로 자리를 벗어난 대원도 구역 이동 뒤 도착 구역 자리에 정확히 선다. 이동 중 `TrySetCommand`는 거절된다 | 자동 테스트 | `CommandServiceTests` — 이동 명령 후 `TryBeginTravel` → 도착 걸음에 모든 대원 `== Spot(target, i)`, 이동 중 명령 거절, 이동 중 걸음마다 `CommandService`가 좌표를 바꾸지 않음. 기존 `ZoneTravelServiceTests` 2개가 기대값 그대로 통과 |
| AC11 | 아군 선의 직업별 결과가 데이터로 정해진다: `allyCommands`에 있는 `사제`는 `heal`, 목록에 없는 직업은 `guard`. `Guard`는 동료를 따라가 `guardMeters` 안에서 멈춘다 | 자동 테스트 | `CommandServiceTests` 2케이스(사제·전사) + `CommandDataLoadTests`(실제 `command_rules.json`을 읽어 값·`allyCommands`가 스키마대로) |
| AC12 | 판정과 사람 입력이 같은 길이다: `PlayableProbe`의 끌기·카드 진입점이 `CommandInputPresenter`의 `OnPointerDown`·`OnPointerMoved`·`OnPointerUp`·`OnMemberCardClicked`만 부르고, Presenter에 판정 분기가 없다. 장치 끌기(터치·마우스)가 EventSystem을 지나 같은 명령을 만들고, 경로가 끝나면 더한 장치가 없고 `Mouse.current`가 켜져 있다 | 에디터 + 플레이 | `rg -n -e PlayableProbe -e UNITY_EDITOR Assets/Game/02.Scripts/Features/Command`의 종료 코드가 1(일치 없음)이어야 통과 — 0은 일치 있음(실패), 2는 검사 오류(통과로 치지 않는다), AC2의 G3-cmd-move-touch·G3-cmd-heal-mouse pass, G3 단계 `expect`에 `PlayableProbe.AddedInputDeviceCount == 0 && (UnityEngine.InputSystem.Mouse.current == null || UnityEngine.InputSystem.Mouse.current.enabled)`를 더해 확인 |
| AC13 | 16:9(1920×1080), 19.5:9(2340×1080), 가장 넓은 21:9(2520×1080), 4:3(2048×1536)에서 선·고리가 위 표시·아래 카드에 덮이지 않고 잘리지 않으며, 노치 기기에서 아래 카드가 안전 영역 안에 있어 카드를 탭하면 그 대원이 골라지고, 안전 영역 옆 여백(노치 쪽 화면 끝)에서 시작한 끌기도 선이 되어 명령이 걸린다. 카드·HUD의 부모는 `SafeArea` 그대로이고 입력 층·선 층만 화면 전체를 덮는다 | 플레이 | 마감 실행(`--until G3`, `--one-size` 없이)의 G3-cmd-line·G3-cmd-attack 네 크기를 열어 확인 + Device Simulator 노치 기기 1대에서 ① 카드의 **초상화와 글자 사이 빈 공간**을 탭 → 고른 대원 강조 캡처 ② 고른 뒤 안전 영역 옆 여백의 땅에서 시작해 길 위 땅으로 끌어 놓기 → 이동 명령과 선 캡처. 장면에서 입력 층·선 층에 `UI_SafeAreaBleed`(네 변 켬)가 있고 선 층 `raycastTarget == false`인지 본다 |
| AC14 | 명령 데이터 검사가 통과하고 틀린 데이터 5종을 잡으며, 자체 시험 전체가 통과한다(F11에서 넘어온 "흙길 위 장식" 실패 포함) | 자동 테스트 | `python3 -B ./tools/check_data.py` exit 0, `python3 -B ./tools/check_data.py --self-test`가 `SELF-TEST: PASS`(데이터 스키마 절 5종 실패 확인, "흙길 위 장식" 항목 통과) |
| AC15 | 남은 조이스틱 코드가 없다: `InputDirection`·`JoystickArea`가 게임·시험·에디터 코드에 0줄. 컴파일 오류 0, 판정 실행 콘솔 오류 0 | 에디터 | `python3 -B ./tools/editor_ready.py`(컴파일 오류 0), `grep -rn "InputDirection\|JoystickArea" Assets/Game` 0줄, 판정 실행의 콘솔 오류 검사 |
| AC16 | "기대 변경 허용" 목록 밖의 기존 테스트는 기대값을 고치지 않고 통과한다. 고쳐야 하면 구현을 멈추고 디렉터에 올린다 | 자동 테스트 | `python3 -B ./tools/run_tests.py` 전체 1회(마감), 바뀐 테스트 파일이 목록·"시험 준비 코드" 안인지 diff로 대조 |
| AC17 | 선 긋기가 손에 잘 잡힌다: 겹친 대원 중 원하는 대원이 잡히고, 적·동료·땅이 의도대로 갈리며, 선 색 미리보기로 놓기 전에 결과를 안다 | 사람 | 사용자가 Game 탭(또는 Simulator 노치 기기)에서 Play → 출발 → 대원마다 공격·회복·이동 선을 긋는다(gdd 10절 첫 줄). 반경·속도는 데이터 값만 바꾼다 |

### 기존 테스트

건드리는 흐름(대원 좌표, 전투 목표 고르기, 걸음 순서, 판 시작·로비, 아래 카드, HUD 그림 규칙, 화면 → 바닥 계산)의 테스트를 열어 마지막 기대를 새 흐름과 대조했다:
- `ZoneTravelServiceTests`(2개): 끝 기대 = 도착 걸음 수가 프레임률과 같음, 도착 좌표 `== Spot(target, i)`, `Center`·`AnchorX` = 도착 기준점. 명령이 없으면 `CommandService.Step`이 좌표를 쓰지 않고(`None`), 이동 중엔 쓰지 않으므로(A절) 그대로.
- `RunServiceTests`(14개, 웨이브·승패·시간·배속·로비 → 새 판): 명령 `None`이면 ③-0이 아무것도 안 한다. `ReturnToLobbyThenNewRunStartsFresh`는 새 판 상태를 보는데 F12는 명령 초기화를 더할 뿐 기존 기대를 바꾸지 않는다.
- `CombatDeterminismTests`·`ItemActivationTests`·`MonsterBehaviorTests`: 명령이 모두 `None`이면 `StepAction`이 지금 코드와 같은 줄로 돈다(E절 마지막 줄). 몬스터는 지금처럼 가장 가까운 산 대원(`PartyService.FindNearestAlive`)을 노린다.
- `HudUiSceneTests.BottomHudMeetsArtContract`: 끝 기대 = 카드 4개가 `BottomPanel` 아래, `Button`은 44×44px 이상. 카드 버튼은 카드 크기라 그대로.
- `UiArtLayoutTests`(캔버스 `Image`마다 HD2D UI 그림, `SafeArea` 아래 네 화면 — 259행): F12의 입력 층·선 층은 `Image`가 아니고, `BattleHudView`의 부모는 그대로 `SafeArea`다(입력·선 층만 `UI_SafeAreaBleed`로 넓힘, F절) — 그대로.
- `DQPerspectiveTests`: `InputDirection`을 쓰는 3개만 지운다(아래). 나머지(`TryTerrain`·`TryPlane`·`Project`)는 F12가 읽기만 한다.

기대 변경 허용(이 목록에 있는 것만 구현 단계가 기대값을 고칠 수 있다):

| 테스트 | 지금 기대(끝 상태·값) | 새 기대 | 이유(기획서 절) |
|---|---|---|---|
| `DQPerspectiveTests.AllEightInputDirectionsAtThreeRegionsAndBothMagnitudes` | 조이스틱 8방향 입력이 화면 방향을 지킨 바닥 방향이 된다 | 테스트 삭제 | 옛 코드 정리 — `InputDirection` 삭제 |
| `DQPerspectiveTests.JoystickPreservesScreenDirectionAndWorldSpeed` | 조이스틱 입력의 화면 방향·월드 속도 보존, 0 입력은 0 | 테스트 삭제 | 같음 |
| `DQPerspectiveTests.BotFloorHeadingAndJoystickUseTheSamePerspectiveInverse` | `ViewRulesData.Direction`으로 낸 화면 방향을 `InputDirection`이 되돌린다 | 테스트 삭제 | 같음 |

## L2 소비처·어셈블리 계약

| 파일·줄(기존/신규) | 현재 계약 | 변경 후 계약 | 소속 asmdef/모듈 | 허용 참조 → 호출할 로거·DI·서비스 | 경계에서 할 일·반례 |
|---|---|---|---|---|---|
| `Features/Stage/Service/ZoneTravelService.cs:56-75` `Step` | `Target == null`이면 return. 이동 중 살아 있는 대원 `Position`을 도착 자리로 MoveTowards, 도착 걸음에 쓰러진 대원 옮김 | 그대로(코드 변경 없음) | Game | Stage → Party·Run 모델 | 반례: 땅 이동으로 자리를 벗어난 대원이 이동 뒤 `Spot`에 정확히 선다(AC10) |
| `Features/Run/Service/RunService.cs:121-129` `Step` ③~⑤ | ③ 생성 → ③-1 `_travel.Step` → ④⑤ `StepCombat` | ③ → **③-0 `_command.Step`** → ③-1 → ④⑤ → **`_command.ClearDowned()`** → ⑥⑦ | Game | Run → Command 서비스(생성자) | 반례: 이동 시작 걸음에 명령 `Travel`, 그 걸음 좌표는 `ZoneTravelService`만 바꿈 |
| `Features/Combat/Service/CombatService.cs:388-411` `StepAction` 목표 고르기 | 공격 = `FindNearestMonster(사거리)`, 회복 = `FindHealTargets(사거리)` | 명령 대상이 있으면 E절 규칙, 없으면 그대로 | Game | Combat → `CommandModel` 읽기(생성자). `GameLogger`만 | 반례: 명령 대상 사거리 밖 + 사거리 안 다른 적 → 쏘지 않음(AC9) |
| `Features/Party/Model/PartyModel.cs:6` 주석 | 좌표 쓰는 쪽 = `ZoneTravelService` | + `CommandService`(구역 안) | Game | — | 주석만 |
| `Features/Command/**`(신규) | — | A~G절 | Game | Command → Stage·Party·Monster·Run 모델, `ViewRulesData`, **`JudgmentTerrain`**(생성자 타입. 일반 `TerrainHeightGrid` 등록 = 표시 격자는 받지 않는다), `PerspectiveViewMath`(HD2D.View — Game이 이미 참조), `GameLogger`. Stage·Combat이 Command 서비스를 참조하지 않는다(Combat은 모델만) | 순환: `RunService` → `CommandService` → 모델들. `CommandService`는 `RunService`·`CombatService`를 받지 않는다(사거리는 `EquipmentStatService`·`CombatModel`에서 읽는다) |
| `App/PlayableProbe.cs`(기존, `#if UNITY_EDITOR`) | F11 진입점 | + G절 진입점. 게임 코드는 Probe를 모른다 | Game | Probe → Presenter·모델 `Resolve` | 반례: Presenter 메서드 외의 길로 명령을 쓰지 않는다(AC12 grep) |

## 열린 질문

- 없음(사람이 정할 것). 아래는 디렉터가 고른 것이고 사용자 플레이(AC17) 뒤 데이터나 F13 기획서에서 바꿀 수 있다:
  - 동료에게 그은 선: 사제 = 회복, 그 밖 = 호위(따라가기). 호위가 어그로를 끄는지는 F13(전사 기본 공격의 시선 끌기와 함께).
  - 걷는 동안에도 아이템 공격은 쿨타임대로 나간다(전투 규칙을 바꾸지 않음). 걸을 때 공격을 멈출지는 F13.
  - 카드로 고른 뒤 화면 아무 곳에서 끌어도 그 대원의 선이 나간다(겹친 대원 보조).
  - 손가락 반경 0.065H·짧은 끌기 0.04H·이동 3.0m/s는 가정. 손맛 확인 뒤 데이터 값만 바꾼다.

## 설계 검토 반영 (r1)

구현 전 L2 설계 검토 `.director/evidence/20261130-f12-command/reviews/f12-design-r001.md`(Codex, HEAD `750fb85d`, VERDICT FAIL — 필수 D01~D08, 후속 S01). 디렉터가 모두 받아들였다. 근거 줄은 `750fb85d` 코드로 다시 열어 확인했다.

| 지적 | 확인한 근거 | 고친 곳 |
|---|---|---|
| D01 판정 격자 타입 | `GameSceneLifetimeScope.cs:47-49` — 판정 격자는 `JudgmentTerrain`, 일반 `TerrainHeightGrid` 등록은 `MeadowHillMath.Build`의 표시 격자. `WorldPresenter.cs:291-293` 초점·생성은 판정 격자 | 가져올 것, C절 3-4, G절 `GroundScreenPoint`, 클라 변경 Presenter, L2 표 Command 행, AC6(두 격자 높이가 다른 점 테스트) |
| D02 마지막 걸음 사망 → 부활 | `RunService.Step` ④⑤ 뒤 ⑥⑦(웨이브 끝 → 정비), `ReviveService.Revive`(정비에서만), `CombatService.ReviveMember`(HP 회복) | B절 확인 시점(④⑤ 직후 `ClearDowned()`), 클라 변경 RunService, L2 표 RunService 행, AC7 새 케이스 |
| D03 같은 걸음 대상 소멸 | `CombatService.StepAction`의 `nearest == null → return`, `MarkFired`는 쏠 때만 | E절 공격 칸(남은 걸음 발사 보류 → 다음 걸음 `None` 뒤 자동 조준), B절 확인 시점 문장, AC9 |
| D04 화면비별 같은 장면 | `tools/playable.py:269-288`(해상도 바꾸고 새 프레임 2장 대기), `:373-379`(크기마다 차례로 찍음) | G절 대상으로 끄는 판정 끌기(해상도마다 다시 투영), F절 고리 시간 `Time.deltaTime`·고른 대원 대상 고리, 판정 경로 G3-cmd-line·attack, AC3 |
| D05 대기·선택 후보 불일치 | 앞 판의 `HasCommandableMonster`와 `NearestCommandableMonster`가 다른 조건 | G절 후보 함수 하나 `CommandableMonsterIds`, `ArmCommandTargetFreeze`·`PinnedTargetId`, G3-cmd-enemy·line·attack이 같은 Id를 비교 |
| D06 G3-bot 빈 통과 | `PlayableProbe.Kills`는 판 누적(`RunModel.Kills`) | G절 봇 `BotKillsAtStart`·`BotAcceptedCommandCount`, G3-bot `wait`, 최종 G3 `Kills > 0` 유지 |
| D07 노치 밖 입력 | `MainSceneBuilder.cs:195-200`(`BattleHudView`가 `SafeArea` 자식), 기존 `UI/UI_SafeAreaBleed.cs` | F절 그리는 층(부모 유지, 두 층만 `UI_SafeAreaBleed` 네 변), 선 층 `raycastTarget = false`, AC13 노치 여백 끌기 |
| D08 AC12 검사 명령 | `grep -n`은 디렉터리를 재귀 검색하지 않는다 | AC12: `rg -n -e PlayableProbe -e UNITY_EDITOR …`, 종료 코드 1 = 통과, 2 = 검사 오류 |
| S01(후속) 카드 일부만 눌림 | `MainSceneHudUiMigration.cs:155-159` 카드 루트 배경 `Image` 제거 | AC13 ①: 초상화와 글자 사이 빈 공간 탭 |
| 디렉터 추가 | `python3 -B tools/check_data.py --self-test` → `SELF-TEST: FAIL`, "흙길 위 장식" | 클라 변경 `tools/check_data.py`, AC14 |
| fix-r001 D04(부분) | `.director/evidence/20261130-f12-command/reviews/f12-design-fix-r001.md` — D01~D03·D05~D08 닫힘. D04-a 선 끝이 캡슐 가운데에서 끝나 AC3(대상 발)과 어긋남, D04-b 해상도가 바뀐 뒤 앞 해상도의 누름 점으로 탭 판정, 실행기 `expect`가 크기 반복 전 한 번뿐(`tools/playable.py:353-356`, `:370-377`) | D04-a: F절 "입력 판정과 표시 점을 나눈다"(Attack·동료·땅·취소의 선 끝 = 고리 중심), AC3. D04-b: C절 4 같은 `pointerId` 재누름, G절 `ReplayCommandDragToMonster`, 판정 경로 G3-cmd-line `per_size`, 클라 변경 `tools/playable.py`(`per_size` 칸) |
