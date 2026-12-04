// Gonggong Frost Wall GROUND frost line (fx_frostwall, 4 Dec 2026). Multiply-blended floor tint (Blend DstColor SrcColor, 0.5 = no
// change) along the bowed wall line, plus an additive glow twin for a subtle rim. One ground quad at the wall middle (_Origin = wall mid).
// Geometry from the live wall: _LenPx = fwLen x 16, _BowPx = fwBow x 16, _SegN = fwN, _Dir = wall bow direction (unit), _CrRPx = fwCrR x 16.
// Crystal i sits at f = i/(N-1)*2-1: mid + n f L/2 + dir bow (1 - f^2). The shader rebuilds that polyline, so no per-crystal data is needed.
// _AliveMask: dead crystals leave a faint scar (share _ScarK of the frost) so the breaks read on the floor too.
// _MatTex = FB_Frost 128x48 unrolled (x = along s period 128, row 0 = lighted side): R darken, G lift, B rim light, A reveal.
// No if-blocks on material floats.
float fb_bit(float mask, float i) { return zmod(floor(mask / exp2(i) + 0.001), 2.0); }
void fb_seg(float2 p, float2 a, float2 b, out float d, out float t, out float side, out float2 tg, out float raw)
{
    float2 ab = b - a; float ll = max(dot(ab, ab), 1e-4);
    raw = dot(p - a, ab) / ll;
    t = zsat(raw);
    float2 q = a + ab * t; float2 e = p - q;
    d = length(e); tg = ab / sqrt(ll);
    side = tg.x * e.y - tg.y * e.x;
}
float4 FB_Frag(float2 p, float2 w)
{
    float n = clamp(_SegN, 2.0, 8.0);
    float2 dir = _Dir.xy / max(length(_Dir.xy), 1e-3);
    float2 nrm0 = float2(-dir.y, dir.x);
    float L = _LenPx; float Bw = _BowPx;
    float best = 1e9; float bs = 0.0; float bside = 0.0; float2 btg = float2(1.0, 0.0); float bseg = 0.0;
    float bpast = 0.0;
    float2 prev = float2(0.0, 0.0); float cum = 0.0;
    // nodes: start extension, crystals 0..n-1, end extension (n + 2 nodes, max 10). Fixed 10 iterations, inactive ones skipped by step.
    for (int k = 0; k < 10; k++)
    {
        float fk = k;
        float isNode = step(fk, n + 1.0);
        float ci = clamp(fk - 1.0, 0.0, n - 1.0);
        float f = ci / (n - 1.0) * 2.0 - 1.0;
        float2 c = nrm0 * f * L * 0.5 + dir * Bw * (1.0 - f * f);
        // extensions: along end tangents
        float f0 = -1.0; float f1 = -1.0 + 2.0 / (n - 1.0);
        float2 c0 = nrm0 * f0 * L * 0.5 + dir * Bw * (1.0 - f0 * f0);
        float2 c1 = nrm0 * f1 * L * 0.5 + dir * Bw * (1.0 - f1 * f1);
        float2 sExt = c0 + (c0 - c1) / max(length(c0 - c1), 1e-3) * _CrRPx;
        float g0 = 1.0; float g1 = 1.0 - 2.0 / (n - 1.0);
        float2 e0 = nrm0 * g0 * L * 0.5 + dir * Bw * (1.0 - g0 * g0);
        float2 e1 = nrm0 * g1 * L * 0.5 + dir * Bw * (1.0 - g1 * g1);
        float2 eExt = e0 + (e0 - e1) / max(length(e0 - e1), 1e-3) * _CrRPx;
        float2 node = lerp(c, sExt, step(fk, 0.5));
        node = lerp(node, eExt, step(n + 0.5, fk));
        float seglen = length(node - prev);
        float d, t, side; float2 tg; float raw;
        fb_seg(p, prev, node, d, t, side, tg, raw);
        float valid = isNode * step(0.5, fk);
        float upd = valid * step(d, best);
        best = lerp(best, d, upd); bs = lerp(bs, cum + t * seglen, upd); bside = lerp(bside, side, upd); btg = lerp(btg, tg, upd);
        // past the outer ends the nearest point is an end node: flag it so the frost stops there (rounded cap) instead of running on
        float isStart = step(fk, 1.5) * step(1.5, fk + 1.0);            // k == 1: first drawn piece (start ext -> crystal 0)
        float isEnd = step(n + 0.5, fk) * step(fk, n + 1.5);             // k == n + 1: last piece (-> end ext)
        float past = isStart * step(raw, -0.0001) + isEnd * step(1.0001, raw);
        bpast = lerp(bpast, past, upd);
        // segment index: between node k-1 and node k -> crystal segment clamp(k-2) ... compute later from s
        cum += seglen * valid;
        prev = lerp(prev, node, isNode);
    }
    float total = cum;
    float2 nn = float2(-btg.y, btg.x);
    float upv = lerp(-nn.x, nn.y, step(0.35, abs(nn.y)));
    float uu = bside * lerp(-1.0, 1.0, step(0.0, upv));
    float tx = floor(zmod(bs + _SOff, 128.0));
    float tyf = 24.0 - uu;
    float ty = clamp(floor(tyf), 0.0, 47.0);
    float4 m = ZTEX(_MatTex, float2((tx + 0.5) / 128.0, 1.0 - (ty + 0.5) / 48.0)) * step(0.0, tyf) * step(tyf, 47.999);
    // segment ownership from s (boundaries halfway between crystals). Crystal arc positions: approximate by node cumulative -> use uniform spacing in arc
    // crystal i node index = i+1. Arc of crystal i ~ _CrRPx + i * (total - 2*_CrRPx)/(n-1)
    float span = (total - 2.0 * _CrRPx) / (n - 1.0);
    float fi = clamp(floor((bs - _CrRPx) / max(span, 1e-3) + 0.5), 0.0, n - 1.0);
    // jagged segment boundaries: offset the boundary by a 2-3 px step pattern across u (a broken-ice edge on the floor)
    float jag = (step(0.5, zmod(floor((uu + 24.0) / 3.0), 2.0)) - 0.5) * 3.0 + (step(0.5, zmod(floor((uu + 24.0) / 7.0), 2.0)) - 0.5) * 1.5;
    float fj = clamp(floor((bs + jag - _CrRPx) / max(span, 1e-3) + 0.5), 0.0, n - 1.0);
    float aliveSeg = fb_bit(_AliveMask, fj);
    float scar = lerp(_ScarK, 1.0, aliveSeg);
    // life: grow in from the centre outward over _InS, dissolve in the last _OutS
    float t = _FxTime;
    float mid = total * 0.5;
    float grow = zsat(_Form);
    float front = grow * (mid + 20.0);
    float grown = step(abs(bs - mid) + m.a * 6.0, front + 0.001);
    float fade = 1.0 - zsat(_Fade);
    float capped = 1.0 - step(0.5, bpast);
    float on = capped * grown * step(0.002, m.a) * step(m.a, fade * 1.02 + 0.001 * step(fade, 0.999) * 0.0 + (1.0 - step(0.001, _Fade)));
    // multiply body
    float mDark = zsat(m.r * _MatDark * _K * scar * on);
    float mLift = m.g * _MatLift * scar * on;
    float3 back = lerp(float3(0.5, 0.5, 0.5), 0.5 * _Shade.rgb, mDark) * (1.0 + mLift);
    // glow twin: rim glints, slow breath 2.4 s in 5 steps
    float ph = 0.5 + 0.5 * cos(t * 6.2831853 / 2.4);
    float breath = 0.7 + 0.3 * floor(ph * 4.0 + 0.5) / 4.0;
    float3 g = min(_MatGlow.rgb * (m.b * _GlowIdle * breath * _GlowGain * _K), float3(_GlowCap, _GlowCap, _GlowCap)) * on * scar;
    float isG = step(0.5, _Layer);
    float cov = lerp(step(0.0005, mDark + mLift), step(0.0005, g.r + g.g + g.b), isG);
    return float4(lerp(back, g, isG), cov);
}
