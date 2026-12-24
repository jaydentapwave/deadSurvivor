# 1-1 복수 자동 무기 적용과 확인

2026-12-24 KST · 시작 c5f1c024 · [승인한 설계](../features/lab-multiweapon/plan.md) · [기획 기록](lab-multiweapon-1224.md) · [증거 폴더](../../output/verification/lab-multiweapon-1224/)

16:04:29 사용자가 설계 진행을 승인했다. 승인본의 초안 표기와 지문은 보존했다. 시험판 자동과 반자동만 변경했다. 무기 20종은 4×4 배낭에서 직업별로 각자 공격·치유하고 중복 구매는 기존 무기를 강화한다. 무기 등급당 기본 위력 15% 증가, 모자와 마법서의 해당 무기 공격력 15% 증가, 변경한 패시브 7종 수치는 첫 시험값이다. 기존 패시브 24종과 강화 기록을 유지한다. 본 게임 액티브와 저장 형식은 유지했다.

## 판정

- PASS · 16:23 Unity 6000.4.3f1 [원본 재컴파일](../../output/verification/lab-multiweapon-1224/original-compile.json), [콘솔](../../output/verification/lab-multiweapon-1224/original-console.json) 오류 0, 경고 145. 편집 중인 장면을 보존하고 프로젝트 안에 따로 만든 사본에서 테스트와 Play를 진행했다. [런타임과 검증 경로 28개 지문 목록](../../output/verification/lab-multiweapon-1224/runtime.sha256)의 SHA-256은 95dd6bafd42978bf31ab40ba13fedf069aab6b201207a0adee8748a2e064cca5. 사본과 원본의 대상 코드·데이터 27개가 일치했다.
- PASS · 16:12~16:23 관련 EditMode 148/148. 마지막 보완 후 LabProgressTests 66, PassiveCombatTests 41, AutoBattleRuleTests 8, SkillUseTests 12를 다시 확인했다. 앞서 통과한 SkillButtonPresenterTests 5, BagPreviewTests 5, LabSaveTests 1, PassiveChoiceViewTests 4, SkillPassiveTests 4, SkillSlotTests 2를 포함했다. 필터 이름을 잘못 지정한 BagPreviewServiceTests는 BLOCKED여서 실제 클래스 BagPreviewTests로 정정했다.
- PASS · AC1·2·3·5. [배낭·전투](../../output/verification/lab-multiweapon-1224/LabProgressTests.log)에서 보유 무기 셋의 복원과 판매·강화, 사거리와 발동 간격을 확인했다. 별도 테스트 클래스를 늘리지 않고 기존 시험판 환경을 썼다. 10초 동안 2m·2.5m에서는 장검 10회, 대검 5회, 2.8m에서는 장검 0회, 대검 5회였다. [패시브](../../output/verification/lab-multiweapon-1224/PassiveCombatTests.log)와 동시 치유, 본 게임 입력과 시험판 분리도 확인했다.
- PASS · AC4. 임시 저장과 1920×1080 에디터 Play에서 [자동](../../output/verification/lab-multiweapon-1224/Auto.png) 16:20 장검·장창·대검 발동 4·4·2회, [반자동](../../output/verification/lab-multiweapon-1224/Command.png) 16:25 3·3·2회, 두 모드 모두 브루노 스킬 슬롯 0개. 자동은 마지막 치유 취소 연출·상점 문구 키 보완 전 결과다. [반자동 입력 기록](../../output/verification/lab-multiweapon-1224/ground.log)에서 가상 마우스로 레나·브루노 카드 선택, 입력 프리젠터로 지면 드래그와 이동 완료를 확인했다. 화면을 멈춰 입력한 뒤 고정 시간으로 진행했다. 목표 (18.261805, -3.782066)m, 명령과 도착 (18.261805, -3.782064)m. 이전 실시간 터치 오차는 별도다. 전투를 고정 시간으로 진행한 뒤 두 차례 패시브 선택, [상점](../../output/verification/lab-multiweapon-1224/Shop.png)에서 장궁 표본 구매, 단궁 유지와 잔액 46→16을 확인했다.
- FAIL · 검증 사본 콘솔 오류 0 조건. 에디터 검색 인덱스 UnityEditor.Search.SearchDatabase.cs 445행에서 ArgumentOutOfRangeException이 발생했다. 저장 교체 실패 로그는 롤백 테스트에서 발생했다. [에디터 로그](../../output/verification/lab-multiweapon-1224/editor.log)
- FAIL · Tools/check_data.py의 [수정 전](../../output/verification/lab-multiweapon-1224/check-data-before.log)과 [수정 후](../../output/verification/lab-multiweapon-1224/check-data.log) 출력이 일치한다. 버섯 2종의 retreatRatio 0과 시험판 1구역의 threeSides 미지원으로 기존 14건이 남았다. 검사 기준과 몬스터 동작을 유지했다.
- NOT_RUN · 전체 회귀, 전 구역 플레이, 실기기와 다른 화면비, 전 구역 난이도 재조정.

## 1구역 비교

16:24 사본에서만 [측정 코드](../../output/verification/lab-multiweapon-1224/FirstZoneCheck.cs)를 실행했다. 시드 101, 초반 장비에서 브루노만 변경했다. 명령을 주지 않고 첫 레벨업 선택까지 30Hz로 진행한 경과 초다. 구역 이동과 대기가 포함된다. [체력·무기별 횟수](../../output/verification/lab-multiweapon-1224/first-zone.log)의 target은 표적이 있는 시간으로 기존 명령 봇의 순수 전투 시간 판정과 다르다.

| 브루노 배낭 | 자동 | 반자동 |
|---|---:|---:|
| 장검 | 211.8 | 375.8 |
| 장검 + 대검 3칸 | 176.7 | 246.3 |
| 장검 + 전투 장갑 3칸 | 201.3 | 600초에 43/46마리 |
| 장검 + 대검 + 장창 | 154.0 | 206.3 |

전투 장갑을 넣은 반자동은 600초 안에 끝나지 않았다. 다른 일곱 조합은 46마리를 처치했다. 반자동의 기본 장비는 레나가 쓰러졌다. 무기 추가 전후의 격차와 액티브 사용을 전제로 정했던 반자동 체력 보정이 남은 과제다. 이 한 시드로 180~240초 목표 충족을 판정하거나 전체 적 체력을 바꾸지 않았다.

## 검토와 작업량

- 설계 검토에서 무기 출처, 능력치, 접근 거리, 치유 대상, 저장 복구의 소비처 계약이 불명확했다. [계약 보완](../../output/verification/lab-multiweapon-1224/contract.md) 후 Claude Opus 5.5 재검토 PASS. Codex 계산 검토에서 마지막 부상자 회복 뒤 중복 치유, 치명타격 시 함성 조건 소실, 마력 폭주 6·7회 동시 판정을 지적해 수정했고 재검토 PASS. [Claude 마감 검토](../../output/verification/lab-multiweapon-1224/validator.json) PASS 후 선택 의견인 취소된 치유의 타격 이벤트와 상점 번역 키도 보완했다.
- 첫 캡처에서 아이콘이 카드 배경 아래에 놓인 것을 발견해 그리기 순서를 고쳤다. 모드 전환 때 기존 단일 무기 복구 조건이 남아 미리보기에서 추가 무기를 경고하던 부분도 수정했다. 워크플로우 갱신 후보인 기존 캡처에서 가림 확인과 동시 발동 취소 확인을 [확인 범위에 반영](../workflows/2D-확인-범위.md)했다. 활성 여부만 확인하는 별도 Play는 생략한다.
- 16:04~16:07 승인·접근 재개, 16:07~16:09 사본·계약 검토, 16:09~16:12 구현, 16:12~16:16 테스트와 상점·카드, 16:16~16:19 첫 Play·계산 검토·수정, 16:19~16:22 양쪽 모드와 마감 검토, 16:22~16:24 치유 연출·번역 키 보완과 회귀, 16:24~16:26 장비 비교·지면 입력·데이터 대조, 이후 정리. 구현 약 23분, 기획 시작 15:40부터 약 47분이며 대기 포함이다.
- Claude 검토 3회 입력 66, 캐시 쓰기 271,350, 읽기 2,858,020, 출력 26,218토큰. session_time.py는 Claude 기록을 읽으므로 메인·계산 검토 Codex 사용량은 미집계다. 마감 검토의 반복 읽기 비용이 커서 변경 줄과 직접 연결된 위치를 먼저 제공하는 방식을 확인 범위에 반영했다.
- Unity CLI의 common-workflows.md, build-run-test.md, playmode-verification-loop.md 절차를 참고했다.

status: done
gates:
- design-reviewer PASS
- algorithm-tester PASS
- validator-client PASS
- evidence 컴파일·관련 테스트·전투 캡처 PASS. 기존 데이터 검사와 검증 사본 콘솔 FAIL은 위에 별도 기록.
