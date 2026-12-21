# 바람이 남은 풍차

새 전장을 만들 때는 [원화 분리 순서, 메시 좌표와 다음 전장 작업지](../../움직이는-전장-제작.md)를 참고한다.

[원화와 영상 비교](index.html) · [12초 영상](Wind.mp4) · [반복 GIF](Wind.gif) · [Unity 캡처](Wind.png)

[전용 씬](../../../../Assets/Game/01.Scene/Lookdev_EclipseWind.unity)을 16:9로 열어 Play를 누른다. 배경만 쓰려면 [EclipseMeadow 프리팹](../../../../Assets/Game/03.Resources/Art/AIGenerated/EclipseWind/EclipseMeadow.prefab)을 사용한다. 대원과 발 그림자는 씬의 별도 `Idle Party`에 있다. 기본 전투, 빌드 목록과 인물 원본 프리팹은 유지했다.

## 조절

`EclipseMeadow`를 선택해 [EclipseMeadowWind](../../../../Assets/Game/02.Scripts/Effect/Ambient/EclipseMeadowWind.cs)를 편집한다. 기본값은 전부 1이다. `Paused`를 켜면 배경 시간만 멈춘다. 각 자식의 체크박스를 꺼서 바탕과 가림을 따로 확인할 수 있다.

| 항목 | 동작 |
|---|---|
| Strength | 풀과 천의 진폭, 풍차 속도, 그림자 세기. 0이면 바람이 잦아든다. |
| Speed | 배경 전체의 시간 배율. 0.5면 기본 애니메이션의 두 배 시간이 걸린다. |
| Mill Speed | 풍차만의 회전 배율. 0이면 그 자리에 멈춘다. |
| Cloud Shadow | 바닥을 지나는 명암 변화의 세기. 0이면 사라진다. |

## 그림을 나누는 기준

[기존 원화](../eclipse-20261217/Field.png)를 바탕으로 가려진 면을 복원하고 움직이는 부분을 다시 그렸다. [원본 폴더](../../../../Assets/Game/03.Resources/Art/AIGenerated/EclipseWind/)의 세 텍스처에서 다섯 메시가 필요한 영역만 읽는다. 원본의 픽셀 배치가 바뀌면 메시의 UV와 피벗도 다시 맞춘다.

| 그림 | 자식 오브젝트 | 고정점과 움직임 |
|---|---|---|
| EclipseField | Landscape | 풍차 건물과 먼 풍경은 그대로 두고 전투 바닥에만 구름 그림자를 만든다. |
| EclipseMill | Rotor | 원화 좌상단에서 (324,170)에 놓인 축을 중심으로 날개 전체를 회전한다. |
| EclipseMill | Streamer | 회전축 앞에 별도 고정한 매듭부터 천 끝으로 두 겹의 파동을 보낸다. |
| EclipseGrass | Reeds | 뒤쪽 갈대의 뿌리와 끝을 구분해 휘게 한다. |
| EclipseGrass | Poppies | 앞쪽 풀과 꽃은 뒤쪽보다 크게 움직인다. |

[URP 셰이더](../../../../Assets/Game/03.Resources/Shaders/EclipseMeadow.shader)는 같은 바람 시간을 받아 위치별 위상과 높이에 따라 정점을 움직인다. 하늘, 일식, 나무와 건물은 고정 그림이다. 배경은 별도 카메라가 있는 기존 전투에 연결하기 전의 16:9 시안이다. 통합할 때 전경과 후경의 카메라, UI에 가려지는 범위, 화면비별 크롭을 다시 확인한다.

## 다음 제작에서 먼저 확인할 것

1. 가려진 지붕을 완성하고 정지한 바탕만 본다. 날개 끝이 수직일 때 화면 상단을 확인한다. 축, 매듭, 뿌리를 기준으로 고정한 뒤 다른 부분의 폭을 키운다.
2. 투명 아틀라스는 **사각형의 빈 모서리에 다른 부품이 들어오는지**까지 본다. 이 그림은 천 매듭과 날개의 일부가 같은 열에 있어 회전 메시에서 매듭 영역을 제외했다.
3. 헤드리스 캡처는 첫 카메라 렌더 직후 대원별 몸과 무기가 다르게 보이는지 확인한다. 이번에는 두 번 먼저 렌더한 다음 저장했다. 0초와 한 주기 뒤의 같은 자세를 대조하고 영상에는 마지막 중복 그림을 넣지 않는다.
4. 프로젝트 루트의 전용 배치 세션에서 `unity run "$PWD" -- -executeMethod EclipseWindCapture.Render -force-metal`로 Mac용 검증 프레임을 다시 만들 수 있다. 출력은 `output/verification/eclipse-wind-1217/`에 저장된다. 기존 결과와 비교할 때는 같은 이름의 프레임을 먼저 보관한다. 캡처는 고정 시각을 사용하므로 Play의 `Speed`와 `Paused`는 적용되지 않는다. `Strength`와 `Mill Speed`를 바꾸면 12초 뒤의 날개 각도가 달라질 수 있다.

[확인 범위와 기록](../../../reviews/eclipse-wind-20261217.md)
