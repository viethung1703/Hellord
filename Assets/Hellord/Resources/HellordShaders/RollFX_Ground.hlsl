// Hellord/Roll/Ground (HFX, 3 Dec 2026): floor marks of the hero dodge roll: take-off kick scuff and touch-down ring (_Shape 0, stamp)
// and the travel streak (_Shape 1, strip that grows with the hero, strength along it from the live speed curve). The _Mat* scheme of Hellord/Thrown/Patch (R darken toward _Shade,
// G lift in the floor's own hue, B light mask, A reveal / dissolve order). Stamp maths = TGP_Frag (texel-step re-sampling to the LIVE
// _Radius). Strip: the mask is tiled along the live _Length and re-sampled across to the live _HalfW; ends thin out by A; the
// dissolve takes the oldest end first (_TailK). Layer 0 = 2x multiply (0.5 = no change), layer 1 = additive glow twin (capped).
// No if-blocks on material floats (both shapes are evaluated and step-selected).
#include "EnemyTellFX_Common.hlsl"
#include "RollFX_Common.hlsl"
float4 RLG_Frag(float2 p, float2 w)
{
    float t = _TellT;
    float L = max(_TellLen, 0.001);
    float isS = step(0.5, _Shape);
    float2 q = float2(p.x, p.y / max(_SqY, 0.1));
    float ca = cos(_Angle), sa = sin(_Angle);
    float2 l0 = float2(q.x * ca + q.y * sa, -q.x * sa + q.y * ca);
    // stamp texel (nearest step re-sampling to the live radius)
    float sc = _MatR / max(_Radius, 1.0);
    float2 ms = floor(float2(_MatSize.z + l0.x * sc, _MatSize.w - l0.y * sc));
    float inS = step(length(q), _Radius + 0.5);
    // strip texel (tiled along, re-sampled across)
    float sv = (_MatSize.y * 0.5) / max(_HalfW, 1.0);
    float2 mk = float2(etf_mod(floor(l0.x), max(_MatSize.x, 1.0)), floor(_MatSize.w - l0.y * sv));
    float inK = step(0.0, l0.x) * step(l0.x, _Length) * step(abs(l0.y), _HalfW + 0.5);
    float2 mt = lerp(ms, mk, isS);
    float inA = lerp(inS, inK, isS);
    float inT = step(0.0, mt.x) * step(mt.x, _MatSize.x - 1.0) * step(0.0, mt.y) * step(mt.y, _MatSize.y - 1.0);
    float4 m = ZTEX(_MatTex, float2((mt.x + 0.5) / max(_MatSize.x, 1.0), 1.0 - (mt.y + 0.5) / max(_MatSize.y, 1.0))) * (inT * inA);
    // life: grow in by A (10 steps), dissolve by A (stamp) or by A mixed with the age along the strip (oldest end first)
    float vis = step(0.0, t) * step(t, L);
    float grow = floor(etf_sat(t / max(_InS, 0.001)) * 10.0 + 0.0001) * 0.1;
    float ns = max(_OutSteps, 1.0);
    float left = ceil(etf_sat((L - t) / max(_OutS, 0.001)) * ns - 0.0001) / ns;
    float u01 = etf_sat(l0.x / max(_Length, 1.0));
    float thOut = lerp(m.a, m.a * (1.0 - _TailK) + (1.0 - u01) * _TailK, isS);
    float cap = clamp(_Length * 0.3, 1.0, max(_CapPx, 1.0));
    float endk = lerp(1.0, etf_sat(min(l0.x, _Length - l0.x) / cap), isS);
    // strip strength along its length, from the live speed curve (4 steps, density first, then darkness): strongest where the roll was fastest
    float kl = floor(pow(max(1.0 - u01, 0.001), max(_LenExp, 0.0)) * 4.0 + 0.999) * 0.25;
    kl = lerp(1.0, max(kl, _EndK), isS);
    float on = step(0.002, m.a) * step(m.a, grow + 0.001) * step(thOut, left + 0.001) * step(m.a, endk + 0.001) * step(m.a, kl + 0.05) * vis;
    // layer 0: multiply body
    float ks = lerp(1.0, 0.55 + 0.45 * kl, isS);
    float mDark = etf_sat(m.r * _MatDark * _K * ks * on);
    float mLift = m.g * _MatLift * ks * on;
    float3 back = lerp(float3(0.5, 0.5, 0.5), 0.5 * _Shade.rgb, mDark) * (1.0 + mLift);
    // layer 1: light on B: idle level + one pop right after the event (never repeated)
    float gl = _GlowIdle + _GlowHit * step(t, _GlowHitS);
    float3 gc = lerp(_MatGlow.rgb, _MatGlowHi.rgb, step(0.75, m.b));
    float3 g = min(gc * (m.b * gl * _GlowGain * _K), float3(_GlowCap, _GlowCap, _GlowCap)) * on;
    float keep = step(_Fade, etf_hash(w * 0.37 + float2(3.1, 1.7)));
    g = g * keep;
    float isG = step(0.5, _Layer);
    float cov = lerp(step(0.0005, mDark + mLift) * keep, step(0.0005, g.r + g.g + g.b), isG);
    return float4(lerp(back, g, isG), cov);
}
