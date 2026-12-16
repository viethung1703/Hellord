// Hellord / Zhurong Flammability curse GROUND effect v3 (HFX, 16 Dec 2026). NEW shader file: ZhurongFX_Ground is shared by 6 other effects, so it is not touched.
// Only ZFX_Flammability_Curse and ZFX_Flammability_Curse_Glow point at this one. Same drive interface (_Origin/_FxTime/_Seed/_Ignite/_Cool/_Radius).
// Base layer = MULTIPLY on the floor (Blend DstColor Zero), glow layer = additive (One One). Maths: ZhurongFX_FlammGround.hlsl. Includes ZhurongFX_Pipeline.hlsl from the repo.
Shader "Hellord/Zhurong/FlammGround"
{
    Properties
    {
        [NoScaleOffset] _MaskTex ("Mask (FlammGround_Mask128): R soft noise, G soft noise 2, B crack edge distance /12 px. LINEAR (sRGB off), Bilinear, Repeat, no mips", 2D) = "gray" {}
        _Origin ("Pivot world xy (units). Code sets it every frame", Vector) = (0, 0, 0, 0)
        _PPU ("Pixels per unit", Float) = 16
        _FxTime ("Seconds since spawn (code)", Float) = 0
        _StepFps ("Animation step rate", Float) = 15
        _Seed ("Per-instance seed 0..1", Float) = 0
        _Layer ("0 = base (multiply), 1 = glow (additive)", Float) = 0
        _GlowGain ("Glow gain (glow material only; house core cap 0.7, VH wants it quiet so the mat uses 0.5)", Float) = 0.5
        _Radius ("Outer radius px (ground plane, x axis). Code: R * 16", Float) = 48
        _Squash ("Ground ellipse y scale (HellFX.GroundYSquash = 0.6)", Float) = 0.6
        _Ignite ("Ignite 0..1 (code, over the delay)", Range(0,1)) = 1
        _Cool ("Cool / die 0..1 (code)", Range(0,1)) = 0
        _Amount ("Overall strength of the floor tint", Range(0,1)) = 1
        _EdgeSoft ("Soft edge width, fraction of radius", Range(0.05,0.6)) = 0.30
        _EdgeWarp ("Edge wobble, fraction of radius", Range(0,0.6)) = 0.26
        _TintIn ("Floor multiply, interior (gamma hex-style; shader receives linear)", Color) = (0.86, 0.74, 0.70, 1)
        _TintRim ("Floor multiply, soft rim band (gamma)", Color) = (0.72, 0.55, 0.52, 1)
        _TintCrack ("Floor multiply, cracks (gamma)", Color) = (0.48, 0.36, 0.36, 1)
        _CrackOn ("Crack coverage threshold (higher = fewer cracks)", Range(0,1)) = 0.58
        _CrackHW ("Crack half width, ground px (2.4 -> about 3 px tall after the 0.6 squash)", Float) = 2.4
        _EmberHW ("Ember line half width, ground px", Float) = 1.5
        _HaloHW ("Crack halo half width, ground px", Float) = 4.0
        _EmberA ("Ember dark red (a22633)", Color) = (0.635, 0.149, 0.200, 1)
        _EmberB ("Ember red-orange (e43b44)", Color) = (0.894, 0.231, 0.267, 1)
        _EmberC ("Ember orange (f77622)", Color) = (0.969, 0.463, 0.133, 1)
        _MoteHot ("Mote hot (feae34)", Color) = (0.996, 0.682, 0.204, 1)
        _FlickerHz ("Ember pulse, cycles per second (3 bands, so about 4 x this many changes/s; keep <= 0.5)", Float) = 0.4
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src blend (base 2 DstColor = multiply, glow 1 One)", Float) = 2
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst blend (base 0 Zero, glow 1 One)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" "CanUseSpriteAtlas"="False" }
        Cull Off ZWrite Off ZTest LEqual Blend [_SrcBlend] [_DstBlend]
        Pass
        {
            Name "ZhurongFX"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #define ZFX_URP 1
            #include "ZhurongFX_Pipeline.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Origin; float _PPU; float _FxTime; float _StepFps; float _Seed; float _Layer; float _GlowGain;
                float _Radius; float _Squash; float _Ignite; float _Cool; float _Amount; float _EdgeSoft; float _EdgeWarp;
                float4 _TintIn; float4 _TintRim; float4 _TintCrack; float _CrackOn; float _CrackHW; float _EmberHW; float _HaloHW;
                float4 _EmberA; float4 _EmberB; float4 _EmberC; float4 _MoteHot; float _FlickerHz;
                float _SrcBlend; float _DstBlend;
            CBUFFER_END
            sampler2D _MaskTex;
            #include "ZhurongFX_FlammGround.hlsl"
            ENDHLSL
        }
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" "CanUseSpriteAtlas"="False" }
        Cull Off ZWrite Off ZTest LEqual
        Pass
        {
            Blend [_SrcBlend] [_DstBlend]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "ZhurongFX_Pipeline.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Origin; float _PPU; float _FxTime; float _StepFps; float _Seed; float _Layer; float _GlowGain;
                float _Radius; float _Squash; float _Ignite; float _Cool; float _Amount; float _EdgeSoft; float _EdgeWarp;
                float4 _TintIn; float4 _TintRim; float4 _TintCrack; float _CrackOn; float _CrackHW; float _EmberHW; float _HaloHW;
                float4 _EmberA; float4 _EmberB; float4 _EmberC; float4 _MoteHot; float _FlickerHz;
                float _SrcBlend; float _DstBlend;
            CBUFFER_END
            sampler2D _MaskTex;
            #include "ZhurongFX_FlammGround.hlsl"
            ENDHLSL
        }
    }
    Fallback Off
}
