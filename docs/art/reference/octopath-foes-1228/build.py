"""Build the offline study from locally saved screenshots, without modifying them."""
from pathlib import Path
import json, hashlib, base64, subprocess, sys
from PIL import Image
doc=Path(__file__).resolve().parent
root=doc.parents[3]
out=root/'output/reference'/doc.name
src=out/'collect'
def read(p):return json.loads(p.read_text())
urls={}
if (doc/'manifest.json').exists():
 urls={Path(a['file']).name:a['source'] for a in read(doc/'manifest.json')['items']}
for path in [src/'shots.json',src/'steam.json']:
 if path.exists():urls.update(read(path))
pages={
 'app':('AppMedia','https://appmedia.jp/octopathtraveler2/76511519'),
 'deng':('電撃オンライン','https://dengekionline.com/articles/171738/'),
 's1':('Steam · Square Enix','https://store.steampowered.com/app/921570/OCTOPATH_TRAVELER/'),
 't':('Square Enix','https://www.jp.square-enix.com/octopathtraveler0/system/'),
 'asia':('Square Enix Asia','https://www.square-enix.com/asia/newsportal/en/sg/octopathtraveler0/')}
for n,k in [('02','04-02'),('08','02-08')]:
 urls['t'+n+'.png']='https://www.jp.square-enix.com/octopathtraveler0/assets/img/system/thumb'+k+'.png'
urls['t13.png']='https://www.square-enix.com/asia/newsportal/en/sg/img/13_EN.png'
items=[];pics=[];local=[]
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def add(p):
 with Image.open(p) as im:
  w,h=im.size
  im.verify()
 sheet=out/('board-'+p.stem+'.png')
 if not sheet.exists() or p.stat().st_mtime>sheet.stat().st_mtime:
  subprocess.run([sys.executable,str(root/'.ai/2d-art/tools/sheet.py'),'grid','--candidates','--size',str(h),str(sheet),str(p)],check=True)
 with Image.open(sheet) as im:
  assert im.width>=w+24 and im.height==h+172
  im.verify()
 pics.append('data:image/png;base64,'+base64.b64encode(sheet.read_bytes()).decode())
 return dict(file=str(p.relative_to(root)),width=w,height=h,sha256=digest(p),sheet=str(sheet.relative_to(root)),sheet_sha256=digest(sheet))
for n,(f,part,name,original,kind,tag,box,pair,obs,idea) in enumerate(read(doc/'cases.json'),1):
 key='asia' if f=='t13.png' else next(k for k in pages if f.startswith(k))
 provider,page=pages[key]
 a=add(src/f);x,y,w,h=box
 assert x>=0 and y>=0 and x+w<=a['width'] and y+h<=a['height']
 a.update(id=f'OT-S{n:03}',part=part,game='OCTOPATH TRAVELER '+part,name=name,original=original,kind=kind,tag=tag,box=box,pair=pair,obs=obs,idea=idea,provider=provider,source_page=page,source=urls[f])
 items.append(a)
for f in ['shade','block']:local.append(add(root/f'output/direction/foes-pixel-1228/{f}.jpg'))
manifest=dict(schema='reference-manifest/1',reference=doc.name,mode='study',request='옥토패스 몬스터들을 한번 비교할 수 있게 html 문서를 만들어줄래',retrieved='2026-12-28 KST',items=items,project=local)
(doc/'manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2)+'\n')
if (doc/'view.html').exists():
 data=dict(items=items,images=pics)
 (out/'index.html').write_text((doc/'view.html').read_text().replace('__DATA__',json.dumps(data,ensure_ascii=False)))
