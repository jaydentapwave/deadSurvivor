# 1-1 무기 연출 비교

2026-12-24 KST · 기준 a2824753 · [복수 무기 규칙](../features/lab-multiweapon/plan.md) · [확인 자료](../../output/verification/lab-weapon-motion-1224/)

자동·반자동의 전투 상단에 있는 버튼이 현재 연출을 표시한다. 누르면 같은 전투에서 바뀐다. 처음은 B로 정했다. 선택은 구역을 넘어 유지되고 장면을 다시 열면 초기화된다. 영구 저장과 전투 수치는 그대로다.

| 선택 | 화면에서 보이는 모습 |
|---|---|
| [무기 A 기본](../../output/verification/lab-weapon-motion-1224/Command-A.png) | 캐릭터 기본 무기와 기존 이펙트. 배낭 속 모든 무기는 계속 발동한다. |
| [무기 B 부유](../../output/verification/lab-weapon-motion-1224/Command-B.png) | 기존 전투 카드 순서의 첫 무기를 손에 들고, 나머지 무기는 주변에 떠 있다가 각자 준비·타격 시계에 맞춰 움직인 후 돌아온다. |

손에 들 무기의 순서는 무기 표 순서다. 배낭에서 위치를 옮겨도 순서가 바뀌지 않는다. 새 무기를 지급하지 않는다. 기존 20개 스프라이트를 쓰며 추가 공격은 장창의 찌르기, 무거운 무기의 내려찍기, 활·석궁 조준, 마법 무기 휘두르기, 치유 도구 들어 올리기 등으로 구분한다. 기존 투사체 출발점과 타격 이펙트는 유지했다. 여러 대원이 같은 곳에 모이면 서로 가릴 수 있다.

## 확인

- PASS · 원본 Unity 6000.4.3f1 [컴파일](../../output/verification/lab-weapon-motion-1224/original-compile.json), 16:49:51 [원본 콘솔](../../output/verification/lab-weapon-motion-1224/original-console.json) 현재 오류 0, 경고 115. 저장하지 않은 원본 장면을 보존하고 별도 검증 사본을 썼다. [코드·데이터·테스트 지문 13개](../../output/verification/lab-weapon-motion-1224/sources.sha256) 목록의 SHA-256은 92ab7416c8720b5ef4ef1e61bfd19611db6bd00afccf16211587ab8ce37527ac.
- PASS · 16:45~16:50 관련 EditMode 88/88. [연출 3건](../../output/verification/lab-weapon-motion-1224/SeolhwaEquipmentTests.log)과 [시험판 전투·진행 66건](../../output/verification/lab-weapon-motion-1224/LabProgressTests.log)은 최종 좌표 보정 후 확인했다. [두 모드의 전환과 본 게임 입력 7건](../../output/verification/lab-weapon-motion-1224/SkillButtonPresenterTests.log), [동료 4건](../../output/verification/lab-weapon-motion-1224/H1CompanionTests.log), [자동 전투 8건](../../output/verification/lab-weapon-motion-1224/AutoBattleRuleTests.log)은 좌표 보정 전 결과다.
- PASS · 16:50~16:51 임시 저장, 1920×1080 반자동 [입력 기록](../../output/verification/lab-weapon-motion-1224/Command.log). 전투 시각 1.067초에 가상 마우스로 B→A→B를 눌렀다. 추가 무기 수 5→0→5, 전투 시각과 공격 횟수는 그대로였다. [7.567초 타격](../../output/verification/lab-weapon-motion-1224/Command-attack.png)에서 장검·대검·장창 각 1회, 잔상 2개. [7.867초 복귀](../../output/verification/lab-weapon-motion-1224/Command-return.png)에서 잔상 0개. 창이 밀집한 전투의 표적 쪽으로 내려가고 다시 등 뒤로 돌아왔다. 창끝은 적과 겹쳐 일부 가려진다.
- FAIL · 검증 사본에서 콘솔 오류 0 조건. 이전과 같은 UnityEditor.Search.SearchDatabase.cs 445행 색인 예외가 발생했다. 저장 실패 로그는 별도 롤백 테스트의 기록이다. [로그](../../output/verification/lab-weapon-motion-1224/editor.log)
- NOT_RUN · 실기기, 다른 화면비, 전체 회귀, 전 구역 플레이. 자동 모드는 EditMode에서 전환과 공격 대기 유지를 확인했다. Play 캡처는 반자동에서 진행했다.

## 수정·검토 기록

기존 두 번째 무기 연출은 액티브 슬롯에 의존해 시험판에서 비어 있었다. 기본 연출은 보존하고 부유 연출은 자동 무기 목록에서 읽는다. [첫 캡처](../../output/verification/lab-weapon-motion-1224/initial/Command-attack.png)에서는 좌우만 반영해 아래쪽 적에게 수평으로 찔렀다. [첫 수정](../../output/verification/lab-weapon-motion-1224/direction/Command-attack.png)에서는 방향을 투영했지만 고정 거리 때문에 창끝이 지나쳤다. 두 번째에는 타격 순간의 실제 상대 위치를 화면에 투영하고 손잡이에서 무기 끝까지의 길이를 뺐다. 워크플로우 갱신 후보인 위아래 표적의 타격 확인과 같은 전투 시각의 왕복 전환을 [확인 범위에 반영](../workflows/2D-확인-범위.md)했다. 별도의 좌우 반전 Play는 생략한다.

[Claude Opus 5.5 마감 검토](../../output/verification/lab-weapon-motion-1224/validator.json)는 첫 방향 보정본에서 필수 수정 없이 PASS. 이후 거리 보정은 관련 테스트와 같은 장면으로 확인했다. 16:49 검증 사본과 원본의 동시 재컴파일 중 사본의 요청 한 번이 인증 오류로 중단됐다. 각 프로젝트 경로와 에디터 PID를 다시 확인한 뒤 사본에서 재개했다. 다음에는 에디터가 재연결될 때까지 기다린 뒤 다른 프로젝트를 컴파일하면 재시도를 줄일 수 있다.

Unity CLI의 common-workflows.md, build-run-test.md, playmode-verification-loop.md를 참고했다. 프로젝트 밖의 설치 변경 없이 기존 CLI를 사용했다.

16:40:25~16:42:53 범위와 기존 동작·사본 준비, 16:42:53~16:45:09 구현 및 테스트 작성, 16:45:09~16:46:40 첫 테스트와 화면 확인, 16:46:40~16:49:00 방향 수정·재확인·마감 검토, 16:49~16:51:15 거리 보정·최종 검증, 16:51 후반 정리. 약 11분. Claude 검토 입력 14, 캐시 생성 71,655, 읽기 400,516, 출력 4,686토큰. session_time.py는 Claude 기록 기반이라 Codex 사용량은 미집계다. 비교 입력을 같은 Play에 모아 준비 시간을 줄였다. 별도 시각 테스트를 추가하는 대신 기존 입력 기록과 캡처로 확인했다.

status: done
gates:
- validator-client PASS
- evidence PASS (사본 검색 인덱스 예외 별도)
criteria:
- T1 PASS
- T2 PASS
- T3 PASS
