// Xingtian kit v5g: TOTEM FX around the Hellord Art v4 totem bodies (Headless Warrior chop, Earthshaker stomp, rise, crumble).
// The ART is hand-drawn pixel masks/strips/flipbooks (Resources/XingtianFX/XTF5_Totem{Strips,Ground,Bits,Puffs}*.png, drawn in code by
// _gen5/art_totems6.py, no image generator). This shader does the visible motion work on that art:
//   - mode 1 SWING ARC: a hand-drawn smear strip wrapped on the axe's swing arc, shoulder -> the struck demon (live, clamped to range)
//   - mode 2 SHOCK FRONT: a hand-drawn dust-wall strip wrapped round the live-radius oval and extruded upward, racing out (ease-out)
//   - mode 3 GROUND DECAL: a hand-drawn crack/scar decal revealed by the front, cracks glow hot and cool through an Endesga ramp,
//            a hot pulse flows outward along the cracks (B = radius), heat shimmer, noise erosion
//   - mode 6 PATH SWING (v5h.1): the same streak strip along Hellord Art's measured hook-tip path (clip f1 -> f3) per body row,
//     bent onto the live target by the hook (8 points _PathA-D). Follows the drawn blade frame by frame. See z8path.
//   - mode 5 DIRECTIONAL SWING (v5h): the hand-drawn streak strip mapped on a 3D swing arc projected to the screen. The swing plane
//            contains the attack direction (any angle) and is rolled per direction; the arc is solved so the head lands on the
//            struck demon; shape and timing come from a per-direction table row (_Arc, _ArcR, _ArcT) the hook passes in
//   - v5i mode 7 HEAVY SLASH (procedural crescent on the mode-6 path), mode 8 GROUND IMPACT (procedural crack fan + low dust puffs),
//     mode 4 + _Flash: contact flash star. See the v5i block above ZFX_Frag.
//   - mode 0 FLIPBOOK: rotated to the swing tangent in 22.5 deg steps or mirrored, live-scaled
//   - every mode: dust texels (data A = 128) are warped by animated value noise (1 px, pixel-snapped, only onto dust) and erode with
//     boiling noise + Bayer dither; solid texels erode along the painted order; capped additive glow from painted weights only
//   - optional stamps on top: dust columns at the ring (front / back half split for sorting) and ballistic scatter (chunks, clods, drops)
// Data atlas: R glow weight, G erosion order (0 goes first), B flow coordinate, A coverage (255 solid, 128 dust).
// Same source compiles as GLSL for the MOCKUP (portable subset: float literals with a point, no scalar->vector broadcasts, no arrays).
#ifndef ZFX_GLSL
  #define ZCONST static const
  #define ZTEX(t, uv) tex2Dlod(t, float4((uv), 0.0, 0.0))
#endif
float z6mod(float x, float y) { return x - y * floor(x / y); }
float z6sat(float x) { return clamp(x, 0.0, 1.0); }
float2 z6rot(float2 v, float a) { float c = cos(a), s = sin(a); return float2(c * v.x - s * v.y, s * v.x + c * v.y); }
float z6hash(float2 p)
{
    float3 q = frac(float3(p.x, p.y, p.x) * 0.1031);
    q += dot(q, float3(q.y, q.z, q.x) + 33.33);
    return frac((q.x + q.y) * q.z);
}
float z6vnoise(float2 p)
{
    float2 i = floor(p); float2 f = p - i; f = f * f * (float2(3.0, 3.0) - 2.0 * f);
    float a = z6hash(i), b = z6hash(i + float2(1.0, 0.0)), c = z6hash(i + float2(0.0, 1.0)), d = z6hash(i + float2(1.0, 1.0));
    return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
}
float z6bayer(float2 p)
{
    float x = z6mod(floor(p.x), 4.0), y = z6mod(floor(p.y), 4.0);
    float a = z6mod(x, 2.0), b = z6mod(y, 2.0), c = floor(x * 0.5), d = floor(y * 0.5);
    float s2 = (b < 0.5) ? ((a < 0.5) ? 0.0 : 2.0) : ((a < 0.5) ? 3.0 : 1.0);
    float s1 = (d < 0.5) ? ((c < 0.5) ? 0.0 : 2.0) : ((c < 0.5) ? 3.0 : 1.0);
    return (s2 * 4.0 + s1) / 16.0 - 0.46875;
}
// texel c (y down from the cell top) of cell `cell` in an atlas atl = (w, h, cell w, cell h) with `cols` cells per row; 0 outside
float4 z6tex(sampler2D t, float4 atl, float cols, float cell, float2 c)
{
    if (c.x < 0.0 || c.y < 0.0 || c.x > atl.z - 0.5 || c.y > atl.w - 0.5) return float4(0.0, 0.0, 0.0, 0.0);
    float col = z6mod(cell, cols); float row = floor(cell / cols);
    float2 tx = float2(col * atl.z + floor(c.x) + 0.5, row * atl.w + floor(c.y) + 0.5);
    return ZTEX(t, float2(tx.x / atl.x, 1.0 - tx.y / atl.y));
}
float z6bcols() { return floor(_ColAtlas.x / max(_ColAtlas.z, 1.0) + 0.5); }
float z6scale() { return (_RefR > 0.5) ? 1.0 + _ScaleK * (clamp(_Radius / _RefR, 0.3, 4.0) - 1.0) : 1.0; }
// shock front: fraction of R reached at time t (ease-out cubic), and the time the front reaches fraction q
float z6front(float t) { float u = z6sat(t / max(_FrontT, 0.01)); return 1.0 - (1.0 - u) * (1.0 - u) * (1.0 - u); }
float z6arrive(float q) { q = z6sat(q); return (1.0 - pow(max(1.0 - q, 0.0), 0.3333333)) * _FrontT; }
float z6ero(float t) { float e = _Fade; if (_Erode.y > 0.0) e = max(e, z6sat((t - _Erode.x) / _Erode.y)); return e; }
float3 z6ramp(float h)
{
    float3 c = _Ramp0.rgb;
    if (h > 0.2) c = _Ramp1.rgb;
    if (h > 0.42) c = _Ramp2.rgb;
    if (h > 0.66) c = _Ramp3.rgb;
    if (h > 0.88) c = _Ramp4.rgb;
    return c;
}
// animated 1 px dust warp offset (pixel-snapped), world-anchored so neighbouring texels move together
float2 z6warpOff(float2 w, float t)
{
    float ax = z6vnoise(w * _Warp.y + float2(t * _Warp.z, 0.37 + _Seed * 9.0));
    float ay = z6vnoise(w * _Warp.y + float2(4.1 + _Seed * 5.0, t * _Warp.z * 0.7));
    return floor((float2(ax, ay) - float2(0.5, 0.5)) * 2.0 * _Warp.x + float2(0.5, 0.5));
}
// erosion, heat ramp and glow on one sampled texel. e = erosion progress, heat 0..1 (crack heat), glowK = glow multiplier
float4 z6finish(float4 col, float4 d, float2 w, float2 c, float t, float e, float heat, float glowK)
{
    bool dust = d.a < 0.75;
    if (e > 0.001)
    {
        float n = dust ? z6vnoise(c * 0.45 + float2(t * 1.9, -t * 1.3) + float2(_Seed * 17.0, 3.0))
                       : z6hash(floor(c * 0.5) + float2(_Seed * 31.0, 7.0));
        float v = d.g + (n - 0.5) * _Erode.z + z6bayer(w) * 0.1;
        float thr = e * 1.3 - 0.15;
        if (v < thr) return float4(0.0, 0.0, 0.0, 0.0);
        if (v < thr + 0.06 && _Layer < 0.5) col = float4(_EdgeCol.rgb, 1.0);
    }
    float hh = heat + z6bayer(w) * 0.1;
    if (_Layer > 0.5)
    {
        float em = min(d.r * glowK * _GlowGain, _GlowCap);
        if (em < 0.03) return float4(0.0, 0.0, 0.0, 0.0);
        float3 gc = (heat > 0.01) ? z6ramp(hh) : col.rgb;
        return float4(gc * em, 1.0);
    }
    if (heat > 0.22 && d.r > 0.3) col = float4(z6ramp(hh), 1.0);
    return float4(col.rgb, 1.0);
}
// ---- main-atlas sampling with the dust warp
float2 z6warpC(float cell, float2 c, float2 w, float t, float4 d, float force)
{
    if (_Warp.x <= 0.0) return c;
    if (d.a > 0.75 && force < 0.5) return c;
    float2 c2 = c + z6warpOff(w, t);
    float4 d2 = z6tex(_DataTex, _Atlas, _Cols, cell, c2);
    if (d2.a > 0.25 && ((d2.a < 0.75) == (d.a < 0.75))) return c2;
    return c;
}
float z6seq(float t)
{
    float dur = _Seq.y / max(_Seq.z, 0.01);
    if (t < dur) return _Seq.x + min(floor(t * _Seq.z + 0.001), _Seq.y - 1.0);
    if (_Seq.w > 0.5) return _Seq.x + _Seq.y - 1.0;
    return -1.0;
}
// mode 0: one flipbook at the pivot; turned to _Angle in 22.5 deg steps (_Dirs 1) or mirrored for left aims (_Dirs 2); live-scaled
float4 z6sheet(float2 p, float2 w, float t)
{
    float s = z6scale();
    float sy = s * ((_ArtSq > 0.01) ? (max(_GroundSq, 0.05) / _ArtSq) : 1.0);
    float2 q = p - float2(_Off.x, _Off.y);
    if (_Dirs > 1.5) { if (cos(_Angle) < -0.0001) q.x = -q.x; }
    else if (_Dirs > 0.5) { float a = floor(_Angle / 0.3926991 + 0.5) * 0.3926991; q = z6rot(q, -a); }
    float cell = z6seq(t);
    if (cell < -0.5) return float4(0.0, 0.0, 0.0, 0.0);
    float2 c = float2(floor(q.x / s) + _Pivot.x, _Pivot.y - 1.0 - floor(q.y / sy));
    float4 d = z6tex(_DataTex, _Atlas, _Cols, cell, c);
    if (d.a < 0.25) return float4(0.0, 0.0, 0.0, 0.0);
    c = z6warpC(cell, c, w, t, d, 0.0);
    d = z6tex(_DataTex, _Atlas, _Cols, cell, c);
    float4 col = z6tex(_FlipTex, _Atlas, _Cols, cell, c);
    float hot = z6sat(1.0 - t / 0.14);                     // the first frames' painted glow flashes hot (capped), then cools
    return z6finish(col, d, w, c, t, z6ero(t), d.r * hot * _Heat.w, 0.35 + 0.65 * hot);
}
// mode 1: SWING ARC, matched to the v4 body's chop: the TAIL starts where the guandao blade is drawn on frame 15 (over the head, on
// the back side: angle 90 deg + 34 deg toward the back, _Hit.w px from the swing centre), sweeps over the front and spirals out
// to the HEAD on the struck demon T = _Hit.xy (screen px from the totem feet, y up, clamped to the live range by the hook).
// Swing centre C = (5 px toward the facing side, _Hit.z) (raised for targets behind the totem). Faces like the body: left when T.x < 0.
// Strip: x = 0 head .. cell w - 1 tail, rows across the arc 1:1 px (the taper is painted).
float4 z6arc(float2 p, float2 w, float t)
{
    float face = (_Hit.x < 0.0) ? -1.0 : 1.0;
    float2 T = float2(_Hit.x, _Hit.y);
    float2 C = float2(5.0 * face, max(_Hit.z, T.y + 22.0));
    float2 V = T - C;
    float rhoE = max(length(V), 10.0);
    float te = atan2(V.y, V.x);
    float ts = 1.5707963 + face * 0.5934;
    float sw = clamp(z6mod(face * (ts - te), 6.2831853), 1.2, 2.45);   // at most ~140 deg of smear (snappy, never a full ring)
    float2 D = p - C;
    float r = length(D);
    float a = z6mod(face * (atan2(D.y, D.x) - te) + 0.06, 6.2831853) - 0.06;
    if (a > sw) return float4(0.0, 0.0, 0.0, 0.0);
    float u = z6sat(a / sw);
    float rho = lerp(rhoE, _Hit.w, u * u * (3.0 - 2.0 * u));
    float across = r - rho;
    float2 c = float2(floor(u * (_Atlas.z - 1.0) + 0.5), floor(_Atlas.w * 0.5 - across));
    float4 d = z6tex(_DataTex, _Atlas, _Cols, _Cell, c);
    if (d.a < 0.25) return float4(0.0, 0.0, 0.0, 0.0);
    c = z6warpC(_Cell, c, w, t, d, 0.0);
    d = z6tex(_DataTex, _Atlas, _Cols, _Cell, c);
    float4 col = z6tex(_FlipTex, _Atlas, _Cols, _Cell, c);
    float hot = z6sat(1.0 - t / 0.1) * d.r * d.b * 0.75;   // the leading edge near the head flashes hot for the first step only
    return z6finish(col, d, w, c, t, z6ero(t), hot, 1.0 - 0.6 * z6sat(t / 0.2));
}
// mode 2: SHOCK FRONT dust wall. The two hand-drawn wall strips alternate round the oval (lobe size stays 1:1 px: the repeat count
// follows the circumference), extruded upward from a thin ground ring at the front radius. The wall grows in, churns (warp), keeps
// rolling outward a little after the front stops, and erodes tops-first.
float4 z6wall(float2 p, float2 w, float t)
{
    float sq = max(_GroundSq, 0.05);
    float R = max(_Radius, 4.0);
    float rf = R * (z6front(t) + 0.07 * z6sat((t - _FrontT) / 0.9));
    if (rf < 2.0) return float4(0.0, 0.0, 0.0, 0.0);
    float Hs = _Atlas.w;
    float hs = _Band.z * z6sat(0.35 + t / 0.1);
    float nrep = max(3.0, floor(6.2831853 * rf / _Atlas.z + 0.5));
    float thick = 2.0 + _Band.y * R * 0.1;
    float4 res = float4(0.0, 0.0, 0.0, 0.0);
    for (int k = 0; k < 26; k++)
    {
        float fk = float(k);
        if (fk < Hs * hs && res.a < 0.5)
        {
            float2 g = float2(p.x, (p.y - fk) / sq);
            float dep = rf - length(g);
            if (dep >= -1.0 && dep < thick)
            {
                float th = atan2(g.y, g.x);
                float uu = z6mod(th / 6.2831853 * nrep + _Seed * 7.0, nrep);
                float cell = _Cell + z6mod(floor(uu), 2.0);
                float2 c = float2(floor(frac(uu) * _Atlas.z), Hs - 1.0 - floor(fk / hs));
                float4 d = z6tex(_DataTex, _Atlas, _Cols, cell, c);
                if (d.a > 0.25)
                {
                    c = z6warpC(cell, c, w, t, d, 0.0);
                    d = z6tex(_DataTex, _Atlas, _Cols, cell, c);
                    float4 col = z6tex(_FlipTex, _Atlas, _Cols, cell, c);
                    float4 s4 = z6finish(col, d, w, c, t, z6ero(t), 0.0, 0.0);
                    if (s4.a > 0.5) res = s4;
                }
            }
        }
    }
    return res;
}
// mode 3: GROUND DECAL (drawn squashed _ArtSq at _RefR): revealed by the front (B = radius / RefR / 1.2), cracks glow at the front,
// cool through the Endesga ramp, a hot pulse flows out along them, hot texels shimmer 1 px, then everything erodes tips-first.
float4 z6decal(float2 p, float2 w, float t)
{
    float s = z6scale();
    float sq = max(_GroundSq, 0.05);
    float2 g = float2(p.x, p.y / sq);
    if (_Dirs > 1.5) { if (cos(_Angle) < -0.0001) g.x = -g.x; }
    else if (_Dirs > 0.5)
    {
        float ag = atan2(sin(_Angle) / sq, cos(_Angle));
        ag = floor(ag / 0.3926991 + 0.5) * 0.3926991;
        g = z6rot(g, -ag);
    }
    float as = (_ArtSq > 0.01) ? _ArtSq : 1.0;
    float2 c = float2(floor(g.x / s) + _Pivot.x, _Pivot.y - 1.0 - floor(g.y * as / s));
    float4 d = z6tex(_DataTex, _Atlas, _Cols, _Cell, c);
    if (d.a < 0.25) return float4(0.0, 0.0, 0.0, 0.0);
    float rq = d.b * 1.2;
    float age = t - z6arrive(rq);
    if (age < 0.0) return float4(0.0, 0.0, 0.0, 0.0);
    float heat = 0.0;
    if (_Heat.y > 0.0)
    {
        float h0 = (age < _Heat.x) ? 1.0 : z6sat(1.0 - (age - _Heat.x) / _Heat.y);
        float pp = (t - _FrontT * 0.6) * _Heat.z;
        float pulse = z6sat(1.0 - abs(rq - pp) / 0.14) * _Heat.w * z6sat(1.2 - pp);
        heat = max(h0 * h0, pulse) * d.r;
    }
    c = z6warpC(_Cell, c, w, t, d, (heat > 0.45) ? 1.0 : 0.0);
    d = z6tex(_DataTex, _Atlas, _Cols, _Cell, c);
    float4 col = z6tex(_FlipTex, _Atlas, _Cols, _Cell, c);
    return z6finish(col, d, w, c, t, z6ero(t), heat, heat);
}
// ---- Bits atlas stamps (columns, scatter); pivot = (cell w / 2, cell h - 3)
float4 z6bit(float cell, float2 c, float2 w, float t, float e)
{
    float4 d = z6tex(_BitsData, _ColAtlas, z6bcols(), cell, c);
    if (d.a < 0.25) return float4(0.0, 0.0, 0.0, 0.0);
    if (d.a < 0.75 && _Warp.x > 0.0)
    {
        float2 c2 = c + z6warpOff(w, t);
        float4 d2 = z6tex(_BitsData, _ColAtlas, z6bcols(), cell, c2);
        if (d2.a > 0.25 && d2.a < 0.75) { c = c2; d = d2; }
    }
    float4 col = z6tex(_BitsTex, _ColAtlas, z6bcols(), cell, c);
    return z6finish(col, d, w, c, t, e, 0.0, 0.0);
}
// dust columns where the front passes (PoE2 Earthquake / D2 Shock Wave). hsel: 1 = only the front half (sorts over), -1 = back half
float4 z6columns(float2 p, float2 w, float t, float hsel)
{
    float4 res = float4(0.0, 0.0, 0.0, 0.0);
    float sq = max(_GroundSq, 0.05); float R = max(_Radius, 4.0);
    float px = floor(_ColAtlas.z * 0.5), py = _ColAtlas.w - 3.0;
    float bestY = 100000.0;
    for (int i = 0; i < 8; i++)
    {
        float fi = float(i);
        if (fi < _ColN)
        {
            float h1 = z6hash(float2(fi, _Seed * 13.0 + 2.0)), h2 = z6hash(float2(fi * 2.3, _Seed * 7.0 + 5.0));
            float a = _Seed * 6.2831853 + fi * 6.2831853 / _ColN + (h1 - 0.5) * 0.5;
            bool front = sin(a) < 0.0;
            bool want = (hsel > 0.5) ? front : ((hsel < -0.5) ? !front : true);
            if (want)
            {
                float rr = R * (0.84 + 0.12 * h2);
                float age = t - z6arrive(rr / R) - 0.03 * h1;
                float dur = _ColSeq.y / max(_ColSeq.z, 0.01);
                float2 o = floor(float2(cos(a) * rr, sin(a) * rr * sq) + float2(0.5, 0.5));
                if (age >= 0.0 && age < dur && o.y < bestY)
                {
                    float cell = _ColSeq.x + floor(h2 * _ColSeq.w) * _ColSeq.y + min(floor(age * _ColSeq.z + 0.001), _ColSeq.y - 1.0);
                    float2 c = float2(floor(p.x - o.x) + px, py - 1.0 - floor(p.y - o.y));
                    float4 s4 = z6bit(cell, c, w, t, z6sat((age - dur * 0.4) / (dur * 0.6)));
                    if (s4.a > 0.5) { res = s4; bestY = o.y; }
                }
            }
        }
    }
    return res;
}
// ballistic scatter: chunks / clods (+ every 3rd a blood drop with _ScAlt) thrown from _ScR.x R to _ScR.y.._ScR.z R inside the cone,
// one small bounce, rest, erode. 1 px contact shadow while airborne.
float4 z6scatter(float2 p, float2 w, float t)
{
    float4 res = float4(0.0, 0.0, 0.0, 0.0);
    float sq = max(_GroundSq, 0.05); float R = max(_Radius, 4.0);
    float px = floor(_ColAtlas.z * 0.5), py = _ColAtlas.w - 3.0;
    float bestY = 100000.0;
    for (int i = 0; i < 16; i++)
    {
        float fi = float(i);
        if (fi < _ScN)
        {
            float h1 = z6hash(float2(fi, _Seed * 11.0 + 1.0)), h2 = z6hash(float2(fi * 1.7, _Seed * 5.0 + 3.0));
            float h3 = z6hash(float2(fi * 3.1, _Seed * 3.0 + 7.0)), h4 = z6hash(float2(fi * 0.7, _Seed * 9.0 + 2.0));
            float h5 = z6hash(float2(fi * 2.9, _Seed * 2.0 + 4.0)), h6 = z6hash(float2(fi * 4.3, _Seed * 6.0 + 8.0));
            float a = (_ScCone.y > 3.1) ? (_Seed * 6.2831853 + (fi + 0.7 * h1) / _ScN * 6.2831853)
                                        : (((_ScCone.z > 0.5) ? _ScCone.w : _Angle) + _ScCone.x + (h1 - 0.5) * 2.0 * _ScCone.y);
            float2 dir = float2(cos(a), sin(a));
            float r0 = R * _ScR.x, r1 = R * (_ScR.y + (_ScR.z - _ScR.y) * h2);
            float age = t - (_ScT.x + (_ScT.y - _ScT.x) * h3);
            float ft = _ScT.z * (0.75 + 0.5 * h4);
            bool front = dir.y < 0.0;
            bool want = (_Half > 0.5) ? front : ((_Half < -0.5) ? !front : true);
            if (age >= 0.0 && want)
            {
                float u = z6sat(age / ft);
                float2 gp = dir * lerp(r0, r1, u);
                float z = _ScR.w * (0.55 + 0.6 * h5) * 4.0 * u * (1.0 - u);
                if (age > ft)
                {
                    float ub = z6sat((age - ft) / (ft * 0.35));
                    gp = dir * (r1 + R * 0.06 * ub);
                    z = _ScR.w * 0.16 * 4.0 * ub * (1.0 - ub);
                }
                float e = z6sat((age - ft * 1.35 - _ScT.w) / 0.25);
                float2 o = floor(float2(gp.x, gp.y * sq + z) + float2(0.5, 0.5));
                float2 og = floor(float2(gp.x, gp.y * sq) + float2(0.5, 0.5));
                bool alt = (_ScAlt.x > -0.5) && (z6mod(fi, (_ScAlt.y > 0.5) ? _ScAlt.y : 3.0) < 0.5);   // v5i: _ScAlt.y = every Nth (0 = 3)
                float cell = alt ? (_ScAlt.x + ((age < ft) ? 0.0 : 1.0))
                                 : (_ScSeq.x + floor(h6 * _ScSeq.w) * _ScSeq.y + ((age < ft) ? z6mod(floor(age * _ScSeq.z + h6 * 4.0), _ScSeq.y) : 0.0));
                if (e < 0.999 && o.y < bestY)
                {
                    float2 c = float2(floor(p.x - o.x) + px, py - 1.0 - floor(p.y - o.y));
                    float4 s4 = z6bit(cell, c, w, t, e);
                    if (s4.a > 0.5) { res = s4; bestY = o.y; }
                    else if (z > 2.5 && res.a < 0.5 && _Layer < 0.5 && abs(p.y - og.y - 0.5) < 0.6 && p.x - og.x > -1.6 && p.x - og.x < 1.6)
                        res = float4(_EdgeCol.rgb, 1.0);
                }
            }
        }
    }
    return res;
}
// ---- v5h mode 5: DIRECTIONAL SWING. Swing plane = attack direction th (ground angle to _Hit) + up, rolled by _Arc.w about th.
// The blade tip runs on a spiral in that plane from the start angle _Arc.x (radius _ArcR.x = where the body draws the blade on the
// apex frame) to the contact angle (radius solved so the tip hits the target at height _ArcR.y), then _Arc.y deg of follow-through.
// Projection = the game's: screen = (x, y * _GroundSq + z). The streak (atlas cell _Cell, row H/2 = tip path) follows the projected
// polyline (24 segments); its thickness shrinks where the plane is seen edge-on, so N / S swings read as a blur streak, not a band.
float3 z7pos(float s, float3 P, float3 f, float3 u2, float aS, float aE, float r0, float r1, float sc)
{
    float a = lerp(aS, aE, s);
    float k = z6sat(s / max(sc, 0.001)); k = k * k * (3.0 - 2.0 * k);
    float3 q = P + (f * cos(a) + u2 * sin(a)) * lerp(r0, r1, k);
    q.z = max(q.z, 0.0);
    return q;
}
float4 z7swing(float2 p, float2 w, float t)
{
    float sq = max(_GroundSq, 0.05);
    float2 G = float2(_Hit.x, _Hit.y / sq);
    float D = max(length(G), 4.0);
    float th = atan2(G.y, G.x);
    float3 f = float3(cos(th), sin(th), 0.0);
    float3 rt = float3(sin(th), -cos(th), 0.0);
    float roll = radians(_Arc.w);
    float3 u2 = rt * sin(roll) + float3(0.0, 0.0, cos(roll));
    float3 P = float3(0.0, 0.0, _Arc.z) + rt * _ArcR.w;                // shoulder: pivot height, optional side offset
    float3 T = float3(G.x, G.y, _ArcR.y);
    float3 V = T - P;
    float dn = dot(V, u2);
    float3 fp = V - u2 * dn; fp = fp / max(length(fp), 0.001);      // in-plane forward: the plane is yawed so the target lies in it
    float r1 = length(V);
    float aC = atan2(dn, dot(V, fp));
    float aS = radians(_Arc.x);
    float aE = aC - radians(_Arc.y);
    float span = max(aS - aE, 0.01);
    float sc = (aS - aC) / span;
    float r0 = max(_ArcR.x, 4.0);
    float ts = _ArcT.x - _ArcT.y;
    if (t < ts) return float4(0.0, 0.0, 0.0, 0.0);
    float trailS = radians(_ArcR.z) / span;
    float sh = 0.0; float st = 0.0;
    if (t < _ArcT.x) { float x = z6sat((t - ts) / max(_ArcT.y, 0.001)); sh = sc * pow(x, 1.5); st = max(0.0, sh - trailS); }
    else
    {
        float y = z6sat((t - _ArcT.x) / max(_ArcT.z, 0.001)); sh = sc + (1.0 - sc) * (1.0 - (1.0 - y) * (1.0 - y));
        float cy = z6sat((t - _ArcT.x) / max(_ArcT.w, 0.001)); st = lerp(max(0.0, sc - trailS), sh, pow(cy, 1.5));
    }
    if (sh - st < 0.1) return float4(0.0, 0.0, 0.0, 0.0);          // no lone head blob: the streak appears with some length
    float bd = 100000.0; float bs = 0.0; float bside = 1.0; float bfore = 1.0;
    for (int i = 0; i < 24; i++)
    {
        float s0 = max(float(i) / 24.0, st); float s1 = min(float(i + 1) / 24.0, sh);
        if (s1 > s0)
        {
            float3 q0 = z7pos(s0, P, fp, u2, aS, aE, r0, r1, sc); float3 q1 = z7pos(s1, P, fp, u2, aS, aE, r0, r1, sc);
            float2 A = float2(q0.x, q0.y * sq + q0.z); float2 B = float2(q1.x, q1.y * sq + q1.z);
            float2 AB = B - A; float l2 = max(dot(AB, AB), 0.0001);
            float hr = dot(p - A, AB) / l2; float h = z6sat(hr);
            float over = (hr - h) * sqrt(l2);
            bool cut = (h > 0.999 && s1 >= sh - 0.0001 && over > 0.75) || (h < 0.001 && s0 <= st + 0.0001 && over < -0.75);
            float2 Q = A + AB * h; float dd = length(p - Q);
            if (!cut && dd < bd)
            {
                bd = dd; bs = lerp(s0, s1, h);
                float a = lerp(aS, aE, bs); float3 n3 = fp * cos(a) + u2 * sin(a); float2 n2 = float2(n3.x, n3.y * sq + n3.z);
                bfore = length(n2); bside = (dot(p - Q, n2) >= 0.0) ? 1.0 : -1.0;
            }
        }
    }
    if (bd > _Atlas.w) return float4(0.0, 0.0, 0.0, 0.0);
    float thick = clamp(bfore, 0.45, 1.0) * z6scale();
    float x = (sh - bs) / max(trailS, 0.001) * (_Atlas.z - 1.0);
    if (x > _Atlas.z - 0.5) return float4(0.0, 0.0, 0.0, 0.0);
    float2 c = float2(floor(x + 0.5), floor(_Atlas.w * 0.5 - bside * bd / thick));
    float4 d = z6tex(_DataTex, _Atlas, _Cols, _Cell, c);
    if (d.a < 0.25) return float4(0.0, 0.0, 0.0, 0.0);
    c = z6warpC(_Cell, c, w, t, d, 0.0);
    d = z6tex(_DataTex, _Atlas, _Cols, _Cell, c);
    float4 col = z6tex(_FlipTex, _Atlas, _Cols, _Cell, c);
    float tk = t - _ArcT.x;
    float e = _Fade; if (_Erode.y > 0.0) e = max(e, z6sat((tk - _Erode.x) / _Erode.y));
    float hot = z6sat(1.0 - abs(tk) / 0.12) * d.r * d.b * 0.8;
    return z6finish(col, d, w, c, t, e, hot, 1.0 - 0.6 * z6sat(tk / 0.2));
}
// ---- mode 6 PATH SWING (v5h.1): Hellord Art's per-direction hook-tip path (clip f1 -> f3), bent by the hook onto the live target.
// 8 body-relative points (_PathA.._PathD, px, y up). P0..P6 = f1 -> strike at 1/3-frame steps (so the head follows the drawn blade
// frame by frame), P7 = follow-through end. Uniform Catmull-Rom through the points, the head moves linearly in point index with time.
float2 z8P(int i)
{
    if (i <= 0) return _PathA.xy;
    if (i == 1) return _PathA.zw;
    if (i == 2) return _PathB.xy;
    if (i == 3) return _PathB.zw;
    if (i == 4) return _PathC.xy;
    if (i == 5) return _PathC.zw;
    if (i == 6) return _PathD.xy;
    return _PathD.zw;
}
float2 z8pos(float s)
{
    float fs = clamp(s, 0.0, 6.9999);
    int i = int(floor(fs)); float u = fs - float(i);
    float2 p1 = z8P(i); float2 p2 = z8P(i + 1);
    float2 p0 = (i <= 0) ? (2.0 * p1 - p2) : z8P(i - 1);
    float2 p3 = (i >= 6) ? (2.0 * p2 - p1) : z8P(i + 2);
    float u2 = u * u; float u3 = u2 * u;
    return 0.5 * (2.0 * p1 + (p2 - p0) * u + (2.0 * p0 - 5.0 * p1 + 4.0 * p2 - p3) * u2 + (3.0 * p1 - p0 - 3.0 * p2 + p3) * u3);
}
float4 z8path(float2 p, float2 w, float t)
{
    float sk = _PathK.x; float trail = max(_PathK.y, 0.5);
    float ts = _ArcT.x - _ArcT.y;
    if (t < ts) return float4(0.0, 0.0, 0.0, 0.0);
    float sh = 0.0; float st = 0.0;
    if (t < _ArcT.x) { float x = z6sat((t - ts) / max(_ArcT.y, 0.001)); sh = sk * x; st = max(0.0, sh - trail); }
    else
    {
        float y = z6sat((t - _ArcT.x) / max(_ArcT.z, 0.001)); sh = sk + (7.0 - sk) * (1.0 - (1.0 - y) * (1.0 - y));
        float cy = z6sat((t - _ArcT.x) / max(_ArcT.w, 0.001)); st = lerp(max(0.0, sk - trail), sh, pow(cy, 1.5));
    }
    if (sh - st < 0.35) return float4(0.0, 0.0, 0.0, 0.0);          // no lone head blob
    float bd = 100000.0; float bs = 0.0; float bside = 1.0;
    for (int i = 0; i < 28; i++)
    {
        float s0 = max(float(i) * 0.25, st); float s1 = min(float(i + 1) * 0.25, sh);
        if (s1 > s0)
        {
            float2 A = z8pos(s0); float2 B = z8pos(s1);
            float2 AB = B - A; float l2 = max(dot(AB, AB), 0.0001);
            float hr = dot(p - A, AB) / l2; float h = z6sat(hr);
            float over = (hr - h) * sqrt(l2);
            bool cut = (h > 0.999 && s1 >= sh - 0.0001 && over > 0.75) || (h < 0.001 && s0 <= st + 0.0001 && over < -0.75);
            float2 Q = A + AB * h; float dd = length(p - Q);
            if (!cut && dd < bd)
            {
                bd = dd; bs = lerp(s0, s1, h);
                float2 n2 = float2(-AB.y, AB.x);
                bside = (dot(p - Q, n2) >= 0.0) ? 1.0 : -1.0;
            }
        }
    }
    float thick = max(_PathK.z, 0.25) * z6scale();
    if (bd > _Atlas.w * 0.5 * thick + 1.0) return float4(0.0, 0.0, 0.0, 0.0);
    float x = (sh - bs) / trail * (_Atlas.z - 1.0);
    if (x > _Atlas.z - 0.5) return float4(0.0, 0.0, 0.0, 0.0);
    float2 c = float2(floor(x + 0.5), floor(_Atlas.w * 0.5 - bside * bd / thick));
    if (c.y < 0.0 || c.y > _Atlas.w - 1.0) return float4(0.0, 0.0, 0.0, 0.0);
    float4 d = z6tex(_DataTex, _Atlas, _Cols, _Cell, c);
    if (d.a < 0.25) return float4(0.0, 0.0, 0.0, 0.0);
    c = z6warpC(_Cell, c, w, t, d, 0.0);
    d = z6tex(_DataTex, _Atlas, _Cols, _Cell, c);
    float4 col = z6tex(_FlipTex, _Atlas, _Cols, _Cell, c);
    float tk = t - _ArcT.x;
    float e = _Fade; if (_Erode.y > 0.0) e = max(e, z6sat((tk - _Erode.x) / _Erode.y));
    float hot = z6sat(1.0 - abs(tk) / 0.12) * d.r * d.b * 0.8;
    return z6finish(col, d, w, c, t, e, hot, 1.0 - 0.6 * z6sat(tk / 0.2));
}
// ======================================================================== v5i HEAVY CHOP (flagged: new modes 7 / 8, mode-4 flash only when
// _Flash.x > 0, scatter alt modulo only when _ScAlt.y > 0; every v5h material renders byte-for-byte the same).
// mode 7 HEAVY SLASH: the mode-6 path and timing, but the band is built in the shader (no strip texture): a crescent around Hellord Art's
// hook-tip path, half-width clamp(_Hv.x * R, _Hv.y, _Hv.z) px x the row width, thick on the OUTER side of the swing (the side away from
// the centre of curvature), thinner inside (_HvB.x), swelling just behind the head and tapering to _HvB.y at the tail. Colour = the
// Endesga ramp: a >= _HvB.w px hot rim on the outer edge, warm body, darker inside and down the tail, cooling after the strike; the edge
// breaks up with value noise, the tail and the late band dissolve with noise + Bayer dither (never an alpha fade).
float z9prof(float u)
{
    if (u < 0.18) { float k = u / 0.18; return lerp(0.5, 1.0, k * (2.0 - k)); }
    return lerp(1.0, _HvB.y, (u - 0.18) / 0.82);
}
float4 z9slash(float2 p, float2 w, float t)
{
    float sk = _PathK.x; float trail = max(_PathK.y, 0.5);
    float ts = _ArcT.x - _ArcT.y;
    if (t < ts) return float4(0.0, 0.0, 0.0, 0.0);
    float sh = 0.0; float st = 0.0;
    if (t < _ArcT.x) { float x = z6sat((t - ts) / max(_ArcT.y, 0.001)); sh = sk * x; st = max(0.0, sh - trail); }
    else
    {
        float y = z6sat((t - _ArcT.x) / max(_ArcT.z, 0.001)); sh = sk + (7.0 - sk) * (1.0 - (1.0 - y) * (1.0 - y));
        float cy = z6sat((t - _ArcT.x) / max(_ArcT.w, 0.001)); st = lerp(max(0.0, sk - trail), sh, pow(cy, 1.5));
    }
    if (sh - st < 0.35) return float4(0.0, 0.0, 0.0, 0.0);          // no lone head blob
    float bd = 100000.0; float bs = 0.0; float bside = 1.0;
    for (int i = 0; i < 28; i++)
    {
        float s0 = max(float(i) * 0.25, st); float s1 = min(float(i + 1) * 0.25, sh);
        if (s1 > s0)
        {
            float2 A = z8pos(s0); float2 B = z8pos(s1);
            float2 AB = B - A; float l2 = max(dot(AB, AB), 0.0001);
            float hr = dot(p - A, AB) / l2; float h = z6sat(hr);
            float over = (hr - h) * sqrt(l2);
            bool cut = (h > 0.999 && s1 >= sh - 0.0001 && over > 0.75) || (h < 0.001 && s0 <= st + 0.0001 && over < -0.75);
            float2 Q = A + AB * h; float dd = length(p - Q);
            if (!cut && dd < bd)
            {
                bd = dd; bs = lerp(s0, s1, h);
                float2 n2 = float2(-AB.y, AB.x);
                bside = (dot(p - Q, n2) >= 0.0) ? 1.0 : -1.0;
            }
        }
    }
    float hwM = clamp(_Hv.x * max(_Radius, 4.0), _Hv.y, _Hv.z) * max(_PathK.z, 0.25);
    hwM = hwM * lerp(0.35, 1.0, z6sat((sh - st) / trail));          // a short (catching-up) band thins out, never a blob
    if (bd > hwM + 2.0) return float4(0.0, 0.0, 0.0, 0.0);
    float u = z6sat((sh - bs) / max(sh - st, 0.001));               // 0 head .. 1 tail
    float2 pa = z8pos(max(bs - 0.3, 0.0)); float2 pb = z8pos(bs); float2 pc = z8pos(min(bs + 0.3, 6.999));
    float turn = (pb.x - pa.x) * (pc.y - pb.y) - (pb.y - pa.y) * (pc.x - pb.x);
    bool outer = (turn >= 0.0) ? (bside < 0.0) : (bside > 0.0);     // left turn: centre of curvature on the left, outer = right
    float hw = max(hwM * z9prof(u) * (outer ? 1.0 : _HvB.x), 1.5);  // >= 3 px across
    float nz = z6vnoise(float2(bs * 5.0 + _Seed * 17.0, (outer ? 3.0 : 9.0) + t * 6.0));
    float edge = hw * (1.0 - _HvB.z * nz * (0.25 + u));
    if (bd > max(edge, 1.5)) return float4(0.0, 0.0, 0.0, 0.0);
    float a = bd / max(edge, 0.001);
    float tk = t - _ArcT.x;
    float cool = z6sat((tk - _Hv.w) / 0.1);
    // erosion: the tail end always breaks into dithered noise; after the strike the whole band dissolves (edges + tail first)
    float bay = z6bayer(w);
    float en = z6vnoise(w * 0.34 + float2(_Seed * 13.0, t * 2.0));
    if (u > 0.68 && en + bay * 0.5 < (u - 0.68) / 0.32 * 1.1) return float4(0.0, 0.0, 0.0, 0.0);
    float e = _Fade; if (_Erode.y > 0.0) e = max(e, z6sat((tk - _Erode.x) / _Erode.y));
    float ord = (1.0 - u) * 0.65 + (1.0 - a) * 0.35;
    if (e > 0.001)
    {
        float v = ord + (en - 0.5) * _Erode.z + bay * 0.1;
        float thr = e * 1.3 - 0.15;
        if (v < thr) return float4(0.0, 0.0, 0.0, 0.0);
        if (v < thr + 0.06 && _Layer < 0.5) return float4(_EdgeCol.rgb, 1.0);
    }
    bool rim = outer && (edge - bd) < _HvB.w;
    float hv = rim ? 0.97 : (outer ? 0.76 : 0.6 - 0.2 * a);
    hv = hv - 0.42 * u - 0.38 * cool;
    if (_Layer > 0.5)
    {
        float gw = (rim ? 0.85 : 0.25) * (1.0 - cool) * (1.0 - u);
        float em = min(gw * _GlowGain, _GlowCap);
        if (em < 0.03) return float4(0.0, 0.0, 0.0, 0.0);
        return float4(z6ramp(hv + bay * 0.1) * em, 1.0);
    }
    if (hv + bay * 0.1 < 0.1) return float4(_EdgeCol.rgb, 1.0);
    return float4(z6ramp(hv + bay * 0.1), 1.0);
}
// mode 8 GROUND IMPACT at the struck demon's feet (ground tier, under sprites), aimed along _Angle (ground angle totem -> demon):
// a jagged crack fan built in the shader (main crack + 2 forward branches + 2 short back stubs, _Imp.z rays) that rips outward in
// _Imp.y s, glows hot on its lip and cools down the Endesga ramp, then erodes tips first; plus _ImpB.x small low dust puffs kicked
// forward (no plumes). Crack and puff sizes come from the live R; line width stays 3-4 px.
float2 z9scr(float2 f) { float2 g = z6rot(f, _Angle); return float2(g.x, g.y * max(_GroundSq, 0.05)); }
float2 z9rayP(float fi, float fj, float2 o, float2 dir, float len)
{
    float2 nrm = float2(-dir.y, dir.x);
    float off = (fj > 0.5) ? (z6hash(float2(fi * 3.7 + _Seed * 11.0, fj * 1.3)) - 0.5) * 2.0 * _Imp.w * (0.6 + 0.4 * fj / 4.0) : 0.0;
    return o + dir * (len * fj / 4.0) + nrm * off;
}
float4 z9impact(float2 p, float2 w, float t)
{
    float R = max(_Radius, 4.0);
    float bay = z6bayer(w);
    float2 O = float2(-_ImpC.x * R, 0.0);                             // crack origin, forward frame (x = attack direction, ground px)
    // ---- dust puffs (over the crack)
    for (int k = 0; k < 6; k++)
    {
        float fk = float(k);
        if (fk < _ImpB.x)
        {
            float h1 = z6hash(float2(fk, _Seed * 7.0 + 1.0)), h2 = z6hash(float2(fk * 1.9, _Seed * 3.0 + 4.0));
            float h3 = z6hash(float2(fk * 2.7, _Seed * 5.0 + 2.0)), h4 = z6hash(float2(fk * 0.9, _Seed * 9.0 + 6.0));
            float age = t - 0.025 * h3;
            float life = _ImpB.w * (0.8 + 0.4 * h4);
            if (age >= 0.0 && age < life)
            {
                float uu = age / life;
                float ang = (h1 - 0.5) * 2.0 * _ImpC.y + ((z6mod(fk, 2.0) > 0.5) ? (h2 - 0.5) * 0.8 : 0.0);
                float ee = 1.0 - (1.0 - uu) * (1.0 - uu);
                float2 fc = float2(cos(ang), sin(ang)) * (_ImpB.y * R * (0.45 + 0.55 * h2) * ee) + O + float2(0.06 * R, 0.0);
                float2 c = z9scr(fc) + float2(0.0, _ImpB.z * (0.4 + 0.6 * h3) * ee);
                float rad = (_ImpC.z + 0.03 * R) * (0.8 + 0.45 * h4) * (0.75 + 0.45 * uu);
                float2 q = p - floor(c + float2(0.5, 0.5));
                float lump = 0.82 + 0.36 * z6vnoise(float2(atan2(q.y, q.x) * 1.6 + fk * 5.0, t * 3.0 + h1 * 9.0));
                float dq = length(float2(q.x, q.y * 1.25));
                if (dq < rad * lump)
                {
                    float dn = z6vnoise(w * 0.33 + float2(fk * 7.0 + _Seed * 5.0, -t * 2.5));
                    float thr = 0.06 + uu * 1.05;
                    if (dn + bay * 0.25 >= thr)
                    {
                        if (_Layer > 0.5) return float4(0.0, 0.0, 0.0, 0.0);
                        if (dn + bay * 0.25 < thr + 0.08) return float4(_EdgeCol.rgb, 1.0);
                        return float4((q.y > rad * 0.15) ? _DustHi.rgb : _DustLo.rgb, 1.0);
                    }
                }
            }
        }
    }
    // ---- crack fan
    float L = _Imp.x * R;
    float2 d0 = float2(1.0, 0.0);
    float2 m1 = z9rayP(0.0, 1.0, O, d0, L);                           // branches leave the main crack at its first joint
    float best = 100000.0; float bS = 0.0; float bT = 0.0;
    for (int i = 0; i < 5; i++)
    {
        float fi = float(i);
        if (fi < _Imp.z)
        {
            float hb = z6hash(float2(fi * 5.1, _Seed * 13.0 + 3.0));
            float ang = 0.0; float len = L; float2 o = O; float t0 = 0.0;
            if (i == 1) { ang = 0.42 + 0.3 * hb; len = L * (0.5 + 0.15 * hb); o = m1; t0 = 0.3; }
            if (i == 2) { ang = -0.42 - 0.3 * hb; len = L * (0.45 + 0.15 * hb); o = m1; t0 = 0.3; }
            if (i == 3) { ang = 2.2 + 0.35 * hb; len = L * (0.22 + 0.08 * hb); }
            if (i == 4) { ang = -2.2 - 0.35 * hb; len = L * (0.2 + 0.08 * hb); }
            float2 dir = float2(cos(ang), sin(ang));
            for (int j = 0; j < 4; j++)
            {
                float fj = float(j);
                float2 A = z9scr(z9rayP(fi, fj, o, dir, len)); float2 B = z9scr(z9rayP(fi, fj + 1.0, o, dir, len));
                float2 AB = B - A; float l2 = max(dot(AB, AB), 0.0001);
                float h = z6sat(dot(p - A, AB) / l2);
                float dd = length(p - (A + AB * h));
                if (dd < best) { best = dd; bS = (fj + h) / 4.0; bT = t0 + bS * ((i == 0) ? 1.0 : 0.8); }
            }
        }
    }
    float core = lerp(1.3, 0.8, bS); float lip = lerp(2.3, 1.6, bS);   // ~4 px wide at the root, 3 px at the tips
    if (best > lip) return float4(0.0, 0.0, 0.0, 0.0);
    float arr = (1.0 - pow(max(1.0 - z6sat(bT), 0.0), 0.3333333)) * _Imp.y;   // reveal: ease-out rip
    float age = t - arr;
    if (age < 0.0) return float4(0.0, 0.0, 0.0, 0.0);
    float h0 = (age < _ImpT.x) ? 1.0 : z6sat(1.0 - (age - _ImpT.x) / max(_ImpT.y, 0.01));
    float e = _Fade; if (_ImpT.w > 0.0) e = max(e, z6sat((t - _ImpT.z) / _ImpT.w));
    if (e > 0.001)
    {
        float v = (1.0 - bS) * 0.75 + (z6hash(floor(w * 0.5) + float2(_Seed * 31.0, 7.0)) - 0.5) * 0.35 + bay * 0.1;
        if (v < e * 1.3 - 0.15) return float4(0.0, 0.0, 0.0, 0.0);
    }
    bool isCore = best < core;
    float hv = 0.2 + 0.78 * h0 * h0 - 0.25 * bS;
    if (_Layer > 0.5)
    {
        if (isCore || bS < 0.12) return float4(0.0, 0.0, 0.0, 0.0);   // lip only, never at the feet
        float em = min(h0 * h0 * 0.8 * _GlowGain, _GlowCap);
        if (em < 0.03) return float4(0.0, 0.0, 0.0, 0.0);
        return float4(z6ramp(hv + bay * 0.1) * em, 1.0);
    }
    // core: hot at the rip, cools down the ramp to the dark crack colour; rim: a warm broken-ground edge that darkens to _EdgeCol
    if (isCore) return float4((hv + bay * 0.1 > 0.3) ? z6ramp(hv + bay * 0.1) : _CrackCol.rgb, 1.0);
    return float4((h0 > 0.55) ? _Ramp1.rgb : _EdgeCol.rgb, 1.0);
}
// mode-4 add-on: CONTACT FLASH (Hit material, _Flash.x > 0): a brief 4-point star at the contact point (struck demon feet + _Flash.y px),
// long arms along the slash tangent (_Angle), 3 px wide, shrinking over _Flash.x s (2 steps at 30 fps). Glow twin capped as usual.
float4 z9flash(float2 p, float2 w, float t)
{
    if (t >= _Flash.x) return float4(0.0, 0.0, 0.0, 0.0);
    float u = t / max(_Flash.x, 0.001);
    float2 q = z6rot(p - float2(0.0, floor(_Flash.y + 0.5)), -_Angle);
    float L = (_Flash.z + _Flash.w * max(_Radius, 4.0)) * (1.0 - 0.4 * u);
    float ax = abs(q.x); float ay = abs(q.y);
    bool core = max(ax, ay) < 2.0;
    bool armX = ax < L && ay < 1.5;
    bool armY = ay < L * 0.55 && ax < 1.5;
    if (!(core || armX || armY)) return float4(0.0, 0.0, 0.0, 0.0);
    float bay = z6bayer(w);
    float fall = core ? 0.0 : (armX ? ax / L : ay / (L * 0.55));
    if (_Layer > 0.5)
    {
        float em = min((core ? 0.9 : 0.55) * (1.0 - fall) * (1.0 - 0.5 * u) * _GlowGain, _GlowCap);
        if (em < 0.03) return float4(0.0, 0.0, 0.0, 0.0);
        return float4(z6ramp(0.95) * em, 1.0);
    }
    if (core && u < 0.5) return float4(_FlashCol.rgb, 1.0);
    return float4(z6ramp(0.98 - 0.35 * fall - 0.3 * u + bay * 0.1), 1.0);
}
// ---- v5j mode 9 QUAKE GROUND (Earthshaker stomp, ground tier, under sprites; centred on the totem feet, sized from the live _Radius R,
// oval = ground px with y * _GroundSq). Three layers, all procedural (no texture):
//  1. RADIAL CRACKS: _Qk.x jagged rays (<= 12) from _QkB.x R out to (_Qk.y + _Qk.z * hash) R, 5 segments, +/- _Qk.w px jag, every other
//     ray may branch at its 2nd joint (_QkB.y); a few segments are left out (en-echelon gaps). They rip out WITH the shock front
//     (z6arrive), glow hot on the lip for _QkT.x s, cool down the Endesga ramp in _QkT.y s to a dark scar, erode tips-first from _QkT.z
//     over _QkT.w s. 3-4 px wide. Glow twin: lip only and never inside 0.2 R (no blob at the feet).
//  2. SHOCK FRONT = HEAVED GROUND: the front runs out to R in _FrontT s (cubic ease-out). It is a gapped band of lumpy ground chunks
//     (cells of ~_QkB.w ground px around the circle; _QkC.x of them missing, each jittered radially), lit top / dark underside,
//     lifted _QkC.y px while the front is strong, then sinking and dissolving as it reaches R. Never a closed outline, never a fill.
//  3. FRONT DUST: low broken dust puffs left behind the front (one chance per cell, _QkC.z), rising <= 3 px, gone in _QkC.w s.
float z10dCrack(float2 p, float R, float sq, out float bS, out float bR)
{
    float best = 100000.0; bS = 0.0; bR = 0.0;
    float n = clamp(_Qk.x, 0.0, 12.0);
    for (int i = 0; i < 12; i++)
    {
        float fi = float(i);
        if (fi < n)
        {
            float h1 = z6hash(float2(fi * 3.3 + 1.0, _Seed * 17.0 + 2.0)), h2 = z6hash(float2(fi * 1.7 + 5.0, _Seed * 7.0 + 9.0));
            float a = _Seed * 6.2831853 + (fi + 0.5 + (h1 - 0.5) * 0.8) * 6.2831853 / n;
            float2 dir = float2(cos(a), sin(a)); float2 nrm = float2(-dir.y, dir.x);
            float r0 = _QkB.x * R; float r1 = (_Qk.y + _Qk.z * h2) * R;
            r1 = min(r1, R - dot(dir, float2(_QkO.x, _QkO.y / sq)));   // v5j.2: origin at the contact point, tips still end inside R from the pivot (no-op at _QkO 0)
            for (int b = 0; b < 2; b++)
            {
                float fb = float(b);
                bool use = (b == 0) || (z6mod(fi, 2.0) < 0.5 && h1 < _QkB.y);
                float2 o = float2(0.0, 0.0); float2 d2 = dir; float2 n2 = nrm; float ra = r0; float rb = r1;
                if (use && b == 1)
                {
                    float ba = ((h2 > 0.5) ? 1.0 : -1.0) * (0.45 + 0.3 * h1);
                    float jr = r0 + (r1 - r0) * 0.4;
                    o = dir * jr; d2 = float2(cos(a + ba), sin(a + ba)); n2 = float2(-d2.y, d2.x); ra = 0.0; rb = (r1 - jr) * (0.45 + 0.2 * h2);
                }
                // v5j.1 cost cull (conservative, output identical): in GROUND px the whole ray/branch lies inside the box along [ra, rb],
                // |perp| <= jag max (1.0 _Qk.w); screen distance >= sq x ground distance, so a pixel further than lip / sq + jag from the box can't be drawn.
                if (use)
                {
                    float2 gq = float2(p.x, p.y / sq) - o;
                    float al = dot(gq, d2); float pe = abs(dot(gq, n2)); float pad = 2.4 / sq + _Qk.w + 1.0;
                    if (al < ra - pad || al > rb + pad || pe > pad) use = false;
                }
                if (use)
                {
                    float2 A = o + d2 * ra;
                    float2 As = float2(A.x, A.y * sq);
                    for (int j = 1; j <= 5; j++)
                    {
                        float fj = float(j);
                        float jag = (j < 5 || b == 1) ? (z6hash(float2(fi * 7.1 + fb * 3.0, fj * 1.9 + _Seed * 5.0)) - 0.5) * 2.0 * _Qk.w * (0.5 + 0.1 * fj) : 0.0;
                        float2 Bg = o + d2 * (ra + (rb - ra) * fj / 5.0) + n2 * jag;
                        float2 Bs = float2(Bg.x, Bg.y * sq);
                        bool gap = (j >= 3) && (z6hash(float2(fi * 2.3 + fb, fj * 4.7 + _Seed * 3.0)) < 0.14);
                        if (!gap)
                        {
                            float2 AB = Bs - As; float l2 = max(dot(AB, AB), 0.0001);
                            float h = z6sat(dot(p - As, AB) / l2);
                            float dd = length(p - (As + AB * h));
                            if (dd < best)
                            {
                                best = dd; bS = ((fj - 1.0) + h) / 5.0;
                                float2 gp = lerp(float2(As.x, As.y / sq), Bg, h); bR = length(gp) / R;
                                if (b == 1) bS = 0.4 + 0.6 * bS;
                            }
                        }
                        As = Bs;
                    }
                }
            }
        }
    }
    return best;
}
float4 z10crack(float2 p, float2 w, float t, float R, float sq, float bay)
{
    float bS; float bR;
    float best = z10dCrack(p, R, sq, bS, bR);
    float core = lerp(1.3, 0.8, bS); float lip = lerp(2.3, 1.6, bS);
    if (best > lip) return float4(0.0, 0.0, 0.0, 0.0);
    float age = t - z6arrive(bR);
    if (age < 0.0) return float4(0.0, 0.0, 0.0, 0.0);
    float h0 = (age < _QkT.x) ? 1.0 : z6sat(1.0 - (age - _QkT.x) / max(_QkT.y, 0.01));
    float e = _Fade; if (_QkT.w > 0.0) e = max(e, z6sat((t - _QkT.z) / _QkT.w));
    if (e > 0.001)
    {
        float v = (1.0 - bS) * 0.75 + (z6hash(floor(w * 0.5) + float2(_Seed * 31.0, 7.0)) - 0.5) * 0.35 + bay * 0.1;
        if (v < e * 1.3 - 0.15) return float4(0.0, 0.0, 0.0, 0.0);
    }
    bool isCore = best < core;
    float hv = 0.2 + 0.78 * h0 * h0 - 0.25 * bS;
    if (_Layer > 0.5)
    {
        if (isCore || bR < 0.2) return float4(0.0, 0.0, 0.0, 0.0);
        float em = min(h0 * h0 * 0.8 * _GlowGain, _GlowCap);
        if (em < 0.03) return float4(0.0, 0.0, 0.0, 0.0);
        return float4(z6ramp(hv + bay * 0.1) * em, 1.0);
    }
    if (isCore) return float4((hv + bay * 0.1 > 0.3) ? z6ramp(hv + bay * 0.1) : _CrackCol.rgb, 1.0);
    return float4((h0 > 0.55) ? _Ramp1.rgb : _EdgeCol.rgb, 1.0);
}
// v5j.2 FOOT BITE (_QkO.w > 0): where the foot lands (_QkO.xy = contact point px from the pivot) the ground is punched in and split.
// A ragged patch of radius ~_QkO.w ground px, cut into 7 plates by dark seams (3 px), some plates missing (floor shows through) so it is never a disc;
// a dark 3-4 px pit at the contact, sunk plates (mid) inside, lifted lit rims outside. On the body's squash frame (f3, 0.067-0.2 s) the plates heave
// up 2 px (1 px to 0.27 s) and settle. No glow (no blob at the feet). Erodes with the crack scar (_QkT.z / .w). Ground tier = under the body.
float4 z10bite(float2 q, float2 w, float t, float sq, float bay)
{
    float Rb = _QkO.w;
    if (Rb <= 0.0 || t < 0.0 || _Layer > 0.5) return float4(0.0, 0.0, 0.0, 0.0);
    float heave = (t >= 0.0667 && t < 0.2) ? 2.0 : ((t >= 0.2 && t < 0.2667) ? 1.0 : 0.0);
    float2 g = float2(q.x, q.y / sq);
    float rg = length(g); float a = atan2(g.y, g.x);
    if (rg > Rb * 1.25 + 4.0) return float4(0.0, 0.0, 0.0, 0.0);
    float np = 7.0; float cw = 6.2831853 / np;
    float k = floor(z6mod(a - _Seed * 6.2831853, 6.2831853) / cw);
    float hk = z6hash(float2(k * 2.7 + 3.0, _Seed * 23.0 + 1.0)), hk2 = z6hash(float2(k * 1.9 + 8.0, _Seed * 13.0 + 5.0));
    float ext = Rb * (0.65 + 0.45 * hk) * (0.85 + 0.3 * z6vnoise(float2(a * 2.2, _Seed * 9.0)));
    // seams: angular distance to the plate edges, in px at this radius
    float la = z6mod(a - _Seed * 6.2831853, 6.2831853) - k * cw;
    float ds = min(la, cw - la) * rg;
    float lift = heave * z6sat(rg / max(Rb, 1.0) * 1.4);   // rims lift most
    float2 gl = float2(q.x, (q.y - lift) / sq); float rl = length(gl);
    float e = _Fade; if (_QkT.w > 0.0) e = max(e, z6sat((t - _QkT.z) / _QkT.w));
    if (e > 0.001 && z6hash(floor(w * 0.5) + float2(_Seed * 17.0, 3.0)) * 0.8 + bay * 0.2 < e * 1.2 - 0.1) return float4(0.0, 0.0, 0.0, 0.0);
    if (rg < 2.6) return float4(_CrackCol.rgb, 1.0);                                        // the punched pit at the foot (5 x 3 px)
    if (hk2 < 0.22) return float4(0.0, 0.0, 0.0, 0.0);                                      // missing plate: floor shows (no disc)
    if (rl > ext) return float4(0.0, 0.0, 0.0, 0.0);
    if (ds < 1.6) return float4(_CrackCol.rgb, 1.0);                                        // seam
    float f = rl / max(ext, 1.0);
    if (f > 0.72) return float4((q.y - lift > 0.0 || heave > 0.0) ? _DustLo.rgb : _EdgeCol.rgb, 1.0);   // lifted lit rim
    if (f > 0.62 && bay > 0.5) return float4(_EdgeCol.rgb, 1.0);
    return float4(lerp(_CrackCol.rgb, _EdgeCol.rgb, (f < 0.35) ? 0.0 : 1.0), 1.0);           // sunk plate: dark near the pit, mid outside
}
float4 z10quake(float2 p, float2 w, float t)
{
    float R = max(_Radius, 4.0); float sq = max(_GroundSq, 0.05);
    float bay = z6bayer(w);
    float2 g = float2(p.x, p.y / sq);
    float rg = length(g);
    if (rg > R * 1.12 + 10.0) return float4(0.0, 0.0, 0.0, 0.0);
    float u = z6front(t); float rf = u * R;
    float ang = atan2(g.y, g.x);
    float nc = clamp(floor(6.2831853 * R * 0.75 / max(_QkB.w, 4.0)), 12.0, 64.0);
    float cw = 6.2831853 / nc;
    float k0 = floor(z6mod(ang - _Seed * 6.2831853, 6.2831853) / cw);
    float bandW = _QkB.z + 0.05 * R;
    // ---- 2. heaved ground chunks on the front (over cracks + dust)
    if (t < _FrontT + 0.16 && u > 0.12)
    {
        float tail = z6sat((t - _FrontT) / 0.16);
        float bestY = 100000.0; float4 res = float4(0.0, 0.0, 0.0, 0.0);
        for (int m = -1; m <= 1; m++)
        for (int rw = 0; rw < 2; rw++)
        {
            float k = z6mod(k0 + float(m), nc); float fr = float(rw);
            float h1 = z6hash(float2(k * 1.3 + 2.0 + fr * 9.0, _Seed * 11.0 + 4.0)), h2 = z6hash(float2(k * 2.1 + 7.0, _Seed * 5.0 + 1.0 + fr * 3.0));
            float h3 = z6hash(float2(k * 0.7 + 3.0 + fr * 5.0, _Seed * 13.0 + 8.0)), h4 = z6hash(float2(k * 3.9 + 1.0, _Seed * 3.0 + 6.0 + fr * 7.0));
            // ejecta is not uniform round the circle: a low-frequency angular noise makes heavy arcs and empty arcs
            float arcN = z6vnoise(float2((k + 0.5) * 4.0 / max(nc, 1.0) * 3.0, _Seed * 19.0 + 3.0));
            if (h2 >= _QkC.x + fr * 0.15 + (0.5 - arcN) * 0.7)
            {
                // row 0 = the crest (big lifted chunks), row 1 = churned ground just behind it (smaller, half a cell over, lower)
                float a = _Seed * 6.2831853 + (k + 0.5 + fr * 0.5 + (h1 - 0.5) * 0.6) * cw;
                float rr = rf - fr * (0.55 * bandW + 3.0) + (h3 - 0.5) * bandW;
                float lift = _QkC.y * (1.0 - u * u) * (0.6 + 0.8 * h4) * (1.0 - tail) * (1.0 - 0.6 * fr);
                float2 c = floor(float2(cos(a) * rr, sin(a) * rr * sq + lift) + float2(0.5, 0.5));
                float rad = (2.6 + 0.02 * R) * (0.6 + 0.5 * h4 + 0.35 * arcN) * (1.0 - 0.35 * u) * (1.0 - 0.25 * fr) * ((_QkO.z > 0.0) ? _QkO.z : 1.0);
                float2 q = p - c;
                float lump = 0.8 + 0.4 * z6vnoise(float2(atan2(q.y, q.x) * 1.7 + k * 3.0, h1 * 7.0));
                float dq = length(float2(q.x, q.y * 1.45));
                if (dq < rad * lump && c.y < bestY)
                {
                    float dn = z6vnoise(w * 0.4 + float2(k * 5.0 + _Seed * 3.0, 0.0));
                    float thr = max(0.0, u - 0.82) * 2.5 + tail * 1.1;
                    if (dn + bay * 0.2 >= thr)
                    {
                        bestY = c.y;
                        if (_Layer > 0.5) res = float4(0.0, 0.0, 0.0, 0.0);
                        else if (q.y > rad * 0.2) res = float4(_DustLo.rgb, 1.0);
                        else if (q.y > -rad * 0.35) res = float4(_EdgeCol.rgb, 1.0);
                        else res = float4(_CrackCol.rgb, 1.0);
                    }
                }
            }
        }
        if (res.a > 0.5) return res;
    }
    // ---- 3. front dust left behind the front
    for (int m2 = -1; m2 <= 1; m2++)
    {
        float k = z6mod(k0 + float(m2), nc);
        float h1 = z6hash(float2(k * 4.1 + 9.0, _Seed * 3.0 + 2.0)), h2 = z6hash(float2(k * 1.1 + 4.0, _Seed * 9.0 + 7.0));
        float h3 = z6hash(float2(k * 2.7 + 6.0, _Seed * 7.0 + 3.0));
        if (h2 < _QkC.z)
        {
            float qq = 0.35 + 0.55 * h3;
            float age = t - z6arrive(qq);
            float life = _QkC.w * (0.8 + 0.4 * h1);
            if (age >= 0.0 && age < life)
            {
                float uu = age / life; float ee = 1.0 - (1.0 - uu) * (1.0 - uu);
                float a = _Seed * 6.2831853 + (k + 0.15 + 0.7 * h1) * cw;
                float rr = qq * R + 0.05 * R * ee;
                float2 c = floor(float2(cos(a) * rr, sin(a) * rr * sq + 3.0 * ee) + float2(0.5, 0.5));
                float rad = (1.8 + 0.018 * R) * (0.8 + 0.5 * h3) * (0.75 + 0.45 * uu);
                float2 q = p - c;
                float lump = 0.8 + 0.4 * z6vnoise(float2(atan2(q.y, q.x) * 1.6 + k * 5.0, t * 3.0 + h1 * 9.0));
                if (length(float2(q.x, q.y * 1.3)) < rad * lump)
                {
                    float dn = z6vnoise(w * 0.33 + float2(k * 7.0 + _Seed * 5.0, -t * 2.5));
                    float thr = 0.08 + uu * 1.05;
                    if (dn + bay * 0.25 >= thr)
                    {
                        if (_Layer > 0.5) return float4(0.0, 0.0, 0.0, 0.0);
                        if (dn + bay * 0.25 < thr + 0.08) return float4(_EdgeCol.rgb, 1.0);
                        return float4((q.y > rad * 0.15) ? _DustHi.rgb : _DustLo.rgb, 1.0);
                    }
                }
            }
        }
    }
    // ---- 1. radial cracks from the contact point (v5j.2 _QkO.xy; 0 = the pivot, as v5j/v5j.1), over the foot bite
    float2 pc = p - _QkO.xy;
    float4 cr = z10crack(pc, w, t, R, sq, bay);
    if (cr.a > 0.5) return cr;
    return z10bite(pc, w, t, sq, bay);
}
float4 ZFX_Frag(float2 p, float2 w)
{
    float t = floor(_FxTime * _StepFps + 0.001) / _StepFps;
    float4 r = float4(0.0, 0.0, 0.0, 0.0);
    if (_Mode > 8.5) r = z10quake(p, w, t);
    else if (_Mode > 7.5) r = z9impact(p, w, t);
    else if (_Mode > 6.5) r = z9slash(p, w, t);
    else if (_Mode > 5.5) r = z8path(p, w, t);
    else if (_Mode > 4.5) r = z7swing(p, w, t);
    else if (_Mode > 3.5) r = (_Flash.x > 0.0) ? z9flash(p, w, t) : float4(0.0, 0.0, 0.0, 0.0);
    else if (_Mode > 2.5) r = z6decal(p, w, t);
    else if (_Mode > 1.5) r = z6wall(p, w, t);
    else if (_Mode > 0.5) r = z6arc(p, w, t);
    else r = z6sheet(p, w, t);
    // t1956: base-layer gate folded into the counts instead of an `if (_Layer < 0.5) { ... }` block. Same result (1 x n = n,
    // 0 x n = 0), but the nested _Layer block sent FXC's optimiser (Unity D3D11, d3dcompiler_47) into runaway recursion: a stack
    // overflow that kills the Editor's shader compiler worker ("Shader Compiler IPC Exception", 0x80000004). Keep this form.
    float zBase = (_Layer < 0.5) ? 1.0 : 0.0;
    if (zBase * _ColN > 0.5) { float4 cc = z6columns(p, w, t, _Half); if (cc.a > 0.5) r = cc; }
    if (zBase * _ScN > 0.5) { float4 sc = z6scatter(p, w, t); if (sc.a > 0.5) r = sc; }
    return r;
}
