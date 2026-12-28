# 숲길 너머 네 곳 · FP1 v01

2026-12-28 15:06 KST 시작. Codex. [기준](../../아트-기준서.md#fp1)과 [작업 순서](../../../workflows/forest-pixel.md)를 따른다. 기존 숲을 떠날 때 장소가 구별되는지 본다. 전투 바닥 높이, 카메라, 팔레트, 빛과 대원은 고정한다. 게임 구역 배정과 성능 측정은 이번 비교 범위에서 뺀다.

[입력 지문](inputs.sha256)과 원래 빈 숲길을 보관한다. 원본 장면과 공용 메시에는 쓰지 않는다. 출력은 output/direction/forest-maps-1228/v01 아래다.

- Brook. 돌다리 아치 너머로 폭포가 보인다. 다리에는 돌 난간과 담쟁이를 둔다.
- Camp. 비스듬한 주홍 천막을 양옆으로 나누고 천과 깃발 사이로 시선이 지나간다.
- Shrine. 고목 뿌리와 틈이 벌어진 돌기둥이 푸른 결정과 작은 제단을 감싼다.
- Mine. 전투 길 직전까지 내려오는 궤도와 광차, 보강대와 도르래가 있는 어두운 갱도다.

## 재현과 사용

현재 Unity 장면과 빌더는 [소품 2차](../v02/README.md)로 갱신됐다. 아래 순서는 첫 판의 기록이다. 이전 버전은 보관한 HTML로 보고, 현재 메시 재생성에는 v02를 사용한다.

1. 프로젝트 루트에서 `python3 -B docs/art/forest-maps-1228/v01/maps.py`로 네 메시를 분리 생성한다. 인자로 Brook, Camp, Shrine, Mine 중 하나를 주면 해당 지역만 생성한다. 기존 forest3d/geometry.py와 로컬 FormFrame 캐시를 쓴다. 기본 나무와 풀은 forestlight의 forest.py, dressing.py에서 새 지역용으로 분리했다.
2. Unity 편집 모드에서 새 장면 네 개를 닫고 **DeadSurvivor → Forest Maps → Build and capture studies**를 실행한다. [빌더](../../../../Assets/Game/02.Scripts/Editor/ForestMapsBuilder.cs)는 공용 ForestPixel의 카메라와 재질 참조를 재사용한다. Assets/Game/01.Scene/Forest{Brook,Camp,Shrine,Mine}.unity를 만든 뒤 재개방해 메시와 참조를 확인하고 정면 PNG, 기존 FP1 거리 대조용 2인 JPG, 좌우 12° JPG를 찍는다. 이번에는 3D 소품을 직접 조립했다.
3. `node docs/art/forest-maps-1228/v01/pack.cjs`로 [비교 화면](../../../../output/direction/forest-maps-1228/v01/index.html)을 만든다. 단일 HTML에 촬영본과 전투 시트를 포함한다. 정면에만 최신 4인과 몬스터 2종의 대기 모션을 그린다. HTML 접지 그림자는 근사치다. 독립 장면의 Play와 2인 대조 컷은 기존 FP1 의상실 모델을 유지한다. 본편 구역과 적 구성에는 영향이 없다.

[검증 기록](../../../reviews/forest-maps-1228.md)
