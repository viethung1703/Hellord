// Material block for Hellord/Zhurong/FlammGround v4 (shared by both SubShaders). Keep in sync with the .shader Properties.
#ifndef ZFX_FLAMMGROUND_PROPS
#define ZFX_FLAMMGROUND_PROPS
CBUFFER_START(UnityPerMaterial)
    float4 _Origin; float _PPU; float _FxTime; float _Delay; float _StepFps; float _Seed; float _Layer; float _GlowGain;
    float _Radius; float _Squash; float _ArtRadius; float _Ignite; float _Cool; float _Amount;
    float4 _MulIn; float4 _MulS1; float4 _MulS2; float4 _MulS3; float4 _MulF1; float4 _MulF2; float4 _MulBand; float4 _MulChar; float4 _MulLip;
    float4 _ColE; float4 _ColE2; float4 _ColO; float4 _ColY; float4 _ColW; float4 _ColAsh; float _SpillGain;
    float _SrcBlend; float _DstBlend;
CBUFFER_END
sampler2D _ArtTex;
sampler2D _RingTex;
#endif
