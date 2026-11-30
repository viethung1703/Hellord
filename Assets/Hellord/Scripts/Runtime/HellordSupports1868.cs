using PixelFXPack;
using System.Collections.Generic;
using UnityEngine;

namespace Hellord
{
    // =====================================================================================================================
    // t1868 (VH t1868): the PoE 2 support batch (14). Every support matches by TAG (HData.Fits); none names a skill id.
    // Every number is a HellordTuning field (sup*1868 arrays, Lv1..Lv3). Stat supports read SkillInst.Stat, hook supports live here:
    //   Twin Idols / War Drum      -> HellordXingtianTotems1853 (shared limit, TotemRateMul on the totem's own interval)
    //   Second Chop                -> SecondChop1868 (called from Hit after the main hit lands; extra strikes never chain)
    //   Concentrated Wrath / Swift Affliction / Elemental Purity / Brutality -> DmgMul / AreaMul / DurMul mods (+ NoElemAil in Hit)
    //   Second Wind                -> SecondWind1868 (after the kit update: stored uses on the movement / special slot)
    //   Nova Volley                -> ProjExtra mod + NovaDir1868 (every projectile skill's fan becomes an even ring)
    //   Aftershock                 -> AftershockRoll1868 / AftershockLine1868 at the slam sites (Earth-Splitting Slam, Earthshaker Leap, Earthshaker Totem)
    //   Feeding Frenzy / Corpse Pyre -> NSupDmg614 (minion damage), MinionTaken1868 (damage minions take), CorpsePyre1868 (minion death / expiry)
    //   Heightened Curse           -> CurseMul1868(skill id of the curse) at each curse's magnitude
    //   Festering Wounds           -> AilMul in ApplyStatus (Burn / Bleed), HitOnlyMul in Hit after ailments are rolled
    // Icons: t1910 32 px sheets (HellordSupportIcons1910.cs; fallback = t1886 20x20 sheet SupNewSheet1886); Heightened Curse = cell 44 of the v44 sheet (32 px: its own voodoo doll). The code-made PH sheet (SupPhSheet1868) is only the fallback.
    // =====================================================================================================================
    public partial class HellordGame
    {
        // ---- probes (support playtest 1868)
        public static int AtSecondChop1868, AtAftershockRoll1868, AtAftershockHit1868, AtAftershockFire1868, AtWindStore1868, AtWindSpend1868, AtPyre1868, AtPyreHit1868, AtNoElemBlock1868, AtNovaRing1868;
        public static float AtWindHeal1868;

        // ================= Second Chop =================
        struct ChopLog1868 { public SkillInst s; public int eid; public float t; }
        readonly List<ChopLog1868> _chopLog1868 = new List<ChopLog1868>(64);
        readonly List<int> _chopQ1868 = new List<int>(64);
        bool _chopInside1868;
        bool ChopRecent1868(SkillInst s, int eid, float win)
        {
            for (int i = _chopLog1868.Count - 1; i >= 0; i--) { var c = _chopLog1868[i]; if (runTime - c.t > win) { _chopLog1868.RemoveAt(i); continue; } if (c.s == s && c.eid == eid) return true; }
            return false;
        }
        void ChopNote1868(SkillInst s, int eid) { if (_chopLog1868.Count > 256) _chopLog1868.RemoveRange(0, 128); _chopLog1868.Add(new ChopLog1868 { s = s, eid = eid, t = runTime }); }
        /// <summary>After a non-tick hit of skill s on e: strike up to StrikeExtra more demons within supChopRadiusU1868 of e at StrikeDmg x the incoming hit
        /// (the extra hits go through Hit, so every other support / status still applies). A demon this skill hit in the last supChopDedupeS1868 s is never picked.</summary>
        void SecondChop1868(Enemy e, float dmg0, SkillInst s)
        {
            if (s == null || _chopInside1868) return; int n = s.StatI(SStat1651.StrikeExtra);
            var T = HellordTuning.I; float win = Mathf.Max(0.01f, T.supChopDedupeS1868);
            ChopNote1868(s, e.id); if (n <= 0) return;
            float r = Mathf.Max(0.1f, T.supChopRadiusU1868), mul = s.Stat(SStat1651.StrikeDmg); if (mul <= 0f) mul = 0.7f;
            Query(e.pos, r + 1f, _chopQ1868); // t1874: back on the enemy grid (root cause of the t1868 hang fixed in NewGrid1874)
            _chopInside1868 = true;
            try
            {
                for (int k = 0; k < n; k++)
                {
                    Enemy best = null; float bd = float.MaxValue;
                    foreach (int ei in _chopQ1868) { var o = _en[ei]; if (o == null || o == e || !o.alive || o.dying || ChopRecent1868(s, o.id, win)) continue; float d = (o.pos - e.pos).magnitude; if (d > r + o.radius * 0.5f) continue; if (d < bd) { bd = d; best = o; } }
                    if (best == null) break;
                    ChopNote1868(s, best.id); AtSecondChop1868++;
                    HordeFX.CheapBurst(best.pos + Vector2.up * 0.4f, new Color(0.85f, 0.2f, 0.15f), 6);
                    Hit(best, dmg0 * mul, s, Vector2.zero);
                }
            }
            finally { _chopInside1868 = false; }
        }

        // ================= Aftershock =================
        class Aftershock1868 { public SkillInst s; public Vector2 c, a, dir; public float r, len, w, dmg, t; public bool line; }
        readonly List<Aftershock1868> _after1868 = new List<Aftershock1868>();
        readonly List<int> _afterQ1868 = new List<int>(64);
        bool AftershockWins1868(SkillInst s)
        {
            if (s == null) return false; float ch = s.Stat(SStat1651.AftershockChance); if (ch <= 0f) return false;
            AtAftershockRoll1868++; return ForceAftershock1868 || Random.value < ch;
        }
        public static bool ForceAftershock1868; // playtest: every roll wins
        /// <summary>A round slam of s at c (radius r, hit damage dmg): with Aftershock it may repeat supShockDelayS1868 s later on the same spot.</summary>
        void AftershockRoll1868(SkillInst s, Vector2 c, float r, float dmg)
        {
            if (!AftershockWins1868(s)) return; var T = HellordTuning.I;
            _after1868.Add(new Aftershock1868 { s = s, c = c, r = r, dmg = dmg * Mathf.Max(0f, s.Stat(SStat1651.AftershockDmg)), t = Mathf.Max(0.01f, T.supShockDelayS1868) });
        }
        /// <summary>A line slam (Earth-Splitting Slam fissure): from a along dir, length len, width w.</summary>
        void AftershockLine1868(SkillInst s, Vector2 a, Vector2 dir, float len, float w, float dmg)
        {
            if (!AftershockWins1868(s)) return; var T = HellordTuning.I;
            _after1868.Add(new Aftershock1868 { s = s, a = a, dir = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.right, len = len, w = w, line = true, dmg = dmg * Mathf.Max(0f, s.Stat(SStat1651.AftershockDmg)), t = Mathf.Max(0.01f, T.supShockDelayS1868) });
        }
        void UpdateAftershocks1868(float dt)
        {
            for (int i = _after1868.Count - 1; i >= 0; i--)
            {
                var a = _after1868[i]; a.t -= dt; if (a.t > 0f) continue; _after1868.RemoveAt(i); AtAftershockFire1868++;
                if (a.line)
                {
                    float hw = a.w * 0.5f; Vector2 mid = a.a + a.dir * (a.len * 0.5f), nrm = new Vector2(-a.dir.y, a.dir.x); _afterQ1868.Clear(); Query(mid, a.len * 0.5f + hw + 1f, _afterQ1868);
                    foreach (int ei in _afterQ1868) { var e = _en[ei]; if (e == null || !e.alive || e.dying) continue; Vector2 v = e.pos - a.a; float al = Vector2.Dot(v, a.dir), pp = Vector2.Dot(v, nrm); if (al < -0.3f || al > a.len + e.radius * 0.5f || Mathf.Abs(pp) > hw + e.radius * 0.5f) continue; Hit(e, a.dmg, a.s, Vector2.zero); AtAftershockHit1868++; }
                    int n = Mathf.Clamp(Mathf.RoundToInt(a.len / 1.2f), 2, 8); for (int q = 0; q <= n; q++) HordeFX.CheapBurst(a.a + a.dir * (a.len * q / n), new Color(0.72f, 0.55f, 0.35f), 5);
                }
                else
                {
                    _afterQ1868.Clear(); Query(a.c, a.r + 1.5f, _afterQ1868, true);
                    foreach (int ei in _afterQ1868) { var e = _en[ei]; if (e == null || !e.alive || e.dying || !InGroundOval(a.c, e.pos, a.r, e.radius)) continue; Hit(e, a.dmg, a.s, Vector2.zero); AtAftershockHit1868++; }
                    int n = 8; for (int q = 0; q < n; q++) { float ang = q * Mathf.PI * 2f / n; HordeFX.CheapBurst(a.c + new Vector2(Mathf.Cos(ang) * a.r * 0.8f, Mathf.Sin(ang) * a.r * 0.5f), new Color(0.72f, 0.55f, 0.35f), 4); }
                }
                ScreenShake.Add(1.5f, 0.1f); HellordAudio.Play("oxhead_stomp_strike", 1.25f);
            }
        }
        void ClearSupports1868() { _after1868.Clear(); _chopLog1868.Clear(); } // per room; Second Wind uses carry over like the kit cooldowns (new run = new kit instance = refilled)

        // ================= Second Wind =================
        // t1874: enemy-grid guard. Query() stops and logs once instead of spinning when its cell window or a bucket chain is impossible.
        public static int AtGridDiag1874; public static string GridDiagMsg1874;
        /// <summary>t1874: a grid array that starts EMPTY (-1). Used for the bucket heads and the per-enemy next links.</summary>
        public static int[] NewGrid1874(int n) { var a = new int[n]; for (int i = 0; i < n; i++) a[i] = -1; return a; }
        void GridDiag1874(string kind, Vector2 p, float r, int x0, int x1, int y0, int y1, int at)
        {
            AtGridDiag1874++; if (AtGridDiag1874 > 3) return;
            GridDiagMsg1874 = "[t1874] grid " + kind + " p=" + p.x + "," + p.y + " r=" + r + " x " + x0 + ".." + x1 + " y " + y0 + ".." + y1 + " at " + at + (at >= 0 && at < _next.Length ? " next " + _next[at] : "");
            Debug.LogWarning(GridDiagMsg1874);
        }
        struct Wind1868 { public SkillInst s; public int charges; public float rechargeT, fullCd, lastCd; public bool init; }
        readonly Wind1868[] _wind1868 = new Wind1868[2];
        public int WindCharges1868(int slot) => slot >= 0 && slot < 2 && _wind1868[slot].init ? _wind1868[slot].charges : -1;
        public float WindRecharge1868(int slot) => slot >= 0 && slot < 2 ? _wind1868[slot].rechargeT : 0f;
        public int WindMax1868(int slot) { var s = slot >= 0 && slot < 2 && _wind1868[slot].init ? _wind1868[slot].s : null; return s != null ? s.StatI(SStat1651.Charges) : 0; }
        /// <summary>0..1 progress of the use being refilled (0 = just spent, 1 = full); 0 when nothing is refilling.</summary>
        public float WindFrac1868(int slot) { if (WindCharges1868(slot) < 0 || WindCharges1868(slot) >= WindMax1868(slot)) return 0f; var w = _wind1868[slot]; return w.fullCd > 0.05f ? Mathf.Clamp01(1f - w.rechargeT / w.fullCd) : 0f; }
        // t1874: kit-slot HUD probe (last frame drawn): slot, filled pips, total pips, left x of the pip row relative to the icon, refill bar px
        public static int AtWindHudSlot1874 = -1, AtWindHudFill1874, AtWindHudMax1874, AtWindHudX1874, AtWindHudBar1874, AtWindHudDraws1874;
        /// <summary>t1874 Second Wind counter on a kit slot (ix, iy = the 24 px icon box). One pip per stored use, centred on the icon's bottom rows:
        /// 4 x 4 cells (black outline, 2 x 2 ink), 2 px apart, row width 6n - 2 (always even) so it centres exactly in 24 px. Stored = gold, spent = slate.
        /// While a use is refilling, a 22x4 outlined bar centred under the icon frame fills left to right (t1886).</summary>
        public const int WindBarW1886 = 20; public static int AtWindBarX1886 = -99; // t1886 refill bar: inner width, left x of the outline relative to the icon (probe)
        void KbWind1874(int slot, float ix, float iy)
        {
            int n = WindCharges1868(slot), max = WindMax1868(slot); if (n < 0 || max <= 1) return;
            int w = 6 * max - 2; float x0 = ix + (24 - w) / 2, y0 = iy + 19;
            for (int p = 0; p < max; p++)
            {
                float px = x0 + p * 6; Fill716(px, y0, 4, 4, Color.black);
                Fill716(px + 1, y0 + 1, 2, 2, p < n ? C716(0xfee761) : C716(0x5a6988));
            }
            int bar = 0;
            if (n < max)
            {
                // t1886: a clear bar centred under the icon frame: 22x4 with a 1 px black outline, 20x2 slate track, gold fill (bright top row, amber bottom row)
                bar = Mathf.Clamp(Mathf.FloorToInt(WindBarW1886 * WindFrac1868(slot)), 0, WindBarW1886);
                float bx = ix + (24 - (WindBarW1886 + 2)) / 2, by = iy + 25;
                Fill716(bx, by, WindBarW1886 + 2, 4, Color.black); Fill716(bx + 1, by + 1, WindBarW1886, 2, C716(0x3a4466));
                if (bar > 0) { Fill716(bx + 1, by + 1, bar, 1, C716(0xfee761)); Fill716(bx + 1, by + 2, bar, 1, C716(0xfeae34)); }
                if (Event.current.type == EventType.Repaint) AtWindBarX1886 = Mathf.RoundToInt(bx - ix);
            }
            GUI.color = Color.white;
            if (Event.current.type == EventType.Repaint) { AtWindHudSlot1874 = slot; AtWindHudFill1874 = n; AtWindHudMax1874 = max; AtWindHudX1874 = Mathf.RoundToInt(x0 - ix); AtWindHudBar1874 = bar; AtWindHudDraws1874++; }
        }
        /// <summary>Runs once a frame after the kit updates. Movement (slot 0) and special (slot 1) kit skills with Second Wind store Charges uses:
        /// a use that leaves a stored one resets the slot cooldown to a short gap; one recharge timer (the full, longer cooldown) refills a use at a time.
        /// Lv3: a use that starts a cooldown heals ChargeHeal x max life per second of that cooldown.</summary>
        void SecondWind1868(float dt)
        {
            var T = HellordTuning.I;
            for (int slot = 0; slot < 2; slot++)
            {
                var w = _wind1868[slot]; var s = KitOn1666 ? ZkSlotInst1651(slot) : null; int max = s != null ? s.StatI(SStat1651.Charges) : 0;
                if (s == null || max <= 1) { if (w.init) _wind1868[slot] = new Wind1868(); continue; }
                float cd = slot == 0 ? ZhMoveCd : ZhSpecCd;
                if (!w.init || w.s != s)
                {
                    w = new Wind1868 { s = s, charges = max, init = true, lastCd = cd }; AtWindStore1868++;
                    float gap1941 = Mathf.Max(0.05f, T.supWindGapS1868);
                    if (cd > gap1941) { w.charges = max - 1; w.rechargeT = cd; w.fullCd = cd; cd = gap1941; w.lastCd = cd; } // t1941u: socketed while the slot is cooling down = the stored use is ready now; the running cooldown becomes the recharge of the spent one (was: locked until the old cooldown ended)
                }
                if (w.charges > max) w.charges = max;
                if (cd > w.lastCd + 0.05f)
                {   // a use just started a fresh cooldown
                    w.fullCd = cd; w.charges = Mathf.Max(0, w.charges - 1); AtWindSpend1868++;
                    float heal = s.Stat(SStat1651.ChargeHeal); if (heal > 0f) { float h = maxHp * heal * cd; hp = Mathf.Min(maxHp, hp + h); AtWindHeal1868 += h; }
                    if (w.rechargeT <= 0f) w.rechargeT = cd;
                    cd = w.charges > 0 ? Mathf.Min(cd, Mathf.Max(0.05f, T.supWindGapS1868)) : w.rechargeT;
                }
                if (w.charges < max)
                {
                    w.rechargeT -= dt;
                    if (w.rechargeT <= 0f) { w.charges++; w.rechargeT = w.charges < max ? Mathf.Max(0.1f, w.fullCd) : 0f; if (w.charges == 1) cd = Mathf.Min(cd, 0f); }
                    else if (w.charges == 0) cd = Mathf.Max(cd, w.rechargeT);
                }
                if (slot == 0) ZhMoveCd = cd; else ZhSpecCd = cd;
                w.lastCd = cd; _wind1868[slot] = w;
            }
        }

        // ================= Nova Volley =================
        /// <summary>Heading of projectile i of n. With Nova Volley (NovaRing) the n projectiles are spread evenly over 360 deg starting at the aim;
        /// otherwise the skill's own fan heading is kept.</summary>
        Vector2 NovaDir1868(SkillInst s, Vector2 aim, int i, int n, Vector2 fanned)
        {
            if (s == null || n <= 1 || s.Stat(SStat1651.NovaRing) <= 0f) return fanned;
            if (i == 0) AtNovaRing1868++; if (NovaLogOn1874) NovaLog1874.Add(new Vector3((int)s.def.id, i, n));
            return (Vector2)(Quaternion.Euler(0, 0, 360f * i / n) * aim);
        }
        bool Nova1868(SkillInst s) => s != null && s.Stat(SStat1651.NovaRing) > 0f;
        /// <summary>Same as NovaDir1868 for skills that build headings from a degree offset around the aim.</summary>
        float NovaDeg1868(SkillInst s, int i, int n, float fanDeg) { if (n <= 1 || !Nova1868(s)) return fanDeg; if (i == 0) AtNovaRing1868++; if (NovaLogOn1874) NovaLog1874.Add(new Vector3((int)s.def.id, i, n)); return 360f * i / n; }
        /// <summary>t1874 test probe: (skill id, index, count) of every Nova Volley heading built while NovaLogOn1874 is set.</summary>
        public static bool NovaLogOn1874; public static readonly List<Vector3> NovaLog1874 = new List<Vector3>();

        // ================= Feeding Frenzy / Corpse Pyre =================
        /// <summary>Damage multiplier for minions of kind (Feeding Frenzy drawback on the summon skill).</summary>
        float MinionTaken1868(int kind) { var r = NSkill561(kind); return r != null ? Mathf.Max(0f, r.Stat(SStat1651.MinionTakenMul)) : 1f; }
        readonly List<int> _pyreQ1868 = new List<int>(64);
        /// <summary>A minion died or expired: with Corpse Pyre on its summon skill it explodes (PyreFrac x its max life as Fire in PyreR, Burn applies).</summary>
        void CorpsePyre1868(Vector2 p, int kind, float maxHpM)
        {
            var s = NSkill561(kind); if (s == null) return; float frac = s.Stat(SStat1651.PyreFrac); if (frac <= 0f) return;
            float r = Mathf.Max(0.2f, s.Stat(SStat1651.PyreR)), dmg = Mathf.Max(1f, maxHpM * frac); AtPyre1868++;
            _pyreQ1868.Clear(); Query(p, r + 1f, _pyreQ1868);
            foreach (int ei in _pyreQ1868)
            {
                var e = _en[ei]; if (e == null || !e.alive || e.dying || (e.pos - p).magnitude > r + e.radius * 0.5f) continue;
                Vector2 v = e.pos - p; ApplyStatus(e, Status.Burn, dmg, 1f, s); Damage(e, dmg, false, false); AtPyreHit1868++;
                if (!e.elite) e.push += (v.sqrMagnitude > 1e-4f ? v.normalized : Vector2.up) * 2f;
            }
            HordeFX.CheapBurst(p + Vector2.up * 0.3f, new Color(1f, 0.55f, 0.15f), 14); ProjectileFX.Impact(p, ProjElement.Fire, Vector2.zero); HellordAudio.Play("fireball_cast", 0.7f);
        }

        // ================= Heightened Curse =================
        /// <summary>Curse magnitude multiplier for the curse skill id (Heightened Curse on that skill's run instance: a basic or the picked kit special).</summary>
        public float CurseMul1868(SkillId id)
        {
            foreach (var s in skills) if (s.def.id == id) return Mathf.Max(0f, s.Stat(SStat1651.CurseMul));
            for (int sl = 0; sl < 3; sl++) { var k = KitOn1666 ? ZkSlotInst1651(sl) : null; if (k != null && k.def.id == id) return Mathf.Max(0f, k.Stat(SStat1651.CurseMul)); }
            return 1f;
        }
        /// <summary>A curse bonus of the form 1 + b: the bonus part scales with Heightened Curse.</summary>
        float CurseK1868(SkillId id, float k) => 1f + (k - 1f) * CurseMul1868(id);

        // ================= placeholder support icons =================
        // SupIx returns 1000 + j for the t1868 supports (no art yet). Blit sites call BlitSup1910 / SupCell1910 (t1910: cell = sheet width / 10, 32 or 20 px).
        public const int SupPhBase1868 = 1000;
        Texture2D _tSupPh1868;
        static readonly string[] SupPhAbbr1868 = { "TI", "WD", "SC", "CW", "SA", "SW", "EP", "BR", "NV", "AS", "FF", "CP", "HC", "FW" };
        static readonly Color32[] SupPhCol1868 = { new Color32(170, 120, 60, 255), new Color32(170, 120, 60, 255), new Color32(190, 60, 50, 255), new Color32(200, 140, 40, 255), new Color32(120, 170, 80, 255), new Color32(80, 160, 200, 255), new Color32(110, 170, 230, 255), new Color32(200, 70, 60, 255), new Color32(200, 140, 40, 255), new Color32(170, 120, 60, 255), new Color32(130, 200, 110, 255), new Color32(240, 120, 40, 255), new Color32(170, 100, 220, 255), new Color32(210, 50, 60, 255) };
        // 3x5 letters (rows top->bottom, 3 bits, MSB = left)
        static int[] PhGlyph1868(char c)
        {
            switch (c)
            {
                case 'A': return new[] { 2, 5, 7, 5, 5 }; case 'B': return new[] { 6, 5, 6, 5, 6 }; case 'C': return new[] { 3, 4, 4, 4, 3 }; case 'D': return new[] { 6, 5, 5, 5, 6 };
                case 'E': return new[] { 7, 4, 6, 4, 7 }; case 'F': return new[] { 7, 4, 6, 4, 4 }; case 'H': return new[] { 5, 5, 7, 5, 5 }; case 'I': return new[] { 7, 2, 2, 2, 7 };
                case 'N': return new[] { 5, 7, 7, 7, 5 }; case 'P': return new[] { 6, 5, 6, 4, 4 }; case 'R': return new[] { 6, 5, 6, 5, 5 }; case 'S': return new[] { 3, 4, 2, 1, 6 };
                case 'T': return new[] { 7, 2, 2, 2, 2 }; case 'V': return new[] { 5, 5, 5, 5, 2 }; case 'W': return new[] { 5, 5, 7, 7, 5 };
            }
            return new[] { 7, 5, 5, 5, 7 };
        }
        public static int SupPhIndex1868(SupportId id) => (int)id - (int)SupportId.TwinIdols;
        Texture2D SupPhSheet1868()
        {
            if (_tSupPh1868 != null) return _tSupPh1868;
            int n = SupPhAbbr1868.Length, rows = (n + 9) / 10, W = 200, H = rows * 20;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "sup_placeholder_1868" };
            var px = new Color32[W * H]; for (int i = 0; i < px.Length; i++) px[i] = new Color32(0, 0, 0, 0);
            void P(int x, int y, Color32 c) { if (x >= 0 && x < W && y >= 0 && y < H) px[(H - 1 - y) * W + x] = c; } // y down
            for (int j = 0; j < n; j++)
            {
                int ox = (j % 10) * 20, oy = (j / 10) * 20; var col = SupPhCol1868[j % SupPhCol1868.Length];
                var plate = new Color32(24, 18, 22, 255); var rim = new Color32((byte)(col.r / 2), (byte)(col.g / 2), (byte)(col.b / 2), 255);
                for (int y = 1; y < 19; y++) for (int x = 1; x < 19; x++) P(ox + x, oy + y, (x == 1 || y == 1 || x == 18 || y == 18) ? rim : plate);
                // magenta PH corner (top-right) = placeholder mark
                var mag = new Color32(255, 0, 200, 255); for (int y = 1; y < 5; y++) for (int x = 18 - (4 - y); x < 19; x++) P(ox + x, oy + y, mag);
                // 2 letters, 3x5 at 2x = 6x10 each, gap 2 -> 14 wide, at x 3..16, y 2..11
                string ab = SupPhAbbr1868[j];
                for (int L = 0; L < 2 && L < ab.Length; L++) { var g = PhGlyph1868(ab[L]); for (int r = 0; r < 5; r++) for (int b = 0; b < 3; b++) if ((g[r] >> (2 - b) & 1) != 0) for (int dy = 0; dy < 2; dy++) for (int dx = 0; dx < 2; dx++) P(ox + 3 + L * 8 + b * 2 + dx, oy + 3 + r * 2 + dy, col); }
                // "PH" small (1x) bottom-left in magenta
                for (int L = 0; L < 2; L++) { var g = PhGlyph1868(L == 0 ? 'P' : 'H'); for (int r = 0; r < 5; r++) for (int b = 0; b < 3; b++) if ((g[r] >> (2 - b) & 1) != 0) P(ox + 3 + L * 4 + b, oy + 13 + r, mag); }
            }
            t.SetPixels32(px); t.Apply(false, false); _tSupPh1868 = t; return t;
        }
        // ================= t1886: final art for 13 of the 14 (VH ok t1886u / t1887u) =================
        // Hellord Art's 20 px icons, one sheet in the support-sheet cell format (10 per row): Resources/HellordArt/ui_t1886_supports_new13_20.png
        // (sources + order file: Assets/Hellord/Art/Supports_t1886). Heightened Curse keeps its existing step13 eye (cell 44 of the v44 support sheet).
        // If the sheet is missing, the code-made PH sheet is used as before.
        public const int SupNewBase1886 = 2000, SupHcCell1886 = 44;
        public static readonly SupportId[] SupNewOrder1886 = { SupportId.TwinIdols, SupportId.WarDrum, SupportId.SecondChop, SupportId.ConcentratedWrath, SupportId.SwiftAffliction, SupportId.SecondWind,
            SupportId.ElementalPurity, SupportId.Brutality, SupportId.NovaVolley, SupportId.Aftershock, SupportId.FeedingFrenzy, SupportId.CorpsePyre, SupportId.FesteringWounds };
        Texture2D _tSupNew1886; bool _supNewTried1886;
        Texture2D SupNewSheet1886() { if (!_supNewTried1886) { _supNewTried1886 = true; _tSupNew1886 = UiTex("t1886_supports_new13_20"); } return _tSupNew1886; }
        /// <summary>Icon index for a t1868 support: 2000 + cell on the t1886 sheet, 44 (v44 sheet) for Heightened Curse, else 1000 + the PH cell.</summary>
        int SupIx1886(SupportId id)
        {
            if (id == SupportId.HeightenedCurse) return _icons44 && _tSup20 != null ? SupHcCell1886 : SupPhBase1868 + SupPhIndex1868(id);
            int j = System.Array.IndexOf(SupNewOrder1886, id);
            return j >= 0 && SupNewTex1910 != null ? SupNewBase1886 + j : SupPhBase1868 + SupPhIndex1868(id); // t1910: the 32 px sheet when live
        }
        /// <summary>The sheet to blit support cell si from (si >= 2000 = the t1886 art sheet, si >= 1000 = the placeholder sheet). Cell = si % 1000.</summary>
        Texture2D SupTex1868(int si) => si >= SupNewBase1886 ? SupNewTex1910 : si >= SupPhBase1868 ? SupPhSheet1868() : SupV44Tex1910; // t1910: 32 px sheets when live (HellordSupportIcons1910.cs); cell size = sheet width / 10
    }
}
