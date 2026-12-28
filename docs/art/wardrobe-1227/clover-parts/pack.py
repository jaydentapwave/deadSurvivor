"""Bundle the local fitting room without modifying any of the input artwork."""
from pathlib import Path
import base64
import json
src = Path(__file__).resolve().parent
root = src.parents[3]
data = root / 'Assets/Game/03.Resources/Resources/Art/Clover'
out = root / 'output/direction/wardrobe-1227/clover-parts'
out.mkdir(parents=True,exist_ok=True)

def uri(path):
    return "data:image/png;base64," + base64.b64encode(path.read_bytes()).decode("ascii")

images = {key:uri(data / (key+'.bytes')) for key in ('mix','town','roam')}
rig = (src/'rig.js').read_text()
rig = rig.replace('(await (await fetch("patterns.json")).json())', '(' + (data/'patterns.json').read_text() + ')')
rig = 'const sheets='+json.dumps(images)+';\n'+rig.replace("k+'.png'",'sheets[k]')
html = (src/'index.html').read_text().replace('field.png',uri(out.parent/'clover-mix/ForestPixel.png'))
html = html.replace('<script src="rig.js"></script>', '<script>'+rig+'</script>')
assert 'fetch(' not in html and 'src="rig.js"' not in html
(out/'closet.html').write_text(html)
