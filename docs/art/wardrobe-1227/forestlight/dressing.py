"""Overhanging boughs, climbing plants, stumps, leaf litter and lanterns."""
from geometry import *
r=random.Random(2475)
j=r.uniform
sel=r.choice

def leaf(x,y,z,w,dy,tint,a,kind=19):
 dx=w*cos(a)
 dz=w*sin(a)
 field.quad([(x-dx,y,z-dz),(x+dx,y,z+dz),(x+dx+w*.51,y+dy,z+dz+.013),(x-dx+w*.51,y+dy,z-dz+.013)],tint,kind,(.1,.77,-.53))

def dress(h,box,limb):
 def spray(x,y,z,R,count,scale,colors):
  for n in range(count):
   a=j(0,pi*2); b=j(.18,1.03)
   dx=cos(a)*b; dz=sin(a)*b
   dy=j(-.41,.5)-b*b*.32
   w=j(.039,.117)*scale
   leaf(x+dx*R,y+dy*R,z+dz*R,w,w*j(1.26,2.51),col(sel(colors),j(.71,1.1)+dy*.42),j(-1.17,1.17))
 # A break in the forest canopy over the path
 for side in [-1,1]:
  X=side*10.41
  for idx in range(4):
   z=3.46+idx*1.01
   y=4.63+idx*.52
   length=j(3.1,5.62)
   shape('post',(X-side*length*.42,y+.73,z),(.236,length+.31,.303),'493326',tag=5,lean=side*1.2)
   for n in range(6):
    d=(.13+n*.171)*length
    x=X-side*d
    yy=y+d*.38
    spray(x,yy+.31,z,j(.61,1.01),61,1.07,['243823','25432c','2f502d','4e5e26','62702d'])
    if n%2==0:
     for m in range(r.randrange(4,12)):
      leaf(x+.066*sin(m*.94),yy-.093*m,z-.482,.079,.14,col('728135',j(.54,1.04)),j(-.76,.76))
  # Raised roots and shelf fungi
  for n in range(11):
   x=X+j(-.48,.5)
   z=j(4.05,5.24)
   shape('trunk',(x,h(x,z)+.62,z),(.42,j(1.42,2.42),.39),'624330',j(-.8,.8),5,lean=-side*j(.3,.73))
   for m in range(3):
    shape('rock',(x-side*.48,h(x,z)+j(.21,.85),z-.08),(.25,.087,.25),sel(['d88a3f','9c5626','b46229']),tag=16)
 # Trees screened by flowering hedges at different heights
 for x,z,R in [(-9,4.3,.91),(-7.44,5.26,.65),(-4.38,6.63,.47),(2.68,6.38,.57),(5.1,6.64,.72),(8.75,5.5,.87),(9.8,4.7,.67),(-8.88,9,.91),(7.42,8.62,.87),(-8.43,-6.16,.93),(8.21,-6.25,.77)]:
  for n in range(3):
   xx=x+j(-.52,.52);zz=z+j(-.51,.63)
   yy=h(xx,zz)+R*j(.23,.71)
   shape('rock',(xx,yy-.16,zz),(1.1*R,.74*R,1.04*R),'374622',tag=7)
   spray(xx,yy,zz,R*.86,90,.914,['3e6023','677c2c','a19b38','627128','4a6021'])
   for i in range(9):
    X=xx+j(-.39,.43);Y=yy+j(.073,.37)
    leaf(X,Y,zz-.49,.058,.112,col(sel(['f9d984','fbc592','df6932','fdb841'])),.12,11)
 # Loose climbing ivy along the lodge roof and overhang
 for x,y,z,span in [(1.64,3.77,11.04,1.5),(3.34,4.22,9.683,.44),(5.61,4.19,9.66,.85),(8.78,3.76,10.83,1.96),(6.45,3.78,10.92,.74),(7.89,3.83,10.87,.52)]:
  for i in range(7):
   xx=x+j(-.32,.36)
   count=int(j(.38,1.16)*span/.084)
   for n in range(count):
    xx+=j(-.054,.036)
    leaf(xx,y-n*.086,z+.058*sin(i*.94),j(.041,.096),.163,col(sel(['6c802e','526425','74902e','a8a535']),j(.62,.99)),j(-.5,.5))
 # Crossed fragments near the road, golden leaves thin out near the centre.
 for i in range(764):
  x=j(-12,12)
  z=sel([-1,1])*(1.47+3.83*sqrt(j(0,1))) if i%11 else j(-3.56,3.56)
  y=h(x,z)+.018
  w=j(.027,.108)
  a=j(0,6.28); dx=w*cos(a); dz=w*sin(a)
  c=col(sel(['a28543','a45424','d39134','ce8733','73722b','b9a067']),j(.59,1.04))
  field.quad([(x-dx,y,z-dz),(x-dz*.4,y+.013,z+dx*.4),(x+dx,y+.025,z+dz),(x+dz*.43,y,z-dx*.43)],c,20)
 for i in range(63):
  z=j(5.1,9.17); x=j(-1.87,1.24)+.29*(z-5)
  shape('rock',(x,h(x,z)-.044,z),(j(.24,.82),j(.11,.23),j(.21,.49)),sel(['826f53','988160','a69370','69624e']),x,1)
 # Two small lights make the stair and the lane legible.
 for x,z in [(-7.18,5.68),(1.48,7.22)]:
  y=h(x,z)
  box(x,y+.84,z,.146,1.81,.154,'684128')
  box(x+.16,y+1.66,z,.714,.092,.102,'654021')
  box(x+.356,y+1.472,z,.038,.469,.032,'39221e')
  for s in [-1,1]:
   box(x+.356,y+1.246+.219*s,z,.393,.075,.328,'553323')
   box(x+.356+.136*s,y+1.247,z-.125,.036,.433,.042,'553323')
  box(x+.356,y+1.25,z,.248,.37,.207,'ffc564',k=21)
  for sy in [1.16,1.35]:
   box(x+.356,y+sy,z-.119,.279,.018,.023,'42241b')
  box(x+.356,y+1.25,z-.118,.02,.37,.024,'452719')
  shape('blade',(x+.356,y+1.572,z),(.414,.183,.392),'573323',tag=6)
