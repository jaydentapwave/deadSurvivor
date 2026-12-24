# F17 들판 맵 설계 기획서

> **2026-12-17 개정안 · 구현 전** 상점 등급표는 같은 스테이지에서 공유한다. 막다른 구역의 공용 보조품 보너스는 그 구역에서만 쓴다. [전직과 스킬](../class-advancement/notes.md)과 [구역 상점](../f15-shop/zone-shop.md)이 기준이다. 아래 이전 설계의 데이터·코드·검증 이력은 구판 기준이다.

- 상태: 초안 (2026-11-30, 디렉터 실행 20261130-f17-field-maps 1단계)
- 서버 필요: 아니오
- 관련 문서: [게임 기획서](../../game/gdd.md) v4 F17(C1·C8, S19 지역 보스, M6), 4절 S3·S4·S19·S20, 4.1절, 5절 C1·C3·C6·C7·C8, 8절 판정 경로(G6 문구가 바뀐다), 9절 M1~M4·M6·M7, 11절 A6·A13·A26·A27·A33. **맵 설계 원본: [들판 맵 설계](../../game/maps/들판.md)**(1-1~1-10 표). 앞 기능 [F14](../f14-stage/plan.md)(스테이지·구역·웨이브 스키마, 걸어가기/바로 놓기), [F15](../f15-shop/plan.md)(상점 표·경험치), [F16](../f16-map/plan.md)(지역 데이터·지도 해금·`StageRepository.Has`). PPT 대조 [ppt-대조-2026-11-30](../../game/ppt-대조-2026-11-30.md). 참고 게임 분석은 쓰지 않는다.
- 작업 규모: **L1** — 데이터 추가가 중심이고(스테이지 9·몬스터 4·상점 표 1·배경 18), 스키마·세이브 형식·DI는 바꾸지 않는다. 새 검사 도구(`tools/stage_balance.py`)와 에디터 전용 측정 진입점을 더하므로 L0이 아니다(`.ai/rules/work-levels.md` L1 "검사 도입"). 설계 검토(design-reviewer) 없음, 마감 리뷰 한 번.

## 목표

들판 지역 10개 스테이지를 끝까지 플레이할 수 있게 한다. 맵마다 갈림이 다르고(E12), 구역 안 난이도는 M6 곡선, 지역 안 난이도는 뒤로 갈수록 오르며(M4), 10번째 스테이지에서 지역 보스를 쓰러뜨린다(S19). 콘텐츠는 데이터 파일 추가로만 들어간다.

## 참고 분석 요약

없음 — 수치와 배치는 게임 기획서(PPT 26·36·37쪽을 옮긴 M6·S3·A13)와 지금 1-1 데이터·F14 측정(1-1 전투 259~271초, 시드 3개 모두 승리)에서 정했다.

## 적용안

- **확장**: F14 스테이지 스키마와 F16 지역 데이터를 그대로 쓴다. `meadow.json`의 `stages`는 이미 `stage_1_1`~`stage_1_10`과 `bossStage` `stage_1_10`을 갖고 있어 고치지 않는다. 파일이 생기면 F16 지도가 그 칸을 "준비됨"으로 본다(`StageRepository.Has`).
- **맵 9개**: [들판.md](../../game/maps/들판.md) 2절 표대로 `Data/Stage/stage_1_2.json`~`stage_1_10.json`. 1-2~1-4 짧은 맵(본길 3 + 막다른 1 + 보스), 1-5~1-10 긴 맵(본길 5 + 막다른 2 + 보스, 구역 8개 — 데이터 검사의 구역 상한 8 안). 1-1은 고치지 않는다.
- **보스**: 맵 보스 3종을 새 몬스터 파일로(`slime_chief`·`mushroom_chief`·`rock_chief`), 지역 보스 `meadow_lord`(들판의 군주) 1종. 모두 지금 그림 키를 쓰고 크기·색·체력·패턴만 다르다(들판.md 1.4절). 지역 보스 구별은 스테이지 `bossKind` `regionBoss`(칸은 이미 있다). 몬스터 스키마·보스 패턴 종류(`roar`·`summon`)는 그대로 — 지금 형식으로 충분하므로 새 유형 코드를 만들지 않는다.
- **상점**: 1-2·1-3은 `shop_1_1`, 1-4~1-10은 새 `shop_1_4`(`gradeWeights` `[80, 20, 0, 0, 0]`, 나머지는 `shop_1_1`과 같다 — M7 구간).
- **배경**: 스테이지마다 배경 파일 한 쌍을 기존 도구 `tools/map_pcg/bake_stage.py`로 굽는다(스테이지 id 씨앗, 지금 그림·소품만, 유료 생성 없음). 1-1 배경을 다시 쓰지 않는 이유: 긴 맵은 x 범위가 0~134로 1-1 배경(x -20~110)보다 길고, 같은 배경을 쓰면 구역 배경 키(다리·바위숲·야영 깃발)가 구역 자리와 맞지 않는다.
- **수치 시작값과 조정**: 체력·피해 배수, 보스 기본 체력은 시작값이다. 봇 측정(AC9~AC11)이 범위를 벗어나면 그 스테이지의 `hpScale`·`damageScale`(웨이브 안 비율은 유지하고 배수 B·D를 바꾼다)과 보스 `hp`만 고치고, 고친 값을 들판.md 표에도 같이 고친다. 구역 수·이어짐·마리 수·종류·방향은 고치지 않는다. 한 스테이지에 조정 2회로도 안 맞으면 멈추고 열린 질문으로 올린다(`AGENTS.md` 반복 상한).
- **측정 방법**: 스테이지마다 지도에서 그 칸을 열린 상태로 골라 출전하고 명령 봇(`Command | Map`)으로 끝까지 돈다. 대원은 그 스테이지의 `recommendedLevel`, 배낭은 시작 아이템만(상점 구매 없음 — 측정 조건을 고정한다). 판정용 임시 저장 폴더(F15 계약, `PlayableProbe.IsTempSave`)에서만 진행을 바꾼다(`.ai/rules/test-cheats.md` 규칙 7).
- **버릴 것**: 숲길·밤의 고원 데이터, 아레나, 지역 빛(S12), 지도 화면 변경(F18), 사람용 치트 버튼(열린 질문 3).

### 측정 진입점과 계산 (경계까지)

- `ProgressService.ApplyMeasureProgress(string stageId)` — 새 partial 파일 `Features/Progress/Service/ProgressService.Measure.cs`, 파일 전체 `#if UNITY_EDITOR`. 진행 스냅샷을 받아 ① 출전 대원 모두 영웅 레벨 = 그 스테이지 `recommendedLevel`, 경험치 0 ② 깬 목록 = 그 스테이지가 속한 지역 `stages`에서 그 스테이지 **앞**의 id 전부(그 스테이지는 넣지 않는다, 앞 지역이 있으면 그 지역 10개도) ③ 영혼석·배낭은 그대로 — 를 `Snapshot()`으로 받은 복사본에 고친 뒤 기존 `Commit(next)`(저장 → 모델 반영, F15)로 반영한다. `ProgressService` 선언에 `partial` 한 낱말만 더한다. 두 번 불러도 결과가 같다. 지역·스테이지 id는 데이터에서 읽는다(코드에 id 없음).
- `PlayableProbe.Balance.cs`(새 partial, `#if UNITY_EDITOR`): `UseMeasureProgress(string stageId)` — `IsTempSave`가 거짓이면 경고 로그 + 아무것도 하지 않음, 참이면 위 서비스 호출 후 지도 다시 그리기(F16 기존 길). `PartyHpSum`(대원 `Hp` 합, 쓰러진 대원 0), `PartyMaxHpSum`(`MaxHp` 합).
- 결과 줄(측정 경로가 `Logs/playable/f17-balance-<stageId>-<seed>.txt`에 쓴다): `stage=<id> seed=<n> outcome=<Win|Lose> battleSeconds=<초> aliveCount=<n> hpSum=<f> maxHpSum=<f>`.
- 판정(`tools/stage_balance.py judge`), 시드 101·202·303:
  - M3: 스테이지마다 `outcome=Win` 2개 이상.
  - M1: 이긴 판의 `battleSeconds` 평균이 240 이상 420 이하(양 끝 포함).
  - M4: 남은 HP 비율 r = 세 판의 (`hpSum` ÷ `maxHpSum`) 평균(진 판은 0). 지역 순서로 r(1-N) ≤ 0.95 × r(1-(N-1)), N = 2..10(같으면 통과). 1-1도 같은 조건(레벨 1, 시작 아이템)으로 잰다.
  - 결과 파일이 하나라도 없거나 줄 형식이 틀리면 판정하지 않고 종료 코드 2(`CANNOT-RUN`).

## 데이터 스키마

스키마 변경 없음. 새 파일과 값만 더한다.

| 위치 | 이름 | 필드 | 타입 | 키/기본값 | 쓰는 쪽 → 읽는 쪽 |
|---|---|---|---|---|---|
| JSON | `Data/Stage/stage_1_2.json`~`stage_1_10.json` (새 9개) | F14·F16 스테이지 칸 전부 | 기존 | 들판.md 1.6절·2절 표 | 기획 → `StageRepository`, 지도, 전투 |
| JSON | `Data/Monster/slime_chief·mushroom_chief·rock_chief·meadow_lord.json` (새 4개) | 기존 몬스터 칸 + `boss` | 기존 | 들판.md 1.4절 표 | 기획 → `MonsterRepository` |
| JSON | `Data/Shop/shop_1_4.json` (새) | 기존 상점 표 칸 | 기존 | `shop_1_1` 복사, `gradeWeights` `[80, 20, 0, 0, 0]` | 기획 → `ShopRulesRepository` |
| JSON | `Data/Field/Stage/stage_1_N_layout.json`·`_height.json` (새 18개) | 기존 배경 형식 | 기존 | `bake_stage.py` 출력 | 도구 → 장면 배경 |
| JSON | `Data/Region/meadow.json` | `stages`, `bossStage` | 기존 | 그대로(이미 10개) | — |
| 세이브 | 없음 | — | — | 측정 진입점은 기존 진행 칸(레벨·경험치·깬 목록)만 쓴다 | — |
| 서버 | 없음 | — | — | — | — |

## 클라 변경

- 데이터: 위 표의 새 파일 32개(+ `.meta`는 Unity가 만든다).
- `Features/Progress/Service/ProgressService.Measure.cs`(새, 에디터 전용) — 측정 진행 적용("측정 진입점" 절).
- `App/PlayableProbe.Balance.cs`(새, 에디터 전용) — `UseMeasureProgress`, `PartyHpSum`, `PartyMaxHpSum`.
- 게임 런타임 코드 변경 없음(보스 패턴·지역 보스·긴 맵은 지금 코드가 데이터로 받는다). 구현 중 런타임 코드를 고쳐야 하는 것이 나오면 멈추고 보고한다.
- 도구:
  - `tools/check_data.py`: 스테이지가 지역 `bossStage`이면 `bossKind` `regionBoss`, 아니면 `boss` — 어긋나면 오류. 자체 시험에 반례 2개.
  - `tools/stage_balance.py`(새, 에디터 없이 도는 파이썬): `data`(아래 규칙 검사 + `--doc docs/game/maps/들판.md` 표와 데이터 대조), `route`(측정 경로 `tools/playable/f17-balance.json` 생성), `judge <폴더>`(봇 결과 판정), `--self-test`. 종료 코드 0 통과 / 1 목표 밖 / 2 돌릴 수 없음.
  - `data` 규칙(지역 순서의 일반 스테이지마다, 시험판 제외): ① A13 모양(order 1~4: main 3·deadend 1, 5~10: main 5·deadend 2, boss 1) ② M6 — 본길 구역 i(1..n, 보스 = n): i = 1이면 웨이브 적 수 3~5·일반 적 배수 = 1.0, 1 < i < n이면 5~8·1.3~1.6, i = n이면 8~12·1.8~2.0(배수 = 일반 적 `hpScale` ÷ 그 스테이지 z1 첫 웨이브 `hpScale`, 소수 둘째 자리 반올림 뒤 비교, 양 끝 포함), 중반 구역마다 근접·원거리가 같이 있는 웨이브와 `both` 1개 이상 ③ S3 — 1구역 웨이브마다 몬스터 한 종류, 모든 웨이브에서 돌진·자폭 행동이 둘 다 있으면 오류(보스 행동 포함) ④ 막다른 구역 보물 영혼석 > 0·진열 칸 1 ⑤ M4 데이터 — z1 첫 웨이브 `hpScale`이 지역 순서로 엄격히 오른다 ⑥ `--doc`: 구역(id·종류·열·줄·이어짐·x·길이·배경·보물)과 웨이브(몬스터·수·방향)가 들판.md 표와 같다(배수는 조정 가능하므로 대조하지 않는다). 1-1도 같은 검사를 통과한다(들판.md 1-1 절).
  - `route`가 만드는 경로(스테이지 × 시드마다 같은 묶음): `do: StopBot(); ReloadWithStage(id)` → `wait: Screen == "Lobby" && StageId == id` → `do: UseMeasureProgress(id); UseRunSettings(seed, 1f); PressLobbyToMap()` → `wait: Screen == "StageMap"`, `expect: StageMapState(id) == "Open" && IsStageReady(id)` → `do: TapStageMapSlot(id); PressStageMapDepart(); StartBot(Command | Map)` → `wait: Screen == "Battle" && StageId == id && ZoneOrder == 1 && Wave == 1` → `wait: Screen == "Result"`(timeout 900) → 결과 줄 기록. 맨 앞에 G1(로비·`IsTempSave`). `--stages`로 일부만 고를 수 있다.
- 판정 경로 `tools/playable/route.json`: G6·G6-next의 1-2 기대만 바꾼다(기존 테스트 절).

## 서버 변경과 API 계약

없음 — 기기 안 저장 게임이고 F17은 콘텐츠 데이터만 더한다.

## 수용 기준

| 번호 | 기준 (확인할 수 있는 문장) | 확인 방법 | 확인 절차 |
|---|---|---|---|
| AC1 | 스테이지 9개·몬스터 4개·상점 표 1개·배경 18개가 들어가고 데이터 검사가 통과한다(스테이지 11개 = 일반 10 + 시험판 1) | 자동 테스트 | `python3 -B ./tools/check_data.py` exit 0, 출력에 `스테이지 11개` |
| AC2 | `bossKind` 검사: 지금 데이터 통과, 반례(1-10을 `boss`로, 1-5를 `regionBoss`로)에서 0이 아닌 종료 코드 | 자동 테스트 | `python3 -B ./tools/check_data.py --self-test` exit 0(반례 2개 추가) |
| AC3 | 맵 규칙 검사: 1-1~1-10이 A13 모양·M6 곡선·S3 배치·막다른 구역 보물·B 증가를 지키고, 반례(모양 개수 틀림, 1구역 두 종류, 중반 구역 배수 1.7, 보스 구역 적 13, 한 웨이브에 멧돼지+복어, 돌진 보스 웨이브에 멧돼지, 막다른 구역 영혼석 0, B가 앞 스테이지와 같음)마다 실패 | 자동 테스트 | `python3 -B ./tools/stage_balance.py data` exit 0, `python3 -B ./tools/stage_balance.py --self-test` exit 0 |
| AC4 | 데이터가 설계 문서 표와 같다: 9개 스테이지의 구역(종류·맵 칸·이어짐·x·길이·배경·보물)과 웨이브(몬스터·수·방향)가 들판.md와 한 칸도 다르지 않고, 1-1도 들판.md의 옮겨 적은 표와 같다 | 자동 테스트 | `python3 -B ./tools/stage_balance.py data --doc docs/game/maps/들판.md` exit 0 |
| AC5 | 들판 10개 스테이지가 실제 저장소로 읽히고, 웨이브의 모든 몬스터 id가 몬스터 저장소에 있고, 보스 구역 마지막 웨이브에 `boss` 블록이 있는 몬스터가 하나 있고, 배경 파일 두 개가 읽힌다 | 자동 테스트 | `python3 -B ./tools/run_tests.py --filter StageDataLoadTests` — 새 `MeadowStagesLoad`(지역 `stages`를 돌며 `StageRepository.Get`·`MonsterRepository.Get`·배경 파일 로드) |
| AC6 | 보스 목록이 5개(`boar_chief`·`slime_chief`·`mushroom_chief`·`rock_chief`·`meadow_lord`)이고, 새 보스의 `sprite`는 일반 몬스터 5종의 그림 키 중 하나이며, `meadow_lord`는 `bossKind` `regionBoss`인 스테이지에만, 맵 보스는 `boss` 스테이지에만 나온다 | 자동 테스트 | `python3 -B ./tools/run_tests.py --filter MonsterDataTests` (기대 변경 허용 1 + 새 `RegionBossOnlyInRegionBossStage`) |
| AC7 | 측정 진행: `ApplyMeasureProgress("stage_1_5")` 뒤 대원 4명 레벨 5·경험치 0, 깬 목록 = 1-1~1-4, 영혼석·배낭 그대로. 같은 호출 두 번 = 한 번. 저장 → 다시 불러온 상태가 호출 직후와 같다. 지역 2개 × 스테이지 3개 가짜 데이터에서 2지역 1번 칸이면 깬 목록 = 1지역 3개 | 자동 테스트 | `python3 -B ./tools/run_tests.py --filter MeasureProgressTests`(F15 가짜 파일 시스템) |
| AC8 | 측정 진입점이 빌드에 없다: `UseMeasureProgress`·`ApplyMeasureProgress`가 나오는 코드가 모두 `#if UNITY_EDITOR` 안이다. 임시 저장이 아니면 `UseMeasureProgress`는 경고만 남기고 진행을 바꾸지 않는다 | 자동 테스트 | `python3 -B ./tools/run_tests.py --filter MeasureProgressTests`(소스 검사 케이스 포함) |
| AC9 | 측정 경로 형식: 생성한 `f17-balance.json`이 실행기 검사를 통과하고, 판정기가 결과 파일 없음·줄 형식 틀림에서 종료 코드 2, 맞는 가짜 결과에서 0, M3·M1·M4 각 반례에서 1 | 자동 테스트 | `python3 -B ./tools/stage_balance.py route` 뒤 `python3 -B ./tools/playable.py --route tools/playable/f17-balance.json --check` OK, `python3 -B ./tools/stage_balance.py --self-test` exit 0 |
| AC10 | 1-1~1-10 모두 지도에서 열린 칸으로 골라 출전하면 그 스테이지 전투가 시작되고(구역 1 웨이브 1), 명령 봇으로 시드 3개 중 2개 이상 이긴다(M3) | 플레이 | `python3 -B ./tools/playable.py --route tools/playable/f17-balance.json` 종료 0, 뒤이어 `python3 -B ./tools/stage_balance.py judge Logs/playable` 의 M3 줄 10개 OK |
| AC11 | 이긴 판 전투 시간 평균이 스테이지마다 240~420초(M1) | 플레이 | AC10 같은 실행의 `judge` M1 줄 10개 OK |
| AC12 | 남은 HP 비율이 지역 순서로 매번 5% 이상 줄어든다(M4, "측정 진입점과 계산" 절) | 플레이 | AC10 같은 실행의 `judge` M4 줄 9개 OK, 보고에 스테이지별 승리 수·r·평균 전투 시간 표 |
| AC13 | 긴 맵과 지역 보스 화면: 1-5 구역 맵에 칸 8개(본길 6 + 위로 갈라진 2), 1-10 보스 구역에서 들판의 군주가 우두머리 멧돼지보다 크고 다른 색이며, 두 스테이지 모두 마지막 구역(보스·d2)까지 땅·배경이 이어진다. 캡처를 직접 열어 본다 | 플레이 | 짧은 Play: 측정 진입점으로 1-5·1-10 출전 → 구역 맵 캡처, 1-10 보스 웨이브 캡처, 1-5 d2 캡처(`Temp/f17/` 저장, 보고에 본 캡처 목록) |
| AC14 | 구역 맵(칸 8개)이 노치 기기에서 가려지지 않고 9:19.5·9:21·3:4 화면에서 칸·글자가 잘리거나 겹치지 않는다 | 플레이 | AC13 실행에서 구역 맵 `per_size` 캡처(F14 판정 경로의 구역 맵 안전 영역·겹침 확인식과 같은 식) |
| AC15 | 판정 경로 전체 통과(G1~G7, G6에서 1-2가 준비된 열린 칸) | 플레이 | `python3 -B ./tools/playable.py` 종료 코드 0 |
| AC16 | 콘텐츠가 데이터로만 들어갔다: 게임 코드에 스테이지·지역·보스 id가 없다 | 자동 테스트 | `grep -rnE --exclude='PlayableProbe*.cs' 'stage_[0-9]|"meadow"|_chief|meadow_lord' Assets/Game/02.Scripts` 0줄 |
| AC17 | 테스트 전체 통과 | 자동 테스트 | `python3 -B ./tools/run_tests.py` → `TESTS: PASS n/n` |

### 기존 테스트

건드리는 흐름(스테이지 데이터 로드, 몬스터 목록, 지도 칸 준비 상태, 상점 표, 지형 계약)의 테스트를 `grep -rn "stage_1_2\|준비 중\|IsReady\|ReadyLabel\|MonsterDataList\|new RegionRepository(\|shop_1_1\|StageRepository("` (`Assets/Game/Tests/EditMode`, `tools/playable`)로 찾아 마지막 기대를 새 데이터와 대조했다.

- 기대가 그대로인 것: `StageMapTests`·`StageMapServiceTests`(가짜 저장소 — `Has`를 가짜로 줌), `ShopProgressTests`(`shop_1_1`·`stage_1_1` 그대로), `TerrainDataContractTests`(`run_rules.stageId` = `stage_1_1` 그대로), `StageDataLoadTests`·`ZoneMapServiceTests`·`ZoneMapPresenterTests`·`RunStageFlowTests`(1-1 시험판), `MonsterDataTests.WavesHaveSpawnFields`(1-1), `BossPatternTests`(`boar_chief` 그대로), `f14-balance.json`(1-1).
- 앞 기능(F14~F16)은 구현돼 있어 테스트를 직접 열었다.

기대 변경 허용(이 목록에 있는 것만 구현 단계가 기대값을 고칠 수 있다):

| 테스트 | 지금 기대(끝 상태·값) | 새 기대 | 이유(기획서 절) |
|---|---|---|---|
| `StageMapScreenTests.LabelsAndVisibleControlsFollowSelectionAndClearHistory` (144~146줄) | 1-1을 깬 뒤 `Slots[1]`(1-2): `ReadyLabelVisible` 참, 상태 글자 `준비 중`, `Info/Level` 숨김 | 1-2: `ReadyLabelVisible` 거짓, 상태 글자 `열림`, `Info/Level` 보임 `추천 레벨 2`, `Depart.interactable` 참. "준비 중" 확인은 깬 목록에 들판 10개를 넣은 뒤 `Slots[10]`(2-1)을 골라 `ReadyLabelVisible` 참·`준비 중`·`Info/Level` 숨김으로 옮긴다 | 적용안 — 1-2 데이터 파일이 생겨 F16 규칙상 준비된 칸 |
| `MonsterDataTests.FiveMonstersOnePerBehavior` (13줄) | 보스 목록 = `["boar_chief"]` | 보스 목록 = 5개(`AreEquivalent`: `boar_chief`, `slime_chief`, `mushroom_chief`, `rock_chief`, `meadow_lord`). 일반 몬스터 5종·행동·나머지 단언은 그대로 | 적용안 — 보스 |
| 판정 경로 `route.json` G6 (336줄 `expect`) | `IsMapSlotReadyLabelVisible("stage_1_2")` 참, `!IsStageReady("stage_1_2")` | `!IsMapSlotReadyLabelVisible("stage_1_2")`, `IsStageReady("stage_1_2")`. 나머지 식 그대로 | 적용안 — 1-2 준비됨 |
| 판정 경로 `route.json` G6-next (348~350줄) | 이름 `열린 준비 중 칸`, 1-2를 고르면 `!CanPressStageMapDepart`·상태 글자 `준비 중` | 이름 `열린 1-2 칸`, `CanPressStageMapDepart`·상태 글자 `열림`·`StageMapDepartText == "출전"`(누르지 않는다) | 적용안 — 1-2 준비됨 |

## 열린 질문

1. 상점 진열 표: M7은 1-1~1-3 "일반 100%"인데 지금 `shop_1_1`은 `[70, 25, 5, 0, 0]`(F15 값)이다. F17은 `shop_1_1`을 그대로 두고 1-4부터 `[80, 20, 0, 0, 0]`을 쓴다. M7대로 `shop_1_1`도 바꿀까요? (게임 기획서 13절 "상점 진열 등급표 확정"과 같은 질문)
2. M4 "남은 HP 합"을 대원 최대 HP 대비 비율로 쟀다(레벨이 오르면 최대 HP가 올라 합 그대로는 비교가 어렵다). 이 해석이 맞는지.
3. 사람이 1-10까지 바로 들어가 보는 테스트용 치트 버튼(`.ai/rules/test-cheats.md`)은 프로젝트에 아직 없다. F17은 판정용 측정 진입점만 만든다. 치트 버튼을 따로 만들지(후속 기능 제안).
4. 짧은 맵은 갈릴 수 있는 칸이 3곳뿐이라 1-1과 1-4의 갈림 칸이 같다(z2). 괜찮은지, 아니면 1-4를 긴 맵으로 당길지(A13 가정).
