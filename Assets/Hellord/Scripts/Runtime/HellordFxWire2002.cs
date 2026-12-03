using System;
using System.Collections.Generic;
using PixelFXPack;
using UnityEngine;

// t2002 (VH Dec 3 2026 18:28 "Yes, wire all the new throw and ground FX in"): Hellord FX's thrown FX (Art/fx_thrown_t1998) and ground-audit redos
// (Art/fx_ground_audit, WIRE_NOTES §2, 3, 4, 7, 8, 9, 11, 11b, 11c) wired into the game. Every effect has its own HellordTuning switch (*2002, default on;
// off = the old draw at that call site). Sizes come from the live gameplay numbers at each hook (radius / range / segment length), never from the material.
//
// Drawing: immediate mode. Hooks call Fx02Ground / Fx02Patch / Fx02Sprite every frame the effect is visible; Fx2002End (from Z37End) draws the requests
// into pooled SpriteRenderer pairs and hides the rest. CPU port of the shaders' maths, computed in LINEAR light like the shaders (the project is linear):
//  - ground (Hellord/EnemyTell/Ground v3e) and patch (Hellord/Thrown/Patch) body = the shader's layer 0 value, drawn with Hellord/LightOverlay at
//    Blend DstColor SrcColor = the shader's exact 2x multiply (0.5 = no change); glow twin = layer 1 on Hellord/AddGlow1567 (additive).
//  - sprites (TF_*) = alpha-clip base + additive glow twin, like the t1975 ETF port.
// The HFX shaders themselves are synced into Resources/HellordShaders, but this file does not use them (no GPU path for the t2002 FX yet: the Editor
// licence is expired, so a build with them cannot be made or tested).
namespace Hellord
{
    /// <summary>Per-floor overrides of a patch material (etf_materials_1975.json floorMat; e.g. TP_Rice on Frozen / Burning).</summary>
    [Serializable] public class EtfFloorMat2002 { public string mat, floor, mattex; public EtfF1975[] f; public EtfC1975[] c; [NonSerialized] public Color32[] texPx; [NonSerialized] public int tw, th; [NonSerialized] public Texture2D tex; }

    /// <summary>Hellord/Thrown/Patch uniforms (colours stay sRGB here; the rasterizer linearises them like Unity's SetColor does).</summary>
    public class PatchP2002
    {
        public float Radius, MatR, SqY, K, TintK, MatDark, MatDarkIn, MatLift, InS, OutS, OutSteps, GlowIdle, GlowEnd, GlowHit, GlowHitS, GlowGain, GlowCap, Fade;
        public Vector4 MatSize, Breath; public Color Shade, Tint, MatGlow, MatGlowHi; public Color32[] Mat; public int MW, MH;
        public void From(EtfMat1975 m, int theme)
        {
            Radius = m.F("_Radius", 23); MatR = m.F("_MatR", 23); SqY = m.F("_SqY", 1); K = m.F("_K", 1); TintK = m.F("_TintK"); MatDark = m.F("_MatDark", 1); MatDarkIn = m.F("_MatDarkIn", 1);
            MatLift = m.F("_MatLift", 0.25f); InS = m.F("_InS", 0.2f); OutS = m.F("_OutS", 0.4f); OutSteps = m.F("_OutSteps", 4); GlowIdle = m.F("_GlowIdle", 0.2f); GlowEnd = m.F("_GlowEnd", 1);
            GlowHit = m.F("_GlowHit"); GlowHitS = m.F("_GlowHitS", 0.1f); GlowGain = m.F("_GlowGain", 0.7f); GlowCap = m.F("_GlowCap", 0.38f); Fade = m.F("_Fade");
            MatSize = m.f.ContainsKey("_MatSize") ? m.V("_MatSize") : new Vector4(48, 48, 24, 24); Breath = m.f.ContainsKey("_Breath") ? m.V("_Breath") : new Vector4(2.4f, 0.3f, 3f, 0f);
            Vector4 tv = m.f.TryGetValue("_Tint", out var tt) ? tt : Vector4.one; Tint = new Color(tv.x, tv.y, tv.z, 1f);
            Shade = m.c.ContainsKey("_Shade") ? m.C("_Shade") : new Color(0.055f, 0.039f, 0.071f); MatGlow = m.c.ContainsKey("_MatGlow") ? m.C("_MatGlow") : new Color(0.753f, 0.796f, 0.863f);
            MatGlowHi = m.c.ContainsKey("_MatGlowHi") ? m.C("_MatGlowHi") : new Color(0.173f, 0.91f, 0.961f); Mat = m.mat; MW = m.mw; MH = m.mh;
            string fl = theme == 1 ? "frozen" : theme == 2 ? "burning" : theme == 3 ? "mortar" : "oxpit";
            foreach (var o in EnemyTellFX1975.FloorMats2002)
            {
                if (o.mat != m.name || o.floor != fl) continue;
                if (o.f != null) foreach (var x in o.f) Set(x.k, x.v);
                if (o.c != null) foreach (var x in o.c) { var c = EnemyTellFX1975.Hex(x.v); if (x.k == "_Shade") Shade = c; else if (x.k == "_MatGlow") MatGlow = c; else if (x.k == "_MatGlowHi") MatGlowHi = c; }
                if (o.texPx != null) { Mat = o.texPx; MW = o.tw; MH = o.th; }
            }
        }
        /// <summary>t2003 per-floor strengthening override (Fx2003.Table): one float by material key. _InSFrac = reveal the whole patch over this fraction of its life.</summary>
        public void Over(string k, float v, float L)
        {
            switch (k)
            {
                case "_MatDark": MatDark = v; break; case "_MatDarkIn": MatDarkIn = v; break; case "_MatLift": MatLift = v; break; case "_GlowIdle": GlowIdle = v; break;
                case "_GlowEnd": GlowEnd = v; break; case "_GlowHit": GlowHit = v; break; case "_GlowGain": GlowGain = v; break; case "_GlowCap": GlowCap = v; break;
                case "_TintK": TintK = v; break; case "_K": K = v; break; case "_InSFrac": InS = Mathf.Max(0.001f, v * L); break; case "_OutS": OutS = v; break;
            }
        }
        void Set(string k, float[] v)
        {
            if (v == null || v.Length == 0) return; float a = v[0];
            switch (k)
            {
                case "_MatDark": MatDark = a; break; case "_MatDarkIn": MatDarkIn = a; break; case "_MatLift": MatLift = a; break; case "_GlowIdle": GlowIdle = a; break;
                case "_GlowEnd": GlowEnd = a; break; case "_GlowHit": GlowHit = a; break; case "_GlowGain": GlowGain = a; break; case "_GlowCap": GlowCap = a; break;
                case "_TintK": TintK = a; break; case "_K": K = a; break; case "_MatR": MatR = a; break; case "_SqY": SqY = a; break;
            }
        }
    }

    /// <summary>t2003 per-floor strengthening of the faint t2002 effects (VH Dec 3 19:50). Same material keys as the HFX shaders (_MatDark, _MatLift, _MatGlowPre, _MatGlowC, _GlowGain, _GlowCap, _GlowIdle, _K ...), applied on top of the
    /// synced materials after the floor K, only while HellordTuning.strengthFx2003 is on (off = the t2002 values). Floors: Ox Pit 1, Frozen 2, Burning 4, Mortar 8. Logged in Art/fx_ground_audit/WIRE_NOTES_t2003.md.</summary>
    public static class Fx2003
    {
        public const int Ox = 1, Fr = 2, Bu = 4, Mo = 8, All = 15;
        public struct O { public string mat; public int fl; public string k; public float v; public O(string m, int f, string k, float v) { mat = m; fl = f; this.k = k; this.v = v; } }
        public static readonly O[] Table =
        {   // values tuned with Hellord FX's own renderer + metrics (Art/fx_ground_audit/_gen, t03/tune03.py): wind-up / idle bands of GROUND_FX_GUIDE v1.2 (dY <= 46, dark <= 3.4, bright <= 4.0, edge p90 >= 40 and rimY >= 18)
            // Frozen ice patch (idle dY 23.6 -> 34, dark 2.0 -> 2.55, bright 1.7 -> 2.0)
            new O("TP_Ice", Fr, "_MatDark", 1.0f), new O("TP_Ice", Fr, "_MatLift", 0.45f), new O("TP_Ice", Fr, "_GlowIdle", 0.42f), new O("TP_Ice", Fr, "_TintK", 0.8f),
            // landing mark of the Snowball / Sack: the whole area shows within the first 20 % of the flight (_InSFrac), darker body + a darker start (_MatDarkIn)
            new O("TP_LandSnow", All, "_InSFrac", 0.2f), new O("TP_LandSack", All, "_InSFrac", 0.2f),
            new O("TP_LandSnow", Ox, "_MatDark", 1.9f), new O("TP_LandSack", Ox, "_MatDark", 1.9f), // t2003b: raised from 1.5 after the v2 texture (the mark was faint on Ox Pit; ceiling 2.0)
            new O("TP_LandSnow", Bu, "_MatDark", 1.8f), new O("TP_LandSack", Bu, "_MatDark", 1.8f),
            new O("TP_LandSnow", Mo, "_MatDark", 1.2f), new O("TP_LandSack", Mo, "_MatDark", 1.2f),
            new O("TP_LandSnow", Fr, "_MatDark", 1.3f), new O("TP_LandSack", Fr, "_MatDark", 1.3f),
            // Pact meteor warning, the two floors where the soot ring vanished (Ox Pit, Burning): darker body + lit steady embers on the rim
            new O("ETG_PactMeteor", Ox | Bu, "_MatGlowPre", 0.6f), new O("ETG_PactMeteor", Ox | Bu, "_MatGlowC", 0.9f), new O("ETG_PactMeteor", Ox | Bu, "_GlowGain", 0.9f), new O("ETG_PactMeteor", Ox | Bu, "_GlowCap", 0.5f), new O("ETG_PactMeteor", Ox | Bu, "_MatSteady", 0.6f),
            new O("ETG_PactMeteor", Ox, "_MatDark", 1.3f), new O("ETG_PactMeteor", Bu, "_MatDark", 1.5f),
            // hero dash ring (r 7.2 px) and hold ring (r 9.6 px): steel / bone rim lit steadily, per-floor body darkness
            new O("ETG_HeroDash", All, "_MatGlowPre", 0.5f), new O("ETG_HeroDash", All, "_MatGlowC", 0.8f), new O("ETG_HeroDash", All, "_MatSteady", 0.5f), new O("ETG_HeroDash", All, "_GlowGain", 0.9f), new O("ETG_HeroDash", All, "_GlowCap", 0.5f),
            new O("ETG_HeroDash", Ox, "_MatDark", 2.3f), new O("ETG_HeroDash", Bu, "_MatDark", 2.6f), new O("ETG_HeroDash", Mo, "_MatDark", 1.9f), new O("ETG_HeroDash", Fr, "_MatDark", 1.9f),
            new O("ETG_HeroHold", All, "_MatLift", 0.9f), new O("ETG_HeroHold", All, "_MatGlowPre", 0.5f), new O("ETG_HeroHold", All, "_MatGlowC", 0.8f), new O("ETG_HeroHold", All, "_MatSteady", 0.5f), new O("ETG_HeroHold", All, "_GlowGain", 0.9f), new O("ETG_HeroHold", All, "_GlowCap", 0.5f),
            new O("ETG_HeroHold", Ox, "_MatDark", 1.1f), new O("ETG_HeroHold", Bu, "_MatDark", 1.4f), new O("ETG_HeroHold", Mo, "_MatDark", 0.8f), new O("ETG_HeroHold", Fr, "_MatDark", 1.0f),
        };
        static int Bit(int theme) => theme == 1 ? Fr : theme == 2 ? Bu : theme == 3 ? Mo : Ox;
        public static void Apply(EtfGP1975 g, string mat, int theme)
        {
            var T = HellordTuning.I; if (T == null || !T.strengthFx2003) return; int b = Bit(theme);
            foreach (var o in Table) { if (o.mat != mat || (o.fl & b) == 0) continue;
                switch (o.k)
                {
                    case "_MatDark": g.MatDark = o.v; break; case "_MatLift": g.MatLift = o.v; break; case "_MatGlowPre": g.MatGlowPre = o.v; break; case "_MatGlowC": g.MatGlowC = o.v; break;
                    case "_GlowGain": g.GlowGain = o.v; break; case "_GlowCap": g.GlowCap = o.v; break; case "_K": g.K = o.v; break; case "_MatSteady": g.MatSteady = o.v; break;
                    case "_RimPre": g.RimPre = o.v; break; case "_RimC": g.RimC = o.v; break; case "_EdgeK": g.EdgeK = o.v; break; case "_Wash": g.Wash = o.v; break; case "_MatRim": g.MatRim = o.v; break;
                    case "_OutLine": g.OutLine = o.v; break; case "_FillC": g.FillC = o.v; break; case "_RingHalf": g.RingHalf = o.v; break;
                } }
        }
        public static void Apply(PatchP2002 p, string mat, int theme, float L)
        {
            var T = HellordTuning.I; if (T == null || !T.strengthFx2003) return; int b = Bit(theme);
            foreach (var o in Table) if (o.mat == mat && (o.fl & b) != 0) p.Over(o.k, o.v, L);
        }
    }

    /// <summary>t2002 linear-light CPU port of EnemyTellFX_Ground (v3e) and ThrownFX_Patch.</summary>
    public static class Fx2002
    {
        public static readonly Color32 Neutral = new Color32(188, 188, 188, 255); // sRGB 188 = linear 0.503: the 2x multiply's "no change" (x1.006)
        static byte[] _enc;
        public static float Lin(float c) => c <= 0.04045f ? c / 12.92f : Mathf.Pow((c + 0.055f) / 1.055f, 2.4f);
        public static byte Enc(float l)
        {
            if (_enc == null) { _enc = new byte[4097]; for (int i = 0; i <= 4096; i++) { float x = i / 4096f; float s = x <= 0.0031308f ? x * 12.92f : 1.055f * Mathf.Pow(x, 1f / 2.4f) - 0.055f; _enc[i] = (byte)Mathf.Clamp(Mathf.RoundToInt(s * 255f), 0, 255); } }
            return _enc[l <= 0f ? 0 : l >= 1f ? 4096 : (int)(l * 4096f + 0.5f)];
        }
        public static Color LinC(Color c) => new Color(Lin(c.r), Lin(c.g), Lin(c.b), 1f);
        static float Sat(float x) => x < 0f ? 0f : x > 1f ? 1f : x;
        static float Step(float e, float x) => x >= e ? 1f : 0f;

        /// <summary>ETG_Frag v3e for [x0,x1) x [y0,y1) around origin pixel (ox, oy). mul = layer 0 (sRGB-encoded linear value, neutral where uncovered), add = layer 1. Row stride = stride.</summary>
        public static void RasterGround(EtfGP1975 P, float t, float Lraw, float ang, int ox, int oy, int x0, int y0, int x1, int y1, Color32[] mul, Color32[] add, int stride)
        {
            float L = Mathf.Max(Lraw, 0.001f); float sqy = Mathf.Max(P.SqY, 0.1f);
            float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang), F = Mathf.Max(1f, P.Fold), sec = 6.2831853f / F, h = P.HalfAng * Mathf.Deg2Rad;
            float e0 = EnemyTellFX1975.Eq(P.Shape, 0), e1 = EnemyTellFX1975.Eq(P.Shape, 1), e2 = EnemyTellFX1975.Eq(P.Shape, 2), e3 = EnemyTellFX1975.Eq(P.Shape, 3);
            bool cE0 = e0 == 1f && e1 == 0f && e2 == 0f && e3 == 0f, cE3 = e3 == 1f && e0 == 0f && e1 == 0f && e2 == 0f, cE1 = e1 == 1f && e0 == 0f && e2 == 0f && e3 == 0f && F <= 1f; // t2011 early-out cases (see the loop)
            float pr = Sat(t / L), ps = Mathf.Min(1f, Mathf.Floor(pr * 4f) / 4f + 0.25f);
            float inC = Step(L - P.CommitS, t) * Step(t, L), snap = Step(L - P.SnapS, t) * Step(t, L), post = Step(L, t);
            float pf = 1f - Mathf.Floor(Sat((t - L) / Mathf.Max(P.OutS, 0.001f)) * 2f) * 0.5f;
            float vis = Step(0f, t) * Step(t, L + P.OutS);
            float lvl = Mathf.Lerp(Mathf.Lerp(ps, 1f, inC), pf, post);
            float stp = P.SpokeStep * Mathf.Deg2Rad, ns = Mathf.Max(P.Spokes, 1f);
            float dashT = Mathf.Floor(t * 8f); bool full = P.HalfAng >= 179f;
            float brK = Mathf.Lerp(1f - P.MatBreath.y * (0.5f + 0.5f * Mathf.Cos(6.2831853f * Mathf.Floor((t + P.MatClock) * 8f) * 0.125f / Mathf.Max(P.MatBreath.x, 0.1f))), 1f, Mathf.Max(inC, post));
            Color sh = LinC(P.Shade), rim = LinC(P.Rim), mg = LinC(P.MatGlow); float rimSnap = 0.5f * snap;
            float rcr = Mathf.Lerp(rim.r, 1f, rimSnap), rcg = Mathf.Lerp(rim.g, 1f, rimSnap), rcb = Mathf.Lerp(rim.b, 1f, rimSnap);
            float liveL = e1 * P.Length + (1f - e1) * P.Radius, scX = P.MatAuth.x >= 0.5f ? P.MatAuth.x / Mathf.Max(liveL, 1f) : 1f, scY = (P.MatAuth.y >= 0.5f && e1 > 0.5f) ? P.MatAuth.y / Mathf.Max(P.HalfW, 1f) : scX;
            float rMax2011 = Mathf.Sqrt(Mathf.Max(x0 * x0, x1 * x1) + Mathf.Max(y0 * y0, y1 * y1) / (sqy * sqy)) + 2f;
            for (int iy = 0, ky = y0; ky < y1; iy++, ky++)
            {
                int sLo = 0, sHi = x1 - x0; if (cE1) EnemyTellFX1975.LineSpan2011((ky + 0.5f) / sqy, ca, sa, P.Length, P.HalfW, rMax2011, x0, x1, out sLo, out sHi); // t2011 row span (lines)
                for (int ix = 0, kx = x0; kx < x1; ix++, kx++)
                {
                    int o = iy * stride + ix; mul[o] = Neutral; add[o] = default;
                    if (vis <= 0f || ix < sLo || ix >= sHi) continue;
                    float px = kx + 0.5f, py = ky + 0.5f, wx = ox + kx + 0.5f, wy = oy + ky + 0.5f;
                    float qx = px, qy = py / sqy;
                    float lx0 = qx * ca + qy * sa, ly0 = -qx * sa + qy * ca;
                    float r = Mathf.Sqrt(lx0 * lx0 + ly0 * ly0);
                    // t2011: exact early-outs for pixels the test below (sd > 3.5) would skip anyway, before the Atan2 / Cos / Sin. Circle / ring: sd >= r - Radius / = |r - Radius| - RingHalf
                    // with the same r. Line (Fold 1): lx, ly = r cos / sin of the unfolded angle = lx0, ly0 up to float rounding, so only skip with a margin (0.05 px + 1e-4 r).
                    if (cE0 && r - P.Radius > 3.5f) continue;
                    if (cE3 && Mathf.Abs(r - P.Radius) - P.RingHalf > 3.5f) continue;
                    if (cE1 && Mathf.Max(Mathf.Max(-lx0, lx0 - P.Length), Mathf.Abs(ly0) - P.HalfW) > 3.55f + 1e-4f * r) continue;
                    float ang0 = Mathf.Atan2(ly0, lx0), a2 = EnemyTellFX1975.Mod(ang0 + sec * 0.5f, sec) - sec * 0.5f;
                    float lx = r * Mathf.Cos(a2), ly = r * Mathf.Sin(a2), aa = Mathf.Abs(a2);
                    float sdW = Mathf.Max(r - P.Radius, full ? -10000f : r * Mathf.Sin(Mathf.Clamp(aa - h, -1.5708f, 1.5708f)));
                    float sdL = Mathf.Max(Mathf.Max(-lx, lx - P.Length), Mathf.Abs(ly) - P.HalfW);
                    float k = Mathf.Clamp(Mathf.Floor(lx / Mathf.Max(P.PtStep, 1f) + 0.5f), 1f, Mathf.Max(P.PtN, 1f));
                    float dpx = lx - k * P.PtStep; float sdP = Mathf.Sqrt(dpx * dpx + ly * ly) - P.PtR;
                    float sdR = Mathf.Abs(r - P.Radius) - P.RingHalf;
                    float sd = e0 * sdW + e1 * sdL + e2 * sdP + e3 * sdR;
                    if (sd > 3.5f) continue; // wash, material and glow are all 0 past the 3 px outline
                    float u = e0 * (r / Mathf.Max(P.Radius, 1f)) + e1 * (lx / Mathf.Max(P.Length, 1f)) + e2 * (k / Mathf.Max(P.PtN, 1f)) + e3 * EnemyTellFX1975.Mod((ang0 + 3.14159265f) / 6.2831853f - P.Seed, 1f);
                    float armed = Step(u, pr + post);
                    float rr = Mathf.Sqrt(px * px + py * py);
                    float cut = 0.5f * Step(P.Inner, rr) + 0.5f * Step(P.Inner + 4f, rr);
                    float si = Mathf.Clamp(Mathf.Floor(a2 / Mathf.Max(stp, 0.001f) + (ns - 1f) * 0.5f + 0.5f), 0f, ns - 1f);
                    float sdist = r * Mathf.Abs(Mathf.Sin(a2 - (si - (ns - 1f) * 0.5f) * stp));
                    float spoke = Step(0.5f, P.Spokes) * Step(sdist, 0.9f) * Step(P.Radius * P.SpokeIn, r);
                    float e = -sd, ins = Step(0f, e);
                    float band = ins * (1f - 0.38f * Step(2f, e) - 0.26f * Step(4f, e) - 0.36f * Step(6f, e));
                    float wIn = P.MatRim * (ins * (P.Wash + P.WashArmed * armed) + P.EdgeK * band) + P.SpokeK * spoke * ins;
                    float wOut = (1f - ins) * P.OutLine * (Step(sd, 1f) + 0.35f * Step(1f, sd) * Step(sd, 3f));
                    float wsh = Sat((wIn + wOut) * lvl * P.K * cut * vis);
                    float mDark = 0f, mLift = 0f, mB = 0f, mBraw = 0f;
                    if (P.Mat != null && ins > 0f)
                    {
                        float mtx = Mathf.Floor(P.MatSize.z + lx0 * scX), mty = Mathf.Floor(P.MatSize.w - ly0 * scY);
                        if (mtx >= 0f && mtx <= P.MatSize.x - 1f && mty >= 0f && mty <= P.MatSize.y - 1f)
                        {
                            int tx = Mathf.Min(P.MW - 1, (int)((mtx + 0.5f) / Mathf.Max(P.MatSize.x, 1f) * P.MW)), tyTop = Mathf.Min(P.MH - 1, (int)((mty + 0.5f) / Mathf.Max(P.MatSize.y, 1f) * P.MH));
                            var mc = P.Mat[(P.MH - 1 - tyTop) * P.MW + tx]; float ma = mc.a / 255f, prq = Mathf.Floor(pr * 10f + 0.0001f) * 0.1f + post;
                            float mLvl = Step(0.002f, ma) * Step(ma, prq + 0.05f) * cut * vis * Mathf.Lerp(1f, pf, post);
                            mDark = Sat(mc.r / 255f * P.MatDark * P.K * mLvl); mLift = mc.g / 255f * P.MatLift * mLvl * brK; mB = mc.b / 255f * mLvl; mBraw = mc.b / 255f;
                        }
                    }
                    if (wsh + mDark + mLift >= 0.0005f)
                    {
                        float br = Mathf.Lerp(0.5f, 0.5f * sh.r, wsh), bg = Mathf.Lerp(0.5f, 0.5f * sh.g, wsh), bb = Mathf.Lerp(0.5f, 0.5f * sh.b, wsh);
                        br = Mathf.Lerp(br, 0.5f * sh.r, mDark) * (1f + mLift); bg = Mathf.Lerp(bg, 0.5f * sh.g, mDark) * (1f + mLift); bb = Mathf.Lerp(bb, 0.5f * sh.b, mDark) * (1f + mLift);
                        mul[o] = new Color32(Enc(br), Enc(bg), Enc(bb), 255);
                    }
                    float rl = ins * (1f - Step(1f, e));
                    float dash = Step(EnemyTellFX1975.Mod(wx + wy + dashT, 6f), 2.5f);
                    float fd = e0 * Mathf.Abs(r - pr * P.Radius) + e1 * Mathf.Abs(lx - pr * P.Length) + (e2 + e3) * 99f;
                    float front = Step(fd, 0.75f) * ins * (1f - inC) * (1f - post) * P.Front;
                    float rimPre = P.RimPre * ps * Mathf.Lerp(dash, 1f, e2 * armed);
                    float rimI = rl * Mathf.Lerp(Mathf.Lerp(rimPre, P.RimC, inC), P.RimC * pf, post) + front + P.FillC * band * Mathf.Max(inC, post * pf) + P.SpokeGlow * spoke * ins * lvl;
                    float pulse = Step(EnemyTellFX1975.Mod(u * P.MatPulse.x - (t + P.MatClock) * P.MatPulse.y, 1f), P.MatPulse.z);
                    float pulseB = Mathf.Lerp(pulse, 1f, P.MatSteady * Step(0.95f, mBraw));
                    float mG = mB * Mathf.Lerp(Mathf.Lerp(P.MatGlowPre * ps * pulseB * brK, P.MatGlowC, inC), P.MatGlowC, post);
                    float gk = P.GlowGain * P.K, cv = cut * vis;
                    float gr = Mathf.Min((rcr * rimI + mg.r * mG) * gk, P.GlowCap) * cv, gg = Mathf.Min((rcg * rimI + mg.g * mG) * gk, P.GlowCap) * cv, gb = Mathf.Min((rcb * rimI + mg.b * mG) * gk, P.GlowCap) * cv;
                    if (gr + gg + gb < 0.0005f) continue;
                    if (EnemyTellFX1975.Hash(wx * 0.37f + 3.1f, wy * 0.37f + 1.7f) < P.Fade) continue;
                    add[o] = new Color32(Enc(gr), Enc(gg), Enc(gb), 255);
                }
            }
        }

        public static void PatchBounds(PatchP2002 P, out int x0, out int y0, out int x1, out int y1)
        {
            float ext = P.Radius + 1.5f, sq = Mathf.Max(P.SqY, 0.1f);
            x0 = -Mathf.CeilToInt(ext) - 1; x1 = Mathf.CeilToInt(ext) + 1; y0 = -Mathf.CeilToInt(ext * sq) - 1; y1 = Mathf.CeilToInt(ext * sq) + 1;
        }

        /// <summary>TGP_Frag (Hellord/Thrown/Patch) for [x0,x1) x [y0,y1). Same outputs as RasterGround.</summary>
        public static void RasterPatch(PatchP2002 P, float t, float Lraw, float ang, int ox, int oy, int x0, int y0, int x1, int y1, Color32[] mul, Color32[] add, int stride)
        {
            float L = Mathf.Max(Lraw, 0.001f), sqy = Mathf.Max(P.SqY, 0.1f), ca = Mathf.Cos(ang), sa = Mathf.Sin(ang), sc = P.MatR / Mathf.Max(P.Radius, 1f);
            float vis = Step(0f, t) * Step(t, L);
            float grow = Mathf.Floor(Sat(t / Mathf.Max(P.InS, 0.001f)) * 10f + 0.0001f) * 0.1f;
            float nsx = Mathf.Max(P.OutSteps, 1f), left = Mathf.Ceil(Sat((L - t) / Mathf.Max(P.OutS, 0.001f)) * nsx - 0.0001f) / nsx;
            float dk = Mathf.Lerp(P.MatDarkIn, 1f, grow), tq = Mathf.Floor(t * 8f) * 0.125f, cool = Mathf.Lerp(1f, P.GlowEnd, Sat(t / L));
            Color sh = LinC(P.Shade), tn = LinC(P.Tint), g0 = LinC(P.MatGlow), g1 = LinC(P.MatGlowHi);
            for (int iy = 0, ky = y0; ky < y1; iy++, ky++)
                for (int ix = 0, kx = x0; kx < x1; ix++, kx++)
                {
                    int o = iy * stride + ix; mul[o] = Neutral; add[o] = default;
                    if (vis <= 0f || P.Mat == null) continue;
                    float px = kx + 0.5f, py = ky + 0.5f, wx = ox + kx + 0.5f, wy = oy + ky + 0.5f;
                    float qx = px, qy = py / sqy;
                    if (Mathf.Sqrt(qx * qx + qy * qy) > P.Radius + 0.5f) continue;
                    float lx0 = qx * ca + qy * sa, ly0 = -qx * sa + qy * ca;
                    float mtx = Mathf.Floor(P.MatSize.z + lx0 * sc), mty = Mathf.Floor(P.MatSize.w - ly0 * sc);
                    if (mtx < 0f || mtx > P.MatSize.x - 1f || mty < 0f || mty > P.MatSize.y - 1f) continue;
                    int tx = Mathf.Min(P.MW - 1, (int)((mtx + 0.5f) / Mathf.Max(P.MatSize.x, 1f) * P.MW)), tyTop = Mathf.Min(P.MH - 1, (int)((mty + 0.5f) / Mathf.Max(P.MatSize.y, 1f) * P.MH));
                    var mc = P.Mat[(P.MH - 1 - tyTop) * P.MW + tx]; float mr = mc.r / 255f, mgc = mc.g / 255f, mb = mc.b / 255f, ma = mc.a / 255f;
                    float on = Step(0.002f, ma) * Step(ma, grow + 0.001f) * Step(ma, left + 0.001f) * vis;
                    if (on <= 0f) continue;
                    float keep = Step(P.Fade, EnemyTellFX1975.Hash(wx * 0.37f + 3.1f, wy * 0.37f + 1.7f));
                    if (keep <= 0f) continue;
                    float mDark = Sat(mr * P.MatDark * dk * P.K), mLift = mgc * P.MatLift, tw = Sat((mr + mgc) * 2f) * P.TintK;
                    if (mDark + mLift + tw >= 0.0005f)
                    {
                        float br = 0.5f * Mathf.Lerp(1f, tn.r, tw), bg = 0.5f * Mathf.Lerp(1f, tn.g, tw), bb = 0.5f * Mathf.Lerp(1f, tn.b, tw);
                        br = Mathf.Lerp(br, 0.5f * sh.r, mDark) * (1f + mLift); bg = Mathf.Lerp(bg, 0.5f * sh.g, mDark) * (1f + mLift); bb = Mathf.Lerp(bb, 0.5f * sh.b, mDark) * (1f + mLift);
                        mul[o] = new Color32(Enc(br), Enc(bg), Enc(bb), 255);
                    }
                    float brt = 0.5f + 0.5f * Mathf.Sin(6.2831853f * tq / Mathf.Max(P.Breath.x, 0.5f) - ma * P.Breath.z); brt = Mathf.Floor(brt * 4f + 0.5f) * 0.25f;
                    float gl = P.GlowIdle * (1f - P.Breath.y + P.Breath.y * brt) * cool + P.GlowHit * Step(t, P.GlowHitS);
                    Color gc = mb >= 0.75f ? g1 : g0; float gm = mb * gl * P.GlowGain * P.K;
                    float gr = Mathf.Min(gc.r * gm, P.GlowCap), gg = Mathf.Min(gc.g * gm, P.GlowCap), gb = Mathf.Min(gc.b * gm, P.GlowCap);
                    if (gr + gg + gb >= 0.0005f) add[o] = new Color32(Enc(gr), Enc(gg), Enc(gb), 255);
                }
        }
    }

    public partial class HellordGame
    {
        static HellordTuning T02 => HellordTuning.I;
        public int Fx02Drawn, Fx02Frames, Fx02Shots; public readonly HashSet<string> Fx02Seen = new HashSet<string>(); // test counters (Fx02Seen = materials drawn at least once)
        enum Fx02K : byte { Ground, Patch, Sprite }
        class Fx02Req { public Fx02K k; public EtfMat1975 m; public readonly EtfGP1975 gp = new EtfGP1975(); public readonly PatchP2002 pp = new PatchP2002(); public Vector2 o; public float t, L, ang; public int order; }
        readonly List<Fx02Req> _fx02Req = new List<Fx02Req>(); int _fx02N;
        class Fx02Slot { public FxGpuPiece2012 G; public SpriteRenderer a, b; public Texture2D ta, tb; public Color32[] pa, pb; public int cw, ch, uw, uh; public Fx02K k; } // t2011: uw x uh = the part drawn last frame
        readonly List<Fx02Slot> _fx02Slots = new List<Fx02Slot>(), _fx02SlotsS = new List<Fx02Slot>(); // t2011: ground / patch slots and sprite slots in two pools, so a slot never flips kind (that re-created its textures + sprites every frame)
        struct Fx02Shot { public string mat; public Vector2 p; public float t, L, end, ang; public int order; }
        readonly List<Fx02Shot> _fx02Shots = new List<Fx02Shot>();
        readonly Dictionary<object, Vector2> _fx02Held = new Dictionary<object, Vector2>(); readonly List<object> _fx02Stale = new List<object>();
        Transform _fx02Root; Material _fx02Mul, _fx02Add, _fx02Alpha; bool _fx02MatTried; Color32[] _fx02SpA = new Color32[0], _fx02SpB = new Color32[0];
        HellFXRunner.Job _fx02StormJob;
        int Fx02Theme => EtfFloorTheme1975;
        const int Fx02Patch0 = Z37Order + 1, Fx02Shadow0 = Z37Order + 3, Fx02Ground0 = Z37Order + 5; // body, glow twin = +1

        Fx02Req Fx02Next(Fx02K k, EtfMat1975 m, Vector2 o, float t, float L, float ang, int order)
        {
            if (_fx02N >= _fx02Req.Count) _fx02Req.Add(new Fx02Req());
            var r = _fx02Req[_fx02N++]; r.k = k; r.m = m; r.o = o; r.t = t; r.L = L; r.ang = ang; r.order = order; return r;
        }
        /// <summary>Queue one Hellord/EnemyTell/Ground draw for this frame. Returns the params to set the live sizes on, or null (material missing: draw the old way).</summary>
        EtfGP1975 Fx02Ground(string mat, Vector2 o, float t, float L, float ang, int order)
        {
            var m = EnemyTellFX1975.Get(mat); if (m == null || !m.ground) return null;
            var r = Fx02Next(Fx02K.Ground, m, o, t, L, ang, order); r.gp.From(m); r.gp.K = EnemyTellFX1975.FloorK(Fx02Theme); Fx2003.Apply(r.gp, mat, Fx02Theme); return r.gp;
        }
        PatchP2002 Fx02Patch(string mat, Vector2 o, float t, float L, int order)
        {
            var m = EnemyTellFX1975.Get(mat); if (m == null || !m.patch) return null;
            var r = Fx02Next(Fx02K.Patch, m, o, t, L, 0f, order); r.pp.From(m, Fx02Theme); r.pp.K = EnemyTellFX1975.FloorK(Fx02Theme); Fx2003.Apply(r.pp, mat, Fx02Theme, L); return r.pp;
        }
        bool Fx02Sprite(string mat, Vector2 o, float t, float L, float ang, int order)
        {
            var m = EnemyTellFX1975.Get(mat); if (m == null || m.ground || m.patch || m.atlas == null) return false;
            Fx02Next(Fx02K.Sprite, m, o, t, L, ang, order); return true;
        }
        /// <summary>One-shot sprite FX (impact / thump / flak pop): plays from t0 until 'end' (default: the release sequence length).</summary>
        bool Fx02OneShot(string mat, Vector2 p, int order, float t0 = 0f, float L = 0f, float end = -1f)
        {
            var m = EnemyTellFX1975.Get(mat); if (m == null || m.ground || m.patch || m.atlas == null) return false;
            if (end < 0f) { var R = m.V("_SeqR"); end = L + (R.z > 0f ? R.y / R.z : 0.3f); }
            _fx02Shots.Add(new Fx02Shot { mat = mat, p = p, t = t0, L = L, end = end, order = order }); Fx02Shots++; return true;
        }
        /// <summary>Seconds this held effect (keyed by its owner object) has been drawn without a gap.</summary>
        float Fx02Held(object key)
        {
            int f = Time.frameCount;
            if (_fx02Held.TryGetValue(key, out var v) && f - (int)v.y <= 2) { _fx02Held[key] = new Vector2(v.x, f); return Time.time - v.x; }
            _fx02Held[key] = new Vector2(Time.time, f); return 0f;
        }
        /// <summary>t2003 body scale of an enemy: the art map scale x the Ice Sniper Wraith correction (iceSniperScale2003; HA's sheet is the widest minion, PPU / pivot are as authored).</summary>
        static float BodyScale2003(Enemy e)
        {
            float s = EnemyArtMap.Map[e.type].scale; var T = HellordTuning.I;
            if (e.k49 == 5 && T != null && T.iceSniperScale2003 > 0.05f && Mathf.Abs(T.iceSniperScale2003 - 1f) > 1e-4f && DvKey1994(e) == "icesniper") s *= T.iceSniperScale2003;
            return s;
        }
        /// <summary>t2003 fan angle (deg) of bullet i of n across a total of deg, centred on 0.</summary>
        /// <summary>test log (t2003): one entry per burst bullet, travel angle relative to the throw axis. Drained by the harness; capped.</summary>
        public readonly System.Collections.Generic.List<string> Burst2003Log = new System.Collections.Generic.List<string>();
        void L2003(string k, Vector2 axis, Vector2 d) { if (Burst2003Log.Count < 64) Burst2003Log.Add(k + " axis=" + (Mathf.Atan2(axis.y, axis.x) * Mathf.Rad2Deg).ToString("0") + " rel=" + Mathf.DeltaAngle(Mathf.Atan2(axis.y, axis.x) * Mathf.Rad2Deg, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg).ToString("0")); }
        static float Fan2003(int i, int n, float deg) => n > 1 ? -deg * 0.5f + deg * i / (n - 1) : 0f;
        /// <summary>t2003 burst bullet size: flakes and rice use burstScale2003 (1.75); Snowball shards use snowShardScale2003 (1.25, VH 21:29). With burstHitScale2003 the radius follows the same factor.</summary>
        void Burst2003(EB49 b)
        {
            var T = HellordTuning.I; if (b == null || T == null) return;
            float f = b.src == "snow_shard" ? T.snowShardScale2003 : T.burstScale2003;
            if (f <= 0.01f || Mathf.Abs(f - 1f) < 1e-3f) return;
            float rb = b.r; b.vis2003 = f; if (T.burstHitScale2003) b.r = rb * f; b.sr.transform.localScale = Vector3.one * rb * f * 2.6f; // the disc fallback (art off) scales too
        }
        static float Ang02(Vector2 d) => d.sqrMagnitude > 1e-8f ? Mathf.Atan2(d.y, d.x) : 0f;

        // ---------------- hooks (each returns false = draw the old stand-in) ----------------
        bool Fx02HeroDash()
        {
            var gp = Fx02Ground("ETG_HeroDash", _heroPos, DashTime1972 - _dashT49, DashTime1972, Ang02(_dashDir49), Fx02Ground0); if (gp == null) return false;
            gp.Radius = 0.45f * HArt.PPU; return true; // the dash ring the game drew (ZDisc 0.45 u)
        }
        bool Fx02HeroHold()
        {
            var gp = Fx02Ground("ETG_HeroHold", _heroPos, Mathf.Min(Fx02Held("hold"), 0.7f), 1f, 0f, Fx02Ground0); if (gp == null) return false;
            gp.Radius = 0.6f * HArt.PPU; gp.MatClock = Time.time; return true; // the hold ring the game drew (ZRing 0.6 u)
        }
        /// <summary>Thrown object in flight: landing tell at the live hit radius g.r + travelling shadow (u1998 Snowball / Sack and the Ember pearl).</summary>
        bool Fx02Gren(Gren49 g, Vector2 pos)
        {
            if (!(g.u1998 || g.kind == 1)) return false;
            var pp = Fx02Patch(g.kind == 2 ? "TP_LandSack" : "TP_LandSnow", g.b, g.t, g.T, Fx02Patch0); if (pp == null) return false;
            pp.Radius = g.r * HArt.PPU; pp.InS = g.T; Fx2003.Apply(pp, g.kind == 2 ? "TP_LandSack" : "TP_LandSnow", Fx02Theme, g.T); // t2003: reveal the whole landing mark early (_InSFrac)
            var sh = Fx02Patch("TP_Shadow", pos, 0.5f, 1f, Fx02Shadow0); if (sh != null) sh.Radius = g.kind == 2 ? 7f : 6f; // t2003b: TP_Land is v2 (soft bowl, max R 0.34); TP_Shadow keeps the old texture (mattex TP_Shadow, loaded by name from the synced json)
            return true;
        }
        /// <summary>TF_Snowball / TF_SackFly body art on the t1998 code-drawn flying object (same position, Ember keeps its pearl).</summary>
        void Fx02GrenVis(Gren49 g)
        {
            if (!T02.thrownBulletArt2002 || g.vis == null || !g.vis.own1998 || g.kind == 1) return;
            var bk = EnemyTellFX1975.Bullet(g.kind == 0 ? "TF_Snowball" : "TF_SackFly"); if (bk == null || bk.baseS == null || bk.baseS.Length == 0) return;
            EtfInitRoot1975(); int f = Mathf.FloorToInt(Mathf.Max(0f, g.t) * bk.fps) % Mathf.Max(1, bk.frames);
            g.vis.sr.sprite = bk.baseS[f]; g.vis.sr.color = Color.white; g.vis.sr.transform.localScale = Vector3.one;
            var gl = bk.glowS != null && f < bk.glowS.Length ? bk.glowS[f] : null;
            if (gl != null && _etfAdd1975 != null) { if (!_etfCoreMat1975.ContainsKey(g.vis.core)) _etfCoreMat1975[g.vis.core] = g.vis.core.sharedMaterial; g.vis.core.sharedMaterial = _etfAdd1975; g.vis.core.sprite = gl; g.vis.core.color = Color.white; g.vis.core.enabled = true; g.vis.core.transform.localScale = Vector3.one; }
            else g.vis.core.enabled = false;
            Fx02Seen.Add(g.kind == 0 ? "TF_Snowball" : "TF_SackFly");
        }
        /// <summary>Ground patch of a zone (0 ice, 1 lava, 2 rice) at the live zone radius, timed by its life.</summary>
        bool Fx02Zone(Zone49 z)
        {
            float life = z.kind == 0 && z.r < 1f ? T49.fbSlickS49 : T49.gnPatchS49;
            var pp = Fx02Patch(z.kind == 0 ? "TP_Ice" : z.kind == 1 ? "TP_Lava" : "TP_Rice", z.c, life - z.t, life, Fx02Patch0); if (pp == null) return false;
            pp.Radius = z.r * HArt.PPU; return true;
        }
        /// <summary>True = this ice slick (the gameplay ice of AddZone49 kind 0) belongs to a live zone whose TP_Ice patch is drawn.</summary>
        bool ZoneIce2002(Vector2 c, float r) { if (EnemyTellFX1975.Get("TP_Ice") == null) return false; foreach (var z in _zones49) if (z.kind == 0 && (z.c - c).sqrMagnitude < 1e-4f && Mathf.Abs(z.r - r) < 1e-3f) return true; return false; }
        bool Fx02Bomber(Vector2 c, float rad, float t, float tell)
        {
            var gp = Fx02Ground("ETG_BomberBlast", c, t, tell, 0f, Fx02Ground0); if (gp == null) return false;
            gp.Radius = rad * HArt.PPU; return true;
        }
        bool Fx02Spawn(Vector2 c, float p)
        {
            float R = T67.reticleR1967 * (1.5f - 0.5f * p), S = T67.reticleS1967;
            var gp = Fx02Ground("ETG_SpawnMark", c, p * S, S, 45f * (1f - p) * Mathf.Deg2Rad, Fx02Ground0); if (gp == null) return false;
            gp.Radius = 1.15f * R * HArt.PPU; return true;
        }
        bool Fx02Anchor(object key, Vector2 at, float r, bool inside)
        {
            var gp = Fx02Ground("ETG_AnchorPool", at, Mathf.Min(Fx02Held(key), 0.7f), 1f, 0f, Fx02Ground0); if (gp == null) return false;
            gp.Radius = r * HArt.PPU; gp.MatClock = Time.time; if (inside) { gp.MatDark = 0.77f; gp.MatGlowPre = 1f; } return true;
        }
        bool Fx02Meteor(Vector2 c, float r, float t, float L)
        {
            var gp = Fx02Ground("ETG_PactMeteor", c, t, L, 0f, Fx02Ground0); if (gp == null) return false;
            gp.Radius = r * HArt.PPU; return true;
        }
        bool Fx02Trail(Vector2 a, Vector2 b, float age, float life, float width)
        {
            Vector2 d = b - a; float t = age < life - 0.3f ? Mathf.Min(age, 0.7f) : 1f + (age - (life - 0.3f));
            if (d.sqrMagnitude < 1e-4f) return EnemyTellFX1975.Get("ETG_FireTrail") != null;
            var gp = Fx02Ground("ETG_FireTrail", a, t, 1f, Ang02(d), Fx02Ground0); if (gp == null) return false;
            gp.Length = d.magnitude * HArt.PPU; gp.HalfW = width * HArt.PPU; gp.MatClock = Time.time; return true;
        }
        bool Fx02Inferno(float r)
        {
            var gp = Fx02Ground("ETG_InfernoAura", _heroPos, Mathf.Min(Fx02Held("inferno"), 0.7f), 1f, 0f, Fx02Ground0); if (gp == null) return false;
            gp.Radius = r * HArt.PPU; gp.MatClock = Time.time; return true;
        }
        bool Fx02Sin19(object key, Vector2 at, float r)
        {
            var gp = Fx02Ground("ETG_Sin19Burn", at, Mathf.Min(Fx02Held(key), 0.7f), 1f, 0f, Fx02Ground0); if (gp == null) return false;
            gp.Radius = r * HArt.PPU; gp.MatClock = Time.time; return true;
        }
        /// <summary>Zhong Kui army lane: live A-B, half width = nkArmyW1713 x 8 px (the old ZSegO drew nkArmyW1713 as the FULL width), fade over the last 0.4 s.</summary>
        bool Fx02Army(Vector2 A, Vector2 B, float remaining, float dur, float w, int order)
        {
            Vector2 d = B - A; float t = remaining > 0.4f ? Mathf.Min(dur - remaining, 0.7f) : 1f + (0.4f - remaining);
            var gp = Fx02Ground("ETG_ArmyLane", A, t, 1f, Ang02(d), order); if (gp == null) return false;
            gp.Length = d.magnitude * HArt.PPU; gp.HalfW = w * HArt.PPU * 0.5f; gp.MatClock = Time.time; return true;
        }
        /// <summary>Storm Ring persistent field: hide the AuraField sprite (it stays the tick driver) and draw ETG_StormField at the live radius.</summary>
        void Fx02Storm()
        {
            var j = _aura; if (j == null || j.sr == null || j.life < 1e5f) return;
            bool on = T02.stormFieldFx2002 && EnemyTellFX1975.Get("ETG_StormField") != null;
            if (j != _fx02StormJob) { _fx02StormJob = j; var jsr = j.sr; var prev = j.end; j.end = x => { if (jsr) jsr.enabled = true; prev?.Invoke(x); }; }
            j.sr.enabled = !on; if (!on) return;
            Vector2 rc = _auraCur818 ? (Vector2)SinRingAnchor818().position : _heroPos;
            var gp = Fx02Ground("ETG_StormField", rc, Mathf.Min(Fx02Held(j), 0.7f), 1f, 0f, Fx02Ground0); if (gp != null) { gp.Radius = _auraR * HArt.PPU; gp.MatClock = Time.time; }
        }

        // ---------------- frame end ----------------
        void Fx02InitMats()
        {
            if (_fx02MatTried) return; _fx02MatTried = true; EtfInitRoot1975(); _fx02Root = new GameObject("FX2002_Thrown_Ground").transform;
            var sh = Resources.Load<Shader>("HellordShaders/HellordLight"); if (sh == null) sh = Shader.Find("Hellord/LightOverlay");
            if (sh != null) { _fx02Mul = new Material(sh) { name = "fx2002_mul2x" }; _fx02Mul.SetFloat("_Mode", 0f); _fx02Mul.SetFloat("_Strength", 1f); _fx02Mul.SetFloat("_SrcBlend", 2f); _fx02Mul.SetFloat("_DstBlend", 3f); }
            else Debug.LogWarning("[t2002] Hellord/LightOverlay missing: ground FX body drawn as an alpha darken (no lift)");
            _fx02Add = _etfAdd1975; _fx02Alpha = _etfAlpha1975;
        }
        Material Fx02LevelUpAdd()
        {
            Fx02InitMats(); if (_fx02Add == null) return null;
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, name = "fx2002_white" }; var px = new Color32[16]; for (int i = 0; i < 16; i++) px[i] = new Color32(255, 255, 255, 255); tex.SetPixels32(px); tex.Apply();
            return new Material(_fx02Add) { name = "fx2002_levelup_add", mainTexture = tex };
        }
        /// <summary>End of the play frame (Z37End): storm field, one-shots, then draw every queued t2002 FX and hide the unused slots.</summary>
        public void Fx2002End(float dt)
        {
            RollFx2009End(dt); // t2009 HFX roll FX
            Fx02Storm();
            LevelUpFX.RingBlend2002 = T02.levelUpRingFx2002; if (LevelUpFX.RingBlend2002 && LevelUpFX.AddMaterial2002 == null) LevelUpFX.AddMaterial2002 = Fx02LevelUpAdd();
            for (int i = _fx02Shots.Count - 1; i >= 0; i--)
            {
                var s = _fx02Shots[i]; if (s.t > s.end) { _fx02Shots.RemoveAt(i); continue; }
                Fx02Sprite(s.mat, s.p, s.t, s.L, s.ang, s.order); s.t += dt; _fx02Shots[i] = s;
            }
            if (_fx02N > 0) Fx02InitMats();
            int nM = 0, nS = 0;
            for (int i = 0; i < _fx02N; i++)
            {
                var r = _fx02Req[i]; var pool = r.k == Fx02K.Sprite ? _fx02SlotsS : _fx02Slots; int j = r.k == Fx02K.Sprite ? nS++ : nM++;
                if (j >= pool.Count) pool.Add(new Fx02Slot()); var S02 = pool[j];
                if (FxGpu2012.On && Fx02GpuDraw2012(S02, r)) { if (S02.a) S02.a.enabled = false; if (S02.b) S02.b.enabled = false; } // t2012: HFX shader on a quad
                else { if (S02.G != null) S02.G.Hide(); Fx02Draw(S02, r); }
                Fx02Seen.Add(r.m.name);
            }
            for (int i = nM; i < _fx02Slots.Count; i++) { var S = _fx02Slots[i]; if (S.a) S.a.enabled = false; if (S.b) S.b.enabled = false; }
            Fx02GpuHide2012(_fx02Slots, nM); Fx02GpuHide2012(_fx02SlotsS, nS);
            for (int i = nS; i < _fx02SlotsS.Count; i++) { var S = _fx02SlotsS[i]; if (S.a) S.a.enabled = false; if (S.b) S.b.enabled = false; }
            Fx02Drawn = _fx02N; if (_fx02N > 0) Fx02Frames++; _fx02N = 0;
            if ((Time.frameCount & 127) == 0 && _fx02Held.Count > 0) { int f = Time.frameCount; _fx02Stale.Clear(); foreach (var kv in _fx02Held) if (f - (int)kv.Value.y > 2) _fx02Stale.Add(kv.Key); foreach (var k in _fx02Stale) _fx02Held.Remove(k); }
        }
        public void Fx2002Clear()
        {
            _fx02Shots.Clear(); _fx02Held.Clear(); _fx02N = 0; RollFx2009Clear(); // t2009
            foreach (var S in _fx02Slots) { if (S.a) S.a.enabled = false; if (S.b) S.b.enabled = false; }
            foreach (var S in _fx02SlotsS) { if (S.a) S.a.enabled = false; if (S.b) S.b.enabled = false; }
            Fx02GpuHide2012(_fx02Slots, 0); Fx02GpuHide2012(_fx02SlotsS, 0);
        }
        static void Fx02GpuHide2012(List<Fx02Slot> pool, int from) { for (int i = from; i < pool.Count; i++) if (pool[i].G != null) pool[i].G.Hide(); }

        // t2012 GPU path: HFX's EnemyTellFX_Ground / ThrownFX_Patch / EnemyTellFX_Sprite on a quad, the live values in a MaterialPropertyBlock. false = use the CPU port.
        bool Fx02GpuDraw2012(Fx02Slot S, Fx02Req r)
        {
            Material[] pair;
            if (r.k == Fx02K.Patch) pair = FxGpu2012.Pair("patch:" + r.m.name, "ThrownFX_Patch", "Hellord/Thrown/Patch", FxGpu2012.Blend2012.Mul);
            else if (r.k == Fx02K.Ground) pair = FxGpu2012.Pair("ground:" + r.m.name, "EnemyTellFX_Ground", "Hellord/EnemyTell/Ground", FxGpu2012.Blend2012.Mul);
            else pair = FxGpu2012.Pair("sprite:" + r.m.name, "EnemyTellFX_Sprite", "Hellord/EnemyTell/Sprite", FxGpu2012.Blend2012.Alpha);
            if (pair == null) return false;
            int ox = Mathf.FloorToInt(r.o.x * HArt.PPU + 0.5f), oy = Mathf.FloorToInt(r.o.y * HArt.PPU + 0.5f), x0, y0, x1, y1;
            if (r.k == Fx02K.Ground) EnemyTellFX1975.GroundBounds(r.gp, r.ang, out x0, out y0, out x1, out y1);
            else if (r.k == Fx02K.Patch) Fx2002.PatchBounds(r.pp, out x0, out y0, out x1, out y1);
            else { var A = r.m.V("_Atlas"); var Pv = r.m.V("_Pivot"); int sw = (int)A.z, shh = (int)A.w; x0 = -(int)Pv.x - 1; y0 = (int)Pv.y - shh - 1; x1 = x0 + sw + 2; y1 = y0 + shh + 2; }
            int w = x1 - x0, h = y1 - y0; if (w <= 0 || h <= 0 || w > 1024 || h > 1024) { if (S.G != null) S.G.Hide(); return true; }
            if (S.G == null) S.G = new FxGpuPiece2012();
            if (S.G.a == null) { Fx02InitMats(); if (_fx02Root == null) _fx02Root = new GameObject("FX2002_Thrown_Ground").transform; FxGpu2012.Ensure(S.G, _fx02Root); }
            if (r.m.gpuA == null) { r.m.gpuA = pair[0]; r.m.gpuB = pair[1]; FxGpu2012.SetMat(pair, r.m); } // material constants once per material (same as the t1975 GPU path)
            var mp = S.G.mpb; mp.Clear();
            mp.SetVector("_Origin", new Vector4(r.o.x, r.o.y, 0, 0)); mp.SetFloat("_TellT", r.t); mp.SetFloat("_TellLen", r.L); mp.SetFloat("_Angle", r.ang);
            if (r.k == Fx02K.Ground) FxGpuVals2012.Ground(mp, r.gp);
            else if (r.k == Fx02K.Patch) FxGpuVals2012.Patch(mp, r.pp);
            FxGpu2012.Place(S.G.a, ox, oy, x0, y0, x1, y1, r.order); S.G.a.sharedMaterial = pair[0]; S.G.a.SetPropertyBlock(mp);
            FxGpu2012.Place(S.G.b, ox, oy, x0, y0, x1, y1, r.order + 1); S.G.b.sharedMaterial = pair[1]; S.G.b.SetPropertyBlock(mp);
            return true;
        }
        SpriteRenderer Fx02SR(string n)
        {
            var g = new GameObject(n); g.transform.SetParent(_fx02Root, false); return g.AddComponent<SpriteRenderer>();
        }
        void Fx02Draw(Fx02Slot S, Fx02Req r)
        {
            int ox = Mathf.FloorToInt(r.o.x * HArt.PPU + 0.5f), oy = Mathf.FloorToInt(r.o.y * HArt.PPU + 0.5f), x0, y0, x1, y1;
            if (r.k == Fx02K.Ground) EnemyTellFX1975.GroundBounds(r.gp, r.ang, out x0, out y0, out x1, out y1);
            else if (r.k == Fx02K.Patch) Fx2002.PatchBounds(r.pp, out x0, out y0, out x1, out y1);
            else { var A = r.m.V("_Atlas"); var Pv = r.m.V("_Pivot"); int sw = (int)A.z, shh = (int)A.w; x0 = -(int)Pv.x; y0 = (int)Pv.y - shh; x1 = x0 + sw; y1 = y0 + shh; }
            int w = x1 - x0, h = y1 - y0; if (w <= 0 || h <= 0 || w > 1024 || h > 1024) { if (S.a) S.a.enabled = false; if (S.b) S.b.enabled = false; return; }
            bool mulK = r.k != Fx02K.Sprite;
            if (S.ta == null || S.cw < w || S.ch < h || (S.k == Fx02K.Sprite) != !mulK)
            {   // t2011: grow-only as before for the same kind; the pools keep the kind fixed; the old sprites are destroyed with their textures (they leaked before)
                bool same = S.ta != null && (S.k == Fx02K.Sprite) == !mulK;
                int cw = Mathf.Max(8, (w + 7) & ~7), ch = Mathf.Max(8, (h + 7) & ~7); // same rounding as before
                if (same) { cw = Mathf.Max(cw, S.cw); ch = Mathf.Max(ch, S.ch); }
                if (S.a != null) { if (S.a.sprite) Destroy(S.a.sprite); if (S.b.sprite) Destroy(S.b.sprite); S.a.sprite = null; S.b.sprite = null; }
                if (S.ta) { Destroy(S.ta); Destroy(S.tb); }
                S.ta = new Texture2D(cw, ch, TextureFormat.RGBA32, false, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "fx2002_a" };
                S.tb = new Texture2D(cw, ch, TextureFormat.RGBA32, false, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "fx2002_b" };
                S.pa = new Color32[cw * ch]; S.pb = new Color32[cw * ch]; S.cw = cw; S.ch = ch;
                if (mulK) for (int i = 0; i < S.pa.Length; i++) S.pa[i] = Fx2002.Neutral;
                S.uw = S.uh = 0;
                if (S.a == null) { S.a = Fx02SR("fx2002_a"); S.b = Fx02SR("fx2002_b"); }
                S.a.sprite = Sprite.Create(S.ta, new Rect(0, 0, cw, ch), Vector2.zero, HArt.PPU, 0, SpriteMeshType.FullRect);
                S.b.sprite = Sprite.Create(S.tb, new Rect(0, 0, cw, ch), Vector2.zero, HArt.PPU, 0, SpriteMeshType.FullRect);
            }
            S.k = r.k;
            {   // t2011: clear only last frame's + this frame's part (the rest of the canvas is already clear) instead of the whole canvas
                int ux = Mathf.Max(S.uw, w), uy = Mathf.Max(S.uh, h); var fill = mulK ? Fx2002.Neutral : default;
                for (int y = 0; y < uy; y++) { int o = y * S.cw; for (int x = 0; x < ux; x++) { S.pa[o + x] = fill; S.pb[o + x] = default; } }
                S.uw = w; S.uh = h;
            }
            if (r.k == Fx02K.Ground) Fx2002.RasterGround(r.gp, r.t, r.L, r.ang, ox, oy, x0, y0, x1, y1, S.pa, S.pb, S.cw);
            else if (r.k == Fx02K.Patch) Fx2002.RasterPatch(r.pp, r.t, r.L, r.ang, ox, oy, x0, y0, x1, y1, S.pa, S.pb, S.cw);
            else
            {
                if (_fx02SpA.Length < w * h) { _fx02SpA = new Color32[w * h]; _fx02SpB = new Color32[w * h]; }
                EnemyTellFX1975.RasterSprite(r.m, r.t, r.L, r.ang, ox, oy, _fx02SpA, _fx02SpB, out _, out _);
                for (int y = 0; y < h; y++) { Array.Copy(_fx02SpA, y * w, S.pa, y * S.cw, w); Array.Copy(_fx02SpB, y * w, S.pb, y * S.cw, w); }
            }
            if (mulK && _fx02Mul == null)
            {   // fallback without Hellord/LightOverlay: darken only, as alpha toward black (factor = 2 x body)
                for (int i = 0; i < S.pa.Length; i++) { var c = S.pa[i]; float f = 2f * (Fx2002.Lin(c.r / 255f) + Fx2002.Lin(c.g / 255f) + Fx2002.Lin(c.b / 255f)) / 3f; S.pa[i] = f < 0.995f ? new Color32(0, 0, 0, (byte)Mathf.Clamp(Mathf.RoundToInt((1f - f) * 255f), 0, 255)) : default; }
            }
            S.ta.SetPixels32(S.pa); S.ta.Apply(false, false); S.tb.SetPixels32(S.pb); S.tb.Apply(false, false);
            S.a.sharedMaterial = mulK ? (_fx02Mul != null ? _fx02Mul : _fx02Alpha) : _fx02Alpha; S.b.sharedMaterial = _fx02Add != null ? _fx02Add : _fx02Alpha;
            var p = new Vector3((ox + x0) / (float)HArt.PPU, (oy + y0) / (float)HArt.PPU, 0f);
            S.a.transform.position = p; S.b.transform.position = p; S.a.sortingOrder = r.order; S.b.sortingOrder = r.order + 1; S.a.color = Color.white; S.b.color = Color.white; S.a.enabled = true; S.b.enabled = true;
        }
    }
}
