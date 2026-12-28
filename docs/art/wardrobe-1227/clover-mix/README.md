# 01 여행복 맞춰 입기

[숲 마을](../../../../output/direction/wardrobe-1227/clover-mix/index.html#ForestPixel/0000/party) · [풍차 들판 혼합 예시](../../../../output/direction/wardrobe-1227/clover-mix/index.html#PixelMill/0210/full) · [이전 두 안](../clover-wear/README.md)

마을 옷과 원정복을 섞은 새 여행복을 제안한다. 얼굴, 자연색 머리, 짧은 체형, 빈손과 배낭은 유지한다. 공통으로 청록색과 황동 장식을 조금씩 넣고, 왼쪽부터 재킷의 목수건, 리본과 치마, 후드 코트의 긴 자락, 노란 망토 순으로 구별한다. 각 의상은 통짜 그림이라 옷을 바꾸면 머리카락과 얼굴도 미세하게 달라진다. 부위별 장착이나 실제 플레이 적용은 별도 작업이다.

## 조합과 재현

- 대원 한 명당 여행복 0, 마을 옷 1, 원정복 2, 기본복 3 중 하나를 고른다. 주소에 왼쪽부터 네 자리가 남는다. 네 명의 선택으로 256개 파티 조합이 가능하다. 기억하기는 브라우저에 한 조합만 남긴다.
- [마을 옷](../clover-wear/town.png)과 [원정복](../clover-wear/roam.png) 순서로 [생성 지시문](mix.txt)을 사용했다. 재현에는 저장된 mix.png와 이전 두 안, [기본복](../clover-field/plain.png)을 쓴다. 원화 탭용 시트는 sheet.py grid --size 600 --candidates로 각각 만든다.
- Unity CLI의 unity-cli.md와 references/common-workflows.md에 따라 프로젝트 경로를 확인하고 보호 래퍼 안에서 [CloverMix.Main](CloverMix.cs)을 script run으로 실행한다. 임시 씬에서 맵마다 1920 × 1080 기본 화면, 두 명씩 바꾼 영역 30개, 대조용 2개를 출력한다. 출력 폴더에 index.html과 시트 4장, check.py를 복사한다. /usr/bin/python3로 출력 폴더의 check.py를 실행한다. 프로젝트의 output/direction/wardrobe-1227 폴더를 로컬 서버 루트로 사용한다.
- 워크플로우에 반영한 점은 그림자가 겹치는 대원을 함께 렌더링하고 조합별 변화 영역 사이에 겹침이 없는지 검사하는 것이다. 첫 시도에서 한 명 단위로 교환해 18개 대조 화면 합계 863픽셀이 달랐다. 현재는 01과 02, 03과 04를 짝지어 처리한다. 축소 화면은 문지방개 코가 오른쪽에 보이던 부분을 확대해 정리했다.

## 2026-12-28 KST 검증

[지문](SHA256) · [렌더](../../../../output/direction/wardrobe-1227/clover-mix/preview.json) · [검사](../../../../output/direction/wardrobe-1227/clover-mix/check.log)

- PASS 01시 34분. 9개 임시 씬 297장. 전후 콘솔 오류 4개, 경고 29개 동일. 각 지역의 조합 1231과 2312에서 해당 영역을 Unity 직접 렌더와 비교해 모두 차이 0픽셀. 두 쌍 사이에서 겹치는 픽셀 0개.
- PASS 01시 35분. 브라우저에서 0210으로 변경, 맵 전환, 원화 확인, 기억하기, 기본복 선택, 새로고침, 불러오기 후 풍차 들판 전체 확인. 숲 마을 0000으로 복귀했다. NOT_RUN 실제 게임, 애니메이션, 파일 다운로드.
- 01시 31분 18초부터 약 4분 42초. 원화 63초, 첫 렌더와 진단 68초, 재렌더와 대조 37초, 미리보기 제작과 확인 85초, 기록 약 29초. session_time.py --markdown에 이번 Codex 토큰이 잡히지 않아 미집계. 하위 에이전트 없음.
