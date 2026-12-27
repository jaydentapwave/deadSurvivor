# 자유 장비 원정의 무기 스킬 자동 발동

2026-12-28 KST · 기준 커밋 `b55984aeba36241eb0f19f53be44b4f4584dccbd` · 작업 시작 00:16. 시작 당시의 미커밋 장비 13종·패시브 16종 변경 위에서 구현했다. [승인 기획서](../features/auto-skills/plan.md)

단궁을 장착하고 출발 버튼을 누른 뒤 스킬 입력 없이 전투 시각 2.233초와 9.233초에 스킬이 발사됐다. 데이터의 7초 간격과 일치했다. 같은 시각 단궁의 일반 공격 누적 횟수는 각각 1회와 9회였다. [입력·카운트 로그](../../output/verification/auto-skills-1228/final-play.log) · [두 번째 발동 프레임](../../output/verification/auto-skills-1228/second-release.png)

## 작업 파일

| 파일 | 구현 |
|---|---|
| [CombatService.cs](../../Assets/Game/02.Scripts/Features/Combat/Service/CombatService.cs) | 장착 무기 슬롯별 스킬 시계, 원정 위력·사거리에 고유 배율 적용, 타격 프레임의 적·부상자 재선정, 성공한 발동 집계. 일반 공격을 먼저 예약해 같은 모션에서 독립적으로 처리한다. |
| [CombatModel.cs](../../Assets/Game/02.Scripts/Features/Combat/Model/CombatModel.cs) | 대기 동작을 버릴 때 미발동 자동 스킬의 시계를 돌려준다. |
| [RunService.cs](../../Assets/Game/02.Scripts/Features/Run/Service/RunService.cs) | 첫 웨이브를 전투 서비스에 알려 다음 웨이브에서도 개별 스킬의 남은 시간을 이어간다. |
| [LabTests.cs](../../Assets/Game/Tests/EditMode/LabTests.cs) | 중복 무기·사거리·투사체·독립 카운트·치유 재선정·취소·웨이브 경계를 확인한다. |
| [ClasslessSquadTests.cs](../../Assets/Game/Tests/EditMode/ClasslessSquadTests.cs) | 일반 공격과 스킬의 사거리가 다른 경우, 두 폭발 범위에서 각각 받아야 하는 피해를 확인한다. |

## 실행 결과

Unity 6000.4.3f1. 프로젝트 안의 새 사본 `output/verification/auto-skills-1228/VerifyAuto`에서 컴파일하고 이름 필터로 EditMode를 실행했다. Play는 같은 사본의 OutGame 장면과 별도의 임시 저장 폴더를 사용했다. [소스 SHA-256](../../output/verification/auto-skills-1228/source.sha256)

| 시각(KST) | 확인 | 결과 |
|---|---|---|
| 00:18:00 | 변경 전 관련 테스트 | PASS 20/20. [결과](../../output/verification/auto-skills-1228/baseline.xml) |
| 00:19:48–00:19:55 | 구현 후 관련 EditMode | 193개 중 190개 통과, 3개 실패. 화염 지팡이의 스킬 폭발 반경까지 일반 공격 반경으로 가정한 사례 2개와 한 번에 큰 시간 간격을 진행해 이미 명중한 단궁 투사체를 찾던 사례 1개였다. [결과](../../output/verification/auto-skills-1228/editmode.xml) |
| 00:20:37 | 실패 사례와 동일 메서드의 도끼 사례 | PASS 4/4. 지팡이 일반 폭발 바깥에서는 스킬 피해만, 두 반경 바깥에서는 피해 0을 확인했다. 단궁은 1/30초씩 진행해 발사 프레임을 검사했다. [결과](../../output/verification/auto-skills-1228/recheck.xml) |
| 00:22:19 | 피드백 수정 후 웨이브·전투 불능·수동 스킬·동작 회귀 | PASS 36/36. 이미 발동한 성물의 남은 시간을 보존하고, 준비 중 끊긴 성배만 다시 예약했다. [결과](../../output/verification/auto-skills-1228/feedback.xml) |
| 00:22:56–00:22:58 | 임시 프로필로 격리 Play | PASS. 가상 마우스로 출발한 뒤 게임 시각 0부터 정상 전투 Step을 1/30초씩 진행했다. 단궁 스킬 2회, 1920×1080 캡처 1장, 콘솔 오류 0건. [실행 코드](../../output/verification/auto-skills-1228/play.py) |
| 00:24:08 | 구형 수정 구슬·중복 무기·웨이브 초기화 | PASS 13/13. 다음 웨이브에서 구슬의 파동은 다시 준비되고, 발동한 무기 스킬의 쿨타임은 이어진다. 새 전투의 첫 웨이브에서는 두 무기 모두 준비된다. [결과](../../output/verification/auto-skills-1228/wave.xml) |

관련 EditMode를 사례 이름으로 합산한 결과는 195개 모두 PASS다. 마지막 변경은 다음 웨이브의 파동 시계와 표시 초기화였고, 이 변경은 위 13개로 확인했다. Play 캡처는 첫 웨이브에서 얻었다.

## 감독자 인수인계

웨이브 전환 때 기존 슬롯을 유지하면서 미발동 치유의 예약 시간도 함께 남는 경우를 독립 검토가 찾았다. 웨이브 전환, 전투 불능, 전투 정리에서 대기 동작을 취소하는 처리를 통합했다. 워크플로우 갱신 후보는 웨이브 경계 검사 한 번에 ‘이미 발동한 무기’와 ‘준비 중인 무기’를 함께 두는 것이다. 해당 회귀를 테스트에 반영했다. 워크플로우 문서 반영은 디렉터 담당이다. [피드백](../../output/verification/auto-skills-1228/resolve.md)

전체 테스트·장기 밸런스·기기별 확인은 NOT_RUN. 커밋과 외부 전송은 하지 않았다.

디렉터가 받은 수정 확인 결과를 원문대로 기록한다.

- validator-client — `VERDICT: PASS`. [수정 확인](../../output/verification/auto-skills-1228/fix-review.json)
- algorithm-tester — `VERDICT: PASS`. [수정 확인](../../output/verification/auto-skills-1228/fix-algorithm-review.log)

## 마감 기록

- [2D 확인 범위](../workflows/2D-확인-범위.md)에 웨이브 전환이나 전투 불능 때 발동한 장비와 준비 중인 장비를 함께 비교하도록 반영했다. 장비별 전환 반복을 대체한다. 첫 실패에서는 기본 공격과 고유 스킬의 반경을 분리하지 않았고 큰 시간 간격에 투사체가 이미 사라졌다. 기존 범위 검사에서 두 경계를 함께 비교하고 실제 전투와 같은 간격으로 재검사했다.
- 두 검토가 같은 취소 문제를 찾았다. [수정 전](../../output/verification/auto-skills-1228/before-replay.log)과 [최종 재현](../../output/verification/auto-skills-1228/final-replay.log)을 비교했다. 진행 순서 392가지의 불일치는 0이었다. [관련 검사 집계](../../output/verification/auto-skills-1228/union.log)와 작업 파일 5개의 지문을 대조하고 복사본을 정리했다. 디렉터가 단궁 두 번째 발사 화면에서 세 갈래 연출을 확인했다. [도감 대조](../../output/verification/auto-skills-1228/guide.log)는 13종 장비와 자동 스킬 7종의 공격 간격·스킬 이름·배율·쿨타임·검색을 확인했다.
- 00:15:09~00:25:36 KST, 약 10분. 00:16:09까지 범위 확인, 00:18까지 격리 환경과 도감, 00:20:37까지 구현·첫 검사 수정, 00:23까지 치유 예약 수정과 Play, 이후 웨이브 확인·인수인계. 검토는 병행했다. 이번에도 2D 확인 범위에 따라 수정 뒤 해당 테스트만 사용했다. 긴 패치 재검토는 이번 기능의 변경분만 추려 대체했다.
- Codex 구현 입력 6,728,867(캐시 6,589,348 포함), 출력 17,265. 계산 검토 51,973 및 18,516. Claude 검토와 수정 확인 합계 입력 36, 출력 17,569, 캐시 생성 143,356·읽기 1,386,394. 감독 세션은 session_time.py --markdown이 다른 시간대 세션을 반환해 미집계. Unity 참고 파일은 unity-cli.md와 common-workflows.md다.
