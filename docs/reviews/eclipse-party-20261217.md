# 잿빛 일식 대원 세 명 · 2026-12-17 KST

[편집 절차](../art/대원-분리-모션.md) · [프리팹과 원화](../../Assets/Game/03.Resources/Art/AIGenerated/EclipseParty/)

기존 브루노 외 세 명의 전신 원화 60장, 가림과 효과 48장, 장비 6장. 기존 H1과 원정대 전투 기본 표시 및 초상화는 유지했다. 빈 장비에서 시위와 효과가 남지 않도록 MemberMotionLayers의 표시 조건을 변경했다. 장비를 외형만 교체하는 구조이며 전투 판정은 기존 모델을 따른다. 전투 중 표시된 장비와 소지품 연동은 별개다.

- 기준 dce1189e 작업본, output/verification/eclipse-party-1217/sha256.txt의 257개 파일 지문 목록 SHA-256 0a739c6216931a86bacaf899ecc9321b84177ac1640bbaaea71fa1647879464e. 아래 증거는 이 검증 폴더와 output/direction/eclipse-party-1217에 있다.
- PASS. doctor configured, art-spec 승인 검사 OK. 원본 시트와 prompts.json, keys.json 보존. PNG 114장 작업 원본과 임포트 위치 대조. 장비 2종 × 60개 자세의 경계 재검사 check.json. Eclipse-Party.gif, Lena.gif, Mira.gif, Bolt.gif 각각 sheet.py decode 120/120장 2.4초. Eclipse.html은 Chromium 1190·390px에서 네 명, 동작 3개, 빈손 포함 3옵션, 발동 프레임과 화면 폭 확인.
- PASS. Unity 컴파일, tests.xml EditMode 28/28. 실제 대원 설정의 발동 시각, 반전, 교체와 빈손 확인. Tools/playable.py의 짧은 경로 play.json에서 G2 출전 후 네 대원에 임시 연결, 장비 교체, 추격과 스킬 명중 뒤 표시 유지까지 17단계 통과. 1920×1080 play/08-Eclipse-First, 09-Eclipse-Alt, 17-Eclipse-After 캡처 및 report.json. 75.4초, 전체 PARTIAL(17/54, 종료 3). after.txt 콘솔 오류 0, 경고 3. 로그에서 임시 저장 경로, ChartRasterizerHardware 미지원 확인.
- NOT_RUN. 실기기·나머지 전투 경로·기존 도트 기준 동일성 판정·정식 채택. 색과 외곽선은 새 스타일 시안으로 확인했다.

01:31:00~01:36:53 입력 확인과 생성 5분 53초, ~01:39:26 정렬과 가림 수정 2분 33초, ~01:41:28 임포트와 편집 검사 및 GIF 2분 2초, ~01:43:32 Play와 조작 미리보기 및 기록 대조 2분 4초, ~01:44:10 인계 약 38초. 전체 약 13분 10초. session_time.py 대상 Claude 로그가 없어 Codex 토큰 미집계. Claude 및 하위 세션 없음.
초기 미라의 지팡이와 볼트의 성서가 얼굴에 닿아 위치·각도를 변경했다. 볼트의 고리와 바닥선이 겹친 4개 조합은 고리 높이와 반경을 조정한 뒤 같은 검사에서 0건으로 확인했다. 제작 절차에 얼굴 간격과 바닥선 구분을 반영했다. 새 별도 검사는 추가하지 않고 기존 경계 점검을 계속 사용한다.
