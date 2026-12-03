// Hellord/EnemyTell/Ground: enemy danger areas drawn from the LIVE attack numbers (radius / half-angle / length / width in px = units x 16).
// Floor-blended, never a sticker: layer 0 = 2x multiply wash (Blend DstColor SrcColor: 0.5 = no change) that darkens the floor in 3 stepped
// bands of 2 px inward from the rim, plus a 1 px dark line just outside it; layer 1 = additive rim in the element's light colour (house cap).
// Dim until commit (dashed rim marching at 8 fps, wash in 4 even steps), solid + bright in the last _CommitS, a white tint in the last
// _SnapS, gone _OutS after the strike. A front sweeps from the enemy to the far edge like a clock. Shapes: 0 wedge / disc (half-angle >= 179),
// 1 lane, 2 points along an arm (glyph), 3 ring band (orbit path). _Fold folds the plane into N arms (+ / x glyphs). _Spokes = one darker
// spoke per bullet (fans, arcs) so the gaps read. v2 (VH 2026-12-02): optional hand-keyed material texture (_MatTex, see below). No if-blocks on material floats (FXC-safe): every shape is evaluated and step-selected.
#include "EnemyTellFX_Common.hlsl"
float4 ETG_Frag(float2 p, float2 w)
{
    float t = _TellT;
    float L = max(_TellLen, 0.001);
    float2 q = float2(p.x, p.y / max(_SqY, 0.1));
    float ca = cos(_Angle), sa = sin(_Angle);
    float2 l0 = float2(q.x * ca + q.y * sa, -q.x * sa + q.y * ca);
    float F = max(1.0, _Fold);
    float sec = 6.2831853 / F;
    float ang0 = atan2(l0.y, l0.x);
    float a2 = etf_mod(ang0 + sec * 0.5, sec) - sec * 0.5;
    float r = length(l0);
    float2 l = float2(r * cos(a2), r * sin(a2));
    float aa = abs(a2);
    // shapes (px)
    float h = radians(_HalfAng);
    float sdW = max(r - _Radius, lerp(r * sin(clamp(aa - h, -1.5708, 1.5708)), -10000.0, step(179.0, _HalfAng)));
    float sdL = max(max(-l.x, l.x - _Length), abs(l.y) - _HalfW);
    float k = clamp(floor(l.x / max(_PtStep, 1.0) + 0.5), 1.0, max(_PtN, 1.0));
    float sdP = length(float2(l.x - k * _PtStep, l.y)) - _PtR;
    float sdR = abs(r - _Radius) - _RingHalf;
    float e0 = etf_eq(_Shape, 0.0), e1 = etf_eq(_Shape, 1.0), e2 = etf_eq(_Shape, 2.0), e3 = etf_eq(_Shape, 3.0);
    float sd = e0 * sdW + e1 * sdL + e2 * sdP + e3 * sdR;
    // clock coordinate 0..1 (enemy -> far edge; ring: around the orbit)
    float u = e0 * (r / max(_Radius, 1.0)) + e1 * (l.x / max(_Length, 1.0)) + e2 * (k / max(_PtN, 1.0))
            + e3 * etf_mod((ang0 + 3.14159265) / 6.2831853 - _Seed, 1.0);
    // timeline
    float pr = etf_sat(t / L);
    float ps = min(1.0, floor(pr * 4.0) / 4.0 + 0.25);
    float inC = step(L - _CommitS, t) * step(t, L);
    float snap = step(L - _SnapS, t) * step(t, L);
    float post = step(L, t);
    float pf = 1.0 - floor(etf_sat((t - L) / max(_OutS, 0.001)) * 2.0) * 0.5;   // 1, 0.5 after the strike, then gone
    float vis = step(0.0, t) * step(t, L + _OutS);
    float armed = step(u, pr + post);
    float lvl = lerp(lerp(ps, 1.0, inC), pf, post);
    // no glow blob at the feet: wash and rim start _Inner px from the enemy (2 steps)
    float rr = length(p);
    float cut = 0.5 * step(_Inner, rr) + 0.5 * step(_Inner + 4.0, rr);
    // spokes: one per bullet direction, outer part of the wedge only
    float stp = radians(_SpokeStep);
    float ns = max(_Spokes, 1.0);
    float si = clamp(floor(a2 / max(stp, 0.001) + (ns - 1.0) * 0.5 + 0.5), 0.0, ns - 1.0);
    float sdist = r * abs(sin(a2 - (si - (ns - 1.0) * 0.5) * stp));
    float spoke = step(0.5, _Spokes) * step(sdist, 0.9) * step(_Radius * _SpokeIn, r);
    // layer 0: stepped wash (bands of 2 px inward) + dark line outside the rim
    float e = -sd;
    float ins = step(0.0, e);
    float band = ins * (1.0 - 0.38 * step(2.0, e) - 0.26 * step(4.0, e) - 0.36 * step(6.0, e));
    float wIn = _MatRim * (ins * (_Wash + _WashArmed * armed) + _EdgeK * band) + _SpokeK * spoke * ins;
    float wOut = (1.0 - ins) * _OutLine * (step(sd, 1.0) + 0.35 * step(1.0, sd) * step(sd, 3.0));
    float wsh = etf_sat((wIn + wOut) * lvl * _K * cut * vis);
    float3 back = lerp(float3(0.5, 0.5, 0.5), 0.5 * _Shade.rgb, wsh);
    // v2 material (hand-keyed texture, 1 texel = 1 game px, in the area's own frame: lane x along the aim, disc centred). It digs /
    // grows in by its A channel against the tell progress stepped at 10 fps (the attack anims' rate), darkens toward _Shade and lifts
    // in the floor's own hue (multiply blend), only inside the live area and past the _Inner cut. All step/lerp, no material branches.
    // v3 (ground audit, 3 Dec): re-sample the hand-keyed texture to the LIVE size in whole texels (nearest): scale = authored / live.
    float liveL = e1 * _Length + (1.0 - e1) * _Radius;
    float scX = lerp(1.0, _MatAuth.x / max(liveL, 1.0), step(0.5, _MatAuth.x));
    float scY = lerp(scX, _MatAuth.y / max(_HalfW, 1.0), step(0.5, _MatAuth.y) * e1);
    float2 mt = float2(floor(_MatSize.z + l0.x * scX), floor(_MatSize.w - l0.y * scY));
    float mIn = step(0.0, mt.x) * step(mt.x, _MatSize.x - 1.0) * step(0.0, mt.y) * step(mt.y, _MatSize.y - 1.0) * ins;
    float4 mtx = ZTEX(_MatTex, float2((mt.x + 0.5) / max(_MatSize.x, 1.0), 1.0 - (mt.y + 0.5) / max(_MatSize.y, 1.0))) * mIn;
    float prq = floor(pr * 10.0 + 0.0001) * 0.1 + post;
    float mLvl = step(0.002, mtx.a) * step(mtx.a, prq + 0.05) * cut * vis * lerp(1.0, pf, post);
    float mDark = etf_sat(mtx.r * _MatDark * _K * mLvl);
    // v3 breath (default off: y = 0 -> brK = 1 exactly): slow cosine, stepped at 8 fps, before commit only
    float brK = lerp(1.0 - _MatBreath.y * (0.5 + 0.5 * cos(6.2831853 * floor((t + _MatClock) * 8.0) * 0.125 / max(_MatBreath.x, 0.1))), 1.0, max(inC, post));
    float mLift = mtx.g * _MatLift * mLvl * brK;
    back = lerp(back, 0.5 * _Shade.rgb, mDark) * (1.0 + mLift);
    // layer 1: rim (1 px inside the edge) dashed then solid, front line, commit pop, white snap
    float rl = ins * (1.0 - step(1.0, e));
    float dash = step(etf_mod(w.x + w.y + floor(t * 8.0), 6.0), 2.5);
    float fd = e0 * abs(r - pr * _Radius) + e1 * abs(l.x - pr * _Length) + (e2 + e3) * 99.0;
    float front = step(fd, 0.75) * ins * (1.0 - inC) * (1.0 - post) * _Front;
    float rimPre = _RimPre * ps * lerp(dash, 1.0, e2 * armed);
    float rimI = rl * lerp(lerp(rimPre, _RimC, inC), _RimC * pf, post) + front + _FillC * band * max(inC, post * pf) + _SpokeGlow * spoke * ins * lvl;
    float3 rc = lerp(_Rim.rgb, float3(1.0, 1.0, 1.0), 0.5 * snap);
    // v2 material glow on the B mask: a faint pulse marching along the area before commit, bright only in commit (then 2 steps out)
    float pulse = step(etf_mod(u * _MatPulse.x - (t + _MatClock) * _MatPulse.y, 1.0), _MatPulse.z);   // _MatClock: free clock for held (steady) FX, 0 = v3b
    // v3e: texels with B >= 0.95 can glow steadily (not gated by the marching / crawling pulse) when _MatSteady = 1: a lit rim that is always on, with the
    // B < 0.95 texels (glints) still crawling with the pulse. _MatSteady 0 (default) = identical to v3c.
    float pulseB = lerp(pulse, 1.0, _MatSteady * step(0.95, mtx.b));
    float mG = mtx.b * mLvl * lerp(lerp(_MatGlowPre * ps * pulseB * brK, _MatGlowC, inC), _MatGlowC, post);
    float3 g = min((rc * rimI + _MatGlow.rgb * mG) * _GlowGain * _K, float3(_GlowCap, _GlowCap, _GlowCap)) * cut * vis;
    g = g * step(_Fade, etf_hash(w * 0.37 + float2(3.1, 1.7)));
    float isG = step(0.5, _Layer);
    float cov = lerp(step(0.0005, wsh + mDark + mLift), step(0.0005, g.r + g.g + g.b), isG);
    return float4(lerp(back, g, isG), cov);
}
