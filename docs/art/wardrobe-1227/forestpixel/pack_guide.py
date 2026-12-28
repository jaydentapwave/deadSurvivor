"""Build a portable copy of the FP1 guide from the frozen screenshots and live documents."""
from base64 import b64encode
from pathlib import Path
from json import dumps
import subprocess

folder = Path(__file__).resolve().parent
root = folder.parents[3]
out = root / 'output/direction/wardrobe-1227/forestpixel/guide.html'
subprocess.run(['shasum', '-a', '256', '-c', str(folder / 'baseline/SHA256')], cwd=root, check=True)


def url(path, mime):
    return 'data:' + mime + ';base64,' + b64encode(path.read_bytes()).decode('ascii')


page = (folder / 'guide.html').read_text()
images = {p.name: url(p, 'image/png' if p.suffix == '.png' else 'image/jpeg')
          for p in sorted((folder / 'baseline').iterdir()) if p.suffix in ('.png', '.jpg')}
assert len(images) == 10 and all(repr(name) in page for name in images)
for ref, name in [('../../../../docs/art/아트-기준서.md#fp1', 'FP1-미술기준.md'),
                  ('../../../workflows/forest-pixel.md', 'FP1-제작절차.md'),
                  ('../../../templates/forest-pixel.md', 'FP1-작업지.md')]:
    path = folder / ref.split('#')[0]
    data = path.read_text()
    if '#' in ref:
        data = '## FP1\n' + data.split('## FP1\n', 1)[1].split('## 4. 개정 기록', 1)[0]
    target = 'href="' + ref + '"'
    assert target in page
    link = 'href="data:text/markdown;charset=utf-8;base64,' + b64encode(data.encode()).decode('ascii') + '"'
    if '작업지' not in name:
        link += ' download="' + name + '"'
    page = page.replace(target, link)
page = page.replace('미술 기준</a>', '미술 기준 ↓</a>').replace('제작 절차</a>', '제작 절차 ↓</a>')
page = page.replace('const files={};', 'const files=' + dumps(images, separators=(',', ':')) + ';')
out.parent.mkdir(parents=True, exist_ok=True)
out.write_text(page)
print(out.relative_to(root), out.stat().st_size)
