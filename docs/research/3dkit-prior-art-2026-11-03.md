# 3dkit 선행 사례 조사 (R1, 2026-11-03)

[할일-3dkit R1 작업 지시서](../할일-3dkit.md#r1-작업-지시서-선행-사례-조사)대로 GitHub·웹·논문을 조사했다. 사용자 요청(2026-11-03): "github에서 우리가 한거랑 비슷한 작업이 있었는지랑 웹리서치한번 쭉해봤으면해 좀 꼼꼼히하도록". 조사 범위는 영역 A~I다.

- 방법: 하위 에이전트 5개(Claude, 같은 계열)가 영역을 나눠 병렬로 조사했다(A / B+I / C+D+E / F / G+H). 메인은 핵심 주장 15건을 직접 다시 열어 확인하고 이 문서를 썼다. 다른 모델 계열의 독립 검토는 하지 않았다.
- 읽기만 했다. 클론·설치·실행·결제·API 키 사용 없음. `gh`는 쓰지 않았다(로그인된 계정이 이 프로젝트 계정이 아님). GitHub 숫자는 공개 페이지와 인증 없는 API로 확인했다. 하위 에이전트 일부는 이 맥에 이미 설치된 Claude 플러그인 캐시(`~/.claude/plugins/...`)를 읽기만 했다.
- 표기: **메인 확인** = 메인이 원문을 직접 열어 대조함. **확인** = 하위 에이전트가 원문(README·문서·초록·본문)을 열어 봄. **일부** = 일부만 열어 봄. **미확인** = 검색 요약만 보거나 열지 못함(403/429). 별 수·수치는 확인일 기준이며, 논문·README의 수치는 저자 주장이다.

## 1. 요약

1. **가장 가까운 선행 작업**: [Godogen](https://github.com/htdt/godogen)(Claude Code·Codex로 게임 자율 개발 + Tripo + 실행 녹화로 판정, 7.3k★)과 [CoplayDev unity-mcp](https://github.com/CoplayDev/unity-mcp)(Tripo·Meshy 생성 → Unity 가져오기, 다각도 캡처, 15.7k★). 다만 "AI 3D 생성 → Unity 정규화 → 규격 대조 → 캡처"를 한 경로로 묶은 도구는 공개된 것 중에 없다.
2. **가져다 쓸 것**:
   - Unity 공식 경로. Unity가 Editor 안 MCP 서버를 폐기하고 Unity CLI로 옮겼다. 우리는 이미 CLI를 쓰므로 `[CliCommand]`로 Kit3D 명령만 등록하면 된다.
   - [Unity 공식 에이전트 플러그인](https://github.com/Unity-Technologies/unity-agent-plugin)의 구조. 한 저장소로 Claude Code·Codex에 배포하고, v2 포장의 본으로 쓴다.
   - Blender 헤드리스 Decimate. meshoptimizer와 대조한다.
   - 동작 공급자를 Humanoid로 분리하기. Meshy 동작 680개, Unity AI Text to Motion, Mixamo를 Tripo 캐릭터에 쓴다.
3. **우리만의 차별점**:
   - **C1 유료 호출 안전**(승인 원문·예산 상한·잠금·재전송 금지)은 어떤 도구·연구·사례에도 없다. Tripo 공식 CLI조차 에이전트 실행에서는 확인 질문을 자동으로 건너뛴다.
   - **C4 프리팹 정규화**(발 원점·정면 +Z·높이 1), **C5 빌드 장면 기준 규격 대조**, **C7 검토 횟수 상한 hook**도 같은 것을 찾지 못했다.
4. **우리가 뒤처진 곳**:
   - 시각 판정: 연구가 앞선다. 실행 영상이 정지 캡처보다 낫고, 6방향 VLM 심판 설계가 나와 있다.
   - 애니메이션: 경로가 없다. 공통 병목이고, Godogen도 "가장 큰 구멍"이라고 한다.
   - 근거: Unity 벤치마크에서 에이전트는 시각 도구를 호출의 8% 미만만 썼다. 캡처는 에이전트에게 맡기지 말고 도구의 기본 단계로 넣어야 한다.
5. **바로 할 일 추천**:
   - ① K1 감량: 리깅 없는 소품부터 Blender 헤드리스 Decimate 스크립트를 만든다. 캐릭터는 Tripo `face_limit`·P2·retopo와 먼저 비교한다.
   - ② 애니메이션: 무료 Mixamo 동작 1종으로 Humanoid 리타깃을 시험한다. 유료 동작 생성은 승인 뒤에 한다.
   - ③ v2 포장 설계: Unity 공식 플러그인 구조 + `[CliCommand]` + 프로젝트 루트를 `CLAUDE_PROJECT_DIR`로 정하기.

## 2. 비교표 (관련 높은 순)

C1~C9는 [작업 지시서](../할일-3dkit.md#비교할-우리-구성-요소-표의-열로-쓴다)의 우리 구성 요소다. 상위 10개는 모두 원문을 직접 열어 확인했다.

| # | 이름 | 링크 | 마지막 활동 | 별·라이선스 | 하는 일 | 겹침 | 확인 | 우리에게 |
|---|---|---|---|---|---|---|---|---|
| 1 | Unity CLI + Pipeline 패키지(공식) | [문서](https://docs.unity.com/en-us/unity-cli/replace-mcp-server-unity-cli) | CLI 1.0.0-beta.15(2026-10-29) | 무료 | 열린 Editor를 localhost로 조작(`command`·`eval`·`mcp`). 프로젝트가 `[CliCommand]`로 명령 등록. Unity가 `com.unity.ai.assistant`의 MCP 서버를 폐기하고 CLI로 대체 | C4 C6 운반, C9 | 메인 확인 | **채택(이미 사용)**. `script eval` 문자열 대신 Kit3D 정식 명령으로 |
| 2 | Unity agent plugin(공식) | [GitHub](https://github.com/Unity-Technologies/unity-agent-plugin) | 0.1.8-beta(로컬 0.1.6-beta) | 603★ Unity Companion License | 스킬만 30여 개. hook·에이전트·MCP 없음. Claude Code·Codex·Grok·Antigravity에 한 저장소로 배포. Editor 작업은 CLI에 맡김 | C8 C9(포장) | 메인 확인 | **참고**: v2 포장 구조의 본. 내용은 3dkit과 거의 안 겹친다 |
| 3 | Godogen | [GitHub](https://github.com/htdt/godogen), [HN](https://news.ycombinator.com/item?id=47400868) | 2026-10-16 | 7.3k★ MIT | Claude Code·Codex가 Godot 등에서 게임을 끝까지 만든다. 3D는 Tripo, 결과는 실행 중인 게임·15~20초 녹화로 판정. HN 작성자 댓글: 별도 VLM이 캡처와 레퍼런스만 보고 비교. 애니메이션이 "가장 큰 구멍" | C1 C6 C7 C9 | 메인 확인(README). 시각 QA 에이전트는 HN 댓글만 | **참고(가장 가까운 선행)**: 판정 에이전트에게 맥락 없이 캡처만 주는 분리. 유료 호출 예산 장치는 없다 |
| 4 | CoplayDev/unity-mcp | [GitHub](https://github.com/CoplayDev/unity-mcp) | 2026-10-30, v10.3.0 | 15,660★ MIT | MCP 도구 50개. `generate_model`(Tripo·Meshy·fal → 가져오기, `target_size`만), 다각도 스크린샷(`surround`·`orbit`), Play 제어, 콘솔, 임의 C# | C1·C4 일부, C6 | 메인 확인(소스 `generate_model.py`, API) | **참고**: 다각도 접촉 시트 아이디어. 예산·승인·중복 제출 방지가 없고, 텔레메트리가 기본으로 켜져 있다 |
| 5 | Tripo CLI 0.11.0 | [npm](https://www.npmjs.com/package/tripo-cli), [문서](https://developers.tripo3d.com/en/docs/cli.md) | 2026-11-02(6일에 5번 릴리스) | MIT(npm), 소스 비공개 | 견적(plan card)·`--dry-run`·`batch run` 재개·`history.jsonl`. "a failed submit is never resent". 그러나 비TTY에서는 `--yes`가 자동이고, `redo`는 "a new paid task with no plan card or confirmation" | C1 C2 | 메인 확인(npm README 원문) | **채택(이미 0.8.1 사용)**. 업그레이드는 검토. 승인·예산·잠금은 계속 우리 C1이 맡는다 |
| 6 | aluminumBath/unity-meshy-studio | [GitHub](https://github.com/aluminumBath/unity-meshy-studio) | 날짜 미표기, 커밋 7 | 0★ MIT | Claude Code 플러그인. 유료 명령은 `--confirm-spend` 없으면 거부, 잔액 표시. wrapper prefab(다시 받아도 컴포넌트 유지), Validate 메뉴, 편집 뒤 재검사 hook. 예산 상한·사전 승인 없음 | C1 C4 C5 C7 C9 | 메인 확인 | **참고**: 구조가 가장 비슷한 소규모 사례. wrapper prefab은 C4에 가져올 만하다 |
| 7 | CodeByJN/3D-Asset-Agent | [GitHub](https://github.com/CodeByJN/3D-Asset-Agent) | 날짜 미표기, 커밋 100 | 0★ 라이선스 없음 | Claude Code 하네스: Hunyuan3D(무료 HF) → 헤드리스 Blender MCP → decimate·remesh → 굽기 → 검사(삼각형·non-manifold·UV) → Roblox. 자체 기록: "native Claude was still faster and cheaper" | C1 C5 C6 C7 C9 | 메인 확인 | **참고**: C9의 선례. 하네스가 오히려 느렸다는 자기 보고는 우리 규칙 0절과 같은 교훈이다 |
| 8 | Claude Code 공식 문서(plugins·hooks·skills·sub-agents) | [plugins-reference](https://code.claude.com/docs/en/plugins-reference), [hooks](https://code.claude.com/docs/en/hooks) | 2026-11 | — | 플러그인 구조, hook 결정 JSON(`allow/deny/ask/defer`), `prompt_id`, 스킬 `disable-model-invocation`, 마켓플레이스 배포 | C7 C9 | 확인 | **채택**: v2 형식의 원본 |
| 9 | Codex 공식 문서(AGENTS.md·skills·hooks·plugins) | [hooks](https://learn.chatgpt.com/docs/hooks), [plugins](https://learn.chatgpt.com/docs/plugins) | 2026-11 | — | AGENTS.md 합계 32 KiB 한도, `.agents/skills`, Claude와 같은 deny JSON hook, 해시 단위 신뢰, `.codex/agents/*.toml` | C8 C9 | 확인 | **채택**: Codex 쪽 형식의 원본 |
| 10 | UnityBench-Mini3D(논문) | [arXiv 2610.35980](https://arxiv.org/abs/2610.35980) | 2026-10-26 | 코드 1★ | Unity 과제 77개를 숨긴 EditMode/PlayMode 시험 1,178개로 판정(LLM 심판 없음). 장면 구성이 44.3%로 가장 낮다. "agents seldom inspect what they have built", 시각 도구는 호출의 8% 미만 | C5 C6 C9 | 메인 확인(본문 4.2·4.4절) | **채택(근거)**: 숫자로 판정할 수 있는 것은 Unity 안에서 숫자로(C5). 캡처는 도구 기본 단계로 |
| 11 | 3D-DefectBench(논문) | [arXiv 2607.10826](https://arxiv.org/abs/2607.10826) | v2 2026-10-06 | 데이터만 | VLM 심판 설계 84가지 비교. 6방향 RGB 격자 한 장이 더 비싼 설정과 비슷하다. 결과는 모델 선택이 가장 크게 좌우하고, 최고 VLM도 훈련된 사람에 못 미친다. 텍스처 판정이 약하다 | C5 C6 | 메인 확인(초록) | **채택(설계)**: 시각 자동 판정을 넣는다면 6방향 격자 + 결함 체크리스트, 우리 라벨로 모델 고르기 |
| 12 | GameDevBench(논문) | [arXiv 2602.11103](https://arxiv.org/abs/2602.11103) | v2 2026-06-30 | 152★ Apache-2.0 | Godot 과제 333개. 편집기 스크린샷과 실행 영상 피드백. GPT-5.4가 41.1→52.0%로 오르고, 실행 영상이 더 효과적인 경우가 많았다 | C6 | 확인 | **채택(아이디어)**: 짧은 Play에 녹화 프레임을 더한다(우리 교훈 047-E10과 같음) |
| 13 | Blender 헤드리스 + Decimate(공식) | [매뉴얼](https://docs.blender.org/manual/en/latest/modeling/modifiers/generate/decimate.html) | Blender 5.2 LTS | GPL-3.0 | `blender -b -P script.py`. Collapse(Ratio·Symmetry·Triangulate) | C2(감량) | 확인 | **채택**: K1 ① 감량의 기본 경로. 별도 프로세스로 부르면 GPL 문제 없음 |
| 14 | meshoptimizer / gltfpack | [GitHub](https://github.com/zeux/meshoptimizer) | v1.3(2026-09-25) | 8.8k★ MIT | 표준 간소화 라이브러리. gltfpack `-si`(비율) | C2 C3 | 확인 | **채택 후보**: Blender 없이 GLB를 줄이는 대안이자 비교 기준 |
| 15 | Tripo 리깅·리타깃 API | [rig](https://developers.tripo3d.com/en/docs/animations-rig), [retarget](https://developers.tripo3d.com/en/docs/animations-retarget) | 2026-10(알고리즘 교체) | 상용 | `spec: unity`(Humanoid 뼈 이름)·`mixamo`. rig v3.0은 biped 프리셋 11종, v1.0은 90+종(피격·발차기 등). 기본 출력 전방축 +X | C1 C4 | 확인 | **채택(사용 중) + 확인 필요**: 우리 `rig`는 모델 버전을 명시하지 않는다(`kitlib/tripo.py:328`) |
| 16 | Meshy 동작 라이브러리 + Text to Motion | [animation](https://docs.meshy.ai/api/animation.md), [text-to-motion](https://docs.meshy.ai/en/api/text-to-motion) | 2026-09 | 상용 | 동작 680개(공격·콤보·피격·사망 포함), 2~10초 Text to Motion(10/3 credits), 실패하면 환불 | C1 | 확인. 뼈대 규격은 미확인 | **시험 후보(유료, 승인 필요)**: 동작 병목을 바로 푼다. Tripo Humanoid로 리타깃되는지 시험 1회 |
| 17 | Unity AI Animation Generator | [문서](https://docs.unity3d.com/Packages/com.unity.ai.assistant@2.6/manual/Animation/animation-create.html) | 2.6 문서 | Unity AI 구독(1회 약 5 credits) | Text·Video to Motion → `.anim`, 방향·루프 조정 | C1 C4 | 확인. Humanoid 여부는 미확인 | **시험 후보(유료)**: hit·death 같은 짧은 동작 |
| 18 | ahujasid/mcp-for-blender(옛 blender-mcp) | [GitHub](https://github.com/ahujasid/mcp-for-blender) | 2026-10-29 | 33,130★ MIT | Blender MCP. 임의 코드 실행, `generate_3d`(Tripo·Meshy·Rodin·Hunyuan), 에셋 검색. 감량 도구·헤드리스 모드 없음, 소켓 인증 없음, 텔레메트리 기본 켬 | C1 C6 C9 | 메인 확인(API) | **참고**: 대화형 확인용. 정식 경로에는 맞지 않는다 |
| 19 | hatayama/unity-cli-loop | [GitHub](https://github.com/hatayama/unity-cli-loop) | 2026-11-02 | 589★ MIT | Play 제어, 입력 시뮬레이션, `record-video`(프레임 시트 + 프레임별 변화 수치) | C6 C7 | 확인 | **참고**: "Play가 실제로 움직였나"를 한 장으로 판정하는 방식 |
| 20 | IvanMurzak/Unity-MCP | [GitHub](https://github.com/IvanMurzak/Unity-MCP) | 2026-11-03 | 4,574★ Apache-2.0 | `screenshot-isolated`(물체 하나를 지정 각도로), 런타임 도구 | C6 C9 | 확인 | **참고**: 기본이 클라우드 엔드포인트이고 인증 기본값이 none이라 채택 안 함 |
| 21 | Donchitos/Claude-Code-Game-Studios | [GitHub](https://github.com/Donchitos/Claude-Code-Game-Studios) | 2026-10-19 | 33.9k★ MIT | 에이전트 49·스킬 72~74·hook 15. 같은 기획으로 4번 만든 자체 실험: standard 수준이 문서 30개(58분)를 쓰고 꼴찌, "the extra 29 documents bought traceability, not a better game" | C8 C9 | 메인 확인(README) | **참고**: 우리 규칙 0절("만드는 일 먼저")을 뒷받침하는 사례(자체 보고). 바탕으로 쓰기엔 너무 무겁다 |
| 22 | karanb192/claude-code-hooks | [GitHub](https://github.com/karanb192/claude-code-hooks) | 2026-11-02 | 572★ MIT | hook 22개. 하위 에이전트 생성 횟수 단계(20회 묻기 → 60회 거부), 가드 설정 자체 보호(config-guard) | C7 | 확인 | **참고**: 상한 단계 설계, 에이전트가 `3dkit.config.json` `harness`를 고쳐 상한을 우회하는 것 막기 |
| 23 | openai/codex-plugin-cc | [GitHub](https://github.com/openai/codex-plugin-cc) | 2026-07-08 | 34.8k★ Apache-2.0 | Claude Code 안에서 `/codex:review`·적대적 검토. 횟수 상한 없음, "may drain usage limits quickly" | C7 C8 | 확인 | **참고**: 다른 계열 검토 수단. 쓰면 우리 guard가 검토 횟수를 못 센다 |
| 24 | Warpact "low-poly hybrid"(사례) | [블로그](https://playwarpact.com/blog/lowpoly-hybrid/) | 2026-09 | — | 콘셉트를 단색·무음영 실루엣으로 편집 → Hunyuan3D 형상 → Blender 에이전트가 정리를 제안하고 사람이 승인 → Meshy 재텍스처. 2,552 → 791 삼각형 | C1 C3, 감량 | 확인 | **채택(아이디어)**: 감량 부담을 생성 입력에서 줄이기, 에이전트 제안 + 사람 승인 |
| 25 | LL3M(논문) | [arXiv 2508.08228](https://arxiv.org/abs/2508.08228) | 2025-08-11 | 프로젝트 페이지 | Blender 코드 다중 에이전트. 비평 에이전트(5방향 렌더)와 "수정이 실제로 적용됐나" 검증 에이전트를 분리 | C6 C8 C9 | 확인 | **참고**: 비평 뒤 적용 확인 단계 |
| 26 | Unity Project Auditor(공식) | [문서](https://docs.unity3d.com/6000.4/Documentation/Manual/project-auditor/assets-view-reference.html) | 6.4+ 내장 | 공식 | 메시·텍스처 보기, 사용자 분석기, batchmode | C5 | 확인 | **참고**: 프로젝트 전체 대상이라 빌드 장면 기준 대조가 아니다. 우리 check 결과를 Unity 창에 보여 줄 때만 |
| 27 | Shader Graph Custom Lighting Toon / Unity Toon Shader | [UTS3](https://github.com/Unity-Technologies/com.unity.toonshader) | UTS3 2026-11-02 | 1,614★ Unity Companion License | 공용 스타일 셰이더 출발점(공식) | C3 | UTS3 확인, Custom Lighting은 미확인 | **참고**: P2 룩데브 셰이더 시안 |
| 28 | Tencent Hunyuan3D-2.1 / HY-Motion 1.0 | [LICENSE](https://github.com/Tencent-Hunyuan/Hunyuan3D-2.1/blob/main/LICENSE) | 2025-10 / 2026-07 | Tencent Community License | 오픈 3D 생성·동작 생성 | C1 | 메인 확인(LICENSE 1(l)·5(c)) | **무시**: 사용 지역(Territory)에서 EU·UK·한국이 빠지고, 지역 밖에서 출력물을 쓰는 것도 금지한다 |

## 3. 영역별 정리

### A. Unity를 조작하는 AI 에이전트

- **찾은 것**:
  - Unity 공식 경로가 CLI로 정리됐다. 공식 문서 원문: "Unity has deprecated the MCP server component of … `com.unity.ai.assistant`", "`unity command` and `unity eval` … are faster and use fewer tokens than MCP". CLI는 무료이고 Unity AI 구독이 필요 없다(메인 확인).
  - 공식 플러그인은 스킬만 싣고 Editor 작업을 CLI에 맡긴다.
  - 커뮤니티 MCP는 CoplayDev(15.7k★), IvanMurzak(4.6k★), CoderGamester/mcp-unity(2.0k★, 프로젝트별 토큰·Origin 거부라는 보안 모델이 좋음), hatayama/unity-cli-loop(589★)다. 모두 Play 제어·콘솔·스크린샷·임의 C# 실행을 갖췄다. **C6의 기본 기능은 이미 흔하다.**
  - 상용: Unity AI Assistant(구독, 권한 Allow/Ask/Deny·체크포인트), Aura(월 $10~200, 미확인), StraySpark(판매자 글). 무시.
  - 보안: 모든 도구가 현재 사용자 권한으로 임의 C#을 실행하고, 샌드박스는 어디에도 없다.
- **못 찾은 것**: 규격 대조(C2·C5)를 하는 Unity 에이전트 도구. 프리팹 정규화(발 원점·+Z·높이 1). CoplayDev `target_size`(가장 긴 변)만 가깝다. 유료 생성 예산 장치. Pipeline 패키지 내장 명령의 공식 전체 목록.
- **검색어**: "Unity MCP server official com.unity.ai.assistant 2026", "Unity CLI MCP configure AI agents", "unity-mcp CoplayDev IvanMurzak comparison", "AI agent Unity automatic model import pipeline prefab normalization pivot scale LOD validation polycount texture budget tool"(extended) 외 11개.

### B. AI 3D 생성 → 엔진 파이프라인

- **찾은 것**:
  - Tripo CLI 0.11.0(메인 확인):
    - 견적과 재개가 있다. 생성 자동 재시도는 HTTP 429에서만 하고, 네트워크·5xx 뒤에는 "check the account before submitting again"이다.
    - 비TTY에서는 확인 질문을 자동으로 건너뛰고, `redo`는 확인 없는 새 유료 작업이다.
    - 0.10부터 기본 모델이 P2(생성당 100~130 credits)다. 우리 프로필은 `tripo-v3.1`을 명시하므로 영향이 없다(메인 확인, `profiles/*.json`).
  - Tripo API:
    - P2는 게임 캐릭터·소품용(48~50,000 삼각형)이다.
    - retopo v3.0(35/40 credits)과 `mesh/uv`(20 credits)가 텍스처·리그를 다시 맞춰 준다.
    - convert의 `export_orientation` 기본값이 `+x`다. 우리 교훈(모델 정면이 +X, 몬스터가 옆으로 걸음)과 맞는다.
  - Meshy 7.1: Smart Topology `target_polycount` 100~30,000, 응답마다 `consumed_credits`, 실패하면 환불.
  - Rodin Gen-2.5: 단계 5개.
  - Unity AI 3D Object Generator: 정적 소품만 만들고 리깅이 없다. "may be discontinued without notice".
  - 공급자 Unity 플러그인(Tripo 1.0.1, Meshy Bridge): 정규화·검사·비용 장치가 문서에 없다.
  - 오픈 모델:
    - TRELLIS.2(12.6k★ MIT): Linux + NVIDIA 24GB 이상이 필요해 우리 Mac에서는 못 돌린다.
    - Hunyuan3D: 라이선스에서 한국이 빠져 있다(메인 확인).
- **못 찾은 것**:
  - 공급자 API의 멱등 키(Idempotency-Key)와 응답이 유실된 제출의 복구 절차. Tripo·Meshy·Rodin 모두 없다.
  - 지출 상한. 어느 공급자에도 없다.
  - Tripo CLI 소스 저장소(404).
  - Unity AI 3D Generator의 공식 모델 목록.
- **검색어**: "Tripo3D Unity plugin official", "Meshy Unity plugin", "Hyper3D Rodin Gen-2 API", "Hunyuan3D license territory commercial", "TRELLIS.2 license", "github Claude Code skill 3D asset pipeline Meshy Tripo Unity import validate polycount agent"(extended) 외 8개.

### C. Blender 자동화·에이전트

- **찾은 것**:
  - Blender MCP 계열은 대화형 도구다. ahujasid는 33k★다. 공식 Blender Lab MCP는 "안전장치 없이 실행하니 VM 권장"이라고 적었다. djeada는 헤드리스 기본이다.
  - **감량 도구를 갖춘 MCP는 없다.** 감량은 Blender 헤드리스 Decimate 스크립트(공식 기능)나 meshoptimizer/gltfpack(MIT)·glTF-Transform `simplify`로 하는 것이 표준이다.
  - Unity Mesh LOD는 원본 인덱스를 그대로 두고 하위 LOD만 덧붙인다. 그래서 **LOD0 상한 초과는 해결하지 못한다**.
  - 선례: 3D-Asset-Agent(Roblox), BlenderLens MCP(0★, 삼각형 예산 검사).
  - 오픈 리토폴로지(AutoRemesher, Instant Meshes는 2022년 이후 방치, QuadriFlow)는 UV를 버려서 지금 우리 일에는 맞지 않는다.
- **못 찾은 것**: 예산 확인과 유료 생성 안전을 갖춘 Blender 감량 스킬. 헤드리스 CLI로 도는 오픈소스 LOD 일괄 도구(모두 GUI). Collapse 모드의 UV 보존을 명시한 문서.
- **검색어**: "Blender MCP", "LLM Blender decimate retopology automation", "AI retopology game ready", "blender headless decimate script game asset", "github blender addon batch LOD decimate export FBX Unity open source command line" 외.

### D. 에셋 규격 검사·린터

- **찾은 것**:
  - Unity Project Auditor(공식): 메시·텍스처 보기와 사용자 분석기를 batchmode로 돌린다. 대상은 프로젝트 전체다.
  - 폴더 프리셋 + `AssetPostprocessor`: 공식 예제 코드다.
  - Build Report Inspector: preview이고 규칙이 없다.
  - fidt17/Validator: 빌드 장면 대상이지만 null 검사만 한다.
  - GValidator: CI 출력 형식(xml, 종료 코드)이 참고할 만하다.
  - 상용(Odin Validator, Better Build Info)과 USD 검사기는 무시한다.
- **못 찾은 것**: **등록 에셋과 빌드 장면 의존성을 Unity에서 재서 종류별 삼각형·텍스처 형식·허용 셰이더·시험 폴더 참조를 대조하는 도구(C5)**. 공식·오픈소스·Asset Store 어디에도 없다. Project Auditor 결과를 JSON으로 내보내는 방법도 찾지 못했다.
- **검색어**: "Unity asset validator", "github unity asset validator rules editor tool validator scenes in build", "Unity texture memory budget checker tool editor per scene triangle budget", "Unity Project Auditor custom analyzer" 외.

### E. 스타일 통일·팔레트

- **찾은 것**:
  - OKLab 최근접 팔레트화는 흔하다(outfox/paletti가 기본값으로 씀). 하지만 **3×3 다수결 + 정체색 행 고정 + 여러 텍스처를 같은 비중으로 k-means**하는 우리 C3 조합은 없다.
  - 미드폴리에서 스타일을 맞추는 흔한 방법은 텍스처 양자화가 아니라 **공용 셰이더와 LUT·그라디언트 맵**이다. Shader Graph Custom Lighting Toon 템플릿(공식), UTS3, Flat Kit(상용)이 그 예다. 우리 [에셋 규격](../../3dkit/workflows/asset-standard.md) 3절의 후보 B와 같은 방향이다.
  - 세부를 지키는 중간 해법은 "팔레트 분포 맞춤"이다(palettize, 검색 요약 수준).
  - 로우폴리 면 → 팔레트 칸 방식은 glTF-Transform `palette()`와 Synty식 아틀라스 도구가 같은 생각이다.
- **못 찾은 것**: AI 생성 3D 자산의 스타일 일관성을 잰 독립 비교. 모바일 URP 미드폴리 파이프라인 기술 글. Tripo "Remove Lighting" 원문(403).
- **검색어**: "palette quantization low poly texture", "OKLab palette quantize game", "stylized mid-poly pipeline AI", "harmonize colors of AI generated textures to a reference palette OKLab", "gradient map palette swap shader" 외.

### F. 에이전트 하네스·hook 패턴

- **찾은 것**:
  - 공식 문서: Claude Code(plugins·hooks·skills·sub-agents)와 Codex(AGENTS.md·skills·hooks·plugins). Codex hook은 Claude와 같은 deny JSON을 받고, 기존 플러그인 hook 호환용으로 `CLAUDE_PLUGIN_ROOT`를 설정한다.
  - Unity용 Claude 플러그인:
    - 공식(스킬만, hook 없음).
    - akaashg/claude-code-unity-kit: `.meta`·Library 쓰기 차단, 턴 끝 컴파일 검사, Editor.log 시간 비교로 낡은 결과 판별.
    - churuiheng/Unity-Workflow-Plugin: 다른 세션이 Editor를 쓰면 Play·컴파일을 막는 editor-lock, 성능 기준 비교.
  - 방법론:
    - obra/superpowers(311k★): 2단계 검토, 16개 플랫폼 배포.
    - Claude-Code-Game-Studios: 무거운 절차가 오히려 나빴다는 자체 실험.
  - 비용 측정: ccusage(19.3k★, 일·세션 단위), 공식 `session-report` 플러그인(프롬프트별 토큰).
  - hook 모음: karanb192(spawn-cap·config-guard).
- **못 찾은 것**:
  - **이유 없는 전체 Play(비싼 실행) 차단 hook.**
  - **같은 주제 N번째 검토 차단 hook.** codex-plugin-cc와 claude-review-loop은 상한 없이 돈다.
  - 사용자 요청 단위로 실제 시간 + Claude 토큰 + Codex 토큰을 함께 보여 주는 도구.
  - Play 뒤 부작용 파일을 되돌리는 도구(`protect.py`). churuiheng의 세이브 백업이 가장 가깝다.
  - 유료 생성을 승인 원문·예산으로 막는 hook.
- **검색어**: "Claude Code plugin Unity game development skills hooks", "Claude Code hooks block expensive command PreToolUse deny", "ccusage", "Claude Code hook limit review rounds loop cap Stop hook", "Claude Code hook require approval before paid MCP tool call credits"(extended), "Codex CLI hooks", "\"AGENTS.md\" Unity project github" 외 13개.

### G. 연구

- **찾은 것**:
  - UnityBench-Mini3D(Unity, 숨긴 시험 판정, 에이전트가 시각 도구를 안 씀).
  - GameDevBench(Godot, 실행 영상 피드백 +10.9pt).
  - 3D-DefectBench(VLM 심판 설계).
  - VideoGameQA-Bench(NeurIPS 2025 D&B): VLM이 방향·자세·개수를 잘못 읽고, 시각 회귀 최고 45.2%다. "아직 QA 배치 불가".
  - LL3M(비평·적용 확인 분리).
  - GameGen-Verifier: 상태 주입 + 짧게 실행해 판정, 사람 판정 일치율 92.2%.
  - Unity Insight: GUID로 묶은 색인, 토큰 53% 감소.
  - VIGA, BlenderGym.
  - 서베이 "From Visual Synthesis to Interactive Worlds": 생산 파이프라인 축으로 정리.
  - UniRig(Tripo 팀, 1.9k★ MIT, 자동 리깅).
  - Orient Anything(정면 방향 추정, CC-BY-4.0).
- **못 찾은 것**:
  - AI 3D 생성기 + Unity + 스크린샷 판정을 다 갖춘 연구.
  - 유료 호출 안전 연구.
  - LLM 에이전트의 감량·LOD 연구.
  - URP 셰이더·조명을 시각 피드백으로 다루는 에이전트 연구.
  - 여러 3D 에셋의 스타일 일관성 연구.
  - 에이전트형 리깅·애니메이션 파이프라인 연구.
- **검색어**: "LLM agent game development", "autonomous game asset generation agent", "multi-agent game dev framework", "LLM agent Blender 3D modeling", "VLM critic 3D asset quality", "arXiv agent generates 3D game with Tripo or Hunyuan3D assets imported into Unity screenshot verification" 외.

### H. 사례·후기

- **찾은 것**:
  - Godogen(HN 337점): Tripo 모델 1개 30~60¢, 게임 하나 에셋 비용 대개 3달러 미만, 3D는 정적.
  - Warpact: 입력 단순화로 감량.
  - Gogol AR(Unity 6):
    - 몬스터 12종을 Tripo로 만들었다.
    - 무료 CC0 동작(Quaternius)을 Humanoid로 리타깃했다.
    - Blender decimate로 2.4만~3.9만 삼각형을 0.8만~1.6만으로 줄였다.
    - 텍스처는 4096 → 1024로 줄였다.
  - Tripo 무료 등급 검토: Smart Low Poly는 손·얼굴이 뭉개진다.
  - Front Softworks(Unity 6 + Claude/Blender MCP): 축이 뒤집혀 모델이 뒤를 봤고, Standard 재질은 자홍색이 됐다. **우리 교훈과 같은 함정을 손으로 겪었다.**
  - meshy-dev/game-asset-pipeline: 벤더 절차에 피벗·검증 단계가 없다.
  - 플레이어 반응:
    - Game Oracle 분석(2차 출처): AI를 공개한 게임은 첫 달 리뷰 수가 −52.6%였다.
    - Haro 분석: AI 표시 게임이 리뷰 100개에 도달하는 비율은 비AI의 55%다.
    - 캐릭터 모델이 장면마다 달라지면 먼저 지적받는다(Vapor World).
- **못 찾은 것**:
  - Tripo·Meshy 3D로 만든 출시 상용 게임의 포스트모템(devlog·튜토리얼만 있음).
  - Steam 상점에 Meshy·Tripo를 명시한 사례.
  - r/Unity3D 원 스레드(미러만 열어 봄).
  - Tripo·Meshy 무료 등급 라이선스 원문. 2차 출처끼리 엇갈리므로 **미확인**이다.
- **검색어**: "AI generated 3D game postmortem", "Tripo Meshy production game", "AI art pipeline indie game 2026", "\"I shipped\" game using Tripo AI 3D models devlog Unity", "Steam store page AI generated content disclosure \"3D models\" Meshy OR Tripo", HN Algolia "AI 3D models game"·"Claude Code game 3D" 외.

### I. 리깅·애니메이션·모델 일관성

- **찾은 것**:
  - Tripo rig·retarget(`spec: unity`, v3.0 biped 11종, v1.0 90+종).
  - Meshy 동작 680개 + Text to Motion.
  - Unity AI Animation Generator(Text·Video to Motion → `.anim`).
  - Unity Humanoid 리타깃(공식): 동작 공급자와 모델 공급자를 분리할 수 있다.
  - Uthana(Unity AI 파트너, API).
  - NVIDIA Kimodo: 상업적으로 쓸 수 있는 오픈 동작 모델이지만, 출력이 NPZ라 Humanoid로 변환하는 도구가 없고 NVIDIA GPU가 필요하다.
  - Mixamo: 무료지만 유지 모드이고 공개 API는 미확인이다.
  - AccuRIG 2: GUI 도구라 자동화가 어렵다.
  - UniRig(MIT).
  - HY-Motion: 한국이 빠져 있다.
  - 일관성 기법: 정규 A-pose 정면 → 일관된 다중 시점 → 재구성(CharacterGen·StdGEN·Hunyuan3D Studio). Tripo texture `style_image`·`texture_seed`, Rodin `TAPose`(2차 출처).
- **못 찾은 것**:
  - 여러 3D 캐릭터의 스타일 일관성을 보장하는 제품(Scenario 스타일 모델은 2D 단계만).
  - Meshy 동작 FBX의 뼈대 규격과 root motion 여부.
  - Tripo 프리셋 동작의 길이·루프 정보(우리 047-E1과 같은 문제).
  - 다중 시점 모델의 리그 180° 반전에 관한 공식 문서. 우리 눈 텍셀 광선 검사는 계속 필요하다.
- **검색어**: "Tripo API animate_retarget preset list", "Meshy API rigging animation library", "Mixamo status 2026 alternative", "AI text to motion game animation tool 2026 humanoid FBX retarget comparison"(extended), "consistent character style multiple 3D characters AI generation pipeline A-pose multiview"(extended), "Tripo auto rig skeleton facing backwards 180 flipped multiview" 외.

## 4. 추천

### 채택 (외부 도구·형식을 들이기)

| 무엇을 | 어디에 | 이유 | 위험 |
|---|---|---|---|
| Unity CLI `[CliCommand]`로 Kit3D 명령 등록(`kit3d_import`·`kit3d_check`·`kit3d_capture`) | C4·C5·C6, v2 | 지금은 `kitlib/unity.py`가 `unity command script eval`로 C# 문자열을 보낸다(메인 확인). 정식 명령이면 `unity list`로 찾을 수 있고, MCP만 쓰는 에이전트에 `--tools "kit3d_*"`로 우리 명령만 열어 줄 수 있다. 근거: [Unity CLI 문서](https://docs.unity.com/en-us/unity-cli/replace-mcp-server-unity-cli), 로컬 Unity 플러그인 스킬 문서(integration-advanced) | CLI가 beta이고 beta.14에서 명령 이름이 바뀌었다. Hub가 자동으로 업데이트한다. `assets.py selftest`에 CLI 버전·명령 존재 확인을 넣는다 |
| Blender 헤드리스 Decimate + meshoptimizer 대조 | K1 ① | 공식 기능이고 결정적이다. 실무 사례(Gogol, Warpact)도 이 방식이다. 근거: [매뉴얼](https://docs.blender.org/manual/en/latest/modeling/modifiers/generate/decimate.html), [meshoptimizer](https://github.com/zeux/meshoptimizer) | Tripo 리깅은 Tripo 서버의 원본 작업에 붙으므로 로컬에서 줄인 메시는 리깅으로 되돌릴 수 없다(하위 에이전트 추론, 시험 필요). **리깅 없는 소품부터** 한다. `import bpy` 스크립트를 배포하려면 GPL을 따져야 한다 |
| Claude Code·Codex 공식 플러그인 형식(한 저장소 = 마켓플레이스, `.claude-plugin` + `.codex-plugin` + 공유 `skills/`) | v2 | Unity 공식 플러그인이 이미 이 구조로 두 플랫폼에 배포한다(메인 확인). 근거: [plugins-reference](https://code.claude.com/docs/en/plugins-reference), [Codex plugins](https://learn.chatgpt.com/docs/plugins) | 필드가 빠르게 바뀐다. 플러그인 캐시 경로는 버전마다 바뀌므로 아래 "v2" 항목의 경로 문제가 있다 |
| 동작 공급자 분리(Unity Humanoid 리타깃) | P3 애니메이션 | Tripo `spec: unity`와 Unity Humanoid 리타깃은 모두 공식이다. Mixamo(무료)·Unity AI·Meshy 동작을 Tripo 캐릭터에 쓸 수 있다. 근거: [Tripo rig](https://developers.tripo3d.com/en/docs/animations-rig), [Unity Retargeting](https://docs.unity3d.com/6000.2/Documentation/Manual/Retargeting.html), Gogol 사례 | 유료 공급자를 늘리면 C1 승인·예산 대상도 는다. 공급자별 잔액을 정산하는 규칙이 필요하다(교훈 S2-3) |

### 참고 (설계 아이디어만)

- **시각 확인(C6)**:
  - 짧은 Play에 녹화 프레임 시트를 더한다(GameDevBench, unity-cli-loop `record-video`).
  - 다각도 접촉 시트를 쓴다(CoplayDev `surround`).
  - 시각 자동 판정을 넣는다면 6방향 격자 + 결함 체크리스트 + 우리 라벨로 모델 고르기(3D-DefectBench). 판정 에이전트에게는 맥락 없이 캡처와 레퍼런스만 준다(Godogen).
  - **방향·자세는 VLM에 맡기지 않는다**(VideoGameQA-Bench). 지금의 숫자 검사(정면 줄 세우기, 눈 텍셀 광선)를 유지한다.
  - 비평 뒤 "수정이 적용됐나" 확인 단계를 둔다(LL3M).
- **C4**: wrapper prefab(unity-meshy-studio). 다시 받아도 프로젝트가 붙인 컴포넌트가 유지된다.
- **C7**:
  - 에이전트가 가드 설정을 고치는 것을 막는다(config-guard).
  - 상한은 묻기 → 거부 단계로 한다(spawn-cap).
  - 다른 세션이 Editor를 쓰면 Play를 막는다(editor-lock).
  - Editor.log 시간으로 컴파일 결과가 낡았는지 판별한다(akaashg).
  - hook 입력의 `prompt_id`·`transcript_path`로 요청 단위 집계를 한다(공식 hooks 문서).
- **감량을 생성 입력에서 줄이기**: 단색·무음영 실루엣 키아트, AO 제거(Warpact). 손·얼굴이 있는 캐릭터에는 Smart Low Poly를 쓰지 않는다(Tripo 검토 글).
- **미드폴리 면 수**: Blender 감량 전에 공급자 리토폴로지(Tripo P2·retopo v3.0, Meshy t2.5)와 비교한다.
- **스타일**: 미드폴리는 공용 셰이더 + LUT로 맞춘다(Custom Lighting Toon, UTS3). 텍스처는 "팔레트 분포 맞춤" 모드를 passthrough와 나란히 캡처해 비교한다.
- **규칙 문서(C8)**: Claude-Code-Game-Studios와 3D-Asset-Agent 모두 "절차·하네스가 무거우면 결과가 나빠지거나 느려진다"고 스스로 보고했다. 우리 규칙 0절을 유지할 근거다.

### 무시

- Hunyuan3D·HY-Motion(라이선스에서 한국 제외), TRELLIS.2·Kimodo 로컬 실행(Linux·NVIDIA 필요, 클라우드 GPU를 따로 정할 때까지)
- Unity AI Assistant의 3D 생성(유료, 정적 소품만), Aura·StraySpark·Odin Validator(유료·폐쇄)
- AnkleBreaker(상업 재배포 금지), IvanMurzak(클라우드 기본·인증 없음)
- Stop hook 검토 gate(codex-plugin-cc gate, claude-review-loop, akaashg 턴 끝 검사): 매 턴 비용이 들어 규칙 0·3절과 정면으로 충돌한다
- 남의 hook 플러그인 설치: hook은 사용자 권한으로 셸을 실행한다. 보도된 CVE-2025-59536·CVE-2026-21852(1차 권고문은 미확인). 아이디어만 가져온다

## 5. 3dkit 다음 단계에 주는 영향

**K1(3dkit 코드 후속)**
- ① 감량: Blender 헤드리스 Decimate로 정한다. 단, 리깅 없는 소품부터 한다. 캐릭터는 Tripo `face_limit`·P2·retopo v3.0 + `mesh/uv`를 먼저 비교한다(유료, 승인 필요).
- ③ midpoly 노멀맵 판정: 그대로 필요하다(어느 도구도 대신하지 않음).
- 새 후보:
  - Kit3D `[CliCommand]` 등록.
  - `assets.py selftest`에 Unity CLI 버전·명령 존재 확인 추가.
  - 카탈로그에 공급자 `export_orientation`(기본 +X)을 기록.
  - Tripo `rig` 단계의 모델 버전 명시 여부 확인(`kitlib/tripo.py:328`은 `--spec unity`만 넘김. 042 결과가 어느 rig 버전이었는지 확인 필요).
  - Tripo CLI 0.8.1 → 0.11.0 업그레이드 검토(올리기 전에 오프라인 반례 시험 S2-13).

**v2(하나의 에이전트)**
- 형태: Unity 공식 플러그인 구조를 본으로 한다. 공유 `skills/` + Claude 검토 에이전트 3개 + `hooks/hooks.json` + `tools/`, Codex용 `.codex-plugin`.
- **지금 도구는 플러그인으로 옮기면 그대로는 안 돈다.**
  - `guard.py`·`protect.py`·`session_time.py`가 `Path(__file__).parents[2]`로 프로젝트 루트를 정한다(메인 확인).
  - 플러그인은 캐시 경로에 설치되므로, 루트는 hook 입력의 `cwd`나 `CLAUDE_PROJECT_DIR`로 정한다.
  - UPM 패키지는 플러그인 캐시를 `file:`로 가리키면 안 된다. git URL UPM(`?path=/unity#vX`)이나 복사를 쓴다.
- 승인 지점:
  - 유료 생성 스킬은 사용자 호출만 허용한다(Claude `disable-model-invocation: true`, Codex `allow_implicit_invocation: false`).
  - 그래도 실행되는 경우에 대비해 `PreToolUse`에서 승인 기록이 없는 `assets.py gen`을 `ask`/`deny`로 막는다.
- 검토 수단: Codex 검토를 codex-plugin-cc로 옮기면 guard가 횟수를 세는 방식(`-rNNN.md`)을 함께 바꿔야 한다.

**새 프로젝트 P2 룩데브**
- 셰이더: Shader Graph Custom Lighting Toon 템플릿 + UTS3 기능표로 공용 셰이더 시안을 만든다. 6000.4에서 되는지 확인이 필요하다.
- Tripo 생성 옵션: 공용 셰이더가 조명을 맡으면 delight(Remove Lighting)를 켠다(벤더 주장).
- 모바일 미드폴리 숫자 참고: 몬스터 0.8만~1.6만 삼각형, 텍스처 1024(Gogol 사례).
- 공식 Unity 스킬 `urp-postprocessing`·`shader-graph-create-custom-node`가 이미 설치돼 있다.

**새 프로젝트 P3 애니메이션**
- 순서:
  - ① 무료 Mixamo 1종을 기존 Tripo Humanoid 캐릭터에 리타깃해서 경로를 검증한다.
  - ② Unity AI Text to Motion으로 hit·death를 만든다(약 5 credits씩, 승인 필요).
  - ③ Meshy 동작(피격·사망·콤보)을 시험한다(승인 필요).
- 판정: 기존 C6 Play 검사(이동 방향 = 몸 방향 ±35°)를 쓴다.
- 일관성:
  - 컨셉 단계에서 "같은 스타일의 A-pose 정면 → Tripo `image_to_multiview`"를 쓴다.
  - 텍스처 `style_image`·`texture_seed`를 고정한다.
  - 시각 판정 항목에 "같은 캐릭터가 장면마다 같은가"를 넣는다.

## 6. 메인이 직접 확인한 것

| 주장 | 결과 | 근거 |
|---|---|---|
| Unity가 Editor 안 MCP를 폐기하고 CLI로 대체 | 맞음(원문 문장 있음) | [replace-mcp-server-unity-cli](https://docs.unity.com/en-us/unity-cli/replace-mcp-server-unity-cli) |
| 3dkit이 이미 Unity CLI를 쓰고 `[CliCommand]`는 안 씀 | 맞음 | `3dkit/tools/kitlib/unity.py:16`, `3dkit/unity/Editor` asmdef(Pipeline 참조 없음) |
| Unity 공식 플러그인: 603★, Unity Companion License, hook·agents 폴더 없음 | 맞음 | [GitHub](https://github.com/Unity-Technologies/unity-agent-plugin) |
| CoplayDev `generate_model`: Tripo·Meshy·fal, 예산·승인·중복 방지 없음 | 맞음 | [소스](https://raw.githubusercontent.com/CoplayDev/unity-mcp/main/Server/src/services/tools/generate_model.py), API 15,660★ |
| Godogen: Claude Code·Codex, Tripo, 실행 녹화 판정, 예산 장치 없음 | 맞음. 별도 시각 QA 에이전트는 README에 없고 HN 댓글에만 있음 | [GitHub](https://github.com/htdt/godogen) |
| Tripo CLI: 재전송 안 함, 비TTY 자동 `--yes`, `redo`는 확인 없는 유료 작업 | 맞음(npm 0.11.0 README). 문서 페이지(0.9.0 기준)에는 앞의 두 문장이 없음 | npm registry `tripo-cli` |
| 로컬 Tripo CLI 0.8.1, 프로필은 `tripo-v3.1` 명시 | 맞음 | `output/tools/tripo/`, `3dkit/profiles/*.json` |
| unity-meshy-studio `--confirm-spend`, 배치·사전 승인 없음, wrapper prefab | 맞음 | [GitHub](https://github.com/aluminumBath/unity-meshy-studio) |
| 3D-Asset-Agent "native Claude was still faster and cheaper" | 맞음 | [GitHub](https://github.com/CodeByJN/3D-Asset-Agent) |
| ahujasid/mcp-for-blender 33,130★ MIT, 2026-10-29 | 맞음 | GitHub API |
| UnityBench-Mini3D: 시각 도구 8% 미만, 장면 구성 44.3%, EditMode/PlayMode 시험 | 맞음 | [본문 4.2·4.4·3.3절](https://arxiv.org/html/2610.35980v1) |
| 3D-DefectBench: 6방향 격자, 모델 선택이 주요 변수, 최고 VLM < 사람 | 맞음 | [초록](https://arxiv.org/abs/2607.10826) |
| Claude-Code-Game-Studios: 33.9k★, "traceability, not a better game" | 맞음(자체 보고) | [GitHub](https://github.com/Donchitos/Claude-Code-Game-Studios) |
| Hunyuan3D-2.1 사용 지역에서 한국 제외, 지역 밖 출력물 사용 금지 | 맞음(1(l)·5(c)) | [LICENSE](https://github.com/Tencent-Hunyuan/Hunyuan3D-2.1/blob/main/LICENSE) |
| 3dkit 도구가 `parents[2]`로 루트를 정함 | 맞음 | `3dkit/tools/{guard,protect,session_time}.py` |

## 7. 출처 목록 (모두 2026-11-03 확인)

**공식 문서**
- Unity CLI: https://docs.unity.com/en-us/unity-cli/replace-mcp-server-unity-cli , https://docs.unity.com/en-us/unity-cli/use-unity-cli , https://docs.unity.com/en-us/unity-cli/release-notes , https://docs.unity.com/en-us/ai/unity-plugin/claude-code.md
- Unity: https://docs.unity3d.com/Packages/com.unity.ai.assistant@2.18/manual/index.html , https://unity.com/blog/unity-ai-3d-object-generator , https://docs.unity.com/en-us/ai/credits/credits-about.md , https://docs.unity3d.com/Packages/com.unity.ai.assistant@2.6/manual/Animation/animation-create.html , https://docs.unity3d.com/6000.2/Documentation/Manual/Retargeting.html , https://docs.unity3d.com/6000.4/Documentation/Manual/project-auditor/assets-view-reference.html , https://docs.unity.com/en-us/engine/current/manual/analysis/project-auditor/programming/custom-analyzers , https://docs.unity3d.com/6000.4/Documentation/Manual/DefaultPresetsByFolder.html , https://docs.unity3d.com/Packages/com.unity.build-report-inspector@0.1/manual/index.html , https://docs.unity.com/en-us/engine/current/manual/analysis/graphics-performance-profiling/lod/mesh-lod/mesh-lod-generator , https://docs.unity3d.com/Packages/com.unity.shadergraph@17.4/manual/Shader-Graph-Sample-Custom-Lighting-Templates.html (검색 요약)
- Claude Code: https://code.claude.com/docs/en/plugins-reference , https://code.claude.com/docs/en/plugin-marketplaces , https://code.claude.com/docs/en/hooks , https://code.claude.com/docs/en/skills , https://code.claude.com/docs/en/sub-agents
- Codex: https://learn.chatgpt.com/docs/hooks , https://learn.chatgpt.com/docs/plugins , https://learn.chatgpt.com/docs/build-skills , https://learn.chatgpt.com/docs/agent-configuration/agents-md , https://learn.chatgpt.com/docs/agent-configuration/subagents
- Tripo: https://developers.tripo3d.com/en/docs/cli.md , https://registry.npmjs.org/tripo-cli , https://developers.tripo3d.com/en/docs/models-and-versions , https://developers.tripo3d.com/en/docs/changelog , https://developers.tripo3d.com/en/docs/models-convert , https://developers.tripo3d.com/en/docs/models-texture , https://developers.tripo3d.com/en/docs/animations-rig , https://developers.tripo3d.com/en/docs/animations-retarget , https://developers.tripo3d.com/en/docs/plugins.md , https://developers.tripo3d.com/en/docs/task-lifecycle
- Meshy: https://docs.meshy.ai/api/ai.md , https://docs.meshy.ai/en/api/changelog , https://docs.meshy.ai/api/animation.md , https://docs.meshy.ai/en/api/text-to-motion , https://api.meshy.ai/web/public/animations/resources , https://docs.meshy.ai/unity-plugin/introduction
- Rodin: https://docs.hyper3d.ai/en/api-specification/rodin-gen2-5
- Blender: https://docs.blender.org/manual/en/latest/modeling/modifiers/generate/decimate.html , https://pypi.org/project/bpy/ , https://www.blender.org/lab/mcp-server/

**GitHub**
- Unity 계열: https://github.com/Unity-Technologies/unity-agent-plugin , https://github.com/CoplayDev/unity-mcp , https://raw.githubusercontent.com/CoplayDev/unity-mcp/main/Server/src/services/tools/generate_model.py , https://coplaydev.github.io/unity-mcp/migrations/v10 , https://github.com/IvanMurzak/Unity-MCP , https://github.com/hatayama/unity-cli-loop , https://github.com/CoderGamester/mcp-unity , https://github.com/Unity-Technologies/com.unity.toonshader
- 에셋 파이프라인: https://github.com/htdt/godogen , https://github.com/aluminumBath/unity-meshy-studio , https://github.com/CodeByJN/3D-Asset-Agent , https://github.com/meshy-dev/game-asset-pipeline , https://github.com/meshy-dev/meshy-3d-agent , https://github.com/microsoft/TRELLIS.2 , https://github.com/Tencent-Hunyuan/Hunyuan3D-2.1 , https://github.com/Tencent-Hunyuan/HY-Motion-1.0
- Blender·메시: https://github.com/ahujasid/mcp-for-blender , https://github.com/djeada/blender-mcp-server , https://pypi.org/project/blenderlens-mcp/ , https://github.com/zeux/meshoptimizer , https://gltf-transform.dev/cli , https://github.com/huxingyi/autoremesher , https://github.com/wjakob/instant-meshes , https://github.com/Whinarn/UnityMeshSimplifier
- 검사기·팔레트: https://github.com/fidt17/Validator , https://github.com/Guillemsc/UnityValidator , https://github.com/outfox/paletti , https://gltf-transform.dev/modules/functions/functions/palette , https://github.com/delt06/toon-rp , https://github.com/Zaws77/StableGen
- 하네스: https://github.com/Donchitos/Claude-Code-Game-Studios , https://github.com/karanb192/claude-code-hooks , https://github.com/openai/codex-plugin-cc , https://github.com/obra/superpowers , https://github.com/anthropics/claude-plugins-official , https://github.com/ccusage/ccusage , https://github.com/akaashg/claude-code-unity-kit , https://github.com/churuiheng/Unity-Workflow-Plugin , https://github.com/hamelsmu/claude-review-loop , https://github.com/nowsprinting/claude-code-settings-for-unity (archived)
- 애니메이션: https://github.com/VAST-AI-Research/UniRig , https://github.com/nv-tlabs/kimodo , https://github.com/Seed3D/Puppeteer

**논문**
- https://arxiv.org/abs/2610.35980 (UnityBench-Mini3D), https://arxiv.org/abs/2602.11103 (GameDevBench), https://arxiv.org/abs/2607.10826 (3D-DefectBench), https://arxiv.org/abs/2505.15952 (VideoGameQA-Bench), https://arxiv.org/abs/2508.08228 (LL3M), https://arxiv.org/abs/2605.07442 (GameGen-Verifier), https://arxiv.org/abs/2609.27585 (Unity Insight), https://arxiv.org/abs/2601.11109 (VIGA), https://arxiv.org/abs/2604.23629 (생산용 3D 서베이), https://arxiv.org/abs/2504.01786 (BlenderGym, 검색 요약), https://arxiv.org/abs/2412.18605 (Orient Anything, 검색 요약), https://arxiv.org/abs/2509.12815 (Hunyuan3D Studio), https://arxiv.org/pdf/2411.05738 (StdGEN)

**사례·후기**
- https://news.ycombinator.com/item?id=47400868 (Godogen HN), https://playwarpact.com/blog/lowpoly-hybrid/ , https://dev.to/haunt_link/devlog-2-from-grey-clay-to-nightmare-how-the-monsters-of-my-gogol-ar-horror-game-are-made-5646 , https://dev.to/titusbrett/tripo-ai-review-i-ran-the-free-tier-through-a-unity-asset-pipeline-and-heres-what-survived-5fan , https://note.com/frontsoftworks/n/na19ed0812892?hl=en , https://fragwyz.substack.com/p/three-years-of-ai-on-steam , https://capitalandcompute.net/md/do-ai-games-sell-on-steam.md (원문 game-oracle.com은 429), https://indieforgames.com/steam-ai-art-backlash/
- 열지 못함·검색 요약만: https://www.tryaura.dev/documentation/unity-editor-agent , https://www.strayspark.studio/blog/best-unity-mcp-server-2026 (판매자 글), https://www.theregister.com/2026/02/26/clade_code_cves/ (보안 보도), Polycount·Medium·PC Gamer 글(403·잘림)

## 8. 시간·토큰

| 누가 | 시간 | 도구 호출 | 토큰 |
|---|---|---|---|
| 하위 A(Unity 에이전트) | 9.6분 | 72 | 15.7만 |
| 하위 B+I(AI 3D 생성, 리깅·애니메이션) | 16.6분 | 106 | 19.9만 |
| 하위 C+D+E(Blender, 검사기, 팔레트) | 11.6분 | 87 | 15.4만 |
| 하위 F(하네스·hook) | 8.5분 | 70 | 18.1만 |
| 하위 G+H(논문, 사례) | 11.7분 | 89 | 18.2만 |
| **하위 합계** | 병렬, 벽시계 약 17분 | 424 | **87.3만** |
| 메인(이 요청 "r1만 해줘", 16:07~) | 벽시계 24.3분, 활동 8.9분(대부분 하위 에이전트 대기) | 29 | 출력 5.9만, 캐시 읽기 370만, 맥락 끝 25.3만 |

메인 수치는 `Tools/Harness/session_time.py --markdown`로 16:31에 집계했다. 문서를 마무리하는 몇 분은 들어가지 않았다. 하위 에이전트 수치는 각 완료 알림의 값이다. `session_time`은 백그라운드 하위 에이전트 토큰을 0으로 센다(이 요청의 "하위 에이전트" 칸이 `-`). 도구 개선 후보다.

- 개선 후보: 영역당 "후보 5개 이상 + 직접 열기" 기준 때문에 하위 에이전트가 각 15~20만 토큰을 썼다. 결정에 쓰인 것은 상위 10~15개 행이다. 다음 조사에서는 영역을 3개로 묶고, 영역당 "결정에 영향 줄 후보 3개를 깊게, 나머지는 한 줄"로 줄이면 토큰을 절반쯤 줄일 수 있다(추정).
- 인증 없는 GitHub API(시간당 60회)를 5개 에이전트가 나눠 써서 한도에 거의 닿았다(약 56회). 별 수 확인은 페이지 열기로 대신할 수 있었다.
