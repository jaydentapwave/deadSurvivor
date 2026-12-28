"""Wind study. Run from this directory. FormFrame is only invoked locally."""
from pathlib import Path
import os, sys, json, math, random, collections, subprocess, shutil, struct, hashlib
root=Path(__file__).resolve().parents[4]
source=root/'output/reference/formframe-1227'
work=root/'output/direction/wardrobe-1227/wind3d/build'
art=root/'Assets/Game/03.Resources/Art/WindStudy'
work.mkdir(parents=True,exist_ok=True);art.mkdir(exist_ok=True,parents=True)
sys.path.insert(0,str(root/'Tools'))
from dq_glb_to_mesh import read_glb,node_meshes
def build(name,script):
 job=work/(name+'.json')
 output=work/(name+'.glb')
 msg=json.dumps(dict(op='make-model',output=output.name,script=script,overwrite=True))
 if job.exists() and job.read_text()==msg and output.exists():return
 job.write_text(msg)
 env=dict(os.environ,FORMFRAME_NO_DAEMON='1',HOME=str(work),TMPDIR=str(work))
 r=subprocess.run([os.getenv('FORMFRAME_BIN',str(source/'formframe')),'submit','--no-daemon','--json',str(job)],cwd=work,env=env,timeout=55,capture_output=True)
 if r.returncode or not output.exists():raise RuntimeError((r.stderr+r.stdout)[:780])
 print(name,len(output.read_bytes()))
def models():
 # Split the sails from the approved prototype at authoring time, before merging materials.
 mm=(Path(__file__).with_name('mill.mm')).read_text().splitlines()
 body=[];wheel=[]
 for line in mm:
  left,attr=line.split(' | mat(')
  ident,parts=left.split(' = ')
  import re
  shapes=re.split(r',(?=(?:box|cyl)\()',parts[6:-1]) if parts.startswith('merge(') else [parts]
  for rotor,lines in [(False,body),(True,wheel)]:
   group=[v for v in shapes if (('| move(0,3.63,0)' in v or 'axis="z"' in v) == rotor)]
   if group:
    exp='merge('+','.join(group)+')' if len(group)>1 else group[0]
    lines.append(ident+' = '+exp+(' | move(0,-3.63,-1.64)' if rotor else '')+' | mat('+attr)
 build('tower','\n'.join(body));build('wheel','\n'.join(wheel))
 build('spruce',Path(__file__).with_name('spruce.mm').read_text())
 # All solid scenery primitives are authored in FormFrame. The low facet count is intentional.
 build('beam','beam = box(1,1,1) | mat("timber",color="#79502e")')
 build('stem','stem = cyl(0.5,1,0.36,segs=7,axis="y") | mat("trunk",color="#51332a")')
 build('crown','crown = sphere(.51,segs=7,rings=4) | mat("canopy",color="#708035")')
 build('stone','stone = box(1,1,1,bevel=.115) | mat("shale",color="#867564")')
 build('spire','spire = cyl(0.5,1,0.022,segs=6,axis="y") | mat("leaf",color="#3a624f")')
 build('cap','cap = cyl(.72,1,.04,segs=4,axis="y") | rot(0,45,0) | mat("tile",color="#764237")')
if __name__=='__main__':
 models()
 for f in sorted(work.glob('*.glb')):
  g,b=read_glb(f);print(f.stem,json.loads((work/(f.stem+'.json')).read_text())['op'] if f.stem!='spruce' else '',[(n,len(m['triangles'])//3) for n,m in node_meshes(g,b)])
