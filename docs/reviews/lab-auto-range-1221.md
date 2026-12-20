# 시험판 1-1 자동 전투 탐지 거리

2026-12-21 KST · b0ed8f28 기준 · [lab_rules.json](../../Assets/Game/03.Resources/Resources/Data/Lab/lab_rules.json)

Unity 검증 당시 작업 폴더에는 별도 작업인 웨이브 조정이 포함돼 있었다. 커밋에는 탐지 거리 한 항목만 반영했다.

| 설정 파일 | SHA-256 |
|---|---|
| Unity 검증 시점 | `0a62d0ccb4b4e0608e5bc96061b9a84868317429ec0b898b37d0e71b841d9823` |
| 커밋 시점 | `00868042ba96da6b6735597b7cb488e1b28cdb3b334bb084852a60c135382a34` |

- L0 수치 조정. 구역 중심에서 좌우 4.5m를 6m로 확대했다. 해당 값만 원래대로 치환한 내용의 지문이 수정 전과 일치한다. 기존 웨이브 설정과 탐지 주기, 공격 사거리, 판정식은 그대로다.
- PASS 01:42:53 컴파일 및 AutoBattleRuleTests 6/6. 경계에 적의 몸이 걸릴 때와 완전히 들어왔을 때의 명령을 확인했다. check_data.py 및 git diff --check 통과.
- PASS 01:44:35부터 33.5초간 임시 저장으로 첫 교전·명령선 차단·무기 스킬 입력까지 5단계. 1920×1080 화면 1장 확인. 01:45:24 콘솔 오류 0, 경고 8. 근거는 프로젝트 안의 `output/auto-range-1221/play/report.json`과 `03-Auto-field-1920x1080.png`다. 전체 경로는 PARTIAL(종료 코드 3), 나머지 98단계와 구역별 시간 재측정은 NOT_RUN.
- 01:41:16~01:45:35 약 4분 19초. 원본 확인과 변경 약 45초, 편집기 연결·테스트 약 65초, 캡처 경로 준비와 실행·정리 약 149초. session_time.py는 이전 세션만 표시해 이번 Codex 토큰은 미집계. 하위 에이전트 없음.
- 임시 경로에서 입구 캡처를 빼면서 per_size를 남겨 첫 형식 검사에서 거부됐다. 동일 조건을 기본 크기 검사로 옮겨 재검사했다. 워크플로우 갱신 후보는 기존 playable.py의 형식 검사로 처리하므로 추가하지 않았다. Unity 지침은 unity-cli.md, unity-pipeline.md, common-workflows.md, integration-advanced.md, build-run-test.md를 참고했다.
