# 현재 구역 클리어와 영혼석 +1,000

2026-12-24 KST · [설계](../features/zone-cheats/plan.md) · [검증 파일](../../output/verification/zone-cheats-1224/)

Unity 에디터에서 전투 일시정지 중 현재 구역을 클리어하거나 영혼석을 지급한다. 상점의 잔액 옆과 야영지 테스트 도구에서도 같은 금액을 받는다. 99,999개 상한과 전부 해금 지급 공식은 유지했다. 일반 클리어 판정과 분리해 치트 자체만 시험했다. 저장 형식과 실제 전투 수치를 변경하지 않았다.

- PASS [기능 테스트](../../output/verification/zone-cheats-1224/ZoneCheatTests.log) 5/5. 자동과 반자동 각각 1~4구역에서 일시정지 후 사용, 이동 중 목적지 진입, 보스 승리, 111킬 및 최종 잔액 270개를 확인했다. 일부 처치와 웨이브 사이 대기 중 사용, 저장 실패와 재시도, 영혼석 지급 후 재접속과 상한을 검사했다.
- PASS [플레이어 코드 제외 검사](../../output/verification/zone-cheats-1224/TestCheatBuildGuardTests.log) 2/2. 에디터 가드 검사와 플레이어 스크립트 컴파일 후 치트 형식·메서드 부재 확인. 일반 상점 안내 수정 후 [에디터 가드](../../output/verification/zone-cheats-1224/CheatCodeIsInsideEditorBlocks.log)를 다시 검사했다.
- PASS Unity 6000.4.3f1 [사본 컴파일](../../output/verification/zone-cheats-1224/compile.json) 오류 0건, 경고 111건, 이번 파일의 경고 0건. 사본 생성 시 8390c578 작업 트리에 있던 다른 세션의 직업·피격 변경을 포함했다. 테스트 실행 시 원본 HEAD는 a9de96fa로 바뀌었다. 이번 소스 및 메타 9개가 사본과 일치했다. 실행 스크립트 포함 [지문 목록](../../output/verification/zone-cheats-1224/source.sha256)의 SHA-256은 c52e764c230bacba07d1f84b6c978588450b52fae3295eb820382933e3326817.
- PASS 같은 계열 Codex 독립 검토. algorithm-tester는 처치 및 정산을 확인했다. validator-client는 일반 상점에서 상한 근처 실제 지급량이 보이지 않는 점을 지적했다. 일반 상점에도 보유량과 지급 결과를 함께 표시하도록 수정하고 재검토했다.
- PASS 19:28~19:30 [반자동 Play 입력](../../output/verification/zone-cheats-1224/play.log) 1920×1080, 임시 저장. [일시정지](../../output/verification/zone-cheats-1224/pause.png)에서 30→1,030, 현재 구역 클리어 후 브루노 카드와 잔액 1,066 확인. 레나 선택 후 [상점](../../output/verification/zone-cheats-1224/shop.png)에서 2,066, 장검 구매 후 2,036, 공용 칸 1개. 입력 장치와 저장 경로를 복원했다.
- FAIL 첫 실행의 [콘솔 무오류 판정](../../output/verification/zone-cheats-1224/errors.json). 19:28:37 첫 입력 전 UnityEditor.Search.SearchDatabase.cs 445행에서 검색 인덱스 예외가 1건 발생했다. 게임 코드 예외는 없었다.
- NOT_RUN 실기기와 기타 화면비, 본편 전체 경로, 직업 변경 검증. 실제 배포용 빌드를 만들지 않았다.

## 시간과 놓친 점

19:21:18~19:23:27 치트 규칙과 구역 정산 조사, 사본 생성. 19:23:27~19:26:07 구현과 테스트 작성, 19:26:07~19:28:22 컴파일·테스트·독립 검토와 표시 보완. 19:28:22~19:30:18 실제 입력과 콘솔 확인. Unity 에디터 재컴파일과 매 클릭마다 응답을 기다리는 구간이 길었다. Codex 및 검토별 토큰은 이번 세션 집계 자료가 없어 미측정, Claude 호출 없음.

일반 상점과 시험판의 안내 영역이 달라 일반 상점에 지급 결과가 빠졌다. 워크플로우 갱신 후보로 상한 근처의 실제 증가량을 각 화면에서 확인하는 항목을 [테스트 도구 확인 절차](../features/test-cheats/plan.md)에 반영했다. 표시 코드 검토는 기존 상한 테스트와 함께 하고, 같은 숫자만을 위한 별도 플레이는 생략한다.

19:30:18~19:31:20 야영지와 콘솔 재확인, 정리. 총 약 10분. [야영지 버튼](../../output/verification/zone-cheats-1224/lobby.log)으로 0→1,000 및 임시 저장 경로 복원 PASS. [에디터 검색 예외](../../output/verification/zone-cheats-1224/lobby-errors.json)는 재실행 시작 시에도 같은 위치에서 1건 발생해 콘솔 무오류 조건은 FAIL로 남겼다. 에디터 설정은 바꾸지 않았다.
