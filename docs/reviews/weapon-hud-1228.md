# 원정 무기 아이콘과 고유 스킬 표시

2026-12-28 KST. 사용자가 평타 점멸 제거 후 비교 화면 A를 채택했다. 기존 전투 판정과 입력은 유지한다. 시계방향 금색 테두리는 무기 칸별로 가속을 적용한 고유 스킬 재사용 시간만 따른다. 대상이 없거나 시전 준비 중이면 완충 상태를 유지한다. 실제 발동 횟수가 증가할 때만 전투 시간으로 1.2초간 이름을 띄운다. 동시에 발동한 스킬과 패시브는 줄을 나눈다.

## 진행과 근거

- 20:09:51~20:13:51 점멸 제거와 기존 UI 확인. 06298357 기준 작업본에서 컴파일 PASS, SkillButtonPresenterTests 8/8 PASS, 임시 출정 3/3 PASS. 기본 공격 중 카드 배경, 아이콘 색과 크기 고정 확인.
- 20:13:51~20:15:08 [시안 원본](../art/direction/weapon-hud-1228/build.mjs)과 실제 캡처 비교. 프로젝트 루트에서 `node docs/art/direction/weapon-hud-1228/build.mjs`로 HTML을 만든다. Chrome 모의 재생·대상 대기·복귀·일시정지·좁은 화면 확인 PASS.
- 20:15:08~20:17:56 A안 적용. 687f7065 기준 개별 슬롯 표시와 중복 무기 테스트를 추가했다. 브리핑과 검증 로그 경로는 `output/verification/weapon-hud-1228/`이며 다음 결과는 하위 `a/`에 둔다.
- 20:17:56~20:19:04 Unity 컴파일 PASS(오류 0, 변경 파일 외 경고 22). `a/compile.json`. 최초 검사에서 다른 세션의 ForestWeaponTests 31건이 반환돼 판정에서 제외했다. 필터를 다시 실행해 `SkillButtonPresenterTests` 9/9 PASS. `a/tests.log`에서 실제 이름과 대상 코드보다 늦은 빌드 시각을 확인했다.
- 20:19:48 첫 출정 FAIL. 같은 에디터에 EditMode 검사가 겹쳐 시작 화면에서 장면 생성 오류가 발생했다. `a/play-overlap/report.json`. 다른 검사 종료 뒤 동일한 시드와 경로로 재실행한다.
- 20:21:33~20:22:07 재실행 PASS 3/3. 임시 저장, 시드 58846216, 1920×1080. `a/play/report.json`과 `a/play/03-Release-1920x1080.png`에서 단궁 위의 세 갈래 화살과 단궁의 재충전, 다른 세 무기의 완충, 아이콘 크기와 배경 고정을 확인했다. 기기 실측·다른 화면비·전체 테스트는 NOT_RUN.
- SHA-256 앞 16자. SkillButtonPresenter b1580104b516fc13, UI_MemberStatusView 229788ca5c941fc3, UI_AutoWeaponView 16664ac0d9b6c5b6, SkillButtonPresenterTests c5bbbb3d80f1644b, 발동 화면 48d6e6ae227ef4f6. 전체 값은 `a/fingerprints.txt`에 있다.

## 회고

- 20:22:07~20:22:35 화면 판독과 기록. 총 약 12분 44초. 이 중 A안 구현과 검증은 약 7분 27초다. `Tools/Harness/session_time.py --markdown`은 다른 시각의 요청을 반환했다. 현재 Codex 토큰은 집계 불가, 별도 Claude·하위 에이전트 호출 없음.
- 놓친 점은 검사 시작 시 에디터가 비어 있어도 실행 도중 다른 세션이 시작할 수 있다는 점이다. 워크플로우 갱신 후보로 기존 필터 결과에서 테스트 이름까지 대조하는 방법을 [2D 확인 범위](../workflows/2D-확인-범위.md)에 반영했다. 별도 검사 실행을 추가하지 않고 개수만 보는 확인을 대체한다.
