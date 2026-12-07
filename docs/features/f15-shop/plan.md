# F15 영혼석·상점·아이템 레벨·영웅 레벨·저장 기획서

- 상태: 초안 r1 (2026-11-30, 디렉터 실행 20261130-f15-shop 1단계 시도 2 — 설계 검토 f15-design-r001 반영, 끝 절)
- 서버 필요: 아니오
- 관련 문서: 게임 기획서 `docs/game/gdd.md` v3 — F15(S5·S11·S16·S17·S18, C6, V3·V4·V5), 판정 단계 G3(배낭 옮기기 하위 단계)·G5(상점 부분)·G7(저장 부분 — G5 안에서 미리 확인), 가정 A11·A14·A15·A16·A17·A18·A22·A23·A24·A26·A28·A29·A30·A31. 앞 기능 `docs/features/f14-stage/plan.md`(승인, 구현 대기)·`f13-combat/plan.md`(구현 중). 참고 분석(읽기 전용, 비교만) `docs/research/백팩류-아이템-목록-2026-11-29.md`·`soulknight-BM-2026-11-29.md`
- 작업 규모: **L2** (세이브 형식이 새로 생기고, 가방 상태의 주인이 "한 판"에서 "계속 남는 진행"으로 바뀐다 — `.ai/rules/work-levels.md` "세이브 형식·상태 소유권 변경"). 결과가 달라지는 계산이 넷(상태 전이: 결과 → 상점 단계, 생성기: 진열 뽑기, 수치 규칙: 보상·값·경험치·레벨, 배치: 빈칸 찾기)이라 **구현 전 `design-reviewer` 설계 검토 필요**. 마감 리뷰: `spec-reviewer`·`validator-client`·`algorithm-tester`(진열 뽑기, 아이템·영웅 레벨 계산, 보상 정산, 빈칸 찾기, 저장 불러오기 복구)

## 목표

스테이지를 깨면 그 판에 모은 영혼석으로 무작위 진열 상점에서 아이템을 사고팔아 대원 배낭을 키우고, 중복은 아이템 레벨로, 스테이지 경험치는 영웅 레벨로 쌓인다. 이 모두가 기기에 저장돼 다음 출전과 앱을 다시 켠 뒤에도 남는다(기둥 P2 "강해지는 길은 모은 아이템으로 짜는 가방").

## 참고 분석 요약

- 백팩류 게임은 판 사이 상점에서 무작위 진열을 사서 칸 모양 배낭에 넣는 구조가 흔하다 (관찰, `docs/research/백팩류-아이템-목록-2026-11-29.md`). 우리는 진열 새로 고침이 없고(A17) 창고가 없다(E11)는 점이 다르다.
- 판 밖 재화로 성장하는 구조의 과금 연결은 이번 범위가 아니다 (추정, `docs/research/soulknight-BM-2026-11-29.md` — D8 "과금은 나중"). 수치는 모두 아래 우리 초안 값이며 참고 게임 수치를 옮기지 않았다.

## 적용안

### A. 상태의 주인 (확장 — 지금 가방 코드를 살린다)

| 상태 | 주인(쓰는 쪽) | 살아 있는 동안 |
|---|---|---|
| 영혼석 지갑, 영웅 레벨·경험치(대원별), 대원별 배낭(아이템 id·레벨·경험치·칸·회전), 다음 Uid, 깬 스테이지 목록(자리만 — F16이 채움) | **새 `ProgressModel`**(`ProgressService`만 쓴다) | 앱이 켜져 있는 동안 + 저장 파일 |
| 판 안 가방(지금 `BagModel`, API 그대로) | `BagService` | 출전(`StartRun`) ~ 로비로 갈 때. **출전 때 `ProgressModel`에서 만들고**, 결과에 들어갈 때·상점 조작마다 `ProgressModel`에 되쓴다 |
| 이번 판 영혼석·상점 보너스 칸 수 | `RunModel` 새 칸(`RunService`만 쓴다) | 한 판 |
| 진열(칸마다 아이템 id·등급·값·팔림), 고른 대원 탭, 고른 진열 칸·가방 아이템 | **새 `ShopModel`**(`ShopService`만 쓴다) | 상점에 들어갈 때 ~ 나갈 때. 저장하지 않는다 |

- 왜 이렇게: 지금 `BagModel`·`BagService`·`BagPresenter`(끌어 놓기, 미리보기, 장착 목록 맞추기)가 대원 번호로 동작하고 F13 전투가 이것을 읽는다. 이것을 그대로 두고, 판 밖에서 남는 값만 대원 **캐릭터 id 기준**의 `ProgressModel`에 둔다(F16에서 출전 대원이 바뀌어도 배낭이 그 캐릭터를 따라간다).
- 되쓰기(`BagService.WriteBack()` → `ProgressService.SetBags(...)`): 출전한 대원마다 `BagModel` 가방 목록을 그 캐릭터 id의 배낭으로 통째로 바꾼다. 출전하지 않은 캐릭터의 배낭은 건드리지 않는다.

### B. 흐름 (F14 단계 표에 더하는 것)

`RunPhase`에 **`Shop`** 을 더한다(F14: Lobby·Battle·Map·Prep·Result). `PlayableProbe.Screen`은 `"Shop"`.

| 지금 | 입력 | 다음 | 하는 일 |
|---|---|---|---|
| Battle·Map | 결과로 감(F14: 생존 0, 보스 구역 클리어, 포기) | Result | **정산**(C절)을 한 번 계산 → 저장 성공 때 반영(E절 "거래와 저장") |
| Result(승리) | "상점으로" | **Shop** | 진열 뽑기(D절) |
| Result(패배·포기) | "로비로"(같은 버튼 자리, 글자만 다름) | Lobby | 지금 `ReturnToLobby` |
| Shop | 구매·판매·대원 탭·탭으로 옮기기·가방 안 끌어 놓기 | Shop | 거래마다 저장 성공 = 완료, 실패 = 되돌림(E절 "거래와 저장") |
| Shop | "지도로"(F15 임시: 로비로) | Lobby | `ReturnToLobby`(Shop에서도 받는다). F16이 지도(V6)로 바꾼다 |

- 패배·포기 뒤에는 상점이 열리지 않는다. 근거: gdd S16·E9 "스테이지의 몬스터를 모두 물리치면 상점이 열린다". 패배 보상(절반)은 지갑에 들어가 다음 승리 상점에서 쓴다(열린 질문 1).
- `ReturnToLobby`는 Result(승패 무관)와 Shop에서 받는다. 다른 단계에서는 경고 로그 뒤 바꾸지 않는다(F14 방식). `OpenShop`은 Result + `Outcome == Win`에서만 받는다.
- 로비로 갈 때 지금처럼 `BagModel`을 비운다(`BagService.Clear`). 값은 이미 `ProgressModel`에 있다.
- 상점에서는 쓰러진 대원 장비 잠금(`PartyService.CanChangeEquipment`)을 쓰지 않는다 — A30 "스테이지가 끝나면 모두 돌아온다". 잠금은 판 안 정비(Prep)에서만.

### C. 영혼석과 정산 (S3·R3·A16·A26·A28)

- 몬스터가 죽는 걸음에 이번 판 영혼석 `RunModel.RunSoulStones`에 일반 몬스터는 `soulStonesPerKill`, 보스 몬스터(F14 C8 우두머리)는 **`soulStonesPerBossKill`만**(둘 중 하나) 더한다. 값은 그 스테이지의 상점 표(C6). 줍기 동작·새 그림은 없다(P2 "줍기 없음", 새 그림 0). 처치 수(`Kills`)를 세는 같은 자리에서 센다.
- 막다른 구역을 깨는 걸음(F14 ⑦)에 그 구역 `reward.soulStones`를 `RunSoulStones`에, `reward.shopBonusSlots`를 `RunModel.ShopBonusSlots`에 더한다(A26, 본길·보스 구역은 데이터가 0).
- 정산(결과로 들어가는 걸음에 한 번, `ProgressService.SettleRun`):
  - `runExp = Kills × expPerKill + (승리면 stage.exp, 아니면 0)`
  - 승리: `soulGain = RunSoulStones`, `expGain = runExp`
  - 패배·포기(A16·A28): `soulGain = RunSoulStones / 2`, `expGain = runExp / 2` (정수 나눗셈, 내림)
  - 지갑 += `soulGain`. 출전한 대원 **모두**(쓰러진 대원 포함 — A30) 영웅 경험치 += `expGain` → 영웅 레벨 계산(E절)
  - 결과 화면에 `soulGain`·`expGain`·이번에 레벨이 오른 대원을 넘긴다
- 깬 스테이지의 경험치 줄임(A15 뒷부분)은 깬 스테이지 목록을 쓰는 F16에서 한다(자리: `ProgressModel.ClearedStageIdList`는 F15에서 빈 목록으로 저장·불러오기만).

### D. 상점 진열 (S16·A11·A17·A26·A29)

- 칸 수 = `slotCount`(1-1: 6) + `RunModel.ShopBonusSlots`(막다른 구역 보너스). 화면 칸은 장면에 미리 만든 **최대 8칸**을 켜고 끈다(데이터 검사가 `slotCount` + 그 스테이지 막다른 구역 `shopBonusSlots` 합 ≤ 8을 막는다).
- 후보 = 모든 아이템 중 **파티가 전설(마지막 등급)로 가진 종류를 뺀 것**(A29), id 문자열 순(ordinal). 한 진열에 같은 종류는 한 번만.
- 난수: `shopSeed = unchecked(runSeed * 31 + 17)`, `new System.Random(shopSeed)` 하나로 아래 순서대로만 뽑는다(A11 — 같은 판 시드 = 같은 진열). `runSeed`는 F14가 `RunModel`에 두는 이번 판 시드.
  1. 직업 보장(A17): 출전 대원 순서대로, 그 대원 직업(`role`)과 같은 직업 후보 중 아직 진열에 없는 것에서 `rng.Next(n)`으로 하나. **그 직업에 진열 가능한 후보가 없으면(모두 전설로 가졌거나 이미 진열됨) 보장하지 않고 건너뛴다**(디렉터 결정 — A17과 A29가 부딪힐 때 A29가 이긴다). 건너뛸 때 `rng`를 부르지 않는다.
  2. 나머지 일반 칸: `slotCount`가 찰 때까지 진열에 없는 모든 후보(공용 포함)에서 `rng.Next(n)`. 후보가 떨어지면 칸 수가 줄어든다.
  3. 일반 칸 등급: 칸 순서대로 `gradeWeights`에서 가중 뽑기.
  4. 보너스 칸(있으면 하나씩): 진열에 없는 후보에서 아이템 → `bonusGradeWeights`에서 등급(희귀 이상 — A26).
  - 가중 뽑기: `r = rng.Next(가중치 합)`, 누적 합을 앞에서부터 더해 처음으로 `r < 누적`인 등급. 가중치 0인 등급은 나오지 않는다.
  - 진열 순서 = 1 → 2 → 4(보너스는 끝, 칸에 "보너스" 글자).
- 값: 칸의 구매값 = `buyPrices[칸 등급]`. 새로 고침(다시 뽑기)은 없다(A17).
- 진열은 저장하지 않는다. 상점에서 앱을 끄면 진열은 사라지고, 정산된 영혼석·레벨·가방은 남는다(열린 질문 2).

### E. 구매·판매·옮기기 (S5·S16·S17·A18·A22·A23·A24)

- 구매(`ShopService.TryBuy(slot, out reason)`), 확인 순서대로 하나라도 걸리면 아무것도 바꾸지 않고 이유를 돌려준다:
  1. 단계가 Shop이 아님 → `NotShop`, 이미 산 칸 → `Sold`
  2. 지갑 < 값 → `NotEnoughSoulStones`
  3. **파티가 그 종류를 이미 가졌으면**(어느 대원 가방이든, A18 "종류당 1개"·A23): 빈칸이 필요 없다. 가진 아이템 경험치 += `grades[칸 등급].dupExp` → 아이템 레벨 계산(아래). 결과 = `LevelUp`(오른 레벨 수 0 이상)
  4. 아니면 **지금 고른 대원 탭**의 가방에서 빈 자리 찾기(`BagSlotFinder.FindFirst(bag, excludeUid, shape, …)`): 회전 0 → 1 → 2 → 3, 각 회전에서 y 0 → 3, x 0 → 3 순으로 `BagRules.Fits(bag, excludeUid, item.Shape, rotation, x, y, …)`가 참인 첫 자리. **새 아이템은 아직 Uid가 없으므로 아이템 데이터의 `shape`로 찾고 `excludeUid = 0`**(Uid는 1 이상이라 어떤 아이템도 빼지 않는다 — G절 Uid 규칙). 모델에 Uid가 있어야 하는 지금 `BagService.CanPlace`는 새 아이템에 쓰지 않는다(쓰면 빈 가방에서도 `NoSpace`). 없으면 `NoSpace`(A24 — 먼저 팔거나 옮겨야 산다). 있으면 등급 = 칸 등급, 경험치 0으로 그 가방 끝에 넣고 장착 목록 맞추기(지금 F5 A2 규칙). Uid는 자리를 찾은 **뒤** 발급한다. 결과 = `NewItem`
  5. 지갑 −= 값, 칸 팔림. 저장과 함께 하는 순서는 아래 "거래와 저장".
- 아이템 레벨(S17·A18): 레벨 = 지금 등급 번호(0 일반 … 4 전설). 경험치 더한 뒤 `while (등급 < 4 && exp >= grades[등급].expToNext) { exp -= expToNext; 등급++; }`, 전설이 되면 `exp = 0`(남는 경험치 버림). 진열 등급이 가진 등급보다 높아도 경험치만 받는다(gdd S17 "중복은 뽑힌 등급만큼 경험치"). 등급이 오르면 전투 배수(`GradeData.Mult`, F13 그대로)가 다음 판부터 오른다.
- 판매(`TrySell(uid)`): 상점에서 고른 대원 가방의 아이템. 지갑 += `floor(buyPrices[아이템 등급] × sellRatio)`(A22 — 지금 스테이지 상점 표의 값), 그 아이템을 빼고 장착 목록 맞추기. 가방이 비어도 된다(D1 기본 공격). 저장은 아래 "거래와 저장".
- 옮기기(A14·A24): 상점 가방의 아이템을 **다른 대원 탭에 끌어 놓으면** 그 대원 가방에서 구매와 같은 순서(`BagSlotFinder`, `excludeUid` = 옮기는 아이템 Uid — 받는 가방에는 없으므로 결과는 같다)로 빈 자리를 찾아 옮긴다(없으면 `NoSpace`, 그대로). 저장은 아래 "거래와 저장". 같은 가방 안 끌어 놓기는 지금 `BagService.Drop` 규칙(밖·겹침 거부). Prep와 Shop 두 단계에서 받는다.
- **거래와 저장(데이터 손실 방지 — 기본안: 저장 성공 = 거래 완료)**: 구매·판매·옮기기·정산은 모두 같은 순서다.
  1. 확인(위 거절 이유)을 모두 먼저 한다.
  2. 바뀐 뒤의 상태를 **복사본**에 만든다(`BagModel.CreateCopy()` + `ProgressModel` 스냅숏 + 진열 칸 팔림). 살아 있는 모델은 아직 그대로다.
  3. 복사본에서 `SaveData`를 만들어 `SaveService.TrySave`.
  4. 저장 성공 → 복사본을 살아 있는 모델에 반영(BagModel 교체·장착 목록 맞추기·지갑·칸 팔림), `Version` +1. 결과 = 성공.
  5. 저장 실패 → 복사본을 버린다. 지갑·가방·진열·디스크 모두 거래 전 그대로, 결과 = `SaveFailed`(글자 `저장하지 못했습니다`). 같은 버튼을 다시 누르면 처음부터 다시 한다(한 번만 반영).
  - 정산(C절)은 결과 진입 걸음에 한 번 계산해 `RunModel`의 **미결 정산**(soulGain·expGain·레벨 결과가 든 진행 스냅숏)으로 둔다(다시 계산하지 않는다 — `IsSettlementComputed`). 저장 성공 때만 `ProgressModel`에 반영하고 미결을 비운다. 실패하면 결과 화면에 `저장하지 못했습니다`와 `다시 저장` 버튼이 보이고, `상점으로`·`로비로`는 저장이 성공할 때까지 누를 수 없다. `다시 저장`은 같은 미결 스냅숏을 다시 저장한다(보상은 한 번만 들어간다).
  - **기존 파일을 다시 읽게 된 경우(G절 접근 실패 뒤 저장 시도에서 다시 읽기 성공)**: 그 전 미결 스냅숏·거래 복사본은 임시 새 진행 위에서 만든 것이므로 **버리고 그 쓰기를 끝낸다**(파일에 쓰지 않는다). `ProgressModel`은 다시 읽은 파일 값으로 바꾸고 결과 = `ReloadedExisting`. 결과 화면이면 `저장된 진행을 다시 불러왔습니다 — 이번 판 보상은 받지 못했습니다`를 보이고 버튼은 `로비로`만(상점은 열지 않는다 — 판 안 `BagModel`이 임시 진행에서 만든 것이므로). 로비로 가면 `BagModel`을 비우고 다음 출전은 다시 읽은 배낭으로 만든다.
- 판 안 정비(V3, Prep): 지금처럼 4명 가방을 함께 보이고 대원끼리 끌어 옮긴다(이미 됨). 보관함이 없어지므로 가방 밖에 놓으면 **취소**(원래 자리).

### F. 영웅 레벨 (S18·R4)

- 레벨 1에서 시작. 경험치 더한 뒤 `while (level < maxLevel && exp >= expToNext[level − 1]) { exp -= …; level++; }`, `maxLevel`이면 `exp = 0`.
- 기본 능력치(레벨 L): `hp + levelUp.hp × (L − 1)`, `atk + levelUp.atk × (L − 1)`, `def + levelUp.def × (L − 1)` — 순수 함수 `HeroStatMath.Resolve(CharacterData, level)`. 방어 상한은 지금 `DefCap` 그대로 뒤에 적용.
- 기본 능력치를 읽는 곳 셋을 이 값으로 바꾼다: `Features/Combat/Utils/BasicAttackMath.cs:9`(`character.Atk`), `Features/Combat/Service/EquipmentStatService.cs:36·38·105`(`Def`·`Hp`·`Atk`), `Features/Party/Service/PartyService.cs:58`(`data.Hp`·`data.Def`), 로비 카드 `Features/Party/View/UI_LobbyView.cs:47`. 대원의 레벨은 `PartyMember.Level`(출전 때 `ProgressModel`에서 넣는다)로 읽는다. 레벨이 오른 값은 다음 출전부터 쓴다.
- 로비 카드 이름 글자 = `브루노 Lv 2`(V1 나머지는 F16).

### G. 저장 (S11)

- 위치: `Application.persistentDataPath/save/progress.json`, `JsonUtility`, 형식 버전 `version: 1`. 쓰기(`TrySave`)는 같은 폴더 `progress.json.tmp`에 다 쓴 뒤 바꿔 넣는다(`File.Replace`, 원본이 없으면 `File.Move`). 어느 단계든 예외면 tmp를 지우고 원본은 그대로, 거짓을 돌려준다(E절 "거래와 저장"). 파일 입출력은 작은 인터페이스(`ISaveFileSystem`) 뒤에 두어 테스트가 바꿔 넣기 실패를 만들 수 있게 한다.
- 저장 때: 정산(결과 진입, 실패면 `다시 저장`), 상점의 구매·판매·옮기기·가방 안 놓기마다(성공해야 거래가 반영된다). 판 안(전투·맵·정비) 중간에는 저장하지 않는다 — 판 도중 앱을 끄면 그 판의 정비 이동과 보상은 없다(판 안 상태는 저장하지 않는다 — F14 A27 표와 같음).
- 불러오기: 장면 시작 때 한 번(`ProgressService.Load`, 로비를 그리기 전).
  - 파일 없음 → 새 진행: 지갑 0, 모두 레벨 1·경험치 0, 캐릭터마다 시작 아이템(`startItem`) 하나를 시작 칸부터 (y, x) 순 첫 자리에 회전 0·일반 등급으로(지금 `BagService.ResetRun` 규칙), 다음 Uid = 1 + 놓은 수.
  - **접근 실패**(파일은 있는데 `IOException`·`UnauthorizedAccessException`으로 못 읽음) → 에러 로그, 파일을 옮기거나 바꾸지 않는다. 이번 실행은 새 진행 값으로 돌되 `SaveService.CanSave = false`: 저장 시도는 먼저 다시 읽기를 한 번 해 보고, 그래도 못 읽으면 `SaveFailed`(남아 있는 사람 파일을 덮어쓰지 않는다). 다시 읽기가 되면 그 값을 불러오고 저장을 열되, **그 저장 시도는 쓰지 않고 끝낸다**(E절 "기존 파일을 다시 읽게 된 경우" — 미결 스냅숏 폐기).
  - **해석 불가**(JSON이 깨짐, `version` ≠ 1) → 경고 로그, 원본을 `progress.bad-<yyyyMMdd-HHmmss>.json`으로 옮기고(같은 이름이 있으면 `-1`, `-2`…를 붙여 **기존 백업을 덮어쓰지 않는다**) 새 진행.
  - 남은 `progress.json.tmp`(앞 저장이 바꿔 넣기 전에 꺼짐)는 읽지 않고 지운다.
  - 항목 검사·복구(경고 로그 한 줄씩, 나머지는 살린다): 없는 캐릭터 id 줄 버림, 저장에 없는 캐릭터는 새 진행 값, 없는 아이템 id 버림, 파티 안 같은 종류 두 번째부터 버림, 가방 밖·겹침이면 그 아이템 버림(앞에서부터 놓으며 확인), 등급은 0~4로, 아이템 경험치·지갑은 0 이상으로, 레벨은 1~`maxLevel`로, Uid: **모든 대원 배낭에 걸쳐 1 이상·서로 다름**을 보장한다 — 0 이하이거나 앞(캐릭터 순서 → 배낭 순서)에서 이미 쓴 Uid면 그 아이템을 버리지 않고 새 Uid를 준다. 새 Uid는 `nextUid = max(저장 값, 살아남은 가장 큰 Uid + 1)`에서 차례로 발급한다.
  - 불러온 직후 상태 = 저장한 직후 상태(복구가 일어나지 않는 정상 파일에서). AC로 확인한다.
- 판정·테스트의 저장 자리(playable-check "판정이 쓰는 저장 자리"): **첫 파일 접근(장면 시작 `Load`) 전에** 저장 폴더가 정해져 있어야 한다. Play에 들어간 뒤 진입점으로 바꾸면 첫 `Load`가 이미 사람 파일을 읽고(해석 불가면 이름까지 바꾼다) 늦는다.
  - EditMode 테스트: `SaveService`를 임시 폴더(`Path.GetTempPath()` 아래 테스트마다 새 폴더) 또는 `ISaveFileSystem` 가짜로 만든다.
  - 판정 실행기: `tools/playable.py`가 **Play에 들어가기 전에** 비운 임시 폴더를 만들고 `UnityEditor.SessionState.SetString("Playable.SaveDir", <폴더>)`를 보낸다(`SessionState`는 Play 진입의 도메인 다시 읽기를 넘어 남고, 에디터를 끄면 사라진다). 실행이 성공·실패·중단(예외, Ctrl-C) 어느 쪽으로 끝나도 `finally`에서 `SessionState.EraseString("Playable.SaveDir")`를 보내고 임시 폴더를 지운다. 실행 시작 때도 남은 값을 먼저 지운다. **모든 경로 파일에 기본으로 적용**한다(F14 측정 경로 `f14-balance.json`, 옛 `f1`·`f3`·`f4`·`f6`·`hd2d-*` 경로 포함 — 결과 화면에 가면 정산 저장을 하므로). 경로 칸으로 끌 수 없다.
  - 게임 쪽: `SaveService`가 폴더를 정할 때 `#if UNITY_EDITOR`에서 `SessionState.GetString("Playable.SaveDir", "")`가 비어 있지 않으면 그 폴더를 쓰고 경고 로그 `[SaveService] save override: <폴더>`를 남긴다(사람이 남은 덮어쓰기를 알아챌 수 있게). 빌드에는 이 분기가 없다. 게임은 판정을 모른다 — 폴더 값을 읽을 뿐이다. `SaveService.FirstAccessDirectory`(처음 파일에 닿은 폴더, 읽기 전용)를 둔다.
  - 그래서 `PlayableSaveOverride`(정적 값)와 판정 단계 `G1-save`는 두지 않는다.

### H. 화면

- 결과(V4, F14 `UI_ResultView`): `영혼석 —`·`경험치 —` 자리에 `영혼석 +N`·`경험치 +N`. 새 줄 `레벨 업 브루노·레나`(오른 대원이 없으면 숨김). 버튼 글자: 승리 `상점으로`(→ Shop), 패배·포기 `로비로`(→ Lobby).
- 상점(V5, 새 `UI_ShopView`): 위 왼쪽 가진 영혼석 `영혼석 N`. 왼쪽 진열 카드 최대 8장(아이콘·이름·등급 색·값, 팔리면 `구매함` + 누를 수 없음, 보너스 칸은 `보너스`). 오른쪽 대원 탭 4개(`브루노 Lv 2`, 이번 정산에 오른 대원은 `▲`), 고른 대원의 4×4 가방(지금 `UI_BagView` 재사용). 아래 아이템 설명(지금 `UI_ItemInfoView` 재사용 — 진열 칸이면 `새 아이템` 또는 `레벨 업 일반 → 고급` / `경험치 1/2 → 2/2`처럼 산 뒤 결과, 가방 아이템이면 레벨·경험치·판매값). 버튼 `구매`(진열 칸을 골랐을 때만, 거절되면 이유 글자 `영혼석이 모자랍니다`·`빈칸이 없습니다`), `판매`(가방 아이템을 골랐을 때만), `지도로`(F15: 로비로).
- 고르기는 하나만: 진열 칸을 고르면 가방 고르기가 풀리고 반대도 같다. 탭을 바꾸면 가방 고르기가 풀린다.
- 그림은 기존 HD-2D UI 그림(판넬·버튼·글자·등급 색·아이템 아이콘)만 쓴다 — 새 그림 0. 가장자리 UI는 안전 영역 판넬 기준(`screen-layout.md`).
- 정비(V3): 보관함 판넬(`UI_StashView`)을 지우고 가방·설명·버튼을 그 자리로 넓힌다.

### I. 옛 코드 정리 (A31 — 바꾸면서 지우기)

| 지우는 것 | 이유 |
|---|---|
| 보관함: `BagModel` 보관함 목록·`AddToStash`·`LastGrantedUidList`, `BagService.Unequip`·`TryUnequip`·`AddLoot`, `BagTarget`의 보관함 종류, `UI_StashView`·`UI_StashItemView`, `BagPresenter`·`BagPreviewService`·`BagPointerUtils`의 보관함 처리, `BagFailReason.InStash` | E11 창고 없음 |
| 합성: `BagService.Merge`·`TryMerge`, `BagRules.CanMerge`, 놓기의 "합성 칸이면 합성", `BagFailReason.CannotMerge` | S5 "합성은 없앤다(S17로 대체)" |
| `ItemData.lootWeight`(F14가 "F15가 정한다"로 남김), `check_data.py`의 `lootWeight` 검사 | 전리품 없음(D3·E9). 진열은 가중치 없이 고르게 뽑는다 |
| `PlayableProbe`의 `StashCount`·`PlaceFirstStashItem`·`MergeFirstPair`·`HasMergePair`·`GetMergeTarget`·`FindMergePair` | 보관함·합성 없음 |
| `BagService.ResetRun`의 "장착 목록에서 가방 만들기" | 출전 가방은 `ProgressModel`에서 만든다(A절) |
| 판정 경로 `tools/playable/f5-bag-flows.json`(파일째) | v1 웨이브 끝 전리품·보관함·합성 흐름(`StashCount`·`PlaceFirstStashItem`·`MergeFirstPair`). 새 길은 G3-prep-move·G5-shop/buy/sell |

F14가 지우는 것(`Loot/`, `AutoEquipPlanner`, 부활)은 F14 몫이다. F15 구현은 F14가 합쳐진 뒤 시작하고, 남아 있으면 F14 표대로 지운다.

## 데이터 스키마

| 위치 | 이름 | 필드 | 타입 | 키/기본값 | 쓰는 쪽 → 읽는 쪽 |
|---|---|---|---|---|---|
| 데이터 | `Data/Shop/<id>.json` 상점 진열 표(C6, 새) | `id` | string | 파일 이름과 같다(`shop_1_1`) | 기획 → `ShopRulesRepository` |
| 〃 | 〃 | `slotCount` | int | 1-1: 6. 4 ≤ 값, 값 + 그 표를 쓰는 스테이지의 `shopBonusSlots` 합 ≤ 8 | → 진열 뽑기 |
| 〃 | 〃 | `gradeWeights` | int[5] | 1-1: `[70, 25, 5, 0, 0]`. 전설(마지막) = 0(A29), 합 > 0 | → 진열 등급 |
| 〃 | 〃 | `bonusGradeWeights` | int[5] | 1-1: `[0, 0, 80, 20, 0]`. 일반·고급·전설 = 0(A26 희귀 이상), 합 > 0 | → 보너스 칸 등급 |
| 〃 | 〃 | `buyPrices` | int[5] | 1-1: `[30, 60, 120, 240, 480]`. 모두 > 0, 뒤 등급일수록 같거나 큼(전설 값은 전설 아이템 판매값에만 쓰인다) | → 구매·판매 |
| 〃 | 〃 | `sellRatio` | float | 0.5(A22). (0, 1] | → 판매 |
| 〃 | 〃 | `soulStonesPerKill` / `soulStonesPerBossKill` | int | 2 / 20. ≥ 0 | → C절 처치 |
| 데이터 | `Data/Stage/<id>.json`(F14 형식의 칸 값만) | `shopTable` | string | `""` → `shop_1_1`(1-1과 시험판 `stage_1_1_trial` 둘 다). 있는 표를 가리켜야 한다 | 기획 → 상점·정산 |
| 〃 | 〃 | `exp` | int | `0` → 1-1·시험판 `40`. > 0 | → 정산 `runExp` |
| 데이터 | `Data/Progress/hero_levels.json`(새) | `maxLevel` | int | 20 | 기획 → `HeroLevelRepository` |
| 〃 | 〃 | `expToNext` | int[] | 길이 = `maxLevel − 1`, 모두 > 0. 초안 `60 + 30 × (L − 1)`(L = 1…19: 60, 90, …, 600) | → F절 |
| 〃 | 〃 | `expPerKill` | int | 1. ≥ 0 | → 정산 |
| 데이터 | `Data/Character/<id>.json`(칸 더함) | `levelUp` | `{hp:int, atk:float, def:float}` | 모두 ≥ 0. 초안: bruno `{40, 0.04, 0.01}`, lena `{11, 0.06, 0}`, mira `{14, 0.05, 0.005}`, bolt `{12, 0.055, 0.005}`(레벨당 HP 약 10%, 공격 배수 약 5%) | → `HeroStatMath` |
| 데이터 | `Data/Grade/grades.json`(칸 더함) | `dupExp` | int | `[1, 2, 4, 8, 16]`(일반…전설 순, 중복으로 산 진열 등급의 경험치). 0~3번 > 0 | → E절 |
| 〃 | 〃 | `expToNext` | int | `[2, 4, 8, 16, 0]`. 0~3번 > 0, 마지막 = 0 | → E절 |
| 데이터 | `Data/Item/<id>.json` | `lootWeight` | — | 칸 지움(어느 파일에도 값이 없어 데이터 파일은 그대로) | — |
| 세이브 | `save/progress.json`(새) | `version` | int | 1 | `SaveService` ↔ `ProgressService` |
| 〃 | 〃 | `soulStones` | int | 0, ≥ 0 | 〃 |
| 〃 | 〃 | `nextUid` | int | 1 | 〃 |
| 〃 | 〃 | `heroes[]` | `{characterId:string, level:int, exp:int, items:[{uid:int, itemId:string, grade:int, exp:int, rotation:int, x:int, y:int}]}` | 캐릭터 id가 키. `items` 순서 = 가방 목록 순서 = 장착 순서(F5 A2) | 〃 |
| 〃 | 〃 | `clearedStageIdList` | string[] | 빈 목록(F16이 채운다. F15는 읽은 그대로 다시 쓴다) | 〃 |
| 판 안 | `BagItem`(칸 더함) | `Exp` | int | 0 | `BagService`·`ShopService` → 되쓰기 |
| 판 안 | `RunModel`(칸 더함) | `RunSoulStones`, `ShopBonusSlots` | int (R3 읽기 전용 노출) | 출전 때 0 | `RunService` → 결과·상점 |

- 1-1 수치 계산(가정, 초안): 처치 41마리(F14 1-1 표 합) = 일반 40 + 우두머리 1. 영혼석 = 40 × 2 + 1 × 20 = **100**(우두머리는 `soulStonesPerBossKill`만 받고 일반 값을 더 받지 않는다), 경험치 = 41 × 1 + 40 = **81**. 첫 승리로 일반 3개(90) 또는 고급 1 + 일반 1, 영웅 레벨 1 → 2(60). 패배는 그 절반(그 판 처치만큼). AC17이 데이터로 이 계산을 다시 한다. 값은 사용자 결정 대기(gdd 13절)라 데이터만 바꾼다.
- 데이터 검사 `tools/check_data.py`: 위 칸의 형식·범위, 스테이지 `shopTable` 참조(빈 값 금지 — 지금의 "`shopTable == ""`·`exp == 0`" 검사를 바꾼다), `slotCount` + 막다른 구역 보너스 합 ≤ 8, 직업 보장이 되도록 출전 직업마다 그 직업 아이템이 1개 이상, 등급 `dupExp`·`expToNext`, `hero_levels` 길이, `levelUp`. 실패하면 exit 0이 아니다.

## 클라 변경

새 파일(모두 `Assets/Game/02.Scripts/`):
- `Features/Progress/Model/ProgressModel.cs` — 지갑(`ReadOnlyReactiveProperty<int> SoulStones`), 캐릭터별 레벨·경험치·배낭 목록, 다음 Uid, 깬 스테이지 목록. 쓰는 쪽 `ProgressService`뿐
- `Features/Progress/Service/ProgressService.cs` — `Load`, `SettleRun`, `SetBags`(되쓰기 받기), `SpendSoulStones`/`AddSoulStones`(상점), 영웅 레벨 계산 호출, 저장 호출
- `Features/Progress/Service/SaveService.cs` — `TrySave`(임시 파일 → 바꿔 넣기, 실패면 거짓·원본 그대로), 불러오기(접근 실패/해석 불가 구분, 백업 이름 충돌 회피), 폴더(에디터 `SessionState` 덮어쓰기 — G절), `FirstAccessDirectory`
- `Features/Progress/Data/SaveData.cs` — 세이브 형(위 표). `HeroLevelData.cs`(hero_levels)
- `Features/Progress/Registry/HeroLevelRepository.cs`
- `Features/Progress/Utils/HeroLevelMath.cs`, `HeroStatMath.cs` — 순수 계산(F절)
- `Features/Progress/Utils/SaveRepairUtils.cs` — 불러오기 검사·복구(G절, 순수)
- `Features/Shop/Data/ShopRulesData.cs`, `Registry/ShopRulesRepository.cs` — C6 표
- `Features/Shop/Model/ShopModel.cs`, `ShopSlot.cs`, `ShopBuyResult.cs`(`NewItem`·`LevelUp`·실패 이유 `NotShop`·`Sold`·`NotEnoughSoulStones`·`NoSpace`·`SaveFailed`)
- `Features/Shop/Service/ShopService.cs` — 열기(진열 뽑기), `TryBuy`, `TrySell`, `TryMoveToMember`, 가방 안 놓기, 탭·고르기. 거래는 복사본 → 저장 → 성공 때 반영(E절 "거래와 저장")
- `Features/Shop/Utils/ShopRollMath.cs` — D절 순수 뽑기(시드·후보·표 → 진열)
- `Features/Bag/Utils/ItemLevelMath.cs` — E절 아이템 레벨 순수 계산, `BagSlotFinder`(빈 자리 찾기 순서 — `BagRules`에 함수로 더해도 된다)
- `Features/Shop/Presenter/ShopPresenter.cs`, `Features/Shop/View/UI_ShopView.cs`, `UI_ShopSlotView.cs`, `UI_ShopMemberTabView.cs` — 갱신은 `UpdateUI(...)` 하나씩(`code-style.md`)
- `Features/Progress/Interface/ISaveFileSystem.cs` — 파일 읽기·쓰기·바꿔 넣기·옮기기(테스트가 실패를 만들 수 있게). 기본 구현 `Features/Progress/Service/SaveFileSystem.cs`

수정:
- `Features/Run/Model/RunPhase.cs`(`Shop`), `RunModel.cs`(C절 칸), `Service/RunService.cs`(처치·막다른 구역 영혼석, 결과 진입 정산, `OpenShop`, Shop에서 `ReturnToLobby`), `Presenter/ResultPresenter.cs`·`View/UI_ResultView.cs`(H절)
- `Features/Bag/Model/BagModel.cs`·`BagItem.cs`(`Exp`)·`Service/BagService.cs`(출전 가방을 `ProgressModel`에서, `WriteBack`, Prep·Shop에서 놓기, I절 지우기)·`Presenter/BagPresenter.cs`·`Service/BagPreviewService.cs`·`Utils/BagPointerUtils.cs`·`Model/BagTarget.cs`·`Model/BagFailReason.cs`, `Data/GradeData.cs`(`dupExp`·`expToNext`)
- `Features/Run/View/UI_PrepView.cs`(보관함 자리 지움)
- `Features/Item/Data/ItemData.cs`(`lootWeight` 지움)
- `Features/Party/Data/CharacterData.cs`(`levelUp`), `Model/PartyModel.cs`(`PartyMember.Level`), `Service/PartyService.cs`(레벨 능력치), `View/UI_LobbyView.cs`·`Presenter/LobbyPresenter.cs`(F절)
- `Features/Combat/Utils/BasicAttackMath.cs`, `Service/EquipmentStatService.cs`(F절 세 줄)
- `Features/Stage/Data/StageData.cs` 읽는 쪽(칸은 이미 있다 — `shopTable`·`exp`)
- `App/GameSceneLifetimeScope.cs` — 새 등록: `ProgressModel`·`ProgressService`·`SaveService`·`HeroLevelRepository`·`ShopRulesRepository`·`ShopModel`·`ShopService`·`ShopPresenter`·`UI_ShopView`(장면 컴포넌트), 장면 시작 때 `ProgressService.Load` 진입점
- `App/PlayableProbe.cs` — 판정 경로 절의 진입점, I절 지우기
- 장면 `01.Scene/Main.unity`(또는 HUD 만드는 에디터 도구 `Editor/MainSceneHudUiMigration.cs`) — 상점 판넬(진열 8칸·탭 4·가방·설명·버튼), 결과 `레벨 업` 줄, 정비 보관함 지움
- `tools/check_data.py`, `tools/playable/route.json`, 데이터 파일(위 표)
- **`tools/playable.py`**(판정 실행기): Play 전에 임시 저장 폴더를 만들고 `SessionState`에 넣고, `finally`에서 지우고 폴더를 지운다(G절 "판정·테스트의 저장 자리"). 모든 경로 파일에 적용(F14 측정 `tools/playable/f14-balance.json` 포함). 실행기 자체 시험에 "중간 실패·중단 뒤에도 `SessionState` 값이 비어 있다" 반례를 넣어 돌린다(art-core-rules 0절 — 키트 도구 계산 변경)
- **`tools/playable/f5-bag-flows.json` 지움**: v1 웨이브·보관함·합성 흐름(`StashCount`·`PlaceFirstStashItem`·`MergeFirstPair`)이라 v3에서 돌 수 없고, 그 흐름은 G3-prep-move·G5-shop/buy/sell이 대신한다(A31)

## 서버 변경과 API 계약

없음. 게임 기획서가 서버 없음(기기 안 저장)이고, 영혼석·아이템은 판 밖 거래가 없는 혼자 하는 진행이라 치팅 방지가 필요 없다(12절 "서버 저장 하지 않음").

## 판정 경로

`tools/playable/route.json`의 G 번호는 게임 기획서 8절 그대로다. **F15가 닿는 마지막 단계는 `G5`** 이고 확인은 `python3 -B ./tools/playable.py --until G5`(종료 코드 3 = 그 단계까지 부분 통과, G6은 F16의 `NotImplemented("F16")`). G7(다시 출전 시 가방 유지)은 지도(G6)를 지나야 하므로 F16이 채우고, F15는 그 조건(저장 뒤 다시 연 장면에서 가방·지갑·레벨이 남음)을 마지막 단계 `G5`에서 미리 확인한다(상점 사고팔기는 하위 단계 `G5-shop`·`G5-buy`·`G5-sell`). 버튼은 모두 사람이 누르는 같은 길(버튼 `onClick` 또는 Presenter `On…Clicked`)이다. 모든 기대는 앞 값과 비교하는 **상대 값**으로 쓴다(G4 패배 정산이 앞에서 지갑을 바꾼다).

| 단계 | 하는 일 → 확인 | F15 |
|---|---|---|
| (Play 전) | 실행기가 임시 저장 폴더를 `SessionState`에 넣는다 — 경로 단계가 아니다 | 실행기 변경 |
| G1 끝 | `expect`에 `&& PlayableProbe.IsTempSave && PlayableProbe.SoulStones == 0` 더함(`IsTempSave` = `SaveService.FirstAccessDirectory`가 실행기가 준 폴더와 같다 — 첫 파일 접근부터 임시 폴더) | 더함 |
| G3-prep 뒤 `G3-prep-move` | `do: PlayableProbe.MoveFirstItemToOtherMember();`(첫 대원의 첫 아이템을 다른 대원 가방 빈 자리로 지금 `PressDrop` 길) → `expect: PlayableProbe.LastMoveSucceeded && PlayableProbe.BagItemCount(<옮겨 간 대원>)`가 1 늘고 장착 목록 수가 가방 수와 같다(`BattleItemCount`) | F14 표의 F15 자리 |
| G4 끝 | `expect`에 `&& PlayableProbe.ResultSoulText == "영혼석 +" + PlayableProbe.LastSoulGain && PlayableProbe.LastSoulGain == PlayableProbe.RunSoulStones / 2 && PlayableProbe.ResultButtonText == "로비로"` 더함 | 더함 |
| G5-win 끝 | `expect`에 `&& PlayableProbe.RunSoulStones > 0 && PlayableProbe.LastSoulGain == PlayableProbe.RunSoulStones && PlayableProbe.ResultButtonText == "상점으로"` 더함 | 더함 |
| `G5-shop` | `do: PlayableProbe.PressResultNext();` → `wait: Screen == "Shop"` → `expect: PlayableProbe.ShopSlotCount == 7`(6 + 시험판 d1 보너스 1) `&& PlayableProbe.ShopHasEveryPartyRole && PlayableProbe.ShopBonusSlotGrade >= 2 && PlayableProbe.ShopSoulText == "영혼석 " + PlayableProbe.SoulStones` → `capture: "all"` → `per_size: {"do": "PlayableProbe.RefreshLayout();", "expect": "PlayableProbe.IsShopInsideSafeArea && !PlayableProbe.ShopElementsOverlap"}` | 새로 |
| `G5-buy` | `do: PlayableProbe.ArmShopTally(); PlayableProbe.TapShopTab(PlayableProbe.MemberWithMostFreeCells); PlayableProbe.TapShopSlot(PlayableProbe.CheapestAffordableNewSlot); PlayableProbe.PressShopBuy();` → `expect: PlayableProbe.LastBuyResult == "NewItem" && PlayableProbe.SoulStones == PlayableProbe.ArmedSoulStones - PlayableProbe.LastBuyPrice && PlayableProbe.HasItem(PlayableProbe.LastBoughtItemId) && PlayableProbe.IsShopSlotSold(PlayableProbe.LastBuySlot)`(`MemberWithMostFreeCells`·`CheapestAffordableNewSlot`은 읽기만 하는 고르기 도우미) | 새로 |
| `G5-sell` | `do: PlayableProbe.ArmShopTally(); PlayableProbe.ArmSellTarget(PlayableProbe.LastBoughtItemId);`(산 아이템이 아닌 가방 아이템 하나의 주인 대원·Uid·id를 기록 — 읽기만) `PlayableProbe.TapShopTab(PlayableProbe.SellTargetMember); PlayableProbe.TapShopBagItem(PlayableProbe.SellTargetUid); PlayableProbe.PressShopSell();` → `expect: PlayableProbe.ArmedSellTargetOwned`(판매 전 그 대원 가방에 있었다) `&& PlayableProbe.ShopSelectedTab == PlayableProbe.SellTargetMember && PlayableProbe.SoulStones == PlayableProbe.ArmedSoulStones + PlayableProbe.LastSellPrice && PlayableProbe.LastSellPrice > 0 && !PlayableProbe.HasItem(PlayableProbe.SellTargetItemId) && PlayableProbe.HasItem(PlayableProbe.LastBoughtItemId)` | 새로 |
| `G5-tolobby` | `do: PlayableProbe.ArmSceneLoadCount(); PlayableProbe.PressShopToMap();`(버튼 `onClick`) → `wait: Screen == "Lobby"`, `timeout` 10 → `expect: PlayableProbe.SceneLoadCount == PlayableProbe.ArmedSceneLoadCount`(장면을 다시 열지 않고 버튼만으로 로비에 왔다) `&& PlayableProbe.LobbyCardName(0) == PlayableProbe.ExpectedLobbyCardName(0)`(`ExpectedLobbyCardName(i)` = `ProgressModel`의 그 캐릭터 레벨과 `CharacterRepository` 이름으로 만든 글자 `"<이름> Lv <레벨>"` — 카드가 아니라 진행 모델에서 만든 기대값. 로비 카드는 `LobbyPresenter.Initialize()`가 채우므로 로비 도착 뒤에 대조한다) | 새로 |
| `G5` | `do: PlayableProbe.ArmPersistCheck(); PlayableProbe.ReloadWithStage("stage_1_1");`(`ArmPersistCheck`는 로비에서 지갑·영웅 레벨과 `ExpectedLobbyCardName(0)` 값을 `ArmedExpectedLobbyCardName(0)`으로 보관) → `wait: Screen == "Lobby" && PlayableProbe.StageId == "stage_1_1" && PlayableProbe.SceneLoadCount > PlayableProbe.ArmedSceneLoadCount` → `expect: PlayableProbe.IsTempSave && PlayableProbe.SoulStones == PlayableProbe.ArmedSoulStones && PlayableProbe.HasItem(PlayableProbe.LastBoughtItemId) && !PlayableProbe.HasItem(PlayableProbe.SellTargetItemId) && PlayableProbe.HeroLevel(0) == PlayableProbe.ArmedHeroLevel(0) && PlayableProbe.LobbyCardName(0) == PlayableProbe.ArmedExpectedLobbyCardName(0)`(재로딩 뒤 같은 카드가 저장 전 진행 모델에서 만든 기대 글자, 예 `브루노 Lv 2`, 와 같다)(지금 `NotImplemented("F15")`를 바꾼다) | 바꿈 (G7 조건 미리 확인) |
| G6·G7 | 그대로 `NotImplemented("F16")` | F16 |

- 임시 저장 폴더는 실행기가 만들고 지운다(`Path.GetTempPath()` 아래 — `Assets/`에 파일이 생기지 않는다). 판정 중 앱 상태를 비우는 진입점은 없다.
- 새 진입점(`#if UNITY_EDITOR`): `IsTempSave`, `SoulStones`, `RunSoulStones`, `LastSoulGain`, `ResultSoulText`, `ResultButtonText`, `PressResultNext`, `MoveFirstItemToOtherMember`, `LastMoveSucceeded`, `ShopSlotCount`, `ShopHasEveryPartyRole`, `ShopBonusSlotGrade`, `ShopSoulText`, `IsShopInsideSafeArea`, `ShopElementsOverlap`, `ArmShopTally`, `ArmedSoulStones`, `TapShopTab(i)`, `ShopSelectedTab`, `TapShopSlot(i)`, `TapShopBagItem(uid)`, `PressShopBuy`, `PressShopSell`, `PressShopToMap`, `MemberWithMostFreeCells`, `CheapestAffordableNewSlot`, `ArmSellTarget(exceptId)`, `SellTargetMember`, `SellTargetUid`, `SellTargetItemId`, `ArmedSellTargetOwned`, `LastBuyResult`, `LastBuyPrice`, `LastBuySlot`, `LastBoughtItemId`, `LastSellPrice`, `IsShopSlotSold(i)`, `HasItem(id)`, `HeroLevel(i)`, `ArmPersistCheck`, `ArmedHeroLevel(i)`, `ExpectedLobbyCardName(i)`, `ArmedExpectedLobbyCardName(i)`, `LobbyCardName(i)`, `ArmSceneLoadCount`, `SceneLoadCount`, `ArmedSceneLoadCount`. 이름은 구현이 F14 실제 진입점과 맞춰 바꿀 수 있다(뜻은 그대로).
- 9절 목표값: F15가 새로 재는 값은 없다(M1~M5는 전투). G5 경로가 지나므로 F14가 잰 M1·M3 판정이 그대로 돌아야 한다. 재화 흐름은 AC17 계산으로 본다.

## 수용 기준

| 번호 | 기준 (확인할 수 있는 문장) | 확인 방법 | 확인 절차 |
|---|---|---|---|
| AC1 | 판정 경로 G5까지 통과: G1에서 첫 파일 접근부터 임시 저장 폴더이고, G3-prep-move에서 아이템 하나가 다른 대원 가방으로 옮겨지고, G4 패배 결과의 영혼석이 이번 판의 절반·버튼 `로비로`, G5-win 승리 결과의 영혼석 = 이번 판 전부·버튼 `상점으로`, 상점 7칸(보너스 1, 희귀 이상)·파티 직업마다 1개 이상, 새 아이템 1개를 사면 그 값만큼 줄고 가방에 들어가고, 산 것이 아닌 아이템 1개를 그 주인 대원 탭을 눌러 고르고 팔면 판매값만큼 늘고 그 아이템이 없어지고, `지도로` 버튼만으로 로비에 온다 | 플레이 | `python3 -B ./tools/playable.py --until G5` 종료 코드 3, G1·G3-prep-move·G4·G5-win·G5-shop·G5-buy·G5-sell·G5-tolobby pass |
| AC2 | 저장 뒤 다시 연 장면(G7 조건 미리 확인): 장면을 다시 열면 지갑·산 아이템·판 아이템 없음·영웅 레벨이 그대로이고 로비 카드 글자가 저장 전과 같다(레벨 숫자 포함). 판정은 첫 파일 접근부터 끝까지 사람 저장 폴더를 읽거나 쓰지 않고, 실행이 실패·중단돼도 끝나면 `SessionState` 덮어쓰기 값이 비어 있다 | 플레이 | 같은 실행의 마지막 단계 `G5` pass + G1 `IsTempSave` + 실행 전후 `persistentDataPath/save/` 폴더의 파일 목록·수정 시각이 같다 + 실행 뒤 `UnityEditor.SessionState.GetString("Playable.SaveDir", "") == ""`를 보고에 적는다(중간 실패 1회 포함 — 실행기 자체 시험) |
| AC3 | 정산: 승리면 영혼석 = 이번 판 영혼석, 경험치 = 처치 × `expPerKill` + `stage.exp`. 패배·포기면 둘 다 (처치 경험치, 이번 판 영혼석)의 정수 절반(내림, 홀수 7 → 3). 쓰러진 대원도 같은 경험치를 받는다. 결과로 들어가는 걸음에 한 번만(결과에서 걸음을 더 돌려도 늘지 않는다) | 자동 테스트 | `ProgressSettleTests` — 승리 1, 패배 홀수 1, 포기 1, 쓰러진 대원 1, 두 번 정산 안 됨 1 |
| AC4 | 영혼석 줍기 없이 처치 걸음에 `soulStonesPerKill`, 우두머리 처치에 `soulStonesPerBossKill`, 막다른 구역을 깬 걸음에 `reward.soulStones`와 `shopBonusSlots`가 더해지고, 새 판 출전 때 둘 다 0 | 자동 테스트 | `RunSoulStoneTests` — 일반 처치 2마리, 우두머리 1, 막다른 구역 클리어(시험판 데이터), 새 판 초기화 |
| AC5 | 진열 뽑기: 같은 시드·같은 가진 아이템이면 같은 진열(아이템·등급·순서), 출전 직업마다 그 직업 아이템 1개 이상(앞 칸들) — **단 그 직업의 진열 가능한 후보가 없으면(모두 전설로 가짐) 건너뛰고 rng를 부르지 않는다**, 같은 종류 두 번 없음, 전설로 가진 종류는 안 나옴, 가중치 0 등급은 안 나옴, 보너스 칸은 끝에 희귀 이상, 후보가 칸보다 적으면 후보 수만큼 | 자동 테스트 | `ShopRollTests` — 시드 같음 1, 직업 보장 1, 직업 후보 없음 → 건너뜀 1(궁수 2종 모두 전설: 궁수 칸 없음, 나머지 진열이 궁수 칸 없이 뽑은 결과와 같음), 중복 없음 1, 전설 제외 1, 가중 0 1(시드 200개 돌려 등급 3·4 없음), 보너스 1, 후보 부족 1 |
| AC6 | 가중 뽑기 경계: `r = rng.Next(합)`에서 처음으로 `r < 누적`인 등급 — 가중치 `[70,25,5,0,0]`에서 r 69 → 일반, 70 → 고급, 94 → 고급, 95 → 희귀, 99 → 희귀 | 자동 테스트 | `ShopRollTests.WeightedPickBoundaries` |
| AC7 | 구매 새 아이템: 고른 대원 가방에 회전 0 → 3, y → x 순 첫 자리로 들어가고(그 칸의 등급, 경험치 0, 가방 끝, 장착 목록 = 가방 순서), 지갑이 값만큼 줄고 칸이 팔린다 | 자동 테스트 | `ShopBuyTests.NewItemGoesToFirstFreePlace`(앞 칸을 막아 둔 가방 1, 회전해야 들어가는 가방 1) |
| AC8 | 구매 거절: 영혼석이 1 모자라면 `NotEnoughSoulStones`, 빈 자리가 없으면 `NoSpace`, 팔린 칸 `Sold`, 상점 단계가 아니면 `NotShop` — 넷 모두 지갑·가방·진열이 바뀌지 않고 저장도 하지 않는다. 영혼석이 값과 같으면 산다 | 자동 테스트 | `ShopBuyTests.RejectsWithoutChange`, `ExactSoulStonesBuys` |
| AC9 | 중복 구매(A23): 파티가 가진 종류면 빈칸이 없어도 사지고 가진 아이템(다른 대원 가방이어도)의 경험치가 진열 등급 `dupExp`만큼 오른다. 일반(경험치 1/2)에 고급 중복(+2) → 고급 1/4. 영웅 12/16에 영웅 중복(+8) → 전설, 경험치 0 | 자동 테스트 | `ItemLevelTests` — 한 단계 1, 두 단계 넘김 1, 전설 도달 버림 1, 다른 대원 가방 1, 빈칸 없음 1 |
| AC10 | 판매: 그 아이템 등급 구매값 × `sellRatio` 내림(일반 30 → 15, 고급 60 → 30)만큼 지갑이 늘고 가방·장착 목록에서 빠진다. 마지막 아이템도 팔린다 | 자동 테스트 | `ShopSellTests` |
| AC11 | 옮기기: 상점에서 아이템을 다른 대원 탭에 놓으면 그 대원 가방 첫 자리로 옮겨지고 두 대원 장착 목록이 맞춰진다. 자리가 없으면 그대로. 정비(Prep)에서 가방 밖에 놓으면 취소(원래 자리·순서 그대로) | 자동 테스트 | `ShopMoveTests`, `BagServiceTests.DropOutsideCancels` |
| AC12 | 영웅 레벨: 경험치 59 → 레벨 1, 60 → 2(남은 0), 150(60 + 90) → 3, 최대 레벨에서 경험치 0으로 멈춤. 레벨 3 브루노 HP = 400 + 40 × 2 = 480, 공격 배수 0.8 + 0.04 × 2, 방어는 `DefCap` 이하. 다음 출전의 최대 HP·기본 공격·아이템 피해가 이 값으로 계산된다 | 자동 테스트 | `HeroLevelTests`, `HeroStatTests`(대원 레벨 1과 3에서 `BasicAttackMath`·`EquipmentStatService` 결과 비교) |
| AC13 | 저장 → 불러오기: 지갑·다음 Uid·캐릭터별 레벨·경험치·배낭(아이템 id·등급·경험치·회전·칸·순서)·`clearedStageIdList`가 같다. 불러온 뒤 출전하면 그 가방대로 장착된다(시작 아이템을 다시 넣지 않는다) | 자동 테스트 | `SaveRoundTripTests`(임시 폴더) |
| AC14 | 파일 없음 → 새 진행(시작 아이템, 지갑 0, 레벨 1). 해석 불가(깨진 JSON·버전 2) → 경고 로그, 원본은 `progress.bad-<시각>.json`으로 남고(같은 이름 백업이 이미 있으면 `-1`을 붙여 둘 다 남는다) 새 진행. 접근 실패 → 파일을 옮기지 않고, 저장 시도가 그 파일을 덮어쓰지 않는다(`SaveFailed`), 다시 읽히면 그 값을 불러온다. 남은 `.tmp`는 읽지 않는다. 복구: 없는 아이템 id·없는 캐릭터·파티 안 같은 종류 두 번째·가방 밖·겹침 아이템은 빠지고, 등급 9 → 4, 음수 지갑 → 0, 레벨 0 → 1, Uid 0·음수·중복(다른 대원·다른 종류·다른 자리의 두 아이템이 같은 Uid)은 뒤 항목이 새 Uid를 받아 둘 다 남고, 복구 뒤 그 두 아이템을 각각 골라 옮기면 각자 옮겨진다. `nextUid`는 가장 큰 Uid보다 크다 . **접근 실패 → 다시 읽기 성공 순서**: 지갑 500·두 대원 배낭에 아이템이 든 원본에서 첫 읽기가 실패(가짜 `ISaveFileSystem`)해 임시 새 진행(지갑 0)으로 판을 끝낸 뒤 정산 저장 때 다시 읽기가 성공하면, 미결 스냅숏이 버려지고 쓰기 호출 0회, 복구 직후 메모리(`ProgressModel` 지갑 500·배낭)와 디스크(원본 바이트 그대로)가 기존 진행을 유지한다 | 자동 테스트 | `SaveLoadRepairTests` — 케이스마다 1(Uid 중복은 고르기·`Drop` 두 번까지), `SaveLoadRepairTests.AccessFailThenRereadKeepsExisting` |
| AC15 | 거래와 저장: 가짜 `ISaveFileSystem`이 바꿔 넣기에서 실패하면 구매·판매·옮기기·정산 모두 메모리(지갑·가방·진열 팔림·`ProgressModel`)와 디스크(원본 파일 내용)가 거래 전과 같고 `.tmp`가 남지 않으며 결과가 `SaveFailed`. 실패를 풀고 다시 하면 한 번만 반영된다(정산 `다시 저장`: 보상이 두 번 들어가지 않고, 저장 성공 전에는 `상점으로`·`로비로`를 누를 수 없다). 같은 순서(지갑·배낭이 채워진 원본, 첫 읽기 실패 → 임시 진행으로 정산 → 다시 읽기 성공)에서 결과 = `ReloadedExisting`, 결과 버튼은 `로비로`만이고 메모리·디스크가 원본 진행 그대로이며 보상이 들어가지 않는다. 저장 시점은 결과 진입·상점 거래뿐이다(전투·맵·정비 중 저장 수 0) | 자동 테스트 | `ProgressSettleTests.RereadExistingDiscardsPendingSnapshot`, `SaveServiceTests.ReplaceFailureKeepsOriginal`, `ShopTransactionTests.SaveFailureRollsBack`(구매·판매·옮기기 각 1), `ProgressSettleTests.SaveRetryAppliesOnce`, `SaveTimingTests`(저장 횟수 세기) |
| AC16 | 흐름: 승리 결과에서만 `OpenShop`이 되고(패배·포기·다른 단계는 경고·그대로), Shop에서 `ReturnToLobby` → Lobby, 로비에서 다시 출전하면 첫 구역 웨이브 1·처치 0·이번 판 영혼석 0이고 가방은 상점에서 나온 그대로. 상점에서는 쓰러졌던 대원의 아이템도 팔고 옮길 수 있다 | 자동 테스트 | `ShopFlowTests` |
| AC17 | 재화 흐름(가정 계산): 배포 데이터의 1-1에서 일반 몬스터 수 × `soulStonesPerKill` + 우두머리 수 × `soulStonesPerBossKill`(따로 센다 — 초안 40 × 2 + 1 × 20 = 100)로 첫 승리에 일반 아이템 2개 이상(100 ≥ 60), 경험치(처치 41 × `expPerKill` + `exp` 40 = 81)로 레벨 2 이상(81 ≥ 60). 같은 처치 수로 실제 정산(`SettleRun`)을 돌린 결과가 이 계산과 같다 | 자동 테스트 | `ShopEconomyTests.OneOneFirstWinBuysTwoCommonsAndLevelsUp`(스테이지·상점 표·레벨 데이터에서 계산 + 같은 입력의 `SettleRun` 결과 비교) |
| AC18 | 데이터 검사가 상점 표·스테이지 `shopTable`·`exp`·등급 경험치·영웅 레벨·`levelUp`의 형식·범위·참조를 보고, 지금 데이터에서 통과하고 반례(전설 가중치 1, 없는 `shopTable`, `expToNext` 길이 틀림, `slotCount` + 보너스 9)에서 0이 아닌 종료 코드 | 자동 테스트 | `python3 -B ./tools/check_data.py` exit 0 + 반례 폴더를 `--root`로 4번 exit ≠ 0(구현이 반례를 임시 폴더에 만들어 돌린 명령·결과를 보고에 적는다) |
| AC19 | 결과·상점 글자: 결과 `영혼석 +N`·`경험치 +N`·`레벨 업 …`(없으면 숨김)·버튼 글자(승리 `상점으로`/패배 `로비로`), 상점 `영혼석 N`, 칸마다 이름·등급 색·값·`구매함`·`보너스`, 탭 `브루노 Lv 2`·`▲`, 설명의 `새 아이템`/`레벨 업 일반 → 고급`·판매값, 거절 이유 글자가 상태대로 나온다 | 자동 테스트 | `ResultPresenterTests`(F14 파일에 케이스 더함), `ShopPresenterTests`(View에 넘기는 `UpdateUI` 인자 비교) |
| AC20 | 노치 기기에서 상점·결과의 가장자리 UI(영혼석, 탭, 버튼)가 가려지지 않고, 19.5:9·21:9·4:3·16:9에서 진열 **8칸을 모두 켠 상태**의 진열·가방·설명·버튼이 잘리거나 겹치지 않는다. 판정 경로의 7칸 상점 화면도 같다. 정비 화면은 보관함이 빠진 뒤에도 겹치지 않는다 | 자동 테스트 + 플레이 | 8칸: 새 `ShopLayoutTests.EightSlotsFitAtAllAspects`(장면의 `UI_ShopView`에 8칸 `UpdateUI` → 네 화면비 + 16:9 크기·안전 영역에서 사각형 겹침·잘림 0, `HudUiSceneTests`와 같은 방식). 7칸: G5-shop `capture: "all"`의 `per_size` 조건 통과 + 네 화면비 캡처를 직접 열어 본 목록(경로·본 것)을 보고에 적는다. 정비는 `HudUiSceneTests.PrepReflowsWithoutOverlappingBags`(이름 바꿈, 아래 표) |
| AC21 | 옛 코드 정리: 보관함·합성·`lootWeight`·I절 진입점이 코드·장면·데이터 검사·판정 경로에서 없어졌다(`f5-bag-flows.json` 지움) | 자동 테스트 | `grep -rn "StashList\|StashCount\|AddToStash\|TryMerge\|CanMerge\|LootWeight\|lootWeight\|UI_StashView\|PlaceFirstStashItem\|MergeFirstPair" Assets/Game tools` 결과 0줄 + 전체 EditMode `python3 -B ./tools/run_tests.py` PASS |
| AC22 | 상점을 사람이 손으로 써 본다: 진열 고르기 → 구매, 가방 아이템 고르기 → 판매, 다른 대원 탭으로 끌어 옮기기가 헷갈리지 않는다 | 사람 | 디렉터가 사용자 플레이 때 묻는다 |

### 기존 테스트

F14가 아직 구현되지 않아 F14 이후의 테스트는 열어 볼 수 없다(7-4). 아래는 커밋 `8b1cf7c1` 테스트를 `grep -rln "Stash\|Merge\|AddLoot\|ResetRun\|bagService.Clear\|ReturnToLobby\|LastGranted\|LootWeight\|RunPhase.Result"`(`Assets/Game/Tests/EditMode`)로 찾아 열고 마지막 기대를 새 흐름과 대조한 결과다. F14 기획서 기대 변경 표에 있는 것(`LootServiceTests`·`AutoEquipPlannerTests` 지움, `RunServiceTests` 시간 웨이브 정리 등)은 F14 몫으로 먼저 적용된 것으로 본다. **구현 단계는 F14가 합쳐진 뒤 같은 grep을 다시 돌려, 아래 표에 없는데 기대가 달라지는 테스트가 나오면 멈추고 보고한다.**

기대가 그대로인 것(대조함): `RunServiceTests.ReturnToLobbyThenNewRunStartsFresh`(패배 결과 → `ReturnToLobby` 그대로 받음, 끝 기대 단계·웨이브·처치·생존·판 수 그대로), `CommandServiceTests.ReturnAndNewRunResetSelectionAndCommands`(Result → 로비 그대로), `CombatWaveTests.NewRunStartsWithZeroCooldownsCountsAndFullHp`(패배 → 로비 → 새 판, `MaxHp == Hp` — 레벨이 올라도 둘이 같이 바뀜), `BagDataLoadTests.GradesAreFiveWithMultipliers`(칸만 더함, 이름·배수·색·마지막 등급 그대로), `BagServiceTests.MoveToOtherMemberSyncsBothMembers`·`MoveInsideSameBagGoesToEnd`(준비 코드만 — 보관함 대신 가방에 넣는 도우미), `BagPlacementInfoTests` 세 개(준비 코드만 — 합성 대신 등급을 직접 정하는 도우미, 피해 기대 그대로), `BagPreviewTests`의 `OverlapPreviewFails`·`DownMemberBagPreviewIsLocked`·`ShorterPeriodIsImprovement`(준비 코드만), `HapticServiceTests`·`SkillUseTests`·`ItemActivationTests`·`DQRenderBoundaryIntegrationTests`(이름이 같은 `CombatService.ResetRun`이라 걸림 — 가방과 상관없음). 준비 코드 이행: `BagTestItems.AddToStash` → 새 `BagTestItems.AddToBag(context, itemId, member, x, y)`, `TestRunContext`는 `ProgressModel`·임시 저장 폴더를 만든다(디렉터 허용 — 준비 코드).

기대 변경 허용(이 목록에 있는 것만 구현 단계가 기대값을 고칠 수 있다):

| 테스트 | 지금 기대(끝 상태·값) | 새 기대 | 이유(기획서 절) |
|---|---|---|---|
| `BagServiceTests.DropFromStashAppendsToBagAndSyncsEquipped` | 보관함 0개, 가방 끝·장착 맞춤 | 지움(`ShopBuyTests.NewItemGoesToFirstFreePlace`·`MoveInsideSameBagGoesToEnd`가 대신) | I절 보관함 |
| `BagServiceTests.UnequipGoesToStashEnd` | 해제한 아이템이 보관함 끝 | 지움. 대신 새 `DropOutsideCancels`(밖에 놓으면 원래 자리) | E절 Prep, I절 |
| `BagServiceTests.OutOfBagOverlapAndNotPrepAreRejectedWithoutChange` | 밖·겹침·정비 아님 거절, 보관함 1개 그대로 | 보관함 줄 지움. "정비 아님" 거절은 Prep·Shop이 **아닌** 단계(Battle)로 | E절 옮기기(Shop에서도 받음) |
| `BagServiceTests.MergeOntoBagItemKeepsPlaceAndOrder`, `MergeOntoStashItemKeepsStashPlace`, `MergeRejectsDifferentIdGradeLegendaryAndSelf`, `DropOnMergeableCellMergesInsteadOfPlacing` | 합성 성공·거절, 합성 칸에 놓으면 합성 | 지움(`ItemLevelTests`가 레벨 오름을 맡음). `DropOnMergeable…`은 "같은 종류 칸에 놓으면 겹침 거절"로 | I절 합성 |
| `BagServiceTests.DownMemberEquipmentIsLockedUntilRevive`의 합성 줄(`Merge(bowUid, bowCopy)` 거절·성공, 보관함 2개) | 쓰러진 대원 합성 잠김 | 합성·보관함 줄 지움, 끌어 놓기 잠김 기대만 남김 | I절 |
| `BagServiceTests.ResetRun` | 보관함 0, 대원마다 시작 아이템 1개 (0,0) 회전 0 등급 0, 장착 = 시작 아이템 | 보관함 줄 지움. 나머지는 **저장이 없는 새 진행**에서 그대로. 이름 `NewProgressStartsWithStartItems` | G절 새 진행 |
| `BagServiceTests.ClearOnLobby` | 로비에서 가방 0·보관함 0, 새 판 브루노 가방 1개, Uid 1부터 다시 | 로비에서 `BagModel` 가방 0(그대로), 보관함 줄 지움. 새 판 가방 = 로비 가기 전 배낭(브루노가 옮긴 결과 그대로), **Uid는 이어진다**(1부터 다시가 아님) | A절, G절 다음 Uid |
| `BagRulesTests.CanMergeNeedsSameIdSameGradeBelowLast` | 합성 조건 | 지움 | I절 |
| `BagPreviewTests.WhetstoneNextToShortbowImprovesDamageWithoutChangingState`의 `Assert.AreEqual(1, _context.BagModel.StashList.Count)`(BagPreviewTests.cs:35) | 미리보기 뒤 숫돌이 보관함에 그대로 1개 | 미리보기 뒤 숫돌이 **원래 대원 가방에 같은 Uid로 같은 칸·회전** 그대로(가방 수도 그대로). 피해 증가 줄 기대는 그대로 | I절 보관함 — 준비 코드는 보관함 대신 가방에 넣는 도우미 |
| `BagServiceTests.DownMemberEquipmentIsLockedUntilRevive`의 `Unequip` 거절·이유 단언(BagServiceTests.cs:172 부근) | 쓰러진 대원 아이템 `Unequip` 거절, 이유 `Locked` | `Unequip`이 없어지므로 같은 아이템을 같은 가방 다른 빈 칸으로 `Drop` → 거절·이유 `Locked`, 자리 그대로 | I절 보관함(해제 없음), B절 잠김은 Prep에서만 |
| `BagPreviewTests.UnequipPreviewShowsDecrease` | 보관함으로 빼는 미리보기 `[감소]` 줄 | 지움(보관함 없음). 감소 미리보기는 다른 대원 가방으로 옮기는 미리보기로 같은 `[감소] 레나 단궁 피해 18.72 → 15.6` 줄 | I절 |
| `BagDataLoadTests.MissingLootWeightReadsAsOne` | 칸 없는 파일 `LootWeight` 1 | 지움 | I절 `lootWeight` |
| `HudUiSceneTests.PrepReflowsWithoutOverlappingBagAndStash`(F14가 부활 줄만 지운 뒤) | 가방과 보관함 사각형이 안 겹침 | 보관함 비교 지움, 가방·설명·버튼끼리 안 겹침. 이름 `PrepReflowsWithoutOverlappingBags` | H절 정비 |
| `ResultPresenterTests`(F14 새 파일)의 영혼석·경험치·버튼 글자 기대 | `영혼석 —`·`경험치 —`, 버튼 `상점으로`(승패 무관) | `영혼석 +N`·`경험치 +N`, 패배·포기 버튼 `로비로` | H절 결과 |
| `RunStageFlowTests`(F14 새 파일) 중 Result에서 `ReturnToLobby` 외 길이 없다고 단언하는 것(있으면) | 결과 → 로비만 | 승리 결과 → `OpenShop` → Shop이 추가됨(로비 길은 그대로) | B절 |

## 열린 질문

1. 패배·포기 뒤에도 상점을 열까: 지금은 gdd S16 글대로 승리 때만 열고, 패배 보상(절반)은 지갑에 남아 다음 승리 상점에서 쓴다. 패배 뒤에도 상점에서 사고팔게 하려면 B절 표의 한 줄만 바꾸면 된다.
2. 상점에서 앱을 끄면 진열이 사라진다(정산된 영혼석·레벨·가방은 남음). 진열까지 남겨야 하면 세이브에 진열 칸을 더한다(형식 버전 2).
3. 진열 등급표·값·영혼석·경험치·레벨당 능력치는 모두 디렉터 초안이다(gdd 13절 사용자 결정 대기). 데이터 값만 바꾸면 된다.
4. 중복으로 산 진열 등급이 가진 아이템보다 높아도 경험치만 받는다(gdd S17 문장 그대로). "높은 등급 중복이면 그 등급으로 바로 올림"이 더 좋으면 E절 한 줄을 바꾼다.

## L2 소비처·어셈블리 계약

기능 코드는 모두 `Game` 어셈블리(`Assets/Game/02.Scripts/Game.asmdef`)에 들어가고 EditMode 테스트(`Game.Tests.EditMode.asmdef`)가 `Game`을 참조한다. 에디터 도구는 `Game.Editor`, HD-2D 표현은 `HD2D.*` 어셈블리 — F15 새 파일은 모두 `Game`. `SaveService`의 `#if UNITY_EDITOR` `SessionState` 읽기는 `Game` 안에서 에디터 컴파일에만 들어간다. 순수 계산(`*Math`, `SaveRepairUtils`, `BagSlotFinder`)은 `GameLogger`·DI를 부르지 않고 결과(복구 목록 등)를 돌려주며, 로그는 부르는 Service가 남긴다.

| 파일·줄(기존/신규) | 현재 계약 | 변경 후 계약 | 소속 | 허용 참조 → 호출 | 경계에서 할 일·반례 |
|---|---|---|---|---|---|
| `Features/Run/Service/RunService.cs:45-75`(`StartRun`) | 매 판 `CreateParty` → `_bagService.ResetRun()`(장착 목록에서 가방) | `CreateParty`가 `ProgressModel` 레벨을 넣고, `BagService.ResetRun`이 `ProgressModel` 배낭에서 가방을 만든다. `RunSoulStones`·`ShopBonusSlots` 0 | Game | Run → Progress(읽기), Bag | 저장된 가방이 빈 대원(시작 아이템 다시 안 넣음) |
| `RunService.cs:170-200`(`ReturnToLobby`/`ResetToLobby`) | Result에서만, `_bagService.Clear()` | Result·Shop에서. `Clear` 전 되쓰기는 이미 끝나 있다(정산·상점 조작) | Game | 같음 | Shop에서 로비 → 다시 출전 가방 그대로 |
| F14 결과 진입(⑥·⑦, `EndRun`) | 투사체·몬스터 비우기, 결과 | + `ProgressService.SettleRun`이 미결 스냅숏을 한 번 계산(`BagService` 가방 내용 포함) → `SaveService.TrySave(스냅숏)` → 성공이면 `ProgressModel`에 반영·미결 비움 / 실패면 미결 유지(`다시 저장`) / 접근 실패 뒤 다시 읽기 성공이면 미결 폐기·쓰기 없이 다시 읽은 값으로(`ReloadedExisting`) — E절 "거래와 저장" | Game | Run → Progress → Save | 같은 걸음 두 번 정산 안 됨, 포기도 정산, 다시 읽기 뒤 기존 진행을 덮어쓰지 않음 |
| `Features/Bag/Service/BagService.cs:31-63`(`ResetRun`·`Clear`) | 장착 목록 → 가방, Uid 1부터 | 진행 배낭 → 가방(Uid·등급·경험치·칸 그대로), `WriteBack` 새로 | Game | Bag → Progress(쓰기는 `ProgressService.SetBags`로만) | 상태의 주인 둘(BagModel·ProgressModel) — 되쓰기 시점 표(A절) 밖에서 어긋나지 않는가 |
| `Features/Bag/Service/BagService.cs:279`(Prep 확인) | `Phase != Prep`이면 거절 | Prep 또는 Shop. Shop에서는 잠금 안 봄 | Game | 같음 | Battle에서 거절 |
| `Features/Combat/Service/EquipmentStatService.cs:36·38·105`, `Utils/BasicAttackMath.cs:9` | `CharacterData`의 Hp·Def·Atk | `HeroStatMath.Resolve(character, member.Level)` 값 | Game | Combat → Progress Utils(순수) | 레벨 1 = 지금 값(회귀 0) |
| `Features/Party/Service/PartyService.cs:58` | `new PartyMember(data.Id, data.Hp, data.Def, …)` | 레벨 능력치, `Level` 칸 | Game | Party → Progress(읽기) | 저장에 없는 캐릭터 레벨 1 |
| 신규 `Features/Progress/Service/SaveService.cs` | — | `ISaveFileSystem`으로 입출력, `TrySave`(tmp → 바꿔 넣기, 실패면 거짓·원본 그대로), 접근 실패/해석 불가 구분, 백업 이름 충돌 회피. 폴더 = 에디터에서 `SessionState` 덮어쓰기가 있으면 그 폴더, 없으면 `persistentDataPath/save` | Game | System.IO, `GameLogger`, (에디터만) `UnityEditor.SessionState` | 첫 접근부터 임시 폴더, 바꿔 넣기 실패, 기존 백업 보존 |
| 신규 `Features/Shop/Service/ShopService.cs` | — | 진열·구매·판매·옮기기. 거래마다 복사본 → `TrySave` → 성공 때 반영(실패·`ReloadedExisting`이면 버림) | Game | Shop → Bag(**신규 구매는 `BagSlotFinder` → `BagRules.Fits`**(shape, `excludeUid` 0), 기존 아이템 이동·놓기는 `CanPlace`·`Drop`), Progress, Item·Grade 저장소 | 거절 때 저장 0회 |
| `App/GameSceneLifetimeScope.cs` | F14 등록 | 새 등록(클라 변경 목록), 장면 시작 `Load` 진입점이 로비 Presenter보다 먼저 | Game(App) | 등록만 | 순환 의존 없음: Progress는 Bag·Run·Shop을 참조하지 않는다(받기만) |

## 설계 검토 반영 (f15-design-r001, 2026-11-30)

검토 `.director/evidence/20261130-f15-shop/reviews/f15-design-r001.md`(FAIL, 필수 D01~D10, 후속 S01, 열린 지적 O01)와 디렉터 피드백 `.director/inbox/feedback-20261130-f15-shop-1.md`대로 고쳤다.

| 지적 | 고친 곳 | 내용 |
|---|---|---|
| D01 첫 `Load`가 판정 덮어쓰기보다 먼저 사람 파일을 읽음 | G절 "판정·테스트의 저장 자리", 클라 변경(`tools/playable.py`), 판정 경로 표 첫 줄·G1, AC1·AC2, L2 계약 표 | 실행기가 **Play 전에** `SessionState`에 임시 폴더를 넣고 `finally`에서 지운다(성공·실패·중단). 모든 경로 파일에 기본 적용(F14 `f14-balance.json` 포함). `G1-save`·`PlayableSaveOverride` 삭제. AC2는 `FirstAccessDirectory`(첫 파일 접근부터)와 실행 뒤 덮어쓰기 값 비어 있음을 본다 |
| D02 새 아이템이 Uid 없이 `CanPlace`로 찾아 늘 `NoSpace` | E절 구매 4 | `BagSlotFinder` + `BagRules.Fits(bag, excludeUid 0, shape, …)`, Uid는 자리 찾은 뒤 발급. `CanPlace`는 새 아이템에 안 씀 |
| D03 판매할 아이템의 탭을 안 눌러 판매 불가 | 판정 경로 `G5-sell`, AC1 | `ArmSellTarget`으로 주인 대원·Uid를 구해 그 탭을 실제로 누르고 판매, 판매 전 보유·판매 후 제거 비교 |
| D04 버튼과 다시 열기를 한 단계에서 해 버튼이 끊겨도 통과 | 판정 경로 `G5-tolobby`·`G5`, AC1·AC2 | 버튼만으로 Lobby(장면 다시 열기 수 그대로) 먼저 확인, 다음 단계에서 다시 열기. 카드는 저장 전 실제 글자(레벨 숫자 포함)와 같음 |
| D05 손상 저장의 Uid 중복 | G절 항목 검사·복구, AC14 | 모든 배낭에 걸쳐 1 이상·고유, 뒤 충돌 항목은 새 Uid로 살림, 복구 뒤 두 아이템 각각 고르기·옮기기 케이스 |
| D06 저장 전 상태 변경, 접근 실패를 손상으로 처리, 백업 덮어쓰기 | E절 "거래와 저장"(새), G절 위치·불러오기, B절 표, AC14·AC15 | **저장 성공 = 거래 완료, 실패 = 전체 되돌림**(복사본에서 만들고 저장 성공 때만 반영). 정산은 한 번 계산한 미결 스냅숏을 `다시 저장`으로만 재시도(한 번만 반영, 저장 전 다음 버튼 잠김). 접근 실패는 옮기지 않고 덮어쓰지 않음, 해석 불가만 시각 붙은 백업(충돌 시 `-1`…). AC15는 가짜 파일 시스템으로 실제 바꿔 넣기 실패 뒤 메모리·디스크·재시도 확인 |
| D07 기대 변경 허용 표 누락 | 기존 테스트 표 | `WhetstoneNextToShortbowImprovesDamageWithoutChangingState`의 보관함 수 단언, `DownMemberEquipmentIsLockedUntilRevive`의 `Unequip` 거절 단언 두 줄 추가 |
| D08 1-1 영혼석 계산이 우두머리를 두 번 셈 | C절 처치, 데이터 스키마 1-1 계산, AC17 | 일반 40 × 2 + 우두머리 1 × 20 = 100(경험치 81 그대로). AC17은 배포 데이터에서 일반·우두머리를 따로 세고 실제 `SettleRun`과 같은지 본다 |
| D09 8칸 배치를 7칸 캡처로 확인 | AC20 | 8칸은 `ShopLayoutTests.EightSlotsFitAtAllAspects`(같은 뷰에 8칸 채움), 7칸은 G5-shop 캡처 그대로 |
| D10 `f5-bag-flows.json`이 지운 진입점을 부름 | I절 표, 클라 변경, AC21 | 그 경로 파일을 지운다(v1 흐름, 새 길이 대신). AC21 grep에 `StashCount` 추가 |
| S01 어셈블리 설명 틀림 | L2 소비처·어셈블리 계약 머리 | 기능 코드는 `Game`(`Game.asmdef`), EditMode 테스트가 `Game` 참조 |
| O01 직업 보장과 전설 제외 충돌 | D절 1, AC5 | 디렉터 결정: 진열 가능한 후보가 있을 때만 보장, 없으면 건너뜀(rng 안 부름) — AC5에 케이스 |

### 수정 확인 반영 (f15-design-fix-r001, 2026-11-30)

수정 확인 `.director/evidence/20261130-f15-shop/reviews/f15-design-fix-r001.md`(D01·D02·D03·D05·D07·D08·D09·D10 해소, D04·D06 부분 남음, 후속 S02)와 디렉터 피드백 `.director/inbox/feedback-20261130-f15-shop-1-r1.md`대로 그 항목만 고쳤다.

| 지적 | 고친 곳 | 내용 |
|---|---|---|
| fix-r001 D04 카드 글자를 카드끼리만 비교(두 번 다 `Lv 1`이어도 통과), `ArmPersistCheck`를 Shop에서 부름 | 판정 경로 `G5-tolobby`·`G5`, 새 진입점 목록 | 버튼으로 로비 도착 **뒤** `ProgressModel` 이름·레벨로 만든 `ExpectedLobbyCardName`과 실제 카드 대조, 로비에서 `ArmPersistCheck`가 그 기대값을 보관해 재로딩 뒤 같은 카드와 대조 |
| fix-r001 D06 접근 실패 → 임시 진행 → 다시 읽기 성공 때 미결 스냅숏이 기존 진행을 덮어씀(데이터 손실) | E절 "거래와 저장", G절 접근 실패, AC14·AC15, L2 계약 표 결과 진입 줄 | 다시 읽은 경우 그 전 미결 스냅숏·거래 복사본을 버리고 쓰기를 끝냄(`ReloadedExisting`, 보상 없음, 결과는 `로비로`만). AC14·AC15에 지갑·배낭이 채워진 원본으로 그 순서를 재현해 메모리·디스크가 기존 진행 유지. L2 표 저장 순서를 `SettleRun`(스냅숏) → `TrySave` → 성공 때 반영으로 맞춤 |
| fix-r001 S02 | L2 계약 표 `ShopService` 줄 | 신규 구매는 `BagSlotFinder` → `BagRules.Fits`, 기존 아이템 이동만 `CanPlace`·`Drop` |

