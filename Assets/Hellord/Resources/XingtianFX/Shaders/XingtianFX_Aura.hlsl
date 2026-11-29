// Xingtian hero / screen auras. No room-hiding flash, no foot blobs, no yellow glints. Portable HLSL (also GLSL).
//  _Mode 0 fury edge + press flash, 1 fight-on pale outline, 2 dance afterimage, 3 hop arc,
//        4 absorb spark, 5 screen-edge vignette, 6 payout drip.
//  Live sizes: _Length (hop), _Reach (afterimage), _Bank / _Progress (payout), _Angle, _Size.

float xta_tq() { return floor(_FxTime * _StepFps + 0.0001) / _StepFps; }
float4 xta_blood(float i) { return float4(zramp(_RampTex, 4.0, i), 1.0); }
float4 xta_pale(float i)  { return float4(zramp(_RampTex, 2.0, i), 1.0); }  // pale glow ramp as solid too
float4 xta_earth(float i) { return float4(zramp(_RampTex, 3.0, i), 1.0); }
float xta_r(float i, float k) { return zhash(float2(i * 7.31 + k * 3.17 + 1.3, _Seed * 97.0 + k * 13.7)); }
float xta_cap(float2 a, float2 b, float2 p)
{
    float2 ab = b - a; float h = zsat(dot(p - a, ab) / max(0.001, dot(ab, ab)));
    return length(p - a - ab * h);
}

// 6 body-edge strokes around a 12x22 ellipse. Ink outline + a solid core. Reads at _Size 1
// on a bright floor without raising the glow cap. Gaps stay; never a closed ring.
float xta_outline(float2 p, float sc)
{
    float res = -1.0;
    float2 q = float2(p.x, (p.y - 14.0 * sc) / 1.35);
    float e = length(q) - 12.0 * sc;
    float a = atan2(q.y, q.x);
    float sec = 1.047197;                                          // 2 pi / 6
    float shifted = a + 3.14159 + _Seed * 1.7;
    float local = shifted - sec * floor(shifted / sec);
    float si = floor(shifted / sec);
    if (xta_r(si, 1.0) > 0.88) return -1.0;                        // drop fewer strokes
    float lo = 0.06 + 0.06 * xta_r(si, 2.0);
    float hi = lo + 0.55 + 0.10 * xta_r(si, 3.0);                  // longer, more visible strokes
    // ~4 px body + 1 px ink each side at sc=1
    if (local > lo && local < hi && abs(e) < 3.6 * sc)
    {
        res = 0.0;                                                 // ink outline
        if (abs(e) < 2.4 * sc) res = 5.0;                          // bright core (blood 14 / pale 5)
        if (abs(e) < 1.4 * sc) res = 4.0;                          // mid core
    }
    return res;
}

float4 ZFX_Frag(float2 p, float2 w)
{
    float4 c = zk_none();
    float glow = _Layer > 0.5 ? 1.0 : 0.0;
    float tq = xta_tq();
    float gf = 0.0;
    float col = -1.0;
    float pal = 4.0;            // 4 blood, 2 pale, 3 earth
    bool gone = _Fade > 0.001 && zbayer(w) + 0.5 < _Fade;

    if (_Mode < 0.5)
    {
        // fury: 5 broken blood strokes around the body + 5 irregular press ticks (never a sunburst ring)
        float o = xta_outline(p, _Size);
        if (o > -0.5) { col = (o < 0.5) ? 0.0 : (o > 4.5 ? 13.0 : 12.0); pal = 4.0; if (o > 2.5) gf = max(gf, 0.28); }
        if (tq < 0.14)
        {
            float2 q = float2(p.x, p.y - 14.0);
            for (int i = 0; i < 4; i++)
            {
                float fi = float(i);
                float a0 = fi * 1.7 + (xta_r(fi, 5.0) - 0.5) * 0.5 + _Seed * 2.0;
                float2 dir = float2(cos(a0), sin(a0) * 0.9);
                float2 A = dir * 10.0;
                float2 B = dir * (17.0 + 3.0 * xta_r(fi, 6.0));
                float dd = xta_cap(A, B, q);
                if (dd < 2.4)
                {
                    col = 0.0; pal = 4.0;
                    if (dd < 1.3) col = 13.0;
                    gf = max(gf, 0.28 * (1.0 - tq / 0.14));
                }
            }
        }
    }
    else if (_Mode < 1.5)
    {
        float o = xta_outline(p, _Size);
        if (o > -0.5) { col = (o < 0.5) ? 0.0 : 5.0; pal = 2.0; if (o > 2.5) gf = max(gf, 0.22); }
    }
    else if (_Mode < 2.5)
    {
        // afterimage: a faint second body-outline offset against the move, plus a spectral axe smear
        float ca = cos(_Angle), sa = sin(_Angle);
        float2 off = float2(-ca, -sa) * 6.0;
        float o = xta_outline(p - off, _Size * 0.95);
        if (o > -0.5) { col = o > 2.5 ? 12.0 : 0.0; pal = 4.0; }
        // short smear tick
        float2 loc = float2(ca * (p.x - off.x) + sa * (p.y - off.y), -sa * (p.x - off.x) + ca * (p.y - off.y));
        if (xta_cap(float2(0.0, 10.0), float2(_Reach * 0.6, 16.0), loc) < 1.6)
        { col = 12.0; pal = 4.0; gf = max(gf, 0.3); }
    }
    else if (_Mode < 3.5)
    {
        // hop arc: a short dust/blood trail along a bow from origin to _Length at _Angle, at _Progress
        float ca = cos(_Angle), sa = sin(_Angle);
        float u = zsat(_Progress);
        float Len = max(8.0, _Length);
        // the hero's current point on the bow
        float lift = 18.0 * sin(3.14159 * u);
        float2 at = float2(ca, sa) * (Len * u) + float2(0.0, lift);
        // trail samples behind
        for (int i = 0; i < 5; i++)
        {
            float fi = float(i);
            float k = u - fi * 0.06;
            if (k < 0.0) continue;
            float lf = 18.0 * sin(3.14159 * k);
            float2 pm = floor(float2(ca, sa) * (Len * k) + float2(0.0, lf));
            float2 q = p - pm;
            if (abs(q.x) < (fi < 1.5 ? 2.1 : 0.8) && abs(q.y) < (fi < 1.5 ? 2.1 : 0.8))
            { col = fi < 1.5 ? 13.0 : 11.0; pal = 4.0; }
        }
        // a few dust motes at the start
        if (u < 0.4 && length(p) < 8.0 && zN(_NoiseTex, p / 3.0).g > 0.65) { col = 2.0; pal = 3.0; }
    }
    else if (_Mode < 4.5)
    {
        // absorb spark at the shield face (origin = impact). Jagged 6-8 px burst, 3 frames, no star.
        float life = zsat(1.0 - tq / 0.2);
        float d = length(p);
        float a = atan2(p.y, p.x);
        float n = zN(_NoiseTex, float2(a * 2.0 + _Seed, _Seed)).r;
        if (d < (5.0 + 4.0 * n) * life && d > (1.0 + 2.0 * n) * (1.0 - life * 0.3))
        {
            col = n > 0.55 ? 24.0 : 13.0; pal = n > 0.55 ? 5.0 : 4.0;          // 20+ brass — wait use 20
            if (n > 0.55) col = 23.0;
            gf = max(gf, 0.8 * life);
        }
        if (d < 1.6 * life) { col = 14.0; pal = 4.0; gf = max(gf, 0.7 * life); }
    }
    else if (_Mode < 5.5)
    {
        // screen-edge vignette. The hook places a 640x360 (or view) quad with origin at the view centre.
        // Dark red only in the outer ~48 px, dithered, never covers the middle of the room.
        // p is view-centred px.
        float ax = abs(p.x), ay = abs(p.y);
        float dx = ax - (320.0 - 56.0);
        float dy = ay - (180.0 - 48.0);
        float e = max(dx, dy);
        if (e > 0.0)
        {
            float k = zsat(e / 56.0) * _Intensity;
            if (zbayer(w) + 0.5 < k * 1.25)
            {
                col = k > 0.55 ? 12.0 : 13.0; pal = 4.0;
            }
        }
        gf = 0.0;
    }
    else
    {
        // payout drip: blood teardrops falling over the hero's body. Density from _Bank, _Progress 0..1 of the payout.
        float n = 3.0 + floor(_Bank * 8.0);
        for (int i = 0; i < 12; i++)
        {
            float fi = float(i);
            if (fi < n)
            {
                float ph = xta_r(fi, 2.0);
                float yt = frac(_Progress * 1.15 + ph);
                float y0 = 26.0 - yt * 40.0;
                float x0 = (ph - 0.5) * 12.0 + (xta_r(fi, 3.0) - 0.5) * 2.0;
                float2 q = p - float2(x0, y0);
                if (abs(q.x) < 1.4 && q.y > -1.0 && q.y < 4.0)
                {
                    col = 13.0; pal = 4.0;
                    if (q.y > 2.2 && abs(q.x) < 0.8) col = 12.0;
                    if (yt < 0.15) gf = max(gf, 0.35);
                }
            }
        }
    }

    if (gone) { col = -1.0; gf = 0.0; }

    if (glow > 0.5)
    {
        float g = min(gf, _GlowCap);
        if (col < 0.5) g = 0.0;
        float style = pal < 2.5 ? 2.0 : (pal > 4.5 ? 1.0 : 0.0);
        if (g > 0.04) c = zk_glow(_RampTex, g, w, _GlowGain, style);
        c = float4(c.rgb * _Intensity, c.a);
    }
    else
    {
        if (col > 19.5) c = float4(zramp(_RampTex, 5.0, col - 20.0), 1.0);
        else if (col > 9.5) c = xta_blood(col - 10.0);
        else if (pal < 2.5 && col > -0.5) c = xta_pale(col);
        else if (col > -0.5) c = xta_earth(col);
        if (col > -0.5 && col < 0.5 && pal > 2.5) c = xta_blood(0.0);
        c = float4(c.rgb * _Intensity, c.a);
        if (c.a > 0.5 && _Intensity < 0.999 && zbayer(w) > _Intensity - 0.5) c = zk_none();
    }
    return c;
}
