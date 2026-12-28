"""Local FormFrame solids and the binary layout used by WindFieldStudy."""
from pathlib import Path
import sys, random, struct, math
from math import sin, cos, pi, sqrt, atan2, hypot
sys.path.insert(0,str(Path(__file__).resolve().parent.parent/'wind3d'))
import models
from models import root,read_glb,node_meshes
models.work=work=root/'output/direction/wardrobe-1227/forest3d/build'
art=root/'Assets/Game/03.Resources/Art/ForestStudy'
work.mkdir(parents=True,exist_ok=True)
art.mkdir(parents=True,exist_ok=True)
for key,expr in {
 'board':'box(1,1,1)',
 'post':'cyl(.5,1,.385,segs=9,axis="y")',
 'trunk':'cyl(.55,1,.29,segs=8,axis="y")',
 'rock':'sphere(.55,segs=6,rings=4)',
 'ashlar':'box(1,1,1,bevel=.075)',
 'round':'cyl(.5,1,.5,segs=10,axis="z")',
 'blade':'cyl(.54,1,.01,segs=5,axis="y")'
}.items():
 models.build(key,key+' = '+expr+' | mat("base",color="#603724")')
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
library={}
def shape(key,xyz,scale,color=None,yaw=0,tag=1,batch=scene,lean=0):
 if key not in library:
  doc,blob=read_glb(work/(key+'.glb'));library[key]=list(node_meshes(doc,blob))
 X,Y,Z=xyz; sx,sy,sz=scale if isinstance(scale,tuple) else (scale,)*3
 a,b=cos(yaw),sin(yaw);dl,el=cos(lean),sin(lean)
 for name,m in library[key]:
  t=tag
  clr=color if isinstance(color,tuple) else col(color)
  start=batch.count()
  for (x,y,z),(nx,ny,nz),uv in zip(m['position'],m['normal'],m['uv']):
   x,y,z=x*sx,y*sy,-z*sz;nx,ny,nz=nx/sx,ny/sy,-nz/sz
   x,y=x*dl-y*el,x*el+y*dl;nx,ny=nx*dl-ny*el,nx*el+ny*dl
   batch.add((X+x*a+z*b,Y+y,Z+z*a-x*b),(nx*a+nz*b,ny,nz*a-nx*b),clr,t,uv)
  tris=m['triangles']
  for i in range(0,len(tris),3):batch.tri(start+tris[i],start+tris[i+2],start+tris[i+1])
