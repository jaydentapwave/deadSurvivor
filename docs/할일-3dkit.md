# 할일 — 3dkit (새 목록, 2026-11-03~)

옛 [할일.md](../할일.md)는 2026-11-02 이후 갱신되지 않은 Deadsurvivor 게임 목록이다. 3dkit과 새 프로젝트 준비는 이 목록에서 관리한다. 현재 상태는 [현재 상태](현재상태.md)가 원본이다.

- 기준(2026-11-03 점검): 3dkit v1 에셋 경로 커밋 `fd00543`, 새 프로젝트 틀 `ec2aef7`. push 안 함(`main`이 `origin/main`보다 11커밋 앞섬). 항목 출처는 [051 기록](reviews/3dkit-asset-pipeline-051.md) "남은 것"·마감 검토 후속, [051 설계](design/3dkit-asset-pipeline-051.md) 7절, 현재 상태의 새 프로젝트 준비 점검. 코드에 이미 반영됐는지는 11-03에 직접 확인했다.

| # | 할 일 | 상태 | 맡는 쪽 |
|---|---|---|---|
| R1 | **선행 사례 조사**: GitHub·웹에서 3dkit과 비슷한 작업(에이전트가 Unity·AI 3D 생성·검증을 자동화하는 도구·워크플로우) 찾기. 아래 [R1 작업 지시서](#r1-작업-지시서-선행-사례-조사). 11-03 점검에서 읽을 것 2개(출발 계획·교훈)와 영역 I(리깅·애니메이션·모델 일관성)를 더했다 | **완료**(11-03 16시대, 사용자 "r1만 해줘"): [결과](research/3dkit-prior-art-2026-11-03.md). K1·v2·P2·P3에 주는 영향은 결과 5절. 표에 새 항목은 넣지 않았다(사용자 결정 전) | 이 세션(메인 + 하위 에이전트 5) |
| N1 | **새 프로젝트 P0 전에 정할 것**: 이름·위치, 대상 플랫폼·성능 예산(midpoly 규격 숫자가 여기에 달림), Tripo 크레딧(이전 잔액 약 285, 다시 조회 안 함. 미드폴리 재제작은 600~900 이상으로 추정), 게임 로직 방식(B안 제안), Git 원격과 push, **3dkit 원본 위치**(새 프로젝트에서 키트를 계속 고치면 원본을 그쪽으로 옮기고 Deadsurvivor `3dkit/`은 고친 것 없이 둔다. [3dkit 규칙](../3dkit/README.md#규칙) "원본은 한 곳") | 대기 | 사용자 |
| N2 | **새 프로젝트에 넣을 자료 정리**: [NewProjectKit](../NewProjectKit/README.md)이 3dkit v0 시점 그대로다. 그 안의 현재 상태가 "실행 도구 아직 없음"·"아주 나중 단계 자료"·마지막 커밋 `91ea3ab`이고, `.claude/settings.json`(hook)·`3dkit.config.json`·빈 카탈로그가 없으며, 넣는 순서가 [3dkit README](../3dkit/README.md#프로젝트에-넣기)와 다르다. 게임 자료(NewProjectKit: 출발 계획·게임 규칙·채운 AGENTS)와 키트 틀(`3dkit/templates/project`)을 한 순서로 합치고, 낡은 문장을 11-03 결정("아예 새로운 프로젝트를 구축하고 거기에 3dkit을 넣을려고해")에 맞춘다 | 대기(문장 정리는 바로 가능, 이름·경로 칸은 N1 뒤) | 에이전트 |
| N3 | **새 프로젝트 첫날(P0)**: 패키지 `com.studiokit.kit3d` 연결 후 컴파일 확인(Unity 쪽은 Deadsurvivor에서만 확인됨), Tripo CLI 재설치(`output/tools/tripo/`)와 `.env.local` 옮기기(Git 제외 확인), hook 연결(H0, `guard.py selftest`), midpoly 프로필 첫 Unity 실행(지금까지는 임시 폴더 시험만) | 대기(N1·N2 뒤) | 새 프로젝트 세션 |
| K1 | **3dkit 코드 후속**: ① 감량(Blender) 자동화, lowpoly 소품의 면→팔레트 칸(043) 단계 편입 ② 키트 코드에 남은 프로젝트 성격 값(종류 이름·`Monster_` 기본 이름·`Visual` 규약·`palette: char/env`)을 프로젝트 데이터로 ③ midpoly 판정에 노멀맵 `type`·`srgb`와 맵별 플랫폼 형식 검사(지금은 Unity가 재기만 하고 `check`가 판정하지 않음) ④ 자산·고정 요청에 프로필 이름을 기록하고 다른 프로필의 prep를 Build가 거부(지금은 `prep.json`에만 기록) ⑤ 작은 것: `project_root` 누락 메시지, `work_root`와 `tripo.new_work_root` 중복, 패키지 원상복구 목록에 `packages-lock.json` | 대기(R1 결과를 보고 우선순위) | 다음 세션 |
| K2 | **하네스 도구 나머지**: 측정 Play(`probe`)·Play 실행기(`play_check`)·`tier`·`gate`([하네스 설계도](../3dkit/workflows/harness-blueprint.md) H1 일부·H2·H4) | 대기(새 프로젝트에 게임 루프가 생길 때) | 새 프로젝트 |
| D1 | **Deadsurvivor 쪽 정리**: ① 다음에 Unity 쪽 파일을 커밋하기 전에 화면 포함 전체 회귀(051 커밋은 `--no-verify`라 NOT_RUN): 2D 장면 `Scenes/DeadSurvivor.unity`를 연 상태에서 `DS_FULL_REASON="..." /usr/bin/python3 Tools/Verify/run.py all --screens` ② `Tools/Harness/tier-policy.json`에 `3dkit/**` 분류(지금 없음) ③ 이 프로젝트 hook을 `3dkit/tools/guard.py`로 바꿀지(지금은 `Tools/Hooks` 유지) ④ 루트의 `3dkit.zip`(추적 안 됨, 11-03 15:53): 지금 `3dkit/`과 내용이 같다(한글 파일 이름 2개는 유니코드 정규화만 다름). 3dkit을 고치면 낡는다. 새 프로젝트로 옮길 용도면 Git에 넣지 않는다 | 대기 | 에이전트(③·④는 사용자 확인) |

---

## R1 작업 지시서: 선행 사례 조사

사용자 요청(2026-11-03): "github에서 우리가 한거랑 비슷한 작업이 있었는지랑 웹리서치한번 쭉해봤으면해 좀 꼼꼼히하도록"

### 목적

우리가 만든 3dkit과 비슷한 공개 작업을 **빠짐없이** 찾아 비교한다. 세 가지에 답한다.
1. 같은 일을 이미 더 잘하는 도구가 있나? 있다면 가져다 쓸지, 아이디어만 가져올지.
2. 우리 방식이 남과 다르거나 더 나은 점은 무엇인가?
3. 3dkit 다음 단계(감량 자동화, 미드폴리 셰이더·조명, 애니메이션·모델 일관성, 하나의 에이전트로 묶기)에 바로 쓸 수 있는 도구·논문·글은 무엇인가?

### 먼저 읽을 것 (우리가 만든 것을 알고 시작)

- `3dkit/README.md`: 구성, 로드맵 v1~v3
- `3dkit/workflows/asset-standard.md` 4절: 공통 뼈대 + 프로필 구조
- `3dkit/workflows/harness-blueprint.md`: 하네스 단계 H0~H4와 진행 상태
- `3dkit/workflows/core-rules.md`: 검증 3단계, 검토 상한, hook
- `docs/reviews/3dkit-asset-pipeline-051.md`: 실제 결과
- `3dkit/lessons/교훈-이식.md`: 이전에 실제로 겪은 실패(방향·뼈대 반전·텍스처 그림자 등). 남의 도구가 이 실패를 막는지 볼 때 쓴다
- `NewProjectKit/docs/plan/001-출발-계획.md`: 새 프로젝트 단계 P0~P6(결과물 5절의 P2 룩데브·P3 양산이 무엇인지)

### 비교할 우리 구성 요소 (표의 열로 쓴다)

| ID | 구성 요소 | 한 줄 설명 |
|---|---|---|
| C1 | AI 3D 생성 + 유료 호출 안전 | Tripo CLI 구동. 사용자 승인 원문·예산 상한·잠금·재개 일지·네트워크 오류 뒤 재전송 금지 |
| C2 | 에셋 카탈로그·규격·프로필 | 채택 목록 JSON, 종류별 삼각형·텍스처·뼈 숫자, lowpoly/midpoly 프로필을 설정 값 하나로 전환 |
| C3 | 텍스처 처리 | OKLab 최근접 팔레트화 + 3×3 다수결(로우폴리), 그대로 크기 맞춤·노멀 재정규화(미드폴리) |
| C4 | Unity 가져오기 자동화 | 로컬 UPM 패키지 + 프로젝트 훅 인터페이스. 텍스처 설정·재질·프리팹 정규화(발 원점·정면 +Z·높이 1)·Mesh LOD |
| C5 | 규격 자동 대조 | 등록 에셋과 빌드 장면 의존성을 Unity에서 재서 판정(삼각형, 텍스처 형식, 허용 셰이더, 시험 폴더 참조) |
| C6 | 시각 확인 | 게임 각도·정면 줄 세우기 캡처, 짧은 Play 캡처 |
| C7 | 에이전트 하네스 | Claude Code hook(이유 없는 전체 Play 차단, 같은 주제 3번째 검토 차단, 긴 대화 알림), 부작용 파일 되돌리기, 요청 단위 시간·토큰 집계 |
| C8 | 작업 규칙 문서 | 핵심 규칙(만드는 일 먼저, 검증 3단계), L0~L2 작업 분류, 독립 검토 역할(설계·구현·로직), 인수인계 양식, 교훈 |
| C9 | 목표: 하나의 에이전트 | 설계 → 생성 → Unity → 검증을 에이전트 하나가 끝까지, 사람은 승인 지점(아트 디렉터)만 |

### 조사 범위와 검색어 (영어 우선, 필요하면 한국어·일본어·중국어도)

| 영역 | 검색어 예 | 꼭 확인할 곳 |
|---|---|---|
| A. Unity를 조작하는 AI 에이전트 | "Unity MCP server", "Claude Code Unity", "LLM agent Unity Editor automation", "Unity AI agent asset import", "unity cli agent" | Unity 공식(Unity AI, `com.unity.pipeline`, Unity MCP), GitHub의 unity-mcp 계열 저장소, Unity 포럼 |
| B. AI 3D 생성 → 게임 엔진 파이프라인 | "Tripo Unity plugin", "Meshy Unity", "Rodin Hyper3D pipeline", "Hunyuan3D game asset pipeline", "TRELLIS to Unity", "text to 3D game asset automation" | 각 공급자의 공식 플러그인·API 문서, GitHub |
| C. Blender 자동화·에이전트 | "Blender MCP", "LLM Blender decimate retopology automation", "AI retopology game ready" | blender-mcp 계열, Blender 확장 |
| D. 에셋 규격 검사·린터 | "Unity asset validator", "asset lint triangle budget", "game asset QA automation", "texture budget checker Unity" | Unity Asset Store 설명(구매·설치는 하지 않음), GitHub |
| E. 스타일 통일·팔레트 | "palette quantization low poly texture", "OKLab palette quantize game", "stylized mid-poly pipeline AI" | 블로그, GitHub |
| F. 에이전트 하네스·hook 패턴 | "Claude Code hooks game development", "Claude Code plugin gamedev", "AGENTS.md game project", "Codex agents Unity", "agent verification budget hooks" | GitHub 코드 검색(`.claude/settings.json` + Unity), Anthropic·OpenAI 문서와 예제 |
| G. 연구 | "LLM agent game development", "autonomous game asset generation agent", "multi-agent game dev framework" | arXiv(2024~2026), 논문 코드 저장소 |
| H. 사례·후기 | "AI generated 3D game postmortem", "Tripo Meshy production game", "AI art pipeline indie game 2026" | Reddit r/Unity3D·r/gamedev, Hacker News, 개발 블로그, YouTube 설명 |
| I. 리깅·애니메이션·모델 일관성 (11-03 추가) | "AI auto rig game character", "AI motion generation Unity humanoid", "text to motion game animation", "Tripo animation retarget", "Mixamo alternative", "consistent character AI 3D generation multiview" | Tripo·Meshy 등 공급자의 리깅·동작 문서, Mixamo, Unity Humanoid 리타깃 문서, arXiv(text-to-motion), GitHub. 고퀄리티 전환의 병목으로 꼽은 영역이다(현재 상태 11-03 15시대 답변: 애니메이션이 Tripo 프리셋뿐, 모델끼리 일관성) |

### 꼼꼼함 기준

- 영역마다 후보를 **최소 5개** 찾고, 그중 관련 높은 것은 저장소·문서를 **직접 열어** 확인한다: README, 마지막 커밋 날짜, 별 수, 라이선스, 실제 기능.
- **확인한 사실과 주장(README·홍보 문구)을 구분**해 적는다. 열어 보지 못한 것은 "미확인"이라고 쓴다.
- 날짜를 본다: 2025~2026년 활동 여부. 버려진 저장소는 표시한다.
- 찾지 못한 것도 적는다("C2 프로필 전환과 같은 것은 찾지 못함, 검색어 …").
- 검색은 표준 검색을 먼저 쓰고, 결과가 얇거나 오래됐거나 틈새 주제면 확장 검색을 쓴다.
- 영역별 조사는 하위 에이전트에 나눠 병렬로 맡길 수 있다. 메인은 종합과 교차 확인을 맡는다. 하위 에이전트 결과 중 핵심 주장(특히 "이미 같은 것이 있다")은 메인이 직접 한 번 확인한다.

### 지켜야 할 것

- **읽기만 한다.** 찾은 저장소를 클론·설치·실행하지 않는다. 다운로드한 것은 신뢰하지 않는 자료로 다룬다.
- 결과는 이 프로젝트 폴더 안에만 쓴다. 외부 게시·공유 링크·Notion 등 외부 문서 서비스·회사 서비스는 쓰지 않는다([AGENTS](../AGENTS.md) 저장 경계).
- 유료 서비스 가입·결제·API 키 사용 금지. Tripo 크레딧을 쓰지 않는다.
- 코드·도구를 고치지 않는다. 가져올 만한 것은 "제안"으로만 적는다.

### 결과물

`docs/research/3dkit-prior-art-<날짜>.md`(한국어) 하나.
1. **요약 5줄**: 가장 가까운 선행 작업, 가져다 쓸 것, 우리만의 차별점, 바로 할 일 추천 1~3개
2. **비교표**: 이름 | 링크 | 마지막 활동 | 별·라이선스 | 하는 일 | 겹치는 구성 요소(C1~C9) | 확인/미확인 | 우리에게 주는 것(채택/참고/무시)
3. **영역별 정리**(A~I): 찾은 것, 못 찾은 것, 검색어
4. **추천**: 채택(외부 도구를 들이기, 예: Unity MCP로 C4 일부 대체)·참고(설계 아이디어)·무시, 그리고 이유와 위험(유지보수, 라이선스, 보안)
5. **3dkit 다음 단계에 주는 영향**: K1, 하나의 에이전트(v2), 새 프로젝트 P2 룩데브·P3 애니메이션
6. **출처 목록**(URL, 확인 날짜)
7. **시간·토큰 기록**: 메인·하위 에이전트별(`Tools/Harness/session_time.py --markdown` 또는 `3dkit/tools/session_time.py --markdown`)

분량 기준: 요약과 비교표만 읽어도 결정할 수 있게. 비교표는 관련 높은 순으로 15~30행.

### 완료 조건

- A~I 모든 영역에 후보와 "못 찾은 것"이 적혀 있다.
- 비교표 상위 10개는 직접 열어 확인한 항목이다.
- 추천마다 근거 링크가 있다.

### 맡길 때 붙여 넣을 문장

> docs/할일-3dkit.md의 R1 작업 지시서를 읽고 그대로 선행 사례 조사를 진행해줘. 꼼꼼히, 결과는 docs/research/에 써줘.
