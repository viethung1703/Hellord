using System.Collections.Generic;
using UnityEngine;

// =====================================================================================================================
// t1853 (VH t1851u-t1853u): two new Xingtian / Blood Reaver LMB basics.
//   HeadlessWarriorTotem  replaces Phantom Axes in the offer pool (Phantom Axes enum + code kept, not deleted).
//   EarthshakerTotem      is the 6th Xingtian LMB basic.
// Plant at the cursor (clamped to the skill's live reach). Totems are untargetable and time out.
// Hits are real (Hit at the chop / stomp moment, damage pipeline + Bleed / knock-back).
// Visuals (t1907): chop / stomp / rise / crumble FX = Hellord FX v5g shader FX (XtTotFx5g1907, switch HellordTuning.xtTotemFxV5g1907; off = v5f below).
// Visuals (t1895): body = Hellord Art v4 sprite clips (HellordXingtianTotemArt1895.cs); Hellord FX v5e flipbooks (WIRE_READY.md) keep base / chop slash / ring — per-phase XTFX5_Totem* materials, v5 MPB, live-radius ring,
// chop at the target's feet, stomp pulse 0.133 s early so impact frame 16 lands on the damage tick.
// Bleed uses the game's Bleed status visual (no Bleed FX in the package). Icons: HA mockups in
// Resources/<xtIconDir>/icon_<key>_24.png (pending VH OK), else a code-drawn placeholder.
// Every number is a HellordTuning field. Radii / reach read SkillInst.R / RA (area scaling).
// =====================================================================================================================
namespace Hellord
{
    public partial class HellordGame
    {
        public static readonly SkillId[] XtLmbIds1853 = { SkillId.BloodWhip, SkillId.HeadsmansChop, SkillId.EarthSplittingSlam, SkillId.TwinAxeThrow, SkillId.HeadlessWarriorTotem, SkillId.EarthshakerTotem };
        public static readonly string[] XtTotemIconKeys1853 = { "headlesswarriortotem", "earthshakertotem" };
        public static readonly string[] XtTotemMats1853 = {
            "XTFX5_TotemWarrior", "XTFX5_TotemWarrior_Glow", "XTFX5_TotemWarriorEnd", "XTFX5_TotemWarriorBase",
            "XTFX5_TotemChop", "XTFX5_TotemChop_Glow",
            "XTFX5_TotemQuake", "XTFX5_TotemQuake_Glow", "XTFX5_TotemQuakeEnd", "XTFX5_TotemQuakeBase",
            "XTFX5_TotemRing", "XTFX5_TotemRing_Glow", "XTFX5_TotemRingDebris",
            // t1907: Hellord FX v5g shader FX (Hellord/Xingtian/TotemFX). The v5f chop / ring materials above stay for the fallback switch.
            "XTFX5_TotemSlash", "XTFX5_TotemSlash_Glow", "XTFX5_TotemHit", "XTFX5_TotemHitCut", "XTFX5_TotemHitCut_Glow",
            "XTFX5_TotemQuakeWave", "XTFX5_TotemQuakeCrack", "XTFX5_TotemQuakeCrack_Glow", "XTFX5_TotemQuakeDebris",
            "XTFX5_TotemRiseGround", "XTFX5_TotemRiseDust", "XTFX5_TotemWarriorCrumble", "XTFX5_TotemQuakeCrumble", "XTFX5_TotemCrumbleGround",
            // t1942u: Hellord FX v5i.3 heavy chop + v5j.3 quake (flags xtTotemFxV5i1930 / xtTotemFxV5j1930)
            "XTFX5i_TotemSlashHeavy", "XTFX5i_TotemSlashHeavy_Glow", "XTFX5i_TotemHitHeavy", "XTFX5i_TotemHitHeavy_Glow", "XTFX5i_TotemImpact", "XTFX5i_TotemImpact_Glow",
            "XTFX5j_QuakeGround", "XTFX5j_QuakeGround_Glow", "XTFX5j_QuakeDebris"
        };
        public static bool IsXtTotem1853(SkillId id) => id == SkillId.HeadlessWarriorTotem || id == SkillId.EarthshakerTotem;
        public static bool IsXtLmb1853(SkillId id) => System.Array.IndexOf(XtLmbIds1853, id) >= 0;

        // WIRE_READY: stomp pulse starts 2 frames at 15 fps before the damage tick so impact (cell 16) lands on the tick.
        const float XtEsPulseLead1853 = 0.133f;

        class XtTotem1853
        {
            public Vector2 p; public float t, life, next, dmg, reach, hitR; public int kind; // 0 = warrior (chop nearest), 1 = earthshaker (stomp ring)
            public SkillInst s; public float lastHitAt = -1f; public int hits; public float seed, aim, lastPulse = -1f;
            public float atkStart1895 = -99f; public bool atkOn1895, flip1895; // t1895 v4 body: attack clip start (lead before the tick), swing on, face left
            public int dir1930; // t1942u: 8-dir of the swing (0 E .. 7 SE); W is pre-flipped so flip1895 stays false
        }
        readonly List<XtTotem1853> _xtTotems1853 = new List<XtTotem1853>();
        readonly List<int> _xtTq1853 = new List<int>(64);

        // playtest / debug counters
        public int XtHwPlant1853, XtEsPlant1853, XtHwChop1853, XtEsStomp1853, XtHwReplaced1853, XtEsReplaced1853;
        public int XtTotemPhDraws1853; // stays 0: all PH pips / rings / segments / discs have been removed
        public int XtHwAlive1853 { get { int n = 0; foreach (var t in _xtTotems1853) if (t.kind == 0) n++; return n; } }
        public int XtEsAlive1853 { get { int n = 0; foreach (var t in _xtTotems1853) if (t.kind == 1) n++; return n; } }
        public float XtHwLastR1853, XtEsLastR1853, XtEsLastKnock1853;
        public Vector2 XtHwLastAt1853, XtEsLastAt1853;

        void XtTotemDefs1853()
        {
            var T = HellordTuning.I; if (T == null) return;
            var hw = HData.Skill(SkillId.HeadlessWarriorTotem); if (hw != null) { hw.baseDmg = T.xtHwDmg1853; hw.cooldown = T.xtHwCd1853; }
            var es = HData.Skill(SkillId.EarthshakerTotem); if (es != null) { es.baseDmg = T.xtEsDmg1853; es.cooldown = T.xtEsCd1853; }
        }

        bool XtTotemFxOn1853() => XtHfx1838 && XtFxMat1838("XTFX5_TotemWarrior") != null && XtFxMat1838("XTFX5_TotemQuake") != null;

        // ---------------------------------------------------------------- t1907: Hellord FX v5g shader FX (Art/fx_xingtian_kit/totems/v5g/WIRE_READY.md)
        // Fallback: HellordTuning.xtTotemFxV5g1907 = false (or any v5g material missing) restores the v5f chop slash + shockwave ring + debris.
        // Every size reads the live radius R = o.hitR x 16 px (hitR is refreshed from the skill every frame). Nothing here touches damage / knock-back;
        // those stay on the tick in XtHwChopAt1853 / XtEsStompAt1853. Nothing reads the body art: these hooks only use o.p / o.hitR / o.kind / the target.
        bool XtTotFx5g1907() => XtTotemFxOn1853() && TZ != null && TZ.xtTotemFxV5g1907
            && XtFxMat1838("XTFX5_TotemSlash") != null && XtFxMat1838("XTFX5_TotemHit") != null && XtFxMat1838("XTFX5_TotemHitCut") != null
            && XtFxMat1838("XTFX5_TotemQuakeWave") != null && XtFxMat1838("XTFX5_TotemQuakeCrack") != null && XtFxMat1838("XTFX5_TotemQuakeDebris") != null;
        bool XtTotFx5i1930() => TZ != null && TZ.xtTotemFxV5i1930
            && XtFxMat1838("XTFX5i_TotemSlashHeavy") != null && XtFxMat1838("XTFX5i_TotemHitHeavy") != null && XtFxMat1838("XTFX5i_TotemImpact") != null;
        bool XtTotFx5j1930() => TZ != null && TZ.xtTotemFxV5j1930
            && XtFxMat1838("XTFX5j_QuakeGround") != null && XtFxMat1838("XTFX5j_QuakeDebris") != null;
        /// <summary>Probe names for the playtest: the chop / ring / debris material that the active route draws.</summary>
        public string XtTotChopMat1907 => XtTotFx5i1930() ? "XTFX5i_TotemSlashHeavy" : XtTotFx5g1907() ? "XTFX5_TotemSlash" : "XTFX5_TotemChop";
        public string XtTotRingMat1907 => XtTotFx5j1930() ? "XTFX5j_QuakeGround" : XtTotFx5g1907() ? "XTFX5_TotemQuakeWave" : "XTFX5_TotemRing";
        public string XtTotDebMat1907 => XtTotFx5j1930() ? "XTFX5j_QuakeDebris" : XtTotFx5g1907() ? "XTFX5_TotemQuakeDebris" : "XTFX5_TotemRingDebris";
        /// <summary>WIRE_READY rect rule: floor left / bottom, ceil width / height + 1 (as XtScRc does).</summary>
        static Vector4 XtRcF1907(float l, float b, float w, float h) => new Vector4(Mathf.Floor(l), Mathf.Floor(b), Mathf.Ceil(w) + 1f, Mathf.Ceil(h) + 1f);
        /// <summary>Same swing / stomp = same noise across its FX (WIRE_READY: Repeat(seed + hits x 0.618, 1)).</summary>
        static float XtTotSwingSeed1907(XtTotem1853 o) => Mathf.Repeat(o.seed + o.hits * 0.618f, 1f);
        static void XtSeed1907(XtH h, float sd) { if (h != null) h.seed = sd; }
        /// <summary>Rise / crumble follow the area gently (_ScaleK 0.35 around the 48 px reference).</summary>
        static float XtTotK1907(float R) => Mathf.Max(0.25f, 1f + 0.35f * (R / 48f - 1f));
        static Vector4 XtTotGroundRc1907(float R) { float k = XtTotK1907(R), sq = XtSq1838; return XtRcF1907(-58f * k, -38f * k * sq / 0.6f, 116f * k, 76f * k * sq / 0.6f); }
        static Vector4 XtTotDustRc1907(float R) { float k = XtTotK1907(R); return XtRcF1907(-50f * k - 10f, -12f * k, 100f * k + 20f, 56f * k); }

        /// <summary>Chop at the tick (atlas strike frame on screen): Slash arc to the demon's chest, Hit at its feet (does not follow), HitCut gouge on the ground.</summary>
        /// <summary>t1942u v5i.3 heavy chop at the tick (atlas strike frame on screen): HitHeavy chips + flash at the demon's feet, Impact crack on the ground. SlashHeavy was spawned at clip start in XtTotAtkClock1895. Same row as o.dir1930. Every size reads the live R.</summary>
        void XtHwChopFx5i1930(XtTotem1853 o, Enemy best)
        {
            float R = o.hitR * 16f, sq = XtSq1838, sd = XtTotSwingSeed1907(o);
            var gh = XtDirSlash1930.SolvePath((best.pos - o.p) * 16f, R, sq, o.dir1930);
            Vector2 feet = best.pos;
            var hr = XtDirSlash1930.HitRect(R, sq); var ir = XtDirSlash1930.ImpactRect(R, sq);
            XtSeed1907(XtHAdd1838("XTFX5i_TotemHitHeavy", feet, XtRcF1907(hr.x, hr.y, hr.z, hr.w), gh.behind ? XtTY : XtTO, 0.45f,
                h => new[] { ZP.F("_Radius", R), ZP.F("_Angle", gh.tang), ZP.V4("_ScCone", new Vector4(0f, 0.5f, 1f, gh.th)),
                             ZP.V4("_Flash", new Vector4(0.067f, gh.contactH, 5f, 0.06f)) }), sd);
            XtSeed1907(XtHAdd1838("XTFX5i_TotemImpact", feet, XtRcF1907(ir.x, ir.y, ir.z, ir.w), XtTG, 1.0f,
                h => new[] { ZP.F("_Radius", R), ZP.F("_Angle", gh.th) }), sd);
        }

        void XtHwChopFx5g1907(XtTotem1853 o, Enemy best)
        {
            float R = o.hitR * 16f, sq = XtSq1838, sd = XtTotSwingSeed1907(o);
            Vector2 V = (best.pos - o.p) * 16f;                                            // target feet - totem feet, px (y up)
            float m = Mathf.Min(1f, (R + 6f) / Mathf.Max(V.magnitude, 1e-3f)); V *= m;     // clamp to the live range + 6 px
            float face = V.x < 0f ? -1f : 1f, cx = 5f * face, cy = Mathf.Max(28f, V.y + 12f + 22f);
            float cyT = Mathf.Max(28f, V.y + 22f), teT = Mathf.Atan2(V.y - cyT, V.x - cx);
            float tang = Mathf.Atan2(-face * Mathf.Cos(teT), face * Mathf.Sin(teT)), gang = Mathf.Atan2(V.y, V.x);
            float hx = V.x, hy = V.y + 12f, rho = Mathf.Max(Mathf.Sqrt((hx - cx) * (hx - cx) + (hy - cy) * (hy - cy)), 34f) + 9f;
            Vector4 hit = new Vector4(hx, hy, 28f, 34f);
            XtSeed1907(XtHAdd1838("XTFX5_TotemSlash", o.p, XtRcF1907(cx - rho, cy - rho, 2f * rho, 2f * rho), XtTO, 0.27f,
                h => new[] { ZP.F("_Radius", R), ZP.V4("_Hit", hit) }), sd);
            Vector2 feet = best.pos; float hr = R * 0.55f;
            XtSeed1907(XtHAdd1838("XTFX5_TotemHit", feet, XtRcF1907(-hr - 36f, -hr * sq - 30f, 2f * (hr + 36f), hr * sq + 78f), XtTO, 0.45f,
                h => new[] { ZP.F("_Radius", R), ZP.F("_Angle", tang), ZP.V4("_ScCone", new Vector4(0f, 0.55f, 1f, gang)) }), sd);
            XtSeed1907(XtHAdd1838("XTFX5_TotemHitCut", feet, XtRcF1907(-R * 0.7f, -R * 0.7f * sq, 1.4f * R, 1.4f * R * sq), XtTG, 1.0f,
                h => new[] { ZP.F("_Radius", R), ZP.F("_Angle", gang) }), sd);
        }

        /// <summary>Stomp at the tick (impact frame on screen): dust wall (ground) + cracks with heat (ground, + _Glow) + 12 chunks (over).</summary>
        /// <summary>t1942u v5j.3 quake at the tick (impact frame on screen): QuakeGround (cracks, shock front, foot bite) + QuakeDebris at the front-foot contact (DebrisSpawn). Live R. SyncOffset is 0 for atlas 16.</summary>
        void XtEsStompFx5j1930(XtTotem1853 o)
        {
            float R = o.hitR * 16f, sd = XtTotSwingSeed1907(o);
            var gr = XtQuake1930.GroundRect(R); var dr = XtQuake1930.DebrisRect(R);
            float off = XtQuake1930.SyncOffset();
            float delay = off < 0f ? -off : 0f;
            var gnd = XtHAdd1838("XTFX5j_QuakeGround", o.p, XtV4(gr.x, gr.y, gr.z, gr.w), XtTG, XtQuake1930.GroundLife, h => new[] { ZP.F("_Radius", R) }, null, false, Vector2.zero, delay);
            XtSeed1907(gnd, sd); if (gnd != null && off > 0f) gnd.t = off;
            var deb = XtHAdd1838("XTFX5j_QuakeDebris", XtQuake1930.DebrisSpawn(o.p), XtV4(dr.x, dr.y, dr.z, dr.w), XtTO, XtQuake1930.DebrisLife, h => new[] { ZP.F("_Radius", R) }, null, false, Vector2.zero, delay);
            XtSeed1907(deb, sd); if (deb != null && off > 0f) deb.t = off;
        }

        void XtEsStompFx5g1907(XtTotem1853 o)
        {
            float R = o.hitR * 16f, sq = XtSq1838, sd = XtTotSwingSeed1907(o);
            var wrc = XtRcF1907(-R * 1.12f - 14f, -R * 1.12f * sq - 4f, 2f * (R * 1.12f + 14f), 2f * R * 1.12f * sq + 4f + 34f);
            XtSeed1907(XtHAdd1838("XTFX5_TotemQuakeWave", o.p, wrc, XtTG, 1.15f, h => new[] { ZP.F("_Radius", R) }), sd);
            XtSeed1907(XtHAdd1838("XTFX5_TotemQuakeCrack", o.p, XtRcF1907(-R * 1.2f, -R * 1.2f * sq, 2.4f * R, 2.4f * R * sq), XtTG, 1.75f, h => new[] { ZP.F("_Radius", R) }), sd);
            XtSeed1907(XtHAdd1838("XTFX5_TotemQuakeDebris", o.p, wrc, XtTO, 1.1f, h => new[] { ZP.F("_Radius", R) }), sd);
        }

        /// <summary>Rise at plant (age 0): earth burst scar (ground) + dust (over).</summary>
        void XtTotRiseFx5g1907(XtTotem1853 o)
        {
            if (!XtTotFx5g1907()) return; float R = o.hitR * 16f, sd = o.seed;
            XtSeed1907(XtHAdd1838("XTFX5_TotemRiseGround", o.p, XtTotGroundRc1907(R), XtTG, 1.8f, h => new[] { ZP.F("_Radius", R) }), sd);
            XtSeed1907(XtHAdd1838("XTFX5_TotemRiseDust", o.p, XtTotDustRc1907(R), XtTO, 0.95f, h => new[] { ZP.F("_Radius", R) }), sd);
        }

        /// <summary>Crumble at despawn / replace: rubble decal (ground) + terracotta (warrior) or bixi stone (earthshaker) chunks and puff (over).</summary>
        void XtTotCrumbleFx5g1907(XtTotem1853 o)
        {
            if (!XtTotFx5g1907()) return; float R = o.hitR * 16f, sd = XtTotSwingSeed1907(o);
            XtSeed1907(XtHAdd1838("XTFX5_TotemCrumbleGround", o.p, XtTotGroundRc1907(R), XtTG, 1.4f, h => new[] { ZP.F("_Radius", R) }), sd);
            XtSeed1907(XtHAdd1838(o.kind == 0 ? "XTFX5_TotemWarriorCrumble" : "XTFX5_TotemQuakeCrumble", o.p, XtTotDustRc1907(R), XtTO, 1.1f, h => new[] { ZP.F("_Radius", R) }), sd);
        }

        /// <summary>t1868 (VH-approved PoE 2 totem design): ONE limit shared by both totem skills. Base xtTotemLimit1868 (1) + the planting skill's Twin Idols
        /// (TotemLimit stat), never above xtTotemMax1868 (2). The old per-skill caps by level are gone. kind is kept for the call sites / playtests.</summary>
        public int XtTotemCap1853(SkillInst s, int kind = -1)
        {
            var T = TZ; if (T == null) return 1; int baseN = Mathf.Max(1, T.xtTotemLimit1868), mx = Mathf.Max(baseN, T.xtTotemMax1868);
            return Mathf.Clamp(baseN + (s != null ? s.StatI(SStat1651.TotemLimit) : 0), 1, mx);
        }
        public int XtTotemsAlive1868 => _xtTotems1853.Count;
        /// <summary>t1868 War Drum: the totem's own chop / stomp interval multiplier (Faster Casting still only touches the plant cooldown).</summary>
        static float XtTotemRate1868(SkillInst s) => s != null ? Mathf.Max(0.05f, s.Stat(SStat1651.TotemRateMul)) : 1f;

        bool CastHeadlessWarriorTotem1853(SkillInst s, float dmg) => XtPlantTotem1853(s, dmg, 0);
        bool CastEarthshakerTotem1853(SkillInst s, float dmg) => XtPlantTotem1853(s, dmg, 1);

        /// <summary>Plant at the cursor, clamped to the skill's live reach (s.R). Returns false in the start-pick screen.</summary>
        bool XtPlantTotem1853(SkillInst s, float dmg, int kind)
        {
            if (mode == Mode.StartPick || s == null) return false; var T = TZ; if (T == null) return false;
            float reach = s.R(kind == 0 ? T.xtHwRangeU1853 : T.xtEsRangeU1853);
            Vector2 at = PbCursor1567(reach, 0f);
            return XtPlantTotemAt1853(s, dmg, kind, at);
        }

        /// <summary>Plant at an already-chosen world point (still clamped to the room). The playtest calls this so it does not need a real cursor.</summary>
        bool XtPlantTotemAt1853(SkillInst s, float dmg, int kind, Vector2 at)
        {
            if (s == null) return false; var T = TZ; if (T == null) return false;
            ClampToRoom(ref at, 4);
            float life; // t1868: Warrior 8 s, Earthshaker 10 s (own fields below); Duration / Twin Idols / War Drum / Swift Affliction all read s.Dur
            float period, first, hitR;
            if (kind == 0) { life = s.Dur(T.xtHwLifeS1853); period = T.xtHwPeriodS1853; first = T.xtHwFirstS1853; hitR = s.R(T.xtHwChopRU1853); }
            else { life = s.Dur(T.xtEsLifeS1853); period = T.xtEsPeriodS1853; first = T.xtEsFirstS1853; hitR = s.RA(T.xtEsStompRU1853); }
            int cap = Mathf.Max(1, XtTotemCap1853(s, kind));
            {   // t1868: shared limit across BOTH totem kinds; the oldest totem of either kind goes first (Echo no longer fits Totem skills)
                int n = _xtTotems1853.Count;
                while (n >= cap)
                {
                    int oldest = -1; float ot = -1f;
                    for (int i = 0; i < _xtTotems1853.Count; i++) if (oldest < 0 || _xtTotems1853[i].t > ot) { ot = _xtTotems1853[i].t; oldest = i; }
                    if (oldest < 0) break;
                    int gk = _xtTotems1853[oldest].kind; XtTotemGone1853(_xtTotems1853[oldest]); _xtTotems1853.RemoveAt(oldest);
                    if (gk == 0) XtHwReplaced1853++; else XtEsReplaced1853++;
                    n--;
                }
            }
            float rate = XtTotemRate1868(s); first *= rate; // t1868 War Drum
            var o = new XtTotem1853 { p = at, t = 0f, life = life, next = Mathf.Max(0.01f, first), dmg = dmg, s = s, kind = kind, hitR = hitR, reach = s.R(kind == 0 ? T.xtHwRangeU1853 : T.xtEsRangeU1853), seed = Random.value };
            _xtTotems1853.Add(o);
            XtTotRiseFx5g1907(o); // t1907: v5g rise (no-op on the fallback route)
            if (kind == 0) { XtHwPlant1853++; XtHwLastAt1853 = at; XtHwLastR1853 = hitR; HellordAudio.Play("whip_cast", 0.85f); }
            else { XtEsPlant1853++; XtEsLastAt1853 = at; XtEsLastR1853 = hitR; HellordAudio.Play("curse_rune_arm", 0.8f); }
            return true;
        }

        void XtTotemGone1853(XtTotem1853 o)
        {
            if (o == null) return;
            XtTotCrumble1895(o); // t1895: v4 crumble clip at the totem's feet
            if (!XtTotemFxOn1853()) return;
            XtTotCrumbleFx5g1907(o); // t1907: v5g crumble dust + rubble decal (no-op on the fallback route)
            float life = o.life, t0 = o.t, seed = o.seed, aim = o.aim;
            // Ground crack lingers 0.5 s after despawn with _FxTime continuing and _Fade = clamp01((t − life)/0.5).
            string bmat = o.kind == 0 ? "XTFX5_TotemWarriorBase" : "XTFX5_TotemQuakeBase";
            var b = XtHAdd1838(bmat, o.p, XtV4(-33, -17, 66, 34), XtTG, 0.52f, h => new[] { ZP.F("_Fade", Mathf.Clamp01((h.t - life) / 0.5f)) });
            if (b != null) { b.t = t0; b.life = t0 + 0.52f; b.seed = seed; }
            // End crumble (ysort at the totem's feet). Warrior End keeps the last chop aim. 0.6 s.
            string emat = o.kind == 0 ? "XTFX5_TotemWarriorEnd" : "XTFX5_TotemQuakeEnd";
            var erc = o.kind == 0 ? XtV4(-21, -5, 42, 50) : XtV4(-25, -5, 50, 50);
            if (XtTotArtOk1895()) return; // t1895: the v4 crumble replaces the v5f End flipbook
            var end = XtHAdd1838(emat, o.p, erc, XtTY, 0.6f, h => new[] { ZP.F("_Angle", aim) });
            if (end != null) { end.seed = seed; end.ordExact = YSort(o.p.y); }
        }

        void ClearXtTotems1853() { _xtTotems1853.Clear(); XtTotArtClear1895(); /* t1895 */ }

        void UpdateXtTotems1853(float dt)
        {
            var T = TZ; if (T == null) return;
            XtTotArtBegin1895(); // t1895
            for (int i = _xtTotems1853.Count - 1; i >= 0; i--)
            {
                var o = _xtTotems1853[i]; o.t += dt;
                // live radius follows the skill as area supports / global area change (single source of truth)
                if (o.s != null)
                {
                    if (o.kind == 0) o.hitR = o.s.R(T.xtHwChopRU1853);
                    else o.hitR = o.s.RA(T.xtEsStompRU1853);
                }
                // Stomp pulse clock (WIRE_READY snippet): start 0.133 s before the upcoming tick, before next is bumped.
                if (o.kind == 1)
                {
                    float ps = o.next - XtEsPulseLead1853;
                    if (o.t >= ps && o.lastPulse < ps) o.lastPulse = ps;
                }
                XtTotAtkClock1895(o); // t1895: the chop / stomp clip starts impactIdx / fps before the tick
                if (o.t + 1e-5f >= o.next)
                {
                    o.next += (o.kind == 0 ? Mathf.Max(0.05f, T.xtHwPeriodS1853) : Mathf.Max(0.05f, T.xtEsPeriodS1853)) * XtTotemRate1868(o.s); // t1868 War Drum
                    if (o.kind == 0) XtHwChopAt1853(o); else XtEsStompAt1853(o);
                }
                if (o.t >= o.life) { XtTotemGone1853(o); _xtTotems1853.RemoveAt(i); continue; } // if a tick lands on life, ring already spawned; End crumbles with it
                XtDrawTotemFx1853(o);
                if (XtTotArtOk1895()) XtTotDrawBody1895(o); // t1895 v4 body sprite
            }
            XtTotArtEnd1895(dt); // t1895: crumble ghosts + hide unused body sprites
        }

        void XtHwChopAt1853(XtTotem1853 o)
        {
            if (o.s == null) return; float r = o.hitR; Query(o.p, r + 1.5f, _xtTq1853, true);
            Enemy best = null; float bd = float.MaxValue;
            foreach (int ei in _xtTq1853)
            {
                var e = _en[ei]; if (!XtOk1838(e)) continue;
                float d = (e.pos - o.p).magnitude;
                if (d > r + e.radius) continue; // chop range is a circle (melee reach), not a ground oval
                if (d < bd) { bd = d; best = e; }
            }
            XtHwLastR1853 = r;
            if (best == null) return;
            Vector2 kd = best.pos - o.p; if (kd.sqrMagnitude < 0.0001f) kd = Vector2.up; else kd.Normalize();
            Hit(best, o.dmg, o.s, Vector2.zero); // Bleed comes from the skill's innate; the package has no Bleed visual
            XtBasicHit1838(best, o.s);
            float ang = Mathf.Atan2(kd.y, kd.x);
            o.hits++; o.lastHitAt = o.t; o.aim = ang; XtHwChop1853++;
            if (XtTotArtOk1895()) { if (!o.atkOn1895) { o.atkOn1895 = true; o.atkStart1895 = o.t - XtTotLead1895(0); var gLate = XtDirSlash1930.SolvePath((best.pos - o.p) * 16f, o.hitR * 16f, XtSq1838); o.dir1930 = gLate.dir; o.flip1895 = false; } XtHwHitFrame1895 = XtTotFrame1895(o); } // t1895/t1942u: frame on screen at the hit (a target that stepped in late still gets the swing; W is pre-flipped)
            // Chop one-shot at the target's feet (do not follow). Free after 0.34 s.
            // The v5f fallback quad was a fixed 58x58 (art at 2.5 u = 40 px) and did not scale; t1933u scales it with live R = o.hitR x 16.
            if (XtTotFx5i1930()) XtHwChopFx5i1930(o, best); // t1942u: v5i.3 HitHeavy + Impact (SlashHeavy already spawned at clip start)
            else if (XtTotFx5g1907()) XtHwChopFx5g1907(o, best); // t1907: v5g Slash + Hit + HitCut (cosmetic; the hit above is the real one)
            else if (XtTotemFxOn1853())
            {
                Vector2 feet = best.pos;
                float rPx = o.hitR * 16f, k = rPx / 40f; // 40 px = the 2.5 u art the 58x58 quad was drawn for
                var ch = XtHAdd1838("XTFX5_TotemChop", feet, XtRcF1907(-29f * k, -13f * k, 58f * k, 58f * k), XtTO, 0.34f, h => new[] { ZP.F("_Angle", ang), ZP.F("_Radius", rPx) });
                if (ch != null) ch.seed = o.seed;
            }
            HellordAudio.Play("frost_cleave", 1.15f);
        }

        void XtEsStompAt1853(XtTotem1853 o)
        {
            if (o.s == null) return; var T = TZ; float r = o.hitR; Query(o.p, r + 1.5f, _xtTq1853, true);
            float push = T.xtEsKnockU1853 * T.xtEsKnockPush1853; // knock-back ~ xtEsKnockU1853 u (push * decay)
            XtEsLastR1853 = r;
            foreach (int ei in _xtTq1853)
            {
                var e = _en[ei]; if (!XtOk1838(e) || !XtIn1838(o.p, e, r)) continue;
                Vector2 v = e.pos - o.p; float d = v.magnitude; Vector2 dir = d > 0.05f ? v / d : Vector2.up;
                Hit(e, o.dmg, o.s, dir * push); // mechanics stay on the tick; dust front reaches the edge ~0.27 s later
                XtBasicHit1838(e, o.s);
                XtEsLastKnock1853 = (dir * push).magnitude;
            }
            o.hits++; o.lastHitAt = o.t; XtEsStomp1853++;
            if (XtTotArtOk1895()) XtEsHitFrame1895 = XtTotFrame1895(o); // t1895: frame on screen at the stomp
            AftershockRoll1868(o.s, o.p, r, o.dmg); // t1868 Aftershock (Slam tag): same centre and radius
            // Shockwave ring (ground, 1.25 s) + debris (over, 0.7 s) at the live radius. _Radius = hitR × 16 (96 at 6 u; was 88 at 5.5 u, 112 at 7 u, 48 at 3 u).
            if (XtTotFx5j1930()) XtEsStompFx5j1930(o); // t1942u: v5j.3 QuakeGround + QuakeDebris (cosmetic; hits + knock-back above)
            else if (XtTotFx5g1907()) XtEsStompFx5g1907(o); // t1907: v5g QuakeWave + QuakeCrack + QuakeDebris (cosmetic; hits + knock-back above)
            else if (XtTotemFxOn1853())
            {
                float rPx = o.hitR * 16f;
                var rc = XtScRc("XTFX5_TotemRing", XtV4(-57, -37, 114, 82), rPx);
                var ring = XtHAdd1838("XTFX5_TotemRing", o.p, rc, XtTG, 1.25f, h => new[] { ZP.F("_Radius", rPx) });
                if (ring != null) ring.seed = o.seed;
                var deb = XtHAdd1838("XTFX5_TotemRingDebris", o.p, XtScRc("XTFX5_TotemRingDebris", XtV4(-57, -37, 114, 82), rPx), XtTO, 0.7f, h => new[] { ZP.F("_Radius", rPx) });
                if (deb != null) deb.seed = o.seed;
            }
            HellordAudio.Play("curse_rune_arm", 0.55f);
        }

        /// <summary>Persistent v5e body + ground base (glow twins come from XtHQuad). Pulse via _OutroT; body ysort is YSort(feet).</summary>
        void XtDrawTotemFx1853(XtTotem1853 o)
        {
            if (!XtTotemFxOn1853()) return;
            int yg = FbGround + YSort(o.p.y) + 40, yb = YSort(o.p.y);
            if (o.kind == 0)
            {
                float outro = o.lastHitAt >= 0f ? o.t - o.lastHitAt : -1f;
                XtHQuad1838("XTFX5_TotemWarriorBase", o.p, XtV4(-33, -17, 66, 34), yg, o.t, o.seed, new[] { ZP.F("_Fade", 0f) });
                if (!XtTotArtOk1895()) XtHQuad1838("XTFX5_TotemWarrior", o.p, XtV4(-21, -5, 42, 50), yb, o.t, o.seed, new[] { ZP.F("_OutroT", outro), ZP.F("_Angle", o.aim) });
            }
            else
            {
                float outro = o.lastPulse >= 0f ? o.t - o.lastPulse : -1f;
                XtHQuad1838("XTFX5_TotemQuakeBase", o.p, XtV4(-33, -17, 66, 34), yg, o.t, o.seed, new[] { ZP.F("_Fade", 0f) });
                if (!XtTotArtOk1895()) XtHQuad1838("XTFX5_TotemQuake", o.p, XtV4(-25, -5, 50, 50), yb, o.t, o.seed, new[] { ZP.F("_OutroT", outro), ZP.F("_Angle", 0f) });
            }
        }

        Texture2D XtTotemIcon1853(SkillId id)
        {
            string key = id == SkillId.HeadlessWarriorTotem ? "headlesswarriortotem" : id == SkillId.EarthshakerTotem ? "earthshakertotem" : null;
            return key == null ? null : XtIcon1838(key);
        }
    }
}
