"""Build the private study page from reference sheets. Run from repository root."""
from pathlib import Path
import hashlib,json,base64
from PIL import Image
root=Path('output/reference/bruno-1228')
doc=Path('docs/art/reference/bruno-1228')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def read(p):return json.loads(p.read_text())
def save(p,obj):p.write_text(json.dumps(obj,ensure_ascii=False,indent=2)+'\n')
request='아까보다는 나아졌는데, 캐릭터가 여전히좀 애매해, 이거는 좀 래퍼런스를 여러개 찾아보고 우리랑 적합한것들을 비교분석해보자'
saved=doc/'manifest.json'
if saved.exists() and not (root/"links.json").exists():
 links={a['key']:a['source'] for a in read(saved)['items']}
else:
 links={k:v[1] for k,v in read(root/'links.json').items()}
 links['PK02']=read(root/'pk.json')['results'][0]['screenshotUrls'][2]
manifest=dict(schema='reference-manifest/1',reference=root.name,mode='study',request=request,reply='직접 골라서 비교해줘',retrieved='2026-12-28 KST',items=[])
items=[];urls=[]
for key,name,topic,tag,page,focus,obs,idea,limit in read(doc/'cases.json'):
 path=Path('output/direction/forest-casual-1228/pack.jpg') if key=='BR' else root/('PK02.png' if key=='PK02' else 'full-'+key+'.jpg')
 sheet=root/('board-'+path.stem+'.png')
 with Image.open(path) as im:w,h=im.size;im.verify()
 with Image.open(sheet) as im:assert im.size==(w+24,h+172); im.verify()
 a=dict(key=key,id=key[:2]+'-S001',game=name,topic=topic,tag=tag,source_page=page,source=links.get(key,str(path)),file=str(path),width=w,height=h,sha256=sha(path),focus=focus,sheet=str(sheet),sheet_sha256=sha(sheet),obs=obs,limit=limit)
 a['try']=idea
 if key=='BR':manifest['project']=a
 else:manifest['items'].append(a)
 items.append(a)
 urls.append('data:image/png;base64,'+base64.b64encode(sheet.read_bytes()).decode())
save(saved,manifest)
(root/'index.html').write_text((doc/'view.html').read_text().replace('__DATA__',json.dumps(items,ensure_ascii=False)).replace('__SHEETS__',json.dumps(urls)))
