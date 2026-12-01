// HF-4 v6 SUNDERING (MoneyMaker, 1 Dec 2026; wired t1960, VH OK 1 Dec). Never run in Unity (licence expired): offline FXC + mock-up only.
// Opt-in per material: _SunderV6 1 (XTFX5_SunderZone(+_Glow) on the Flip shader, XTFX5_SunderTell2(+_Glow)). Properties are v6-only (_V6*);
// the kit's v5 _DarkFire / _Fire* / v4 _FloorBlend code was NOT brought into the game (ramp/shade/pulse/crack strength renamed to _V6*).
// Game wiring (t1960): only XingtianFX5_Flip.hlsl includes this (ZFX_Frag: _SunderV6 > 0.5 -> zs6Frag(p, _FxTime)). The hook draws
// XTFX5_SunderTell2(+_Glow) during the delay with _FxTime = z.t - z.delay < 0 (tell) and XTFX5_SunderZone(+_Glow) after it (t >= 0).
// The Totem shader is NOT touched (the kit's mode-13 Totem route was not taken: same zs6Frag maths, no growth of the FXC-sensitive Totem PS).
// Analytic ellipse at the LIVE radius (_Radius px, _GroundSq squash): nothing is sized from a texture except HA's v1b cracks (scaled by
// _Radius / _RefR like the v5 zone), so any radius works.
//   BASE pass (_Layer 0, blend 5/10, alpha cutout): opaque pixel-art fire = the game's firewall ramp (_V6Col0 3e2731 > _V6Col1 68386c >
//     _V6Col2 be4a2f > _V6Col3 f77622 > _V6Hot feae34 > _V6Core fee761): a 1 px rim line with crawling hot spots and gaps, short
//     dark-fire tongues (hot root, violet-black tips), rising embers, burning rune glyphs, the land collapse ring, the fault heart.
//   TWIN pass (_Layer 1, XTFX5_*_Glow material, blend 2/3 = 2x MULTIPLY, NOT additive): re-lights the floor (rule G0): a dark scorch band
//     under the rim, a drifting smoke tint inside, carved runes, HA v1b cracks. It returns nothing where the base pass drew a pixel, so the
//     draw order does not matter. _GlowCap / _GlowGain are not used by this path (nothing is additive).
// Hand-made parts: the 4 rune glyphs (5x5) below, the ramp order, the band profile steps. HA's v1b crack map + dissolve order are used as is.
#ifndef ZS6_SUNDER_V6
#define ZS6_SUNDER_V6
ZCONST float ZS6_TAU = 6.2831853;
float zs6hash(float2 q) { q = frac(q * float2(0.1031, 0.1030)); q = q + dot(q, q.yx + float2(33.33, 33.33)); return frac((q.x + q.y) * q.x); }
float zs6h1(float x) { return zs6hash(float2(x, x * 0.37 + 11.0)); }
float zs6n1(float x) { float i = floor(x); float f = x - i; f = f * f * (3.0 - 2.0 * f); return lerp(zs6h1(i), zs6h1(i + 1.0), f); }
float zs6n2(float2 x)
{
    float2 i = floor(x); float2 f = x - i; f = f * f * (float2(3.0, 3.0) - 2.0 * f);
    float a = zs6hash(i), b = zs6hash(i + float2(1.0, 0.0)), c = zs6hash(i + float2(0.0, 1.0)), d = zs6hash(i + float2(1.0, 1.0));
    return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
}
float zs6q4(float x) { return floor(clamp(x, 0.0, 1.0) * 4.0 + 0.001) * 0.25; }     // 4 even steps (rule G4)
// hand-made 5x5 glyphs, one 5-bit row each (top row first, bit 4 = left): broken shield, rune "fork", cracked chevron, "othala"
float zs6row(float g, float y)
{
    if (g < 0.5) return (y < 0.5) ? 14.0 : (y < 1.5) ? 27.0 : (y < 2.5) ? 26.0 : (y < 3.5) ? 12.0 : 4.0;
    if (g < 1.5) return (y < 0.5) ? 21.0 : (y < 1.5) ? 14.0 : 4.0;
    if (g < 2.5) return (y < 0.5) ? 4.0 : (y < 1.5) ? 10.0 : (y < 2.5) ? 17.0 : (y < 3.5) ? 4.0 : 10.0;
    return (y < 0.5) ? 4.0 : (y < 1.5) ? 10.0 : (y < 2.5) ? 4.0 : (y < 3.5) ? 10.0 : 17.0;
}
float zs6bit(float g, float x, float y)
{
    if (x < -0.5 || x > 4.5 || y < -0.5 || y > 4.5) return 0.0;
    float v = zs6row(g, y); float k = floor(v / exp2(4.0 - x)); return k - 2.0 * floor(k * 0.5);
}
float3 zs6ramp(float l)
{
    if (l > 4.5) return _V6Core.rgb;
    if (l > 3.5) return _V6Hot.rgb;
    if (l > 2.5) return _V6Col3.rgb;
    if (l > 1.5) return _V6Col2.rgb;
    if (l > 0.5) return _V6Col1.rgb;
    return _V6Col0.rgb;
}
// ellipse helpers: s = a point in px (y up) -> (signed px distance to the rim, angle 0..1, normalised radius)
float4 zs6ell(float2 s, float R, float sq)     // (px to the rim along the radius, + outside; angle 0..1; normalised radius; px per unit radius)
{
    float2 q = float2(s.x, s.y / sq); float rr = length(q); float2 dir = q / max(rr, 0.001);
    float lr = length(float2(dir.x * R, dir.y * R * sq));
    return float4((rr / R - 1.0) * lr, frac(atan2(q.y, q.x) / ZS6_TAU + 1.0), rr / R, lr);
}
float zs6heat(float a, float t)
{
    float sp = _V6Pulse.y;
    float h1 = zs6n1(a * 19.0 - t * sp * 19.0 + _Seed * 7.0);
    float h2 = zs6n1(a * 7.0 + t * sp * 0.63 * 7.0 + 3.1 + _Seed * 3.0);
    float br = 0.5 - 0.5 * cos(t * ZS6_TAU / max(_V6Pulse.x, 0.1));
    return clamp(0.58 * h1 + 0.48 * h2 + 0.16 * (br - 0.5) - 0.03, 0.0, 1.0);
}
// tell spark fronts: x = 1 if this rim angle is already lit, y = px behind the head (large when done)
float2 zs6front(float a, float u, float circ)
{
    float pr = clamp(u / 0.55, 0.0, 1.0) * 0.5;
    float da = abs(frac(a - _V6Start + 0.5) - 0.5);
    if (da > pr) return float2(0.0, 0.0);
    return float2(1.0, (pr >= 0.4999) ? 999.0 : (pr - da) * circ);
}
float4 zs6Frag(float2 p, float tIn)
{
    float fps = max(_StepFps, 1.0);
    float t = floor(tIn * fps + 0.001) / fps;
    float D = max(_V6Delay, 0.05);
    float R = max(_Radius, 4.0); float sq = max(_GroundSq, 0.05);
    float4 el = zs6ell(p, R, sq); float d = el.x; float a01 = el.y; float e = el.z; float lrr = el.w;
    float circ = ZS6_TAU * R * (1.0 + sq) * 0.5;
    float fade = clamp(_Fade, 0.0, 1.0); float fk = 1.0 - floor(fade * 4.0 + 0.001) * 0.25;
    bool tell = t < 0.0;
    if (tell && t < -D - 0.001) return float4(0.0, 0.0, 0.0, 0.0);
    float u = tell ? clamp((t + D) / D, 0.0, 1.0) : 1.0;
    float swell = tell ? zs6q4((u - 0.55) / 0.45) : 1.0;
    float2 cpx = floor(p);
    float ph = zs6hash(cpx + float2(_Seed * 31.0, 5.0));                       // per-pixel dissolve key (fade breaks the fire into embers)
    // ---------------- BASE: opaque fire pixels ----------------
    float lvl = -1.0;
    // 1. rim line
    if (d >= -1.0 && d < 1.0 && fade < 0.999)
    {
        float heat = zs6heat(a01, t);
        float2 fr = tell ? zs6front(a01, u, circ) : float2(1.0, 999.0);
        if (fr.x > 0.5)
        {
            float l = (heat > 0.84) ? 5.0 : (heat > 0.66) ? 4.0 : (heat > 0.42) ? 3.0 : 2.0;
            if (tell) l = 3.0 + ((swell > 0.49) ? 1.0 : 0.0) + ((heat > 0.78) ? 1.0 : 0.0) - ((heat < 0.32 && swell < 0.49) ? 1.0 : 0.0);
            if (heat < 0.2 && !(tell && fr.y < 12.0)) l = -1.0;                  // gaps: the rim is arcs, never a closed decal line
            if (tell && fr.y < 2.5) l = 5.0; else if (tell && fr.y < 10.0) l = max(l, 4.0);
            if (!tell && t < 0.12) l = 5.0; else if (!tell && t < 0.25) l = max(l, 4.0);
            if (d >= 0.0) l = (l >= 4.0 && (heat > 0.7 || t < 0.25)) ? l - 2.0 : -1.0;   // outer fringe only on hot spots
            if (ph < fade * 1.2) l = -1.0;
            if (l >= 0.0) lvl = min(l, 5.0);
        }
    }
    // 2. land collapse ring (rim -> centre in 0.28 s) and HA's land glow on the fault
    if (!tell && t < 0.28 && lvl < 0.0)
    {
        float ef = 1.0 - t / 0.28;
        if (abs((e - ef) * lrr) < 0.75 && ph > 0.3) lvl = (t < 0.09) ? 5.0 : (t < 0.18) ? 4.0 : 3.0;
    }
    // 3. rune glyphs (burning)
    float runeBit = 0.0; float runeL = -1.0;
    if (_V6Runes.x > 0.5 && e > 0.62 && e < 0.98)
    {
        float N = clamp(floor(R / 6.0 + 0.5), 6.0, 14.0);
        float rot = t * _V6Runes.y;
        float ar = frac(a01 - rot + 1.0);
        float kc = floor(ar * N + 0.5); kc = kc - N * floor(kc / N);
        float th = (kc / N + rot) * ZS6_TAU;
        float2 c0 = floor(float2(cos(th) * R * _V6Runes.z, sin(th) * R * _V6Runes.z * sq));
        float2 lc = cpx - c0;
        runeBit = zs6bit(kc - 4.0 * floor(kc * 0.25), lc.x + 2.0, 2.0 - lc.y);
        if (runeBit > 0.5)
        {
            float ak = frac(kc / N + rot);
            if (tell)
            {
                float2 fr = zs6front(ak, u, circ);
                if (fr.x > 0.5) { float tp = (fr.y > 998.0) ? 9.0 : fr.y / max(0.5 * circ / (0.55 * D), 1.0); runeL = max(5.0 - floor(tp / 0.1), 1.0); }
                else runeBit = 0.0;                                                      // not carved until the spark passes
            }
            else
            {
                float br = zs6n1(t * 0.9 + kc * 1.73 + _Seed);
                runeL = (t < 0.15) ? 4.0 : (br > 0.86) ? 3.0 : (br > 0.76) ? 2.0 : -1.0;
                if (fade > 0.49) runeL = -1.0;
            }
        }
    }
    if (lvl < 0.0 && runeL >= 1.5) lvl = runeL;
    // 4. embers rising off the rim (1 px, hot to violet)
    if (lvl < 0.0 && (!tell || u > 0.15))
    {
        float n = floor(_V6Pulse.z * (tell ? u : 1.0) * fk + 0.5);
        for (int i = 0; i < 14; i++)
        {
            float fi = float(i);
            if (fi > n - 0.5) break;
            float P = 0.8 + 0.6 * zs6h1(fi * 3.7 + 1.0);
            float tt = t + zs6h1(fi * 5.1 + 2.0) * P;
            float cyc = floor(tt / P); float lf = tt / P - cyc;
            float a = zs6hash(float2(fi * 1.31 + 0.7, cyc * 0.917 + _Seed));
            if (tell && zs6front(a, u, circ).x < 0.5) continue;
            float th = a * ZS6_TAU;
            float2 s0 = float2(cos(th) * R, sin(th) * R * sq);
            float2 pe = floor(s0 + float2(floor(sin(lf * 5.0 + fi) * 1.5 + 0.5), lf * _V6Pulse.w));
            if (abs(pe.x - cpx.x) < 0.5 && abs(pe.y - cpx.y) < 0.5) { lvl = (lf < 0.2) ? 4.0 : (lf < 0.45) ? 3.0 : (lf < 0.7) ? 2.0 : 1.0; break; }
        }
    }
    // 5. dark-fire tongues: rise straight up off the rim line (hot root, violet / wine-black tips), flicker at the step rate
    if (lvl < 0.0 && fade < 0.74 && (!tell || u > 0.5))
    {
        float maxH = tell ? 1.0 + 4.0 * swell : ((t < 0.12) ? 9.0 : (t < 0.3) ? 8.0 : 6.0 + 1.0 * zs6n1(t * 0.8));
        maxH = floor(maxH * fk + 0.5);
        for (int h = 1; h < 10; h++)
        {
            float fh = float(h);
            if (fh > maxH + 0.5) break;
            float sw = (fh > 2.5) ? floor(sin(fh * 0.8 + t * 9.0 + floor(p.x * 0.25) * 1.7) * 0.9 + 0.5) : 0.0;   // tips sway 1 px
            float4 es = zs6ell(p - float2(sw, fh), R, sq);
            if (es.x < -1.0 || es.x >= 0.0) continue;
            if (tell && zs6front(es.y, u, circ).x < 0.5) continue;
            float pos = es.y * circ / 4.0; float id = floor(pos); float cf = pos - id;
            float fl = zs6hash(float2(id, floor(t * 12.0 + zs6h1(id) * 12.0)));
            float hs = zs6heat(es.y, t);
            float TH = (fl > 0.45 && hs > 0.3) ? floor(maxH * (fl - 0.25) / 0.75 * (0.45 + 0.75 * hs) + 0.5) : 0.0;
            if (fh > TH) continue;
            float uu = fh / max(TH, 1.0);
            if (abs(cf - 0.5) > 0.5 - 0.36 * uu) continue;                           // taper: 4 px root, 1 px tip
            lvl = (uu <= 0.25) ? ((hs > 0.6) ? 4.0 : 3.0) : (uu <= 0.5) ? 3.0 : (uu <= 0.72) ? 2.0 : (uu <= 0.9) ? 1.0 : 0.0;
            break;
        }
    }
    // 6. fault heart smoulder + HA land glow (HA v1b data: G = dissolve order, A = weight, R = land glow on cells 0-1)
    float tc = t - 0.18;
    float cell = -1.0; float4 dat = float4(0.0, 0.0, 0.0, 0.0); float4 col = float4(0.5, 0.5, 0.5, 0.0); bool art = false;
    if (!tell && tc >= 0.0)
    {
        float durA = _V6Crack.x / max(_V6Crack.y, 0.01);                                  // HA v1b: 4 land cells at 15 fps, then 4 idle cells at 4 fps
        float kB = floor((tc - durA) * _V6Crack.w + 0.001);
        cell = (tc < durA) ? min(floor(tc * _V6Crack.y + 0.001), _V6Crack.x - 1.0) : _V6Crack.x + kB - _V6Crack.z * floor(kB / max(_V6Crack.z, 1.0));
        float s = (_RefR > 0.5) ? clamp(R / _RefR, 0.3, 4.0) : 1.0;
        float sy = s * ((_ArtSq > 0.01) ? (sq / _ArtSq) : 1.0);
        float2 c = float2(floor(p.x / s) + _Pivot.x, _Pivot.y - 1.0 - floor(p.y / sy));
        if (c.x >= 0.0 && c.y >= 0.0 && c.x <= _Atlas.z - 0.5 && c.y <= _Atlas.w - 0.5)
        {
            float cc = cell - _Cols * floor(cell / _Cols); float rw = floor(cell / _Cols);
            float2 tx = float2(cc * _Atlas.z + c.x + 0.5, rw * _Atlas.w + c.y + 0.5);
            float2 uv = float2(tx.x / _Atlas.x, 1.0 - tx.y / _Atlas.y);
            dat = ZTEX(_DataTex, uv); col = ZTEX(_FlipTex, uv);
            art = dat.a > 0.5;
            float rev = clamp(tc / 0.2, 0.0, 1.0) * 1.15;                               // cracks snap open from the fault outward
            if (art && dat.g < 1.0 - rev) art = false;
            if (art && fade > 0.001 && dat.g < fade * 1.25 - 0.12) art = false;
        }
        if (lvl < 0.0 && art)
        {
            if (cell < 1.5 && dat.r > 0.25) lvl = (dat.r > 0.6) ? 4.0 : 3.0;
            else if (dat.g > 0.74 && dat.a > 0.86 && e < 0.18 && fade < 0.5)
            {
                float sm = zs6hash(float2(cpx.x * 0.31 + floor(t * 6.0), cpx.y));
                if (sm > 0.6) lvl = (sm > 0.9) ? 3.0 : 2.0;
            }
        }
    }
    if (_Layer < 0.5)
    {
        if (lvl < 0.0) return float4(0.0, 0.0, 0.0, 0.0);
        return float4(zs6ramp(lvl), 1.0);
    }
    // ---------------- TWIN: 2x multiply (re-light the floor) ----------------
    if (lvl >= 0.0) return float4(0.0, 0.0, 0.0, 0.0);                                 // the base pass owns this pixel
    float3 S = _V6Shade.rgb;
    float j = floor((zs6n1(a01 * 19.0 + t * 0.4 + _Seed) - 0.5) * 3.0 + 0.5);          // +-1 px wobble: the edge breathes
    float dd = d + j;
    float wb = 0.0;
    if (dd >= -3.0 && dd < 0.0) wb = 1.0; else if (dd >= -5.0 && dd < -3.0) wb = 0.62; else if (dd >= -8.0 && dd < -5.0) wb = 0.3;
    else if (dd >= 0.0 && dd < 2.0) wb = 0.55; else if (dd >= 2.0 && dd < 3.0) wb = 0.22;
    float wi = 0.0;
    if (e < 1.0)
    {
        float n = zs6n2(float2(p.x, p.y / sq) * 0.075 + float2(t * 0.13, -t * 0.05) + float2(_Seed * 5.0, 0.0));
        wi = _V6Tint * (0.45 + 0.55 * floor(n * 3.0) * 0.5);
    }
    if (tell)
    {
        float2 fr = zs6front(a01, u, circ);
        wb = wb * fr.x * zs6q4(u * 1.6);
        wi = wi * zs6q4((u - 0.55) / 0.45) * 0.6;
    }
    else if (t < 0.28) { if (e < 1.0 - t / 0.28) wi = wi * 0.6; }
    wb = wb * _V6Band * fk; wi = wi * fk;
    float3 m = lerp(float3(1.0, 1.0, 1.0), S, clamp(wb, 0.0, 1.0)) * lerp(float3(1.0, 1.0, 1.0), S, clamp(wi, 0.0, 1.0));
    if (!tell && t < 0.21 && e < 1.0 && e > 1.0 - t / 0.28)                          // land wash: the floor behind the collapse ring flashes ember-lit
    {                                                                                   // (2x multiply lift, x1.9 max: lit floor, not paint; 3 steps, 0.2 s)
        float k = (t < 0.07) ? 1.0 : (t < 0.14) ? 0.55 : 0.25;
        m = m * lerp(float3(1.0, 1.0, 1.0), float3(1.9, 1.4, 1.0), k);
    }
    if (runeBit > 0.5) m = m * lerp(float3(1.0, 1.0, 1.0), S, 0.55 * fk);
    if (art) m = m * (float3(1.0, 1.0, 1.0) + (col.rgb * 2.0 - float3(1.0, 1.0, 1.0)) * _V6FloorK);
    m = max(m, float3(0.22, 0.22, 0.22));
    if (abs(m.x - 1.0) + abs(m.y - 1.0) + abs(m.z - 1.0) < 0.006) return float4(0.0, 0.0, 0.0, 0.0);
    return float4(0.5 * m, 1.0);
}
#endif
