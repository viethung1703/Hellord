// Hellord / Gonggong Frost Wall, continuous version (fx_frostwall, 4 Dec 2026). One quad per crystal; each quad draws its slice of ONE
// bowed ice ridge through all crystal centres (unrolled hand-keyed art FW_Wall). Broken ends next to dead crystals (_AliveMask).
// SubShader 1 = URP, SubShader 2 = built-in (what the game ships): identical maths, full look. Not wired. Not tested in Unity.
Shader "Hellord/Gonggong/FrostWallSeg"
{
    Properties
    {
        [NoScaleOffset] _WallTex ("FW_Wall 128x40 unrolled wall cross-section (R palette index 0..5, 6 = outside; G flags; B glow; A reveal). LINEAR (sRGB off), Point, Repeat X / Clamp Y", 2D) = "black" {}
        [NoScaleOffset] _EdgeTex ("FW_Edge 1x40 broken-end profiles (R fracture offset (v+8)/16, G end-cap pull-in v/16). LINEAR, Point, Clamp", 2D) = "black" {}
        [NoScaleOffset] _RampTex ("Ramps (GGF_Ramp16x8, row 0 ice) Point Clamp", 2D) = "white" {}
        _Origin ("Pivot = this crystal centre, world units (code sets it every frame)", Vector) = (0, 0, 0, 0)
        _PPU ("Pixels per unit", Float) = 16
        _FxTime ("Seconds since the wall was cast (w.t)", Float) = 0
        _StepFps ("Animation step rate", Float) = 15
        _Seed ("Per-instance seed", Float) = 0
        _Layer ("0 = base (cutout palette), 1 = glow twin (additive)", Float) = 0
        _GlowGain ("Glow gain (glow twin; <= 0.7)", Float) = 0.7
        _GlowCap ("Glow clamp (<= 0.38)", Range(0,1)) = 0.38
        _Prev2Px ("Crystal two before, relative to this one, px (x, y); ignored if _Link bit 3 = 0", Vector) = (0, -38, 0, 0)
        _Next2Px ("Crystal two after, relative to this one, px (x, y); ignored if _Link bit 4 = 0", Vector) = (0, 38, 0, 0)
        _ChordDir ("Unit wall chord (first -> last crystal) x (_TotalPx / chord length), px", Vector) = (0, 1, 0, 0)
        _ChordS ("Chord s of this crystal: _ArcPx of first crystal + projection of (this - first) on the scaled chord", Float) = 7.2
        _Vertness ("Wall chord orientation: |chord.y| / (|chord.x| + |chord.y|); 0 = horizontal wall, 1 = vertical wall", Range(0,1)) = 0
        _HfPx ("Wall height to the crest base, px (front face ~ hero height 23)", Float) = 22
        _DfPx ("Ground footprint: front (camera side) half-depth, px", Float) = 5
        _DbPx ("Ground footprint: back (lit side) half-depth, px", Float) = 9
        _JoinPx ("Overlap at interior polyline joints, px (closes joint gaps)", Float) = 3
        _ShadowK ("Contact shadow strength (dithered), 0..1", Range(0,1)) = 0.5
        [NoScaleOffset] _CrestTex ("FW_Crest 128x1 jagged crest profile (R = crest/8). LINEAR (sRGB off), Point, Repeat", 2D) = "black" {}
        _PrevPx ("Previous crystal centre relative to this one, px (x, y)", Vector) = (0, -19, 0, 0)
        _NextPx ("Next crystal centre relative to this one, px (x, y)", Vector) = (0, 19, 0, 0)
        _Link ("bit 1 = has previous, bit 2 = has next, bit 3 = has prev2, bit 4 = has next2 crystal", Float) = 3
        _Seg ("This crystal index 0..N-1", Float) = 0
        _SegN ("Crystal count N (live fwN1682)", Float) = 7
        _AliveMask ("sum 2^i for alive crystals (0..127)", Float) = 127
        _ArcPx ("Arc length from the wall-start node to this crystal, px", Float) = 7.2
        _TotalPx ("Total arc length of the wall incl. both end extensions, px", Float) = 133
        _CrRPx ("Crystal radius px (live fwCrR1682 x 16): end extension", Float) = 7.2
        _SOff ("Along-wall art offset px (per wall seed)", Float) = 0
        _Form ("Form 0..1: ridge grows from the wall centre outward", Range(0,1)) = 1
        _Crumble ("End-of-life crumble 0..1 (last 0.4 s)", Range(0,1)) = 0
        _Debris ("Shatter debris: < 0 = off (wall), >= 0 = seconds since the shatter (body gone, 2 chunks per segment + puff)", Float) = -1
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src blend (base 5, glow 1)", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst blend (base 10, glow 1)", Float) = 10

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
                float4 _Prev2Px;
                float4 _Next2Px;
                float4 _ChordDir;
                float _ChordS;
                float _Vertness;
                float _HfPx;
                float _DfPx;
                float _DbPx;
                float _JoinPx;
                float _ShadowK;
                float4 _PrevPx;
                float4 _NextPx;
                float _Link;
                float _Seg;
                float _SegN;
                float _AliveMask;
                float _ArcPx;
                float _TotalPx;
                float _CrRPx;
                float _SOff;
                float _Form;
                float _Crumble;
                float _Debris;
                float _SrcBlend; float _DstBlend;
            CBUFFER_END
            sampler2D _WallTex;
            sampler2D _CrestTex;
            sampler2D _EdgeTex;
            sampler2D _RampTex;
            #include "GonggongFX_Core.hlsl"
            #define ZFX_Frag FW_Frag
            #include "GonggongFX_FrostWallSeg.hlsl"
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
                float4 _Prev2Px;
                float4 _Next2Px;
                float4 _ChordDir;
                float _ChordS;
                float _Vertness;
                float _HfPx;
                float _DfPx;
                float _DbPx;
                float _JoinPx;
                float _ShadowK;
                float4 _PrevPx;
                float4 _NextPx;
                float _Link;
                float _Seg;
                float _SegN;
                float _AliveMask;
                float _ArcPx;
                float _TotalPx;
                float _CrRPx;
                float _SOff;
                float _Form;
                float _Crumble;
                float _Debris;
                float _SrcBlend; float _DstBlend;
            CBUFFER_END
            sampler2D _WallTex;
            sampler2D _CrestTex;
            sampler2D _EdgeTex;
            sampler2D _RampTex;
            #include "GonggongFX_Core.hlsl"
            #define ZFX_Frag FW_Frag
            #include "GonggongFX_FrostWallSeg.hlsl"
            #include "GonggongFX_Pass.hlsl"
            ENDHLSL
        }
    }
    Fallback Off
}
