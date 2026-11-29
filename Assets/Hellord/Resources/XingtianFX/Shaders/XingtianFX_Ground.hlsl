// Xingtian ground FX (layer 0, under sprites). Textured rot / cracks / pools — never a flat disc, ring or wash.
//  _Mode 0 impact crater, 1 slam crack+erupt, 2 brass cracked-plate zone, 3 blood pool, 4 racing fissure,
//        5 path dust, 6 falling-axe telegraph (warning).
//  Live sizes: _Radius, _Length, _Width, _Angle, _Delay, _Progress. Portable HLSL subset (also GLSL).

float xtg_tq() { return floor(_FxTime * _StepFps + 0.0001) / _StepFps; }
float4 xtg_earth(float i) { return float4(zramp(_RampTex, 3.0, i), 1.0); }
float4 xtg_blood(float i) { return float4(zramp(_RampTex, 4.0, i), 1.0); }
float4 xtg_brass(float i) { return float4(zramp(_RampTex, 5.0, i), 1.0); }
float4 xtg_dust(float i)  { return float4(zramp(_RampTex, 6.0, i), 1.0); }
float xtg_r(float i, float k) { return zhash(float2(i * 7.31 + k * 3.17 + 1.3, _Seed * 97.0 + k * 13.7)); }
float xtg_rim(float a, float R)
{
    float n = zN(_NoiseTex, float2(a * 0.9 + _Seed * 5.0, _Seed * 3.1)).r;
    return R + (n - 0.45) * 6.0;
}
float xtg_cap(float2 a, float2 b, float2 p)
{
    float2 ab = b - a; float h = zsat(dot(p - a, ab) / max(0.001, dot(ab, ab)));
    return length(p - a - ab * h);
}

float4 ZFX_Frag(float2 p, float2 w)
{
    // World-space p (pW) is used for all noise samples so _GroundSq cannot turn blotches into stripes.
    // Oval modes (0 impact, 1 crack, 2 brass, 3 pool, 7 ripple) are evaluated in unsquashed space
    // so the drawn rim is the InGroundOval (rx=_Radius, ry=_Radius*_GroundSq). Strip modes 4/5 and
    // the axe telegraph (6) stay in world axes.
    float2 pW = p;
    float gsq = max(_GroundSq, 0.2);
    if (_Mode < 3.5 || _Mode > 6.5) p.y = p.y / gsq;
    float4 c = zk_none();
    float glow = _Layer > 0.5 ? 1.0 : 0.0;
    float tq = xtg_tq();
    float R = max(8.0, _Radius);
    float r = length(p);
    float ang = atan2(p.y, p.x);
    float rimR = xtg_rim(ang, R);
    float2 L = float2(-0.7071, 0.7071);
    float gf = 0.0;
    float col = -1.0;           // 0-6 earth, 10+ blood, 20+ brass, 30+ dust
    float pal = 3.0;
    bool faded = _Fade > 0.001 && zbayer(w) + 0.5 < _Fade;
    if (faded) { return zk_none(); }

    float ca = cos(_Angle), sa = sin(_Angle);
    float2 loc = float2(ca * p.x + sa * p.y, -sa * p.x + ca * p.y);

    // hide delayed zones until _Delay (modes 2, and 0/3 if used with a delay). Mode 6 is the delay itself.
    if (_Mode > 1.5 && _Mode < 3.5 && tq < _Delay && _Delay > 0.001) return zk_none();

    if (_Mode < 0.5)
    {
        // 0 IMPACT: dark crater blotches + short radiating fissures + blood seep. Silhouette reads, no disc fill.
        if (r < rimR + 4.0)
        {
            float rn = zN(_NoiseTex, (pW + float2(_Seed * 41.0, 5.0)) / 11.0).r;
            float rn2 = zN(_NoiseTex, (pW + float2(_Seed * 13.0, 3.0)) / 4.0).g;
            float sc = rn * 1.0 + rn2 * 0.45 - 0.22 * zsat((r - (rimR - 5.0)) / 6.0);
            if (sc > 0.93) { col = 0.0; pal = 3.0; }
            else if (sc > 0.84) { col = 2.0; pal = 3.0; }
            else if (sc > 0.78 && zbayer(w) > 0.15) { col = 2.0; pal = 3.0; }
            // blood seep pockets, sparse
            if (sc > 0.88 && zN(_NoiseTex, pW / 7.0 + float2(_Seed, 2.0)).g > 0.70) { col = 12.0; pal = 4.0; gf = max(gf, 0.22); }
            // short radiating fissures (4-6, not a regular star)
            for (int ii = 0; ii < 5; ii++)
            {
                float fi = float(ii);
                float a0 = _Seed * 6.283 + fi * 1.37 + xtg_r(fi, 3.0) * 0.7;
                float2 A = float2(cos(a0), sin(a0)) * (4.0 + 6.0 * xtg_r(fi, 4.0));
                float2 B = float2(cos(a0 + 0.2 * (xtg_r(fi, 5.0) - 0.5)), sin(a0 + 0.2 * (xtg_r(fi, 5.0) - 0.5))) * (R * (0.55 + 0.4 * xtg_r(fi, 6.0)));
                float d = xtg_cap(A, B, p);
                float hw = 2.2 + 0.8 * sin(3.14159 * zsat(length(p - A) / max(1.0, length(B - A))));
                if (d < hw)
                {
                    col = 0.0; pal = 3.0;
                    if (d < hw - 0.8) { col = 12.0; pal = 4.0; gf = max(gf, 0.5); }
                    if (d < 0.5) { col = 13.0; pal = 4.0; gf = max(gf, 0.7); }
                }
            }
        }
        // restrained debris, 8 motes, short life
        if (tq < 0.45)
        {
            for (int jj = 0; jj < 8; jj++)
            {
                float fj = float(jj);
                float aa = 6.283 * xtg_r(fj, 8.0);
                float rr = (8.0 + 0.7 * R * xtg_r(fj, 9.0)) * zsat(tq / 0.25);
                float2 pm = floor(float2(cos(aa), sin(aa)) * rr + float2(0.0, 6.0 * tq));
                float2 q = p - pm;
                if (abs(q.x) < 0.6 && abs(q.y) < 0.6) { col = 32.0 + (tq < 0.2 ? 3.0 : 2.0); pal = 6.0; }
            }
        }
    }
    else if (_Mode < 1.5)
    {
        // 1 SLAM CRACK + ERUPT: a jagged trench through the radius, then a blood erupt along it.
        float life = 4.0;                                       // visual default; hook may fade via _Fade at slam life
        float u = zsat(r / max(1.0, R));
        // one main trench + 2 branches, meandering
        float bd = 99.0; float bhw = 1.0;
        for (int ii = 0; ii < 3; ii++)
        {
            float fi = float(ii);
            float a0 = _Angle + (fi - 1.0) * 0.7 + (xtg_r(fi, 2.0) - 0.5) * 0.5;
            float2 P = float2(0.0, 0.0);
            float hd = a0;
            for (int kk = 0; kk < 8; kk++)
            {
                float fk = float(kk);
                hd = hd + (xtg_r(fi * 11.0 + fk, 7.0) - 0.5) * 0.7;
                float2 Q = P + float2(cos(hd), sin(hd)) * (R / 6.5);
                float d = xtg_cap(P, Q, p);
                float hw = 2.5 + 0.8 * sin(3.14159 * (fk + 0.5) / 8.0);  // >= 3 px core
                if (d - hw < bd) { bd = d - hw; bhw = hw; }
                P = Q;
            }
        }
        if (bd <= 1.8)
        {
            col = 0.0; pal = 3.0;                                     // ink outline
            if (bd <= 0.4)
            {
                col = 2.0; pal = 3.0;                                 // earth lip
                // 1 px lit rim on the upper lip
                if (bd > -0.2 && bd < 0.9 && p.y > 0.0) { col = 4.0; pal = 3.0; }
            }
            if (bd < -0.7) { col = 0.0; pal = 3.0; }                  // dark depth
            if (bd < -1.4) { col = 11.0; pal = 4.0; gf = max(gf, 0.2); } // deep blood seep
        }
        // erupt: brighten the CORE only, not a wash
        if (_Progress > 0.7 && bd < -0.2 && bd > -2.8)
        {
            col = 12.0; pal = 4.0; gf = max(gf, 0.45);
            if (bd < -1.0) { col = 13.0; }
        }
    }
    else if (_Mode < 2.5)
    {
        // 2 BRASS CRACKED-PLATE ZONE (Sundering Curse). After _Delay.
        // Dark cracked earth + SOLID brass plate shards (ink outline, #d4a04a body, bone highlight). No orange grit.
        if (r < rimR + 5.0)
        {
            float rn = zN(_NoiseTex, (pW + float2(_Seed * 31.0, 9.0)) / 14.0).r;
            float sc = rn * 0.95 + 0.15 - 0.25 * zsat((r - (rimR - 4.0)) / 5.0);
            if (sc > 0.74)
            {
                col = 2.0; pal = 3.0;                                           // dark earth plate
                if (sc > 0.90) { col = 0.0; pal = 3.0; }
            }
            else if (sc > 0.64 && zbayer(w) > 0.0) { col = 2.0; pal = 3.0; }
            // 7 solid brass plates, 10-16 px, ink outline + highlight, a crack on some
            for (int pi = 0; pi < 7; pi++)
            {
                float fp = float(pi);
                float aa = 6.283 * xtg_r(fp, 30.0);
                float rad = R * (0.16 + 0.68 * xtg_r(fp, 31.0));
                float2 C = float2(cos(aa), sin(aa) * 0.88) * rad;
                float2 q = p - floor(C);
                float angp = fp * 1.13 + _Seed * 2.0;
                float2 qr = float2(cos(angp) * q.x + sin(angp) * q.y, -sin(angp) * q.x + cos(angp) * q.y);
                float bw = 5.5 + 2.8 * xtg_r(fp, 32.0);
                float bh = 4.0 + 2.0 * xtg_r(fp, 33.0);
                float d = max(abs(qr.x) - bw, abs(qr.y) - bh);
                d = max(d, abs(qr.x) * 0.45 + abs(qr.y) * 0.55 - bw * 1.15);
                if (d < 1.6)
                {
                    col = 0.0; pal = 3.0;                                       // ink outline
                    if (d < 0.15)
                    {
                        col = 24.0; pal = 5.0;                                  // solid #d4a04a
                        if (d > -1.15 && qr.y < -0.15 * bh) { col = 25.0; pal = 5.0; gf = max(gf, 0.26); } // highlight
                        if (d > -1.15 && qr.y >  0.30 * bh) { col = 23.0; pal = 5.0; } // darker underside
                        if (xtg_r(fp, 34.0) > 0.42 && abs(qr.y - 0.28 * qr.x) < 0.55) { col = 0.0; pal = 3.0; }
                    }
                }
            }
        }
    }
    else if (_Mode < 3.5)
    {
        // 3 BLOOD POOL (Blood Rite). Dark pooling liquid, irregular shoreline, not a disc or a pink wash.
        // Live radius remains _Radius. Dark backing, maroon body, flow, tendrils/drips, sparse wet glints.
        float nE = zN(_NoiseTex, (pW + float2(_Seed * 19.0, 2.0)) / 18.0).r;
        float nE2 = zN(_NoiseTex, (pW + float2(4.0, _Seed * 7.0)) / 7.0).g;
        float lobe = 0.20 * sin(ang * 3.0 + _Seed * 6.283) + 0.11 * sin(ang * 5.0 - _Seed * 4.2);
        float rr = R * (0.86 + lobe) + (nE - 0.48) * (0.34 * R) + (nE2 - 0.5) * 9.0;
        float edge = r - rr;
        if (edge < 14.0)
        {
            // stretched flow channels, not salt-and-pepper or polka-dot holes
            float flow = zN(_NoiseTex, float2(pW.x / 14.0, pW.y / 6.5 - tq * 0.22) + float2(_Seed, 0.0)).r;
            float flow2 = zN(_NoiseTex, float2(pW.x / 7.0, pW.y / 4.0 - tq * 0.18) + float2(2.0, _Seed * 3.0)).g;
            bool inside = edge < 0.6;
            if (inside)
            {
                col = 11.0; pal = 4.0;                               // #3e2731 dark backing (majority)
                if (flow > 0.46) col = 12.0;                         // #a22633 maroon flow bands
                if (flow < 0.22 && flow2 < 0.40) col = 10.0;         // #181425 thin deep veins
                // sparse 1 px wet specular glints, never a fill
                if (flow2 > 0.93 && flow > 0.55 && edge < -3.0)
                { col = 13.0; pal = 4.0; gf = max(gf, 0.18); }
            }
            // dark meniscus + a broken 1 px wet highlight on the light side only
            if (inside && edge > -2.0 && edge < 0.6)
            {
                col = 10.0; pal = 4.0;
                float lip = zN(_NoiseTex, float2(ang * 3.0, _Seed)).g;
                if (lip > 0.55 && (sin(ang) < 0.15) && edge > -1.1)
                { col = 13.0; pal = 4.0; gf = max(gf, 0.22); }
            }
        }
        // tendrils (few, irregular, break the circle)
        for (int ti = 0; ti < 6; ti++)
        {
            float ft = float(ti);
            float a0 = 6.283 * xtg_r(ft, 60.0);
            if (xtg_r(ft, 61.0) < 0.28) continue;
            float2 A = float2(cos(a0), sin(a0)) * (R * 0.72);
            float2 B = float2(cos(a0 + 0.18 * (xtg_r(ft, 62.0) - 0.5)), sin(a0 + 0.18 * (xtg_r(ft, 62.0) - 0.5))) * (R * (1.02 + 0.22 * xtg_r(ft, 63.0)));
            float d = xtg_cap(A, B, p);
            float tw = 1.6 + 1.1 * xtg_r(ft, 64.0);
            if (d < tw + 1.1)
            {
                col = 0.0; pal = 4.0;
                if (d < tw * 0.55) { col = 11.0; pal = 4.0; }
                if (d < 0.7 && p.y < 0.2 * R) { col = 12.0; pal = 4.0; }
            }
        }
        // drips / rivulets outward and slightly down
        for (int di = 0; di < 5; di++)
        {
            float fd = float(di);
            if (xtg_r(fd, 70.0) < 0.32) continue;
            float a1 = 6.283 * xtg_r(fd, 71.0);
            float2 A = float2(cos(a1), sin(a1)) * (R * 0.85);
            float2 B = A + float2(cos(a1), sin(a1) + 0.55) * (8.0 + 8.0 * xtg_r(fd, 72.0));
            float d = xtg_cap(A, B, p);
            if (d < 1.5)
            {
                col = 11.0; pal = 4.0;
                if (d < 0.6) col = 12.0;
                if (d < 0.35 && length(p - B) < 1.6) col = 13.0;
            }
        }
    }
    else if (_Mode < 4.5)
    {
        // 4 RACING FISSURE (Mountain-Splitter). Wide dark trench (6-8 px), bright lit lips, inner glow, restrained chunks.
        float Len = max(16.0, _Length);
        float Wd = max(8.0, _Width);
        float race = _Progress * (Len + 20.0);
        if (loc.x > -8.0 && loc.x < Len + 10.0 && abs(loc.y) < Wd * 0.7 + 16.0)
        {
            float bd = 99.0;
            for (int ii = 0; ii < 6; ii++)
            {
                float fi = float(ii);
                float x0 = (fi + 0.5) * (Len / 6.0) + (xtg_r(fi, 3.0) - 0.5) * 8.0;
                if (x0 > race) continue;
                float2 A = float2(x0 - 10.0, (xtg_r(fi, 4.0) - 0.5) * 7.0);
                float2 C = float2(x0 + 2.0, (xtg_r(fi, 6.0) - 0.5) * 11.0);
                float2 B = float2(x0 + 12.0, (xtg_r(fi, 5.0) - 0.5) * 8.0);
                float d = min(xtg_cap(A, C, loc), xtg_cap(C, B, loc));
                float hw = 3.6 + 0.7 * sin(fi + loc.x * 0.12);
                if (d - hw < bd) bd = d - hw;
            }
            float nOff = (zN(_NoiseTex, float2(loc.x * 0.05 + _Seed, 2.0)).r - 0.5) * 0.46 * Wd
                       + (zN(_NoiseTex, float2(loc.x * 0.16, _Seed * 3.0)).g - 0.5) * 4.5;
            // Ground hold / build: _Delay = last-wave time (default 0.6), _GroundDur = xtSunderGround (default 4).
            // Erupt is still hook-driven (_Progress > 0.85). holdU 0..1 over the ground phase.
            float raceEnd = _Delay > 0.001 ? _Delay : 0.6;
            float gd = _GroundDur > 0.5 ? _GroundDur : 4.0;
            float holdU = 0.0;
            if (_Progress > 0.80 && _Progress <= 0.851)
                holdU = zsat((_FxTime - raceEnd) / gd);
            nOff = nOff + sin(_FxTime * 17.0 + loc.x * 0.21) * 0.7 * holdU; // small tremors
            // half-width of the dark trench itself ~3.6-4.2 px → 7-8 px across
            float dtr = abs(loc.y - nOff) - 3.9;
            if (loc.x < race && loc.x > 0.0) bd = min(bd, dtr);
            if (bd <= 3.2 && loc.x < race)
            {
                col = 0.0; pal = 3.0;                                 // ink outline
                if (bd <= 1.6)
                {
                    col = 4.0; pal = 3.0;                             // lit earth lip
                    if (bd > 0.4 && loc.y < nOff) { col = 6.0; pal = 3.0; } // 1 px bright rim on the light lip
                    if (bd > 0.4 && loc.y > nOff) { col = 3.0; pal = 3.0; } // darker underside lip
                }
                if (bd < 0.15) { col = 0.0; pal = 3.0; }              // dark depth (the 6-8 px fissure)
                if (bd < -2.6 + 1.6 * holdU) { col = 11.0; pal = 4.0; gf = max(gf, 0.22 + 0.10 * holdU); } // inner glow grows over the ground phase
                if (bd < -3.3 + 1.2 * holdU) { col = 12.0; pal = 4.0; gf = max(gf, 0.26 + 0.10 * holdU); }
            }
            // second pulse: 6 vertical blood spurts at the wave centres, not a strip fill
            if (_Progress > 0.85)
            {
                for (int jj = 0; jj < 6; jj++)
                {
                    float fj = float(jj);
                    float x1 = (fj + 0.5) * (Len / 6.0) + (xtg_r(fj, 3.0) - 0.5) * 6.0;
                    if (x1 > Len) continue;
                    float y1 = (zN(_NoiseTex, float2(x1 * 0.05 + _Seed, 2.0)).r - 0.5) * 0.40 * Wd;
                    float2 q = loc - float2(x1, y1);
                    float sp = 8.0 + 6.0 * xtg_r(fj, 14.0);
                    if (abs(q.x) < 1.7 && q.y > -2.0 && q.y < sp)
                    {
                        col = (q.y > sp * 0.55) ? 13.0 : 12.0; pal = 4.0;
                        gf = max(gf, 0.85);
                    }
                    else if (abs(q.x) < 2.6 && q.y > -2.0 && q.y < sp && col < 0.0)
                    { col = 0.0; pal = 3.0; }
                }
            }
            // restrained earth chunks along the lips
            for (int ck = 0; ck < 6; ck++)
            {
                float fc = float(ck);
                float xk = (fc + 0.6) * (Len / 6.0) + (xtg_r(fc, 40.0) - 0.5) * 8.0;
                if (xk > race - 4.0) continue;
                float yk = (xtg_r(fc, 41.0) > 0.5 ? 1.0 : -1.0) * (0.22 * Wd + 6.0 + 3.5 * xtg_r(fc, 42.0));
                float2 qk = loc - float2(xk, yk);
                if (abs(qk.x) < 2.6 && abs(qk.y) < 2.2)
                {
                    col = 0.0; pal = 3.0;
                    if (abs(qk.x) < 1.6 && abs(qk.y) < 1.3) { col = 3.0; pal = 3.0; }
                    if (abs(qk.x) < 1.6 && qk.y < -0.3) { col = 5.0; pal = 3.0; }
                }
            }
            // restrained extra crumbs in the late ground hold (not an erupt)
            if (holdU > 0.45)
            {
                for (int ck2 = 0; ck2 < 4; ck2++)
                {
                    float fc2 = float(ck2) + 9.0;
                    if (xtg_r(fc2, 43.0) > holdU) continue;
                    float xk2 = (fc2 - 8.5) * (Len / 5.0) + (xtg_r(fc2, 44.0) - 0.5) * 10.0;
                    if (xk2 > race - 4.0 || xk2 < 0.0) continue;
                    float yk2 = (xtg_r(fc2, 45.0) > 0.5 ? 1.0 : -1.0) * (0.22 * Wd + 8.0 + 4.0 * xtg_r(fc2, 46.0));
                    float2 q2 = loc - float2(xk2, yk2);
                    if (abs(q2.x) < 1.8 && abs(q2.y) < 1.6)
                    { col = 0.0; pal = 3.0; if (abs(q2.x) < 1.0 && abs(q2.y) < 0.9) col = 3.0; }
                }
            }
        }
    }
    else if (_Mode < 5.5)
    {
        // 5 PATH DUST (Stampede). Clods and dust along a strip, not a filled rectangle.
        float Len = max(8.0, _Length);
        float Wd = max(6.0, _Width);
        if (loc.x > -4.0 && loc.x < Len + 4.0 && abs(loc.y) < Wd * 0.7 + 6.0)
        {
            float n = zN(_NoiseTex, loc / 8.0 + float2(_Seed * 4.0, 1.0)).r;
            float n2 = zN(_NoiseTex, loc / 3.5).g;
            float dens = 0.55 + 0.35 * n - 0.5 * zsat(abs(loc.y) / (0.5 * Wd + 1.0));
            if (loc.x < _Progress * (Len + 8.0))
            {
                if (dens > 0.56 && n2 > 0.32)
                {
                    col = 32.0; pal = 6.0;
                    if (n2 > 0.65) col = 34.0;
                    if (n > 0.78) { col = 0.0; pal = 3.0; }    // a few ink clods
                }
                else if (dens > 0.48 && zbayer(w) > 0.05) { col = 31.0; pal = 6.0; }
                // short scrape dashes
                float scid = floor(loc.x / 7.0);
                if (xtg_r(scid, 15.0) > 0.45)
                {
                    float sy = (xtg_r(scid, 16.0) - 0.5) * Wd * 0.35;
                    if (abs(loc.y - sy) < 0.8 && zmod(loc.x, 7.0) < 4.5) { col = 0.0; pal = 3.0; }
                }
            }
        }
    }
    else if (_Mode < 6.5)
    {
        // 6 FALLING-AXE TELEGRAPH. A growing jagged axe-shadow on the ground (warning, under sprites), not a disc.
        float grow = zsat(_Progress);
        float sc = (R / 28.0) * (0.35 + 0.65 * grow);
        // axe silhouette, flattened (top-down shadow), rotated by _Angle
        float2 q = float2(loc.x, loc.y * 1.35);
        // haft
        float d = xtg_cap(float2(-sc * 10.0, 0.0), float2(sc * 14.0, 0.0), q) - 1.4 * sc;
        // blade at the tip
        float2 t = q - float2(sc * 14.0, 0.0);
        float db = max(abs(t.y) - 7.0 * sc, abs(t.x) - 3.2 * sc);
        d = min(d, db);
        if (d < 1.6)
        {
            col = 0.0; pal = 3.0;
            if (d < 0.2) { col = 11.0; pal = 4.0; }
            // broken edge so it doesn't read as a solid decal
            if (zN(_NoiseTex, q / (5.0 * sc + 1.0) + float2(_Seed, 0.0)).g > 0.72 && d > 0.0) col = -1.0;
        }
        gf = 0.0;                                                                   // warning is dark, not glowy
    }
    else
    {
        // 7 ROAR GROUND RIPPLE. Expanding cracked-earth front, gapped, restrained debris. Never a ring or a disc.
        float Rnow = max(8.0, R) * zsat(_Progress);
        float n = zN(_NoiseTex, float2(ang * 1.3 + _Seed * 4.0, _Seed)).r;
        float n2 = zN(_NoiseTex, float2(ang * 2.5, r * 0.04 + _Seed)).g;
        float rr = Rnow + (n - 0.5) * 16.0 + (n2 - 0.5) * 7.0;
        float d = r - rr;
        if (n2 < 0.70)
        {
            float hw = 7.5 * (0.85 + 0.35 * n);
            if (d > -hw && d < 1.8)
            {
                col = 0.0; pal = 3.0;                                 // ink lip
                if (d < 0.3 && d > -hw + 1.2)
                {
                    col = 2.0; pal = 3.0;
                    if (d > -1.2 && p.y < 0.0) { col = 4.0; pal = 3.0; }
                    if (d < -2.0) { col = 0.0; pal = 3.0; }           // dark depth in the ripple
                }
            }
        }
        // restrained chunks ahead of the front
        for (int dj = 0; dj < 5; dj++)
        {
            float fd = float(dj);
            if (xtg_r(fd, 50.0) > 0.6) continue;
            float a1 = 6.283 * xtg_r(fd, 51.0);
            float2 C = float2(cos(a1), sin(a1) * 0.88) * (rr + 3.0 + 5.0 * xtg_r(fd, 52.0));
            float2 q = p - floor(C);
            if (abs(q.x) < 1.6 && abs(q.y) < 1.4)
            { col = (abs(q.x) < 0.9 && abs(q.y) < 0.8) ? 2.0 : 0.0; pal = 3.0; }
        }
        gf = 0.0;
    }

    if (glow > 0.5)
    {
        float g = min(gf, _GlowCap);
        if (col < 9.5) g = 0.0;
        float style = pal > 4.5 && pal < 5.5 ? 1.0 : 0.0;
        if (g > 0.04) c = zk_glow(_RampTex, g, w, _GlowGain, style);
        c = float4(c.rgb * _Intensity, c.a);
    }
    else
    {
        if (col > 29.5) c = xtg_dust(col - 30.0);
        else if (col > 19.5) c = xtg_brass(col - 20.0);
        else if (col > 9.5) c = xtg_blood(col - 10.0);
        else if (col > -0.5) c = xtg_earth(col);
        c = float4(c.rgb * _Intensity, c.a);
        if (c.a > 0.5 && _Intensity < 0.999 && zbayer(w) > _Intensity - 0.5) c = zk_none();
    }
    return c;
}
