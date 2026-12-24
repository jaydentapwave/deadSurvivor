# 직업 없는 1-1 스쿼드 구현 검증

2026-12-24 KST · [기획서](../features/classless-squad/plan.md) · [브라우저용 기획서](../features/classless-squad/index.html) · [검증 자료](../../output/verification/classless-impl-1224/)

## 구현 범위

- Unity Editor에서 Main을 재생하면 시험판의 자유 장비와 자동 전투를 기본 선택한다. 기존 직업도 선택할 수 있다. 자동과 명령 전투는 각각 lab-free-auto, lab-free-command에 저장한다. 기존 두 시험 저장과 본편 저장 경로는 유지한다.
- 네 명 모두 구역을 끝낼 때 30 EXP를 받고 60 EXP마다 함께 레벨을 올린다. 선택은 그 판에서 첫 번째와 세 번째로 클리어한 구역에 한 명씩만 열린다. 새 저장은 브루노 → 레나 → 미라 → 볼트 순으로 판을 넘어 순환한다. 몬스터별 공격 가산점은 이번 시험 규칙에 없다.
- 4×4 배낭의 첫 무기로 이동 기준을 정한다. 첫 장궁은 공용 인벤토리에 사서 장착하거나 배낭으로 바로 구매할 수 있다. 정밀 사격을 배운 대원에게 장착하면 기본 위력이 21에서 25.2가 된다. 장궁을 넘겨도 패시브는 원래 대원에게 남는다.

## 검증 기록

- 18:52~18:57 프로젝트 확인과 설계. b8648e53에서 시작했다. 설계 검토 FAIL 후 전투 방식과 직업 규칙을 분리하고 기존 패시브와 새 목록의 저장·리소스 경계를 [구현 계약](../../output/verification/classless-impl-1224/contract.md)에 명시해 재검토 PASS. 기존 LabProgressTests·LabSaveTests·PassiveRollTests 사전 88개 PASS.
- 18:55~19:14 Codex 구현과 중간 검증 병행. 초기 Classless 9개 PASS. 19:03~19:04 [마우스 입력](../../output/verification/classless-impl-1224/pointer.log)으로 정밀 사격 선택 후 장궁 구매, 66 → 36석, 보관함 → 브루노 → 레나 이동과 저장 확인. 해당 입력 시험은 첫 구역 진행에 RunService.Step을 호출했다. 별도 [첫 Play](../../output/verification/classless-impl-1224/route1/play/report.json)는 19:05~19:13에 46/46단계 통과. 자동·명령 경로의 보스 승리와 마지막 공격수를 의도적으로 쓰러뜨린 뒤 패배 복귀를 구분했다.
- 최초 화면 확인 FAIL. 카드 안의 황금색 안내문이 그림을 가렸고 배낭 위에 겹친 거리 문구가 잘렸다. 처음에는 글 높이와 안전 영역만 검사했다. 그림 영역과 안내문을 분리하고 첫 점유 칸의 깃발과 이름 아래 거리를 따로 표시했다.
- 19:13 검증용 사본 컴파일 FAIL. 동시 작업 중인 몬스터 동작 코드 중 WorldPresenter만 사본에 들어갔다. 같은 기능의 의존 파일 전체를 8390c578 상태로 맞추고 그 세션의 원본 변경은 유지했다. 이 커밋은 다른 세션이 작업 중에 추가한 공용 인벤토리 비우기를 포함한다.
- 19:13~19:15 Unity 6000.4.3f1, [변경 파일 지문](../../output/verification/classless-impl-1224/checked/key.sha256) 기준. 검증 사본 컴파일 오류 0개, 경고 111개. 실패 직후 상태 플래그가 남아 후속 재컴파일과 테스트를 함께 확인했다. [원본 컴파일](../../output/verification/classless-impl-1224/original-final.json)도 오류 0개, 경고 108개. 변경 파일 경고 0개. 에디터 재연결 후 원본 콘솔 오류 0개. 별도 사본의 Play와 테스트는 원본 저장에 접근하지 않았다.
- PASS EditMode 174/174. [Classless 17개](../../output/verification/classless-impl-1224/checked/Classless.log)는 AC1~6·11의 80가지 장착과 저장, 두 경로 두 판, 제안, 위력, 실제 정지 거리, 치유와 수동 명령, 선택·진열·구매 실패, 마지막 공격수 손실과 같은 틱의 승리 우선을 확인했다. 기존 LabProgress 86, LabSave 1, PassiveRoll 1, PassiveCombat 41, BagPreview 5, CommandService 19, PassiveChoiceView 4. 데이터 검사와 신규 판정 경로 규격 검사 PASS.
- 19:15~19:18 [48단계 재검사](../../output/verification/classless-impl-1224/checked/play/report.json) FAIL 27/48. 자동 모드가 보스를 이기고 복귀한 뒤 Lab-move에서 명령을 관찰하지 못했다. 자동의 6배속이 남아 있었고 고정한 지점에 다른 대상이 없다는 보장도 없었다. 재현 원인을 하나로 단정하지 않았다. 명령 모드에서 1배속을 복구하고 이동 종료를 기다린 다음, 입력 판정이 이동인 빈 지점에 실제 드래그하고 시간을 멈춘 상태로 Move를 확인한다. 검사를 마친 뒤 전투 속도를 복구한다.
- PASS AC9. [16:9](../../output/verification/classless-impl-1224/checked/play/07-Auto-choice-1920x1080.png), [19.5:9 가상 노치](../../output/verification/classless-impl-1224/checked/play/07-Auto-choice-2340x1080.png), [21:9](../../output/verification/classless-impl-1224/checked/play/07-Auto-choice-2520x1080.png), [4:3](../../output/verification/classless-impl-1224/checked/play/07-Auto-choice-2048x1536.png)에서 적용 개수·가격·잔액과 그림 위치를 대조했다. [장착](../../output/verification/classless-impl-1224/checked/play/11-Auto-equip-1920x1080.png)에서 브루노는 11m, 레나는 8m다.
- 19:19~19:21 [툴팁](../../output/verification/classless-impl-1224/checked/tooltip.png)과 [포인터](../../output/verification/classless-impl-1224/checked/pointer.log) 재확인 PASS. 브루노는 21 → 25.2, 다른 세 명은 21. 구매·두 차례 드래그 후 저장, 기기 입력 해제와 임시 저장 복구, 콘솔 오류 0개. 드래그 도중 거리 변경 안내는 코드에서 확인했다. 드래그 중간 프레임만 따로 캡처하지 않았다.
- 19:14~19:22 독립 마감 검토. Claude Opus 5.5 medium. spec-reviewer 첫 호출은 300초 시간 초과로 BLOCKED. 검토 근거와 판정 범위를 좁혀 [재시도](../../output/verification/classless-impl-1224/spec2.result) PASS. validator-client와 algorithm-tester는 전멸이 공격 불가 패배로 처리되는 같은 오류로 FAIL. 생존자 수를 먼저 검사하고 일반 전멸과 마지막 적 동시 처치 시 전멸을 추가해 [코드](../../output/verification/classless-impl-1224/validator2.result)·[알고리즘](../../output/verification/classless-impl-1224/algorithm2.result) 재검토 PASS. 생존 대원이 있고 마지막 적도 쓰러졌을 때는 구역 클리어 우선이다.
- 19:21 통합 확인. 다른 세션이 조정한 몬스터 피해량과 동작을 포함한 [지문](../../output/verification/classless-impl-1224/combined/key.sha256)으로 사본 재컴파일 PASS, 오류 0개. [Classless](../../output/verification/classless-impl-1224/combined/Classless.log) 19/19, LabProgress 86/86 PASS. 앞선 검사와 중복을 제외하면 관련 테스트 176개다. a9de96fa에 포함된 피해 배율 변경으로 최초 원본과 lab_rules 전체가 같다는 별도 비교는 FAIL을 유지한다. [추가 비교](../../output/verification/classless-impl-1224/combined/data.log)에서 양쪽 웨이브의 차이는 피해 배율 필드에만 있었고 패시브 12종의 세 단계 수치와 무기 태그가 일치했다. Tools/check_data.py PASS. 이때 원본 에디터가 사용 중이라 재생을 중단하지 않았다.

- PASS AC7~9. 19:21:39~19:29:38 [최종 Play 48/48](../../output/verification/classless-impl-1224/combined/play/report.json), 478.2초. 1-1 자동 본길과 반자동 샛길 모두 보스를 이겼다. 반자동은 [5구역 정산](../../output/verification/classless-impl-1224/combined/play/43-Lab-z4-result-1920x1080.png)에서 139처치, 2명 쓰러짐, 경험치 150, 정밀 사격과 관통 각 1단계였다. 다음 판에 공격수만 의도적으로 쓰러뜨려 [공격 불가 안내](../../output/verification/classless-impl-1224/combined/play/47-Lab-defeat-1920x1080.png)와 복귀를 확인했다. 종료 시점에 전투원 좌표를 조회한 별도 진단 요청은 이미 명단이 비워져 범위 오류를 반환했다. 판정 경로가 끝난 후 [콘솔 오류 0개](../../output/verification/classless-impl-1224/combined/console-final.json), [임시 저장과 Play 해제](../../output/verification/classless-impl-1224/combined/restored.log)를 확인했다.
- 시작 시점과 이 판정 사이에 다른 세션이 8390c578과 a9de96fa를 추가했다. 이후 다른 세션의 구역 치트와 인벤토리 화면 등은 위 Play 판정 범위 밖이다. 검증한 런타임과 데이터의 실제 지문은 [74개 파일](../../output/verification/classless-impl-1224/combined/files.sha256), 목록의 SHA-256은 `653c029f6cddd24ccd66696732465d756fb2ffd4024ab76f4b622820116044ae`다.

## 기록 범위와 다음 확인

- NOT_RUN AC10. 설명을 듣지 않은 사용자가 첫 구매 이유와 다음 상점의 거리 배치를 직접 설명할 수 있는지는 자동 검사로 판정하지 않았다. 가상 노치와 별도로 실기기, 전체 EditMode, 빌드 배포는 실행하지 않았다. 구역별 난이도와 선호도도 별도 판단이 필요하다.
- 지도 예고는 배울 수 있는 대원이 한 명만 남으면 같은 대원을 두 번 표시할 수 있다. 예약과 습득은 한 번씩이다. 연속 선택은 재시도와 중복 지급 방지를 검사했으며 기기에서 손가락 두 개로 동시에 누르는 시험은 하지 않았다.
- 워크플로우 갱신 후보 반영 완료. [2D 확인 범위](../workflows/2D-확인-범위.md)에 글과 그림 영역 대조, 배속 후 입력 확인, 전멸과 교착을 함께 보는 경계 검사를 기록했다. 앞선 플레이로 검출한 결함이 있어 이 검사는 유지한다. 같은 장면을 다시 열어 가림만 확인하는 추가 실행은 생략한다.
- 긴 작업은 전투 경로와 전체 diff를 읽은 검토였다. 한 번에 변경 위치와 판정 범위를 지정한 spec-reviewer 재시도는 44초, 전멸 지적을 재검토한 두 역할은 28초와 36초였다. 다음에도 수정 확인은 실패 항목에 한정한다.
- 세션 집계는 프로젝트의 session_time.py --markdown에 대응하는 JSONL이 없어 생성하지 못했다. 회신 JSON에서 읽은 Codex 구현 세션의 최초 보고는 입력 12,188,976, 캐시 11,960,403, 출력 46,630토큰이다. 이어서 실행한 수정 종료 시 보고는 입력 25,536,916, 캐시 25,074,331, 출력 94,961이다. 같은 세션의 누적 여부 때문에 합산하지 않았다. Claude 검토의 결과 JSON 7개에 기록된 출력 합은 71,758토큰이다. 시간 초과한 첫 명세 검토와 디렉터 본체 사용량은 미측정이다.
- Unity CLI 참조 문서는 unity-cli.md, common-workflows.md, build-run-test.md, playmode-verification-loop.md, worktrees.md, projects-templates.md, integration-advanced.md다. 콘솔과 컴파일은 프로젝트 경로를 명시했다.
- 19시 29분~19시 31분에 결과 화면과 링크를 확인하고 임시 Unity 사본만 정상 종료해 삭제했다. 요청부터 정리까지 약 39분이다.

## 레벨과 패시브 안내 추가

- 19시 32분~19시 36분에 [레벨과 패시브 성장 가이드](../features/classless-squad/growth.html)를 추가하고 전체 기획서와 연결했다. 기존 기획서의 초상화가 예전 시트여서 두 문서 모두 현재 1-1의 리소스로 교체했다. 성장 규칙·단계 수치는 classless_rules와 classless_passives에서 가져와 작성 시점 값으로 내장했다.
- PASS [오프라인 Chrome 검사](../../output/verification/classless-growth-1224/verified.log). 320·375·820·960·1280px에서 본길과 샛길 두 판씩 총 18개 상태를 너비마다 확인했다. 레벨·잔여 EXP·기본 능력치·선택 대상과 이전 구역 복귀, 12개 항목, 링크와 가로 넘침을 확인했다. 이번 문서 변경으로 Unity 검사를 반복하지 않았다.
