# 숲길 모션 본편 적용과 쓰러짐 수정

2026-12-28 KST · a56e83d3 위 미커밋 변경 · [제작과 연결](../art/direction/forest-live-1228/README.md) · [관련 소스 지문](../../output/verification/forest-live-1228/source.sha256)

## 적용

- PASS. 1-1 대원 표시, 일반 적 표시, 공용 시트와 그림자, 피격 신호를 연결했다. 전투 수치와 지역 편성은 유지했다. 몬스터 여섯 종의 첫 생성에서 연결과 내부 구멍 검사 실패가 각각 13·7·1·8·6·11칸이었다. 보행 발 위치를 부드럽게 연결하고 안쪽 선을 보강했다. 담비 보정 중 사마귀와 개미에도 착지 높이 변경이 들어가 해당 높이를 원래 종별 값으로 분리했다. 초기판은 전체 연결과 외곽 검사 통과 후 임포트했다.
- PASS. [컴파일](../../output/verification/forest-live-1228/final-compile.json), [임포트](../../output/verification/forest-live-1228/final-import.log), [ForestCast EditMode 13건](../../output/verification/forest-live-1228/final-tests.log), [전투 6단계](../../output/verification/forest-live-1228/final-play/report.json)와 [종료 후 콘솔](../../output/verification/forest-live-1228/final-after.json). 첫 1-1에서 대원 4명과 담비·사마귀를 확인했다. 6종 모두에 대한 방향 전환, 피격, 준비와 타격 경계, 예고, 사망과 풀 복원은 EditMode에서 확인했다. 이후 쓰러짐 수정은 시트만 교체했다.
- NOT_RUN. 전체 원정, 전체 테스트, 모바일 실기, 여섯 종의 개별 실전 출현, 스파인 편집기와 독립 미술 심사. 정식 미술 자동 승인은 기준서 지문 불일치로 BLOCKED. 외곽 진단은 기존 본문의 luma_max 60을 명시했다.

## 쓰러짐 피드백

- 첫 적용에서 같은 방향으로 주저앉거나 눌리는 연출이 반복됐다. 공통 시각과 발바닥선만 본 탓에 최종 실루엣의 차이를 놓쳤다. 종별 관절과 몸의 접촉 순서를 바꾸고 대원은 무릎·머리·가방의 시차를 달리했다. 워크플로우 갱신 후보인 동시 판독과 도약 구간 구별은 [숲길 확인 절차](../workflows/forest-pixel.md)에 반영했다. 별도 전원 재생 검사는 이 비교로 갈음한다.
- PASS. [대원 270칸](../../output/verification/forest-rig-1228/party/check.log) 중 채집가의 4픽셀 분리와 솔의 윤곽 문제는 무게 이동을 조정해 해결했다. 복귀 첫 칸과 쓰러짐 마지막 칸이 일치한다. [최종 적 192칸 크기·접지·알파·팔레트](../../output/verification/forest-live-1228/final-geometry.log)와 [수정 후 임포트](../../output/verification/forest-live-1228/fall-import.log)를 확인했다. 두꺼비의 이동 및 쓰러짐 도약은 발이 뜬다.
- FAIL. [사마귀 26번](../../output/verification/forest-live-1228/mantis.holes)은 쓰러짐 3번째 자세다. 변경 직후 사마귀 5칸, 첫 각도 보정 후 7칸, 두 번째 안쪽 윤곽 보정 후 1칸이 기준을 초과했다. 더듬이·앞다리 사이의 닫힌 투명 영역이 원본 35픽셀에서 49픽셀로 증가했다. 몸은 한 덩어리로 연결됐고 [외곽 검사](../../output/verification/forest-live-1228/mantis.exposed)는 통과했다. 수정 상한에 따라 차이를 공개하고 기준은 그대로 유지했다. 나머지 191칸은 연결·구멍 검사 통과.
- 첫 추가 [쓰러짐 Play](../../output/verification/forest-live-1228/fall-play/report.json)는 다른 세션의 EditMode 실행과 시간이 겹쳐 Play 진입에서 실패했다. 동일 프로젝트 에디터가 비었는지 확인하고 쓰러짐 순간의 일시 정지와 해제를 포함한 짧은 경로로 재실행했다.

## 시간

13시 12분 09초~13시 13분 45초 연결 경로와 준비, ~13시 15분 33초 종별 제작과 확인, ~13시 17분 24초 게임 연결과 컴파일, ~13시 20분 56초 EditMode·원정·보정·비교 화면, 13시 21분 35초~13시 24분 47초 쓰러짐 수정과 시트 확인, 이후 임포트·임시 원정·기록. 두 요청은 연속 작업이다. session_time.py --markdown에 현재 요청이 없어 토큰 수는 미집계다. 별도 하위 에이전트와 Claude 호출 없음. 대기 시간이 가장 많이 발생한 부분은 동시 에디터 사용이었다.

13시 28분 50초 마감. 두 요청 약 16분 41초. 마지막 추가 확인은 [Play 4/4](../../output/verification/forest-live-1228/fall-frame/report.json) PASS. [웨이브 2 전투 화면](../../output/verification/forest-live-1228/collapse.png) 왼쪽에 담비가 쓰러진 모습이 보인다. [종료 후 콘솔](../../output/verification/forest-live-1228/fall-after.json)은 FAIL. 종료 중 UnityEditor DefaultScenario가 Stopping과 Idle 상태 불일치를 1건 보고했다. [로그](../../output/verification/forest-live-1228/fall-errors.json)에는 이후 다른 세션의 LabProgressTests 저장 거부 시험도 기록됐다. 동시 실행은 확인했지만 종료 오류의 원인은 확정하지 않았다. 게임 코드의 오류 스택은 해당 종료 단언에 없다. 전투 확인과 종료 확인은 분리한다.
