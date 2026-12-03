#!/usr/bin/env python3
"""t1971 - sync enemy attack rows (Hellord Art PixelLab batches) into the Unity project.

Reads   <art>/attacks.json + its combined sheets (Art/enemy_attacks/batch*/)
Writes  Assets/Hellord/Resources/HellordArt/enemy_attacks/<sheet>.png (+ .meta)
        Assets/Hellord/Resources/HellordArt/enemy_attacks/attacks_<batch>.json (+ .meta)
in every project folder given (default: Hellord, HellordProject, HellordRepo).

Everything the game needs comes from attacks.json (cell, pivot_px, rows, row_start_frame,
frames, fps, strike_frame, loop, and when present strike_px / strike_px_frames). The tool only
ADDS what can be measured from the pixels:
  strike_px  - official per-direction hand / mouth / sack point on the strike frame, copied as
               a flat [S.x,S.y, E.x,E.y, N.x,N.y, W.x,W.y]. If a direction is missing, a
               pixel-measure fallback is used and flagged in the report.
  strike_px_frames - official per-frame points (same convention), flattened as 4 dirs x frames
               x 2. Used as a charge-FX anchor; the bullet still leaves at strike_px.
  grid_cols  - sheets wider than 2048 px (WebGL / maxTextureSize) are re-packed into a grid,
               row-major, top row first - HArt.Strip already reads grids.
Re-running after Hellord Art rerolls a sheet (e.g. the north rows) just replaces the files;
GUIDs are derived from the file name so they stay stable.

Also prints a pivot check: walk pose (last attack frame) vs the shipped walk frame placed at
walk_offset_in_attack_cell, and the feet row of every frame.

t1975 additions (batch 2 + reroll swaps):
  --all            sync every batch in BATCHES order (batch1, then batch2; a later batch overrides the same enemy/attack).
  WIRE             per enemy/attack wiring the art JSON does not carry: hold_s (hold frame strike-1 so the tell reaches the
                   game's tell, HA timing notes), fps override, no_min_tell (movement rows, not attack tells), tint_kit (k49 of the
                   runtime recolour the walk frames use), temp (directions waiting on a Hellord Art reroll).
  DERIVED          extra rows that reuse a sheet at another fps / tint (Flame Wraith ring = Elite cast I at 16 fps, fire tint).
  Reroll swap      drop Hellord Art's rerolled per-direction strip into <batch>/rerolls/ under its usual name
                   (e.g. batch1/rerolls/brute_attack_slam_north_pl.png, batch1/rerolls/shambler_v2_attack_spit_north_pl.png),
                   optionally with <batch>/rerolls/strike_px.json {"brute/slam": {"north": {"strike_px": [x, y],
                   "strike_px_frames": [[x, y], ...]}}}, then run:  python3 tools/sync_enemy_attacks_1971.py --all
                   The strip replaces that direction's row of the combined sheet (an east strip also re-mirrors west).
                   Or point at a file:  --swap brute/slam:north=/path/to/strip.png
                   No code change, no GUID change. The tool prints the pop check for the new row.

t1994 additions (Hellord Art demon variants v2, VH approved Dec 3 2026):
  --all also syncs DV_ART (Art/demon_variants/v2) after batch1/batch2:
    * body sheets  walk_sheets -> Resources/HellordArt/enemy_variants/enemy_variant_<kit>.png (+ .meta) and variants_1994.json
                   (kit, sheet, cell, pivot_px, frames, ghost) read by HellordDemonVariants1994.cs. _MOCKUP is dropped from the names.
    * attack rows  attacks -> enemy_attacks/enemy_variant_<kit>_attack_<row>.png + attacks_demon_variants_v2.json, same format as the
                   batches (4-row packed sheets are read as a grid and re-packed to <= 2048 px).
    * base Imp rim fix  sheets/base_imp_rimfix/base_imp_rimfix.json: each file REPLACES the shipped enemy_imp_v2.png / its 4 attack sheets
                   (same size and alpha, checked; the walk sheet keeps its meta / GUID). Applied after batch1/2, so a re-run keeps it.
  --variants   only the demon variants step (bodies + rows + rim fix).

usage: sync_enemy_attacks_1971.py [--art DIR | --all | --variants] [--swap KEY:DIR=PNG ...] [--check-only] [proj ...]
"""
import json, os, sys, uuid, argparse
from PIL import Image, ImageChops

MAXW = 2048
ROOT = '/workspace'
PROJS = ['Hellord', 'HellordProject', 'HellordRepo']
REL = 'Assets/Hellord/Resources/HellordArt'
WALK_ROW = {'south': 0, 'east': 4, 'north': 8, 'west': 12}
ARTROOT = '/workspace/Hellord/Art/enemy_attacks'
BATCHES = ['batch1', 'batch2']
DV_ART = '/workspace/Hellord/Art/demon_variants/v2'  # t1994
DV_KITS = ['gunner', 'snowball', 'ember', 'flamewraith', 'icesniper', 'frostbrute', 'sack', 'frostimp', 'bomber']
DV_GHOST = {'flamewraith', 'icesniper'}  # wraith bodies: baked ground shadow, no blood
WALK_KEY = {**{k: 'enemy_variants/enemy_variant_' + k for k in DV_KITS}, 'imp': 'enemy_imp_v2', 'ghoul': 'enemy_shambler_v2', 'brute': 'enemy_brute', 'archer': 'enemy_archer', 'wraith': 'enemy_wraith_v2', 'child': 'enemy_split_child'}
MIRROR_ROLL = {'archer': -1, 'brute': -1}  # W = E flipped, then rolled (same as the shipped walk W)
# t1975 wiring (VH approved batch 1 north + batch 2 F-L, Dec 2). temp = a direction waiting on an approved replacement (none left); the 5 rerolls VH asked for landed Dec 3 and are wired.
WIRE = {
    'brute/slam': dict(),  # north + 69x72 cell (pivot y 71) final, HA Dec 3 (VH approved)
    'ghoul/spit': dict(),  # north rerolled Dec 3 (HA), wired
    'imp/gunner_fan': dict(tint_kit=1),  # south rerolled Dec 3 (HA), wired
    'archer/shot': dict(),
    'wraith/sniper_aim': dict(tint_kit=5, hold_s=0.2),  # south rerolled Dec 3 (HA), wired;  # laser 1.0 s = f0-7 (0.8 s) + hold f7 0.2 s
    'wraith/cast': dict(hold_s=0.2),            # Elite spiral 1.0 s arm-line tell = 0.8 s + hold f7 0.2 s
    'child/lunge': dict(),  # south ALT final, HA Dec 3 (VH approved)
    'imp/ember_gather': dict(tint_kit=3, hold_s=0.2),  # 1.0 s gather = 0.8 s + hold f7 0.2 s
    'wraith/flame_hop': dict(tint_kit=4, fps=20, no_min_tell=True),  # assumed for now: 0.4 s hop at 20 fps (flash f0-3 0.2 s + travel f4-7 0.2 s)
    # t1994 demon variants v2 (baked colours: tint_kit 0). Strike frames / cells / pivots / strike_px all from HA's attacks.json.
    'gunner/gunner_fan': dict(),                       # F: 0.5 s plant (min tell holds f4), fan on f5; muzzle = strike_px (HA: the aim frame f4)
    'ember/ember_gather': dict(hold_s=0.2),            # K: 1.0 s gather = f0-7 0.8 s + hold f7 0.2 s, pearls launch from f8
    'icesniper/sniper_aim': dict(hold_s=0.2),          # H: 1.0 s laser = f0-7 0.8 s + hold f7 0.2 s, shard on f8
    'flamewraith/flame_hop': dict(fps=20, no_min_tell=True),  # L: kept at 20 fps = the t1975 hop timing (0.2 s flash + 0.2 s air), assumed for now
    'flamewraith/flame_ring': dict(),                  # M: 0.5 s cast (min tell holds f4), ring on f5 from the hands
    'frostbrute/frost_dash': dict(),                   # N: 0.7 s tell f0-6, dash from f7 (code loops f7-f8 while travelling)
    'frostbrute/frost_slam': dict(no_min_tell=True),   # O: slam 0.3 s after the dash (the dash lane was the tell), impact f3
    'snowball/snowball_lob': dict(),                   # P: snowball leaves the hand on f4 (min tell holds f3)
    'frostimp/frost_burst': dict(),                    # Q: 0.8 s inflate f0-7, mist burst on f8
    'sack/sack_throw': dict(),                         # R: sack leaves the hand on f4 (min tell holds f3)
    'bomber/bomber_fuse': dict(no_min_tell=True),      # S: plays once when the fuse lights, flare f4 (cosmetic), explosion = death row at bomberFuseS
}
DERIVED = [
    dict(base='wraith/cast', attack='flame_ring', option='I*', fps=16, tint_kit=4, hold_s=0.0),  # Flame Wraith ring tell: 8 wind-up frames at 16 fps = 0.5 s
]

def guid(name):
    return uuid.uuid5(uuid.NAMESPACE_URL, 'hellord/t1971/' + name).hex

TEX_META = """fileFormatVersion: 2
guid: {guid}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 0
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: 1
  spriteExtrude: 1
  spriteMeshType: 1
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spritePixelsToUnits: 16
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  spriteGenerateFallbackPhysicsShape: 1
  alphaUsage: 1
  alphaIsTransparency: 1
  spriteTessellationDetail: -1
  textureType: 8
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings:
{plats}  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    customData: 
    physicsShape: []
    bones: []
    spriteID: 
    internalID: 0
    vertices: []
    indices: 
    edges: []
    weights: []
    secondaryTextures: []
    spriteCustomMetadata:
      entries: []
    nameFileIdTable: {{}}
  mipmapLimitGroupName: 
  pSDRemoveMatte: 0
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""
PLAT = """  - serializedVersion: 4
    buildTarget: {t}
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: {o}
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
"""
TXT_META = """fileFormatVersion: 2
guid: {guid}
TextScriptImporter:
  externalObjects: {{}}
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""

def tex_meta(name):
    plats = PLAT.format(t='DefaultTexturePlatform', o=0) + PLAT.format(t='Standalone', o=1) + PLAT.format(t='WebGL', o=1)
    return TEX_META.format(guid=guid(name), plats=plats)

def cells(img, w, h, n):
    cols = img.width // w
    return [img.crop(((i % cols) * w, (i // cols) * h, (i % cols) * w + w, (i // cols) * h + h)) for i in range(n)]

def opaque(c):
    a = c.split()[-1].load(); W, H = c.size
    return {(x, y) for y in range(H) for x in range(W) if a[x, y] > 127}

def feet(px):
    return max(y for _, y in px) if px else -1

FACING = {'south': (0, 1), 'east': (1, 0), 'north': (0, -1), 'west': (-1, 0)}

def strike_point(strike, rest, row, attack):
    """Where a projectile leaves the body on the strike frame (cell px from top-left).
    attacks.json may give it directly ("strike_px": {"south": [x, y], ...}); otherwise measure:
      east/west - frontmost opaque pixel (upper 3/4 of the body), mean y of that front column
      south     - shoot: the new pixel (vs the walk-pose frame) farthest from the body centre = the
                  extended hand; spit / others: centre of the head band (top 30 %)
      north     - back view, hand/mouth hidden: centre of the head band"""
    s, r = opaque(strike), opaque(rest)
    if not s: return None
    top = min(y for _, y in s); fy = feet(s); H = fy - top + 1
    body = [p for p in s if p[1] < fy - H * 0.25]
    fx, _ = FACING[row]
    if fx:
        best = max(fx * x for x, _ in body)
        col = [y for x, y in body if fx * x == best]
        return [fx * best + 0.5 + 0.5 * fx, sum(col) / len(col) + 0.5]
    if row == 'south' and attack == 'shoot':
        cx = sum(x for x, _ in r) / max(1, len(r)); cy = sum(y for _, y in r) / max(1, len(r))
        new = [p for p in body if p not in r] or body
        bx, by = max(new, key=lambda p: (p[0] - cx) ** 2 + (p[1] - cy) ** 2)
        return [bx + 0.5, by + 0.5]
    band = [p for p in s if p[1] < top + H * 0.30]
    return [sum(x for x, _ in band) / len(band) + 0.5, top + H * 0.30]

def load_swaps(art_dir, cli):
    """Reroll strips: <batch>/rerolls/<sheet stem without enemy_>_<dir>_pl.png (auto) + --swap KEY:DIR=PNG. Returns {(key, dir): (png, extra)}."""
    sw = {}; rd = os.path.join(art_dir, 'rerolls'); extra = {}
    if os.path.exists(os.path.join(rd, 'strike_px.json')): extra = json.load(open(os.path.join(rd, 'strike_px.json')))
    if os.path.isdir(rd):
        for f in sorted(os.listdir(rd)):
            if f.endswith('_pl.png'): sw[('file:' + f, None)] = (os.path.join(rd, f), extra)
    for c in cli or []:
        k, _, pth = c.partition('='); key, _, d = k.partition(':'); sw[(key, d)] = (pth, extra)
    return sw

def apply_swaps(a, name, cs, starts, rows, F, w, h, swaps, report):
    key = a['enemy'] + '/' + a['attack']; stem = name[len('enemy_'):] if name.startswith('enemy_') else name
    for (k, d), (pth, extra) in swaps.items():
        if k.startswith('file:'):
            f = k[5:]; m = [r for r in rows if f == f'{stem}_{r}_pl.png']
            if not m: continue
            d = m[0]
        elif k != key: continue
        if d not in rows: report.append(f'SWAP {key} {d}: no such row'); continue
        st = Image.open(pth).convert('RGBA'); i = rows.index(d)
        if st.width < w * F or st.height < h: report.append(f'SWAP {key} {d}: {pth} is {st.size}, need {w*F}x{h}'); continue
        new = cells(st, w, h, F)
        for f in range(F): cs[starts[i] + f] = new[f]
        report.append(f'SWAP {key} {d} <- {pth}')
        if d == 'east' and 'west' in rows:
            roll = MIRROR_ROLL.get(a['enemy'], 0); j = rows.index('west')
            for f in range(F):
                mm = new[f].transpose(Image.FLIP_LEFT_RIGHT)
                if roll: mm = ImageChops.offset(mm, roll, 0)
                cs[starts[j] + f] = mm
            report.append(f'SWAP {key} west <- mirror of the new east')
        ex = (extra or {}).get(key, {}).get(d, {})
        if 'strike_px' in ex: a.setdefault('strike_px', {})[d] = ex['strike_px']
        if 'strike_px_frames' in ex and isinstance(a.get('strike_px_frames'), dict): a['strike_px_frames'][d] = ex['strike_px_frames']
        if 'strike_px' not in ex: report.append(f'SWAP {key} {d}: no strike_px in rerolls/strike_px.json - the old {d} point is kept (check the measured value below)')
        a.setdefault('_swapped', []).append(d)

def process(art_dir, projs, check_only, swaps=None, batch=None):
    src = json.load(open(os.path.join(art_dir, 'attacks.json')))
    batch = batch or os.path.basename(os.path.normpath(art_dir))
    out = {'_meta': {'generated_by': 'tools/sync_enemy_attacks_1971.py', 'source': os.path.join(art_dir, 'attacks.json'),
                     'status': src.get('_meta', {}).get('status', ''), 'ppu': src.get('_meta', {}).get('ppu', 16)}, 'attacks': []}
    report = []
    for a in src['attacks']:
        sheet_path = a['sheet'] if os.path.isabs(a['sheet']) else os.path.join(art_dir, a['sheet'])
        if not os.path.exists(sheet_path): sheet_path = os.path.join(art_dir, 'sheets', os.path.basename(a['sheet']))
        name = os.path.splitext(os.path.basename(sheet_path))[0]
        if name.endswith('_MOCKUP'): name = name[:-len('_MOCKUP')]  # t1994: approved art ships without the mockup tag
        img = Image.open(sheet_path).convert('RGBA')
        w, h = a['cell']; F = a['frames']; rows = a['rows']
        starts = [a['row_start_frame'][r] if isinstance(a.get('row_start_frame'), dict) else i * F for i, r in enumerate(rows)]
        n = max(starts) + F
        cs = cells(img, w, h, n)
        sw_before = len(report)
        if swaps: apply_swaps(a, name, cs, starts, rows, F, w, h, swaps, report)
        if len(report) != sw_before:  # rebuild the strip from the swapped cells
            img = Image.new('RGBA', (w * n, h), (0, 0, 0, 0))
            for i, c in enumerate(cs): img.paste(c, (i * w, 0))
        cols = n
        if w * n > MAXW:
            cols = MAXW // w
            nr = (n + cols - 1) // cols
            g = Image.new('RGBA', (cols * w, nr * h), (0, 0, 0, 0))
            for i, c in enumerate(cs): g.paste(c, ((i % cols) * w, (i // cols) * h))
            img = g
        sp, spf, srcs = [], [], []
        walk_img = None
        walk_key = WALK_KEY.get(a['enemy'])
        given = a.get('strike_px')
        given_fr = a.get('strike_px_frames') if isinstance(a.get('strike_px_frames'), dict) else None
        def centroid(px):
            n = max(1, len(px)); return (sum(x for x, _ in px) / n, sum(y for _, y in px) / n)
        def pop(a_px, b_px):
            if not a_px or not b_px: return 0, 0, 0
            ax, ay = centroid(a_px); bx, by = centroid(b_px)
            iou = len(a_px & b_px) / max(1, len(a_px | b_px))
            return ax - bx, ay - by, iou
        for i, r in enumerate(rows):
            st = cs[starts[i] + a['strike_frame']]; rest = cs[starts[i] + F - 1]
            official = isinstance(given, dict) and r in given and given[r] is not None
            if official:
                p = [float(given[r][0]), float(given[r][1])]; src = 'json'
            else:
                p = strike_point(st, rest, r, a['attack']); src = 'measured'
            if not p: p = [a['pivot_px'][0], a['pivot_px'][1] - h * 0.5]; src = 'pivot-fallback'
            sp += p; srcs.append(src)
            if given_fr and r in given_fr and len(given_fr[r]) >= F:
                for xy in given_fr[r][:F]: spf += [float(xy[0]), float(xy[1])]
            else:
                spf += [p[0], p[1]] * F  # no per-frame list: repeat the strike point
            fts = [feet(opaque(cs[starts[i] + f])) for f in range(F)]
            line = f"{a['option']} {a['enemy']}/{a['attack']} {r:5s} feet {fts[0]}..{fts[-1]} {'STEADY' if len(set(fts))==1 else 'JUMP '+str(fts)} strike_px {p} ({src})"
            wp = os.path.join(ROOT, projs[0] if projs else 'HellordRepo', REL, walk_key + '.png') if walk_key else None
            if wp and os.path.exists(wp) and 'walk_offset_in_attack_cell' in a:
                walk_img = walk_img or Image.open(wp).convert('RGBA')
                ww, wh = a['walk_cell']; ox, oy = a['walk_offset_in_attack_cell']
                wc = cells(walk_img, ww, wh, 16)[WALK_ROW[r]]
                wpx = {(x + ox, y + oy) for x, y in opaque(wc)}
                f0dx, f0dy, f0iou = pop(opaque(cs[starts[i]]), wpx)
                ldx, ldy, liou = pop(opaque(rest), wpx)
                # largest opaque-centroid step between consecutive frames (same metric as work/pops.py)
                cxs = [centroid(opaque(cs[starts[i] + f]))[0] for f in range(F)]
                step = max(abs(cxs[k+1] - cxs[k]) for k in range(F-1)) if F > 1 else 0
                line += f" | walk feet {feet(wpx)} | f0 vs walk dx {f0dx:+.1f} dy {f0dy:+.1f} IoU {f0iou:.2f} | last vs walk dx {ldx:+.1f} dy {ldy:+.1f} IoU {liou:.2f} | maxstep {step:.1f}"
            report.append(line)
        e = {'enemy': a['enemy'], 'attack': a['attack'], 'option': a.get('option', ''), 'sheet': 'enemy_attacks/' + name,
             'grid_cols': cols, 'rows': rows, 'row_start': starts, 'cell': [w, h], 'pivot_px': a['pivot_px'],
             'frames': F, 'fps': a['fps'], 'strike_frame': a['strike_frame'], 'loop': bool(a.get('loop', False)),
             'strike_px': sp, 'strike_px_frames': spf, 'strike_px_src': srcs}
        wire = WIRE.get(a['enemy'] + '/' + a['attack'], {})
        if 'fps' in wire: e['fps'] = wire['fps']
        e['hold_s'] = float(wire.get('hold_s', 0.0)); e['no_min_tell'] = bool(wire.get('no_min_tell', False)); e['tint_kit'] = int(wire.get('tint_kit', 0))
        e['temp'] = [f'{d}: {why}' for d, why in wire.get('temp', {}).items() if d not in a.get('_swapped', [])]
        if a.get('_swapped'): e['swapped'] = a['_swapped']
        if e['hold_s'] > 0 and e['strike_frame'] < 1: report.append(f"WARN {a['enemy']}/{a['attack']}: hold needs strike_frame >= 1")
        report.append(f"WIRE {a['enemy']}/{a['attack']} fps {e['fps']} strike f{e['strike_frame']} = {e['strike_frame']/e['fps']:.3f} s + hold f{e['strike_frame']-1} {e['hold_s']:.2f} s -> tell {e['strike_frame']/e['fps']+e['hold_s']:.3f} s, total {e['frames']/e['fps']+e['hold_s']:.3f} s, tint_kit {e['tint_kit']}" + (' (no min tell: movement)' if e['no_min_tell'] else '') + (f" TEMP {e['temp']}" if e['temp'] else ''))
        out['attacks'].append(e)
        for dv in DERIVED:
            if dv['base'] != a['enemy'] + '/' + a['attack']: continue
            e2 = dict(e); e2.update(attack=dv['attack'], option=dv.get('option', e['option']), fps=dv.get('fps', e['fps']), hold_s=float(dv.get('hold_s', 0.0)),
                                    tint_kit=int(dv.get('tint_kit', 0)), no_min_tell=bool(dv.get('no_min_tell', False)), temp=[], derived_from=dv['base'])
            report.append(f"WIRE {a['enemy']}/{dv['attack']} (= {dv['base']} sheet) fps {e2['fps']} strike f{e2['strike_frame']} = {e2['strike_frame']/e2['fps']:.3f} s + hold {e2['hold_s']:.2f} s, total {e2['frames']/e2['fps']:.3f} s, tint_kit {e2['tint_kit']}")
            out['attacks'].append(e2)
        if not check_only:
            for pj in projs:
                d = os.path.join(ROOT, pj, REL, 'enemy_attacks'); os.makedirs(d, exist_ok=True)
                img.save(os.path.join(d, name + '.png'))
                open(os.path.join(d, name + '.png.meta'), 'w').write(tex_meta(name))
    if not check_only:
        for pj in projs:
            d = os.path.join(ROOT, pj, REL, 'enemy_attacks')
            jn = f'attacks_{batch}'
            json.dump(out, open(os.path.join(d, jn + '.json'), 'w'), indent=1)
            open(os.path.join(d, jn + '.json.meta'), 'w').write(TXT_META.format(guid=guid(jn)))
            fm = os.path.join(ROOT, pj, REL, 'enemy_attacks.meta')
            if not os.path.exists(fm):
                open(fm, 'w').write(f"fileFormatVersion: 2\nguid: {guid('folder/enemy_attacks')}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
    print('\n'.join(report))
    return out

def install_variants(projs, check_only):
    """t1994: v2 body sheets -> Resources/HellordArt/enemy_variants (+ variants_1994.json)."""
    src = json.load(open(os.path.join(DV_ART, 'attacks.json'))); out = {'_meta': {'generated_by': 'tools/sync_enemy_attacks_1971.py (t1994)', 'source': os.path.join(DV_ART, 'attacks.json'),
        'layout': 'walk S 0-3, E 4-7, N 8-11, W 12-15 @12 fps, death 16-23 @12 fps (HArt v0.6); colours baked (no code recolour)'}, 'kits': []}
    for k in DV_KITS:
        w = src['walk_sheets'][k]; sp = w['sheet'] if os.path.exists(w['sheet']) else os.path.join(DV_ART, 'sheets', os.path.basename(w['sheet']))
        img = Image.open(sp).convert('RGBA'); cw, ch = w['cell']; n = w.get('frames', 24)
        assert img.width >= cw * n and img.height >= ch, (k, img.size, cw, ch, n)
        cs = cells(img, cw, ch, n); fts = [feet(opaque(c)) for c in cs[:16]]
        print(f"BODY {k}: {img.width}x{img.height} cell {cw}x{ch} pivot {w['pivot_px']} {n} frames, walk feet rows {sorted(set(fts))} (pivot y {w['pivot_px'][1]})" + (' ghost' if k in DV_GHOST else ''))
        name = 'enemy_variant_' + k
        out['kits'].append({'kit': k, 'sheet': 'enemy_variants/' + name, 'cell': [cw, ch], 'pivot_px': w['pivot_px'], 'frames': n, 'ghost': k in DV_GHOST})
        if not check_only:
            for pj in projs:
                d = os.path.join(ROOT, pj, REL, 'enemy_variants'); os.makedirs(d, exist_ok=True)
                img.save(os.path.join(d, name + '.png')); open(os.path.join(d, name + '.png.meta'), 'w').write(tex_meta('enemy_variants/' + name))
    if not check_only:
        for pj in projs:
            d = os.path.join(ROOT, pj, REL, 'enemy_variants')
            json.dump(out, open(os.path.join(d, 'variants_1994.json'), 'w'), indent=1)
            open(os.path.join(d, 'variants_1994.json.meta'), 'w').write(TXT_META.format(guid=guid('enemy_variants/variants_1994')))
            fm = os.path.join(ROOT, pj, REL, 'enemy_variants.meta')
            if not os.path.exists(fm):
                open(fm, 'w').write(f"fileFormatVersion: 2\nguid: {guid('folder/enemy_variants')}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")

def apply_rimfix(projs, check_only):
    """t1994: HA's B2 warm-rim base Imp REPLACES the shipped enemy_imp_v2.png + 4 attack sheets (same size + alpha, checked)."""
    rd = os.path.join(DV_ART, 'sheets', 'base_imp_rimfix'); m = json.load(open(os.path.join(rd, 'base_imp_rimfix.json')))
    for f, info in m.items():
        rel = info['replaces'].split('/Resources/HellordArt/', 1)[1]; new = Image.open(os.path.join(rd, f)).convert('RGBA')
        for pj in projs:
            dst = os.path.join(ROOT, pj, REL, rel); old = Image.open(dst).convert('RGBA')
            same_a = old.size == new.size and old.split()[-1].tobytes() == new.split()[-1].tobytes()
            if not same_a: print(f'RIMFIX SKIP {pj}/{rel}: size/alpha differ ({old.size} vs {new.size})'); continue
            changed = sum(1 for a, b in zip(old.getdata(), new.getdata()) if a != b)
            if not check_only: new.save(dst)
            print(f'RIMFIX {pj}/{rel} <- {f} ({changed} px differ before this run)')

def sync_variants(projs, check_only):
    print('== t1994 demon variants', DV_ART)
    install_variants(projs, check_only)
    process(DV_ART, projs, check_only, None, batch='demon_variants_v2')
    apply_rimfix(projs, check_only)

if __name__ == '__main__':
    ap = argparse.ArgumentParser()
    ap.add_argument('--art', default='/workspace/Hellord/Art/enemy_attacks/batch1')
    ap.add_argument('--all', action='store_true', help='sync every batch in BATCHES order')
    ap.add_argument('--swap', action='append', help='KEY:DIR=PNG, e.g. brute/slam:north=/path/brute_attack_slam_north_pl.png')
    ap.add_argument('--variants', action='store_true', help='t1994: only the demon variants v2 bodies + rows + base Imp rim fix')
    ap.add_argument('--check-only', action='store_true')
    ap.add_argument('projs', nargs='*', default=PROJS)
    o = ap.parse_args()
    if o.variants: sync_variants(o.projs, o.check_only); sys.exit(0)
    for art in ([os.path.join(ARTROOT, b) for b in BATCHES] if o.all else [o.art]):
        print('==', art)
        process(art, o.projs, o.check_only, load_swaps(art, o.swap))
    if o.all: sync_variants(o.projs, o.check_only)  # t1994: after the batches, so the rim fix overrides the batch1/2 Imp sheets
