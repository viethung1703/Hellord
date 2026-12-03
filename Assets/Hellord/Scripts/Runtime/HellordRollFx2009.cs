using System;
using System.Collections.Generic;
using HellordRollFxPort;
using UnityEngine;

// t2009 (VH Dec 3 2026 22:41 "make art and effect for the roll and balance it and I will see if we will keep it or not"): Hellord FX's roll FX
// (Art/fx_roll, WIRE_NOTES.md) wired into the t2007 roll events through RollFxBuiltin2007. CPU port (HellordRollFxPort2009.cs) like t2002: no Editor
// licence = no new GPU shaders in the build. Every size and time is a formula on the LIVE roll tuning (DashTime1972 / DashIFrame1972 /
// RollMoveTime2007 / DashDist1972 x XtDashDistMul1838 / rollCurveExp2007), read at each event; only the material constants and the per-floor
// table below are fixed (HFX Materials/roll_materials.json). Ground pieces (kick scuff, i-frame streak, touch-down ring) draw at the ground order,
// under the hero (2x multiply body + additive glow twin); echoes and dust are y-sorted world sprites (the hero is always above them).
// Master switch rollFx2009 + one switch per piece (HellordTuning header "t2009 roll FX"). ALL ASSUMED FOR NOW until VH plays it.
namespace Hellord
{
    public static class RollFx2009Art
    {
        public const string Dir = "fx_roll"; // under Resources/HellordArt
        public static Func<string, Texture2D> LoadTex = n => Resources.Load<Texture2D>("HellordArt/" + Dir + "/" + n);
        public static Color32[] Kick, Skid, Touch, Puff; public static int KW, KH, SW, SH, TW, TH, PW, PH;
        static bool _tried; public static bool Ok; public static string Missing = "";
        public static void Reset() { _tried = false; Ok = false; Missing = ""; }
        public static bool Init()
        {
            if (_tried) return Ok; _tried = true;
            Kick = Load("RG_Kick", out KW, out KH); Skid = Load("RG_Skid", out SW, out SH); Touch = Load("RG_Touch", out TW, out TH); Puff = Load("RD_Puff", out PW, out PH);
            Ok = Kick != null && Skid != null && Touch != null && Puff != null;
            if (!Ok) Debug.LogWarning("[t2009] roll FX masks missing: " + Missing + "(no roll FX; the old dash disc and burst stay)");
            return Ok;
        }
        static Color32[] Load(string n, out int w, out int h)
        {
            w = h = 0; Texture2D t = null; try { t = LoadTex(n); } catch (Exception) { }
            if (t == null) { Missing += n + " "; return null; }
            return V37Recolor.Pixels(t, out w, out h); // masks hold raw values (imported like the t1975 / t2002 masks)
        }

        // ---- material constants (HFX roll_materials.json "base" + "floors"); theme 0 Ox Pit, 1 Frozen, 2 Burning, 3 Mortar ----
        public static readonly float[] FloorK = { 1.1f, 1.3f, 1.15f, 1.0f };
        static readonly string[][] DustRamp = {   // t2010 v2: from the real floors (HFX v2 ramps.py: quantiles p8 / p35 / p62 / p82 of the floor around the take-off x gains 0.85 / 1.15 / 1.4 / 1.7)
            new[] { "25130e", "533d39", "624b48", "947a76" },   // t2013 v3: Ox Pit, one ramp for grey stone + brown dirt (v2: 241b22 4c3e48 5c4c58 937783)
            new[] { "19344c", "2a4c73", "315f89", "498abb" },   // Frozen
            new[] { "260a0b", "641f1c", "812922", "a53329" },   // Burning (+ embers)
            new[] { "654726", "966a39", "b68146", "dd9c55" } }; // Mortar
        static readonly string[] GroundShade = { "24151f", "0a2036", "2a0a10", "1a100e" }; // t2010 v2: floor-tinted Shade of the kick + streak: Ox, Frozen, Burning, Mortar
        static readonly float[] DustEmber = { 0f, 0f, 0.35f, 0f };
        // ground body Dark / Lift / GlowHit per floor: kick, streak, touch (base where HFX left it)
        static readonly Vector3[] KickF = { new Vector3(0.55f, 0.55f, 0f), new Vector3(0.35f, 0.80f, 0f), new Vector3(0.60f, 0.60f, 0f), new Vector3(0.55f, 0.55f, 0f) }; // t2010 v2 back-fan scuff
        static readonly Vector3[] StreakF = { new Vector3(0.85f, 0.60f, 0f), new Vector3(0.75f, 1.00f, 0f), new Vector3(0.72f, 0.70f, 0f), new Vector3(0.80f, 0.50f, 0f) }; // t2013 v3: Burning Dark 0.90 -> 0.72
        static readonly Vector3[] TouchF = { new Vector3(1.0f, 0.6f, 0.9f), new Vector3(0.85f, 0.55f, 0.8f), new Vector3(1.25f, 0.6f, 0.6f), new Vector3(0.8f, 0.55f, 0.9f) };
        public static Color Lc(string hex) => Fx2002.LinC(EnemyTellFX1975.Hex(hex));

        /// <summary>kind 0 kick scuff, 1 touch-down ring, 2 i-frame streak.</summary>
        public static RollGroundP Ground(int kind, int theme)
        {
            int th = Mathf.Clamp(theme, 0, 3); var P = new RollGroundP();
            P.Shade = Lc("0e0a12"); P.MatGlow = Lc("ead4aa"); P.MatGlowHi = Lc("ffffff");
            P.CapPx = 6; P.TailK = 0.6f; P.SqY = 1f; P.InS = 0.05f; P.OutS = 0.25f; P.OutSteps = 3; P.GlowIdle = 0f; P.GlowHitS = 0.1f; P.GlowGain = 0.7f; P.GlowCap = 0.38f; P.Fade = 0f; P.HalfW = 6;
            Vector3 f;
            if (kind == 0) { P.Shape = 0; P.Radius = P.MatR = 14; P.MatSize = new Vector4(32, 24, 18, 12); P.Mat = Kick; P.MW = KW; P.MH = KH; f = KickF[th]; }
            else if (kind == 1) { P.Shape = 0; P.Radius = P.MatR = 11; P.MatSize = new Vector4(28, 20, 14, 10); P.Mat = Touch; P.MW = TW; P.MH = TH; P.GlowGain = 0.9f; P.GlowCap = 0.5f; f = TouchF[th]; }
            else { P.Shape = 1; P.Radius = P.MatR = 6; P.MatSize = new Vector4(32, 20, 0, 10); P.Mat = Skid; P.MW = SW; P.MH = SH; f = StreakF[th]; P.CapPx = 10; P.EndK = 0.35f; P.OutSteps = 4; } // t2010 v2: stipple smudge
            if (kind != 1) P.Shade = Lc(GroundShade[th]); // t2010 v2: floor-tinted shade for the kick + streak (the touch ring keeps 0e0a12)
            P.MatDark = f.x; P.MatLift = f.y; P.GlowHit = f.z; P.K = FloorK[th];
            return P;
        }
        public static RollDustP Dust(int theme)
        {
            int th = Mathf.Clamp(theme, 0, 3); var r = DustRamp[th];
            return new RollDustP { SqY = 0.6f, SpeedJit = 0.5f, Ember = DustEmber[th], C0 = Lc(r[0]), C1 = Lc(r[1]), C2 = Lc(r[2]), C3 = Lc(r[3]), MatGlow = Lc("f77622"), GlowGain = 0.7f, GlowCap = 0.38f, Puff = Puff, PW = PW, PH = PH };
        }
        static bool[] _cov = new bool[0];
        static Color32 E(Color c) => new Color32(Fx2002.Enc(c.r), Fx2002.Enc(c.g), Fx2002.Enc(c.b), 255);
        /// <summary>Same output as RollFxPort.RasterDust (RLD_Frag per pixel), computed per chunk / puff instead of per pixel (the port runs 16 chunk + 4 puff tests with 4 hashes each
        /// for every pixel). Chunks paint first in index order, then puffs; the first painter of a pixel wins, as the shader's 'fre' / 'cov' test. Checked against the port by the t2009 harness.</summary>
        public static void RasterDustFast(RollDustP P, float t, float tellLen, float angle, int ox, int oy, int x0, int y0, int x1, int y1, Color32[] dst, Color32[] glow, int stride)
        {
            int w = x1 - x0, h = y1 - y0; if (w <= 0 || h <= 0) return;
            float L = Mathf.Max(tellLen, 0.001f); if (!(t >= 0f && t <= L)) return;
            if (_cov.Length < w * h) _cov = new bool[w * h]; Array.Clear(_cov, 0, w * h);
            Color32 k1 = E(P.C1), k2 = E(P.C2), k3 = E(P.C3), kg = E(P.MatGlow), k0 = E(P.C0);
            float g = P.GlowGain; Color32 gl = new Color32(Fx2002.Enc(Mathf.Min(P.MatGlow.r * g, P.GlowCap)), Fx2002.Enc(Mathf.Min(P.MatGlow.g * g, P.GlowCap)), Fx2002.Enc(Mathf.Min(P.MatGlow.b * g, P.GlowCap)), 255);
            for (int ii = 0; ii < 16; ii++)
            {
                float i = ii; if (!(P.N - 0.5f >= i)) continue;
                float h1 = RollFxPort.Hash(i * 3.17f + P.Seed * 13.1f, 1.3f), h2 = RollFxPort.Hash(i * 1.91f + P.Seed * 5.3f, 7.7f), h3 = RollFxPort.Hash(i * 2.63f + P.Seed * 9.1f, 3.9f), h4 = RollFxPort.Hash(i * 4.07f + P.Seed * 2.9f, 5.1f);
                if (!(L * (0.55f + 0.45f * h1) >= t)) continue; // alive
                float ang = angle + (h1 - 0.5f) * P.Spread, sp = P.Speed * (1f - P.SpeedJit * h2), tau = Mathf.Max(P.FlightS * (0.7f + 0.3f * h3), 0.01f);
                float tt = Mathf.Min(Mathf.Max(t, 0f), tau), d = sp * tt * (1f - 0.5f * tt / tau), z = P.Lift * (0.5f + 0.5f * h3) * 4f * (tt / tau) * (1f - tt / tau);
                int cx = (int)Mathf.Floor(Mathf.Cos(ang) * d + 0.5f), cy = (int)Mathf.Floor(Mathf.Sin(ang) * d * P.SqY + z + 0.5f);
                bool big = h2 >= 0.6f, emb = P.Ember >= h4;
                Paint(P, cx, cy, emb ? kg : big ? k3 : k2, emb ? gl : default(Color32), emb, ox, oy, x0, y0, w, h, dst, glow, stride);
                if (big) Paint(P, cx, cy - 1, k1, default(Color32), false, ox, oy, x0, y0, w, h, dst, glow, stride);
            }
            float uu = t / Mathf.Max(P.PuffLife, 0.01f), pu = Mathf.Clamp01(uu); if (!(uu >= 0f && uu <= 0.999f) || P.Puff == null) return;
            float fr = Mathf.Min(Mathf.Floor(pu * 4f), 3f);
            for (int kk = 0; kk < 4; kk++)
            {
                float k = kk; if (!(P.M - 0.5f >= k)) continue;
                float hk = RollFxPort.Hash(k * 5.3f + P.Seed * 7.7f, 4.1f);
                float ang = angle + ((k + 0.5f) / Mathf.Max(P.M, 1f) - 0.5f) * P.PuffSpread + (hk - 0.5f) * 0.3f;
                float dd = P.PuffDist * (0.75f + 0.25f * hk) * (1f - (1f - pu) * (1f - pu));
                int cx = (int)Mathf.Floor(Mathf.Cos(ang) * dd + 0.5f), cy = (int)Mathf.Floor(Mathf.Sin(ang) * dd * P.SqY + P.PuffRise * pu + 0.5f);
                for (int ty = 0; ty < 8; ty++) for (int tx = 0; tx < 8; tx++)
                {
                    int ix = Mathf.Clamp((int)Mathf.Floor(fr * 8f + tx + 0.5f), 0, P.PW - 1), iy = Mathf.Clamp(ty, 0, P.PH - 1);
                    var c = P.Puff[(P.PH - 1 - iy) * P.PW + ix]; if (c.a / 255f < 0.5f) continue;
                    float idx = Mathf.Floor(c.r / 255f * 3f + 0.5f);
                    Paint(P, tx + cx - 4, cy + 4 - ty, idx >= 1.5f ? (idx >= 2.5f ? k3 : k2) : (idx >= 0.5f ? k1 : k0), default(Color32), false, ox, oy, x0, y0, w, h, dst, glow, stride);
                }
            }
        }
        static void Paint(RollDustP P, int qx, int qy, Color32 col, Color32 gcol, bool emb, int ox, int oy, int x0, int y0, int w, int h, Color32[] dst, Color32[] glow, int stride)
        {
            int ix = qx - x0, iy = qy - y0; if (ix < 0 || iy < 0 || ix >= w || iy >= h || _cov[iy * w + ix]) return;
            _cov[iy * w + ix] = true;
            if (P.Fade > 0f && RollFxPort.Hash((ox + qx + 0.5f) * 0.37f + 3.1f, (oy + qy + 0.5f) * 0.37f + 1.7f) < P.Fade) return; // keep = Step(Fade, hash)
            dst[iy * stride + ix] = col; if (emb && glow != null) glow[iy * stride + ix] = gcol;
        }
        /// <summary>RollFxPort GhostTex (same expressions): the hero cell texel under echo pixel (qx, qy), LINEAR rgb.</summary>
        static Color GhostTexel(RollGhostP P, float qx, float qy)
        {
            float tx = qx + P.Pivot.x, ty = P.Pivot.y - qy, an = P.Rot * 1.5707963f;
            float cr = Mathf.Floor(Mathf.Cos(an) + 0.5f), sr = Mathf.Floor(Mathf.Sin(an) + 0.5f), dx = tx - P.RotC.x, dy = ty - P.RotC.y;
            float rx = Mathf.Floor(cr * dx + sr * dy + P.RotC.x + 0.5f), ry = Mathf.Floor(-sr * dx + cr * dy + P.RotC.y + 0.5f);
            if (!(rx >= 0f && P.Frame.z - 1f >= rx && ry >= 0f && P.Frame.w - 1f >= ry)) return new Color(0, 0, 0, 0);
            float x = P.Frame.x + rx + 0.5f, yTop = P.Frame.y + ry + 0.5f;
            int ix = Mathf.Clamp((int)Mathf.Floor(x), 0, P.SW - 1), iy = Mathf.Clamp((int)Mathf.Floor(yTop), 0, P.SH - 1); var c = P.Sheet[(P.SH - 1 - iy) * P.SW + ix];
            return new Color(RollFxPort.Lin(c.r / 255f), RollFxPort.Lin(c.g / 255f), RollFxPort.Lin(c.b / 255f), c.a / 255f);
        }
        /// <summary>Same output as RollFxPort.Ghost per pixel (flip = qx mirrored about the pivot), with the cell texels looked up once per echo into 'grid'
        /// (the port fetches 5 texels with 3 pow() each per pixel). grid / gx0 / gy0 / gw / gh are owned by the caller and filled when grid is null.</summary>
        public static void RasterGhostFast(RollGhostP P, float t, float tellLen, bool flip, int ox, int oy, int x0, int y0, int x1, int y1, Color32[] dst, int stride, ref Color[] grid, ref int gx0, ref int gy0, ref int gw)
        {
            int qx0 = flip ? -x1 : x0, qx1 = flip ? -x0 - 1 : x1 - 1; // q range of the pixels
            if (grid == null)
            {
                gx0 = qx0 - 1; gy0 = y0 - 1; gw = qx1 - qx0 + 3; int gh = y1 - y0 + 2; grid = new Color[gw * gh];
                for (int j = 0; j < gh; j++) for (int i = 0; i < gw; i++) grid[j * gw + i] = GhostTexel(P, gx0 + i, gy0 + j);
            }
            float life = Mathf.Max(tellLen, 0.001f); bool vis = t >= 0f && t <= life;
            float hold = Mathf.Clamp(P.HoldS, 0f, life - 0.001f);
            float st = Mathf.Min(Mathf.Floor(RollFxPort.Sat((t - hold) / Mathf.Max(life - hold, 0.001f)) * P.Steps), Mathf.Max(P.Steps - 1f, 0f));
            float n = Mathf.Max(P.Cover, 1f) + st; Color32 e0 = E(P.C0), e1 = E(P.C1), e2 = E(P.C2), e3 = E(P.C3);
            for (int iy = 0, ky = y0; ky < y1; iy++, ky++)
                for (int ix = 0, kx = x0; kx < x1; ix++, kx++)
                {
                    int o = iy * stride + ix; dst[o] = default; if (!vis) continue;
                    int qx = flip ? -kx - 1 : kx, qy = ky, gi = (qy - gy0) * gw + (qx - gx0);
                    var c = grid[gi]; bool a0 = c.a >= 0.5f;
                    bool nb = grid[gi + 1].a >= 0.5f || grid[gi - 1].a >= 0.5f || grid[gi + gw].a >= 0.5f || grid[gi - gw].a >= 0.5f;
                    bool edge = !a0 && nb; if (!a0 && !edge) continue;
                    float wx = ox + kx + 0.5f, wy = oy + ky + 0.5f, fy = Mathf.Floor(wy), fx = Mathf.Floor(wx);
                    bool rowOn = Mathf.Abs(RollFxPort.Mod(fy + Mathf.Floor(P.Seed * 7f), n)) < 0.5f, olOn = Mathf.Abs(RollFxPort.Mod(fx + fy, st + 1f)) < 0.5f;
                    bool cf = a0 && rowOn, co = edge && olOn; if (!cf && !co) continue;
                    if (P.Fade > 0f && RollFxPort.Hash(wx * 0.37f + 3.1f, wy * 0.37f + 1.7f) < P.Fade) continue;
                    if (co) { dst[o] = e0; continue; }
                    float lum = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
                    dst[o] = lum >= P.Lum.y ? e3 : lum >= P.Lum.x ? e2 : e1;
                }
        }
        public static RollGhostP Ghost(int theme) => new RollGhostP { Steps = 3, Lum = new Vector2(0.03f, 0.16f), Rot = 0f, C0 = Lc("181425"), C1 = Lc(theme == 1 ? "5a6988" : "3a4466"), C2 = Lc(theme == 1 ? "8b9bb4" : "5a6988"), C3 = Lc(theme == 1 ? "c0cbdc" : "8b9bb4") }; // t2010 v2: lighter on Frozen only
    }

    public partial class HellordGame
    {
        enum RfK2009 : byte { Kick, Streak, Touch, Dust, Echo }
        class RfPiece2009 { public Color[] grid; public int gx0, gy0, gw; public RfSlot2009 S; public long key = long.MinValue; public RfK2009 k; public int rollId; public Vector2 o; public float t, L, ang; public bool flip; public Texture2D sheetTex; public int order; public RollGroundP g; public RollGhostP h; public RollDustP d; }
        class RfSlot2009 { public FxGpuPiece2012 G; public SpriteRenderer a, b; public Texture2D ta, tb; public Color32[] pa, pb; public int cw, ch; }
        readonly List<RfPiece2009> _rf2009 = new List<RfPiece2009>(); readonly List<RfSlot2009> _rfSlots2009 = new List<RfSlot2009>(); readonly Stack<RfSlot2009> _rfFree2009 = new Stack<RfSlot2009>();
        readonly Dictionary<Texture, Color32[]> _rfSheetPx2009 = new Dictionary<Texture, Color32[]>();
        RfPiece2009 _rfStreak2009; int _rfEchoN2009, _rfIfEndId2009 = -1, _rfBlinkId2009 = -1; float _rfBlinkAge2009; Transform _rfRoot2009; Vector2 _rollAhead2007;
        static readonly RollFxPort.EncF _rfEnc2009 = Fx2002.Enc;
        static HellordTuning T09 => HellordTuning.I;
        // ---- test counters ----
        public readonly int[] RollFx2009Spawned = new int[5]; public int RollFx2009Drawn, RollFx2009DrawnMax, RollFx2009BlinkRings; public double RollFx2009MsMax, RollFx2009MsSum; public int RollFx2009MsN; static readonly System.Diagnostics.Stopwatch _rfSw2009 = new System.Diagnostics.Stopwatch(); public readonly List<string> RollFx2009Log = new List<string>();
        bool RfLogOn2009 => RollFx2009Log.Count < 400; // t2011: the test log strings are only built while the log has room (they were formatted at every event, forever)
        void RfLog2009(string s) { if (RollFx2009Log.Count < 400) RollFx2009Log.Add(s); }

        /// <summary>True while a t2007 roll is in flight and the t2009 roll FX draw for it (master on, hooks on, masks found).</summary>
        bool RollFx2009Live => _rollOn2007 && T09.rollFx2009 && T09.rollFxHooks2007 && RollFx2009Art.Init();
        /// <summary>t2009: skip the old dash disc (ETG_HeroDash / ZDisc) and the take-off CheapBurst during a roll that draws the new FX (they double the take-off).</summary>
        bool RollFx2009HideDisc => T09.rollFxHideOldDisc2009 && RollFx2009Live;
        bool RollFx2009HideBurst => T09.rollFxHideOldBurst2009 && RollFx2009Live;

        // ---- live values (never cached across events) ----
        struct RfLive2009 { public float T, I, mt, D, ex, peak, vavg, F, lenExp; }
        RfLive2009 RfLive()
        {
            var v = new RfLive2009(); var T = T09;
            v.T = Mathf.Max(0.05f, DashTime1972); v.I = DashIFrame1972; v.mt = RollMoveTime2007; v.D = DashDist1972 * XtDashDistMul1838(); v.F = 0.45f * HArt.PPU;
            bool cur = T.rollUseCurve2007 && T.rollCurve2007 != null && T.rollCurve2007.length >= 2;
            v.ex = cur ? Mathf.Max(0.01f, (T.rollCurve2007.Evaluate(0.01f) - T.rollCurve2007.Evaluate(0f)) / 0.01f) : Mathf.Max(1f, T.rollCurveExp2007);
            v.peak = v.ex * v.D / Mathf.Max(0.05f, v.mt); v.vavg = v.D * HArt.PPU / Mathf.Max(0.05f, v.mt);
            v.lenExp = cur ? 0.6f : 1.5f * (v.ex - 1f) / v.ex;
            return v;
        }
        RfPiece2009 RfAdd2009(RfK2009 k, int rollId, Vector2 o, float ang, float L)
        {
            var p = new RfPiece2009 { k = k, rollId = rollId, o = o, ang = ang, L = Mathf.Max(1f / 60f, L), t = 0f }; _rf2009.Add(p); RollFx2009Spawned[(int)k]++; return p;
        }
        static float A2009(Vector2 d) => d.sqrMagnitude > 1e-8f ? Mathf.Atan2(d.y, d.x) : 0f;

        void RfDust2009(Vector2 o, float ang, float spreadDeg, int n, int m, float speed, float flight, float lift, float puffSpreadDeg, float puffDist, float puffRise, float puffLife, float seed, float L, int rollId, string tag)
        {
            var p = RfAdd2009(RfK2009.Dust, rollId, o, ang, L); var d = RollFx2009Art.Dust(Fx02Theme);
            d.Spread = spreadDeg * Mathf.Deg2Rad; d.N = n; d.M = m; d.Speed = speed; d.FlightS = flight; d.Lift = lift; d.PuffSpread = puffSpreadDeg * Mathf.Deg2Rad; d.PuffDist = puffDist; d.PuffRise = puffRise; d.PuffLife = puffLife; d.Seed = seed;
            p.d = d; p.order = YSort(o.y);
            if (RfLogOn2009) RfLog2009($"dust:{tag} roll={rollId} at={o.x:0.00},{o.y:0.00} ang={ang * Mathf.Rad2Deg:0} N={n} M={m} speed={speed:0.0}px/s flight={flight:0.000} lift={lift:0.0} puffDist={puffDist:0.0} life={L:0.000}");
        }
        void RfTouch2009(Vector2 o, Vector2 dir, int rollId, string tag)
        {
            var v = RfLive(); var T = T09;
            if (T.rollFxTouch2009)
            {
                var p = RfAdd2009(RfK2009.Touch, rollId, o, 0f, (v.T - v.I) + 0.35f * v.T); var g = RollFx2009Art.Ground(1, Fx02Theme);
                g.Radius = 1.6f * v.F; g.InS = Mathf.Max(0.25f * (v.mt - v.I), 1f / 60f); g.OutS = 0.35f * v.T; g.GlowHitS = Mathf.Min(0.13f, Mathf.Max(0.35f * (v.T - v.I), 2f / 60f));
                p.g = g; p.order = Fx02Ground0;
                if (RfLogOn2009) RfLog2009($"touch:{tag} roll={rollId} at={o.x:0.00},{o.y:0.00} radius={g.Radius:0.0}px inS={g.InS:0.000} outS={g.OutS:0.000} glowHitS={g.GlowHitS:0.000} life={p.L:0.000}");
            }
            if (T.rollFxTouchDust2009) RfDust2009(o, A2009(dir), 220f, 5, 2, 0.35f * v.vavg, 0.35f * v.T, Mathf.Min(7f, 0.05f * v.D * HArt.PPU), 180f, 0.14f * v.D * HArt.PPU, 2f, 0.55f * v.T, 0.53f, Mathf.Min(0.6f * v.T, 0.48f), rollId, "touch" + tag);
        }
        /// <summary>The roll frame the hero shows now (same maths as HeroRollAnim2007), else the hero's current sprite. flip = the hero's facing for this roll.</summary>
        Sprite RfEchoSprite2009(out bool flip)
        {
            Sprite s = null; flip = _heroBase != null && _heroBase.flipX;
            if (RollFeel2007 && TG72.rollAnim2007 && GgRideT1682 <= 0f)
            {
                RollSheet2007();
                if (_rollSheetHas2007)
                {
                    int cols = Mathf.Max(1, TG72.rollSheetCols2007), rows = Mathf.Max(1, TG72.rollSheetRows2007);
                    int idx = RollRow2007(_dashDir49, rows) * cols + RollFrame2007(_rollEl2007 / Mathf.Max(0.05f, DashTime1972), cols);
                    if (idx < _rollSpr2007.Length) s = _rollSpr2007[idx];
                }
            }
            if (s == null && _heroBase != null) s = _heroBase.sprite;
            if (Mathf.Abs(_dashDir49.x) > 0.05f) flip = _dashDir49.x < 0f;
            return s;
        }

        /// <summary>t2009: the roll FX for one t2007 roll event (WIRE_NOTES §3). Called from RollFxBuiltin2007.</summary>
        void RollFx2009On(RollFxInfo2007 i)
        {
            var T = T09; if (!T.rollFx2009 || !RollFx2009Art.Init()) return;
            var v = RfLive(); float a = A2009(i.dir); int th = Fx02Theme;
            switch (i.ev)
            {
                case RollFxEv2007.Takeoff:
                {
                    _rfEchoN2009 = 0; _rfBlinkId2009 = -1; _rfStreak2009 = null;
                    if (T.rollFxKick2009)
                    {
                        var p = RfAdd2009(RfK2009.Kick, i.rollId, i.pos, a, 0.6f * v.T); var g = RollFx2009Art.Ground(0, th);
                        g.Radius = 2f * v.F; g.InS = 0.2f * v.T; g.OutS = 0.3f * v.T; p.g = g; p.order = Fx02Ground0;
                        if (RfLogOn2009) RfLog2009($"kick roll={i.rollId} at={i.pos.x:0.00},{i.pos.y:0.00} ang={a * Mathf.Rad2Deg:0} radius={g.Radius:0.0}px life={p.L:0.000} T={v.T:0.000} I={v.I:0.0000} mt={v.mt:0.000} D={v.D:0.00} ex={v.ex:0.00} peak={v.peak:0.0}u/s vavg={v.vavg:0.0}px/s floor={th}");
                    }
                    if (T.rollFxKickDust2009) RfDust2009(i.pos, a + Mathf.PI, 100f, 6, 3, 0.8f * v.vavg, 0.4f * v.T, Mathf.Min(7f, 0.07f * v.D * HArt.PPU), 90f, 0.3f * v.D * HArt.PPU, 3f, 0.5f * v.T, 0.11f, Mathf.Min(0.6f * v.T, 0.48f), i.rollId, "kick");
                    if (T.rollFxStreak2009)
                    {
                        var p = RfAdd2009(RfK2009.Streak, i.rollId, i.pos, a, v.T); var g = RollFx2009Art.Ground(2, th);
                        g.HalfW = 1.4f * v.F; g.LenExp = v.lenExp; g.InS = 0.001f; g.OutS = 0.4f * v.T; g.Length = 0f; p.g = g; p.order = Fx02Ground0; _rfStreak2009 = p;
                        if (RfLogOn2009) RfLog2009($"streak roll={i.rollId} halfW={g.HalfW:0.0}px lenExp={g.LenExp:0.000} outS={g.OutS:0.000} life={p.L:0.000}");
                    }
                    break;
                }
                case RollFxEv2007.IFrameTravel:
                {
                    var s = _rfStreak2009; if (s != null && s.rollId == i.rollId) s.g.Length = (i.pos - s.o).magnitude * HArt.PPU;
                    while (T.rollFxEchoes2009 && _rfEchoN2009 < 2 && i.t >= (_rfEchoN2009 + 1) * v.I / 3f)
                    {
                        int j = _rfEchoN2009++; var spr = RfEchoSprite2009(out bool flip); if (spr == null || spr.texture == null) break;
                        var tex = spr.texture; if (!_rfSheetPx2009.TryGetValue(tex, out var px)) { px = V37Recolor.Pixels(tex, out _, out _); _rfSheetPx2009[tex] = px; }
                        var h = RollFx2009Art.Ghost(th); var r = spr.rect;
                        h.Sheet = px; h.SW = tex.width; h.SH = tex.height; h.Frame = new Vector4(r.x, tex.height - r.y - r.height, r.width, r.height); h.Pivot = new Vector2(spr.pivot.x, r.height - spr.pivot.y);
                        h.Cover = i.speed >= 0.6f * v.peak ? 3f : 4f; h.HoldS = i.iFrameLeft; h.Seed = 0.37f * j;
                        var p = RfAdd2009(RfK2009.Echo, i.rollId, i.pos, 0f, h.HoldS + Mathf.Max(0.6f * (v.T - v.I), 4f / 60f)); p.h = h; p.flip = flip; p.sheetTex = tex as Texture2D; p.order = YSort(i.pos.y);
                        if (RfLogOn2009) RfLog2009($"echo{j} roll={i.rollId} t={i.t:0.000} at={i.pos.x:0.00},{i.pos.y:0.00} spr={spr.name} flip={flip} cover={h.Cover} speed={i.speed:0.0} hold={h.HoldS:0.000} life={p.L:0.000}");
                    }
                    break;
                }
                case RollFxEv2007.IFramesEnd:
                    _rfIfEndId2009 = i.rollId; RfTouch2009(i.pos, i.dir, i.rollId, "");
                    break;
                case RollFxEv2007.Landing:
                    if (!i.interrupted) { if (T.rollFxStopDust2009) RfDust2009(i.pos, a, 100f, 4, 2, 0.25f * v.vavg, 0.35f * v.T, Mathf.Min(7f, 0.04f * v.D * HArt.PPU), 80f, 0.10f * v.D * HArt.PPU, 2f, 0.50f * v.T, 0.79f, Mathf.Min(0.6f * v.T, 0.48f), i.rollId, "stop"); }
                    else
                    {   // blink / mode change cut the roll: no stop puff (the blink has its own FX); the streak dissolves early; the echoes keep their hold
                        var s = _rfStreak2009; if (s != null && s.rollId == i.rollId) { s.L = Mathf.Min(s.L, s.t + 0.3f * v.T); s.g.OutS = Mathf.Min(s.g.OutS, Mathf.Max(0.001f, s.L - s.t)); }
                        if (_rfIfEndId2009 != i.rollId && T.rollFxBlinkRing2009 && T.rollFxTouch2009) { _rfBlinkId2009 = i.rollId; _rfBlinkAge2009 = 0f; } // WIRE_NOTES option: ring when the i-frames run out
                        if (RfLogOn2009) RfLog2009($"landing-interrupted roll={i.rollId} t={i.t:0.000} streakLife={(s != null ? s.L : -1f):0.000} blinkRingArmed={_rfBlinkId2009 == i.rollId}");
                    }
                    break;
                case RollFxEv2007.Recovered:
                    if (_rfStreak2009 != null && _rfStreak2009.rollId == i.rollId) _rfStreak2009 = null; // cleanup only; pieces end by their own life
                    break;
            }
        }

        /// <summary>t2009 end of the play frame (from Fx2002End): blink touch-down watcher, then raster + draw every live roll piece.</summary>
        void RollFx2009End(float dt)
        {
            if (_rfBlinkId2009 >= 0)
            {
                _rfBlinkAge2009 += dt;
                if (_rollOn2007 && _rollId2007 != _rfBlinkId2009 || _rfBlinkAge2009 > 3f || !T09.rollFx2009) _rfBlinkId2009 = -1; // a new roll started / stale
                else if (_iframe <= 0f) { int id = _rfBlinkId2009; _rfBlinkId2009 = -1; RollFx2009BlinkRings++; RfTouch2009(_heroPos, _dashDir49, id, "-blink"); }
            }
            int n = 0; if (_rf2009.Count > 0) _rfSw2009.Restart();
            for (int i = 0; i < _rf2009.Count; i++)
            {   // each piece keeps its own slot while it lives, so an unchanged image (static echo, settled scuff) is not re-rastered or re-uploaded
                var p = _rf2009[i];
                if (p.t > p.L || !T09.rollFx2009) { RfFree2009(p); _rf2009.RemoveAt(i); i--; continue; }
                if (p.S == null) { if (_rfFree2009.Count > 0) p.S = _rfFree2009.Pop(); else { p.S = new RfSlot2009(); _rfSlots2009.Add(p.S); } p.key = long.MinValue; }
                RfDraw2009(p.S, p); p.t += dt; n++;
            }
            RollFx2009Drawn = n; if (n > RollFx2009DrawnMax) RollFx2009DrawnMax = n;
            if (n > 0) { _rfSw2009.Stop(); double ms = _rfSw2009.Elapsed.TotalMilliseconds; if (ms > RollFx2009MsMax) RollFx2009MsMax = ms; RollFx2009MsSum += ms; RollFx2009MsN++; } // test counter: CPU raster + upload time of the roll FX this frame
        }
        void RollFx2009Clear()
        {
            foreach (var p in _rf2009) RfFree2009(p); _rf2009.Clear(); _rfStreak2009 = null; _rfBlinkId2009 = -1;
            foreach (var S in _rfSlots2009) { if (S.a) S.a.enabled = false; if (S.b) S.b.enabled = false; if (S.G != null) S.G.Hide(); }
        }

        void RfFree2009(RfPiece2009 p)
        {
            var S = p.S; if (S == null) return; p.S = null; if (S.a) S.a.enabled = false; if (S.b) S.b.enabled = false; if (S.G != null) S.G.Hide(); _rfFree2009.Push(S);
        }
        /// <summary>Everything the piece's image depends on this frame (the shaders' time terms are stepped), so an unchanged key = the same pixels as last frame. Dust always redraws.</summary>
        static long RfKey2009(RfPiece2009 p)
        {
            float t = p.t, L = Mathf.Max(p.L, 0.001f); long vis = t >= 0f && t <= L ? 1 : 0;
            if (p.k == RfK2009.Echo)
            {
                var h = p.h; float hold = Mathf.Clamp(h.HoldS, 0f, L - 0.001f);
                long st = (long)Mathf.Min(Mathf.Floor(Mathf.Clamp01((t - hold) / Mathf.Max(L - hold, 0.001f)) * h.Steps), Mathf.Max(h.Steps - 1f, 0f));
                return vis | (st + 1) << 2;
            }
            if (p.k == RfK2009.Dust) return long.MinValue + 1 + Time.frameCount; // never equal to the last frame's
            var g = p.g;
            long grow = (long)Mathf.Floor(Mathf.Clamp01(t / Mathf.Max(g.InS, 0.001f)) * 10f + 0.0001f), left = (long)Mathf.Ceil(Mathf.Clamp01((L - t) / Mathf.Max(g.OutS, 0.001f)) * Mathf.Max(g.OutSteps, 1f) - 0.0001f);
            long glowOn = t <= g.GlowHitS ? 1 : 0, len = (long)Mathf.Round(g.Length * 64f);
            return vis | glowOn << 1 | grow << 2 | left << 8 | len << 16;
        }
        // t2012 GPU path: HFX RollFX_Ground / RollFX_Dust / RollFX_Ghost on a quad with the live values in a MaterialPropertyBlock. false = CPU port.
        static Texture2D RfMaskTex2012(string n) { try { return RollFx2009Art.LoadTex(n); } catch (Exception) { return null; } }
        static Texture2D _rfKickT2012, _rfSkidT2012, _rfTouchT2012, _rfPuffT2012; static bool _rfTexTried2012;
        static Texture2D RfTex2012(RfK2009 k)
        {
            if (!_rfTexTried2012) { _rfTexTried2012 = true; _rfKickT2012 = RfMaskTex2012("RG_Kick"); _rfSkidT2012 = RfMaskTex2012("RG_Skid"); _rfTouchT2012 = RfMaskTex2012("RG_Touch"); _rfPuffT2012 = RfMaskTex2012("RD_Puff"); }
            return k == RfK2009.Kick ? _rfKickT2012 : k == RfK2009.Touch ? _rfTouchT2012 : k == RfK2009.Streak ? _rfSkidT2012 : _rfPuffT2012;
        }
        bool RfGpuDraw2012(RfSlot2009 S, RfPiece2009 p)
        {
            bool ground = p.k == RfK2009.Kick || p.k == RfK2009.Streak || p.k == RfK2009.Touch;
            Material[] pair = ground ? FxGpu2012.Pair("roll:ground", "RollFX_Ground", "Hellord/Roll/Ground", FxGpu2012.Blend2012.Mul)
                : p.k == RfK2009.Dust ? FxGpu2012.Pair("roll:dust", "RollFX_Dust", "Hellord/Roll/Dust", FxGpu2012.Blend2012.Alpha)
                : FxGpu2012.Pair("roll:ghost", "RollFX_Ghost", "Hellord/Roll/Ghost", FxGpu2012.Blend2012.Alpha);
            if (pair == null) return false;
            // t2013: west echoes use RollFX_Ghost _FlipX on the normal sheet (no CPU fallback)
            int ox = Mathf.FloorToInt(p.o.x * HArt.PPU + 0.5f), oy = Mathf.FloorToInt(p.o.y * HArt.PPU + 0.5f), x0, y0, x1, y1;
            if (ground && p.g.Shape > 0.5f)
            {
                float ca = Mathf.Cos(p.ang), sa = Mathf.Sin(p.ang), Lx = p.g.Length + 2f, hw = p.g.HalfW + 2f, mnx = 1e9f, mny = 1e9f, mxx = -1e9f, mxy = -1e9f;
                for (int c = 0; c < 4; c++) { float lx = (c & 1) == 0 ? -2f : Lx, ly = (c & 2) == 0 ? -hw : hw, wx = lx * ca - ly * sa, wy = lx * sa + ly * ca; mnx = Mathf.Min(mnx, wx); mxx = Mathf.Max(mxx, wx); mny = Mathf.Min(mny, wy); mxy = Mathf.Max(mxy, wy); }
                x0 = Mathf.FloorToInt(mnx) - 1; x1 = Mathf.CeilToInt(mxx) + 1; y0 = Mathf.FloorToInt(mny) - 1; y1 = Mathf.CeilToInt(mxy) + 1;
                if (p.g.Length < 0.5f) { if (S.G != null) S.G.Hide(); return true; }
            }
            else if (ground) { int e = Mathf.CeilToInt(p.g.Radius) + 2; x0 = -e; x1 = e; y0 = -e; y1 = e; }
            else if (p.k == RfK2009.Echo) { var h = p.h; int xr = Mathf.CeilToInt(Mathf.Max(h.Pivot.x, h.Frame.z - h.Pivot.x)) + 2; x0 = -xr; x1 = xr; y0 = Mathf.FloorToInt(h.Pivot.y - h.Frame.w) - 2; y1 = Mathf.CeilToInt(h.Pivot.y) + 2; }
            else { var d = p.d; float R = Mathf.Max(0.5f * d.Speed * d.FlightS, d.PuffDist) + 6f; x0 = -Mathf.CeilToInt(R); x1 = -x0; y0 = -Mathf.CeilToInt(R * d.SqY) - 3; y1 = Mathf.CeilToInt(R * d.SqY + d.Lift + d.PuffRise) + 6; }
            int w = x1 - x0, hh = y1 - y0; if (w <= 0 || hh <= 0 || w > 512 || hh > 512) { if (S.G != null) S.G.Hide(); return true; }
            if (S.G == null) S.G = new FxGpuPiece2012();
            if (S.G.a == null) { if (_rfRoot2009 == null) _rfRoot2009 = new GameObject("FX2009_Roll").transform; FxGpu2012.Ensure(S.G, _rfRoot2009); }
            var mp = S.G.mpb; mp.Clear();
            mp.SetVector("_Origin", new Vector4(p.o.x, p.o.y, 0, 0)); mp.SetFloat("_TellT", p.t); mp.SetFloat("_TellLen", p.L); mp.SetFloat("_Angle", p.ang);
            if (ground)
            {
                FxGpuRoll2012.Ground(mp, p.g); var tx = RfTex2012(p.k); if (tx != null) mp.SetTexture("_MatTex", tx);
            }
            else if (p.k == RfK2009.Dust) { FxGpuRoll2012.Dust(mp, p.d); var tx = RfTex2012(RfK2009.Dust); if (tx != null) mp.SetTexture("_PuffTex", tx); }
            else { FxGpuRoll2012.Ghost(mp, p.h); if (p.sheetTex != null) mp.SetTexture("_MainTex", p.sheetTex); mp.SetFloat("_FlipX", p.flip ? 1f : 0f); } // t2013: bind the normal sheet, _FlipX mirrors west echoes
            bool glow = ground || (p.k == RfK2009.Dust && p.d.Ember > 0f);
            FxGpu2012.Place(S.G.a, ox, oy, x0, y0, x1, y1, p.order); S.G.a.sharedMaterial = pair[0]; S.G.a.SetPropertyBlock(mp);
            FxGpu2012.Place(S.G.b, ox, oy, x0, y0, x1, y1, p.order + 1); S.G.b.sharedMaterial = pair[1]; S.G.b.SetPropertyBlock(mp); S.G.b.enabled = glow;
            return true;
        }
        void RfDraw2009(RfSlot2009 S, RfPiece2009 p)
        {
            if (FxGpu2012.On && RfGpuDraw2012(S, p)) { p.key = long.MinValue; if (S.a) S.a.enabled = false; if (S.b) S.b.enabled = false; return; } // t2012
            if (S.G != null) S.G.Hide();
            long key = RfKey2009(p); if (key == p.key && S.a != null) return; p.key = key; // same image as last frame: the slot keeps it
            int ox = Mathf.FloorToInt(p.o.x * HArt.PPU + 0.5f), oy = Mathf.FloorToInt(p.o.y * HArt.PPU + 0.5f), x0, y0, x1, y1;
            bool ground = p.k == RfK2009.Kick || p.k == RfK2009.Streak || p.k == RfK2009.Touch, glow = ground || (p.k == RfK2009.Dust && p.d.Ember > 0f);
            if (ground && p.g.Shape > 0.5f)
            {   // streak: the rotated [0, Length] x [-HalfW, HalfW] box
                float ca = Mathf.Cos(p.ang), sa = Mathf.Sin(p.ang), Lx = p.g.Length + 2f, hw = p.g.HalfW + 2f, mnx = 1e9f, mny = 1e9f, mxx = -1e9f, mxy = -1e9f;
                for (int c = 0; c < 4; c++) { float lx = (c & 1) == 0 ? -2f : Lx, ly = (c & 2) == 0 ? -hw : hw, wx = lx * ca - ly * sa, wy = lx * sa + ly * ca; mnx = Mathf.Min(mnx, wx); mxx = Mathf.Max(mxx, wx); mny = Mathf.Min(mny, wy); mxy = Mathf.Max(mxy, wy); }
                x0 = Mathf.FloorToInt(mnx) - 1; x1 = Mathf.CeilToInt(mxx) + 1; y0 = Mathf.FloorToInt(mny) - 1; y1 = Mathf.CeilToInt(mxy) + 1;
                if (p.g.Length < 0.5f) { if (S.a) S.a.enabled = false; if (S.b) S.b.enabled = false; return; }
            }
            else if (ground) { int e = Mathf.CeilToInt(p.g.Radius) + 2; x0 = -e; x1 = e; y0 = -e; y1 = e; }
            else if (p.k == RfK2009.Echo) { var h = p.h; int xr = Mathf.CeilToInt(Mathf.Max(h.Pivot.x, h.Frame.z - h.Pivot.x)) + 2; x0 = -xr; x1 = xr; y0 = Mathf.FloorToInt(h.Pivot.y - h.Frame.w) - 2; y1 = Mathf.CeilToInt(h.Pivot.y) + 2; }
            else { var d = p.d; float R = Mathf.Max(0.5f * d.Speed * d.FlightS, d.PuffDist) + 6f; x0 = -Mathf.CeilToInt(R); x1 = -x0; y0 = -Mathf.CeilToInt(R * d.SqY) - 3; y1 = Mathf.CeilToInt(R * d.SqY + d.Lift + d.PuffRise) + 6; }
            int w = x1 - x0, hh = y1 - y0; if (w <= 0 || hh <= 0 || w > 512 || hh > 512) { if (S.a) S.a.enabled = false; if (S.b) S.b.enabled = false; return; }
            if (S.ta == null || S.cw < w || S.ch < hh)
            {
                int cw = Mathf.Max(8, (w + 7) & ~7, S.cw), ch = Mathf.Max(8, (hh + 7) & ~7, S.ch);
                if (S.a != null) { if (S.a.sprite) Destroy(S.a.sprite); if (S.b.sprite) Destroy(S.b.sprite); S.a.sprite = null; S.b.sprite = null; } // t2011: the old sprites went with their textures (leak)
                if (S.ta) { Destroy(S.ta); Destroy(S.tb); }
                S.ta = new Texture2D(cw, ch, TextureFormat.RGBA32, false, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "fx2009_a" };
                S.tb = new Texture2D(cw, ch, TextureFormat.RGBA32, false, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "fx2009_b" };
                S.pa = new Color32[cw * ch]; S.pb = new Color32[cw * ch]; S.cw = cw; S.ch = ch;
                if (S.a == null)
                {
                    Fx02InitMats(); if (_rfRoot2009 == null) _rfRoot2009 = new GameObject("FX2009_Roll").transform;
                    var ga = new GameObject("fx2009_a"); ga.transform.SetParent(_rfRoot2009, false); S.a = ga.AddComponent<SpriteRenderer>();
                    var gb = new GameObject("fx2009_b"); gb.transform.SetParent(_rfRoot2009, false); S.b = gb.AddComponent<SpriteRenderer>();
                }
                S.a.sprite = Sprite.Create(S.ta, new Rect(0, 0, cw, ch), Vector2.zero, HArt.PPU, 0, SpriteMeshType.FullRect);
                S.b.sprite = Sprite.Create(S.tb, new Rect(0, 0, cw, ch), Vector2.zero, HArt.PPU, 0, SpriteMeshType.FullRect);
            }
            Fx02InitMats();
            var neutral = ground ? Fx2002.Neutral : default(Color32);
            for (int i = 0; i < S.pa.Length; i++) { S.pa[i] = neutral; S.pb[i] = default; }
            switch (p.k)
            {
                case RfK2009.Kick: case RfK2009.Streak: case RfK2009.Touch:
                    RollFxPort.RasterGround(p.g, p.t, p.L, p.ang, ox, oy, x0, y0, x1, y1, S.pa, S.pb, S.cw, _rfEnc2009, Fx2002.Neutral); break;
                case RfK2009.Dust:
                    RollFx2009Art.RasterDustFast(p.d, p.t, p.L, p.ang, ox, oy, x0, y0, x1, y1, S.pa, glow ? S.pb : null, S.cw); break;
                default:
                    RollFx2009Art.RasterGhostFast(p.h, p.t, p.L, p.flip, ox, oy, x0, y0, x1, y1, S.pa, S.cw, ref p.grid, ref p.gx0, ref p.gy0, ref p.gw);
                    break;
            }
            if (ground && _fx02Mul == null)
            {   // fallback without Hellord/LightOverlay (as Fx02Draw): darken only
                for (int i = 0; i < S.pa.Length; i++) { var c = S.pa[i]; float f = 2f * (Fx2002.Lin(c.r / 255f) + Fx2002.Lin(c.g / 255f) + Fx2002.Lin(c.b / 255f)) / 3f; S.pa[i] = f < 0.995f ? new Color32(0, 0, 0, (byte)Mathf.Clamp(Mathf.RoundToInt((1f - f) * 255f), 0, 255)) : default; }
            }
            S.ta.SetPixels32(S.pa); S.ta.Apply(false, false);
            if (glow) { S.tb.SetPixels32(S.pb); S.tb.Apply(false, false); }
            S.a.sharedMaterial = ground ? (_fx02Mul != null ? _fx02Mul : _fx02Alpha) : _fx02Alpha; S.b.sharedMaterial = _fx02Add != null ? _fx02Add : _fx02Alpha;
            var pos = new Vector3((ox + x0) / (float)HArt.PPU, (oy + y0) / (float)HArt.PPU, 0f);
            S.a.transform.position = pos; S.b.transform.position = pos; S.a.sortingOrder = p.order; S.b.sortingOrder = p.order + 1; S.a.color = Color.white; S.b.color = Color.white;
            S.a.enabled = true; S.b.enabled = glow;
        }
    }
}
