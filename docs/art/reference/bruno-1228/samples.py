"""Read small color samples in original screenshot coordinates. Does not edit images."""
from pathlib import Path
from PIL import Image
from collections import Counter
from colorsys import rgb_to_hsv
import json
folder=Path(__file__).parent
data=json.loads((folder/'manifest.json').read_text())
# left,top of 7 x 7 sample (5 x 5 for SK). Dark boundary sample is around the face or the hair.
samples=[
('머리',(620,451),(653,470),2),
('머리',(645,382),(610,400),3),
('머리',(148,241),(162,244),1),
('배낭',(558,898),(636,790),5),
('두건',(1112,563),(1084,564),2),
('모자',(991,667),(945,684),3),
('머리',(983,431),(958,430),2),
('머리',(635,472),(618,479),2)]
def sample(im,pt,n,edge=False):
 x,y=pt
 p=[im.getpixel((i,j)) for i in range(x,x+n) for j in range(y,y+n)]
 lum=lambda rgb:sum(a*b for a,b in zip(rgb,(.2126,.7152,.0722)))
 if edge:p=sorted(p,key=lum)[:len(p)//2]
 c=Counter(tuple(k//16*16+8 for k in v) for v in p).most_common(1)[0][0]
 hexval=lambda v:'#%02X%02X%02X'%v
 _,s,v=rgb_to_hsv(*[a/255 for a in c])
 return hexval(c),hexval(min(p,key=lum)),round(s*100),round(v*100)
rows=[]
for item,(name,p,e,width) in zip([data['project']]+data['items'],samples):
 im=Image.open(folder.resolve().parents[3]/item['file']).convert('RGB')
 n=5 if im.width==1280 and item['key']=='SK06' else 7
 color,_,sat,v=sample(im,p,n)
 mode,dark,*_=sample(im,e,n,True)
 h=item['focus'][2]
 rows.append(f"|{item['id']}|{h}px · {100*h/im.height:.1f}%|{name} {p} {color}|{sat} · {v}|{e} {mode} / {dark}|{width}px · {100*width/h:.1f}%|")
print('\n'.join(rows))
