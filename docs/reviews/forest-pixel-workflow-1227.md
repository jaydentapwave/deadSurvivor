# FP1 제작 기준과 인계 확인

2026-12-27 KST · 시작 HEAD b55984ae · [기준](../art/아트-기준서.md#fp1) · [워크플로우](../workflows/forest-pixel.md) · [양식](../templates/forest-pixel.md) · [지문 목록](../art/wardrobe-1227/forestpixel/baseline/SHA256)

사용자가 Unity에서 본 독립 시안의 방향을 선택했다. 기존 r2와 1-1은 유지한다. 개울 돌다리는 작업지의 작성 예시다. 프로젝트의 README와 현재 상태에 다음 작업의 진입점을 추가했다. 이전 [개발 기록](../art/wardrobe-1227/아트-개발기록.md)과 렌더 로그는 보존했다.

## 이번 확인

- PASS · 22시 44~49분. project-doctor design.write configured. art-spec check_refs.py 인용 32개, 문제 0개. roster의 SHA256은 manifest와 일치했다. 비표준 ID는 명시된 문자열만 검사한다는 도구 안내가 남아 있다.
- PASS · 22시 48~49분. 브라우저에서 [단일 파일](../../output/direction/wardrobe-1227/forestpixel/guide.html)의 10개 탭이 모두 1920×1080으로 표시됐다. 정면 2인 접지점 3개와 4인 5개, 비교선 16→17%, 닫기와 복귀를 확인했다. [비교 화면 확인](../../output/direction/wardrobe-1227/forestpixel/guideTest.jpg)
- NOT_RUN · 운영체제 파일 선택과 다운로드 저장 동작, Unity 재실행·게임 테스트·실기기 성능, 외부 생성·독립 리뷰. 문서와 로컬 비교 도구 작업이며 실제 전투와 제작용 아트 승인은 이번 판정 밖이다. 이전 Play 수치는 당시 기록이다.

## 워크플로우 갱신 후보와 반영

- 반영 · 원본이 덮어쓸 수 있는 출력 경로에만 있었다. 기준 사진과 지문을 고정하고 생성 경로 분리 절차를 2~3절에 넣었다. 문서 확인용 영상 재생성은 생략한다.
- 반영 · 원화 발끝을 Unity 접점으로 쓰거나 4인 사선을 정면으로 읽을 여지가 있었다. FP1에서 좌표 출처를 분리하고 4인 정면을 따로 보관했다.
- 반영 · 최초 출처 검사 FAIL, roster가 README에만 있어 관찰 문서 검색에서 빠졌다. [원본 관찰](../art/reference/hd-pixel-1227/대원-관찰.md)과 연결한 뒤 같은 검사 PASS. 작업지에는 입력 순서와 원본 지문을 넣었다.
- 반영 · 비교선 50%에서는 왼쪽 대형의 차이를 가렸다. 예시 시작만 16%로 조정했다. 사용자 파일은 50%에서 시작한다. 시점·대형 변경이 없으면 정면 한 장을 재사용한다.

## 근거와 소요

22시 50분 PASS · 바뀐 문단과 새 문서의 경로·앵커 83건, 사진 10장의 원본·보관본·내장본 바이트 일치, 내장 Markdown 세 본문 일치, 지문 59개, git diff --check. 지문 목록은 선택한 재현 입력의 식별용이다. 모든 도구와 프로젝트 전체를 복구하는 백업은 아니다.

|대상|SHA256|
|---|---|
|baseline/SHA256|e0c27292cc22d2a41d2ed8bcc5a53a23a547a2eab3935eecd50181c1687bd13b|
|아트 기준서|16e4f5218f123638419a58f23134299b5ea3e91c42ab6ea67e70b7ed74443823|
|제작 순서|92eb573e6f04642687cdb98389c60f82016eeb778b427a7ebd6fd7b188b0cda1|
|작업지|8e505032e7d555475aac0356c8edee4022f5c30618286fda75e634ea13d260ef|
|guide.html 원본|3403428f46ac1ffe417a3a71e1d8ce26e9183d62da95de72f6b414a63dc039ce|
|pack_guide.py|464b98f8498514e8657de80dbedd536cb49cad76a8a951732c45921c9b669b7f|
|guide.html 단일 파일|d4df5a6518224d28237fd9013265a387688cf88661ad96cf10ef5c01b90cca22|

약 9분 30초. 22시 40분 54초~42분 53초 입력 조사·보관과 FP1, ~45분 09초 출처 검증·연결, ~46분 45초 절차와 양식, ~48분 25초 비교 페이지와 묶음, ~50분 25초 조작·수정·검증 기록. Tools/Harness/session_time.py --markdown에서 10시 42분의 다른 기록만 나와 이번 Codex 토큰은 미집계다. Claude와 하위 에이전트 호출은 없었다. 다음에는 기준 화면과 지문 목록부터 재사용해 긴 이력 재조사를 줄인다.
