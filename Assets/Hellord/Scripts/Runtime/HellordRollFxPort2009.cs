// t2009: Hellord FX's roll FX CPU port, copied unchanged (maths) from Art/fx_roll/port/RollFX_Port.cs (HFX 3 Dec 2026). Driven by HellordRollFx2009.cs.
// Hellord hero roll FX (HFX, 3 Dec 2026): CPU port of Shaders/RollFX_Ground.hlsl (RLG_Frag), RollFX_Ghost.hlsl (RLH_Frag) and
// RollFX_Dust.hlsl (RLD_Frag), for the same path as HellordFxWire2002.cs (no Editor licence = no new GPU shaders in the build):
//   ground  -> layer 0 into a "mul" buffer drawn with Hellord/LightOverlay (Blend DstColor SrcColor, 0.5 = no change),
//              layer 1 into an "add" buffer drawn with Hellord/AddGlow1567 (additive)
//   ghost / dust -> straight colour + coverage into an RGBA buffer drawn as a normal point-filtered sprite (alpha 0 / 1, no blending maths)
// Line for line the shader maths (same names), checked against the GLSL MOCKUP renderer by port/validate.py (checks/port_check.txt).
// NOT WIRED, NOT COMPILED IN UNITY: a drop-in proposal. Colours here are LINEAR (Lin() the Endesga hex values, like Fx2002.LinC);
// masks are LINEAR textures (sRGB off); the hero sheet is sRGB, so its rgb goes through Lin() (Unity's sampler does that on the GPU).
// Buffers are Unity order (row 0 = bottom), as Texture2D.GetPixels32 returns them. Name/number suffix left to HM.
using UnityEngine;
namespace HellordRollFxPort
{
    public sealed class RollGroundP   // Hellord/Roll/Ground material floats (defaults = the .shader defaults)
    {
        public float Shape, Radius = 10, MatR = 10, Length, HalfW = 6, LenExp, EndK = 0.25f, CapPx = 6, TailK = 0.6f, SqY = 1, K = 1;
        public Vector4 MatSize = new Vector4(24, 24, 12, 12);
        public Color Shade = new Color(0.0044f, 0.0030f, 0.0060f, 1), MatGlow = new Color(0.82f, 0.66f, 0.40f, 1), MatGlowHi = Color.white; // LINEAR
        public float MatDark = 1, MatLift = 0.3f, InS = 0.05f, OutS = 0.25f, OutSteps = 3, GlowIdle, GlowHit, GlowHitS = 0.1f, GlowGain = 0.7f, GlowCap = 0.38f, Fade;
        public Color32[] Mat; public int MW, MH;   // the mask (GetPixels32 of a readable LINEAR texture)
    }
    public sealed class RollGhostP    // Hellord/Roll/Ghost
    {
        public Color32[] Sheet; public int SW, SH;               // hero sheet pixels (readable copy), sRGB bytes
        public Vector4 Frame = new Vector4(0, 0, 36, 36);        // cell x, y (from the TOP-left, px), w, h
        public Vector2 Pivot = new Vector2(18, 36), RotC = new Vector2(20.5f, 23.5f), Lum = new Vector2(0.03f, 0.16f);
        public float Rot, Steps = 3, Cover = 2, HoldS, Seed, Fade;
        public Color C0, C1, C2, C3;                             // LINEAR
    }
    public sealed class RollDustP     // Hellord/Roll/Dust
    {
        public float Spread = 1.4f, N = 6, Speed = 50, SpeedJit = 0.5f, FlightS = 0.25f, Lift = 5, M = 3, PuffSpread = 1.2f, PuffDist = 8, PuffRise = 3, PuffLife = 0.3f;
        public float SqY = 0.6f, Ember, GlowGain = 0.7f, GlowCap = 0.38f, Seed, Fade;
        public Color C0, C1, C2, C3, MatGlow;                    // LINEAR
        public Color32[] Puff; public int PW = 32, PH = 8;       // RD_Puff (LINEAR)
    }
    public static class RollFxPort
    {
        // ---- the shader helpers (EnemyTellFX_Common.hlsl / RollFX_Common.hlsl) ----
        public static float Step(float e, float x) => x >= e ? 1f : 0f;
        public static float Sat(float x) => x < 0f ? 0f : x > 1f ? 1f : x;
        public static float Mod(float a, float b) => a - b * Mathf.Floor(a / b);
        public static float Eq(float a, float b) => 1f - Step(0.5f, Mathf.Abs(a - b));
        public static float Hash(float x, float y) { float s = Mathf.Sin(x * 12.9898f + y * 78.233f) * 43758.5453f; float h = s - Mathf.Floor(s); return h < 0f ? 0f : h; } // t2010: clamp at 0 (a fused product can give -0.002..0 on the CPU; the GPU frac() is never < 0, and Step(Fade 0, h) would drop a pixel the GPU keeps)
        static float Lerp(float a, float b, float k) => a + (b - a) * k;   // unclamped, like HLSL lerp
        public static float Lin(float c) => c <= 0.04045f ? c / 12.92f : Mathf.Pow((c + 0.055f) / 1.055f, 2.4f);
        // point / clamp fetch of texel (x, y-from-top) from a Unity-order buffer
        static Color Tex(Color32[] px, int w, int h, float x, float yTop, bool srgb)
        {
            int ix = Mathf.Clamp((int)Mathf.Floor(x), 0, w - 1), iy = Mathf.Clamp((int)Mathf.Floor(yTop), 0, h - 1);
            var c = px[(h - 1 - iy) * w + ix];
            return srgb ? new Color(Lin(c.r / 255f), Lin(c.g / 255f), Lin(c.b / 255f), c.a / 255f) : new Color(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f);
        }

        /// <summary>RLG_Frag. p = pixel centre relative to the origin pixel (game px, y up), w = world pixel centre. layer 0 = multiply body, 1 = glow.</summary>
        public static Color Ground(RollGroundP P, float t, float tellLen, float angle, float px, float py, float wx, float wy, int layer)
        {
            float L = Mathf.Max(tellLen, 0.001f);
            float isS = Step(0.5f, P.Shape);
            float qx = px, qy = py / Mathf.Max(P.SqY, 0.1f);
            float ca = Mathf.Cos(angle), sa = Mathf.Sin(angle);
            float l0x = qx * ca + qy * sa, l0y = -qx * sa + qy * ca;
            float sc = P.MatR / Mathf.Max(P.Radius, 1f);
            float msx = Mathf.Floor(P.MatSize.z + l0x * sc), msy = Mathf.Floor(P.MatSize.w - l0y * sc);
            float inS = Step(Mathf.Sqrt(qx * qx + qy * qy), P.Radius + 0.5f);
            float sv = (P.MatSize.y * 0.5f) / Mathf.Max(P.HalfW, 1f);
            float mkx = Mod(Mathf.Floor(l0x), Mathf.Max(P.MatSize.x, 1f)), mky = Mathf.Floor(P.MatSize.w - l0y * sv);
            float inK = Step(0f, l0x) * Step(l0x, P.Length) * Step(Mathf.Abs(l0y), P.HalfW + 0.5f);
            float mtx = Lerp(msx, mkx, isS), mty = Lerp(msy, mky, isS);
            float inA = Lerp(inS, inK, isS);
            float inT = Step(0f, mtx) * Step(mtx, P.MatSize.x - 1f) * Step(0f, mty) * Step(mty, P.MatSize.y - 1f);
            Color m = (inT * inA) > 0f ? Tex(P.Mat, P.MW, P.MH, (mtx + 0.5f) / Mathf.Max(P.MatSize.x, 1f) * P.MW, (mty + 0.5f) / Mathf.Max(P.MatSize.y, 1f) * P.MH, false) : new Color(0, 0, 0, 0);
            float vis = Step(0f, t) * Step(t, L);
            float grow = Mathf.Floor(Sat(t / Mathf.Max(P.InS, 0.001f)) * 10f + 0.0001f) * 0.1f;
            float ns = Mathf.Max(P.OutSteps, 1f);
            float left = Mathf.Ceil(Sat((L - t) / Mathf.Max(P.OutS, 0.001f)) * ns - 0.0001f) / ns;
            float u01 = Sat(l0x / Mathf.Max(P.Length, 1f));
            float thOut = Lerp(m.a, m.a * (1f - P.TailK) + (1f - u01) * P.TailK, isS);
            float cap = Mathf.Clamp(P.Length * 0.3f, 1f, Mathf.Max(P.CapPx, 1f));
            float endk = Lerp(1f, Sat(Mathf.Min(l0x, P.Length - l0x) / cap), isS);
            float kl = Mathf.Floor(Mathf.Pow(Mathf.Max(1f - u01, 0.001f), Mathf.Max(P.LenExp, 0f)) * 4f + 0.999f) * 0.25f;
            kl = Lerp(1f, Mathf.Max(kl, P.EndK), isS);
            float on = Step(0.002f, m.a) * Step(m.a, grow + 0.001f) * Step(thOut, left + 0.001f) * Step(m.a, endk + 0.001f) * Step(m.a, kl + 0.05f) * vis;
            float ks = Lerp(1f, 0.55f + 0.45f * kl, isS);
            float mDark = Sat(m.r * P.MatDark * P.K * ks * on);
            float mLift = m.g * P.MatLift * ks * on;
            float keep = Step(P.Fade, Hash(wx * 0.37f + 3.1f, wy * 0.37f + 1.7f));
            if (layer == 0)
            {
                float br = Lerp(0.5f, 0.5f * P.Shade.r, mDark) * (1f + mLift), bg = Lerp(0.5f, 0.5f * P.Shade.g, mDark) * (1f + mLift), bb = Lerp(0.5f, 0.5f * P.Shade.b, mDark) * (1f + mLift);
                return new Color(br, bg, bb, Step(0.0005f, mDark + mLift) * keep);
            }
            float gl = P.GlowIdle + P.GlowHit * Step(t, P.GlowHitS);
            Color gc = m.b >= 0.75f ? P.MatGlowHi : P.MatGlow;
            float gk = m.b * gl * P.GlowGain * P.K;
            float gr = Mathf.Min(gc.r * gk, P.GlowCap) * on * keep, gg = Mathf.Min(gc.g * gk, P.GlowCap) * on * keep, gb = Mathf.Min(gc.b * gk, P.GlowCap) * on * keep;
            return new Color(gr, gg, gb, Step(0.0005f, gr + gg + gb));
        }

        static Color GhostTex(RollGhostP P, float qx, float qy)
        {
            float tx = qx + P.Pivot.x, ty = P.Pivot.y - qy;
            float an = P.Rot * 1.5707963f;
            float cr = Mathf.Floor(Mathf.Cos(an) + 0.5f), sr = Mathf.Floor(Mathf.Sin(an) + 0.5f);
            float dx = tx - P.RotC.x, dy = ty - P.RotC.y;
            float rx = Mathf.Floor(cr * dx + sr * dy + P.RotC.x + 0.5f), ry = Mathf.Floor(-sr * dx + cr * dy + P.RotC.y + 0.5f);
            float inC = Step(0f, rx) * Step(rx, P.Frame.z - 1f) * Step(0f, ry) * Step(ry, P.Frame.w - 1f);
            if (inC <= 0f) return new Color(0, 0, 0, 0);
            return Tex(P.Sheet, P.SW, P.SH, P.Frame.x + rx + 0.5f, P.Frame.y + ry + 0.5f, true);
        }
        /// <summary>RLH_Frag (layer 0 only; the ghost has no glow twin). a = 1 where the pixel is drawn.</summary>
        public static Color Ghost(RollGhostP P, float t, float tellLen, float px, float py, float wx, float wy)
        {
            float qx = Mathf.Floor(px), qy = Mathf.Floor(py);
            Color c = GhostTex(P, qx, qy);
            float a0 = Step(0.5f, c.a);
            float nb = Step(0.5f, GhostTex(P, qx + 1, qy).a) + Step(0.5f, GhostTex(P, qx - 1, qy).a) + Step(0.5f, GhostTex(P, qx, qy + 1).a) + Step(0.5f, GhostTex(P, qx, qy - 1).a);
            float edge = (1f - a0) * Step(0.5f, nb);
            float life = Mathf.Max(tellLen, 0.001f);
            float vis = Step(0f, t) * Step(t, life);
            float hold = Mathf.Clamp(P.HoldS, 0f, life - 0.001f);
            float st = Mathf.Min(Mathf.Floor(Sat((t - hold) / Mathf.Max(life - hold, 0.001f)) * P.Steps), Mathf.Max(P.Steps - 1f, 0f));
            float n = Mathf.Max(P.Cover, 1f) + st;
            float fy = Mathf.Floor(wy), fx = Mathf.Floor(wx);
            float rowOn = Eq(Mod(fy + Mathf.Floor(P.Seed * 7f), n), 0f);
            float olOn = Eq(Mod(fx + fy, st + 1f), 0f);
            float lum = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
            Color fill = lum >= P.Lum.y ? P.C3 : lum >= P.Lum.x ? P.C2 : P.C1;
            float keep = Step(P.Fade, Hash(wx * 0.37f + 3.1f, wy * 0.37f + 1.7f));
            float cf = a0 * rowOn, co = edge * olOn;
            Color col = co > 0.5f ? P.C0 : fill;
            col.a = (cf + co) * vis * keep;
            return col;
        }

        /// <summary>RLD_Frag. layer 0 = chunk / puff colour, 1 = ember glow (additive). angle = burst direction (rad).</summary>
        public static Color Dust(RollDustP P, float t, float tellLen, float angle, float px, float py, float wx, float wy, int layer)
        {
            float qx = Mathf.Floor(px), qy = Mathf.Floor(py);
            float L = Mathf.Max(tellLen, 0.001f);
            float vis = Step(0f, t) * Step(t, L);
            float cr = 0, cg = 0, cb = 0, cov = 0, glw = 0;
            for (int ii = 0; ii < 16; ii++)
            {
                float i = ii;
                float act = Step(i, P.N - 0.5f);
                float h1 = Hash(i * 3.17f + P.Seed * 13.1f, 1.3f), h2 = Hash(i * 1.91f + P.Seed * 5.3f, 7.7f), h3 = Hash(i * 2.63f + P.Seed * 9.1f, 3.9f), h4 = Hash(i * 4.07f + P.Seed * 2.9f, 5.1f);
                float ang = angle + (h1 - 0.5f) * P.Spread;
                float s = P.Speed * (1f - P.SpeedJit * h2);
                float tau = Mathf.Max(P.FlightS * (0.7f + 0.3f * h3), 0.01f);
                float tt = Mathf.Min(Mathf.Max(t, 0f), tau);
                float d = s * tt * (1f - 0.5f * tt / tau);
                float z = P.Lift * (0.5f + 0.5f * h3) * 4f * (tt / tau) * (1f - tt / tau);
                float ccx = Mathf.Floor(Mathf.Cos(ang) * d + 0.5f), ccy = Mathf.Floor(Mathf.Sin(ang) * d * P.SqY + z + 0.5f);
                float big = Step(0.6f, h2);
                float alive = Step(t, L * (0.55f + 0.45f * h1));
                float hitTop = Eq(qx, ccx) * Eq(qy, ccy), hitBot = Eq(qx, ccx) * Eq(qy, ccy - 1f) * big;
                float fre = 1f - Step(0.5f, cov);
                float hit = Sat(hitTop + hitBot) * act * alive * fre;
                float emb = Step(h4, P.Ember) * hitTop;
                Color cc = hitBot > 0.5f ? P.C1 : big > 0.5f ? P.C3 : P.C2;
                if (emb > 0.5f) cc = P.MatGlow;
                if (hit > 0.5f) { cr = cc.r; cg = cc.g; cb = cc.b; }
                glw = Mathf.Max(glw, hit * emb); cov = Mathf.Max(cov, hit);
            }
            float uu = t / Mathf.Max(P.PuffLife, 0.01f);
            float pu = Sat(uu);
            float plive = Step(0f, uu) * Step(uu, 0.999f);
            float fr = Mathf.Min(Mathf.Floor(pu * 4f), 3f);
            for (int kk = 0; kk < 4; kk++)
            {
                float k = kk;
                float act = Step(k, P.M - 0.5f);
                float hk = Hash(k * 5.3f + P.Seed * 7.7f, 4.1f);
                float ang = angle + ((k + 0.5f) / Mathf.Max(P.M, 1f) - 0.5f) * P.PuffSpread + (hk - 0.5f) * 0.3f;
                float dd = P.PuffDist * (0.75f + 0.25f * hk) * (1f - (1f - pu) * (1f - pu));
                float ccx = Mathf.Floor(Mathf.Cos(ang) * dd + 0.5f), ccy = Mathf.Floor(Mathf.Sin(ang) * dd * P.SqY + P.PuffRise * pu + 0.5f);
                float tx = qx - ccx + 4f, ty = 4f - (qy - ccy);
                float inC = Step(0f, tx) * Step(tx, 7f) * Step(0f, ty) * Step(ty, 7f);
                if (inC <= 0f || act <= 0f || plive <= 0f || cov >= 0.5f) continue;
                Color pm = Tex(P.Puff, P.PW, P.PH, fr * 8f + tx + 0.5f, ty + 0.5f, false);
                if (pm.a < 0.5f) continue;
                float idx = Mathf.Floor(pm.r * 3f + 0.5f);
                Color pc = idx >= 1.5f ? (idx >= 2.5f ? P.C3 : P.C2) : (idx >= 0.5f ? P.C1 : P.C0);
                cr = pc.r; cg = pc.g; cb = pc.b; cov = 1f;
            }
            float keep = Step(P.Fade, Hash(wx * 0.37f + 3.1f, wy * 0.37f + 1.7f));
            if (layer == 0) return new Color(cr, cg, cb, cov * vis * keep);
            float g = glw * P.GlowGain;
            return new Color(Mathf.Min(P.MatGlow.r * g, P.GlowCap), Mathf.Min(P.MatGlow.g * g, P.GlowCap), Mathf.Min(P.MatGlow.b * g, P.GlowCap), glw * vis * keep);
        }

        // ---- raster helpers in the Fx2002 style: [x0,x1) x [y0,y1) around origin pixel (ox, oy); Enc = linear -> sRGB byte (Fx2002.Enc) ----
        public delegate byte EncF(float linear);
        public static void RasterGround(RollGroundP P, float t, float L, float ang, int ox, int oy, int x0, int y0, int x1, int y1, Color32[] mul, Color32[] add, int stride, EncF enc, Color32 neutral)
        {
            for (int iy = 0, ky = y0; ky < y1; iy++, ky++)
                for (int ix = 0, kx = x0; kx < x1; ix++, kx++)
                {
                    int o = iy * stride + ix; float px = kx + 0.5f, py = ky + 0.5f, wx = ox + kx + 0.5f, wy = oy + ky + 0.5f;
                    var b = Ground(P, t, L, ang, px, py, wx, wy, 0); mul[o] = b.a >= 0.5f ? new Color32(enc(b.r), enc(b.g), enc(b.b), 255) : neutral;
                    var g = Ground(P, t, L, ang, px, py, wx, wy, 1); add[o] = g.a >= 0.5f ? new Color32(enc(g.r), enc(g.g), enc(g.b), 255) : default(Color32);
                }
        }
        public static void RasterGhost(RollGhostP P, float t, float L, int ox, int oy, int x0, int y0, int x1, int y1, Color32[] dst, int stride, EncF enc)
        {
            for (int iy = 0, ky = y0; ky < y1; iy++, ky++)
                for (int ix = 0, kx = x0; kx < x1; ix++, kx++)
                { var c = Ghost(P, t, L, kx + 0.5f, ky + 0.5f, ox + kx + 0.5f, oy + ky + 0.5f); dst[iy * stride + ix] = c.a >= 0.5f ? new Color32(enc(c.r), enc(c.g), enc(c.b), 255) : default(Color32); }
        }
        public static void RasterDust(RollDustP P, float t, float L, float ang, int ox, int oy, int x0, int y0, int x1, int y1, Color32[] dst, Color32[] glow, int stride, EncF enc)
        {
            for (int iy = 0, ky = y0; ky < y1; iy++, ky++)
                for (int ix = 0, kx = x0; kx < x1; ix++, kx++)
                {
                    int o = iy * stride + ix; float px = kx + 0.5f, py = ky + 0.5f, wx = ox + kx + 0.5f, wy = oy + ky + 0.5f;
                    var c = Dust(P, t, L, ang, px, py, wx, wy, 0); dst[o] = c.a >= 0.5f ? new Color32(enc(c.r), enc(c.g), enc(c.b), 255) : default(Color32);
                    if (glow != null) { var g = Dust(P, t, L, ang, px, py, wx, wy, 1); glow[o] = g.a >= 0.5f ? new Color32(enc(g.r), enc(g.g), enc(g.b), 255) : default(Color32); }
                }
        }
    }
}
