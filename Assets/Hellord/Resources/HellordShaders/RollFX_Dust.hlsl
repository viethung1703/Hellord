// Hellord/Roll/Dust (HFX, 3 Dec 2026): one roll dust burst on one quad (take-off kick, touch-down, stop). _N chunks of 1-2 px on low
// ballistic arcs that skid to rest and dissolve one by one, and _M small puffs from a hand-keyed 4-frame flipbook that drift and open.
// Every size / speed / time is a material value the hook fills from the LIVE roll tuning (WIRE_NOTES). Pixel-snapped game px, y up,
// _Origin = the burst point on the floor. Base = alpha clip, layer 1 = glow twin (Burning embers only, capped). FXC: fixed unrolled loops,
// no if-blocks on material floats.
#include "EnemyTellFX_Common.hlsl"
#include "RollFX_Common.hlsl"
float4 RLD_Frag(float2 p, float2 w)
{
    float2 q = floor(p);
    float t = _TellT;
    float L = max(_TellLen, 0.001);
    float vis = step(0.0, t) * step(t, L);
    float3 col = float3(0.0, 0.0, 0.0);
    float cov = 0.0;
    float glw = 0.0;
    RF_UNROLL for (float i = 0.0; i < 15.5; i += 1.0)
    {
        float act = step(i, _N - 0.5);
        float h1 = rf_h(i * 3.17 + _Seed * 13.1, 1.3);
        float h2 = rf_h(i * 1.91 + _Seed * 5.3, 7.7);
        float h3 = rf_h(i * 2.63 + _Seed * 9.1, 3.9);
        float h4 = rf_h(i * 4.07 + _Seed * 2.9, 5.1);
        float ang = _Angle + (h1 - 0.5) * _Spread;
        float s = _Speed * (1.0 - _SpeedJit * h2);
        float tau = max(_FlightS * (0.7 + 0.3 * h3), 0.01);
        float tt = min(max(t, 0.0), tau);
        float d = s * tt * (1.0 - 0.5 * tt / tau);
        float z = _Lift * (0.5 + 0.5 * h3) * 4.0 * (tt / tau) * (1.0 - tt / tau);
        float2 c = floor(float2(cos(ang) * d, sin(ang) * d * _SqY + z) + float2(0.5, 0.5));
        float big = step(0.6, h2);
        float alive = step(t, L * (0.55 + 0.45 * h1));
        float hitTop = etf_eq(q.x, c.x) * etf_eq(q.y, c.y);
        float hitBot = etf_eq(q.x, c.x) * etf_eq(q.y, c.y - 1.0) * big;
        float fre = 1.0 - step(0.5, cov);
        float hit = etf_sat(hitTop + hitBot) * act * alive * fre;
        float emb = step(h4, _Ember) * hitTop;
        float3 cc = lerp(lerp(_C2.rgb, _C3.rgb, big), _C1.rgb, hitBot);
        cc = lerp(cc, _MatGlow.rgb, emb);
        col = lerp(col, cc, hit);
        glw = max(glw, hit * emb);
        cov = max(cov, hit);
    }
    float uu = t / max(_PuffLife, 0.01);
    float pu = etf_sat(uu);
    float plive = step(0.0, uu) * step(uu, 0.999);
    float fr = min(floor(pu * 4.0), 3.0);
    RF_UNROLL for (float k = 0.0; k < 3.5; k += 1.0)
    {
        float act = step(k, _M - 0.5);
        float hk = rf_h(k * 5.3 + _Seed * 7.7, 4.1);
        float ang = _Angle + ((k + 0.5) / max(_M, 1.0) - 0.5) * _PuffSpread + (hk - 0.5) * 0.3;
        float dd = _PuffDist * (0.75 + 0.25 * hk) * (1.0 - (1.0 - pu) * (1.0 - pu));
        float2 c = floor(float2(cos(ang) * dd, sin(ang) * dd * _SqY + _PuffRise * pu) + float2(0.5, 0.5));
        float2 tx = float2(q.x - c.x + 4.0, 4.0 - (q.y - c.y));
        float inC = step(0.0, tx.x) * step(tx.x, 7.0) * step(0.0, tx.y) * step(tx.y, 7.0);
        float4 pm = ZTEX(_PuffTex, float2((fr * 8.0 + tx.x + 0.5) / 32.0, 1.0 - (tx.y + 0.5) / 8.0)) * inC;
        float hit = step(0.5, pm.a) * act * plive * (1.0 - step(0.5, cov));
        float idx = floor(pm.r * 3.0 + 0.5);
        float3 pc = lerp(lerp(_C0.rgb, _C1.rgb, step(0.5, idx)), lerp(_C2.rgb, _C3.rgb, step(2.5, idx)), step(1.5, idx));
        col = lerp(col, pc, hit);
        cov = max(cov, hit);
    }
    float keep = step(_Fade, etf_hash(w * 0.37 + float2(3.1, 1.7)));
    float isG = step(0.5, _Layer);
    float3 g = min(_MatGlow.rgb * (glw * _GlowGain), float3(_GlowCap, _GlowCap, _GlowCap));
    return float4(lerp(col, g, isG), lerp(cov, glw, isG) * vis * keep);
}
