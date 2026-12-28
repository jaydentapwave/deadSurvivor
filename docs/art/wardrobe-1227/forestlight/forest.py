"""Woodland settlement. Metres, +Z into the woods, y=0 at the combatants' feet."""
from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent.parent/'forest3d'))
from geometry import *
art=root/'Assets/Game/03.Resources/Art/ForestLight'
art.mkdir(exist_ok=True,parents=True)
details=random.Random(157)
jitter=details.uniform
choose=details.choice


timber='4a3026'
bark='432e23'
oak='805337'
stone='746c59'
moss='697333'
def box(x,y,z,w,h,d,c=timber,angle=0,k=6,yaw=0,batch=scene):
 shape('board',(x,y,z),(w,h,d),c,yaw,k,batch,angle)

def h(x,z):
 front=min(3.5,max(0,-z-4.3))
 stair=min(1,max(0,(z-5.25)/2.55))
 return front*(.121+.09*sin(1.4*x+z))+stair*(1.0+.09*sin(x+z*.62))+max(0,z-15)*.051+max(0,abs(x)-7)*.24*min(1,max(0,(z-3)/2.8))

for z in range(-20,44):
 for x in range(-30,30):
  ground.quad([(i,h(i,j),j) for i,j in [(x,z),(x+1,z),(x+1,z+1),(x,z+1)]],col('ffffff'),0)
# Architectural elements in the half-timbered lodge
def lodge(X,Z,S,big=False):
 Y=h(X,Z)-.08
 def block(x,y,z,w,a,d,c=timber,r=0,k=6):
  box(X+x*S,Y+y*S,Z+z*S,w*S,a*S,d*S,c,r,k)
 def strut(x,y,xx,yy,z,w,c=oak,d=.17):
  block((x+xx)/2,(y+yy)/2,z,hypot(xx-x,yy-y)+.04,w,d,c,atan2(yy-y,xx-x))
 def pane(x,y,z,w,a):
  block(x,y,z,w+.19,a+.23,.12,'34271f')
  block(x,y,z-.07,w,a,.04,'ffb345',0,4)
  for dx in [-.5,0,.5]:block(x+dx*w,y,z-.1,.062,a+.09,.052,timber)
  block(x,y,z-.12,w+.09,.065,.05,timber)
  block(x,y-a*.5-.095,z-.135,w+.35,.13,.32,oak)
 def gable(x,z,w,base,rise,depth):
  block(x,base*.46,z+depth/2,w,base*1.1,depth,'b2956c',0,2)
  for j in range(12):
   block(x,base+rise*(j+.5)/12,z+depth/2,w*(1-(j+.37)/12),rise/12+.014,depth,'936e4d',0,2)
  for side in [-1,1]:
   # Slightly bowed eaves, individual overhanging shingle courses
   for j in range(12):
    v=j/12; t=(j+1)/12
    ax=x+side*(w/2+.43)*v;bx=x+side*(w/2+.43)*t
    ay=base+rise*(1-v)**1.2;by=base+rise*(1-t)**1.2
    block((ax+bx)/2,(ay+by)/2+.075-j*.004,z+depth*.5-.16,hypot(bx-ax,by-ay)+.117,.172,depth+1.03,col(pick(['544d32','624333','674733','665435','565431','5e4b30']),u(.85,1.14)),atan2(by-ay,bx-ax),3)
    strut(ax,ay,bx,by,z-.71,.207,'71372b',.21)
    if j%3==0:block(bx,by-.07,z-.84,.11,.11,.15,'9b7942')
   dx=side*(w/2-.12)
   block(x+dx,base*.52,z-.05,.217,base*1.07,.225)
   strut(x+dx,base-.91,x+dx-side*.86,base-.09,z-.17,.147)
   strut(x+dx,base-.48,x+dx+side*.51,base-.1,z-.18,.132)
  block(x,base+rise+.14,z+depth*.5-.15,.31,.27,depth+1.39,'483325')
  block(x,base-.06,z-.07,w+.19,.23,.24)
  block(x,base+.5*rise,z-.104,.197,rise,.22)
  block(x,.2,z-.06,w+.09,.53,.12,'796e57',0,1)
 if big:
  # A cross-gable with its long ridge parallel to the clearing.
  block(0,1.23,1.72,6.55,2.61,3.45,'917859',0,2)
  # Individual shakes stand proud of the dark roof substrate.
  for j in range(14):
   v=j/14
   for n in range(23):
    x=-3.56+n*.319+(j%2)*.114
    if -1.74<x<.9 and j<9: continue
    z=-.66+2.39*v+jitter(-.044,.04)
    y=2.43+v**1.24*2.05+.12+jitter(-.018,.021)
    tile=col(choose(['99754a','725232','624332','86512e','8a7037','79632f','796539']),jitter(.84,1.19))
    block(x,y,z,.303+jitter(-.013,.008),.092,.295,tile,jitter(-.037,.037),18)
  for j in range(15):
   v=j/14
   y=2.43+v**1.24*2.05
   for sign in [-1,1]:
    z=1.73+sign*(2.39-2.39*v)
    block(0,y,z,7.31+.15*(1-v),.149,.363,col(['67503a','664733','614c36','625233'][j%4]),0,3)
    for side in [-1,1]:
     block(side*3.66,y+.012,z,.131,.212,.41,'694035')
  block(0,4.61,1.73,7.58,.22,.34,'624336')
  for x in [-3.2,-2.04,-1.5,1.14,2.09,3.21]:
   block(x,1.22,-.051,.169,2.57,.162)
   block(x,2.36,-.41,.181,.172,.94,oak)
  for x in [-3.05,1.28,2.2]:
   strut(x,.25,x+.71,.91,-.086,.137)
   strut(x+.71,1.88,x,2.42,-.086,.137)
  block(0,.35,-.09,6.61,.56,.17,'746854',0,1)
  for y in [.68,2.13]:block(0,y,-.132,6.64,.164,.216)
  for x in [-3.26,3.26]:
   block(x,1.17,-.67,.181,2.44,.185,oak)
   for sign in [-1,1]:strut(x,1.78,x+sign*.47,2.36,-.64,.128)
  for side in [-1,1]:
   strut(-.43+side*.52,2.82,-.43+side*1.24,3.54,-1.58,.164)
 else:gable(0,0,6.35,2.55,2.23,3.45)
 for dx in [-2.43,-1.64,1.74,2.49]:pane(dx,1.52,-.13,.48,.78)
 block(1.86,3.48,1,.71,3.57,.76,'877765',0,1)
 for i in range(2):block(1.86,5.24+.22*i,1,.88-i*.12,.175,.91-i*.12,'615446',0,1)
 gable(-.43,-1.22,2.66,2.81,1.87,1.34)
 pane(-.43,3.32,-1.36,.66,.61)
 # Planked, arched door with an iron frame and amber lamp
 block(-.43,1.04,-1.39,1.43,2.02,.24,'39271d')
 for j in range(7):
  t=(j-3)*.167; high=1.67+sqrt(.368-t*t)
  block(-.43+t,high*.5,-1.53,.156,high,.055,col('805132',u(.8,1.16)))
 for j in range(13):
  a=pi*j/12
  block(-.43+.725*cos(a),1.657+.725*sin(a),-1.61,.22,.18,.22,'967456',a+pi/2)
 for side in [-1,1]:
  for j in range(7):block(-.43+side*.73,.128+.218*j,-1.594,.22,.21,.19,'947456')
 for y in [.5,1.62]:block(-.86,y,-1.59,.41,.076,.06,'242328')
 block(-.08,1.03,-1.6,.12,.12,.12,'c39140')
 for j in range(3):block(-.43,.13-j*.086,-1.78-.286*j,1.9+.14*j,.24,.35,'93856b',0,1)
 if big:
  # Purlins, ridge ornaments, supports, iron straps and the inn lantern.
  for j in range(18):
   x=-3.55+j*.416
   block(x,2.334,-.77,.105,.155,.603,'694129')
   block(x,2.331,-1.079,.082,.095,.026,'ce9a55')
  for side in (-1,1):
   strut(-.43,4.86,-.43+side*.72,3.82,-2.09,.125,'a7592e')
   strut(-.43+side*.089,4.68,-.43+side*.627,3.82,-2.15,.033,'d6a453')
   strut(-.43+side*1.45,2.78,-.43+side*1.24,2.36,-1.84,.13)
   for i in range(6):
    block(-.43+side*.86,.25+i*.385,-1.58,.13,.32,.116,choose(['a48759','937143','946339']))
   block(-.43+side*.445,3.31,-1.54,.16,.824,.11,'724432')
   for i in range(3):block(-.43+side*.449,3.09+.22*i,-1.62,.17,.046,.074,'98724e')
  for j in range(9):
   x=-.43+(j-4)*.125
   block(x,2.028-.49*abs(j-4)/4,-1.61,.026,.211,.042,'bd8b45',-.57 if j<4 else .57)
  block(-.43,2.225,-1.746,.182,.211,.077,'e1b164',pi/4)
  block(-.43,2.226,-1.804,.108,.111,.041,'526856',pi/4)
  for y in [.39,1.35]:
   block(-.43,y,-1.58,1.157,.071,.052,'392d22')
   for x in [-.91,-.43,.048]:block(x,y,-1.619,.048,.052,.032,'d4a865')
  for x in [-2.43,-1.64,1.74,2.49]:
   block(x,1.02,-.4,.74,.166,.284,'795231')
   for j in range(9):
    shape('rock',(X+(x+jitter(-.32,.32))*S,Y+(1.13+jitter(-.03,.148))*S,Z-.47*S),(.133,.15,.171),choose(['739339','4d652d','69852d','b87843']),tag=7)
  for x in [-1.607,-1.415]:block(x,2.065,-1.915,.018,.37,.023,'37261b')
  block(-1.51,2.31,-1.645,.1,.47,.12)
  block(-1.51,2.07,-1.81,.205,.35,.205,'ffb757',0,4)
  for y in [1.86,2.27]:block(-1.51,y,-1.81,.324,.093,.32)
  block(-3.43,2.53,-.92,1.32,.091,.12)
  block(-3.255,2.495,-.45,.14,.161,1.23)
  strut(-3.14,2.08,-3.77,2.53,-.92,.068,'755331')
  for j in range(9):
   block(-3.7,2.39-.132*j,-.925+.086*sin(j*.73),.56 if j<7 else .56-.124*(j-6),.14,.035,'b63922' if j not in [1,6] else 'e4a746',.026,15)
def stack(x,y,z,n):
 for j in range(n):
  for k in range(n-j):
   px=x+(k-(n-j-1)*.5)*.343
   py=y+.17+j*.306
   pz=z+u(-.06,.06)
   shape('round',(px,py,pz),(.35,.346,1.03),bark,tag=6)
   shape('round',(px,py,pz-.528),(.282,.281,.028),col('b48354',u(.71,1.12)),tag=16)
 for sign in [-1,1]:box(x+sign*.179*n,y+.71,z-.38,.13,1.53,.14,oak)
lodge(5.09,12.04,1.18,True)
lodge(-9.74,15.2,.94)
lodge(-4.41,21,.83)
lodge(9.45,30,.71)
stack(7.64,1.13,10.86,5)
stack(-8.74,.18,5.24,5)
# Stair cut and terrace retaining wall with grass between stones
for j in range(6):
 z=5.13+.437*j
 box(-5.88,.014+j*.176,z,1.89,.26,.48,'837864',0,1)
 box(-5.88,.131+j*.176,z-.19,1.94,.06,.092,'a89b7c',0,1)
for j in range(3):
 for i in range(-17,19):
  x=i*.82+j*.25
  if abs(x+5.88)<1.29 or -4.6<x<1.35:continue
  y=.12+.248*j
  box(x,y,5.6+j*.36,.81,.249,.64,col('766857',u(.72,1.17)),u(-.028,.03),1)
  if j==2:box(x,y+.162,5.6+j*.36,.83,.11,.7,'606938',0,7)
# Cart and waterwheel
def wheel(x,y,z,r,n,batch,water=False):
 for j in range(n):
  a=j*2*pi/n
  for dz in ([-.38,.38] if water else [0]):
   box(x+r*cos(a),y+r*sin(a),z+dz,.11*r+.044,2.05*r*math.tan(pi/n),.115,"9c7144",a,batch=batch)
  if j%2==0:box(x+r*.5*cos(a),y+r*.5*sin(a),z,r,.064,.112,"9c7144",a,batch=batch)
  if water:box(x+r*cos(a),y+r*sin(a),z,.29,.105,.86,'68462b',a,batch=batch)
 shape('round',(x,y,z),(.34*r,.34*r,1 if water else .237),'9d7646',tag=6,batch=batch)
hub=(-6.53,h(-6.53,12.29)+1.36,12.29)
wheel(0,0,0,1.25,20,rotor,True)
box(-6.53,1.65,12.86,.274,2.02,.231,timber)
# Braced axle and spillway. The wheel is viewed from the front.
box(-6.53,1.746,11.71,.22,1.61,.25,'483427')
for side in [-1,1]:
 box(-6.53+.34*side,1.62,11.74,.161,1.48,.172,'583c26',.467*side)
box(-6.53,2.38,11.57,.382,.351,.18,'382a23')
shape('round',(-6.53,hub[1],11.456),(.222,.222,.252),'a77a47',tag=6)
for z in [11.87,12.61]:
 box(-9.19,3.25,z,3.52,.246,.094,'563228',-.078)
 box(-7.59,1.137,z,2.84,.246,.096,'55402a')
box(-9.19,3.18,12.23,3.5,.102,.747,'513a2e',-.078)
box(-7.18,1.117,12.232,3.15,.065,.762,'496877',k=17)
for j in range(4):
 x=-7.53+j*.064;z=11.915+j*.148
 field.quad([(x-.21,1.13,z),(x+.138,1.13,z+.216),(x+.107,3.2,z+.262),(x-.111,3.2,z)],col('74949a'),17,(0,.46,-.89))
for i in range(4):
 box(-3.54,.52+i*.192,5.35,1.84,.176,.91,col('754b2f',u(.8,1.15)),-.095)
for x in [-4.24,-2.84]:box(x,.902,4.858,.122,1.05,.129)
for z in [4.68,5.96]:
 box(-2.2,.43,z,2.53,.113,.115,oak,-.199)
 wheel(-3.78,.57,z-.29,.557,14,scene)
for j in range(8):
 box(-3.23,1.26+.082*sin(j*.64),4.973+j*.123,1.01,.153,.164,'505766',-.095,2)
for j in range(12):
 box(-3.746+j*.092,1.061+.064*sin(j*1.71),4.736-.041*cos(j*1.82),.109,.461+.091*sin(j*2.2),.062,'475163',-.054,2)
# Each sweeping branch has two skewed, crossed, needle-cut planes.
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
 if z>0 and (abs(x+5.9)<1.1 or -4.61<x<1.58):continue
 size=u(.28,1.07)*(.6+.62*min(abs(x)/9.,1))
 y=h(x,z);angle=u(0,6.28)
 shape('rock',(x,y,z),(size,size*.88,size*.79),col('696454',u(.55,1.26)),angle,1)
 shape('rock',(x,y+size*.18,z),(size*.92,size*.68,size*.76),col('617032',u(.48,1.22)),angle,7)
for i in range(4900):
 x=u(-15,15);z=pick([u(-10,-5.35),u(3.45,8.45),u(4.37,13)])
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
 if z>0 and -6.9<x<1.42:continue
 scale=u(.36,.97)
 for j in range(10):
  limb(x,h(x,z)+.02,z,j*2.4,u(.34,.97)*scale,.145*scale,u(.23,.73)*scale,col(pick(['607f2e','869934','395824']),u(.8,1.21)),9)
# Recessed vertical silhouettes on both sides of the lane
for i,x in enumerate([-5.42,-3.9,-3.73,-1.78,-1.05,.23,1.41,3.11,4.54]):
 pine(x,17+3.15*(i%3),.24+.22*(i%2))
# Extra dressing only in the light study
from dressing import dress
dress(h,box,limb)
# Dark forest floor below the distant atmospheric veil.
frame.quad([(-83,-18,58),(83,-18,58),(83,38,58),(-83,38,58)],col('314b52'),12,(0,0,-1))
with (art/'Glade.bytes').open('wb') as out:
 out.write(struct.pack('<3f',*hub))
 for group in [scene,rotor,ground,field,frame]:
  print(group.count(),len(group.faces)//12)
  out.write(struct.pack('<ii',group.count(),len(group.faces)//4));out.write(group.verts);out.write(group.faces)
