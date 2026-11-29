// Xingtian spectral weapons. Appear only while a skill uses them, then dissolve (dither). Blood/physical Endesga, brass rims
// on the shield. Style: Frost Cleave wind-up blade (stacked ink/blood/pale lines) and smear (tapered crescent, ink outline,
// pale core). No yellow star glints. Portable HLSL subset (also compiled as GLSL).
//  _Mode 0 axe, 1 shield, 2 smear, 3 bolt.
//  _Form 0 appear, 1 hold, 2 swing, 3 spin, 4 fall, 5 dissolve, 6 rush-wedge, 7 raise-guard.
//  Live sizes: _Reach, _Width, _ROut, _Thick, _Arc, _Size — never hardcoded skill radii.

float xtw_tq() { return floor(_FxTime * _StepFps + 0.0001) / _StepFps; }
float4 xtw_blood(float i) { return float4(zramp(_RampTex, 4.0, i), 1.0); }
float4 xtw_brass(float i) { return float4(zramp(_RampTex, 5.0, i), 1.0); }
float4 xtw_earth(float i) { return float4(zramp(_RampTex, 3.0, i), 1.0); }
float xtw_r(float i, float k) { return zhash(float2(i * 7.31 + k * 3.17 + 1.3, _Seed * 97.0 + k * 13.7)); }
float xtw_cap(float2 a, float2 b, float2 p)
{
    float2 ab = b - a; float h = zsat(dot(p - a, ab) / max(0.001, dot(ab, ab)));
    return length(p - a - ab * h);
}
// signed box
float xtw_box(float2 p, float2 b)
{
    float2 d = abs(p) - b;
    return length(max(d, float2(0.0, 0.0))) + min(max(d.x, d.y), 0.0);
}

// Signed distance of the spectral axe. Haft along +y, chopping bit facing +x.
// At sc=1.4 the silhouette is ~28 px tall, 18 px across the bit (reads at 16 PPU).
float xtw_axe_sd(float2 q, float sc)
{
    float L = 22.0 * sc;
    // slim haft (~2 px at sc=1.5) so a fall never reads as a pipe
    float dhaft = xtw_cap(float2(0.0, -3.0 * sc), float2(0.0, L), q) - 1.05 * sc;
    float dpom = length(q - float2(0.0, -3.2 * sc)) - 2.15 * sc;
    float2 b = q - float2(0.6 * sc, L);
    // chopping bit: narrow neck, flares to a wide cutting edge (not a mallet or a bar)
    float halfH = 2.4 * sc + zsat(b.x / (11.0 * sc)) * 4.4 * sc;
    float db = max(max(abs(b.y) - halfH, -b.x - 1.8 * sc), b.x - 13.0 * sc);
    db = max(db, -b.x * 0.22 + abs(b.y) - 8.2 * sc);
    return min(min(dhaft, dpom), db);
}

// Geometric role: -1 none, 0 ink outline, 1 body, 2 bright rim, 3 pale cutting edge.
float xtw_axe(float2 q, float sc)
{
    float d = xtw_axe_sd(q, sc);
    if (d > 2.1 * sc) return -1.0;
    if (d > 0.0) return 0.0;                                         // 2 px ink outline
    float L = 22.0 * sc;
    float2 t = q - float2(0.6 * sc, L);
    bool onBit = t.x > -1.0 * sc && t.x < 13.5 * sc && abs(t.y) < 8.4 * sc;
    if (onBit && t.x > 11.6 * sc && d < -0.2 * sc) return 3.0;       // 1-2 px bone cutting edge, not a pale fill
    if (d > -1.15 * sc) return 2.0;                                  // bright rim
    return 1.0;
}

// Signed distance of the heater shield, facing +x. At sc=1.5 ~26 px tall.
float xtw_shield_sd(float2 q, float sc, float wedge)
{
    float hw = (7.2 + 3.2 * wedge) * sc;
    float hh = (11.0 + 1.8 * wedge) * sc;
    float v = q.y / max(0.001, hh);
    if (v < -1.15 || v > 1.08) return 99.0;
    float xw = hw * (v > 0.15 ? (1.0 - 0.42 * v) : (0.50 + 0.50 * (v + 1.0) / 1.15));
    if (v < -0.15) xw = hw * 0.58 * zsat((v + 1.15) / 1.0);
    return abs(q.x) - xw;
}

// -1 none, 0 ink, 1 body, 2 rim, 12 brass rim, 13 brass boss.
float xtw_shield(float2 q, float sc, float wedge)
{
    float d = xtw_shield_sd(q, sc, wedge);
    if (d > 2.2 * sc) return -1.0;
    if (d > 0.0) return 0.0;
    float hh = (11.0 + 1.8 * wedge) * sc;
    // 2 px brass rim just inside the ink
    if (d > -1.7 * sc && d < -0.35 * sc) return 12.0;
    // brass boss
    if (length(float2(q.x, q.y - 0.12 * hh)) < 2.4 * sc) return length(float2(q.x, q.y - 0.12 * hh)) < 1.3 * sc ? 13.0 : 12.0;
    if (d > -2.4 * sc) return 2.0;                                   // blood/bone rim inside the brass
    return 1.0;
}

// Spectral spirit look (QC: fills stay clear of hero/enemy reds).
// 0 ink, 1 ash-pink body, 2 dusty-rose body, 3 bone / warm-white rim, 4 deep crimson inner flow only, 12-13 brass.
float xtw_spirit(float2 q, float sc, float geo)
{
    if (geo < -0.5) return -1.0;
    if (geo < 0.5) return 0.0;
    float tq = xtw_tq();
    float n = zN(_NoiseTex, q / max(2.0, 5.0 * sc) + float2(tq * 0.7, _Seed * 3.0)).r;
    float n2 = zN(_NoiseTex, q / max(1.5, 2.6 * sc) - float2(0.0, tq * 0.5)).g;
    // dissolving edge: nibble the outline, keep the silhouette
    if (n2 > 0.88 && geo < 1.2) return -1.0;
    if (geo > 11.5 && geo < 12.5) return n > 0.55 ? 13.0 : 12.0;
    if (geo > 12.5) return 13.0;
    if (geo > 2.5) return 3.0;                                       // bone cutting edge, no flicker
    if (geo > 1.5) return n > 0.40 ? 3.0 : 2.0;                      // bright bone / dusty rim
    float t = 0.40 * n + 0.60 * n2;
    if (t < 0.36) return 4.0;                                        // deep crimson only in the core flow
    if (t > 0.82) return 1.0;                                        // ash-pink patches
    return 2.0;                                                      // dusty-rose / ash body (not enemy red)
}

// Endesga 32 spirit palette via the ramp (same colour space as the rest of the kit).
// Body is ash-pink / dusty rose, never enemy #e43b44 / #f6757a.
float4 xtw_spirit_col(float i)
{
    float4 c = float4(zramp(_RampTex, 4.0, 2.0), 1.0);            // #a22633 deep crimson flow
    if (i < 3.5) c = float4(zramp(_RampTex, 4.0, 6.0), 1.0);      // #ead4aa bone rim
    if (i < 2.5) c = float4(zramp(_RampTex, 3.0, 5.0), 1.0);      // #c28569 dusty rose
    if (i < 1.5) c = float4(zramp(_RampTex, 4.0, 5.0), 1.0);      // #e8b796 ash-pink body
    if (i < 0.5) c = float4(zramp(_RampTex, 4.0, 0.0), 1.0);      // #181425 ink
    return c;
}

// Frost Cleave language smear: tapered crescent, ink outline, pale core, squash _Sq. Angles are WORLD radians (atan2).
float xtw_smear(float2 p)
{
    float2 o = float2(0.0, 0.0);
    float2 q = float2(p.x - o.x, (p.y - o.y) / max(0.2, _Sq));
    float r = length(q);
    float a = atan2(q.y, q.x);
    float span = _ALead - _ATail;
    float rel = a - _ATail;
    // wrap rel into the span's sign
    float tau = 6.2831853;
    if (span >= 0.0) rel = rel - tau * floor(rel / tau);
    else rel = -(((-rel) - tau * floor((-rel) / tau)));
    float u = rel / max(0.001, span);
    if (u < 0.0 || u > 1.0) return -1.0;
    float th = max(1.5, _Thick * pow(max(0.0, u), 1.3));
    th = th * (1.0 - max(0.0, (u - 0.93) / 0.07) * 0.6);
    float dr = _ROut - r;
    if (dr < -0.8 || dr > th + 1.2) return -1.0;
    float qq = dr / (th + 1.0);
    // ink | pale | blood mid | blood dark | deep  == Frost Cleave ink|white|cyan|blue|navy, in blood
    float col = 0.0;
    if (dr < 0.8 || dr > th + 0.5) col = 0.0;
    else if (qq < 0.28) col = 3.0;
    else if (qq < 0.52) col = 2.0;
    else if (qq < 0.78) col = 1.0;
    else col = 0.0;
    return col;
}

// return bolt: a short dart along +x in local, 10×4 px, ink + blood + pale tip
float xtw_bolt(float2 q)
{
    float res = -1.0;
    float d = xtw_cap(float2(-5.0, 0.0), float2(5.0, 0.0), q);
    if (d < 2.4)
    {
        res = 0.0;
        if (d < 1.2) res = q.x > 1.0 ? 3.0 : 2.0;
        if (d < 0.45 && q.x > 2.0) res = 3.0;
    }
    // small fletch
    if (q.x < -3.0 && q.x > -6.0 && abs(q.y) < 2.4 - 0.4 * (-3.0 - q.x) && abs(q.y) > 0.6) res = 0.0;
    return res;
}

float4 ZFX_Frag(float2 p, float2 w)
{
    float4 c = zk_none();
    float glow = _Layer > 0.5 ? 1.0 : 0.0;
    float tq = xtw_tq();
    float gf = 0.0;
    float col = -1.0;          // 0-3 blood, 10+ brass
    float pal = 4.0;           // 4 blood, 5 brass
    bool gone = _Fade > 0.001 && zbayer(w) + 0.5 < _Fade;
    if (_Ignite < 0.999 && zbayer(w) > _Ignite - 0.5) gone = true;

    float ca = cos(_Angle), sa = sin(_Angle);
    float2 loc = float2(ca * p.x + sa * p.y, -sa * p.x + ca * p.y);   // rotate world -> local (+x = aim)

    if (_Mode < 0.5)
    {
        // axe. Hold: beside the body, haft world-up. Swing/spin/fall: rotate in aim space.
        float sc = max(1.25, _Size);
        if (_Form > 3.5 && _Form < 4.5) sc = max(1.6, _Size);
        float2 q;
        if (_Form > 2.5 && _Form < 3.5)
        {
            float ang = floor(tq * 15.0) * 1.047;
            float cs = cos(ang), ss = sin(ang);
            q = float2(cs * p.x + ss * p.y, -ss * p.x + cs * p.y) - float2(0.0, 4.0);
        }
        else if (_Form > 1.5 && _Form < 2.5)
        {
            float u = zsat(tq / 0.2);
            float ang = _Angle - 1.0 + 2.2 * zeaseOut(u);
            float cs = cos(ang), ss = sin(ang);
            q = float2(cs * p.x + ss * p.y, -ss * p.x + cs * p.y) - float2(0.0, 10.0);
        }
        else if (_Form > 3.5 && _Form < 4.5)
        {
            // fall: vertical haft, flared bit to the side, blade toward the impact (down).
            // tq >= 0.6 is the landed pose; hook keeps form 4, _FxTime=0.6, and fades with _Fade.
            float drop = (1.0 - zsat(tq / 0.6)) * 36.0 * sc;
            float ti = -0.40;
            float2 f = loc - float2(0.0, drop);
            float2 qq = float2(cos(ti) * f.x + sin(ti) * f.y, -sin(ti) * f.x + cos(ti) * f.y);
            q = float2(qq.x, -qq.y);                                 // haft along -y (toward impact)
        }
        else
        {
            // hold / appear / dissolve: at the right side of the hero, haft up
            q = p - float2(10.0 * sc, 6.0);
        }
        col = xtw_spirit(q, sc, xtw_axe(q, sc));
        // trailing motion smear on a fall (behind the pommel, along the incoming path)
        if (_Form > 3.5 && _Form < 4.5)
        {
            float dropS = (1.0 - zsat(tq / 0.6)) * 36.0 * sc;
            if (dropS > 2.0)
            {
                float2 a = float2(0.0, dropS + 3.0 * sc);
                float2 b = float2(0.0, dropS + 28.0 * sc);
                float dsm = xtw_cap(a, b, loc);
                float tw = 2.2 * sc * zsat(1.0 - (loc.y - dropS) / (30.0 * sc));
                if (dsm < tw + 1.3 && col < 0.0)
                {
                    col = 0.0;
                    if (dsm < tw * 0.50) col = 3.0;
                    else if (dsm < tw) col = 2.0;
                }
            }
        }
        if (col > 2.5 && col < 4.5) gf = max(gf, 0.32);
        else if (col > 1.5 && col < 2.5) gf = max(gf, 0.18);
        pal = 8.0;                                                   // spirit lookup, not blood
        // appear / dissolve extra
        if (_Form < 0.5 && tq < 0.2 && col > -0.5 && zbayer(w) + 0.5 < (0.2 - tq) / 0.2) col = -1.0;
    }
    else if (_Mode < 1.5)
    {
        // shield
        float sc = max(1.35, _Size);
        float wedge = (_Form > 5.5 && _Form < 6.5) ? 1.0 : 0.0;
        float2 q;
        if (wedge > 0.5)
        {
            // rush: a wide wedge IN FRONT of the hero along the dash (loc +x), not at the feet
            sc = sc * 1.2;
            q = loc - float2(max(12.0, _Width * 0.55), 8.0);
        }
        else if (_Form > 6.5)
        {
            // raise: in front of the body, facing the cursor
            q = loc - float2(11.0 * sc, 12.0);
        }
        else
        {
            // hold: left of the body, slightly forward
            q = p - float2(-8.0 * sc, 12.0);
        }
        col = xtw_spirit(q, sc, xtw_shield(q, sc, wedge));
        // broken front ticks mark the 120° guard (short plates, not a disc or a closed arc)
        if (_Form > 6.5)
        {
            float a = atan2(loc.y - 14.0 * sc, loc.x);
            float ad = abs(a);
            float rr = length(float2(loc.x, (loc.y - 14.0 * sc) * 1.15));
            float halfArc = (_Arc * 0.0174533) * 0.5;
            float r0 = 17.0 * sc, r1 = 24.0 * sc;
            if (ad < halfArc && rr > r0 && rr < r1)
            {
                // 5-6 short plates around the 120° front; paint over the shield so they stay visible
                float slot = zmod(a + halfArc, 0.36);
                if (slot < 0.20 && abs(rr - 0.5 * (r0 + r1)) < 3.2 * sc)
                {
                    col = 0.0; pal = 5.0;
                    if (abs(rr - 0.5 * (r0 + r1)) < 2.0 * sc) { col = 14.0; pal = 5.0; gf = max(gf, 0.22); }
                    if (abs(rr - (r0 + 1.2 * sc)) < 0.7 * sc) { col = 15.0; pal = 5.0; }
                }
            }
        }
        if (col > 11.5) { pal = 5.0; gf = max(gf, 0.35); }
        else { pal = 8.0; }
        if (col > 2.5 && col < 4.5) gf = max(gf, 0.26);
        else if (col > 1.5 && col < 2.5) gf = max(gf, 0.14);
    }
    else if (_Mode < 2.5)
    {
        // smear crescent
        col = xtw_smear(p);
        pal = 4.0;
        if (col > 2.5) gf = max(gf, 0.7);
        else if (col > 1.5) gf = max(gf, 0.4);
    }
    else
    {
        // bolt. The hook moves _Origin along the flight; we just draw the dart at the origin facing _Angle.
        col = xtw_bolt(loc);
        pal = 4.0;
        if (col > 2.5) gf = max(gf, 0.55);
        else if (col > 1.5) gf = max(gf, 0.3);
        // short 2-frame smear tail
        if (loc.x < -5.0 && loc.x > -14.0 && abs(loc.y) < 1.6 - 0.08 * (-5.0 - loc.x) && zbayer(w) > -0.1) col = 1.0;
    }

    if (_Form > 4.5 && _Form < 5.5)
    {
        // dissolve: dither grows with time (0.35 s)
        if (zbayer(w) + 0.5 < zsat(tq / 0.35)) { col = -1.0; gf = 0.0; }
    }
    if (gone) { col = -1.0; gf = 0.0; }

    if (glow > 0.5)
    {
        float g = min(gf, _GlowCap);
        if (col < -0.5) g = 0.0;
        if (col < 0.5) g = 0.0;                    // never glow the ink
        float style = pal > 7.5 ? 2.0 : (pal > 4.5 ? 1.0 : 0.0);
        if (g > 0.04) c = zk_glow(_RampTex, g, w, _GlowGain, style);
        c = float4(c.rgb * _Intensity, c.a);
    }
    else
    {
        if (col > 9.5) c = xtw_brass(col - 10.0);
        else if (col > -0.5) c = (pal > 7.5) ? xtw_spirit_col(col) : xtw_blood(col);
        c = float4(c.rgb * _Intensity, c.a);
        if (c.a > 0.5 && _Intensity < 0.999 && zbayer(w) > _Intensity - 0.5) c = zk_none();
    }
    return c;
}
