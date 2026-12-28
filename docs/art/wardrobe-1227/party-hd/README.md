# 원정대 네 명의 HD-2D 시안

2026-12-27 · FP1 후속 외형 후보 · [비교 페이지](../../../../output/direction/wardrobe-1227/party-hd/index.html) · [전신 시트](../../../../output/direction/wardrobe-1227/party-hd/candidates.png) · [입력·출력 지문](SHA256)

[원본 네 명](../../reference/hd-pixel-1227/images/roster.png)과 [남성 A조](../../reference/hd-pixel-1227/images/men-A.png)를 순서대로 image_gen에 넣었다. Unity Hero0~3 순서로 남성 A조 두 번째, 분홍 곱슬, 보라 장발, 은발 단발을 배치했다. 얼굴, 머리 장식과 색을 식별 기준으로 삼았다. 직업·장비 규칙 변경 없음.

- [A 원정복 지시문](A.txt) · 큰 머리와 넓은 옷 면, 가방과 부츠 위주. 전투 거리에서 분홍 머리의 표정과 망토 색을 알아보기 쉽다. 실제 몸은 기존보다 길어졌다.
- [B 전투 자세 지시문](B.txt) · 검, 물약, 지팡이, 활을 예시로 넣었다. 대형을 확대하면 무게 중심과 준비 동작이 잘 드러난다. 작게 보면 은발 대원의 활과 야영지 바닥의 명도가 비슷하고 분홍 대원의 병이 작다. 활시위와 손의 그립은 정식 장비 분리 때 다시 그려야 한다.
- 제안 · B의 몸과 자세에 A의 얼굴 비중을 조금 더하고 배낭·손·장비를 분리한다. 현재 두 PNG에는 의상과 장비가 함께 그려져 있다. 비례와 장비가 동시에 달라진 두 방향의 비교이며 두 요인의 효과를 분리해서 측정한 결과는 아니다.

## 확인과 재현

Unity 6000.4.3f1 편집 모드에서 [PartyLook.cs](PartyLook.cs)를 unity-cli 및 unity-pipeline scripts.md의 script run으로 메모리에서 실행한다. 진입점은 PartyLook.Main이다. 출력 폴더에 [페이지](index.html)를 복사한다. 전신 비교는 루트에서 아래 명령으로 만든다.

```sh
/usr/bin/python3 .ai/2d-art/tools/sheet.py grid output/direction/wardrobe-1227/party-hd/candidates.png docs/art/wardrobe-1227/party-hd/A.png docs/art/wardrobe-1227/party-hd/B.png --candidates --size 480
```

- PASS · 23시 09~15분 KST. 시작 HEAD b55984ae. project-doctor configured. 두 투명 PNG는 1774×887. 기존 대원 카드의 보이는 높이 약 462/600에 맞췄다. 4인 정면과 같은 시점의 2.75배 확대. ForestPixel, PixelCamp, PixelHarbor 세 곳에서 기존·A·B 모두 18장 렌더 후 시트로 열람했다. 대원 간 분리와 발 위치, 무기 경계를 확인했다. 편집기 임시 코드 컴파일 진단 0건. 실행 전후 콘솔은 기존 오류 4개와 커서 5236 유지, 추가 오류 0건. 기존 프로젝트 및 장면 저장 없음.
- PASS · 브라우저에서 전신, 항구, 원정대 확대, 전투 거리, 비교선 32→33을 확인했다. 지문 목록 SHA256 8045066e3f8ca2b8222d37cbee85c7f9fa44e9dce37bfbd19fb26b177252fa58.
- NOT_RUN · 채택용 identity 수치 검사, 독립 리뷰, 본편 Play, 장비 교체와 애니메이션. 이 단계는 그림체 후보 비교다. 기존 캐릭터 규격을 갱신하지 않았다. 수호수는 크기 비교용 기존 모델이다.
- 워크플로우 갱신 후보 반영 · B에서 인접한 검 끝과 머리, 지팡이와 망토의 가로 범위가 일부 겹친다. 지시문상 같은 폭이어도 실제 외곽을 읽고 높이별로 UV 경계를 나눴다. 비교선 초기값도 대형을 따라 다르게 두었다. 다음 후보는 새 원본 기준으로 경계를 다시 잰다. 기존 광원과 발 위치 확인에 같은 장면의 재생 영상 재생성은 생략한다.
- 시간 · 23시 09분 40초부터 약 6분. 입력 검토와 두 방향 설계 약 1분, 병렬 생성 약 86초, 외곽 확인과 Unity 약 1분 30초, 페이지·검증·기록 약 2분. Tools/Harness/session_time.py --markdown에 이번 Codex 토큰 미집계. Claude·하위 세션 없음.
