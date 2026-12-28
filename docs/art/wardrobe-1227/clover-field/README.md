# 01 대원과 아홉 전장

[숲 마을 전체](../../../../output/direction/wardrobe-1227/clover-field/index.html#ForestPixel/plain/full) · [기본복 비교](../../../../output/direction/wardrobe-1227/clover-field/index.html#ForestPixel/plain/pair) · [아홉 지역](../../../../output/direction/wardrobe-1227/clover-field/index.html#ForestPixel/plain/all)

01번을 몬스터와 전장에 함께 놓은 뒤, 각자의 특징을 줄여 달라는 요청을 직업과 성격이 미리 정해져 보이지 않는 기본 외형으로 해석했다. 아직 채택 전이다.

| 보기 | 원본 | 차이 |
|---|---|---|
| 기본복 · 자연색 | [plain](plain.png) | 갈색 중심의 머리, 간소한 머리 모양, 힘을 뺀 손. 첫 화면으로 사용했다. |
| 기본복 · 01 머리색 | [linen](linen.png) | 분홍 땋은 머리, 은발, 높은 묶음머리와 주먹을 쥔 자세가 남는다. 멀리서 구분하기 쉽다. |
| 기존 01 | [clover](../hometown/clover.png) | 직업별 복장의 출발점 |
| 전투 장비 | [guard](guard.png) | 무기를 들고 선 전투 자세 |

두 기본복 모두 밝은 셔츠와 짙은 조끼, 가죽 부츠, 작은 배낭을 공유한다. 무기와 직업별 상징은 비웠다. 커스텀의 출발점으로 자연색을 추천한다. 같은 옷을 입은 대원이 많을 때는 머리 윤곽만으로도 구별되는지 살펴본다.

## 다시 만드는 순서

1. 기존 01을 입력으로 guard.txt, 그 결과로 plain.txt, 두 결과를 함께 넣어 linen.txt 순으로 제작했다. 동일한 장면을 다시 볼 때는 저장된 PNG를 사용한다. 원화 보기는 sheet.py grid로 만든 검토용 시트를 쓴다.
2. [몬스터 원본](../village-cast/pocket.png) 아래 세 마리와 대원들을 [CloverField.cs](CloverField.cs)의 좌표로 분리한다. Unity 프로젝트를 확인하고 보호 래퍼를 통해 Unity CLI의 script run으로 CloverField.Main을 실행한다. 지역별 임시 프리뷰 씬에서 [CloverFit.shader](CloverFit.shader)를 사용한다. 맵마다 한 번만 열고 대원 네 명을 교체한다.
3. 출력 폴더에 index.html과 시트를 두고 [검사 스크립트](../../../../output/direction/wardrobe-1227/clover-field/validate4.py)를 실행한다. 전장과 기본복 비교에서 발끝, 대치 구간에서 나룻게 오른쪽 끝을 확인한다.

## 확인 기록

2026-12-28 KST · [지문](SHA256) · [렌더 결과](../../../../output/direction/wardrobe-1227/clover-field/preview.json) · [차이 범위](../../../../output/direction/wardrobe-1227/clover-field/validate4.log)

- PASS 01시 20분 51초. 임시 씬 9곳 × 4안, 1920 × 1080 총 36장. 에디터 콘솔은 작업 전후 오류 4건, 경고 29건으로 동일했다.
- PASS 01시 22분. 전투 장비와 다른 안을 비교한 27쌍 모두 화면 오른쪽 절반의 픽셀이 동일하다. 브라우저에서 기본복 비교, 원화, 아홉 지역, 숲 마을 전체를 확인했다.
- 초기 FAIL. 씬을 매번 다시 열어 설원 항구 오른쪽 1픽셀에 차이가 났다. 같은 씬에서 대원만 교체하도록 변경했다. 첫 확대 화면에서 나룻게가 잘려 확대 비율과 위치도 수정했다. 워크플로우 갱신 후보 두 건을 위 2~3단계에 반영했다. 기존 두 안 전용 검사 대신 네 안을 한 번에 비교한다.
- NOT_RUN. 실제 플레이와 커스텀 기능, 애니메이션은 이번 정지 시안의 판정 밖이다. 게임 리소스와 저장된 씬에는 적용하지 않았다.

## 작업 시간

01시 14분 14초부터 01시 23분 28초까지 약 9분 14초. 기존 01 전투 자세 78초, 첫 렌더 43초, 비교 화면과 수정 117초, 방향 전환 12초, 기본복 두 안 123초, 네 안 렌더 24초, 비교 화면 확장과 확인 및 기록 약 157초. session_time.py --markdown에 이번 Codex 호출이 잡히지 않아 토큰 수는 미집계다. 별도 하위 에이전트 사용은 없었다.
