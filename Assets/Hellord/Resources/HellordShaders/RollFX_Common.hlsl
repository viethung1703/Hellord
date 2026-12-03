// Hellord hero roll FX (HFX, 3 Dec 2026): helpers shared by RollFX_Ground / _Ghost / _Dust. Same HLSL subset as the enemy-tell shaders
// (the MOCKUP renderer compiles these files as GLSL, so the previews run this exact maths). Needs EnemyTellFX_Common.hlsl first.
#ifndef RF_COMMON
#define RF_COMMON
#ifndef RF_UNROLL
#define RF_UNROLL [unroll]
#endif
float rf_h(float a, float b) { return etf_hash(float2(a, b)); }
#endif
