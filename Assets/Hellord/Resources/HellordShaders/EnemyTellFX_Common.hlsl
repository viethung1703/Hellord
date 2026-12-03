// Hellord enemy tells (HFX, Dec 2026): helpers shared by EnemyTellFX_Sprite / EnemyTellFX_Ground. Written in the HLSL subset that the
// MOCKUP renderer also compiles as GLSL (see _gen/render.py), so the preview runs this exact maths.
#ifndef ETF_COMMON
#define ETF_COMMON
float etf_eq(float a, float b) { return 1.0 - step(0.5, abs(a - b)); }
float etf_mod(float a, float b) { return a - b * floor(a / b); }
float etf_hash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }
float etf_sat(float x) { return clamp(x, 0.0, 1.0); }
#endif
