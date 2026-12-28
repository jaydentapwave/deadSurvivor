# 숲길 대원 관절 모션 시험 · 2026-12-28

[로컬 비교 화면](../../../../output/direction/forest-rig-1228/index.html) · [타격 캡처](../../../../output/verification/forest-rig-1228/impact.png) · [이전 팔 겹침 분석](../../../reviews/forest-motion-1228.md)

짐꾼과 전령의 원본은 Assets/Game 안의 ForestCast/fp_porter.png, fp_courier.png다. 1-1 숲길을 배경으로 빈손과 기존 색을 유지했다. 정식 도입을 결정하기 전 로컬 평가용이다. 본편과 기존 시트는 그대로 유지한다.

## 비교 방법

왼쪽에 이전 전신 시트, 오른쪽에 새로 보정한 시트를 놓는다. 공격 여섯 번째 자세를 누르면 215ms에서 멈춘다. ‘보정 전과 비교’로 왼쪽에 관절 변환 직후의 결과를 놓는다. 뼈대는 해당 시점의 관절 위치를 선으로 연결한 표시다. ‘두 대원 함께’에서 같은 동작을 다른 체형에 적용한 결과를 확인한다. 기본 속도는 관찰용 0.5배다. 공격 종료 후 반복을 위해 350ms 쉰다.

## 구현 범위

- [parts.cjs](parts.cjs)에서 체형별로 픽셀 경계, 관절 위치, 숨는 면을 지정한다. 원본에서 팔과 소매를 분리하고 가려진 안쪽 면을 채운다. 눈 감기만 머리 교체로 처리한다.
- [motion.cjs](motion.cjs)에서 같은 15개 관절과 루트, 같은 포즈와 타이밍을 쓴다. 팔다리 길이와 보행 중심에 맞춰 로컬 키를 두 세트로 계산한다. 두 번째 대원에서도 원화 분리와 피벗 설정은 필요하다. 별도의 제작 시간 절감률은 측정하지 않았다.
- [build.cjs](build.cjs)가 각 대원의 JSON과 아틀라스를 기록하고 공식 Spine Core 4.2.121로 다시 읽어 뼈대 행렬과 슬롯을 계산한다. 프로젝트 전용 최근접 픽셀 샘플러로 96×88에 그린 다음 [polish.cjs](polish.cjs)에서 손끝, 발목, 어깨끈과 관절 틈을 픽셀 단위로 정리한다. 원본과 보정본을 모두 보관한다. HTML은 결과 프레임을 재생한다.
- 런타임 시험 파일은 [짐꾼](../../../../output/direction/forest-rig-1228/porter/porter.json)과 [전령](../../../../output/direction/forest-rig-1228/courier/courier.json) 폴더에 각각 JSON, atlas, PNG, images로 담았다. 편집기에서 만든 .spine 프로젝트는 없다. 픽셀 보정은 시트에만 적용된다. 보정한 시트의 0~7은 대기, 8~19는 걷기, 20~31은 공격이다. 기존 본편의 프레임 번호와 다르므로 그대로 대체할 수 없다.

## 재현

프로젝트 루트에서 실행한다. 설치는 이 로컬 평가 폴더에만 한다. [Spine 사용 조건](https://esotericsoftware.com/spine-runtimes-license)은 제품 적용 전에 별도로 확인한다.

```sh
W=output/verification/forest-rig-1228
D=docs/art/direction/forest-rig-1228
npm install --prefix "$PWD/$W" --cache "$PWD/$W/.npm" --ignore-scripts --no-audit --no-fund @esotericsoftware/spine-core@4.2.121 pngjs@7
node "$D/build.cjs"
for k in porter courier; do
  /usr/bin/python3 .ai/2d-art/tools/frames.py holes --ref "$W/$k/ref.png" "$W/$k"/f*.png
  /usr/bin/python3 .ai/2d-art/tools/exposed.py check --luma-max 60 --ref "$W/$k/ref.png" "$W/$k"/f*.png
done
NODE_PATH="$PWD/output/verification/range-html-1224/node_modules" node "$D/check.cjs"
```

## 검증과 회고

2026-12-28 KST 12시 51분 26초 시작. 12시 52분 19초까지 원본·도구 확인, 12시 54분 43초까지 파츠와 공통 동작 및 런타임 연결, 12시 56분 40초까지 틈과 윤곽 수정, 12시 58분 51초까지 HTML 재생과 수치 확인, 이후 기록 정리. [소스 지문](../../../../output/verification/forest-rig-1228/source.sha256)

- PASS. 두 대원의 기본 자세가 각각 원본 RGBA와 일치한다. [접지·복귀·뼈대 대조](../../../../output/verification/forest-rig-1228/metrics.log)에서 64칸 모두 바닥선과 40색 이내를 확인했다. 공격 중 손 기준점의 연속 샘플 간 가로 이동 최댓값은 짐꾼 15.07px, 전령 15.02px이다. 직전 시트는 36px이었다. 공격을 8장에서 12장으로 바꿨고 측정 기준점과 프레임 간격도 달라서 속도 개선율로 환산하지 않는다.
- FAIL 후 수정. 처음엔 짐꾼 27칸, 전령 15칸에서 부위 분리 또는 구멍 증가가 있었다. 발목 뒤와 어깨끈 보강 후 각각 13칸과 0칸이었다. 남은 짐꾼의 틈은 머리가 앞으로 나올 때 배낭 윗부분에 남는 1픽셀이었다. 보정 범위를 그 경계까지 올리고 회전한 팔과 다리의 아래쪽 윤곽을 정리했다. 최종 holes는 [짐꾼](../../../../output/verification/forest-rig-1228/porter.holes)과 [전령](../../../../output/verification/forest-rig-1228/courier.holes) 모두 PASS.
- BLOCKED. 기준서 승인 이력이 현재 본문과 달라 자동 기준 로딩이 중단됐다. 승인 기록은 수정하지 않았다. 별도 진단으로 현재 기준서의 luma_max 60을 명시한 exposed 검사에서 [짐꾼](../../../../output/verification/forest-rig-1228/porter.log)과 [전령](../../../../output/verification/forest-rig-1228/courier.log) 모두 PASS. 최초 윤곽 검사에서 각각 4칸, 11칸이 초과했다. 정식 미술 승인으로 간주하지 않는다.
- PASS. [로컬 HTML 조작](../../../../output/verification/forest-rig-1228/check.log)에서 재생과 정지, 215ms 타격, 관절 표시, 확대와 보정 전환, 두 대원과 모바일 폭을 확인했다.
- NOT_RUN. Spine 편집기 저장·재임포트, 실시간 Unity 적용, 실기 성능, 독립 미술 판정. 걷기에서 다리가 겹칠 때 무릎과 신발 구분이 약하고 타격 시 배낭 옆면 명암이 단순하다. 이 결과로 구매를 확정하지 않는다.
- 워크플로우 갱신 후보인 원본 복원과 보정 전후의 구분을 [숲길 절차](../../../workflows/forest-pixel.md)에 반영했다. 이 실험은 별도 Unity 실행을 생략한다. session_time.py --markdown에 현재 요청이 없어 토큰 미집계. 하위 에이전트 및 Claude 호출 없음.

## 대원 다섯 명 · 6동작 확장 시험

[연속 재생](../../../../output/direction/forest-party-rig-1228/index.html) · [전원 타격](../../../../output/verification/forest-rig-1228/party/party.png) · [안내인](../../../../output/verification/forest-rig-1228/party/guide.png) · [무릎 꿇기](../../../../output/verification/forest-rig-1228/party/kneel.png)

짐꾼·안내인·채집가·전령과 예비 대원 솔을 전원 모드로 시작한다. 솔은 대응하는 전투 시트가 없어 보정 전후만 비교한다. 전투 대원 네 명의 이전 시트는 유지한다. 각자 54칸으로 대기 0~7, 걷기 8~19, 공격 20~31, 피격 32~37, 쓰러짐 38~45, 일어나기 46~53이다. 기존 두 명 시험 재현은 앞의 명령을 사용한다. 확장판은 다음과 같이 별도로 만든다.

```sh
D=docs/art/direction/forest-rig-1228
W=output/verification/forest-rig-1228/party
node "$D/build.cjs" --party
NODE_PATH="$PWD/output/verification/range-html-1224/node_modules" node "$D/party-check.cjs"
for k in porter courier guide gatherer sol; do
  /usr/bin/python3 .ai/2d-art/tools/frames.py holes --ref "$W/$k/ref.png" "$W/$k"/f*.png
  /usr/bin/python3 .ai/2d-art/tools/exposed.py check --luma-max 60 --ref "$W/$k/ref.png" "$W/$k"/f*.png
done
```

2026-12-28 KST 13시 05분 43초 시작. 13시 07분 10초까지 추가 대원 파츠와 동작, 13시 07분 46초까지 연결·접지, 13시 08분 31초까지 전원 화면, 13시 09분 27초까지 동작 전환·입력 및 옷 안쪽 보정. 약 4분. [지문](../../../../output/verification/forest-rig-1228/party/source.sha256) · [자동 확인](../../../../output/verification/forest-rig-1228/party/check.log)

- FAIL 후 수정. 솔의 걷기 6칸에서 손 가장자리가 분리되어 먼 팔 경계를 조정했다. 솔의 뒷발 높이와 채집가의 옷자락이 바닥선과 1픽셀 차이가 나서 발 위치와 하단을 보정했다. 채집가가 무릎을 꿇은 마지막 칸과 일어나는 첫 칸의 불일치는 키 시각에 더했던 미세한 시간 오차를 없애고 런타임과 같은 단정도 시각을 사용해 수정했다.
- PASS. 270칸 접지, 원본 복원, 복귀와 무릎 자세 연결, holes와 별도 진단용 exposed 검사, HTML 자동 전환과 6동작, 타격 시각, 키 입력, 390px 화면 폭. 솔은 원본 정지 자세와 비교했다.
- BLOCKED. 종전 승인 본문 불일치로 정식 자동 미술 판정은 미완료다. NOT_RUN. 편집기 및 본편 적용, 독립 미술 검토, 실기 성능. 전원 동작 타이밍이 같고 걷기 중 다리가 포개지는 한계가 있다.
- 워크플로우 갱신 후보인 두 클립 사이의 자세 일치 확인을 숲길 절차에 반영했다. 별도 전투 재실행은 생략한다. session_time.py 집계에 이번 요청은 없어 토큰 수 미집계. 별도 에이전트와 Claude 호출 없음.
