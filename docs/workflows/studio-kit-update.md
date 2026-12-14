# studio-kit 갱신

1. 원본 저장소의 기본 브랜치와 로컬 커밋을 비교한다. 원본 쪽 `plugins/studio-kit/skills/base-setup/scripts/project-doctor.py`를 프로젝트 루트에서 `--root . --host codex --summary`로 실행한다. 프로젝트에 복사된 doctor만으로는 원본 변경을 알 수 없다.
2. `.ai/studio-kit/install-state.json`에서 사용 중인 팩을 확인하고, 기존 설정으로 `harness-apply --dry-run`을 먼저 돌린다. settings 조각은 일반 파일과 달리 자동으로 합쳐진다. 기존 가드와 겹치는 3D 훅이 추가되지 않도록 임시 사본에서 차이를 확인한다.
3. 원본과 프로젝트 양쪽에서 고친 파일은 내용을 비교해 병합한다. 이 프로젝트의 기본 화면비 한 개와 `--all-sizes`, 실행 중인 Play 보호, 임시 저장 폴더, 비동기 EditMode 결과 합산과 재연결 대기를 유지한다. 설치 기록의 `conflict`는 양쪽에서 바뀌었다는 뜻이다. 병합 내용을 기록하고 기준 해시를 임의로 바꾸지 않는다.
4. 모의 Unity 응답을 바꿨으면 먼저 경로 하나에서 저장 폴더 설정과 해제까지 확인한다. 콘솔 오류 재조회는 0건과 응답 실패를 따로 시험한다. 통과한 다른 도구의 모의 시험은 해당 도구와 공통 입력이 그대로면 반복하지 않는다.

[0.38.0 적용 기록](../reviews/studio-kit-038.md)
