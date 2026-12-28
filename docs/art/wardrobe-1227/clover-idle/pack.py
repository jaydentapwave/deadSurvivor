"""Package the idle preview and fitting room. All sources stay in this project."""
from pathlib import Path
import base64,json
src=Path(__file__).resolve().parent
root=src.parents[3]
out=root/'output/direction/wardrobe-1227/clover-idle'
asset=root/'Assets/Game/03.Resources/Resources/Art/Clover'
def uri(path):
    return 'data:image/png;base64,'+base64.b64encode(path.read_bytes()).decode()
images={key:uri(asset/(key+'.bytes')) for key in ('mix','town','roam','eyelids','overlap')}
js=(src/'rig.js').read_text().replace('(await (await fetch("patterns.json")).json())','('+(asset/'patterns.json').read_text()+')').replace("k+'.png'",'sheets[k]')
js='const sheets='+json.dumps(images)+';\nconst motion='+(asset/'idle.json').read_text()+';\n'+js+'\n'+(src/'animate.js').read_text()
html=(src/'index.html').read_text().replace('field.png',uri(out/'field.png')).replace('<script src="rig.js"></script>', '<script>'+js+'</script>')
assert 'fetch(' not in html
(out/'idle.html').write_text(html)
