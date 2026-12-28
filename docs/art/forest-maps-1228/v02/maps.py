"""Generate one FP1 study per process so batches and random streams stay independent."""
from pathlib import Path
import subprocess
import sys
here = Path(__file__).resolve()
names = ("Brook", "Camp", "Shrine", "Mine")
with_ground = "--ground" in sys.argv
if with_ground:
    sys.argv.remove("--ground")
if len(sys.argv) == 1:
    for name in names:
        subprocess.run([sys.executable, "-B", str(here), name] + (["--ground"] if with_ground else []), check=True)
    sys.exit()
name = sys.argv[1]
if name not in names:
    raise ValueError(name)
sys.path.insert(0, str(here.parents[2] / 'wardrobe-1227/forest3d'))
from geometry import *
sys.path.insert(0,str(here.parents[1]/'v01'))
from foliage import dress, leaf
art = root / 'Assets/Game/03.Resources/Art/ForestMaps'
art.mkdir(exist_ok=True)
rng.seed(3401 + names.index(name))
timber, oak, bark = '462e22','865737','463025'
moss, stone = '616f31','827564'
def h(x,z):
 front=min(3.5,max(0,-z-4.3))
 step=min(1,max(0,(z-5.25)/2.55))
 rise=step*(1+.09*sin(x+z*.62))+max(0,z-15)*.051+max(0,abs(x)-7)*.24*min(1,max(0,(z-3)/2.8))
 if name=='Brook':
  rise*=max(0,min(1,(abs(x-1.7)-4)*.63,(1 if z>6 else 0))) if z<17 else 1
 if name=='Mine' and abs(x-3.6)<2.8:
  rise=step
 return front*(.121+.09*sin(1.4*x+z))+rise

def box(x,y,z,w,height,d,c=timber,angle=0,k=6,yaw=0,batch=scene):
 shape('board',(x,y,z),(w,height,d),c,yaw,k,batch,angle)

def beam(a,b,z,t=.14,c=oak,d=.18,k=6):
 x,y=a; X,Y=b
 box((x+X)/2,(y+Y)/2,z,hypot(X-x,Y-y)+.03,t,d,c,atan2(Y-y,X-x),k)

# Geometric relief. Normals are face normals to retain small, flat planes.
slate=random.Random(316)
iron='41404a'
bronze='b88a48'
def face(points, tint, tag, outward):
 p,q,r,_=points
 a,b,c=[q[i]-p[i] for i in range(3)]
 d,e,f=[r[i]-p[i] for i in range(3)]
 n=(b*f-c*e,c*d-a*f,a*e-b*d)
 if sum(u*v for u,v in zip(n,outward))<0:n=tuple(-v for v in n)
 scene.quad(points,col(tint) if isinstance(tint,str) else tint,tag,n)

def boulder(x,y,z,w,height,d,green=True):
 # Broken, offset planes, a narrow shoulder and mineral streaks near the foot.
 count=slate.randrange(6,10)
 start=slate.random()
 theta=[start+(i+slate.uniform(-.23,.23))*2*pi/count for i in range(count)]
 base=slate.choice(['625960','68635a','636669','72675d','58535a','756755'])
 top=slate.uniform(-.17,.17)
 edge=[slate.uniform(.74,1.23) for _ in theta]
 rings=[]
 for dy,radius in [(-.55,.86),(-.23,1),(.23,.91),(.43,.67)]:
  row=[]
  for a,r in zip(theta,edge):
   b=radius*r*slate.uniform(.83,1.11)*.54
   row.append((x+w*(b*cos(a)+top*dy),y+height*(dy+top*cos(a)+slate.uniform(-.075,.075)),z+d*b*sin(a)))
  rings.append(row)
 for i,a in enumerate(theta):
  j=(i+1)%count
  for l,(lo,hi) in enumerate(zip(rings,rings[1:])):
   tint=col(base,slate.uniform(.78,1.06)*(.68+.22*l))
   cap=green and l==2 and slate.random()<.64
   face([lo[i],lo[j],hi[j],hi[i]],col(moss,slate.uniform(.54,.96)) if cap else tint,7 if cap else 22,(cos(a),0,sin(a)))
  peak=(x,y+height*.51,z)
  face([rings[3][i],rings[3][j],peak,peak],col(moss if green else base,slate.uniform(.76,1.08)),7 if green else 22,(0,1,0))

def disc(x,y,z,w,d,c=iron,k=24):
 shape('round',(x,y,z),(w,w,d),c,tag=k)

def rivet(x,y,z,r=.077):
 disc(x,y,z,r*1.6,.036,'30272a')
 disc(x,y,z-.025,r,.043,bronze,26)

def wedge(x,y,z,rx,ry,inner,outer,a,b,d,c,k=23):
 # Closed annular wedge. Masonry follows the vault instead of a square wall UV.
 def at(t,r,dz):return (x+r*rx*cos(t),y+r*ry*sin(t),z+dz)
 p=[at(a,inner,0),at(b,inner,0),at(b,outer,0),at(a,outer,0)]
 q=[(X,Y,Z+d) for X,Y,Z in p]
 face(p,c,k,(0,0,-1));face(q,c,k,(0,0,1))
 for i in range(4):
  j=(i+1)%4
  face([p[i],p[j],q[j],q[i]],c,k,(p[i][1]-p[j][1],p[j][0]-p[i][0],0))

def hoop(x,y,z,r,t,c=bronze,k=26,n=32):
 for i in range(n):
  a=2*pi*i/n
  wedge(x,y,z,1,1,r-t/2,r+t/2,a,a+2*pi/n,.072,c,k)

def ivy(x,y,z,r,length):
 for _ in range(int(r*16)+2):
  xx=x+u(-r,r)
  for n in range(int(length*u(.25,1.25)/.094)):
   xx+=u(-.053,.045)
   leaf(xx,y-.094*n,z+u(-.03,.03),u(.038,.111),.157,col(pick(['6c802e','526425','74902e','a8a535']),u(.65,1.04)),u(-.5,.5))

def lamp(x,y,z):
 for s in (-1,1):
  box(x,y+s*.216,z,.41,.066,.373,'352629',k=24)
  box(x,y+s*.179,z,.362,.033,.336,bronze,k=26)
  box(x+s*.153,y,z-.143,.031,.412,.041,iron,k=24)
  beam((x,y+.124*s),(x+.119,y),z-.179,.021,iron,.028,24)
  beam((x,y+.124*s),(x-.119,y),z-.179,.021,iron,.028,24)
 box(x,y,z,.303,.406,.281,'ffcc78',k=21)
 shape('blade',(x,y+.34,z),(.53,.192,.47),'624632',tag=24)
 rivet(x,y+.37,z-.036,.093)
 hoop(x,y+.464,z,.068,.028,bronze,26,10)
 box(x,y-.294,z,.114,.107,.113,bronze,.785,26)

def cord(x,y,X,Y,z,drop,flags=False):
 def pt(t):return (x+(X-x)*t,y+(Y-y)*t-4*drop*t*(1-t))
 for i in range(24):
  a,b=pt(i/24),pt((i+1)/24)
  beam(a,b,z,.028,'60462f',.032)
  if flags and i%2:
   xx,yy=pt((i+.35)/24)
   w=(X-x)*.026
   field.quad([(xx-w,yy,z),(xx+w,yy,z),(xx+.08,yy-.41,z),(xx+.05,yy-.43,z)],col(pick(['bd4430','d48933','3f7982','e3bb6f'])),15,(0,.12,-1))

# FP1 pine geometry and understory from the original ForestLight study.
def limb(x,y,z,a,length,width,droop,tint,tag=8):
 dx=cos(a)*length;dz=sin(a)*length;rx=-sin(a)*width;rz=cos(a)*width
 field.quad([(x-rx,y,z-rz),(x+rx,y,z+rz),(x+dx+rx,y+droop,z+dz+rz),(x+dx-rx,y+droop,z+dz-rz)],tint,tag,(.12,.8,-.45))
 if tag==8:
  field.quad([(x,y-width*.8,z),(x,y+width*.46,z),(x+dx,y+droop+width*.46,z+dz),(x+dx,y+droop-width*.8,z+dz)],tint,tag,(.12,.51,-.85))
def pine(x,z,r,near=False):
 y=h(x,z)-.22
 L=u(12,18)
 a=u(-.061,.061)
 shape('trunk',(x-a*L*.5,y+L*.5,z),(r*1.81,L,1.95*r),col('412f26',u(.7,1.15)),x,5,lean=a)
 if near:
  for j in range(9):
   v=j*2.41
   shape('trunk',(x+cos(v)*.52*r,y+.55*r,z-sin(v)*.52*r),(.57*r,2.31*r,.64*r),'473327',v,5,lean=.74)
  for j in range(8):
   shape('post',(x+cos(j)*r*.78,y+2.64,z+sin(j)*r*.77),(.225*r,5.7,.298*r),'533827',j,5,lean=.04)
 base=u(2.4,4.5) if not near else 4.91
 for j in range(31 if near else 16):
  dy=base+j*(.178 if near else .416)
  a1=j*2.396+x
  length=u(1.91,3.39)*(1.12-j*.013)
  clr=col(pick(['1d392c','213429','2b4028','405029','33442a']),u(.71,1.34))
  dip=u(-1.15,-.38)
  if z>31 and j>7:continue
  limb(x-a*dy,y+dy,z,a1,length,.28*length,dip,clr)
  if near:
   for k in [-1,1]:
    limb(x-a*dy+cos(a1)*length*.49,y+dy-.39,z+sin(a1)*length*.49,a1+k*.76,length*.53,.44,u(-.78,-.23),clr)
for x,z,r in [(-10.45,5.65,.94),(-12.34,6,.57),(10.73,5.17,1.03),(12.37,6.07,.7),(9.7,8.7,.75),(-9.91,9.6,.42),(-12.2,11,.67),(-10.62,12.05,.36),(11.74,13.8,.67),(-15,6,1.2),(15.1,4,1.06)]:
 pine(x,z,r,True)
for i in range(156):
 x=u(-29,29);z=u(15,46)
 if z<19 and -12<x<11:continue
 if z<25 and -6<x<2:continue
 pine(x,z,u(.24,.77))
for i in range(40):
 x=u(-11,11);z=u(8.5,15.3)
 if -10<x<9:continue
 pine(x,z,u(.21,.43))
# Moss on boulders and banks, grass, flowers, fern rosettes.
for i in range(236):
 x=u(-15,15);z=pick([u(4.13,8.12),u(-9.55,-6.4)])
 if name=='Brook' and z>5.5 and -4<x<7:continue
 if name=='Shrine' and 5.7<z<10.4 and abs(x-3.25)<1.62:continue
 if name=='Camp' and 9.4<z<13 and abs(x-4.72)<1.22:continue
 if name=='Mine' and z>4 and abs(x-3.6)<1.65:continue
 if z>0 and (abs(x+5.9)<1.1 or -4.61<x<1.58):continue
 size=u(.28,1.07)*(.6+.62*min(abs(x)/9.,1))
 y=h(x,z);angle=u(0,6.28)
 shape('rock',(x,y,z),(size,size*.88,size*.79),col('696454',u(.55,1.26)),angle,1)
 shape('rock',(x,y+size*.18,z),(size*.92,size*.68,size*.76),col('617032',u(.48,1.22)),angle,7)
for i in range(4900):
 x=u(-15,15);z=pick([u(-10,-5.35),u(3.45,8.45),u(4.37,13)])
 if name=='Brook' and z>5.5 and -4<x<7:continue
 if name=='Shrine' and 5.7<z<10.4 and abs(x-3.25)<1.62:continue
 if name=='Camp' and 9.4<z<13 and abs(x-4.72)<1.22:continue
 if name=='Mine' and z>4 and abs(x-3.6)<1.65:continue
 if z>0 and (abs(x+5.9)<.966 or (-2.32<x<1.38 and z>5 and abs(x+.62-.31*(z-6))<1.6)):continue
 y=h(x,z)-.045
 t=u(.134,.53)*min(1,max(0,abs(z)-3.4))*(.35 if x>-4 and x<1.3 else .81)
 w=u(.073,.239);v=u(-.183,.179)
 clr=col(pick(['495d26','35471c','768237','818438','344e29']),u(.7,1.35))
 field.quad([(x-w,y,z),(x+w,y,z),(x+w+v,y+t,z),(x-w+v,y+t,z)],clr,10,(0,.73,-.7))
 if i%21==0:
  for j in range(3):
   xx=x+u(-.126,.126);yy=y+t*u(.63,1.11);k=u(.025,.061)
   field.quad([(xx-k,yy-k,z),(xx+k,yy-k,z),(xx+k,yy+k,z),(xx-k,yy+k,z)],col(pick(['f6efc3','ffa432','ddd4f7','fcfbea'])),11)
for i in range(276):
 x=u(-14,14);z=pick([u(3.98,7.07),u(-8.68,-6.33)])
 if name=='Brook' and z>5.5 and -4<x<7:continue
 if name=='Shrine' and 5.7<z<10.4 and abs(x-3.25)<1.62:continue
 if name=='Camp' and 9.4<z<13 and abs(x-4.72)<1.22:continue
 if name=='Mine' and z>4 and abs(x-3.6)<1.65:continue
 if z>0 and -6.9<x<1.42:continue
 scale=u(.36,.97)
 for j in range(10):
  limb(x,h(x,z)+.02,z,j*2.4,u(.34,.97)*scale,.145*scale,u(.23,.73)*scale,col(pick(['607f2e','869934','395824']),u(.8,1.21)),9)

for z in range(-20,44):
 for x in range(-30,30):
  ground.quad([(i,h(i,j),j) for i,j in [(x,z),(x+1,z),(x+1,z+1),(x,z+1)]],col('ffffff'),0)
dress(h,box,limb,name)
for i in range(12):
 pine(-11+i*2+u(-.55,.55),u(18,26),u(.21,.59))

# The rotating batch in the common scene format holds an axle tip, or a hidden pin.
hub=(0,-9,0)
shape('round',(0,0,0),(.14,.14,.12),'422f25',tag=6,batch=rotor)

def brook():
 # Foaming stepped falls, gravel banks and a turquoise channel.
 # A pendant lamp at the spring of the arch.
 box(3.31,3.97,9.91,.041,.42,.044,iron,k=24)
 box(3.31,4.13,10.24,.13,.14,.82,oak)
 lamp(3.31,3.34,9.9)
 for j in range(3):
  for i in range(13):
   x=-5+i*.87
   boulder(x,1.2+j*1.31,18+j*1.4,u(1.2,2.9),u(2.2,3.5),2.2)
 for x,w,y,z in [(-2.6,2.9,4.82,16.68),(-.18,.97,4.61,16.66),(3,1.9,3.24,16.58)]:
  for j in range(30):
   a=x+u(-w/2,w/2);d=z-u(0,.58);b=u(.06,.21)
   field.quad([(a-b,.36,d-.77),(a+b,.34,d-.77),(a+b*.78,y,d),(a-b*.7,y,d)],col(pick(['71b8bc','a7cdd0','66afbf','87cbdc'])),17,(0,.21,-1))
  # Break the edge of the waterfall into overlapping whitewater and stone.
  for j in range(38):
   xx=x+slate.uniform(-w*.71,w*.71)
   zz=slate.uniform(14.13,15.44)
   size=slate.uniform(.065,.27)
   shape('rock',(xx,.47+slate.uniform(-.015,.078),zz),(size*2.21,size*.57,size),slate.choice(['609899','89afbc','91b5bc']),tag=28)
   if j%2==0:shape('rock',(xx,slate.uniform(.53,1.17),zz),slate.uniform(.028,.063),'b9d6d6',tag=28)
  for side in (-1,1):
   boulder(x+side*w*.68,.56,15.37,.94,1.26,1.26)
 box(1.8,.384,11.14,10.98,.09,11.04,'327c88',k=30)
 for _ in range(260):
  x=u(-3.6,7.1);z=u(5.67,16.3)
  box(x,.448,z,u(.065,.61),.013,u(.021,.095),pick(['8fb7ae','599993','b1d7cf','5f8587']),k=13)
 for s in (-1,1):
  for i in range(19):
   z=6+i*.51
   boulder(1.7+s*u(4.62,5.61),.67,z,u(1,2.76),u(1.15,3.22),1.7)
 for i in range(27):boulder(-4+i*.42,.31,u(5.21,5.91),u(.41,1.38),u(.49,.96),.81)
 # Two nested courses of limestone taper toward the springing.
 for i in range(31):
  a=i*pi/31;b=(i+1)*pi/31
  wedge(2.21,.62,10.36,1,.79,2.94,3.74,a,b,2.86,'504943')
  wedge(2.21,.62,10.09 if i!=15 else 9.96,1,.79,2.916 if i!=15 else 2.78,3.73 if i!=15 else 3.99,a+.002,b-.002,.32,col('aa947a',u(.78,1.16)))
  wedge(2.21,.62,10.04,1,.79,3.74,3.868,a+.001,b-.001,.36,col('c3ac83',u(.81,1.1)))
  if i%4==3:
   disc(2.21+3.38*cos((a+b)/2),.62+2.68*sin((a+b)/2),9.935,.158,.148,bronze,26)
 for i in range(-15,16):
  x=2.21+i*.53; y=4.04-.0162*i*i; angle=-.06*i
  bottom=.63+2.74*sqrt(max(0,1-((x-2.21)/3.41)**2))
  if y>bottom:box(x,(y+bottom)*.5,11.84,.542,y-bottom,2.72,stone,k=1)
  box(x,y,11.61,.55,.23,2.83,'9b9277',angle,1)
  box(x,y-.129,10.22,.56,.078,.358,'655b49',angle,1)
  if i%5:box(x,y+.115,10.33,.52,.106,.58,moss,angle,7)
  if i%4==0:
   for w,dy,t in [(.52,.23,.219),(.373,.65,.82),(.46,.99,.126),(.56,1.08,.104)]:
    box(x,y+dy,10.44,w,t,w,col('a29778',u(.79,1.1)),k=1)
   box(x,y+.69,10.226,.187,.187,.062,iron,.785,24)
   rivet(x,y+.69,10.177)
   if abs(i)==8:lamp(x,y+1.47,10.45)
   else:shape('blade',(x,y+1.26,10.45),(.48,.243,.48),'657366',tag=24)
  if -12<=i<=12:
   box(x,y+.87,10.46,.57,.128,.171,oak,angle)
   box(x,y+.44,10.46,.56,.074,.113,timber,angle)
   if i%4:box(x,y+.66,10.46,.074,.51,.106,'79533a',.59*(-1)**i)
  if i%3==1:ivy(x,y+.18,10.013,.51,u(.31,1.54))
 # A small, dark recess under the brass relief on the keystone.
 for z,r,c,k in [(9.928,.49,iron,24),(9.87,.38,bronze,26),(9.81,.244,'41645a',24)]:
  box(2.21,3.42,z,r,r,.083,c,pi/4,k)
 rivet(2.21,3.42,9.73,.12)
 for s in (-1,1):
  x=2.21+s*3.54
  for j in range(6):
   box(x,.42+.267*j,10.21,1.16-j*.086,.266,1.46-j*.071,col('907f66',u(.77,1.08)),k=1)
  ivy(x,1.99,9.61,.28,1.06)
 # Water breaks on the abutments, then broadens into the pool.
 for i in range(120):
  x=u(-1.15,5.45); z=u(6.22,13.92)
  if abs(x-2.21)<2.34 and z<12.6:continue
  box(x,.467,z,u(.079,.42),.012,u(.021,.092),'8bc4bc',k=28)
 for x,z in [(-1.09,6.28),(3.88,6.07),(5.17,7.8),(-2.09,8.7)]:
  for j in range(17):
   xx=x+u(-.58,.58);zz=z+u(-.47,.47)
   top=u(.63,1.38)
   beam((xx,.33),(xx+.14,top),zz,.032,pick(['838e39','55703a']),.033,7)
   if j%3==0:box(xx+.15,top,zz,.073,.271,.068,'844527',-.13,13)
  for j in range(8):
   shape('rock',(x+u(-.9,.9),.462,z+u(-.64,.87)),(u(.17,.51),.044,.36),'669452',tag=7)
 for i in range(24):
  x=u(-9,-4.27);z=u(7,15)
  boulder(x,h(x,z)+.24,z,u(.71,2.81),u(.7,2.63),1.72)
 pine(-6.26,11,.72,True)

def barrel(x,y,z,r):
 # Slightly convex stave body with three iron hoops.
 for i in range(14):
  a=2*pi*i/14
  for t in (-1,1):
   box(x+.84*r*sin(a),y+.66*r*t,z-.84*r*cos(a),.396*r,1.45*r,.18*r,col('91623e',u(.76,1.18)),0,6,-a)
  for t in (-1,0,1):
   box(x+.93*r*sin(a),y+t*.96*r,z-.93*r*cos(a),.44*r,.171*r,.119*r,iron,0,24,-a)
   if cos(a)>.4 and i%2==0:rivet(x+.99*r*sin(a),y+t*.96*r,z-r*cos(a),.046)
 shape('post',(x,y,z),(1.78*r,2.68*r,1.78*r),oak,tag=6)

def camp():
 def tent(x,z,r,c):
  y=h(x,z)-.12
  def pos(a,b):return (x+a*r,y+b*r)
  for s in [-1,1]:
   def fold(t,v):
    # A pulled-in skirt at the tie, billowing at the hem.
    pinch=math.exp(-((t-.31)/.18)**2)
    hem=(1.05+.31*pinch)*(1-t**2.08)
    outside=3.14*(1-t)**.79
    xx=hem+(outside-hem)*v
    relief=.128*cos(v*8*pi+.7*t)*(.85-.46*pinch)-.17*pinch
    return (x+r*s*xx,y+r*(4.88*t+.046*cos(v*18)*(1-t)),z-r*(.37+relief))
   for j in range(14):
    t=j/14;T=(j+1)/14
    for i in range(24):
     v=i/24;V=(i+1)/24
     pts=[fold(t,v),fold(t,V),fold(T,V),fold(T,v)]
     tint='e1ac56' if i in (0,21,23) or j==1 else c
     face(pts,col(tint,.78+.22*t+.095*cos(v*8*pi)),25,(0,0,-1))
    px,py,pz=fold(t,1);qx,qy,qz=fold(T,1)
    beam((px,py),(qx,qy),z+1.96,.14*r,c,4.36,25)
    beam((px,py),(qx,qy),z-.54*r,.147*r,'d4974b',.178,25)
    if j%2==1:rivet(px,py,z-.67*r,.068*r)
   beam(pos(s*2.21,0),pos(-s*.28,5.23),z-.04,.122*r,oak)
   for j in range(3):
    beam(pos(1.19*s,1.43+.056*j),pos(2.43*s,1.59+.056*j),z-.53*r,.054*r,'c99347',.066,26)
   beam(pos(1.79*s,1.57),pos(1.76*s,.88),z-.64*r,.051*r,'ddb665',.065,26)
   shape('blade',(*pos(1.76*s,.79),z-.64*r),(.23,.35,.23),'b97c39',tag=26)
   box(x+s*3.64*r,y+.3,z-.11,.12,.89,.13,timber)
   beam(pos(s*3.65,.47),pos(s*1.62,2.01),z-.08,.033,'b5884f',.032)
   # Brass finial, leaf emblem and ridge struts.
   beam(pos(0,3.76),pos(s*1.27,2.49),z-.71*r,.073*r,'ddaa56',.091,26)
   beam(pos(s*.94,2.79),pos(s*.92,2.3),z-.72*r,.036*r,'dbad62',.051,26)
   rivet(x+s*.92*r,y+2.3*r,z-.72*r,.123*r)
  box(x,y+4.91*r,z+2,.18,.19,5.54,oak)
  face([(x-2.29*r,y,z+2.9),(x+2.29*r,y,z+2.9),(x+.01,y+4.61*r,z+2.9),(x-.01,y+4.61*r,z+2.9)],'281a19',13,(0,0,-1))
  box(x,y+4.29*r,z-.79*r,.045,1.36*r,.046,timber)
  hoop(x,y+4.24*r,z-.84*r,.276*r,.064*r)
  box(x,y+4.24*r,z-.89*r,.229*r,.229*r,.116,'f7b658',pi/4,26)
  lamp(x,y+3.09*r,z-.77*r)
  for j in range(5):
   box(x,y+.022+j*.007,z+.034+j*.457,2.24,.049,.493,'704036',k=25)
   for s in [-1,1]:box(x+s*.89,y+.052+j*.007,z+.034+j*.457,.09,.031,.482,'be8946',k=25)
  # Vary the depth of the interior behind each open flap.
  for s in (-1,1):
   beam(pos(s*1.45,.18),pos(-s*.41,3.19),z+2.43,.094,timber)
  if x>0:
   for s in (-1,1):
    box(x+s*.86,1.47,z+.37,.129,1.1,.16,oak)
    box(x+s*.86,1.61,z+.41,.202,.125,.209,iron,k=24)
   box(x,1.92,z+.51,2.23,.154,.91,oak)
   box(x,1.56,z+.47,1.79,.113,.089,timber)
   for i,c in enumerate(['5f3b29','644234','354c4e']):
    box(x+.39+i*.032,2.05+i*.131,z+.34,.543,.122,.434,c,k=13)
    box(x+.39+i*.032,2.05+i*.131,z+.104,.43,.065,.051,'c5a373',k=13)
   for i,c in enumerate(['4e8e81','8cab92','6f898e']):
    xx=x-.31+i*.198
    shape('rock',(xx,2.13,z+.198),(.184,.257,.141),c,tag=24)
    box(xx,2.278,z+.187,.093,.117,.086,'ab7957',k=26)
   lamp(x-.756,2.39,z+.172)
  else:
   box(x,y+.37,z+.71,1.82,.35,1.12,'584238',k=6)
   box(x,y+.637,z+.71,1.89,.179,1.13,'94724d',k=25)
   shape('round',(x-.51,y+.91,z+.65),(.49,.49,1.21),'526466',tag=25)
 tent(4.72,10.5,1.01,'b7472c')
 tent(-6.79,12.69,.83,'367778')
 tent(-1.58,18,.75,'c59748')
 for x,y in [(-7.22,4.71),(1.45,5.17),(8.5,4.27)]:
  box(x,y*.5,7.36,.152,y+.63,.15,oak)
  for j in range(4):box(x,y-j*.055,7.36,.207,.034,.19,'c69962')
 cord(-7.22,4.71,1.45,5.17,7.36,1.38,True)
 cord(1.45,5.17,8.5,4.27,7.36,.86,True)
 # A short supply train with stencilled crates and casks.
 for x,y,z in [(-5.93,.81,6),(-5.78,1.8,6),(6.9,1.45,7)]:
  for j in range(5):
   box(x,y-.39+j*.197,z,.97,.186,1,col(oak,u(.72,1.19)))
  for s in (-1,1):
   box(x,y+s*.41,z-.56,1,.1,.08,timber)
   box(x+s*.419,y,z-.56,.104,.94,.08,timber)
   for t in (-1,1):rivet(x+s*.412,y+t*.41,z-.62,.047)
  box(x,y,z-.58,1.13,.117,.076,'ae7950',.77)
 barrel(-4.87,.94,6,.453)
 barrel(7.86,1.77,6.78,.51)
 # Tripod with a cast-iron stew pot, bail, embers and crossed firewood.
 X=-2.78
 for j in range(12):
  a=j*pi/6
  boulder(X+cos(a)*.83,1.03,7.62+sin(a)*.66,.44,.41,.38,False)
  box(X+cos(a)*.47,1.18,7.62+sin(a)*.34,.78,.126,.143,bark,.13,5,a)
  shape('blade',(X+cos(a)*.29,1.42,7.62+sin(a)*.24),(.274,u(.41,1.03),.28),pick(['ffb549','da4919','ffc959']),tag=29,lean=u(-.36,.36))
 for j in range(34):
  shape('rock',(X+u(-.48,.48),u(1.49,2.71),7.49),u(.019,.052),'ffac31',tag=29)
 for s in (-1,1):beam((X+s*1.01,1),(X-s*.16,3.54),7.72,.086,oak)
 for j in range(5):box(X,3.23-j*.044,7.72,.37,.034,.164,'ab8659',k=26)
 box(X,2.82,7.71,.029,.81,.035,iron,k=24)
 hoop(X,2.25,7.58,.355,.036,iron,24)
 shape('rock',(X,1.97,7.55),(.93,.65,.89),'302934',tag=24)
 box(X,2.19,7.54,1,.073,.69,'625352',k=24)
 for x,z in [(-7.9,8.8),(8.5,8.45),(-3.7,14.33),(2.6,15.2)]:
  shape('trunk',(x,4,z),(.73,8,.74),bark,tag=5)
  for i in range(22):
   a=i*2.4;dx=cos(a)*u(.8,3.41);y=u(4.6,7.38)
   beam((x,3.48),(x+dx,y),z,.129,bark)
   for l in range(98):
    leaf(x+dx+u(-.91,.91),y+u(-.5,.53),z+u(-.67,.67),u(.05,.16),.214,col(pick(['d08729','b72b19','d9a538','c95c16']),u(.69,1.23)),u(-1,1))

def shrine():
 # Radial buttresses curve down into the hill. Each overlaps a narrower strand.
 X=3.25
 for i in range(19):
  a=i*2.4; x=X+1.64*cos(a);z=13.42+1.53*sin(a)
  shape('trunk',(x,6.74,z),(u(.83,1.62),12.62,u(1,1.61)),pick(['423029','382823','503326']),a,5,lean=u(-.21,.13))
  side=cos(a)*u(3.81,5.81)
  for j in range(7):
   def root_at(t):
    return (x+side*t**1.41,1+4.5*(1-t)**2+.19*sin(t*9+i))
   p=root_at(j/7);q=root_at((j+1)/7)
   beam(p,q,z,1.41-.161*j,pick(['422923','56382c','39261c']),1.54-.135*j,5)
   if j>1:ivy(q[0],q[1]+.42,z-.62,.26,.64)
 # Broken votive pillars, recessed channels and a split leaf motif.
 for x,z,H in [(-7.15,10,3.25),(-4.91,10.64,4.54),(-3.5,10.14,1.69),(.42,9.88,2.46),(6.86,10,3.54),(8.11,9.64,1.7)]:
  y=h(x,z)
  for j in range(3):
   w=1.47-j*.17
   box(x,y+.08+.19*j,z,w,.194,w,col('8b8268',u(.72,1.08)),k=1)
  for j in range(4):
   w=1.03-j*.046
   box(x,y+.526+(j+.5)*(H-.52)/4,z,w,(H-.52)/4-.019,w,col('7a796a',u(.72,1.14)),u(-.029,.029),1)
  top=y+H
  box(x,top,z,1.12,.19,1.12,'776e5d',k=1)
  box(x,top+.111,z,1.27,.1,1.23,'ad9b72',k=1)
  if H>2.5:
   for j in range(5):
    box(x,top+.21+.142*j,z,1.14-.217*j,.15,1.14-.217*j,'796f56',k=1)
   disc(x,top+.31,z-.586,.183,.047,bronze,26)
   ivy(x,top+.16,z-.658,.48,1.32)
  else:boulder(x,top+.18,z,1.03,.49,.93)
  for side in [-1,1]:
   box(x+side*.337,y+H*.52,z-.52,.076,H*.71,.081,'514935',k=24)
   box(x+side*.314,y+H*.52,z-.562,.024,H*.67,.032,bronze,k=26)
  if H>2:
   for j in range(3):
    box(x,top-.79-j*.224,z-.553,.12,.116,.074,'6caa96',pi/4,27)
  for r,d,c,k in [(.531,.56,iron,24),(.41,.618,bronze,26),(.34,.681,'263938',24),(.189,.717,'7be9d4',27)]:
   box(x,top-.427,z-d,r,r,.093,c,.785,k)
  for j in range(6):
   k=u(-.58,.58)
   boulder(x+k,y+.19,z-.68,u(.21,.56),u(.33,.65),.57)
 for j in range(7):
  box(X,.24+j*.172,6.42+j*.49,4.91-.19*j,.337,1.01,col('7d776b',u(.81,1.18)),k=1)
 for j,w in enumerate([2.65,2.32,1.77,1.45,1.87,2.14]):
  box(X,1.32+.21*j,9.93,w,.224,w*.74,stone,k=1)
 # Two concentric bronze bindings and carved voussoirs follow a broken crescent.
 for side in (-1,1):
  for j in range(16):
   a=-pi/2+side*j*.172
   b=a+side*.172;lo=min(a,b);hi=max(a,b)
   outer=2.04+.13*(j%4==1)-max(0,j-12)*.106
   wedge(X,3.71,9.91,1,1,1.483,outer,lo+.008,hi-.008,.64,col('95886e',u(.85,1.16)))
   for r in (1.485,outer-.045):
    wedge(X,3.71,9.853,1,1,r-.024,r+.024,lo+.005,hi-.005,.089,bronze,26)
   v=(a+b)/2;xx=X+1.736*cos(v);yy=3.71+1.736*sin(v)
   if j%4==1:
    for r,d,c,k in [(.328,9.816,'352f29',24),(.266,9.76,bronze,26),(.185,9.71,'52dace',27)]:
     box(xx,yy,d,r,r,.136,c,v+pi/4,k)
   elif j<14:
    box(xx,yy,9.886,.146,.042,.071,'453c33',v,24)
    box(xx,yy,9.843,.097,.018,.04,'c3a05b',v,26)
  for j in range(2):
   x=X+side*(1.46+j*.51)
   z=8.25-.85*j
   for w,d in [(.61,1.04),(.38,1.31),(.53,1.56)]:
    box(x,d-.25*j,z,w,.277,w,stone,k=1)
   lamp(x,1.99-.25*j,z)
  for j in range(3):
   beam((X+side*(.19+j*.162),2.42),(X+side*(.41+j*.34),2.56+j*.24),9.41,.096,bronze,.104,26)
 # Asymmetrical elongated facets around a cool core, with a thin orbit of brass.
 for i in range(8):
  a=i*pi/4;b=(i+1)*pi/4
  def point(v,r,dy):return (X+r*cos(v),3.83+dy,9.87+r*sin(v))
  A=point(a,.563,-.13);B=point(b,.563,-.13)
  C=point(b+.24,.346,.58);D=point(a+.24,.346,.58)
  normal=(cos(a),0,sin(a))
  face([A,B,C,D],['257779','77ceb0','2f8a8c','47ab9d'][i%4],27,normal)
  face([D,C,point(b,.014,1.24),point(a,.014,1.24)],'a3eee4',27,normal)
  face([B,A,point(a,.017,-1.23),point(b,.017,-1.23)],['1f7677','4eadaa','348c83'][i%3],27,normal)
 hoop(X,3.83,9.68,1.039,.029,bronze,26,48)
 for i in range(12):
  a=i*pi/6
  box(X+1.04*cos(a),3.83+1.04*sin(a),9.61,.117,.117,.083,'b9955d',a+.785,26)
 for j in range(75):
  a=u(0,6.28); v=u(.56,2.2)
  shape('rock',(X+v*cos(a),3.81+v*sin(a),u(8.6,10)),u(.018,.068),'abffe8',tag=13)
 for side in (-1,1):
  for j in range(6):
   shape('trunk',(X+side*(2.41+.26*j),5.34,12.3+.31*j),(.83,9.31,1.03),bark,tag=5,lean=-side*(.11+.064*j))
   x=X+side*(2.13+.41*j)
   y=5.96+.174*j+.31*sin(j*1.21+side)
   beam((X+side*.56,5.41),(x,y),11.14,.52,bark,.86,5)
   boulder(x,y+.12,10.83,1.31,.58,1.24)
   ivy(x,y+.24,10.36,.49,u(.65,2.51))
 for i in range(17):
  x=u(-8.1,-2.58); z=u(6,11)
  boulder(x,h(x,z),z,u(.49,1.36),u(.68,1.61),1.23)

def mine():
 global hub
 for j in range(6):
  for i in range(18):
   x=-10+i*1.29
   if abs(x-3.58)<3.36 and j<3:continue
   z=10.63+j*.68+u(-.54,.82)
   boulder(x,1+j*1.52,z,u(2.87,4.54),u(2.8,3.95),u(2.56,4.39),j>2 or i%4==0)
 for x in [-7.81,-6.16,-4.1,-1.37]:
  boulder(x,1.11,7.42,u(1.71,2.97),u(1.49,2.49),2.04)
  for j in range(12):
   xx=x+u(-1.23,1.23);zz=u(5.02,6.81)
   boulder(xx,h(xx,zz)+.17,zz,u(.27,.88),u(.34,.94),u(.57,1.21),j%3==0)
 # A stone collar above the timber frame and stepped scree on the shoulders.
 for i in range(23):
  a=i*pi/23
  wedge(3.6,3.81,8.373,1,.81,2.96,3.71,a+.004,a+pi/23-.004,1.73,col('867964',u(.73,1.21)))
 for s in (-1,1):
  for j in range(22):
   x=3.6+s*u(3.22,5.85)
   z=u(6.41,8.94)
   boulder(x,h(x,z)+u(.14,1.46),z,u(.67,1.88),u(.55,1.84),1.6,j%4==0)
  for j in range(6):
   z=7.38+j*.73
   for l in range(10):
    box(3.6+s*2.48,1.19+l*.366,z,.36,.328,.791,col('634632',u(.72,1.13)),k=6)
  # The cable chain and recessed portal read against the dark end wall.
  for j in range(6):
   z=8.09+j*.502
   box(3.6+s*(1.95-.076*j),2.31,z,.188,3.46,.211,'483433',k=6)
   box(3.6,4.19-j*.071,z,4.11-.147*j,.18,.281,'513828',k=6)
  box(3.6+s*1.45,3.74,10.59,.041,.57,.043,iron,k=24)
  lamp(3.6+s*1.45,3.11,10.59)
  x=3.6+s*2.39
  for j in range(4):
   y=1.57+j*.82
   xx=x+s*(2.55-y)*.088
   box(xx,y,6.71,.62,.19,.153,iron,k=24)
   for t in (-1,1):rivet(xx+t*.186,y,6.606,.067)
  beam((3.6+s*1.31,4.96),(x,3.42),6.51,.086,bronze,.126,26)
 # Copper pick mark on a weathered lintel.
 for j in range(4):
  box(3.6,4.89+.192*j,6.46,2.21,.181,.21,col('785038',u(.78,1.13)))
 for x in (2.62,4.58):
  box(x,5.18,6.31,.152,.825,.107,iron,k=24)
  for y in (4.94,5.43):rivet(x,y,6.23)
 for s in (-1,1):
  beam((3.6-.36*s,4.84),(3.6+.27*s,5.41),6.27,.079,'d29959',.085,26)
  beam((3.6+.081*s,5.55),(3.6+.499*s,5.198),6.21,.112,'b6a77f',.106,24)
  rivet(3.6+.282*s,5.398,6.13)
 box(3.6,3.08,11.4,5.6,4.58,.33,'100f17',k=13)
 for i in range(3):
  z=9.73-i*1.36
  for s in [-1,1]:
   x=3.6+s*(2.26+i*.126)
   box(x,2.56,z,.52,5.13,.51,oak,s*.088)
   box(x,.9,z,.86,1.24,.88,stone,k=1)
   for y in (1.61,4.63):box(x+s*(2.55-y)*.088,y,z,.54,.21,.571,'424048',k=13)
   beam((x,3.45),(x-s*1.4,4.93),z-.15,.29,timber,.36)
   box(x,5.08,z-.43,.152,.156,.1,'c68a42',.77,13)
  box(3.6,5.09,z,6.39,.56,.71,oak)
  box(3.6,5.45,z,6.78,.178,.81,timber)
  if i==2:
   for x in [1.81,5.39]:
    box(x,4.72,z-.22,.04,.58,.039,timber)
    lamp(x,4.24,z-.22)
   for x in [1.13,4.88,6.22]:ivy(x,5.58,z-.49,.76,1.31)
 for j in range(20):
  z=4.51+j*.36
  box(3.6,h(3.6,z)+.053,z,2.46+u(-.12,.16),.131,.212,col('70533a',u(.73,1.17)))
  for s in (-1,1):
   box(3.6+s*1.064,h(3.6,z)+.127,z,.073,.069,.08,iron,k=24)
  for s in (-1,1):
   x=3.6+s*.849
   # A single bent strip per rise avoids a dotted highlight along the rail.
   Z=z+.36; y=h(x,z)+.24;Y=h(x,Z)+.24
   face([(x-.061,y,z),(x+.061,y,z),(x+.061,Y,Z),(x-.061,Y,Z)],'9d907f',24,(0,1,0))
   for side in (-1,1):
    xx=x+side*.061
    face([(xx,y-.121,z),(xx,y,z),(xx,Y,Z),(xx,Y-.121,Z)],iron,24,(side,0,0))
 for s in (-1,1):
  for j in range(27):
   x=3.6+s*u(1.12,1.67);z=u(4.48,7.28)
   boulder(x,h(x,z)+.04,z,u(.16,.41),u(.13,.33),.32,False)
 for x in (-5.86,-2.66):
  box(x,3.16,8.6,.274,5.18,.289,oak)
  beam((x,4.29),(x+(1 if x<-4 else -1),5.37),8.59,.21,timber)
 for j in range(7):box(-4.26,1.79+.51*j,8.53,3.19,.106,.17,timber)
 beam((-5.81,4.88),(-.64,6.87),8.37,.329,oak,.42)
 beam((-5.81,2.89),(-.84,6.82),8.43,.16,timber)
 for x in (-5.86,-2.66):
  for y in (2.06,3.74,4.86):
   box(x,y,8.34,.395,.209,.39,iron,k=24)
   rivet(x,y,8.111)
  beam((x-.74,1.09),(x+.02,2.49),8.19,.15,timber)
 for j in range(3):
  beam((-5.74,1.52+j*1.12),(-2.78,2.56+j*1.12),8.663,.138,oak)
 for side in (-1,1):
  rivet(-.9+.49*side,3.44,7.37)
  rivet(-.9+.49*side,3.95,7.37)
 hub=(-.89,6.73,8.12)
 shape('round',(0,0,-.13),(.361,.361,.21),iron,tag=24,batch=rotor)
 shape('round',(0,0,-.28),(.179,.179,.127),bronze,tag=26,batch=rotor)
 for i in range(16):
  a=i*pi/8
  box(.46*cos(a),.46*sin(a),0,.13,.191,.17,oak,a,batch=rotor)
  if i%2==0:box(.23*cos(a),.23*sin(a),0,.48,.07,.102,oak,a,batch=rotor)
 for s in [-1,1]:beam((-.9+.47*s,6.71),(-.9+.71*s,3.99),8.12,.043,timber,.043)
 for j in range(5):box(-.9,3.99-.16*j,8.12,1.49-.061*j,.158,1.22,oak)
 for x in (-1.41,-.39):box(x,3.69,7.46,.076,.84,.082,'34333b',k=13)
 # Curved tyre, inset wheel bosses, bolted bands and a raised ore load.
 for j in range(5):
  box(3.59,1.42+.173*j,7.22,1.86+.107*j,.169,1.38,col('965932',u(.73,1.18)))
 for j in range(31):
  x=u(2.61,4.53); y=2.21+.29*(1-abs(x-3.6))
  boulder(x,y, u(6.68,7.68),u(.37,.69),u(.24,.54),.41,False)
  if j%3==0:
   shape('blade',(x,y+.18,6.67),(.26,.43,.26),pick(['9bbdb3','ac7940','55a9a1']),tag=24,lean=u(-.541,.54))
 for y,w in [(1.36,2.07),(2.19,2.47)]:
  box(3.59,y,7.2,w,.119,1.57,iron,k=24)
  box(3.59,y+.041,6.38,w,.026,.072,'b0956a',k=26)
  for j in range(7):rivet(3.59+(j-3)*.137*w,y,6.372,.052)
 for s in [-1,1]:
  box(3.59+s*.789,1.79,6.47,.178,.884,.152,'3c3838',s*-.14,24)
  for y in (1.57,1.97):rivet(3.59+s*(.789+(y-1.79)*.14),y,6.362)
  x=3.6+s*.849
  disc(x,1.05,6.48,.72,.274,'28272d')
  hoop(x,1.05,6.302,.302,.059,'86786b',24,20)
  for j in range(8):
   a=j*pi/4
   beam((x,1.05),(x+.298*cos(a),1.05+.298*sin(a)),6.324,.049,'665149',.071,24)
  disc(x,1.05,6.271,.311,.113,'534034')
  rivet(x,1.05,6.202,.165)
 box(3.59,1.797,6.411,.48,.48,.119,iron,pi/4,24)
 box(3.59,1.797,6.318,.325,.325,.09,'b28551',pi/4,26)
 rivet(3.59,1.797,6.248)

{'Brook':brook,'Camp':camp,'Shrine':shrine,'Mine':mine}[name]()
if with_ground:
 sys.path.insert(0, str(here.parents[1]/'v03'))
 from battleground import dress_road
 dress_road(name, h, box)
frame.quad([(-83,-18,58),(83,-18,58),(83,38,58),(-83,38,58)],col('314b52'),12,(0,0,-1))
with (art/(name+'.bytes')).open('wb') as out:
 out.write(struct.pack('<3f',*hub))
 for group in [scene,rotor,ground,field,frame]:
  print(name,group.count(),len(group.faces)//12)
  out.write(struct.pack('<ii',group.count(),len(group.faces)//4))
  # Share one shader across all four scenes without changing WindFieldStudy.
  group.verts[35::36]=bytes(k+names.index(name)*32 for k in group.verts[35::36])
  out.write(group.verts)
  out.write(group.faces)
