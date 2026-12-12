using PixelFXPack;
using System.Collections.Generic;
using UnityEngine;

namespace Hellord
{
    // =====================================================================================================================
    // t1838 (VH GO, Nov 29 Asia/Saigon): Xingtian, the Headless War God — 4-slot kit (4 movement / 5 special / 4 ultimate).
    //  Locked spec: /workspace/tmp/xingtian_kit_final.md. Every number lives in HellordTuning (prefix xt, suffix 1838).
    //  Active in a Xingtian / Blood Reaver run (pact path 3) while kit1618 + xtKit1838 are on. Shares Zhurong's run picks
    //  (ZhRun*1639), slot cooldowns (ZhMoveCd / ZhSpecCd / ZhUltCd), level cards and the kit bar.
    //  Kit skill k = XtK0 (47) + index in XtIds1838 (4 movement, 5 specials, 4 ultimates).
    //  SPACE: Shield Stampede, Earthshaker Leap, Whirling Dance Step, Gan Shield Guard.
    //  RMB:   Mark of the Headsman, Sundering Curse, Roar of the Headless, Shield-and-Axe Dance, Blood Rite.
    //  R:     Heaven-Cleaver (30 melee hits on bleeding demons), Berserker Fury (Rage meter), Fight On Headless (low-life latch),
    //         Mountain-Splitter (always armed, life cost).
    //  New status Armour Broken (Status.ArmourBroken, e.xtBrk1838 / e.xtBrkAmp1838): Physical hits x (1 + amp), its damage x (1 - weak).
    //  New meter Rage (XtRage1838): live only when Berserker Fury is the picked ultimate.
    //  VH (locked): Xingtian holds NO weapon (xtHeldAxe1838 = false stops AxeOverlay1567). Axe + shield appear only as skill FX.
    //
    //  ICON HOOK (Hellord Art): Resources/<xtIconDir1838>/icon_<key>_24.png (keys XtKeys1838) - the ONE lookup (XtIcon1838) for cards, kit bar and HUD.
    //  Now: HA t1839 MOCKUP icons (pending VH OK, 7 re-rolling) in Resources/HellordArt/Xingtian1838/icons. Missing = procedural PLACEHOLDER (XtIconPh1838).
    //  FX HOOK (Hellord FX): every effect goes through XtFxAdd1838(mat, ...). When Resources/<xtFxDir1838>/<mat>.mat exists (and xtFx1838 is on)
    //   the material is drawn on a ZhFxQuad1625 quad (+ an optional <mat>_Glow twin), else a PLACEHOLDER primitive is drawn. Both read the
    //   live radius / length / width the hitbox used (never a copy). Shader property contract (all px unless noted, 16 px = 1 u):
    //     _Origin (world u, set by ZhFxQuad1625) = the effect centre / strip start, _FxTime (s since spawn), _Seed,
    //     _Life (s total), _Radius (px), _Width (px), _Len (px), _Angle (rad, aim / facing, image space), _Charge (0..1, e.g. mark bank, guard charges),
    //     _Squash (HellFX.GroundYSquash: round ground effects are ovals rx = _Radius, ry = _Radius * _Squash; the hit test is InGroundOval with the same numbers).
    //   Material names (one per effect, Frost Cleave-style spectral axe / shield where a skill uses them):
    //     XTFX_StampedeShield (strip: _Len along _Angle, _Width), XTFX_LeapSlam (_Radius), XTFX_WhirlSpin (_Radius), XTFX_GuardShield (_Radius, _Angle, _Width = arc deg),
    //     XTFX_GuardBolt (_Angle), XTFX_HeadsmanMark (_Radius = pick glyph, _Charge = bank), XTFX_HeadsmanBurst (_Radius), XTFX_SunderCurse (_Radius, _Charge = 0 delay .. 1 live),
    //     XTFX_Roar (_Radius), XTFX_Aftershock (_Radius), XTFX_Dance (_Charge = stacks / cap), XTFX_BloodRite (_Radius), XTFX_CleaverFall (_Radius, _Charge = fall 0..1),
    //     XTFX_CleaverImpact (_Radius), XTFX_Fury (hero), XTFX_FightOn (hero, _Charge = bank / cap), XTFX_Fissure (strip: _Len, _Width, _Angle, _Charge = waves done / waves),
    //     XTFX_ArmourBroken (per-demon pip).
    // =====================================================================================================================
    public partial class HellordGame
    {
        public static readonly string[] XtKeys1838 = { "shieldstampede", "earthshakerleap", "whirlingdancestep", "ganshieldguard", "markoftheheadsman", "sunderingcurse", "roaroftheheadless", "shieldandaxedance", "bloodrite", "heavencleaver", "berserkerfury", "fightonheadless", "mountainsplitter" };
        public static readonly string[] XtMoveNames1838 = { "NONE", "SHIELD STAMPEDE", "EARTHSHAKER LEAP", "WHIRLING DANCE STEP", "GAN SHIELD GUARD" };
        public static readonly string[] XtSpecNames1838 = { "NONE", "MARK OF THE HEADSMAN", "SUNDERING CURSE", "ROAR OF THE HEADLESS", "SHIELD-AND-AXE DANCE", "BLOOD RITE" };
        public static readonly string[] XtUltNames1838 = { "NONE", "HEAVEN-CLEAVER", "BERSERKER FURY", "FIGHT ON, HEADLESS", "MOUNTAIN-SPLITTER" };
        public static readonly string[] XtMoveDesc1838 = { "", "Your dash becomes a shield rush that shoves demons aside.", "You leap toward your aim and slam where you land, leaving a crack.", "Your dash becomes a spin that cuts twice.", "After a dash the shield catches bullets from the front and throws them back." };
        public static readonly string[] XtSpecDesc1838 = { "", "Mark a demon to bank its damage, then burst.", "Curse an area so demons are Armour Broken.", "A roar that stuns, then adds an aftershock to Chop and Slam.", "A dance that speeds you with every melee hit.", "A blood circle where bleed hits harder and melee hits heal you. Costs life." };
        public static readonly string[] XtUltDesc1838 = { "", "Melee hits on bleeding demons arm it: a giant axe falls at your aim.", "Full Rage arms it: a fury that hits harder and leaves you open.", "Below a third of life: bank the hits, then bleed them off.", "A fissure splits the ground along your aim. Costs life." };
        public static readonly SkillId[] XtIds1838 = { SkillId.XtShieldStampede, SkillId.XtEarthshakerLeap, SkillId.XtWhirlingDanceStep, SkillId.XtGanShieldGuard, SkillId.XtMarkOfTheHeadsman, SkillId.XtSunderingCurse, SkillId.XtRoarOfTheHeadless, SkillId.XtShieldAndAxeDance, SkillId.XtBloodRite, SkillId.XtHeavenCleaver, SkillId.XtBerserkerFury, SkillId.XtFightOnHeadless, SkillId.XtMountainSplitter };
        public const int XtK0 = NkK0 + 10; // 47: after Zhurong 12 + Leizu 12 + Gonggong 13 + Zhong Kui 10
        static readonly Color XR = new Color32(0xbe, 0x26, 0x33, 255), XRh = new Color32(0xf6, 0x75, 0x7a, 255), XE = new Color32(0x8a, 0x6a, 0x4a, 255),
            XS = new Color32(0xc0, 0xcb, 0xdc, 255), XW = new Color32(0xff, 0xff, 0xff, 255), XD = new Color32(0x3e, 0x27, 0x31, 255), XO = new Color32(0xf7, 0x76, 0x22, 255);
        Color XB => TZ != null ? TZ.xtBreakCol1838 : (Color)new Color32(0xd4, 0xa0, 0x4a, 255);

        // ---------------------------------------------------------------- slots
        public bool XtOn1838 => TZ != null && TZ.kit1618 && TZ.xtKit1838 && !TZ.kitAnyPact1618 && _pactPath51 == 3;
        public int XtMove1838 => XtOn1838 ? Mathf.Clamp(ZhSlotOverride1639 ? TZ.xtMove1838 : ZhRunMove1639, 0, 4) : 0;
        public int XtSpec1838 => XtOn1838 ? Mathf.Clamp(ZhSlotOverride1639 ? TZ.xtSpecial1838 : ZhRunSpec1639, 0, 5) : 0;
        public int XtUlt1838 => XtOn1838 ? Mathf.Clamp(ZhSlotOverride1639 ? TZ.xtUlt1838 : ZhRunUlt1639, 0, 4) : 0;
        public static int XtK1838(int slot, int pick) => XtK0 + (slot == 0 ? pick - 1 : slot == 1 ? 3 + pick : 8 + pick);

        // meters carry over rooms; XtRunReset1838 per run
        [System.NonSerialized] public int XtRage1838, XtCleaverHits1838, XtCasts1838, XtGuardCatches1838, XtBolts1838, XtAftershocks1838, XtMarkBursts1838, XtDanceStacks1838, XtFightHeals1838;
        [System.NonSerialized] public float XtLastSpend1838, XtFightBankV1838, XtLastMarkBurst1838;
        float _xtRageGainAt1838 = -99f, _xtRageAcc1838;
        int _xtPendMove1838; Vector2 _xtDash0_1838;
        readonly HashSet<int> _xtRushHit1838 = new HashSet<int>();
        float _xtGuardT1838; int _xtGuardN1838;
        class XtBolt { public Vector2 p, v; public float life, dmg, age; }
        readonly List<XtBolt> _xtBolts1838 = new List<XtBolt>();
        Enemy _xtMark1838; float _xtMarkUntil1838, _xtMarkBank1838;
        class XtZone { public int kind; public Vector2 p; public float r, t, delay, life; public float v6s1960 = -1f; /* t1960 v6 tell start angle (hero side at the cast), set on the first frame */ }
        readonly List<XtZone> _xtZones1838 = new List<XtZone>();
        int _xtRoarN1838; float _xtRoarUntil1838; bool _xtAfterArm1838;
        float _xtDanceUntil1838;
        float _xtRiteHealBudget1838;
        class XtFall { public Vector2 p; public float t, fall, ang; public bool fx; }
        readonly List<XtFall> _xtFalls1838 = new List<XtFall>();
        float _xtFuryUntil1838;
        bool _xtFightLatch1838; float _xtFightUntil1838, _xtFightBank1838, _xtFightPayLeft1838, _xtFightPayRate1838;
        class XtFis { public Vector2 a, dir; public float len, w, t, ground, groundLife; public int waves; public bool erupted; public readonly HashSet<int> hit = new HashSet<int>(); }
        readonly List<XtFis> _xtFis1838 = new List<XtFis>();
        readonly List<int> _xtq1838 = new List<int>(64);
        Enemy _xtBulletBy1838;
        readonly Dictionary<string, Texture2D> _xtIcon1838 = new Dictionary<string, Texture2D>();

        void ClearXt1838()
        {   // per room (ClearZh1618): effects / entities. Meters (Rage, Cleaver count) + ultimate cooldown carry over.
            _xtPendMove1838 = 0; _xtRushHit1838.Clear(); _xtGuardT1838 = 0f; _xtGuardN1838 = 0; _xtBolts1838.Clear();
            _xtMark1838 = null; _xtMarkUntil1838 = _xtMarkBank1838 = 0f; _xtZones1838.Clear(); _xtFalls1838.Clear(); _xtFis1838.Clear();
            _xtDanceUntil1838 = 0f; XtDanceStacks1838 = 0; _xtAfterArm1838 = false; _xtBulletBy1838 = null; ClearXtFx1838(); ClearXtTotems1853(); /* t1853 */ ClearSupports1868(); /* t1868 */
        }
        void XtRunReset1838()
        {
            XtRage1838 = 0; XtCleaverHits1838 = 0; _xtRageGainAt1838 = -99f; _xtRageAcc1838 = 0f;
            _xtRoarN1838 = 0; _xtRoarUntil1838 = 0f; _xtFuryUntil1838 = 0f; _xtFightLatch1838 = false; _xtFightUntil1838 = _xtFightBank1838 = _xtFightPayLeft1838 = _xtFightPayRate1838 = 0f; XtFightBankV1838 = 0f;
            _xtRiteHealBudget1838 = TZ != null ? TZ.xtRiteHealCap1838 : 0f;
        }
        void XtFillUlt1838()
        {
            ZhMoveCd = ZhSpecCd = ZhUltCd = 0; var T = TZ; int u = XtUlt1838;
            if (u == 1) XtCleaverHits1838 = Mathf.Max(1, T.xtCleaverNeed1838);
            else if (u == 2) { XtRage1838 = Mathf.Max(1, T.xtRageNeed1838); _xtRageGainAt1838 = runTime; }
            else if (u == 3) { hp = Mathf.Min(hp, maxHp * T.xtFightArm1838 * 0.9f); _xtFightLatch1838 = true; }
        }

        // ---------------------------------------------------------------- icon hook (HA mockup set; procedural placeholder per missing file)
        public Texture2D XtIcon1838(string key)
        {
            if (key == null) return null; if (_xtIcon1838.TryGetValue(key, out var t)) return t;
            string dir = TZ != null ? TZ.xtIconDir1838 : ""; if (!string.IsNullOrEmpty(dir)) t = Resources.Load<Texture2D>(dir + "/icon_" + key + "_24");
            if (t != null) t.filterMode = FilterMode.Point; else t = XtIconPh1838(key);
            return _xtIcon1838[key] = t;
        }
        public bool XtIconIsPlaceholder1838(string key) => XtIcon1838(key) != null && XtIcon1838(key).name == "xt_ph";
        static Texture2D XtIconPh1838(string key)
        {   // PLACEHOLDER: 24x24 cell, slot-tinted axe-head mark (movement steel, special blood, ultimate brass); index pips on the top row
            int ix = System.Array.IndexOf(XtKeys1838, key); Color tint = ix < 4 ? (Color)XS : ix < 9 ? (Color)XRh : (Color)new Color32(0xd4, 0xa0, 0x4a, 255);
            var t = new Texture2D(24, 24, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, name = "xt_ph" };
            Color bg = XD, fr = new Color32(0x5a, 0x34, 0x3c, 255);
            for (int y = 0; y < 24; y++) for (int x = 0; x < 24; x++) t.SetPixel(x, y, x == 0 || y == 0 || x == 23 || y == 23 ? fr : bg);
            for (int y = 4; y < 20; y++) t.SetPixel(8, y, tint);                                   // haft
            for (int y = 12; y < 20; y++) for (int x = 9; x < 9 + (y - 11); x++) if (x < 18) t.SetPixel(x, y, tint); // blade
            int pip = ix < 0 ? 0 : (ix < 4 ? ix : ix < 9 ? ix - 4 : ix - 9); for (int q = 0; q <= pip; q++) t.SetPixel(3 + q * 2, 21, XW);
            if (key == "headlesswarriortotem" || key == "earthshakertotem")
            {   // t1853 PLACEHOLDER 24x24 until Hellord Art delivers icon_<key>_24.png
                for (int y = 0; y < 24; y++) for (int x = 0; x < 24; x++) t.SetPixel(x, y, x == 0 || y == 0 || x == 23 || y == 23 ? fr : bg);
                Color tt = key == "headlesswarriortotem" ? (Color)XRh : (Color)XE;
                for (int y = 3; y <= 10; y++) for (int x = 9; x <= 14; x++) t.SetPixel(x, y, tt); // post
                if (key == "headlesswarriortotem")
                {
                    for (int x = 6; x <= 17; x++) t.SetPixel(x, 11, XS); // shoulders, no head
                    for (int i = 0; i < 7; i++) t.SetPixel(16 + i / 3, 12 + i, new Color(0.45f, 0.22f, 0.12f)); // haft
                    for (int y = 17; y <= 20; y++) for (int x = 16; x <= 21; x++) t.SetPixel(x, y, XS); // axe
                }
                else
                {
                    for (int y = 11; y <= 16; y++) for (int x = 7; x <= 16; x++) { float dx = x - 11.5f, dy = y - 13.5f; if (dx * dx + dy * dy <= 22f) t.SetPixel(x, y, XS); } // drum
                    for (int a = 0; a < 16; a++) { float r = a * 3.1416f / 8f; t.SetPixel(11 + (int)(Mathf.Cos(r) * 8), 12 + (int)(Mathf.Sin(r) * 5), tt); } // ring
                }
                // PH letters on the top row so the icon is obviously a placeholder
                t.SetPixel(3, 21, new Color(1f, 0.92f, 0.2f)); t.SetPixel(4, 21, new Color(1f, 0.92f, 0.2f)); t.SetPixel(6, 21, new Color(1f, 0.92f, 0.2f)); t.SetPixel(7, 21, new Color(1f, 0.92f, 0.2f));
            }
            t.Apply(false, true); return t;
        }

        bool XtOk1838(Enemy e) => e != null && e.alive && !e.dying;
        /// <summary>Round ground effects use the house ground oval (t1822: same live radius + HellFX.GroundYSquash as the drawn disk; body radius inflates both axes).</summary>
        static bool XtIn1838(Vector2 c, Enemy e, float r) => InGroundOval(c, e.pos, r, e.radius);
        static float XtSq1838 => HellFX.GroundYSquash;
        public bool XtUltArmed1838
        {
            get
            {
                if (!XtOn1838 || ZhUltCd > 0.05f) return false; var T = TZ;
                switch (XtUlt1838)
                {
                    case 1: return XtCleaverHits1838 >= Mathf.Max(1, T.xtCleaverNeed1838);
                    case 2: return XtRage1838 >= Mathf.Max(1, T.xtRageNeed1838) && _xtFuryUntil1838 <= runTime;
                    case 3: return _xtFightLatch1838 && _xtFightUntil1838 <= runTime;
                    case 4: return true;
                    default: return false;
                }
            }
        }
        public float XtUltProg1838()
        {
            if (!XtOn1838) return 0f; var T = TZ; int u = XtUlt1838;
            if (u == 1) return XtCleaverHits1838 / (float)Mathf.Max(1, T.xtCleaverNeed1838);
            if (u == 2) return XtRage1838 / (float)Mathf.Max(1, T.xtRageNeed1838);
            if (u == 3) return maxHp > 0f ? Mathf.Clamp01((1f - hp / maxHp) / Mathf.Max(0.01f, 1f - T.xtFightArm1838)) : 0f;
            return u == 4 ? 1f : 0f;
        }
        /// <summary>Kit bar n/N for Heaven-Cleaver and Berserker Fury (false = no count).</summary>
        public bool XtUltCount1838(out int n, out int need)
        {
            n = need = 0; if (!XtOn1838) return false; var T = TZ; int u = XtUlt1838;
            if (u == 1) { need = Mathf.Max(1, T.xtCleaverNeed1838); n = Mathf.Min(XtCleaverHits1838, need); return true; }
            if (u == 2) { need = Mathf.Max(1, T.xtRageNeed1838); n = Mathf.Min(XtRage1838, need); return true; }
            return false;
        }

        // ---------------------------------------------------------------- shared rules
        /// <summary>§4 life cost: spend = min(intended, max(0, hp - floor x max)). The skill always fires. Not a hit: no Rage, no Fight On bank.</summary>
        float XtSpendLife1838(float intended)
        {
            float spend = Mathf.Min(Mathf.Max(0f, intended), Mathf.Max(0f, hp - TZ.xtLifeFloor1838 * maxHp));
            hp -= spend; XtLastSpend1838 = spend;
            if (spend > 0f) HordeFX.Number(HeroCenter + Vector2.up * 1.2f, Mathf.Max(1, Mathf.RoundToInt(spend)), false, 7772);
            return spend;
        }
        /// <summary>§2 Armour Broken: one timer + one amp per demon; reapply refreshes the timer and keeps the higher amp.</summary>
        public void XtApplyBreak1838(Enemy e, float dur, float amp)
        {
            if (!XtOk1838(e)) return; bool live = e.xtBrk1838 > runTime;
            e.xtBrkAmp1838 = live ? Mathf.Max(e.xtBrkAmp1838, amp) : amp; if (!live) e.xtBrkAt1838 = runTime; e.xtBrk1838 = runTime + dur;
            if (!live) Tint948(e, HellordTuning.I.bleedTint948, HellordTuning.I.bleedTintS948, XB);
        }
        public bool XtBroken1838(Enemy e) => e != null && e.xtBrk1838 > runTime;
        void XtStun1838(Enemy e, float s) { if (!XtOk1838(e)) return; e.stun53 = Mathf.Max(e.stun53, e.boss ? TZ.ggBossStun1682 : s); }
        void XtAddRage1838(int n)
        {
            if (n <= 0 || XtUlt1838 != 2 || _xtFuryUntil1838 > runTime || ZhUltCd > 0.05f) return;
            XtRage1838 = Mathf.Min(Mathf.Max(1, TZ.xtRageNeed1838), XtRage1838 + n); _xtRageGainAt1838 = runTime; _xtRageAcc1838 = 0f;
        }
        static bool XtMelee1838(SkillInst s) => s != null && (s.def.tags & STag.Melee) != 0 && (s.def.tags & STag.Hit) != 0;

        // ---------------------------------------------------------------- hooks called by HellordGame
        /// <summary>Hit (before Damage): Armour Broken amp on Physical hits (not DoT ticks) and the Berserker Fury damage x. Multiplicative with Shock.</summary>
        public float XtPreHit1838(Enemy e, SkillInst s, bool tick)
        {
            float m = 1f; if (e == null || s == null) return m;
            if (!tick && (s.def.tags & STag.Physical) != 0 && e.xtBrk1838 > runTime) m *= 1f + e.xtBrkAmp1838;
            if (XtOn1838 && _xtFuryUntil1838 > runTime) m *= TZ.xtFuryDmg1838;
            _xtKitHit1838 = !tick && IsXtSkill1838(s) && XtHfx1838; // t1838 HFX flash cap (read + cleared in Damage)
            return m;
        }
        /// <summary>Hit (after Damage): Rage on hits dealt, Heaven-Cleaver count, Dance stacks, Blood Rite + Fight On heals.</summary>
        public void XtPostHit1838(Enemy e, SkillInst s, bool tick, bool bleeding0)
        {
            if (!XtOn1838 || tick || e == null || s == null || (s.def.tags & STag.Hit) == 0) return; var T = TZ;
            XtAddRage1838(e.boss ? T.xtRageOnBoss1838 : e.elite ? T.xtRageOnElite1838 : T.xtRageOnHit1838);
            if (!XtMelee1838(s)) return;
            if (XtUlt1838 == 1 && bleeding0 && ZhUltCd <= 0.05f) XtCleaverHits1838 = Mathf.Min(Mathf.Max(1, T.xtCleaverNeed1838), XtCleaverHits1838 + 1);
            if (_xtDanceUntil1838 > runTime) XtDanceStacks1838 = Mathf.Min(Mathf.Max(0, T.xtDanceCap1838), XtDanceStacks1838 + 1);
            if (XtSpec1838 == 5) foreach (var z in _xtZones1838) if (z.kind == 1 && z.t >= z.delay && XtIn1838(z.p, e, z.r))
            {
                float h = Mathf.Min(T.xtRiteHeal1838, _xtRiteHealBudget1838); if (h > 0f) { _xtRiteHealBudget1838 -= h; Heal53(h); } break;
            }
            if (_xtFightUntil1838 > runTime) { float h = T.xtFightHeal1838 * maxHp; hp = Mathf.Min(maxHp, hp + h); XtFightHeals1838++; }
        }
        /// <summary>Damage: Mark of the Headsman banks hit + bleed-tick damage the marked demon takes.</summary>
        public void XtOnDamage1838(Enemy e, float dmg, bool dot)
        {
            if (e == null) return;
            if (e == _xtMark1838 && _xtMarkUntil1838 > runTime && dmg > 0f) _xtMarkBank1838 += dmg;
            if (XtProbeOn1838) { XtProbeDmg1838.TryGetValue(e.id, out float v); XtProbeDmg1838[e.id] = v + (dot ? 0f : dmg); if (!dot) { XtProbeN1838.TryGetValue(e.id, out int n); XtProbeN1838[e.id] = n + 1; XtProbeLast1838[e.id] = dmg; } }
        }
        // t1838 playtest probe: non-DoT hit damage / count / last hit per demon id (off in play)
        [System.NonSerialized] public bool XtProbeOn1838;
        [System.NonSerialized] public readonly Dictionary<int, float> XtProbeDmg1838 = new Dictionary<int, float>(), XtProbeLast1838 = new Dictionary<int, float>();
        [System.NonSerialized] public readonly Dictionary<int, int> XtProbeN1838 = new Dictionary<int, int>();
        /// <summary>Bleed tick multiplier: Blood Rite aggravate (inside the circle) x Berserker Fury.</summary>
        public float XtBleedK1838(Enemy e)
        {
            if (!XtOn1838 || e == null) return 1f; float k = 1f;
            if (e.xtRite1838 > runTime) k *= TZ.xtRiteAggro1838;
            if (_xtFuryUntil1838 > runTime) k *= TZ.xtFuryBleed1838;
            return k;
        }
        /// <summary>KillEnemy: the marked demon's burst (once).</summary>
        public void XtOnKill1838(Enemy e) { if (e != null && e == _xtMark1838) XtMarkBurst1838(e.pos); }
        /// <summary>HurtHero (before armour): Armour Broken attacker deals less; Berserker Fury taken x. Enemy damage only.</summary>
        public float XtHurtMul1838(bool contact)
        {
            var by = contact ? _hurtBy53 : _xtBulletBy1838; _xtBulletBy1838 = null;
            float m = 1f; if (by != null && by.xtBrk1838 > runTime) m *= 1f - TZ.xtBreakWeak1838;
            if (XtOn1838 && _xtFuryUntil1838 > runTime) m *= TZ.xtFuryTaken1838;
            return m;
        }
        /// <summary>HurtHero (final damage known): Rage on hits taken; Fight On banks the hit instead (true = not applied).</summary>
        public bool XtHurtBank1838(float dmg, bool contact)
        {
            if (!XtOn1838 || dmg <= 0f) return false; var T = TZ;
            XtAddRage1838(T.xtRageOnTaken1838);
            if (_xtFightUntil1838 <= runTime) return false;
            _xtFightBank1838 = Mathf.Min(T.xtFightBank1838 * maxHp, _xtFightBank1838 + dmg); XtFightBankV1838 = _xtFightBank1838; if (XtHfx1838) XtHAbsorbChest1838();
            _iframe = contact ? HeroIFrame / Mathf.Max(0.5f, HellordTuning.I.contactIFrameDiv) : HeroIFrame; _hurtT = 0.12f;
            return true;
        }
        /// <summary>Fire49: who fired (for Armour Broken weakness on bullets). Only looked up in a Xingtian run.</summary>
        Enemy XtShooter1838(Vector2 p) { if (!XtOn1838) return null; int i = Nearest(p, 2.5f, -1); return i >= 0 ? _en[i] : null; }
        public float XtMoveMul1838() => !XtOn1838 || _xtDanceUntil1838 <= runTime ? 1f : 1f + XtDanceStacks1838 * TZ.xtDanceMove1838;
        public float XtBasicCdK1838(SkillInst s)
        {
            if (!XtOn1838 || s == null || s != _basic1517) return 1f; float a = 0f;
            if (_xtDanceUntil1838 > runTime) a += XtDanceStacks1838 * TZ.xtDanceAtk1838;
            if (_xtFuryUntil1838 > runTime) a += TZ.xtFuryAtk1838;
            return 1f / (1f + a);
        }
        /// <summary>HellordSkills: a Chop / Slam cast is about to happen; its first hit may take a Roar aftershock charge.</summary>
        void XtArmAfter1838() { _xtAfterArm1838 = XtOn1838 && _xtRoarN1838 > 0 && _xtRoarUntil1838 > runTime; }
        /// <summary>PbHit1567: first Chop / Slam hit of the cast spends one charge -> one aftershock ring at that hit.</summary>
        void XtBasicHit1838(Enemy e, SkillInst s)
        {
            if (!_xtAfterArm1838 || e == null || s == null || (s.def.id != SkillId.HeadsmansChop && s.def.id != SkillId.EarthSplittingSlam)) return;
            _xtAfterArm1838 = false; if (_xtRoarN1838 <= 0 || _xtRoarUntil1838 <= runTime) return; _xtRoarN1838--;
            int k = XtK1838(1, 3); float r = ZkR1651(k, HellordTuning.I.chopWaveRU1567), dmg = ZkHit1651(k) * TZ.xtRoarAfter1838; var si = ZkI1651(k); Vector2 at = e.pos;
            Query(at, r, _xtq1838, true);
            foreach (int ei in _xtq1838) { var o = _en[ei]; if (!XtOk1838(o) || !XtIn1838(at, o, r)) continue; Vector2 d = o.pos - at; Hit(o, dmg, si, (d.sqrMagnitude > 1e-4f ? d.normalized : Vector2.up) * 0.5f); }
            XtAftershocks1838++; XtFxAdd1838("XTFX_Aftershock", 0, at, at, r, 0f, 0.3f, XRh); XtHChopWave1838(at, XPx(r)); HellordAudio.Play("gore_splat", 0.8f);
        }
        /// <summary>V49 bullets: Gan Shield Guard catches bullets that reach the front arc (true = absorbed) and throws a bolt back.</summary>
        bool XtGuardCatch1838(EB49 b, float hitR)
        {
            if (!XtOn1838 || XtMove1838 != 4 || _xtGuardT1838 <= 0f || _xtGuardN1838 <= 0) return false; var T = TZ;
            Vector2 to = b.p - _heroPos; if (to.magnitude > hitR + T.xtGuardShieldU1838) return false;
            Vector2 face = XtAim1838(_heroPos); if (Vector2.Angle(face, to) > T.xtGuardArc1838 * 0.5f) return false;
            _xtGuardN1838--; XtGuardCatches1838++; int k = XtK1838(0, 4);
            Vector2 o = _heroPos + face * T.xtGuardShieldU1838; XtHAbsorb1838(o + Vector2.up * 0.6f); int t = Nearest(o, ZkR1651(k, T.xtGuardBoltR1838), -1);
            Vector2 dir = t >= 0 ? (_en[t].pos - o).normalized : face; float rng = T.xtGuardBoltR1838;
            _xtBolts1838.Add(new XtBolt { p = o, v = dir * T.xtGuardBoltSpd1838, life = rng / Mathf.Max(0.1f, T.xtGuardBoltSpd1838), dmg = ZkHit1651(k) * T.xtGuardDmg1838 }); XtBolts1838++;
            HordeFX.CheapBurst(o + Vector2.up * 0.6f, XB, 5); HellordAudio.Play("frost_cleave", 1.8f);
            if (_xtGuardN1838 <= 0) _xtGuardT1838 = 0f; return true;
        }
        Vector2 XtAim1838(Vector2 from) { Vector2 d = MouseWorld() - from; return d.sqrMagnitude > 1e-4f ? d.normalized : (_lastDir.sqrMagnitude > 1e-4f ? _lastDir.normalized : Vector2.right); }

        // ---------------------------------------------------------------- update
        void UpdateXt1838(float dt)
        {
            if (XtOn1838)
            {
                ZhMoveCd = Mathf.Max(0f, ZhMoveCd - dt); ZhSpecCd = Mathf.Max(0f, ZhSpecCd - dt); ZhUltCd = Mathf.Max(0f, ZhUltCd - dt);
                bool free = mode == Mode.Play && !_tmOpen && _pickCool716 <= 0f;
                if (free && HInput.SpecialDown1618()) XtSpecial1838();
                if (free && HInput.UltDown1618()) XtUltimate1838();
                TickXtMeters1838(dt); TickXtMove1838(dt); TickXtSpec1838(dt); TickXtUlt1838(dt); TickXtStatus1838();
                if (XtHfx1838) { XtHGuardFrame1838(); XtHDanceFrame1838(); XtHFuryFrame1838(); XtHFightFrame1838(); } // t1838 HFX v3 per-frame hooks
            }
            UpdateXtTotems1853(dt); /* t1853 totem LMB basics (also tick when the kit is off, if a totem skill is equipped) */
            XtFxTick1838(dt); XtHTick1838(dt);
        }
        void TickXtMeters1838(float dt)
        {
            var T = TZ;
            if (XtRage1838 > 0 && runTime - _xtRageGainAt1838 > T.xtRageGrace1838)
            { _xtRageAcc1838 += T.xtRageDecay1838 * dt; int d = Mathf.FloorToInt(_xtRageAcc1838); if (d > 0) { _xtRageAcc1838 -= d; XtRage1838 = Mathf.Max(0, XtRage1838 - d); } }
            if (XtUlt1838 == 3 && maxHp > 0f) { float f = hp / maxHp; if (f < T.xtFightArm1838) _xtFightLatch1838 = true; else if (f > T.xtFightDisarm1838) _xtFightLatch1838 = false; }
            _xtRiteHealBudget1838 = Mathf.Min(T.xtRiteHealCap1838, _xtRiteHealBudget1838 + T.xtRiteHealCap1838 * dt);
        }
        void TickXtStatus1838()
        {   // Armour Broken pip: HFX kit on = XTFX5_ArmourBroken (HA v2 V2-A head mark, t1960); kit off = a 2 px brass plate placeholder.
            if (XtHfx1838) { XtHBrokenFrame1838(); return; } // t1838 HFX v3: pip + brass tint
            // t1960: the legacy XTFX_ArmourBroken material (old v1 art) is never drawn: this kit-off path only draws the placeholder discs.
            if (_en == null) return;
            for (int i = 0; i < _en.Length; i++)
            {
                var e = _en[i]; if (e == null || !e.alive || e.xtBrk1838 <= runTime) continue;
                Vector2 p = e.pos + Vector2.up * (e.hitY * 1.8f + 0.25f);
                ZDiscO1618(p, 0.16f, XD, YSort(e.pos.y) + 8); ZDiscO1618(p, 0.11f, XB, YSort(e.pos.y) + 9);
            }
        }

        // ---------------------------------------------------------------- MOVEMENT (layered on Dash49; on cooldown = the plain dash)
        void XtDashStart1838(Vector2 p0)
        {
            if (!XtOn1838) return; int m = XtMove1838; if (m == 0 || ZhMoveCd > 0f) return;
            var T = TZ; int k = XtK1838(0, m); XtCasts1838++; _xtPendMove1838 = m; _xtDash0_1838 = p0; _xtRushHit1838.Clear();
            ZhMoveCd = ZkCd1651(k, m == 1 ? T.xtRushCd1838 : m == 2 ? T.xtLeapCd1838 : m == 3 ? T.xtWhirlCd1838 : T.xtGuardCd1838);
        }
        /// <summary>Dash49 after the direction is set (same frame as the start).</summary>
        void XtDashAfter1838()
        {
            int m = _xtPendMove1838; if (m == 0 || !XtOn1838) return; var T = TZ;
            if (m == 2)
            {   // leap toward the cursor; untargetable for the leap only
                _dashDir49 = XtAim1838(_heroPos); _iframe = Mathf.Max(_iframe, T49.dashTimeS49);
                HellordAudio.Play("oxhead_lunge_dash", 1.2f); XtHLeapStart1838(_heroPos, _dashDir49, T49.dashDistU49 * T.xtLeapDistMul1838, T49.dashTimeS49);
            }
            else if (m == 3) { _xtWhirlN1838 = 0; XtWhirlCheck1838(); }
            else if (m == 1) { HellordAudio.Play("oxhead_lunge_dash", 1.0f); float L = T49.dashDistU49; Vector2 b = _heroPos + _dashDir49 * L; XtFxAdd1838("XTFX_StampedeShield", 3, _heroPos, b, 0f, ZkR1651(XtK1838(0, 1), T.xtRushW1838), T49.dashTimeS49 + 0.15f, XS); XtHStampede1838(_heroPos, _dashDir49, L, ZkR1651(XtK1838(0, 1), T.xtRushW1838), T49.dashTimeS49); }
        }
        /// <summary>Dash49 distance multiplier for the running dash (Earthshaker Leap).</summary>
        float XtDashDistMul1838() => XtOn1838 && _xtPendMove1838 == 2 ? TZ.xtLeapDistMul1838 : 1f;
        /// <summary>Dash49 per-step while the dash moves (Shield Stampede strip).</summary>
        void XtDashTick1838()
        {
            if (!XtOn1838 || _xtPendMove1838 != 1) return; var T = TZ; int k = XtK1838(0, 1);
            float half = ZkR1651(k, T.xtRushW1838) * 0.5f, dmg = ZkHit1651(k) * T.xtRushDmg1838; var s = ZkI1651(k);
            Vector2 dir = _dashDir49.sqrMagnitude > 1e-4f ? _dashDir49.normalized : Vector2.right, n = new Vector2(-dir.y, dir.x);
            Query(_heroPos, half + 0.6f, _xtq1838, true);
            foreach (int ei in _xtq1838)
            {
                var e = _en[ei]; if (!XtOk1838(e) || _xtRushHit1838.Contains(e.id)) continue;
                Vector2 v = e.pos - _heroPos; float along = Vector2.Dot(v, dir), side = Vector2.Dot(v, n);
                if (Mathf.Abs(side) > half + e.radius || along < -e.radius || along > half + e.radius) continue;
                _xtRushHit1838.Add(e.id); Vector2 sd = n * (side >= 0f ? 1f : -1f);
                Hit(e, dmg, s, Vector2.zero); if (!e.boss) e.push += sd * T.xtRushShove1838 * 8f; // push decays at 8/s -> about xtRushShove u
                XtStun1838(e, T.xtRushStag1838); XtHStagger1838(e, T.xtRushStag1838); XtHBurst1838(e.pos, sd); if (_xtRushHit1838.Count == 1) { XtShake1838(T.xtFxShRush1838); XtHitStop1838(T.xtFxStopRush1838); }
            }
        }
        /// <summary>Dash49 when the dash ends.</summary>
        void XtDashEnd1838()
        {
            int m = _xtPendMove1838; _xtPendMove1838 = 0; if (m == 0 || !XtOn1838) return; var T = TZ;
            if (m == 2)
            {
                int k = XtK1838(0, 2); float r = ZkR1651(k, T.xtLeapR1838), dmg = ZkHit1651(k) * T.xtLeapDmg1838; var s = ZkI1651(k); Vector2 at = _heroPos;
                Query(at, r, _xtq1838, true);
                foreach (int ei in _xtq1838) { var e = _en[ei]; if (!XtOk1838(e)) continue; Vector2 v = e.pos - at; float d = v.magnitude; if (!XtIn1838(at, e, r)) continue; Hit(e, dmg, s, (d > 0.05f ? v / d : Vector2.up) * T.xtLeapKnock1838); }
                AftershockRoll1868(s, at, r, dmg); /* t1868 Aftershock (Slam): the landing repeats on the same spot */ XtPlantCrack1838(at, k); if (!XtHfx1838) ScreenShake.Add(2f, 0.15f); else { XtShake1838(T.xtFxShLeap1838); XtHitStop1838(T.xtFxStopLeap1838); } HellordAudio.Play("oxhead_stomp_strike", 0.9f);
                XtFxAdd1838("XTFX_LeapSlam", 0, at, at, r, 0f, 0.35f, XE); XtHSlam1838(at, r, Mathf.Atan2(_dashDir49.y, _dashDir49.x), false);
            }
            else if (m == 3) XtWhirlCheck1838();
            else if (m == 4)
            {
                int k = XtK1838(0, 4); _xtGuardT1838 = ZkDur1651(k, T.xtGuardDur1838); _xtGuardN1838 = Mathf.Max(1, T.xtGuardN1838);
                HellordAudio.Play("curse_rune_arm", 1.4f);
            }
        }
        void XtWhirlCheck1838()
        {
            var T = TZ; int k = XtK1838(0, 3); float r = ZkR1651(k, T.xtWhirlR1838), dmg = ZkHit1651(k) * T.xtWhirlDmg1838; var s = ZkI1651(k); Vector2 at = _heroPos;
            Query(at, r, _xtq1838, true);
            foreach (int ei in _xtq1838) { var e = _en[ei]; if (!XtOk1838(e)) continue; Vector2 v = e.pos - at; float d = v.magnitude; if (!XtIn1838(at, e, r)) continue; Hit(e, dmg, s, (d > 0.05f ? v / d : Vector2.up) * 0.4f); XtHBurst1838(e.pos, d > 0.05f ? v / d : Vector2.up); }
            XtShake1838(T.xtFxShWhirl1838); HellordAudio.Play("frost_cleave", 1.3f); XtFxAdd1838("XTFX_WhirlSpin", 5, at, at, r, 0f, 0.2f, XS, o => _heroPos); XtHWhirl1838(r, _dashDir49.sqrMagnitude > 1e-4f ? _dashDir49 : _lastDir);
        }
        /// <summary>One Earth-Splitting Slam crack field in the shared list (same cap / life / slow / erupt as the basic). Erupt = kit hit x eruptMul1567.</summary>
        void XtPlantCrack1838(Vector2 at, int k, float lifeMul = 1f)
        {
            var P = HellordTuning.I; while (_pbCracks.Count >= Mathf.Max(1, P.crackCap1567)) _pbCracks.RemoveAt(0);
            AtCrackLife2170(P.crackLifeS1567 * lifeMul); /* t2170 autotest recorder */ _pbCracks.Add(new PbCrack { p = at, life = P.crackLifeS1567 * lifeMul, dmg = ZkHit1651(k) * P.eruptMul1567, s = ZkI1651(k), seed = 7001 + XtCasts1838 });
        }
        void TickXtMove1838(float dt)
        {
            var T = TZ;
            if (_xtGuardT1838 > 0f)
            {
                _xtGuardT1838 -= dt; if (_xtGuardT1838 <= 0f) _xtGuardN1838 = 0;
                Vector2 f = XtAim1838(_heroPos); float ang = Mathf.Atan2(f.y, f.x);
                XtFxDraw1838("XTFX_GuardShield", 4, _heroPos + Vector2.up * 0.5f, Vector2.zero, T.xtGuardShieldU1838 + 0.3f, T.xtGuardArc1838, ang, _xtGuardN1838 / (float)Mathf.Max(1, T.xtGuardN1838), XB, YSort(_heroPos.y) + 55);
            }
            for (int i = _xtBolts1838.Count - 1; i >= 0; i--)
            {
                var b = _xtBolts1838[i]; b.life -= dt; b.age += dt; Vector2 p0 = b.p; b.p += b.v * dt; bool done = b.life <= 0f;
                if (!done) { int t = Nearest(b.p, 0.5f + 0.9f, -1); if (t >= 0 && (_en[t].pos - b.p).magnitude <= _en[t].radius + 0.35f) { int k = XtK1838(0, 4); Hit(_en[t], b.dmg, ZkI1651(k), b.v.normalized * 0.4f); done = true; } }
                float ang = Mathf.Atan2(b.v.y, b.v.x);
                XtFxDraw1838("XTFX_GuardBolt", 3, p0 + Vector2.up * 0.6f, b.p + Vector2.up * 0.6f, 0f, 0.14f, ang, 1f, XB, YSort(b.p.y) + 50); if (XtHfx1838) XtHBolt1838(b.p + Vector2.up * 0.6f, b.v, b.age);
                if (done) _xtBolts1838.RemoveAt(i);
            }
        }

        // ---------------------------------------------------------------- SPECIALS (RMB)
        void XtSpecial1838()
        {
            int sp = XtSpec1838; if (sp == 0) return; if (ZhSpecCd > 0f) { HellordAudio.Play("basic_not_ready", 0.7f); return; }
            int k = XtK1838(1, sp); var T = TZ; Vector2 cur = MouseWorld(); ClampToRoom(ref cur, 4); XtCasts1838++;
            if (sp == 1)
            {   // Mark of the Headsman: the demon nearest the cursor; a miss still goes on cooldown
                if (_xtMark1838 != null && _xtMarkUntil1838 > runTime) XtMarkBurst1838(_xtMark1838.pos);
                Enemy best = null; float bd = T.xtMarkPick1838; Query(cur, T.xtMarkPick1838, _xtq1838);
                foreach (int ei in _xtq1838) { var e = _en[ei]; if (!XtOk1838(e)) continue; float d = (BodyCentre1595(e) - cur).magnitude; if (d < bd) { bd = d; best = e; } }
                ZhSpecCd = ZkCd1651(k, T.xtMarkCd1838);
                if (best == null) { HellordAudio.Play("basic_not_ready", 0.7f); return; }
                _xtMark1838 = best; _xtMarkUntil1838 = runTime + ZkDur1651(k, T.xtMarkLife1838); _xtMarkBank1838 = 0f; _xtMarkAt1838 = runTime; HellordAudio.Play("curse_rune_arm", 0.8f);
            }
            else if (sp == 2)
            {   // Sundering Curse: delayed zone; Armour Broken while inside
                float r = ZkR1651(k, T.xtBreakR1838);
                _xtZones1838.Add(new XtZone { kind = 0, p = cur, r = r, delay = T.xtBreakDelay1838, life = T.xtBreakDelay1838 + ZkDur1651(k, T.xtBreakDur1838) });
                ZhSpecCd = ZkCd1651(k, T.xtBreakCd1838); HellordAudio.Play("curse_rune_arm", 1.0f);
            }
            else if (sp == 3)
            {   // Roar of the Headless: around you (the navel-mouth), dmg + knock + stun; aftershock charges for Chop / Slam
                float r = ZkR1651(k, T.xtRoarR1838), dmg = ZkHit1651(k) * T.xtRoarDmg1838; var s = ZkI1651(k); Vector2 at = _heroPos;
                Query(at, r, _xtq1838, true);
                foreach (int ei in _xtq1838) { var e = _en[ei]; if (!XtOk1838(e)) continue; Vector2 v = e.pos - at; float d = v.magnitude; if (!XtIn1838(at, e, r)) continue; Hit(e, dmg, s, (d > 0.05f ? v / d : Vector2.up) * T.xtRoarKnock1838); XtStun1838(e, T.xtRoarStun1838); XtHStun1838(e, T.xtRoarStun1838, d / Mathf.Max(0.01f, r)); }
                _xtRoarN1838 = Mathf.Max(0, T.xtRoarCharges1838); _xtRoarUntil1838 = runTime + T.xtRoarChargeS1838;
                ZhSpecCd = ZkCd1651(k, T.xtRoarCd1838); HellordAudio.Play("oxhead_stomp_strike", 1.3f); if (!XtHfx1838) ScreenShake.Add(2f, 0.1f); else XtShake1838(T.xtFxShRoar1838);
                XtFxAdd1838("XTFX_Roar", 0, at, at, r, 0f, 0.35f, XR); XtHRoar1838(at, r);
            }
            else if (sp == 4)
            {   // Shield-and-Axe Dance
                _xtDanceUntil1838 = runTime + ZkDur1651(k, T.xtDanceDur1838); XtDanceStacks1838 = 0;
                ZhSpecCd = ZkCd1651(k, T.xtDanceCd1838); HellordAudio.Play("pact_unlock", 1.5f);
            }
            else if (sp == 5)
            {   // Blood Rite: life cost (floor), then the circle
                XtSpendLife1838(T.xtRiteCost1838 * hp);
                float r = ZkR1651(k, T.xtRiteR1838);
                _xtZones1838.Add(new XtZone { kind = 1, p = cur, r = r, delay = 0f, life = ZkDur1651(k, T.xtRiteDur1838) });
                ZhSpecCd = ZkCd1651(k, T.xtRiteCd1838); HellordAudio.Play("pool_cast", 0.8f);
            }
        }
        void XtMarkBurst1838(Vector2 at)
        {
            var m = _xtMark1838; float bank = _xtMarkBank1838; _xtMark1838 = null; _xtMarkUntil1838 = 0f; _xtMarkBank1838 = 0f; if (m == null) return;
            var T = TZ; int k = XtK1838(1, 1); float r = ZkR1651(k, T.xtMarkR1838), dmg = bank * T.xtMarkShare1838; var s = ZkI1651(k);
            XtMarkBursts1838++; XtLastMarkBurst1838 = dmg;
#if HELLORD_AUTOTEST
            VzQuery2170(r); // t2170: the burst radius is only queried when the bank holds damage; record it on every burst
#endif
            if (dmg > 0f)
            {
                Query(at, r, _xtq1838, true); var hitL = new List<Enemy>();
                foreach (int ei in _xtq1838) { var e = _en[ei]; if (!XtOk1838(e) || e == m || !XtIn1838(at, e, r)) continue; hitL.Add(e); }
                foreach (var e in hitL) Hit(e, dmg, s, (e.pos - at).normalized * 0.4f); // innate Bleed applies through Hit
            }
            HellordAudio.Play("gore_splat", 0.7f); XtFxAdd1838("XTFX_HeadsmanBurst", 0, at, at, r, 0f, 0.35f, XR); XtHMarkBurst1838(at, r, XtHeadPx1838(m), Mathf.Clamp01(bank / Mathf.Max(1f, m.maxHp)));
        }
        void TickXtSpec1838(float dt)
        {
            var T = TZ;
            if (_xtMark1838 != null)
            {
                if (_xtMarkUntil1838 <= runTime || !_xtMark1838.alive) XtMarkBurst1838(_xtMark1838.pos);
                else { var e = _xtMark1838; Vector2 p = e.pos + Vector2.up * (e.hitY * 1.8f + 0.45f); float ch = Mathf.Clamp01(_xtMarkBank1838 / Mathf.Max(1f, e.maxHp)); XtFxDraw1838("XTFX_HeadsmanMark", 2, p, p, 0.2f + 0.25f * ch, 0f, 0f, ch, XR, YSort(e.pos.y) + 12); if (XtHfx1838) XtHMarkFrame1838(e, ch); }
            }
            // zones: refresh statuses inside (one query per zone per frame)
            if (_en != null) for (int i = 0; i < _en.Length; i++) { var e = _en[i]; if (e != null && e.xtRite1838 > runTime + 0.2f) e.xtRite1838 = runTime + 0.2f; }
            for (int zi = _xtZones1838.Count - 1; zi >= 0; zi--)
            {
                var z = _xtZones1838[zi]; z.t += dt; if (z.t >= z.life) { _xtZones1838.RemoveAt(zi); continue; }
                bool live = z.t >= z.delay; int ord = FbGround + YSort(z.p.y) + 30;
                if (z.kind == 0)
                {
                    float ch = z.delay > 0f ? Mathf.Clamp01(z.t / z.delay) : 1f;
                    XtFxDraw1838("XTFX_SunderCurse", live ? 1 : 6, z.p, z.p, z.r, 0f, 0f, ch, XB, ord); if (XtHfx1838) XtHZoneFrame1838(z);
                    if (!live) continue; int k = XtK1838(1, 2); float dur = ZkDur1651(k, T.xtBreakS1838);
                    Query(z.p, z.r, _xtq1838, true);
                    foreach (int ei in _xtq1838) { var e = _en[ei]; if (XtOk1838(e) && XtIn1838(z.p, e, z.r)) XtApplyBreak1838(e, dur, T.xtBreakAmp1838 * CurseMul1868(SkillId.XtSunderingCurse) /* t1868 Heightened Curse */); }
                }
                else
                {
                    XtFxDraw1838("XTFX_BloodRite", 1, z.p, z.p, z.r, 0f, 0f, 1f - z.t / z.life, XR, ord); if (XtHfx1838) XtHZoneFrame1838(z);
                    int k = XtK1838(1, 5); var s = ZkI1651(k); float bleedHit = ZkHit1651(k);
                    Query(z.p, z.r, _xtq1838, true);
                    foreach (int ei in _xtq1838)
                    {
                        var e = _en[ei]; if (!XtOk1838(e) || !XtIn1838(z.p, e, z.r)) continue;
                        e.xtRite1838 = runTime + 0.2f; // aggravated while inside (XtBleedK1838)
                        if (e.bleedT <= 0.1f) ApplyStatus(e, Status.Bleed, bleedHit, 1f, s); // demons inside bleed (kit hit x StBleedDps1825)
                    }
                }
            }
            if (_xtDanceUntil1838 > runTime)
            {   // PLACEHOLDER dance read: stack pips over the hero (XTFX_Dance when delivered)
                int cap = Mathf.Max(1, T.xtDanceCap1838);
                if (!XtHfx1838 && !XtFxQuad1838("XTFX_Dance", _heroPos, new Vector4(-24, -8, 48, 48), ZhHeroOrd1625 + 2, runTime, new[] { ZP.F("_Charge", XtDanceStacks1838 / (float)cap) }))
                    for (int q = 0; q < cap; q++) { Vector2 p = _heroPos + new Vector2((q - (cap - 1) * 0.5f) * 0.18f, 2.3f); ZDiscO1618(p, 0.06f, q < XtDanceStacks1838 ? XO : XD, ZhHeroOrd1625 + 3); }
            }
            else if (XtDanceStacks1838 != 0) XtDanceStacks1838 = 0;
            if (_xtRoarN1838 > 0 && _xtRoarUntil1838 <= runTime) _xtRoarN1838 = 0;
        }

        // ---------------------------------------------------------------- ULTIMATES (R)
        void XtUltimate1838()
        {
            int u = XtUlt1838; if (u == 0) return; if (!XtUltArmed1838) { HellordAudio.Play("basic_not_ready", 0.6f); return; }
            int k = XtK1838(2, u); var T = TZ; Vector2 cur = MouseWorld(); ClampToRoom(ref cur, 4); XtCasts1838++;
            if (u == 1)
            {
                XtCleaverHits1838 = 0; _xtFalls1838.Add(new XtFall { p = cur, fall = T.xtCleaverFall1838, ang = Mathf.Atan2(cur.y - _heroPos.y, cur.x - _heroPos.x) });
                ZhUltCd = ZkCd1651(k, T.xtCleaverCd1838); HellordAudio.Play("curse_rune_arm", 0.6f);
            }
            else if (u == 2)
            {
                XtRage1838 = 0; _xtFuryUntil1838 = runTime + ZkDur1651(k, T.xtFuryDur1838); _xtFuryAt1838 = runTime;
                ZhUltCd = ZkCd1651(k, T.xtFuryCd1838); HellordAudio.Play("pact_unlock", 0.8f); if (!XtHfx1838) ScreenShake.Add(2f, 0.12f); else XtShake1838(T.xtFxShFury1838);
                XtFxAdd1838("XTFX_Fury", 0, _heroPos + Vector2.up * 0.7f, _heroPos, 1.2f, 0f, 0.25f, XR, o => _heroPos + Vector2.up * 0.7f);
            }
            else if (u == 3)
            {
                _xtFightUntil1838 = runTime + ZkDur1651(k, T.xtFightDur1838); _xtFightAt1838 = runTime; _xtFightBank1838 = 0f; XtFightBankV1838 = 0f; _xtFightLatch1838 = false;
                ZhUltCd = ZkCd1651(k, T.xtFightCd1838); HellordAudio.Play("pact_unlock", 0.7f); XtHitStop1838(T.xtFxStopFight1838);
            }
            else if (u == 4)
            {
                XtSpendLife1838(T.xtSunderCost1838 * hp);
                Vector2 dir = XtAim1838(_heroPos);
                _xtFis1838.Add(new XtFis { a = _heroPos, dir = dir, len = ZkR1651(k, T.xtSunderLen1838), w = ZkR1651(k, T.xtSunderW1838), groundLife = ZkDur1651(k, T.xtSunderGround1838), t = -1e-4f });
                ZhUltCd = ZkCd1651(k, T.xtSunderCd1838); HellordAudio.Play("oxhead_stomp_strike", 0.6f); ScreenShake.Add(3f, 0.25f);
            }
        }
        /// <summary>True when p is inside the fissure strip [a, a + dir * reach] of half width hw (+ body radius).</summary>
        static bool XtInStrip1838(Vector2 p, Vector2 a, Vector2 dir, float reach, float hw, float rad)
        {
            Vector2 v = p - a; float along = Vector2.Dot(v, dir); if (along < -rad || along > reach + rad) return false;
            return Mathf.Abs(v.x * dir.y - v.y * dir.x) <= hw + rad;
        }
        void TickXtUlt1838(float dt)
        {
            var T = TZ;
            for (int i = _xtFalls1838.Count - 1; i >= 0; i--)
            {
                var f = _xtFalls1838[i]; f.t += dt; int k = XtK1838(2, 1); float r = ZkR1651(k, T.xtCleaverR1838);
                if (f.t < f.fall) { XtFxDraw1838("XTFX_CleaverFall", 6, f.p, f.p, r, 0f, 0f, f.t / Mathf.Max(0.01f, f.fall), XR, FbGround + YSort(f.p.y) + 30); if (XtHfx1838) XtHCleaverFall1838(f, r); continue; }
                _xtFalls1838.RemoveAt(i); var s = ZkI1651(k); float hit = ZkHit1651(k);
                Query(f.p, r, _xtq1838, true);
                foreach (int ei in _xtq1838) { var e = _en[ei]; if (!XtOk1838(e)) continue; Vector2 v = e.pos - f.p; float d = v.magnitude; if (!XtIn1838(f.p, e, r)) continue; Hit(e, hit * (e.boss ? T.xtCleaverBoss1838 : T.xtCleaverDmg1838), s, (d > 0.05f ? v / d : Vector2.up) * 1.2f); }
                XtPlantCrack1838(f.p, k, ZkI1651(k).Dur(1f)); if (!XtHfx1838) ScreenShake.Add(4f, 0.3f); else { XtShake1838(T.xtFxShCleaver1838); XtHitStop1838(T.xtFxStopCleaver1838); } HellordAudio.Play("oxhead_stomp_strike", 0.5f);
                XtFxAdd1838("XTFX_CleaverImpact", 0, f.p, f.p, r, 0f, 0.45f, XR); XtHSlam1838(f.p, r, f.ang, true);
            }
            if (_xtFuryUntil1838 > runTime && !XtHfx1838)
            {   // PLACEHOLDER: red pulse under the hero while the fury lasts
                float pul = 0.35f + 0.15f * Mathf.Sin(runTime * 12f); ZDiscO1618(_heroPos + Vector2.up * 0.1f, 0.75f, new Color(XR.r, XR.g, XR.b, pul), YSort(_heroPos.y) - 2, 0.5f);
            }
            if (_xtFightUntil1838 > 0f)
            {
                if (_xtFightUntil1838 <= runTime)
                {   // window ended: the bank bleeds off over xtFightPay1838 (cannot take you below 1 HP)
                    _xtFightUntil1838 = 0f; _xtFightPayLeft1838 = _xtFightBank1838; _xtPayTotal1838 = _xtFightBank1838; _xtPayAt1838 = runTime; _xtFightPayRate1838 = _xtFightBank1838 / Mathf.Max(0.05f, T.xtFightPay1838); _xtFightBank1838 = 0f;
                }
                else
                {
                    float ch = _xtFightBank1838 / Mathf.Max(1f, T.xtFightBank1838 * maxHp);
                    if (!XtHfx1838)
                        ZRingO1618(_heroPos + Vector2.up * 0.9f, 0.85f, new Color(0.85f, 0.85f, 0.9f, 0.7f), ZhHeroOrd1625 + 1, 1.3f);
                }
            }
            if (_xtFightPayLeft1838 > 0f)
            {
                float d = Mathf.Min(_xtFightPayLeft1838, _xtFightPayRate1838 * dt); _xtFightPayLeft1838 -= d; XtFightBankV1838 = _xtFightPayLeft1838;
                hp = Mathf.Max(Mathf.Min(hp, 1f), hp - d); // payout floor: never below 1 HP
            }
            for (int i = _xtFis1838.Count - 1; i >= 0; i--)
            {
                var f = _xtFis1838[i]; f.t += dt; int k = XtK1838(2, 4); var s = ZkI1651(k); int W = Mathf.Max(1, T.xtSunderWaves1838); float hw = f.w * 0.5f;
                while (f.waves < W && f.t >= f.waves * T.xtSunderGap1838)
                {   // wave n reaches (n + 1) / W of the reach; one hit per wave per demon
                    float reach = f.len * (f.waves + 1) / W, dmg = ZkHit1651(k) * T.xtSunderDmg1838; f.hit.Clear();
                    Vector2 mid = f.a + f.dir * (reach * 0.5f); Query(mid, reach * 0.5f + hw, _xtq1838, true);
                    foreach (int ei in _xtq1838) { var e = _en[ei]; if (!XtOk1838(e) || !XtInStrip1838(e.pos, f.a, f.dir, reach, hw, e.radius) || !f.hit.Add(e.id)) continue; Hit(e, dmg, s, new Vector2(-f.dir.y, f.dir.x) * 0.2f); }
                    f.waves++; HellordAudio.Play("oxhead_stomp_strike", 1.1f + 0.05f * f.waves); if (XtHfx1838) XtShake1838(T.xtFxShWave1838);
                }
                float done = T.xtSunderGap1838 * (W - 1), ang = Mathf.Atan2(f.dir.y, f.dir.x), live = f.len * Mathf.Min(1f, f.waves / (float)W);
                if (f.t >= done)
                {
                    f.ground = f.t - done;
                    if (f.ground < f.groundLife)
                    {
                        if (XtHfx1838 && f.ground > f.groundLife - T.xtFxTremorS1838) XtShake1838(T.xtFxShTremor1838); // the last xtFxTremorS s of the hold tremble (HOOKS v5)
                        Vector2 mid = f.a + f.dir * (f.len * 0.5f); Query(mid, f.len * 0.5f + hw, _xtq1838, true);
                        foreach (int ei in _xtq1838) { var e = _en[ei]; if (!XtOk1838(e) || e.boss || !XtInStrip1838(e.pos, f.a, f.dir, f.len, hw, e.radius)) continue; e.slowT = Mathf.Max(e.slowT, 0.2f); e.slowAmt = Mathf.Max(e.slowAmt, T.xtSunderSlow1838); }
                    }
                    else if (!f.erupted)
                    {
                        f.erupted = true; float dmg = ZkHit1651(k) * T.xtSunderErupt1838; Vector2 mid = f.a + f.dir * (f.len * 0.5f); Query(mid, f.len * 0.5f + hw, _xtq1838, true);
                        foreach (int ei in _xtq1838) { var e = _en[ei]; if (!XtOk1838(e) || !XtInStrip1838(e.pos, f.a, f.dir, f.len, hw, e.radius)) continue; Hit(e, dmg, s, Vector2.up * 0.3f); }
                        HellordAudio.Play("curse_rune_arm", 0.5f); if (!XtHfx1838) ScreenShake.Add(2f, 0.15f); else XtShake1838(T.xtFxShErupt1838);
                    }
                }
                XtFxDraw1838("XTFX_Fissure", 3, f.a, f.a + f.dir * live, 0f, f.w, ang, f.waves / (float)W, f.erupted ? XO : XE, FbGround + YSort(f.a.y) + 30);
                float eT = f.erupted ? f.ground - f.groundLife : -1f; if (XtHfx1838) XtHFissureFrame1838(f, live, eT);
                if (f.erupted && f.ground > f.groundLife + (XtHfx1838 ? 0.95f : 0.3f)) _xtFis1838.RemoveAt(i);
            }
        }

        // ---------------------------------------------------------------- FX hook + PLACEHOLDERS (Hellord FX delivers the XTFX_* materials)
        // kinds (placeholder look): 0 expanding ring, 1 zone ring (steady), 2 disc, 3 strip p->q (width w), 4 arc (radius r, w = arc deg, ang), 5 spin ring, 6 telegraph ring + inner disc
        class XtFxO { public string mat; public int kind; public Vector2 p, q; public float r, w, t, life, ang; public Color c; public System.Func<XtFxO, Vector2> follow; }
        readonly List<XtFxO> _xtFx1838 = new List<XtFxO>();
        readonly Dictionary<string, Material> _xtMat1838 = new Dictionary<string, Material>();
        [System.NonSerialized] public int XtFxShader1838, XtFxPlaceholder1838; // probes: draws by route
        [System.NonSerialized] public readonly Dictionary<string, Vector2> XtFxLastRW1838 = new Dictionary<string, Vector2>(); // probe: mat -> (radius u, width u) last drawn
        Material XtFxMat1838(string n)
        {
            if (string.IsNullOrEmpty(n)) return null; if (_xtMat1838.TryGetValue(n, out var m)) return m;
            string dir = TZ != null && !string.IsNullOrEmpty(TZ.xtFxDir1838) ? TZ.xtFxDir1838 : "XingtianFX/Materials/";
            m = Resources.Load<Material>(dir + n); return _xtMat1838[n] = m;
        }
        bool XtFxLive1838(string mat) => TZ != null && TZ.xtFx1838 && XtFxMat1838(mat) != null;
        bool XtFxQuad1838(string mat, Vector2 pivot, Vector4 rc, int order, float fxTime, ZP[] ps)
        {
            if (!XtFxLive1838(mat)) return false; var m = XtFxMat1838(mat);
            ZhFxQuad1625(m, pivot, rc.x, rc.y, rc.z, rc.w, order, fxTime, 0.37f, ps); var g = XtFxMat1838(mat + "_Glow"); if (g != null) ZhFxQuad1625(g, pivot, rc.x, rc.y, rc.z, rc.w, order + 1, fxTime, 0.37f, ps);
            XtFxShader1838++; return true;
        }
        void XtFxAdd1838(string mat, int kind, Vector2 p, Vector2 q, float r, float w, float life, Color c, System.Func<XtFxO, Vector2> follow = null)
        { if (XtHfx1838) return; // t1838 HFX v3 delivered: HellordXingtianFx1838.cs draws; these are the fallback placeholders
 _xtFx1838.Add(new XtFxO { mat = mat, kind = kind, p = p, q = q, r = r, w = w, life = Mathf.Max(0.02f, life), c = c, follow = follow, ang = Mathf.Atan2(q.y - p.y, q.x - p.x) }); }
        void ClearXtFx1838() { _xtFx1838.Clear(); ClearXtH1838(); }
        void XtFxTick1838(float dt)
        {
            for (int i = _xtFx1838.Count - 1; i >= 0; i--)
            {
                var o = _xtFx1838[i]; o.t += dt; if (o.t >= o.life) { _xtFx1838.RemoveAt(i); continue; }
                if (o.follow != null) { Vector2 np = o.follow(o); o.q += np - o.p; o.p = np; }
                float k = o.t / o.life; int ord = o.kind == 1 || o.kind == 6 ? FbGround + YSort(o.p.y) + 30 : YSort(o.p.y) + 60;
                XtFxDraw1838(o.mat, o.kind, o.p, o.q, o.r, o.w, o.ang, k, o.c, ord, o.t, o.life);
            }
        }
        /// <summary>One frame of an effect: the shader quad when delivered, else the placeholder. r / w / q are the live hitbox numbers.</summary>
        void XtFxDraw1838(string mat, int kind, Vector2 p, Vector2 q, float r, float w, float ang, float k, Color c, int ord, float t = -1f, float life = 1f)
        {
            float fxT = t >= 0f ? t : runTime; XtFxLastRW1838[mat] = new Vector2(kind == 3 ? (q - p).magnitude : r, w);
            if (XtHfx1838) return; // t1838 HFX v3 delivered (HellordXingtianFx1838.cs)
            if (XtFxLive1838(mat))
            {
                float R = r * 16f, L = (q - p).magnitude * 16f, Wp = w * 16f, pad = 8f; Vector4 rc;
                if (kind == 3) { float e = Mathf.Max(L, Wp) + pad; rc = new Vector4(-e, -e, 2f * e, 2f * e); } else rc = new Vector4(-(R + pad), -(R + pad), 2f * (R + pad), 2f * (R + pad));
                XtFxQuad1838(mat, p, rc, ord, fxT, new[] { ZP.F("_Life", life), ZP.F("_Radius", R), ZP.F("_Width", kind == 4 ? w : Wp), ZP.F("_Len", L), ZP.F("_Angle", ang), ZP.F("_Charge", k), ZP.F("_Squash", XtSq1838) });
                return;
            }
            XtFxPlaceholder1838++; float a = Mathf.Clamp01(1f - k);
            switch (kind)
            {
                case 0: { float rr = r * Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(k * 3f)); ZRingO1618(p, rr, new Color(c.r, c.g, c.b, 0.9f * a), ord, XtSq1838); if (k < 0.3f) ZDiscO1618(p, rr, new Color(c.r, c.g, c.b, 0.25f * a), ord - 1, XtSq1838); break; }
                case 1: ZRingO1618(p, r, new Color(c.r, c.g, c.b, 0.85f), ord, XtSq1838); ZDiscO1618(p, r, new Color(c.r, c.g, c.b, 0.18f + 0.12f * Mathf.Clamp01(k)), ord - 1, XtSq1838); break;
                case 2: ZDiscO1618(p, Mathf.Max(0.06f, r), new Color(c.r, c.g, c.b, 0.9f), ord); ZRingO1618(p, Mathf.Max(0.1f, r + 0.08f), new Color(XD.r, XD.g, XD.b, 0.9f), ord - 1); break;
                case 3: { float ww = Mathf.Max(0.06f, w); ZSegO1618(p, q, ww, new Color(c.r, c.g, c.b, 0.55f * Mathf.Max(0.3f, a)), ord); ZSegO1618(p, q, Mathf.Min(ww, 0.12f), new Color(XW.r, XW.g, XW.b, 0.6f * a), ord + 1); break; }
                case 4:
                {   // shield arc: 7 short segments along the front arc of radius r
                    float half = w * 0.5f * Mathf.Deg2Rad; Vector2 prev = p + new Vector2(Mathf.Cos(ang - half), Mathf.Sin(ang - half)) * r;
                    for (int s = 1; s <= 7; s++) { float aa = ang - half + 2f * half * s / 7f; Vector2 nx = p + new Vector2(Mathf.Cos(aa), Mathf.Sin(aa)) * r; ZSegO1618(prev, nx, 0.12f, new Color(c.r, c.g, c.b, 0.45f + 0.5f * k), ord); prev = nx; }
                    break;
                }
                case 5: { ZRingO1618(p, r, new Color(c.r, c.g, c.b, 0.8f * a), ord, XtSq1838); float aa = runTime * 30f; ZSegO1618(p + Vector2.up * 0.6f, p + Vector2.up * 0.6f + new Vector2(Mathf.Cos(aa), Mathf.Sin(aa)) * r, 0.1f, new Color(XW.r, XW.g, XW.b, 0.8f * a), ord + 1); break; }
                case 6: ZRingO1618(p, r, new Color(c.r, c.g, c.b, 0.55f), ord, XtSq1838); ZDiscO1618(p, r * Mathf.Clamp01(k), new Color(c.r, c.g, c.b, 0.25f), ord - 1, XtSq1838); break;
            }
        }
    }
}
