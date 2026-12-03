// URP / built-in switch for the enemy tell shaders (same pattern as the Xingtian kit).
#ifndef ETF_PIPELINE
#define ETF_PIPELINE
#if defined(ETF_URP)
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    #define ETF_OBJ2CLIP(v) TransformObjectToHClip(v)
    #define ETF_OBJ2WORLD(v) TransformObjectToWorld(v)
#else
    #include "UnityCG.cginc"
    #define ETF_OBJ2CLIP(v) UnityObjectToClipPos(float4(v, 1.0))
    #define ETF_OBJ2WORLD(v) mul(unity_ObjectToWorld, float4(v, 1.0)).xyz
#endif
#define ZTEX(t, uv) tex2Dlod(t, float4((uv), 0.0, 0.0))
#endif
