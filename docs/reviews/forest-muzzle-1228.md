# 숲길 발사 위치 · 2026-12-28

[단궁과 화염 지팡이 비교](../../output/verification/forest-muzzle-1228/compare.png)에서 왼쪽부터 단궁 A·B, 화염 지팡이 A·B 순이다. 상단 NOT MEASURED는 소품 형태·색의 자동 평가가 없다는 표시다. 단궁은 한 전투의 같은 순간, 지팡이는 동일 시드 두 실행에서 각각 이동 거리 0인 장면을 사용했다.

숲길 자유 장비 전투의 A에서 슬롯별 무기 그림의 회전과 크기를 적용해 발사 위치를 얻는다. 발사광과 준비 효과는 무기를 따라가고 날아가는 투사체는 처음 표시한 무기 위치를 기억한다. B는 손 근처의 기존 효과를 쓴다. 근접 기본 공격은 무기 끝에 빛을 더했다. 지면 표식, 적중점, 대상 간 연쇄, 회복 연결선, 피해·공격 주기·논리적 비행 속도는 이번 변경 범위 밖이다.

## 확인 기록

2026-12-28 KST, e351aa83과 미커밋 작업 포함. L0 화면 조정. 병행 작업의 투사체 속도와 경로 변경이 적용된 작업 트리에서 검사했다.

| 시각 | 작업과 근거 |
|---|---|
| 20:29:48–20:30:03 | 프로젝트와 Git 상태, 기존 A/B 기준과 관련 코드 확인. |
| 20:30:03–20:32:54 | 슬롯별 위치 조회, 발동 자세, 투사체의 출발 위치와 이펙트 연결, 양방향·복수 장비 회귀 검사 추가. |
| 20:32:54–20:34:44 | 컴파일 PASS. [ForestWeaponTests](../../output/verification/forest-muzzle-1228/ForestWeaponTests.log) 43/43, [SkillFxCanvasTests](../../output/verification/forest-muzzle-1228/SkillFxCanvasTests.log) 6/6 PASS. [Play](../../output/verification/forest-muzzle-1228/play/report.json) 8/8 PASS, 67.3초. 단궁 A→B→A 전환 전후 동일한 영역의 픽셀이 일치했다. 화염탄 첫 화면에서 꼬리가 지팡이를 가려 시각 확인 FAIL. |
| 20:34:44–20:35:52 | A의 화염탄을 작은 불씨로 시작하고 이동한 거리에 따라 커지게 수정. 별도 조준 정보가 없는 즉시 발동 무기는 기존 발사 방향 사용. |
| 20:35:52–20:37:16 | [재컴파일](../../output/verification/forest-muzzle-1228/compile-final.json) PASS, 오류 0·경고 112. [ForestWeaponTests](../../output/verification/forest-muzzle-1228/final-tests.log) 43/43 PASS. [화염 재확인](../../output/verification/forest-muzzle-1228/fire/report.json) 5/5 PASS, 53.2초. 첫 화면에 지팡이 끝의 작은 불씨와 원이 보이고 이동 거리 88 이상에서 꼬리가 생겼다. |
| 20:37:16–20:39경 | [콘솔](../../output/verification/forest-muzzle-1228/end.json) 오류 0·경고 5. 비교 시트와 기록 정리. 약 9분. |

1920×1080 임시 저장에서 발사 직전부터 감속·정지해 확인했다. 다른 무기별 화면, 다른 비율, 전체 테스트, 실기기, 마지막 화염 조정 후 SkillFxCanvasTests 재실행은 NOT_RUN. 지문 목록 SHA-256은 [첫 검사](../../output/verification/forest-muzzle-1228/inputs.sha256) `15781ee0fd67012f87eaa0b385deb1b400eefb52286b90392ec9b838c383b547`, [최종](../../output/verification/forest-muzzle-1228/final.sha256) `6a7a2b5013b9ec7e098a2bd752c065844eacb591de0b341d8a9691719ec9ae35`다.

이전 A/B 확인은 비행 중에 시작해 A의 발사 위치와 무기 그림이 떨어진 점을 놓쳤다. 첫 수정도 발사 위치만 옮겨 긴 불꼬리가 무기를 덮었다. 워크플로우 갱신 후보인 이동 거리 0 확인과 전환 후 같은 프레임 대조를 [숲길 제작 순서](../workflows/forest-pixel.md)에 반영했다. 재출정 비용을 줄이기 위해 같은 전투에서 발사와 비행을 이어서 본다. session_time.py --markdown이 10:42의 다른 요청만 집계해 이번 Codex 토큰은 미집계다. Claude와 하위 에이전트 사용 없음. Unity CLI의 integration-advanced.md, build-run-test.md, playmode-verification-loop.md를 참고했다.
