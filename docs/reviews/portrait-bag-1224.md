# 전투 초상화에서 대원별 배낭 확인

2026-12-24 KST · 기준 a9de96fa · Unity 6000.4.3f1 검증 사본 · [변경 파일 지문](../../output/verification/portrait-bag-1224/fingerprints) · [화면](../../output/verification/portrait-bag-1224/portrait-bag.png)

전투 하단 초상화로 대원의 실제 장착 배낭을 연다. 공용 대기 아이템과 전투 중 편집은 제외했다. 배낭 버전이 바뀌면 장비 위치, 회전, 등급색을 갱신한다. 전투를 떠나면 닫힌다. 기존 씬과 저장 구조는 그대로다.

## 확인

- PASS · [컴파일](../../output/verification/portrait-bag-1224/title-compile.json) 오류 0건. 기존 경고 115건 중 이번 파일 0건. [관련 EditMode](../../output/verification/portrait-bag-1224/final-SkillButtonPresenterTests.log) 11/11. 제목 수정 뒤 [해당 4건](../../output/verification/portrait-bag-1224/title-PortraitInspectsLiveEquipmentWithoutPausing.log) 4/4. 자동·반자동과 기존 직업·자유 편성 조합에서 회전 장검, 등급, 장비 제거 갱신, 사망 대원 조회와 선택 유지, 닫기, 전투 이탈을 검사했다.
- PASS · [자동 입력](../../output/verification/portrait-bag-1224/auto-play.log)에서 브루노의 검, 레나의 활, 미라의 지팡이가 각각 실제 점유 칸에 나왔다. 명령 선택은 -1이고 전투 시간은 16.17초에서 25.93초로 늘었다. 같은 초상화와 ×로 닫혔다. 제목 수정 후 [반자동 입력](../../output/verification/portrait-bag-1224/title-play.log)에서는 선택이 -1에서 0으로 바뀌며 ‘브루노 배낭’이 열렸다. 1920×1080에서 오른쪽 21px, 아래 18px 여백으로 372×438px 패널이 카드와 겹치지 않았다.
- FAIL → PASS · [마감 검토](../../output/verification/portrait-bag-1224/initial/validator-client.json)에서 제목의 한국어 직접 결합을 발견했다. 뷰에 문구 조합을 맡긴 것이 원인이다. 기존 표에 portraitInventory.title 한 줄만 추가하고 프레젠터에서 완성한 문구를 전달해 [수정 검토](../../output/verification/portrait-bag-1224/validator-client.json)를 통과했다. 쓰러진 초상화의 회색 표시는 유지했다.
- FAIL · [에디터 로그](../../output/verification/portrait-bag-1224/editor.log)의 무오류 조건. 두 Play에서 UnityEditor.Search.SearchDatabase.EnumerateAll 인덱스 예외가 한 건씩 발생했다. 게임 코드가 들어간 예외는 없었다. 임시 저장과 입력을 해제하고 사본을 정상 종료해 제거했다.
- NOT_RUN · 다른 화면비, 전체 테스트, 처음부터 끝까지 플레이, 본편 별도 실기 확인. [2D 확인 범위](../workflows/2D-확인-범위.md)를 따랐다.

## 시간과 개선

19시 26분~19시 34분 약 8분. 준비·구현 3분, 컴파일·선별 테스트와 자동 입력 3분, 제목 수정·반자동 확인·정리 2분. 검토는 병행했다. Claude 출력 6,382 + 1,353토큰, 캐시 읽기 868,011 + 92,247토큰. session_time.py --markdown의 최근 세션은 다른 시각이라 제외했다. Codex 본 세션과 구현 세션 토큰은 집계 불가. 워크플로우 갱신 후보인 제목 서식 키와 기존 클릭 검사 결합, 수정 검토 범위 축소를 2D 확인 범위에 반영했다. 별도 문구 검사를 추가하지 않는다.

## 커밋 분리 확인

19시 35분~19시 36분 KST. 위 Unity 실행은 자유 편성 작업이 포함된 작업 폴더 기준이다. 기준 커밋에는 LabRuleSet이 없어 초상화 테스트가 미커밋 기능에 의존하는 점을 발견했다. 기존 LabProfile.Switch 호출로 자동·반자동 두 사례를 커밋하고 자유 편성 두 사례를 더하는 변경은 작업 폴더에 보존했다. 별도 인덱스에서 커밋 대상만 추출해 Unity Roslyn으로 Game 286개, Game.Tests.EditMode 138개 소스 컴파일 PASS. 문구 표의 제목 키 한 건과 JSON 형식, git diff --check PASS. 분리 후 Unity 재실행은 NOT_RUN.
