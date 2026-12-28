# 원정 장비 13종 검증

2026-12-27 KST · 기준 b55984ae · [도감](../features/light-pack/index.html) · [기획과 판정](../features/light-pack/plan.md)

## 결과

- PASS · AC1. [원본 데이터](../../output/verification/light-pack-1227/data-final.log) 및 [오류 검출 84건](../../output/verification/light-pack-1227/self.log). 자유 장비 진열 13종, 예전 원정 로드용 44종을 구분했다. 기존 등급별 비율과 패시브당 점수 합계 검사를 진열 목록과 중복 검사로 교체했다.
- PASS · AC2~3. [최종 컴파일](../../output/verification/light-pack-1227/compile4.json). [Classless 35건](../../output/verification/light-pack-1227/Classless4.log), [상점 새로고침 7건](../../output/verification/light-pack-1227/ShopRerollTests.log), [원정 목록 1건](../../output/verification/light-pack-1227/ExpeditionCatalogTests.log), [가방 미리보기 5건](../../output/verification/light-pack-1227/BagPreviewTests.log). 첫 검사의 34건은 마지막 35건에 포함했다. 폭발 판정 변경은 관련 Classless만 재실행했다.
- PASS · 임시 원정 [입력 기록](../../output/verification/light-pack-1227/finish/report.json). 1920×1080 한 크기에서 [대원 정보](../../output/verification/light-pack-1227/finish/02-Details-1920x1080.png), [정밀 사격 선택](../../output/verification/light-pack-1227/finish/05-Lab-choice-1920x1080.png), [투척 단검 10.5 → 12.6](../../output/verification/light-pack-1227/finish/07-Knife-1920x1080.png)을 봤다. 상점까지 7/25단계만 실행해 전체 판정은 PARTIAL이다. 이 경로는 폭발 위치 수정 전이며 폭발을 화면으로 판정하지 않았다. Play 후 콘솔 오류 0건, 최종 EditMode 후 [저장 실패 로그 4건](../../output/verification/light-pack-1227/final-errors.json)은 ClasslessSaveTests의 실패 주입과 LogAssert.Expect 4곳에 대응한다. 경고는 남아 있다.
- PASS · AC4. 1920px와 390px에서 문서 가로 넘침 없음. 아이콘 16개(표지 3개 포함), 13개 품목 ID, 패시브 12행, 미카 13행, 내부 링크 대조. 생존 3종을 고르고 치유 성물을 검색해 1종 표시. 공식 미카 장비표에 없는 2개 룬은 보조 자료로만 수록했다.
- PASS · [마감 검토](../../output/verification/light-pack-1227/review.json)에서 현재 소스·캡처 대조. 검토 세션은 Git 차이 확인에 제한이 있어 메인에서 변경 목록과 diff를 확인했다.
- NOT_RUN · 실제 개인 저장의 판매·덮어쓰기, 전체 경로와 전체 테스트, 장기 난이도, 실기, 빌드 배포. 미카의 실제 앱은 실행하지 않았고 HTML에 출처를 표시했다.

## 놓친 것과 조치

- 첫 카드와 상점의 설명 길이를 짧은 장궁 기준으로 잡아 투척 단검과 정밀 사격이 어절 중간에서 갈라졌다. 상품·가격과 보너스를 별도 줄로 나누고 같은 입력을 다시 확인했다. 출전 전에는 현재 모드가 기본 모드일 수 있어 원정 규칙을 명시해서 기본 능력치를 계산했다.
- FAIL → PASS · [독립 계산 검토](../../output/verification/light-pack-1227/deadsurvivor-codex-review/20261227-230352-72af85/out.md)에서 화염 지팡이가 X=60에 도착하기 전 X=44에서 터지는 경우를 발견했다. 두 적이 붙어 있는 사례만으로는 차이를 잡지 못했다. 폭발 직전 중심을 목표 위치로 고정했다. 반경 75에서 X=125 피격, X=136 미피격을 EditMode와 [수정 확인](../../output/verification/light-pack-1227/deadsurvivor-codex-review/20261227-230646-33bf04/out.md)으로 대조했다.
- 워크플로우 갱신 후보 두 가지를 [2D 확인 범위](../workflows/2D-확인-범위.md)에 반영했다. 기존 화면 확인과 경계 사례를 활용한다. 가장 긴 반복은 상품 문구 확인을 위한 두 번째 임시 원정이었다. 다음에는 긴 상품명 기준으로 한 경로에서 읽는다.

## 시간 및 소스

22:53경 시작, 23:08경 마감. 약 15분. 원본 조사와 기획 약 3분, 규칙과 테스트 작성 약 3분, Unity 입력·화면 조정과 HTML 작성 약 5분, 모바일 확인·관련 문서·경계 수정 및 기록 약 4분. 독립 검토는 병행했다. Codex 검토 61,937 및 수정 확인 16,467 토큰. Claude 마감 검토 입력 40, 출력 10,932, 캐시 생성 127,795·읽기 1,638,777 토큰. 주 세션은 session_time.py가 별도 요청을 반환해 미집계다. 마감 검토의 캐시 읽기 비용이 높아 후속 확인은 해당 함수와 테스트로 범위를 줄였다.

- Assets/Game와 Tools 변경 파일 23개 경로순으로 경로·NUL·본문을 연결한 SHA-256 `7fc7de68ca38eabb097c3f83be906bb847ef9d769c71f5d5dbf2dd3b28c2f58b`
- 도감 SHA-256 `634111d347286d35b7d5a7cba207f01937f2f9fa22e351613b82cbcaa687381b`
