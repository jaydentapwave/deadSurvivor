# 숲길 너머 · 전투 바닥 3차

[FP1](../../아트-기준서.md#fp1) · [소품 2차](../v02/README.md) · [입력 지문](inputs.sha256) · [후속 본편 적용](../../direction/forest-zones-1228/README.md)

2026-12-28 15:33 KST 시작. Codex. 네 장소의 중경이 전투 길까지 이어지는지 본다. 기존 카메라와 캐릭터 위치, 소품과 아침빛은 고정하고 물가의 젖은 돌, 야영지의 낙엽길, 성소의 원형 석판, 폐광의 목재 작업대를 만든다. 본편 구역 및 전투 규칙은 이번 범위에서 제외한다.

## 비교

[바닥 확대](../../../../output/direction/forest-maps-1228/v03/index.html#floor) · [전체 구도](../../../../output/direction/forest-maps-1228/v03/index.html) · [검증](../../../reviews/forest-map-floor-1228.md)

B로 2차와 3차를 바꾼다. 대원과 몬스터를 끄면 바닥만 보인다. 정면의 네 대원과 일반 적 두 마리는 본편 시트로 재생하며 HTML의 그림자는 근사치다. 좌우 비교는 배경만 있다. 본편 1-1의 기존 숲길은 대조용으로 남겼다.

## 재현

1. 프로젝트 루트에서 `python3 -B docs/art/forest-maps-1228/v02/maps.py --ground`를 실행한다. 기존 소품 배치가 끝난 뒤 [추가 메시](battleground.py)를 별도 난수로 만든다. 개울에는 물가 자갈과 수초, 야영지에는 접힌 단풍잎과 통나무, 성소에는 낮은 석재와 이끼, 폐광에는 보강목과 광석을 더한다.
2. [재질 코드](../../../../Assets/Game/03.Resources/Art/ForestMaps/BattleGround.hlsl)는 Props.shader의 지역 번호를 읽는다. 전투 지면을 높이지 않고 월드 좌표에서 재질과 가장자리 혼합을 계산한다. 개울의 물빛, 야영지의 수레바퀴 자국, 성소의 황동과 청록색 문양, 폐광의 엇갈린 나뭇결과 쇠띠를 구분한다.
3. Unity 편집 모드에서 네 독립 장면을 닫고 **DeadSurvivor → Forest Maps → Build and capture studies**를 실행한다. [빌더](../../../../Assets/Game/02.Scripts/Editor/ForestMapsBuilder.cs)가 장면 저장과 재개방 후 v03에 16컷을 출력한다. 2인 컷은 기존 FP1 의상실 거리 대조용이다.
4. `node docs/art/forest-maps-1228/v03/pack.cjs`로 v02와 v03 촬영본을 한 HTML에 넣는다. 실제 구역 연결, 저장, 충돌, 대원 위치는 변경하지 않는다.
