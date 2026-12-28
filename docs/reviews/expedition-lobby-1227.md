# 원정 준비와 자유 장비 반자동 전투 검증

2026-12-27 KST 15:40경~16:10 · 기준 커밋 `d17095fb` 위 작업 트리 · Unity 6000.4.3f1 · [출전 기준](../features/expedition-lobby/plan.md) · [기획서 v8](../game/gdd.html)

## 판정

- PASS · 원정 준비에서 바로 출발한다. 기존 `lab-free-command` 기록만 읽고 쓴다. 별도 캠페인 코드와 스테이지 원본, 다른 저장 파일, 이전 기획 버전은 보존했다. 원정 준비의 장비 정보는 조회용이다.
- PASS · 컴파일, 플레이어 스크립트 컴파일과 개발용 초기화 도구 제외, 데이터 검사와 변조 사례 83건. 16:09 편집기 상태 ready, 재생 중지, 콘솔 오류 0. 기존 Unity API 사용 경고 CS0618이 있다.
- PASS · 관련 EditMode 필터 17개에서 통과한 결과를 합하면 231건이다. 필터 중복 제거 전 집계다. BagServiceTests 8, BuildSettingsTests 2, Classless 28, ExpeditionCatalogTests 1, H1CompanionTests 4, InventoryClearTests 3, LabBuildGuardTests 1, LabProgressTests 86, LabSaveTests 1, MonsterBehaviorTests 22, MonsterSpawnTests 9, PortraitSkillFeedbackTests 1, SeolhwaEquipmentTests 4, Shop 42, SkillAttackGestureTests 7, SkillButtonPresenterTests 8, ZoneCheatTests 4. 검사 구간별 마지막 실행 로그를 사용했다.
- PASS · 1920×1080, 임시 저장, Unity 편집기에서 실행했다. [원정 준비 10/10](../../output/verification/lobby-1227/play2/report.json)은 상세 정보와 포기, 복귀, 재출전과 초기화 취소를 확인했다. [한 판 23/23](../../output/verification/lobby-1227/full/report.json)은 이동 지시, 첫 카드, 샛길, 보스 승리, 최종 상점과 재출전 기록을 확인했다. 다음 판 패배는 검사 입력으로 공격 대원을 쓰러뜨렸다. [장비 12/12](../../output/verification/lobby-1227/gear2/report.json)는 최종 무기 그림 변경 후 장궁 구매, 대원 간 이동, 마지막 공격 무기 보호와 보조 무기 표시를 확인했다.
- PASS · 기획서 구조 검사, 현재 문서의 상대 링크 108건, 390·1280px 경로 비교, 상점 목업 구매 및 인쇄 4쪽, PPT 43쪽과 PDF 텍스트 및 발표 노트 근거 경로 36개. 무기 20종, 패시브 12종, 보조품 24종 대조. [PPT 검증](../../output/verification/gdd-v8-1227/check.log)
- NOT_RUN · 전체 EditMode, 다른 게임 화면비, 기기 배포와 실기 조작. 한 판 전체는 기능 묶음에 한 번 실행했다. 이후 교환과 무기 표시는 해당 경로와 단위 검사로 재확인했다.
- 근거 폴더 `output/verification/lobby-1227`에 명령 로그, 실행 시각과 PNG가 있다. 소스 지문은 02.Scripts와 EditMode의 C#, 데이터 JSON, 검사기와 세 경로 파일을 경로명 순으로 묶은 SHA-256 `b9f57c4719c1ff039cb4624e5c8fa0a8ae12ba701352674ea5174bdae0c78a09`이다. PPT SHA-256 `618e5734fe819c515ee8a8763c153cb946de48e1a0938b6c75decf4d342f3789`, PDF SHA-256 `a1dd4fa5b428fe05500f491daebe7e46c3997c4a8b360153121039fa4fb74420`.

## 발견과 조치

| 단계 | 원인과 결과 | 워크플로우 갱신 후보와 반영 |
|---|---|---|
| 컴파일·테스트 | 초기 FAIL. 이전 직업별 습득 순서, 무기 소유자 거절, 사거리 환산과 이동 중 공격 대기 조건을 사용했다. 실제 장비와 정지 시점, 마지막 공격 무기 보호 및 저장 복구 기준으로 고쳐 재검사했다. 파일명 StageMapTests는 실행할 클래스가 없어 BLOCKED였고 대상 클래스 BuildSettingsTests로 2건을 확인했다. | 파일명과 클래스 구분은 기존 검사기를 유지한다. |
| 로비·화면 | 최초 캡처에서 초상화와 이름이 겹쳤다. 세로 영역을 분리했다. 첫 검사는 보조 무기가 없는 시작 상태에서 보조 렌더러를 찾으려 해 FAIL. 네 대원의 손에 든 무기를 검사했다. 재컴파일 직후 연결 1회 BLOCKED, 편집기 준비 상태에서 재실행했다. | 처음 진입과 결과 복귀, 기본 무기와 추가 무기 검사 구분을 [작성 절차](../workflows/game-spec-ppt.md)에 반영했다. |
| 무기 교환 | 실제 플레이 11/12 FAIL. 대원별 그림 목록이 다르고 첫 슬롯이 배낭의 선두와 다를 수 있었다. 네 대원의 원본 그림을 공유하고 발동 순서와 표시 순서를 분리했다. H1 기존 테스트는 타인의 무기가 없어야 한다는 조건 3건을 공용 원본과 미등록 ID 검사로 교체했다. 80개 조합과 빈손, 선두 변경, 실제 장비 교체 경로 PASS. | 폐기한 조합별 화면 경로를 교차 장착과 재출전 검사로 교체했다. |
| 마감 검토 | Claude Opus 5.5 medium 별도 CLI에 코드와 기획 발췌를 전달했다. 첫 검토에서 카드 세 종류 모두 첫 장궁을 보장하는 근거 누락으로 FAIL. ClasslessChoices.Accept, 생존 검사, 미리보기와 HP 자료형 근거를 추가해 같은 항목의 코드 검토 PASS. 예약은 판매 목록 저장 때 해제된다. 독립 실행은 하지 않았다. | 리뷰 입력에 예약 생성부와 소비부를 함께 넣는다. 다음 검토 때 무관한 코드 발췌는 뺀다. |

## 시간과 비용

15:40~15:50 기획·구현과 초기 컴파일, 15:50~15:57 원정 테스트와 로비, 15:57~16:03 기획서·한 판 확인, 16:03~16:09 상점 정리와 교차 장착 수정·마감 검토, 이후 기록과 문서 확인. 총 약 30분이다. 실행 시간은 로비 45초, 한 판 268.1초, 장비 재확인 73.8초다. 전체 플레이 반복을 줄이기 위해 마지막 수정은 장비 경로만 재실행했다.

Claude 마감 검토 2회는 각각 약 84초와 61초, 출력 8,301 및 6,354토큰, 입력 4토큰과 캐시 생성 108,124·읽기 3,259토큰이다. Codex 본 세션 사용량은 session_time.py가 10:42의 별도 세션만 찾아 집계 불가다. Codex 하위 에이전트는 사용하지 않았다.
