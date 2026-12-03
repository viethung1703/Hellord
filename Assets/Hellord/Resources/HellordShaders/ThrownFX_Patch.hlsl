// Hellord/Thrown/Patch (HFX, 3 Dec 2026, t1998): floor marks of thrown objects (landing shadow, ice patch, rice patch, lava patch).
// The _Mat* scheme of Hellord/EnemyTell/Ground (R darken toward _Shade, G lift in the floor's own hue, B light mask for the capped
// glow twin, A reveal order), but driven by the patch LIFE instead of a tell, and the hand-keyed texture is re-sampled in texel steps
// to the LIVE radius (_Radius px = live units x 16; _MatR = the radius it was keyed at). Layer 0 = 2x multiply (0.5 = no change),
// layer 1 = additive glow twin (gain <= 0.7, cap 0.38). Grow-in from the impact point by A over _InS (10 steps), slow stepped breath
// (8 fps), dissolve inward by A in _OutSteps steps over the last _OutS. No if-blocks on material floats (FXC-safe).
#include "EnemyTellFX_Common.hlsl"
float4 TGP_Frag(float2 p, float2 w)
{
    float t = _TellT;
    float L = max(_TellLen, 0.001);
    float2 q = float2(p.x, p.y / max(_SqY, 0.1));
    float ca = cos(_Angle), sa = sin(_Angle);
    float2 l0 = float2(q.x * ca + q.y * sa, -q.x * sa + q.y * ca);
    // texel of the hand-keyed mask: nearest step re-sampling to the live radius (1:1 when _Radius == _MatR)
    float sc = _MatR / max(_Radius, 1.0);
    float2 mt = floor(float2(_MatSize.z + l0.x * sc, _MatSize.w - l0.y * sc));
    float inT = step(0.0, mt.x) * step(mt.x, _MatSize.x - 1.0) * step(0.0, mt.y) * step(mt.y, _MatSize.y - 1.0);
    float inR = step(length(q), _Radius + 0.5);   // never past the live edge
    float4 m = ZTEX(_MatTex, float2((mt.x + 0.5) / max(_MatSize.x, 1.0), 1.0 - (mt.y + 0.5) / max(_MatSize.y, 1.0))) * (inT * inR);
    // life: grow in (10 steps), dissolve inward (edge texels have the highest A, they go first)
    float vis = step(0.0, t) * step(t, L);
    float grow = floor(etf_sat(t / max(_InS, 0.001)) * 10.0 + 0.0001) * 0.1;
    float ns = max(_OutSteps, 1.0);
    float left = ceil(etf_sat((L - t) / max(_OutS, 0.001)) * ns - 0.0001) / ns;
    float on = step(0.002, m.a) * step(m.a, grow + 0.001) * step(m.a, left + 0.001) * vis;
    // layer 0: multiply body (darken toward _Shade, cool / warm tint of the body, lift in the floor's own hue)
    float dk = lerp(_MatDarkIn, 1.0, grow);
    float mDark = etf_sat(m.r * _MatDark * dk * _K * on);
    float mLift = m.g * _MatLift * on;
    float tw = etf_sat((m.r + m.g) * 2.0) * _TintK * on;
    float3 back = 0.5 * lerp(float3(1.0, 1.0, 1.0), _Tint.rgb, tw);
    back = lerp(back, 0.5 * _Shade.rgb, mDark) * (1.0 + mLift);
    // layer 1: light on the B mask: idle level x slow stepped breath (8 fps, phase by A so it creeps), short contact pop, cools over life
    float tq = floor(t * 8.0) * 0.125;
    float br = 0.5 + 0.5 * sin(6.2831853 * tq / max(_Breath.x, 0.5) - m.a * _Breath.z);
    br = floor(br * 4.0 + 0.5) * 0.25;
    float cool = lerp(1.0, _GlowEnd, etf_sat(t / L));
    float gl = _GlowIdle * (1.0 - _Breath.y + _Breath.y * br) * cool + _GlowHit * step(t, _GlowHitS);
    float3 gc = lerp(_MatGlow.rgb, _MatGlowHi.rgb, step(0.75, m.b));
    float3 g = min(gc * (m.b * gl * _GlowGain * _K), float3(_GlowCap, _GlowCap, _GlowCap)) * on;
    float keep = step(_Fade, etf_hash(w * 0.37 + float2(3.1, 1.7)));
    g = g * keep;
    float isG = step(0.5, _Layer);
    float cov = lerp(step(0.0005, mDark + mLift + tw) * keep, step(0.0005, g.r + g.g + g.b), isG);
    return float4(lerp(back, g, isG), cov);
}
