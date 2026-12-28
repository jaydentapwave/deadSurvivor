"""Compose FormFrame models into static batches. +Z points away from the player."""
from models import *
from math import sin,cos,pi,sqrt
models()
rng=random.Random(1227)
u=rng.uniform
pick=rng.choice
def vec(x,y,z):return x,y,z
def col(c,t=1):return tuple(min(255,int(i*t)) for i in bytes.fromhex(c))
def offset(c,t):return tuple(min(255,int(i*t))for i in c)
class Group:
 def __init__(self):
  self.verts=bytearray();self.faces=bytearray()
 def add(self,p,n,c,tag,uv=(0,0)):
  self.verts.extend(struct.pack('<8f4B',*p,*n,*uv,*c,tag))
 def tri(self,a,b,c):self.faces.extend(struct.pack('<3I',a,b,c))
 def count(self):return len(self.verts)//36
 def quad(self,pts,c,tag,n=(0,1,0)):
  off=self.count()
  for pt,uv in zip(pts,((0,0),(1,0),(1,1),(0,1))):self.add(pt,n,c,tag,uv)
  self.tri(off,off+2,off+1);self.tri(off,off+3,off+2)
scene,rotor,ground,field,frame=[Group() for _ in range(5)]
palette={'wood':'593622','lime':'e0bb88','oak':'995832','shale':'817463','rust':'75271b','tile':'c44a2a','light':'ffbd4d','band':'ab3022','sail':'f4cc87','bark':'543931','moss':'456533','needle':'183e37','bud':'688436','sun':'8c9c3c'}
library={}
def shape(key,xyz,scale,color=None,yaw=0,tag=1,batch=scene,lean=0):
 if key not in library:
  doc,blob=read_glb(work/(key+'.glb'));library[key]=list(node_meshes(doc,blob))
 X,Y,Z=xyz; sx,sy,sz=scale if isinstance(scale,tuple) else (scale,)*3
 a,b=cos(yaw),sin(yaw);dl,el=cos(lean),sin(lean)
 for name,m in library[key]:
  mat=name.split('_')[-1];base=color or palette[mat];t=({'light':4,'lime':2,'tile':3,'sail':5,'wood':6,'oak':6}.get(mat,tag) if not color else tag)
  clr=col(base) if isinstance(base,str) else base
  start=batch.count()
  for (x,y,z),(nx,ny,nz),uv in zip(m['position'],m['normal'],m['uv']):
   x,y,z=x*sx,y*sy,-z*sz;nx,ny,nz=nx/sx,ny/sy,-nz/sz
   x,y=x*dl-y*el,x*el+y*dl;nx,ny=nx*dl-ny*el,nx*el+ny*dl
   batch.add((X+x*a+z*b,Y+y,Z+z*a-x*b),(nx*a+nz*b,ny,nz*a-nx*b),clr,t,uv)
  tris=m['triangles']
  for i in range(0,len(tris),3):batch.tri(start+tris[i],start+tris[i+2],start+tris[i+1])
def height(x,z):
 if z<5:return .035*sin(.8*x+z*.57)*max(0,-z-4)
 return .105*min(8,z-5)-.125*max(0,z-13)+min(1,(z-5)*.08)*(.32*sin(.37*x+.6*z)+.55*sin(x*.19+.18*z)+.78*sin(z*.33))
def beam(x,y,z,w,h,d,c,angle=0,lean=0,tag=6):
 shape('beam',(x,y,z),(w,h,d),c,angle,tag,lean=lean)
# Active play plane and rolling terraces
for j in range(-15,64):
 for i in range(-44,44):
  ground.quad([(a,height(a,b),b) for a,b in [(i,j),(i+1,j),(i+1,j+1),(i,j+1)]],(255,255,255),0)
# Separate wheel has its own local origin, old combined mesh must never turn as a whole.
x,z=-5.86,8.35
base=height(x,z)-.07
scale=1.16
shape('tower',(x,base,z),scale)
shape('wheel',(0,0,0),scale,batch=rotor)
hub=(x,base+3.63*scale,z-1.64*scale)
for j in range(4):beam(x,base+.02-.085*j,z-1.79-.28*j,1.55+.11*j,.22,.41,'9d876b',tag=1)
# Low terrace with a gate in front of the windmill
def wall(x,z):
 for h in range(2):
  dx=x+.31*h; y=height(dx,z)
  beam(dx,y+.13+.253*h,z,.68,.25,.48,col(pick(['77634b','95846c','85735b','655747']),u(.87,1.12)),u(-.09,.09),u(-.055,.055),1)
  if h:beam(dx,y+.526,z,.697,.07,.50,'747339',0,0,7)
for i in range(-23,5):
 if abs(.71*i-x)>1.34:wall(.71*i,5.8+.05*sin(i))
def fence(x,z,yaw,count):
 for i in range(count+1):
  xx=x+1.61*i*cos(yaw);zz=z-1.61*i*sin(yaw);y=height(xx,zz)
  beam(xx,y+.44,zz,.16,1.13,.17,'654126',yaw,u(-.06,.06))
  beam(xx,y+1,zz,.19,.086,.19,'bd9155',yaw)
  if i<count:
   for h in [.33,.75]:beam(xx+.81*cos(yaw),y+h,zz-.81*sin(yaw),1.71,.126,.10,'966037',yaw,-.04)
fence(3.44,5.99,-.28,8);fence(-14,5.33,.09,4)
# Pine-covered hills. Far trees are simplified tiers, each tier made in FormFrame.
for j in range(232):
 x=u(-39,39);z=u(22,51);y=height(x,z);s=u(1.2,3.65)
 for i in range(3):
  shape('spire',(x,y+s*(.3+.205*i),z),(s*(.48-.077*i),s*.56,s*(.48-.077*i)),col(['294337','385336','4b623a'][i],u(.84,1.11)),x,7)
for x,z,s in [(-10,10,1.26),(-8.6,11,.96),(-12,7,1.12),(12,11,1.09),(8.1,13,.87),(6.9,14,.68),(10,14,.9),(14,10,.97),(-2.65,14,.54)]:
 shape('spruce',(x,height(x,z)-.12,z),s,yaw=x,tag=7)
# Thick foreground oaks, branching stems and clustered facets
def oak(x,z,s):
 y=height(x,z)
 shape('stem',(x,y+2.57*s,z),(1.05*s,5.9*s,1.1*s),'523024',tag=6,lean=.12)
 leaf=random.Random(488)
 for k in range(7):
  a=k*2.4;f=cos(a);g=sin(a)
  shape('stem',(x+.93*f*s,y+(3.6+k*.21)*s,z-.93*g*s),(.39*s,3.31*s,.35*s),'493020',a,6,lean=-.96)
  for i in range(11):
   dx=2.55*f+u(-1.2,1.2);dz=-2.55*g+u(-1.15,1.15);h=4.56+.205*k+u(-.62,.58)
   shape('crown',(x+dx*s,y+h*s,z+dz*s),(u(1,2.25)*s,u(.78,1.48)*s,u(1.1,2.6)*s),col(pick(['384718','5a6e23','758426','57651e','8b9328']),u(.8,1.1)),u(0,6.28),8,lean=u(-.35,.35))
   for j in range(39):
    a=leaf.random()*6.28
    xx=x+(dx+.93*cos(a))*s;zz=z+(dz+.87*sin(a))*s
    yy=y+(h+leaf.uniform(-.58,.34))*s
    w=leaf.uniform(.047,.19)*s
    field.quad([(xx-w,yy,zz),(xx,yy-.85*w,zz+.03),(xx+w,yy+w*.33,zz),(xx,yy+w,zz+.08)],col(leaf.choice(['45601c','485419','89982c','29391c','375521','607522']),leaf.uniform(.7,1.12)),8,(0,.35,-.7))
oak(10.02,3.55,1.38);oak(-13.6,2.7,1.41)
# Red field pennant on the oak
beam(8.58,3.67,2.96,2.53,.105,.108,'694531')
for j in range(8):
 beam(7.62,3.55-j*.152,2.95+.088*sin(j),.55-.027*j,.179,.051,'b53324' if j!=1 else 'e2ac5b',lean=.03)
# Farmhouse roofs beyond the wheat
for x,z,s in [(5,17,1.2),(3.3,18,.81),(-12,19,1.7),(11,20,1.42)]:
 y=height(x,z);beam(x,y+1.02*s,z,1.82*s,2.2*s,1.73*s,'bd9d74',tag=2)
 shape('cap',(x,y+2.65*s,z),(2.35*s,1.28*s,2.09*s),'9a4630',tag=3)
 beam(x+.58*s,y+2.73*s,z,.26*s,1.17*s,.3*s,'84614b',tag=2)
 for dx in [-.42,.42]:beam(x+dx*s,y+1.62*s,z-.88*s,.21*s,.36*s,.08*s,'ffc468',tag=4)
# Grass clumps and stalks. UV height controls wind weight.
def blade(x,y,z,w,h,c,kind,sway):
 field.quad([(x-w,y,z),(x+w,y,z),(x+w+sway,y+h,z+.026),(x-w+sway,y+h,z+.026)],c,kind,(0,.73,-.64))
for i in range(11700):
 x=u(-17,17);z=u(6,20)
 if (abs(x+5.86)<1.86 and z<10.3) or (abs(x+5+sin(z)*.45)<.93 and z<8.8):continue
 y=height(x,z)-.072;h=u(.46,1.04);w=u(.09,.205)
 if x>3 and z<5.6+(x-3)*.287+1.:h*=.36
 if z>11:h*=1.-.46*max(0,cos((x-1)*.36))
 blade(x,y,z,w,h,col(pick(['eeb53b','e1a433','f3c755','c38b27','bd7521']),u(.88,1.14)),9,u(-.19,.19))
for i in range(3900):
 x=u(-15,15);z=pick([u(3.27,6),u(-9,-5.1)])
 if z>0 and abs(x+5.8)<1.04:continue
 h=u(.09,.49)*min(1,(z-3.2 if z>0 else -z-4.1)*1.31)
 y=height(x,z)-.02
 blade(x,y,z,u(.071,.21),h,col(pick(['61741b','39581a','97a82b','a59c31']),u(.78,1.14)),10,u(-.16,.16))
 if i%14==0:blade(x,y+h*.69,z-.04,u(.038,.097),u(.074,.142),col(pick(['ff4320','e52414','fee8b6','ffba23'])),11,.025)
for i in range(105):
 x=u(-14,14);z=pick([u(4.6,6.3),u(-8.3,-5.25)])
 if abs(x+5.86)<1.08 and z>0:continue
 shape('crown',(x,height(x,z)+.08,z),(u(.44,1.24),u(.34,.94),.65),col(pick(['536118','687323','424b1a'])),x,8)
for i in range(33):
 x=u(-10,10);z=pick([u(3.6,4.3),u(-6,-4)])
 shape('stone',(x,height(x,z),z),(u(.11,.43),u(.06,.23),u(.11,.32)),col('938265',u(.74,1.15)),x,1)
# Mountain panorama is limited to the distant ridge of the project's own original backdrop.
frame.quad([(-58,-17,90),(58,-17,90),(58,33,90),(-58,33,90)],(255,255,255),12,(0,0,-1))
with (art/'Valley.bytes').open('wb') as out:
 out.write(struct.pack('<3f',*hub))
 for group in [scene,rotor,ground,field,frame]:
  print(group.count(),len(group.faces)//12)
  out.write(struct.pack('<ii',group.count(),len(group.faces)//4));out.write(group.verts);out.write(group.faces)
