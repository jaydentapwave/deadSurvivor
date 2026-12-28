"""Package local Unity renders, retaining full-resolution stills and each source concept."""
from pathlib import Path
import subprocess,shutil,zipfile
here=Path(__file__).resolve().parent
root=here.parents[3]
out=root/'output/direction/wardrobe-1227/regions'
names='mill bridge grove camp pass lake maple harbor'.split()
parts=[]
for name in names:
    target=out/name
    assert len(list(target.glob('[0-9][0-9][0-9][0-9].jpg')))==96,name
    shutil.copyfile(here.parent/'scenery/road'/(name+'.png'),target/'concept.png')
    parts.append("file '"+name+"/view.mp4'")
    subprocess.run(['ffmpeg','-loglevel','error','-y','-framerate','24','-i',str(target/'%04d.jpg'),'-an','-vcodec','libx264','-crf','15','-preset','veryfast','-pix_fmt','yuv420p','-movflags','+faststart',str(target/'view.mp4')],check=True)
(out/'clips.txt').write_text('\n'.join(parts)+'\n')
subprocess.run(['ffmpeg','-loglevel','error','-y','-f','concat','-safe','0','-i',str(out/'clips.txt'),'-c','copy','-movflags','+faststart',str(out/'regions.mp4')],check=True)
shutil.copyfile(here/'index.html',out/'index.html')
with zipfile.ZipFile(out/'FP1-Regions.zip','w',compression=zipfile.ZIP_STORED) as z:
    for f in ['index.html','regions.mp4']+[k+'/'+f for k in names for f in ['view.mp4','duel.png','wide.png','four.png','concept.png','left.jpg','right.jpg']]:
        z.write(out/f,f)
