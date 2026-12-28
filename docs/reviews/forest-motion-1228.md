# 숲길 대원 네 명의 모션 검증

2026-12-28 KST · 시작 커밋 a56e83d3와 미커밋 작업 트리. [구현 범위](../art/direction/forest-motion-1228/README.md) · [소스와 전신 시트 지문](../../output/verification/forest-motion-1228/source.sha256)의 SHA-256은 `c4e6d3a45bc614092a1f20d6ee9a7e31805af77ae396ceaed79dc8389bafb536`이다. 같은 프로젝트의 별도 장비·저장 작업은 지문에서 제외했다.

**범위**　기존 전투의 표시 수정이다. 1-1 출전 네 명 모두 적용했다. 예비 솔과 적, 다른 스테이지·게임 규칙·저장은 대상 밖이다. 프로젝트 준비 확인 후 [2D 확인 범위](../workflows/2D-확인-범위.md)를 따랐다. 현행 FP1과 본편에 연결한 전신을 사용했다. 전체 기준서의 승인 지문은 작업 시작 전부터 MISMATCH여서 studio-kit의 신규 아트 승인 경로는 BLOCKED다. 전체 승인 기록을 바꾸지 않았다. 이번 동작은 확인용 첫 적용이다.

|판정|근거|
|---|---|
|PASS|[Unity 컴파일](../../output/verification/forest-motion-1228/compile.json). 첫 시도의 WorldPresenter 지역 변수 이름 충돌을 forestMotion으로 수정했다. 셰이더 오류 0건.|
|PASS|[EditMode 13건](../../output/verification/forest-motion-1228/tests.log). 네 대원의 양방향 표시, 걷기 한 주기, 피격 정지, 두 공격 속도, 타격 이벤트, 무릎 꿇기와 복귀, 재초기화, 기존 외형 회귀 검사.|
|PASS|[6단계 경로](../../Tools/playable/forest-cast.json)로 임시 원정, 네 명의 시트 표시, 타격 렌더 기록, 이동 입력 뒤 보행 행을 확인했다. [첫 실행](../../output/verification/forest-motion-1228/play/report.json)은 6/6이지만 종료 시 에디터 DefaultScenario에서 [Stopping 상태 오류](../../output/verification/forest-motion-1228/errors.json)가 한 건 발생했다. 별도 테스트와 시간이 겹쳤다. 원인은 확정하지 않았다. [재실행](../../output/verification/forest-motion-1228/repeat/report.json) 6/6, 24초, [종료 후 오류 0·경고 5](../../output/verification/forest-motion-1228/after-repeat.json).|
|PASS|[미리보기](../../output/verification/forest-motion-1228/preview.log)에서 동작 6개, 타격, 한 장 이동, 반전, 속도, 390px 너비를 확인했다. sheet.py grid --candidates로 [비교 시트](../art/direction/forest-motion-1228/review.png)를 출력했다.|
|PASS|Play 후 짐꾼의 마지막 두 칸에서만 무릎이 기준선 아래 1픽셀까지 내려가는 것을 발견했다. 무릎과 발목의 끝 위치를 조정하고 [모든 칸 재검사](../../output/verification/forest-motion-1228/verify-final.log), [최종 임포트](../../output/verification/forest-motion-1228/import.log), HTML 재생을 확인했다. 크기 96×88, 발 (48, 6), 128칸 모두 연결된 단일 실루엣, 불투명 또는 투명, 40색 이내다. 마지막 픽셀 수정 뒤 전체 Play는 반복하지 않았다.|
|NOT_RUN|개별 identity 판정과 독립 미술 검토, 모바일 실기 성능과 다른 화면비, 전체 원정과 전체 테스트. 손의 구별과 자연스러움은 사용자 판독 대상이다.|

## 회고

초기 자세에서 짐과 몸의 연결, 부츠에 딸려 온 옷 픽셀을 손봤다. 이후 1픽셀 차이는 전투 캡처만으로 찾기 어려웠다. 워크플로우 갱신 후보인 전신 연결·전 칸 발 위치 확인과 기존 출전 경로의 보행 확인을 [숲길 절차](../workflows/forest-pixel.md)에 반영했다. 별도 걷기 Play는 생략한다.

12시 28분 36초~12시 30분 27초 기준·좌표 확인, ~12시 33분 19초 전신 포즈 제작과 수정, ~12시 35분 36초 Unity 연결·컴파일·EditMode, ~12시 38분 36초 전투와 HTML 재생·종료 오류 재확인, ~12시 40분 01초 기준선 보정과 시트 재임포트, 이후 문서·지문 확인. session_time.py --markdown에서 이 요청을 찾지 못해 Codex 토큰은 미집계다. 하위 에이전트·Claude 호출은 없었다.

12시 40분 55초 마감. 총 12분 19초. 문서 링크와 소스 지문을 확인했다.

## 팔 겹침 재분석

2026-12-28 KST 12시 42분 01초부터 약 2분 30초. 첫 50초는 재생·생성 코드 확인, 다음 70초는 픽셀 추적과 시트 대조, 나머지는 판독과 기록에 썼다. session_time.py --markdown에 해당 요청이 없어 Codex 토큰은 미집계다. Claude와 별도 에이전트 호출 없음. actions.js SHA256 `36955e541ebe3ea786c8a55632fd70a05c9a57d4a666cde2415194447981c394`.

- PASS. [추적 코드](../../output/verification/forest-motion-1228/arm-audit/audit.cjs)로 부위별 그리기 순서를 기록한 128칸과 실제 시트의 RGBA가 일치했다. [측정값](../../output/verification/forest-motion-1228/arm-audit/report.json)
- FAIL. [비교표](../../output/verification/forest-motion-1228/arm-audit/comparison.png)에서 대기와 공격 시작의 어깨선과 소매 음영이 끊긴다. 19→20에서 짐꾼과 전령의 가까운 손이 가로로 36픽셀 이동하며 20에서 전령의 먼 팔은 전부 가려진다. 기존 연결성 검사로는 연결된 부위 안에서 형태가 바뀌는 문제를 놓쳤다.
- NOT_RUN. 분석만 진행해 게임 코드와 원본 시트 변경, Unity 재실행은 하지 않았다. 워크플로우 갱신 후보인 네 자세 비교와 겹침 추적, 중복 Play 생략을 [숲길 절차](../workflows/forest-pixel.md)에 반영했다.
