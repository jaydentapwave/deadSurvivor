"""Bundle the local artwork with the project journal for offline reading."""
from pathlib import Path
import base64,html,re
w=Path(__file__).resolve().parent.parent
p=w/'아트-개발기록.md'
out=w.parents[2]/'output/direction/wardrobe-1227/forestpixel'
out.mkdir(parents=True,exist_ok=True)
data=p.read_text()
for ref in re.findall(r'\]\(([^)]+)\)',data+(w/'forestpixel/README.md').read_text().replace('](','](forestpixel/')):
 assert (w/ref.split('#')[0]).is_file(),ref
def inline(s):
 s=html.escape(s)
 s=re.sub(r'\*\*([^*]+)\*\*',r'<strong>\1</strong>',s)
 def tag(m):
  label,ref=m.groups()
  if 'forestpixel/index.html' in ref:return '<a href="index.html#compare">'+label+'</a>'
  if 'forestpixel/textures.mp4' in ref:return '<a href="textures.mp4">'+label+'</a>'
  return label
 return re.sub(r'\[([^]]+)\]\(([^)]+)\)',tag,s)
def figure(label,ref):
 file=(w/ref).resolve()
 kind='png' if file.suffix=='.png' else 'jpeg'
 src='data:image/'+kind+';base64,'+base64.b64encode(file.read_bytes()).decode()
 return f'<figure><img alt="{label}" src="{src}"><figcaption>{label}</figcaption></figure>'
body=[];table=False;chapter=0
for line in data.splitlines():
 if line.startswith('|'):
  if not table:body.append('<div class="table"><table>');tag='th'
  else:tag='td'
  table=True
  if not line.startswith('|---'):body.append('<tr>'+''.join(f'<{tag}>{inline(v)}</{tag}>' for v in line[1:-1].split('|'))+'</tr>')
  continue
 if table:body.append('</table></div>');table=False
 if not line:continue
 if line.startswith('# '):body.append('<h1>'+line[2:]+'</h1>')
 elif line.startswith('## '):
  chapter+=1
  body.append(f'<h2 id="p{chapter}">{line[3:]}</h2>')
  if chapter==2:body.append(figure('여덟 지역의 전투 구도','../../../output/direction/wardrobe-1227/road/gallery.jpg'))
  if chapter==5:body.append(figure('판재 · 돌쌓기 · 기와 · 나무껍질 · 나이테 · 회벽 · 석재 · 흙','../../../Assets/Game/03.Resources/Art/ForestPixel/Palette.png'))
 elif line.startswith('!['):
  label,ref=re.fullmatch(r'!\[(.*?)\]\((.*)\)',line).groups()
  body.append(figure(label,ref))
  if chapter==1:body.append(figure('대원 의상실에서 작업복 염색 비교','../../../output/direction/wardrobe-1227/outfit.jpg'))
 elif line.startswith('[') and '·' in line and 'forestpixel/' not in line:continue
 else:body.append('<p>'+inline(line)+'</p>')
page='''<!doctype html><html lang="ko"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>백팩 스쿼드 · 아트 개발 기록</title><style>
*{box-sizing:border-box}body{margin:0;background:#11191c;color:#e2e6df;font:16px/1.75 -apple-system,"Apple SD Gothic Neo",sans-serif;word-break:keep-all}
nav{position:sticky;top:0;display:flex;flex-wrap:wrap;gap:8px 20px;align-items:center;background:#10191af5;padding:14px 5%;font-size:14px;border-bottom:1px solid #93afa233}nav b{margin-right:auto;color:#ffe1a2;letter-spacing:.1em}a{color:#edc17a;text-underline-offset:5px}nav a{text-decoration:none}main{width:min(1000px,92%);margin:48px auto 80px}h1,h2{letter-spacing:-.045em;line-height:1.35}h1{font-size:clamp(28px,4.2vw,46px)}h2{margin-top:68px;padding-top:24px;border-top:1px solid #55706b;font-size:28px;color:#f4d5a2;scroll-margin-top:92px}p{max-width:915px}figure{margin:26px 0}img{width:100%;display:block;border-radius:9px}figcaption{color:#adc1b8;font-size:14px;margin-top:6px}.table{overflow:auto}table{width:100%;border-collapse:collapse;font-size:15px;min-width:600px}td,th{padding:14px;text-align:left;border-bottom:1px solid #374b48}th{background:#273838;color:#ffe1a2}td:first-child{min-width:144px;color:#f1cc8e}#p5+figure img{image-rendering:pixelated}@media print{nav{display:none}body{background:white;color:black}h2,td:first-child,th,figcaption{color:#333}figure,tr{break-inside:avoid}}
</style><nav><b>BACKPACK SQUAD</b><a href="#p1">대원</a><a href="#p2">전투 구도</a><a href="#p3">3D 제작</a><a href="#p4">실행</a><a href="#p5">재질</a><a href="index.html#compare">전후 비교 ↗</a></nav><main>'''
(out/'journal.html').write_text(page+'\n'.join(body)+'</main></html>')
print('chapters',chapter,'images',sum('<figure>' in i for i in body))
