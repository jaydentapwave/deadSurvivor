# 1-1 몬스터 공격과 피격 표시

2026-12-24 KST · 시작 b8648e53 · [기획과 배수](../features/lab-1-1/plan.md) · [조정 전 실제 반자동 관찰](../../output/verification/incoming-1224/report.md) · [변경 소스 지문](../../output/verification/monster-impact-1224/source.sha256)

첫 2구역은 상점에 도달할 수 있게 두고, 이후 적에게 둘러싸이면 치유가 따라가지 못하게 조정했다. 사용자가 승인한 3~5배를 출발점으로 삼았다. 일반 적은 종전의 약 2.85~4.27배, 우두머리 멧돼지는 4.42배다. 기존 반자동 3구역에서 방어 17% 브루노가 슬라임에게 받는 피해는 추가 경감이 없으면 5 × 0.91 × 0.83 = 3.7765다. 치유량과 장비 효과는 유지했다. 이전 관찰과 같은 배낭으로 재실행하지는 않았다.

## 전투 측정

Unity 6000.4.3f1 검증 사본의 [측정 코드](../../output/verification/monster-impact-1224/ImpactSample.cs)에서 새 저장, 적 수 1배, 30Hz, 패시브 시드 73, 매번 첫 카드, 본길, 상점 무구매, 직접 명령 없음. 시험판의 실제 구역·장비·명령·전투 서비스를 사용했다. 아래 결과는 신규 기본 장비에서 오는 압박을 비교한 값이다. 직접 플레이 승률을 추정하지 않는다.

[변경 전](../../output/verification/monster-impact-1224/baseline.csv) 첫 세 시드 101·202·303의 multi=1은 네 조합 모두 전원 생존으로 12판 승리했다. [적용 후](../../output/verification/monster-impact-1224/modes.csv) 같은 시드에서는 9판 승리했다. 최종 판정은 101의 1~10배에 해당하는 시드를 썼다.

| 편성 | 조작 | 1구역 완료 | 2구역 완료 | 3구역 완료 | 최종 승리 | 한 명 이상 쓰러진 판 |
|---|---|---:|---:|---:|---:|---:|
| 자유 | 자동 | 10 | 10 | 10 | 3 | 8 |
| 자유 | 반자동 | 10 | 10 | 10 | 6 | 4 |
| 기존 | 자동 | 10 | 10 | 10 | 6 | 5 |
| 기존 | 반자동 | 10 | 10 | 9 | 1 | 9 |

기존 직업 반자동이 가장 어렵다. 직접 명령과 상점 구매로 얼마나 완화되는지는 미확인이다. 기존 직업과 자유 편성의 별도 데이터에서 일반 웨이브의 반자동 피해 배수만 선택적으로 덮어쓴다. 직접 소환은 기존 수치를 쓴다.

## 판정

- PASS · [컴파일](../../output/verification/monster-impact-1224/release-compile.json), [데이터](../../output/verification/monster-impact-1224/data.log), [잘못된 데이터 83종 거부](../../output/verification/monster-impact-1224/data-test.log). 미커밋 동시 작업을 포함해 사본과 원본의 해당 소스·데이터를 대조했다. 별도 장면 저장이나 사용자 저장 조작은 없다.
- PASS · 관련 EditMode [행동 24](../../output/verification/monster-impact-1224/mixed-MonsterBehaviorTests.log), [동작 16](../../output/verification/monster-impact-1224/mixed-MonsterViewStateTests.log), [생성 10](../../output/verification/monster-impact-1224/modes-MonsterSpawnTests.log), [숫자 14](../../output/verification/monster-impact-1224/release-DamageNumberMotionTests.log). [최종 밸런스 측정](../../output/verification/monster-impact-1224/modes-ImpactSample.log)은 별도다.
- PASS · [자유 편성 자동 입력과 정리](../../output/verification/monster-impact-1224/final-play.log). [실시간 기록](../../output/verification/monster-impact-1224/frames.csv)에서 6.000초 준비, 6.200초 몸 높이 81.8%, 6.233초 앞으로 0.24 이동하면서 타격, HP 190 → 186.20. [1920×1080 프레임](../../output/verification/monster-impact-1224/impact.png)에서 빨간 4가 적의 11과 분리됐다. 하단 HP는 기존 올림 표시로 187이다. 임시 저장 해제와 Play 종료를 확인했다.
- FAIL · [사본 콘솔 오류 0 조건](../../output/verification/monster-impact-1224/errors.log). Play 진입마다 UnityEditor.Search.SearchDatabase 인덱스 초기화 예외가 1회씩 있었다. 해당 예외 스택에 게임 코드가 없다.
- NOT_RUN · 전체 회귀, 갈림길 밸런스, 장기 성장, 기기별 확인. 버섯은 EditMode에서 발사와 준비 프레임을 확인했다.
- PASS · 19:17~19:19 Claude Opus 5.5 [클라이언트 검토](../../output/verification/monster-impact-1224/validator-client.json)와 [계산 검토](../../output/verification/monster-impact-1224/algorithm-tester.json). 실제 HP 감소 숫자는 같은 맵을 쓰는 본편 1-1에도 표시된다. 준비 시간과 피해 배수의 변경은 시험판에만 적용한다.
- Unity CLI 참고 문서는 unity-cli.md, integration-advanced.md, playmode-verification-loop.md, unity-pipeline.md, connectivity.md, editor-lifecycle-and-observability.md, scripts.md, runtime.md, build-and-compilation.md, capture.md다.

## 진행과 놓친 점

19:08~19:19 약 11분. 19:08~19:10 원본 대조·사본 준비, 19:09~19:14 동작·표시 구현과 측정 병행, 19:14~19:16 모드별 조정과 겹침 보완, 19:16~19:17 재검사, 19:17~19:19 검토와 기록. Claude 검토 출력 14,400토큰. [session_time 집계](../../output/verification/monster-impact-1224/time.log)에 이번 요청과 Codex 두 하위 실행 사용량은 없어 미집계다.

- 초기에 일괄 4배에서 자유 자동 2구역 실패가 나왔다. 당시 자유 자동의 반복 측정은 반자동 체력 배수가 남을 수 있어 정량 비교에서 제외했다. 사본 복사 중 다른 세션의 변경으로 차이 목록이 달라진 첫 시험도 제외했다. 독립 로드가 적용된 원본을 다시 대조하고 [준비 동작 포함 시험](../../output/verification/monster-impact-1224/windup.csv)과 [적 종류별 조정](../../output/verification/monster-impact-1224/mixed.csv)을 확인했다. 두 경우 모두 자유 자동 0/6, 반자동 6/6 승리로 나뉘어 최종 모드별 배수를 적용했다.
- [첫 화면](../../output/verification/monster-impact-1224/impact-overlap.png)에서 적과 아군이 포개지면 빨간 4와 보라 11이 겹쳤다. 다른 대상 사이의 간격을 계산에 포함해 화면 중심 방향으로 아군 표시를 옮겼다. 회복도 함께 움직인다.
- [표시 재검사 13/14](../../output/verification/monster-impact-1224/final-DamageNumberMotionTests.log)에서 두 객체를 반환한 뒤 특정 객체를 먼저 꺼낼 것이라는 가정이 틀렸다. 적 숫자는 표시한 채 피격 객체만 반환하고 회복 표시 초기화를 검사해 14/14로 통과했다.
- 워크플로우 갱신 후보인 동시 피격 프레임과 사본 대조, 풀 반환 순서 주의점을 [2D 확인 범위](../workflows/2D-확인-범위.md)에 반영했다. 별도 단일 숫자 Play는 생략한다. 모드별 배수 검사에는 기존 웨이브 검사를 재사용했다.

## 커밋 분리 확인

19:21~19:22 KST. 자유 편성의 배율표와 메타파일은 포함하고, 다른 세션에서 작업 중인 자유 편성 구현은 제외했다. 몬스터 준비 테스트가 아직 커밋되지 않은 `LabRuleSet`을 직접 참조하던 부분은 기존 `LabProfile.Switch` 호출로 정리했다. 슬라임·버섯 각각 자동·반자동 네 사례는 유지했다. 커밋 대상만 추출해 Unity Roslyn으로 Game과 Game.Tests.EditMode를 각각 컴파일하고 데이터 검사를 통과했다. 앞선 64개 테스트 및 40판 측정은 자유 편성 구현이 함께 있던 작업 폴더 기준이다. 테스트 호출 변경 후 Unity 재실행은 하지 않았다.
