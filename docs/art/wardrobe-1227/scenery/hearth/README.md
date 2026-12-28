# 숲의 문턱 · 마을 앞 전투 구도

[장면 전환](../../../../../output/direction/wardrobe-1227/hearth/index.html) · [배경](../../../../../output/direction/wardrobe-1227/hearth/village.png) · [두 명](../../../../../output/direction/wardrobe-1227/hearth/encounter.png) · [네 명](../../../../../output/direction/wardrobe-1227/hearth/squad.png) · [12초 영상](../../../../../output/direction/wardrobe-1227/hearth/forest.mp4)

- 요청은 옥토패스 트래블러 숲속 마을 앞 전투를 기준으로 시점과 연출을 바꾸는 것이다. [비교 문서](../../../../../output/reference/field-study-1227/field-guide.html)의 OT-S005에서 화면 아래의 흙바닥, 사선 빛, 뒤로 물러난 집과 인물의 좌우 대치를 관찰했다. 접지점 두 곳의 세로 차이는 표본에서 약 6.9%다.
- 새 시안은 1920×1080 화면에서 두 대원의 발 기준점을 y=767, 774에, 수호수의 발 기준점을 y=838에 두었다. 차이는 6.6%와 5.9%다. 기존 대원 키 약 9~10%를 유지했다. 숲의 수호수는 큰 적을 상정한 연출용 멧돼지다. 1-1 실제 웨이브 변경은 없다.
- [마을 원화](clearing.png)와 [수호수](guardian.png)는 각각 [마을 지시문](clearing.txt), [수호수 지시문](guardian.txt)에서 생성했다. 타 게임 화면을 생성 입력으로 사용하지 않았다. 원화 크기는 1672×941이며 조명·인물 합성은 1920×1080으로 렌더링했다. HTML에서 연출을 끄면 후처리와 환경 동작이 꺼진다. 원화에 그려진 빛줄기와 인물 그림자는 남는다.
- 출력 재생성은 프로젝트 루트에서 `node docs/art/wardrobe-1227/render-hearth.mjs --video`를 실행한다. 이전 풍차 시안의 @napi-rs/canvas 0.1.80과 ffmpeg를 사용한다. HTML은 단독으로 연다.

## 확인 기록

2026-12-27 KST · 1b39bc64 · [파일 지문](../../../../../output/direction/wardrobe-1227/hearth/SHA256)

- PASS · Chrome에서 배경만, 두 명·네 명, 연출 전환, 정지와 재생 확인. PNG 세 장, 1920×1080 30fps 무음 MP4 360프레임과 [네 시점](../../../../../output/direction/wardrobe-1227/hearth/film.png) 확인.
- 첫 렌더에서 그림자가 발 앞쪽으로 길게 내려가고 안개에 지붕이 묻혔다. 그림자 투영 방향을 오른쪽 뒤로 바꾸고 후경 흐림과 안개 농도를 낮췄다. 워크플로우 갱신 후보를 이 절에 반영했다. 다음 구도에서도 원화와 최종 렌더 비교 때 지붕 윤곽과 발 위치를 함께 보고 별도 확대 비교는 중복하지 않는다.
- NOT_RUN · Unity 지형과 이동, 인물 공격·피격·걷기, HUD, 모바일 실기, 전체 화면과 PNG 다운로드. 마을 안개·창빛·빛줄기·먼지와 수호수의 입김을 움직였다.
- 20시 58분 12초~21시 03분 25초 약 5분 13초. 원본 확인과 생성 1분 24초, 렌더링과 표시 화면 2분 44초, 확인 및 기록 1분 5초. session_time.py는 별도 Claude 세션이어서 제외했다. 본체 토큰 미집계, 하위 세션 없음.
