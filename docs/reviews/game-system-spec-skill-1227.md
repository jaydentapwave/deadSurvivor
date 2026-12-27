# 시스템 기획서 스킬 연결 확인

2026-12-27 KST · 게임 기준 d17095fb · 개인 studio-kit 기준 55bc77c, 로컬 편집본 0.40.0

[프로젝트 스킬](../../.agents/skills/game-system-spec/SKILL.md)과 [프로젝트별 적용 지침](../workflows/game-spec-ppt.md)을 분리했다. 게임 자료와 검증 기록은 프로젝트 안에 두고 개인 studio-kit에 가상 사례를 사용했다. 전역 설정과 원격 저장소를 변경하지 않았다.

| 범위 | 결과 | 근거 |
|---|---|---|
| 스킬 구조와 자료 | PASS | 양쪽 quick_validate.py, 내부 링크 대조. SKILL.md SHA-256 앞 16자 56d693dd0f2c0920 |
| [예시 PPT](../../.agents/skills/game-system-spec/assets/system-spec.pptx) | PASS | 패키지·배치 검사와 LibreOffice로 5장 렌더링 후 판독. 보상 2개와 3개의 경계값 판정 및 표 일치. 압축 내부 경로와 외부 참조 확인. SHA-256 앞 16자 43d6bf133f175685 |
| 적용 경로 | PASS | 프로젝트와 시험 설치본 파일 일치. 기존 두 호스트와 시험 설치의 game-spec, feature-design 양쪽에서 형제 경로가 실제 스킬을 가리킨다. |
| 기획 단계 | PASS | 양쪽 호스트의 project-doctor에서 design.write와 game.spec 설정 확인. 변경 전후 YAML 비교로 해당 두 단계의 rules만 바뀌고 playbooks와 gates가 유지됨을 확인했다. SHA-256 앞 16자 6c2f0936fdc40d9a |
| 실제 새 대화의 모델 자동 선택, PowerPoint 직접 편집, Unity 동작 | NOT_RUN | 로컬 설치와 경로, 예시 문서 확인 범위. 게임 코드는 변경하지 않았다. |

검사 자료는 프로젝트의 output/verification/system-spec-skill-1227에 있다. 작업 중 기본 Python에서 yaml을 찾지 못해 프로젝트가 제공하는 라이브러리를 명령별로 지정했다. 갱신 후보인 형제 경로와 사본 관리 방법은 프로젝트 적용 지침에 반영했다. 전역 재설치로 확인하는 방식은 생략했다.

## 킷 검사와 시간

- PASS · 개인 studio-kit의 `scripts/validate.py`가 새 스킬, 기획서 검사 14건과 플러그인 검증을 포함해 `all checks passed`로 종료했다. 위 폴더의 studio-kit.log에서 완료 문구와 실패 0건을 재확인했다. 실행 직후 결과 출력용 셸에서 zsh 읽기 전용 변수인 status에 값을 할당하려 해 명령 전체의 상태값은 1이었다. 검사 로그로 판정하고 설정 변경 없이 확인했다.
- NOT_RUN · 기본 Python에 numpy와 Pillow가 없어 검사기가 건너뛴 3D, 2D, 2D Aether, 2.5D 아트 관련 시험 4개. 기획 스킬과 아트 도구 간 의존성은 없다.
- 15시 18분 25초~15시 26분 40초 KST, 약 8분 15초. 시작 검사와 구조 확인 1분 40초, 공통 스킬·템플릿 작성 및 연결 2분 35초, 킷 검사와 프로젝트 연동 확인 및 기록 4분. 킷 전체 검사가 가장 길어 설치와 경로 대조를 동시에 진행했다. session_time.py --markdown은 오전의 다른 세션을 집계해 이번 Codex 토큰 수는 확인할 수 없었다. 하위 에이전트 없음.
