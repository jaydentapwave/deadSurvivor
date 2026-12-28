# 숲길 패시브 선택 16종 · Unity 적용

2026-12-28 KST · [게임 캡처와 도감](../features/forest-ui-1228/passive/index.html#game) · [확인 기록](../../output/verification/forest-passive-live-1228/) · [HTML 원본](forest-passive-set-1228.md)

시작 8f21be31, 확인 시점 5334d836 미커밋 작업본. 별도 세션의 숲길 배경 커밋은 그대로 뒀다. UI와 현지화 파일에서 앞서 바뀐 부분을 유지했다. 소스와 이미지 지문은 sources.sha256에 있다.

승인 시안의 도트 그림과 틀을 패시브 ID로 연결했다. 게임에 있는 LINE Seed KR 글꼴을 쓰며 리본 아래에 그림이 놓인다. 수치는 현재 단계와 배울 단계의 값을 쓴다. 묵직한 일격은 느린 무기 수치도 함께 보여 준다. 폭발 강화의 연계 무기는 폭발 활성화 여부에 따라 달라지므로 제안에 기록된 실제 장비를 사용한다. 추첨·저장·전투 계산은 유지했다. 도감과 과거 그림 비교는 HTML에서만 가능하다.

- PASS · Unity 6000.4.3f1 컴파일 오류 0건, CS0618 경고 111건. 최종 에디터 콘솔 오류 0건, 경고 5건. final-compile.log, console.json. 같은 기기의 다른 에디터와 로그를 구분하기 위해 프로젝트 경로를 지정했다.
- PASS · EditMode PassiveCardTests 2/2, ClasslessChoiceTests 5/5. 그림·틀 로드와 16종 세 단계 표시값, 묵직한 일격 추가 배율, 기존 제안 및 예약 관련 규칙. 테스트별 로그 참조.
- PASS · 임시 저장 1920×1080 Play 4/4, 최종 46.8초. 출정, 숲길 첫 전투, 브루노의 후보 3장과 글자 영역, 가상 터치로 첫 카드 선택 후 분배 화면에서 선택 1회 확인. final-route.json, final/report.json, [최종 캡처](../features/forest-ui-1228/frames/forest/skill-effects.png).
- PASS · 브라우저에서 패시브 현재 게임 탭과 전체 16, 실제 화면 모음과 디자인 비교의 게임 적용 화면을 열어 최종 캡처 경로를 확인했다. pages.log.
- NOT_RUN · 다른 화면비의 Unity Play와 실기기, 48가지 상태 전부의 개별 캡처, 전체 테스트 및 빌드.

놓친 점과 워크플로우 갱신 후보. 첫 Play에서 아이콘이 틀에 포함된 리본 끝을 덮었다. 리본을 별도의 앞쪽 레이어로 분리하고 빠진 초상 테두리를 복원했다. [2D 확인 범위](../workflows/2D-확인-범위.md)에 기존 캡처로 장식 겹침도 확인하는 항목을 반영했다. 준비 중 로컬 캔버스 직접 저장이 막혀 브라우저의 영역 캡처로 바꾸었다. 임시 확인 경로에서 capture가 필요 없는 단계의 false 값을 제거해 형식 검사를 통과했다.

17시 58분 52초~18시 00분 40초 자료·실행 환경 확인, 18시 02분 54초까지 그림 내보내기와 코드 변경, 18시 03분 56초까지 컴파일과 첫 Play, 18시 05분 32초까지 장식 수정과 재컴파일·자동 테스트, 18시 07분경까지 최종 Play와 HTML 확인 및 기록. 전체 약 8분. session_time.py에서 현재 Codex 토큰은 미집계다. 하위 에이전트 없음. Unity CLI의 common-workflows.md, playmode-verification-loop.md, unity-cli-commands.md, ugui-skill.md와 패키지의 Basic Layout, Rect Transform, Designing UI for Multiple Resolutions, Canvas Scaler, Event System, TextMesh Pro 소개를 참고했다.
