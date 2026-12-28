# 숲길 1-1 · 다섯 구역의 전투 배경

2026-12-28. [바닥 3차](../../forest-maps-1228/v03/README.md)의 정면 촬영본을 일반 1-1과 같은 스테이지를 쓰는 자유 장비 원정에 연결했다. 출발한 지역에서 다음 구역으로 이동 중에는 기존 배경이 유지되고 현재 구역이 바뀌면 새 배경을 읽는다. 구역 배치와 보상, 몬스터, 저장 규칙은 건드리지 않았다.

|구역|경로|전투 배경|파일|
|---|---|---|---|
|z1|출발|기존 숲길|fp_road.png|
|z2|본선|개울 돌다리|fp_road_brook.png|
|z3|본선|고목 성소|fp_road_shrine.png|
|z4|보스|단풍 야영지|fp_road_camp.png|
|d1|z2에서 열린 막다른 길|폐광 입구|fp_road_mine.png|

z3와 d1은 기존 데이터에서 모두 rocky_grove를 쓰므로 [구역 ID로 배경 선택](../../../../Assets/Game/02.Scripts/Core/Resource/ForestCastArt.cs)을 한다. 시험 스테이지 stage_1_1_trial은 기존 Windroad를 유지한다. [화면](../../../../Assets/Game/02.Scripts/Features/Field/View/H1MeadowView.cs)에서 이전 배경의 움직이는 소품은 끄고 첫 숲길과 같은 공기 효과를 쓴다.

## 교체와 확인

[게임 리소스](../../../../Assets/Game/03.Resources/Art/AIGenerated/Resources/Art/ForestCast/)의 새 PNG 네 장은 v03의 Brook, Shrine, Camp, Mine 정면에서 대원 없이 촬영했다. 리소스 교체 시 메타 파일의 GUID는 유지하고 Unity 메뉴 DeadSurvivor → Forest Pixel → Import battle sprites로 설정한다. 1920×1080, PPU 1, 점 필터, 하단 215와 상단 680픽셀을 고정하고 캐릭터가 서는 가운데만 늘린다. 본편은 독립 연구 장면의 3D 메시를 띄우지 않는다. 촬영본 위에는 [구역별 프랍 시트](../forest-props-1228/README.md#unity-본편)를 올려 도르래와 수면 등을 움직인다. 낙엽과 그림자는 기존처럼 움직이고 [물결 반짝임](../../../../Assets/Game/02.Scripts/Features/Field/View/WindroadAtmosphere.cs)은 개울 돌다리의 수면에만 나온다.

[검증 기록](../../../reviews/forest-zones-1228.md)
