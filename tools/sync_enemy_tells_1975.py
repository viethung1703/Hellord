#!/usr/bin/env python3
"""t1975 / t2002 - sync Hellord FX enemy tell FX (t2002: + ground audit kit + thrown FX) (Art/fx_enemy_tells) into the Unity project folders.

Writes, in every project folder (default Hellord, HellordProject, HellordRepo):
  Assets/Hellord/Resources/HellordArt/fx_enemy_tells/etf_materials_1975.json  (JsonUtility-friendly copy of Materials/etf_materials.json
        + "slots" = which material each game slot uses + "bullets" = enemy bullet src -> ETF_Bullet_* + "floorK")
  Assets/Hellord/Resources/HellordArt/fx_enemy_tells/ETF_*.png / ETG_mat_*.png (+ .meta: LINEAR, Point, Clamp, no mips, uncompressed, readable)
  Assets/Hellord/Resources/HellordShaders/EnemyTellFX_*.shader / .hlsl (+ .meta)  (used only with tellFxGpu1975)

Swapping HFX's v2 lunge lane / grab circle in (or any slot): edit SLOTS below (or pass --slot Lunge=ETG_LungeGouge --slot Grab=ETG_GrabGrave)
and re-run. No code change. HFX v2 materials ship in the json either way; only the slot decides what the game draws.
usage: sync_enemy_tells_1975.py [--slot SLOT=MATERIAL ...] [--check-only] [proj ...]
"""
import json, os, shutil, uuid, argparse, re
SRC = '/workspace/Hellord/Art/fx_ground_audit/kit'   # t2002 (VH Dec 3 18:28 wire all): HFX ground audit kit = fx_enemy_tells + v3 shader + redone materials
OLD = '/workspace/Hellord/Art/fx_enemy_tells'           # t2002: materials the kit changed are also written as NAME@1975 (tellMatV3_2002 off = the v1 values)
THROWN = '/workspace/Hellord/Art/fx_thrown_t1998'        # t2002: HFX thrown FX: TF_* sprite flipbooks (kind sprite), TP_* patches (kind patch) + per-floor patch floats
BULLETS_2002 = {'snow_shard': 'TF_ChillShard', 'ice_flak': 'TF_ChillFlake', 'rice_grain': 'TF_RiceGrain'}   # written as bullets 't2002/<src>' (thrownBulletArt2002)
ROOT = '/workspace'; PROJS = ['Hellord', 'HellordProject', 'HellordRepo']
REL = 'Assets/Hellord/Resources/HellordArt/fx_enemy_tells'; SH = 'Assets/Hellord/Resources/HellordShaders'
# VH approved HFX tell FX v1 (Dec 2). v2 ETG_LungeGouge / ETG_GrabGrave are MOCKUP (not approved): swap with --slot when VH approves.
SLOTS = {'ImpCharge': 'ETF_ImpCharge', 'Lunge': 'ETG_LungeLane', 'Grab': 'ETG_GrabReach', 'SpitCharge': 'ETF_SpitCharge', 'BruteLane': 'ETG_BruteLane',
         'BruteCleave': 'ETG_BruteCleave', 'BruteArc': 'ETG_BruteArc', 'BruteSlam': 'ETF_BruteSlam', 'GunCharge': 'ETF_GunnerCharge', 'GunCone': 'ETG_GunnerCone',
         'EmberCharge': 'ETF_EmberCharge', 'EmberRing': 'ETG_EmberRing', 'LaserBack': 'ETG_LaserBack', 'Glint': 'ETF_ArcherGlint', 'Sigil': 'ETF_WraithSigil',
         'Arms': 'ETG_WraithArms', 'WDisc': 'ETG_WraithDisc', 'WSlash': 'ETG_WraithSlash'}
BULLETS = {'imp_shot': 'ETF_Bullet_Imp', 'imp_gunner': 'ETF_Bullet_Gunner', 'brute_arc': 'ETF_Bullet_BruteArc', 'ember_pearl': 'ETF_Bullet_Pearl',
           'frost_ring': 'ETF_Bullet_FrostRing', 'frost_mist': 'ETF_Bullet_Mist', 'wraith_spiral': 'ETF_Bullet_Wraith', 'wraith_ring': 'ETF_Bullet_Wraith',
           'wraith_reflection': 'ETF_Bullet_Wraith', 'hook_orbit': 'ETF_Bullet_HookOrbit', 'gossip_glyph': 'ETF_Bullet_Glyph', 'ghoul_bile': 'ETF_Bullet_Bile',
           'archer': 'ETF_Bullet_Arrow', 'ice_sniper': 'ETF_Bullet_IceShard', 'hook_hurl': 'ETF_Bullet_HookHurl'}
COLOR = re.compile(r'^_(C\d|Shade|Rim|MatGlow|MatGlowHi)$')
def guid(n): return uuid.uuid5(uuid.NAMESPACE_URL, 'hellord/t1975/' + n).hex
TEX_META = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'sync_enemy_attacks_1971.py')).read()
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
def tex_meta(n):
    plats = PLAT.format(t='DefaultTexturePlatform', o=0) + PLAT.format(t='Standalone', o=1) + PLAT.format(t='WebGL', o=1)
    m = TEX_META.format(guid=guid(n), plats=plats)
    # index data: linear (sRGB off), readable (the CPU tell FX read the pixels), default texture type, no sprite
    return (m.replace('sRGBTexture: 1', 'sRGBTexture: 0').replace('isReadable: 0', 'isReadable: 1').replace('textureType: 8', 'textureType: 0')
             .replace('spriteMode: 1', 'spriteMode: 0').replace('alphaIsTransparency: 1', 'alphaIsTransparency: 0'))
TXT_META = "fileFormatVersion: 2\nguid: {g}\nTextScriptImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
SHADER_META = "fileFormatVersion: 2\nguid: {g}\nShaderImporter:\n  externalObjects: {{}}\n  defaultTextures: []\n  nonModifiableTextures: []\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
INC_META = "fileFormatVersion: 2\nguid: {g}\nShaderIncludeImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
FOLDER_META = "fileFormatVersion: 2\nguid: {g}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"

def stem(p): return os.path.splitext(os.path.basename(p))[0]
def main():
    ap = argparse.ArgumentParser(); ap.add_argument('--slot', action='append'); ap.add_argument('--check-only', action='store_true'); ap.add_argument('projs', nargs='*', default=PROJS)
    o = ap.parse_args(); slots = dict(SLOTS)
    for s in o.slot or []: k, _, v = s.partition('='); slots[k] = v
    src = json.load(open(os.path.join(SRC, 'Materials/etf_materials.json')))
    old = json.load(open(os.path.join(OLD, 'Materials/etf_materials.json')))
    mats, texs = [], {}
    def entry(name, kind, d, base):
        e = {'name': name, 'kind': kind, 'tex': '', 'art': d.get('_art', ''), 'mattex': '', 'f': [], 'c': []}
        for k, v in d.items():
            if k == '_MainTex': e['tex'] = stem(v); texs[stem(v)] = os.path.join(base, 'Textures', os.path.basename(v))
            elif k == '_MatTex': e['mattex'] = stem(v); texs[stem(v)] = os.path.join(base, 'Textures', os.path.basename(v))
            elif k == '_art': pass
            elif isinstance(v, str) and COLOR.match(k): e['c'].append({'k': k, 'v': v})
            elif isinstance(v, (int, float)): e['f'].append({'k': k, 'v': [float(v)]})
            elif isinstance(v, list): e['f'].append({'k': k, 'v': [float(x) for x in v]})
        return e
    for kind in ('sprite', 'ground'):
        for name, d in src[kind].items():
            mats.append(entry(name, kind, d, SRC))
            ov = old.get(kind, {}).get(name)
            if ov is not None and ov != d: mats.append(entry(name + '@1975', kind, ov, OLD))   # t2002 switch-off copy
    tsp = json.load(open(os.path.join(THROWN, 'Materials/sprite_materials.json')))
    for name, d in tsp.items(): mats.append(entry(name, 'sprite', d, THROWN))
    tpa = json.load(open(os.path.join(THROWN, 'Materials/patch_materials.json')))
    floor_mat = []
    for name, d in tpa.items():
        if name == '_FLOOR_MAT':
            for mat, floors in d.items():
                for fl, fd in floors.items():
                    fe = entry(mat, 'patch', fd, THROWN); floor_mat.append({'mat': mat, 'floor': fl, 'mattex': fe['mattex'], 'f': fe['f'], 'c': fe['c']})
            continue
        mats.append(entry(name, 'patch', d, THROWN))
    names = {m['name'] for m in mats}
    for k, v in slots.items(): print(('SLOT ' if v in names else 'SLOT MISSING ') + k + ' -> ' + v)
    for k, v in BULLETS.items():
        if v not in names: print('BULLET MISSING', k, v)
    out = {'_meta': 'generated by tools/sync_enemy_tells_1975.py from ' + SRC + '/Materials/etf_materials.json', 'mats': mats,
           'slots': [{'k': k, 'v': v} for k, v in slots.items()], 'bullets': [{'k': k, 'v': v} for k, v in BULLETS.items()] + [{'k': 't2002/' + k, 'v': v} for k, v in BULLETS_2002.items()],
           'floorMat': floor_mat,
           'floorK': [{'k': k, 'v': [float(v)]} for k, v in src.get('floor_K', {}).items()]}
    print(len(mats), 'materials,', len(texs), 'textures')
    if o.check_only: return
    for pj in o.projs:
        d = os.path.join(ROOT, pj, REL); os.makedirs(d, exist_ok=True)
        fm = d + '.meta'
        if not os.path.exists(fm): open(fm, 'w').write(FOLDER_META.format(g=guid('folder/fx_enemy_tells')))
        json.dump(out, open(os.path.join(d, 'etf_materials_1975.json'), 'w'), indent=1)
        open(os.path.join(d, 'etf_materials_1975.json.meta'), 'w').write(TXT_META.format(g=guid('etf_materials_1975')))
        for t, p in sorted(texs.items()):
            n = os.path.basename(p); shutil.copyfile(p, os.path.join(d, n)); open(os.path.join(d, n + '.meta'), 'w').write(tex_meta(n))
        sd = os.path.join(ROOT, pj, SH)
        for base in (SRC, THROWN):   # t2002: kit EnemyTellFX_* (v3e Ground) + Hellord/Thrown/Patch (shared EnemyTellFX_Common/Pipeline/Pass are identical)
            for f in sorted(os.listdir(os.path.join(base, 'Shaders'))):
                shutil.copyfile(os.path.join(base, 'Shaders', f), os.path.join(sd, f))
                open(os.path.join(sd, f + '.meta'), 'w').write((SHADER_META if f.endswith('.shader') else INC_META).format(g=guid('shader/' + f)))
        print('synced', pj)
if __name__ == '__main__': main()
