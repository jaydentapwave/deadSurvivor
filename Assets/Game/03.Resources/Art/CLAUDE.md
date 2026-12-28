# Art

데드 서바이버의 스프라이트 원본 폴더. 2d-art 팩 규칙의 프로젝트 쪽 값을 여기에 둔다. 이 폴더 파일을 읽을 때 적용된다.

- 규격·이름·출처: `.ai/rules/2d-asset-standard.md` / 생성: `.ai/rules/2d-generation.md` / 애니메이션: `.ai/rules/2d-animation.md`
- 아트 결정 값(색·외곽선·해상도·허용 오차)은 아트 기준서 `docs/art/아트-기준서.md`에만 있다. 여기에 복사하지 않는다.
- 캐릭터별 기준 이미지·부위는 `docs/art/identities/<id>.json`.

## 폴더

| 폴더 | 무엇 |
|---|---|
| `AIGenerated/` | AI가 만들거나 편집·분할한 그림. 그림 옆에 `source.txt` |
| `AIGenerated/EclipseWind/` | 1-1 분리 전장 시안. 세 PNG는 메시의 UV로 읽는 일반 2D 텍스처다. 비정방 크기 유지, Bilinear, Clamp, 무압축, 풍차에만 밉맵 사용. [레이어와 검수 순서](../../../../docs/art/reference/eclipse-wind-20261217/README.md) |
| (프로젝트가 채움) | 디자이너 원화 폴더 |

## 프로젝트 정책

새 프로젝트의 제안값이다. 프로젝트가 정한 값이 있으면 그 값으로 고친다.

| 항목 | 값 | 비고 |
|---|---|---|
| 임포트 프리셋 | `Assets/Game/03.Resources/Art/Presets/AIGeneratedSprite.preset` | Preset Manager 경로 필터 `glob:"Assets/Game/03.Resources/Art/AIGenerated/**"`. Sprite Single, PPU 48, 피벗 아래 가운데, Point, 압축 없음, 밉맵 끔, Android·iOS RGBA32 덮어쓰기(그림 넣기 기획서 B절) |
| 월드 그림 배율 | 혼자 서는 그림은 배율 1(원본 크기). 이어지거나 붙는 그림(타일·울타리·말풍선 안 아이콘)은 저작 배율 유지 | 캐릭터 부속은 몸과 같은 비율 |
| 파일명 유일성 | 코드가 이름 키로 고르는 그림은 이 폴더 전체에서 유일 | 범위를 좁히면 적는다 |
| 방향 그림 이름 | (방향이 여럿인 캐릭터가 있을 때) `<id>_<방향>`, 방향 접미어 목록, 이미 있는 이름의 별칭 | 방향 수·반전 여부는 아트 기준서 결정. `.ai/rules/2d-generation.md` 13절 |

## 임포트 예외

프리셋과 다른 그림만 경로로 적는다. 개별 `.meta`를 손으로 고치지 않고, 프리셋 대조 검사가 있으면 그 검사가 이 표를 읽게 한다.
예외 프리셋은 Preset Manager 목록에서 일반 프리셋보다 뒤에 둔다(맞는 프리셋이 위에서부터 모두 적용되어 마지막 것이 이긴다). 이미 들어온
그림에는 `Preset.ApplyTo` + 다시 임포트가 필요하고, 새 그림 1장으로 값이 붙는지 확인한다(`.ai/rules/2d-asset-standard.md` 1절).

| 경로 | 항목 | 값 | 이유 |
|---|---|---|---|
| `Art/AIGenerated/Resources/Art/ForestMotion/motion_*.png` | 종류·피벗 | Texture2D Default, 768×352, NPOT 유지, Point, 무압축, 밉맵 없음, Android·iOS RGBA32 | ForestMemberMotion이 96×88 전신 32칸을 48 PPU, 왼쪽 아래 (48, 6) 기준으로 읽는다. ForestCastImporter.ImportMotion으로 재현 |
| `Art/AIGenerated/Resources/Art/ForestCast/fp_*.png` | 메시·피벗·PPU | Full Rect, 대원과 적 하단 중앙 48, fp_road만 중앙 1, 상단 680·하단 215 고정 | 1-1 숲길. 대원 얼굴을 같은 텍스처에서 읽고 도로만 늘린다. ForestCastImporter.Import로 재현 |
| `Art/AIGenerated/Resources/PassiveIcons/passives_*.png` (03.Resources 기준) | 종류·필터·크기·압축 | Texture2D Default, Bilinear, sRGB, Clamp, NPOT 유지, 밉맵 없음, 2048, 기본 무압축, Android·iOS ASTC 4×4 | 1-1 스킬 선택용 RawImage. 대원별 3열 2행, 512px 정사각형, 왼쪽 위부터 행 우선으로 passives.json의 order 1~6 |
| `Resources/Art/Companions/*/*.png` (03.Resources 기준) | Texture2D Default, Bilinear, sRGB, Clamp, NPOT 유지, 밉맵 없음, 2048, 기본 무압축, Android·iOS ASTC 4×4 | 1-1 레나·미라·볼트 분리 동작. Full Rect, PPU 88. 몸·쓰러짐 256×176 발 (100, 20), 손 192×144 발 (68, 8), 무기 128×192 손잡이 (64, 58). 같은 폴더의 source.txt 참고 |
| `Resources/Art/H1/*.png` (03.Resources 기준) | Texture2D Default, Bilinear, sRGB, Clamp, NPOT 유지, 밉맵 없음, 2048, 기본 무압축, Android·iOS ASTC 4×4 | 1-1 시안. H1SpriteLibrary에서 Full Rect로 분할. 대원 272×176, PPU 88, 발 (110, 12.5), 슬라임 PPU 210. 개별 그림의 출처는 같은 폴더 source.txt |

| `Art/HD2D/UI/**` | 필터·PPU·border | Bilinear, PPU 100, border = slices.json | 기준서 3.13 E, 숫자로 그린 고해상 UI |

| `Art/HD2D/Effects/**` | 피벗·Full Rect | 가운데, Full Rect, EffectsSprite.preset | FX 설계 F0; 프레임 고정 중심. 런타임 래스터의 시작점 피벗은 코드가 정함 |

| `Art/HD2D/DQAppliedCharacters/FootSoft.png` | 종류·필터·색 공간·경계 | Texture2D Default, Bilinear, linear, Clamp, 밉맵·압축 없음 | DQ K43 연속 alpha 발밑 얼룩. `MainSceneDQLightMigration`이 생성·임포트하며 동작 스프라이트가 아님 |
| `Art/HD2D/DQAppliedFx/*.png` | 종류·필터·원본 크기·피벗 | Texture2D Default, Point, sRGB, Clamp, 밉맵·압축 없음. 504×72 sheet, 72×72 frame, PPU48, pivot36/8 | `MainSceneDQFinishMigration`이 원본 별도 효과를 자르고 실사용 Resources AttackFx의 Sprite subasset으로 연결. 몸과 동일한 원본 배율 |

## 1-1 스킬 선택 카드

시트 순서는 대원별 `order`에 맞춘다. [카드 확인](../../../../docs/reviews/skill-icons-1224.md) 때 설명의 실제 여백은 안쪽 금색 선부터 잰다. 기존 캡처에서 함께 확인한다.
