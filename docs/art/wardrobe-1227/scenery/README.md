# 원정지 배경 4종

2026-12-27 KST · d17095fb · [대원 의상실](../README.md) · [전장 미리보기](../../../../output/direction/wardrobe-1227/index.html#field) · [원본 ZIP](../../../../output/direction/wardrobe-1227/backgrounds/fields.zip)

[숲속 다리 시안](../../reference/hd-pixel-1227/images/bridge.png)의 색과 깊이 표현을 참고했다. 각 장면은 image_gen으로 따로 제작한 1672×941 단일 PNG다. 지역 이름과 순서는 비교용이다.

| 시안 | 화면에서 비교할 점 | 지시문 |
|---|---|---|
| [A 풍차 들판](../../../../output/direction/wardrobe-1227/backgrounds/A.jpg) | 들판 1-1의 첫 후보. 누런 흙길·초록 나무·파란 하늘의 구분이 선명하다. 밝은 복장과 바닥의 대비는 낮다. | [meadow](meadow.txt) |
| [B 달빛 호수](../../../../output/direction/wardrobe-1227/backgrounds/B.jpg) | 은발과 분홍 머리가 어두운 돌바닥에서 잘 보인다. 보라색 옷은 어두운 구간에서 일부 묻힌다. | [lake](lake.txt) |
| [C 단풍 산사](../../../../output/direction/wardrobe-1227/backgrounds/C.jpg) | 누각과 단풍을 양끝에 두고 가운데를 안개로 비웠다. 붉은 효과는 잎과 구분이 필요하다. | [maple](maple.txt) |
| [D 설원 항구](../../../../output/direction/wardrobe-1227/backgrounds/D.jpg) | 등대와 범선 사이에 차가운 산과 따뜻한 창빛이 보인다. 부두 바닥은 네 장 중 가로선이 가장 뚜렷하다. | [harbor](harbor.txt) |

## 구현과 검증

- 네 명 모드에서는 의상실의 대원을 가장 오른쪽에 놓고 다른 세 명은 중복을 피해서 구성한다. 각 대원의 실제 신발 위치를 그림자 중심에 맞췄다. 모아보기는 같은 대원과 발 위치를 네 배경에 반복한다. [비교 화면](../../../../output/direction/wardrobe-1227/backgrounds/squad.jpg) · [한 명](../../../../output/direction/wardrobe-1227/backgrounds/solo.jpg) · [의상실](../../../../output/direction/wardrobe-1227/backgrounds/closet.jpg)
- PASS · Chrome에서 전장 네 곳과 배경만·한 명·네 명 전환, 모아보기, 의상실 복귀를 확인했다. JS 구문 검사, HTML 빌드, sheet.py grid --candidates 4장 표시, ZIP 무결성과 [파일 지문](../../../../output/direction/wardrobe-1227/backgrounds/SHA256)을 확인했다.
- FAIL → PASS · 첫 의상실 복귀에서 큰 이미지 주소를 CSS 변수로 전달하자 배경이 표시되지 않았다. 요소의 backgroundImage로 직접 지정하고 재실행해 호수와 산사에서 확인했다. 이번에 반영한 작업 순서 개선은 배경을 바꿀 때 별도 시험 대신 기존 전환 확인에서 의상실 복귀까지 한 번에 보는 것이다.
- NOT_RUN · Unity 적용, 실제 전투와 HUD 겹침, 모바일 실기, 다운로드 버튼을 통한 PNG 저장. HTML 장면은 합성 미리보기이며 원본에 깊이 레이어와 충돌 데이터는 없다.
- 16시 06분 45초~16시 14분 약 7분 15초. 기준 확인·그림 네 장 약 4분, 화면 연결 약 1분 30초, 브라우저 확인·수정 약 1분 10초, 패키지·기록 약 35초. session_time.py 집계가 다른 Claude 세션이라 제외했다. Codex 본체는 미집계이며 하위 세션은 쓰지 않았다.
