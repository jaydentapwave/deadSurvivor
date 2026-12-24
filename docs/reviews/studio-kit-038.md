# studio-kit 0.38.0 적용 기록

2026-12-14 KST. 프로젝트 기준 커밋 `051b3656`. studio-kit 원본 main과 로컬 원본의 HEAD가 모두 `0fa7ddef910905d0ece93aa317ea5c1c0fbf00f9`였다. 설치 기록 SHA-256은 `1cdd247c21d5d187c92a03e1b5de931cd9f8eb1b1ece75d8a5119c0ae3cd9df9`다.

기존 base, unity, art, 2d-art, 3d-art의 0.34.0 설치를 0.38.0과 비교하고 적용했다. 2D·3D 도구와 패키지 내용은 같았다. 과거 scratchpad 기록, 모델·에이전트 설정과 기존 훅은 유지했다. 3D 중복 훅 조각은 적용하지 않아 `fragment-review`로 남는다. 새 선택 팩 sound는 설치 범위에서 제외했다.

**병합** — `Tools/playable.py`, `Tools/run_tests.py`, `.ai/rules/playable-check.md`는 양쪽에서 바뀌어 설치기가 계속 `conflict`로 표시한다. 가상 입력, 콘솔 재확인, 실패 원인 출력을 합치고, [갱신 절차](../workflows/studio-kit-update.md)의 프로젝트 동작을 유지했다. 게임 코드와 기존 판정 경로는 변경하지 않았다.

## 확인 결과

- PASS — 원본 doctor의 stale 3팩이 0팩이 됐다. 프로젝트 doctor의 Codex·Claude 점검은 configured다. 활성 팩 152개 항목의 current_sha256과 실제 파일 비교, git diff --check, 판정 경로 11개 형식 검사 통과.
- PASS — playable, run_tests, input_probe 자체 시험과 리뷰 도구 자체 시험 37/37. 모의 Unity 시험은 editor_ready 31건, input_probe 6건, playable 48건 통과. 원본 시험 사본에 저장 폴더 응답, 프로젝트 화면비 옵션과 Play 보호 기대값을 반영했다. 로그는 프로젝트의 `output/verification/studio-kit-038/`에 있다.
- FAIL → 수정 후 PASS — 첫 모의 시험 84건 중 35건은 모의 저장 폴더 변수가 상태 파일 경로를 덮어써 실패했다. 시험 사본에서 변수를 분리하고 playable만 재실행했다. Codex 독립 검토에서 콘솔 오류 재조회 실패가 기존 오류를 지울 수 있음을 찾았다. 재조회 불가 시 실패하도록 수정하고 양수 → 0과 양수 → 응답 없음 양쪽을 확인했다. 잘못된 마우스 버튼 형식과 실행 중 Play 안내도 수정했다. 독립 검토는 같은 계열 1회이며 Opus 검토는 실행하지 않았다.
- NOT_RUN — 실제 Unity 컴파일·EditMode·Play·기기 입력. 이번 범위는 도구 갱신이며 0.38.0의 device 단계를 게임 경로에 추가하지 않았다.

## 시간과 회고

첫 시각 확인 17시 58분 56초부터 18시 04분 10초까지 검증 약 5분 14초. 원본·설치 비교 약 1분, 사본 적용과 병합 약 2분, 검토·시험·수정 약 2분 14초. 기록 정리 약 37초를 포함해 18시 04분 47초까지 총 5분 51초를 관측했다. 모의 시험은 1차 34.9초, 재시험 78.8초로 검토와 겹친다. Claude 사용 없음. 이 Codex 세션과 하위 검토의 토큰 수는 Claude 세션 로그 기반 집계 도구로 측정할 수 없었다.

워크플로우 갱신 후보인 모의 응답 한 건 선확인, 재조회 결과 구분, 무관한 시험 재실행 생략을 갱신 절차에 반영했다. 다음 비교에서는 긴 파일 출력 대신 변경된 함수와 설치 후보만 먼저 확인한다.
