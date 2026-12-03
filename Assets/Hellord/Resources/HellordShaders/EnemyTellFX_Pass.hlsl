// Shared vertex / fragment. The quad (SpriteRenderer with a white sprite or a MeshRenderer quad) only gives coverage; all shape comes from
// world-pixel maths around _Origin, snapped to the 16 PPU grid. ETF_ENTRY is ETF_Frag (Sprite) or ETG_Frag (Ground).
struct EAttr { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
struct EV2F { float4 pos : SV_POSITION; float4 color : COLOR; float2 wpx : TEXCOORD0; };
EV2F vert(EAttr v)
{
    EV2F o;
    o.pos = ETF_OBJ2CLIP(v.vertex.xyz);
    o.wpx = ETF_OBJ2WORLD(v.vertex.xyz).xy * _PPU;
    o.color = v.color;
    return o;
}
float4 frag(EV2F i) : SV_Target
{
    float2 w = floor(i.wpx) + float2(0.5, 0.5);
    float2 p = w - floor(_Origin.xy * _PPU + float2(0.5, 0.5));
    float4 c = ETF_ENTRY(p, w);
    clip(c.a * i.color.a - 0.5);
    return float4(c.rgb, 1.0);
}
