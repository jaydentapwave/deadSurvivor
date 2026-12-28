# 숲길 1-1 전투 배경 적용 · 2026-12-28 KST

[구역별 연결과 재현](../art/direction/forest-zones-1228/README.md) · [검증 폴더](../../output/verification/forest-zones-1228/) · [화면 보기](../../output/verification/forest-zones-1228/index.html)

기준 커밋 a56e83d3과 작업 트리. 소스, EditMode 테스트, PNG 및 메타, 플레이 경로의 SHA-256은 검증 폴더 final.sha256에 기록했다. 목록 지문은 782428fd8654e1f06194288e6f00a5d317fd7180c81fd10f43071f4366b43b04다.

- 15:43:50~15:46:41. 기존 1-1 연결, 구역과 시안 대조, 리소스 등록 및 전환 구현. v03 입력 지문 검사 PASS(inputs.log). 네 PNG 모두 cmp 일치. 첫 임포트에서 도메인 재로드 중 연결이 끊겨 결과 수신 BLOCKED(import-reload.json). 에디터 준비 후 재실행 PASS(import.json).
- 15:46:41~15:49:09. 첫 Unity Play 경로 PASS 11/11(play/report.json). 화면 검토 FAIL. 배경판만 바꾸고 첫 숲길의 A2 효과를 공통으로 호출해 폐광 바위에 흰 반짝임이 남았다.
- 15:49~15:50. 효과에 현재 구역을 전달하고 개울 수면으로 범위를 제한했다. 재컴파일 PASS(compile-final.json, 오류 0, 경고 22). 15:49:30 ForestCast PASS 13/13(tests-final.log), 15:49:43 H1SpriteTests PASS 10/10(fallback.log). 구역별 판과 수면 위치, 폐광 전리품 및 재진입, 일반 Windroad 경로를 확인했다.
- 15:50~15:54. 문서, 최종 플레이와 캡처 검토. PASS 11/11(final/report.json, 147.3초). OutGame에서 임시 자유 장비 원정으로 출발해 본편 stage_1_1의 숲길, 개울 돌다리, 폐광, 성소, 보스 야영지 순서로 확인했다. 1920×1080 캡처 5장 판독 PASS. 폐광 바위의 흰 선이 사라졌다. 최종 에디터 콘솔 오류 0건(errors.json, 이전 커서 일부 유실). 로컬 HTML 다섯 원본과 좌우 전환, 좁은 화면 가로폭 검사 PASS(browser.log).
- NOT_RUN 모바일 기기, 다른 화면 비율, 전체 회귀 테스트, 보스 처치 이후 진행. 전투 배경과 무관한 밸런스 및 전투 결과는 판정 밖이다.

## 놓친 점과 워크플로우 갱신

기존 효과 좌표가 새 배경에 남았다. 워크플로우 갱신 후보인 실제 전투 화면에서 고정 좌표 효과와 새 지형을 함께 보는 절차를 [숲 배경 제작](../workflows/forest-pixel.md)에 반영했다. 별도 효과 촬영을 생략하고 기존 배경 전환 테스트에서 물이 없는 구역도 함께 검사한다. 가장 긴 작업인 플레이에서 화면 검토와 구역 전환 검사를 함께 수행했다.

총 약 10분. session_time.py --markdown은 10:42 세션만 반환하여 이번 요청의 토큰 수는 집계 불가. Claude와 하위 에이전트 사용 없음.
