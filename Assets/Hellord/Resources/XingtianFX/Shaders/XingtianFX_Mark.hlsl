// Xingtian marks and shocks. No yellow star glints, no round glow blobs at the feet. Portable HLSL (also GLSL).
//  _Mode 0 headsman glyph + bank pips, 1 Armour Broken brass pip, 2 stun pip, 3 stagger pip,
//        4 dance stack pips, 5 aftershock / blood wave, 6 roar shock (belly-centred, expanding, jagged).
//  Live sizes: _Radius, _Bank, _Stacks, _Head, _Progress.

float xtk_tq() { return floor(_FxTime * _StepFps + 0.0001) / _StepFps; }
float4 xtk_blood(float i) { return float4(zramp(_RampTex, 4.0, i), 1.0); }
float4 xtk_brass(float i) { return float4(zramp(_RampTex, 5.0, i), 1.0); }
float4 xtk_earth(float i) { return float4(zramp(_RampTex, 3.0, i), 1.0); }
float xtk_r(float i, float k) { return zhash(float2(i * 7.31 + k * 3.17 + 1.3, _Seed * 97.0 + k * 13.7)); }
float xtk_cap(float2 a, float2 b, float2 p)
{
    float2 ab = b - a; float h = zsat(dot(p - a, ab) / max(0.001, dot(ab, ab)));
    return length(p - a - ab * h);
}

// chopping-axe glyph ~18x24, haft down, bit to +x (matches the spectral weapon). 0 ink, 1 dark, 2 mid, 3 pale.
float xtk_glyph(float2 q)
{
    float res = -1.0;
    if (abs(q.x) < 2.4 && q.y > -12.0 && q.y < 6.5)
        res = abs(q.x) > 1.3 ? 0.0 : (q.x < 0.0 ? 1.0 : 2.0);
    if (length(q - float2(0.0, -12.2)) < 2.6) res = length(q - float2(0.0, -12.2)) < 1.4 ? 2.0 : 0.0;
    float2 t = q - float2(0.0, 6.0);
    bool inB = t.x > -4.5 && t.x < 14.0 && t.y > -6.5 && t.y < 6.5 && t.x * 0.42 + abs(t.y) < 8.5;
    bool inI = t.x > -2.4 && t.x < 12.0 && t.y > -4.5 && t.y < 4.5 && t.x * 0.42 + abs(t.y) < 6.5;
    if (inB) res = 0.0;
    if (inI) res = (t.y > 1.3 || t.x > 7.5) ? 3.0 : 2.0;
    return res;
}

// cracked brass plate, ~13x13 so it reads at 16 PPU
float xtk_plate(float2 q)
{
    float res = -1.0;
    float ax = abs(q.x), ay = abs(q.y);
    if (ax < 8.0 && ay < 8.0 && ax + ay < 13.2)
    {
        res = 0.0;
        if (ax < 6.4 && ay < 6.4 && ax + ay < 10.6)
        {
            res = 22.0;
            if (abs(q.y - 0.4 * q.x) < 1.0 && ax < 5.8) res = 0.0;
            if (abs(q.x + 0.4) < 0.8 && q.y > 0.0) res = 0.0;
            if (length(q) < 1.6) res = 23.0;
        }
    }
    return res;
}

// stun: 3 short blood ticks in a loose spiral (not a yellow star), plus a small ink nucleus
float xtk_stun(float2 q, float tq)
{
    float res = -1.0;
    float spin = floor(tq * 8.0) * 0.4;
    if (length(q) < 1.8) res = 0.0;
    for (int i = 0; i < 3; i++)
    {
        float a = spin + float(i) * 2.094;
        float2 d = float2(cos(a), sin(a));
        float h = zsat(dot(q, d) / 7.5);
        float2 pr = d * (2.2 + 5.0 * h);
        if (length(q - pr) < (h < 0.12 || h > 0.88 ? 0.8 : 1.35) && h > 0.0 && h < 1.0)
            res = h > 0.55 ? 3.0 : 2.0;
        if (length(q - pr) < 2.0 && length(q - pr) > 1.3 && h > 0.05 && h < 0.95 && res < 0.0) res = 0.0;
    }
    return res;
}

// stagger: a short horizontal blood dash + two drips
float xtk_stag(float2 q)
{
    float res = -1.0;
    if (abs(q.y) < 1.3 && abs(q.x) < 6.5) res = abs(q.y) > 0.6 || abs(q.x) > 5.2 ? 0.0 : 2.0;
    if (abs(q.x - 2.0) < 0.6 && q.y < 0.0 && q.y > -3.5) res = 2.0;
    if (abs(q.x + 2.0) < 0.6 && q.y < 0.0 && q.y > -2.5) res = 0.0;
    return res;
}

// Shaped shockwave of material (roar / wave): a thick irregular front of dust and blood,
// gapped so it is never a hoop, never a disc, and never a sunburst of sticks.
float xtk_shock(float2 p, float Rnow, float thick)
{
    float res = -1.0;
    float r = length(float2(p.x, p.y * 1.12));
    float a = atan2(p.y, p.x);
    float n = zN(_NoiseTex, float2(a * 1.35 + _Seed * 4.0, _Seed)).r;
    float n2 = zN(_NoiseTex, float2(a * 2.6 + _Seed, r * 0.04)).g;
    // spatial noise in world px (p.y already unsquashed at the call site; multiply back by _GroundSq)
    float2 pN = float2(p.x, p.y * max(_GroundSq, 0.2));
    float n3 = zN(_NoiseTex, pN / 6.5 + float2(_Seed * 2.0, 1.0)).r;
    float rr = max(8.0, Rnow) + (n - 0.5) * 12.0 + (n2 - 0.5) * 6.0;
    float d = r - rr;                                               // 0 at the front, negative behind
    // tight gaps — a coherent shock front, still not a hoop
    if (n2 > 0.78) {
        // leave a hole, except a few dust motes
    } else {
        float hw = max(7.0, thick) * (0.90 + 0.30 * n);
        if (d > -hw && d < 2.0)
        {
            // ink lips
            if (d > 0.6 || d < -hw + 1.3) res = 0.0;
            else
            {
                // dark backing + mid blood + a wet highlight, textured
                res = 11.0;
                if (n3 > 0.38) res = 12.0;
                if (n3 > 0.68 && d > -hw * 0.45) res = 13.0;
                if (n3 < 0.16) res = 2.0;                           // earth/dust mixed into the front
            }
        }
    }
    // short thick cracks just BEHIND the front (not from the origin)
    for (int i = 0; i < 5; i++)
    {
        float fi = float(i);
        if (xtk_r(fi, 1.0) > 0.72) continue;
        float a0 = fi * 1.256 + (xtk_r(fi, 2.0) - 0.5) * 0.7 + _Seed * 2.2;
        float2 dir = float2(cos(a0), sin(a0) * 0.88);
        float r1 = rr - 3.0 - 8.0 * xtk_r(fi, 3.0);
        float r0 = r1 - (6.0 + 7.0 * xtk_r(fi, 4.0));
        if (r0 < 6.0) continue;
        float dcr = xtk_cap(dir * r0, dir * r1, p);
        if (dcr < 1.7)
        {
            res = 0.0;
            if (dcr < 0.8) res = 11.0;
        }
    }
    // restrained debris just outside the front (2-3 px chunks, few)
    for (int j = 0; j < 6; j++)
    {
        float fj = float(j);
        if (xtk_r(fj, 8.0) > 0.62) continue;
        float a1 = 6.283 * xtk_r(fj, 9.0);
        float rd = rr + 3.0 + 6.0 * xtk_r(fj, 10.0);
        float2 C = float2(cos(a1), sin(a1) * 0.88) * rd;
        float2 q = p - floor(C);
        if (abs(q.x) < 1.6 && abs(q.y) < 1.6)
            res = (abs(q.x) + abs(q.y) < 1.6) ? 2.0 : 0.0;
    }
    return res;
}

float4 ZFX_Frag(float2 p, float2 w)
{
    float4 c = zk_none();
    float glow = _Layer > 0.5 ? 1.0 : 0.0;
    float tq = xtk_tq();
    float gf = 0.0;
    float col = -1.0;          // 0-3 blood as 0-3, 10+ blood ramp, 20+ brass
    float pal = 4.0;
    bool gone = _Fade > 0.001 && zbayer(w) + 0.5 < _Fade;
    float2 feet = floor(p) + float2(0.5, 0.5);

    if (_Mode < 0.5)
    {
        // headsman glyph hovers WELL above the head so floating damage numbers (which spawn at head height
        // and rise) do not cover it. ~1.5x crisper silhouette. Hook rect must be tall enough (see HOOKS).
        float bob = zmod(floor((tq + _Seed) * 2.4), 2.0) < 0.5 ? 0.0 : 1.0;
        float2 E = float2(0.0, floor(_Head + 22.0) + bob);
        float2 q = (floor(p) - E) / 1.5;
        float gl = xtk_glyph(q);
        if (gl > -0.5) col = gl;
        else
        {
            float o = 0.0;
            for (int yy = -1; yy < 2; yy++)
                for (int xx = -1; xx < 2; xx++)
                    if (xtk_glyph(q + float2(float(xx), float(yy))) > -0.5) o = 1.0;
            if (o > 0.5) col = 0.0;
        }
        if (gl > 2.5) gf = max(gf, 0.55);
        else if (gl > 1.5) gf = max(gf, 0.3);
        // bank pips: 10 teeth in a horseshoe under the glyph, filled by _Bank (not a ring)
        float nPip = 10.0;
        for (int i = 0; i < 10; i++)
        {
            float fi = float(i);
            float a = 3.85 - fi * (2.3 / 9.0);
            float2 pp = E + float2(cos(a), sin(a) * 0.9) * 24.0 + float2(0.0, -3.0);
            float2 d = floor(p) - floor(pp);
            bool on = fi + 0.5 < _Bank * nPip;
            if (abs(d.x) < 2.1 && abs(d.y) < 2.1)
            {
                if (on) { col = abs(d.x) + abs(d.y) < 1.6 ? 13.0 : 0.0; pal = 4.0; gf = max(gf, 0.45); }
                else if (abs(d.x) + abs(d.y) < 2.1) { if (col < 0.0) col = 0.0; }
            }
        }
        if (tq < 0.14 && length(q) < 14.0) gf = max(gf, 0.8);
    }
    else if (_Mode < 1.5)
    {
        float2 E = float2(0.0, floor(_Head + 8.0));
        float pl = xtk_plate(floor(p) - E);
        col = pl;
        pal = pl > 19.5 ? 5.0 : 4.0;
        if (pl > 21.5) gf = max(gf, 0.4);
        if (tq < 0.2 && length(floor(p) - E) < 8.0) gf = max(gf, 0.7);
    }
    else if (_Mode < 2.5)
    {
        float2 E = float2(0.0, floor(_Head + 8.0));
        col = xtk_stun(floor(p) - E, tq);
        pal = 4.0;
        if (col > 2.5) gf = max(gf, 0.4);
    }
    else if (_Mode < 3.5)
    {
        float2 E = float2(0.0, floor(_Head + 7.0));
        col = xtk_stag(floor(p) - E);
        pal = 4.0;
        if (col > 1.5) gf = max(gf, 0.3);
        if (col == 0.0) pal = 4.0;
        // remap 0-3 already blood indices
        if (col > 0.5 && col < 9.0) col = col + 10.0;
        if (col == 0.0) { } // ink
    }
    else if (_Mode < 4.5)
    {
        // dance pips in a short row over the head, up to 10
        float n = clamp(floor(_Stacks + 0.5), 0.0, 10.0);
        float2 E = float2(0.0, floor(_Head + 6.0));
        for (int i = 0; i < 10; i++)
        {
            float fi = float(i);
            if (fi < n)
            {
                float2 pp = E + float2((fi - (n - 1.0) * 0.5) * 3.0, zmod(fi, 2.0));
                float2 d = floor(p) - floor(pp);
                if (abs(d.x) < 2.1 && abs(d.y) < 2.1)
                {
                    col = abs(d.x) + abs(d.y) < 1.6 ? 13.0 : 0.0; pal = 4.0;
                    if (n > 4.5) gf = max(gf, 0.4);
                }
            }
        }
    }
    else if (_Mode < 5.5)
    {
        float Rnow = max(6.0, _Radius) * zsat(_Progress);
        float s = xtk_shock(float2(p.x, p.y / max(_GroundSq, 0.2)), Rnow, 6.0);
        col = s; pal = (s > 0.5 && s < 9.5) ? 3.0 : 4.0;
        if (s > 12.5) gf = max(gf, 0.7);
        else if (s > 11.5) gf = max(gf, 0.45);
    }
    else
    {
        // roar, thicker, from the belly (origin is the hero, belly is ~12 px up)
        float2 q = p - float2(0.0, 12.0); q.y = q.y / max(_GroundSq, 0.2);
        float Rnow = max(8.0, _Radius) * zsat(_Progress);
        float s = xtk_shock(q, Rnow, 8.5);
        col = s; pal = (s > 0.5 && s < 9.5) ? 3.0 : 4.0;
        if (s > 12.5) gf = max(gf, 0.45);
        else if (s > 11.5) gf = max(gf, 0.25);
        // knockback dust, restrained, outside the shock
        if (_Progress > 0.35 && _Progress < 0.85)
        {
            for (int j = 0; j < 8; j++)
            {
                float fj = float(j);
                float aa = 6.283 * xtk_r(fj, 2.0);
                float rr = Rnow + 4.0 + 6.0 * xtk_r(fj, 3.0);
                float2 pm = float2(cos(aa), sin(aa) * 0.85) * rr + float2(0.0, 12.0);
                float2 d = p - floor(pm);
                if (abs(d.x) < 0.6 && abs(d.y) < 0.6) { col = 2.0; pal = 3.0; }
            }
        }
    }

    // remap bare 0-3 (from glyph/stun) into blood 10+ except 0 = ink
    if (col > 0.5 && col < 9.5 && pal > 3.5) { col = col + 10.0; pal = 4.0; }

    if (gone) { col = -1.0; gf = 0.0; }

    if (glow > 0.5)
    {
        float g = min(gf, _GlowCap);
        if (col < 0.5) g = 0.0;
        float style = pal > 4.5 ? 1.0 : 0.0;
        if (g > 0.04) c = zk_glow(_RampTex, g, w, _GlowGain, style);
        c = float4(c.rgb * _Intensity, c.a);
    }
    else
    {
        if (col > 19.5) c = xtk_brass(col - 20.0);
        else if (col > 9.5) c = xtk_blood(col - 10.0);
        else if (col > -0.5) c = xtk_earth(col);           // ink 0, or earth
        if (col > -0.5 && col < 0.5) c = xtk_blood(0.0);  // ink is 181425 in every ramp; use blood row
        c = float4(c.rgb * _Intensity, c.a);
        if (c.a > 0.5 && _Intensity < 0.999 && zbayer(w) > _Intensity - 0.5) c = zk_none();
    }
    return c;
}
