// Hellord/EnemyTell/Sprite: hand-keyed index flipbooks (wind-up charges, glints, cast glows, hook whirl, muzzle flashes, slam debris,
// enemy bullets). The atlas stores INDICES, not colours: R = ramp step (0..7), G = glow mask, B = heat weight, A = coverage.
// The material's 8-step Endesga ramp (_C0 dark ring ... _C7 white core) colours it, so every element keeps its own material.
// Timeline (all from the live tell timer the hook passes in): gather (_SeqG) while _TellT < _TellLen - commit, commit (_SeqC) in the
// last _SeqC.w s, release (_SeqR) from _TellLen. Heat: B-weighted pixels step up the ramp with tell progress (4 steps), the Hades
// "brighter = sooner" ramp. No if-blocks on material floats (FXC-safe): every branch is folded into step() weights.
#include "EnemyTellFX_Common.hlsl"
float4 ETF_Ramp(float i)
{
    return _C0 * etf_eq(i, 0.0) + _C1 * etf_eq(i, 1.0) + _C2 * etf_eq(i, 2.0) + _C3 * etf_eq(i, 3.0)
         + _C4 * etf_eq(i, 4.0) + _C5 * etf_eq(i, 5.0) + _C6 * etf_eq(i, 6.0) + _C7 * etf_eq(i, 7.0);
}
float4 ETF_Frag(float2 p, float2 w)
{
    float t = _TellT;
    float L = max(_TellLen, 0.0);
    float cS = min(_SeqC.w, L);
    float pastL = step(L, t);
    float hasC = step(0.5, _SeqC.y);
    float inC = step(L - cS, t) * (1.0 - pastL) * hasC;
    float pg = etf_sat(t / max(L - cS, 0.001));
    // gather: tiers (by progress) x loop frames
    float gT = max(1.0, _SeqG.w);
    float tier = min(gT - 1.0, floor(pg * gT));
    float cellG = _SeqG.x + tier * max(1.0, _SeqG.y) + etf_mod(floor(t * _SeqG.z), max(1.0, _SeqG.y));
    // commit: looping twinkle
    float cellC = _SeqC.x + etf_mod(floor(max(t - (L - cS), 0.0) * _SeqC.z), max(1.0, _SeqC.y));
    // release: play once (w 1) or loop (w 2, bullets)
    float fr = floor(max(t - L, 0.0) * _SeqR.z);
    float loopR = step(1.5, _SeqR.w);
    float frL = lerp(min(fr, max(_SeqR.y - 1.0, 0.0)), etf_mod(fr, max(1.0, _SeqR.y)), loopR);
    float aliveR = max(loopR, step(fr, _SeqR.y - 0.5)) * step(0.5, _SeqR.y);
    float cell = lerp(lerp(cellG, cellC, inC), _SeqR.x + frL, pastL);
    float vis = step(0.0, t) * lerp(1.0, aliveR, pastL);
    // drawn directions (16 / 8 / 2 cells per frame block); never rotated texels
    float nd = max(1.0, _Dirs);
    float dIdx = etf_mod(floor(_Angle / (6.2831853 / nd) + 0.5), nd) * step(1.5, nd);
    cell = cell + dIdx * _DirStride;
    float col = etf_mod(cell, _Cols);
    float row = floor(cell / _Cols);
    float tx = floor(_Pivot.x + p.x);
    float ty = floor(_Pivot.y - p.y);
    float inside = step(0.0, tx) * step(tx, _Atlas.z - 1.0) * step(0.0, ty) * step(ty, _Atlas.w - 1.0);
    float2 uv = float2((col * _Atlas.z + tx + 0.5) / _Atlas.x, 1.0 - (row * _Atlas.w + ty + 0.5) / _Atlas.y);
    float4 s = ZTEX(_MainTex, uv);
    float a = s.a * inside * vis;
    a = a * (1.0 - step(t, _Spawn) * etf_eq(floor(s.r * 7.0 + 0.5), 0.0));
    // ramp step + heat (pixel-stepped tell progress; full in commit / release) + per-pixel ember flicker on glow pixels
    float hp = lerp(floor(pg * _HeatSteps) / max(_HeatSteps, 1.0), 1.0, max(inC, pastL));
    float idx = floor(s.r * 7.0 + 0.5) + floor(s.b * _Heat * hp + 0.5) + floor(s.b * _HeatC * inC + 0.5);
    float fl = step(etf_hash(w + float2(floor(t * _FlickFps) * 17.0, 3.0)), _Flick) * step(0.01, s.g);
    idx = clamp(idx - fl, 0.0, 7.0);
    float4 c = ETF_Ramp(idx);
    a = a * step(_Fade, etf_hash(w * 0.37 + float2(3.1, 1.7)));
    float gk = lerp(_GlowPre, 1.0, max(inC, pastL)) * _GlowGain * s.g;
    float3 g = min(c.rgb * gk, float3(_GlowCap, _GlowCap, _GlowCap));
    float isG = step(0.5, _Layer);
    return float4(lerp(c.rgb, g, isG), a * lerp(1.0, step(0.01, s.g), isG));
}
