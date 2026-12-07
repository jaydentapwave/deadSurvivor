# F13 전투 개정 기획서

- 상태: 초안 r3 (2026-11-30, 승인 대기 — 디렉터가 게임 단위 진행 규칙으로 대신). r1: 구현 전 L2 설계 검토 `f13-design-r001`(FAIL, 필수 D01~D09, 후속 S01·S02)을 반영. r2: 수정 확인 `f13-design-fix-r001`(D05·D06·D07-a·D07-b 남음, 후속 S03)을 반영 . r3: 수정 확인 `f13-design-fix-r002`의 남은 것을 디렉터 결정대로 적음 — 끝의 "설계 검토 반영" 절
- 서버 필요: 아니오
- 관련 문서: [게임 기획서](../../game/gdd.md) v3 F13(S2, S3 어그로, S9, C4·C5), 기둥 P1·P3, 3절 R2, 6절 V2, 가정 A1·A7·A18·A19·A30·A32, 13절 "직업별 스킬 목록". 판정 단계 G1·G2·G3(F13 몫까지, "판정 경로" 절). 앞 기능 [F12 기획서](../f12-command/plan.md)(B절 명령 상태, D절 걸음, E절 전투가 목표를 고르는 자리, G절 판정 입력), [F11 기획서](../f11-sideview/plan.md) F절(아래 카드 줄). 참고 분석 `docs/research/battleheart-분석-2026-11-29.md`(읽기 전용, 비교 참고만)
- 구현 작업 규모: **L2** — 이유는 "작업 규모" 절
- 구현: Codex(다음 단계는 이 기획서만 읽는다). 마감 리뷰: Opus(모델 역할 분담)
- 기준 코드: 커밋 `1ae92393`(F12 최종 — 구현 `d0b5492b`, 레이어 수정 `78e7d1ff`, 카드 입력 크기 `1ae92393`). 전투·몬스터·피드백 줄 번호는 F12가 건드리지 않은 곳은 `43460c56`과 같고, F12가 고친 곳은 `1ae92393` 기준으로 적었다. F12 실제 이름: `CommandModel`(대원별 `this[i]` → `MemberCommand` 구조체, `SelectedMember`), `MemberCommand.FindTarget(monsters)`(Id·`PlacementVersion`·`CanBeTargeted`), `CommandService`(`Step`·`ClearDowned`·`TrySetCommand`·`CanDraw`·`IsEngaged`, 멈춤 거리 `Stop(i)`), `CombatService` 생성자의 `CommandModel commands`와 `StepAction(MemberCommand, …)`, `PlayableProbe.TapMemberCard`(`MemberStatusViews[i].CardButton`)·`FreezeTime`·`ReleaseTime`·`ArmCommandTargetFreeze`, 명령 봇 `PlayableBot.GiveCommands`, 시험 `CommandServiceTests`·`CommandCombatTests`·`CommandInputPresenterTests`·`CommandPickMathTests`·`CommandDataLoadTests`. F12 구현은 `1ae92393`에서 끝났다(디렉터 피드백 fix-r001 기준). 그 뒤 F12 마감 수정으로 이름·줄이 달라지면 구현 단계가 실제 이름으로 읽고 보고에 적는다(뜻은 바꾸지 않는다).

## 목표
대원은 직업 기본 공격을 저절로 하고, 직업 무기의 스킬은 사람이 버튼으로 쓴다. 몬스터는 자기를 때린 대원을 노리고 전사가 시선을 끈다 — "전사가 붙잡고, 궁수·마법사가 깎고, 사제가 지키는"(P3) 역할 분담이 규칙으로 생긴다.
F12가 "누구를 목표로 삼고 어디에 서는가"를 정했다면, F13은 "무엇으로 어떻게 때리는가"와 "적이 누구를 노리는가"를 정한다.

## 참고 분석 요약
- 영웅을 고르면 화면 아래에 그 영웅의 스킬 버튼이 뜨고, 쿨타임이 돌면 탭해 쓴다 (기억 표기, 분석 문서 30행). → 우리: 고른 대원 카드에 스킬 버튼(사용자 11-29 B8 결정과 같음). 대상 지정 단계는 두지 않는다(아래 C절 대상 규칙).
- 적은 자기를 때린 영웅을 노리고, 탱커 직업은 기본 공격·공격 스킬로 어그로를 끈다 (관찰, 39행). 전장 전체 도발 스킬이 있다 (관찰, 41행). → 우리: 마지막으로 때린 대원을 노림 + 전사 기본 공격·전사 스킬의 시선 끌기(잠금 시간). 전체 도발은 넣지 않고 반경 도발만(장검 스킬).
- 어그로 면역 적·어그로 초기화 보스가 "개입해야 하는 순간"을 만든다 (관찰·해석, 40·43·90행). → F14 몬스터·보스 몫. F13은 어그로 칸(`Monster.AggroMember`)과 규칙만 만들고 면역·초기화는 넣지 않는다.
- 참고 게임의 이름·그림·수치는 옮기지 않는다. 아래 피해·간격·쿨타임은 우리 아이템 수치(지금 데이터)를 기준으로 새로 정했다.

## 적용안

### 가져올 것 / 버릴 것 / 바꿀 것
- 가져올 것: 발동 방식 7종의 실행(`CombatService.ResolveAction`의 근접 부채꼴·휩쓸기·투사체·폭발·연쇄·단일 회복·범위 회복), 공격 모션 대기(`MemberAttackMotion`·`PendingActionList`), 칸별 능력치(`EquipmentStatService.Calculate`·`GetPower`·`GetRange`), 등급 배수(A18 아이템 레벨 = 등급), 지속 효과(`StepPassive`: 자기 회복·나눔·보호막·파동), 피드백 기록(`CombatFeedbackModel`), 아래 카드(`UI_MemberStatusView`)와 F12 고르기(`CommandModel.SelectedMember`)
- 버릴 것: **v1 아이템 자동 발동** — 발동 아이템 칸이 쿨타임마다 저절로 쏘는 길(`CombatService.Step`의 `StepAction` 반복, `43460c56` 178~184행). 아래 "옛 코드 정리"
- 바꿀 것: 발동 아이템은 직업 칸(`role`)에 따라 **스킬**(같은 직업) 또는 **능력치만**(다른 직업)이 된다. 대원마다 **기본 공격**(캐릭터 데이터)이 저절로 나간다. 몬스터 목표 고르기에 **어그로**가 먼저 온다. 전투 피드백을 옆 시점 화면 크기에 맞춘다

### 기존 시스템과의 관계
확장. 전투(`Features/Combat`)·몬스터 목표(`Features/Monster`)·피드백(`Features/Feedback`)·아래 카드(`Features/Run`)를 고친다. 새 도메인 폴더는 만들지 않는다 — 스킬 버튼 입력 Presenter와 View만 `Features/Combat/Presenter`·`View`에 더한다(같은 폴더의 `BattleItemListPresenter`·`UI_BattleItemView` 옆). 스킬 실행은 새 서비스가 아니라 `CombatService` 안에서 기존 발동 실행을 다시 쓴다(실행 코드가 둘로 갈라지지 않게).

### A. 발동 아이템의 직업 칸 (C5, S2)

아이템 데이터에 `role`(직업)을 더한다. 값은 캐릭터 데이터 `role`과 같은 낱말: `전사`·`궁수`·`마법사`·`사제`·`공용`.

| 아이템 칸 | 그 칸을 든 대원의 직업 | F13에서 하는 일 |
|---|---|---|
| 발동 아이템(`mode` ≠ `passive`), `role` = 대원 직업 | 같음 | **스킬 칸**: 저절로 쏘지 않는다. 버튼으로 쓴다(C절). 그 칸의 기본 효과·조건 효과·파동은 지금처럼 |
| 발동 아이템, `role` ≠ 대원 직업 | 다름 | **능력치만**: 발동(쏘기)이 없다. 기본 효과·조건 효과(`baseEffect`·`bonusEffect`)와 파동(`Pulse`)은 지금처럼 `Calculate`·`StepPassive`가 쓴다 |
| 지속 아이템(`mode` = `passive`) | 상관없음 | 지금(v1) 그대로. `role`은 `공용` |

- 한 대원의 스킬 칸은 **가방 장착 순서(`EquippedItemIdList`)로 앞에서 `maxSkillSlots`(2)개까지**다. `maxSkillSlots`는 카드의 버튼 수와 같아야 하므로 **2만 허용**한다(누를 수 없는 칸이 생기지 않게. 바꾸려면 장면 버튼 수와 함께 바꾼다 — 데이터 검사가 2가 아니면 거부). 그 뒤의 같은 직업 발동 아이템은 능력치만으로 친다(버튼 자리가 둘뿐). 첫 판 시작 가방은 대원마다 직업 무기 1개라 버튼은 1개다.
- 첫 판 발동 아이템 8종의 직업(데이터 변경): 전사 `sword`(장검)·`axe`(전투 도끼), 궁수 `shortbow`(단궁)·`crossbow`(쇠뇌), 마법사 `firestaff`(화염 지팡이)·`wand`(번개 완드), 사제 `relic`(치유 성물)·`censer`(성스러운 향로). 지속 아이템 24종은 `공용`.
- 지금 8종은 `baseEffect`가 비어 있어 다른 직업이 들면 효과가 없다. 값은 데이터만 채우면 되므로 F15(상점·아이템 레벨)나 사용자 스킬 목록(13절)이 정해질 때 채운다(열린 질문 1).
- 아이템 레벨별 수치(C5 "레벨별 수치 또는 레벨당 증가율"): 새 칸을 만들지 않는다. A18대로 레벨 = 등급이고, 등급 배수(`BattleItemSlot.GradeMultiplier`)가 스킬 피해·회복량에 곱해진다(지금 `GetPower`와 같다).

### B. 직업 기본 공격 (C4, S2, A19)

캐릭터 데이터에 `basicAttack`을 더한다. 대원마다 하나. 실행은 A절의 발동 방식 실행을 그대로 쓴다(모드 `melee`·`projectile`·`heal` 셋만 허용).

| 대원(A1) | 방식 | 피해·회복 `power` | 간격 `interval`(s) | 사거리 `range`(사거리 단위, ×`rangeUnit` 42) | 시선 끌기 `taunt` | 효과 그림 `effect` |
|---|---|---|---|---|---|---|
| 전사 브루노 | `melee`(부채꼴 반각 `meleeHalfAngle` 50°) | 14 | 1.0 | 2.5 | 예 | `sword`(기존 장검 효과) |
| 궁수 레나 | `projectile`(관통 0, 갈래 0) | 9 | 0.9 | 8 | 아니오 | `shortbow` |
| 마법사 미라 | `projectile` | 11 | 1.3 | 7 | 아니오 | `firestaff`(화염 지팡이 투사체 그림, 폭발 없음) |
| 사제 볼트 | `heal`(단일) | 6 | 1.5 | 6 | 아니오 | `relic` |

- 수치 근거: v1 시작 무기(장검 22/1.0s, 단궁 13/0.7s, 화염 지팡이 24/1.7s, 성물 12/2.0s)보다 초당 피해가 낮다(참고 대비가 아니라 우리 v1 대비). 센 한 방은 스킬이 맡는다. 몬스터 체력·수는 F14가 다시 맞춘다(가정, 9절 M1·M3는 F14에서 잰다).
- 공식: 공격 피해 = `power × character.Atk × (1 + 대원 전체 능력치.Attack)`. 회복량 = **`power` 그대로**(지금 `GetPower`의 회복 규칙과 같다 — 회복은 공격 배수·능력치를 곱하지 않는다). 간격 = `interval ÷ (1 + 대원 전체 능력치.Haste)`. 사거리 = `range × rangeUnit × (1 + 대원 전체 능력치.Range)`(바닥 단위). "대원 전체 능력치" = `MemberCombatState.Stats`(지금 `RefreshStats`가 쓰는 값).
- 시계: 대원마다 `BasicAttackCooldown`. 판 시작·웨이브 열기·부활에서 0(지금 칸 쿨과 같은 자리: `ResetRun`·`PrepareWave`·`ReviveMember`). `RunService.Step` ④의 `CombatService.Step` 안에서만 준다(일시정지·정비에서는 줄지 않는다).
- **목표 규칙**(위가 먼저, 처음 맞는 것):

| 대원 명령(F12) | 공격 기본 공격(전사·궁수·마법사)의 목표 | 회복 기본 공격(사제)의 목표 |
|---|---|---|
| `Attack(대상)` | 그 대상. 거리 ≤ 사거리일 때만 쏜다. 사거리 밖이거나 `!CanBeTargeted`·목록에 없으면 **그 걸음은 쏘지 않는다**(F12 E절과 같은 규칙 — 다른 적으로 바꾸지 않는다) | 명령 종류가 `Attack`이면 아래 `None` 줄과 같다 |
| `Heal(동료)` | (사제만 받는 명령) | 그 동료가 살아 있고 거리 ≤ 사거리이고 `Hp < MaxHp`일 때만 그 동료. 아니면 쏘지 않는다 |
| `None`·`Move`·`Guard(동료)` | **맞받아치기(A19)**: `CanBeTargeted`이고 거리 ≤ 사거리이며 **지금 노리는 대원**(`MonsterTargetRule.Pick(monster, party)` — 몬스터 행동이 쓰는 바로 그 함수, D절)이 이 대원인 몬스터 중 가장 가까운 것(같으면 목록 앞). `Guard`면 노리는 대원이 지키는 동료인 몬스터도 후보에 든다. 없으면 쏘지 않는다. 그래서 아직 아무도 때리지 않은 새 몬스터(`AggroMember == −1`)가 가장 가까운 대원을 향해 다가오면, 그 대원이 사거리에 든 걸음부터 먼저 때린다 — 맞기만 하는 일이 없다 | 사거리 안 살아 있고 `Hp < MaxHp`인 동료(자기 포함) 중 HP 비율이 가장 낮은 동료(같으면 `order` 작은 쪽) — 지금 `FindHealTargets`의 첫째. 없으면 쏘지 않는다 |

- 걸을 때: 이번 걸음에 명령 이동으로 자리가 바뀐 대원은 **기본 공격을 시작하지 않는다**(F12 열린 질문 "걷는 동안 공격을 멈출지"의 답). **목적지·멈춤 거리에 닿는 걸음도 좌표가 바뀐 걸음이라 쏘지 않는다.** 쿨타임은 0 아래로 남아, 좌표가 바뀌지 않은 다음 걸음(첫 정지 걸음)에 한 번 나간다. 판단 값은 `CommandService.Step`(③-0)이 쓰는 `CommandModel.HasMovedThisStep[i]`(새 칸, 매 걸음 처음에 false로 지운 뒤 좌표를 바꾼 대원만 true). 구역 이동 중(`IsTraveling`)에는 ④에서 `ZoneTravelService`가 옮긴 대원도 기본 공격을 시작하지 않는다(같은 칸을 `ZoneTravelService`가 아니라 ③-0의 `CommandService.Step`이 `IsTraveling`이면 모두 true로 쓴다 — 좌표 주인 나누기(F12 A절)는 그대로, 이 칸은 Command 모델 칸이라 `CommandService`만 쓴다).
- 쏘지 않는 걸음은 `MarkFired`를 부르지 않는다(쿨타임은 0 아래로 남는다). 쏘면 쿨타임 = 간격, 발동 수(`AddFireCount`)는 `basic:<캐릭터 id>` 키로 센다(아이템 id와 겹치지 않는다).
- 기본 공격도 공격 모션(`MemberAttackMotion`)을 탄다 — 지금 `StepAction`의 모션 시작·`PendingActionList` 대기 그대로. 모션 길이의 "가장 짧은 주기"(`43460c56` 424~431행) 계산에 기본 공격 간격과 스킬 칸이 함께 든다(쏘는 칸만 — 능력치만 칸은 빠진다).
- **세 시점을 나눈다**(지금 코드의 실제 순서, `CombatService.Step` 145~185행):
  - **예약**: 목표 고르기 + 쿨 소비(`MarkFired`·발동 수) + 모션 시작 또는 `PendingActionList`에 더하기. 이 시점의 몬스터·대원 상태로 목표를 고른다.
  - **명중**: 모션의 명중 프레임(`AttackMotion.Advance`가 참인 걸음)에 그 대원의 `PendingActionList`를 **예약한 순서대로** `ResolveAction`. 모션이 없는 캐릭터(시험용 `Motion == null`)는 예약 즉시 명중한다(지금 416~420행).
  - **효과 처리**: 투사체 이동·명중(`StepProjectiles`, 대원 반복 뒤).
- **한 걸음의 순서는 하나다**: 대원 `order` 순으로 대원마다 ① 모션 진행 → 명중이면 대기 목록 실행 ② 발동 표시 시간 줄이기 ③ 지속 효과(`StepPassive`) ④ 스킬 대기 예약(C-2, 칸 번호 순) ⑤ 기본 공격 예약 — 그다음 투사체 → 고리 시간. ①~③은 지금 코드 그대로이고 ④⑤가 지금의 발동 칸 반복 자리에 들어간다.
- 그래서 모션이 있는 대원은 같은 걸음에 스킬과 기본 공격을 예약하면 **둘 다 예약 시점의 상태로 목표를 고르고**(스킬 피해는 아직 들어가지 않았다), 명중 프레임에 스킬 → 기본 공격 순으로 실행된다. 명중 때 대상이 이미 쓰러졌으면 지금 `ResolveAction` 규칙 그대로다(근접·휩쓸기는 부채꼴 안 산 적을 다시 찾고, 연쇄는 `CanBeTargeted`를 보고 건너뛰고, 투사체·폭발은 방향으로 난다). 모션이 없는 대원은 스킬이 예약 즉시 명중하므로 그 걸음 기본 공격은 스킬 뒤 상태로 목표를 고른다.
- 명령 대상이 사라진 `Attack`은 F12 그대로다(F12 기획서 B절 58행, `CommandService.Step`·`CombatService.StepAction`): 그 걸음의 남은 예약은 쏘지 않고, 다음 걸음 ③-0 `CommandService.Step`이 `TargetGone → None`으로 바꾼 뒤 그 걸음 ⑤부터 `None` 줄(맞받아치기)로 고른다.
- F12 D절 "다가가 멈추는 거리"(`Attack`·`Heal` 명령의 `stop`)의 사거리 출처를 **기본 공격 사거리**로 바꾼다: `stop = 기본 공격 사거리 × engageRatio`. 지금 F12 코드 `CommandService.Stop(i)`는 `CombatModel.MemberStateList[i].SlotList`의 발동 칸 사거리(`EquipmentStatService.GetRange`) 중 최단값을 쓰는데, F13 뒤 쏘는 아이템 칸이 없어 뜻이 없다. 기본 공격 사거리 계산은 전투와 같은 순수 함수 하나(`BasicAttackMath.Range(basicAttack, memberStats, rangeUnit)`)를 둘 다 부른다. `fallbackEngageMeters`는 기본 공격이 없는 캐릭터(시험용)에서만 쓴다. `Heal` 명령도 사제 기본 공격(회복) 사거리 × `engageRatio`. `Attack` 명령은 공격 기본 공격, `Heal`은 회복 기본 공격 사거리이고 종류가 안 맞으면(전사에게 `Heal`은 생기지 않는다) `fallbackEngageMeters`.
- 사거리 미터 환산(참고, `unitScale` 0.0113): 전사 2.5 → 약 1.19m, 궁수 8 → 약 3.80m, 마법사 7 → 약 3.32m, 사제 6 → 약 2.85m.

### C. 스킬 (S2, A32) — 고른 대원의 버튼

**C-1. 스킬 데이터**: 발동 아이템마다 `skill` 하나(A32: 무기마다 하나). 스킬은 그 아이템의 발동 방식·`power`·`range`를 바탕으로 하고 아래 값만 더하거나 곱한다.

| 아이템 | 스킬 이름(화면) | 방식(아이템 그대로) | `powerScale` | `cooldown`(s) | 더하는 것 | 대상 |
|---|---|---|---|---|---|---|
| `sword` 장검 | 도발 일격 | `melee` | 1.8 | 8 | `tauntRadius` 3.0m: 맞히든 못 맞히든 쓴 대원 둘레 3m 안 `CanBeTargeted` 몬스터 모두 시선 끌기(D절) | 공격 |
| `axe` 전투 도끼 | 회전 베기 | `sweep` | 1.5 | 10 | `halfAngle` 180(둘레 전부), `taunt` 예(맞은 몬스터만) | 공격 |
| `shortbow` 단궁 | 세 갈래 화살 | `projectile` | 1.2 | 7 | `extraShots` +2 | 공격 |
| `crossbow` 쇠뇌 | 관통 사격 | `projectile` | 2.0 | 10 | `pierce` +3, `rangeScale` 1.3 | 공격 |
| `firestaff` 화염 지팡이 | 화염 폭발 | `explosion` | 1.6 | 10 | `radiusScale` 1.6(폭발 반경 = `explosionRadius × (1 + 칸 Radius) × 1.6`) | 공격 |
| `wand` 번개 완드 | 연쇄 번개 | `chain` | 1.3 | 9 | `chain` +3(튀는 수) | 공격 |
| `relic` 치유 성물 | 큰 치유 | `heal` | 4.0 | 10 | — | 회복 하나 |
| `censer` 성스러운 향로 | 축복의 향 | `healArea` | 3.0 | 14 | `rangeScale` 1.5 | 회복 범위(자기 둘레) |

- 공식: 스킬 피해·회복 = `GetPower(item, slot.GradeMultiplier, character, slot.Stats) × powerScale`(지금 공식에 배수만). 사거리 = `GetRange(item, slot.Stats) × rangeScale`(기본 1). 쿨타임 = `cooldown ÷ (1 + slot.Stats.Haste)`. 갈래·관통·연쇄 = 칸 능력치(`slot.Stats.ExtraShots`·`Pierce`·`Chain`) + 스킬의 더하는 값. 부채꼴 반각 = 스킬 `halfAngle`이 있으면 그 값, 없으면 지금 규칙 값(`meleeHalfAngle`·`sweepHalfAngle`).
- 이름은 디렉터 초안이다(A32). 사용자가 13절 목록을 정하면 데이터 값만 바꾼다.

**C-2. 스킬 쓰기(상태)** — 칸마다 `SkillCooldown`(남은 초)과 `IsSkillQueued`(눌림 대기).

| 지금 | 일 | 다음 | 거절 이유(`SkillRejectReason`) |
|---|---|---|---|
| 준비(`SkillCooldown ≤ 0`, 대기 없음) | 버튼 탭 → `CombatService.TryUseSkill(member, k)`: 대원 살아 있음 · `Phase == Battle` · `!IsTraveling` · `!IsPaused` 확인 | 대기(`IsSkillQueued = true`) | 아니면 거절: `MemberDown`·`NotBattle`·`Traveling`·`Paused` |
| 쿨 중 | 버튼 탭 | 그대로 | `Cooling` |
| 대기 | 같은 칸 다시 탭 | 그대로(두 번 쓰지 않는다) | `Queued` |
| 대기 | 다음 시뮬 걸음 ④ 그 대원 차례에 목표 고르기(C-3) 성공 | 발동: `MarkFired` 같은 처리 — 쿨타임 = C-1 쿨타임, 발동 수 `skill:<아이템 id>`, 대기 풀림, 공격 모션·`PendingActionList`로 실행(기본 공격과 같은 길) | — |
| 대기 | 같은 걸음 목표 없음 | 준비(쿨 그대로 0 아래, 대기 풀림) | `NoTarget` |
| 대기 | 그 걸음 대원이 쓰러져 있음, 구역 이동 시작, 웨이브 끝(정비로 감), `StartRun`·`ReturnToLobby` | 준비(대기 풀림) | `Cancelled` |

- 시계: `SkillCooldown`은 ④ `CombatService.Step`에서만 준다 — 일시정지·정비 화면에서는 줄지 않고, 구역 이동 중(F11, 걸음이 돈다)에는 준다. 배속(1배·2배)은 고정 걸음 수만 바꾸므로 같은 걸음 수를 돌면 남은 쿨·남은 시선 끌기 시간이 같다(AC6).
- `TryUseSkill`의 전투 단계·일시정지 확인은 `RunModel.Phase`·`RunModel.IsPaused`(읽기)에서, 이동 중 확인은 `ZoneTravelModel.IsTraveling`에서 읽는다. `CombatService`는 `RunService`를 받지 않는다(`RunService → CombatService` 방향이라 반대 참조는 순환). 판 시작(`ResetRun`)은 0(바로 쓸 수 있음). 웨이브 열기(`PrepareWave`)는 장착이 바뀐 대원만 0(지금 칸 쿨 규칙 그대로). 부활(`ReviveMember`)은 0.
- 같은 프레임 순서: 탭은 프레임에 들어와 곧바로 대기로 적히고, **다음 시뮬 걸음**에 예약된다(F12 C절 7과 같은 방식). 한 걸음에 한 대원의 스킬 두 칸이 대기면 칸 번호 순으로 예약. 걸음 안 순서는 B절 "한 걸음의 순서" 하나를 따른다(대원 `order` 순, 대원 안에서 ① 모션·명중 ② 표시 ③ 지속 ④ 스킬 예약 ⑤ 기본 공격 예약). 스킬이 대상을 쓰러뜨린 결과가 같은 걸음 기본 공격 목표에 반영되는 것은 모션이 없는 대원뿐이다(B절).
- 기본 공격과 스킬의 쿨타임은 따로 돈다. 스킬은 걸을 때도 쓸 수 있다(걷는 걸음 제한은 기본 공격만).

**C-3. 스킬 목표**(한 번 고르고, 버튼 뒤 대상 지정 없음):
- 공격 스킬: ① 명령이 `Attack`이고 그 대상이 `CanBeTargeted`이고 거리 ≤ 스킬 사거리 → 그 대상. ② 아니면 스킬 사거리 안 `CanBeTargeted` 몬스터 중 가장 가까운 것(같으면 목록 앞 — 지금 `FindNearestMonster`). ③ 없으면 `NoTarget`. 명령 대상이 사거리 밖일 때 ②로 넘어가는 것이 기본 공격(F12 E절 규칙)과 다르다 — 사람이 지금 쓰라고 누른 것이라 그 자리에서 맞을 적에게 쓴다.
- `도발 일격`: 목표가 없어도 쓴다(둘레 도발이 주 효과). 부채꼴 방향 = 목표가 있으면 목표 쪽, 없으면 대원이 보는 방향(`AttackMotion.Facing`의 x 부호, 오른쪽 = +x).
- 회복 하나(`큰 치유`): ① 명령이 `Heal(동료)`이고 그 동료가 살아 있고 사거리 안이고 `Hp < MaxHp` → 그 동료. ② 아니면 사거리 안 다친 동료(자기 포함) 중 HP 비율 최저(같으면 `order` 작은 쪽). ③ 없으면 `NoTarget`.
- 회복 범위(`축복의 향`): 자기 둘레 사거리 안 다친 동료가 하나 이상이면 쓴다(지금 범위 회복 규칙). 없으면 `NoTarget`.
- 사거리 경계: 모든 사거리 판정은 **거리 ≤ 사거리면 닿는다**(닫힌 쪽 — 지금 `FindNearestMonster`의 `distance <= range`와 같다). 거리는 바닥 단위 유클리드 거리.

**C-4. 버튼 화면(V2의 F13 몫)**:
- 자리: 아래 카드(`UI_MemberStatusView`)마다 F11이 비워 둔 **카드 오른쪽 자리**에 스킬 버튼 `UI_SkillButtonView` 2칸(`maxSkillSlots`). 카드 안이라 안전 영역 안이다(카드 부모 `SafeArea` 그대로).
- 보이는 때: **고른 대원(F12 `SelectedMember`)의 카드에서만** 그 대원의 스킬 칸 수만큼 보인다(B8 "대원을 고르면 그 대원의 스킬 버튼이 뜨고"). 다른 카드의 스킬 자리는 비어 있다. 고르지 않았으면(−1) 모두 숨김.
- 그림: 새 그림 0장. 버튼 얼굴 = 그 아이템 아이콘(`ItemIconUtils`/`SpriteAtlasService`의 지금 아이콘), 바탕 = 지금 HD2D UI 버튼 그림(`UiArtSceneUtils`가 카드 버튼에 쓰는 것 — 구현이 grep으로 이미 쓰는 버튼 바탕을 골라 쓴다). 쿨타임 = 아이콘 위 어두운 채움(`Image.fillAmount`, 남은 쿨 ÷ 쿨타임)과 남은 초 글자(정수 올림). 그 채움 `Image`도 지금 HD2D UI 그림 하나를 쓴다(`UiArtLayoutTests`가 캔버스의 모든 `Image`에 HD2D UI 그림을 요구한다).
- 상태별 모습: 준비 = 밝게·`interactable = true`, 쿨 중 = 어두운 채움·`interactable = true`(눌러도 `Cooling` 거절 — 눌렸다는 반응은 없음), 대기 = 테두리 강조(F12 카드 고르기 강조와 같은 색), 쓰러짐 = 카드째 회색(F12 카드 `interactable = false`와 같이 버튼도 `false`).
- 크기: 버튼 하나 터치 영역 ≥ 44×44px(`HudUiSceneTests`의 기존 버튼 조건). 카드 줄 높이(화면 세로 0~20%) 안.
- 갱신: `SkillButtonPresenter`(`ILateTickable`, `BattleItemListPresenter`와 같은 자리)가 매 프레임 `UI_SkillButtonView.UpdateUI(icon, name, state, remainingSeconds, fillRatio, isVisible)` 하나를 부른다.
- 카드 안 기존 아이템 칸 줄(`UI_BattleItemView`)은 그대로 둔다. 칸 상태(`BattleItemListPresenter.GetItemState`)는: 스킬 칸 = 스킬 쿨 기준(쿨 중·준비·발동 표시), 능력치만 칸 = `Passive`(지속 칸과 같은 표시). 쓰러짐·지속은 지금 그대로.

**C-5. 판정과 사람 입력이 같은 길**(F12 G절과 같은 방식):
- 사람: `UI_SkillButtonView`의 `Button.onClick` → `SkillButtonPresenter.OnSkillClicked(int member, int k)` → `CombatService.TryUseSkill(member, k)`.
- 판정: `PlayableProbe.TapSkillButton(int member, int k)` = 그 버튼이 `activeInHierarchy && interactable`인지 보고 `onClick.Invoke()`(아니면 예외 — 숨은 버튼은 사람도 못 누른다). Presenter·서비스에 판정 분기를 두지 않는다.

### D. 어그로 (S3)

몬스터마다 `AggroMember`(int, −1 = 없음)와 `TauntSeconds`(남은 시선 끌기 잠금, s)를 둔다(`Monster` 모델 칸, 저장 안 함).

| 일 | `AggroMember` | `TauntSeconds` |
|---|---|---|
| 생성 | −1 | 0 |
| 대원 i가 피해를 줌(기본 공격·스킬·투사체·폭발·연쇄·파동 모두), `TauntSeconds ≤ 0` | i | 그대로 |
| 대원 i가 피해를 줌, `TauntSeconds > 0` | 그대로(잠금 중에는 뺏기지 않는다) | 그대로 |
| 시선 끌기(전사 기본 공격 명중, `회전 베기` 명중, `도발 일격`의 둘레 3m) | i(잠금 중이어도 덮어씀) | `tauntSeconds`(규칙 값 3.0) |
| ⑤ 몬스터 행동 걸음마다 | — | `max(0, TauntSeconds − dt)` |
| 노리던 대원이 `!IsAlive` | −1(그 걸음 목표 고르기에서) | 0 |

- 피해를 준 대원 전달: `MonsterService.ApplyDamage(Monster, float amount, int sourceMember, bool isTaunt)`로 바꾼다(지금 두 인자 함수는 없앤다 — 부르는 곳 5곳: `CombatService` 파동 369행, 부채꼴 566행, 연쇄 582행, 투사체 633행, 폭발 658행). 투사체는 `ProjectileState`에 `OwnerMember`(쏜 대원)·`IsTaunt`를 더한다. 피해 0 이하나 `!CanBeTargeted`면 어그로도 바꾸지 않는다(지금 이른 return 그대로). `sourceMember == −1`(쏜 대원 없음 — 시험·환경 피해)이면 피해만 주고 어그로는 그대로다.
- 시선 끌기만 하는 함수: `MonsterService.Taunt(Monster, int member, float seconds)`(`도발 일격` 둘레용).
- **스킬 결과 기록**(게임 상태, 판정과 시험이 함께 읽는다): 스킬이 명중해 실행될 때(`ResolveAction`, B절 "명중") `CombatModel`에 대원마다 마지막 스킬 한 번의 기록을 새로 쓴다 — `LastSkillHit[i]` = {아이템 id, 걸음 번호, 피해를 준 몬스터 Id 목록} — **근접 즉시 피해 스킬(`melee`·`sweep`, 장검·전투 도끼처럼 `ResolveAction`에서 피해가 확정되는 스킬)만** 쓴다. 투사체·폭발·연쇄로 피해가 나중에 들어가는 스킬(단궁·쇠뇌·화염 지팡이·번개 완드)과 회복 스킬은 `LastSkillHit` 대상이 아니고 발동 수·쿨로만 확인한다(디렉터 결정, fix-r002 R02-01), `LastSkillTaunt[i]` = 도발이 걸린 몬스터마다 {몬스터 Id, 그 순간 쓴 대원과의 거리(m), 그 순간 이미 쓴 대원에게 묶여 있었는가 `WasLockedToSource`(`AggroMember == i && TauntSeconds > 0`)}. 장검 둘레 도발과 회전 베기·전사 스킬 명중의 도발이 모두 여기에 든다. 기본 공격의 도발은 여기에 들지 않는다(그래서 기본 공격 도발과 스킬 둘레 도발이 기록으로 갈린다). 판 시작·웨이브 열기에서 비운다.
- **목표 고르기는 한 함수**: `MonsterTargetRule.Pick(Monster, PartyModel)`(순수 규칙, `Features/Monster/Utils/`) = `AggroMember`가 살아 있는 대원이면 그 대원, 아니면 산 대원 중 가장 가까운 대원(지금 `PartyService.FindNearestAlive`와 같은 계산 — 같은 거리면 목록 앞). 부르는 곳 셋: `MonsterBehaviorService.Tick`(`43460c56` 51행), `ChargeBehavior`의 돌진 무리 목표(134행), **전투의 맞받아치기·호위 목표(B절)**. 몬스터가 실제로 다가가는 대원과 대원이 "나를 노린다"고 보는 대원이 늘 같다(새 몬스터처럼 `AggroMember == −1`이어도). 전투는 ④, 몬스터 행동은 ⑤라 같은 걸음 안에서 ④의 피해가 바꾼 `AggroMember`를 ⑤가 본다.
- 같은 걸음에 여럿이 때리면: ④ 대원 `order` 순 → 그 안에서 스킬 → 기본 공격 순으로 피해가 들어가고, 마지막으로 바꾼 쪽이 남는다(잠금 규칙 안에서). 투사체는 ④ 끝 `StepProjectiles`에서 맞는 순서.
- 적 투사체(`EnemyShotService`)는 쏜 순간의 목표로 날아간다(지금 그대로). 자폭(`BombBehavior`)은 목표를 향해 걷는 부분만 이 함수를 따른다(지금 넘겨받는 `target`).
- 호위(`Guard`)는 시선을 끌지 않는다(F12 열린 질문의 답) — 지키는 동료를 노리는 몬스터를 맞받아칠 뿐(B절 목표 규칙).
- 어그로 면역·초기화(참고 분석)는 F14 몫이다. F13은 지우는 함수를 미리 만들지 않는다(부르는 곳이 없는 코드는 두지 않는다 — F14가 필요할 때 만든다).

### E. 전투 피드백 옆 시점 맞춤 (S9, A7)

지금 피해 숫자·몬스터 HP 막대는 `ViewRulesData.IndicatorPosition`(원근 스냅샷 `Frame`이 있으면 `Frame.PixelOffset`, 출력 높이 540 기준 비율)로 머리 위에 놓인다. 흔들림은 `ShakeMath.GetOffset`(px ÷ PPU = 월드 m)을 카메라 리그에 더한다(`TiltedCameraRig.SetShakeOffset`). F13이 고치는 것:

1. **몬스터 HP 막대를 모두 보인다(A7)**: `feedback_rules.json`의 `monsterHp.alwaysShowBehaviors`를 몬스터 행동 5종 전부(`contact`·`projectile`·`charge`·`armored`·`bomb`)로 바꾼다. 데이터만 바꾼다(`MonsterHpBarRule` 규칙 코드는 그대로). `maxActive` 40은 F14 웨이브 3~12마리(M2)보다 커서 그대로.
2. **흔들림을 화면 픽셀로 맞춘다**: 흔들림의 화면 이동 최댓값이 **`amplitudePx × H ÷ 540` 화면 픽셀**(H = 화면 세로 픽셀, 반올림 정수 — 1080줄 4px, 1536줄 6px)이 되도록 리그에 넣는 월드 값을 원근 스냅샷으로 바꾼다: `world = Frame.PixelOffset(초점, 화면 픽셀 벡터)`의 방식(지금 `IndicatorOffset`과 같은 계산). 순수 계산 `ShakeMath.GetScreenPixels(remaining, seconds, amplitudePx, step, screenHeight)`(정수 픽셀 벡터)를 더하고, 화면 → 월드는 `HitReactionPresenter`가 `ViewRulesData.Frame`으로 한다. 스냅샷이 없으면(시험 장면) 지금 PPU 계산 그대로.
3. **피해 숫자·HP 막대 자리 확인**: 계산은 그대로 두고(이미 원근 스냅샷을 쓴다), 옆 시점 네 화면비에서 머리 위에 있는지 판정으로 본다(AC12). 머리 높이는 `MonsterViewFactory.GetHeadHeight`, 바닥 점은 표시 격자(`TerrainHeightGrid` = 그림이 서는 격자 — 그림·숫자·막대가 같은 격자라 맞다. 판정 격자로 바꾸지 않는다).
4. 스킬 피해도 같은 피해 숫자 길로 나온다(새 표시 없음). 회복 숫자는 만들지 않는다(gdd S9에 없음).

### F. 화면 배치

- 바뀌는 화면 요소는 카드 안 스킬 버튼 2칸뿐이다. 카드 줄·위 표시줄·F12 입력 층·선 층의 부모와 앵커는 그대로다.
- 스킬 버튼은 카드 안이라 노치 기기에서도 안전 영역 안이다. 16:9·19.5:9·21:9·4:3에서 버튼이 카드 밖으로 넘치거나 HP 막대·이름과 겹치지 않아야 한다(AC11).
- F12 입력 층이 버튼 위 누름을 가로채지 않는다: 버튼은 `BottomPanel` 안에 있고 uGUI 레이캐스트에서 입력 층보다 위다(F12 C절 1 "카드·버튼 위 누름은 그 UI가 먼저 받는다"). 버튼 위에서 시작한 끌기는 선이 되지 않는다.

## 데이터 스키마

| 위치 | 이름 | 필드 | 타입 | 키/기본값 | 쓰는 쪽 → 읽는 쪽 |
|---|---|---|---|---|---|
| JSON `Resources/Data/Character/*.json`(4개) | 대원(C4) | `basicAttack.mode` | string | `melee`\|`projectile`\|`heal` 중 하나. 있어야 함 | 기획 → `CombatService` |
| 〃 | | `basicAttack.power` | float | B절 표. `> 0` | → `CombatService` |
| 〃 | | `basicAttack.interval` | float(s) | B절 표. `> 0` | → `CombatService` |
| 〃 | | `basicAttack.range` | float(사거리 단위, ×`rangeUnit`) | B절 표. `> 0` | → `CombatService`, `CommandService`(멈추는 거리) |
| 〃 | | `basicAttack.taunt` | bool | 전사만 true | → `CombatService` → `MonsterService` |
| 〃 | | `basicAttack.effect` | string | `combat_effects.json`에 있는 효과 키(지금 아이템 id 키) | → `CombatWorldPresenter`(효과 그림) |
| JSON `Resources/Data/Item/*.json`(32개) | 아이템(C5) | `role` | string | `전사`\|`궁수`\|`마법사`\|`사제`\|`공용`. 발동 아이템은 넷 중 하나, 지속 아이템은 `공용`. 칸이 없으면 읽을 때 에러 로그(데이터 검사가 먼저 막는다) | 기획 → `CombatService`, `BattleItemListPresenter` |
| 〃 | | `skill` | 객체 | 발동 아이템에 있어야 함, 지속 아이템에 없어야 함 | → `CombatService`, `SkillButtonPresenter` |
| 〃 `skill` | 스킬 | `name` | string | C-1 표. 빈 글자 아님 | → 버튼(이름 표시는 그림이 없을 때만) |
| 〃 | | `powerScale` | float | C-1 표. `> 0` | → `CombatService` |
| 〃 | | `cooldown` | float(s) | C-1 표. `> 0` | → `CombatService` |
| 〃 | | `rangeScale` | float | 기본 1. `> 0` | → `CombatService` |
| 〃 | | `halfAngle` | float(도) | 기본 0 = 규칙 값. `0 ≤ 값 ≤ 180`. `melee`·`sweep`에서만 | → `CombatService` |
| 〃 | | `extraShots`·`pierce`·`chain` | int | 기본 0. `≥ 0`. 각각 `projectile`·`projectile`·`chain`에서만 0이 아닐 수 있다 | → `CombatService` |
| 〃 | | `radiusScale` | float | 기본 1. `> 0`. `explosion`에서만 1이 아닐 수 있다 | → `CombatService` |
| 〃 | | `taunt` | bool | 기본 false | → `CombatService` |
| 〃 | | `tauntRadius` | float(m) | 기본 0. `≥ 0`. 장검 3.0(전사 기본 공격 사거리 약 1.19m보다 커야 둘레 도발이 기본 공격과 갈린다) | → `CombatService` |
| JSON `Resources/Data/Combat/combat_rules.json` | 전투 규칙 | `tauntSeconds` | float(s) | 3.0. `> 0` | 기획 → `MonsterService` |
| 〃 | | `maxSkillSlots` | int | 2. **2만 허용**(카드 버튼 2칸과 같아야 한다 — A절) | → `CombatService`, 버튼 수 |
| JSON `Resources/Data/Feedback/feedback_rules.json` | 피드백 | `monsterHp.alwaysShowBehaviors` | string[] | `["contact","projectile","charge","armored","bomb"]`(A7) | → `MonsterHpBarRule` |
| 세이브 | 없음 | — | — | 쿨타임·어그로는 판 안에서만 산다 | — |

- 실행 중 상태(저장 안 함): `CombatModel`에 대원별 `LastSkillHit`·`LastSkillTaunt`(D절 스킬 결과 기록), `MemberCombatState`에 `BasicAttackCooldown`, 스킬 칸 목록(`SkillSlotList` — `BattleItemSlot` 참조 최대 `maxSkillSlots`, 칸마다 `SkillCooldown`·`IsSkillQueued`·`LastReject`). `Monster`에 `AggroMember`·`TauntSeconds`. `CommandModel`에 `HasMovedThisStep[]`. 1/30초 걸음에서 읽히므로 R3로 감싸지 않는다(지금 `CombatModel`·`PartyModel`과 같은 방식).
- 검사 명령 `tools/check_data.py`: 위 칸 규칙 전부, `basicAttack.effect`·캐릭터 `role`과 아이템 `role` 대조(직업 넷이 캐릭터 파일에 있는 값인지), 시작 아이템(`startItem`)의 `role`이 그 캐릭터 `role`과 같음(시작 무기 = 직업 무기 → 버튼 1개가 생긴다). `--self-test`에 틀린 데이터 7종: `basicAttack` 없음, `basicAttack.mode` `"chain"`, 발동 아이템 `role` `"공용"`, 지속 아이템에 `skill`, `skill.cooldown` 0, 시작 아이템 직업이 캐릭터와 다름, `maxSkillSlots` 3.

## 클라 변경

새로 만드는 것(`Assets/Game/02.Scripts/`, 모두 `Game.asmdef`):
- `Features/Party/Data/BasicAttackData.cs` — B절 칸(`CharacterData.BasicAttack`로 읽힘)
- `Features/Item/Data/SkillData.cs` — C-1 칸(`ItemData.Skill`로 읽힘)
- `Features/Combat/Model/SkillRejectReason.cs` — C-2 거절 이유 enum
- `Features/Combat/Utils/CombatTargetRule.cs` — 순수 규칙: 기본 공격 목표(B절 표), 스킬 목표(C-3), 스킬 칸 고르기(A절 `role`·`maxSkillSlots`). float·Vector2·목록만 받는다
- `Features/Monster/Utils/MonsterTargetRule.cs` — D절 `Pick`
- `Features/Combat/Presenter/SkillButtonPresenter.cs` — C-4 갱신, C-5 `OnSkillClicked`
- `Features/Combat/View/UI_SkillButtonView.cs` — `UpdateUI(...)` 하나, `Button` 노출(Probe가 `onClick`을 부른다)

고치는 것:
- `Features/Party/Data/CharacterData.cs` — `basicAttack` 칸
- `Features/Item/Data/ItemData.cs` — `role`(문자열, 캐릭터 `role`과 같은 낱말), `skill`
- `Features/Combat/Data/CombatRulesData.cs` — `tauntSeconds`, `maxSkillSlots`
- `Features/Combat/Model/CombatModel.cs` — `MemberCombatState`·`BattleItemSlot` 칸(위 실행 중 상태), `PendingCombatAction`에 스킬 배수·더하는 값과 시선 끌기 여부(실행이 읽는다)
- `Features/Combat/Service/CombatService.cs` — `Step`: 칸 자동 발동 반복을 지우고, B절 "한 걸음의 순서"(① 모션·명중 ② 표시 ③ 지속 ④ 스킬 예약 ⑤ 기본 공격 예약)로. `bool TryUseSkill(int member, int k, out SkillRejectReason reason)`(참 = 대기에 올림, 거짓이면 `reason`이 거절 이유. 거절은 정상 흐름이라 경고 로그 없음. 다음 걸음의 `NoTarget`·`Cancelled`는 반환이 아니라 칸의 `LastReject`로 남는다). `ResolveAction`은 스킬 값(배수·반각·갈래·관통·연쇄·반경)을 받아 지금 실행을 그대로 한다. 피해 함수 부르는 5곳에 쏜 대원·시선 끌기 인자. `ResetRun`·`PrepareWave`·`ReviveMember`에 기본 공격 쿨·스킬 쿨·대기 초기화. 생성자에 `CommandModel`(F12가 이미 넣음)·`ZoneTravelModel`(읽기만, `IsTraveling`)·`RunModel`(읽기만, `Phase`·`IsPaused` — S01). 스킬 명중 계수(`SkillHitCount`)·맞받아치기 계수(`CounterAttackCount`)를 `CombatModel`에 쓴다
- `Features/Combat/Model/ProjectileState.cs` — `OwnerMember`, `IsTaunt`
- `Features/Combat/Presenter/BattleItemListPresenter.cs` — C-4 마지막 줄(칸 상태)
- `Features/Combat/Presenter/CombatWorldPresenter.cs` — 기본 공격 효과 그림 키(`basicAttack.effect`)로 지금 효과 그림을 고른다(새 그림 없음)
- `Features/Monster/Model/MonsterModel.cs` — `Monster.AggroMember`·`TauntSeconds`
- `Features/Monster/Service/MonsterService.cs` — `ApplyDamage(Monster, float, int, bool)`, `Taunt(...)`
- `Features/Monster/Service/MonsterBehaviorService.cs`(51행), `Behavior/ChargeBehavior.cs`(134행) — `MonsterTargetRule.Pick`. `MonsterBehaviorService.Tick`에서 `TauntSeconds` 줄이기
- `Features/Command/Service/CommandService.cs`(F12) — `HasMovedThisStep` 쓰기(목적지에 닿는 걸음 포함, 좌표가 실제로 바뀐 대원만), `Stop(i)`의 사거리 출처를 기본 공격으로(B절 끝, `BasicAttackMath.Range` — 생성자에 `CharacterRepository`·`CombatRulesRepository` 읽기). 새 순수 함수 `Features/Combat/Utils/BasicAttackMath.cs`(사거리·간격·피해)를 전투와 같이 쓴다. `Features/Command/Model/CommandModel.cs`(F12) — `HasMovedThisStep[]`
- `Features/Feedback/Utils/ShakeMath.cs` — `GetScreenPixels(...)`. `Features/Feedback/Presenter/HitReactionPresenter.cs` — 화면 픽셀 → 월드(E절 2). 생성자에 `ViewRulesData`
- `Features/Run/View/UI_MemberStatusView.cs` — 스킬 버튼 2칸 참조(`[SerializeField] UI_SkillButtonView[] skillButtonViews`)
- `App/GameSceneLifetimeScope.cs` — `SkillButtonPresenter` 진입점(`AsSelf`), View 등록(지금 방식)
- 장면 `01.Scene/Main.unity`(또는 HUD를 만드는 `Editor/MainSceneBuilder.cs`·`MainSceneHudUiMigration.cs`) — 카드마다 오른쪽 자리에 스킬 버튼 2칸
- `App/PlayableProbe.cs` — "판정 경로" 절의 진입점, `FreezeTime`을 한 번만 저장하게(D03), 명령 봇(`PlayableBot`)의 스킬 사용(카드 탭 → 버튼이 보인 뒤 탭 → 발동 수 증가로 셈)
- `Resources/Data/Character/*.json`(4), `Resources/Data/Item/*.json`(32), `combat_rules.json`, `feedback_rules.json` — 데이터 스키마 절
- `tools/check_data.py` — 데이터 스키마 절
- `tools/playable/route.json` — "판정 경로" 절
- 시험 준비 코드: `Tests/EditMode/CombatTestItems.cs`(시험 아이템에 `role`·`skill`을 줄 수 있게 — 기본값은 "스킬, 배수 1·더하는 값 0", 실행 결과가 v1 발동과 같게), `Tests/EditMode/TestRunContext.cs`(시험 캐릭터의 기본 공격을 끄는 선택 인자 `disableBasicAttack`, 스킬을 쓰는 보조 `UseSkill(member, k)`, 기본 공격 사거리·멈춤 거리용 준비). 준비 코드라 기대값 변경이 아니다

## 서버 변경과 API 계약
없음. 서버가 없는 게임이고(gdd 머리말), 쿨타임·어그로는 판 안 상태라 저장·재화·보상과 상관없다.

## 옛 코드 정리 (A31)

| 코드 | F13에서 | 이유·대신 |
|---|---|---|
| `CombatService.Step`의 발동 칸 자동 발동 반복(`43460c56` 178~184행 `StepAction` 호출) | **지움** | v1 아이템 자동 발동 → 기본 공격 + 스킬(gdd S2 v3 개정) |
| `CombatService.StepAction`(375~439행) | **나눠 바꿈** — 목표 고르기·쿨 처리는 B절·C-2로, 모션 시작·`PendingActionList`·`ResolveAction`은 그대로 다시 씀 | 실행 코드를 둘로 만들지 않는다 |
| `MonsterService.ApplyDamage(Monster, float)` 두 인자 | **지움**(네 인자로) | 어그로에 쏜 대원이 필요 |
| `PartyService.FindNearestAlive`를 몬스터 목표로 바로 부르는 두 곳 | **바꿈**(`MonsterTargetRule.Pick` 안에서만) | 어그로가 먼저 |
| `ShakeMath.GetOffset`(px ÷ PPU 월드) | **남김** — 스냅샷 없는 시험 장면용. 게임 화면은 `GetScreenPixels` | E절 2 |
| `PlayableProbe.FireCount(itemId)` | 남김(키에 `basic:`·`skill:`이 더해질 뿐) | 판정 읽기 |
| `BotMode.Equip`·`AutoNext`, v1 정비·부활 | 남김 | F14·F15까지 돈다 |
| F12의 "발동 공격 아이템 사거리 중 가장 짧은 값" 멈춤 거리 | **바꿈**(기본 공격 사거리) | B절 끝 |

## 판정 경로

`tools/playable/route.json`의 G 번호는 게임 기획서 8절 그대로다. F13은 **G3 안**에 하위 단계를 더하고 F12 단계 몇 개의 조건에 한 줄씩 더한다. F13이 닿는 마지막 단계는 F12와 같은 **G3**이고 확인은 `python3 -B ./tools/playable.py --until G3`(종료 코드 3 = G3까지 부분 통과)다. G3 조건 중 남는 것(구역 1 클리어 ✓·다음 구역 열림, V7 → V3 배낭 옮기기 → V7)은 F14·F15.

| 단계 | 하는 일 → 확인 | 남은 것(맡는 기능) |
|---|---|---|
| G1·G2 | 그대로 | — |
| G3-cmd-select(F12) | `wait` 끝에 `&& PlayableProbe.IsSkillButtonVisible(0, 0) && !PlayableProbe.IsSkillButtonVisible(1, 0) && PlayableProbe.SkillItemId(0, 0) == "sword"`를 더한다(고른 대원의 스킬 버튼만 뜸 — 카드 탭 뒤 `SkillButtonPresenter`가 그린 프레임까지 기다린다) | — |
| G3-cmd-enemy·line·attack·chase(F12) | 그대로 | — |
| G3-skill-ready(G3-cmd-chase 뒤) | `do: PlayableProbe.TapMemberCard(0);` → `wait: PlayableProbe.IsSkillButtonVisible(0, 0) && PlayableProbe.IsSkillReady(0, 0) && PlayableProbe.SkillPrimaryTargetId(0, 0) >= 0 && PlayableProbe.TauntCandidateCount(0) > 0`, `timeout` 30. 두 표적을 **따로** 확보한다: ① **근접 표적** = `SkillPrimaryTargetId(0, 0)`(C-3 공격 스킬 목표 함수 그대로 — 명령 대상이 스킬 사거리 안이면 그 대상, 아니면 사거리 안 가장 가까운 적. 장검 스킬 사거리 = `range` 3 × 42 바닥 단위 ≈ 1.42m, 반각 50°) — 장검 스킬 피해를 실제로 받는다. ② **도발 후보** = 근접 표적이 아닌 `CanBeTargeted` 몬스터 중 전사와의 거리가 `기본 공격 사거리 + 0.3m`(≈ 1.49m) 이상 `tauntRadius − 0.5m`(2.5m) 이하이고 지금 전사에게 묶여 있지 않은(`AggroMember != 0` 또는 `TauntSeconds ≤ 0`) 것. 여유 0.3m·0.5m는 누름 → 명중 사이(모션 준비 0.1~0.3초)에 몬스터가 걸어도 경계를 넘지 않게 둔 판정용 여유다(게임 규칙 값이 아니다). 투사체 몬스터는 거리 띠(252 바닥 단위 ≈ 2.85m)를 지키다 다가오며 이 띠를 지난다 | F14: 양옆 등장 |
| G3-skill-use | `do: PlayableProbe.ArmSkillCapture(0, 0); PlayableProbe.TapSkillButton(0, 0);` → `wait: PlayableProbe.IsSkillCaptureReady`, `timeout` 5 → `expect: UnityEngine.Time.timeScale == 0f && PlayableProbe.SkillFireCount(0, 0) == 1 && PlayableProbe.SkillCooldown(0, 0) > 0f && !PlayableProbe.IsSkillReady(0, 0) && PlayableProbe.PrimaryHitConfirmed && PlayableProbe.TauntProofCount > 0`. `ArmSkillCapture`가 누르기 직전에 근접 표적 Id·도발 후보 Id 목록·그때 보이는 피해 숫자 항목(참조)을 적고, 장검 스킬의 **명중 프레임**에 시간을 멈춘다. `IsSkillCaptureReady` = 멈췄고, 근접 표적 Id의 피해 숫자 항목 중 **탭 뒤에 생긴** 것(누르기 직전 적어 둔 항목에 없는 것)이 하나 이상 보인다 — 그 숫자가 장검 피격에서 나온 것인지는 보지 않는다(장검 명중은 `PrimaryHitConfirmed`로 따로 본다. 디렉터 결정, fix-r002 D06)(멈춘 뒤 `DamageNumberPresenter`의 `LateTick`이 한 번 돌면 생긴다 — `Time.timeScale = 0`이라 나이가 늘지 않아 사라지지 않는다). `PrimaryHitConfirmed` = 이번 스킬의 명중 기록(`CombatModel.LastSkillHit` — D절)에 근접 표적 Id가 있다. `TauntProofCount` = 이번 스킬의 도발 기록(`CombatModel.LastSkillTaunt` — D절) 중 ① 적어 둔 도발 후보 Id이고 ② 근접 표적이 아니며 ③ **도발을 걸던 순간** 전사와의 거리가 기본 공격 사거리보다 크고 `tauntRadius` 이하이며 ④ 그 순간 전사에게 묶여 있지 않았고(`WasLockedToSource == false`) ⑤ 지금(멈춘 프레임) 살아 있고 `AggroMember == 0 && TauntSeconds > 0`인 항목 수. 누른 뒤 후보가 죽거나 반경 밖으로 나가면 그 Id는 기록에 없거나 ③에서 빠져 분모·분자 어디에도 들지 않는다 — 남은 증거가 0이면 실패다 | — |
| G3-skill-cool | `expect: UnityEngine.Time.timeScale == 0f && PlayableProbe.IsSkillButtonVisible(0, 0) && PlayableProbe.SkillCooldownFill(0, 0) > 0f && PlayableProbe.VisibleMonsterHpBarCount > 0 && PlayableProbe.IsCapturedDamageNumberVisible` → `capture: "all"`(쿨 중인 버튼, HP 막대, 근접 표적의 장검 스킬 피해 숫자가 있는 전투 화면 네 화면비) → `per_size: {"do": "PlayableProbe.FreezeTime();", "expect": "PlayableProbe.VisibleMonsterHpBarCount > 0 && PlayableProbe.IsCapturedDamageNumberVisible && PlayableProbe.MonsterHpBarsAboveHeads && PlayableProbe.CapturedDamageNumberAtExpectedPoint && PlayableProbe.AreSkillButtonsInsideCards"}` | — |
| G3-cmd-move-touch(F12) | `do` 앞에 `PlayableProbe.ReleaseTime();`를 더하고, `expect` 끝에 `&& PlayableProbe.TimeScaleBeforeFreeze > 0f && UnityEngine.Time.timeScale == PlayableProbe.TimeScaleBeforeFreeze`를 더한다(네 화면비 캡처 뒤 시간이 원래 배속으로 돌아옴 — 이어지는 G3-cmd-arrive의 도착 대기가 걸음 진행을 본다) | — |
| G3-aggro(F12 G3-cmd-cancel 뒤, G3-bot 앞) | `do: PlayableProbe.ArmCounterCount();` → `wait: PlayableProbe.CounterAttackCount > PlayableProbe.CounterAttackCountAtArm`, `timeout` 20(시작 값을 적고 기다린다. 명령이 `None`·`Move`·`Guard`인 대원이 자기를 노리는 몬스터를 맞받아친 기본 공격이 하나 이상 더 나감 — A19) | F14: 양옆 등장 |
| G3-bot(F12) | `wait`을 `PlayableProbe.BotAcceptedCommandCount > 0 && PlayableProbe.Kills > PlayableProbe.BotKillsAtStart && PlayableProbe.BotSkillUseCount > 0`으로(봇이 누른 스킬이 실제로 한 번 이상 나감) | F14: 구역 1 전멸까지 |
| G3-travel·boundary·travel-input·G3(F12) | 그대로 | F14·F15 |
| G4~G7 | 그대로 `NotImplemented` | 각 기능 |

- **시간 멈춤은 한 번만 저장한다**: 지금 `PlayableProbe.FreezeTime()`은 부를 때마다 `_beforeFreeze = Time.timeScale`이라, 이미 멈춘 뒤 다시 부르면 복원값이 0이 되어 `ReleaseTime()` 뒤에도 시간이 멈춰 있다(`PlayableProbe.cs:1016`). F13은 `Time.timeScale > 0`일 때만 저장하도록 바꾸고(이미 멈췄으면 저장하지 않음), 저장값을 `TimeScaleBeforeFreeze`로 읽게 한다. `ArmCommandTargetFreeze`·`ArmSkillCapture`도 이 함수를 쓴다. 그래서 G3-skill-cool의 `per_size.do`(크기마다 `FreezeTime()`)는 멈춤만 확인하고 복원값을 바꾸지 않는다. `tools/playable.py`는 바꾸지 않는다(`per_size.do`는 실행기가 늘 실행한다 — `tools/playable.py:383`).
- **화면 판정은 표시물이 있을 때만 참**: `MonsterHpBarsAboveHeads` = 보이는 HP 막대가 하나 이상이고, 막대마다 그 몬스터의 **지금** 머리 화면 점(그림 경계 위, `MonsterViewFactory.GetHeadHeight`)과 막대 화면 점의 세로 차이가 `0 < 차이 ≤ (offsetPx + 1) × H ÷ 540 + 1`px. 피해 숫자는 **G3-skill-use가 붙잡은 그 숫자 하나**(근접 표적에 탭 뒤에 생긴 새 항목)만 본다. **확인하지 않는 것: 숫자와 장검 피격의 1:1 연결**(디렉터 결정, fix-r002 D06 — 피격 식별자를 표시 항목까지 넘기는 구조 변경을 하지 않는다): `IsCapturedDamageNumberVisible` = 그 항목이 아직 등록부에 있고 켜져 있다. `CapturedDamageNumberAtExpectedPoint` = 그 항목의 화면 점이 **그 항목의 피격 기록(바닥 좌표·몬스터 데이터) · 나이(`Age`, 멈춰서 0 근처) · 겹침 보정(`DamageNumberMotion.GetStackOrigin`·상승 `risePx`)** 으로 `DamageNumberPresenter`와 같은 계산(머리 높이 + `offsetPx`, `IndicatorOffset`)을 한 기대 점과 1px 안이다(정상 숫자는 최대 `risePx` 12px 오르고 겹치면 옆으로 비키므로 머리와의 고정 차이로 보지 않는다). 그 전에 남아 있던 다른 숫자로는 참이 되지 않는다. 보이는 막대 수가 0이거나 붙잡은 숫자가 없으면 거짓이다. 계산은 Presenter의 순수 함수를 그대로 부르고 Probe에 따로 짜지 않는다.
- **봇 스킬은 버튼이 그려진 뒤 누른다**: 카드 탭과 스킬 버튼 갱신 사이에 `LateTick`이 한 번 돌아야 버튼이 보인다. 명령 봇(`PlayableBot`)은 한 번에 스킬 하나만 다룬다: ① 게임 시간 1초마다 차례에서 살아 있고 `IsSkillReady(i, 0) && HasSkillTarget(i, 0)`인 첫 대원에게 `TapMemberCard(i)`, 그 대원·칸과 그때의 `SkillFireCount(i, 0)`를 적는다 ② 다음 `Update`부터 그 버튼이 `IsSkillButtonVisible(i, 0)`이고 눌 수 있으면 `TapSkillButton(i, 0)`(사람이 누르는 같은 `onClick`), 3프레임 안에 보이지 않으면 버린다 ③ 그 뒤 고정 걸음에서 `SkillFireCount(i, 0)`가 적어 둔 값보다 커지면 `BotSkillUseCount++`. 거절(`LastSkillReject`)이나 버림은 세지 않는다. 사제는 회복 스킬을 다친 동료가 있을 때만(`HasSkillTarget`이 그 판단). F12의 명령 선 긋기(`GiveCommands`)는 그대로다.
- 새 읽기·보조 진입점(`#if UNITY_EDITOR`, 게임 코드는 Probe를 모른다): `IsSkillButtonVisible(i, k)`(그 버튼 `activeInHierarchy`), `SkillItemId(i, k)`(없으면 `""`), `SkillCooldown(i, k)`, `SkillCooldownFill(i, k)`(버튼 채움 비율 — View 값), `IsSkillReady(i, k)`, `HasSkillTarget(i, k)`(C-3 목표 규칙을 같은 함수로), `SkillFireCount(i, k)`(예약 수), `LastSkillReject(i, k)`(문자열), `BasicAttackFireCount(i)`, `CounterAttackCount`(B절 맞받아치기로 예약된 기본 공격 수, 판 누적 — `CombatModel` 계수), `ArmCounterCount()`·`CounterAttackCountAtArm`, `MonsterAggroMember(id)`, `TauntCandidateCount(i)`(G3-skill-ready 정의), `SkillPrimaryTargetId(i, k)`(C-3 목표 함수 그대로, 없으면 −1), `ArmSkillCapture(i, k)`(누르기 직전 근접 표적·도발 후보·보이는 숫자 항목을 적고, 그 스킬 명중 프레임 — `CombatModel`의 스킬 명중 계수 `SkillHitCount(i, k)`가 늘어난 프레임 — 에 `FreezeTime()`. F12 `ArmCommandTargetFreeze`와 같은 보조 `MonoBehaviour` 방식)·`IsSkillCaptureReady`·`PrimaryHitConfirmed`·`TauntProofCount`·`IsCapturedDamageNumberVisible`·`CapturedDamageNumberAtExpectedPoint`(G3-skill-use·cool 정의), `TimeScaleBeforeFreeze`, `VisibleMonsterHpBarCount`, `MonsterHpBarsAboveHeads`, `AreSkillButtonsInsideCards`(보이는 스킬 버튼의 화면 사각형이 그 카드 사각형 안이고 HP 막대·이름 글자 사각형과 겹치지 않음, 보이는 버튼이 0이면 거짓), `TapSkillButton(i, k)`(숨었거나 `!interactable`이면 예외), `BotSkillUseCount`.

## 수용 기준

판정 명령은 게임 기획서 머리의 `python3 -B ./tools/playable.py`, F13은 `--until G3`까지. 테스트는 `python3 -B ./tools/run_tests.py`(필터 `--filter Skill`, `--filter BasicAttack`, `--filter Aggro`).

화면 확인: 이 기능은 아래 카드에 스킬 버튼을 더한다. 노치 기기에서 가장자리 UI(카드·스킬 버튼)가 가려지지 않고, 9:19.5·9:21·3:4 화면(가로 게임이라 19.5:9·21:9·4:3)에서 판과 UI가 잘리거나 겹치지 않는다(AC11).

| 번호 | 기준 (확인할 수 있는 문장) | 확인 방법 | 확인 절차 |
|---|---|---|---|
| AC1 | 판정 경로 G1·G2까지 통과(앞 기능 조건 그대로) | 플레이 | `python3 -B ./tools/playable.py --until G3`의 `report.json`에서 G1·G2 pass |
| AC2 | 판정 경로 G3까지 통과(F13 조건): 고른 대원에게만 스킬 버튼이 뜨고, 버튼 탭으로 장검 스킬이 나가 쿨이 돌며, **근접 표적이 그 스킬 피해를 받고(`LastSkillHit`), 근접 표적에 탭 뒤에 생긴 피해 숫자가 정지 프레임에 보이고 그 몬스터 머리 기준 위치 규칙에 맞으며**(숫자와 장검 피격의 1:1 연결은 확인하지 않는다 — 디렉터 결정, fix-r002 D06), **누르기 전 적어 둔 도발 후보 중 도발 순간 기본 공격 사거리 밖·도발 반경 안이고 전사에게 묶여 있지 않던 대상이 하나 이상 그 스킬의 도발 기록에 있고 지금 전사에게 묶여 있으며**, 네 화면비에서 HP 막대와 붙잡은 피해 숫자의 자리가 맞고, 멈춘 시간이 원래 배속으로 돌아오고, 명령 없는 대원이 자기를 노리는 적을 맞받아치고, 명령 봇이 누른 스킬이 실제로 나가며, F12 단계가 모두 그대로 통과 | 플레이 | 같은 실행이 종료 코드 3(`partial_until: G3`), G3-cmd-select·G3-skill-ready·G3-skill-use(`PrimaryHitConfirmed && TauntProofCount > 0`)·G3-skill-cool(네 크기 `per_size` 포함)·G3-cmd-move-touch·G3-aggro·G3-bot과 F12의 G3 하위 단계·G3 모두 pass |
| AC3 | 발동 아이템의 직업 칸(A절): 같은 직업의 발동 아이템은 저절로 쏘지 않고 스킬 칸이 되며(가방 순서 앞 2개까지), 다른 직업의 발동 아이템은 쏘지 않고 기본·조건 효과와 파동만 남고, 지속 아이템은 v1 그대로다 | 자동 테스트 | `SkillSlotTests` — 전사가 장검(스킬)·단궁(능력치만)·반지(지속)를 든 판에서 30초 동안 장검·단궁 발동 수 0, 반지 효과 적용, 스킬 칸 = [장검]. 같은 직업 무기 3개면 스킬 칸 = 앞 2개, 셋째 발동 수 0. 다른 직업 칸의 파동은 지금 주기로 나감. 4케이스 |
| AC4 | 기본 공격 목표 규칙(B절 표): `Attack` 명령이면 그 대상만(사거리 밖·사라짐이면 그 걸음 안 쏨), 명령 없으면 **몬스터 목표 함수(`MonsterTargetRule.Pick`)가 이 대원을 고른** 적만 맞받아침(이 대원을 노리지 않는 더 가까운 적은 안 때림), `Guard`면 지키는 동료를 노리는 적도, 사제는 `Heal` 대상 → 없으면 HP 비율 최저 동료. 아직 아무도 때리지 않은 새 접촉 몬스터가 명령 없는 대원에게 다가오면, 몬스터가 처음 때리기 전에(사거리에 든 걸음부터) 대원이 먼저 때린다. 거리 = 사거리는 닿는다 | 자동 테스트 | `BasicAttackTests` — 명령 대상(사거리 안·밖·사라짐), 맞받아치기(나를 노리는 먼 적 vs 나를 안 노리는 가까운 적), **새 접촉 몬스터 선제 맞받아치기**(`AggroMember == −1`, 명령 `None` 전사·궁수 각 1 — `RunService.AdvanceFrame`으로 몬스터가 다가오게 하고 대원 기본 공격 첫 예약 걸음 ≤ 몬스터 첫 접촉 피해 걸음), 호위, 사제 회복 대상 둘, 사거리 경계(같음 = 맞음, 0.01 넘음 = 안 맞음) 10케이스 |
| AC5 | 기본 공격 시간 계산: 간격 = `interval ÷ (1 + Haste)`, 좌표가 바뀐 걸음(목적지에 닿는 걸음 포함)에는 시작하지 않고 좌표가 바뀌지 않은 다음 걸음에 준비된 공격이 한 번 나가며, 일시정지·정비 중 쿨이 줄지 않고, 30·60·144fps 프레임 시간으로 `RunService.AdvanceFrame`을 돌려도 발동 걸음과 피해 합이 같다 | 자동 테스트 | `BasicAttackTests` — 가속 0·0.5, **이동 명령의 마지막 좌표 변경 걸음 발동 0 → 다음 정지 걸음 발동 1**(쿨이 미리 0 아래인 상태에서), 일시정지 5초 전후 쿨 같음, 프레임률 3케이스 |
| AC6 | 스킬 상태(C-2 표): 준비 → 탭 → 다음 걸음 예약·쿨 시작, 쿨 중 탭 `Cooling`, 대기 중 다시 탭 `Queued`(한 번만 나감), 목표 없음 `NoTarget`(쿨 안 씀), 쓰러짐·이동 시작·웨이브 끝·새 판에서 대기 풀림(`Cancelled`), 일시정지 중 탭 `Paused`. 판 시작·부활에 쿨 0, 웨이브 열기에서 장착이 그대로인 대원은 쿨 유지. 같은 고정 걸음 수를 1배속·2배속으로 돌리면 남은 스킬 쿨·남은 시선 끌기 시간이 같고, 일시정지 중에는 둘 다 그대로다. 전투 단계·일시정지는 `RunModel`에서 읽는다 | 자동 테스트 | `SkillUseTests` — 표의 7행마다 1케이스 + 판 시작·부활·웨이브 열기 3케이스 + **배속 1·2에서 같은 걸음 수 뒤 `SkillCooldown`·`TauntSeconds` 같음 1케이스 + 일시정지 3초 전후 같음 1케이스** |
| AC7 | 스킬 값(C-1)과 스킬 결과 기록(D절 — 장검 스킬의 `LastSkillTaunt`에 둘레 3m 안 몬스터가 거리·`WasLockedToSource`와 함께 들고, 기본 공격 도발은 들지 않는다): 피해 = `GetPower × powerScale`(등급 배수 포함), 쿨 = `cooldown ÷ (1 + Haste)`, 세 갈래 화살은 갈래 +2, 관통 사격은 관통 +3·사거리 ×1.3, 화염 폭발 반경 ×1.6, 연쇄 번개 튀는 수 +3, 회전 베기는 둘레 전부, 도발 일격은 목표가 없어도 나가 둘레 3m 몬스터를 묶고, 큰 치유는 `Heal` 대상 우선, 축복의 향은 다친 동료가 없으면 `NoTarget`. 공격 스킬은 명령 대상이 사거리 밖이면 사거리 안 가장 가까운 적에게 쓴다 | 자동 테스트 | `SkillEffectTests` — 실제 아이템 데이터 8종 각 1케이스 + 등급 배수 1 + 명령 대상 사거리 밖 1 = 10케이스. `SkillRecordTests` — 장검 스킬: 근접 표적 1(사거리 안)·둘레 표적 2(1.5m — 묶여 있지 않음, 2.5m — 이미 전사에게 묶임)·반경 밖 1(3.5m)을 두고 쓰면 `LastSkillHit` = [근접 표적], `LastSkillTaunt` = 셋(근접·1.5m·2.5m, 거리 값과 `WasLockedToSource` 거짓·거짓·참), 반경 밖은 없음 1케이스 + 같은 판에서 전사 기본 공격만 명중한 걸음에는 `LastSkillTaunt`가 바뀌지 않음 1케이스 |
| AC8 | 같은 걸음 순서(B절 "한 걸음의 순서"): 대원 `order` 순, 대원 안에서 모션·명중 → 지속 → 스킬 예약 → 기본 공격 예약. **모션이 있는 대원**은 같은 걸음에 예약한 스킬과 기본 공격이 예약 때 상태로 목표를 고르고 명중 프레임에 스킬 → 기본 공격 순으로 실행된다. **모션이 없는 대원**은 스킬이 대상을 쓰러뜨리면 그 걸음 기본 공격이 다음 목표 규칙으로 간다. 한 대원의 스킬 두 칸 대기는 칸 번호 순으로 예약된다 | 자동 테스트 | `SkillUseTests` — 실제 캐릭터(브루노, 모션 있음)로 스킬·기본 공격 같은 걸음 예약 → 명중 걸음의 피해 기록 순서 = 스킬, 기본 공격 1케이스, 모션 없는 시험 캐릭터로 스킬 처치 → 같은 걸음 기본 공격이 다음 적 1케이스, 두 칸 대기 순서 1케이스 |
| AC9 | 어그로(D절 표): 처음엔 가장 가까운 대원, 대원 i가 때리면 i를 노림, 전사 기본 공격·스킬의 시선 끌기는 `tauntSeconds` 동안 다른 대원이 때려도 안 뺏기고, 잠금이 끝나면 다음에 때린 대원으로, 노리던 대원이 쓰러지면 가장 가까운 산 대원으로. 투사체·폭발·연쇄·파동도 쏜 대원으로 친다. 돌진 무리도 같은 목표 함수를 쓴다 | 자동 테스트 | `AggroTests` — 표 6행 각 1 + 투사체 소유자 1 + 파동 1 + 돌진 무리 1 + 잠금 경계(남은 0 = 풀림) 1 = 10케이스. `MonsterTargetRuleTests` — `Pick` 3케이스(없음·산 대원·쓰러진 대원) |
| AC10 | 스킬 버튼은 고른 대원 카드에서만 그 대원의 스킬 칸 수만큼 보이고, 쿨 채움·남은 초가 쿨과 같으며, 쓰러진 대원 버튼은 눌리지 않고, 판정과 사람이 같은 `onClick` 길이다(Presenter·서비스에 판정 분기 없음) | 에디터 + 플레이 | `SkillButtonPresenterTests` — 고름 −1·0·2, 쿨 절반이면 채움 0.5·글자 올림, 쓰러짐 `interactable == false` 4케이스. `rg -n -e PlayableProbe -e UNITY_EDITOR Assets/Game/02.Scripts/Features/Combat`의 종료 코드가 1(일치 없음)이면 통과 — 0은 실패, 2는 검사 오류(통과 아님). AC2의 G3-skill-use pass |
| AC11 | 노치 기기에서 가장자리 UI(카드·스킬 버튼)가 가려지지 않고, 16:9(1920×1080)·19.5:9(2340×1080)·21:9(2520×1080)·4:3(2048×1536)에서 스킬 버튼이 카드 안에 있고 HP 막대·이름과 겹치지 않으며 터치 영역이 44×44px 이상이다. 카드·HUD 부모는 `SafeArea` 그대로다 | 플레이 | 마감 실행(`--until G3`, `--one-size` 없이)의 G3-skill-cool `per_size` 조건 `AreSkillButtonsInsideCards` 네 크기 pass + 네 장 캡처를 열어 확인 + Device Simulator 노치 기기 1대에서 대원 카드 탭 → 스킬 버튼 탭 → 쿨 채움 캡처. `HudUiSceneTests.BottomHudMeetsArtContract`(44px 조건) 통과 |
| AC12 | 전투 피드백 옆 시점(E절): 몬스터 행동 5종 모두 HP 막대가 보이고(A7), 네 화면비에서 **실제로 보이는** HP 막대는 그 몬스터 지금 머리 위에, 피해 숫자는 피격 위치·나이·겹침 보정으로 계산한 기대 점에 있으며, 흔들림의 화면 이동 최댓값이 `amplitudePx × H ÷ 540`px(1080줄 4px, 1536줄 6px)다 | 자동 테스트 + 플레이 | `ShakeMathTests.ScreenPixelsScaleWithHeight`(540·1080·1536줄, 남은 시간 전부·절반·0) + `HitReactionScreenShakeTests`(원근 스냅샷으로 바꾼 월드 오프셋을 다시 투영하면 그 픽셀 ±0.5) + `FeedbackDataLoadTests`(5종) + G3-skill-cool의 `expect`(보이는 막대 수 > 0, 붙잡은 숫자 보임)와 `per_size`의 `MonsterHpBarsAboveHeads`·`CapturedDamageNumberAtExpectedPoint` 네 크기 pass와 캡처 확인 |
| AC13 | 기본 공격·스킬·어그로 데이터 검사가 통과하고 틀린 데이터 7종을 잡는다(`maxSkillSlots` 3 거부 포함) | 자동 테스트 | `python3 -B ./tools/check_data.py` exit 0, `python3 -B ./tools/check_data.py --self-test`가 `SELF-TEST: PASS`(데이터 스키마 절 7종 실패 확인) + `CombatDataLoadTests`(실제 캐릭터 4·아이템 32·규칙 파일이 스키마 값대로) |
| AC14 | 옛 자동 발동 길이 없다: `CombatService`에서 발동 칸을 쿨타임마다 저절로 쏘는 반복이 없고, 두 인자 `ApplyDamage`를 부르는 곳이 0이며, 몬스터 목표를 `FindNearestAlive`로 바로 고르는 곳이 `MonsterTargetRule` 밖에 없다. 컴파일 오류 0, 판정 실행 콘솔 오류 0 | 에디터 | `python3 -B ./tools/editor_ready.py`(컴파일 오류 0), `rg -n "FindNearestAlive" Assets/Game/02.Scripts/Features/Monster`가 `MonsterTargetRule.cs`에서만 일치, 판정 실행의 콘솔 오류 검사 |
| AC15 | "기대 변경 허용" 목록 밖의 기존 테스트는 기대값을 고치지 않고 통과한다. 목록의 테스트도 허용된 범위(트리거·준비)만 고친다. 고쳐야 할 것이 더 있으면 구현을 멈추고 디렉터에 올린다 | 자동 테스트 | `python3 -B ./tools/run_tests.py` 전체 1회(마감), 바뀐 테스트 파일이 목록·"시험 준비 코드" 안인지 diff로 대조 |
| AC16 | 역할 분담이 손에 느껴진다: 전사가 적을 붙잡는 동안 궁수·마법사가 맞지 않고 깎으며, 스킬을 누를 때를 고르는 것이 판단이 된다 | 사람 | 사용자가 Game 탭(또는 Simulator 노치 기기)에서 Play → 출발 → 전사를 적에게 붙이고 장검 스킬, 궁수·마법사로 공격 선, 사제 큰 치유를 써 본다(gdd 10절). 수치는 데이터 값만 바꾼다 |

### 기존 테스트

건드리는 흐름(발동 아이템 발동, 기본 공격 추가, 몬스터 목표 고르기, 피해 함수, 흔들림, HP 막대 데이터, 카드 HUD, F12 멈춤 거리)의 테스트를 `78e7d1ff`에서 다시 grep으로 전수 대조했다(검색어: `CombatService.Step(`·`StepCombat(`·`StepSeconds(`·`AdvanceFrame(`·`RunService.Step(`·`MonsterService.ApplyDamage(`·`SetupParty(`·`GetFireCount`·`FindNearestAlive`·`AlwaysShow`·`BehaviorService.Tick`·`TickMove(`·`new CombatService(`·`new CommandService(`·`CombatTestItems.Action(`). D01 반영 뒤 **명령 없는 대원도 자기에게 다가오는 몬스터를 저절로 때리므로**(기본 공격·사제 기본 회복), 몬스터·다친 대원이 대원 사거리 안에 있는 시험은 결과가 달라질 수 있다 — 아래 "준비만" 줄로 다룬다.

- 바뀌지 않음(마지막 기대를 읽고 새 흐름과 대조): `CombatStatTests` 7개(능력치·사거리·주기 계산 — 발동 없음), `CombatDamageTests` 4개·`PartyServiceTests`(대원이 받는 피해 `PartyService.ApplyDamage` — 바뀌지 않는 함수), `ShakeMathTests` 기존 2개(`GetOffset` 남김), `HudUiSceneTests`(기존 아이템 칸 줄 유지, 새 버튼은 44px 조건을 만족하게 만든다), `UiArtLayoutTests`(새 `Image`는 모두 HD2D UI 그림), `MonsterSpawnTests`의 생성만 보는 10개(`SameSeedSameSpawnSequence` 제외), `MonsterDataTests`, `CombatEffectTests`의 그림 시험(`LightningViewBoundariesRemainJoinedAfterPlacement`, `EveryActionAndPulseHasAnExistingSprite`, `PooledProjectile…`, `LegacySingleSprite…`, `P1_…`, `E1_…`), `ReviveTests.CanChangeEquipmentOnlyWhenAlive`·`ReviveIsRejectedInBattleAndForLivingMember`(부활 조건만), F12의 `CommandPickMathTests`·`CommandInputPresenterTests`·`CommandDataLoadTests`(입력·데이터만), `CommandServiceTests`의 `OverwriteAndHoldDestination`·`TravelHasSolePositionOwnership`·`ReturnAndNewRunResetSelectionAndCommands`·`AdvanceFrameArrivesOnSameFixedStep`(`Move`·이동·초기화 — 멈춤 거리를 쓰지 않음, 전투 결과를 보지 않음).

**시험 준비 코드 이행**(기대값 변경이 아니다 — 구현 단계가 고친다):
- `Tests/EditMode/TestRunContext.cs` — `CombatService` 생성자 새 인자(`ZoneTravelModel`·`RunModel`), `CommandService` 생성자 새 인자(`CharacterRepository`·`CombatRulesRepository`), 선택 인자 `disableBasicAttack`(그 맥락의 모든 대원 기본 공격을 끈다 — 시험 전용 `CombatService` 설정. 게임 코드에서 부르는 곳 없음), `SetupParty`가 아이템을 **그 아이템 직업의 대원**에게 줄 수 있는 보조(`SetupPartyByRole`). **스킬 시험의 전투 진입**: `RunModel`의 처음 단계는 `Lobby`(`RunModel.cs:7`)이고 `SetupParty`는 파티·전투 상태만 연다(`TestRunContext.cs:105-122`) — 그대로면 첫 `TryUseSkill`이 `NotBattle`로 거절된다. 그래서 `SetupParty`·`SetupPartyByRole` 끝에 `RunModel.SetPhase(RunPhase.Battle)`를 부른다(일시정지는 처음 거짓 그대로). `RunService.StartRun`을 쓰는 시험은 이미 `Battle`이라 그대로. **스킬 입력 보조 둘**: `UseSkill(int member, int k)` = `TryUseSkill`이 참이어야 하는 자리에만 쓴다(거짓이면 그 이유를 메시지로 시험 실패). **거절을 기대하는 자리**(`Cooling`·`Queued`·`MemberDown`·`NotBattle`·`Paused`)는 보조를 쓰지 않고 `CombatService.TryUseSkill(member, k, out var reason)`을 직접 불러 반환 거짓과 `reason`을 단언한다. 다음 걸음에 생기는 `NoTarget`·`Cancelled`는 칸의 `LastReject`를 단언한다.
- `Tests/EditMode/CombatTestItems.cs` — `Action(...)`에 `role`(기본 `"전사"` — 대부분 시험의 대원 0 브루노)과 `skill`(기본: `powerScale` 1, `cooldown` = 그 아이템 `interval`, 더하는 값 0 — v1 실행·주기와 같은 값). `Passive(...)`는 `role` `"공용"`.
- `Tests/EditMode/DQCharacterMotionTests.cs:138` — `new CombatService(...)` 새 인자.
- 두 인자 `MonsterService.ApplyDamage`를 바로 부르는 시험 세 곳 — `CombatEffectTests.cs:180`(`HitNotificationDoesNotConsumeDamageNumberRecords`), `CombatFeedbackRecordTests.cs:52`(`MonsterDamageLeavesOneRecordWithAmountAndPosition`), `:70`(`DownedMonsterIsIgnoredAndNotRecorded`) — `ApplyDamage(monster, x, -1, false)`(쏜 대원 없음 = 어그로 그대로, D절)로 바꾼다. 기록 기대 그대로.

기대 변경 허용(이 목록에 있는 것만 구현 단계가 기대값을 고칠 수 있다). "트리거만"은 발동을 일으키는 준비(저절로 기다림 → `UseSkill` 호출, 아이템을 같은 직업 대원에게, 기본 공격 끄기 `disableBasicAttack`)만 바꾸고 **맞은 적·피해·범위·순서 같은 결과 기대값은 그대로**라는 뜻이다. "준비만"은 `disableBasicAttack: true`만 더하고 다른 것은 바꾸지 않는다는 뜻이다(끈 테스트 이름을 보고에 적는다):

| 테스트 | 지금 기대(끝 상태·값) | 새 기대 | 이유(기획서 절) |
|---|---|---|---|
| `ItemActivationTests`의 `MeleeHitsOnlyWithinHalfAngle50AndRange`, `SweepHitsWithinHalfAngle90`, `ProjectilePierce0HitsOneAndPierce1HitsTwoAndRangeEnds`, `ExtraShot1FiresTwoAtPlusMinus006Rad`, `ExplosionHitsAllWithinRadius75Or105`, `ChainHits3Or5AndStopsBeyondHopRange`, `SingleHealPicksLowestRatioAndAreaHealsAllHurtInRange`, `ProjectileDoesNotFlyPastRange`, `SameDistancePicksFirstSpawned` | 시험 아이템이 첫 걸음에 저절로 발동해 그 결과(맞은 적·피해) | 트리거만: 시험 아이템을 그 대원 직업의 스킬(배수 1·더하는 값 0)로 두고 `UseSkill(0, 0)` 뒤 걸음, 기본 공격 끔. 결과 값 그대로 | A절(자동 발동 없음), C-1 공식(배수 1이면 v1 실행과 같음) |
| `ItemActivationTests.PulseOnActionItemKeepsItsOwnCooldown` | 발동 칸이 쏘고, 같은 칸의 파동은 제 주기로 | 발동 쪽은 `UseSkill`로 한 번, 파동 주기 기대 그대로, 기본 공격 끔 | A절(파동은 남음) |
| `ItemActivationTests.TwoItemsKeepOwnCooldowns` | 두 발동 칸이 각자 간격으로 반복 발동 | 두 스킬 칸(같은 직업 시험 아이템 `t_cd_1`·`t_cd_075`, 쿨 = 각자 `interval`)이 각자 쿨을 지킨다: 둘 다 `UseSkill`로 쓴 뒤, 쿨이 끝나기 전 직접 `TryUseSkill` → 거짓·`Cooling`, 쿨이 끝난 걸음 뒤 `UseSkill`이면 나감. 발동 수 기대는 `skill:<id>` 키의 "쓴 횟수"로 | C-2 |
| `ItemActivationTests.NoTargetKeepsCooldownReadyAndFiresOnFirstStepWithTarget` | 적이 없으면 쿨 0 아래 유지, 적이 들어온 첫 걸음에 발동 | 적이 없을 때 `UseSkill`(받아들여짐) → 다음 걸음 칸 `LastReject == NoTarget`·쿨 안 씀, 적이 들어온 뒤 `UseSkill` → 다음 걸음 발동 | C-2 `NoTarget` |
| `ItemActivationTests.DeadMemberDoesNotFire` | 쓰러진 대원 발동 수 0 | 쓰러진 대원에게 직접 `TryUseSkill` → 거짓·`MemberDown`, 기본 공격·스킬 발동 수 0 | C-2, B절 |
| `ItemActivationTests.StartItemsKillWithinFifteenSeconds` | 15초 안 처치 ≥ 1, 시작 아이템(`sword`·`shortbow`·`firestaff`) 발동 수 > 0 | 시작 직후엔 적이 없으므로(`MonsterSpawnService` 첫 생성 전) **첫 몬스터가 생긴 걸음까지 진행한 뒤** 대원 0~2에게 그 실제 몬스터로 `Attack` 명령(`CommandService.TrySetCommand`, `FindTarget`과 같은 Id·`PlacementVersion`)을 주고, 그 뒤 60초 안 처치 ≥ 1, 기본 공격 발동 수(`basic:bruno`+`basic:lena`+`basic:mira`) > 0. 이름은 그대로 둔다 | B절(목표 규칙·낮아진 피해). 시간 15 → 60은 적이 걸어오는 시간 + 기본 공격 피해 감소 |
| `CombatDeterminismTests.SameSeedSameResultAcrossFrameSplits` | 두 프레임 분할의 결과 같음 + `t_wand`·`firestaff` 발동 수 > 0 | 결과 같음 그대로. 발동 수 줄은 "기본 공격 발동 수 > 0"으로, 연쇄·폭발 실행이 들게 두 실행 모두 같은 고정 걸음 번호(게임 시간 2초·10초 걸음)에 `UseSkill`. `t_wand`는 `role` `"마법사"`로 미라에게 | A절, AC5 |
| `CombatEffectTests.ChainRecordsActualHopOrderAndStopsWithoutAnotherTarget` | 브루노가 든 `wand`가 저절로 발동해 연쇄 순서 기록 | 트리거만: `wand`를 같은 직업 대원(미라)에게 주고 `UseSkill`, 기본 공격 끔. 연쇄 순서·멈춤·`BurstEffectKind.Chain` 기대 그대로(명중 프레임 걸음 수는 미라의 모션으로 다시 센다) | A절 |
| `MemberAttackMotionTests.WeaponWaitsForHitFrame("sword", false)`·`("shortbow", true)` | 대원 0이 든 무기가 저절로 발동, 명중 프레임 전 피해 없음 → 명중 프레임에 피해 | 트리거만: `sword`는 브루노에게 주고 `UseSkill`. `("shortbow", true)` 사례는 실제 `shortbow`(스킬 `세 갈래 화살` — 갈래 +2라 투사체 3개)가 아니라 **갈래 보정(`extraShots`)이 없는 궁수 시험 스킬**(`CombatTestItems.Action("t_bow_plain", "projectile", …)`에 `role` `"궁수"`, `skill` 더하는 값 0)을 레나에게 주고 `UseSkill`. 기본 공격 끔. 명중 프레임·피해·**투사체 1개** 기대 그대로 | A절, 디렉터 결정 fix-r002 R02-02 |
| `MemberAttackMotionTests`의 `ShortCooldownAcceleratesWholeClipAndStopCancelsHit`, `DownedBeforeHitCancelsDamageAndReviveStartsFresh` | 대원 0(브루노)의 `sword` 칸 쿨로 모션 시작, 명중 전 쓰러짐 → 피해 없음·부활 뒤 새로 | 트리거만: `sword`(전사 — 브루노의 스킬 칸)를 `UseSkill`로 시작, 기본 공격 끔(모션 길이의 "가장 짧은 주기"에 기본 공격 간격이 끼지 않게). 모션 시간·명중 취소·부활 기대 그대로 | B절(모션·세 시점) |
| `MemberAttackMotionTests.SimultaneousWeaponsShareHitAndKeepOwnCooldowns`, `LaterWeaponJoinsPreparationButRestartsRecovery` | 브루노 한 명에 `sword`·`shortbow` 두 발동 칸 — 같은 걸음에 둘 다 예약(대기 목록 2, 칸마다 `RemainingCooldown == LastPeriod`, `GetFireCount(slot.Item.Id) == 1`), 명중에 공유 실행 / 둘째 칸 쿨 0.1 → 준비 중 합류(대기 2, `Elapsed` 0.1) → 명중 → 둘째 칸 다시 0 → 회복 중 새 준비로 다시 시작 | **장착 교체 + 트리거**: F13에서는 `shortbow`가 브루노(전사)의 다른 직업 무기라 스킬 칸이 생기지 않는다. 그래서 두 칸을 **같은 직업(전사)의 쿨이 다른 시험 스킬 둘**로 바꾼다 — `CombatTestItems.Action("t_motion_melee", "melee", 10f, 1.0f, 3f)`·`Action("t_motion_shot", "projectile", 10f, 0.7f, 8f)`(기본 `role` 전사, `skill` 쿨 = `interval`), 기본 공격 끔. 첫 시험: 같은 걸음에 `UseSkill(0, 0)`·`UseSkill(0, 1)` → 다음 걸음 대기 목록 2, 칸마다 `SkillCooldown ==` 그 칸 쿨, `GetFireCount("skill:" + 칸 아이템 id) == 1`, 명중에 공유 실행. 둘째 시험: `UseSkill(0, 0)` 걸음 → 대기 1, 0.1초 뒤 걸음에 `UseSkill(0, 1)` → 대기 2·`Elapsed` 0.1(준비 중 합류), 명중 → 둘째 칸 쿨을 0으로 둔 뒤 `UseSkill(0, 1)` → 회복 중 새 준비로 다시 시작(`IsPreparing`, `Elapsed` 0, 대기 1). **공유 명중, 준비 중 합류, 회복 중 재시작, 칸별 발동 횟수 기대는 그대로** — 바뀌는 것은 장착 아이템, 쿨을 만드는 방법(`RemainingCooldown` 대입 → `UseSkill` 시점), 발동 수 키(`skill:` 접두)뿐 | A절(같은 직업만 스킬 칸), C-2, B절 |
| `DQCharacterMotionTests.EveryAttackHasItsRenderedBatchOrSuppressionCause`, `RealCombatLargeStepPreservesHitBeforeSameStepNewAttack` | 실제 전투의 저절로 나는 공격마다 그림 묶음이 있음 | 공격원을 기본 공격(+첫 몬스터 생성 뒤 `Attack` 명령)과 `UseSkill`로. 묶음 대응 기대 그대로 | B절 |
| `CombatFeedbackRecordTests.WeaponDamageInCombatEqualsRecordedSum` | 무기 발동 피해 합 = 기록 합 | 기본 공격 + `UseSkill` 피해 합 = 기록 합 | B·C절 |
| `CombatWaveTests.NewRunStartsWithZeroCooldownsCountsAndFullHp` | (12행) `sword`+`shortbow` 발동 수 > 0 뒤 새 판에 0 | 발동 수 확인을 `basic:` 키 합으로(첫 몬스터 생성 뒤 `Attack` 명령). 새 판 0 그대로 + 스킬 쿨 0·대기 없음 | B절 키, C-2 |
| `CombatWaveTests.WaveOpenKeepsCooldownsOfUnchangedMembersOnly` | 장착이 같은 대원의 칸 쿨 유지 | 같은 기대를 스킬 쿨로(`UseSkill`로 쿨을 만든 뒤 웨이브 열기) | C-2 시계 |
| `CombatWaveTests.MaxHpDropClampsHpAndWaveOpenDoesNotHeal`, `ProjectilesClearedWhenWaveEnds` | HP 상한·웨이브 끝 투사체 비움 | 준비만. `ProjectilesClearedWhenWaveEnds`가 저절로 난 투사체에 기대면 `UseSkill`로 투사체를 만든다(트리거만) | B·C절 |
| `ReviveTests.DownedMemberSlotsDoNotTick`, `DownedMemberIsNotHealedNorShareProviderNorReceiver`, `ReviveInPrepRestoresHpShieldAndCooldownsRepeatedly` | 쓰러진 대원 `t_sword` 발동 0, `t_relic` 발동 0, 부활 뒤 칸 쿨 0 | 트리거만(`t_relic`은 `role` `"사제"`로 볼트에게) + 사제 기본 회복이 "다친 산 대원" 기대를 바꾸면 기본 공격 끔 + 부활 뒤 스킬 쿨·기본 공격 쿨 0 | C-2, B절 시계 |
| `PassiveEffectTests`의 5개(`Heal3HealsEvery3Seconds`, `ShareUsesFasterProviderAndSwitchesWhenProviderFalls`, `Shield20FillsEightSecondsAfterWaveStart`, `StartShield30AndShield20RefillsTo20NotCap`, `PulseHits10Every3SecondsWithinRadius100`) | 지속 효과·파동의 HP·보호막·피해 값 | 준비만(사제 기본 회복과 맞받아치기가 HP·피해 값을 바꾸지 않게) | B절 |
| `PlaceholderCombatTests`의 5개, `MonsterBehaviorTests`의 17개, `RunServiceTests`의 12개, `DQRenderBoundaryIntegrationTests.MainCameraHitAndPresenterLifecycleBoundaries`, `MonsterSpawnTests.SameSeedSameSpawnSequence`, `ZoneTravelServiceTests.FixedStepsAndFallenMemberArrivalMatchAcrossFrameRates` | v1 자동 발동이 켜진 채 몬스터 접근·접촉 피해·돌진·자폭·웨이브·승패·시간·생성 순서·이동 결과 | 준비만: 결과가 달라지면 `disableBasicAttack: true`(대원이 아무도 때리지 않으면 `AggroMember`가 −1로 남아 몬스터 목표가 v1 가장 가까운 대원과 같다). 결과 기대값 그대로 | A절·D절 |
| `MonsterHpBarRuleTests.StrongShowsAlwaysAndAttackLingers`(47행) | 실제 규칙의 `AlwaysShowBehaviors == ["armored"]` | 5종 전부 | E절 1(A7) |
| `FeedbackDataLoadTests.FeedbackRulesLoadWithSchemaStartValues`(27행) | `AlwaysShowBehaviors == ["armored"]` | 5종 전부 | E절 1 |
| `CombatDataLoadTests.ItemsMatchPlanTable`, `CharactersKeepF1ValuesAndHaveSpriteField`, `CombatRulesMatchSchemaTable` | 지금 칸 목록·값 | 기존 값 그대로 + 새 칸(`role`·`skill`·`basicAttack`·`tauntSeconds`·`maxSkillSlots`) 값 확인 추가 | 데이터 스키마 |
| (F12) `CommandServiceTests.StopAndZoneBoundary`, `ChaseMovingEnemyAcrossFrameRates`, `GuardFollowsToDataRadius` | 멈춤 거리 = 발동 아이템 최단 사거리 × `engageRatio`(`Guard`는 `guardMeters` — 그대로) | `Attack`·`Heal` 멈춤 거리 = 기본 공격 사거리 × `engageRatio`. 기대 좌표를 그 값으로 다시 계산. `Guard` 기대 그대로, 기본 공격 끔 | B절 끝 |
| (F12) `CommandServiceTests.TargetGone`, `AllyAndSelectedDeath`, `LastStepDeathThenReviveDoesNotRestoreCommand` | 끝난 이유·고르기·사망 정리 | 준비만(맞받아치기·기본 회복이 대상 소멸·사망 시점을 바꾸지 않게). 끝난 이유 기대 그대로 | B절 |
| (F12) `CommandCombatTests.AttackIgnoresCloserEnemy`, `OutOfRangeWaitsUntilEntry`, `SameStepLossDefersSecondMemberUntilNextStep`, `HealOnlyDesignatedInjuredAlly` | 명령 대상에게 시험 발동 아이템(`Sword` 근접, `Heal` 회복)이 저절로 쏨, 발동 수 키 = 아이템 id | 같은 규칙을 **기본 공격**으로: 시험 캐릭터의 기본 공격(근접·회복)을 시험 아이템 값으로 두고, 사거리 = 기본 공격 사거리, 발동 수 키 `basic:<캐릭터 id>`. `SameStepLossDefersSecondMemberUntilNextStep`의 "다음 걸음 `None` 뒤 가장 가까운 적" 기대는 "다음 걸음 `None` 뒤 맞받아치기 목표(나를 노리는 적)"로 — 시험이 둔 가까운 적이 그 대원을 노리게 배치 | B절 |

## L2 소비처·어셈블리 계약

| 파일·줄(기존/신규) | 현재 계약 | 변경 후 계약 | 소속 asmdef/모듈 | 허용 참조 → 호출할 로거·DI·서비스 | 경계에서 할 일·반례 |
|---|---|---|---|---|---|
| `Features/Combat/Service/CombatService.cs:140-194` `Step` | 대원마다 모션 진행 → 지속 → 발동 칸 전부 `StepAction` | 모션 진행 → 지속 → 스킬 대기 → 기본 공격. 발동 칸 자동 반복 없음 | Game | Combat → `CommandModel`·`ZoneTravelModel`·`RunModel`(읽기 — 전투 단계·일시정지는 `RunModel`. `RunService`는 받지 않는다: `RunService → CombatService` 방향이라 반대 참조는 순환), `MonsterService`(피해), `MonsterTargetRule`(맞받아치기 목표), `GameLogger` | 반례: 모션 있는 대원이 같은 걸음에 스킬·기본 공격 예약 → 명중 프레임에 스킬 → 기본 공격 순(AC8) |
| `CombatService.cs:376-439` `StepAction` | 칸 쿨·목표 고르기·모션 시작 | 목표 고르기는 `CombatTargetRule`, 쿨은 기본 공격·스킬 시계, 모션 시작·`PendingActionList` 그대로 | Game | 같음 | 반례: 걷는 걸음 기본 공격 안 시작, 쿨 0 아래 유지(AC5) |
| `CombatService.cs:369,566,582,633,658` 피해 | `ApplyDamage(monster, amount)` | `ApplyDamage(monster, amount, sourceMember, isTaunt)` | Game | Combat → Monster 서비스(지금 방향 그대로) | 반례: 잠금 중 다른 대원 피해 → 어그로 그대로(AC9) |
| `Features/Monster/Service/MonsterBehaviorService.cs:51`, `Behavior/ChargeBehavior.cs:134` | `FindNearestAlive` | `MonsterTargetRule.Pick` | Game | Monster → Party 모델·서비스(지금 방향) | 반례: 노리던 대원 쓰러짐 → 가장 가까운 산 대원 |
| `Features/Command/Service/CommandService.cs`(F12) 멈춤 거리 | 발동 아이템 최단 사거리 | 기본 공격 사거리, `HasMovedThisStep` 쓰기 | Game | Command → Party 데이터(`CharacterRepository`)·`CombatRulesData`(`rangeUnit`). `CombatService`를 받지 않는다 | 반례: 기본 공격 없는 시험 캐릭터 → `fallbackEngageMeters` |
| `Features/Feedback/Presenter/HitReactionPresenter.cs:72-87` | `ShakeMath.GetOffset`(px ÷ PPU m) → 리그 | 화면 px(H 비례) → `ViewRulesData.Frame`으로 월드 → 리그. 스냅샷 없으면 지금 그대로 | Game | Feedback → `ViewRulesData`(이미 Field 데이터, 읽기) | 반례: 1080·1536줄에서 다시 투영한 화면 이동 = 4·6px(AC12) |
| `Features/Combat/Presenter/SkillButtonPresenter.cs`(신규) | — | C-4·C-5 | Game | Presenter → `CombatModel`·`CommandModel`(읽기), `CombatService.TryUseSkill`, `UI_MemberStatusView`. Probe를 모른다 | 반례: 숨은 버튼 `TapSkillButton` → 예외 |
| `App/PlayableProbe.cs`(`#if UNITY_EDITOR`) | F12 진입점, `FreezeTime`이 부를 때마다 복원값 저장(1016행) | + 판정 경로 절 진입점, 봇 스킬(버튼이 보인 뒤 탭), `FreezeTime`은 `timeScale > 0`일 때만 저장 | Game | Probe → Presenter·모델 `Resolve`, 버튼 `onClick` | 반례: 서비스 직접 호출로 스킬을 쓰지 않는다(AC10 grep) |

## 작업 규모

`.ai/rules/work-levels.md` 대조: **L2**.
- 이미 있는 시스템의 상태·흐름이 바뀐다: 전투의 발동 주인(v1 아이템 자동 발동 → 캐릭터 기본 공격 + 버튼 스킬)과 몬스터 목표 고르기(가장 가까움 → 어그로)가 바뀐다. 피해 함수 계약(`ApplyDamage` 인자)이 Combat → Monster 경계를 지난다.
- 결과가 달라지는 계산이 넷 이상 묶인다(`test-before-claim.md` 기준): 스킬 상태 전이(C-2), 쿨타임·걷는 걸음·일시정지 시간 계산(B·C절), 목표 고르기·사거리 경계(B·C-3), 어그로 상태 전이와 잠금 시계(D절), 흔들림 화면 처리(E절). → **구현 전 `design-reviewer` 설계 검토가 필요하다**(디렉터가 받는다).
- 세이브 형식·렌더 파이프라인은 바뀌지 않는다. 새 도메인 폴더 없음.
- 기능을 나눌지: 피드백 맞춤(E절)은 독립이라 나눌 수 있지만 gdd F13 "포함하는 것"에 있어 한 기능으로 둔다(더하지도 빼지도 않는다 — feature-design 7-1). 구현 단계는 E절을 마지막에 따로 확인해도 된다.

## 열린 질문

사람이 정할 것(게임 기획서 13절과 같은 것):
1. **직업별 스킬 목록**(13절): C-1 표 8종은 디렉터 초안이다. 이름·효과·쿨타임을 바꾸려면 데이터 값만 바꾼다. 다른 직업이 직업 무기를 들었을 때 줄 능력치(지금 8종은 `baseEffect`가 비어 있어 효과 없음)도 같이 정해 주면 데이터에 넣는다.

디렉터가 고른 것(사용자 플레이 AC16 뒤 데이터나 다음 기능에서 바꿀 수 있다):
- 스킬 버튼은 고른 대원 카드에만, 대원당 2칸. 대상 지정 단계 없이 명령 대상 → 가장 가까운 적.
- 명령 없는 공격 대원은 자기를 노리는 적만 맞받아친다(A19를 "나를 노리는 적"으로 읽음). 사제의 기본 회복은 명령 없이도 다친 동료에게 나간다.
- 걷는 동안 기본 공격은 멈추고 스킬은 쓸 수 있다.
- 전사 시선 끌기 잠금 3초, 호위는 시선을 끌지 않는다.
- 기본 공격 피해는 v1 시작 무기보다 낮다. 몬스터 체력·수는 F14가 맞춘다.

## 설계 검토 반영 (r1)

구현 전 L2 설계 검토 `.director/evidence/20261130-f13-combat/reviews/f13-design-r001.md`(Codex, F12 구현 `d0b5492b` 기준, VERDICT FAIL — 필수 D01~D09, 후속 S01·S02). 디렉터가 모두 받아들였다(`.director/inbox/feedback-20261130-f13-combat-1.md`). 근거 줄은 `78e7d1ff` 코드로 다시 열어 확인했다. 머리말의 "F12 코드는 아직 없다" 전제도 실제 F12 이름으로 바꿨다(머리 "기준 코드").

| 지적 | 확인한 근거 | 고친 곳 |
|---|---|---|
| D01 첫 피격에 맞받아칠 수 없음 | `MonsterBehaviorService.cs:51`(목표 = 가장 가까운 산 대원), 새 몬스터 `AggroMember = −1` | B절 목표 규칙 표 `None` 줄(몬스터 목표 함수가 이 대원을 고른 적), D절 "목표 고르기는 한 함수"(부르는 곳에 전투 맞받아치기 추가), AC4(새 접촉 몬스터 선제 맞받아치기 케이스) |
| D02 예약·명중 순서 섞임 | `CombatService.cs` 145~185행(모션 진행 → 표시 → 지속 → 발동 칸), 416~438행(모션 없으면 즉시 실행, 있으면 대기 목록), F12 `CommandService.Step`의 `TargetGone` | B절 "세 시점"·"한 걸음의 순서"·모션 있는/없는 대원 차이·명령 대상 소멸 시점(F12 B절 58행과 같음), C-2 같은 프레임 순서, 클라 변경 `CombatService`, AC8(모션 있는 대원·없는 대원 두 케이스) |
| D03 네 화면비 뒤 시간 0 고정 | `PlayableProbe.cs:1016` `FreezeTime`이 부를 때마다 `_beforeFreeze` 저장, `tools/playable.py:383` `per_size.do` 크기마다 실행 | 판정 경로 "시간 멈춤은 한 번만 저장한다", G3-cmd-move-touch `expect`(`TimeScaleBeforeFreeze > 0` · 복원 확인), 클라 변경 Probe, L2 표 Probe 행 |
| D04 봇 카드 탭 직후 버튼 미표시 | `PlayableBot.GiveCommands`가 한 `Update` 안에서 연달아 호출, 버튼은 `LateTick` 갱신 | 판정 경로 "봇 스킬은 버튼이 그려진 뒤 누른다"(카드 탭 → 다음 `Update`에서 보이면 탭 → 고정 걸음 발동 수 증가로만 셈), G3-skill-ready(버튼이 보인 뒤 다음 단계) |
| D05 장검 둘레 도발이 빠져도 통과 | 전사 기본 공격 `taunt`가 같은 `TauntedMonsterCount`를 참으로 만듦 | G3-skill-ready(도발 후보: 둘레 3m 안·기본 공격 사거리 약 1.19m 밖·전사에게 안 묶임), G3-skill-use(`ArmTauntCheck`로 누르기 전 Id 기록 → 명중 프레임에 모두 묶였는지), 데이터 `tauntRadius` 설명, AC2 |
| D06 표시물 0개여도 참, 정상 숫자 실패 | `DamageNumberPresenter.cs:106,118`(피격 위치·나이·겹침 보정·상승), `feedback_rules.json` `risePx` 12 | 판정 경로 "화면 판정은 표시물이 있을 때만 참"(막대는 지금 머리, 숫자는 Presenter와 같은 기대 점), G3-skill-use 명중 프레임 멈춤(`ArmFreezeOnSkillHit`), G3-skill-cool `expect`·`per_size`, AC12 |
| D07 허용표로 기존 테스트 이행 불가 | `CombatEffectTests.cs:154,180`, `MemberAttackMotionTests.cs:73`, `CombatFeedbackRecordTests.cs:52,70`, `MonsterSpawnService`(판 시작 직후 적 없음), 전수 grep | "기존 테스트" 절 전부: 검색어 목록, 바뀌지 않음 목록, **시험 준비 코드 이행**(생성자 인자, `disableBasicAttack`, `UseSkill`, `SetupPartyByRole`, `CombatTestItems` 기본 `role`·`skill`, 두 인자 `ApplyDamage` 세 곳), 허용표 행 추가(`ChainRecords…`, `WeaponWaitsForHitFrame`, `PassiveEffectTests` 5, `CombatWaveTests` 2, F12 시험 이름 실제화), `StartItemsKill…`은 첫 생성 뒤 실제 적에게 명령. D절 `sourceMember == −1` |
| D08 `maxSkillSlots` 3이면 누를 수 없는 칸 | 카드 버튼 2칸 | A절(2만 허용), 데이터 스키마 `maxSkillSlots`, `check_data.py` 자체 시험 7종(3 거부), AC13 |
| D09 도착 걸음 기대가 규칙과 반대 | 도착 걸음도 좌표가 바뀌어 `HasMovedThisStep` 참 | B절 "걸을 때"(닿는 걸음도 안 쏨, 다음 정지 걸음에 한 번), 클라 변경 `CommandService`, AC5(마지막 좌표 변경 걸음 0 → 다음 정지 걸음 1) |
| S01 `TryUseSkill` 상태 출처 | `RunModel.Phase`·`IsPaused`(`RunModel.cs:21,31`), `RunService` 생성자가 `CombatService`를 받음 | C-2 시계 줄(읽는 곳), 클라 변경 `CombatService` 생성자, L2 표 `CombatService` 행, AC6 |
| S02 배속·일시정지 시계 | 배속은 고정 걸음 수만 바꿈(`RunService.AdvanceFrame`) | C-2 시계 줄, AC6(1·2배속 같은 걸음 수 → 같은 남은 쿨·도발 시간, 일시정지 유지) |

### 수정 확인 반영 (r2 — `f13-design-fix-r001`)

수정 확인 `.director/evidence/20261130-f13-combat/reviews/f13-design-fix-r001.md`(F12 최종 `1ae92393` 대조): D01·D02·D03·D04·D08·D09·S01·S02 닫힘(손대지 않음). 남은 D05·D06·D07-a·D07-b와 후속 S03을 고쳤다. 이 지적들의 수정은 두 번째라, 고친 뒤 **지적의 실패 시나리오를 기획서 문장으로 한 번씩 따라가** 막히는지 확인했다(아래 "따라가 본 결과").

| 지적 | 고친 곳 | 따라가 본 결과(실패 시나리오 → 기획서 문장) |
|---|---|---|
| fix-r001 D05 도발 증거가 사라져도 통과·정상 도발이 실패 | D절 "스킬 결과 기록"(`LastSkillTaunt` = 도발 순간 거리·`WasLockedToSource`, 기본 공격 도발은 안 듦), G3-skill-ready(도발 후보 = 근접 표적 제외·여유 0.3m/0.5m), G3-skill-use(`ArmSkillCapture`, `TauntProofCount` 정의 ①~⑤), AC2, AC7 `SkillRecordTests` | ① 적어 둔 후보가 명중 전에 모두 죽음 → 도발 기록에 없거나 ⑤ 살아 있음에서 빠짐 → `TauntProofCount == 0` → `expect`의 `> 0` 거짓 → **실패**(0 == 0 통과 없음 — 분모를 비교하지 않는다). ② 누른 뒤 한 후보가 3m 밖으로 나감 → 도발이 걸리지 않아 기록에 없음 → 셈에서 빠질 뿐 실패 원인이 아님, 다른 후보가 묶였으면 통과(정상 도발 실패 없음). ③ 장검 둘레 도발이 구현에서 빠짐 → 기록이 비어 `TauntProofCount == 0` → 실패. ④ 기본 공격 도발로만 묶임 → 기본 공격은 기록에 들지 않고, 들었더라도 ③ 도발 순간 거리 > 기본 공격 사거리 조건 → 실패. ⑤ 누르기 전 이미 전사에게 묶인 몬스터 → 후보에서 빠지고 기록에서도 `WasLockedToSource` 참 → 셈에서 빠짐. 막힘 확인 |
| fix-r001 D06 무피해 도발과 피해 숫자 캡처 충돌 | G3-skill-ready(근접 표적 `SkillPrimaryTargetId >= 0`과 도발 후보를 따로 확보), G3-skill-use(`IsSkillCaptureReady` = 근접 표적의 이번 피격에서 나온 **새** 숫자 항목, `PrimaryHitConfirmed` = `LastSkillHit`에 근접 표적), G3-skill-cool·`per_size`(`IsCapturedDamageNumberVisible`·`CapturedDamageNumberAtExpectedPoint`), "화면 판정은 표시물이 있을 때만 참", AC12 | ① 근접 목표 없이 장검이 둘레 도발만 함 → G3-skill-ready가 `SkillPrimaryTargetId >= 0`을 기다려 누르지 않음, 그래도 명중에 피해가 없으면 `LastSkillHit`에 근접 표적 없음 → `PrimaryHitConfirmed` 거짓 → 실패. ② 이전 숫자가 화면에 남아 있음 → 누르기 직전 보이던 항목을 적어 두고 그 밖의 새 항목만 인정 → 이전 숫자로 참이 되지 않음. ③ 정상 구현에서 숫자가 생기기 전에 판정 → `IsSkillCaptureReady`가 새 항목이 생길 때까지 기다리고(멈춘 뒤 `LateTick` 한 번), `Time.timeScale = 0`이라 나이가 늘지 않아 네 화면비 동안 남음 → 정상 구현 통과. ④ 숫자 자리는 머리와의 고정 차이가 아니라 그 항목의 기록·나이·겹침으로 계산한 기대 점과 비교 → 정상 상승·옆 비킴으로 실패하지 않음. 막힘 확인 |
| fix-r001 D07-a 시험 준비에서 첫 스킬 입력 `NotBattle` | "시험 준비 코드 이행" `TestRunContext`(`SetupParty`·`SetupPartyByRole` 끝에 `RunModel.SetPhase(RunPhase.Battle)`, `UseSkill`은 받아들여질 자리만, 거절 기대는 `TryUseSkill(..., out reason)` 직접 단언, 다음 걸음 거절은 `LastReject`), `CombatService` 클라 변경의 `TryUseSkill` 시그니처, 허용표 `TwoItemsKeepOwnCooldowns`·`NoTarget…`·`DeadMemberDoesNotFire` | ① `ItemActivationTests`가 `SetupParty` 뒤 첫 `UseSkill(0, 0)` → 이제 단계가 `Battle` → 받아들여짐. ② `Cooling` 기대 → 보조가 아니라 직접 호출이라 거짓·`Cooling`을 단언(보조의 "거절 즉시 실패"와 부딪히지 않음). ③ 쓰러진 대원 → 직접 호출 거짓·`MemberDown`. ④ `NoTarget`은 반환이 아니라 다음 걸음 `LastReject` → 받아들여진 `UseSkill` 뒤 걸음에서 단언. 막힘 확인 |
| fix-r001 D07-b 한 대원 두 칸 모션 시험 이행 불가 | 허용표 `MemberAttackMotionTests` 행을 둘로 나눔 — `SimultaneousWeapons…`·`LaterWeaponJoins…`는 같은 직업(전사) 쿨이 다른 시험 스킬 둘(`t_motion_melee` 1.0s·`t_motion_shot` 0.7s)로 장착 교체, 쿨은 `UseSkill` 시점으로, 발동 키 `skill:<id>` | ① 브루노에 `sword`·`shortbow` → `shortbow`는 다른 직업이라 스킬 칸 1개뿐 → 행이 그 장착을 쓰지 않고 같은 직업 시험 스킬 둘로 바꿈 → 스킬 칸 2개(`maxSkillSlots` 2와 같음). ② `GetFireCount(slot.Item.Id)` 키 불일치 → 행이 `skill:` 접두 키로 바꿈을 허용. ③ 공유 명중(대기 2 → 명중 후 0), 준비 중 합류(`Elapsed` 0.1), 회복 중 재시작(`IsPreparing`·`Elapsed` 0·대기 1), 칸별 발동 1회 기대는 "그대로"로 적어 바꿀 수 없음. 막힘 확인 |
| fix-r001 S03 F12 미완 전제 | 머리 "기준 코드"(`1ae92393` 기준, F12 구현은 끝남, 마감 수정으로 달라지면 실제 이름으로 읽음) | — |

### 디렉터 결정 반영 (r3 — `f13-design-fix-r002`)

수정 확인 `.director/evidence/20261130-f13-combat/reviews/f13-design-fix-r002.md`: D05·D07-a·D07-b 닫힘. 남은 것은 디렉터가 정했고 검토를 다시 받지 않는다(`.director/inbox/feedback-20261130-f13-combat-1-r2.md`). 다른 절은 손대지 않았다.

| 지적 | 디렉터 결정 | 고친 곳 |
|---|---|---|
| fix-r002 D06(두 번 고쳐도 남음 — 반복 상한) | 피해 숫자 조건 = "근접 표적에 **탭 뒤에 생긴** 피해 숫자가 정지 프레임에 보이고 그 몬스터 머리 기준 위치 규칙에 맞는다". 그 숫자가 장검 피격에서 나온 것인지는 판정하지 않고, 장검 명중은 `LastSkillHit`로 따로 본다. 피격 식별자를 표시 항목까지 넘기는 구조 변경은 하지 않는다. 확인하지 않는 것: 숫자와 장검 피격의 1:1 연결 | G3-skill-use `IsSkillCaptureReady`, "화면 판정은 표시물이 있을 때만 참"(확인하지 않는 것), AC2 |
| fix-r002 R02-01 | `LastSkillHit`는 근접 즉시 피해 스킬(장검·전투 도끼 등 `ResolveAction`에서 피해가 확정되는 스킬)만 기록한다. 투사체·폭발·연쇄 스킬과 회복 스킬은 발동 수·쿨로만 확인한다 | D절 "스킬 결과 기록" |
| fix-r002 R02-02 | `WeaponWaitsForHitFrame("shortbow", true)`는 갈래 보정이 없는 궁수 시험 스킬을 쓴다(투사체 1개 기대 유지) | 기대 변경 허용 표 `WeaponWaitsForHitFrame` 행 |

