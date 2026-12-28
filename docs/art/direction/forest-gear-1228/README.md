# 숲길의 장비 다섯 점

[숲길 배낭 도감](../forest-grid-1228/index.html)에서 화염 지팡이를 1×4로 바꿨다. 아래 정지 시트와 SHA256은 첫 시안 기록이며, 착용 비교 HTML은 새 지팡이와 이전 게임 그림을 각각의 칸 모양으로 표시한다.

[착용과 배낭 비교](../../../../output/direction/forest-gear-1228/index.html) · [전체 시트](preview.png) · [아이콘 시트](items.png) · [입력과 결과 지문](SHA256)

2026-12-28 KST · a56e83d3 작업 트리 · [숲길의 대원과 적](../forest-cast-1228/README.md)과 [FP1 Party](../../아트-기준서.md#fp1-party)에서 장비로 확장한 비교용 소품이다. 사용자 요청은 “진행해줘, 갑옷도 포함해서 5개만들어봐”. 장검은 산길 짐꾼, 단궁은 숲길 안내인, 화염 지팡이는 들꽃 채집가, 치유 성물은 여울 전령, 쇠사슬 갑옷은 솔에게 얹었다. 이 조합은 시각 비교용이다.

## 제작과 확인 순서

1. 루트에서 원래 숲길 페이지를 준비한다. Node에서 pngjs와 playwright-core를 찾을 수 있어야 한다. 이 환경에서는 NODE_PATH를 $HOME/.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules로 두었다. Chrome을 쓴다.
2. node docs/art/direction/forest-gear-1228/cast.cjs 로 원래 페이지의 샘플러에서 5명의 정지 전신을 읽는다. 손 위치는 output/direction/forest-gear-1228/hands.png를 참고한다.
3. 같은 폴더의 gear.cjs → build.cjs → check.cjs 순서로 루트에서 실행한다. [제작 코드](gear.cjs)에 원본 픽셀 도안이 있다. 외부 생성 이미지와 프롬프트는 없다. 배낭은 [장비 데이터](../../../../Assets/Game/03.Resources/Resources/Data/Item)에서 차지하는 칸을 읽고, 착용은 카드와 별도인 투명 레이어를 쓴다. 회전은 아이콘에서 장검·활을 착용용으로 옮길 때 적용한다. 불씨와 손잡이는 각각 세로형과 ㄴ자형에 맞췄다.
4. 비교 화면은 [출력 폴더](../../../../output/direction/forest-gear-1228/)에 저장한다. .ai/2d-art/tools/sheet.py grid --props로 전체 1005px, 아이콘 112px 높이의 확인 시트를 만들었다. identity 기반 판정은 없다.

## 검증 기록

- PASS 12시 21분. 5종의 점유 칸 3·3·4·4·4와 투명 여백 확인. 데스크톱에서 장착 전후·그늘·기존 아이콘 전환, 390px에서 문서 폭 확인. 화면 판독에서 활과 지팡이 윗부분이 얼굴에 가까워 각도를 손 중심으로 돌린 뒤 다시 확인했다. 갑옷은 빈칸 쪽으로 이어진 소매 밑 테두리 한 줄을 줄였다.
- FAIL paint.py measure의 대원 5명 대비 주황 계열 중앙값 비교. 처음에는 성물만 통과했다. 가죽과 목재의 밝은 면을 늘린 뒤 갑옷·지팡이·활·성물 PASS, 검은 공통색 표본 부족으로 NOT_ASSESSED. 2차에 검의 반사광과 손잡이를 조절한 뒤 장검만 FAIL이었다. 채도 0.39 대 0.51, 차이 −0.12, 허용 ±0.05. 2회에서 멈췄다. [첫 결과](../../../../output/direction/forest-gear-1228/paint-v1.json) · [1차](../../../../output/direction/forest-gear-1228/paint-v2.json) · [2차](../../../../output/direction/forest-gear-1228/paint.json)
- BLOCKED art-spec의 approve.py verify 결과 MISMATCH. 전체 기준서 승인 기록은 그대로 두었다. NOT_RUN Unity 교체·플레이·모션, 별도 모델 검토, 사용자 채택. 정지 자세에 한정한 시안이다.

## 워크플로우 갱신 후보

- 반영 완료. 장비별 칸 바깥의 윤곽과 손을 중심으로 돌린 장비의 얼굴 가림을 위 2~3단계에서 먼저 본다. 새 검사 도구를 만들지 않고 제작 코드가 칸 밖에서 멈추게 했다. 대신 같은 여백을 확대해 전수 대조하는 중복 검사는 생략할 수 있다. 다른 세션이 수정 중인 공통 문서는 유지했다.
- 12시 16분 09초~17분 08초 기준·손 위치, ~18분 44초 아이콘과 점유 칸, ~19분 41초 착용 그림과 색, ~21분 30초 시안·화면 확인, 이후 기록과 묶음 정리. 제작·화면 확인 5분 21초. session_time.py --markdown에 이 요청이 없어 Codex 토큰 미집계. Claude·하위 에이전트 호출 0회. 다음 장비는 같은 페이지의 샘플러와 비교 코드를 재사용한다.
