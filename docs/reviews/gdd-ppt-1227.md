# 백팩 스쿼드 v7 시스템 기획서 검증

2026-12-27 KST · Git d17095fb 및 작업 폴더의 현재 문서와 2D 구현을 사용했다. [PPTX](../game/백팩_스쿼드_시스템_기획서_v7.pptx)와 [PDF](../game/백팩_스쿼드_시스템_기획서_v7.pdf)는 같은 43장이다.

| 구분 | 결과 | 근거 |
|---|---|---|
| 문서 구성 | PASS | 전투 선택부터 재출발까지 자유 장비 1-1을 기준으로 정리하고 31~34쪽에서 저장과 기존 직업 및 본편을 구분했다. |
| PPTX 패키지 및 레이아웃 | PASS | 15시 16분 최종 검사. 43장, 기본 표 30개, 패키지와 레이아웃 지적 0건. output/verification/gdd-ppt-1227/draft/validation43.json |
| 렌더링과 출처 | PASS | LibreOffice PDF 43쪽. 본문 한글·영문·숫자의 페이지별 문자 수 대조와 주요 목업 육안 확인. 노트 43개, 근거 경로 40개 확인. |
| 데이터 | PASS | 15시 17분. 무기 20종의 점유·위력·간격·사거리, 패시브 12종의 단계별 36개 값, 보조품 24종의 점유·기본 효과. output/verification/gdd-ppt-1227/verified43/check.txt |
| PowerPoint 편집·Unity 동작 | NOT_RUN | PowerPoint 열기 명령만 실행했다. 문서만 작성해 게임을 실행하지 않았다. |

기준 문서 SHA-256 앞 12자 · gdd.md 3c02fddf62b6, notes.md 27aa38d73e55, shop-spec-wireframe.html 50ac4ccf44eb

- PPTX SHA-256 a20e5e7b369fda5390c884fa47a1915a42f49768b12b91b1dc79be369af1480e
- PDF SHA-256 430fa2ca0d55030e645572eaee0d0efc23947694949534c76e1c7bc8cae316ba

## 놓친 점과 워크플로우 갱신 후보

초안은 배치 전후에 집중해 드래그 중 안내를 빠뜨렸다. 18쪽을 추가하고 20쪽에는 보정 전 공격식에서 생략했던 보너스 항을 반영했다. 검사 기록 파일 중복과 시스템 Python XML 모듈 오류는 별도 경로와 런타임 Python 사용으로 해소했다. 장비 원본을 공통 폴더로 한정한 검사도 Lab/Item까지 조회하도록 바로잡았다. [작성과 확인 절차](../workflows/game-spec-ppt.md)에 조작 중 상태와 데이터 대조, 반복 시 기록 분리를 반영했다. 중복 수기 전사는 생략 후보로 기록했다.

## 소요 시간

15시 03분 04초~15시 18분경 약 15분. 자료·구조 확인 약 2분, 초안 제작과 렌더링 약 9분 30초, 보완과 최종 검사·정리 약 3분 30초. Tools/Harness/session_time.py --markdown 결과는 다른 시간대의 세션이라 이 요청의 Codex 토큰 수는 집계하지 못했다. 하위 에이전트 호출 없음.
