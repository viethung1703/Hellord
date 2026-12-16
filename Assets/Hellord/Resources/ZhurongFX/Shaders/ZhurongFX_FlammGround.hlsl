// Zhurong Flammability curse ground v3. Quad = FxDiscRc1815(R) rect (ellipse rx = _Radius, ry = _Radius * 0.6, + 8 px pad); all maths is in UN-SQUASHED ground space g = (p.x, p.y / _Squash).
// p = world pixel centre relative to the pivot (16 PPU snapped), exactly like the other ZhurongFX shaders. No if-blocks on material floats (layer switch = lerp).
// Look (VH rule: enough to see, not bright, not crisp, not busy): 1 soft dithered dusty floor tint, 2 a few smouldering cracks, 3 a handful of tiny rising embers.
#ifndef ZFX_FLAMMGROUND
#define ZFX_FLAMMGROUND
struct ZAttr { float4 vertex : POSITION; };
struct ZV2F { float4 pos : SV_POSITION; float2 wpx : TEXCOORD0; };
ZV2F vert(ZAttr v)
{
    ZV2F o;
    o.pos = ZFX_OBJ2CLIP(v.vertex.xyz);
    o.wpx = ZFX_OBJ2WORLD(v.vertex.xyz).xy * _PPU;
    return o;
}
float fg_hash(float2 p)
{
    float3 q = frac(float3(p.x, p.y, p.x) * 0.1031);
    q += dot(q, float3(q.y, q.z, q.x) + 33.33);
    return frac((q.x + q.y) * q.z);
}
float fg_bayer(float2 p)   // 4x4 ordered dither, 0.5/16 .. 15.5/16
{
    float2 f = floor(p);
    float x = f.x - 4.0 * floor(f.x * 0.25), y = f.y - 4.0 * floor(f.y * 0.25);
    float a = x - 2.0 * floor(x * 0.5), b = y - 2.0 * floor(y * 0.5), c = floor(x * 0.5), d = floor(y * 0.5);
    float s2 = lerp(lerp(0.0, 2.0, a), lerp(3.0, 1.0, a), b);
    float s1 = lerp(lerp(0.0, 2.0, c), lerp(3.0, 1.0, c), d);
    return (s2 * 4.0 + s1 + 0.5) / 16.0;
}
float4 fg_tex(float2 uv) { return tex2Dlod(_MaskTex, float4(uv, 0.0, 0.0)); }
float4 frag(ZV2F i) : SV_Target
{
    float2 w = floor(i.wpx) + float2(0.5, 0.5);                    // world pixel snap
    float2 p = w - floor(_Origin.xy * _PPU + float2(0.5, 0.5));     // pivot snapped to a whole pixel
    float2 g = float2(p.x, p.y / max(_Squash, 0.2));                // ground space px (nothing here is stretched by the squash)
    float t = floor(_FxTime * _StepFps) / _StepFps;
    float R = max(_Radius, 8.0);
    float ig = saturate(_Ignite), cool = saturate(_Cool), live = 1.0 - cool;
    float2 sd = float2(_Seed * 0.37, _Seed * 0.71);

    // ---- 1. soft, dusty footprint (noise-warped radius, dithered edge band, no ring)
    float nA = fg_tex(g / 96.0 + sd).r;
    float nB = fg_tex(g / 40.0 + sd * 2.3 + 0.17).g;
    float nL = fg_tex(g / 150.0 + sd * 1.7 + 0.31).g;
    float d = length(g) / R;
    float dw = d + (nA - 0.5) * _EdgeWarp + (nB - 0.5) * 0.06;
    float cover = saturate((1.0 - dw) / max(_EdgeSoft, 0.05));
    float thr = fg_bayer(w) + (fg_hash(w + sd * 50.0) - 0.5) * 0.25;
    float keep = step(thr, cover * 1.15);
    float rimK = floor(saturate((dw - 0.5) / 0.4) * 3.0 + 0.5) / 3.0;   // 3 steps: stronger toward the rim
    float pulse = 1.0 + 0.07 * sin(6.2832 * 0.5 * t + _Seed * 6.0);
    float amt = _Amount * (0.42 + 0.58 * ig) * live * pulse;

    // ---- 2. a few smouldering cracks (broken by a low-frequency mask), spreading outward while igniting
    float cd = fg_tex(g / 128.0 + sd * 1.3).b * 12.0 + (nB - 0.5) * 0.8;      // px to the nearest crack line
    float on = step(_CrackOn, nL) * step(d, ig * 1.12) * keep;
    float core = step(cd, _CrackHW) * on;
    float ember = step(cd, _EmberHW) * on * live;
    float halo = step(cd, _HaloHW) * on * live * (1.0 - ember);
    float ph = frac(fg_hash(floor(g / 26.0) + sd * 9.0) * 0.4 + dot(g, float2(0.7, 0.7)) / 260.0 - t * _FlickerHz);
    float lvl = floor((0.5 + 0.5 * sin(6.2832 * ph)) * 2.999);                // 0,1,2: 3 bands, slow crawl
    float3 emberCol = lerp(lerp(_EmberA.rgb, _EmberB.rgb, step(0.5, lvl)), _EmberC.rgb, step(1.5, lvl));
    float rimGlow = step(0.62, rimK) * step(0.55, nB) * keep * live;           // faint broken ember on the rim
    float3 glow = emberCol * ember + _EmberA.rgb * halo * 0.54 + _EmberA.rgb * rimGlow * (0.22 + 0.10 * lvl);

    // ---- 3. a handful of tiny embers drifting up (about 4 on screen), 2x2 px, never a plume
    float2 cell = floor(float2(p.x / 30.0, p.y / 20.0));
    float hm = fg_hash(cell + sd * 13.0);
    float life = frac(t * 0.33 + fg_hash(cell + 7.7));
    float mx = cell.x * 30.0 + 2.0 + floor(fg_hash(cell + 3.3) * 24.0) + floor(1.5 * sin(life * 9.0 + hm * 40.0));
    float my = cell.y * 20.0 + floor(life * 17.0);
    float2 fp = floor(p);
    float inM = step(mx, fp.x) * step(fp.x, mx + 1.0) * step(my, fp.y) * step(fp.y, my + 1.0);
    float mAlive = step(0.7, hm) * step(life, 0.88) * step(d, 0.88) * step(0.35, ig) * live;
    float3 moteCol = lerp(lerp(_EmberB.rgb, _EmberC.rgb, step(0.35, life)), _MoteHot.rgb, step(life, 0.35));
    glow += moteCol * inM * mAlive * 0.9;

    float3 tint = lerp(_TintIn.rgb, _TintRim.rgb, rimK);
    tint = lerp(tint, _TintCrack.rgb, core);
    float3 baseRGB = lerp(float3(1.0, 1.0, 1.0), tint, keep * saturate(amt));      // multiply: white = leaves the floor alone
    float3 glowRGB = glow * _GlowGain;
    return float4(lerp(baseRGB, glowRGB, _Layer), 1.0);
}
#endif
