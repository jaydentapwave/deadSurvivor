# studio-kit 0.39.0 적용 기록

2026-12-17 KST. 프로젝트 기준 커밋 `dce1189e`. GitHub 원본 main과 로컬 studio-kit HEAD는 모두 `55bc77ce0c8623c9ff970f7e8550d0e5d2b6d084`였다. 설치 기록 SHA-256은 `b4a33b1fa646d8ba752e387006ebd38bac0205682256f347f202ff2dbb2b66f7`이다.

0.38.0 이후 바뀐 디렉터 스킬 5개는 이미 최신 원본을 가리켰다. 플레이 후 수정 내역을 다음 단계와 대기열에 전달하는 기능이 추가됐다. 선택 사항인 `.director/polish.yaml`은 만들지 않았다. 기존 base, unity, art, 2d-art, 3d-art를 사본에서 미리 보고 적용해 설치 기록만 갱신했다. 이전 scratchpad, 중복 3D 훅 제외 설정, 기존 작업 중인 애니메이션 규칙과 아트 지침은 유지했다.

## 검증

- PASS — 활성 팩 7개 설치 단위, 152개 항목의 실제 파일과 기록이 일치했다. 배포 후보와 기준 해시는 모두 이전과 같다. 134개는 배포본과 일치하고 기존 conflict 9개, untracked 4개, fragment-review 3개를 유지한다. project-modified 2개 중 애니메이션 규칙 1개는 기존 작업을 이번에 감지했다. 새 conflict와 update-available은 0개다.
- PASS — 원본과 프로젝트의 Codex doctor, 프로젝트의 Claude doctor가 configured로 판정했다. 수정 내역 대조 6건, 인계 검사 1건, 대기열 3건, 재개 1건과 리뷰 도구 자체 시험 37건을 통과했다. 근거는 프로젝트의 `output/verification/studio-kit-039/`에 있다.
- PASS — 변경 문서 링크와 `git diff --check`. FAIL — `python3 Tools/Verify/run.py local`의 전체 문서 검사에서 기존 README 외부 링크와 보관 문서 경로 등 오류 217건이 나왔다. 변경한 두 문서의 오류는 0건이다. 데이터, 참조, 맵 기초 검사와 소스 안정성은 PASS다. 근거는 `output/verification/20261217-123019-83c57e74/summary.json`이다.
- NOT_RUN — Unity 컴파일·Play와 이전 버전의 모의 Unity 시험. 게임 파일과 Unity 도구는 바뀌지 않았다.

## 시간과 회고

12시 27분 48초부터 12시 28분 25초까지 원본·설치 확인 37초, 12시 29분까지 사본 비교와 첫 시험 약 35초, 12시 29분 51초까지 적용·검증 약 51초. 검증까지 관측한 시간은 약 2분 3초다. Claude와 하위 에이전트는 사용하지 않았다. Claude 세션을 기준으로 하는 집계 도구로는 이번 Codex 토큰을 측정할 수 없었다.

12시 30분 25초까지 문서 정리와 로컬 검사 약 34초를 포함해 총 2분 37초를 관측했다. 갱신 전에도 doctor가 configured였다. 팩 파일이 같은 릴리스에서는 이 출력만으로 버전 차이를 알 수 없다. 원본과 스킬 경로를 대조하고 변경된 기능만 시험하는 방식을 [갱신 절차](../workflows/studio-kit-update.md)에 반영했다.
