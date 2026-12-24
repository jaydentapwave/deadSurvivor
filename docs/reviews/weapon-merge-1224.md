# 1-1 무기 대기와 합성 검증

2026-12-24 KST · 62e56259 기반 작업 트리 · [설계](../features/weapon-merge/plan.md) · [검증 파일](../../output/verification/weapon-merge-1224/)

## 결과

- PASS 17:34 Unity 6000.4.3f1 별도 프로젝트 [재컴파일](../../output/verification/weapon-merge-1224/compile.json) 오류 0, 경고 115. 종료 전 코드·데이터·테스트 23개가 원본과 일치했다. 판정 경로까지 포함한 [지문 목록](../../output/verification/weapon-merge-1224/source.sha256)의 SHA-256은 ff94650c544026d0e023dafc92b3cfa7d801941a96f5f5a850fe0c891ff5c46d. Tools/check_data.py와 git diff --check 통과.
- PASS 17:30~17:34 관련 EditMode 총 118개. 마지막 [LabProgressTests](../../output/verification/weapon-merge-1224/LabProgressTests.log) 84개와 앞선 BagServiceTests 8, BagPreviewTests 5, BagPlacementInfoTests 3, ShopBuyTests 7, ShopSellTests 2, ShopMoveTests 2, SaveLoadRepairTests 6, LabSaveTests 1. 같은 무기 저장·복구, 재화 부족, 저장 실패, 대기칸 만석, 전설 거절, 마지막 무기 보호, 구 경험치 보상 확인. 장검과 성물(relic)을 각각 두 자루 장착한 경우 행동 2개, 승급 후 1개, 위력 합계 비율 90%. 대기 전설 무기는 발동하지 않았다.
- PASS 17:34:58~17:35:44 [반자동 Play 입력](../../output/verification/weapon-merge-1224/final-play.log), 임시 저장, 1920×1080. 첫 상점에서 마우스로 장검을 사서 66→36, [대기 무기 1개](../../output/verification/weapon-merge-1224/waiting.png), 레나에게 드롭 거절 후 브루노 장검에 합성해 [고급 장검 1개](../../output/verification/weapon-merge-1224/merged.png). 위력 11.76→21.17. 별도 대검 견본은 기존 검증 경로에서 잔액 46으로 맞춘 뒤 구매·드래그 장착, 여섯 번째 대기칸으로 옮겨 저장 좌표 확인 후 다시 장착. 장치와 임시 저장 경로를 복원했다. 검증 사본만 종료·정리했다.
- FAIL 첫 Play는 UnityEditor.Search.SearchDatabase.cs 445행 인덱스 예외 1건. 테스트에서 발생시킨 저장 실패 로그도 별도로 있었다. 최종 Play의 [신규 콘솔 오류](../../output/verification/weapon-merge-1224/errors.json)는 커서 766~774에서 0, [종료 직후](../../output/verification/weapon-merge-1224/after-play.json) 오류 0, 경고 9. 에디터 자체의 검색 문제는 수정하지 않았다.
- PASS 독립 검토. 같은 계열 Codex gpt-6.2-astra medium으로 설계 1명, 마감 validator-client와 algorithm-tester 각 1명. 두 지적을 고쳐 각각 재확인했다. 설계 검토 후 대기 목록은 편성 저장에서 기존 스냅샷을 유지하고, 상점과 정비는 BagService.WriteBack에서 명시적으로 반영했다.
- NOT_RUN 본편 전체 회귀, 자동 모드 별도 Play, 12개 무기 표본 전체, 전 구역 난이도와 실기기·다른 해상도. 원본 에디터는 기존 작업 보호를 위해 조작하지 않았다.

## 놓친 점과 시간

첫 컴파일에서 칸 표시 구조체에 Uid 접근자를 중복 삽입했다. 중복을 제거했다. 첫 시험 79/80에서 신규 무기가 비교표에서 빠져 장착 예시를 복구했다. 대기칸 순번을 목록 인덱스로 그리면 앞 칸 제거 시 뒤의 무기가 이동하는 문제는 칸 번호를 개별 저장해 고쳤다. 예시만 회전하면 실제 드래그와 달라지므로 양쪽 모두 구매 방향을 사용한다. 구매 직후 같은 위치를 연속 탭해 재판매되지 않도록 분리했다.

워크플로우 갱신 후보인 앞→뒤 합성 후 재개와 회전 불일치 확인은 [2D 확인 범위](../workflows/2D-확인-범위.md)에 반영했다. 새 저장 전용 Play는 생략했다. 17:22:25~17:36 KST 약 14분. 조사·설계와 사본 준비 2분, 구현과 테스트 작성 5분, 컴파일과 관련 검사·수정 2분, Play·독립 검토·지적 수정 및 재확인 4분, 정리 1분. Tools/Harness/session_time.py --markdown은 다른 시각의 Claude 세션만 반환해 이번 Codex 및 검토자 토큰은 집계 불가. 필터별 준비가 반복되어 다음에도 수정 후 영향받은 시험만 다시 실행한다. 검증은 설치된 Unity CLI 1.0.1과 프로젝트 도구로 진행했다. Unity CLI common-workflows, build-run-test, playmode-verification-loop, uGUI 가이드와 패키지의 UIBasicLayout, class-RectTransform, EventSystem, InputModules, script-GraphicRaycaster를 참고했다.
