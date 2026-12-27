# 자유 장비 원정 전리품 분배

2026-12-28 00:42 KST · 시작 커밋 `23a90dff` · 구현 작업 트리. [소스 SHA-256 목록](../../output/verification/field-loot-1228/source.sha256)의 지문은 `9778b406dbb394e0944915bf7231afc593a926d7687de451a993ae63d294cd92`이다.

| 기획 기준 | 판정 | 확인한 내용 |
|---|---|---|
| 1. 수집 | PASS | 실제 처치에서 일반 적 4%, 보스 상위 등급 1개. 승리 시 일반 무기와 보조품 각 1개를 포함해 최대 6개. 기존 13종을 사용한다. 가장 최근의 유효한 패시브 추천 무기만 다음 구역의 일반 무기 풀에 한 번 더 넣는다. |
| 2. 분배 | PASS | 네 개인 배낭 직접 장착, 공용 10칸 보관, 이관, 무기 합성, 중복 보조품 강화, 마지막 공격 무기 보호를 확인했다. 미분배품을 남기면 개수를 표시하고 포기 확인을 받는다. |
| 3. 저장·모드 | PASS | 승리 정산에 전리품과 UID를 함께 저장하고 수령 시 잔여 목록과 장비를 함께 갱신한다. 카드·미분배 복구, 저장 실패 재시도, 중복 수령 차단, 보스 결과와 패배, 기존 수동 상점의 결제·판매·리롤을 검사했다. |
| 4. 검증 | PASS | 관련 EditMode 174개 통과. 이후 경계와 개발 도구 검사에서 이전 필드 목록을 기대하던 1건을 발견했다. 시작 커밋의 실제 스키마와 대조해 기대 목록을 고치고 같은 검사를 다시 통과했다. 세 실행을 이름별 마지막 판정으로 합치면 203개 통과다. |

[관련 EditMode 174개](../../output/verification/field-loot-1228/editmode.xml) · [경계·개발 도구 검사](../../output/verification/field-loot-1228/recheck.xml) · [이전 저장 재검사](../../output/verification/field-loot-1228/old-save.xml) · [격리 컴파일](../../output/verification/field-loot-1228/recompile.json)

**격리 Play.** 임시 프로필로 첫 구역을 진행하고 카드 선택 후 단궁 UID 5를 공용함에 받았다. 남은 2개 포기를 취소한 뒤 다시 확정해 지도에 도달했다. 재진입에서는 같은 정산의 미분배품을 출전 전에 복구했다. 가상 마우스로 번개 완드 UID 6을 브루노 배낭 (0, 2)에 끌어 저장한 뒤 남은 1개 포기를 확인하고 출전했다. 두 실행 모두 콘솔 오류 0건. [첫 구역 입력](../../output/verification/field-loot-1228/play.log) · [복구와 드래그](../../output/verification/field-loot-1228/resume-play.log)

**화면.** 1920×1080에서 처치 11과 전리품 1이 전투 HUD에 함께 보인다. 수정한 분배 화면에는 남은 전리품 2개, 공용함 1/10과 네 배낭이 보인다. [전투](../../output/verification/field-loot-1228/battle.png) · [최종 분배 화면](../../output/verification/field-loot-1228/loot-final.png)

**감독자 피드백.** 가장 오래된 추천을 먼저 쓰던 문제와 개발용 지갑이 남은 수량을 가리던 문제를 수정했다. 워크플로우 갱신 후보는 기존 HUD 영역을 재사용할 때 개발 도구를 켠 최종 프레임에서 제목까지 읽는 것이다. 기존 캡처 확인에서 함께 볼 수 있다. 반영 결정과 시간 집계는 디렉터 담당이다. [피드백](../../output/verification/field-loot-1228/resolve.md)

| 디렉터가 전달한 관문 | evidence |
|---|---|
| 사전 설계 | VERDICT: PASS — 열린 지적 0건. 저장·상태 소유·중복 방지·보스·재개 경로 어디에도 구현 시작을 막는 모순은 없습니다. |
| Claude 마감 | VERDICT: PASS |
| 알고리즘 수정 확인 | VERDICT: PASS |

전체 원정 Play, 장기 밸런스, 다른 화면비는 요청 범위에 따라 NOT_RUN.

## 디렉터 확인 및 비용

- 첫 전투 캡처에서 처치 11 · 전리품 1을 확인했다. 첫 분배 화면의 개발용 영혼석 지급 버튼이 남은 개수 안내를 덮어 가려져 있었다. 수정한 [복구 화면](../../output/verification/field-loot-1228/loot-final.png)에서 남은 2개, 공용함의 단궁과 네 대원의 배낭을 직접 확인했다. [입력 기록](../../output/verification/field-loot-1228/resume-play.log)에서 번개 완드를 브루노에게 옮긴 후 1개가 남았고 출발까지 이어졌다.
- [설계 검토](../../output/verification/field-loot-1228/design.json) PASS, [저장·전환 검토](../../output/verification/field-loot-1228/review.json) PASS. 두 장 이상 재선택한 기록의 연계 무기를 오래된 순으로 적용하던 문제는 [최신 선택 우선 수정 확인](../../output/verification/field-loot-1228/fix-algorithm-review.log) PASS. 두 후보 A·B에서는 추천 B가 추첨 칸 3개 중 2개를 차지하고 A가 남았다.
- [2D 확인 범위](../workflows/2D-확인-범위.md)에 개발용 버튼 겹침과 분배 재개 사례를 반영했다. 재개용 저장을 이용해 전투 반복을 줄였다. 검토 입력도 배경·과거 변경을 빼고 이번 변경만 전달했다.
- 00:29:45~00:42:56 KST. 00:31:45까지 현황·사전 검토, 00:35경까지 전리품·분배 연결과 문서 반영, 00:39:26까지 테스트 전환·첫 구역 진행, 이후 저장 재개·직접 장착·호환성 확인. 독립 검토 병행. Unity CLI 관련 참고는 unity-cli.md와 common-workflows.md.
- 구현 Codex 입력 9,284,924(캐시 9,095,132 포함), 출력 23,758. 계산 검토 Codex 45,803 및 18,225. Claude 설계·마감 검토 합계 입력 54, 출력 25,544, 캐시 생성 224,317·읽기 2,402,072. session_time.py --markdown은 다른 시간 세션을 반환해 디렉터 사용량은 미집계다.
