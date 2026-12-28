# 숲길 대원과 일반 적의 본편 1-1 확인

2026-12-28 KST · 시작 커밋 a56e83d3와 작업 트리. [구현 범위와 후속 목록](../art/direction/forest-cast-1228/implementation.md) · [판정 경로](../../Tools/playable/forest-cast.json) · [확인한 파일](../../output/verification/forest-cast-1228/source.sha256)의 SHA-256은 `0521cded6f5694346af8f49c45d0052fe791efeb84f0cf7d224120c18d70bd61`이다.

**화면 수정**　본편 표시와 1-1 첫 구역 배경이 대상이다. 편성·피해 판정·저장 형식은 변경하지 않았다. [확인 범위](../workflows/2D-확인-범위.md)에 따라 관련 검사와 임시 원정 한 비율로 한정했다. project-doctor의 unity-client.implement 준비를 확인했다. 프로젝트에 연결한 Unity 6000.4.3f1과 설치된 CLI 1.0.1을 사용했다. editor_ready는 기본 Editor.log가 다른 프로젝트의 것이라고 경고해 경로를 명시한 명령의 결과만 사용했다.

|판정|근거|
|---|---|
|PASS|[C# 컴파일](../../output/verification/forest-cast-1228/compile.json) 오류 0건. 기존 폐기 예정 API 경고가 남았다. ForestActor 셰이더의 예약어 point와 색 변환 헤더 누락을 각각 수정했다. ShaderUtil 오류 없음.|
|PASS|[EditMode 9건](../../output/verification/forest-cast-1228/tests-final.log) 12시 17분. 여섯 적의 반전, 경고 표시 상태와 풀 반환, 초상과 샘플링, 구역 배경 전환, 대원 타격 시점과 쓰러짐·부활. 적별 전용 동작의 시각 판독은 이 검사 범위 밖이다.|
|PASS|[임시 저장 Play](../../output/verification/forest-cast-1228/final-play/report.json) 12시 17분 22초, 4/4단계, 20.9초. 출전 준비, 새 원정, 숲길과 빈손 대원 네 명 및 접근형 적 표시, 드래그 이동 명령. [1920×1080 한 화면](../art/direction/forest-cast-1228/main-battle.png)에서 사마귀의 발을 확인했다. 뒤쪽 안내인의 얼굴이 전령과 겹치는 순간이 있다.|
|PASS|[콘솔](../../output/verification/forest-cast-1228/console.json) 오류 0, [경고](../../output/verification/forest-cast-1228/warnings.json) 5건. 임시 저장 위치 안내 3건과 메모리 없는 깊이 버퍼의 로드·저장 동작 관련 2건이다.|
|NOT_RUN|다른 화면비, 모바일 기기와 성능, 보스전·전체 원정, 전용 모션, 전체 테스트와 독립 마감 검토. 개미는 게임 편성에 없어 EditMode에서만 확인했다. 전체 아트 기준서 승인 지문은 이전 시안 단계의 불일치 상태를 유지했다.|

## 발견과 반영

[최초 실행](../../output/verification/forest-cast-1228/play/report.json)에서도 입력은 통과했지만 하단 초상 카드에 사마귀 다리가 가려졌다. 시안에는 HUD가 없었다. 원정의 초상 크기를 40에서 28로, 하단 여백을 9에서 4로 줄이고 패시브 문구 위치를 카드 높이에 맞췄다. 카메라 투영과 전투 데이터는 유지했다. 두 번째 동일 경로에서 가림이 해소됐다. 워크플로우 갱신 후보인 셰이더 오류 확인과 하단 가림 확인을 [숲길 제작 절차](../workflows/forest-pixel.md)에 반영했다. 별도의 HUD 없는 캡처는 생략한다.

## 활동 기록

12시 05분 51초~12시 09분 42초 프로젝트·전투 경로 확인과 내보내기, ~12시 13분 21초 임포트·조명·대원·적 연결과 셰이더 수정, ~12시 15분 53초 첫 Play와 카드 조정, EditMode 8건, ~12시 17분 50초 원본 추적·모바일 임포트 설정과 추가 배경 전환 검사, 최종 Play, 이후 문서·지문 확인. session_time.py --markdown에 현 요청이 잡히지 않아 Codex 토큰 수는 미집계다. 하위 에이전트와 Claude 호출은 없었다. 장면별 표시 경로를 찾는 데 시간이 걸려 구현 문서에 실제 클래스와 임시 저장 경로를 연결했다.

12시 19분 54초 마무리. 총 14분 3초. PASS 문서 링크와 소스 지문 51개, git diff --check를 확인했다.
