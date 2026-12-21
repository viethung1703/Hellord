#!/usr/bin/env python3
"""t2239c - sync MoneyMaker's boss wall shooters + skill-shaped floor warnings into the repo.

Source: /workspace/Hellord/Art/boss_wallshooters_dec16/ (README.md there = sizes, pivots, muzzles).
Writes: Assets/Hellord/Resources/HellordArt/BossWallShooters2239/<file>.png + .meta (PPU 16, Point, no compression, no mips, sRGB),
loaded at runtime by BossWsArt2239 (HellordBossScript2239.cs), which slices the strips / 4x4 grids itself.
Copies only the game files (wallshooter_<theme>_<N|W|E>.png, warn_*.png, and t2264 ws_bullet_<theme>.png when present), never the MOCKUP_ image.
usage: sync_bosswallshooters_2239.py [--check-only] [repo_root]
"""
import os, re, sys, shutil, uuid
SRC = '/workspace/Hellord/Art/boss_wallshooters_dec16'
REL = 'Assets/Hellord/Resources/HellordArt/BossWallShooters2239'
THEMES = ['oxpit', 'frozen', 'burning', 'mortar']
EXPECT = ['wallshooter_%s_%s.png' % (t, w) for t in THEMES for w in 'NWE'] + ['warn_%s.png' % n for n in ['cone', 'ring_gap', 'lane', 'spiral3', 'spiral4', 'landing', 'aim']]
SIZES = {'N': (128, 32), 'W': (112, 30), 'E': (112, 30), 'warn_cone': (704, 704), 'warn_ring_gap': (416, 256), 'warn_lane': (64, 32), 'warn_spiral3': (112, 112),
         'warn_spiral4': (112, 112), 'warn_landing': (64, 40), 'warn_aim': (64, 16)}
HERE = os.path.dirname(os.path.abspath(__file__))
TEX_META = open(os.path.join(HERE, 'sync_enemy_attacks_1971.py')).read()
TEX_META = TEX_META[TEX_META.index('TEX_META = """') + 14: TEX_META.index('"""', TEX_META.index('TEX_META = """') + 14)]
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
FOLDER_META = "fileFormatVersion: 2\nguid: {g}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
def guid(n): return uuid.uuid5(uuid.NAMESPACE_URL, 'hellord/t2239c/' + n).hex
def tex_meta(n):
    plats = PLAT.format(t='DefaultTexturePlatform', o=0) + PLAT.format(t='Standalone', o=1) + PLAT.format(t='WebGL', o=1)
    return TEX_META.format(guid=guid(n), plats=plats)
def size_key(f):
    m = re.match(r'wallshooter_\w+_([NWE])\.png$', f)
    return m.group(1) if m else f[:-4]
def main():
    args = [a for a in sys.argv[1:] if not a.startswith('--')]; check = '--check-only' in sys.argv
    root = args[0] if args else '/workspace/HellordRepo'
    try:
        from PIL import Image
    except ImportError:
        Image = None
    bullets = ['ws_bullet_%s.png' % t for t in THEMES]  # t2264 per-theme wall-shooter bullets, 4 frames x 16x16 (optional until MoneyMaker delivers them)
    files = EXPECT + [f for f in bullets if os.path.exists(os.path.join(SRC, f))]
    for f in bullets:
        if f not in files: print('optional, not delivered yet:', f)
    missing = [f for f in EXPECT if not os.path.exists(os.path.join(SRC, f))]
    for f in missing: print('MISSING', f)
    bad = 0
    for f in files:
        p = os.path.join(SRC, f)
        if Image and os.path.exists(p):
            s = Image.open(p).size; want = (64, 16) if f.startswith('ws_bullet_') else SIZES.get(size_key(f))
            if want and s != want: print('SIZE', f, s, 'expected', want); bad += 1
    if check: print('check only:', len(EXPECT) - len(missing), 'of', len(EXPECT), 'present,', bad, 'size mismatches'); return
    dst = os.path.join(root, REL); os.makedirs(dst, exist_ok=True)
    fm = dst + '.meta'
    if not os.path.exists(fm): open(fm, 'w').write(FOLDER_META.format(g=guid('folder')))
    n = 0
    for f in files:
        p = os.path.join(SRC, f)
        if not os.path.exists(p): continue
        shutil.copyfile(p, os.path.join(dst, f)); open(os.path.join(dst, f + '.meta'), 'w').write(tex_meta(f)); n += 1
    print('synced', n, 'files ->', dst)
if __name__ == '__main__': main()
