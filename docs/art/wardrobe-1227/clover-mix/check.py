from pathlib import Path
from PIL import Image
import numpy as np
d=Path(__file__).parent
scenes=sorted(d.glob('*Pixel*.png'))
scenes=[f for f in scenes if '-' not in f.name]
fail=0
for f in scenes:
    a=np.asarray(Image.open(f))
    assert a.shape==(1080,1920,3)
    base=a[580:860,320:992]
    def load(i):return np.asarray(Image.open(d/(f.stem+'-'+str(i)+'.png')))
    pieces=[load(i) for i in range(1,31)]
    masks=[]
    for b in pieces:
        m=b[:,:,3]>0
        y,x=np.where(m)
        assert x.min()>0 and y.min()>0 and x.max()<671 and y.max()<279 and np.all(b[:,:,3][m]==255)
        masks.append(m)
    overlaps=np.sum(np.any(np.array(masks).reshape(2,15,280,672),axis=1).sum(axis=0)>1)
    fail+=overlaps
    print(f.stem,'overlap',overlaps,end=' ')
    for k,code in enumerate(['1231','2312']):
        expected=load(31+k)[:,:,:3]
        pred=base
        for j,v in enumerate([code[:2],code[2:]]):
            idx=j*15+int(v,4)-1
            pred=np.where(masks[idx][:,:,None],pieces[idx][:,:,:3],pred)
        px=np.sum(np.any(pred!=expected,axis=2))
        fail+=px
        print(code,px,end=' ')
    print()
print(len(scenes),'maps',fail,'differing pixels')
assert len(scenes)==9 and fail==0
