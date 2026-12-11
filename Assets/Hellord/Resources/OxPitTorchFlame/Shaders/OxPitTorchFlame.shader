// Ox Pit wall-torch flame (HFX, 10 Dec 2026). Built-in renderer path (one CG program, no pipeline includes).
// Plays the hand-made 8-frame sheet OTF_Flame_Sheet (16x24 cells, left to right) on ONE SpriteRenderer whose sprite is cell 0
// (rect 0,0,16,24, pivot bottom-centre = the torch flame anchor). The fragment finds which texel of cell 0 it is on, then reads
// the same texel from the animated cell, so the quad never changes size and the pivot stays on the anchor.
// Motion: stepped frame loop at _Fps, plus a slow brightness breath (_FlickerHz, sine) and an optional 1 px heat sway of the
// upper flame / ember (_WobbleAmpPx, slow sine, rounded to whole px). No strobing: both sines run well under 2.5 changes/s.
// All animation maths is branchless (step/lerp only). Output is premultiplied-free straight alpha: Blend SrcAlpha OneMinusSrcAlpha.
Shader "Hellord/OxPit/TorchFlame"
{
    Properties
    {
        [PerRendererData] _MainTex ("Flame sheet OTF_Flame_Sheet (colour art, sRGB ON)", 2D) = "white" {}
        _SheetPx ("Sheet size in texels (w, h)", Vector) = (128, 24, 0, 0)
        _CellPx ("Cell size in texels (w, h)", Vector) = (16, 24, 0, 0)
        _Frames ("Frame count", Float) = 8
        _Fps ("Frame rate of the loop", Float) = 8
        _Seed ("Per-torch phase offset in frames (0..8), desyncs neighbouring torches", Float) = 0
        _FlickerHz ("Brightness breath frequency in Hz (keep <= 1.2)", Float) = 0.7
        _FlickerAmp ("Brightness breath depth (0.05 = +/-5%)", Float) = 0.05
        _WobbleAmpPx ("Heat sway of the upper flame, px (0 = off; default 0 keeps the hand-drawn frames as drawn)", Float) = 0
        _WobbleHz ("Heat sway frequency in Hz (keep <= 1.2)", Float) = 0.9
        _WobbleFromTopPx ("Rows from the cell top that may sway (tip + ember)", Float) = 11
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst", Float) = 10
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" "CanUseSpriteAtlas"="False" }
        Cull Off ZWrite Off ZTest LEqual
        Blend [_SrcBlend] [_DstBlend]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _SheetPx, _CellPx;
            float _Frames, _Fps, _Seed, _FlickerHz, _FlickerAmp, _WobbleAmpPx, _WobbleHz, _WobbleFromTopPx;

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 col : COLOR; float2 uv : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.col = v.color;
                o.uv = v.uv;
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float2 sheet = max(_SheetPx.xy, 1.0);
                float2 cell = max(_CellPx.xy, 1.0);
                // texel of cell 0 under this fragment (x from the left, y from the BOTTOM of the texture)
                float2 t = floor(i.uv * sheet);
                t = clamp(t, 0.0, cell - 1.0);
                float rowTop = cell.y - 1.0 - t.y;            // 0 = top row of the cell

                float time = _Time.y;
                float frames = max(_Frames, 1.0);
                float f = floor(time * _Fps + _Seed);
                f = f - frames * floor(f / frames);          // loop index 0..frames-1

                // heat sway: slow sine, whole-px, only on the upper rows (weight 1 above _WobbleFromTopPx, fades over 3 rows)
                float sway = sin(6.2831853 * _WobbleHz * time + _Seed * 2.39996);
                float wTop = saturate((_WobbleFromTopPx - rowTop) / 3.0);
                float dx = floor(sway * _WobbleAmpPx * wTop + 0.5);

                // read the animated cell; if the sway pushes the read outside the cell, that pixel is empty
                float sx = t.x - dx;
                float inside = step(0.0, sx) * step(sx, cell.x - 1.0);
                float2 suv = float2((f * cell.x + clamp(sx, 0.0, cell.x - 1.0) + 0.5) / sheet.x, (t.y + 0.5) / sheet.y);
                float4 c = tex2Dlod(_MainTex, float4(suv, 0.0, 0.0));
                c.a *= inside;

                float breath = 1.0 + _FlickerAmp * sin(6.2831853 * _FlickerHz * time + _Seed * 1.61803);
                c.rgb *= breath * i.col.rgb;
                c.a *= i.col.a;
                return c;
            }
            ENDCG
        }
    }
    Fallback Off
}
