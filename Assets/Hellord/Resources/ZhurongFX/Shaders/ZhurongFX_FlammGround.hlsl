// Zhurong Flammability curse ground v4 (MoneyMaker). Quad = FxDiscRc1815(R) rect (ellipse rx = _Radius, ry = _Radius * _Squash, + pad).
// p = world pixel centre relative to the pivot (16 PPU snapped), y up. Mirrors mm_v4/src/flamm_v4.py (the mock-up renderer) step by step.
// Element classes: 0 none, 1 char (multiply), 2 dull ember, 3 ember, 4 hot, 5 fuse head, 6 flare core (2..6 are exact palette pixels).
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
float fg_h21(float2 p)
{
    float3 q = frac(float3(p.x, p.y, p.x) * 0.1031);
    q += dot(q, float3(q.y, q.z, q.x) + 33.33);
    return frac((q.x + q.y) * q.z);
}
float fg_bayer(float2 p)   // 4x4 ordered dither, same matrix as the mock: [[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]]
{
    float2 f = floor(p);
    float x = f.x - 4.0 * floor(f.x * 0.25), y = f.y - 4.0 * floor(f.y * 0.25);
    float a = x - 2.0 * floor(x * 0.5), b = y - 2.0 * floor(y * 0.5), c = floor(x * 0.5), d = floor(y * 0.5);
    float s2 = lerp(lerp(0.0, 2.0, a), lerp(3.0, 1.0, a), b);
    float s1 = lerp(lerp(0.0, 2.0, c), lerp(3.0, 1.0, c), d);
    return (s2 * 4.0 + s1 + 0.5) / 16.0;
}
float fg_d(float2 p) { return length(float2(p.x, p.y / max(_Squash, 0.2))); }
float3 fg_cls(float c)
{
    float3 col = _ColE.rgb;
    col = lerp(col, _ColE2.rgb, step(2.5, c));
    col = lerp(col, _ColO.rgb, step(3.5, c));
    col = lerp(col, _ColY.rgb, step(4.5, c));
    col = lerp(col, _ColW.rgb, step(5.5, c));
    return col;
}
float4 frag(ZV2F i) : SV_Target
{
    float2 w = floor(i.wpx) + float2(0.5, 0.5);
    float2 p = w - floor(_Origin.xy * _PPU + float2(0.5, 0.5));    // pixel centre relative to the snapped pivot, y up
    float sq = max(_Squash, 0.2);
    float R = max(_Radius, 8.0);
    float t = _FxTime;
    float ts = floor(t * _StepFps) / _StepFps;
    float ig = saturate(_Ignite), cool = saturate(_Cool), live = 1.0 - cool;
    float tf = t - _Delay;
    float d = fg_d(p);
    float inside = step(d, R);
    float outl = inside * saturate(step(R, fg_d(p + float2(1, 0)) - 1e-4) + step(R, fg_d(p - float2(1, 0)) - 1e-4) + step(R, fg_d(p + float2(0, 1)) - 1e-4) + step(R, fg_d(p - float2(0, 1)) - 1e-4));
    float lip2 = inside * (1.0 - outl) * saturate(step(R, fg_d(p + float2(2, 0)) - 1e-4) + step(R, fg_d(p - float2(2, 0)) - 1e-4) + step(R, fg_d(p + float2(0, 2)) - 1e-4) + step(R, fg_d(p - float2(0, 2)) - 1e-4));
    float outer = (1.0 - inside) * saturate(step(fg_d(p + float2(1, 0)), R) + step(fg_d(p - float2(1, 0)), R) + step(fg_d(p + float2(0, 1)), R) + step(fg_d(p - float2(0, 1)), R));
    float bay = fg_bayer(w);

    // ---- rim: hand-typed 128-cell strip read by arc length (whole number of repeats, so no seam)
    float P = 6.2831853 * sqrt((R * R + (R * sq) * (R * sq)) * 0.5);
    float k = max(1.0, floor(P / 128.0 + 0.5));
    float ang = atan2(p.y / sq, p.x);
    float u = ang / 6.2831853 + 0.5;
    float sidx = fmod(floor(u * k * 128.0), 128.0);
    float4 rs = tex2Dlod(_RingTex, float4((sidx + 0.5) / 128.0, 0.5, 0, 0));
    float rc = floor(rs.r * 255.0 / 60.0 + 0.01);
    float soot = floor(rs.g * 255.0 / 60.0 + 0.01);
    float sg = u * P;
    float wave = frac((sg - ts * 16.0) / 64.0);
    float lift = step(wave, 0.20) * step(0.5, rc);
    float glint = step(0.94, fg_h21(float2(sidx + _Seed * 91.0, floor(ts * 6.0)))) * step(1.5, rc);
    float crawl = step(0.5, rc) * step(rc, 1.5) * step(fmod(sg * 0.37 + ts * 2.0, 11.0), 2.2);
    float settled = rc + lift + glint + crawl;
    settled = lerp(settled, 1.0, step(rc, 0.5) * step(wave, 0.05));

    // ignite: two fuse fronts race round the rim from the seed angle
    float th0 = _Seed * 6.2831853 - 3.1415927;
    float ad = abs(fmod(ang - th0 + 3.1415927 + 12.566371, 6.2831853) - 3.1415927) / 6.2831853;
    float front = 0.5 * saturate(ig / 0.62);
    float bh = (front - ad) * P;
    float igc = settled;
    igc = lerp(igc, max(settled, 2.0), step(bh, 18.0));
    igc = lerp(igc, 3.0, step(bh, 9.0));
    igc = lerp(igc, 4.0, step(bh, 3.0));
    igc = lerp(igc, 5.0, step(bh, 1.3));
    igc = lerp(igc, 0.0, step(bh, -1e-4));
    igc = lerp(igc, settled + step(ig, 0.85), step(0.5, front));
    float igniting = step(ig, 0.9999);
    float tele = igniting * step(bh, -1e-4) * step(fmod(w.x + w.y, 2.0), 0.5) * step(0.5, rc);   // dotted telegraph rim during the warning
    float ringc = lerp(settled, igc, igniting);
    float flare = step(0.0, tf) * step(tf, 0.3);
    float flare2 = step(0.0, tf) * step(tf, 0.2);
    ringc = lerp(ringc, lerp(1.0, ringc + 1.0 + flare2, step(0.5, ringc)), flare);
    ringc = clamp(ringc, 0.0, 6.0);

    // ---- veins + scorch (hand art, scaled with the radius, point sampled)
    float sc = R / max(_ArtRadius, 1.0);
    float2 tp = floor(float2(p.x, -p.y) / sc) + float2(64.0, 40.0);
    float okT = step(0.0, tp.x) * step(tp.x, 127.0) * step(0.0, tp.y) * step(tp.y, 79.0);
    float4 art = tex2Dlod(_ArtTex, float4((tp.x + 0.5) / 128.0, 1.0 - (tp.y + 0.5) / 80.0, 0, 0)) * okT;
    float vo = art.r, vg = art.g * 255.0, lvl = floor(art.b * 255.0 / 40.0 + 0.01), va = art.a;
    float gv = saturate((ig - 0.12) / 0.85);
    float grown = step(0.5 / 255.0, vo) * step(vo, gv + 1e-4);
    float core = step(200.0, vg) * grown;
    float lip = step(50.0, vg) * step(vg, 200.0) * grown;
    float head = gv - vo;
    float vcls = core;
    vcls = lerp(vcls, 2.0, core * saturate(step(0.5, va) + step(vo, 0.18)));
    vcls = lerp(vcls, 3.0, core * step(vo, 0.10));
    float pulse = step(frac(vo * 1.6 - ts * 0.55), 0.07);
    vcls = lerp(vcls, max(vcls, 3.0), core * pulse * (1.0 - igniting));
    float vh = vcls;
    vh = lerp(vh, 3.0, step(head, 0.2));
    vh = lerp(vh, 4.0, step(head, 0.11));
    vh = lerp(vh, 5.0, step(head, 0.05));
    vcls = lerp(vcls, vh * core, igniting * core);
    vcls = lerp(vcls, max(vcls, 2.0 + flare2), core * flare);

    // ---- cooling: embers step down, char breaks into ash specks and dissolves by dither (no alpha fade)
    float drop = floor(cool * 5.0);
    ringc = lerp(ringc, max(ringc - drop, 1.0), step(1.5, ringc));
    vcls = lerp(vcls, max(vcls - drop, 1.0), step(1.5, vcls));
    float gone = step(bay, (cool - 0.45) / 0.5);
    float keep = 1.0 - gone;

    float on_r = outl * step(0.5, ringc) * keep;
    float on_v = inside * step(0.5, vcls) * keep * (1.0 - outl);
    float lipc = lerp(0.0, ringc - 1.0, step(2.5, ringc));
    float on_l = lip2 * step(1.5, lipc) * keep * (1.0 - on_v);
    float allc = on_r * ringc + (1.0 - on_r) * (on_v * vcls + (1.0 - on_v) * on_l * lipc);

    // ---- compose multiply
    float a_in = (0.35 + 0.65 * ig) * live * _Amount;
    float3 m = float3(1, 1, 1);
    m = lerp(m, 1.0 - (1.0 - _MulIn.rgb) * a_in, inside);
    float3 ms = _MulS1.rgb;
    ms = lerp(ms, _MulS2.rgb, step(1.5, lvl)); ms = lerp(ms, _MulS3.rgb, step(2.5, lvl));
    ms = lerp(ms, _MulF1.rgb, step(3.5, lvl)); ms = lerp(ms, _MulF2.rgb, step(4.5, lvl));
    m = lerp(m, 1.0 - (1.0 - ms) * a_in, inside * step(0.5, lvl) * keep);
    float band = inside * (1.0 - outl) * step(R - d, soot * 0.9 + 0.6);
    m = lerp(m, 1.0 - (1.0 - _MulBand.rgb) * a_in, band);
    m = lerp(m, _MulLip.rgb, lip * inside * keep);
    m = lerp(m, _MulChar.rgb, step(0.5, allc) * step(allc, 1.5));
    m = lerp(m, 1.0 - (1.0 - _MulChar.rgb) * 0.65, tele * outl);
    m *= lerp(float3(1, 1, 1), float3(0.80, 0.70, 0.70), lip2 * (1.0 - on_l) * step(0.5, ringc) * keep * (1.0 - on_v));

    // ember pixels: multiply 0, glow adds the exact palette colour
    float ember = step(1.5, allc);
    m = lerp(m, float3(0, 0, 0), ember);
    float3 add = fg_cls(allc) * ember;

    // warm light spill (checker) beside hot rim pixels, inside and outside
    float spill = saturate(lip2 * step(2.5, ringc) * (1.0 - ember) + outer * step(2.5, ringc)) * step(fmod(w.x + w.y, 2.0), 0.5);
    add += _ColE.rgb * _SpillGain * spill * live;

    // ash specks while cooling
    float ash = step(0.35, cool) * step(bay, 0.18) * inside * saturate(step(0.5, vcls) + outl * step(0.5, rc)) * keep * step(allc, 1.5);
    m = lerp(m, float3(0.35, 0.35, 0.35), ash);
    add = lerp(add, _ColAsh.rgb * 0.55, ash);

    // ---- rising embers: 7 slots spawned on the rim, hand-drawn 4-frame sprite
    float2 fp = floor(p);
    [unroll] for (int sl = 0; sl < 7; sl++)
    {
        float fsl = (float)sl;
        float per = 1.2 + 0.15 * fsl;
        float tt = t + fsl * 0.37;
        float cyc = floor(tt / per);
        float age = frac(tt / per);
        float hsh = frac(sin(cyc * 12.9898 + fsl * 78.233 + _Seed * 37.7) * 43758.5453);
        float allow = saturate(step(0.25, hsh) + step(0.0, tf) * step(tf, 0.4)) * step(0.35, ig) * step(cool, 0.7) * step(age, 0.9);
        float a = hsh * 6.2831853;
        float2 ep = float2(R * cos(a), R * sq * sin(a));
        float rise = floor(age * 12.0);
        float wob = floor(sin(age * 7.0 + fsl) + 0.5);
        float2 e0 = floor(ep + 0.5) + float2(wob, rise);
        float fi = min(3.0, floor(age * 4.0));
        float topc = 5.0 - fi;                               // frames: [5,4] [4,2] [3,0] [2,0]
        float botc = lerp(lerp(4.0, 2.0, step(0.5, fi)), 0.0, step(1.5, fi));
        float isTop = step(abs(fp.x - e0.x), 0.1) * step(abs(fp.y - e0.y), 0.1);
        float isBot = step(abs(fp.x - e0.x), 0.1) * step(abs(fp.y - (e0.y - 1.0)), 0.1) * step(1.5, botc);
        float hit = saturate(isTop + isBot) * allow;
        float c = lerp(botc, topc, isTop);
        m = lerp(m, float3(0, 0, 0), hit);
        add = lerp(add, fg_cls(c), hit);
    }
    float3 baseRGB = m;
    float3 glowRGB = add * _GlowGain;
    return float4(lerp(baseRGB, glowRGB, _Layer), 1.0);
}
#endif
