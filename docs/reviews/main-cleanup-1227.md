# 2026-12-27 · Main 단일 씬 정리

사용자 요청에 따라 Main에서 진입하는 본편, 기존 직업과 자유 장비의 자동·명령 모드를 남겼다. 구버전과 시연은 Unity 임포트 범위에서 분리했다. 기준 커밋은 `1b235a77`이다.

## 제거한 에디터 메뉴의 근거

기준 커밋의 `Assets/Game/02.Scripts/Editor/` 아래 파일을 대조했다. Main 이름이 붙은 초기 생성기와 사용이 중단된 메뉴도 정리 범위에 포함했다.

| 파일 | 제외 이유와 남긴 경로 |
|---|---|
| MainSceneBuilder.cs | 38~45행의 최초 생성 전용 메뉴다. Main 또는 MonsterView 프리팹이 이미 있으면 즉시 반환한다. 이 프로젝트에는 두 파일이 모두 있으며 기준 커밋과 내용이 같다. 빈 프로젝트에서의 최초 생성은 이전 커밋으로만 재현할 수 있다. |
| MainSceneHD2DBackgroundMigration.cs | 15행에서 폐기 안내 예외를 던졌다. 제작 메뉴는 MainSceneDQScreenMigration.Apply를 사용한다. |
| MainSceneHD2DEffectsMigration.cs | 16행에서 같은 예외를 던졌다. Main용 이펙트 반영 코드는 HD2DFxMigration에 남겼다. |
| MainSceneTiltedViewMigration.cs | 9행에서 MainSceneDQScreenMigration.Apply를 그대로 호출한 중복 메뉴다. 원래 대상인 DeadSurvivor/DQ/Apply Main screen은 유지했다. |
| UiArtSceneUtils.cs | 15행에서 교체 안내 예외를 던졌다. 현행 MainSceneHudUiMigration과 그 ApplyToCanvas를 직접 호출하는 UiArtLayoutTests 249행은 유지했다. |

남은 Assets/Game과 Tools에서 해당 메뉴 문자열이나 클래스의 실행 호출은 발견되지 않았다. Tools/map_pcg의 이전 구현 언급은 주석이다. HD2DFxMigration은 제거한 효과 폴더를 아틀라스에서 다시 빼는 처리만 정리했으며 AtlasPath는 가져오기에서 사용한다. DQPainted는 File.Copy로 읽는다. [제작 입력과 재생성](../../SourceArt/README.md)을 참고한다.

## 기존 실패와 비교

EditMode 전체는 **FAIL 1,261/1,270**이다. 정리 전 커밋의 Assets·Packages·ProjectSettings·3dkit/unity를 별도 사본에 펼쳐 Unity 6000.4.3f1에서 실패한 9건만 재실행했다. 이름과 실패 지점 및 비교값이 9건 모두 일치했다. 과거 사본의 첫 임포트에서는 Shader Graph의 GUID 컴파일 오류가 있었고 이어진 자동 컴파일이 성공한 뒤 테스트가 끝났다. 원래 테스트의 조건과 현재 게임의 UI·저장 규칙은 유지했다.

| 검사 | 기존 실패 |
|---|---|
| HudUiSceneTests.BottomHudMeetsArtContract | MemberStatus1 너비 0, 기준 44 |
| PortraitSkillFeedbackTests.PortraitShowsNoTargetOnItsCardAndClipsHealingToRemainingHp | 첫 텍스트가 빈 값, 기대값은 대상 없음 |
| TestCheatTests.OldSaveStillLoads | 예전 저장값을 읽은 뒤 필드 목록에서 choice, settlement, waitingWeapons가 추가됨 |
| UiArtLayoutTests.DamageDigitRenderersReusePoolAndKeepF6HeightAndFade | 숫자 10자리와 회복 기호까지 11개, 기대값 10 |
| UiArtLayoutTests.MemberPortraitKeepsInformationSeparateAndDownedNameVisible 4건 | 폭 115에서 이름 위치, 폭 156·190·205에서 글자 색상 차이 |
| UiArtLayoutTests.SceneArtMenuLeavesNoStaticPlaceholderImagesAndKeepsSafeAreaParents | 스프라이트의 에셋 경로가 빈 값 |

## 반영 내역

| 커밋 | 내용 |
|---|---|
| `9f7d998b` | Main 단일 빌드 목록, 기본 템플릿 경로, 단일 장면 검사 및 [스테이지 재진입 계약](../features/f16-map/plan.md) |
| `6fb13b1a` | Lookdev 3개와 SampleScene, 시연 전용 코드와 자료, 중복 메뉴 정리 |
| `30b0e805` | 구버전 33개 씬과 자체 Resources 및 코드 분리. 비추적 캡처 두 폴더는 로컬에서 이관 |
| `5d20a57f` | [제작 원본](../../SourceArt/README.md) 분리와 모델 카탈로그·에디터·Python 도구 경로 수정 |
| `ecd67986` | 상점과 배낭이 공유하는 ItemEffectText를 분리하고 표적을 찾을 때 대원 목록 복사 제거. 피격 기록용 문자열과 콜백을 에디터에서만 생성 |
| `21078199` | 본편 대원 선택 시 시험판 전용 배낭 열기 차단과 회귀 검사 추가 |

### 전후 수치

| 범위 | 이전 | 정리 후 |
|---|---:|---:|
| Assets 내 씬 | 38 | 1 |
| Assets 파일 | 6,120 | 1,755 |
| Assets 원본 | 873.87 MiB | 128.41 MiB |
| Game/03.Resources | 2,623개, 283.01 MiB | 1,232개, 117.67 MiB |
| Game C# | 528 | 476 |

.meta 및 숨김 파일을 제외했다. 로컬 보관본이 남아 있어 디스크 여유 공간이나 배포 크기 변화로 해석할 수 없다. 정리 전 파일 6,120개 중 1,753개는 Assets에 유지했고 52개는 제작 경로로 이관했다. 나머지 4,315개는 로컬에만 보관했다. 코드 분리로 C# 파일 2개를 추가했다. 이동한 원본과 .meta는 프로젝트 안의 `output/main-archive-1227/`에 trial, legacy, sources로 나눠 이동한 다음 SHA-256으로 대조했다. Git 비추적 캡처 2,170장도 포함한다. 복구할 때에는 `output/verification/main-cleanup-1227/result.csv`의 경로별 대응과 단계별 .tsv를 확인한다. 비추적 캡처는 Git으로 복원할 수 없으므로 이 보관본을 지우지 않는다. 루트 output에는 기존 테스트 입력과 작업 자료도 있어 일괄 삭제하지 않았다.

### 조사 중 수정한 판단

- 정적 분류에서 분리 후보였던 공격 이미지 20개가 실제 Unity 의존 목록에 있었다. 원위치에 남겼다. 추가로 Main 배경 제작 프리팹 11개에서 참조하는 재질과 메시도 보존했다. 처음 제시한 124 MiB는 제작 입력을 더 분리할 때의 예상치였다.
- Unity 의존 경로와 제작 경로를 함께 확인했다. 이 방식으로 확인하면 폴더 이름을 바탕으로 한 단독 판정은 생략할 수 있다. 아래 정리 절차에 반영했다.
- 독립 검토에서 제외한 메뉴 5종의 근거가 부족하다는 지적을 받았다. 이 문서 첫 표에 기존 코드와 대체 경로를 명시했다. Claude Opus 5.5 medium 클라이언트 검토 PASS, 사양 검토 FAIL 후 같은 항목 수정 확인 PASS. 두 호출의 출력 6,760토큰, 입력 4토큰, 캐시 생성 114,639토큰, 캐시 읽기 5,220토큰이다. Codex 대화의 토큰 집계는 제공되지 않았다.
- 설정과 소스는 다른 세션에서 편집하는 문서와 분리해 커밋했다. 현재 상태와 공용 2D 확인 절차 문서에는 동시 편집이 있어 이번 기록을 직접 덧붙이지 않았다.

## 플레이에서 발견한 본편 입력 오류

기존 직업 자동·명령 전투와 본편 지도·1-2 출전을 연결한 검사에서 10/11단계까지 진행한 뒤 `BattleHudPresenter.RefreshInventory`가 매 프레임 예외를 냈다. 대원 선택 버튼에 시험판용 배낭 동작까지 연결되어 본편에서 비어 있는 Lab의 번역을 읽는 것이 원인이었다. `21078199`에서 초상화 카드를 쓰는 화면에만 배낭 열기를 허용했다. 본편 대원 선택과 배낭 미생성을 함께 보는 회귀 검사를 추가했다. 정리 전부터 같은 입력에서 발생했는지는 확인하지 않았다.

## 검증과 근거

2026-12-27 KST, Unity 6000.4.3f1. 로컬 기록의 기준 경로는 `output/verification/main-cleanup-1227/`이다. 정리 후 Assets의 Git 트리는 `8414ab3f66433c9a32c94c8489dddeebbafff3a9`다. Main.unity는 기준 커밋과 동일하다.

| 항목 | 판정 | 근거 |
|---|---|---|
| 단일 빌드 씬 | PASS | BuildSettingsTests 1/1, stage1-tests.log. Main이 유일한 활성 씬이다. |
| 컴파일 | PASS | stage1, trial, legacy, sources, code, hud의 각 *-compile.json에 컴파일 오류 0건 |
| Unity 참조 | PASS | Main, Resources 입력 249개, PC·모바일 렌더 파이프라인에서 추적한 1,034경로가 동일하다. unity-before.txt와 unity-after.txt를 바이트 단위로 대조했고 파일 1,025개와 폴더 9개가 모두 존재했다. 누락·고립 .meta 0건 |
| 원본 대조 | PASS | trial 2,697개, legacy 6,033개, sources 320개 해시 일치. 제작 입력 52개 104.27 MiB는 별도로 Git에 포함. 메시 9개 재변환 비교, 배경 복사 입력 12개와 카탈로그 경로 30개 확인 |
| 전체 EditMode | FAIL | 코드 정리 후 HUD 수정 전 all-tests.log, 기준 사본 baseline.xml, 비교값 comparison.txt. 기존 실패 9건은 위 표 참고 |
| HUD 수정 확인 | PASS | hud-test.log의 SkillButtonPresenterTests 12/12. 본편과 시험판 네 조합을 검사했다. 수정 뒤 전체 테스트는 반복하지 않았다. |
| 기존 직업과 본편 | FAIL → PASS | legacy-main/report.json과 legacy-errors.json에서 예외 확인. 수정 후 같은 legacy-main.json으로 11/11단계, 61.2초. legacy-recheck의 11-stage_1_2_101_depart-1920x1080.png에서 1-2 첫 전투와 대원 선택을 확인했다. |
| 자유 장비 | FAIL | Tools/playable/classless-squad.json의 35/48단계 통과. 자동 전투의 네 구역과 복귀를 통과했다. 반자동은 두 구역을 깨고 D1에서 패배했다. free/36-Lab-d1-choice-fail.png에서 처치 61, 전투 불능 3명, 공격 가능한 대원이 없는 상태를 확인했다. 레나 선택을 180초 기다린 뒤 중단됐다. |
| 자유 장비 반자동 분리 실행 | FAIL | command-repeat.json은 같은 시드 58846216으로 원래 1~2단계와 26~48단계를 실행한다. 상점 두 곳과 레나 선택 대기 중 결과 화면이 나오면 바로 실패하도록 했고 성공 조건은 유지했다. 19/25단계 통과. D1과 3구역을 통과한 뒤 보스전에서 패배했다. command-repeat/20-Lab-z4-result-fail.png에서 구역 4/5, 처치 136, 전사 4명을 확인했다. |
| 반자동 승리 후 복귀와 재도전 | NOT_RUN | 두 번 모두 승리에 도달하지 못했다. 정리 전과의 인과관계는 확인하지 못했다. 게임 수치와 승리 조건은 바꾸지 않았다. |
| 별도 플레이어 빌드와 다른 화면비 | NOT_RUN | 에디터에서 임시 저장으로 1920×1080 한 비율만 확인했다. |

마지막 확인에서 Play가 종료됐고 미저장 씬이 없었다. 대상 에디터 콘솔은 오류 0건, 경고 11건이었다. 임시 저장 경로 지정이 7건, 메모리리스 깊이 버퍼 경고가 4건이다. 기본 로그는 다른 프로젝트의 것이어서 대상 에디터 콘솔과 컴파일 응답만 근거로 삼았다.

Unity CLI에서 확인한 안내 문서는 integration-advanced.md, playmode-verification-loop.md, build-run-test.md, connectivity.md와 commands 아래 scripts.md, editor-lifecycle-and-observability.md, build-and-compilation.md, wait.md, runtime.md, capture.md다.

## 작업 시간과 다음 정리에 반영한 점

단계별 작업은 일부 겹친다. 총시간은 사용자 실행 요청부터 계산했다.

| 시각 | 활동 |
|---|---|
| 13시 55분 04초~13시 57분 12초 | 사전 확인, Unity 의존 목록 확보, 빌드 목록 변경과 검사 |
| 13시 57분 12초~13시 58분 29초 | 시연 및 구버전 분리, 캡처와 .meta 보존 |
| 13시 58분 29초~14시 00분 35초 | 제작 입력 이관, 변환기와 참조 대조 |
| 14시 00분 35초~14시 01분 23초 | 실행 코드 정리와 컴파일 |
| 14시 01분 23초~14시 03분 49초 | 전체 EditMode |
| 14시 04분~14시 09분 36초 | 기준 사본 검증, 검토와 수정 확인, 코드 커밋 및 경로표 |
| 14시 04분 17초~14시 12분 07초 | 자유 장비 자동·반자동 연속 플레이 |
| 14시 12분 28초~14시 17분 19초 | 기존 직업과 본편 검사, 예외 분석과 수정, 회귀 검사와 플레이 재확인 |
| 14시 17분 20초~14시 21분 44초 | 자유 장비 반자동 재확인과 복구 자료·링크·해시 대조 |
| 14시 21분 44초~14시 22분 | 결과 화면과 콘솔 확인, 기록 마감 |

총 약 27분. 워크플로우 갱신 후보인 Unity 의존 목록 대조, 제거 메뉴별 근거, 모드별 공용 입력 확인과 대기 중 패배 조기 감지를 [Main 정리 절차](../workflows/Main-리소스-정리.md)에 반영했다. 정식 플레이 경로의 통과 조건은 그대로 뒀다. 이번에는 180초 대기가 가장 큰 낭비였다. 검토 입력은 캐시 생성량이 컸으므로 다음에는 단계별 차이와 메뉴 근거를 처음부터 함께 제공한다. `session_time.py --markdown`은 검토 세션의 JSONL이 없어 BLOCKED였다. 앞서 기록한 검토 토큰 수는 review.json과 recheck.json의 usage 합계다. 하위 에이전트는 사용하지 않았다.
