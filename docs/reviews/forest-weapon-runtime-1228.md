# 숲길 자동 무기 20종 본편 확인

2026-12-28 KST · [시안과 적용 범위](../art/direction/forest-weapons-1228/README.md) · [검사 자료](../../output/verification/forest-weapon-runtime-1228/) · 시작 커밋 9f6d9c59와 기존 작업 트리. 본편 무기·이펙트 표시 후속 작업이다. 2D 화면 수정 확인 범위를 따랐다. 재현용 source.sha256 지문의 SHA-256은 be57d43e9f3f4fca5997ad48f21aa2b67f7351786d1ab892c18b52b798b6714c다.

## 변경과 시간

- 17:00:19~17:04:15. 프로젝트 사전 확인 configured. Unity 6000.4.3f1, 대상 경로와 에디터 준비 상태, 초기 콘솔 오류 0건 확인. 숲 대원 전용 경로가 기존 장비 초기화 전에 반환하는 점과 일반 무기들의 공용 효과 키를 확인했다.
- 17:04:15~17:05:34. ForestWeaponRack과 WorldPresenter에서 첫 무기를 포함한 슬롯별 장비를 표시한다. 실제 발동 횟수와 준비 상태를 읽고, 카메라에 투영한 공격점과 장비의 타격점을 맞춘다. 슬롯이 줄면 기존 렌더러를 숨겨 재사용한다.
- 17:05:34~17:07:50. CombatService에서 피해 또는 회복이 발생한 경우 SkillCue에 기본 무기임을 표시한다. CombatWorldPresenter와 SkillWeaponFx에서 기존 메시에 비행 및 접촉 효과를 그리고 기존 사운드 채널을 사용한다. HitReactionPresenter와 MonsterView에서 무기별 자세 고정 시간과 몸체 반동을 처리한다. 충돌 위치, 발사 수, 쿨다운, HP, 스킬 수치와 세이브는 그대로다.
- 17:07:50~17:10:34. 첫 컴파일 PASS, 임시 저장을 사용한 5단계 Play PASS. 네 명의 장비와 투사체 확인. ForestWeaponTests 20/20 PASS. 종별 실제 공격과 회복에 따른 신호 발생, 메시 출력, 사운드 매핑과 정리를 검사했다.
- 17:10:34~17:13:59. 첫 연속 캡처에서 가독성 FAIL. 기존 장검 스킬 검기가 기본 공격보다 크게 그려졌다. 숲길의 장검·도끼는 스킬 반경에 얇은 선을 남기고 기본 공격 명중 효과를 마지막에 그린다. 고유 스킬 발동 로직은 유지한다.
- 17:13:59~17:15:35. 수정 후 script recompile_status 완료, 오류 0. `python3 -B Tools/run_tests.py --filter ForestWeaponTests --names` PASS 22/22. 추가된 좌우 검사에서 무기 세 개 중 발동한 대검의 끝 위치, 고정 시간, 비활성 슬롯 정리와 발동하지 않은 첫 슬롯의 위치를 확인했다. `python3 -B Tools/playable.py --route output/verification/forest-weapon-runtime-1228/final-route.json --out output/verification/forest-weapon-runtime-1228/final` PASS 5/5. 기본 공격은 화면 가장자리의 원거리 공격이 먼저 포착됐다. 원본 입력 58개 지문 일치.

## 확인 범위

실제 화면은 에디터에서 출정한 1-1 한 화면비(1920×1080) 기준이다. 전체 무기별 전투 동작 검사는 EditMode에서 진행했다. 20종별 실기기 캡처, 기기 청음, 전체 회귀와 빌드는 NOT_RUN. 프로젝트 설정, CLI 설치, 플레이어 저장은 변경하지 않았다. 검사 뒤 Play를 종료한다.

작업에 참고한 로컬 문서는 unity-cli.md, common-workflows.md, playmode-verification-loop.md, unity-pipeline.md, Pipeline 패키지의 connectivity.md, editor-lifecycle-and-observability.md, scripts.md, build-and-compilation.md, runtime.md, capture.md, wait.md다.

워크플로우 갱신 후보인 기본 공격과 스킬 동시 발동 시 시야 가림 확인은 [숲길 제작 순서](../workflows/forest-pixel.md)에 반영했다. 다음에는 첫 검사부터 무기 ID를 지정해 프레임을 확보하면 투사체가 먼저 잡혀 캡처를 반복하는 시간을 줄일 수 있다. session_time.py가 과거 10:42 기록만 반환해 이번 Codex 토큰 수는 집계 불가. Claude와 하위 에이전트는 사용하지 않았다.

## 최종 검기 확인

17:15:45~17:16:54. sword.json에서 기본 공격 ID를 sword로 지정했다. [장검 연속 화면](../../output/verification/forest-weapon-runtime-1228/sword/05-Strike-burst01-1920x1080.png)과 [복귀](../../output/verification/forest-weapon-runtime-1228/sword/05-Strike-burst06-1920x1080.png)에서 기존의 넓은 검기 대신 얇은 선과 접점 파편을 확인했다. Play 5/5 PASS. editor-end.json은 stopped, console-end.json은 오류 0건과 경고 7건이다. 직전 동일 경고 수의 warnings.json에서 임시 저장 위치 안내와 메모리리스 깊이 버퍼 경고를 확인했다. 17:17경 마감까지 총 약 17분.
