"""Run with /usr/bin/python3 from project root. Never modify downloaded screenshots."""
from pathlib import Path
import hashlib,json
from PIL import Image
from collections import Counter
D=Path('docs/art/reference/crew-study-1228')
P=Path('output/reference/crew-study-1228')
V=Path('output/direction/wardrobe-1227/crew-study')
data=json.loads((D/'notes.json').read_text())
urls=json.loads((P/'urls.json').read_text())
request="개성은 있는데, 뭔가 호불호가 너무 갈리는 개성이야 모두가 좋아할만한 형태가 좋은데, 한번 우리 배경에 어울릴만한 게임들의 캐릭터들은 한번 찾아보고 래퍼런스를 찾아보자"
man={'schema':'reference-manifest/1','reference':P.name,'mode':'study','request':request,'retrieved':'2026-12-28 KST','items':[]}
def sha(path):return hashlib.sha256(path.read_bytes()).hexdigest()
lines=['# 작은 얼굴과 큰 풍경','',f'사용자 요청　“{request}”','',
'[비교 화면](../../../../output/direction/wardrobe-1227/crew-study/index.html) · [출처와 원본 지문](manifest.json) · 2026-12-28 · 방향 탐색','',
'## 제안','',
'짧은 두 등신에 가까운 여행자로 시작하자. 얼굴의 위쪽을 덮는 머리 덩어리와 밝은 볼, 어두운 옷깃이 작은 화면에서 세 층으로 보이게 한다. 네 명에게 공통으로 둥근 배낭 덮개를 주고 그 위로 한 가지만 보이게 한다. 예를 들어 지도통, 접은 우산, 묶은 빵, 새 깃펜이다. 배낭을 바꿔도 인물을 구분하는 단서는 이마가 열린 방향과 기본 자세에 둔다. 모두에게 호감을 준다는 검증이나 채택은 아직 없다.','',
'## 우리 배경의 조건','',
'숲은 어두운 나무와 사선 빛, 풍차는 밝은 밀과 흙길, 돌다리는 푸른 잿빛 돌과 역광이다. 머리와 바닥을 같은 색으로 뭉개지 않게 하고 옷에는 넓고 흐린 면, 금속 잠금쇠에만 작은 반짝임을 준다. 아래 표는 인물이 설 자리 근처의 바닥색이다. 1920×1080에서 왼쪽 위 기준 (550,740)부터 64×64의 RGB를 채널별 16단위로 묶어 가장 잦은 구간의 중심값을 썼다.','',
'|지역|영역 대표색|주의할 부분|','|---|---|---|']
man['project']=[]
for k,name,note in [('forest','숲 마을','검은 머리 끝과 나무 그늘'),('mill','풍차 들판','금발과 밀밭의 밝기'),('bridge','돌다리','회색 신발과 바닥의 경계')]:
 src=Path('docs/art/wardrobe-1227/forestpixel/baseline/wide.png') if k=='forest' else V.parent/'regions'/k/'wide.png'
 with Image.open(src) as im:
  assert im.size==(1920,1080)
  pix=im.convert('RGB').crop((550,740,614,804)).getdata()
  color=Counter(tuple(v//16*16+8 for v in c) for c in pix).most_common(1)[0][0]
 lines.append('|'+name+'|#%02X%02X%02X'%color+'|'+note+'|')
 man['project'].append(dict(name=name,file=str(src),sha256=sha(src),sheet=k+'.png'))
lines+=['','## 공식 화면에서 본 것과 해석','',
'인물 키는 두 장면에 각각 등장하는 한 사람을 머리 장식 끝부터 발까지 눈으로 읽은 추정값이다. 원래 화면 높이 1080 기준이며 모자와 자세 때문에 오차가 있다. 같은 배율을 맞춘 실험은 아니다. 원본은 Steam에 게시된 제작사 제공 화면이다. 옥토패스 1편 두 장은 12월 27일 확보한 원본과 지문을 다시 대조했다.']
for pre,appid,title,tag,obs,note,*shots in data:
 page='https://store.steampowered.com/app/'+str(appid)+'/'
 lines+=['',f'### [{title}]({page}) · {tag}','',f'**관찰**　{obs}','','|근거|장면|인물 키 추정|세부 관찰|','|---|---|---|---|']
 for i,(k,loc,x,y,w,h,seen) in enumerate(shots,1):
  p=P/(k+'-big.jpg');source=urls[k]['path_full'];ident=f'{pre}-S{i:03d}'
  with Image.open(p) as im:assert im.size==(1920,1080);im.verify()
  with Image.open(V/(k+'.png')) as sheet:assert sheet.size==(1944,1252)
  man['items'].append(dict(id=ident,game=title,title=loc,source=source,source_page=page,file=str(p),width=1920,height=1080,sha256=sha(p),focus_xyw=[x,y,w],height_estimate=h,sheet=k+'.png',obs=seen))
  lines.append(f'|[{ident}]({source})|{loc}|약 {h}px · {h/10.8:.1f}%|{seen}|')
 lines+=['',f'**제안**　{note}']
lines+=['','## 다음 시안을 위한 메모','','- 우선 CQ와 LW에서 체형과 표정을 보고 OT의 발밑 명암을 적용한다. SO처럼 햇빛이 강한 밀밭에서는 얼굴 바로 아래의 명암도 함께 확인한다. 다른 게임의 고유 인물, 문장, 장비, 배치와 건물을 가져오지 않는다.',
'- 새 그림용 표현 후보는 “compact two-head-tall human travelers, soft open cheeks, simple vertical eyes, distinct hair masses, slim short limbs, small rounded satchel, one tool above the flap, muted chromatic shadows, warm rim on hair, grounded feet”이다.',
'- 제외 후보는 “full-face masks, doll seams, anthropomorphic packs, oversized props, thick uniform black outlines, glossy plastic skin”이다.',
'- 촬영 각도와 포즈가 다르다. 방향 수, 좌우 반전, 동작, 실제 구현은 미확인이다. 압축 화면의 선 굵기와 색은 제작용 수치로 확정하지 않았다. 개별 스프라이트 채색이나 애니메이션 측정은 이번 비교 대상 밖이다.',
'- 출처는 관찰용으로만 둔다. 생성 입력, 본편 데이터, 외부 공유에는 쓰지 않는다. [확인 기록](check.md)도 함께 남겼다.']
(D/'캐릭터-관찰.md').write_text('\n'.join(lines)+'\n')
assert len(set(r['sha256'] for r in man['items']))==16
(D/'manifest.json').write_text(json.dumps(man,ensure_ascii=False,indent=2)+'\n')
(V/'index.html').write_text((D/'view.html').read_text().replace('/*NOTES*/[]',json.dumps(data,ensure_ascii=False)))
