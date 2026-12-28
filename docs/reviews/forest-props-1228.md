# 숲길 프랍 모션 시안 검증

2026-12-28 KST · [재현 및 범위](../art/direction/forest-props-1228/README.md) · [로컬 검사](../../output/verification/forest-props-1228/qa.cjs)

- 17:27:38~17:30:25 구역별 원본과 고정점 확인, 17:30:25~17:34:08 장면과 비교 화면 제작, 17:34:08~17:37:25 Chrome 판독·수정·확인, 이후 기록. 약 10분, Codex 단독. session_time.py 집계는 이전 10:42 요청만 보여 이번 토큰 수는 집계 불가. Claude와 하위 에이전트 사용 없음.
- 17:37:21~25 PASS. 로컬 Chrome에서 열었다. 장면 소스 SHA-256 `7bb23e1e21c7f7c2f9f7a4911e910485aaa320f08be9d2af12c3dfd8564f7b71`, 생성 HTML `8a507a281abadbead5ffa9208b66367e6067fad85159169401a9117c4ba42a0a`.
- PASS. 다섯 구역의 0초와 3.05초 확대 영역에서 각각 25,992 / 46,638 / 33,038 / 147,627 / 38,059픽셀이 달랐다. 같은 두 시점에 전투 배치를 끈 중앙 도로 (350,680) 1200×184 변화 0. 0초와 16초의 전체 화면 차이 0. 원본 모드의 0초와 5초 차이 0. 연속 재생의 모든 프레임에 대한 판정은 아니다.
- PASS. [데스크톱](../../output/verification/forest-props-1228/desktop.png), [390px 화면](../../output/verification/forest-props-1228/phone.png), 구역 전환·원본·확대·전투 배치·시간 이동 확인. 가로 넘침과 페이지 오류, 외부 요청 없음. HTML에 Node 구문 검사를 적용한 시도는 확장자 오류로 실패해 실제 브라우저 로드로 확인했다.
- NOT_RUN. Unity 본편 반영, 컴파일, 플레이·기기 성능 검사는 시안 범위 밖이다.

## 놓친 점과 워크플로우 갱신

처음에는 승강기의 빈자리와 깃발 경계를 수치로 구별할 수 없었다. [승강기](../../output/verification/forest-props-1228/motion4.png) 뒤를 주변 암벽으로 이어 붙이고 [깃발](../../output/verification/forest-props-1228/motion3.png)을 한 줄씩 옮기는 방식에서 휘어지는 면으로 변경했다. 같은 두 시점에서 경계와 가림을 확인했다. [숲 픽셀 절차](../workflows/forest-pixel.md)에 반영했다. 같은 구역의 전체 화면 반복 촬영은 이 두 시점의 국소 비교로 대체한다.
