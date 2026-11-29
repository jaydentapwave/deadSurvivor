# F11 옆 시점 전투 화면 기획서

- 상태: 승인 (2026-11-30, 디렉터가 게임 단위 진행 규칙으로 대신 — 시작 전 승인 11-30 범위 안 확인. L2 설계 검토 Codex PASS(Q6). 1단계 시도 5)
- 서버 필요: 아니오
- 관련 문서: [게임 기획서](../../game/gdd.md) v3 F11(S4 일부, V2, C1·C7 형식), 0.1절 E1·E4·E5·E10·E12, 가정 A13·A20·A25·A30·A31·A33. 판정 단계 G1·G2·G3(F11 몫까지, 4절). [방향 기록](../../game/direction.md) D3. [아트 기준서](../../art/아트-기준서.md) 3.1·3.2·K30~K32·3.14(K50). [현재상태](../../현재상태.md) "횡스크롤 전환 때 다시 볼 것". 참고 분석 `docs/research/battleheart-분석-2026-11-29.md`(읽기 전용, 비교 참고만)
- 구현 작업 규모: **L2** — 대원 좌표의 주인이 `PartyMoveService`(조이스틱)에서 새 `ZoneTravelService`로 바뀌고(상태 소유권), 새 데이터 스키마 2종(스테이지·지역), 원근 카메라의 각·거리·초점 계산이 바뀐다. 결과가 달라지는 계산이 셋(이동 상태 전이, 카메라·길 경계 기하, 화면 틀(거리·초점) 계산)이라 work-levels 기준으로도 **구현 전 `design-reviewer` 설계 검토가 필요하다.**
- 구현: Codex(다음 단계는 이 기획서만 읽는다). 마감 리뷰: Opus(모델 역할 분담)

## 목표
전투 화면을 위에서 내려다보는 들판에서 **낮은 옆 시점의 가로로 긴 맵**으로 바꾼다. 스테이지 1-1이 구역 4개로 옆으로 이어지고, 대원 4명이 한 구역에 서 있다가 다음 구역으로 걸어가며 카메라가 따라간다.
스테이지·지역을 데이터(스테이지마다 파일 하나)로 읽게 해, F14가 웨이브·구역 연결·막다른 구역을 칸만 채워 붙일 수 있게 한다. 옛 조이스틱 이동·진형·첫 원정 튜토리얼 코드는 지운다(A31).

## 참고 분석 요약
- 전장은 화면 하나 크기이고 적이 화면 양옆에서 들어온다 (관찰·기억 표기, `docs/research/battleheart-분석-2026-11-29.md` 24행). → 우리: 구역 하나를 16:9 화면 폭에 맞추고(4절 C), 대원은 구역 가운데에 선다.
- 영웅을 탭해 선을 긋는 조작, 화면 아래 스킬 버튼 (관찰, 같은 문서 28·30행). → F12·F13 몫. F11은 아래 카드 줄의 자리만 둔다.
- 참고 게임은 한 화면 고정 전장을 장소 선택으로 바꾸고, 걸어가는 연출은 확인되지 않음 (미확인). → 우리는 E4·B7대로 맵이 옆으로 이어지고 원정대가 걸어서 옮긴다(참고 대비 이동 연출이 더 있다).
- 참고 게임의 그림·수치·이름은 옮기지 않는다. 아래 수치는 모두 우리 기준서(3.1 축척, K50)에서 계산했다.

## 적용안

### 가져올 것 / 버릴 것 / 바꿀 것
- 가져올 것: HD-2D 배경 렌더(`HD2DBackgroundRig`, 지형 메시, 이미 들어 있는 모델 — `Models/HD2D/Scenery`의 나무 3·덤불 2·바위 2·돌 2·풀 2·꽃 3·담 2, `Models/HD2D/Bridge.fbx`·`Tent.fbx` — 와 깃발 그림 `flag_01`, 재질), 세운 도트 판(`TiltedViewMath.UprightRotation`), 대원 `*_dq_right` 그림, 원근 카메라(`TiltedCameraRig` 세로 시야각 20° 고정, `PerspectiveFrame` 투영 스냅샷, 세운 판 투영 `ApplyProjection`·`SnapCard`), v1 전투·몬스터·웨이브·정비·결과 흐름(뒤 기능이 바꿀 때까지 그대로 돈다)
- 버릴 것: 조이스틱·WASD 원정대 이동, 진형 3종과 정비 화면의 진형 고르기, 마름모 들판 경계, 첫 원정 튜토리얼(아래 "옛 코드 정리" 절)
- 바꿀 것: 원근 카메라의 내려다보는 각·초점의 화면 높이·화면이 좁을 때의 거리·가로 따라가기(A절), 들판 → 가로 스트립 맵(B절), 대원 자리 → 구역 자리와 구역 이동(D절), 대원 방향 → 오른쪽 그림 + 좌우 반전(E절), 전투 화면 위·아래 UI(F절)

### 기존 시스템과의 관계
확장 + 교체. `RunService`·전투·몬스터·가방은 그대로 두고, 대원 좌표를 쓰는 쪽을 `PartyMoveService` → 새 `Features/Stage/Service/ZoneTravelService`로 바꾼다. 몬스터가 쓰던 마름모 경계(`PartyMoveMath.ClampToDiamond` + `FieldCells`)는 스테이지 길 사각형 하나(`StageLaneMath.ClampToLane`)로 바꾼다. 새 도메인 `Features/Stage/`(스테이지·지역 데이터, 구역 이동)를 더한다. 스테이지 선택·지도(F16)와 웨이브 데이터(F14)는 칸만 정한다.

### A. 카메라 (V2, E4)

지금 Main 전투 카메라는 **원근**이다(DQ HD-2D 화면 합침, `af2e8b30`): `TiltedCameraRig`가 세로 시야각 20°(기준서 K30)로 고정하고, 위치 = 초점 + 월드 위 `FocusHeight`(0.95m) − 앞 × `Distance`, 거리 `DQDistance` 31.896974m, 각 18°(`view_rules.json`). 픽셀 단위 `Scale = round(H ÷ (2·tan10°·Distance·48))`은 도트 판 맞춤(`SnapCard`)에 쓴다. F11은 **원근·20°를 그대로 두고** 옆 시점(E4)에 필요한 값만 바꾼다. 값은 `Data/View/view_rules.json`.

| 값 | 지금 | F11 | 이유 |
|---|---|---|---|
| 세로 시야각 | 20°(코드 고정) | 20° 그대로 | 기준서 K30 |
| `tiltDegrees`(내려다보는 각, K31) | 18 | **15** | 판 A 18°보다 낮춰 옆 시점으로. 15°에서도 화면 맨 위 시선이 수평 아래 5°라 화면 네 모서리가 모두 땅에 닿는다(`FloorViewBounds`가 지금 식 그대로 돈다). 12° 이하는 맨 위 시선이 땅에 닿는 거리(약 200m)가 `farClip` 180m를 넘어 `FloorViewBounds`가 예외를 던지므로 고르지 않았다 |
| `distance`(초점까지, 시선 방향) | 31.896974 | **31.896974 그대로**(가로가 좁은 화면만 아래 `fitWidthMeters` 식으로 늘린다) | 기준서 3.1 거리 계산 행의 식에서 판이 카메라를 마주 보는 경우(`UprightRotation(tilt)`로 판을 카메라 각만큼 세우므로 cos 항 = 1): `1 ÷ (2·tan10°·0.0889)` = 31.897m → 1m 판 = 화면 세로 8.9%(K32). 각을 바꿔도 이 값은 바뀌지 않는다. 기준서 식의 `cos(각)`을 그대로 넣으면 15°에서 30.81m(판이 수직일 때의 값, 인물 3.5% 커짐)인데, 우리 판은 수직이 아니라 카메라를 마주 본다 |
| `nearClip` / `farClip` | 0.1 / 180 | 그대로 | 15°에서 화면 맨 위 땅까지 시선 깊이 104m(16:9)·139m(4:3) < 180 |
| `focusScreenY`(새 칸) | 없음(땅 초점이 화면 세로 약 42% — 18°·`FocusHeight` 0.95의 결과) | **0.41** | 길 가운데 땅(초점)을 화면 아래에서 41%에 둔다. 그래야 길 앞 끝(초점 앞 6m)이 22.31%(16:9)로 아래 카드 줄(0~20%) 위에 남는다 |
| `fitWidthMeters`(새 칸) | 없음 | **20** | 초점 깊이에서 화면 폭에 20m(구역 최대 길이)가 들어가게 거리를 늘리는 하한 |

- 거리: `Distance = max(distance, fitWidthMeters ÷ (2·tan10°·aspect))`. 16:9 이상 넓은 화면은 31.90m 그대로, 4:3은 42.535m. 순수 함수 `SideCameraMath.Distance(baseDistance, fitWidthMeters, aspect)`. `UpdateScreen(width, height)`가 화면 크기가 바뀔 때 다시 계산하고 `Scale`도 그 거리로 다시 계산한다(지금 식 그대로).
- 초점 높이: 지금 식(초점 + 월드 위 `FocusHeight` − 앞 × `Distance`)에 **카메라 위쪽으로 `ScreenShift`만큼 더 옮기는 항**을 더한다. `ScreenShift = −FocusHeight·cosθ − (focusScreenY − 0.5)·2·tan10°·(Distance + FocusHeight·sinθ)` — 땅 초점이 정확히 화면 세로 `focusScreenY`에 오는 닫힌 식(카메라 위쪽 이동은 깊이를 바꾸지 않는다). 15°에서 16:9·19.5:9·21:9 **0.103m**, 4:3 **0.440m**(4:3은 거리가 42.535m로 늘어 이 항이 커진다. 시도 3의 0.114m는 틀린 값 — 그 값이면 땅 초점이 화면 세로 약 43.2%, 1536줄에서 약 33px 위에 놓인다). 순수 함수 `SideCameraMath.ScreenShift(tiltDegrees, distance, focusHeight, focusScreenY)`. 새 메서드 `TiltedCameraRig.SetFraming(focusScreenY, fitWidthMeters)`로 켠다 — 부르지 않으면 `ScreenShift` 0, 거리 그대로라 지금 장면·룩데브·테스트의 카메라는 바뀌지 않는다.
- 가로 따라가기: 초점 x = `SideCameraMath.FocusX(anchorX, xMin, xMax, halfW)` = `clamp(anchorX, xMin + halfW, xMax − halfW)`, `halfW = tan10°·Distance·aspect`(초점 깊이의 화면 반폭). 스테이지가 화면보다 짧으면 `(xMin + xMax) ÷ 2`. `anchorX`는 D절의 원정대 기준점. 깊이(z)는 따라가지 않는다(`laneCenterZ` 고정). 초점 y(높이)는 지금처럼 그 점의 지형 높이.
- 흔들림(`SetShakeOffset`)과 초점은 지금처럼 순서와 상관없이 같은 위치가 된다(`ScreenShift`는 흔들림과 따로 더한다).
- `PixelScaleMath`와 `ViewRulesData.GameplayHalfExtent`(예전 배율 식으로 잡은 v1 생성·재배치의 논리 범위 — 카메라 투영과 따로 논다)는 F11에서 바꾸지 않는다. 생성·재배치 규칙은 F14가 바꾼다.

계산 결과(원근 투영 — `PerspectiveFrame.Project`와 같은 식, 평지, 흔들림 0, 세로 시야각 20°, 15°, `FocusHeight` 0.95m, `focusScreenY` 0.41, 길 깊이 12m(z −6~+6), 대원 키 56칸 = 1.167m(K50), 판은 카메라를 마주 봄. 길 위 z 지점의 카메라 깊이 = `D + 0.95·sin15° + z·cos15°`. 계산 스크립트 `.director/evidence/20261130-f11-sideview/1/4/camera-calc.py`, 설계 검토 `f11-design-r001.md` 재계산과 소수 둘째 자리까지 같음):

| 화면 | 거리 D | `ScreenShift` | `FocusX` 반폭 | 대원 키(길 앞 끝 / 가운데 / 뒤 끝) | 1m 판(가운데) | 몬스터 0.38~1.2m(가운데) | 길 띠(화면 세로, 아래 / 위) |
|---|---|---|---|---|---|---|---|
| 1920×1080 (16:9) | 31.901m | 0.103m | 10.000m | 12.55 / 10.29 / 8.72% | 8.82% | 3.35~10.59% | 22.31 / 53.98% |
| 2340×1080 (19.5:9) | 31.897m | 0.103m | 12.186m | 12.56 / 10.29 / 8.72% | 8.82% | 3.35~10.59% | 22.31 / 53.98% |
| 2520×1080 (21:9, 가장 넓은 가로) | 31.897m | 0.103m | 13.123m | 12.56 / 10.29 / 8.72% | 8.82% | 3.35~10.59% | 22.31 / 53.98% |
| 2048×1536 (4:3) | 42.535m | 0.440m | 10.000m | 8.94 / 7.73 / 6.81% | 6.63% | 2.52~7.95% | 27.68 / 51.14% |

- 16:9 거리는 폭 하한이 걸려 31.900960m(기본 31.896973m와 0.004m 차, AC6 거리 허용차 ±0.01 안). AC6의 목표값은 이 표의 값 그대로다(대원 가운데 16:9 10.29%·4:3 7.73% ±0.2%p, 길 띠 22.31·53.98% ±0.5%p, 땅 초점 41% ±0.5px). 시도 3 표의 10.4%·22.1~54.1%·4:3 7.8%는 `FocusHeight` 항을 빼고 계산한 값이라 이 표로 바꿨다 — 둘 다 이 허용차 안이지만 AC6은 이 표 값을 쓴다.
- 1m 판 8.82%는 K32 8.9%와 0.08%p 차(땅 초점 높이를 41%로 낮춰 초점 깊이가 0.95·sin15°만큼 늘어난 결과). 기준서와 다른 점으로 보지 않는다(K32 관찰 범위 8.5~10.5% 안).
- 원근이라 비율은 화면 높이(픽셀)와 상관없고 화면비만 따른다. 도트 한 칸은 1080줄에서 2px(`Scale` 2), 4:3 1536줄에서도 `Scale` 2.
- 화면 맨 위 시선이 닿는 땅: 초점 뒤 약 75.6m(16:9·21:9)·100.6m(4:3), 평면 교점 깊이 105.1~139.9m < `farClip` 180m. 화면 맨 아래: 초점 앞 약 11m(16:9)·14m(4:3).
- 화면 좌우 끝(초점 x 기준 반폭): 지형 뒷끝 z 50에서 16:9 25.22m·21:9 33.10m·4:3 21.41m, z 80에서 21:9 45.02m. B절 지형·원경 범위는 이것으로 정했다.
- 참고(지금 값, 같은 식으로 계산): 18°·`ScreenShift` 0이면 땅 초점 화면 세로 42.04%, 길 띠 20.47~57.11%(앞 끝이 카드 줄 20%에 거의 닿음), 대원 키 가운데 10.28%.

### B. 스테이지 1-1 맵 (S4 일부, A13)

- 맵은 x(오른쪽 +) 방향으로 긴 스트립이다. 좌표는 미터(월드 X·Z)로 적고, 런타임은 지금처럼 `unitScale`로 바닥 좌표로 바꾼다.
- 1-1: x 0~90m, 걷는 길(lane) z −6 ~ +6m(깊이 12m). 앞 여백 0~6m, 구역 4개, 뒤 여백 84~90m. 막다른 구역 없음(A13).

| 순서 | id | 종류 | x 시작 | 길이 | 배경(`background`) | 이어진 구역 |
|---|---|---|---|---|---|---|
| 1 | `z1` | main | 6 | 18 | `meadow_path` — 흙길이 가로지르는 들판, 먼 쪽에 숲 덩어리 | z2 |
| 2 | `z2` | main | 24 | 20 | `stream_bridge` — 개울과 다리(`Bridge.fbx`), 물가 바위 | z3 |
| 3 | `z3` | main | 44 | 20 | `rocky_grove` — 바위와 나무 군락, 언덕 | z4 |
| 4 | `z4` | boss | 64 | 20 | `camp_flags` — 천막(`Tent.fbx`)·깃발(`flag_01`)·담(`wall_a/b`)이 있는 빈터 | 없음 |

- 구역 영역은 반열림 구간 `[x, x + length)`. 구역 경계 x(24, 44, 64)에는 이미 있는 깃발 그림 `flag_01`(지금 `WorldPresenter`가 들판 소품으로 세우는 것) 하나를 길 바깥 뒤쪽(z 6.5~8)에 세워 경계를 보이게 한다.
- 화면 구성은 기준서 3.2를 옆 시점에 옮긴다: 길 띠 안은 열린 땅(소품·덤불 없음), 길 뒤쪽(z 6~40)에 숲 덩어리·언덕·바위, 길 앞쪽(z −6 ~ −24)은 낮은 풀과 드문 바위만(대원 발을 가리지 않게), 맨 뒤 띠는 이미 있는 원경(산·바다)을 흐리고 푸르게. 지형이 끝나는 z 50 뒤(화면 맨 위 시선이 닿는 초점 뒤 75.6~100.6m까지)는 장면의 원경 판(`Main.unity`의 `DQ Far Backdrop` 1개·`Backdrop` 5개)을 스트립 길이에 맞춰 늘어놓아 빈 곳이 보이지 않게 한다. 원경 판은 z 80에서 21:9 화면 좌우 끝(구역 1 기준점 15 − 45.02 = x −30.0, 구역 4 기준점 74 + 45.02 = x 119.0)까지 덮는다.
- 지형·배치 파일은 스테이지마다 굽는다: `Data/Field/Stage/stage_1_1_height.json`(지금 `field_height.json`과 같은 형식, **x −20~110 × z −16~+50**, 1m 칸. 원근이라 화면 위쪽일수록 보이는 폭이 넓어진다. 가장 넓은 21:9에서 구역 1 기준점 x 15의 지형 뒷끝 z 50 화면 왼쪽 끝은 x −18.10m, 구역 4 기준점 x 74의 오른쪽 끝은 x 107.10m(A절 계산) — 여기에 2m씩 여유), `Data/Field/Stage/stage_1_1_layout.json`(지금 `field_layout.json`과 같은 형식). 굽는 도구는 지금 것(`Tools/map_pcg`, `Editor/FieldLayoutBaker.cs`)을 스트립·구역 배경을 받게 늘린다. 새 유료 생성 0.
- 걷는 길 안의 높낮이는 ±0.3m 안(기준서 3.1 "걷는 구역 0.5m 안쪽").

### C. 데이터 스키마 → 아래 "데이터 스키마" 절

### D. 대원 자리와 구역 이동 (S4 일부)

상태: `InZone(zone)` → `Traveling(from, to)` → `InZone(to)`. 주인은 `ZoneTravelService`(모델 `ZoneTravelModel`).
- **기준점의 원본은 하나다**: `ZoneTravelModel.AnchorX`(미터)가 원본이고, `ZoneTravelService`만 쓴다. 같은 걸음에서 `PartyModel.SetCenter((AnchorX, laneCenterZ) ÷ unitScale)`(바닥 단위)로 옮겨 적는다 — `PartyModel.Center`는 읽기용 사본이다. 카메라 초점(`WorldPresenter`)은 `ZoneTravelModel.AnchorX`(미터)를 읽고, 몬스터 생성 중심(`MonsterSpawnService`)은 지금처럼 `PartyModel.Center`(바닥 단위)를 읽는다. 둘은 같은 걸음에 같이 바뀌므로 어긋나지 않는다.

- 판 시작(`RunService.StartRun`): 구역 = `startZone`, 원정대 기준점 `anchorX = zone.x + zone.anchorX`(기본 `length ÷ 2`), 대원 i의 자리 = `(anchorX + partySpots[i].x, laneCenterZ + partySpots[i].z)`(캐릭터 `order` 순). 모든 대원을 자리에 바로 놓는다. 방향은 오른쪽.
- 구역 안: F11에서는 대원이 자기 자리에 서 있는다(이동 명령은 F12). v1 전투·몬스터는 지금처럼 돈다.
- **이동을 일으키는 것(F11)**: 전투 화면 위 오른쪽의 임시 버튼 "다음 구역 ▶"(`UI_ZoneHudView`). `Battle` 단계 + `InZone` + 지금 구역에 이어진 구역이 있을 때만 `interactable`. 누르면 `ZoneTravelService.TryBeginTravel(links[0])`.
  - **F14가 갈아 끼울 자리**: `ZoneTravelService.TryBeginTravel(string zoneId)`는 그대로 두고 부르는 쪽만 바꾼다(구역 클리어 → V7 맵 → 출발 버튼이 고른 구역 id). F14는 임시 버튼과 그 Presenter 줄을 지운다. 막다른 구역처럼 x가 이어지지 않는 구역으로 갈 때는 F14가 "도착 구역 입구로 바로 놓기"를 같은 메서드에 더한다(E12 "돌아오는 연출 없음").
- 이동(시뮬 걸음 `simStep`마다, `RunService.Step`의 지금 ③-1 자리): 살아 있는 대원은 `pos = MoveTowards(pos, 도착 자리, zoneTravelSpeed × dt)`. 기준점 `anchorX`도 같은 속도로 도착 구역 기준점 쪽으로 간다. 쓰러진 대원(HP 0)은 움직이지 않고 **도착하는 걸음에** 도착 자리로 옮긴다(A30: 판 안에서 살아나지 않음).
- 도착: 살아 있는 대원 모두와 기준점이 도착 자리와 **정확히 같아진 걸음**(MoveTowards라 여유 값 없음)에 `InZone(to)`가 되고 `CurrentZone`이 바뀐다. 그 걸음까지는 `CurrentZone = from`. 화면 표시(F절)도 이 값을 읽는다.
- 이동 중 버튼은 꺼져 있고 두 번째 요청은 무시한다(경고 로그 없음, 정상 흐름). 마지막 구역(`links` 비어 있음)에서는 요청을 거절하고 경고 로그.
- 이동 중에도 v1 전투·몬스터는 멈추지 않는다(웨이브·적 처리는 F14가 바꾼다). v1 웨이브 시간이 이동 중에 끝나 정비 화면으로 가면 이동은 멈춘 채 남고, 다음 웨이브 시작 때 이어서 걷는다. 그 정비 화면에서 v1 무료 부활(`ReviveService.Revive`, 정비 단계면 비용 없음)을 누르면 F11에서는 그 대원이 살아 있는 대원이 되어 다음 웨이브부터 같이 걷는다(쓰러진 대원의 "도착 걸음에 옮기기"는 그 걸음에 살아 있지 않은 대원에만). A30(판 안 부활 금지)을 적용하고 v1 무료 부활을 없애는 것은 **F14 몫**이다 — F11 테스트는 이 경우를 A30 기대로 시험하지 않는다.
- 몬스터 경계: v1 생성·이동·재배치가 쓰던 마름모 경계를 **스테이지 길 사각형** `x ∈ [xMin + edge, xMax − edge], z ∈ [laneZMin, laneZMax]`(edge = v1 `FieldEdgeMargin`)으로 바꾼다. 경계 위 점은 안(닫힌 구간). `MonsterModel.ViewCenterLimit`(카메라 밖 생성 보정)은 `SideCameraMath`가 낸 화면 사각형으로 바꾼다.
- 속도 `zoneTravelSpeed` = 3.0 m/s(`run_rules.json` 새 칸). 1-1 z1 → z2 기준점 거리 19m → 약 6.3초(추정, 판정 경로에서 잰다).

### E. 대원·몬스터 방향 (E4)

- 대원: 방향 5칸(`SpriteAtlasService.GetDirectionFrames`의 `_down`·`_downright`·`_right`·`_upright`·`_up`) 중 **`_right` 칸만**(정지 `<id>_dq_right`, 걷기·공격 프레임의 `_right` 클립) 쓰고 왼쪽은 좌우 반전. 순수 함수 `SideFacingMath.IsFlipped(lastFlipped, dx, minMove)`: `dx > minMove` → 반전 안 함, `dx < −minMove` → 반전, 그 사이는 앞 값 유지. 판 시작은 반전 안 함(오른쪽).
- 몬스터: 같은 함수로, 오른쪽 그림·클립(`RoundDQ2/Monsters`의 `_dq_right` 7장 — 5종 + 멧돼지 예고·복어 부풀기)을 쓰고, 어떤 클립에 `_right` 칸이 없으면 지금 대신 쓰는 칸(`DirectionAliasDict`)을 그대로 따른다(그림 데이터 칸은 그대로).
- 투영: 세운 판은 지금처럼 `MemberView/MonsterView.ApplyProjection(PerspectiveFrame, TerrainHeightGrid)`의 `SnapCard`로 발 피벗(반전 때 거울 피벗)을 원근 화면 픽셀에 맞춘다. F11은 이 식을 바꾸지 않는다 — 각이 15°로 바뀌어도 `PerspectiveFrame`(카메라가 낸 스냅샷)을 받으므로 따라온다.
- 8방향 `SpriteFacing`은 지우지 않는다(룩데브 장면이 쓴다). 전투 화면만 `SideFacingMath`로 바꾼다.

### F. 전투 화면 V2의 F11 몫

- 위(안전 영역 안, 화면 세로 90~100%): 가운데에 구역 표시 `1-1 · 구역 1/4`(`stage.label`, 지금 구역 `order`, 구역 수). 오른쪽에 임시 "다음 구역 ▶" 버튼. v1의 웨이브·남은 시간·배속·일시정지 표시는 그대로 둔다(웨이브·남은 적은 F14).
- 아래(안전 영역 안, 화면 세로 0~20%): 대원 카드 줄 4칸(캐릭터 `order` 순). 칸마다 이름과 HP 막대(지금 `UI_MemberStatusView`를 이 줄로 옮긴다). 칸 오른쪽에 스킬 버튼 자리(빈 영역, F13), 카드 탭으로 대원 고르기(F12)는 하지 않는다.
- 조이스틱 UI(`UI_JoystickView`)를 지운다. 정비 화면의 진형 고르기(`UI_FormationView`)를 지운다.
- 배경(땅·하늘 띠)은 안전 영역 밖까지 채운다. 가장자리 UI는 기존 `UI_SafeAreaPanel` 아래에 둔다.

## 데이터 스키마

| 위치 | 이름 | 필드 | 타입 | 키/기본값 | 쓰는 쪽 → 읽는 쪽 |
|---|---|---|---|---|---|
| JSON `Resources/Data/Stage/stage_1_1.json` (C1, 스테이지마다 파일 하나) | 스테이지 | `id` | string | 키, 파일 이름과 같음(`stage_1_1`) | 기획 → `StageRepository` |
| 〃 | | `label` | string | 화면 표시 `1-1` | → 구역 표시 |
| 〃 | | `region` | string | 지역 id(`meadow`), 있어야 함 | → `RegionRepository` 대조 |
| 〃 | | `order` | int | 지역 안 순서 1..10 | → F16 지도 |
| 〃 | | `bossKind` | string | `boss` \| `regionBoss`(S19) | → F14 |
| 〃 | | `exp` | int | 0(F15가 채움) | → F15 |
| 〃 | | `shopTable` | string | `""`(F15가 C6 id를 채움) | → F15 |
| 〃 | | `heightFile`, `layoutFile` | string | `Data/Field/Stage/stage_1_1_height` 등, 파일이 있어야 함 | → `WorldPresenter`·`FieldView` |
| 〃 | | `xMin`, `xMax` | float(m) | 0, 90. `xMin < xMax` | → 카메라·몬스터 경계 |
| 〃 | | `laneZMin`, `laneZMax` | float(m) | −6, 6. 가운데 = `laneCenterZ` | → 대원 자리·몬스터 경계·카메라 |
| 〃 | | `startZone` | string | `z1`, `zones`에 있어야 함 | → `ZoneTravelService` |
| 〃 | | `partySpots[]` | {x, z} float(m) ×4 | 기준점 기준. 1-1: 전사 (1.6, 0), 궁수 (−1.0, 2.2), 마법사 (−1.0, −2.2), 사제 (−2.4, 0). 수 = 캐릭터 수, 자리 중복 없음, 길 안 | → 대원 배치 |
| 〃 | | `zones[]` | 배열 | 1..8개, `order` 1..N 빈칸 없음 | → 구역 |
| 〃 `zones[]` | 구역 | `id` | string | 스테이지 안 유일 | → 전체 |
| 〃 | | `order` | int | 1..N, 화면 표시 순서 | → 구역 표시 |
| 〃 | | `kind` | string | `main` \| `deadend` \| `boss`(E12). 보스는 정확히 1개 | → F14 |
| 〃 | | `x`, `length` | float(m) | 구역 `[x, x+length)` 이 `[xMin, xMax]` 안, `length` ≤ `fitWidthMeters`, 구역끼리 겹치지 않음 | → 카메라·이동 |
| 〃 | | `anchorX` | float(m) | 0이면 `length ÷ 2`. `0 < anchorX < length` | → 대원 자리 |
| 〃 | | `background` | string | 구역 배경 구성 키(B절 표). 허용 키 목록 안(`meadow_path`·`stream_bridge`·`rocky_grove`·`camp_flags`). 런타임은 읽지 않는다 — 굽는 도구가 읽어 스테이지 배치 파일에 굽는다 | 기획 → `Tools/map_pcg`·`Editor/FieldLayoutBaker.cs` |
| 〃 | | `links[]` | string[] | 이어진 구역 id, 모두 `zones`에 있어야 함. 보스 구역은 빈 배열 | → `ZoneTravelService`(F11 `links[0]`), F14 V7 |
| 〃 | | `reward` | {soulStones:int, shopBonusSlots:int} | 둘 다 0(F14가 막다른 구역에 채움, A26) | → F14·F15 |
| 〃 | | `waves[]` | 배열 | F11은 빈 배열. 형식만 검사 | → F14 |
| 〃 `waves[]` | 웨이브(F14가 채움) | `enemies[]`: `monster`(string, `Data/Monster` id), `count`(int ≥1), `hpScale`(float >0), `damageScale`(float >0), `side`(`left`\|`right`\|`both`) | | 기본 없음 | → F14 등장 |
| JSON `Resources/Data/Region/meadow.json` (C7) | 지역 | `id` | string | 키 = 파일 이름 | 기획 → `RegionRepository` |
| 〃 | | `name` | string | `들판` | → F16 |
| 〃 | | `order` | int | 1..3 | → F16 |
| 〃 | | `background` | string | 지역 원경·하늘 묶음 키. 허용 키 목록 안(지금 `meadow_far` 하나 = `Main.unity`의 `DQ Far Backdrop`·`Backdrop` 묶음) | 기획 → `WorldPresenter`(F11: 키 확인 후 원경 묶음 배치. 묶음이 하나뿐이라 고르기는 F16·S12) |
| 〃 | | `light` | string | `day`(S12 나중, 지금은 표시만). 허용 키 목록 안(`day`) | → 나중 |
| 〃 | | `stages[]` | string[] | 1..10개, 스테이지 id가 있어야 함, 그 스테이지의 `region`이 이 지역. 1-1만: `["stage_1_1"]` | → F16 |
| 〃 | | `bossStage` | string | `""`(지역 보스는 나중) | → 나중 |
| JSON `Resources/Data/View/view_rules.json` | 보기 규칙 | `tiltDegrees` 18 → 15, 새 칸 `focusScreenY` 0.41, `fitWidthMeters` 20. `distance` 31.896974·`nearClip` 0.1·`farClip` 180·`targetFraction`·`minScale`·`terrainDepthPad`는 그대로 | float | A절 | → `WorldPresenter`·`TiltedCameraRig` |
| JSON `Resources/Data/Run/run_rules.json` | 판 규칙 | 새 칸 `zoneTravelSpeed` 3.0, `stageId` `stage_1_1`(F16이 지도 선택으로 바꿀 때까지 시작 스테이지) | float, string | | → `ZoneTravelService`·`RunService` |
| 세이브 | 없음 | — | — | F11은 저장하지 않는다(S11은 F15) | — |

- 검사 명령: `tools/check_data.py`에 Stage·Region을 더한다(위 "키/기본값" 칸의 규칙 전부: id = 파일 이름, 가리키는 대상, 구역 겹침·범위, 보스 1개, `links` 대상, `partySpots` 수·중복·길 안, 지역 `stages` 대조, 지역 `background`·`light`와 구역 `background`가 허용 키 목록 안, `heightFile`·`layoutFile` 파일 있음, `waves` 형식). `--self-test`에 틀린 데이터 9종 이상(구역 겹침, 없는 link, 보스 0개, 길 밖 자리, 자리 수 3, 없는 region, 지역 stages의 없는 스테이지, waves의 없는 monster, 모르는 지역 background)을 더한다.
- **옛 검사의 교체**(같은 변경 안에서): 지금 일반 검사가 요구하는 진형(`check_formations`, 215행)과 `Party/move_rules.json`(217~219행) 필수 검사를 지우고, 자체 시험의 진형 변조 3종(`balanced.json` 자리 3개, `line.json` order 빈칸, `wedge.json` 자리 평균 — 780~787행, 사례 목록 876~878행)을 위 Stage·Region 변조로 바꾼다. 파일 머리 설명(`F2: 진형 …`)도 고친다. 그래야 옛 파일을 지운 정상 F11 데이터에서 `check_data.py`가 exit 0이다.
- `Data/Party/move_rules.json`, `Data/Formation/*.json`은 지운다("옛 코드 정리" 절). 옛 들판 파일(`Data/Field/field_layout.json`·`field_height.json`·`ground_path.json`·`decor.json`)은 룩데브 장면과 기존 테스트가 읽으므로 남긴다. Main 장면은 스테이지 파일만 읽는다.

## 클라 변경

새로 만드는 것(`Assets/Game/02.Scripts/`):
- `Features/Stage/Data/StageData.cs`, `ZoneData.cs`, `RegionData.cs` — 위 스키마
- `Features/Stage/Registry/StageRepository.cs`, `RegionRepository.cs` — `Data/Stage`·`Data/Region` 읽기(`ResourceService`)
- `Features/Stage/Model/ZoneTravelModel.cs` — 지금 구역, 상태(InZone·Traveling), 도착 구역, 기준점. 노출은 `ReadOnlyReactiveProperty<T>`
- `Features/Stage/Service/ZoneTravelService.cs` — D절(판 시작 배치, `TryBeginTravel`, `Step`, 도착)
- `Features/Stage/Utils/StageLaneMath.cs`(길 사각형 경계), `Effect/HD2DView/Utils/SideCameraMath.cs`(A절 `Distance`·`ScreenShift`·`FocusX`, HD2D.View 어셈블리라 float 인자만), `Effect/Facing/SideFacingMath.cs`(E절)
- `Features/Stage/Presenter/ZoneHudPresenter.cs` + `Features/Stage/View/UI_ZoneHudView.cs` — 구역 표시와 임시 "다음 구역" 버튼(`UpdateUI(...)` 하나)
- `Core/Event/GameEvent.cs`에 `ZoneTravelStarted`, `ZoneEntered` 구조체(이벤트는 이 파일 안에만)
- 장면 `01.Scene/Main.unity`: 구역 표시·버튼, 아래 대원 카드 줄, 조이스틱·진형 UI 제거
- `Editor/` 또는 `Tools/map_pcg`: 스트립 지형·배치 굽기(B절)

고치는 것:
- `App/GameSceneLifetimeScope.cs` — **스테이지 선택 등록 계약**(지금 41~46행은 옛 `Data/Field/field_layout`·`field_height`를 직접 읽어 `FieldLayoutData`·`JudgmentTerrain`(판정 격자)·`TerrainHeightGrid`(그리는 격자, `MeadowHillMath.Build`)를 만든다). F11에서는:
  1. `RunRulesData`를 읽은 뒤 `StageRepository`로 `run_rules.stageId`의 `StageData`를 **컨테이너를 만들 때 한 번** 고르고 `StageData`(현재 스테이지)를 등록한다. 판 중간에 스테이지를 바꾸지 않는다(F16이 지도에서 고를 때는 장면 다시 열기 또는 같은 등록 지점의 선택 값만 바꾼다).
  2. `FieldLayoutData` = 그 스테이지의 `layoutFile`, `JudgmentTerrain` = `heightFile`로 만든 격자, 그리는 `TerrainHeightGrid` = 같은 판정 격자 + `MeadowHillMath.Build`(지금 식 그대로). 옛 경로 문자열 `Data/Field/field_layout`·`field_height`는 이 파일에서 사라진다.
  3. 이 세 등록을 지금처럼 Field(`WorldPresenter`·`FieldView`)와 Monster(`MonsterService.SetPlacementProjection`으로 넘기는 판정 격자, 생성·재배치)가 생성자로 받는다 — 다리·발 높이·생성 높이가 모두 같은 스테이지 파일에서 온다.
  4. `RegionData` = 스테이지 `region`의 지역 파일을 등록한다(D06 원경 키).
  5. Stage 서비스 등록 줄을 더하고 지우는 클래스(`PartyMoveService`·`FormationService`·`FirstExpeditionService`·`MoveRulesData`·`FormationRepository`·`MoveInputPresenter`·`FormationPresenter`·`TutorialCheatPresenter`·`FirstExpeditionDialoguePresenter`·`UI_JoystickView`·`UI_FormationView`)의 등록 줄을 지운다.
- `Features/Run/Service/RunService.cs` — `FormationService`·`PartyMoveService`·`FirstExpeditionService` 의존 제거, `ZoneTravelService.ResetForStage`·`Step` 호출(지금 ③-1 자리)
- `Features/Field/Presenter/WorldPresenter.cs` — 생성자에서 `MoveRulesData`·`FirstExpeditionService` 의존을 지우고(지금 161·200·247·271·331·564~573행) `StageData`·`RegionData`·`ZoneTravelModel`을 받는다. 카메라 초점을 `SideCameraMath`로, 대원 방향을 `SideFacingMath`로. 506행의 카메라 땅 한계(`groundHalfDiagonal` 마름모)는 스테이지 `xMin·xMax`의 `FocusX`로 바꾼다. 지역 `background` 키로 원경 묶음을 놓는다
- `Features/Field/View/FieldView.cs`·`Effect/HD2DView/Utils/TerrainMeshMath.cs` — **지형 메시를 직사각 띠로 그리는 경로**. 지금 `FieldView.BuildLandscape`(161~163행)는 `TerrainMeshMath.Build(grid, groundHalfDiagonal)`를 부르고, `TerrainMeshMath`는 평지 분기에서 원점 중심 마름모 꼭짓점 4개(11~18행)를, 기복 분기에서 `|x|+|z| ≤ halfDiagonal` 삼각형만(52~57행) 만든다 — 스테이지 높이 파일을 읽어도 마름모로 잘린다. F11은 새 `TerrainMeshMath.BuildRect(grid)`를 더한다: **평지 분기**는 격자 사각 범위(`OriginX..OriginX+(Width−1)·Cell`, `OriginZ..OriginZ+(Depth−1)·Cell`)의 네 모서리 사각형, **기복 분기**는 격자의 모든 칸(마름모 거르기 없음). Main(스테이지 경로)은 `BuildRect`, 옛 들판 파일을 쓰는 룩데브·테스트는 지금 `Build(grid, halfDiagonal)` 그대로. `MeadowHillMath`·둑·물 메시는 격자를 그대로 받으므로 그대로 쓰되, 마름모를 전제한 줄이 나오면 같은 사각 범위로 바꾼다
- `Effect/HD2DView/View/TiltedCameraRig.cs` — 새 `SetFraming(focusScreenY, fitWidthMeters)`, `UpdateScreen`에서 `SideCameraMath.Distance`로 거리와 `Scale` 다시 계산, `Apply`에 `transform.up × ScreenShift` 항 추가. 원근·20°·`FocusHeight`·흔들림 처리는 그대로. `SetFraming`을 부르지 않으면 지금과 같다
- `Features/Field/Data/ViewRulesData.cs` — 새 칸 `focusScreenY`·`fitWidthMeters` 읽기. `GameplayHalfExtent`(v1 생성 논리 범위)는 그대로(F14)
- `Effect/HD2DView/Utils/PerspectiveViewMath.cs` — `PerspectivePlacementMath.Resolve`의 경계를 마름모(`fieldLimit`, `|x|+|z|`)에서 사각형(`xMin·xMax·zMin·zMax` float 4개)으로 바꾼다. 화면 밖 판정 `Outside`, `FloorViewBounds`, `SnapCard`, `TryTerrain`은 그대로

원근 투영 쪽이 옆으로 긴 맵·구역 이동에서 쓰이는 방식(F11에서 바꿀 것 / 그대로 둘 것):

| 쓰는 곳 | 지금 | F11 |
|---|---|---|
| `WorldPresenter` 초기화·매 프레임(284~289행, 318~326행) | 초점 = 원정대 중심(`MonsterModel.GetViewCenter` 마름모 보정) → `_rig.SetFocus` → `_viewRules.SetProjection(_rig.Frame, …)` → `_monsterService.SetPlacementProjection(_rig.Frame, center, …)` → `VisibleFloor = new FloorViewBounds(_rig.Frame, center.y)` | 초점 = (`SideCameraMath.FocusX`, 그 점 지형 높이, `laneCenterZ`). 그 뒤 호출 순서(스냅샷 → 서비스·생성기에 넘기기 → `VisibleFloor`)는 그대로. 초기화에서 `_rig.SetFraming(...)`을 `Initialize` 바로 뒤에 부른다 |
| 화면 밖 생성 `PerspectivePlacementMath`(`MonsterSpawnService` 172·186행) | 원정대 중심에서 방향으로 화면 밖까지 가되 마름모 들판 안 | 경계만 스테이지 길 사각형(D절)으로. 원정대 중심 = `anchorX` 기준점. 어떤 방향·거리로 생성하는지(웨이브·등장)는 F14 |
| 지형 높이 격자 `TerrainHeightGrid`(판정용 `_judgmentTerrain`, 그리는 `_terrain`) | 정사각 73×73 격자, 발 높이·초점 높이·`SnapCard` | 스테이지 지형 파일(B절, 스트립)에서 만든다. 쓰는 곳(발 높이, 초점 높이, `SnapCard`, 생성 `Outside`)은 그대로 |
| 세운 판 투영 `ApplyProjection` | 매 프레임 스냅샷으로 발 피벗 맞춤 | 그대로(E절) |
| `FloorViewBounds`(화면 네 모서리의 땅) | 매 프레임 계산 | 그대로. 15°에서 네 모서리가 모두 `farClip` 안에서 땅에 닿는다(A절). AC6이 4화면비에서 예외가 없는지 본다 |
| `ViewRulesData.GameplayHalfExtent`(예전 배율 식으로 잡은 논리 범위, `WorldPresenter` 499행 → 생성기) | v1 생성 거리·재배치 범위 | 그대로(F14가 바꾼다) |
- `Features/Monster/Service/MonsterSpawnService.cs`, `MonsterBehaviorService.cs`, `MonsterRecycleService.cs`, `Features/Monster/Model/MonsterModel.cs` — 마름모 경계 → `StageLaneMath`
- `Features/Party/Service/PartyService.cs` — 편성만 남김(좌표는 `ZoneTravelService`)
- `Features/Party/Model/PartyModel.cs` — `Center`는 `ZoneTravelService`가 기준점으로 쓴다
- `Features/Run/Presenter/BattleHudPresenter.cs`·`View/UI_BattleHudView.cs`·`UI_MemberStatusView.cs` — 아래 카드 줄 배치
- `Features/Run/Presenter/PrepPresenter.cs`·`View/UI_PrepView.cs` — 진형 부분 제거
- `App/PlayableProbe.cs` — "옛 코드 정리" 절의 판정 진입점 표

지우는 것: "옛 코드 정리" 절 표.

## 서버 변경과 API 계약
없음. 서버가 없는 게임이고(gdd 머리말), F11은 재화·보상·저장을 다루지 않는다.

## 옛 코드 정리 (A31)

| 코드 | F11에서 | 이유·대신 |
|---|---|---|
| `Features/Party/Presenter/LobbyPresenter.cs:61-69` | **바꿈** | 지금 실제 출발 버튼(`OnDepartClicked`)은 `_firstExpedition.IsPending`을 읽어 `StartRun(seed, scale, isFirstExpedition)`로, 판정 G2의 `PressDepart()`는 따로 `StartRegularRun()`으로 들어간다. F11은 `FirstExpeditionService` 의존과 `StartRegularRun`을 지우고 **출발 처리를 `OnDepartClicked()` 하나**(`StartRun(seed, scale)`)로 둔다. 버튼 `onClick`과 `PlayableProbe.PressDepart()`가 모두 이것을 부른다 |
| `Features/Party/Presenter/MoveInputPresenter.cs`, `View/UI_JoystickView.cs`, `Utils/MoveInputMath.cs` | **지움** | 조이스틱 이동(E1). 이동은 구역 이동(D절), 명령은 F12 |
| `Features/Party/Service/PartyMoveService.cs`, `Model/PartyMoveModel.cs`, `Utils/PartyMoveMath.cs`, `Data/MoveRulesData.cs`, `Data/Party/move_rules.json` | **지움** | 원정대 한 무리 이동·마름모 경계 → `ZoneTravelService`·`StageLaneMath` |
| `Features/Party/Service/FormationService.cs`, `Model/FormationModel.cs`, `Registry/FormationRepository.cs`, `Data/FormationData.cs`, `Presenter/FormationPresenter.cs`, `View/UI_FormationView.cs`, `Data/Formation/*.json` | **지움** | 진형 3종(E1). 대원 자리는 `partySpots` |
| `Features/FirstExpedition/`(서비스·Presenter·View·`TutorialCheatPresenter`)와 `RunService.RestartForTutorialTesting`·`CanUseTutorialCheats` | **지움** | 조이스틱 접근·마름모 좌표에 기대는 v1 첫 원정 학습. v3 튜토리얼은 S13(나중)에서 새 조작으로 다시 만든다. git 기록에 남음 (디렉터 결정 — 열린 질문 절 결정 표) |
| 위에서 내려다보는 원근 카메라 값(18°, 땅 초점 화면 세로 약 42%, 원정대 중심 따라가기) | **바꿈**(원근·20°·거리는 유지) | A절 |
| `Effect/Facing/SpriteFacing.cs`(8방향) | 남김 | 룩데브 장면이 씀. 전투는 `SideFacingMath` |
| v1 생성·재배치(`MonsterSpawnService`·`MonsterRecycleService`), 시간 웨이브·버닝 타임(`RunService`·`WaveRepository`·`Data/Wave`), 정비 화면, 결과 화면 | 남김(경계만 바꿈) | F14가 바꾸고 지운다 |
| v1 아이템 자동 발동 전투(`CombatService`·`BattleItemListPresenter`), 부활(`ReviveService`) | 남김 | F13·F14가 바꾼다 |
| 가방·아이템·등급·전리품·피드백 | 남김 | F15가 상점으로 바꾼다. 쓸 수 있는 것은 살린다(A31) |
| `tools/playable/*-flows.json` 중 지우는 진입점(아래)을 부르는 파일 | **지움** | 판정 경로는 `route.json` 하나 |

판정 진입점(`App/PlayableProbe.cs`):

| 지금 진입점 | F11에서 |
|---|---|
| `BotMode.Move`, `StartBot`의 원 돌기, `MarkPositions`·`PartyDeltaX/Y`·`PartyMovedSinceMark`·`IsJoystickShown`·`Formation`·`PendingFormation`·`PartyCenterLimitWorld`·진형 거리·조이스틱 포인터 처리, 1652~1712행 이동 한계 바꾸기(`OverrideMovementLimit`) | 지움. `PartyCenterLimitWorld`를 쓰는 에디터 검증 도구 `Editor/DQBackgroundVerification.cs` 641행은 스테이지 길 사각형 안의 점으로 바꾼다 |
| 옛 이동 한계·대원 좌표를 직접 쓰는 진입점: `TerrainReferenceLimitWorld`·`TerrainCaptureThreshold`·`TerrainCaptureTarget`(706~718행, `PartyMoveService.CenterLimit`), `PlaceTerrainPartyAtBoundary`(755~767행, `PartyModel.SetCenter` + `member.Position +=` 직접 쓰기), `SetMove`(1025행), `JoystickDown/Drag/Up`(1028~1032행~), 첫 원정 읽기 `PressFirstDeparture`·`HasFirstEncounter`·`IsFirstExpeditionPending`·`FirstEncounterDistance`·`DragTowardFirstEncounter`(1000~1009행~), 판정 이동 한계 고정(1650~1712행) | 지움. 대원 좌표를 쓰는 진입점은 남기지 않는다 — 판정은 `PressNextZone()`처럼 게임 입력과 같은 길만 탄다. 지형 캡처용 위치가 필요하면 새 `PlaceAnchorForCapture(float x)`가 아니라 `ZoneTravelService.TryBeginTravel`로 구역 기준점에 간다 |
| 지우는 `SetMove`(1025행)·`PlaceTerrainPartyAtBoundary`(755~767행)의 C# 호출부(`grep -rn "SetMove(\|PlaceTerrainPartyAtBoundary" Assets/Game`, 2026-11-30 시도 5 기준 정의 2줄 + 호출부 12곳) | 소비처마다: ① `App/PlayableProbe.cs:767`(`PlaceTerrainPartyAtBoundary` 안) — 메서드와 함께 지움. ② `App/PlayableProbe.cs:1135·1174`(판정 봇의 원 돌기 `SendCircleMove`·`Update`) — `BotMode.Move`와 함께 지움. ③ `App/PlayableProbe.cs:1669·1702`(판정 이동 한계 고정 표본기, 1650~1712행) — 표본기와 함께 지움. ④ `App/PlayableProbe.cs:1727`(`PlayableTerrainSpawnSampler.Arm`, 진입점 `CaptureTerrainSpawnQuarter`·`IsTerrainSpawnQuarterCaptured` 686~691행) — 마름모 네 모서리로 원정대를 옮겨 생성을 관측하는 **표본기라 폐기**(표본기 클래스와 두 진입점 지움. 생성 관측은 F14가 새 등장 규칙으로 다시 만든다). ⑤ `App/HD2DLightCapture.cs:61` — 정지 화면 캡처라 **그 호출만 뺀다**(이동 입력이 없으니 멈출 것도 없다). ⑥ `Editor/HD2DMainPlateCapture.cs:63·631`(`Run`·`Prepare`) — 정지 화면 캡처라 **그 호출만 뺀다**. 이 캡처 진입점(`Configure`·`CaptureStill`·`Run`·`Prepare`·`CanPrepare`)은 Q4 "맵 전체 구성" 캡처가 다시 쓰므로 **유지**한다. ⑦ `Editor/DQBackgroundVerification.cs:645·664·677`(`RunTour`, 604행 — 조이스틱 입력으로 들판을 도는 투어) — 실제 이동이 필요한 투어라 **구역 이동으로 바꾼다**: 지점마다 `PressNextZone()` → `ZoneOrder`가 그 구역이고 `!IsTraveling`인 도착을 관측한 뒤 찍는다. 641행 `PartyCenterLimitWorld`·`ClampToDiamond` 지점 계산은 구역 기준점 목록으로 바꾼다. 바꿀 수 없는 단계(마름모 경계 지점 투어)는 그 단계만 지운다 | 지움·뺌·바꿈(왼쪽 칸대로) |
| `PressDepart()`(998행, `StartRegularRun`) | 바꿈: `Resolve<LobbyPresenter>().OnDepartClicked()` — 실제 버튼과 같은 출발 처리 |
| `BotMode.Equip`·`AutoNext`, 전투·가방·부활·웨이브 읽기 | 남김 |
| 새로 | `StageId`, `ZoneOrder`, `ZoneCount`, `IsTraveling`, `TravelTargetOrder`, `PressNextZone()`(버튼 `onClick`과 같은 길. 버튼이 `activeInHierarchy && interactable`이 아니면 예외), `AreMembersInZone(int order)`(살아 있는 대원 모두의 x가 그 구역 `[x, x+length)` 안이고 자기 자리에 있음), `CameraFocusX`, `IsZoneBoundaryInView(int order)`(그 구역 시작 x의 길 가운데 땅 점이 지금 Game 뷰 화면 가로 25~75% 안), `ArmBoundaryFreeze(int order)`(편집기 전용 표본기 `PlayableFrameSampler`와 같은 방식의 MonoBehaviour를 붙여, `IsTraveling && IsZoneBoundaryInView(order)`를 **처음 만족한 프레임의 `LateUpdate`에서** `Time.timeScale = 0`으로 멈추고 그 프레임 번호를 기억한다), `IsBoundaryFrozen`, `ReleaseBoundaryFreeze()`(경로의 `time_scale`로 되돌리고 표본기를 지운다), `ZoneLabel`(화면에 보이는 구역 표시 글자), `NotImplemented(string feature)`(항상 예외: "<G 번호>는 <기능>이 채운다") |

## 판정 경로

`tools/playable/route.json`을 v3용으로 다시 쓴다. 단계 번호는 게임 기획서 8절 G1~G7 그대로이고 빼거나 합치지 않는다. F11이 닿는 마지막 단계는 **G3**이며, F11의 확인은 `python3 -B ./tools/playable.py --until G3`(종료 코드 3 = G3까지 부분 통과)다. 경로 전체(종료 0)는 F16 뒤에 처음 가능하다.

| 단계 | F11 통과 조건 | 뒤 기능이 더할 조건 |
|---|---|---|
| G1 | `Screen == "Lobby" && CardCount == 4 && CanDepart` — 지금 로비가 야영지 자리, 출발 버튼이 "지도로" 자리. `capture: "all"` | F16: 야영지 V1, "지도로" 버튼 |
| G2 | `do: PressDepart()`(로비 → 바로 `run_rules.stageId` = 1-1 출전) → `Screen == "Battle" && StageId == "stage_1_1" && ZoneOrder == 1 && Wave == 1 && AliveCount == 4 && AreMembersInZone(1) && ZoneLabel == "1-1 · 구역 1/4"`. `capture: "all"` | F14: 남은 적 수 표시. F16: 지도에서 1-1 고르기 |
| G3-travel | `do: PressNextZone(); ArmBoundaryFreeze(2);` → `wait: IsBoundaryFrozen`(조건을 처음 만족한 프레임에서 게임이 멈춘다 — 판정 호출 사이에 대원이 걸어가는 틈이 없다) | F14: 부르는 쪽이 V7 출발로 바뀐다 |
| G3-boundary | `expect: UnityEngine.Time.timeScale == 0f && IsTraveling && IsZoneBoundaryInView(2)`(캡처 직전에 같은 상태를 다시 확인) → `capture: "all"`(구역 1·2 경계가 찍힌 장면. 멈춘 상태라 네 크기가 같은 장면) | — |
| G3 | `do: ReleaseBoundaryFreeze()` → `wait: ZoneOrder == 2 && !IsTraveling && AreMembersInZone(2)`, `timeout` 20 → `expect: CameraFocusX`가 구역 2 기준점과 같음 → `capture: "all"` | F12~F15: 명령 봇으로 구역 1 클리어, 구역 1 ✓·다음 구역 열림·처치 > 0, V7 → V3(배낭 옮기기) → V7 |
| G4~G7 | 이름에 기획서 8절 "하는 일"·"통과 조건"을 그대로 적고 `expect: PlayableProbe.NotImplemented("F14")`(G6·G7은 `"F16"`, G5는 `"F15"`) — 전체 실행이 G4에서 이유를 내고 멈춘다 | 각 기능이 자기 조건으로 바꾼다 |

- 저장 경로: F11은 저장하지 않으므로 임시 저장 폴더 단계는 F15가 G1 앞에 더한다.
- `sizes`는 지금 값 `[[1920,1080],[2340,1080],[2520,1080],[2048,1536]]` 그대로. 화면비 캡처는 마감 실행에서 한 번(`--until G3`, `--one-size` 없이).

## 수용 기준

구현이 끝났다고 판단할 기준. 판정 명령은 게임 기획서 머리의 `python3 -B ./tools/playable.py`이고, F11은 `--until G3`까지다. 테스트는 `python3 -B ./tools/run_tests.py`.

| 번호 | 기준 (확인할 수 있는 문장) | 확인 방법 | 확인 절차 |
|---|---|---|---|
| AC1 | 판정 경로 G1까지 통과: 로비, 카드 4장, 출발 버튼이 눌리는 상태 | 플레이 | `python3 -B ./tools/playable.py --until G3`의 report.json에서 G1 pass |
| AC2 | 판정 경로 G2까지 통과: 출발하면 1-1 구역 1에서 웨이브 1, 생존 4명, 대원 4명이 구역 1 자리에 있고 위에 `1-1 · 구역 1/4`가 보인다 | 플레이 | 같은 실행의 G2 pass와 G2 캡처 |
| AC3 | 판정 경로 G3까지 통과(F11 조건): "다음 구역"을 누르면 원정대가 걸어서 구역 2 자리에 도착하고 지금 구역이 2가 되며 카메라 초점이 구역 2 기준점에 온다 | 플레이 | 같은 실행이 종료 코드 3(`partial_until: G3`), G3-travel(`IsBoundaryFrozen`)·G3-boundary(멈춘 상태에서 `IsTraveling && IsZoneBoundaryInView(2)` 재확인)·G3 pass |
| AC4 | G3-boundary 캡처는 경계 조건을 처음 만족한 프레임에서 멈춘 장면이며(판정과 화면이 같은 상태), 옆으로 이어진 맵의 구역 1·2 경계(경계 깃발과 양쪽 배경)가 화면 가로 25~75% 안에 한 장에 보이고, 도착 뒤 캡처에 대원 4명이 구역 2 배경 위에 서 있다. 캡처를 연 쪽이 본 것을 적는다 | 플레이 + 사람 | G3-boundary·G3 캡처(`Logs/playable/latest/`)를 열어 확인, 보고에 본 캡처 목록 |
| AC5 | 16:9(1920×1080)와 가장 넓은 가로 21:9(2520×1080)에서, 그리고 19.5:9·4:3에서 위 구역 표시·버튼과 아래 대원 카드 줄이 노치·홈 표시줄 영역(안전 영역 밖)에 가려지지 않고, 길 띠와 대원·몬스터가 카드 줄·위 표시에 덮이거나 잘리지 않는다 | 플레이 | 마감 실행의 G2·G3 `capture: "all"` 네 크기를 열어 확인 + Device Simulator 노치 기기 1대 캡처 |
| AC6 | 원근 카메라 값이 A절과 같다: 세로 시야각 20°, 각 15°, 거리 16:9·21:9 31.90m·4:3 42.54m, 땅 초점이 화면 세로 41%, 원근 투영으로 잰 대원 키(가운데) 16:9 10.29%·4:3 7.73%, 길 띠 16:9 22.31~53.98%, 네 화면비에서 `FloorViewBounds`가 예외 없이 만들어진다 | 자동 테스트 + 에디터 | `SideCameraMathTests`(`Distance` 4케이스: 1920×1080·2340×1080·2520×1080 → 31.897, 2048×1536 → 42.535(±0.01) / `ScreenShift` 2케이스: 16:9 0.103m·4:3 0.440m(±0.001), 그 값으로 만든 `PerspectiveFrame.Project(땅 초점)`의 y가 0.41·H(±0.5px) / 원근 투영 키: 1.167m 판을 초점 깊이에 세워 `Project`로 잰 높이 10.29%±0.2%p(16:9)·7.73%±0.2%p(4:3), 길 앞 끝·뒤 끝 y 16:9 22.31%·53.98%, 4:3 27.68%·51.14% ±0.5%p / `new FloorViewBounds(frame, 0)` 4화면비 예외 없음), `TiltedCameraRigTests`에 새 케이스 `SetFraming` 뒤 거리·위치·`Camera.fieldOfView == 20`·`orthographic == false`, Play 중 `Camera.main`의 `fieldOfView`·회전 x·위치 읽기 |
| AC7 | 가로 따라가기: `FocusX`는 스테이지 끝에서 멈추고(`anchorX`가 `xMin + halfW`보다 작으면 `xMin + halfW`), 스테이지가 화면보다 짧으면 가운데, 그 밖은 `anchorX` 그대로 | 자동 테스트 | `SideCameraMathTests` — 왼쪽 끝·오른쪽 끝·가운데·짧은 스테이지·경계값(같음) 5케이스 |
| AC8 | 구역 이동 상태 전이: 판 시작은 `InZone(startZone)`, `TryBeginTravel`은 `InZone`이고 links에 있는 구역일 때만 `Traveling`, 이동 중 두 번째 요청은 무시, 마지막 구역 요청은 거절(경고 로그), 도착하는 걸음에 `InZone(to)`가 되고 그 전 걸음까지 `CurrentZone == from` | 자동 테스트 | `ZoneTravelServiceTests` |
| AC9 | 이동은 프레임률에 기대지 않는다: 같은 이동을 30fps·60fps·144fps 프레임 시간으로 돌려도 도착 걸음 수와 도착 좌표가 같다. 쓰러진 대원은 이동 중 좌표가 그대로이고 도착 걸음에 도착 자리로 옮겨진다 | 자동 테스트 | `ZoneTravelServiceTests`(`RunService.AdvanceFrame`으로 3가지 프레임 시간) |
| AC10 | 몬스터 경계가 길 사각형이다: 생성·이동·재배치가 `x ∈ [xMin + edge, xMax − edge], z ∈ [laneZMin, laneZMax]` 밖에 몬스터를 두지 않고, 경계 위 점은 안으로 친다 | 자동 테스트 | `StageLaneMathTests`(안·밖·경계 위·모서리 4케이스) + 아래 "기대 변경 허용"의 몬스터 경계 테스트 |
| AC11 | 대원은 오른쪽 그림 하나를 쓰고, 왼쪽으로 움직이면 좌우 반전, 멈추면 마지막 방향 유지, 판 시작은 오른쪽 | 자동 테스트 + 플레이 | `SideFacingMathTests`(오른쪽·왼쪽·문턱 안 유지·시작 4케이스), G2 캡처에서 대원 4명이 오른쪽을 본다 |
| AC12 | 진형·이동 규칙 파일을 지운 정상 F11 데이터에서 검사 명령이 통과하고, 스테이지·지역 데이터가 스키마대로이며 틀린 데이터 9종을 잡는다 | 자동 테스트 | 옛 진형·`move_rules` 필수 검사와 그 자체 시험을 교체한 뒤 `python3 -B ./tools/check_data.py`가 exit 0, `--self-test` 통과(진형 변조 사례 없음, Stage·Region 변조 9종 실패 확인), EditMode `StageDataLoadTests`(1-1 구역 4개, 보스 1개, 지역 meadow의 stages에 1-1) |
| AC13 | 스테이지를 하나 더 넣는 일이 데이터 파일 추가로 끝난다: 코드에 `stage_1_1`·`z1`·구역 수가 없다 | 자동 테스트 | `StageDataLoadTests`에 시험용 스테이지 데이터(구역 3개, 막다른 구역 1개 — A33 형식)를 읽어 `ZoneTravelService`가 이동하는 케이스. `grep -rn 'stage_1_1\|"z1"' Assets/Game/02.Scripts`가 0줄(`run_rules.json`·데이터 제외) |
| AC14 | 지운 코드가 남지 않는다: "옛 코드 정리" 절의 "지움" 행의 클래스·데이터가 없고, 지운 Probe 메서드 `SetMove`·`PlaceTerrainPartyAtBoundary`의 C# 호출부가 0건이며, Q4가 다시 쓰는 캡처 진입점(`HD2DMainPlateCapture`의 `Configure`·`CaptureStill`·`Run`·`Prepare`, `HD2DLightCapture`)이 남아 컴파일된다. 컴파일 오류 0, 콘솔 오류 0 | 에디터 | `python3 -B ./tools/editor_ready.py`(컴파일 오류 0), 그 클래스 이름 grep 0줄, `grep -rn "SetMove(\|PlaceTerrainPartyAtBoundary" Assets/Game` 0줄(`SetMoveInput` 같은 다른 이름 제외), `grep -n "public static void CaptureStill\|public static void Run\b" Assets/Game/02.Scripts/Editor/HD2DMainPlateCapture.cs` 2줄, 판정 실행의 콘솔 오류 검사 |
| AC15 | 기대 변경 허용 목록 밖의 기존 테스트는 기대값을 고치지 않고 통과한다. 고쳐야 하면 구현을 멈추고 디렉터에 올린다 | 자동 테스트 | `python3 -B ./tools/run_tests.py` 전체 1회(마감), 바꾼 테스트가 목록 안인지 diff로 대조 |
| AC16 | 낮은 옆 시점에서 길의 앞뒤 깊이와 구역 경계가 읽히고, 걸어가는 템포가 늘어지지 않는다 | 사람 | 사용자가 Game 탭에서 Play → 출발 → 다음 구역을 눌러 본다(gdd 10절). 각도·속도는 데이터 값만 바꾼다 |

### 기존 테스트
F11은 대원 이동·카메라·몬스터 경계라는 기존 동작을 바꾼다. 건드리는 흐름의 테스트 중 아래 목록은 지운 코드를 시험하거나 마지막 기대(경계 모양·화면 요소)가 새 흐름과 달라진다. 목록 밖 테스트(`RunServiceTests`, `CombatWaveTests`, 전투·가방·피드백 테스트 등)는 F11이 기대값을 바꿀 이유가 없지만 하나씩 마지막 기대를 대조하지 않았으므로 "그대로 통과"라고 쓰지 않고 AC15의 규칙으로 둔다. 테스트 도우미 `TestRunContext.cs`는 서비스 연결이 바뀌므로 고쳐도 된다(기대값이 아니다).

기대 변경 허용(이 목록에 있는 것만 구현 단계가 기대값을 고칠 수 있다):

| 테스트 | 지금 기대(끝 상태·값) | 새 기대 | 이유(기획서 절) |
|---|---|---|---|
| `PartyMoveServiceTests`(전체) | 조이스틱 입력으로 중심 이동·마름모 경계 | 파일 삭제 | 옛 코드 정리 — `PartyMoveService` 삭제 |
| `FormationServiceTests`(전체) | 진형 3종 자리·다음 웨이브 적용 | 파일 삭제 | 옛 코드 정리 — 진형 삭제 |
| `MoveInputMathTests`(전체) | 조이스틱 반지름 → 입력 | 파일 삭제 | 옛 코드 정리 — 조이스틱 삭제 |
| `PartyMoveMathTests`(전체) | 따라가기·`ClampToDiamond` | 파일 삭제(경계는 `StageLaneMathTests`) | 옛 코드 정리, D절 몬스터 경계 |
| `FirstExpeditionTests`(전체) | 첫 원정 조우·합류 | 파일 삭제 | 옛 코드 정리 — 첫 원정 삭제(열린 질문 절 결정 표) |
| `MonsterSpawnTests.B1B2SpawnClipsBoundaryFixtureButPreservesCentralDistance`, `FieldProjectionDoesNotSpawnInsideDetachedCameraView` | 마름모 들판 경계에서 잘림, 마름모 카메라 보정 | 길 사각형 경계에서 잘림, `SideCameraMath` 화면 사각형 보정. 가운데 거리 유지 기대는 그대로 | D절 몬스터 경계 |
| `MonsterBehaviorTests.B3ProjectileRetreatStopsAtBoundaryAndSlidesAlongIt`, `B5OutwardDashClipsFinalPositionWithoutChangingHitsForFourLegallyPlacedMembers` | 마름모 경계에서 멈춤·미끄러짐, 진형으로 놓은 대원 4명 | 길 사각형 경계, `partySpots`로 놓은 대원 4명. 명중 수 기대는 그대로 | D절 |
| `MonsterRecycleTests.B4RecycleNearLegalPartyLimitClipsToFieldEdge`, `VisibleMonsterStaysWhenPartyWalksPastCameraClamp` | 마름모 원정대 한계·카메라 마름모 보정 | 길 사각형 끝·`SideCameraMath` 가로 끝 멈춤 | D절, A절 |
| `HudUiSceneTests.PrepHeaderAndFormationMeetTouchAndArtContract` | 정비 화면 머리와 `UI_FormationView`가 터치·그림 계약을 지킨다 | 정비 머리만 본다(진형 View 없음). 새 테스트가 `UI_ZoneHudView`와 아래 카드 줄 4칸이 안전 영역 판넬 아래에 있는지 본다 | F절, 옛 코드 정리 |
| `UiArtLayoutTests` 중 `UI_MemberStatusView` 자리를 보는 기대(267·303행 근처) | 지금 HUD 자리 | 아래 카드 줄(화면 세로 0~20%, 안전 영역 안) | F절 |
| `DQPerspectiveTests.PlacementUsesRealFrustumAndOnlyFarBoundaryCanRemainVisible` | `PerspectivePlacementMath.Resolve` 결과가 마름모 `|x|+|z| ≤ 32` 안, 막히면 마름모 경계 위 | 결과가 사각형 경계(`xMin..xMax`, `zMin..zMax`) 안, 막히면 사각형 경계 위. 원근 화면 밖 판정(몸 상자가 화면 밖)·광선 위에 있음 기대는 그대로 | D절 몬스터 경계, 클라 변경(`PerspectivePlacementMath`) |
| `DQPerspectiveTests.MovementFixtureRestoresCurrentLimitAfterBoundsChangeAndException` | `PartyMoveService.OverrideMovementLimit`가 예외 뒤 한계를 되돌린다 | 테스트 삭제 | 옛 코드 정리 — `PartyMoveService`·판정 이동 한계 삭제 |
| `TerrainHeightMathTests.TV2_ClampedSpawnAndRecycleRespectPadAfterClampingCenter` | 삭제할 `PartyMoveMath.ClampToDiamond`(165~190행)로 중심을 패드만큼 안쪽 마름모로 자른 뒤 생성·재배치 점이 마름모 32 안, 숫자 기대(−7.542714 등) | **바꿈**: 같은 성질(중심을 패드만큼 안쪽으로 자른 뒤 생성·재배치 점이 경계 안)을 `StageLaneMath.ClampToLane`의 길 사각형으로 시험한다. 숫자 기대는 사각형 계산값으로 새로 쓴다 | D절 몬스터 경계, 옛 코드 정리(`PartyMoveMath` 삭제) |
| `TerrainDataContractTests.TV2CentersAreClampedToEachPadsNewLimitBeforeSpawnAndRecycle` | 같은 마름모 자르기(45~67행) | 위와 같이 길 사각형으로 바꿈 | 같음 |
| `MonsterSpawnTests.FieldProjectionDoesNotSpawnInsideDetachedCameraView`의 `ClampToDiamond` 줄(50행) | 마름모 보정 | 길 사각형 보정(위 B1B2 줄과 같은 이유) | 같음 |
| `FieldLayoutTests`·`FieldViewBuildTests`·`FieldModelBuildTests`·`TerrainDataContractTests` 중 **Main 장면이 읽는 들판**을 전제한 기대 | Main이 `field_layout.json`(72m 정사각) 사용 | 옛 파일 시험은 그대로, Main이 읽는 스테이지 파일 기대는 새 테스트로 | B절 — Main은 스테이지 파일만 읽음 |

## 열린 질문
없음. 기준서와 다른 점(K31 각)은 Q2에 적었고 기준서 갱신은 디렉터 몫이다.

초안의 열린 질문 셋은 디렉터가 정했다(2026-11-30, 디렉터 판단 — 게임 단위 진행 규칙):

| 질문 | 결정 | 근거 |
|---|---|---|
| 첫 원정 튜토리얼(조이스틱 기반) | 기획서 안대로 F11에서 판 흐름에서 빼고 코드를 지운다. 이야기·문서(`docs/features/tutorial/`)는 지우지 않는다. 옛 판은 git 기록에 남는다 | gdd S13 튜토리얼 "나중", A31 "바꾸면서 지우기" |
| 카메라 각·구역 이동 초당 3m | 출발값으로 둔다. 각은 시도 3에서 원근 계산(A절)으로 다시 정한 **15°**(DQ 화면 합침 뒤 원근 카메라 기준). 사용자가 해 본 뒤 데이터 값(`view_rules.json`·`run_rules.json`)만 바꾼다(AC16) | 디렉터 판단 |
| 4:3 태블릿 | 출시 대상에 남기고 A절 크기로 둔다(원근으로 다시 계산: 거리 42.535m, ScreenShift 0.440m, 대원 키 가운데 화면 세로 7.73%, 도트 `Scale` 2 — 시도 4 재계산). 주 대상은 가로 휴대폰 | 디렉터 판단 |

## L2 소비처·어셈블리 계약 (L2에서만)

어셈블리: `Game`(`02.Scripts/Game.asmdef`, VContainer·R3·UniTask·`HD2D.View` 참조)과 `HD2D.View`(`Effect/HD2DView/`, URP만 참조 — `Game`·VContainer·`GameLogger`를 부를 수 없다). 방향은 `Game → HD2D.View` 한쪽뿐이다. 그래서 `SideCameraMath`·`TiltedCameraRig`·`PerspectivePlacementMath`(HD2D.View)는 스테이지 데이터 타입을 받지 않고 float 인자만 받는다. `SideFacingMath`(`Effect/Facing/`)와 `StageLaneMath`는 `Game`. 순수 계산(`*Math`)은 로거·DI를 부르지 않는다. 구현 전 `tools/asmdef_rules.py`로 확인한다.

| 파일·줄(기존/신규) | 현재 계약 | 변경 후 계약 | 소속 asmdef/모듈 | 허용 참조 → 호출할 로거·DI·서비스 | 경계에서 할 일·반례 |
|---|---|---|---|---|---|
| `App/GameSceneLifetimeScope.cs:41-46` | 옛 `Data/Field/field_layout`·`field_height`를 직접 읽어 `FieldLayoutData`·`JudgmentTerrain`·그리는 `TerrainHeightGrid` 등록 | 컨테이너를 만들 때 `run_rules.stageId`로 `StageData`를 한 번 골라 등록하고, 그 `layoutFile`·`heightFile`로 세 등록을 만든다. `RegionData` 등록. Field·Monster는 지금처럼 생성자로 받는다 | Game | App → Stage Registry(읽기), `ResourceService` | 없는 `stageId`·없는 파일이면 시작에서 예외(`GameLogger.LogError` 뒤 throw) — 조용히 옛 들판으로 떨어지지 않는다 |
| `Features/Field/View/FieldView.cs:161-163`, `Effect/HD2DView/Utils/TerrainMeshMath.cs:11-18, 52-57` | 마름모 지형 메시(평지 4꼭짓점, 기복 `|x|+|z| ≤ h`) | 새 `TerrainMeshMath.BuildRect(grid)`(평지·기복 둘 다 격자 사각 범위). Main은 `BuildRect`, 룩데브는 `Build` 그대로 | HD2D.View(`TerrainMeshMath`), Game(`FieldView`) | 없음(순수) | 격자 원점이 음수(x −20)일 때, 평지 격자, 기복 격자의 가장자리 칸 |
| `Features/Party/Presenter/LobbyPresenter.cs:61-69`, `App/PlayableProbe.cs:998` | 버튼은 `OnDepartClicked`(첫 원정 분기), 판정은 `StartRegularRun` | 둘 다 `OnDepartClicked()` → `StartRun(seed, scale)` | Game | Party → Run 서비스 | 버튼과 판정이 같은 줄을 지난다(grep `StartRegularRun` 0줄) |
| `Features/Run/Service/RunService.cs:59-60, 137, 159` | `StartRun`이 `_formationService.ResetForRun()`·`_partyMoveService.ResetForRun()`, `Step` ③-1에서 `_partyMoveService.Step(dt)` | `_zoneTravelService.ResetForStage(stage)`·`_zoneTravelService.Step(dt)` 같은 자리 | Game | Run → Stage 서비스(DI 생성자) | 정비(`Prep`) 중에는 `Step`이 안 불려 이동이 멈춘다 — 다음 웨이브에 이어 걷는 케이스 |
| `Features/Field/Presenter/WorldPresenter.cs:284-289, 318-326` | `_rig.Initialize(18°, 31.897, …)`, 초점 = 원정대 중심(마름모 보정) → `SetProjection`·`SetPlacementProjection`·`FloorViewBounds` | `Initialize` 뒤 `_rig.SetFraming(focusScreenY, fitWidthMeters)`, 초점 = (`SideCameraMath.FocusX(anchorX, …)`, 지형 높이, `laneCenterZ`). 뒤 호출 순서 그대로 | Game | Field → Stage 모델(읽기) → HD2D.View 계산에 float로 넘김 | 스테이지가 화면보다 짧을 때 가운데, 4:3에서 거리 42.54m로 바뀐 뒤 `FloorViewBounds` |
| `Effect/HD2DView/View/TiltedCameraRig.cs:18-47` | 원근 20°, 위치 = 초점 + 위 0.95 − 앞 × 거리 (+ 흔들림), `Scale` = 거리로 계산 | `SetFraming` 뒤에만 거리 = `SideCameraMath.Distance`, 위치에 `up × ScreenShift`. 안 부르면 지금과 같음 | HD2D.View | 없음(Game 참조 불가, float만) | `SetFraming` 전후 흔들림·초점 순서 무관(지금 테스트 기대 유지) |
| `Effect/HD2DView/Utils/PerspectiveViewMath.cs:214-240` `PerspectivePlacementMath.Resolve` | 마름모 경계 `fieldLimit` | 사각형 경계 float 4개 | HD2D.View | 없음(순수) | 광선이 사각형 모서리로 나갈 때, 중심이 경계 위일 때 |
| `Features/Monster/Service/MonsterSpawnService.cs:150, 172-207, 236, 269-271`, `MonsterBehaviorService.cs:17,59`, `MonsterRecycleService.cs:28`, `Model/MonsterModel.cs:20-23` | `FieldCells`·`ClampToDiamond` 마름모 | `StageLaneMath.ClampToLane(pos, lane)` 사각형, 카메라 보정은 화면 사각형 | Game | Monster → Stage 데이터(읽기) | 경계 위 점은 안(닫힌 구간), 모서리 |
| `Features/FirstExpedition/Service/FirstExpeditionService.cs:75` | `_movement.ClampCenter(...)` | 파일 삭제 | — | — | `RunService`의 첫 원정 분기(`CreateParty`, `HasEncounter`, `StepEncounter`, `CanStartNextWave`의 `CanLeaveCamp`)도 함께 지움 — `CreateParty`는 `PartyService` 편성(4명, A3)으로 바꾼다 |
| `App/PlayableProbe.cs:1652-1712` | 판정 중 이동·보기 한계를 바꿨다 되돌림(`OverrideMovementLimit`) | 삭제 | Game(`#if UNITY_EDITOR`) | — | 경로가 그 진입점을 부르지 않음(grep). `Editor/DQBackgroundVerification.cs:641`의 `PartyCenterLimitWorld`도 바꿈 |
| 신규 `Features/Stage/Service/ZoneTravelService.cs` | — | D절 상태 전이의 유일한 주인. 대원 좌표를 쓰는 곳은 이것 하나 | Game | Stage → Party 모델(쓰기), `GameLogger`, `EventBus` | `PartyModel` 좌표를 다른 서비스가 쓰지 않는지 grep |

## Q1 요소 목록

- 작성: 2026-11-30, Claude(1단계 시도 2, 시도 3에서 DQ 화면 합침 뒤 코드로 카메라·원경 행을 다시 셈). 센 커밋: `ce5e040a`(시도 2), `d610c0ad`(시도 3 — 카메라 #1, 원경 #9, 후처리 #11, 그림자 #19). 견본: 25d-art-apply `시각-요소-목록.md`.
- 범위: **전투 화면(V2)에 보이는 것 전부.** 로비·정비·결과 화면 UI는 F11에서 바뀌지 않는다(진형 고르기 삭제만 — 옛 코드 정리 절).
- 상태 말: **됨**(지금 게임에 있고 F11에서 바뀌지 않음) / **예정(F11)**(이 기획서가 바꿈) / **예정(F12~F16 중 그 번호)**(뒤 기능이 바꿈, F11은 그대로 둔다) / **나중**(게임 기획서 12절·시각 품질 단계) / **빠짐**(맡은 곳 없음). 빠짐 행은 0개다.

세는 법(검색 결과):

| 무엇 | 어떻게 | 개수 |
|---|---|---|
| 런타임 그림을 그리는 뷰 | `Features`·`Effect`·`UI`·`App`에서 `SpriteRenderer\|LineRenderer\|ParticleSystem\|TextMeshPro\|MeshRenderer\|Image` 를 쓰는 파일(룩데브 `Round*`·`RoundDQ*` 제외) | 31(전투 화면 밖 가방·로비 6, 삭제 예정 5 포함) |
| 코드가 만드는 임시 그림 | `Sprite.Create\|new Texture2D` | 4파일 — `UprightFootShadow`, `UprightContactShadow`, `PlaceholderSpriteFactory`, `EffectSpriteCache`(+ 판정용 `PlayableProbe`) |
| 효과 그림 키 | `Art/HD2D/Effects` 파일 이름 묶음 | 화살·석궁·불덩이(방향 3: right/up/upright), 연쇄 번개, 돌진 선, 폭발, 바닥 4(blast/boom/heal/pulse), 회복, 맞음 별, 포자, 베기 2, 그림자 점 — 69파일 |
| 3D 소품 모델 | `Models/HD2D/Scenery` 프리팹 + `Models/HD2D` | 15종(나무 3, 덤불 2, 바위 2, 돌 2, 풀 2, 꽃 3, 담 2 — 담은 소품 수에 포함) + 다리·천막 = 17 |
| 인물 그림 | `Art/HD2D/RoundDQ2/Characters` 대원 방향 그림, `RoundDQ2/Monsters`의 `_dq_right` | 대원 4명 × (front·down·right·up·upright), 몬스터 5종 + 상태 2(`boar_telegraph`, `puffer_inflate`)의 오른쪽 그림 7장 |
| 장면 오브젝트(빛·후처리·원경) | `Main.unity`의 `m_Name` 검색 | `HD2D Sun` 1, `HD2D Battle Volume` 1, `DQ Far Backdrop` 1, `Backdrop` 5 |

| # | 범주 | 요소 | 지금 모습(검색 근거) | 면 | 빛 | 목표 기준 | 맡은 단계 | 상태 |
|---|---|---|---|---|---|---|---|---|
| 1 | 카메라 | 전투 카메라 | 원근, 세로 시야각 20° 고정, 각 18°, 거리 31.897m, 위치 = 초점 + 위 0.95m − 앞 × 거리, 초점 = 원정대 중심(`TiltedCameraRig`, `view_rules.json`, `PerspectiveFrame`) | — | — | A절(원근·20°·거리 유지, 각 15°, 땅 초점 화면 세로 41%, 좁은 화면 거리 하한 20m 폭, 가로 따라가기). 기준서 K31과 다른 점은 Q2 | F11 | 예정(F11) |
| 2 | 바닥 | 땅·흙길 | 72m 정사각 지형 메시(`field_height.json` 73×73), 흙길 곡선(`field_layout.path`), 풀 재질 `Grass.mat`·길 `Road.mat` | 3D 배경 | 받음 | 기준서 3.1(질감 96텍셀/m 이상), 3.2 땅, K34·K35 | F11 | 예정(F11) |
| 3 | 바닥 | 걷는 길 띠(lane) | 없음(들판 전체가 걷는 곳) | 3D 배경 | 받음 | B절 z −6~+6, 띠 안 열린 땅, 기복 ±0.3m | F11 | 예정(F11) |
| 4 | 지형·물 | 개울·물가 | 연못·물가 둑(`field_layout.water`·`banks`, `FieldPond.asset`, `Pond.mat`) | 3D 배경 | 받음 | 기준서 3.2 랜드마크(개울·다리) — z2 `stream_bridge` | F11 | 예정(F11) |
| 5 | 구역 | 구역 경계 표시 | 없음 | 세운 판 | 받음 | B절 — 경계 x마다 깃발 `flag_01` 1개, 양쪽 배경이 다름 | F11 | 예정(F11) |
| 6 | 소품 근경 | 길 앞쪽(z −6~−24) 풀·돌·꽃 | 들판 전체에 흩어 놓은 배치(`field_layout.placements`) | 3D 배경 | 받음 | Q3 #6 | F11 | 예정(F11) |
| 7 | 소품 중경 | 길 뒤쪽(z 6~25) 나무·덤불·바위 군락, 다리·천막·담 | 같은 배치, 군락 생성 `Tools/map_pcg` | 3D 배경 | 받음 | 기준서 3.1 나무 0.9~1.6m, 3.2 숲 덩어리, K40 | F11 | 예정(F11) |
| 8 | 소품 원경 | 길 뒤 먼 띠(z 25~44) 숲 덩어리·언덕 | 정사각 들판 가장자리 언덕(`TerrainHeightMath`) | 3D 배경 | 받음 | 기준서 3.2 "먼 언덕·숲 흐리고 푸르게" | F11 | 예정(F11) |
| 9 | 하늘·원경 | 맨 위 띠 | `Main.unity` `DQ Far Backdrop` 1개·`Backdrop` 5개(정사각 들판 둘레용, 추정) | 3D 배경 | 받음 | Q3 #9 — 화면 위 끝까지 빈 곳 없음 | F11(배치), 시각 품질 단계(산·바다 원경 다듬기, 11-23 단계 11~14 인계) | 예정(F11) |
| 10 | 빛 | 해·환경광 | `HD2D Sun`(왼쪽 위 고정, 기준서 K43) | — | — | 기준서 3.5 — 값은 그대로 | 됨(F11은 그대로) | 됨 |
| 11 | 후처리 | `HD2D Battle Volume`(원근 깊이로 먼 곳을 흐리는 효과 포함) | 그대로 | 전체 화면 | — | 기준서 3.8 "위쪽 흐림: 몬스터 띠는 약하게" — 15°에서는 화면 위쪽이 초점 뒤 75m까지 보여 18°(40m)보다 먼 땅이 많다. 흐림은 길 띠와 뒷줄 대원 머리(화면 22~64%)에 걸리지 않고 그 위 먼 띠에만 걸리는지 확인 | F11(확인), 시각 품질 단계(다듬기) | 예정(F11) |
| 12 | 빛 | 구름 그늘 | Main 코드에 없음(11-23 단계 11~14 인계 대기, 커밋 `7d45cc57`) | 3D 배경 | — | — | 나중(시각 품질 단계) | 나중 |
| 13 | 가림 | 앞 소품이 인물을 가림 | `FieldOcclusionPresenter`·`OcclusionMath` | 3D 배경 | — | 길 앞쪽에 인물을 가릴 높이의 소품이 없음(Q3 #6). 뒤쪽 소품은 인물 뒤에 그려진다 | F11 | 예정(F11) |
| 14 | 대원 | 정지 그림 4명 | 8방향(`SpriteFacing` front/down/right/up/upright + 반전), 56칸, PPU 48 | 세운 판 | 받음(`CharactersLit.mat`) | E4 — `_dq_right` + 좌우 반전, 기준서 K50 키 | F11 | 예정(F11) |
| 15 | 대원 | 걷기·공격 움직임 | 도트 흔들림(`SpriteMotion`), 공격 동작(`MemberAttackMotion`) | 세운 판 | 받음 | 이동 중 걸음 흔들림이 켜진다(Q3 #15) | F11(이동 중 켜기), F13(공격 옆 시점 맞춤) | 예정(F11) |
| 16 | 대원 | 쓰러짐·피격 | `MemberView` downed 그림, 피격 흔들림 `HitReactionPresenter` | 세운 판 | 받음 | 그대로(피격 동작은 손대지 않음 — 사용자 결정, 현재상태) | F13 | 예정(F13) |
| 17 | 몬스터 | 5종 정지·이동 그림 | 8방향 그림(`RoundDQ2/Monsters` front/right/up/upright, 이동 방식 `MonsterMoveStyle`) | 세운 판 | 받음(`PixelMonster.mat`) | E절 — `_dq_right` + 좌우 반전 | F11 | 예정(F11) |
| 18 | 몬스터 | 상태 그림(멧돼지 예고·복어 부풀기) | `boar_telegraph_*`, `puffer_inflate_*` 방향 그림 | 세운 판 | 받음 | 같은 규칙(오른쪽 그림 + 반전) | F11(방향 규칙만), F14(등장·행동) | 예정(F11) |
| 19 | 그림자 | 발밑 그림자 | `UprightFootShadow`·`UprightContactShadow`(코드가 만든 질감), `FootShadowView` | 눕힌 판 | — | 기준서 "발밑 둥근 그림자" — 바닥에 눕힌 판이라 원근에서 각이 낮을수록 위아래로 더 납작해진다(15°는 18°의 약 0.84배, sin 비). 길 앞 끝 그림자는 뒤 끝보다 1.45배 크다(원근 깊이 비). 발에 붙어 있어야 한다 | F11(확인) | 예정(F11) |
| 20 | 그림자 | 소품 그림자 | `UprightShadowCaster`·`PixelShadowCaster` | 3D 배경 | — | 그대로 | 됨 | 됨 |
| 21 | 월드 UI | 몬스터 HP 바, 피해 숫자, HP 잃음 막대 | `MonsterHpBarView`, `DamageNumberView`, `HpLossBarView` — 머리 위 오프셋 `UprightOffset(height, tilt)` | 세운 판 | 안 받음 | 머리 위에 뜨고 인물·길 띠 밖으로 잘리지 않는다 | F11(각도 바뀐 뒤 위치 확인), F13(옆 시점 맞춤) | 예정(F13) |
| 22 | 효과 | 베기·바닥 효과·폭발·회복·맞음 별·포자·연쇄 번개 | `BurstView`, `GroundMarkRaster`, `ConformedDecal`, `EffectSpriteCache` | 세운 판 / 눕힌 판 | 냄(심만) | 그대로. 눕힌 판(바닥 효과)은 원근 투영을 따라 15°에서 위아래로 더 납작해진다 | F13 | 예정(F13) |
| 23 | 투사체 | 화살·석궁·불덩이(방향 3장), 적 탄 | `ProjectileView`, `EnemyShotView` — 8방향 그림 | 세운 판 | 받음/냄 | 옆 시점 방향 규칙 | F13 | 예정(F13) |
| 24 | 효과 | 주변 움직임(바람·잎 등) | `AmbientEffectsPresenter`·`AmbientMotionMath` | 세운 판 | — | 스트립 맵 범위 안에서만 생긴다 | F11 | 예정(F11) |
| 25 | 화면 UI | 위 구역 표시 `1-1 · 구역 1/4` | 없음 | UI 캔버스 | — | F절, 기준서 3.13 UI 토큰 | F11 | 예정(F11) |
| 26 | 화면 UI | 임시 "다음 구역 ▶" 버튼 | 없음 | UI 캔버스 | — | F절, 누름 영역은 기준서 3.13 F 모바일 규칙 | F11(만듦), F14(지움) | 예정(F11) |
| 27 | 화면 UI | v1 위 표시줄 — 웨이브 글자·웨이브 노드(`waveNodes`)·처치 수(`killsText`)·위협(`threatText`)·남은 시간(`remainingText`)·버닝 표시(`burningLabel`)·배속·일시정지(`UI_BattleHudView` 9~25행) | `UI_BattleHudView` | UI 캔버스 | — | 그대로 두되, 새 구역 표시·"다음 구역" 버튼(#25·#26)과 겹치지 않는다(4:3 포함 네 화면비 캡처로 확인) | F11(겹침 확인), F14(웨이브·버닝 정리) | 예정(F14) |
| 28 | 화면 UI | 아래 대원 카드 줄 4칸(이름·HP) | `UI_MemberStatusView`(지금 HUD 자리) + 전투 아이템 칸 `UI_BattleItemView` | UI 캔버스 | — | F절 — 화면 세로 0~20%, 안전 영역 안 | F11(자리), F13(스킬 버튼·쿨타임), F12(탭으로 고르기) | 예정(F11) |
| 29 | 화면 UI | 조이스틱 | `UI_JoystickView` | UI 캔버스 | — | 지움 | F11 | 예정(F11) |
| 30 | 화면 UI | 첫 원정 대화창·치트 | `UI_FirstExpeditionDialogueView`, `TutorialCheatPresenter` | UI 캔버스 | — | 지움(열린 질문 결정 1) | F11 | 예정(F11) |
| 31 | 화면 UI | 부활 버튼 | `UI_ReviveView` | UI 캔버스 | — | 그대로 | F14 | 예정(F14) |
| 32 | 화면 UI | 선 긋기 표시 | 없음 | 눕힌 판 / UI | — | — | F12 | 예정(F12) |
| 33 | 성능 | 그리기 호출·프레임 시간 | 측정 안 함 | — | — | gdd M5(16.7ms) | 성능 마감(첫 판 끝, 메모리 규칙 "성능은 마지막에 한 번") | 나중 |

상태별 개수(33행): 됨 2(#10·20), 예정(F11) 22(#1~9·11·13~15·17~19·24~26·28~30), 예정(F12~F14) 7(#16·21·22·23·27·31·32), 나중 2(#12·33), **빠짐 0**.

## Q2 원문 대조

| 원문(날짜) | 요구 | 맡은 행·검사 | 상태 |
|---|---|---|---|
| "HD-2D 유지, 옆으로 이어지는 맵 (추천)" (2026-11-29, gdd E4·현재상태 B6) | HD-2D 그림체·배경은 그대로, 카메라를 낮춘다, 맵이 옆으로 이어진다, 대원은 오른쪽 그림을 좌우 반전 | Q1 #1~#9·#14·#17 / AC6·AC11, G2·G3-boundary 캡처 | 기획에 반영 |
| "구역 여러 개를 차례로 (추천)" (2026-11-29, gdd E5·B7) | 스테이지 = 맵 하나, 구역 여러 개, 끝 구역 보스 클리어 = 스테이지 클리어 | B절 z1~z4(z4 `boss`), 데이터 스키마 `kind` / AC12 | 기획에 반영(보스 클리어 판정은 F14) |
| B7의 "한 구역의 적을 다 잡으면 원정대가 다음 구역으로 자동 이동" (2026-11-29, 현재상태) | 구역 클리어 → 자동 이동 | E12(11-30)로 바뀜 → F11 임시 버튼, F14가 V7 선택으로 | 뒤 원문(E12)을 따른다 |
| "굳이 돌아온다는 개념보다는 맵 클리어 여부를 체크해주고, 유저가 원하는대로 선택하는 형태" (2026-11-30, gdd E12) | 구역을 깨면 맵(V7)에서 ✓를 보고 다음 구역을 고름, 돌아오는 연출 없음 | D절 `TryBeginTravel(zoneId)` 자리, `links` 칸 / AC8 | 자리만(F14가 연결) |
| "본길과 막다른길을 해서 마지막에는 최종 보스가 있는 형태" (2026-11-30, gdd E12) | 구역 종류 본길·막다른·보스, 갈림 | 스키마 `kind`·`links`, AC13(막다른 구역 1개짜리 시험 스테이지) | 기획에 반영(1-1은 막다른 없음 — A13) |
| "맵마다 이름 지정하지는 말고" (2026-11-30, gdd E12) | 맵·구역 이름 없음 | 스키마에 구역 이름 칸 없음, 위 표시는 `1-1 · 구역 n/4` | 기획에 반영 |
| "도깨비의 세계나 드래곤 퀘스트처럼 도트 캐릭터에 맵 배경을 원했는데…", "드래곤 퀘스트의 느낌처럼 구현하는걸 원했는데 실제 배경이나 뷰가 너무 많이 달라" (2026-11-21, 아트 기준서 1절 — 배경·시점 follow 드래곤 퀘스트 HD-2D) | 3D 배경 위 도트 인물, 숲 덩어리·완만한 언덕, 발밑 둥근 그림자, 인물 키 화면 세로 8.9%(K32) | Q1 #2·#7·#8·#14·#19 / Q3, Q4 마감 판독 | 기획에 반영. **기준서와 다른 점**(한 줄): 원근·세로 시야각 20°(K30)와 1m 판 8.9%(K32)는 기준서와 같고, 내려다보는 각(K31)만 18° → 15°로 낮추며 그 결과 화면 비율(길 띠 22.3~54.0%, 화면 위쪽에 먼 땅이 더 보임)이 달라진다. 기준서 K31 갱신은 디렉터 몫(이 단계는 기준서를 고치지 않음) |
| 시작 승인 "유료 생성 0, 배경은 이미 들어 있는 HD-2D 모델·재질을 옆으로 이어 배치" (2026-11-30, 디렉터 지시의 이미 결정된 것) | 새 모델·그림 생성 없음 | Q1 #5~#9 모두 기존 모델·그림 | 기획에 반영 |
| "바꾸면서 지우기 (추천)" (2026-11-30, gdd A31) | 옛 뱀서류 코드를 바꾸며 지움 | 옛 코드 정리 절, Q1 #29·#30 / AC14 | 기획에 반영 |

## Q3 품질

레퍼런스는 아트 기준서의 드래곤 퀘스트 HD-2D 관찰(`docs/art/reference/hd2d-dq-20261121/`)과 지금 게임의 최신 캡처다. 숫자 하한에는 상한이나 모양 조건을 같이 둔다.

| # | 요소(Q1) | 이렇게 보여야 됨 | 하지 않을 것 |
|---|---|---|---|
| 1 | 카메라(#1) | 원근 16:9에서 길 가운데 대원 키 10.29%(±0.5%p, 측정), 길 띠가 화면 세로 22.3~54.0% 근처(±3%p). 앞뒤로 6m 떨어진 두 대원이 위아래로 구분된다(초점과 길 뒤 끝 사이 화면 세로 13%p ≈ 140px)되, 앞 끝 대원이 뒤 끝 대원의 1.45배를 넘지 않는다(12.55% / 8.72%) | 길 띠가 화면 아래 카드 줄(0~20%)에 닿거나 위 표시(90~100%)에 닿는다. 화면 위쪽에 땅·원경이 끊긴 빈 곳. 인물 도트가 소수 배율로 번진다(`SnapCard` 픽셀 맞춤 유지) |
| 2 | 땅·흙길(#2) | 풀은 벨벳처럼 고르고(K35 잔 세부 ≤ 인물의 1/3) 큰 명암은 빛과 기복이 만든다. 흙길은 구역마다 모양이 다르게 굽고 경계가 번진다 | 정사각 들판을 그대로 옆으로 잘라 쓴 흔적(길이 화면 밖으로 위아래로 빠져나감), 같은 무늬가 구역마다 같은 자리에 반복 |
| 3 | 길 띠(#3) | 띠 안은 소품 없는 열린 땅, 띠의 위아래 끝이 풀 높이 변화·흙 경계로 자연스럽게 읽힌다 | 띠 경계에 선·벽을 그어 "레인"처럼 보이게 함. 띠 안 소품 |
| 4 | 개울(#4) | z2에서 개울이 길을 가로지르고 다리가 길 위에 놓인다. 물가는 둥근 윤곽 | 사각 물, 다리가 길과 어긋나 대원이 물 위를 걷는 것처럼 보임 |
| 5 | 구역 경계(#5) | 경계마다 깃발 1개가 길 뒤쪽에 서 있고, 경계 양쪽의 배경 구성(B절 `background`)이 한눈에 다르다 | 경계 표시가 길 띠 안에 서서 대원을 가림. 4구역이 같은 배경 |
| 6 | 근경(#6) | 길 앞쪽에는 대원 무릎 높이(0.4m) 이하의 풀·돌·꽃만, 드문드문(화면 아래 20% 카드 줄 밑으로 지나감) | 근경에 나무·큰 바위를 세워 길 위 인물을 가림 |
| 7 | 중경(#7) | 길 뒤쪽에 숲 덩어리·바위 군락(군락 사이 빈 땅 있음), 나무 0.9~1.6m(기준서 3.1) | 고른 간격 흩뿌림, 위에서 본 배치용 크기(나무가 인물의 4배 이상) |
| 8 | 원경(#8) | 먼 띠는 흐리고 푸르게 겹친 언덕·숲, 위로 갈수록 대비가 줄어든다 | 원경 소품이 중경과 같은 선명도·크기 |
| 9 | 하늘·원경(#9) | 화면 맨 위(62~90%)까지 원경·하늘 띠로 채워 빈 단색 영역이 없다. 스테이지 x 0~90 전 구간에서 끊기지 않는다 | 원경 판의 끝이 화면 안에 보임, 정사각 들판용 `Backdrop` 둘레가 화면에 비침 |
| 10 | 후처리(#11) | 길 띠와 그 위 인물(화면 22~64%)은 흐림을 받지 않고, 그 위 먼 띠만 흐리고 푸르게 | 뒷줄 대원 머리가 흐림 띠에 걸림, 먼 띠가 길만큼 선명 |
| 11 | 대원(#14) | 4명 모두 오른쪽을 보고 시작, 왼쪽으로 걸으면 반전(무기 손이 바뀌는 것은 E4 결정으로 받아들임) | 8방향 그림(위·아래 방향)이 전투 화면에 나옴 |
| 12 | 걷기(#15) | 구역 이동 중 4명 모두 걸음 흔들림이 돈다 | 정지 그림이 미끄러지듯 움직임 |
| 13 | 몬스터(#17·#18) | 5종 모두 이동 방향을 본다(오른쪽 그림 + 반전) | 위·아래 방향 그림이 나옴 |
| 14 | 발밑 그림자(#19) | 발에서 시작하는 둥근 그림자, 원근 투영대로 15°에서 18°보다 조금 더 납작하고 앞쪽이 크다 | 발에서 떨어진 그림자, 납작해진 그림자를 화면에서 따로 늘려 18° 모양에 맞추기 |
| 15 | 위 구역 표시·버튼(#25·#26) | 안전 영역 안, 기준서 3.13 글꼴·색 토큰, 버튼 누름 영역은 3.13 F 하한 이상 | 노치에 가려짐, v1 위 표시줄과 겹침 |
| 16 | 아래 카드 줄(#28) | 4칸이 같은 크기로 안전 영역 안 아래 20%에 줄지어 있고 이름·HP가 읽힌다. 스킬 버튼 자리는 빈 칸으로 남는다 | 홈 표시줄에 가려짐, 칸이 길 띠 위 인물을 덮음 |

## Q4 검증

| 무엇을 | 어디서 | 어떻게 | 언제 | 다른 신호 | 대신 뺄 검사 |
|---|---|---|---|---|---|
| 계산(원근 거리·초점 높이·가로 따라가기·길 경계·방향·이동 전이) | EditMode | AC6~AC11 테스트(`--filter`) | 단위마다(그 계산을 바꾼 커밋) | 숫자 | 계산 확인용 Play |
| 데이터 | 터미널 | `check_data.py` + `--self-test`, `StageDataLoadTests` | 데이터를 바꾼 커밋 | 형식·참조 | — |
| 구역 1 첫 화면 | Play | `playable.py --until G2 --one-size` 캡처 1장 | 카메라·맵 단위 | 화면 | 여러 화면비(마감으로) |
| 구역 경계·이동 중 | Play | G3-travel·G3-boundary(시간 멈춤 캡처) | 이동 단위 | 화면 + `IsTraveling` | — |
| 걷기 움직임(0.6초 주기) | Play | 짧은 경로 파일 `tools/playable/f11-travel-burst.json`의 `burst` 16장(이동 중) — 판정 경로가 아니라 움직임 확인용(playable-check "burst") | 이동 단위 1회 | 연속 프레임 | 정지 캡처로 걷기 판정 |
| 맵 전체 구성 | 에디터 | 스테이지 전체 조감 1장 + 구역 기준점 4곳(z1~z4 x 15·34·54·74) 캡처 — 기존 `Editor/HD2DMainPlateCapture.cs`에 위치 인자만 더해 쓴다 | 맵 단위 마감 1회 | 구성(반복·빈 곳·경계) | 구역마다 Play 이동 |
| 지형 끝·원경 끝 | 에디터 | **가장 넓은 21:9(2520×1080)**에서 맵 양끝 구역(z1 x 15, z4 x 74) 기준점 캡처 2장 — 화면 좌우 위 모서리까지 땅·원경이 이어지고 지형 메시 끝·마름모 잘림이 보이지 않는다(A절 계산 x −18.10 / 107.10) | 맵 단위 마감 1회 | 화면 가장자리 | 다른 화면비의 양끝 캡처(21:9가 가장 넓다) |
| 상태별 화면 | Play | G2(전투 시작), G3-boundary(이동 중), G3(도착) | 마감 | 화면 | — |
| 화면비·안전 영역 | Play | 마감 실행(`--until G3`, `--one-size` 없음) G1·G2·G3 네 크기 + Device Simulator 노치 기기 1대. 4:3 캡처에서 위 표시줄(#27)과 구역 표시·버튼 겹침도 본다 | 마감 1회 | 잘림·겹침 | 단위마다 화면비 |
| 보이는 품질(Q3) | 캡처 | 마감 캡처를 Opus가 열어 Q3 행마다 확인/미확인을 적는다(화면 판독은 Opus 몫 — 모델 역할 분담). 두 모델 눈가림 판독은 시각 품질 단계 몫 | 마감 1회 | 판독 | 디렉터의 같은 캡처 재열람(판독 기록이 있으면) |
| 회귀 | EditMode | 테스트 전체 1회(AC15) | 마감 1회 | 기대값 | 단위마다 전체 테스트 |
| 성능 | — | 하지 않음 | 첫 판(F16) 끝 한 번, 숫자만 | — | F11 안의 모든 성능 측정 |

## Q5 예상 지적

| # | 예상 지적 | 바꿀 것 | 맡은 행 |
|---|---|---|---|
| 1 | "배경이 위에서 본 배치 그대로라 옆 시점과 안 맞는다" | Q3 #2·#6·#7 — 띠별(근경·길·중경·원경) 배치 규칙, 정사각 들판 재사용 금지. Q4 맵 전체 조감 | #2·#6·#7 |
| 2 | "맵이 짧다 / 구역이 다 똑같다" | 구역마다 `background` 다름(B절), 생성 씨앗에 스테이지·구역 id를 넣는다(data-driven 규칙). Q4 구역 4장 나란히 | #2·#5·#7 |
| 3 | "대원이 작다" | 16:9 길 가운데 10.29%(앞 끝 12.55%)로 측정(Q3 #1). 4:3은 7.73%로 정함(결정 표). 크기를 바꾸려면 `distance`·`fitWidthMeters` 값만 | #1·#14 |
| 4 | "땅이 납작해서 앞뒤가 안 읽힌다" | Q3 #1의 깊이 구분 조건, 사람 확인 AC16. 각도는 데이터 값(결정 2) | #1·#3 |
| 5 | "화면 위가 비어 있다 / 하늘이 이상하다" | Q3 #9 — 맨 위까지 원경으로 채움, 원경 끝이 보이면 실패 | #8·#9 |
| 6 | "구역이 어디서 바뀌는지 모르겠다" | 경계 깃발 + 배경 차이(Q3 #5), G3-boundary 캡처 | #5 |
| 7 | "걸어가는 게 미끄러진다 / 느리다" | Q3 #12, burst 연속 캡처. 속도는 데이터 값(결정 2) | #15 |
| 8 | "몬스터가 화면 위아래 밖에서 튀어나온다" | 길 사각형 경계(AC10). v1 생성 모양 자체는 F14 | #17 |
| 9 | "아래 카드가 대원을 가린다" | 길 앞 끝 22.31%(16:9)·27.68%(4:3) > 카드 20%(Q3 #1·#16), 화면비 캡처 | #3·#28 |
| 10 | "그림자·바닥 효과가 찌그러졌다" | Q3 #14 — 원근 투영이 만든 납작함만 허용, 발에서 시작 | #19·#22 |
| 11 | "뒷줄 대원이 흐릿하다" | Q3 #10 — 화면 22~64%에 흐림 없음 | #11 |
| 13 | "위에서 내려다보는 느낌이 그대로다 / 옆 시점 같지 않다" | 각은 데이터 값(결정 표). 12° 이하로 낮추려면 화면 위가 땅 밖(먼 클립 뒤)으로 나가므로 원경 판·`farClip`·`FloorViewBounds`를 함께 바꿔야 한다 — 그때는 기획서를 고친다 | #1·#9 |
| 12 | "몬스터·대원이 위나 아래를 본다" | Q3 #11·#13 — 전투 화면은 오른쪽 그림 + 반전만 | #14·#17 |

## Q6 기획 검토

구현 전 L2 설계 검토(design-reviewer → Codex gpt-6.2-astra, 추론 medium, 읽기 전용)에 Q1~Q5 검토(목록 누락·원문 어긋남·품질·검증 범위)를 묶어 2026-11-30에 받았다. 디렉터가 기록한다.

| 회차 | 결과 파일 | 판정 | 내용 |
|---|---|---|---|
| 설계 검토 | `.director/evidence/20261130-f11-sideview/reviews/f11-design-r001.md` | FAIL | 필수 7건 D01~D07(4:3 ScreenShift, 마름모 지형 생성, 스테이지 지형 DI 계약, 출발 처리·Probe·테스트 이행, check_data 폐기 규칙, C7 지역 배경, G3 경계 멈춤), 후속 S01~S03 |
| 수정 확인 1 | `.director/evidence/20261130-f11-sideview/reviews/f11-design-fix-r001.md` | FAIL | D01~D03·D05~D07 닫힘, D04 부분(지우는 Probe 메서드 호출부) |
| 수정 확인 2 | `.director/evidence/20261130-f11-sideview/reviews/f11-design-fix-r002.md` | PASS | D04 닫힘(호출부 12곳 처리 방향, AC14 호출부 0건), S01 수치 맞춤. 필수·후속·열린 지적 없음 |

검토가 확인하지 않은 것: Unity 컴파일·EditMode·G1~G3 Play·네 화면비 캡처·사용자 체감(구현 단계와 마감에서 본다).

VERDICT: PASS
