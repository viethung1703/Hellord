// Hellord / Gonggong Frost Wall ground frost line (fx_frostwall, 4 Dec 2026): multiply floor tint + additive rim twin, bowed with the wall.
// SubShader 1 = URP, SubShader 2 = built-in. Not wired. Not tested in Unity.
Shader "Hellord/Gonggong/FrostBase"
{
    Properties
    {
        [NoScaleOffset] _MatTex ("FB_Frost 128x48 unrolled ground frost (R darken, G lift, B rim light, A reveal). LINEAR (sRGB off), Point, Repeat X / Clamp Y", 2D) = "black" {}
        _Origin ("Pivot = wall middle (crystal chord centre), world units", Vector) = (0, 0, 0, 0)
        _PPU ("Pixels per unit", Float) = 16
        _FxTime ("Seconds since the wall was cast", Float) = 0
        _StepFps ("Animation step rate", Float) = 15
        _Seed ("Per-instance seed", Float) = 0
        _Layer ("0 = multiply body (DstColor SrcColor), 1 = glow twin (additive)", Float) = 0
        _GlowGain ("Glow gain (<= 0.7)", Float) = 0.7
        _GlowCap ("Glow clamp (<= 0.38)", Range(0,1)) = 0.38
        _Dir ("Wall bow direction (unit, from hero to cursor)", Vector) = (1, 0, 0, 0)
        _Shade ("Multiply target of the darken (0e0a12)", Color) = (0.0044, 0.0030, 0.0060, 1)
        _MatGlow ("Rim light colour (frost 2ce8f5)", Color) = (0.0252, 0.8069, 0.9131, 1)
        _LenPx ("Wall length px (live fwLen1682 x 16)", Float) = 112
        _BowPx ("Bow depth px (live fwBow1682 x 16)", Float) = 17.6
        _SegN ("Crystal count (live fwN1682)", Float) = 7
        _CrRPx ("Crystal radius px (live fwCrR1682 x 16)", Float) = 7.2
        _AliveMask ("sum 2^i for alive crystals", Float) = 127
        _ScarK ("Frost strength left where a crystal is gone (faint scar)", Float) = 0.35
        _SOff ("Along-wall art offset px", Float) = 0
        _K ("Per-floor strength (Ox 1.1, Burning 1.15, Mortar 1.0, Frozen 1.3)", Float) = 1
        _MatDark ("Darken weight of R", Float) = 1
        _MatLift ("Lift weight of G", Float) = 0.3
        _Form ("Form 0..1 (frost spreads from the centre outward)", Range(0,1)) = 1
        _Fade ("Dissolve 0..1", Range(0,1)) = 0
        _GlowIdle ("Rim light level", Float) = 0.6
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src blend (body 2 DstColor, glow 1)", Float) = 2
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst blend (body 3 SrcColor, glow 1)", Float) = 3

    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off ZWrite Off ZTest LEqual Blend [_SrcBlend] [_DstBlend]
        Pass
        {
            Name "GonggongFX"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #define ZFX_URP 1
            #include "GonggongFX_Pipeline.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Origin;
                float _PPU;
                float _FxTime;
                float _StepFps;
                float _Seed;
                float _Layer;
                float _GlowGain;
                float _GlowCap;
                float4 _Dir;
                float4 _Shade;
                float4 _MatGlow;
                float _LenPx;
                float _BowPx;
                float _SegN;
                float _CrRPx;
                float _AliveMask;
                float _ScarK;
                float _SOff;
                float _K;
                float _MatDark;
                float _MatLift;
                float _Form;
                float _Fade;
                float _GlowIdle;
                float _SrcBlend; float _DstBlend;
            CBUFFER_END
            sampler2D _MatTex;
            #include "GonggongFX_Core.hlsl"
            #define ZFX_Frag FB_Frag
            #include "GonggongFX_FrostBase.hlsl"
            #include "GonggongFX_Pass.hlsl"
            ENDHLSL
        }
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off ZWrite Off ZTest LEqual
        Pass
        {
            Blend [_SrcBlend] [_DstBlend]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "GonggongFX_Pipeline.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Origin;
                float _PPU;
                float _FxTime;
                float _StepFps;
                float _Seed;
                float _Layer;
                float _GlowGain;
                float _GlowCap;
                float4 _Dir;
                float4 _Shade;
                float4 _MatGlow;
                float _LenPx;
                float _BowPx;
                float _SegN;
                float _CrRPx;
                float _AliveMask;
                float _ScarK;
                float _SOff;
                float _K;
                float _MatDark;
                float _MatLift;
                float _Form;
                float _Fade;
                float _GlowIdle;
                float _SrcBlend; float _DstBlend;
            CBUFFER_END
            sampler2D _MatTex;
            #include "GonggongFX_Core.hlsl"
            #define ZFX_Frag FB_Frag
            #include "GonggongFX_FrostBase.hlsl"
            #include "GonggongFX_Pass.hlsl"
            ENDHLSL
        }
    }
    Fallback Off
}
