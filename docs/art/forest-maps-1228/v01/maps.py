"""Generate one FP1 study per process so batches and random streams stay independent."""
from pathlib import Path
import subprocess
import sys
here = Path(__file__).resolve()
names = ("Brook", "Camp", "Shrine", "Mine")
if len(sys.argv) == 1:
    for name in names:
        subprocess.run([sys.executable, "-B", str(here), name], check=True)
    sys.exit()
name = sys.argv[1]
if name not in names:
    raise ValueError(name)
sys.path.insert(0, str(here.parents[2] / 'wardrobe-1227/forest3d'))
from geometry import *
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

def boulder(x,y,z,w,height,d,green=True):
 a=u(-.27,.27)
 shape('rock',(x,y,z),(w,height,d),col(stone,u(.54,1.11)),a,13,lean=u(-.13,.13))
 if green:shape('rock',(x,y+.29*height,z),(w*.92,height*.51,d*.91),col(moss,u(.54,1.1)),a,7)

def ivy(x,y,z,r,length):
 for _ in range(int(r*16)+2):
  xx=x+u(-r,r)
  for n in range(int(length*u(.25,1.25)/.094)):
   xx+=u(-.053,.045)
   leaf(xx,y-.094*n,z+u(-.03,.03),u(.038,.111),.157,col(pick(['6c802e','526425','74902e','a8a535']),u(.65,1.04)),u(-.5,.5))

def lamp(x,y,z):
 for s in (-1,1):
  box(x,y+s*.231,z,.39,.078,.35,timber)
  box(x+s*.134,y,z-.136,.031,.43,.053,timber)
 box(x,y,z,.27,.433,.24,'ffcc78',k=21)
 box(x,y,z-.15,.345,.037,.035,timber)
 shape('blade',(x,y+.344,z),(.46,.193,.47),'644025',tag=6)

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
 if name=='Mine' and z>4 and abs(x-3.6)<1.65:continue
 if z>0 and (abs(x+5.9)<1.1 or -4.61<x<1.58):continue
 size=u(.28,1.07)*(.6+.62*min(abs(x)/9.,1))
 y=h(x,z);angle=u(0,6.28)
 shape('rock',(x,y,z),(size,size*.88,size*.79),col('696454',u(.55,1.26)),angle,1)
 shape('rock',(x,y+size*.18,z),(size*.92,size*.68,size*.76),col('617032',u(.48,1.22)),angle,7)
for i in range(4900):
 x=u(-15,15);z=pick([u(-10,-5.35),u(3.45,8.45),u(4.37,13)])
 if name=='Brook' and z>5.5 and -4<x<7:continue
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
 # The shared FP1 light at the old porch now comes from the keystone lantern.
 box(3.31,3.83,9.91,.069,.81,.069,timber)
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
 box(1.8,.384,11.14,10.98,.09,11.04,'327c88',k=17)
 for _ in range(260):
  x=u(-3.6,7.1);z=u(5.67,16.3)
  box(x,.448,z,u(.065,.61),.013,u(.021,.095),pick(['8fb7ae','599993','b1d7cf','5f8587']),k=13)
 for s in (-1,1):
  for i in range(19):
   z=6+i*.51
   boulder(1.7+s*u(4.62,5.61),.67,z,u(1,2.76),u(1.15,3.22),1.7)
 for i in range(27):boulder(-4+i*.42,.31,u(5.21,5.91),u(.41,1.38),u(.49,.96),.81)
 # Individual arch stones with a darker recessed vault and a raised key.
 for i in range(27):
  a=(i+.5)*pi/27; r=3.43; y=.62+sin(a)*r*.83; x=2.21+r*cos(a)
  box(x,y,11.8,.84,.45,2.53,'635b4e',a,1)
  box(x,y,10.49,.83 if i!=13 else 1.07,.383,.36,col('968970',u(.84,1.16)),a,1)
  box(x,.62+sin(a)*3.28,10.4,.158,.451,.35,'a4a285',a,1)
 for i in range(-15,16):
  x=2.21+i*.53; y=4.04-.036*i*i*.45
  bottom=.63+2.82*sqrt(max(0,1-((x-2.21)/3.41)**2))
  if y>bottom:box(x,(y+bottom)*.5,11.68,.542,y-bottom,2.37,stone,k=1)
  box(x,y,11.61,.55,.23,2.83,'9b9277',-.06*i,1)
  box(x,y+.16,10.33,.56,.15,.58,moss,-.06*i,7)
  if i%4==0:
   box(x,y+.57,10.45,.27,1,.33,stone,k=1)
   box(x,y+1.08,10.45,.43,.13,.48,'aba586',k=1)
   if i in [-8,8]:lamp(x,y+1.37,10.45)
  if -12<=i<=12:box(x,y+.78,10.46,.57,.115,.15,oak,-.06*i)
  if i%3==1:ivy(x,y+.18,10.04,.51,u(.31,1.54))
 for i in range(31):
  x=1.68+u(-.37,.37)
  z=u(5.57,6.05)
  boulder(x,.48,z,.76,.68,.94)
 box(1.68,1.36,5.91,.143,1.73,.141,timber)
 lamp(1.68,2.37,5.91)
 for i in range(24):
  x=u(-9,-4.27);z=u(7,15)
  boulder(x,h(x,z)+.24,z,u(.71,2.81),u(.7,2.63),1.72)
 pine(-6.26,11,.72,True)

def camp():
 def tent(x,z,r,c):
  y=h(x,z)-.12
  def pos(a,b):return (x+a*r,y+b*r)
  for s in [-1,1]:
   for j in range(12):
    a=j/12;b=(j+1)/12
    p=pos(s*3.11*a,4.67*(1-a)**1.34+.22)
    q=pos(s*3.11*b,4.67*(1-b)**1.34+.22)
    beam(p,q,z+2,.125*r,col(c,u(.84,1.14)),4.4,15)
    beam(p,q,z-.26,.16*r,'e7b460',.134,15)
    beam((p[0],p[1]-.24*r),(q[0],q[1]-.24*r),z-.29,.09*r,'e3ad59',.12,15)
   beam(pos(s*2.21,0),pos(-s*.28,5.18),z-.17,.136*r,oak)
   for i in range(18):
    t=(i+.5)/18
    width=(1-t)*r
    box(x+s*1.58*width,y+t*4.59*r,z,2.07*width,.267*r,.11,col(c,u(.68,1)),k=15)
   box(x+s*3.65*r,y+.3,z-.11,.12,.89,.13,timber)
   beam(pos(s*3.65,.47),pos(s*1.62,2.01),z-.08,.033,'b5884f',.032)
  box(x,y+4.99*r,z+2,.21,.21,5.54,oak)
  field.quad([(x-2*r,y,z+1.7),(x+2*r,y,z+1.7),(x+.01,y+4.61*r,z+1.7),(x-.01,y+4.61*r,z+1.7)],col('281a19'),13,(0,.2,-1))
  box(x,y+4.29*r,z-.36,.046,1.35*r,.044,timber)
  lamp(x,y+3.37*r,z-.32)
 tent(4.72,10.5,1.01,'ad4123')
 beam((3.3,3.34),(3.68,4.54),9.82,.067,timber)
 lamp(3.31,3.34,9.82)
 tent(-6.79,12.69,.83,'367778')
 tent(-1.58,18,.75,'c59748')
 for x,y in [(-7.22,4.71),(1.45,5.17),(8.5,4.27)]:
  box(x,y*.5,7.36,.152,y+.63,.15,oak)
  for j in range(4):box(x,y-j*.055,7.36,.207,.034,.19,'c69962')
 cord(-7.22,4.71,1.45,5.17,7.36,1.38,True)
 cord(1.45,5.17,8.5,4.27,7.36,.86,True)
 for x,y,z in [(-5.7,.77,6),(-4.6,.77,6),(-5.22,1.76,6),(6.9,1.45,7),(7.95,1.45,7)]:
  box(x,y,z,.97,.96,1,oak)
  for s in (-1,1):
   box(x,y+s*.41,z-.56,1,.1,.08,timber)
   box(x+s*.419,y,z-.56,.104,.94,.08,timber)
  box(x,y,z-.58,1.19,.125,.076,'ae7950',.77)
 for j in range(9):
  a=j*2*pi/9
  boulder(-2.78+cos(a)*.82,1.01,7.62+sin(a)*.66,.46,.42,.38,False)
  shape('blade',(-2.78+cos(a)*.27,1.42,7.62+sin(a)*.24),(.34,u(.44,1.23),.32),'ffad34',tag=4,lean=u(-.36,.36))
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
 for x,z,H in [(-7.15,10,3.25),(-4.91,10.64,4.54),(-3.5,10.14,2.11),(.42,9.88,2.46),(6.86,10,3.54),(8.11,9.64,2.47)]:
  y=h(x,z)
  for j in range(5):
   box(x,y+(j+.5)*H/5,z,1.18-.074*j,H/5-.036,1.08,col('877d66',u(.81,1.14)),u(-.031,.031),1)
  box(x,y+H,z,1.1,.26,1.24,stone,k=1)
  boulder(x,y+H+.12,z,.98,.34,1.1)
  ivy(x,y+H+.24,z-.62,.59,1.37)
  box(x,y+H*.66,z-.57,.47,.47,.13,'392d2e',.785,13)
  box(x,y+H*.66,z-.66,.245,.245,.09,'9cefd8',.785,13)
 for j in range(7):
  box(X,.24+j*.172,6.42+j*.49,4.91-.19*j,.337,1.01,col('7d776b',u(.81,1.18)),k=1)
 for j,w in enumerate([2.65,2.32,1.77,1.45,1.87,2.14]):
  box(X,1.32+.21*j,9.93,w,.224,w*.74,stone,k=1)
 for side in (-1,1):
  for j in range(14):
   a=(j+.2)*pi/16
   box(X+side*1.76*sin(a),3.64-1.79*cos(a),10.13,.471,.345,.61,col('948a70',u(.84,1.09)),-side*a,1)
   if j%4==2:box(X+side*1.76*sin(a),3.64-1.79*cos(a),9.79,.157,.165,.087,'e7be62',.785-side*a,13)
  for j in range(2):
   x=X+side*(1.46+j*.51)
   z=8.25-.85*j
   box(x,1.31-.25*j,z,.38,.71,.39,stone,k=1)
   lamp(x,1.94-.25*j,z)
 for dy in [-1,1]:
  shape('blade',(X,3.71+dy*.72,9.97),(1.32,1.45,1.34),'65fbe2',tag=13,lean=0 if dy>0 else pi)
  shape('blade',(X,3.71+dy*.41,9.41),(.465,.87,.67),'d0fff1',tag=13,lean=0 if dy>0 else pi)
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
  boulder(x,1.11,7.42,u(1.91,3.49),u(1.97,3.22),2.04)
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
  box(3.6,h(3.6,z)+.089,z,2.73,.16,.21,timber)
  for s in (-1,1):
   x=3.6+s*.849
   for k in range(4):
    zz=z+.09*k
    box(x,h(x,zz)+.19,zz,.128,.11,.103,'c1b294',k=13)
 for x in (-5.86,-2.66):
  box(x,3.16,8.6,.274,5.18,.289,oak)
  beam((x,4.29),(x+(1 if x<-4 else -1),5.37),8.59,.21,timber)
 for j in range(7):box(-4.26,1.79+.51*j,8.53,3.19,.106,.17,timber)
 beam((-5.81,4.88),(-.64,6.87),8.37,.329,oak,.42)
 beam((-5.81,2.89),(-.84,6.82),8.43,.16,timber)
 hub=(-.89,6.73,8.12)
 for i in range(16):
  a=i*pi/8
  box(.46*cos(a),.46*sin(a),0,.13,.191,.17,oak,a,batch=rotor)
  if i%2==0:box(.23*cos(a),.23*sin(a),0,.48,.07,.102,oak,a,batch=rotor)
 for s in [-1,1]:beam((-.9+.47*s,6.71),(-.9+.71*s,3.11),8.12,.043,timber,.043)
 for j in range(5):box(-.9,3.11-.16*j,8.12,1.49-.061*j,.158,1.22,oak)
 for x in (-1.41,-.39):box(x,2.81,7.46,.076,.84,.082,'34333b',k=13)
 # Ore wagon, reinforcing straps, flanged wheels
 for j in range(5):box(3.59,1.28+.19*j,7.22,1.89+.105*j,.186,1.38,oak)
 for j in range(19):boulder(u(2.71,4.47),u(2.05,2.29),u(6.93,7.71),.47,.42,.44,False)
 for s in [-1,1]:
  box(3.59+s*.79,1.66,6.47,.171,1.06,.152,'3c3838',s*-.14,13)
  shape('round',(3.59+s*.81,1.03,6.48),(.62,.62,.24),'332c29',tag=6)
  shape('round',(3.59+s*.81,1.03,6.32),(.26,.26,.12),'b59967',tag=6)

{'Brook':brook,'Camp':camp,'Shrine':shrine,'Mine':mine}[name]()
frame.quad([(-83,-18,58),(83,-18,58),(83,38,58),(-83,38,58)],col('314b52'),12,(0,0,-1))
with (art/(name+'.bytes')).open('wb') as out:
 out.write(struct.pack('<3f',*hub))
 for group in [scene,rotor,ground,field,frame]:
  print(name,group.count(),len(group.faces)//12)
  out.write(struct.pack('<ii',group.count(),len(group.faces)//4))
  out.write(group.verts)
  out.write(group.faces)
