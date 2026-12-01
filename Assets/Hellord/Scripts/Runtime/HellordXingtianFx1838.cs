using PixelFXPack;
using System.Collections.Generic;
using UnityEngine;

namespace Hellord
{
    // =====================================================================================================================
    //  t1838 XINGTIAN KIT FX - Hellord FX v5 delivery (hand-drawn flipbooks + the one Hellord/Xingtian/Flip shader) wired per
    //  Art/fx_xingtian_kit/preview/WIRE_READY.md (per-skill table). Materials: Resources/XingtianFX/Materials/XTFX5_*.mat (+ _Glow twin at sorting +1).
    //  Every radius / length / duration is the live skill field (x 16 px, the same ZkR1651 / tuning value the hit test reads, never a copy); the rects are the
    //  art's own boxes (px, relative to _Origin) scaled by _Radius / _RefR (and _GroundSq / _ArtSq in y) like HOOKS says.
    //  Sorting tiers: ground = FbGround + YSort + 40, ysort = in front of the sprite (hero: ZhHeroOrd + 2), ysort_back = behind it (-2), over = YSort + 80,
    //  Mark = max(over, HordeFX.numberSortingOrder + xtFxMarkAboveNum1838). _GroundSq = HellFX.GroundYSquash (0.6) on every quad (the material default is 1).
    //  Glow twins are capped (xtFxGlowCap1838 / xtFxGlowGain1838) and kit hits flash blood-tinted (xtFxFlash1838). Placeholders in HellordXingtian1838.cs draw only when the v5 materials are missing.
    // =====================================================================================================================
    public partial class HellordGame
    {
        const int XtTG = 0, XtTY = 1, XtTO = 2, XtTS = 3, XtTB = 4; // tiers: ground / ysort (front) / over / screen / ysort_back
        class XtH { public string mat; public Vector2 p, off; public Enemy e; public bool hero; public Vector4 rc; public int tier, ordMin = int.MinValue, ordExact = int.MinValue; public float t, life, delay, seed, endAt = -1f; public System.Func<XtH, ZP[]> ps; }
        readonly List<XtH> _xtH1838 = new List<XtH>();
        [System.NonSerialized] public int XtHDraws1838; // probe: HFX quads drawn (base, glow not counted)
        [System.NonSerialized] public readonly Dictionary<string, int> XtHByMat1838 = new Dictionary<string, int>(); // probe: draws per material
        [System.NonSerialized] public readonly Dictionary<string, Vector4> XtHLast1838 = new Dictionary<string, Vector4>(); // probe: mat -> live px sizes last drawn (_Radius, _Length, _Width, _ROut or _Reach; -1 = not set)
        [System.NonSerialized] public readonly Dictionary<string, Vector2> XtHPivotLast1838 = new Dictionary<string, Vector2>(); // probe: mat -> pivot last drawn
        [System.NonSerialized] public readonly Dictionary<string, Dictionary<string, float>> XtHParams1838 = new Dictionary<string, Dictionary<string, float>>(); // probe (only while XtProbeOn1838): mat -> last MPB floats drawn
        [System.NonSerialized] public readonly Dictionary<string, Vector4> XtHRect1838 = new Dictionary<string, Vector4>(); // probe: mat -> last local rect drawn
        [System.NonSerialized] public readonly Dictionary<string, int> XtHOrder1838 = new Dictionary<string, int>(); // probe: mat -> last sorting order drawn (base quad)
        [System.NonSerialized] public int XtHSpires1838, XtHitStops1838, XtShakes1838; // probes: spire quads drawn, hit-stops requested, shakes requested
        [System.NonSerialized] public readonly Dictionary<string, float> XtHCountMin1838 = new Dictionary<string, float>(); // probe: mat -> smallest _Count ever passed (0 would draw a full crown in ring mode)
        float _xtMarkAt1838, _xtDanceAt1838, _xtGuardAt1838, _xtFuryAt1838, _xtFightAt1838, _xtPayTotal1838, _xtPayAt1838, _xtPayPoolAt1838 = -1f; bool _xtGuardAbs1838, _xtGuardWas1838, _xtDanceWas1838, _xtFightWas1838; int _xtWhirlN1838; XtH _xtLeapAxe1838;
        readonly List<Vector3> _xtHist1838 = new List<Vector3>(); // (runTime, x, y) of the hero while Dance runs (the echo reads 0.12 s ago)
        /// <summary>True when the HFX v5 kit materials are installed and the FX switch is on (else the placeholders draw).</summary>
        bool XtHfx1838 => TZ != null && TZ.xtFx1838 && XtFxMat1838("XTFX5_Shield") != null && XtFxMat1838("XTFX5_LeapImpact") != null;
        static bool IsXtSkill1838(SkillInst s) => s != null && s.def != null && s.def.id >= SkillId.XtShieldStampede && s.def.id <= SkillId.XtMountainSplitter;
        bool _xtKitHit1838;
        /// <summary>Damage(): a kit hit skips the white sprite flash (HOOKS.md flash cap); XtPostHit1838 plays the blood-tinted flash instead.</summary>
        bool XtNoBlob1838(Enemy e) { bool b = _xtKitHit1838; _xtKitHit1838 = false; if (b) XtKitFlash1838(e); return b; }
        [System.NonSerialized] public int XtFlashes1838; // probe: blood-tinted kit hit flashes
        void XtKitFlash1838(Enemy e) { var T = TZ; XtFlashes1838++; if (e != null && e.alive) Tint948(e, T.xtFxFlash1838, T.xtFxFlashS1838, T.xtFxFlashCol1838); }

        static float XPx(float u) => u * 16f;
        static Vector4 XtV4(float l, float b, float w, float h) => new Vector4(l, b, w, h);
        /// <summary>Mark glyph rect (HOOKS v5 (-23,-2,46,64) relative to the head point) from the tuning fields.</summary>
        Vector4 XtMarkRc1838() { var T = TZ; return XtV4(-T.xtFxMarkHalfW1838, -T.xtFxMarkBot1838, 2f * T.xtFxMarkHalfW1838, T.xtFxMarkH1838); }
        /// <summary>Sorting order of the Mark glyph + pips: over the sprites AND at least xtFxMarkAboveNum1838 above the floating damage number layer.</summary>
        int XtMarkOrd1838(Vector2 p) => Mathf.Max(XtHOrd1838(XtTO, p, false), HordeFX.I.numberSortingOrder + TZ.xtFxMarkAboveNum1838);
        static Vector4 XtRcR(float rPx, float pad) => new Vector4(-(rPx + pad), -(rPx + pad), 2f * (rPx + pad), 2f * (rPx + pad));
        /// <summary>HOOKS v5: a rect drawn at the default radius (_RefR) scales with the live radius in x and y, and by _GroundSq / _ArtSq in y for ground art (both read from the material).</summary>
        Vector4 XtScRc(string mat, Vector4 rc, float rPx)
        {
            var m = XtFxMat1838(mat); float refR = m != null && m.HasProperty("_RefR") ? m.GetFloat("_RefR") : 0f, art = m != null && m.HasProperty("_ArtSq") ? m.GetFloat("_ArtSq") : 0f;
            float sx = refR > 0f ? rPx / refR : 1f, sy = sx * (art > 0f ? XtSq1838 / art : 1f);
            return new Vector4(Mathf.Floor(rc.x * sx), Mathf.Floor(rc.y * sy), Mathf.Ceil(rc.z * sx) + 1f, Mathf.Ceil(rc.w * sy) + 1f);
        }
        /// <summary>Axis-aligned cover of a local rect (l, b, w, h) rotated by ang around the pivot (the FX quads are not rotated; the shader rotates).</summary>
        static Vector4 XtRcRot(float l, float b, float w, float h, float ang)
        {
            float c = Mathf.Cos(ang), s = Mathf.Sin(ang); float x0 = 1e9f, y0 = 1e9f, x1 = -1e9f, y1 = -1e9f;
            for (int i = 0; i < 4; i++) { float x = (i & 1) == 0 ? l : l + w, y = (i & 2) == 0 ? b : b + h; float wx = c * x - s * y, wy = s * x + c * y; x0 = Mathf.Min(x0, wx); y0 = Mathf.Min(y0, wy); x1 = Mathf.Max(x1, wx); y1 = Mathf.Max(y1, wy); }
            return new Vector4(Mathf.Floor(x0), Mathf.Floor(y0), Mathf.Ceil(x1 - x0) + 1f, Mathf.Ceil(y1 - y0) + 1f);
        }
        static float XtFadeIn(float t, float t0, float dur) => dur <= 0f ? (t >= t0 ? 1f : 0f) : Mathf.Clamp01((t - t0) / dur);
        int XtHOrd1838(int tier, Vector2 p, bool hero) => tier == XtTG ? FbGround + YSort(p.y) + 40 : tier == XtTY ? (hero ? ZhHeroOrd1625 + 2 : YSort(p.y) + 2) : tier == XtTB ? (hero ? ZhHeroOrd1625 - 2 : YSort(p.y) - 2) : tier == XtTO ? YSort(p.y) + 80 : 32000;
        float XtSeed1838() => Mathf.Repeat(0.137f * XtCasts1838 + 0.61f, 1f);
        float XtHeadPx1838(Enemy e) => e == null ? 36f : Mathf.Max(16f, XPx(e.boss ? BossHeadY : e.hitY * 1.8f));

        // ---------------------------------------------------------------- cosmetic game-side juice (existing HitStop / ScreenShake only; no knockback, no gameplay numbers)
        void XtHitStop1838(float s) { if (s <= 0f) return; XtHitStops1838++; var T = TZ; if (T != null && T.xtFxHitStop1838 && !HitStop.Active) HitStop.Play(s); }
        void XtShake1838(Vector2 ps) { if (ps.x <= 0f) return; XtShakes1838++; ScreenShake.Add(ps.x, ps.y); }

        XtH XtHAdd1838(string mat, Vector2 p, Vector4 rc, int tier, float life, System.Func<XtH, ZP[]> ps, Enemy e = null, bool hero = false, Vector2 off = default, float delay = 0f)
        {
            if (!XtHfx1838 || XtFxMat1838(mat) == null) return null;
            var o = new XtH { mat = mat, p = p, rc = rc, tier = tier, life = Mathf.Max(0.02f, life), ps = ps, e = e, hero = hero, off = off, delay = delay, seed = XtSeed1838() }; _xtH1838.Add(o); return o;
        }
        Vector2 XtHPivot1838(XtH o) => o.hero ? _heroPos + o.off : o.e != null ? o.e.pos + o.off : o.p + o.off;
        /// <summary>One base quad + its glow twin. _GroundSq (HellFX.GroundYSquash) goes on every quad; glow cap / gain are clamped to the flash-cap note.</summary>
        bool XtHQuad1838(string mat, Vector2 pivot, Vector4 rc, int order, float fxTime, float seed, ZP[] ps)
        {
            if (!XtFxLive1838(mat)) return false; var m = XtFxMat1838(mat); var T = TZ;
            var list = new List<ZP>(ps != null ? ps.Length + 3 : 3); if (ps != null) list.AddRange(ps);
            if (m.HasProperty("_GroundSq")) list.Add(ZP.F("_GroundSq", XtSq1838));
            var arr = list.ToArray();
            if (XtProbeOn1838) { if (!XtHParams1838.TryGetValue(mat, out var pd)) XtHParams1838[mat] = pd = new Dictionary<string, float>(); foreach (var z in arr) { pd[z.n] = z.v.x; if (z.n == "_Count") XtHCountMin1838[mat] = XtHCountMin1838.TryGetValue(mat, out float cm) ? Mathf.Min(cm, z.v.x) : z.v.x; } pd["_FxTime"] = fxTime; XtHRect1838[mat] = rc; XtHOrder1838[mat] = order; }
            ZhFxQuad1625(m, pivot, rc.x, rc.y, rc.z, rc.w, order, fxTime, seed, arr);
            XtHDraws1838++; XtHByMat1838.TryGetValue(mat, out int n); XtHByMat1838[mat] = n + 1; XtFxShader1838++;
            { Vector4 sz = new Vector4(-1, -1, -1, -1); foreach (var z in arr) { if (z.n == "_Radius") sz.x = z.v.x; else if (z.n == "_Length") sz.y = z.v.x; else if (z.n == "_Width") sz.z = z.v.x; else if (z.n == "_ROut" || z.n == "_Reach" && sz.w < 0f) sz.w = z.v.x; } XtHLast1838[mat] = sz; XtHPivotLast1838[mat] = pivot; }
            var g = XtFxMat1838(mat + "_Glow");
            if (g != null)
            {
                list.Add(ZP.F("_GlowCap", Mathf.Min(g.HasProperty("_GlowCap") ? g.GetFloat("_GlowCap") : 1f, T.xtFxGlowCap1838)));
                list.Add(ZP.F("_GlowGain", Mathf.Min(g.HasProperty("_GlowGain") ? g.GetFloat("_GlowGain") : 1f, T.xtFxGlowGain1838)));
                ZhFxQuad1625(g, pivot, rc.x, rc.y, rc.z, rc.w, order + 1, fxTime, seed, list.ToArray());
            }
            return true;
        }
        void XtHTick1838(float dt)
        {
            for (int i = _xtH1838.Count - 1; i >= 0; i--)
            {
                var o = _xtH1838[i]; if (o.delay > 0f) { o.delay -= dt; continue; }
                o.t += dt; if (o.t >= o.life || (o.e != null && !o.e.alive)) { _xtH1838.RemoveAt(i); continue; }
                Vector2 pv = XtHPivot1838(o); var ps = o.ps != null ? o.ps(o) : null;
                XtHQuad1838(o.mat, pv, o.rc, o.ordExact != int.MinValue ? o.ordExact : Mathf.Max(XtHOrd1838(o.tier, o.hero || o.e != null ? pv : o.p, o.hero), o.ordMin), o.t, o.seed, ps);
            }
        }
        void ClearXtH1838()
        {
            _xtH1838.Clear(); _xtLeapAxe1838 = null; _xtWhirlN1838 = 0; _xtGuardWas1838 = _xtDanceWas1838 = _xtFightWas1838 = false; _xtPayTotal1838 = 0f; _xtPayPoolAt1838 = -1f; _xtHist1838.Clear();
            if (_en != null) foreach (var e in _en) if (e != null && e.xtTint1838) { e.xtTint1838 = false; if (e.sr != null) e.sr.color = Color.white; }
        }
        /// <summary>Called right after the hero colour is set each frame: Fury / Fight On multiply (HOOKS: SpriteRenderer.color, not a shader).</summary>
        void XtHeroTint1838()
        {
            if (!XtOn1838 || !XtHfx1838 || _heroBase == null) return; var T = TZ; Color m;
            if (_xtFuryUntil1838 > runTime) m = T.xtFuryTint1838; else if (_xtFightUntil1838 > runTime) m = T.xtFightTint1838; else return;
            var c = _heroBase.color; var t = new Color(Mathf.Min(1f, c.r * m.r), Mathf.Min(1f, c.g * m.g), Mathf.Min(1f, c.b * m.b), c.a);
            _heroBase.color = t; foreach (var l in _heroLayers) l.sr.color = t;
        }
        /// <summary>A hero-follow quad that keeps its flipbook clock (elapsed) and dithers out over dur (the buff / guard ended early).</summary>
        void XtHDissolve1838(string mat, int tier, Vector4 rc, float elapsed, float dur, ZP[] extra = null)
        {
            var o = XtHAdd1838(mat, _heroPos, rc, tier, elapsed + dur + 0.02f, null, null, true); if (o == null) return; o.t = elapsed;
            o.ps = q => { var l = new List<ZP>(); if (extra != null) l.AddRange(extra); l.Add(ZP.F("_Fade", XtFadeIn(q.t, elapsed, dur))); return l.ToArray(); };
        }

        // ---------------------------------------------------------------- demon pips + hit burst
        /// <summary>HitBurst: struck demon feet + 4 px toward the fling + (0,10), 0.55 s, over (HOOKS v5 Stampede / Whirl).</summary>
        void XtHBurst1838(Vector2 feet, Vector2 dir)
        {
            Vector2 d = dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector2.right; float ang = Mathf.Atan2(d.y, d.x);
            XtHAdd1838("XTFX5_HitBurst", feet + d * (4f / 16f) + Vector2.up * (10f / 16f), XtV4(-33, -16, 66, 58), XtTO, 0.55f, o => new[] { ZP.F("_Angle", ang) });
        }
        /// <summary>StaggerPip: demon feet + (0, head - 6) (imp 30), follows it, for the stagger.</summary>
        void XtHStagger1838(Enemy e, float life)
        {
            if (e == null) return; float head = XtHeadPx1838(e), lf = Mathf.Max(0.2f, life);
            XtHAdd1838("XTFX5_StaggerPip", e.pos, XtV4(-13, -2, 26, 18), XtTO, lf, o => new[] { ZP.V("_AutoFade", new Vector2(lf - 0.12f, 0.12f)) }, e, false, Vector2.up * ((head - 6f) / 16f));
        }
        /// <summary>StunPip: stunned demon feet + (0, head + 2), from when the shock reaches it (0.28 s x dist / R), for the stun.</summary>
        void XtHStun1838(Enemy e, float life, float reach01)
        {
            if (e == null) return; float head = XtHeadPx1838(e), lf = Mathf.Max(0.2f, life);
            XtHAdd1838("XTFX5_StunPip", e.pos, XtV4(-13, -2, 26, 16), XtTO, lf, o => new[] { ZP.V("_AutoFade", new Vector2(lf - 0.12f, 0.12f)) }, e, false, Vector2.up * ((head + 2f) / 16f), 0.28f * Mathf.Clamp01(reach01));
        }

        // ---------------------------------------------------------------- SPACE
        /// <summary>Shield Stampede: Shield (hero follow, ysort, 8 aims) appears 0.12 s, rushes, dissolves 0.22 s after the dash; PathDust along the dash bbox from the start (~2 s).</summary>
        void XtHStampede1838(Vector2 a, Vector2 dir, float lenU, float wU, float dashT)
        {
            float ang = Mathf.Atan2(dir.y, dir.x), Lp = XPx(lenU), Wp = XPx(wU), dash = Mathf.Max(0.1f, dashT); float dx = Mathf.Cos(ang) * Lp, dy = Mathf.Sin(ang) * Lp;
            XtHAdd1838("XTFX5_Shield", a, XtV4(-64, -30, 128, 96), XtTY, dash + 0.22f + 0.04f, o => new[] { ZP.F("_Angle", ang), ZP.F("_Fade", XtFadeIn(o.t, dash, 0.22f)) }, null, true);
            XtHAdd1838("XTFX5_PathDust", a, XtV4(Mathf.Min(0f, dx) - 16f, Mathf.Min(0f, dy) - 22f, Mathf.Abs(dx) + 32f, Mathf.Abs(dy) + 62f), XtTG, 2.05f, o => new[] { ZP.F("_Angle", ang), ZP.F("_Length", Lp), ZP.F("_Width", Wp), ZP.F("_DashDur", dash), ZP.F("_Fade", XtFadeIn(o.t, 1.4f, 0.6f)) });
        }
        /// <summary>Earthshaker Leap take-off: LeapKick at the take-off feet (0.4 s) and the LeapAxe armed for the landing (starts 1/15 s before the land; re-aimed at the real landing in XtHSlam).</summary>
        void XtHLeapStart1838(Vector2 a, Vector2 dir, float distU, float dashT)
        {
            float ang = Mathf.Atan2(dir.y, dir.x); Vector2 axeOff = new Vector2(6f * Mathf.Cos(ang), -2f) / 16f;
            XtHAdd1838("XTFX5_LeapKick", a, XtV4(-25, -11, 50, 34), XtTG, 0.45f, o => new[] { ZP.F("_Angle", ang) });
            _xtLeapAxe1838 = XtHAdd1838("XTFX5_LeapAxe", a + dir.normalized * distU + axeOff, XtV4(-88, -16, 176, 114), XtTY, 1.7f, o => new[] { ZP.F("_Angle", ang) }, null, false, Vector2.zero, Mathf.Max(0f, dashT - 1f / 15f));
        }
        /// <summary>Slam land (Leap or Heaven-Cleaver): Impact / Ground + Debris at the live radius, SlamCrack at 0.8 R with _OutroT from the real erupt (eruptDelayS1567).</summary>
        void XtHSlam1838(Vector2 at, float rU, float aimAng, bool cleaver)
        {
            float R = XPx(rU), er = HellordTuning.I.eruptDelayS1567; string g = cleaver ? "XTFX5_CleaverGround" : "XTFX5_LeapImpact", d = cleaver ? "XTFX5_CleaverDebris" : "XTFX5_LeapDebris"; Vector4 rc = cleaver ? XtV4(-114, -68, 228, 140) : XtV4(-65, -39, 131, 90);
            if (!cleaver && _xtLeapAxe1838 != null) _xtLeapAxe1838.p = at + new Vector2(6f * Mathf.Cos(aimAng), -2f) / 16f; // the real landing (walls can shorten the leap)
            XtHAdd1838(g, at, XtScRc(g, rc, R), XtTG, cleaver ? 1.5f : 2.2f, o => new[] { ZP.F("_Radius", R), ZP.F("_Angle", aimAng) });
            XtHAdd1838(d, at, XtScRc(d, rc, R), XtTO, cleaver ? 1.0f : 0.95f, o => new[] { ZP.F("_Radius", R), ZP.F("_Angle", aimAng) });
            float cr = R * 0.8f; XtHAdd1838("XTFX5_SlamCrack", at, XtScRc("XTFX5_SlamCrack", XtV4(-57, -35, 114, 74), cr), XtTG, er + 1.0f, o => new[] { ZP.F("_Radius", cr), ZP.F("_OutroT", o.t >= er ? o.t - er : -1f), ZP.F("_Fade", XtFadeIn(o.t, er + 0.7f, 0.3f)) });
        }
        /// <summary>Whirling Dance Step: check 1 spawns Whirl (front) + WhirlBack (behind), hero follow, 0.65 s self-dissolving at the live radius; each check leaves a WhirlScuff at the hero's feet.</summary>
        void XtHWhirl1838(float rU, Vector2 dir)
        {
            float R = XPx(rU); bool first = _xtWhirlN1838 == 0;
            if (first)
            {
                _xtWhirlN1838 = 1;
                XtHAdd1838("XTFX5_Whirl", _heroPos, XtScRc("XTFX5_Whirl", XtV4(-74, -32, 148, 116), R), XtTY, 0.7f, o => new[] { ZP.F("_Radius", R) }, null, true);
                XtHAdd1838("XTFX5_WhirlBack", _heroPos, XtScRc("XTFX5_WhirlBack", XtV4(-74, -32, 148, 116), R), XtTB, 0.7f, o => new[] { ZP.F("_Radius", R) }, null, true);
            }
            else _xtWhirlN1838 = 0;
            XtHAdd1838("XTFX5_WhirlScuff", _heroPos, XtV4(-37, -19, 74, 42), XtTG, 0.5f, null);
        }
        /// <summary>Gan Shield Guard: Guard (hero follow, ysort; aims in the north half sort behind the hero) + the ground GuardTick ring (live arc) for the guard life; a short dissolve when it ends.</summary>
        void XtHGuardFrame1838()
        {
            var T = TZ; bool up = _xtGuardT1838 > 0f; float ang = XtAimAng1838(); bool north = Mathf.Sin(ang) > 0.38f; float tr = T.xtFxGuardTickR1838; float k = tr / 40f;
            Vector4 rg = XtV4(-65, -29, 130, 114), rt = XtV4(-62f * k, -44f * k, 124f * k, 88f * k);
            if (up && !_xtGuardWas1838) { _xtGuardAt1838 = runTime; _xtGuardAbs1838 = false; }
            if (!up && _xtGuardWas1838)
            {
                float el = runTime - _xtGuardAt1838, a0 = ang;
                XtHDissolve1838("XTFX5_Guard", north ? XtTB : XtTY, rg, el, 0.2f, new[] { ZP.F("_Angle", a0) });
                XtHDissolve1838("XTFX5_GuardTick", XtTG, rt, el, 0.2f, new[] { ZP.F("_Angle", a0), ZP.F("_Arc", T.xtGuardArc1838), ZP.F("_Radius", tr) });
            }
            _xtGuardWas1838 = up; if (!up) return;
            float t = runTime - _xtGuardAt1838;
            XtHQuad1838("XTFX5_Guard", _heroPos, rg, XtHOrd1838(north ? XtTB : XtTY, _heroPos, true), t, XtSeed1838(), new[] { ZP.F("_Angle", ang) });
            XtHQuad1838("XTFX5_GuardTick", _heroPos, rt, XtHOrd1838(XtTG, _heroPos, true), t, XtSeed1838(), new[] { ZP.F("_Angle", ang), ZP.F("_Arc", T.xtGuardArc1838), ZP.F("_Radius", tr) });
        }
        float XtAimAng1838() { var f = XtAim1838(_heroPos); return Mathf.Atan2(f.y, f.x); }
        /// <summary>Absorb at the shield face = hero + (22 cos, 22 sin x 0.6 + 16) px, first blocked hit only.</summary>
        void XtHAbsorb1838(Vector2 ignored)
        {
            if (_xtGuardAbs1838) return; _xtGuardAbs1838 = true; float ang = XtAimAng1838();
            XtHAdd1838("XTFX5_Absorb", _heroPos, XtV4(-25, -25, 50, 50), XtTO, 0.45f, o => new[] { ZP.F("_Angle", ang) }, null, true, new Vector2(22f * Mathf.Cos(ang), 22f * Mathf.Sin(ang) * 0.6f + 16f) / 16f);
            XtShake1838(TZ.xtFxShGuard1838);
        }
        /// <summary>Fight On banked hit: Absorb at the chest (hero + (2,14) px), _Angle toward the attacker.</summary>
        void XtHAbsorbChest1838()
        {
            int ti = Nearest(_heroPos, 4f, -1); Vector2 d = ti >= 0 ? _en[ti].pos - _heroPos : Vector2.right; float ang = Mathf.Atan2(d.y, d.x);
            XtHAdd1838("XTFX5_Absorb", _heroPos, XtV4(-25, -25, 50, 50), XtTO, 0.45f, o => new[] { ZP.F("_Angle", ang) }, null, true, new Vector2(2f, 14f) / 16f);
        }
        /// <summary>Return bolt: one quad per frame at the live bolt position, flipbook clock = its age, aimed along its velocity.</summary>
        void XtHBolt1838(Vector2 p, Vector2 v, float age)
        {
            float ang = Mathf.Atan2(v.y, v.x);
            XtHQuad1838("XTFX5_Bolt", p, XtV4(-37, -25, 74, 50), XtHOrd1838(XtTO, p, false), age, XtSeed1838(), new[] { ZP.F("_Angle", ang) });
        }

        // ---------------------------------------------------------------- RMB
        /// <summary>Mark of the Headsman: glyph at feet + (0, _Head) (follows the demon; 4-frame drop-in then sway), 10 horseshoe pips (never spawned at 0 - _Count 0 means auto-fill), both in the Mark tier above the numbers.</summary>
        void XtHMarkFrame1838(Enemy e, float bank01)
        {
            float head = XtHeadPx1838(e); Vector2 p = e.pos + Vector2.up * (head / 16f); int ord = XtMarkOrd1838(e.pos); float t = runTime - _xtMarkAt1838; var m = XtFxMat1838("XTFX5_MarkPip"); int ring = m != null && m.HasProperty("_RingMax") ? Mathf.Max(1, Mathf.RoundToInt(m.GetFloat("_RingMax"))) : 10;
            XtHQuad1838("XTFX5_Mark", p, XtMarkRc1838(), ord, t, XtSeed1838(), new[] { ZP.F("_OutroT", -1f) });
            int cnt = Mathf.RoundToInt(Mathf.Clamp01(bank01) * ring);
            if (cnt > 0) XtHQuad1838("XTFX5_MarkPip", p, XtV4(-26, 12, 52, 40), ord, t, XtSeed1838(), new[] { ZP.F("_Count", cnt) });
        }
        /// <summary>Mark detonate: _OutroT runs the wind-up / chop / bite (0.33 s) on the glyph, the pips dither out, MarkWave opens at the demon's feet 0.13 s later (when the chop lands) at the live radius.</summary>
        void XtHMarkBurst1838(Vector2 at, float rU, float head, float bank01)
        {
            float R = XPx(rU), base0 = Mathf.Max(0f, runTime - _xtMarkAt1838); Vector2 p = at + Vector2.up * (head / 16f); int ord = XtMarkOrd1838(at); var m = XtFxMat1838("XTFX5_MarkPip"); int ring = m != null && m.HasProperty("_RingMax") ? Mathf.Max(1, Mathf.RoundToInt(m.GetFloat("_RingMax"))) : 10; int cnt = Mathf.RoundToInt(Mathf.Clamp01(bank01) * ring);
            var mk = XtHAdd1838("XTFX5_Mark", p, XtMarkRc1838(), XtTO, 0.55f, o => new[] { ZP.F("_OutroT", o.t - base0) }); if (mk != null) { mk.t = base0; mk.life = base0 + 0.55f; mk.ordMin = ord; }
            if (cnt > 0) { var pp = XtHAdd1838("XTFX5_MarkPip", p, XtV4(-26, 12, 52, 40), XtTO, 0.3f, o => new[] { ZP.F("_Count", cnt), ZP.F("_Fade", XtFadeIn(o.t - base0, 0f, 0.2f)) }); if (pp != null) { pp.t = base0; pp.life = base0 + 0.3f; pp.ordMin = ord; } }
            XtHAdd1838("XTFX5_MarkWave", at, XtScRc("XTFX5_MarkWave", XtV4(-80, -50, 160, 100), R), XtTG, 0.62f, o => new[] { ZP.F("_Radius", R) }, null, false, Vector2.zero, 0.13f);
            XtHitStop1838(TZ.xtFxStopMark1838); XtShake1838(TZ.xtFxShMark1838);
        }
        /// <summary>Roar aftershock: BloodWave at the first follow-up chop (0.47 s), live chop-wave radius, _Angle = hero -> chop.</summary>
        void XtHChopWave1838(Vector2 at, float R)
        {
            Vector2 d = at - _heroPos; float ang = Mathf.Atan2(d.y, d.x);
            XtHAdd1838("XTFX5_BloodWave", at, XtScRc("XTFX5_BloodWave", XtV4(-65, -31, 130, 66), R), XtTG, 0.52f, o => new[] { ZP.F("_Radius", R), ZP.F("_Angle", ang) });
        }
        /// <summary>Roar: shock (over, 0.53 s self-dissolving) + RoarGround (under, ~1.05 s) from the hero's feet at the live radius.</summary>
        void XtHRoar1838(Vector2 at, float rU)
        {
            float R = XPx(rU);
            XtHAdd1838("XTFX5_Roar", at, XtScRc("XTFX5_Roar", XtV4(-93, -55, 186, 138), R), XtTO, 0.6f, o => new[] { ZP.F("_Radius", R) });
            XtHAdd1838("XTFX5_RoarGround", at, XtScRc("XTFX5_RoarGround", XtV4(-93, -51, 186, 114), R), XtTG, 1.1f, o => new[] { ZP.F("_Radius", R) });
        }
        /// <summary>Sundering Curse (t1960 v6: SunderTell2 during xtBreakDelay, SunderZone from it) and Blood Rite (BloodPool + BloodMotes for the rite).</summary>
        /// <summary>t1944u: draw the Sundering Curse cast tell during the delay (false = the HFX v5 silent delay). Only used when XtSunderV6Tell1960 is false.</summary>
        public static bool XtSunderTell1944 = true;
        /// <summary>t1960 (VH OK 1 Dec): HF-4 v6 Sundering tell = XTFX5_SunderTell2 (Flip shader, _SunderV6 1, shader time z.t - z.delay < 0) during the delay, at the live radius.
        /// false = the t1944 stand-in ring tell comes back (XtSunderTell1944). The zone after the delay is v6 either way (XTFX5_SunderZone, _SunderV6 1).</summary>
        public static bool XtSunderV6Tell1960 = true;
        /// <summary>t1960 v6 per-floor MPB set (_V6FloorK, _V6Band, _V6Tint) by ThemeSlot53: 1 = Frozen Hell; 3 = Mortar Hell (Ox Pit / Burning / no floor use the Mortar values until checked).</summary>
        Vector3 XtSunderV6Floor1960() => ThemeSlot53 == 1 ? new Vector3(1.3f, 1f, 0.30f) : new Vector3(1f, 1f, 0.22f);
        /// <summary>t1960 v6 MPB: live _Radius, live _V6Delay (z.delay), _V6Start (hero side at the cast, fixed for the zone's life), per-floor values, _Fade (last 0.3 s).</summary>
        ZP[] XtSunderV6Ps1960(XtZone z, float R, bool tell)
        {
            if (z.v6s1960 < 0f) { Vector2 h = _heroPos - z.p; z.v6s1960 = h.sqrMagnitude < 1e-4f ? 0.55f : Mathf.Repeat(Mathf.Atan2(h.y / Mathf.Max(XtSq1838, 0.05f), h.x) / (2f * Mathf.PI), 1f); } // the tell sparks leave from the hero's side
            Vector3 f = XtSunderV6Floor1960();
            return new[] { ZP.F("_Radius", R), ZP.F("_V6Delay", z.delay), ZP.F("_V6Start", z.v6s1960), ZP.F("_V6FloorK", f.x), ZP.F("_V6Band", f.y), ZP.F("_V6Tint", f.z),
                           ZP.F("_Fade", tell ? 0f : XtFadeIn(z.t, z.life - 0.3f, 0.3f)) };
        }
        /// <summary>t1960 v6 quad rect from the LIVE radius: the HA v1b crack cell (scaled by _RefR like before) united with the analytic ring (R x R*sq ellipse,
        /// + 6 px for the fringe / scorch band, + 14 px on top for the dark-fire tongues (<= 9 px) and rising embers (<= 12 px)), so nothing clips at any radius.</summary>
        Vector4 XtSunderV6Rc1960(float R)
        {
            var a = XtScRc("XTFX5_SunderZone", XtV4(-77, -49, 154, 98), R); float ry = R * XtSq1838;
            float l = Mathf.Min(a.x, -Mathf.Ceil(R + 6f)), b = Mathf.Min(a.y, -Mathf.Ceil(ry + 6f)), r = Mathf.Max(a.x + a.z, Mathf.Ceil(R + 6f) + 1f), t = Mathf.Max(a.y + a.w, Mathf.Ceil(ry + 14f) + 1f);
            return new Vector4(l, b, r - l, t - b);
        }
        void XtHZoneFrame1838(XtZone z)
        {
            float R = XPx(z.r); Vector2 p = z.p; int ord = XtHOrd1838(XtTG, p, false);
            if (z.kind == 0)
            {
                float sd0 = 0.31f + 0.07f * (z.p.x % 3f);
                if (z.t < z.delay && XtSunderV6Tell1960 && XtFxMat1838("XTFX5_SunderTell2") != null)
                {   // t1960 v6 tell: shader time = z.t - z.delay (< 0): the ember front runs round the rim from the hero side over the live delay
                    XtHQuad1838("XTFX5_SunderTell2", p, XtSunderV6Rc1960(R), ord, z.t - z.delay, sd0, XtSunderV6Ps1960(z, R, true));
                    return;
                }
                if (z.t < z.delay)
                {   // t1944u: cast tell during xtBreakDelay (HFX spec kept the delay silent, so the cast showed nothing for 1.5 s). Earth ring + a disc filling to the live R; the real zone still lands at the delay.
                    if (XtSunderTell1944) { float k = z.delay > 0f ? Mathf.Clamp01(z.t / z.delay) : 1f; ZRingO1618(p, z.r, new Color(XE.r, XE.g, XE.b, 0.55f + 0.3f * k), ord, XtSq1838); ZDiscO1618(p, z.r * k, new Color(XE.r, XE.g, XE.b, 0.22f), ord - 1, XtSq1838); }
                    return;
                }
                XtHQuad1838("XTFX5_SunderZone", p, XtSunderV6Rc1960(R), ord, z.t - z.delay, sd0, XtSunderV6Ps1960(z, R, false)); // t1960 v6 zone (land flash, collapse ring, settled dark fire, fade)
            }
            else
            {
                float fade = XtFadeIn(z.t, z.life - 0.5f, 0.5f); float sd = 0.53f + 0.07f * (z.p.x % 3f);
                XtHQuad1838("XTFX5_BloodPool", p, XtScRc("XTFX5_BloodPool", XtV4(-73, -49, 146, 98), R), ord, z.t, sd, new[] { ZP.F("_Radius", R), ZP.F("_Fade", fade) });
                XtHQuad1838("XTFX5_BloodMotes", p, XtScRc("XTFX5_BloodMotes", XtV4(-73, -41, 146, 130), R), XtHOrd1838(XtTO, p, false), z.t, sd, new[] { ZP.F("_Radius", R), ZP.F("_Fade", fade) });
            }
        }
        /// <summary>Armour Broken (t1960: HA head mark v2, option V2-A offset split; XTFX5_ArmourBroken _SeqA cells 0-3 once at 10 fps from the apply, then _SeqB cells 4-7 loop at 4 fps; a refresh while still broken keeps the clock, so the break plays once): pip at feet + (0, head - 6) for the status, _Fade over the last 0.3 s; SpriteRenderer brass multiply while broken (Frozen wins, then broken, then cursed).</summary>
        void XtHBrokenFrame1838()
        {
            if (_en == null) return; var T = TZ;
            for (int i = 0; i < _en.Length; i++)
            {
                var e = _en[i]; if (e == null) continue; bool br = e.alive && e.xtBrk1838 > runTime;
                bool tint = br && e.freezeT <= 0f;
                if (e.sr != null && e.alive && !e.dying && (tint || e.xtTint1838)) { e.xtTint1838 = tint; e.sr.color = tint ? T.xtBreakTint1838 : Color.white; } // every frame: the shared hit flash restores white
                if (!br) continue; float head = XtHeadPx1838(e), left = e.xtBrk1838 - runTime;
                XtHQuad1838("XTFX5_ArmourBroken", e.pos + Vector2.up * ((head - 6f) / 16f), XtV4(-13, -2, 26, 26), XtHOrd1838(XtTO, e.pos, false), Mathf.Max(0f, runTime - e.xtBrkAt1838), 0.71f, new[] { ZP.F("_Fade", 1f - Mathf.Clamp01(left / 0.3f)) });
            }
        }
        /// <summary>Shield-and-Axe Dance: Dance (front) + DanceBack (behind) on the hero for the buff, an echo from xtFxEchoStacks (the hero's position 0.12 s ago), the pip crown (_Count = stacks, never 0, _RingMax = the live cap).</summary>
        void XtHDanceFrame1838()
        {
            var T = TZ; bool on = _xtDanceUntil1838 > runTime;
            if (on && !_xtDanceWas1838) { _xtDanceAt1838 = runTime; _xtHist1838.Clear(); }
            _xtDanceWas1838 = on; if (!on) return;
            _xtHist1838.Add(new Vector3(runTime, _heroPos.x, _heroPos.y)); while (_xtHist1838.Count > 2 && _xtHist1838[1].x < runTime - 0.5f) _xtHist1838.RemoveAt(0);
            float t = runTime - _xtDanceAt1838, fade = 1f - Mathf.Clamp01((_xtDanceUntil1838 - runTime) / 0.25f); var rc = XtV4(-81, -37, 162, 130); int stacks = Mathf.Clamp(XtDanceStacks1838, 0, T.xtDanceCap1838);
            XtHQuad1838("XTFX5_Dance", _heroPos, rc, XtHOrd1838(XtTY, _heroPos, true), t, 0.21f, new[] { ZP.F("_Fade", fade) });
            XtHQuad1838("XTFX5_DanceBack", _heroPos, rc, XtHOrd1838(XtTB, _heroPos, true), t, 0.21f, new[] { ZP.F("_Fade", fade) });
            if (stacks >= T.xtFxEchoStacks1838 && t > 0.12f)
            {
                Vector2 past = _heroPos; float want = runTime - 0.12f; for (int i = _xtHist1838.Count - 1; i >= 0; i--) if (_xtHist1838[i].x <= want) { past = new Vector2(_xtHist1838[i].y, _xtHist1838[i].z); break; }
                XtHQuad1838("XTFX5_DanceEcho", past, rc, XtHOrd1838(XtTY, past, false) - 1, t - 0.12f, 0.21f, new[] { ZP.F("_Fade", fade) });
                XtHQuad1838("XTFX5_DanceEchoBack", past, rc, XtHOrd1838(XtTB, past, false) - 1, t - 0.12f, 0.21f, new[] { ZP.F("_Fade", fade) });
            }
            if (stacks > 0) XtHQuad1838("XTFX5_DancePip", _heroPos, XtV4(-44, 14, 88, 46), XtHOrd1838(XtTO, _heroPos, true), t, 0.21f, new[] { ZP.F("_Count", stacks), ZP.F("_RingMax", T.xtDanceCap1838), ZP.F("_Fade", fade) });
        }

        // ---------------------------------------------------------------- R
        /// <summary>Heaven-Cleaver ult start (once per fall): ground Shadow + closing Tick ring until the land (xtCleaverFall), and the CleaverAxe (fall, bite, planted; dither from land + 0.25 s) at the impact point.</summary>
        void XtHCleaverFall1838(XtFall f, float rU)
        {
            if (f.fx) return; f.fx = true; var T = TZ; float R = XPx(rU), fall = Mathf.Max(0.05f, f.fall), ang = f.ang; Vector2 at = f.p;
            XtHAdd1838("XTFX5_CleaverShadow", at, XtScRc("XTFX5_CleaverShadow", XtV4(-106, -56, 212, 116), R), XtTG, fall, o => new[] { ZP.F("_Radius", R), ZP.F("_Angle", ang) });
            float tk = R * XtSq1838 + 26f; XtHAdd1838("XTFX5_CleaverTick", at, XtV4(-(R + 30f), -tk, 2f * (R + 30f), 2f * tk), XtTG, fall, o => new[] { ZP.F("_Radius", R), ZP.F("_RingT", fall), ZP.F("_Angle", ang) });
            bool slow = Mathf.Abs(fall - 0.6f) > 1e-3f;
            XtHAdd1838("XTFX5_CleaverAxe", at, XtV4(-125, -21, 250, 322), XtTY, fall + 0.25f + 0.3f + 0.05f, o => slow ? new[] { ZP.F("_Angle", ang), ZP.F("_StepFps", 15f * 0.6f / fall), ZP.F("_Fade", XtFadeIn(o.t, fall + 0.25f, 0.3f)) } : new[] { ZP.F("_Angle", ang), ZP.F("_Fade", XtFadeIn(o.t, fall + 0.25f, 0.3f)) });
        }
        /// <summary>Berserker Fury: FuryBack (behind the hero) + Fury (in front), hero follow, for xtFuryDur; dithers out over the last 0.3 s. The hero tint stays the SpriteRenderer multiply.</summary>
        void XtHFuryFrame1838()
        {
            if (_xtFuryUntil1838 <= runTime - 0.3f) return; float t = runTime - _xtFuryAt1838, fade = XtFadeIn(runTime, _xtFuryUntil1838, 0.3f); var rc = XtV4(-37, -7, 74, 82);
            XtHQuad1838("XTFX5_FuryBack", _heroPos, rc, XtHOrd1838(XtTB, _heroPos, true), t, 0.17f, new[] { ZP.F("_Fade", fade) });
            XtHQuad1838("XTFX5_Fury", _heroPos, rc, XtHOrd1838(XtTY, _heroPos, true), t, 0.17f, new[] { ZP.F("_Fade", fade) });
        }
        /// <summary>Fight On, Headless: FightOn (ysort, hero follow) while armed, a 0.2 s dither when the window ends; Payout (over, _Fade = 1 - bank) + PayoutPool (ground, stays where the payout started) for xtFightPay.</summary>
        void XtHFightFrame1838()
        {
            var T = TZ; bool on = _xtFightUntil1838 > runTime; var rc = XtV4(-37, -7, 74, 82);
            if (on && !_xtFightWas1838) _xtFightAt1838 = runTime;
            if (!on && _xtFightWas1838) XtHDissolve1838("XTFX5_FightOn", XtTY, rc, runTime - _xtFightAt1838, 0.2f);
            _xtFightWas1838 = on;
            if (on) XtHQuad1838("XTFX5_FightOn", _heroPos, rc, XtHOrd1838(XtTY, _heroPos, true), runTime - _xtFightAt1838, 0.29f, null);
            if (_xtFightPayLeft1838 > 0f && _xtPayTotal1838 > 0f)
            {
                float el = runTime - _xtPayAt1838, bank = Mathf.Clamp01(_xtFightPayLeft1838 / _xtPayTotal1838);
                XtHQuad1838("XTFX5_Payout", _heroPos, rc, XtHOrd1838(XtTO, _heroPos, true), el, 0.29f, new[] { ZP.F("_Fade", 1f - bank) });
                if (!Mathf.Approximately(_xtPayPoolAt1838, _xtPayAt1838)) { _xtPayPoolAt1838 = _xtPayAt1838; float pay = Mathf.Max(0.05f, T.xtFightPay1838); XtHAdd1838("XTFX5_PayoutPool", _heroPos, XtV4(-33, -17, 66, 34), XtTG, pay + 0.45f, o => new[] { ZP.F("_Fade", XtFadeIn(o.t, pay, 0.4f)) }); }
            }
        }
        // Port of the Flip shader's own spire placement (HOOKS v5): px offset (y up) of spire i's base from the Fissure origin.
        static float XtFr(float x) => x - Mathf.Floor(x);
        static float XtZ5Hash(float px, float py)
        {
            float qx = XtFr(px * 0.1031f), qy = XtFr(py * 0.1031f), qz = XtFr(px * 0.1031f);
            float d = qx * (qy + 33.33f) + qy * (qz + 33.33f) + qz * (qx + 33.33f); qx += d; qy += d; qz += d;
            return XtFr((qx + qy) * qz);
        }
        static float XtZ5VNoise(float x, float y)
        {
            float ix = Mathf.Floor(x), iy = Mathf.Floor(y), fx = x - ix, fy = y - iy;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            float a = XtZ5Hash(ix, iy), b = XtZ5Hash(ix + 1, iy), c = XtZ5Hash(ix, iy + 1), e = XtZ5Hash(ix + 1, iy + 1);
            float ab = a + (b - a) * fx, ce = c + (e - c) * fx; return ab + (ce - ab) * fy;
        }
        public static Vector2 XtSpireBase1838(int i, float lenPx, float ang, float seed, int n)
        {
            float h5 = XtZ5Hash(i, seed * 3f + 9f), sp = lenPx * (i + 0.3f + 0.4f * h5) / n;
            float yy = (XtZ5VNoise(sp * 0.07f, 3.1f + seed * 5f) - 0.5f) * 7f + ((i % 2 == 0) ? -2f : 2f);
            float c = Mathf.Cos(ang), s = Mathf.Sin(ang);
            return new Vector2(Mathf.Floor(c * sp - s * yy + 0.5f), Mathf.Floor(s * sp + c * yy + 0.5f));
        }
        /// <summary>Mountain-Splitter: Fissure (ground, spire-less: _SpireIdx -1 on the material) at the hero feet + 8 px along the aim; at erupt - 0.2 s the N spires start, ONE quad each, ysort at its own base. The waves / ground hold / erupt run from _WaveN / _WaveGap / _GroundDur (the same live fields the hit test reads).</summary>
        void XtHFissureFrame1838(XtFis f, float reachU, float eruptT)
        {
            var T = TZ; float Lp = XPx(f.len), Wp = XPx(f.w), ang = Mathf.Atan2(f.dir.y, f.dir.x); Vector2 org = f.a + f.dir.normalized * (8f / 16f);
            var sm = XtFxMat1838("XTFX5_FissureSpire"); float seed = sm != null && sm.HasProperty("_Seed") ? sm.GetFloat("_Seed") : 0.61f; int n = sm != null && sm.HasProperty("_SpireN") ? Mathf.Max(1, Mathf.RoundToInt(sm.GetFloat("_SpireN"))) : 9;
            float fade = eruptT < 0f ? 0f : XtFadeIn(eruptT, 0.55f, 0.35f);
            var ps = new[] { ZP.F("_Length", Lp), ZP.F("_Width", Wp), ZP.F("_Angle", ang), ZP.F("_WaveN", T.xtSunderWaves1838), ZP.F("_WaveGap", T.xtSunderGap1838), ZP.F("_GroundDur", f.groundLife), ZP.F("_Fade", fade) };
            float ft = Mathf.Max(0f, f.t);
            XtHQuad1838("XTFX5_Fissure", org, XtRcRot(-30, -70, Lp + 60, 140, ang), XtHOrd1838(XtTG, org, false), ft, seed, ps);
            float lastWave = T.xtSunderGap1838 * Mathf.Max(0, T.xtSunderWaves1838 - 1), eruptAt = lastWave + f.groundLife;
            if (ft >= eruptAt - 0.2f)
                for (int i = 0; i < n; i++)
                {
                    Vector2 b = XtSpireBase1838(i, Lp, ang, seed, n); var sp = new ZP[ps.Length + 2]; ps.CopyTo(sp, 0); sp[ps.Length] = ZP.F("_SpireIdx", i); sp[ps.Length + 1] = ZP.F("_SpireN", n);
                    if (XtHQuad1838("XTFX5_FissureSpire", org, XtV4(b.x - 22f, b.y - 10f, 44f, 54f), YSort(org.y + b.y / 16f) + 2, ft, seed, sp)) XtHSpires1838++;
                }
        }
    }
}
