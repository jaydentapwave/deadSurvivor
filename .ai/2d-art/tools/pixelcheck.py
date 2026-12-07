#!/usr/bin/env python3
"""Pixel-art checks that need no identity parts: batch sprites, motion frames, the directions of one character.

  pixelcheck.py sprites <png|dir>... [--palette ...] [--no-palette] [--size WxH | --max-size WxH] [--count N] [--binary-alpha]
  pixelcheck.py motion  <frame dir | frame>... (--id <identity> | --base <picture>) [--frames LO..HI] [--glob '*.png']
                        [--canvas WxH] [--foot-row Y] [--palette ...] [--no-palette] [--kit-defaults]
                        [--head-rows N] [--head-full-rows N] [--head-xmin X] [--exclude-box x0,y0,x1,y1 ...] [--no-head]
                        [--contact A-B ...] [--sole-cols X0..X1] [--json <file>]
  pixelcheck.py directions <picture>... [--ref <adopted picture>...] [--palette ...] [--tol 1] [--sole-rows 3]
  pixelcheck.py selftest

sprites (pictures made in batches: icons, tiles, effects, props): every file is an 8-bit RGBA PNG; size is exactly
  --size or at most --max-size; the file count is --count; every opaque pixel (alpha 255) is a palette colour; with
  --binary-alpha no pixel has an alpha between 0 and 255. A folder means the *.png directly in it.
motion (the frames of one clip of a pixel-art character, against its reference picture):
  count      --frames LO..HI (the clip's row in the art spec 3.10). Not given = printed, not judged.
  canvas     every frame is RGBA and the size of the reference picture (or --canvas).
  foot row   the lowest solid row is within foot_tol of the reference's own (or --foot-row).
  alpha      every visible pixel is fully opaque.
  palette    every opaque pixel is a palette colour.
  head       the head patch of the REFERENCE must be in every frame, pixel for pixel, at the best whole-pixel shift
             within head_shift: same pixels / (patch - occluded) >= head_match. A patch pixel is occluded when the
             frame has a colour there that the head does not use at all (an arm, a weapon passing in front); more
             than head_occlude of the patch occluded is a FAIL too (a head painted over is not "hidden"). This is
             what catches a face redrawn differently in every frame: video frames brought back to dots flicker
             there (24-128 changed pixels between neighbours in the source project, 0 after the patch).
             The patch: the top head_rows rows of the figure (default 42% of its height); the top 70% of them
             whole, the rows below only from x >= head_xmin (default: leftmost x of the upper rows + 3 — keeps a
             backpack or shoulder out). --exclude-box takes a held item's place out of the patch (a staff tip or
             lantern at head height moves on its own); never the face, hair or hat. The identity may carry these as
             "head": {"rows", "full_rows", "x_min_low", "exclude_boxes"} so the retouch and this check read one
             definition; flags win. The excluded share is printed.
  foot slide --contact A-B (frame numbers while one foot stays planted; repeat per contact): the centre x of the
             sole (solid run of the lowest solid row, within --sole-cols if given) moves at most foot_slide_px
             inside a contact. Without --contact: NOT_RUN (an attack has no walking contact).
  Tolerances head_match 0.95, head_occlude 0.25, head_shift 6, foot_tol 1, foot_slide_px 1 are kit starting values
  from one project (40 clips of 4 characters, 64px canvas, 48px tall); the approved art spec's 2d-measure block
  "tolerance" overrides them. --kit-defaults skips the spec (then give --palette or --no-palette).
directions (the pictures of ONE character seen from several directions, all on one canvas):
  same canvas; figure height, top row, foot row and the centre x of the sole (lowest --sole-rows rows) differ by at
  most --tol px; with --ref every colour is one the adopted pictures already use (with --palette: a palette colour).
  Head size and the place of carried things are NOT measured (how much of a backpack shows changes with the
  direction): look at the enlarged sheet.
Palette: --palette <JSON list | JSON file | art spec .md>, else the approved spec's ```json 2d-palette block.
  --no-palette says out loud that the palette is not judged.
Exit: 0 PASS / 1 FAIL / 3 nothing failed but a check could not run (no palette source) / 2 input, config or spec problem.
Kit-owned (overwritten on update). Needs numpy and Pillow."""
import argparse
import json
import struct
import sys
import tempfile
from pathlib import Path

import numpy as np
from PIL import Image

sys.path.insert(0, str(Path(__file__).resolve().parent))
import kit2d as K  # noqa: E402

HEAD_ROWS_RATIO, HEAD_FULL_RATIO, HEAD_XMIN_PAD = 0.42, 0.7, 3
MOTION_TOL = ('head_match', 'head_occlude', 'head_shift', 'foot_tol', 'foot_slide_px')


# ---------- shared ----------

def parse_size(text):
    try:
        w, h = text.lower().split('x')
        w, h = int(w), int(h)
    except ValueError:
        raise K.KitError('BAD_SIZE', f'size must be WxH: {text!r}')
    if w < 1 or h < 1:
        raise K.KitError('BAD_SIZE', f'size must be positive: {text!r}')
    return w, h


def parse_range(text, sep='..'):
    try:
        lo, hi = (int(v) for v in text.split(sep))
    except ValueError:
        raise K.KitError('BAD_RANGE', f'want LO{sep}HI: {text!r}')
    if lo > hi:
        raise K.KitError('BAD_RANGE', f'LO > HI: {text!r}')
    return lo, hi


def parse_box(text):
    try:
        b = [int(v) for v in text.split(',')]
    except ValueError:
        b = []
    if len(b) != 4 or b[0] > b[2] or b[1] > b[3]:
        raise K.KitError('BAD_BOX', f'box must be x0,y0,x1,y1 (inclusive, x0<=x1, y0<=y1): {text!r}')
    return b


def png_format(path):
    """None if the file is an 8-bit RGBA PNG, else what it is."""
    try:
        head = Path(path).read_bytes()[:33]
    except OSError as e:
        return str(e)
    if len(head) < 33 or head[:8] != b'\x89PNG\r\n\x1a\n' or head[12:16] != b'IHDR':
        return 'PNG가 아님'
    depth, colour = struct.unpack('>BB', head[24:26])
    if colour != 6 or depth != 8:
        return f'RGBA 8비트가 아님(색 형식 {colour}, 비트 {depth})'
    return None


def load(path):
    """uint8 RGBA array of an 8-bit RGBA PNG, or (None, reason)"""
    why = png_format(path)
    if why:
        return None, why
    try:
        return np.asarray(Image.open(path).convert('RGBA')), None
    except (OSError, ValueError) as e:
        return None, str(e)


def code(rgb):
    """[..., 3] uint8 -> one integer per colour"""
    a = rgb.astype(np.int64)
    return (a[..., 0] << 16) | (a[..., 1] << 8) | a[..., 2]


def hexc(c):
    return '#%06x' % int(c)


def pixel_reasons(a, palette, size=None, max_size=None, binary_alpha=False):
    """reasons a picture fails the pixel rules (empty = pass). palette: set of colour codes, or None = not judged."""
    h, w = a.shape[:2]
    out = []
    if size is not None and (w, h) != tuple(size):
        out.append(f'크기 {w}x{h} ≠ {size[0]}x{size[1]}')
    if max_size is not None and (w > max_size[0] or h > max_size[1]):
        out.append(f'크기 {w}x{h} > 최대 {max_size[0]}x{max_size[1]}')
    alpha = a[..., 3]
    if palette is not None:
        opaque = alpha == 255
        cols = code(a[..., :3])
        off = opaque & ~np.isin(cols, np.fromiter(palette, dtype=np.int64, count=len(palette)))
        if off.any():
            ys, xs = np.nonzero(off)
            out.append(f'팔레트 밖 불투명 픽셀 {int(off.sum())}개({len(np.unique(cols[off]))}색, 첫 ({int(xs[0])},{int(ys[0])}) {hexc(cols[ys[0], xs[0]])})')
    if binary_alpha:
        semi = (alpha > 0) & (alpha < 255)
        if semi.any():
            ys, xs = np.nonzero(semi)
            out.append(f'반투명 픽셀 {int(semi.sum())}개(첫 ({int(xs[0])},{int(ys[0])}) 알파 {int(alpha[ys[0], xs[0]])})')
    return out


def collect(paths, glob='*.png', recursive=False):
    files = []
    for p in paths:
        p = Path(p)
        if p.is_dir():
            found = sorted(c for c in (p.rglob(glob) if recursive else p.glob(glob)) if c.is_file() and c.suffix.lower() == '.png')
            if not found and not recursive and any(c.is_dir() and any(c.glob(glob)) for c in p.iterdir()):
                # <종류>/<id>/ 폴더 규칙의 윗폴더를 준 경우: "파일 0개" 대신 무엇을 하면 되는지 알린다
                raise K.KitError('NO_IMAGE', f'{p}: 이 폴더에는 PNG가 없고 하위 폴더에만 있다. --recursive를 붙이거나 하위 폴더를 준다')
            files.extend(found)
        else:
            files.append(p)
    missing = [str(f) for f in files if not f.is_file()]
    if missing:
        raise K.KitError('NO_IMAGE', ', '.join(missing))
    return files


def palette_for(arg, no_palette, kit_defaults=False):
    """(set of colour codes | None, source text). None with a source text starting NOT_JUDGED / NOT_RUN."""
    if no_palette:
        return None, 'NOT_JUDGED (--no-palette)'
    kit = None
    if not arg and not kit_defaults:
        try:
            kit = K.load_kit()
        except K.KitError as e:
            if e.code != 'NO_CONFIG':
                raise
    if not arg and kit is None:
        return None, 'NOT_RUN (no --palette and no project spec to read one from)'
    cols, source = K.read_palette(arg, kit)
    return {(r << 16) | (g << 8) | b for r, g, b in cols}, source


# ---------- sprites ----------

def sprites(paths, palette, source, size=None, max_size=None, count=None, binary_alpha=False, quiet=False,
            recursive=False):
    files = collect(paths, recursive=recursive)
    failed = 0
    say = (lambda *a: None) if quiet else print
    if count is not None and len(files) != count:
        say(f'FAIL count: 파일 {len(files)}개 ≠ {count}개')
        failed += 1
    if not files:
        raise K.KitError('NO_IMAGE', '검사할 PNG가 없음')
    for f in files:
        a, why = load(f)
        reasons = [why] if why else pixel_reasons(a, palette, size, max_size, binary_alpha)
        if reasons:
            say(f"FAIL {f}: {'; '.join(reasons)}")
            failed += 1
    verdict = 'FAIL' if failed else ('NOT_ASSESSED' if palette is None and source.startswith('NOT_RUN') else 'PASS')
    say(f"{verdict} sprites: 파일 {len(files)}개, 팔레트 {source if palette is None else f'{len(palette)}색 ({source})'}, 실패 {failed}건")
    return {'PASS': 0, 'FAIL': 1, 'NOT_ASSESSED': 3}[verdict]


# ---------- motion: head patch ----------

def head_mask(base, rows=None, full_rows=None, xmin=None, exclude=()):
    """(mask, info) — the head patch of a reference picture (uint8 RGBA). rows are counted from the figure's top row."""
    alpha = base[..., 3] > 0
    ys = np.nonzero(alpha.any(1))[0]
    if not len(ys):
        raise K.KitError('EMPTY_IMAGE', 'the reference picture is empty')
    top, height = int(ys.min()), int(ys.max() - ys.min() + 1)
    rows = int(rows) if rows else int(round(HEAD_ROWS_RATIO * height))
    full_rows = int(full_rows) if full_rows else int(round(rows * HEAD_FULL_RATIO))
    if not 1 <= full_rows <= rows <= height:
        raise K.KitError('BAD_HEAD', f'head rows {rows} / full rows {full_rows} do not fit a figure {height} px tall')
    full_to = top + full_rows                                   # exclusive
    if xmin is None:
        xmin = int(np.nonzero(alpha[top:full_to].any(0))[0].min()) + HEAD_XMIN_PAD
    m = np.zeros(alpha.shape, bool)
    m[top:full_to] = alpha[top:full_to]
    m[full_to:top + rows, xmin:] = alpha[full_to:top + rows, xmin:]
    whole = int(m.sum())
    for x0, y0, x1, y1 in exclude:
        m[y0:y1 + 1, x0:x1 + 1] = False
    if not m.any():
        raise K.KitError('BAD_HEAD', 'the head patch is empty (rows, x_min_low or exclude boxes leave nothing)')
    return m, {'top': top, 'rows': rows, 'full_rows': full_rows, 'x_min_low': int(xmin), 'pixels': int(m.sum()),
               'excluded_px': whole - int(m.sum()), 'excluded_share': round((whole - int(m.sum())) / max(1, whole), 4),
               'exclude_boxes': [list(b) for b in exclude]}


def head_score(frame, base, mask, shift=6):
    """(same share, occluded share, dx, dy) at the whole-pixel shift where most patch pixels are the reference's."""
    ys, xs = np.nonzero(mask)
    ref = code(base[ys, xs, :3])
    head_colours = np.unique(ref)
    total = len(ys)
    h, w = frame.shape[:2]
    cols, alpha = code(frame[..., :3]), frame[..., 3] > 0
    best = None
    for dy in range(-shift, shift + 1):
        for dx in range(-shift, shift + 1):
            ty, tx = ys + dy, xs + dx
            inside = (ty >= 0) & (ty < h) & (tx >= 0) & (tx < w)
            c = np.full(total, -1, dtype=np.int64)
            c[inside] = np.where(alpha[ty[inside], tx[inside]], cols[ty[inside], tx[inside]], -1)
            same = c == ref
            occl = (c >= 0) & ~same & ~np.isin(c, head_colours)
            key = (int(same.sum()), -int(occl.sum()))
            if best is None or key > best[0]:
                best = (key, int(same.sum()) / max(1, total - int(occl.sum())), int(occl.sum()) / total, dx, dy)
    return best[1:]


def sole(frame, cols=None):
    """(foot row, sole centre x) — the solid run of the lowest solid row; cols=(x0, x1) limits what counts as feet"""
    alpha = frame[..., 3] > 0
    if cols:
        keep = np.zeros(alpha.shape[1], bool)
        keep[cols[0]:cols[1] + 1] = True
        alpha = alpha & keep[None, :]
    rows = np.nonzero(alpha.any(1))[0]
    if not len(rows):
        return None, None
    xs = np.nonzero(alpha[rows.max()])[0]
    return int(rows.max()), float((xs.min() + xs.max()) / 2)


def motion(files, base, palette, source, tol, count=None, canvas=None, foot_row=None, head=None, contacts=(), sole_cols=None,
           quiet=False):
    """(exit code, report). base: uint8 RGBA reference. head: dict(rows, full_rows, x_min_low, exclude_boxes) or None = no head check."""
    say = (lambda *a: None) if quiet else print
    fails, per_frame = [], []
    bh, bw = base.shape[:2]
    canvas = tuple(canvas) if canvas else (bw, bh)
    brow = sole(base)[0]
    if brow is None:
        raise K.KitError('EMPTY_IMAGE', 'the reference picture is empty')
    foot_row = brow if foot_row is None else foot_row
    mask = info = None
    if head is not None:
        mask, info = head_mask(base, head.get('rows'), head.get('full_rows'), head.get('x_min_low'), head.get('exclude_boxes') or ())
    if count is not None and not count[0] <= len(files) <= count[1]:
        fails.append(f'프레임 {len(files)}장 (기준 {count[0]}~{count[1]})')
    arrays = []
    for f in files:
        a, why = load(f)
        row = {'file': Path(f).name}
        per_frame.append(row)
        arrays.append(None)
        if why:
            fails.append(f'{Path(f).name}: {why}')
            continue
        reasons = pixel_reasons(a, palette, size=canvas, binary_alpha=True)
        if a.shape[1::-1] != canvas:
            fails.append(f'{Path(f).name}: ' + '; '.join(reasons))
            continue
        arrays[-1] = a
        row['foot_row'], row['sole_center'] = sole(a, sole_cols)
        if row['foot_row'] is None:
            fails.append(f'{Path(f).name}: 빈 그림')
            arrays[-1] = None
            continue
        frow = sole(a)[0]
        if abs(frow - foot_row) > tol['foot_tol']:
            reasons.append(f"발 맨 아래 줄 {frow} (기준 {foot_row}±{tol['foot_tol']:g})")
        if mask is not None and (bw, bh) == canvas:
            ratio, occl, dx, dy = head_score(a, base, mask, int(tol['head_shift']))
            row.update(head_same=round(ratio, 4), head_occluded=round(occl, 4), head_shift=[dx, dy])
            if occl > tol['head_occlude']:
                reasons.append(f"머리가 {occl:.0%} 가려짐 (상한 {tol['head_occlude']:.0%}, 이동 {dx},{dy})")
            elif ratio < tol['head_match']:
                reasons.append(f"머리 같은 픽셀 {ratio:.1%} (기준 {tol['head_match']:.0%}, 이동 {dx},{dy})")
        if reasons:
            fails.append(f'{Path(f).name}: ' + '; '.join(reasons))
    if mask is not None and (bw, bh) != canvas:
        fails.append(f'기준 그림 {bw}x{bh}가 캔버스 {canvas[0]}x{canvas[1]}와 달라 머리를 견줄 수 없음')
    slide = {'status': 'NOT_RUN', 'reason': 'no --contact groups'}
    if contacts:
        spreads = []
        for lo, hi in contacts:
            xs = [per_frame[i].get('sole_center') for i in range(lo, hi + 1) if i < len(per_frame)]
            if hi >= len(files) or any(x is None for x in xs):
                fails.append(f'접지 구간 {lo}-{hi}: 프레임이 없거나 읽지 못함')
                continue
            spreads.append({'frames': [lo, hi], 'sole_centers': xs, 'spread_px': max(xs) - min(xs)})
            if max(xs) - min(xs) > tol['foot_slide_px']:
                fails.append(f"접지 구간 {lo}-{hi}: 발 접점 x가 {max(xs) - min(xs):g}px 움직임 (상한 {tol['foot_slide_px']:g}px, {xs})")
        slide = {'status': 'FAIL' if any(s['spread_px'] > tol['foot_slide_px'] for s in spreads) or len(spreads) < len(contacts) else 'PASS',
                 'contacts': spreads, 'method': '맨 아래 불투명 줄의 접지 구간 양끝 중점 x' + (f', 열 {sole_cols[0]}..{sole_cols[1]}만' if sole_cols else '')}
    not_run = palette is None and source.startswith('NOT_RUN')
    verdict = 'FAIL' if fails else ('NOT_ASSESSED' if not_run else 'PASS')
    for line in fails:
        say('FAIL', line)
    if info:
        say(f"INFO 머리 패치 {info['pixels']}px (위 {info['rows']}줄, 전부 덮는 줄 {info['full_rows']}, 아래 줄 x>={info['x_min_low']}), "
            f"물건 자리로 뺀 것 {info['excluded_px']}px ({info['excluded_share']:.0%})")
    else:
        say('INFO 머리 패치 검사 안 함 (--no-head)')
    if count is None:
        say(f'INFO 프레임 {len(files)}장 — 개수는 판정하지 않음 (--frames LO..HI)')
    say(f"INFO 팔레트 {source if palette is None else f'{len(palette)}색 ({source})'} · 발 미끄러짐 {slide['status']}")
    say(f'{verdict} motion {len(files)}장')
    report = {'verdict': verdict, 'frames': per_frame, 'fails': fails, 'head_patch': info, 'canvas': list(canvas), 'foot_row': foot_row,
              'count': list(count) if count else None, 'palette': source, 'foot_slide': slide,
              'tolerance': {k: tol[k] for k in MOTION_TOL}}
    return {'PASS': 0, 'FAIL': 1, 'NOT_ASSESSED': 3}[verdict], report


# ---------- directions ----------

def figure_stats(a, sole_rows=3):
    alpha = a[..., 3] > 0
    ys = np.nonzero(alpha.any(1))[0]
    if not len(ys):
        return None
    top, foot = int(ys.min()), int(ys.max())
    xs = np.nonzero(alpha[max(top, foot - sole_rows + 1):foot + 1].any(0))[0]
    return {'top': top, 'foot': foot, 'height': foot - top + 1, 'sole_center': float((xs.min() + xs.max()) / 2),
            'colours': set(int(c) for c in np.unique(code(a[..., :3])[a[..., 3] == 255]))}


def directions(paths, refs=(), palette=None, tol=1.0, sole_rows=3, quiet=False):
    say = (lambda *a: None) if quiet else print
    files = collect(paths)
    if len(files) + len(refs) < 2:
        raise K.KitError('TOO_FEW', 'directions compares two or more pictures of one character')
    fails, stats, size = [], {}, None
    allowed = set(palette) if palette is not None else None
    for f in [*refs, *files]:
        a, why = load(f)
        if why:
            raise K.KitError('BAD_IMAGE', f'{f}: {why}')
        st = figure_stats(a, sole_rows)
        if st is None:
            raise K.KitError('EMPTY_IMAGE', str(f))
        st['size'] = a.shape[1::-1]
        stats[str(f)] = st
        size = size or st['size']
        if st['size'] != size:
            fails.append(f'{Path(f).name}: 캔버스 {st["size"][0]}x{st["size"][1]} ≠ {size[0]}x{size[1]}')
    if refs and allowed is None:
        allowed = set().union(*(stats[str(r)]['colours'] for r in refs))
    for key, label in (('height', '키'), ('top', '머리 끝 줄'), ('foot', '발 줄'), ('sole_center', '발 가운데 x')):
        vals = {Path(f).name: s[key] for f, s in stats.items()}
        if max(vals.values()) - min(vals.values()) > tol:
            fails.append(f'{label} 차이 {max(vals.values()) - min(vals.values()):g}px (허용 {tol:g}px): {vals}')
    if allowed is not None:
        for f in files:
            extra = stats[str(f)]['colours'] - allowed
            if extra:
                fails.append(f"{Path(f).name}: {'채택 그림에' if refs and palette is None else '팔레트에'} 없는 색 {len(extra)}개 ({', '.join(hexc(c) for c in sorted(extra)[:4])})")
    for line in fails:
        say('FAIL', line)
    for f, s in stats.items():
        say(f"INFO {Path(f).name}: 키 {s['height']} (줄 {s['top']}~{s['foot']}), 발 가운데 x {s['sole_center']:g}, 색 {len(s['colours'])}개")
    say('INFO 머리 크기와 소지품 자리는 재지 않는다 — 확대 시트에서 방향끼리 나란히 본다' + ('' if allowed is not None else ' · 색은 판정하지 않음(--ref나 --palette 없음)'))
    say(f"{'FAIL' if fails else 'PASS'} directions {len(stats)}장 (허용 {tol:g}px)")
    return 1 if fails else 0


# ---------- selftest ----------

PAL = [(0x2f, 0x11, 0x08), (0xc4, 0x43, 0x34), (0x77, 0x21, 0x1d), (0xf8, 0xda, 0xac), (0xff, 0xff, 0xff), (0xa8, 0x98, 0x98),
       (0x40, 0x54, 0x8b), (0x7f, 0xd0, 0xc8)]
TOL = {k: K.DEFAULT_TOL[k] for k in MOTION_TOL}


def _hero(w=64, h=64):
    """a 48px-tall dot character on a 64 canvas: speckled hair, face with two eyes, body, two legs. Feet on the last row."""
    rng = np.random.default_rng(7)
    b = np.zeros((h, w, 4), np.uint8)
    b[16:36, 20:44] = (*PAL[1], 255)
    b[16:36, 20:44][rng.random((20, 24)) < 0.3] = (*PAL[2], 255)
    b[26:34, 26:40] = (*PAL[3], 255)
    b[29, 29] = b[29, 36] = (*PAL[4], 255)
    b[36:56, 18:46] = (*PAL[6], 255)
    b[56:64, 22:28] = b[56:64, 34:40] = (*PAL[0], 255)
    return b


def _step(base, dx=0, bob=0):
    """the character moved dx sideways with the head (rows 16..35) raised by bob px; the neck gap is filled with outline"""
    fr = np.roll(base, dx, axis=1)
    if bob:
        head = fr[16:36].copy()
        fr[16:36] = 0
        fr[16 - bob:36 - bob] = head
        fr[36 - bob:36] = (*PAL[0], 255)
    return fr


def selftest():
    cases = []

    def case(label, ok, detail=''):
        cases.append(bool(ok))
        print(f"{'PASS' if ok else 'FAIL'} {label}" + (f' :: {detail}' if detail else ''))

    td = Path(tempfile.mkdtemp(prefix='pixelcheck-selftest-'))
    pal = {(r << 16) | (g << 8) | b for r, g, b in PAL}
    base = _hero()
    Image.fromarray(base).save(td / 'base.png')

    def clip(name, frames):
        d = td / name
        d.mkdir()
        for i, fr in enumerate(frames):
            Image.fromarray(fr).save(d / f'f_{i:02d}.png')
        return collect([d])

    def run(files, **kw):
        kw.setdefault('count', (6, 8))
        kw.setdefault('head', {})
        return motion(files, kw.pop('base', base), kw.pop('palette', pal), 'selftest', dict(TOL, **kw.pop('tol', {})), quiet=True, **kw)

    good = [_step(base, dx, bob) for dx, bob in [(0, 0), (1, 1), (2, 2), (1, 1), (0, 0), (-1, 1)]]
    rc, rep = run(clip('pass', good))
    case('motion: 6 frames whose head moves by whole pixels pass, every head 100%', rc == 0 and all(f['head_same'] == 1 for f in rep['frames']), str(rep['fails'][:1]))
    occl = [g.copy() for g in good]
    occl[2][14:30, 30:33] = (*PAL[5], 255)
    case('motion: a blade crossing the head (about 10% of it) is occlusion, not a changed head', run(clip('occluded', occl))[0] == 0)
    changed = [g.copy() for g in good]
    m = (changed[3][15:25, 21:43, :3] == PAL[1]).all(-1)
    changed[3][15:25, 21:43][m] = (*PAL[2], 255)
    rc, rep = run(clip('head', changed))
    case('counterexample: one frame whose hair dots were redrawn in the head\'s own colours FAILs', rc == 1 and 'f_03' in rep['fails'][0], rep['fails'][0] if rep['fails'] else '')
    covered = [g.copy() for g in good]
    covered[5][15:35, 19:43] = (*PAL[6], 255)
    rc, rep = run(clip('cover', covered))
    case('counterexample: a head painted over with another colour is not "occluded": FAIL', rc == 1 and '가려짐' in rep['fails'][0])
    wide = [g.copy() for g in good]
    wide[1] = np.zeros((64, 65, 4), np.uint8)
    wide[1][:, :64] = good[1]
    rc, rep = run(clip('wide', wide))
    case('counterexample: a frame on a 65px canvas FAILs', rc == 1 and '65x64' in rep['fails'][0])
    off = [g.copy() for g in good]
    off[4][40, 30] = (1, 2, 3, 255)
    rc, rep = run(clip('palette', off))
    case('counterexample: one pixel outside the palette FAILs', rc == 1 and '팔레트 밖 불투명 픽셀 1개' in rep['fails'][0])
    semi = [g.copy() for g in good]
    semi[0][40, 30, 3] = 128
    rc, rep = run(clip('semi', semi))
    case('counterexample: a half-transparent pixel FAILs', rc == 1 and '반투명 픽셀 1개' in rep['fails'][0])
    lifted = [g.copy() for g in good]
    lifted[0] = np.roll(lifted[0], -3, axis=0)
    rc, rep = run(clip('foot', lifted))
    case('counterexample: feet 3px off the ground row FAIL', rc == 1 and '발 맨 아래 줄 60' in rep['fails'][0])
    case('a body bob of 1px within foot_tol passes with --foot-row from the reference', run(clip('foot1', [np.roll(g, -1, axis=0) for g in good]))[0] == 0)
    rc, rep = run(clip('count', good + [good[0]]), count=(4, 6))
    case('counterexample: 7 frames where the clip allows 4..6 FAIL', rc == 1 and '프레임 7장' in rep['fails'][0])
    case('without --frames the count is printed, not judged', run(collect([td / 'count']), count=None)[0] == 0)
    case('no palette source: nothing fails but the exit is 3 (NOT_ASSESSED), and --no-palette is an explicit 0',
         motion(collect([td / 'pass']), base, None, 'NOT_RUN (none)', TOL, head={}, quiet=True)[0] == 3
         and motion(collect([td / 'pass']), base, None, 'NOT_JUDGED (--no-palette)', TOL, head={}, quiet=True)[0] == 0)

    # a held item at head height: it moves on its own, so its place is taken out of the patch — the face is not
    held = base.copy()
    held[18:40, 46:50] = (*PAL[0], 255)
    held[18:23, 45:51] = (*PAL[7], 255)
    box = [[45, 18, 50, 39]]

    def staff(fr, dx, dy):
        fr = fr.copy()
        fr[18 + dy:40 + dy, 46 + dx:50 + dx] = (*PAL[0], 255)
        fr[18 + dy:23 + dy, 45 + dx:51 + dx] = (*PAL[7], 255)
        return fr
    moved = [staff(g, dx, dy) for g, (dx, dy) in zip(good, [(0, 0), (2, 3), (4, 5), (2, 3), (0, 0), (-1, 4)])]
    files = clip('held', moved)
    case('held item: with its place excluded, frames where only the staff moved pass',
         run(files, base=held, head={'exclude_boxes': box})[0] == 0)
    case('counterexample: without the exclusion the same frames FAIL (the staff is counted as head)', run(files, base=held)[0] == 1)
    face = [f.copy() for f in moved]
    face[2][24:29, 28:42] = (*PAL[2], 255)
    case('counterexample: excluding the staff does not excuse a redrawn face', run(clip('heldface', face), base=held, head={'exclude_boxes': box})[0] == 1)
    info = head_mask(held, exclude=box)[1]
    case('the excluded share is reported (the reviewer sees how much of the patch was taken out)',
         info['excluded_px'] == 82 and 0 < info['excluded_share'] < 0.25, str(info))
    case('counterexample: an exclusion that leaves no head is refused', _raises(lambda: head_mask(held, exclude=[[0, 0, 63, 63]]), 'BAD_HEAD'))

    # foot slide: the planted foot may not travel while it is planted
    def walk(xs):
        out = []
        for x in xs:
            fr = base.copy()
            fr[56:64] = 0
            fr[56:64, x:x + 6] = (*PAL[0], 255)
            fr[56:62, 34:40] = (*PAL[0], 255)                  # the other foot is lifted 2px
            out.append(fr)
        return out
    files = clip('plant', walk([22, 22, 23, 22, 22, 22]))
    rc, rep = run(files, contacts=[(0, 2), (3, 5)])
    case('foot slide: a sole that moves 1px inside a contact passes', rc == 0 and rep['foot_slide']['status'] == 'PASS')
    files = clip('slide', walk([24, 22, 20, 22, 22, 22]))
    rc, rep = run(files, contacts=[(0, 2), (3, 5)])
    case('counterexample: a sole that slides 4px while planted FAILs', rc == 1 and rep['foot_slide']['status'] == 'FAIL' and '접지 구간 0-2' in rep['fails'][0])
    case('without --contact the slide is NOT_RUN and does not decide', run(files)[1]['foot_slide']['status'] == 'NOT_RUN' and run(files)[0] == 0)
    case('counterexample: a contact naming a frame that does not exist FAILs', run(files, contacts=[(4, 9)])[0] == 1)

    # sprites
    def sprite(name, w=8, h=8, edit=None, folder=None):
        a = np.zeros((h, w, 4), np.uint8)
        a[...] = (*PAL[0], 255)
        a[::2, ::2] = (*PAL[1], 255)
        a[0, 0] = 0
        if edit:
            edit(a)
        d = td / (folder or name)
        d.mkdir(exist_ok=True)
        Image.fromarray(a).save(d / f'{name}.png')
        return d
    good_dir = sprite('good')
    sprite('second', folder='good')
    kw = dict(size=(8, 8), binary_alpha=True, quiet=True)
    case('sprites: two 8x8 palette pictures pass with --count 2', sprites([good_dir], pal, 'selftest', count=2, **kw) == 0)
    case('counterexample: one opaque pixel one step off a palette colour FAILs',
         sprites([sprite('offcolour', edit=lambda a: a.__setitem__((1, 1), (0x2f, 0x11, 0x09, 255)))], pal, 'selftest', **kw) == 1)
    case('counterexample: another size FAILs', sprites([sprite('size', 8, 7)], pal, 'selftest', **kw) == 1)
    semi_dir = sprite('semisprite', edit=lambda a: a.__setitem__((0, 5), (*PAL[1], 128)))
    case('counterexample: a half-transparent pixel FAILs with --binary-alpha', sprites([semi_dir], pal, 'selftest', **kw) == 1)
    case('without --binary-alpha the same picture passes', sprites([semi_dir], pal, 'selftest', quiet=True) == 0)
    case('counterexample: --count 3 with two files FAILs', sprites([good_dir], pal, 'selftest', count=3, **kw) == 1)
    case('counterexample: larger than --max-size FAILs', sprites([td / 'size'], pal, 'selftest', max_size=(8, 6), quiet=True) == 1)
    Image.fromarray(np.zeros((8, 8, 3), np.uint8)).save(td / 'rgb.png')
    case('counterexample: an RGB (no alpha) PNG FAILs', sprites([td / 'rgb.png'], pal, 'selftest', quiet=True) == 1)
    nest = td / 'nest'
    (nest / 'hero').mkdir(parents=True)
    Image.open(next(iter(collect([good_dir])))).save(nest / 'hero' / 'a.png')
    case('--recursive reads <kind>/<id>/ folders', sprites([nest], pal, 'selftest', recursive=True, quiet=True) == 0)
    try:
        sprites([nest], pal, 'selftest', quiet=True)
        case('counterexample: a parent folder without --recursive names the fix', False)
    except K.KitError as e:
        case('counterexample: a parent folder without --recursive names the fix', '--recursive' in str(e))
    case('no palette source: exit 3, never a silent PASS', sprites([good_dir], None, 'NOT_RUN (none)', quiet=True) == 3)
    (td / 'spec.md').write_text('### 3.5 색\n\n```json 2d-palette\n' + json.dumps(['#%02x%02x%02x' % c for c in PAL]) + '\n```\n', encoding='utf-8')
    case('command line: sprites --palette <spec.md> reads the 2d-palette block', main(['sprites', str(good_dir), '--palette', str(td / 'spec.md'), '--size', '8x8']) == 0)
    (td / 'nopal.md').write_text('### 3.5 색\n\n팔레트 없음\n', encoding='utf-8')
    case('counterexample: a spec with no palette block cannot run (exit 2)', main(['sprites', str(good_dir), '--palette', str(td / 'nopal.md')]) == 2)
    case('command line: motion --base --kit-defaults --palette passes the good clip',
         main(['motion', str(td / 'pass'), '--base', str(td / 'base.png'), '--kit-defaults', '--palette', str(td / 'spec.md'), '--frames', '6..8',
               '--json', str(td / 'motion.json')]) == 0 and json.loads((td / 'motion.json').read_text())['verdict'] == 'PASS')
    case('counterexample: the same command on the redrawn-head clip exits 1',
         main(['motion', str(td / 'head'), '--base', str(td / 'base.png'), '--kit-defaults', '--palette', str(td / 'spec.md')]) == 1)

    # directions of one character
    def view(name, top=16, shift=0, colour=None):
        a = np.zeros((64, 64, 4), np.uint8)
        a[top:56, 20 + shift:44 + shift] = (*PAL[6], 255)
        a[top:top + 12, 22 + shift:42 + shift] = (*PAL[1], 255)
        a[56:64, 24 + shift:30 + shift] = a[56:64, 34 + shift:40 + shift] = (*PAL[0], 255)
        if colour:
            a[40:44, 30:34] = (*colour, 255)
        Image.fromarray(a).save(td / f'{name}.png')
        return td / f'{name}.png'
    front, back = view('hero_downright'), view('hero_upright')
    case('directions: new views of the same height, rows, pivot and colours pass',
         directions([view('hero_down'), view('hero_right', shift=1)], refs=[front, back], quiet=True) == 0)
    case('counterexample: a view 3px shorter FAILs', directions([view('hero_up', top=19)], refs=[front, back], quiet=True) == 1)
    case('counterexample: a view standing 4px to the side of the pivot FAILs', directions([view('hero_side', shift=4)], refs=[front, back], quiet=True) == 1)
    case('counterexample: a view using a colour the adopted pictures do not have FAILs',
         directions([view('hero_tint', colour=(10, 200, 30))], refs=[front, back], quiet=True) == 1)
    case('without --ref or --palette colours are not judged (said in the output)', directions([front, view('hero_tint2', colour=(10, 200, 30))], quiet=True) == 0)
    bad = cases.count(False)
    print(f"pixelcheck selftest {'PASS' if not bad else 'FAIL'}: {len(cases)} cases, {bad} failed")
    return 1 if bad else 0


def _raises(fn, code_):
    try:
        fn()
    except K.KitError as e:
        return e.code == code_
    return False


# ---------- command line ----------

def motion_cli(a):
    kit = ident = None
    if not a.kit_defaults or a.id:
        try:
            kit = K.load_kit()
        except K.KitError as e:
            if a.id or not a.kit_defaults:
                raise K.KitError(e.code, str(e) + ' (without a project: --base, --kit-defaults and --palette/--no-palette)')
    tol = dict(K.DEFAULT_TOL)
    if not a.kit_defaults:
        tol = K.approved_tolerance(kit)[0]
    if a.id:
        ident = K.load_identity(kit, a.id)
        base_path = ident['_ref_path']
    elif a.base:
        base_path = Path(a.base)
    else:
        raise K.KitError('NO_BASE', 'give --id <identity> or --base <reference picture>')
    base, why = load(base_path)
    if why:
        raise K.KitError('BAD_IMAGE', f'{base_path}: {why}')
    palette, source = palette_for(a.palette, a.no_palette, a.kit_defaults)
    head = None
    if not a.no_head:
        head = dict((ident or {}).get('head') or {})
        for key, val in (('rows', a.head_rows), ('full_rows', a.head_full_rows), ('x_min_low', a.head_xmin)):
            if val is not None:
                head[key] = val
        if a.exclude_box:
            head['exclude_boxes'] = [parse_box(b) for b in a.exclude_box]
        for b in head.get('exclude_boxes') or ():
            parse_box(','.join(str(v) for v in b))
    files = collect(a.frames_in, a.glob)
    if not files:
        raise K.KitError('NO_IMAGE', '검사할 프레임이 없음')
    rc, report = motion(files, base, palette, source, tol, count=parse_range(a.frames) if a.frames else None,
                        canvas=parse_size(a.canvas) if a.canvas else None, foot_row=a.foot_row, head=head,
                        contacts=[parse_range(c, '-') for c in a.contact or ()],
                        sole_cols=parse_range(a.sole_cols) if a.sole_cols else None)
    if a.json:
        report.update(base=str(base_path), base_sha256=K.sha256(base_path), identity=a.id,
                      frame_sha256={Path(f).name: K.sha256(f) for f in files})
        Path(a.json).parent.mkdir(parents=True, exist_ok=True)
        Path(a.json).write_text(json.dumps(report, ensure_ascii=False, indent=1) + '\n', encoding='utf-8')
    return rc


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = ap.add_subparsers(dest='cmd', required=True)
    s = sub.add_parser('sprites')
    s.add_argument('paths', nargs='+')
    g = s.add_mutually_exclusive_group()
    g.add_argument('--size')
    g.add_argument('--max-size')
    s.add_argument('--count', type=int)
    s.add_argument('--binary-alpha', action='store_true')
    s.add_argument('--recursive', action='store_true', help='also read PNGs in sub-folders (<kind>/<id>/ layouts)')
    m = sub.add_parser('motion')
    m.add_argument('frames_in', nargs='+', metavar='frames')
    g = m.add_mutually_exclusive_group()
    g.add_argument('--id')
    g.add_argument('--base')
    m.add_argument('--frames', help='allowed frame count LO..HI')
    m.add_argument('--glob', default='*.png', help='which files of a frame folder are frames (keep previews out)')
    m.add_argument('--canvas')
    m.add_argument('--foot-row', type=int)
    m.add_argument('--kit-defaults', action='store_true', help='kit tolerances instead of the approved spec')
    m.add_argument('--head-rows', type=int)
    m.add_argument('--head-full-rows', type=int)
    m.add_argument('--head-xmin', type=int)
    m.add_argument('--exclude-box', action='append')
    m.add_argument('--no-head', action='store_true')
    m.add_argument('--contact', action='append')
    m.add_argument('--sole-cols')
    m.add_argument('--json')
    d = sub.add_parser('directions')
    d.add_argument('paths', nargs='+')
    d.add_argument('--ref', nargs='+', default=[])
    d.add_argument('--tol', type=float, default=1.0)
    d.add_argument('--sole-rows', type=int, default=3)
    for p in (s, m, d):
        p.add_argument('--palette')
    for p in (s, m):
        p.add_argument('--no-palette', action='store_true')
    sub.add_parser('selftest')
    a = ap.parse_args(argv)
    try:
        if a.cmd == 'selftest':
            return selftest()
        if a.cmd == 'sprites':
            palette, source = palette_for(a.palette, a.no_palette)
            return sprites(a.paths, palette, source, parse_size(a.size) if a.size else None,
                           parse_size(a.max_size) if a.max_size else None, a.count, a.binary_alpha, recursive=a.recursive)
        if a.cmd == 'motion':
            return motion_cli(a)
        palette = None
        if a.palette:
            palette = {(r << 16) | (g << 8) | b for r, g, b in K.read_palette(a.palette)[0]}
        return directions(a.paths, [Path(r) for r in a.ref], palette, a.tol, a.sole_rows)
    except K.KitError as e:
        print(e)
        return 2


if __name__ == '__main__':
    sys.exit(main())
