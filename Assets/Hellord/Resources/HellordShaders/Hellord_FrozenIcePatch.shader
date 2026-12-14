// Hellord Frozen Hell slide-hazard ICE PATCH (HFX, 14 Dec 2026). Built-in pipeline, SpriteRenderer.
// Thin translucent ice on cold slate: the floor shows through a cool tint, soft broken rime edge, diagonal reflection streaks,
// 3 px cracks, slow shine sweep. All pattern work is pixel-snapped to the world 16 PPU grid and anchored to the patch (not the screen).
// Output is PREMULTIPLIED (Blend One OneMinusSrcAlpha). No if-blocks on material floats. Colours are Endesga 32 (set in the .mat, gamma hex).
Shader "Hellord/Frozen/IcePatch"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Field: R footprint SDF, G/B crack sets A/B distance, A thickness. LINEAR (sRGB off), Bilinear, Clamp, no mips", 2D) = "gray" {}
        _PPU ("Pixels per unit (locked 16)", Float) = 16
        _RefRx ("px. Half width of the ellipse the field was baked for (all px widths below scale with live Rx / this)", Float) = 43
        _Seed ("Extra seed 0..1 (the vertex colour red adds the per-patch seed: sr.color = new Color(seed, 0, 0, alpha))", Float) = 0
        _Alpha ("Patch opacity multiplier (HellordTuning.frozenIceAlpha arrives via sr.color.a too)", Range(0,1)) = 1
        _TintCol ("Interior tint (124e89)", Color) = (0.071, 0.306, 0.537, 1)
        _TintA ("Interior tint opacity (the slate shows through the rest)", Range(0,1)) = 0.36
        _SheenCol ("Cool sheen on the thicker interior (8b9bb4)", Color) = (0.545, 0.608, 0.706, 1)
        _SheenA ("Sheen opacity (keeps the patch readable on the dark base floor)", Range(0,1)) = 0.14
        _LipCol ("Thick-ice lip just inside the edge (262b44)", Color) = (0.149, 0.169, 0.267, 1)
        _LipA ("Lip opacity at the edge", Range(0,1)) = 0.55
        _LipW ("px. Lip width", Float) = 7
        _RimCol ("Rime (8b9bb4)", Color) = (0.545, 0.608, 0.706, 1)
        _RimHi ("Rime sparkle (c0cbdc, sparse)", Color) = (0.753, 0.796, 0.863, 1)
        _RimIn ("px. Rime reach inside the edge", Float) = 5
        _RimOut ("px. Rime reach outside the edge", Float) = 6
        _StreakCol ("Reflection streaks (c0cbdc)", Color) = (0.753, 0.796, 0.863, 1)
        _StreakA ("Streak opacity", Range(0,1)) = 0.30
        _StreakDir ("Streak direction in px (x, y), screen-fixed light", Vector) = (0.82, 0.57, 0, 0)
        _CrackCol ("Crack core (181425)", Color) = (0.094, 0.078, 0.145, 1)
        _CrackA ("Crack core opacity", Range(0,1)) = 0.55
        _CrackHW ("px. Crack half width (1.5 = 3 px wide, CRT safe)", Float) = 1.5
        _CrackLipCol ("Crack lit side (8b9bb4)", Color) = (0.545, 0.608, 0.706, 1)
        _ShineCol ("Shine (c0cbdc)", Color) = (0.753, 0.796, 0.863, 1)
        _ShineCycles ("Shine sweeps per second (0.16 = one every 6.25 s)", Float) = 0.16
        _ShineW ("px. Shine band width", Float) = 9
        _GlowGain ("Shine gain (house cap <= 0.7)", Float) = 0.7
        _GlowCap ("Shine clamp (house cap <= 0.38)", Range(0,1)) = 0.38
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" "CanUseSpriteAtlas"="False" }
        Cull Off ZWrite Off ZTest LEqual
        Blend One OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _PPU, _RefRx, _Seed, _Alpha, _TintA, _SheenA, _LipA, _LipW, _RimIn, _RimOut, _StreakA, _CrackA, _CrackHW, _ShineCycles, _ShineW, _GlowGain, _GlowCap;
            float4 _TintCol, _SheenCol, _LipCol, _RimCol, _RimHi, _StreakCol, _StreakDir, _CrackCol, _CrackLipCol, _ShineCol;
            struct VIn { float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct V2F { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 wp : TEXCOORD1; float4 color : COLOR; };
            V2F vert(VIn v)
            {
                V2F o; float4 w = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0));
                o.pos = mul(UNITY_MATRIX_VP, w); o.uv = v.uv; o.wp = w.xy; o.color = v.color; return o;
            }
            float h12(float2 p) { float3 p3 = frac(float3(p.xyx) * 0.1031); p3 += dot(p3, p3.yzx + 33.33); return frac((p3.x + p3.y) * p3.z); }
            float vn(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(h12(i), h12(i + float2(1, 0)), f.x), lerp(h12(i + float2(0, 1)), h12(i + float2(1, 1)), f.x), f.y); }
            // premultiplied "over": P = colour*a + P*(1-a), A = a + A*(1-a)
            void ov(inout float3 P, inout float A, float3 c, float a) { P = c * a + P * (1.0 - a); A = a + A * (1.0 - a); }
            float4 frag(V2F i) : SV_Target
            {
                float2 px = i.wp * _PPU;
                float2 snap = floor(px) + 0.5;
                float2 inv = float2(ddx(i.uv.x) / (ddx(px.x) + 1e-7), ddy(i.uv.y) / (ddy(px.y) + 1e-7)); // uv per world px
                float2 wh = 1.0 / max(abs(inv), 1e-6);                                                   // live patch size in px (w, h)
                float2 uvS = i.uv + (snap - px) * inv;                                                   // pixel-snapped uv
                float seed = frac(i.color.r * 7.0 + _Seed);
                float fx = step(0.5, frac(seed * 7.31)), fy = step(0.5, frac(seed * 13.7)), sel = step(0.5, frac(seed * 3.9));
                float2 uvF = float2(lerp(uvS.x, 1.0 - uvS.x, fx), lerp(uvS.y, 1.0 - uvS.y, fy));
                float2 q = (uvS - 0.5) * wh;                       // px from the centre, unflipped (the light and the streaks are screen-fixed)
                float2 c = floor(q); float2 so = float2(seed * 31.7, seed * 17.3);
                float s = (wh.x * 0.5) / _RefRx;                   // live size / baked size
                float4 f = tex2D(_MainTex, uvF);
                float din = (f.r * 2.0 - 1.0) * 16.0 * s;          // px inside the sheet (negative outside)
                float nA = vn(q * 0.14 + so), nB = vn(q * 0.45 + so + 9.3);
                float dj = din + (nA - 0.5) * 6.0 + (nB - 0.5) * 2.5 + (h12(c + so) - 0.5) * 1.2;
                float ins = step(0.0, dj);
                float3 P = float3(0, 0, 0); float A = 0.0;
                // 1 interior tint, posterised thickness (3 steps) so the slate shows through unevenly
                float th = floor(saturate(f.a + (nA - 0.5) * 0.35) * 3.0) / 3.0;
                ov(P, A, _TintCol.rgb, _TintA * (0.55 + 0.9 * th) * ins);
                ov(P, A, _SheenCol.rgb, _SheenA * th * ins);
                // 2 thick-ice lip inside the edge (3 steps)
                float lipv = ceil(saturate(1.0 - dj / (_LipW * s)) * 3.0) / 3.0;
                ov(P, A, _LipCol.rgb, _LipA * lipv * ins);
                // 3 reflection streaks along _StreakDir, 3 px bands, fixed per patch
                float2 sd = normalize(_StreakDir.xy);
                float sa = dot(q, sd), sb = dot(q, float2(-sd.y, sd.x));
                float bi = floor(sb / 6.0), fb = sb - bi * 6.0;
                float hb = h12(float2(bi, 3.0) + so), hl = h12(float2(bi, 7.0) + so), hs = h12(float2(bi, 11.0) + so);
                float a0 = (hs - 0.5) * 70.0, len = (12.0 + hl * 26.0) * s;
                float strk = step(0.42, hb) * step(fb, 3.0) * step(a0, sa) * step(sa, a0 + len) * step(3.0, dj);
                ov(P, A, _StreakCol.rgb, _StreakA * strk * (0.6 + 0.4 * step(0.5, hl)));
                // 4 cracks, 3 px wide core + a lit side
                float dcr = lerp(f.g, f.b, sel) * 16.0 * s + (nB - 0.5) * 0.9;
                float body = step(2.0, dj);
                float core = step(dcr, _CrackHW) * body;
                float lit = step(_CrackHW, dcr) * step(dcr, _CrackHW + 1.3) * step(0.45, h12(c + so + 5.0)) * body;
                ov(P, A, _CrackLipCol.rgb, 0.35 * lit);
                ov(P, A, _CrackCol.rgb, _CrackA * core);
                // 5 broken rime edge: dithered by a 1 px hash, gaps from low-frequency noise, denser at the edge
                float pin = saturate(1.0 - dj / (_RimIn * s)), pout = saturate(1.0 + dj / (_RimOut * s));
                float pr = lerp(pout, pin, ins) * (0.35 + 0.95 * vn(q * 0.2 + so + 41.0));
                float hr = 0.5 * h12(c + so + 2.0) + 0.5 * h12(floor(c * 0.5) + so + 4.0);
                float rime = step(hr, pr * 0.95);
                float hi = step(0.78, h12(c + so + 11.0));
                ov(P, A, lerp(_RimCol.rgb, _RimHi.rgb, hi), rime * lerp(0.55, 0.85, ins));
                // 6 slow shine: one soft band across the streaks, 3 posterised steps, never above the house cap
                float ph = frac(_Time.y * _ShineCycles + seed);
                float sp = (ph * 2.6 - 1.3) * wh.x * 0.5;
                float band = saturate(1.0 - abs(sb - sp) / _ShineW);
                band = floor(band * 3.0 + 0.5) / 3.0;
                float shine = min(_GlowGain * 0.5 * band * (0.45 + 0.9 * strk + 0.4 * core), _GlowCap);
                ov(P, A, _ShineCol.rgb, shine * ins * step(3.0, dj));
                // footprint = the hazard ellipse; patch opacity
                float2 e = (uvS - 0.5) * 2.0; float ell = step(dot(e, e), 1.0);
                float m = ell * i.color.a * _Alpha;
                return float4(P * m, A * m);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
