# Main 제작 원본

이 폴더에는 Unity가 직접 임포트할 필요가 없는 배경 제작 입력을 둔다. 플레이어가 쓰는 텍스처, 메시, 프리팹, 머티리얼의 원본 경로는 [Game 아트](../Assets/Game/03.Resources/Art/HD2D/)다.

| 경로 | 사용처 |
|---|---|
| `HD2D/RoundDQ3/Models` | GLB 원본. [모델 카탈로그](../docs/art/dq-env-asset-catalog.json)의 Models 경로는 [제작 설정](../3dkit.dq-env.config.json)의 content_root 기준이다. |
| `HD2D/RoundDQ3/Converted/<id>/mesh.json` | [모델 임포터](../Assets/Game/02.Scripts/Editor/DQEnvironmentR2Import.cs)가 읽는 좌표·법선·UV·삼각형이다. 같은 id의 basecolor.png는 Assets 안에 있다. |
| `HD2D/DQPainted` | [Main 배경 빌더](../Assets/Game/02.Scripts/Editor/MainSceneDQBackgroundMigration.cs)가 DQMainBackground로 복사하는 타일 텍스처 12장이다. |

## 다시 만들 때

기존 장면을 열거나 게임을 빌드할 때는 이 절차를 실행할 필요가 없다.

1. 새 모델을 적용할 때만 [변환기](../Tools/dq_glb_to_mesh.py)에 원본 GLB와 색상 텍스처가 함께 있는 별도 입력 폴더를 넘긴다. 변환기는 위 Models와 Converted에 결과를 쓰고 Assets 안에는 색상 텍스처를 쓴다. Models 폴더 자체에는 입력용 텍스처가 없다.
2. Unity에서 `DeadSurvivor/DQ/Import environment r2 models`로 변환된 메시를 반영한다.
3. 기존 장면을 저장한 뒤 `DeadSurvivor/DQ/Apply Main background`로 배경을 갱신한다. 이 명령은 Main과 지형 데이터를 다시 쓴다.

[제작 텍스처 변환기](../Tools/dq_painted_textures.py)의 출력 폴더는 `SourceArt/HD2D/DQPainted`다. 제작 파일의 이름이나 위치를 바꿀 때는 위 도구의 경로도 함께 맞춘다.
