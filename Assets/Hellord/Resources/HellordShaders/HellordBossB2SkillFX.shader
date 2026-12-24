// Hellord Boss Batch 2 Skill FX Companion Shader (Built-in RP / UnityCG)
// Pairs with the native 1x Endesga-32 sprite strips in berserk_diyu_bosses_batch2_skillfx_dec24/.
// Features:
//   1. Hard alpha cutout (clip(a - 0.5)) - preserves strict 0/255 pixel alpha, zero soft-blur bleed.
//   2. Pixel-snapped UV heat/boil warp (optional per-skill; snaps to texel grid so 1x pixels stay crisp).
//   3. Brief spawn/impact flash (_Flash 0..1) ramping toward Endesga-32 cream/white without washing out silhouettes.
//   4. Optional palette-locked outer rim accent (_RimColor, _RimStrength) for extra threat on dark floors.
Shader "Hellord/BossB2SkillFX"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _TexelSizePx ("Sprite Size (W, H, 0, 0)", Vector) = (64, 64, 0, 0)
        _WarpAmpPx ("Pixel Warp Amp (px, 0=off)", Range(0, 2)) = 0.0
        _WarpFreq ("Warp Freq", Range(1, 24)) = 10.0
        _WarpSpeed ("Warp Speed", Range(0, 30)) = 14.0
        _Flash ("Spawn/Impact Flash", Range(0, 1)) = 0.0
        _FlashColor ("Flash Color (Endesga-32)", Color) = (1, 1, 1, 1)
        _RimStrength ("Rim Accent (0=off)", Range(0, 1)) = 0.0
        _RimColor ("Rim Color (Endesga-32)", Color) = (0.894, 0.231, 0.267, 1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "TransparentCutout"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            fixed4 _Color;
            float4 _TexelSizePx;
            float _WarpAmpPx;
            float _WarpFreq;
            float _WarpSpeed;
            float _Flash;
            fixed4 _FlashColor;
            float _RimStrength;
            fixed4 _RimColor;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.texcoord = IN.texcoord;
                OUT.color = IN.color * _Color;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float2 uv = IN.texcoord;

                // Optional texel-snapped boiling/shimmer warp (0 for mirror shards, 0.5-1.0 px for clot orb / oil geyser)
                if (_WarpAmpPx > 0.01)
                {
                    float2 texDims = max(float2(16.0, 16.0), _TexelSizePx.xy);
                    float2 pxCoord = floor(uv * texDims);
                    float wave = sin(pxCoord.y * (_WarpFreq * 0.15) + _Time.y * _WarpSpeed);
                    float shiftPx = round(wave * _WarpAmpPx);
                    uv.x += shiftPx / texDims.x;
                }

                fixed4 c = tex2D(_MainTex, uv) * IN.color;
                clip(c.a - 0.5);
                c.a = 1.0;

                // Optional 1px inner-edge rim accent (palette-locked)
                if (_RimStrength > 0.01)
                {
                    float2 stepUv = _MainTex_TexelSize.xy;
                    float aL = tex2D(_MainTex, uv + float2(-stepUv.x, 0)).a;
                    float aR = tex2D(_MainTex, uv + float2( stepUv.x, 0)).a;
                    float aU = tex2D(_MainTex, uv + float2(0,  stepUv.y)).a;
                    float aD = tex2D(_MainTex, uv + float2(0, -stepUv.y)).a;
                    float isEdge = step(aL * aR * aU * aD, 0.5);
                    c.rgb = lerp(c.rgb, _RimColor.rgb, isEdge * _RimStrength);
                }

                // Brief spawn/impact flash (drive 1 -> 0 over 0.05-0.08s on spawn/pop)
                c.rgb = lerp(c.rgb, _FlashColor.rgb, saturate(_Flash));
                return c;
            }
            ENDCG
        }
    }
}
