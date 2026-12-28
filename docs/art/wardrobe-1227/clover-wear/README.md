# 01 대원별 여행복

[비교 화면](../../../../output/direction/wardrobe-1227/clover-wear/index.html#ForestPixel/town/pair) · [전장 전체](../../../../output/direction/wardrobe-1227/clover-wear/index.html#ForestPixel/roam/full) · [기존 기본복](../clover-field/README.md)

직업을 지정하지 않은 이전 자연색 네 명을 기준으로, 배낭과 빈손을 유지해 옷의 길이와 겹침을 비교한다. 다시 그린 시안이므로 얼굴과 자세에 미세한 차이가 남는다. 두 안 모두 채택 전이다.

| 순서 | A 마을 옷 | B 원정복 |
|---|---|---|
| 1 | 적갈색 짧은 재킷 | 청록 사선 판초 |
| 2 | 푸른 멜빵 원피스 | 밝은 승마 재킷과 넓은 바지 |
| 3 | 녹색 후드 튜닉 | 금갈색 선을 두른 긴 코트 |
| 4 | 노란 어깨 망토와 반바지 | 가죽 조끼와 긴 겹치마 |

숲 마을에서는 A의 노란 어깨 망토가 잘 보인다. B는 청록과 크림색을 반복해 팀으로 묶이고 옷자락 차이가 크다. 

## 재현과 검증

- [plain](../clover-field/plain.png)을 입력으로 town.txt와 trail.txt를 각각 적용했다. trail의 바탕이 남아 FAIL. 두 번째 입력으로 plain을 함께 주고 roam.txt로 배경 제거 후 PASS. 워크플로우에 반영한 점은 렌더 전에 dimensions.py로 양쪽 가장자리와 네 실루엣 분리를 확인하는 것이다. 중간본 trail은 비교에서 제외한다.
- 원화 탭은 sheet.py grid --size 600 --candidates로 만든다. Unity 프로젝트 확인 후 보호 래퍼로 [CloverWear.Main](CloverWear.cs)을 실행한다. 첫 실행은 배열 괄호 누락으로 CS1513 FAIL. 수정 후 컴파일과 임시 씬 렌더 PASS. 다음에도 별도 컴파일 검사 없이 script run 진단을 함께 확인한다.
- 2026-12-28 KST 01시 29분 PASS. [렌더 27장](../../../../output/direction/wardrobe-1227/clover-wear/preview.json), [비교 18쌍](../../../../output/direction/wardrobe-1227/clover-wear/verify.log), [소스와 결과 지문](SHA256). 1920 × 1080 오른쪽 절반 동일. 콘솔은 전후 오류 4건, 경고 29건으로 변화 없음. 브라우저에서 비교, 전체 전장, 대치 구간, 원화 탭 확인. 플레이와 의상 교체 기능은 NOT_RUN. 저장된 씬 변경 없음.
- 01시 25분 33초부터 약 4분 25초. 자료와 A 73초, B와 투명 배경 수정 103초, 렌더 33초, 비교 화면과 기록 약 56초. session_time.py --markdown에 이번 Codex 사용량이 없어 토큰 미집계. 하위 에이전트 없음.
