// Hellord / Zhurong Flammability curse GROUND effect v4 (MoneyMaker redo, 16 Dec 2026). Replaces HFX v3 (same shader name, same file names, same .shader GUID).
// Look: hand-made pixel art (FlammGround_Art: molten veins, scorch blotches, char flecks; FlammGround_Ring: the rim's ember/char/gap pattern)
// driven by a small shader for the fuse ignite, smoulder crawl, landing flare and burn-out. Reference: PoE 2 Flammability (thin ember-wire circle + molten tendrils).
// Base layer = MULTIPLY on the floor (Blend DstColor Zero); ember pixels write 0 here so the glow layer's colour lands exactly (crisp palette pixels).
// Glow layer = additive (One One), _GlowGain 1. Same drive interface: _Origin/_FxTime/_Seed/_Ignite/_Cool/_Radius. Maths: ZhurongFX_FlammGround.hlsl.
Shader "Hellord/Zhurong/FlammGround"
{
    Properties
    {
        [NoScaleOffset] _ArtTex ("FlammGround_Art 128x80: R vein growth order, G 255 core / 110 lip, B scorch level*40 (4,5 = flecks), A smoulder spot. POINT, Clamp, sRGB OFF, no mips, uncompressed", 2D) = "black" {}
        [NoScaleOffset] _RingTex ("FlammGround_Ring 128x1: R rim class*60 (0 gap,1 char,2..4 ember), G soot depth*60. POINT, Repeat, sRGB OFF, no mips, uncompressed", 2D) = "black" {}
        _Origin ("Pivot world xy (units). Code sets it every frame", Vector) = (0, 0, 0, 0)
        _PPU ("Pixels per unit", Float) = 16
        _FxTime ("Seconds since spawn (code; includes the delay)", Float) = 0
        _Delay ("Ignite delay seconds (for the landing flare timing)", Float) = 1.5
        _StepFps ("Animation step rate (pixel-art cadence)", Float) = 12
        _Seed ("Per-instance seed 0..1 (also the angle the fuse starts from)", Float) = 0
        _Layer ("0 = base (multiply), 1 = glow (additive)", Float) = 0
        _GlowGain ("Glow gain. 1 = ember pixels land exactly on palette colours", Float) = 1
        _Radius ("Outer radius px (ground plane, x axis). Code: R * 16", Float) = 60.8
        _Squash ("Ground ellipse y scale (HellFX.GroundYSquash = 0.6)", Float) = 0.6
        _ArtRadius ("Radius the art texture was drawn for (px)", Float) = 60.8
        _Ignite ("Ignite 0..1 (code, over the delay)", Range(0,1)) = 1
        _Cool ("Cool / die 0..1 (code)", Range(0,1)) = 0
        _Amount ("Scorch strength", Range(0,1)) = 1
        _MulIn ("Multiply: whole interior (gamma)", Color) = (0.97, 0.95, 0.94, 1)
        _MulS1 ("Multiply: scorch level 1", Color) = (0.93, 0.89, 0.87, 1)
        _MulS2 ("Multiply: scorch level 2", Color) = (0.86, 0.79, 0.77, 1)
        _MulS3 ("Multiply: scorch level 3", Color) = (0.79, 0.70, 0.68, 1)
        _MulF1 ("Multiply: char fleck mid", Color) = (0.66, 0.56, 0.55, 1)
        _MulF2 ("Multiply: char fleck dark", Color) = (0.52, 0.42, 0.43, 1)
        _MulBand ("Multiply: soot band inside the rim", Color) = (0.74, 0.62, 0.60, 1)
        _MulChar ("Multiply: char line (rim / cold veins)", Color) = (0.55, 0.40, 0.40, 1)
        _MulLip ("Multiply: vein lip / cold rim lip", Color) = (0.70, 0.58, 0.56, 1)
        _ColE ("Dull ember (a22633)", Color) = (0.635, 0.149, 0.200, 1)
        _ColE2 ("Ember (e43b44)", Color) = (0.894, 0.231, 0.267, 1)
        _ColO ("Hot (f77622)", Color) = (0.969, 0.463, 0.133, 1)
        _ColY ("Fuse head (feae34)", Color) = (0.996, 0.682, 0.204, 1)
        _ColW ("Flare core (fee761)", Color) = (0.996, 0.906, 0.380, 1)
        _ColAsh ("Ash (5a6988)", Color) = (0.353, 0.412, 0.533, 1)
        _SpillGain ("Warm light spill next to hot pixels", Range(0,1)) = 0.45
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
            #include "ZhurongFX_FlammGround_Props.hlsl"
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
            #include "ZhurongFX_FlammGround_Props.hlsl"
            #include "ZhurongFX_FlammGround.hlsl"
            ENDHLSL
        }
    }
    Fallback Off
}
