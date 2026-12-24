# 네 대원 전직 구상 확인 기록

2026-12-17 00:07 KST · [전직 논의안](../features/class-advancement/notes.md) · HEAD `dce1189e`와 작업 폴더 기준

- PASS · `project-doctor.py --root . --host codex --summary --require design.write` 결과 configured. 문서 상대 링크와 대원·기본 직업 4쌍, 스킬 2칸, 최대 레벨 20을 대조했다.
- PASS · 들판 일반 스테이지 10개의 시작 구역부터 끝까지 links를 따라 경로별 적 수를 더했다. 첫 승리 경험치 100%, 처치당 1, 대원 고정 가정이다. 1-2 누적 118~199, 1-3 217~309, 1-4 297~425, 1-6 460~715, 1-7 576~876, 1-10 965~1,471이다. Lv.4와 Lv.7 누적 요구량은 270과 810이다.
- PASS · 실제 아이템 칸 좌표를 이동하며 장검과 철제 방패에 전투 도끼 또는 수호 깃발을 더한 두 조합이 각각 회전 없이 4×4에 들어가고 5칸이 남음을 확인했다.
- 현재 철제 방패 데이터는 공용이다. 전사 전용은 12월 16일 [장비 개정안](../features/f15-shop/zone-shop.md)의 가정이다. 두 경우 모두 브루노는 착용 가능하다.
- 놓친 점과 반영 · 초안의 오라클은 첫 피격 직전 기도를 모을 수 없고 현재 `CombatService.FindHealTargets`는 체력이 가득 찬 대원을 제외한다. 구역 시작 기도와 충전 시 선제 시전 조건을 제안에 반영했다. 워크플로우 갱신 후보는 기존 발동 조건 대조이며 feature-design 7-4와 겹쳐 추가하지 않았다.
- NOT_RUN · Unity 컴파일, 플레이, 밸런스 시험. 기획 구상만 다뤘다. 레벨 도달 범위는 데이터 계산이다.
- 지문 SHA-256 `b2095dc6a239921b3509eb478cab6e6e5d04ee4c18a40d38561709b1d6f8ce27`. 대원·아이템·들판 일반 스테이지 JSON, hero_levels.json, combat_rules.json, ProgressService.cs, RunService.cs, zone-shop.md를 경로순으로 이어 계산했다.
- 시간은 약 4분으로 자료 확인·계산 1분 30초, 구상 작성 1분 20초, 대조·보완 약 1분이다. `session_time.py --markdown`은 이전 Claude 요청만 집계해 현재 Codex 토큰은 집계 불가다. 이번 요청의 Claude·하위 에이전트 호출은 없다. 긴 기존 문서에서 관련 행만 추려 읽는 방식을 유지한다.

## HTML 도감

2026-12-17 00:12 KST · 대원 전직 도감 구판 `index.html` · SHA-256 `a7f2e66c2b8273bfff4e4daecaa21592511da1d46f3332980f8dc11171f10308`

- PASS · 설계 사전 검사 후 로컬 H1 들판과 대원 이미지를 포함한 단일 HTML로 정리했다. Chrome 오프라인에서 `node output/class-advancement-1217/qa.cjs`로 320·390·768·1280px 대원 선택, 두 갈래 표시, 상세 펼치기, 가로 넘침 및 인쇄 시 네 명 표시를 확인했다. 인쇄용 PDF 생성도 확인했다. 화면 근거는 `output/class-advancement-1217/guide-{390,1280}.png`다.
- 놓친 점 · 첫 모바일 캡처에서 배경과 음영의 순서가 같아 문구 대비가 부족했다. 음영을 위로 올린 뒤 동일한 검사를 재실행하고 390px 캡처를 다시 확인했다. 워크플로우 갱신 후보인 작은 폭 캡처 확인은 이번 검증에 반영했다. 공통 검사 추가는 없다.
- HTML 요청 약 4분 중 자료·구성 1분, 작성 2분, 확인·수정 1분. 현재 Codex 토큰은 집계 불가, Claude와 하위 에이전트 호출 없음. Unity 실행은 NOT_RUN이다.

12월 17일 통합 개정 전 자료의 보관 위치와 지문은 [개정 기록](skill-plan-20261217.md)에 남겼다. [현재 전직과 스킬](../features/class-advancement/notes.md)
