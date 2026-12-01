// Xingtian kit v5: hand-drawn pixel-art flipbooks brought to life by a shader.
// The ART is authored frame by frame (Resources/XingtianFX/XTF5_*.png, colour atlas + data atlas; drawn in code by _gen5/art_*.py,
// no image generator). This shader: flipbook timing (intro / loop / outro sequences, 15 fps steps), live-radius scale, ground squash
// (_GroundSq vs the squash the art was drawn with), 8-direction or mirrored variants, dissolve/erosion along a hand-painted order
// with an ember edge, flow glints + 1 px liquid wobble on flagged pixels, capped additive glow from a painted emissive mask, and a
// path-trail mode that stamps hand-drawn dust/scuff flipbooks along a dash.
// Data atlas: R = glow mask, G = dissolve order (0 goes first), B = flow weight, A = coverage.
// Same source compiles as GLSL for the MOCKUP (portable subset: float literals with a point, no scalar->vector broadcasts, no arrays).
#ifndef ZFX_GLSL
  #define ZCONST static const
  #define ZTEX(t, uv) tex2Dlod(t, float4((uv), 0.0, 0.0))
#endif
#ifndef ZFX_GLSL
  #include "XingtianFX5_SunderV6.hlsl"   // t1960 HF-4 v6 Sundering (opt-in _SunderV6 1). Needs ZCONST / ZTEX above.
#endif
float z5mod(float x, float y) { return x - y * floor(x / y); }
float z5sat(float x) { return clamp(x, 0.0, 1.0); }
float2 z5rot(float2 v, float a) { float c = cos(a), s = sin(a); return float2(c * v.x - s * v.y, s * v.x + c * v.y); }
float z5hash(float2 p)
{
    float3 q = frac(float3(p.x, p.y, p.x) * 0.1031);
    q += dot(q, float3(q.y, q.z, q.x) + 33.33);
    return frac((q.x + q.y) * q.z);
}
float z5vnoise(float2 p)
{
    float2 i = floor(p); float2 f = p - i; f = f * f * (float2(3.0, 3.0) - 2.0 * f);
    float a = z5hash(i), b = z5hash(i + float2(1.0, 0.0)), c = z5hash(i + float2(0.0, 1.0)), d = z5hash(i + float2(1.0, 1.0));
    return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
}
float z5bayer(float2 p)
{
    float x = z5mod(floor(p.x), 4.0), y = z5mod(floor(p.y), 4.0);
    float a = z5mod(x, 2.0), b = z5mod(y, 2.0), c = floor(x * 0.5), d = floor(y * 0.5);
    float s2 = (b < 0.5) ? ((a < 0.5) ? 0.0 : 2.0) : ((a < 0.5) ? 3.0 : 1.0);
    float s1 = (d < 0.5) ? ((c < 0.5) ? 0.0 : 2.0) : ((c < 0.5) ? 3.0 : 1.0);
    return (s2 * 4.0 + s1) / 16.0 - 0.46875;
}
// texel c (integer, y down from the cell top) of atlas cell `cell`; returns 0 outside the cell
float4 z5cell(sampler2D t, float cell, float2 c)
{
    if (c.x < 0.0 || c.y < 0.0 || c.x > _Atlas.z - 0.5 || c.y > _Atlas.w - 0.5) return float4(0.0, 0.0, 0.0, 0.0);
    float col = z5mod(cell, _Cols); float row = floor(cell / _Cols);
    float2 tx = float2(col * _Atlas.z + c.x + 0.5, row * _Atlas.w + c.y + 0.5);
    return ZTEX(t, float2(tx.x / _Atlas.x, 1.0 - tx.y / _Atlas.y));
}
float z5step(float t) { return floor(t * _StepFps + 0.001) / _StepFps; }
// which cell plays at time t: intro A (then hold last if A.w > 0.5), loop B (if B.w > 0.5), outro C from _OutroT >= 0. -1 = nothing
float z5seq(float t)
{
    float cell = -1.0;
    float durA = _SeqA.y / max(_SeqA.z, 0.01);
    if (t < durA) cell = _SeqA.x + min(floor(t * _SeqA.z + 0.001), _SeqA.y - 1.0);
    else if (_SeqB.w > 0.5) cell = _SeqB.x + z5mod(floor((t - durA) * _SeqB.z + 0.001), _SeqB.y);
    else if (_SeqA.w > 0.5) cell = _SeqA.x + _SeqA.y - 1.0;
    if (_SeqC.w > 0.5 && _OutroT >= 0.0)
    {
        float tc = z5step(_OutroT); float durC = _SeqC.y / max(_SeqC.z, 0.01);
        // _SeqC.w = 1: outro (nothing after it). _SeqC.w = 2 (totems, v5e): PULSE, a one-shot body action driven by _OutroT = seconds
        // since the last tick; after it the intro/loop cell comes back, so the hook never has to reset _OutroT.
        if (tc < durC) cell = _SeqC.x + min(floor(tc * _SeqC.z + 0.001), _SeqC.y - 1.0);
        else if (_SeqC.w < 1.5) cell = -1.0;
    }
    return cell;
}
float z5fade(float t)
{
    float f = _Fade;
    if (_AutoFade.y > 0.0) f = max(f, z5sat((t - _AutoFade.x) / _AutoFade.y));
    return f;
}
// shade one atlas texel: erosion (ember edge), flow glints and the glow layer. c = texel in cell space, w = world pixel
float4 z5shade(float cell, float2 c, float2 w, float t, float fade)
{
    float4 d = z5cell(_DataTex, cell, c);
    if (d.a < 0.5) return float4(0.0, 0.0, 0.0, 0.0);
    // flow: 1 px wobble inside liquid / spirit pixels (only onto other flow pixels so silhouettes never tear)
    float2 cs = c;
    if (d.b > 0.02 && _FlowAmt > 0.0)
    {
        float ph = floor(t * 7.5);
        float wob = floor((z5vnoise(float2(c.y * 0.35 + ph * 0.7, cell * 3.1 + _Seed * 17.0)) - 0.5) * 2.0 * _FlowAmt * d.b + 0.5);
        float4 d2 = z5cell(_DataTex, cell, c + float2(wob, 0.0));
        if (d2.b > 0.02 && d2.a > 0.5) cs = c + float2(wob, 0.0);
    }
    float4 col = z5cell(_FlipTex, cell, cs);
    // dissolve along the painted order, broken up by per-texel noise; the front burns to the ember colour
    if (fade > 0.001)
    {
        float n = z5hash(floor(c * 0.5) + float2(_Seed * 31.0, 7.0)) * 0.6 + z5hash(c + float2(3.0, _Seed * 13.0)) * 0.4;
        float e = d.g + (n - 0.5) * 0.22;
        float thr = fade * 1.25 - 0.12;
        if (e < thr) return float4(0.0, 0.0, 0.0, 0.0);
        if (e < thr + 0.07) col = float4(_EdgeCol.rgb, 1.0);
    }
    // flow glints: a moving highlight crawls over flagged pixels (wet blood surface, spirit steel)
    float glint = 0.0;
    if (d.b > 0.02)
    {
        float2 q = float2(w.x, w.y / max(_GroundSq, 0.2));                 // unsquashed world space: no stripes under the 0.6 squash
        float g = z5vnoise(q * _FlowScale + float2(t * _FlowVel.x, t * _FlowVel.y));
        float g2 = z5vnoise(q * _FlowScale * 2.3 + float2(-t * _FlowVel.y, t * _FlowVel.x) + float2(5.2, 1.3));
        float k = g * 0.65 + g2 * 0.35;
        if (k > 1.0 - 0.16 * d.b * _FlowGlint) { col = float4(_FlowCol.rgb, 1.0); glint = 1.0; }
    }
    // ghost / afterimage variant (v5 batch A): the same drawn frame re-inked as a 2-tone crimson echo on a 50 % checker
    if (_Ghost > 0.5)
    {
        if (_Layer > 0.5) return float4(0.0, 0.0, 0.0, 0.0);
        if (z5mod(floor(w.x) + floor(w.y), 2.0) > 0.5) return float4(0.0, 0.0, 0.0, 0.0);
        float lum = dot(col.rgb, float3(0.3, 0.55, 0.15));
        return float4((lum > 0.45) ? _GhostHi.rgb : _GhostCol.rgb, 1.0);
    }
    if (_Layer > 0.5)
    {
        float pulse = 0.85 + 0.15 * z5hash(float2(floor(t * 6.0), _Seed * 9.0));   // 4-ish step flicker, never a strobe
        float em = max(d.r, glint * 0.5) * _GlowGain * pulse;
        em = min(em, _GlowCap);
        if (em < 0.02) return float4(0.0, 0.0, 0.0, 0.0);
        return float4(col.rgb * em, 1.0);
    }
    return float4(col.rgb, 1.0);
}
// mode 0: one flipbook at the pivot (scale by live radius, ground squash, 8-dir / mirrored variants)
float4 z5sheet(float2 p, float2 w, float t)
{
    float s = (_RefR > 0.5) ? clamp(_Radius / _RefR, 0.3, 4.0) : 1.0;
    float sy = s * ((_ArtSq > 0.01) ? (max(_GroundSq, 0.05) / _ArtSq) : 1.0);
    float flip = 1.0; float dirOff = 0.0;
    if (_Dirs > 7.5) dirOff = z5mod(floor(_Angle / 0.7853982 + 0.5), 8.0) * _DirStride;
    else if (_Dirs > 1.5) flip = (cos(_Angle) < -0.0001) ? -1.0 : 1.0;
    float cell = z5seq(t);
    if (cell < -0.5) return float4(0.0, 0.0, 0.0, 0.0);
    float2 c = float2(floor(p.x * flip / s) + _Pivot.x, _Pivot.y - 1.0 - floor(p.y / sy));
    return z5shade(cell + dirOff, c, w, t, z5fade(t));
}
// mode 1: dash trail. Hand-drawn stamp flipbooks (dust kicks / scuffs) laid along the path as the hero passes, plus two skid furrows.
// _Length, _Width (live fields), _Angle (aim), _T0 = time the dash starts moving, _DashDur = dash time.
float4 z5trail(float2 p, float2 w, float t)
{
    float L = max(_Length, 1.0);
    float4 res = float4(0.0, 0.0, 0.0, 0.0);
    float fade = _Fade;
    float2 q = z5rot(p, -_Angle);                        // q.x along the dash, q.y across
    float head = L * z5sat((t - _T0) / max(_DashDur, 0.01));
    // furrows: two 1 px scuffs dragged by the shield rim, lit lip on the upper side, broken where the rim skipped
    for (int k = 0; k < 2; k++)
    {
        if (_Layer > 0.5) break;
        float side = (k == 0) ? -1.0 : 1.0;
        float lat = side * _Width * 0.24 + (z5vnoise(float2(q.x * 0.12, 4.0 + side * 3.0)) - 0.5) * 2.0;
        float dl = q.y - lat;
        float age = t - (_T0 + _DashDur * q.x / L);
        float life = 1.1 + 0.6 * z5hash(float2(floor(q.x * 0.25), side));
        bool on = (q.x > 2.0) && (q.x < head) && (age < life) && (z5vnoise(float2(q.x * 0.22, side * 7.0)) > 0.28);
        if (on && fade < z5hash(floor(p) + float2(side, 1.0)))
        {
            if (abs(dl) < 0.5) res = float4(_TrailDark.rgb, 1.0);
            else if (dl >= 0.5 && dl < 1.5 && res.a < 0.5) res = float4(_TrailLip.rgb, 1.0);
        }
    }
    // smear strands (Frost Cleave / Hades bull-rush language): two thin bone strands (5 and 23 px above the lane) plus, between
    // them, the WARM BODY-HEIGHT COMET (v5c): a shaped, tapered streak at 13 px (chest height) right behind the shield: rounded
    // nose, crimson rim, rust body, warm core (d77643), a short rose centre near the nose only (capped, never white), flame-
    // tongue breakup on the tail driven by flow noise. Everything collapses within 0.13 s after the dash. Ground layer (passes
    // behind the hero); the glow twin adds a capped warm glow on the comet core only.
    if (t >= _T0)
    {
        float tEnd = _T0 + _DashDur;
        float len = min(head + 12.0, L * 1.15) * (1.0 - z5sat((t - tEnd) / 0.13));
        if (_Layer < 0.5)
        {
            for (int k2 = 0; k2 < 2; k2++)
            {
                float hgt = (k2 == 0) ? 5.0 : 23.0;
                float2 qs = z5rot(p - float2(0.0, hgt), -_Angle);
                float ln = len * ((k2 == 0) ? 0.55 : 0.75);
                float u = head - 4.0 - qs.x;
                if (u >= 0.0 && u < ln)
                {
                    float hw = (1.0 - u / ln) * 2.4;
                    float dl = qs.y - ((k2 == 0) ? -2.0 : 2.0);
                    if (abs(dl) < hw) res = (dl < -hw * 0.35) ? float4(_StreakEdge.rgb, 1.0) : float4(_StreakCore.rgb, 1.0);
                }
            }
        }
        float2 qc = z5rot(p - float2(0.0, 13.0), -_Angle);
        float lnC = len * 1.05;
        float uC = head - 2.0 - qc.x;
        if (lnC > 1.0 && uC >= -3.0 && uC < lnC)
        {
            float tt = z5sat(uC / lnC);
            float hwC = (uC < 0.0) ? (3.0 + uC) * 1.9 : 5.5 * pow(1.0 - tt, 0.7) + 0.6;
            float nz = z5vnoise(float2(qc.x * 0.22 - t * 18.0, qc.y * 0.45 + 3.0));
            float edge = hwC * (0.8 + 0.4 * nz);
            float dlc = abs(qc.y);
            bool keep = !(tt > 0.5 && nz < (tt - 0.35) * 1.3);
            if (dlc < edge && keep)
            {
                float r = dlc / max(edge, 0.01);
                bool core = (r < 0.45 && tt < 0.8);
                float3 cc = _StreakRim.rgb;
                if (r < 0.75) cc = _StreakMid.rgb;
                if (core) cc = _StreakWarm.rgb;
                if (r < 0.2 && tt < 0.3) cc = _StreakHot.rgb;
                if (_Layer > 0.5) { if (core) res = float4(min(_StreakWarm.rgb * _GlowGain * 0.5, float3(_GlowCap, _GlowCap, _GlowCap)), 1.0); }
                else res = float4(cc, 1.0);
            }
        }
    }
    // stamps (later along the path draws on top)
    for (int i = 0; i < 10; i++)
    {
        float fi = float(i);
        if (fi < _StampN)
        {
            float h1 = z5hash(float2(fi, _Seed * 11.0 + 1.0)), h2 = z5hash(float2(fi * 1.7, _Seed * 5.0 + 3.0));
            float sp = L * (fi + 0.3 + 0.4 * h1) / _StampN;
            float2 sw = float2(sp, (h2 - 0.5) * _Width * 0.7);
            float2 o = floor(z5rot(sw, _Angle) + float2(0.5, 0.5));
            float age = z5step(t) - (_T0 + _DashDur * sp / L) - 0.02 * h1;
            float dur = _StampSeq.y / max(_StampSeq.z, 0.01);
            if (age >= 0.0 && age < dur)
            {
                float v = floor(z5hash(float2(fi * 3.3, _Seed * 7.0 + 5.0)) * _StampSeq.w);
                float cell = _StampSeq.x + v * _StampSeq.y + min(floor(age * _StampSeq.z + 0.001), _StampSeq.y - 1.0);
                float2 c = float2(floor(p.x - o.x) + _Pivot.x, _Pivot.y - 1.0 - floor(p.y - o.y));
                float4 s4 = z5shade(cell, c, w, t, fade);
                if (s4.a > 0.5) res = s4;
            }
        }
    }
    return res;
}
// mode 2 (v5 batch A): RING STAMPS. One small hand-drawn cell stamped _Count times along an arc of _Arc degrees centred on
// _Angle at the live radius _Radius (pixel size never scales, only the positions do), y squashed by _RingSq (0 = use _GroundSq),
// lifted _RingLift px. _RingIn px of inward travel over _RingT s (closing ticks). Stamps pop in one after another (_RingStag s).
// _Dirs 8 picks the drawn orientation variant per stamp from its own angle (cells + variant x _DirStride).
// _RingMax > 0: fixed spacing (_Arc / (_RingMax - 1)) centred on _Angle, so a growing _Count (stacks) adds pips at the ends.
float4 z5ring(float2 p, float2 w, float t)
{
    float4 res = float4(0.0, 0.0, 0.0, 0.0);
    float N = (_Count > 0.5) ? floor(_Count + 0.5) : floor(_Arc / 24.0) + 1.0;
    float full = (_Arc > 359.0) ? 1.0 : 0.0;
    float stepA = (_RingMax > 1.5) ? _Arc / (_RingMax - 1.0) : ((full > 0.5) ? _Arc / max(N, 1.0) : _Arc / max(N - 1.0, 1.0));
    float a0 = -stepA * (N - 1.0) * 0.5;
    float sq = (_RingSq > 0.001) ? _RingSq : max(_GroundSq, 0.05);
    float rr = _Radius + _RingIn * (1.0 - z5sat(t / max(_RingT, 0.01)));
    float fade = z5fade(t);
    for (int i = 0; i < 16; i++)
    {
        float fi = float(i);
        if (fi < N)
        {
            float ti = t - fi * _RingStag;
            float cell = z5seq(max(ti, 0.0));
            if (ti >= 0.0 && cell > -0.5)
            {
                float ai = _Angle + radians(a0 + fi * stepA);
                float2 o = floor(float2(cos(ai) * rr, sin(ai) * rr * sq + _RingLift) + float2(0.5, 0.5));
                float var = 0.0;
                if (_Dirs > 7.5) var = z5mod(floor(ai / 0.7853982 + 0.5), 8.0) * _DirStride;
                float2 c = float2(floor(p.x - o.x) + _Pivot.x, _Pivot.y - 1.0 - floor(p.y - o.y));
                float4 s4 = z5shade(cell + var, c, w, ti, fade);
                if (s4.a > 0.5) res = s4;
            }
        }
    }
    return res;
}
// mode 3 (v5 batch B): MOUNTAIN-SPLITTER FISSURE along _Angle. The crack opens in _WaveN jumps _WaveGap s apart (a hand-drawn
// kick stamp at each wave), holds for _GroundDur s while it builds (core heat rises crimson -> rust -> warm, the side lips at
// +-_Width/2 bulge up, hairline branches creep out, tremor crumbs hop), then ERUPTS at _WaveGap x (_WaveN - 1) + _GroundDur:
// the crack widens, the core flashes for 0.25 s and _SpireN hand-drawn rock spires burst up along the line, staggered by distance.
// Pixel art never rotates: stamps are upright, only their positions follow the aim. Hook _Fade dissolves everything.
float4 z5stampAt(float2 p, float2 o, float cell, float2 w, float t, float fade)
{
    float2 c = float2(floor(p.x - o.x) + _Pivot.x, _Pivot.y - 1.0 - floor(p.y - o.y));
    return z5shade(cell, c, w, t, fade);
}
float4 z5fissure(float2 p, float2 w, float t)
{
    float L = max(_Length, 1.0); float N = max(_WaveN, 1.0); float gap = max(_WaveGap, 0.01);
    float tLast = gap * (N - 1.0); float tE = tLast + _GroundDur; float er = t - tE;
    float fade = _Fade;
    float4 res = float4(0.0, 0.0, 0.0, 0.0);
    if (t < 0.0) return res;
    float2 q = z5rot(p, -_Angle);
    float kq = floor(t / gap); float fr = z5sat((t - kq * gap) / 0.05);
    float reach = L * min((min(kq, N - 1.0) + fr) / N, 1.0);
    float hold = z5sat((t - tLast) / max(_GroundDur, 0.01));
    float pre = (er < 0.0) ? z5sat((er + 1.5) / 1.5) : 0.0;                 // batch C: the last 1.5 s of the hold builds up harder
    bool spOnly = _SpireIdx > -0.5;                                          // batch C: >= 0 = this quad draws ONLY spire _SpireIdx
    float y0 = (z5vnoise(float2(q.x * 0.07, 3.1 + _Seed * 5.0)) - 0.5) * 7.0 + (z5vnoise(float2(q.x * 0.31, 8.0)) - 0.5) * 2.0;
    float d = q.y - y0; float ad = abs(d);
    float taper = z5sat(q.x / 10.0) * z5sat((reach - q.x) / 14.0);
    float burst = (er > 0.0) ? z5sat(er / 0.1) : 0.0;
    float hw = (0.6 + 1.7 * taper) * (1.0 + 0.5 * hold + 0.35 * pre + 1.1 * burst);
    float heat = hold * hold * (0.8 + 0.2 * sin(t * (9.0 + 16.0 * pre) + q.x * 0.15)) * (0.45 + 0.55 * z5vnoise(float2(q.x * 0.09 - t * 0.6, 21.0)));   // hot pockets, not a lava river
    heat = max(heat, pre * pre * (0.62 + 0.38 * sin(t * 25.0 + q.x * 0.3)));     // last 1.5 s: the whole line pulses faster and hotter
    if (er > 0.0) heat = (er < 0.25) ? 1.0 : max(0.0, 1.0 - (er - 0.25) / 0.7) * 0.7;
    bool alive = fade < z5hash(floor(p) + float2(4.0, _Seed * 3.0));
    if (!spOnly && q.x > 0.0 && q.x < reach && alive)
    {
        if (ad < hw)
        {
            float3 cc = _CrackInk.rgb; float em = 0.0;
            if (ad < hw * 0.55 && heat > 0.12) { cc = _StreakRim.rgb; em = 0.25; }
            if (ad < hw * 0.45 && heat > 0.5) { cc = _StreakMid.rgb; em = 0.4; }
            if (ad < hw * 0.3 && heat > 0.82) { cc = _StreakWarm.rgb; em = 0.6; }
            if (_Layer > 0.5) { float e2 = min(em * heat * _GlowGain, _GlowCap); if (e2 > 0.02) res = float4(cc * e2, 1.0); }
            else res = float4(cc, 1.0);
        }
        else if (_Layer < 0.5)
        {
            if (d > 0.0 && ad < hw + 1.6) res = float4(_TrailDark.rgb, 1.0);            // far wall seen into the crack
            else if (d < 0.0 && ad < hw + 1.0) res = float4(_TrailLip.rgb, 1.0);        // near lip, lit
        }
    }
    if (!spOnly && _Layer < 0.5 && alive)
    {
        // batch C: ground mounds swell where each spire will burst (last 1.5 s): lit top, crease rim, ink split
        for (int b = 0; b < 14; b++)
        {
            float fb = float(b);
            if (fb < _SpireN && pre > 0.0)
            {
                float hb5 = z5hash(float2(fb, _Seed * 3.0 + 9.0));
                float spb = L * (fb + 0.3 + 0.4 * hb5) / _SpireN;
                float yyb = (z5vnoise(float2(spb * 0.07, 3.1 + _Seed * 5.0)) - 0.5) * 7.0 + ((z5mod(fb, 2.0) < 0.5) ? -2.0 : 2.0);
                float2 ob = floor(z5rot(float2(spb, yyb), _Angle) + float2(0.5, 0.5));
                float2 dp = floor(p) + float2(0.5, 0.5) - ob;
                float rx = 2.0 + 4.0 * pre; float e = length(float2(dp.x / rx, dp.y / (rx * 0.6)));
                if (e < 1.0)
                {
                    if (abs(dp.x) < 0.6 && e < 0.8 && pre > 0.4) res = float4(_CrackInk.rgb, 1.0);
                    else if (dp.y > 0.0 && e < 0.85) res = float4(_TrailLip.rgb, 1.0);
                    else res = float4(_CrackRidge.rgb, 1.0);
                }
            }
        }
        // side lips: the ground bulges at +-_Width/2 through the hold (broken creases with a lit top), gone after the erupt crumbles
        for (int k = 0; k < 2; k++)
        {
            float side = (k == 0) ? -1.0 : 1.0;
            float lat = side * _Width * 0.5 * (0.55 + 0.45 * hold) + (z5vnoise(float2(q.x * 0.1, 11.0 + side * 4.0)) - 0.5) * 3.0;
            float dr = q.y - y0 - lat;
            bool on = (hold > 0.2) && (q.x > 8.0) && (q.x < reach - 8.0) && (er < 0.45) && (z5vnoise(float2(q.x * 0.16, side * 9.0 + 2.0)) > 0.62 - 0.3 * hold);
            if (on)
            {
                if (abs(dr) < 0.5) res = float4(_CrackRidge.rgb, 1.0);
                else if (dr >= 0.5 && dr < 1.5 && res.a < 0.5) res = float4(_TrailLip.rgb, 1.0);
            }
        }
        // hairline branches creep out of the crack during the hold
        float sI = floor(q.x / 15.0); float hb = z5hash(float2(sI, _Seed * 7.0 + 2.0));
        float u = q.x - sI * 15.0 - 3.0 - 6.0 * hb;
        float sg = (z5hash(float2(sI, 5.0)) > 0.5) ? 1.0 : -1.0;
        float blen = (3.0 + 7.0 * hb) * z5sat((hold - 0.3 * hb) * 2.0);
        if (u >= 0.0 && u < blen && q.x < reach - 6.0 && abs(d - sg * (hw + u * 0.7)) < 0.55 && ad > hw) res = float4(_CrackInk.rgb, 1.0);
    }
    // wave kicks: 3 per wave, at the wave's stretch of the line
    for (int i = 0; i < 24 && !spOnly; i++)
    {
        float fi = float(i); float wv = floor(fi / 3.0); float j = fi - wv * 3.0;
        if (wv < N)
        {
            float h1 = z5hash(float2(fi, _Seed * 11.0 + 1.0)), h2 = z5hash(float2(fi * 1.7, _Seed * 5.0 + 3.0));
            float sp = L * (wv + 0.2 + 0.3 * j + 0.1 * h1) / N;
            float age = t - (wv * gap + 0.02 * j);
            float dur = _SeqK.y / max(_SeqK.z, 0.01);
            if (age >= 0.0 && age < dur)
            {
                float yy = (z5vnoise(float2(sp * 0.07, 3.1 + _Seed * 5.0)) - 0.5) * 7.0 + (h2 - 0.5) * 6.0;
                float2 o = floor(z5rot(float2(sp, yy), _Angle) + float2(0.5, 0.5));
                float cell = _SeqK.x + floor(h2 * _SeqK.w) * _SeqK.y + min(floor(age * _SeqK.z + 0.001), _SeqK.y - 1.0);
                float4 s4 = z5stampAt(p, o, cell, w, age, fade);
                if (s4.a > 0.5) res = s4;
            }
        }
    }
    // tremor crumbs through the hold (4 slots)
    for (int m = 0; m < 4 && !spOnly; m++)
    {
        float fm = float(m);
        float tt = t - tLast - 0.3 - fm * 0.11;
        if (tt > 0.0 && er < 0.0)
        {
            float cl = (er > -1.5) ? 0.3 : 0.45;                              // crumbs hop faster in the last 1.5 s
            float cyc = floor(tt / cl); float age = tt - cyc * cl;
            float h3 = z5hash(float2(cyc, fm + _Seed * 13.0)), h4 = z5hash(float2(cyc * 1.3, fm + 7.0));
            float sp = L * (0.06 + 0.88 * h3);
            float yy = (z5vnoise(float2(sp * 0.07, 3.1 + _Seed * 5.0)) - 0.5) * 7.0 + (h4 - 0.5) * _Width * 0.8;
            float dur = _SeqT.y / max(_SeqT.z, 0.01);
            if (age < dur && hold > 0.08 + 0.25 * h4)
            {
                float2 o = floor(z5rot(float2(sp, yy), _Angle) + float2(0.5, 0.5));
                float cell = _SeqT.x + min(floor(age * _SeqT.z + 0.001), _SeqT.y - 1.0);
                float4 s4 = z5stampAt(p, o, cell, w, age, fade);
                if (s4.a > 0.5) res = s4;
            }
        }
    }
    // erupt spires, staggered by distance (the burst runs down the line in 0.15 s)
    for (int n = 0; n < 14; n++)
    {
        float fn = float(n);
        bool want = (_SpireIdx < -1.5) || (spOnly && abs(fn - _SpireIdx) < 0.5);    // -2 legacy all, -1 ground only, i = only spire i
        if (fn < _SpireN && er > -0.2 && want)
        {
            float h5 = z5hash(float2(fn, _Seed * 3.0 + 9.0));
            float sp = L * (fn + 0.3 + 0.4 * h5) / _SpireN;
            float age = er - 0.15 * sp / L;
            float dur = _SeqE.y / max(_SeqE.z, 0.01);
            if (age >= 0.0 && age < dur)
            {
                float yy = (z5vnoise(float2(sp * 0.07, 3.1 + _Seed * 5.0)) - 0.5) * 7.0 + ((z5mod(fn, 2.0) < 0.5) ? -2.0 : 2.0);
                float2 o = floor(z5rot(float2(sp, yy), _Angle) + float2(0.5, 0.5));
                float cell = _SeqE.x + floor(h5 * _SeqE.w) * _SeqE.y + min(floor(age * _SeqE.z + 0.001), _SeqE.y - 1.0);
                float4 s4 = z5stampAt(p, o, cell, w, age, fade);
                if (s4.a > 0.5) res = s4;
            }
        }
    }
    return res;
}
float4 ZFX_Frag(float2 p, float2 w)
{
    float t = z5step(_FxTime);
    float4 r = float4(0.0, 0.0, 0.0, 0.0);
#ifdef ZS6_SUNDER_V6
    if (_SunderV6 > 0.5) r = zs6Frag(p, _FxTime);   // t1960 HF-4 v6 Sundering (zone: _FxTime = z.t - z.delay >= 0; t < 0 plays the tell)
    else
#endif
    if (_Mode > 2.5) r = z5fissure(p, w, t);
    else if (_Mode > 1.5) r = z5ring(p, w, t);
    else if (_Mode > 0.5) r = z5trail(p, w, t);
    else r = z5sheet(p, w, t);
    return r;
}
