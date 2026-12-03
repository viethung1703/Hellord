using System;
using System.Collections.Generic;
using UnityEngine;

// t1975 (VH approved Dec 2): Hellord Art batch 2 attack rows (Gunner F, Archer G, Ice Sniper H, Elite Wraith I, Flame Wraith ring I* at
// 16 fps + fire tint, Split Child J, Ember Spitter K, Flame Wraith hop L at 20 fps) on top of the t1971 loader, the Ice Sniper frost tint
// fix, and Hellord FX "enemy tell FX v1" (Art/fx_enemy_tells/WIRE_NOTES.md) driven from the live tell timers and live sizes.
//  * Rows: data in Resources/HellordArt/enemy_attacks/attacks_batch*.json (tools/sync_enemy_attacks_1971.py --all). hold_s = hold frame
//    strike-1 so the tell reaches the game's tell (HA timing notes); tint_kit = the same runtime recolour as the kit's walk frames.
//  * Tell FX: one material per element (Resources/HellordArt/fx_enemy_tells/etf_materials_1975.json, written by
//    tools/sync_enemy_tells_1975.py from HFX's Materials/etf_materials.json). Which material a game slot uses is data too ("slots" in
//    the same json), so HFX's v2 lunge lane / grab circle swap in by re-running the sync tool.
//    Two renderers, same maths: GPU = HFX's shaders (Resources/HellordShaders/EnemyTellFX_*.shader, toggle tellFxGpu1975, needs a
//    Unity build: the Nov 25 player has no such shader) and CPU = a C# port of EnemyTellFX_Ground/Sprite.hlsl that bakes the same
//    pixels into a small texture per tell per frame (default; what the t1975 clips show). Wash = alpha blend toward _Shade (0e0a12,
//    ~ the shader's 2x multiply), rim / glow = additive (Hellord/AddGlow1567), sprite FX base = alpha clip 0.5 like the shader.
//  * Bullets: ETF_Bullet_* index art, baked once per material (16 drawn directions where the art has them), same position / sort.
// Toggles: HellordTuning "t1975" (tellFx1975, tellFxGpu1975, tellFxBullets1975, iceSniperTint1975 + gain / mix).
namespace Hellord
{
    [Serializable] public class EtfF1975 { public string k; public float[] v; }
    [Serializable] public class EtfC1975 { public string k; public string v; }
    [Serializable] public class EtfMatJ1975 { public string name, kind, tex, art, mattex; public EtfF1975[] f; public EtfC1975[] c; }
    [Serializable] public class EtfFile1975 { public EtfMatJ1975[] mats; public EtfC1975[] slots; public EtfF1975[] floorK; public EtfC1975[] bullets; public EtfFloorMat2002[] floorMat; /* t2002 per-floor patch floats */ }

    public class EtfMat1975
    {
        public string name, tex, art, mattex; public bool ground, patch; /* t2002 patch = Hellord/Thrown/Patch */ public Color32[] mat; public int mw, mh; public Texture2D matTex;
        public readonly Dictionary<string, Vector4> f = new Dictionary<string, Vector4>(); public readonly Dictionary<string, Color> c = new Dictionary<string, Color>();
        public float F(string k, float d = 0f) => f.TryGetValue(k, out var v) ? v.x : d;
        public Vector4 V(string k) => f.TryGetValue(k, out var v) ? v : Vector4.zero;
        public Color C(string k) => c.TryGetValue(k, out var v) ? v : Color.white;
        public Color32[] atlas; public int aw, ah; public Texture2D atlasTex; public Material gpuA, gpuB;
        public Color[] ramp;
    }

    /// <summary>Ground area parameters (EnemyTellFX_Ground uniforms). Filled from the material, then the hook overrides the live sizes.</summary>
    public class EtfGP1975
    {
        public float Shape, Radius, HalfAng, Length, HalfW, RingHalf, PtStep, PtN, PtR, Fold, SqY, Spokes, SpokeStep, SpokeK, SpokeGlow, SpokeIn, Inner,
            CommitS, SnapS, OutS, Wash, WashArmed, EdgeK, OutLine, K, RimPre, RimC, Front, FillC, GlowGain, GlowCap, Fade, Seed; public Color Shade, Rim;
        // HFX v2 material texture (ETG_LungeGouge / ETG_GrabGrave); MatRim 1 + no texture = v1 look
        public float MatDark, MatLift, MatGlowPre, MatGlowC, MatRim; public Vector4 MatSize, MatPulse; public Color MatGlow; public Color32[] Mat; public int MW, MH; public Color FloorLift;
        // t2002 HFX ground audit v3 shader params (all default 0 = the v2 maths): _MatAuth (authored radius-or-length, half width), _MatBreath (period, depth), _MatClock (free clock s), _MatSteady
        public Vector4 MatAuth, MatBreath; public float MatClock, MatSteady;
        public void From(EtfMat1975 m)
        {
            Shape = m.F("_Shape"); Radius = m.F("_Radius", 40); HalfAng = m.F("_HalfAng", 30); Length = m.F("_Length", 48); HalfW = m.F("_HalfW", 6); RingHalf = m.F("_RingHalf", 3);
            PtStep = m.F("_PtStep", 9.6f); PtN = m.F("_PtN", 4); PtR = m.F("_PtR", 4); Fold = m.F("_Fold", 1); SqY = m.F("_SqY", 1); Spokes = m.F("_Spokes"); SpokeStep = m.F("_SpokeStep", 14);
            SpokeK = m.F("_SpokeK", 0.18f); SpokeGlow = m.F("_SpokeGlow", 0.1f); SpokeIn = m.F("_SpokeIn", 0.4f); Inner = m.F("_Inner", 6); CommitS = m.F("_CommitS", 0.2f); SnapS = m.F("_SnapS", 0.034f);
            OutS = m.F("_OutS", 0.1f); Wash = m.F("_Wash", 0.1f); WashArmed = m.F("_WashArmed", 0.06f); EdgeK = m.F("_EdgeK", 0.22f); OutLine = m.F("_OutLine", 0.4f); K = m.F("_K", 1f);
            RimPre = m.F("_RimPre", 0.22f); RimC = m.F("_RimC", 0.6f); Front = m.F("_Front", 0.12f); FillC = m.F("_FillC", 0.08f); GlowGain = m.F("_GlowGain", 0.7f); GlowCap = m.F("_GlowCap", 0.38f);
            Fade = m.F("_Fade"); Seed = m.F("_Seed"); Shade = m.C("_Shade"); Rim = m.C("_Rim");
            MatDark = m.F("_MatDark"); MatLift = m.F("_MatLift"); MatGlowPre = m.F("_MatGlowPre"); MatGlowC = m.F("_MatGlowC"); MatRim = m.F("_MatRim", 1f); MatSize = m.V("_MatSize"); MatPulse = m.V("_MatPulse");
            MatGlow = m.c.ContainsKey("_MatGlow") ? m.C("_MatGlow") : Color.black; Mat = m.mat; MW = m.mw; MH = m.mh;
            MatAuth = m.V("_MatAuth"); MatBreath = m.V("_MatBreath"); MatClock = 0f; MatSteady = m.F("_MatSteady"); // t2002
        }
    }

    public enum EtfSlot1975 { ImpCharge, Lunge, Grab, SpitCharge, BruteLane, BruteCleave, BruteArc, BruteSlam, GunCharge, GunCone, EmberCharge, EmberRing, LaserBack, Glint, Sigil, Arms, WDisc, WSlash, N }

    public static class EnemyTellFX1975
    {
        public const string Dir = "fx_enemy_tells"; // under Resources/HellordArt
        public static Func<TextAsset> LoadJson = () => Resources.Load<TextAsset>("HellordArt/" + Dir + "/etf_materials_1975");
        public static Func<string, Texture2D> LoadTex = n => Resources.Load<Texture2D>("HellordArt/" + Dir + "/" + n);
        public static Func<string, Shader> LoadShader = n => { var s = Resources.Load<Shader>("HellordShaders/" + n); if (s == null) s = Shader.Find("Hellord/EnemyTell/" + (n.EndsWith("Ground") ? "Ground" : "Sprite")); return s; };
        static Dictionary<string, EtfMat1975> _m; static readonly string[] _slot = new string[(int)EtfSlot1975.N]; static readonly float[] _floorK = { 1.1f, 1.3f, 1.15f, 1f };
        static readonly Dictionary<string, string> _bulletMat = new Dictionary<string, string>();
        public static bool LegacyShrink; // test hook only (before / after stills): reproduces the first t1975 build that scaled the arrow / shard to 0.69
        public static readonly List<string> Log = new List<string>();
        public static readonly List<EtfFloorMat2002> FloorMats2002 = new List<EtfFloorMat2002>(); // t2002 per-floor patch overrides (etf_materials_1975.json floorMat)
        public static void Reset() { _m = null; Log.Clear(); _bake.Clear(); }
        // default slot -> material (HFX v1); etf_materials_1975.json "slots" overrides (HFX v2 lunge lane / grab circle)
        static readonly string[] SlotDefault = { "ETF_ImpCharge", "ETG_LungeLane", "ETG_GrabReach", "ETF_SpitCharge", "ETG_BruteLane", "ETG_BruteCleave", "ETG_BruteArc", "ETF_BruteSlam",
            "ETF_GunnerCharge", "ETG_GunnerCone", "ETF_EmberCharge", "ETG_EmberRing", "ETG_LaserBack", "ETF_ArcherGlint", "ETF_WraithSigil", "ETG_WraithArms", "ETG_WraithDisc", "ETG_WraithSlash" };
        public static int Count { get { if (_m == null) Load(); return _m.Count; } }
        public static EtfMat1975 Get(string name)
        {
            if (_m == null) Load(); if (name == null) return null;
            if (HellordTuning.I != null && !HellordTuning.I.tellMatV3_2002 && _m.TryGetValue(name + "@1975", out var v1)) return v1; // t2002 switch off: the t1975 v1 values of the materials the ground audit changed
            return _m.TryGetValue(name, out var m) ? m : null;
        }
        public static EtfMat1975 Slot(EtfSlot1975 s)
        {
            if (_m == null) Load();
            if (HellordTuning.I != null && HellordTuning.I.tellFxV2LungeGrab1975) // t1975 one switch: HFX v2 textured lunge / grab (pending VH); off = the slots in the json (v1)
            {
                if (s == EtfSlot1975.Lunge) { var v = Get("ETG_LungeGouge"); if (v != null) return v; }
                if (s == EtfSlot1975.Grab) { var v = Get("ETG_GrabGrave"); if (v != null) return v; }
            }
            return Get(_slot[(int)s]);
        }
        public static string SlotName(EtfSlot1975 s) { if (_m == null) Load(); return _slot[(int)s]; }
        public static float FloorK(int theme) => _floorK[Mathf.Clamp(theme, 0, 3)];
        public static string BulletMat(string src) { if (_m == null) Load(); if (src == null) return null; if (HellordTuning.I != null && HellordTuning.I.thrownBulletArt2002 && _bulletMat.TryGetValue("t2002/" + src, out var n2) && _m.ContainsKey(n2)) return n2; /* t2002 HFX thrown bullet art */ if (_bulletMat.TryGetValue(src, out var n)) return n; var a = HellordGame.BulletAlias1998(src); return a != null && _bulletMat.TryGetValue(a, out n) ? n : null; } // t1998 aliases for the new bullets
        internal static Color Hex(string h) { if (string.IsNullOrEmpty(h)) return Color.white; h = h.TrimStart('#'); int v = Convert.ToInt32(h, 16); return new Color(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f, 1f); }
        static void Load()
        {
            _m = new Dictionary<string, EtfMat1975>(); for (int i = 0; i < _slot.Length; i++) _slot[i] = SlotDefault[i]; _bulletMat.Clear();
            TextAsset ta = null; try { ta = LoadJson(); } catch (Exception ex) { Log.Add("json load failed: " + ex.Message); }
            if (ta == null) { Log.Add("no Resources/HellordArt/" + Dir + "/etf_materials_1975.json (tell FX off)"); Flush(); return; }
            EtfFile1975 d = null; try { d = JsonUtility.FromJson<EtfFile1975>(ta.text); } catch (Exception ex) { Log.Add("bad json " + ex.Message); }
            if (d?.mats == null) { Flush(); return; }
            foreach (var j in d.mats)
            {
                var m = new EtfMat1975 { name = j.name, tex = j.tex, art = j.art, mattex = j.mattex, ground = j.kind == "ground", patch = j.kind == "patch" };
                if (j.f != null) foreach (var x in j.f) if (x.v != null && x.v.Length > 0) m.f[x.k] = new Vector4(x.v[0], x.v.Length > 1 ? x.v[1] : 0, x.v.Length > 2 ? x.v[2] : 0, x.v.Length > 3 ? x.v[3] : 0);
                if (j.c != null) foreach (var x in j.c) m.c[x.k] = Hex(x.v);
                if (!m.ground && !m.patch)
                {
                    m.ramp = new Color[8]; for (int i = 0; i < 8; i++) m.ramp[i] = m.C("_C" + i);
                    Texture2D t = null; try { t = LoadTex(m.tex); } catch (Exception) { }
                    if (t == null) { Log.Add(m.name + ": atlas '" + m.tex + "' missing"); continue; }
                    m.atlasTex = t; m.aw = t.width; m.ah = t.height; m.atlas = V37Recolor.Pixels(t, out _, out _);
                }
                else if (!string.IsNullOrEmpty(m.mattex))
                {
                    Texture2D t = null; try { t = LoadTex(m.mattex); } catch (Exception) { }
                    if (t == null) Log.Add(m.name + ": material texture '" + m.mattex + "' missing (drawn without it)");
                    else { m.matTex = t; m.mw = t.width; m.mh = t.height; m.mat = V37Recolor.Pixels(t, out _, out _); }
                }
                _m[m.name] = m;
            }
            if (d.slots != null) foreach (var s in d.slots) { if (Enum.TryParse<EtfSlot1975>(s.k, out var e) && e != EtfSlot1975.N) _slot[(int)e] = s.v; }
            if (d.floorK != null) foreach (var x in d.floorK) { int i = x.k == "oxpit" ? 0 : x.k == "frozen" ? 1 : x.k == "burning" ? 2 : x.k == "mortar" ? 3 : -1; if (i >= 0 && x.v != null && x.v.Length > 0) _floorK[i] = x.v[0]; }
            if (d.bullets != null) foreach (var b in d.bullets) _bulletMat[b.k] = b.v;
            FloorMats2002.Clear(); // t2002 per-floor patch floats (rice on Frozen / Burning)
            if (d.floorMat != null) foreach (var fm in d.floorMat)
            {
                if (fm == null || string.IsNullOrEmpty(fm.mat)) continue; var o = new EtfFloorMat2002 { mat = fm.mat, floor = fm.floor, mattex = fm.mattex, f = fm.f, c = fm.c };
                if (!string.IsNullOrEmpty(fm.mattex)) { Texture2D t = null; try { t = LoadTex(fm.mattex); } catch (Exception) { } if (t == null) Log.Add(fm.mat + " @" + fm.floor + ": texture '" + fm.mattex + "' missing"); else { o.texPx = V37Recolor.Pixels(t, out o.tw, out o.th); o.tex = t; } }
                FloorMats2002.Add(o);
            }
            for (int i = 0; i < _slot.Length; i++) if (!_m.ContainsKey(_slot[i])) Log.Add("slot " + (EtfSlot1975)i + " -> '" + _slot[i] + "' has no material (that tell FX is skipped)");
            Log.Add(_m.Count + " tell FX materials, slots Lunge=" + _slot[(int)EtfSlot1975.Lunge] + " Grab=" + _slot[(int)EtfSlot1975.Grab] + ", " + _bulletMat.Count + " bullet styles");
            Flush();
        }
        static void Flush() { foreach (var s in Log) Debug.Log("[t1975] " + s); }

        // ---------------- CPU port of EnemyTellFX_Ground.hlsl / EnemyTellFX_Sprite.hlsl ----------------
        internal static float Mod(float a, float b) => a - b * Mathf.Floor(a / b);
        internal static float Sat(float x) => x < 0f ? 0f : x > 1f ? 1f : x;
        internal static float Step(float e, float x) => x >= e ? 1f : 0f;
        internal static float Eq(float a, float b) => Mathf.Abs(a - b) < 0.5f ? 1f : 0f;
        internal static float Hash(float x, float y) { float s = Mathf.Sin(x * 12.9898f + y * 78.233f) * 43758.5453f; float h = s - Mathf.Floor(s); return h < 0f ? 0f : h; } // t2010: clamp at 0 (see HellordRollFxPort2009.Hash; also used by the t2002 ground / patch ports)

        /// <summary>Pixel bounds (relative to the origin pixel, x right / y up) the ground area can touch.</summary>
        public static void GroundBounds(EtfGP1975 P, float ang, out int x0, out int y0, out int x1, out int y1)
        {
            float ext; float sq = Mathf.Max(P.SqY, 0.1f);
            int sh = Mathf.RoundToInt(P.Shape);
            if (sh == 1 && P.Fold <= 1.5f)
            {
                float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang); float mnx = 1e9f, mny = 1e9f, mxx = -1e9f, mxy = -1e9f;
                for (int c = 0; c < 4; c++) // t2011: was two float[] per call (GC every frame per tell); same 4 corners in the same order
                { float lx = (c & 2) == 0 ? -4f : P.Length + 4f, ly = (c & 1) == 0 ? -P.HalfW - 4f : P.HalfW + 4f; float wx = lx * ca - ly * sa, wy = (lx * sa + ly * ca) * sq; mnx = Mathf.Min(mnx, wx); mxx = Mathf.Max(mxx, wx); mny = Mathf.Min(mny, wy); mxy = Mathf.Max(mxy, wy); }
                x0 = Mathf.FloorToInt(mnx) - 1; x1 = Mathf.CeilToInt(mxx) + 1; y0 = Mathf.FloorToInt(mny) - 1; y1 = Mathf.CeilToInt(mxy) + 1; return;
            }
            ext = sh == 0 ? P.Radius + 4f : sh == 1 ? P.Length + P.HalfW + 4f : sh == 2 ? P.PtStep * P.PtN + P.PtR + 4f : P.Radius + P.RingHalf + 4f;
            ext = Mathf.Max(ext, P.Inner + 6f);
            x0 = -Mathf.CeilToInt(ext) - 1; x1 = Mathf.CeilToInt(ext) + 1; y0 = -Mathf.CeilToInt(ext * sq) - 1; y1 = Mathf.CeilToInt(ext * sq) + 1;
        }

        /// <summary>t2011: conservative column range [lo, hi) of row qy where a Fold-1 line pixel can pass the per-pixel early-out (sdL0 &lt;= 3.55 + 1e-4 r): lx0 in [-M, Len + M],
        /// |ly0| &lt;= HalfW + M with M = 3.55 + 1e-4 rMax + 0.1, padded by 2 px. Pixels outside are skipped by that test anyway, so the output is unchanged.</summary>
        internal static void LineSpan2011(float qy, float ca, float sa, float len, float halfW, float rMax, int x0, int x1, out int lo, out int hi)
        {
            float M = 3.55f + 1e-4f * rMax + 0.1f, a = -1e9f, b = 1e9f;
            void Lim(float k, float c, float mn, float mx, ref float A, ref float B)
            {   // k * qx + c in [mn, mx]
                if (Mathf.Abs(k) < 1e-6f) { if (c < mn || c > mx) { A = 1e9f; B = -1e9f; } return; }
                float u = (mn - c) / k, v = (mx - c) / k; if (u > v) { float w = u; u = v; v = w; } A = Mathf.Max(A, u); B = Mathf.Min(B, v);
            }
            Lim(ca, qy * sa, -M, len + M, ref a, ref b); Lim(-sa, qy * ca, -halfW - M, halfW + M, ref a, ref b);
            if (a > b) { lo = hi = 0; return; }
            int k0 = Mathf.FloorToInt(a - 0.5f) - 2, k1 = Mathf.CeilToInt(b - 0.5f) + 3; // qx = kx + 0.5
            lo = Mathf.Clamp(k0 - x0, 0, x1 - x0); hi = Mathf.Clamp(k1 - x0, 0, x1 - x0);
        }
        /// <summary>ETG_Frag for every pixel of [x0,x1) x [y0,y1) around origin pixel (ox, oy). wash = layer 0 (alpha = wash amount, colour _Shade), rim = layer 1 (additive colour, a 255 where covered).</summary>
        public static void RasterGround(EtfGP1975 P, float t, float Lraw, float ang, int ox, int oy, int x0, int y0, int x1, int y1, Color32[] wash, Color32[] rim)
        {
            int W = x1 - x0; float L = Mathf.Max(Lraw, 0.001f); float sqy = Mathf.Max(P.SqY, 0.1f);
            float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang), F = Mathf.Max(1f, P.Fold), sec = 6.2831853f / F, h = P.HalfAng * Mathf.Deg2Rad;
            float e0 = Eq(P.Shape, 0), e1 = Eq(P.Shape, 1), e2 = Eq(P.Shape, 2), e3 = Eq(P.Shape, 3);
            bool cE0 = e0 == 1f && e1 == 0f && e2 == 0f && e3 == 0f, cE3 = e3 == 1f && e0 == 0f && e1 == 0f && e2 == 0f, cE1 = e1 == 1f && e0 == 0f && e2 == 0f && e3 == 0f && F <= 1f; // t2011 early-out cases (see the loop)
            float pr = Sat(t / L), ps = Mathf.Min(1f, Mathf.Floor(pr * 4f) / 4f + 0.25f);
            float inC = Step(L - P.CommitS, t) * Step(t, L), snap = Step(L - P.SnapS, t) * Step(t, L), post = Step(L, t);
            float pf = 1f - Mathf.Floor(Sat((t - L) / Mathf.Max(P.OutS, 0.001f)) * 2f) * 0.5f;
            float vis = Step(0f, t) * Step(t, L + P.OutS);
            float lvl = Mathf.Lerp(Mathf.Lerp(ps, 1f, inC), pf, post);
            float stp = P.SpokeStep * Mathf.Deg2Rad, ns = Mathf.Max(P.Spokes, 1f);
            float dashT = Mathf.Floor(t * 8f); bool full = P.HalfAng >= 179f;
            float brK = Mathf.Lerp(1f - P.MatBreath.y * (0.5f + 0.5f * Mathf.Cos(6.2831853f * Mathf.Floor((t + P.MatClock) * 8f) * 0.125f / Mathf.Max(P.MatBreath.x, 0.1f))), 1f, Mathf.Max(inC, post)); // t2002 v3 breath (y 0 = 1)
            float rimSnap = 0.5f * snap; Color rc = new Color(Mathf.Lerp(P.Rim.r, 1f, rimSnap), Mathf.Lerp(P.Rim.g, 1f, rimSnap), Mathf.Lerp(P.Rim.b, 1f, rimSnap));
            byte sr = (byte)(P.Shade.r * 255f + 0.5f), sg = (byte)(P.Shade.g * 255f + 0.5f), sb = (byte)(P.Shade.b * 255f + 0.5f);
            float rMax2011 = Mathf.Sqrt(Mathf.Max(x0 * x0, x1 * x1) + Mathf.Max(y0 * y0, y1 * y1) / (sqy * sqy)) + 2f;
            for (int iy = 0, ky = y0; ky < y1; iy++, ky++)
            {
                int sLo = 0, sHi = W; if (cE1) LineSpan2011((ky + 0.5f) / sqy, ca, sa, P.Length, P.HalfW, rMax2011, x0, x1, out sLo, out sHi); // t2011 row span (lines)
                for (int ix = 0, kx = x0; kx < x1; ix++, kx++)
                {
                    int o = iy * W + ix; wash[o] = default; rim[o] = default;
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
                    float ang0 = Mathf.Atan2(ly0, lx0), a2 = Mod(ang0 + sec * 0.5f, sec) - sec * 0.5f;
                    float lx = r * Mathf.Cos(a2), ly = r * Mathf.Sin(a2), aa = Mathf.Abs(a2);
                    float sdW = Mathf.Max(r - P.Radius, full ? -10000f : r * Mathf.Sin(Mathf.Clamp(aa - h, -1.5708f, 1.5708f)));
                    float sdL = Mathf.Max(Mathf.Max(-lx, lx - P.Length), Mathf.Abs(ly) - P.HalfW);
                    float k = Mathf.Clamp(Mathf.Floor(lx / Mathf.Max(P.PtStep, 1f) + 0.5f), 1f, Mathf.Max(P.PtN, 1f));
                    float dpx = lx - k * P.PtStep; float sdP = Mathf.Sqrt(dpx * dpx + ly * ly) - P.PtR;
                    float sdR = Mathf.Abs(r - P.Radius) - P.RingHalf;
                    float sd = e0 * sdW + e1 * sdL + e2 * sdP + e3 * sdR;
                    if (sd > 3.5f) continue; // nothing outside the 3 px outline (wash and rim are both 0 there)
                    float u = e0 * (r / Mathf.Max(P.Radius, 1f)) + e1 * (lx / Mathf.Max(P.Length, 1f)) + e2 * (k / Mathf.Max(P.PtN, 1f)) + e3 * Mod((ang0 + 3.14159265f) / 6.2831853f - P.Seed, 1f);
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
                    // v2 material: reveal by A vs the tell progress at 10 fps, darken toward _Shade (R), lift in the floor's hue (G), glow mask (B)
                    float mDark = 0f, mLift = 0f, mB = 0f, mBraw = 0f;
                    if (P.Mat != null && ins > 0f)
                    {
                        // t2002 v3 _MatAuth: re-sample the texture to the LIVE size in whole texels (scale = authored / live; 0 = 1:1)
                        float liveL = e1 * P.Length + (1f - e1) * P.Radius, scX = P.MatAuth.x >= 0.5f ? P.MatAuth.x / Mathf.Max(liveL, 1f) : 1f, scY = (P.MatAuth.y >= 0.5f && e1 > 0.5f) ? P.MatAuth.y / Mathf.Max(P.HalfW, 1f) : scX;
                        int mtx = (int)Mathf.Floor(P.MatSize.z + lx0 * scX), mty = (int)Mathf.Floor(P.MatSize.w - ly0 * scY);
                        if (mtx >= 0 && mtx < P.MW && mtx < P.MatSize.x && mty >= 0 && mty < P.MH && mty < P.MatSize.y)
                        {
                            var mc = P.Mat[(P.MH - 1 - mty) * P.MW + mtx]; float ma = mc.a / 255f, prq = Mathf.Floor(pr * 10f + 0.0001f) * 0.1f + post;
                            float mLvl = Step(0.002f, ma) * Step(ma, prq + 0.05f) * cut * vis * Mathf.Lerp(1f, pf, post);
                            mDark = Sat(mc.r / 255f * P.MatDark * P.K * mLvl); mLift = mc.g / 255f * P.MatLift * mLvl * brK; mB = mc.b / 255f * mLvl; mBraw = mc.b / 255f;
                        }
                    }
                    // wash: the shader multiplies the floor by lerp(1, _Shade, wsh) then by lerp(.., _Shade, mDark); alpha toward _Shade gives the same darkening (_Shade ~ black)
                    float dk = 1f - (1f - wsh) * (1f - mDark);
                    if (dk > 0.0005f) wash[o] = new Color32(sr, sg, sb, (byte)Mathf.Clamp(Mathf.RoundToInt(dk * 255f), 1, 255));
                    float rl = ins * (1f - Step(1f, e));
                    float dash = Step(Mod(wx + wy + dashT, 6f), 2.5f);
                    float fd = e0 * Mathf.Abs(r - pr * P.Radius) + e1 * Mathf.Abs(lx - pr * P.Length) + (e2 + e3) * 99f;
                    float front = Step(fd, 0.75f) * ins * (1f - inC) * (1f - post) * P.Front;
                    float rimPre = P.RimPre * ps * Mathf.Lerp(dash, 1f, e2 * armed);
                    float rimI = rl * Mathf.Lerp(Mathf.Lerp(rimPre, P.RimC, inC), P.RimC * pf, post) + front + P.FillC * band * Mathf.Max(inC, post * pf) + P.SpokeGlow * spoke * ins * lvl;
                    float pulse = Step(Mod(u * P.MatPulse.x - (t + P.MatClock) * P.MatPulse.y, 1f), P.MatPulse.z); // t2002 _MatClock
                    float pulseB = Mathf.Lerp(pulse, 1f, P.MatSteady * Step(0.95f, mBraw)); // t2002 v3e _MatSteady
                    float mG = mB * Mathf.Lerp(Mathf.Lerp(P.MatGlowPre * ps * pulseB * brK, P.MatGlowC, inC), P.MatGlowC, post);
                    float gm = P.GlowGain * P.K * cut * vis;
                    // lift (floor x (1 + G x lift)) has no exact alpha / additive form: added as floor colour x lift on the additive layer (CPU approximation)
                    float gr = Mathf.Min((rc.r * rimI + P.MatGlow.r * mG) * gm, P.GlowCap) + P.FloorLift.r * mLift, gg = Mathf.Min((rc.g * rimI + P.MatGlow.g * mG) * gm, P.GlowCap) + P.FloorLift.g * mLift, gb = Mathf.Min((rc.b * rimI + P.MatGlow.b * mG) * gm, P.GlowCap) + P.FloorLift.b * mLift;
                    if (gr + gg + gb <= 0f) continue;
                    if (P.Fade > 0f && Hash(wx * 0.37f + 3.1f, wy * 0.37f + 1.7f) < P.Fade) continue;
                    if (gr + gg + gb > 0.0005f) rim[o] = new Color32((byte)(Mathf.Min(gr, 1f) * 255f + 0.5f), (byte)(Mathf.Min(gg, 1f) * 255f + 0.5f), (byte)(Mathf.Min(gb, 1f) * 255f + 0.5f), 255);
                }
            }
        }

        /// <summary>ETF_Frag over one atlas cell (cw x ch, rows top-first like the atlas). baseOut = layer 0 (alpha clip 0.5), glowOut = layer 1 (additive).</summary>
        public static void RasterSprite(EtfMat1975 m, float t, float Lraw, float ang, int ox, int oy, Color32[] baseOut, Color32[] glowOut, out int cw, out int ch)
        {
            Vector4 A = m.V("_Atlas"), Pv = m.V("_Pivot"), G = m.V("_SeqG"), C = m.V("_SeqC"), R = m.V("_SeqR");
            cw = (int)A.z; ch = (int)A.w; float cols = Mathf.Max(1f, m.F("_Cols", 1));
            float L = Mathf.Max(Lraw, 0f), cS = Mathf.Min(C.w, L), pastL = Step(L, t), hasC = Step(0.5f, C.y);
            float inC = Step(L - cS, t) * (1f - pastL) * hasC, pg = Sat(t / Mathf.Max(L - cS, 0.001f));
            float gT = Mathf.Max(1f, G.w), tier = Mathf.Min(gT - 1f, Mathf.Floor(pg * gT));
            float cellG = G.x + tier * Mathf.Max(1f, G.y) + Mod(Mathf.Floor(t * G.z), Mathf.Max(1f, G.y));
            float cellC = C.x + Mod(Mathf.Floor(Mathf.Max(t - (L - cS), 0f) * C.z), Mathf.Max(1f, C.y));
            float fr = Mathf.Floor(Mathf.Max(t - L, 0f) * R.z), loopR = Step(1.5f, R.w);
            float frL = Mathf.Lerp(Mathf.Min(fr, Mathf.Max(R.y - 1f, 0f)), Mod(fr, Mathf.Max(1f, R.y)), loopR);
            float aliveR = Mathf.Max(loopR, Step(fr, R.y - 0.5f)) * Step(0.5f, R.y);
            float cell = Mathf.Lerp(Mathf.Lerp(cellG, cellC, inC), R.x + frL, pastL);
            float vis = Step(0f, t) * Mathf.Lerp(1f, aliveR, pastL);
            float nd = Mathf.Max(1f, m.F("_Dirs", 1)); float dIdx = Mod(Mathf.Floor(ang / (6.2831853f / nd) + 0.5f), nd) * Step(1.5f, nd);
            cell += dIdx * m.F("_DirStride");
            int col = (int)Mod(cell, cols), row = (int)Mathf.Floor(cell / cols);
            float hp = Mathf.Lerp(Mathf.Floor(pg * m.F("_HeatSteps", 4)) / Mathf.Max(m.F("_HeatSteps", 4), 1f), 1f, Mathf.Max(inC, pastL));
            float heat = m.F("_Heat"), heatC = m.F("_HeatC"), flick = m.F("_Flick"), flickF = Mathf.Floor(t * m.F("_FlickFps", 12)) * 17f, spawn = m.F("_Spawn"), fade = m.F("_Fade");
            float gk = Mathf.Lerp(m.F("_GlowPre", 0.45f), 1f, Mathf.Max(inC, pastL)) * m.F("_GlowGain", 0.7f), cap = m.F("_GlowCap", 0.38f);
            bool lin = m.name != null && m.name.StartsWith("TF_"); // t2002 HFX thrown sprites: glow twin in linear light like the shader (ramp colour linearised, capped, stored sRGB)
            int px0 = (int)Pv.x, py0 = (int)Pv.y;
            for (int ty = 0; ty < ch; ty++)
                for (int tx = 0; tx < cw; tx++)
                {
                    int o = (ch - 1 - ty) * cw + tx; baseOut[o] = default; glowOut[o] = default;
                    if (vis <= 0f || m.atlas == null) continue;
                    int ax = col * cw + tx, ayTop = row * ch + ty; if (ax < 0 || ax >= m.aw || ayTop < 0 || ayTop >= m.ah) continue;
                    var s = m.atlas[(m.ah - 1 - ayTop) * m.aw + ax]; if (s.a < 128) continue; // alpha clip 0.5 (atlas A is 0 / 255)
                    float sr = s.r / 255f, sgc = s.g / 255f, sbc = s.b / 255f; float ridx = Mathf.Floor(sr * 7f + 0.5f);
                    if (t <= spawn && ridx == 0f) continue;
                    float wx = ox + (tx - px0) + 0.5f, wy = oy + (py0 - 1 - ty) + 0.5f;
                    if (fade > 0f && Hash(wx * 0.37f + 3.1f, wy * 0.37f + 1.7f) < fade) continue;
                    float idx = ridx + Mathf.Floor(sbc * heat * hp + 0.5f) + Mathf.Floor(sbc * heatC * inC + 0.5f);
                    float fl = (flick > 0f && sgc >= 0.01f && Hash(wx + flickF, wy + 3f) <= flick) ? 1f : 0f;
                    int ii = (int)Mathf.Clamp(idx - fl, 0f, 7f); var c = m.ramp[ii];
                    baseOut[o] = new Color32((byte)(c.r * 255f + 0.5f), (byte)(c.g * 255f + 0.5f), (byte)(c.b * 255f + 0.5f), 255);
                    if (sgc >= 0.01f) { float k = gk * sgc; if (lin) glowOut[o] = new Color32(Fx2002.Enc(Mathf.Min(Fx2002.Lin(c.r) * k, cap)), Fx2002.Enc(Mathf.Min(Fx2002.Lin(c.g) * k, cap)), Fx2002.Enc(Mathf.Min(Fx2002.Lin(c.b) * k, cap)), 255); else glowOut[o] = new Color32((byte)(Mathf.Min(c.r * k, cap) * 255f + 0.5f), (byte)(Mathf.Min(c.g * k, cap) * 255f + 0.5f), (byte)(Mathf.Min(c.b * k, cap) * 255f + 0.5f), 255); }
                }
        }

        // ---------------- bullets: baked once per material x direction x frame ----------------
        public class Baked { public Sprite[] baseS, glowS; public int dirs, frames; public float fps, rDesign; public Sprite[] spawnS; public int design; public bool elongated; }
        static readonly Dictionary<string, Baked> _bake = new Dictionary<string, Baked>();
        /// <summary>Baked bullet sprites. sc > 1 = the 'readable' look (t1975): whole-pixel upscale by sc, 1 px dark outline, bright core, soft additive halo. Cached per material x scale.</summary>
        public static Baked Bullet(string mat, int sc = 1)
        {
            if (mat == null) return null; string key = sc > 1 ? mat + "@" + sc : mat; if (_bake.TryGetValue(key, out var b)) return b;
            var m = Get(mat); if (m == null || m.atlas == null) { _bake[mat] = null; return null; }
            Vector4 A = m.V("_Atlas"), R = m.V("_SeqR"), Pv = m.V("_Pivot"); int cw = (int)A.z, ch = (int)A.w; int nd = Mathf.Max(1, Mathf.RoundToInt(m.F("_Dirs", 1))); int nf = Mathf.Max(1, Mathf.RoundToInt(R.y));
            b = new Baked { dirs = nd, frames = nf, fps = Mathf.Max(1f, R.z), baseS = new Sprite[nd * nf], glowS = new Sprite[nd * nf], spawnS = new Sprite[nd] };
            int n = 0; string tex = m.art ?? ""; for (int i = tex.Length - 1; i >= 0 && char.IsDigit(tex[i]); i--) n = (tex[i] - '0') * (int)Mathf.Pow(10, tex.Length - 1 - i) + n;
            // t1975 fix: the digit in the art name is the sprite's longest side. For round bullets that equals 2.6 x r x 16 (the old disc), but for the arrow / shard (12 px LONG, 0.2 r)
            // reading it as a diameter shrank them to 0.69 x (8 px). Elongated art is drawn 1:1.
            b.design = n; b.elongated = !LegacyShrink && (tex.StartsWith("bullet_arrow") || tex.StartsWith("bullet_shard"));
            b.rDesign = n > 0 && !b.elongated ? n / (2.6f * 16f) : 0f;
            int sw = cw * Mathf.Max(1, sc), sh = ch * Mathf.Max(1, sc);
            var bo = new Color32[cw * ch]; var go = new Color32[cw * ch]; var piv = new Vector2(Pv.x / cw, (ch - Pv.y) / ch);
            for (int d = 0; d < nd; d++)
                for (int f = 0; f <= nf; f++)
                {
                    float ang = d * 6.2831853f / nd; float t = f < nf ? (f + 0.5f) / b.fps : 0.001f; // f == nf: the spawn look (dark ring hidden for _Spawn s)
                    RasterSprite(m, t, 0f, ang, 0, 0, bo, go, out _, out _);
                    Sprite Mk(Color32[] px, string tag) { var tx = new Texture2D(sw, sh, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; tx.SetPixels32(px); tx.Apply(false, true); var s = Sprite.Create(tx, new Rect(0, 0, sw, sh), piv, HArt.PPU, 0, SpriteMeshType.FullRect); s.name = key + tag + d + "_" + f; return s; }
                    Color32[] ob = bo, og = go; if (sc > 1) Readable(bo, go, cw, ch, sc, out ob, out og);
                    if (f < nf) { b.baseS[d * nf + f] = Mk(ob, "_b"); bool any = false; foreach (var c in og) if (c.a > 0) { any = true; break; } b.glowS[d * nf + f] = any ? Mk(og, "_g") : null; }
                    else b.spawnS[d] = Mk(ob, "_s");
                }
            _bake[key] = b; return b;
        }
        static readonly Color32 OutlineCol = new Color32(0x18, 0x14, 0x25, 255); // the palette's darkest (181425), same as the art's own outline
        /// <summary>t1975 'readable' enemy bullet: nearest-neighbour upscale by sc (whole pixels, stays crisp), the art's own outline thinned back to 1 px (outer ring only), a 1 px dark outline added where the art has none,
        /// a bright core (deepest pixels pushed to white) and a soft additive halo in the glow layer. All in output pixels = world pixels, so it stays 1 px at any window size.</summary>
        static void Readable(Color32[] bo, Color32[] go, int cw, int ch, int sc, out Color32[] ob, out Color32[] og)
        {
            int W = cw * sc, H = ch * sc; ob = new Color32[W * H]; og = new Color32[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { ob[y * W + x] = bo[(y / sc) * cw + x / sc]; og[y * W + x] = go[(y / sc) * cw + x / sc]; }
            bool Op(Color32[] a, int x, int y) => x >= 0 && y >= 0 && x < W && y < H && a[y * W + x].a > 0;
            // depth = chebyshev distance to the outside (1 = edge pixel)
            var dep = new int[W * H]; int maxD = 0;
            // depth by peeling: layer 1 = opaque pixels touching transparent / the sprite border, layer k+1 = unassigned opaque pixels touching layer k
            const int INF = 9999; for (int i = 0; i < W * H; i++) dep[i] = ob[i].a == 0 ? 0 : INF;
            for (int layer = 1; layer < 60; layer++)
            {
                var mark = new List<int>();
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    int i = y * W + x; if (dep[i] != INF) continue; bool hit = false;
                    for (int dy = -1; dy <= 1 && !hit; dy++) for (int dx = -1; dx <= 1; dx++) { int xx = x + dx, yy = y + dy; int v = (xx < 0 || yy < 0 || xx >= W || yy >= H) ? 0 : dep[yy * W + xx]; if (v == 0 && layer == 1) { hit = true; break; } if (layer > 1 && v == layer - 1) { hit = true; break; } }
                    if (hit) mark.Add(i);
                }
                if (mark.Count == 0) break; foreach (int i in mark) dep[i] = layer; maxD = layer;
            }
            bool Dark(Color32 c) => c.a > 0 && (0.299f * c.r + 0.587f * c.g + 0.114f * c.b) < 70f;
            // 1) thin the art's own dark ring: dark pixels deeper than the outer pixel take the nearest lit neighbour's colour (ring pixels sit at depth 1..sc)
            var src = (Color32[])ob.Clone();
            for (int pass = 0; pass < sc; pass++)
            {
                var cur = (Color32[])ob.Clone(); bool ch2 = false;
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    int i = y * W + x; if (dep[i] <= 1 || !Dark(ob[i])) continue; int bi = -1, bd = 99;
                    for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) { int xx = x + dx, yy = y + dy; if (xx < 0 || yy < 0 || xx >= W || yy >= H) continue; int j = yy * W + xx; if (ob[j].a > 0 && !Dark(ob[j]) && dep[j] > dep[i] - 1 && dep[j] - dep[i] < bd) { bd = dep[j] - dep[i]; bi = j; } }
                    if (bi >= 0) { cur[i] = ob[bi]; ch2 = true; }
                }
                ob = cur; if (!ch2) break;
            }
            // 2) the outer 1 px ring is the outline: dark, opaque. Where the art has no dark ring, add one outside the silhouette.
            var o2 = (Color32[])ob.Clone(); var halo = new float[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { int i = y * W + x; if (ob[i].a == 0 && (Op(ob, x - 1, y) || Op(ob, x + 1, y) || Op(ob, x, y - 1) || Op(ob, x, y + 1))) o2[i] = OutlineCol; }
            // 3) bright core: pixels at >= 55 % of the deepest depth go toward white
            int cd = Mathf.Max(2, Mathf.CeilToInt(maxD * 0.55f));
            for (int i = 0; i < o2.Length; i++) if (dep[i] >= cd && dep[i] < INF && o2[i].a > 0 && !(o2[i].r == OutlineCol.r && o2[i].g == OutlineCol.g && o2[i].b == OutlineCol.b)) { var c = o2[i]; o2[i] = Color32.Lerp(c, new Color32(255, 255, 255, c.a), 0.85f); }
            // 4) soft halo (additive): tint = mean of the lit colours, falls off over ~sc+2 px around the silhouette (outline included)
            float hr = 0, hg = 0, hb = 0, hn = 0; for (int i = 0; i < ob.Length; i++) if (ob[i].a > 0 && !Dark(ob[i])) { hr += ob[i].r; hg += ob[i].g; hb += ob[i].b; hn++; }
            if (hn > 0) { hr /= hn; hg /= hn; hb /= hn; float mx = Mathf.Max(hr, hg, hb, 1f); hr = hr / mx * 255f; hg = hg / mx * 255f; hb = hb / mx * 255f; }
            int R = sc + 2;
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                int i = y * W + x; if (ob[i].a > 0 || o2[i].a > 0) continue; float best = 99f;
                for (int dy = -R; dy <= R; dy++) for (int dx = -R; dx <= R; dx++) { int xx = x + dx, yy = y + dy; if (xx < 0 || yy < 0 || xx >= W || yy >= H) continue; if (ob[yy * W + xx].a > 0) { float d = Mathf.Sqrt(dx * dx + dy * dy); if (d < best) best = d; } }
                if (best <= R) halo[i] = Mathf.Pow(1f - best / (R + 0.5f), 1.6f);
            }
            for (int i = 0; i < og.Length; i++)
            {
                float a = halo[i] * 0.55f; if (a <= 0f) continue;
                var g0 = og[i]; byte ga = (byte)Mathf.Clamp(Mathf.RoundToInt(a * 255f), 0, 255); if (g0.a < ga) og[i] = new Color32((byte)hr, (byte)hg, (byte)hb, ga);
            }
            ob = o2;
        }
    }

    /// <summary>Kit recolours shared by the walk frames (Frames49) and the attack rows, so a row always matches its walk sheet.</summary>
    public static class KitTint1975
    {
        /// <summary>V37Recolor.Map with a mix back toward the source colours (mix 1 = the full ramp map, as V37Recolor).</summary>
        public static Texture2D Map(Texture src, Color32[] ramp, float gain, bool quantize, float mix)
        {
            if (mix >= 0.999f) return V37Recolor.Map(src, ramp, gain, quantize);
            var px = V37Recolor.Pixels(src, out int w, out int h); int n = ramp.Length; var lut = new Color32[256]; // same maths as V37Recolor.Map, then lerp back toward the source
            for (int i = 0; i < 256; i++)
            {
                float t = Mathf.Clamp01(i / 255f * gain) * (n - 1);
                if (quantize) lut[i] = ramp[Mathf.RoundToInt(t)];
                else { int a = Mathf.Min(n - 2, (int)t); lut[i] = Color32.Lerp(ramp[a], ramp[a + 1], t - a); }
            }
            for (int i = 0; i < px.Length; i++)
            {
                var c = px[i]; if (c.a == 0) continue;
                int l = (int)((0.299f * c.r + 0.587f * c.g + 0.114f * c.b) + 0.5f); var m = lut[Mathf.Clamp(l, 0, 255)];
                var o2 = Color32.Lerp(c, new Color32(m.r, m.g, m.b, c.a), mix); o2.a = c.a; px[i] = o2;
            }
            var o = new Texture2D(w, h, TextureFormat.RGBA32, false, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            o.SetPixels32(px); o.Apply(false, true); return o;
        }
        public static Sprite[] Sprites(Sprite[] src, Color32[] ramp, float gain, bool quantize, float mix)
        {
            var outS = new Sprite[src.Length]; var texMap = new Dictionary<Texture, Texture2D>();
            for (int i = 0; i < src.Length; i++)
            {
                var s = src[i]; if (!s) continue;
                if (!texMap.TryGetValue(s.texture, out var nt)) texMap[s.texture] = nt = Map(s.texture, ramp, gain, quantize, mix);
                var ns = Sprite.Create(nt, s.rect, new Vector2(s.pivot.x / s.rect.width, s.pivot.y / s.rect.height), s.pixelsPerUnit, 0, SpriteMeshType.FullRect); ns.name = s.name + "_v37"; outS[i] = ns;
            }
            return outS;
        }
        /// <summary>The same recolour Frames49 gives kit k's walk frames (t1975: the Ice Sniper uses the softer frost tint when iceSniperTint1975 is on).</summary>
        public static Texture2D Kit(int k, Texture src)
        {
            var T = HellordTuning.I; float g = T.spriteRecolorGain;
            switch (k)
            {
                case 1: return V37Recolor.Map(src, V37Recolor.Fire, g, true);
                case 2: return V37Recolor.Map(src, V37Recolor.Frost, g * 1.2f, true);
                case 3: return V37Recolor.Map(src, V37Recolor.Fire, g * 1.5f, false);
                case 4: return V37Recolor.Map(src, V37Recolor.Fire, g * 1.2f, false);
                case 5: return T.iceSniperTint1975 ? Map(src, V37Recolor.Frost, T.iceSniperFrostGain1975, false, T.iceSniperFrostMix1975) : V37Recolor.Map(src, V37Recolor.Frost, g * 1.35f, false);
                case 6: return V37Recolor.Map(src, V37Recolor.Frost, g * 1.35f, false);
                case 7: return V37Recolor.Map(src, V37Recolor.Bone, g, true);
            }
            return null;
        }
    }

    public partial class HellordGame
    {
        static HellordTuning T75 => HellordTuning.I;
        bool Etf1975 => T75.tellFx1975 && EnemyTellFX1975.Count > 0;

        // ---------------- rows for kits (Gunner, Ember, Archer, Ice Sniper, Flame Wraith) ----------------
        /// <summary>Starts a kit's own attack row (enemy / attack keys of the attacks json). Same rules as AtkBegin1971 but for k49 kits.</summary>
        float AtkBeginKey1975(Enemy e, string enemyKey, string attack, Vector2 aim, float fallback)
        {
            e.atk1971 = null;
            if (!Rows1971 || e.variant != 0 || e.boss || e.nest) return fallback;
            var r = EnemyAttacks1971.GetKey(enemyKey, attack); if (r == null) return fallback;
            return AtkStart1975(e, r, aim);
        }
        /// <summary>Shared start: row clock 0, direction locked from the aim, hold (frame strike-1) = max(row hold_s, min tell - wind-up). Returns the tell length.</summary>
        float AtkStart1975(Enemy e, AtkRow1971 r, Vector2 aim)
        {
            e.atk1971 = r; e.atkT1971 = 0f; e.atkNew1971 = true;
            float minHold = r.minTell && r.strike > 0 ? Mathf.Max(0f, GfMinTell1972 - r.StrikeS) : 0f; // t1967 every tell >= minTellS1967 (t1972 preset raises it)
            e.atkHold1971 = r.strike > 0 ? Mathf.Max(r.holdS, minHold) : 0f; // t1975 HA timing notes: hold f(strike-1) so the tell reaches the game's tell
            e.atkDir1971 = EnemyAttacks1971.DirOf(aim.sqrMagnitude > 1e-6f ? aim : (_heroPos - e.pos));
            e.walkRow = e.atkDir1971 * 4; // after the row the walk resumes facing the attack
            AtkTrace1971?.Invoke(e, "begin");
            return r.StrikeS + e.atkHold1971;
        }
        /// <summary>The live tell length: the art row's wind-up (+ hold) while a row plays, else the code tell.</summary>
        float AtkL1975(Enemy e, float fallback) => e.atk1971 != null ? e.atk1971.StrikeS + e.atkHold1971 : fallback;
        /// <summary>Frame of the attack row on screen now (for FX anchors).</summary>
        int AtkFrame1975(Enemy e) { var r = e.atk1971; if (r == null) return -1; return Mathf.Clamp(Mathf.FloorToInt(AtkShowT1971(e, r) * r.fps + 1e-3f), 0, r.frames - 1); }
        /// <summary>World point of the row's hand / mouth / bow on the current frame (strike_px_frames), or the fallback px offset from the feet.</summary>
        Vector2 AtkAnchor1975(Enemy e, Vector2 fallbackPx)
        {
            Vector2 basePos = e.tr != null ? (Vector2)e.tr.position : e.pos; var r = e.atk1971;
            if (r == null) return basePos + new Vector2(fallbackPx.x * (e.sr != null && e.sr.flipX ? -1f : 1f), fallbackPx.y) / HArt.PPU;
            float s = BodyScale2003(e); return basePos + r.StrikeOffsetAt(e.atkDir1971, AtkFrame1975(e)) * s;
        }
        /// <summary>Strike-frame point (sack / hand) as a floor position, for floor FX.</summary>
        Vector2 AtkStrikePt1975(Enemy e, Vector2 fallbackPx)
        {
            Vector2 basePos = e.tr != null ? (Vector2)e.tr.position : e.pos; var r = e.atk1971;
            if (r == null) return basePos + fallbackPx / HArt.PPU;
            return basePos + r.StrikeOffset(e.atkDir1971) * BodyScale2003(e);
        }
        // spiral / ring centres fixed at the strike frame (the row ends long before a 3 s spiral)
        readonly Dictionary<Enemy, Vector2> _mz1975 = new Dictionary<Enemy, Vector2>();
        Vector2 StoreMuzzle1975(Enemy e) { var m = AtkMuzzle1971(e); _mz1975[e] = m; return m; }
        Vector2 Muzzle1975(Enemy e) => _mz1975.TryGetValue(e, out var m) ? m : e.pos;

        // ---------------- tell FX instances (retained per enemy x slot; auto-release after the strike) ----------------
        class EtfInst1975
        {
            public Enemy own; public EtfSlot1975 slot; public EtfMat1975 m; public readonly EtfGP1975 gp = new EtfGP1975();
            public Vector2 origin; public float t, L, ang, endT; public int order; public bool touched, releasing, live;
            public SpriteRenderer a, b; public Texture2D ta, tb; public Color32[] pa, pb; public int tw, th, uw, uh; // t2011: tw x th = grow-only canvas, uw x uh = the part drawn last frame
            public MeshRenderer ga, gb; public MaterialPropertyBlock mpb;
        }
        readonly Dictionary<Enemy, EtfInst1975[]> _etf1975 = new Dictionary<Enemy, EtfInst1975[]>();
        readonly List<EtfInst1975> _etfLive1975 = new List<EtfInst1975>(); readonly Stack<EtfInst1975> _etfPool1975 = new Stack<EtfInst1975>();
        Transform _etfRoot1975; Material _etfAlpha1975, _etfAdd1975; Mesh _etfQuad1975;
        public int EtfDrawn1975, EtfFrames1975; // test counters
        public Action<string> EtfTrace1975; // test hook

        static readonly Color[] EtfFloorCol1975 = { new Color(0.30f, 0.22f, 0.20f), new Color(0.45f, 0.52f, 0.62f), new Color(0.32f, 0.18f, 0.14f), new Color(0.30f, 0.27f, 0.25f) }; // rough floor medians (Ox, Frozen, Burning, Mortar) for the v2 lift approximation
        int EtfFloorTheme1975 => !floorMode ? 0 : Mortar52 ? 3 : Mathf.Clamp(Theme, 0, 2);

        EtfInst1975 EtfTouch1975(Enemy own, EtfSlot1975 slot, Vector2 origin, float t, float L, float ang, int order)
        {
            if (!Etf1975 || own == null) return null;
            var m = EnemyTellFX1975.Slot(slot); if (m == null) return null;
            if (m.ground && slot != EtfSlot1975.LaserBack && !T75.enemyFloorTells1975) return null; // t1975 VH Dec 3: no floor tell FX for normal enemies (the attack animation is the tell); only the sniper aim line (LaserBack under the Archer / Ice Sniper laser) stays
            if (!_etf1975.TryGetValue(own, out var arr)) _etf1975[own] = arr = new EtfInst1975[(int)EtfSlot1975.N];
            var I = arr[(int)slot];
            if (I == null || !I.live) { I = _etfPool1975.Count > 0 ? _etfPool1975.Pop() : new EtfInst1975(); I.own = own; I.slot = slot; I.live = true; I.releasing = false; arr[(int)slot] = I; _etfLive1975.Add(I); EtfTrace1975?.Invoke("start " + slot + " " + m.name + " L=" + L.ToString("0.00")); }
            else if (I.releasing) { I.releasing = false; EtfTrace1975?.Invoke("restart " + slot); }
            I.m = m; I.origin = origin; I.t = t; I.L = L; I.ang = ang; I.order = order; I.touched = true;
            if (m.ground) { I.gp.From(m); I.gp.K = EnemyTellFX1975.FloorK(EtfFloorTheme1975); I.gp.FloorLift = EtfFloorCol1975[EtfFloorTheme1975]; }
            return I;
        }
        void EtfFree1975(EtfInst1975 I)
        {
            I.live = false; if (I.a) I.a.enabled = false; if (I.b) I.b.enabled = false; if (I.ga) I.ga.enabled = false; if (I.gb) I.gb.enabled = false;
            if (I.own != null && _etf1975.TryGetValue(I.own, out var arr) && arr[(int)I.slot] == I) arr[(int)I.slot] = null;
            I.own = null; _etfPool1975.Push(I);
        }
        public void Etf1975Begin() { }
        public void Etf1975Clear()
        {
            for (int i = _etfLive1975.Count - 1; i >= 0; i--) EtfFree1975(_etfLive1975[i]); _etfLive1975.Clear(); _etf1975.Clear(); _mz1975.Clear();
        }
        /// <summary>End of the play frame (Z37End): advance released tells, draw every live tell, restyle the enemy bullets.</summary>
        public void Etf1975End(float dt)
        {
            EtfDrawn1975 = 0;
            for (int i = _etfLive1975.Count - 1; i >= 0; i--)
            {
                var I = _etfLive1975[i];
                if (!I.touched)
                {
                    if (!I.releasing)
                    {
                        // untouched: the strike happened (the tell timer reached its end) -> play the release; otherwise the tell was cancelled
                        if (I.L > 0f && I.t + 2.5f * Mathf.Max(dt, 1f / 120f) >= I.L) { I.releasing = true; I.t = Mathf.Max(I.t + dt, I.L); I.endT = I.L + (I.m.ground ? I.gp.OutS : Rel1975(I.m)); EtfTrace1975?.Invoke("release " + I.slot + " t=" + I.t.ToString("0.000")); }
                        else { EtfTrace1975?.Invoke("cancel " + I.slot + " t=" + I.t.ToString("0.000") + "/" + I.L.ToString("0.000")); _etfLive1975.RemoveAt(i); EtfFree1975(I); continue; }
                    }
                    else I.t += dt;
                    if (I.t > I.endT + 1e-4f) { _etfLive1975.RemoveAt(i); EtfFree1975(I); continue; }
                }
                I.touched = false;
                EtfDraw1975(I); EtfDrawn1975++;
            }
            if (EtfDrawn1975 > 0) EtfFrames1975++;
            EtfBullets1975();
        }
        static float Rel1975(EtfMat1975 m) { var R = m.V("_SeqR"); return R.y > 0.5f && R.z > 0f ? R.y / R.z : 0f; }

        void EtfInitRoot1975()
        {
            if (_etfRoot1975) return; _etfRoot1975 = new GameObject("ETF1975_TellFX").transform;
            var sh = Shader.Find("Sprites/Default"); _etfAlpha1975 = sh != null ? new Material(sh) { name = "etf1975_alpha" } : null;
            var add = Resources.Load<Shader>("HellordShaders/HellordAddGlow1567"); if (add == null) add = Shader.Find("Hellord/AddGlow1567");
            _etfAdd1975 = add != null ? new Material(add) { name = "etf1975_add" } : null; if (_etfAdd1975 == null) Debug.LogWarning("[t1975] Hellord/AddGlow1567 missing: tell FX glow drawn alpha-blended");
        }
        SpriteRenderer EtfSR1975(string n, Material mat)
        {
            var g = new GameObject(n); g.transform.SetParent(_etfRoot1975, false); var s = g.AddComponent<SpriteRenderer>(); if (mat != null) s.sharedMaterial = mat; return s;
        }
        Color32[] _etfScrA1975 = new Color32[0], _etfScrB1975 = new Color32[0];
        static void EtfKill1975(Sprite s) { if (s != null) Destroy(s); }
        /// <summary>t2011: copy a w x h raster (stride w) into a canvas (stride cw) and clear the rest of last frame's uw x uh (canvas outside both stays clear).</summary>
        internal static void EtfBlit1975(Color32[] pa, Color32[] pb, int cw, int w, int h, int uw, int uh, Color32[] sa, Color32[] sb)
        {
            for (int y = 0; y < h; y++) { Array.Copy(sa, y * w, pa, y * cw, w); Array.Copy(sb, y * w, pb, y * cw, w); if (uw > w && y < uh) { Array.Clear(pa, y * cw + w, uw - w); Array.Clear(pb, y * cw + w, uw - w); } }
            for (int y = h; y < uh; y++) { Array.Clear(pa, y * cw, uw); Array.Clear(pb, y * cw, uw); }
        }
        void EtfDraw1975(EtfInst1975 I)
        {
            EtfInitRoot1975();
            if (T75.tellFxGpu1975 && EtfGpu1975(I)) return;
            int ox = Mathf.FloorToInt(I.origin.x * HArt.PPU + 0.5f), oy = Mathf.FloorToInt(I.origin.y * HArt.PPU + 0.5f);
            int x0, y0, x1, y1, w, h;
            if (I.m.ground) { EnemyTellFX1975.GroundBounds(I.gp, I.ang, out x0, out y0, out x1, out y1); w = x1 - x0; h = y1 - y0; }
            else { var A = I.m.V("_Atlas"); var Pv = I.m.V("_Pivot"); w = (int)A.z; h = (int)A.w; x0 = -(int)Pv.x; y0 = (int)Pv.y - h; x1 = x0 + w; y1 = y0 + h; }
            if (w <= 0 || h <= 0 || w > 1024 || h > 1024) return;
            if (I.ta == null || I.tw < w || I.th < h)
            {   // t2011: grow-only canvas (16 px steps) instead of a new exact-size texture + sprite whenever the tell's size changed (aim lines / growing
                // ground tells did that every frame and never destroyed the old sprites: ~50 leaked sprites a second with a few snipers on screen)
                int cw = Mathf.Max(I.tw, (w + 15) & ~15), ch = Mathf.Max(I.th, (h + 15) & ~15);
                if (I.a != null) { EtfKill1975(I.a.sprite); EtfKill1975(I.b.sprite); I.a.sprite = null; I.b.sprite = null; }
                if (I.ta) { Destroy(I.ta); Destroy(I.tb); }
                I.ta = new Texture2D(cw, ch, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "etf_a" };
                I.tb = new Texture2D(cw, ch, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "etf_b" };
                I.pa = new Color32[cw * ch]; I.pb = new Color32[cw * ch]; I.tw = cw; I.th = ch; I.uw = I.uh = 0;
                if (I.a == null) { I.a = EtfSR1975("etf_a", _etfAlpha1975); I.b = EtfSR1975("etf_b", _etfAdd1975 != null ? _etfAdd1975 : _etfAlpha1975); }
                I.a.sprite = Sprite.Create(I.ta, new Rect(0, 0, cw, ch), Vector2.zero, HArt.PPU, 0, SpriteMeshType.FullRect);
                I.b.sprite = Sprite.Create(I.tb, new Rect(0, 0, cw, ch), Vector2.zero, HArt.PPU, 0, SpriteMeshType.FullRect);
            }
            // raster w x h into the shared scratch (same functions, same stride as before), then copy the rows into the canvas and clear what was drawn last frame outside
            int n = w * h; if (_etfScrA1975.Length < n) { _etfScrA1975 = new Color32[n]; _etfScrB1975 = new Color32[n]; }
            if (I.m.ground) EnemyTellFX1975.RasterGround(I.gp, I.t, I.L, I.ang, ox, oy, x0, y0, x1, y1, _etfScrA1975, _etfScrB1975);
            else EnemyTellFX1975.RasterSprite(I.m, I.t, I.L, I.ang, ox, oy, _etfScrA1975, _etfScrB1975, out _, out _);
            EtfBlit1975(I.pa, I.pb, I.tw, w, h, I.uw, I.uh, _etfScrA1975, _etfScrB1975); I.uw = w; I.uh = h;
            I.ta.SetPixels32(I.pa); I.ta.Apply(false, false); I.tb.SetPixels32(I.pb); I.tb.Apply(false, false);
            var p = new Vector3((ox + x0) / (float)HArt.PPU, (oy + y0) / (float)HArt.PPU, 0f);
            I.a.transform.position = p; I.b.transform.position = p; I.a.sortingOrder = I.order; I.b.sortingOrder = I.order + 1; I.a.enabled = true; I.b.enabled = true;
            I.a.color = Color.white; I.b.color = Color.white;
        }

        // GPU path: HFX's shaders on a quad, live values in a MaterialPropertyBlock. Untested (needs a Unity build with the shaders).
        Shader _etfShG1975, _etfShS1975; bool _etfShTried1975;
        bool EtfGpu1975(EtfInst1975 I)
        {
            if (!_etfShTried1975) { _etfShTried1975 = true; _etfShG1975 = EnemyTellFX1975.LoadShader("EnemyTellFX_Ground"); _etfShS1975 = EnemyTellFX1975.LoadShader("EnemyTellFX_Sprite"); if (_etfShG1975 == null || _etfShS1975 == null) Debug.LogWarning("[t1975] tellFxGpu1975 on but the EnemyTell shaders are not in this build: CPU tell FX"); }
            var sh = I.m.ground ? _etfShG1975 : _etfShS1975; if (sh == null || !sh.isSupported) return false;
            if (I.m.gpuA == null)
            {
                I.m.gpuA = new Material(sh) { name = I.m.name }; I.m.gpuB = new Material(sh) { name = I.m.name + "_glow" };
                foreach (var kv in I.m.f) { var v = kv.Value; if (I.m.gpuA.HasProperty(kv.Key)) { if (kv.Key == "_Atlas" || kv.Key == "_Pivot" || kv.Key.StartsWith("_Seq") || kv.Key == "_MatSize" || kv.Key == "_MatPulse" || kv.Key == "_MatAuth" || kv.Key == "_MatBreath" /* t2002 v3 */) { I.m.gpuA.SetVector(kv.Key, v); I.m.gpuB.SetVector(kv.Key, v); } else { I.m.gpuA.SetFloat(kv.Key, v.x); I.m.gpuB.SetFloat(kv.Key, v.x); } } }
                foreach (var kv in I.m.c) { if (I.m.gpuA.HasProperty(kv.Key)) { I.m.gpuA.SetColor(kv.Key, kv.Value); I.m.gpuB.SetColor(kv.Key, kv.Value); } }
                if (I.m.atlasTex != null) { I.m.gpuA.SetTexture("_MainTex", I.m.atlasTex); I.m.gpuB.SetTexture("_MainTex", I.m.atlasTex); }
                if (I.m.matTex != null && I.m.gpuA.HasProperty("_MatTex")) { I.m.gpuA.SetTexture("_MatTex", I.m.matTex); I.m.gpuB.SetTexture("_MatTex", I.m.matTex); }
                I.m.gpuA.SetFloat("_Layer", 0); I.m.gpuB.SetFloat("_Layer", 1); I.m.gpuB.SetFloat("_SrcBlend", 1); I.m.gpuB.SetFloat("_DstBlend", 1);
                if (I.m.ground) { I.m.gpuA.SetFloat("_SrcBlend", 2); I.m.gpuA.SetFloat("_DstBlend", 3); } else { I.m.gpuA.SetFloat("_SrcBlend", 5); I.m.gpuA.SetFloat("_DstBlend", 10); }
            }
            if (_etfQuad1975 == null) { _etfQuad1975 = new Mesh { name = "etf_quad" }; _etfQuad1975.vertices = new[] { new Vector3(0, 0), new Vector3(1, 0), new Vector3(0, 1), new Vector3(1, 1) }; _etfQuad1975.uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one }; _etfQuad1975.triangles = new[] { 0, 2, 1, 1, 2, 3 }; _etfQuad1975.colors = new[] { Color.white, Color.white, Color.white, Color.white }; }
            if (I.ga == null) { I.ga = EtfMR1975("etf_ga"); I.gb = EtfMR1975("etf_gb"); I.mpb = new MaterialPropertyBlock(); }
            int x0, y0, x1, y1;
            if (I.m.ground) EnemyTellFX1975.GroundBounds(I.gp, I.ang, out x0, out y0, out x1, out y1);
            else { var A = I.m.V("_Atlas"); var Pv = I.m.V("_Pivot"); x0 = -(int)Pv.x - 1; y0 = (int)Pv.y - (int)A.w - 1; x1 = x0 + (int)A.z + 2; y1 = y0 + (int)A.w + 2; }
            int ox = Mathf.FloorToInt(I.origin.x * HArt.PPU + 0.5f), oy = Mathf.FloorToInt(I.origin.y * HArt.PPU + 0.5f);
            var mp = I.mpb; mp.Clear();
            mp.SetVector("_Origin", new Vector4(I.origin.x, I.origin.y, 0, 0)); mp.SetFloat("_TellT", I.t); mp.SetFloat("_TellLen", I.L); mp.SetFloat("_Angle", I.ang);
            if (I.m.ground)
            {
                var P = I.gp; mp.SetFloat("_Radius", P.Radius); mp.SetFloat("_HalfAng", P.HalfAng); mp.SetFloat("_Length", P.Length); mp.SetFloat("_HalfW", P.HalfW); mp.SetFloat("_RingHalf", P.RingHalf);
                mp.SetFloat("_PtStep", P.PtStep); mp.SetFloat("_PtN", P.PtN); mp.SetFloat("_Fold", P.Fold); mp.SetFloat("_Spokes", P.Spokes); mp.SetFloat("_SpokeStep", P.SpokeStep); mp.SetFloat("_K", P.K); mp.SetFloat("_Inner", P.Inner);
            }
            foreach (var r in new[] { I.ga, I.gb })
            {
                r.sharedMaterial = r == I.ga ? I.m.gpuA : I.m.gpuB; r.SetPropertyBlock(mp); r.sortingOrder = I.order + (r == I.ga ? 0 : 1); r.enabled = true;
                r.transform.position = new Vector3((ox + x0) / (float)HArt.PPU, (oy + y0) / (float)HArt.PPU, 0f); r.transform.localScale = new Vector3((x1 - x0) / (float)HArt.PPU, (y1 - y0) / (float)HArt.PPU, 1f);
            }
            if (I.a) { I.a.enabled = false; I.b.enabled = false; }
            return true;
        }
        MeshRenderer EtfMR1975(string n) { var g = new GameObject(n); g.transform.SetParent(_etfRoot1975, false); g.AddComponent<MeshFilter>().sharedMesh = _etfQuad1975; return g.AddComponent<MeshRenderer>(); }

        // ---------------- bullet restyle ----------------
        readonly Dictionary<EB49, float> _etfBorn1975 = new Dictionary<EB49, float>(); readonly Dictionary<SpriteRenderer, Material> _etfCoreMat1975 = new Dictionary<SpriteRenderer, Material>();
        public int EtfBulletsStyled1975;
        void EtfBullets1975()
        {
            bool on = Etf1975 && T75.tellFxBullets1975; EtfBulletsStyled1975 = 0;
            foreach (var b in _eb49)
            {
                if (b.sr == null) continue;
                if (!b.alive) { _etfBorn1975.Remove(b); continue; }
                if (b.own1998) continue; // t1998 code-drawn snowball / sack keep their own sprite
                var mat = on && !b.vis ? EnemyTellFX1975.BulletMat(b.src) : null; var bk = mat != null ? EnemyTellFX1975.Bullet(mat) : null;
                int sc = 1; if (bk != null && T75.enemyBulletVisualScale1975 > 1.01f && BulletReadable1975(b.src)) // t1975 readable look: size = the old on-screen size (2.6 x r x 16 px) x the multiplier, in whole-pixel steps of the art
                { sc = Mathf.Clamp(Mathf.FloorToInt(b.r * 2.6f * HArt.PPU * T75.enemyBulletVisualScale1975 / Mathf.Max(4f, bk.design) + 0.5f), 2, 6); bk = EnemyTellFX1975.Bullet(mat, sc); }
                if (bk == null) { if (b.sr.sprite != Disc49()) { b.sr.sprite = Disc49(); b.core.sprite = Disc49(); b.core.enabled = true; RestoreCore1975(b.core); b.sr.transform.localScale = Vector3.one * b.r * 2.6f; b.core.transform.localScale = Vector3.one * 0.5f; } continue; }
                if (!_etfBorn1975.TryGetValue(b, out var born) || b.sr.sprite == Disc49()) { _etfBorn1975[b] = born = runTime; EtfInitRoot1975(); }
                float age = runTime - born; int d = 0; Vector2 v = b.v;
                if (bk.dirs > 1 && v.sqrMagnitude > 1e-6f) { float a = Mathf.Atan2(v.y, v.x); d = Mathf.RoundToInt(Mod1975(a / (6.2831853f / bk.dirs), bk.dirs)) % bk.dirs; }
                int f = Mathf.FloorToInt(age * bk.fps) % bk.frames; float spawn = EnemyTellFX1975.Get(mat).F("_Spawn");
                b.sr.sprite = age <= spawn ? bk.spawnS[d] : bk.baseS[d * bk.frames + f]; b.sr.color = Color.white;
                float k = sc > 1 || bk.rDesign <= 0f ? 1f : b.r / bk.rDesign; if (Mathf.Abs(k - 1f) < 0.15f) k = 1f; if (b.vis2003 != 1f) k = b.vis2003; /* t2003 burst bullets: one shared size value */ b.sr.transform.localScale = new Vector3(k, k, 1f);
                var g = bk.glowS[d * bk.frames + f];
                if (g != null && _etfAdd1975 != null) { if (!_etfCoreMat1975.ContainsKey(b.core)) _etfCoreMat1975[b.core] = b.core.sharedMaterial; b.core.sharedMaterial = _etfAdd1975; b.core.sprite = g; b.core.color = Color.white; b.core.enabled = true; b.core.transform.localScale = Vector3.one; }
                else b.core.enabled = false;
                EtfBulletsStyled1975++;
            }
        }
        string _vsrcStr1975; HashSet<string> _vsrc1975 = new HashSet<string>(); bool _vsrcAll1975;
        /// <summary>Which bullet sources get the readable look (tunable enemyBulletVisualSrc1975: comma list of Fire49 src names, or "all").</summary>
        bool BulletReadable1975(string src)
        {
            string cfg = T75.enemyBulletVisualSrc1975 ?? ""; if (!ReferenceEquals(cfg, _vsrcStr1975) && cfg != _vsrcStr1975) { _vsrcStr1975 = cfg; _vsrc1975.Clear(); _vsrcAll1975 = false; foreach (var q in cfg.Split(',')) { var t = q.Trim(); if (t == "all") _vsrcAll1975 = true; else if (t != "") _vsrc1975.Add(t); } }
            return src != null && (_vsrcAll1975 || _vsrc1975.Contains(src));
        }
        void RestoreCore1975(SpriteRenderer c) { if (_etfCoreMat1975.TryGetValue(c, out var m)) { c.sharedMaterial = m; _etfCoreMat1975.Remove(c); } }
        static float Mod1975(float a, float b) => a - b * Mathf.Floor(a / b);

        // ---------------- hooks (called from the enemy think code, every frame of a tell) ----------------
        int OwnOrder1975(Enemy e) => e.sr != null ? e.sr.sortingOrder : YSort(e.pos.y);
        const int EtfGroundOrder1975 = Z37Order + 1; // under every sprite, with the Z decals
        static float Rad1975(Vector2 v) => Mathf.Atan2(v.y, v.x);

        /// <summary>Imp shot / Ghoul spit / Gunner / Ember charge at the hand / mouth of the current row frame.</summary>
        void EtfCharge1975(Enemy e, EtfSlot1975 slot, float t, float L, Vector2 aim, Vector2 fallbackPx)
        {
            if (!Etf1975) return; EtfTouch1975(e, slot, AtkAnchor1975(e, fallbackPx), t, L, Rad1975(aim), OwnOrder1975(e) + 1);
        }
        /// <summary>Imp / Split Child lunge lane: from e.pos along the locked aim, length = lunge distance + body radius, half width = radius (live).</summary>
        void EtfLunge1975(Enemy e, float t, float L, Vector2 aim)
        {
            if (!Etf1975) return; var I = EtfTouch1975(e, EtfSlot1975.Lunge, e.pos, t, L, Rad1975(aim), EtfGroundOrder1975); if (I == null) return;
            float dist = T49.impLungeDistU49; I.gp.Length = (dist + e.radius) * HArt.PPU; I.gp.HalfW = e.radius * HArt.PPU; I.gp.Radius = I.gp.Length; // a disc-shaped v2 would read the reach from _Radius
        }
        /// <summary>Ghoul grab reach disc (live reach x area scale; the hero pad is not drawn).</summary>
        void EtfGrab1975(Enemy e, float t, float L, float reach)
        {
            if (!Etf1975) return; var I = EtfTouch1975(e, EtfSlot1975.Grab, e.pos, t, L, 0f, EtfGroundOrder1975); if (I == null) return;
            I.gp.Radius = reach * HArt.PPU; I.gp.Length = reach * HArt.PPU; I.gp.HalfW = reach * HArt.PPU;
        }
        void EtfBruteLane1975(Enemy e, float t, float L)
        {
            if (!Etf1975) return; Vector2 d = e.b49 - e.pos; float len = d.magnitude; if (len < 0.05f) return;
            var I = EtfTouch1975(e, EtfSlot1975.BruteLane, e.pos, t, L, Rad1975(d), EtfGroundOrder1975); if (I == null) return;
            I.gp.Length = len * HArt.PPU; I.gp.HalfW = e.radius * 1.6f * 0.5f * HArt.PPU;
        }
        /// <summary>Where the sack hits the floor. S / E / W: the row's strike_px (the sack is on the floor on the strike frame). North: HA's N strike_px is the sack held OVERHEAD (about 4 u above the feet), so the floor point is
        /// in front of the Brute instead: half the cleave reach up-screen. Data-driven: any direction whose strike point is above ~1 u from the feet is treated as overhead.</summary>
        Vector2 BruteSlamPt1975(Enemy e)
        {
            Vector2 basePos = e.tr != null ? (Vector2)e.tr.position : e.pos; var r = e.atk1971;
            if (r == null) return basePos + e.a49 * (18f / HArt.PPU);
            Vector2 o = r.StrikeOffset(e.atkDir1971) * BodyScale2003(e);
            if (o.y > 1f) o = new Vector2(o.x, 0f) + Vector2.up * (T49.bruteCleaveU49 * EArea49 * 0.5f);
            return basePos + o;
        }
        void EtfBrutePlant1975(Enemy e, float t, float L, bool arc)
        {
            if (!Etf1975) return; float a = Rad1975(e.a49); var T = T49;
            var I = EtfTouch1975(e, EtfSlot1975.BruteCleave, e.pos, t, L, a, EtfGroundOrder1975);
            if (I != null) { I.gp.Radius = T.bruteCleaveU49 * EArea49 * HArt.PPU; I.gp.HalfAng = T.bruteCleaveHalfDeg49 * EArea49; }
            if (arc)
            {
                var J = EtfTouch1975(e, EtfSlot1975.BruteArc, e.pos, t, L, a, EtfGroundOrder1975);
                if (J != null) { int n = Mathf.Max(1, T67.bruteArcN1967); J.gp.Radius = T67.bruteArcDecalU1967 * HArt.PPU; J.gp.HalfAng = T67.bruteArcDeg1967 * 0.5f; J.gp.Spokes = n; J.gp.SpokeStep = n > 1 ? T67.bruteArcDeg1967 / (n - 1) : 0f; J.gp.SpokeIn = Mathf.Clamp01(T.bruteCleaveU49 * EArea49 / Mathf.Max(0.1f, T67.bruteArcDecalU1967)); }
            }
            EtfTouch1975(e, EtfSlot1975.BruteSlam, BruteSlamPt1975(e), t, L, a, EtfGroundOrder1975 + 2); // fissures -> slam at the sack's floor point (strike_px), on the floor
        }
        void EtfGunner1975(Enemy e, float t, float L, Vector2 aim, int n, float stepDeg)
        {
            if (!Etf1975) return;
            EtfCharge1975(e, EtfSlot1975.GunCharge, t, L, aim, new Vector2(4f, 10f));
            var I = EtfTouch1975(e, EtfSlot1975.GunCone, e.pos, t, L, Rad1975(aim), EtfGroundOrder1975); if (I == null) return;
            I.gp.Radius = T67.gunFanConeU1967 * HArt.PPU; I.gp.HalfAng = Mathf.Max(2f, stepDeg * (n - 1) * 0.5f); I.gp.Spokes = n; I.gp.SpokeStep = stepDeg;
        }
        void EtfEmber1975(Enemy e, float t, float L, Vector2 aim)
        {
            if (!Etf1975) return;
            EtfCharge1975(e, EtfSlot1975.EmberCharge, t, L, aim, new Vector2(2f, 12f));
            var I = EtfTouch1975(e, EtfSlot1975.EmberRing, e.pos, t, L, 0f, EtfGroundOrder1975); if (I == null) return;
            I.gp.Radius = T67.emPearlOrbitU1967 * HArt.PPU; I.gp.RingHalf = T67.emPearlR1967 * HArt.PPU;
        }
        /// <summary>Archer / Ice Sniper: dark backing band under the existing laser + glint at the bow / hand (commit = the locked part).</summary>
        void EtfLaser1975(Enemy e, bool ice, Vector2 o, float t, float L, Vector2 aim)
        {
            if (!Etf1975) return;
            var I = EtfTouch1975(e, EtfSlot1975.LaserBack, o, t, L, Rad1975(aim), EtfGroundOrder1975); if (I != null) I.gp.Length = 18f * HArt.PPU;
            var gm = EnemyTellFX1975.Get(ice ? "ETF_IceGlint" : "ETF_ArcherGlint");
            var G = EtfTouch1975(e, EtfSlot1975.Glint, AtkAnchor1975(e, ice ? new Vector2(6f, 21f) : new Vector2(8f, 17f)), t, L, Rad1975(aim), OwnOrder1975(e) + 1);
            if (G != null && gm != null) G.m = gm; // one slot, two looks
        }
        void EtfSpiral1975(Enemy e, float t, float L)
        {
            if (!Etf1975) return; int arms = Mathf.Max(1, T67.eliteSpiralArms1967);
            EtfTouch1975(e, EtfSlot1975.Sigil, (e.tr != null ? (Vector2)e.tr.position : e.pos) + new Vector2(0f, 50f / HArt.PPU), t, L, 0f, OwnOrder1975(e) + 1);
            var I = EtfTouch1975(e, EtfSlot1975.Arms, e.pos, t, L, e.n49 * Mathf.Deg2Rad, EtfGroundOrder1975); if (I == null) return;
            I.gp.Fold = arms; I.gp.Length = T67.eliteSpiralSpeed1967 * 0.5f * HArt.PPU; I.gp.HalfW = T67.eliteSpiralR1967 * HArt.PPU;
        }
        void EtfBlink1975(Enemy e, float t, float L)
        {
            if (!Etf1975) return;
            var I = EtfTouch1975(e, EtfSlot1975.WDisc, e.b49, t, L, 0f, EtfGroundOrder1975); if (I != null) I.gp.Radius = 0.9f * HArt.PPU;
            EtfTouch1975(e, EtfSlot1975.Sigil, (e.tr != null ? (Vector2)e.tr.position : e.pos) + new Vector2(0f, 50f / HArt.PPU), t, L, 0f, OwnOrder1975(e) + 1);
        }
        void EtfSlash1975(Enemy e, float t, float L)
        {
            if (!Etf1975) return; var T = T49;
            var I = EtfTouch1975(e, EtfSlot1975.WSlash, e.b49, t, L, Rad1975(e.a49) + 45f * Mathf.Deg2Rad, EtfGroundOrder1975); if (I == null) return;
            I.gp.Length = T.eliteSlashLenU49 * EArea49 * 0.5f * HArt.PPU; I.gp.HalfW = T.eliteSlashHalfWU49 * EArea49 * HArt.PPU;
        }
    }
}
