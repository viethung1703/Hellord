// Hellord/Roll/Ghost (HFX, 3 Dec 2026): the i-frame echo. Copies the hero frame shown when the echo was left (the REAL hero sheet),
// recoloured to a cool soul-steel ramp (3 steps by the source luminance) with a 1 px dark outline outside the silhouette. Partial
// transparency without alpha: the fill keeps 1 row in _Cover, holds for _HoldS (all echoes of a roll hold until the i-frames end), then
// thins (1/2 -> 1/3 -> 1/4) in _Steps even steps over the rest of the echo life,
// and the outline breaks in the same steps. Rows are world rows (the echo stands still, so nothing crawls or blinks).
// World-pixel quad like the enemy-tell shaders: _Origin = the hero feet when the echo was left; 1 texel = 1 game px.
#include "EnemyTellFX_Common.hlsl"
#include "RollFX_Common.hlsl"
float4 rlh_tex(float2 q)
{
    // q = game px from the feet (y up) -> cell texel (x right, y down), rotated _Rot quarter turns about _RotC (stand-in tumble)
    // v3 _FlipX (0 = unchanged, 1 = mirror for west-facing rolls): mirrors the OUTPUT pixel q about the pivot line, like the CPU port's
    // RasterGhostFast (qx = -kx - 1). Done before _Rot (0 with HA roll frames). Branch-free lerp on the material float.
    // _FlipX 0 -> bit-identical to the v2 shader (checked by regression, checks/flipx_regression.txt).
    float qx = lerp(q.x, -q.x - 1.0, _FlipX);
    float2 tx = float2(qx + _Pivot.x, _Pivot.y - q.y);
    float2 cc = _RotC.xy;
    float an = _Rot * 1.5707963;
    float cr = floor(cos(an) + 0.5), sr = floor(sin(an) + 0.5);
    float2 d = tx - cc;
    float2 r = floor(float2(cr * d.x + sr * d.y, -sr * d.x + cr * d.y) + cc + float2(0.5, 0.5));
    float inC = step(0.0, r.x) * step(r.x, _Frame.z - 1.0) * step(0.0, r.y) * step(r.y, _Frame.w - 1.0);
    float2 uv = float2((_Frame.x + r.x + 0.5) / max(_TexSize.x, 1.0), 1.0 - (_Frame.y + r.y + 0.5) / max(_TexSize.y, 1.0));
    return ZTEX(_MainTex, uv) * inC;
}
float4 RLH_Frag(float2 p, float2 w)
{
    float2 q = floor(p);
    float4 c = rlh_tex(q);
    float a0 = step(0.5, c.a);
    float nb = step(0.5, rlh_tex(q + float2(1.0, 0.0)).a) + step(0.5, rlh_tex(q - float2(1.0, 0.0)).a)
             + step(0.5, rlh_tex(q + float2(0.0, 1.0)).a) + step(0.5, rlh_tex(q - float2(0.0, 1.0)).a);
    float edge = (1.0 - a0) * step(0.5, nb);
    float t = _TellT;
    float life = max(_TellLen, 0.001);
    float vis = step(0.0, t) * step(t, life);
    float hold = clamp(_HoldS, 0.0, life - 0.001);
    float st = min(floor(etf_sat((t - hold) / max(life - hold, 0.001)) * _Steps), max(_Steps - 1.0, 0.0));
    float n = max(_Cover, 1.0) + st;
    float wy = floor(w.y), wx = floor(w.x);
    float rowOn = etf_eq(etf_mod(wy + floor(_Seed * 7.0), n), 0.0);
    float olOn = etf_eq(etf_mod(wx + wy, st + 1.0), 0.0);
    float lum = dot(c.rgb, float3(0.2126, 0.7152, 0.0722));
    float3 fill = lerp(lerp(_C1.rgb, _C2.rgb, step(_Lum.x, lum)), _C3.rgb, step(_Lum.y, lum));
    float keep = step(_Fade, etf_hash(w * 0.37 + float2(3.1, 1.7)));
    float cf = a0 * rowOn;
    float co = edge * olOn;
    float3 col = lerp(fill, _C0.rgb, co);
    return float4(col, (cf + co) * vis * keep * (1.0 - step(0.5, _Layer)));
}
