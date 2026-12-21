# 브루노 전신 달리기·공격 2026-12-17 KST

[제작과 수정 방법](../art/대원-분리-모션.md) · [Unity 예제](../../Assets/Game/03.Resources/Art/AIGenerated/BrunoLayeredAction/BrunoActions.prefab)

기준 dce1189e 작업본, 기존 Idle 및 H1 작업 유지. output/verification/bruno-action-1217/sha256.txt에 55개 입력·산출물 지문 기록. 목록 SHA-256 bbd259b47816b38c4368f34af39172bb05255ffed11f51c57be4e0ac48844da0.
- PASS. doctor configured, art-spec 승인 검사 OK. 동작 시안으로 전신 원화 16장과 손 가림 4장. output/direction/bruno-action-1217의 keys.json에 프레임별 피벗 좌표·각도·앞뒤·길이를 기록했다. 전신 리깅은 쓰지 않았다. 걷기 슬롯을 빠른 달리기로 구성했다. 서로 다른 시트에서 가져온 이동 6~7번에서 머리카락 선과 음영이 약간 달라진다. 가림은 2D 손 모양에 맞춘 시안이다.
- PASS. 장비 두 종류를 16장에 합성하고 바닥선과 여백을 확인했다. Bruno-Run-Attack.gif는 3.84초, sheet.py decode 192/192. 비교 GIF의 공격 뒤에는 식별을 위한 0.36초 정지가 있다. Bruno.html은 1190px와 390px에서 동작·장비·속도·프레임 선택 검사를 통과했다. Unity는 PNG 20개를 같은 내용으로 임포트했다.
- PASS. Unity 6000.4.3f1 컴파일과 EditMode 25/25(tests.xml). 실제 대원 데이터를 읽어 0.2초 타격과 오른쪽 방향 원화를 뒤집은 가림, 도끼 유지, 대기 복귀를 확인했다. Play에서 실제 대원에 세 동작을 임시 적용했다. play/08-Action-Run 및 09-Action-Strike에는 오른쪽에 일시정지한 제작 프리팹을 별도로 띄웠다. 제거 후 추격·스킬 명중까지 확인했다. play/report.json의 G3-skill-use까지 17단계 통과. 전체 경로 PARTIAL(17/54, 종료 3). after.txt에 오류 0과 경고 3. 편집기 로그에서 임시 저장 경로 및 지원하지 않는 ChartRasterizerHardware 메시지를 봤다.
- NOT_RUN. 정식 전투 기본 그림 교체, 실제 기기, 다른 해상도의 Unity 재생, 전체 경로, 기존 도트 기준 캐릭터 동일성 측정. 최종 그림체 채택은 미정이다.

01:05:52~01:08:43 사전 확인·시트 생성 2분 51초. ~01:12:36 발 정렬·추가 자세와 장비 합성 3분 53초. ~01:14:24 GIF 인코딩과 Unity 임포트·테스트 1분 48초. ~01:16:20 Play 및 브라우저 미리보기 1분 56초. ~01:17:15 기록과 확인 약 55초. 전체 약 11분 23초. Codex 토큰 미집계(session_time.py는 Claude 기록 전용). Claude·하위 에이전트 호출 없음.
초기 시트의 뒷팔 구간이 짧아 보조 시트로 교체하고 도끼가 바닥을 지나가던 공격 프레임의 기준점을 조정했다. 최초 GIF는 concat 입력 시간 누락으로 3장만 디코딩돼 실패했다. PNG 파이프에 50fps를 명시해 재검사했다. 원인과 재발 방지는 대원 분리 모션 제작 절차에 반영했다. 기존 디코드 검사를 유지하며 새 전체 검사 추가는 필요하지 않다.
