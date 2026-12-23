using System;
using System.Collections.Generic;
using PixelFXPack;
using UnityEngine;

// t2239c (VH Dec 16, approved Docs: /workspace/hm-previews/t2239_bosses/bullet_hell_research.md): the boss fight as a STRICT SCRIPT.
//   * One skill at a time: rest -> tell -> attack -> recover (-> stagger after a skill marked "!"). Fixed order per boss and phase
//     (HellordTuning bp2239Script<Boss>P1 / P2). Melee moves (charge, slam, breath, spear combo ...) are steps of the same script, so
//     bullets, charges and stomps never overlap. Phase 2 (bp2239Phase2At) switches to the P2 script at the next rest: + one skill and
//     one wall-shooter combo ("+n" = the N shooters fire slow single shots during that step). No on-screen skill names (VH):
//     every skill is told by its pose, its floor sign and its sound.
//   * Wall shooters: 4 per kit boss arena (2 N, 1 W, 1 E), themed object per floor, MoneyMaker art (BossWsArt2239 below).
//     Closed until the boss calls them (pattern kind 6 or a "+n" step): charge (lane sign on the floor) -> fixed volley straight out
//     of the wall -> close. Destructible (Gungeon style): HP, the normal enemy hit flash (they are stationary Enemy slots like nests),
//     broken = broken frame stays for the fight; the boss keeps fighting and skips broken ones.
//   * Floor signs: MoneyMaker sign_*.png drawn on the ground under units (fan / ring_gap / lane / spiral / landing / aimline),
//     faded in over the tell (peak bp2239SignAlpha). Missing art -> the existing PixelBossWarn decal (PWarn984).
// Art (MoneyMaker, hand-pixelled, delivered to /workspace/Hellord/Art/boss_wallshooters_dec16/, copied by
// tools/sync_bosswallshooters_2239.py into Assets/Hellord/Resources/HellordArt/BossWallShooters2239/). File names the loader expects:
//   wallshooter_<theme>_N.png / _E.png / _W.png   one shooter per wall, 4 frames side by side left -> right: closed, charging, firing, broken
//        (N 4 x 32x32 pivot centre; W 4 x 28x30 pivot = wall bracket (0, 0.5); E 4 x 28x30 pivot = wall bracket (1, 0.5); E = on the E wall
//        facing west, W = on the W wall facing east; a missing E or W uses the other one mirrored). <theme> = oxpit | frozen | burning | mortar.
//        Muzzles (fire frame, px from the frame's top-left, MM README): N (16, y) y = oxpit 23 / frozen 20 / burning 18 / mortar 16;
//        W (25, y) y = 21 / 19 / 18 / 15; E (3, y) same y.
//   warn_cone.png       4x4 grid, 16 pre-drawn directions: frame k (row-major) points 22.5*k deg counter-clockwise from east; apex = frame centre
//   warn_ring_gap.png   4x4 grid, 16 directions: frame k has its gap at 22.5*k deg; centred
//   warn_spiral3.png / warn_spiral4.png   3 / 4 arms, centred (spirals with a multiple of 4 arms use spiral4)
//   warn_lane.png                         tiles along +x (east), origin at the left middle; laid down the bullet path, length in 16 px steps
//   warn_aim.png                          2 rows of 64x8: top = tracking (dashed), bottom = locked (solid), swapped 0.3 s before firing
//   warn_landing.png                      centred on the landing spot
// Signs draw at their native pixel size (no scaling), pre-rotated frames instead of rotating pixel art (only lane / aim rotate, by 90s on walls).
namespace Hellord
{
    /// <summary>t2255 wall-shooter bullet + muzzle flash art, cut straight from the existing ETF_bullets atlas / TF_FlakPop strip (fx_enemy_tells). Loaded directly so it does not depend on the ETF material system.</summary>
    public static class BossWsShotArt2239
    {
        public static Func<string, Texture2D> LoadTex = n => Resources.Load<Texture2D>("HellordArt/fx_enemy_tells/" + n);
        static Sprite _bullet; static Sprite[] _flash; static bool _tried;
        static void Init()
        {
            if (_tried) return; _tried = true;
            string key = HellordTuning.I != null && !string.IsNullOrEmpty(HellordTuning.I.bp2239ShooterBullet) ? HellordTuning.I.bp2239ShooterBullet : "brute_arc";
            int seq = key == "ember_pearl" ? 48 : key == "frost_ring" ? 64 : key == "ghoul_bile" ? 144 : 32; // ETF_bullets cells, 24x24, 16 cols
            var t = LoadTex("ETF_bullets");
            if (t != null) { t.filterMode = FilterMode.Point; int cx = (seq % 16) * 24, cyTop = (seq / 16) * 24; _bullet = Sprite.Create(t, new Rect(cx, t.height - cyTop - 24, 24, 24), new Vector2(0.5f, 0.5f), HArt.PPU, 0, SpriteMeshType.FullRect); _bullet.name = "ws2239_bullet_" + key; }
            var f = LoadTex("TF_FlakPop");
            if (f != null) { f.filterMode = FilterMode.Point; int n = Mathf.Max(1, f.width / 32); _flash = new Sprite[n]; for (int i = 0; i < n; i++) { _flash[i] = Sprite.Create(f, new Rect(i * 32, 0, 32, f.height), new Vector2(0.5f, 0.5f), HArt.PPU, 0, SpriteMeshType.FullRect); _flash[i].name = "ws2239_flash_" + i; } }
        }
        public static Sprite Bullet() { Init(); return _bullet; }
        /// <summary>t2264 current kit theme (oxpit / frozen / burning / mortar) for the per-theme wall-shooter bullet strip.</summary>
        public static string Theme() { var K = OxPitKit2155.Current; string t = K != null ? (K.prefix ?? "").Split('_')[0] : ""; return System.Array.IndexOf(BossWsArt2239.Themes, t) >= 0 ? t : "oxpit"; }
        public static Sprite[] Flash() { Init(); return _flash; }
    }

    public static class BossWsArt2239
    {
        public const string Dir = "HellordArt/BossWallShooters2239/";
        public static readonly string[] Themes = { "oxpit", "frozen", "burning", "mortar" };
        public static readonly string[] Walls = { "N", "W", "E" }; // index = bp2239ShooterWall (0 N, 1 W, 2 E)
        public static readonly string[] Frames = { "closed", "charging", "firing", "broken" };
        static readonly Dictionary<string, Sprite[]> _c = new Dictionary<string, Sprite[]>();
        public static Func<string, Texture2D> Load = n => Resources.Load<Texture2D>(Dir + n);
        static Sprite Mk(Texture2D t, Rect r, Vector2 piv, string n) { t.filterMode = FilterMode.Point; t.wrapMode = TextureWrapMode.Clamp; var s = Sprite.Create(t, r, piv, HArt.PPU, 0, SpriteMeshType.FullRect); s.name = n; return s; }
        static Sprite[] Strip(string key, int n, Vector2 piv)
        {
            if (_c.TryGetValue(key, out var c)) return c;
            var t = Load(key); Sprite[] f = null;
            if (t != null && t.width >= n) { int w = t.width / n; f = new Sprite[n]; for (int i = 0; i < n; i++) f[i] = Mk(t, new Rect(i * w, 0, w, t.height), piv, key + "_" + i); }
            _c[key] = f; return f;
        }
        static Sprite[] Grid(string key, int n, Vector2 piv)
        {
            if (_c.TryGetValue(key, out var c)) return c;
            var t = Load(key); Sprite[] f = null;
            if (t != null && t.width >= n && t.height >= n) { int w = t.width / n, h = t.height / n; f = new Sprite[n * n]; for (int k = 0; k < n * n; k++) f[k] = Mk(t, new Rect((k % n) * w, t.height - (k / n + 1) * h, w, h), piv, key + "_" + k); }
            _c[key] = f; return f;
        }
        /// <summary>4 frames (closed, charging, firing, broken) for theme + wall (0 N, 1 W, 2 E); flip = draw mirrored (E/W stand-in for each other). Null = no art yet.</summary>
        public static Sprite[] Shooter(string theme, int wall, out bool flip)
        {
            flip = false; wall = Mathf.Clamp(wall, 0, 2);
            Vector2 piv = wall == 0 ? new Vector2(0.5f, 0.5f) : wall == 1 ? new Vector2(0f, 0.5f) : new Vector2(1f, 0.5f);
            var f = Strip("wallshooter_" + theme + "_" + Walls[wall], 4, piv);
            if (f == null && wall > 0) { f = Strip("wallshooter_" + theme + "_" + Walls[wall == 1 ? 2 : 1], 4, new Vector2(1f - piv.x, 0.5f)); flip = f != null; }
            if (f == null) Debug.Log("[t2239c] wall shooter art missing: Resources/" + Dir + "wallshooter_" + theme + "_" + Walls[Mathf.Clamp(wall, 0, 2)] + ".png (4 frames: closed, charging, firing, broken)");
            return f;
        }
        /// <summary>Directional 16-frame sign (cone / ring_gap): the frame nearest deg (CCW from east).</summary>
        public static Sprite Dir16(string key, float deg) { var g = Grid(key, 4, new Vector2(0.5f, 0.5f)); if (g == null) return null; int k = Mathf.RoundToInt(Mathf.Repeat(deg, 360f) / 22.5f) % 16; return g[k]; }
        /// <summary>Mouth y in the fire frame, px from the frame top (MM README): N then side.</summary>
        public static int MouthY(string theme, int wall) { int i = Array.IndexOf(Themes, theme); if (i < 0) i = 0; return wall == 0 ? new[] { 23, 20, 18, 16 }[i] : new[] { 21, 19, 18, 15 }[i]; }
        /// <summary>warn_aim rows: 0 = tracking (top row), 1 = locked (bottom row).</summary>
        public static Sprite Aim(int row)
        {
            string key = "warn_aim_rows"; if (!_c.TryGetValue(key, out var c))
            { var t = Load("warn_aim"); c = null; if (t != null) { int h = t.height / 2; c = new[] { Mk(t, new Rect(0, h, t.width, h), new Vector2(0f, 0.5f), "warn_aim_track"), Mk(t, new Rect(0, 0, t.width, h), new Vector2(0f, 0.5f), "warn_aim_locked") }; } _c[key] = c; }
            return c != null ? c[Mathf.Clamp(row, 0, 1)] : null;
        }
        /// <summary>t2264 per-theme wall-shooter bullet: ws_bullet_&lt;theme&gt;.png, 4 frames x 16x16 side by side, native 1x. Null = not delivered yet (caller uses the shared t2255 bullet).</summary>
        public static Sprite[] BulletStrip(string theme) { var f = Strip("ws_bullet_" + theme, 4, new Vector2(0.5f, 0.5f)); return f; }
        /// <summary>HM-38 v3 Horse-Face custom strips (MoneyMaker, Dec 21): horse_bullet_orb.png / horse_bullet_lance.png, 4 frames x 16x16, centre pivot, native 1x. Null = missing.</summary>
        public static Sprite[] HorseBulletStrip2294(string key) { return Strip(key, 4, new Vector2(0.5f, 0.5f)); }
        public static Sprite Single(string key, bool leftOrigin) { var s = Strip(key, 1, leftOrigin ? new Vector2(0f, 0.5f) : new Vector2(0.5f, 0.5f)); return s != null ? s[0] : null; }
        public static void ClearCache() { _c.Clear(); }
    }

    public partial class HellordGame
    {
        // ================= script runner =================
        struct Step2239 { public char t, m; public int p; public bool stag, combo; public string tok; }
        readonly Dictionary<string, Step2239[]> _scr2239 = new Dictionary<string, Step2239[]>();
        int _st2239; float _stT2239; int _stepI2239; Step2239 _step2239; bool _p2Pend2239, _comboOn2239; float _comboT2239; int _comboI2239;
        public int sc2239Steps, sc2239Rests, sc2239Staggers, sc2239Melee, sc2239Pats, sc2239WallSkills, sc2239Combos; public float sc2239RestTime, sc2239TellTime; public string sc2239Last = "";
        const int StRest2239 = 0, StTell2239 = 1, StFire2239 = 2, StMelee2239 = 3, StRecover2239 = 4, StStagger2239 = 5, StWall2239 = 6;
        bool Script2239 => On2239 && T2239.bossScript2239;
        /// <summary>True while the script rests (nothing fires; phase changes and bloodrage wait for this).</summary>
        public bool ScriptRest2239 => Script2239 && _st2239 == StRest2239;
        public int ScriptState2239 => _st2239;

        Step2239[] Parse2239(string s)
        {
            s = s ?? ""; if (_scr2239.TryGetValue(s, out var c)) return c;
            var l = new List<Step2239>();
            foreach (var raw in s.Split(new[] { ' ', ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var tok = raw.Trim(); if (tok.Length < 2) continue;
                var st = new Step2239 { t = char.ToLowerInvariant(tok[0]), tok = tok, stag = tok.Contains("!"), combo = tok.Contains("+n") };
                if (st.t == 'm') st.m = char.ToUpperInvariant(tok[1]);
                else if (st.t == 'p') { int n = 0, i = 1; while (i < tok.Length && char.IsDigit(tok[i])) n = n * 10 + (tok[i++] - '0'); st.p = n; }
                else continue;
                l.Add(st);
            }
            var a = l.ToArray(); _scr2239[s] = a; return a;
        }
        string ScriptStr2239()
        {
            var T = T2239; bool p2 = _p2_2239;
            if (IsGorilla) return p2 ? T.bp2239ScriptGorillaP2 : T.bp2239ScriptGorillaP1;
            if (IsQilin) return p2 ? T.bp2239ScriptQilinP2 : T.bp2239ScriptQilinP1;
            if (IsHorse) return p2 ? T.bp2239ScriptHorseP2 : T.bp2239ScriptHorseP1;
            return p2 ? T.bp2239ScriptOxP2 : T.bp2239ScriptOxP1;
        }
        void ResetScript2239()
        {
            var T = T2239; _st2239 = StRest2239; _stT2239 = T != null ? T.bp2239FirstS : 2f; _stepI2239 = 0; _p2Pend2239 = false; _comboOn2239 = false; _comboI2239 = 0;
            sc2239Steps = sc2239Rests = sc2239Staggers = sc2239Melee = sc2239Pats = sc2239WallSkills = sc2239Combos = 0; sc2239RestTime = sc2239TellTime = sc2239ClearTime = 0f; sc2239Cancelled = 0; _clrT2239 = 0f; sc2239Last = "";
            ClearSigns2239(); ClearMortars2239(); ResetOxRework2277(); ResetGorillaRework2283(); ResetHorseRework2292(); ResetQilinRework2295(); ResetCentipede5(); ResetMirrorJudge6(); ResetCauldronWarden7(); ResetWhiteImpermanence8(); ResetJudgeCui9(); ResetZhuanlun10(); SpawnShooters2239();
        }

        void UpdateScript2239(float dt)
        {
            if (OxReworkActive) { UpdateOxRework2277(dt); return; }
            if (GorillaReworkActive) { UpdateGorillaRework2283(dt); return; }
            if (HorseReworkActive) { UpdateHorseRework2292(dt); return; }
            if (QilinReworkActive) { UpdateQilinRework2295(dt); return; }
            if (CentipedeReworkActive) { UpdateCentipede5(dt); return; }
            if (MirrorJudgeReworkActive) { UpdateMirrorJudge6(dt); return; }
            if (CauldronWardenReworkActive) { UpdateCauldronWarden7(dt); return; }
            if (WhiteImpermanenceReworkActive) { UpdateWhiteImpermanence8(dt); return; }
            if (JudgeCuiReworkActive) { UpdateJudgeCui9(dt); return; }
            if (ZhuanlunReworkActive) { UpdateZhuanlun10(dt); return; }
            var T = T2239; var e = _boss;
            UpdateSigns2239(dt); UpdateWsFlash2239(dt); UpdateMortars2239(dt);
            if (Up2239) { UpdatePairs2239(dt); UpdateTrail2239(dt); } // t2267 paired waves + charge ember / fire-patch trail
            if (!_p2_2239 && !_p2Pend2239 && e.hp < e.maxHp * T.bp2239Phase2At) _p2Pend2239 = true;
            UpdateCombo2239(dt);
            switch (_st2239)
            {
                case StRest2239:
                    if (_p2Pend2239 && _bs == BS.Walk) { _p2Pend2239 = false; Phase2_2239(); _stepI2239 = 0; _stT2239 = Mathf.Max(_stT2239, T.bp2239RestP2); }
                    _stT2239 -= dt; sc2239RestTime += dt;
                    if (_bossIntroT > 0f || _bs != BS.Walk || _stT2239 > 0f) return;
                    NextStep2239();
                    return;
                case StTell2239:
                    _tell2239 -= dt; sc2239TellTime += dt; _squash = Mathf.MoveTowards(_squash, -0.08f, dt);
                    if (_tell2239 < 0f && _pat2239 != null)
                    {
                        if (_pat2239.kind == 6) { _st2239 = StWall2239; return; }
                        _run2239 = _pat2239; _vol2239I = 0; _vol2239Left = Mathf.Max(1, _pat2239.volleys); _vol2239T = 0f; _st2239 = StFire2239; ScreenShake.Add(0.6f, 0.1f);
                    }
                    return;
                case StFire2239:
                    if (_run2239 == null) { EndStep2239(); return; }
                    _vol2239T -= dt;
                    if (_vol2239T <= 0f) { Volley2239(_run2239, _vol2239I++); _vol2239Left--; _vol2239T = _run2239.volleyGapS; if (_vol2239Left <= 0) { _run2239 = null; EndStep2239(); } }
                    return;
                case StWall2239:
                    if (!ShootersBusy2239(false)) EndStep2239();
                    return;
                case StMelee2239:
                    _stT2239 += dt;
                    if ((_bs == BS.Walk && _stT2239 > 0.15f) || _stT2239 > T.bp2239MeleeTimeoutS) { if (_bs != BS.Walk) Go(BS.Walk, 0f); EndStep2239(); }
                    return;
                case StStagger2239:
                    if (_bs == BS.Walk) { _st2239 = StRecover2239; _stT2239 = T.bp2239RecoverS; Play("idle", true); }
                    return;
                case StRecover2239 when Up2239:
                    // t2267 (VH Dec 18 approved bullet_hell_boss_design_v2): short recover, clear-wait capped at bp2239RestClearMaxS2267, leftover boss bullets are NOT deleted,
                    // so a slow pattern is still on screen when the next tell starts. Shooters still busy do not hold the rest either (their bullets keep flying).
                    _stT2239 -= dt; if (_stT2239 > 0f) return;
                    _clrT2239 += dt; sc2239ClearTime += dt;
                    if (BossBulletsLive2239() > T.bp2239RestClearMax && _clrT2239 < T.bp2239RestClearMaxS2267) return;
                    _clrT2239 = 0f; _comboOn2239 = false; _st2239 = StRest2239; _stT2239 = _p2_2239 ? T.bp2239RestP2 : T.bp2239RestP1; sc2239Rests++;
                    return;
                case StRecover2239:
                    // t2239c (VH "it keeps shooting whatever"): the rest only starts once the last attack's bullets have left the arena
                    // (<= bp2239RestClearMax boss bullets, no shooter still charging/firing) or after bp2239RestClearTimeoutS; then any leftovers
                    // are cancelled with a small puff so the rest reads as a clean break. Nothing fires during the rest.
                    _stT2239 -= dt; if (_stT2239 > 0f) return;
                    _clrT2239 += dt; sc2239ClearTime += dt;
                    if ((BossBulletsLive2239() > T.bp2239RestClearMax || ShootersBusy2239(true)) && _clrT2239 < T.bp2239RestClearTimeoutS) return;
                    if (T.bp2239RestCancel) CancelBossBullets2239();
                    _clrT2239 = 0f; _comboOn2239 = false; _st2239 = StRest2239; _stT2239 = _p2_2239 ? T.bp2239RestP2 : T.bp2239RestP1; sc2239Rests++;
                    return;
            }
        }

        float _clrT2239; public float sc2239ClearTime; public int sc2239Cancelled;
        int BossBulletsLive2239() { int n = 0; foreach (var b in _eb49) if (b.alive && b.boss2239) n++; return n; }
        void CancelBossBullets2239() { foreach (var b in _eb49) if (b.alive && b.boss2239 && !b.wsShot2239) { KillBullet49(b, true); sc2239Cancelled++; } } // t2255b: wall-shooter bullets are not cleared by the rest; they fly on across the floor until the opposite wall, the hero or their lifetime
        void NextStep2239()
        {
            var set = Parse2239(ScriptStr2239()); var pats = Set2239();
            if (set.Length == 0) { _stT2239 = 1f; return; }
            for (int k = 0; k < set.Length; k++)
            {
                var s = set[_stepI2239++ % set.Length];
                if (s.t == 'p')
                {
                    if (pats == null || s.p < 0 || s.p >= pats.Length || pats[s.p] == null) continue;
                    var p = pats[s.p]; if (p.phase2Only && !_p2_2239) continue;
                    if (p.kind == 6 && !ShooterReady2239()) continue; // all shooters broken (or no art yet): the boss skips its wall skill
                    _step2239 = s; StartTell2239(p); _st2239 = StTell2239; sc2239Pats++; if (p.kind == 6) { sc2239WallSkills++; ShootersFire2239(p, p.tellS, false); }
                }
                else
                {
                    _step2239 = s; float dist = (_heroPos - _boss.pos).magnitude; StartCycleAttack37(s.m, dist); _st2239 = StMelee2239; _stT2239 = 0f; sc2239Melee++;
                }
                sc2239Steps++; sc2239Last = s.tok;
                if (s.combo) { _comboOn2239 = true; _comboT2239 = 0.4f; }
                if (showDebug) Debug.Log("[t2239c] step " + s.tok + (s.t == 'p' && pats != null && s.p < pats.Length ? " " + pats[s.p].name : "") + " p2 " + _p2_2239 + " t " + runTime.ToString("0.0"));
                return;
            }
            _stT2239 = 1f; // nothing playable this loop (e.g. only wall skills and every shooter broken)
        }
        void EndStep2239()
        {
            var T = T2239; _comboOn2239 = false;
            if (_step2239.stag && _bs == BS.Walk) { Go(BS.Stun, T.bp2239StaggerS); Play("stun_loop", true); _st2239 = StStagger2239; sc2239Staggers++; }
            else { _st2239 = StRecover2239; _stT2239 = T.bp2239RecoverS; if (_bs == BS.Walk) Play("idle", true); }
        }

        // ================= floor signs =================
        class FSign2239 { public SpriteRenderer sr; public float t, tot; public bool aim, locked; }
        readonly List<FSign2239> _signs2239 = new List<FSign2239>();
        /// <summary>A MoneyMaker floor sign on the ground under units, faded in over tell. name: cone / ring_gap (16 pre-drawn directions, deg picks
        /// the frame), spiral3 / spiral4 / landing (centred), lane / aim (laid from 'at' toward deg, tiled to lenU). False = no art (caller falls back).</summary>
        bool Sign2239(string name, Vector2 at, float deg, float lenU, float tell)
        {
            bool strip = name == "lane" || name == "aim";
            var s = name == "cone" || name == "ring_gap" ? BossWsArt2239.Dir16("warn_" + name, deg) : name == "aim" ? BossWsArt2239.Aim(0) : BossWsArt2239.Single("warn_" + name, strip);
            if (s == null) return false;
            var sr = FloorSR("sign2239_" + name, s, new Vector2(at.x * HArt.PPU, -at.y * HArt.PPU), T2239.bossWarnOrder948, strip ? deg : 0f);
            if (strip) { sr.drawMode = SpriteDrawMode.Tiled; sr.tileMode = SpriteTileMode.Continuous; sr.size = new Vector2(Mathf.Max(1f, Mathf.Round(lenU)), s.rect.height / HArt.PPU); } // whole 16 px tiles (MM README)
            sr.color = new Color(1f, 1f, 1f, 0f);
            _signs2239.Add(new FSign2239 { sr = sr, t = 0f, tot = Mathf.Max(0.1f, tell), aim = name == "aim" }); return true;
        }
        void UpdateSigns2239(float dt)
        {
            var T = T2239;
            for (int i = _signs2239.Count - 1; i >= 0; i--)
            {
                var g = _signs2239[i]; if (g.sr == null) { _signs2239.RemoveAt(i); continue; }
                g.t += dt;
                if (g.aim && !g.locked && g.t >= g.tot - 0.3f) { var lk = BossWsArt2239.Aim(1); if (lk != null) { var sz = g.sr.size; g.sr.sprite = lk; g.sr.size = sz; } g.locked = true; }
                float a = g.t <= g.tot ? Mathf.Sqrt(Mathf.Clamp01(g.t / g.tot)) : 1f - (g.t - g.tot) / Mathf.Max(0.01f, T.bp2239SignFadeS);
                if (a <= 0f && g.t > g.tot) { Destroy(g.sr.gameObject); _signs2239.RemoveAt(i); continue; }
                Color tc = FrozenSigns2239() ? T.bp2239SignFrozenTint : Color.white; // t2264 Frozen Hell: deeper crimson so the signs read over the bright ice pools
                g.sr.color = new Color(tc.r, tc.g, tc.b, Mathf.Clamp01(a) * T.bp2239SignAlpha);
            }
        }
        bool FrozenSigns2239() { var K = OxPitKit2155.Current; return K != null && (K.prefix ?? "").StartsWith("frozen"); }
        void ClearSigns2239() { foreach (var g in _signs2239) if (g.sr) Destroy(g.sr.gameObject); _signs2239.Clear(); }

        // ================= wall shooters =================
        class WS2239 { public Enemy e; public int wall, idx; public Vector2 art, muzzle, dir; public int st; public float t; public int volLeft; public BossPat2239 pat; public Sprite[] fr; public bool combo, dbg, flip; public float edgeU; public Vector2 aim; public float delay, charge; public int shotI; /* t2264 ws modes: start delay (s), charge seconds kept for the delayed start, shots fired so far */ }
        readonly List<WS2239> _ws2239 = new List<WS2239>();
        public int ws2239Spawned, ws2239Broken, ws2239Shots, ws2239Volleys;
        static float KitEdgeX2239(int[] poly, float y, bool right)
        {
            // floorPoly = TL, TR, BR, BL (canvas px). Interpolate the left (TL->BL) or right (TR->BR) edge at row y.
            if (poly == null || poly.Length < 8) return right ? 687 : 91;
            float ax = right ? poly[2] : poly[0], ay = right ? poly[3] : poly[1], bx = right ? poly[4] : poly[6], by = right ? poly[5] : poly[7];
            return Mathf.Lerp(ax, bx, Mathf.Clamp01((y - ay) / Mathf.Max(1f, by - ay)));
        }
        void SpawnShooters2239()
        {
            _ws2239.Clear(); ws2239Spawned = ws2239Broken = ws2239Shots = ws2239Volleys = 0;
            var T = T2239; if (!Script2239 || !T.bp2239Shooters || OxReworkActive || IsCauldronWarden || IsWhiteImpermanence || IsJudgeCui || IsKingWheelTurner) return;
            var K = OxPitKit2155.Current; var L = OxPitKit2155.CurrentBossLayout; if (K == null || L == null || T.bp2239ShooterPx == null) return;
            string theme = (K.prefix ?? "").Split('_')[0];
            for (int i = 0; i < T.bp2239ShooterPx.Length; i++)
            {
                int wall = T.bp2239ShooterWall != null && i < T.bp2239ShooterWall.Length ? T.bp2239ShooterWall[i] : 0; var fr = BossWsArt2239.Shooter(theme, wall, out bool flip);
                if (fr == null && !T.bp2239DebugArt) continue;
                Vector2 a = T.bp2239ShooterPx[i]; Vector2 hit, muz, dir;
                // anchor = MM pivot. Bullets leave the mouth (on the wall band) and get a short wall grace (EB49.wg2239) until they reach the floor.
                // The hit circle sits on the floor edge in front of the shooter so the hero's shots can break it.
                float fy = L.floorPoly != null && L.floorPoly.Length >= 8 ? L.floorPoly[1] : 90; int my = BossWsArt2239.MouthY(theme, wall);
                if (wall == 0) { hit = new Vector2(a.x, fy + 4); muz = new Vector2(a.x, a.y - 16 + my); dir = Vector2.down; }
                else { bool r = wall == 2; float yy = a.y - 15 + my, ex = KitEdgeX2239(L.floorPoly, yy, r); hit = new Vector2(ex + (r ? -5 : 5), yy + 2); muz = new Vector2(a.x + (r ? -25 : 25), yy); dir = r ? Vector2.left : Vector2.right; }
                float edgeD = wall == 0 ? (fy - muz.y) : Mathf.Abs(KitEdgeX2239(L.floorPoly, muz.y, wall == 2) - muz.x);
                var e = SpawnEnemyAt(EType.Imp, HellordRoom.Px(hit.x, hit.y)); if (e == null) continue;
                e.nest = true; e.ws2239 = i + 1; e.maxHp = e.hp = T.bp2239ShooterHp * (1f + T.floorBossHpGrowth * FloorIdx); e.speed = 0; e.radius = 0.8f; e.hitY = wall == 0 ? 0.7f : 0.5f; e.dmg = 0; e.xp = 0;
                var w = new WS2239 { edgeU = Mathf.Max(0f, edgeD) / HArt.PPU, flip = flip, e = e, wall = wall, idx = i, art = HellordRoom.Px(a.x, a.y), muzzle = HellordRoom.Px(muz.x, muz.y), dir = dir, fr = fr, dbg = fr == null };
                e.tr.position = w.art; e.sr.flipX = flip; e.sr.sortingOrder = HellordRoom.BaseOrder + 302; e.sr.color = Color.white;
                if (fr != null) { e.sr.sprite = fr[0]; e.tr.localScale = Vector3.one; } else { e.sr.sprite = HArt.Pixel(); e.tr.localScale = new Vector3(26f, 26f, 1f); e.sr.color = new Color(0.25f, 0.24f, 0.3f, 1f); }
                _ws2239.Add(w); ws2239Spawned++;
            }
            if (showDebug) Debug.Log("[t2239c] wall shooters " + ws2239Spawned + " theme " + theme + (T.bp2239DebugArt ? " DEBUG ART" : ""));
        }
        WS2239 WsOf2239(Enemy e) { int i = e.ws2239 - 1; for (int k = 0; k < _ws2239.Count; k++) if (_ws2239[k].e == e) return _ws2239[k]; return null; }
        bool ShooterReady2239() { foreach (var w in _ws2239) if (w.e.alive && w.e.ws2239 > 0 && w.st == 0) return true; return false; }
        bool ShootersBusy2239(bool combos) { if (_mort2239.Count > 0) return true; /* t2264 mortar shells still in the air */ foreach (var w in _ws2239) if (w.e.alive && w.e.ws2239 > 0 && w.st != 0 && (combos || !w.combo)) return true; return false; }
        void ShootersFire2239(BossPat2239 p, float charge, bool combo)
        {
            bool any = false;
            _mortTargets2239.Clear(); int order = 0;
            foreach (var w in _ws2239) if (w.e.alive && w.e.ws2239 > 0 && w.st == 0)
            {
                float delay = 0f; int m = combo ? 0 : p.wsMode; // t2264: +n combo shots keep the plain single shot
                if (m == 1 && w.wall != 0) delay = T2239.bp2239WsOxSideDelayS; // Ox-Head: W/E wave starts after the N wave
                else if (m == 2 && Up2239) delay = order * T2239.bp2239WsIceSeqS2267; // t2267 Ice Gorilla: lances fire in sequence around the room
                else if (m == 3) delay = order * T2239.bp2239WsSweepStaggerS; // Qilin: hoses staggered
                else if (m == 4) delay = order * T2239.bp2239WsMortarShellGapS * 0.5f; // Horse-Face: mortars staggered
                else if (m == 5 && w.wall != 0) delay = 0.85f; // Qilin v2: alternating N/S then W/E checkerboard crossing gates
                else if (m == 6 && w.wall != 0) delay = 0.45f; // Blood-Pool Centipede: staggered N then W/E dripping bone-spout curtains
                else if (m == 7 && w.wall != 0) delay = 0.42f; // Karma Mirror Judge: staggered N then W/E diagonal ricochet sconces
                order++;
                if (delay > 0.01f) { w.pat = p; w.st = 3; w.t = delay; w.delay = delay; w.charge = charge; w.combo = combo; w.volLeft = 0; w.shotI = 0; }
                else StartShooter2239(w, p, charge, combo);
                any = true;
            }
            if (any) HellordAudio.Play(T2239.bp2239ShooterChargeSfx, T2239.bp2239ShooterChargePitch);
        }
        void StartShooter2239(WS2239 w, BossPat2239 p, float charge, bool combo)
        {
            var T = T2239; w.pat = p; w.st = 1; w.t = Mathf.Max(T.bp2239MinTellS, charge); w.volLeft = Mathf.Max(1, p.volleys); w.combo = combo; w.shotI = 0;
            int mode = combo ? 0 : p.wsMode;
            Vector2 st = w.muzzle + w.dir * w.edgeU; float deg = Mathf.Atan2(w.dir.y, w.dir.x) * Mathf.Rad2Deg, len = RayToWall(st + w.dir * 0.05f, w.dir);
            w.aim = mode == 2 ? AimHeroShooter2239(w) : (mode == 1 || mode == 5 || mode == 6 || mode == 7) ? w.dir : AimShooter2239(w); // t2264: ice = locked on the hero, ox sweep = straight out of the wall
            if (w.aim != w.dir) { deg = Mathf.Atan2(w.aim.y, w.aim.x) * Mathf.Rad2Deg; len = RayToWall(st + w.aim * 0.05f, w.aim); }
            if (mode == 4) return; // t2264 mortar: no lane; each shell gets its own warn_landing ring
            if (mode == 2) { if (!Sign2239("aim", st, deg, len, w.t) && !Sign2239("lane", st, deg, len, w.t)) PWarn984(1, st, w.t, Mathf.Min(len, 12f) * HArt.PPU, deg, 8f); return; }
            if (mode == 3) len = Mathf.Min(len, 7f); // sweep: a short lane shows the hose's centre line, the arc itself is read from the stream
            if (!Sign2239("lane", st, deg, len, w.t)) PWarn984(1, st, w.t, Mathf.Min(len, 12f) * HArt.PPU, deg, Mathf.Max(8f, p.spreadDeg));
        }
        void UpdateCombo2239(float dt)
        {
            if (!_comboOn2239) return;
            _comboT2239 -= dt; if (_comboT2239 > 0f) return;
            if (Up2239) { ComboLayer2239(); return; }
            var T = T2239; _comboT2239 = T.bp2239ComboEveryS; var set = Set2239(); BossPat2239 src = null;
            if (set != null) foreach (var q in set) if (q != null && q.kind == 6) { src = q; break; }
            if (src == null) return;
            for (int k = 0; k < _ws2239.Count; k++)
            {
                var w = _ws2239[(_comboI2239 + k) % _ws2239.Count];
                if (w.wall != 0 || !w.e.alive || w.e.ws2239 <= 0 || w.st != 0) continue;
                var p = new BossPat2239 { name = src.name + " combo", kind = 6, bullet = src.bullet, colorHex = src.colorHex, count = 1, speed = T.bp2239ComboSpeed, spreadDeg = 0f, volleys = 1, volleyGapS = 0.2f, radius = src.radius, dmgMul = src.dmgMul, fireSfx = src.fireSfx, fireSfxPitch = src.fireSfxPitch };
                StartShooter2239(w, p, T.bp2239ComboChargeS, true); HellordAudio.Play(T.bp2239ShooterChargeSfx, T.bp2239ShooterChargePitch * 1.2f); _comboI2239 = (_comboI2239 + k + 1) % _ws2239.Count; sc2239Combos++;
                return;
            }
        }
        /// <summary>Called from UpdateEnemies for a shooter slot (instead of the demon AI).</summary>
        void UpdateWallShooter2239(Enemy e, float dt)
        {
            var w = WsOf2239(e); e.hitT -= dt;
            if (w == null || !BossAlive) { CloseShooter2239(e, w); return; }
            e.tr.position = w.art; UpdateSigns2239(0f);
            if (w.st == 3) { w.t -= dt; if (w.t <= 0f) { StartShooter2239(w, w.pat, w.charge, w.combo); HellordAudio.Play(T2239.bp2239ShooterChargeSfx, T2239.bp2239ShooterChargePitch); } } // t2264 delayed wave
            else if (w.st == 1) { w.t -= dt; if (w.t <= 0f) { w.st = 2; w.t = 0f; } }
            else if (w.st == 2)
            {
                w.t -= dt;
                if (w.t <= 0f)
                {
                    var p = w.pat; int mode = w.combo ? 0 : p.wsMode;
                    if (mode == 4) LaunchMortar2239(w, p);
                    else if (mode == 1 && Up2239 && w.wall == 0 && w == FirstNorth2239()) OxWall2239(w, p); // t2267 Ox-Head: N shooters lay a slow wall with one safe lane that shifts each volley
                    else if (mode == 1 && Up2239 && w.wall == 0) { }
                    else if (mode == 5) { QilinCheckerWallShot2301(w, p); }
                    else if (mode == 6) { CentipedeWallShot5(w, p); }
                    else if (mode == 7) { MirrorWallShot6(w, p); }
                    else
                    {
                        int n = Mathf.Max(1, p.count); Vector2 aim = w.aim == Vector2.zero ? w.dir : w.aim;
                        for (int i = 0; i < n; i++)
                        {
                            float a = n > 1 ? -p.spreadDeg * 0.5f + p.spreadDeg * i / (n - 1) : 0f;
                            if (mode == 3) { int tot = Mathf.Max(1, p.volleys), k = Mathf.Min(w.shotI, tot - 1); float u = tot > 1 ? k / (float)(tot - 1) : 0.5f; if ((w.idx & 1) == 1) u = 1f - u; if (Up2239) { float tri = tot > 1 ? k / (float)(tot - 1) : 0.5f; u = tri <= 0.5f ? tri * 2f : (1f - tri) * 2f; if ((w.idx & 1) == 1) u = 1f - u; } /* t2267 sweep reverses halfway */ a = Mathf.Lerp(-p.spreadDeg * 0.5f, p.spreadDeg * 0.5f, u); } // t2264 sweep: one cinder per volley, angle walks across the arc (odd shooters sweep the other way)
                            var b = Fire49(w.muzzle, Rot49(aim, a) * p.speed, p.radius, BulletDmg2239(p), E32(p.colorHex), p.bullet);
                            if (b != null) { b.boss2239 = true; b.wsShot2239 = true; b.vis2003 = Mathf.Max(0.1f, T2239.bp2239ShooterBulletVis); StyleWsBullet2239(b); b.bnc2239 = mode == 2 ? Mathf.Max(1, p.bounces) : 0; b.wg2239 = (w.edgeU + 0.3f) / Mathf.Max(0.5f, p.speed); b.life = Mathf.Max(b.life, T2239.bp2239LifeS); ws2239Shots++; bp2239Fired++; }
                        }
                        w.shotI++;
                    }
                    if (T2239.bp2239ShooterMuzzleFx) MuzzleFlash2239(w.muzzle + w.dir * 0.35f, w.dir); // t2255 short muzzle flash (existing TF_FlakPop pixel art, drawn directly)
                    ws2239Volleys++;
                    if (!string.IsNullOrEmpty(p.fireSfx)) HellordAudio.Play(p.fireSfx, p.fireSfxPitch > 0f ? p.fireSfxPitch : -1f);
                    w.volLeft--; w.t = p.volleyGapS; if (w.volLeft <= 0) { w.st = 0; w.combo = false; }
                }
            }
            if (w.fr != null) e.sr.sprite = w.fr[w.st == 1 ? 1 : w.st == 2 ? 2 : 0];
            else e.sr.color = e.hitT > 0 ? Color.white : w.st == 1 ? new Color(0.75f, 0.45f, 0.2f) : w.st == 2 ? new Color(0.9f, 0.3f, 0.2f) : new Color(0.25f, 0.24f, 0.3f);
        }
        /// <summary>t2255 shooter bullet look: existing bright-core / dark-rim bullet art, bigger (visual only), kept as its own sprite so no restyle / disc fallback replaces it.</summary>
        void StyleWsBullet2239(EB49 b)
        {
            var strip = BossWsArt2239.BulletStrip(BossWsShotArt2239.Theme()); // t2264 per-theme hand-pixelled 16x16 bullet, native 1x
            if (strip != null && b.sr != null) { b.own1998 = true; b.wsFr2239 = strip; b.wsAge2239 = 0f; b.sr.sprite = strip[0]; b.sr.color = Color.white; if (b.core != null) b.core.enabled = false; b.sr.transform.localScale = Vector3.one; return; }
            var sp = BossWsShotArt2239.Bullet(); if (sp == null || b.sr == null) return;
            b.own1998 = true; b.sr.sprite = sp; b.sr.color = Color.white; if (b.core != null) b.core.enabled = false;
            b.sr.transform.localScale = Vector3.one * Mathf.Max(0.1f, T2239.bp2239ShooterBulletVis); // t2264: default 1.0 (native), was forced >= 1 with 1.6
        }
        /// <summary>t2264: step the per-theme wall-shooter bullet strip by bullet age.</summary>
        void AnimWsBullet2239(EB49 b, float dt)
        {
            var f = b.wsFr2239; if (f == null || f.Length == 0 || b.sr == null) return;
            b.wsAge2239 += dt; float fs2239 = (b.src == "oil_drop" || b.src == "soul_wisp" || b.src == "talisman_proj" || b.src == "karma_orb") ? 1f / 12f : T2239.bp2239WsBulletFrameS; /* HM-42 Floor 7: bespoke oil_drop_proj_6f plays at 12 fps */ b.sr.sprite = f[Mathf.FloorToInt(b.wsAge2239 / Mathf.Max(0.02f, fs2239)) % f.Length];
        }
        class WsFlash2239 { public SpriteRenderer sr; public float t; }
        readonly List<WsFlash2239> _wsFlash2239 = new List<WsFlash2239>();
        void MuzzleFlash2239(Vector2 p, Vector2 dir)
        {
            var fr = BossWsShotArt2239.Flash(); if (fr == null) return;
            WsFlash2239 f = null; foreach (var q in _wsFlash2239) if (q.t >= 0.3f) { f = q; break; }
            if (f == null) { var go = new GameObject("ws2239_muzzle"); go.transform.SetParent(transform, false); f = new WsFlash2239 { sr = go.AddComponent<SpriteRenderer>() }; f.sr.sharedMaterial = WsFlashMat2239(); _wsFlash2239.Add(f); }
            f.t = 0f; f.sr.enabled = true; f.sr.sprite = fr[0]; f.sr.color = Color.white; f.sr.sortingOrder = T2239.bulletSort49 + 2;
            f.sr.transform.position = new Vector3(p.x, p.y, 0f); f.sr.transform.localScale = Vector3.one * Mathf.Max(0.5f, T2239.bp2239ShooterMuzzleScale);
        }
        Material WsFlashMat2239() { foreach (var b in _eb49) if (b.sr != null && b.sr.sharedMaterial != null) return b.sr.sharedMaterial; return null; }
        /// <summary>t2255: live muzzle flashes as light sources for the V2 light mask.</summary>
        void WsFlashLights2239(System.Action<Vector3, float, Color, float, float> add) { var T = T2239; if (T.bp2239ShooterBulletLight <= 0f) return; foreach (var f in _wsFlash2239) if (f.t < 0.3f && f.sr != null) add(f.sr.transform.position, T.bp2239ShooterBulletLight * 1.5f, default, 1f, 1f); }
        void UpdateWsFlash2239(float dt)
        {
            var fr = BossWsShotArt2239.Flash(); if (fr == null) return;
            foreach (var f in _wsFlash2239) { if (f.t >= 0.3f) continue; f.t += dt; if (f.t >= 0.3f) { f.sr.enabled = false; continue; } f.sr.sprite = fr[Mathf.Min(fr.Length - 1, Mathf.FloorToInt(f.t / 0.3f * fr.Length))]; }
        }
        /// <summary>t2255: aim locked at charge start toward the arena centre (the lit play area the hero fights in), limited to +-bp2239ShooterAimMaxDeg off the straight-out direction, so shots from a shooter in the dark edge / off-camera cross the play area.</summary>
        Vector2 AimShooter2239(WS2239 w)
        {
            var T = T2239; if (!T.bp2239ShooterAimCentre || T.bp2239ShooterAimMaxDeg <= 0f) return w.dir;
            Arena2239(out var lo, out var hi); Vector2 to = (lo + hi) * 0.5f - w.muzzle; if (to.sqrMagnitude < 0.01f) return w.dir;
            float off = Vector2.SignedAngle(w.dir, to); off = Mathf.Clamp(off, -T.bp2239ShooterAimMaxDeg, T.bp2239ShooterAimMaxDeg);
            float r = off * Mathf.Deg2Rad, c = Mathf.Cos(r), sn = Mathf.Sin(r); return new Vector2(w.dir.x * c - w.dir.y * sn, w.dir.x * sn + w.dir.y * c).normalized;
        }
        /// <summary>t2264 Ice Gorilla: aim locked at charge start on the hero's position, limited to +-bp2239WsIceAimMaxDeg off the straight-out wall normal.</summary>
        Vector2 AimHeroShooter2239(WS2239 w)
        {
            Vector2 to = _heroPos - w.muzzle; if (to.sqrMagnitude < 0.01f) return w.dir;
            float off = Mathf.Clamp(Vector2.SignedAngle(w.dir, to), -T2239.bp2239WsIceAimMaxDeg, T2239.bp2239WsIceAimMaxDeg);
            return Rot49(w.dir, off).normalized;
        }

        int _oxLaneSide2239 = 1;
        WS2239 FirstNorth2239() { foreach (var q in _ws2239) if (q.wall == 0 && q.e.alive && q.e.ws2239 > 0) return q; return null; }
        /// <summary>t2267 Ox-Head Bull Wall: a slow wall of bullets from the north edge across the arena with one safe lane; the lane sits beside the hero (not on it) and shifts to the other side each volley.</summary>
        void OxWall2239(WS2239 w, BossPat2239 p)
        {
            var T = T2239; Arena2239(out var lo, out var hi);
            float lane = T.bp2239OxLaneU2267; _oxLaneSide2239 = -_oxLaneSide2239;
            float laneC = Mathf.Clamp(_heroPos.x + _oxLaneSide2239 * T.bp2239OxLaneShiftU2267, lo.x + lane, hi.x - lane);
            int n = Mathf.Max(6, T.bp2239OxWallCount2267); float y = Mathf.Max(w.muzzle.y, hi.y - 0.2f);
            for (int i = 0; i < n; i++)
            {
                float x = Mathf.Lerp(lo.x + 0.4f, hi.x - 0.4f, (i + 0.5f) / n); if (Mathf.Abs(x - laneC) < lane * 0.5f) continue;
                var b = Fire49(new Vector2(x, y), Vector2.down * T.bp2239OxWallSpeed2267, p.radius, BulletDmg2239(p), E32(p.colorHex), p.bullet);
                if (b == null) break;
                b.boss2239 = true; b.wsShot2239 = true; b.wsIn2239 = true; StyleWsBullet2239(b); b.life = Mathf.Max(b.life, T.bp2239LifeS); ws2239Shots++; bp2239Fired++;
            }
            Sign2239("lane", new Vector2(laneC, hi.y), -90f, hi.y - lo.y, 0.6f);
            w.shotI++;
        }

        // ================= t2264 Horse-Face lobbed mortar shells =================
        class Mort2239 { public Vector2 a, b; public float t, T, dmg, sparkDmg; public int idx; public EB49 vis; public BossPat2239 pat; }
        readonly List<Mort2239> _mort2239 = new List<Mort2239>();
        readonly List<Vector2> _mortTargets2239 = new List<Vector2>();
        public int ws2239Shells, ws2239ShellLands;
        void ClearMortars2239() { foreach (var m in _mort2239) if (m.vis != null) KillBullet49(m.vis, false); _mort2239.Clear(); _mortTargets2239.Clear(); }
        /// <summary>Landing spot for shell k of shooter w: around the hero's spot at launch, on a ring of bp2239WsMortarSpreadU, turned per shooter and shell,
        /// pushed outward until it keeps bp2239WsMortarSpacingU from the barrage's other spots, clamped inside the arena.</summary>
        Vector2 MortarSpot2239(WS2239 w, int k)
        {
            var T = T2239; Arena2239(out var lo, out var hi);
            float baseA = w.idx * 97f + k * 360f / 3f + 25f;
            Vector2 hc = _heroPos;
            if (Up2239) { hc += _heroVel37 * T.bp2239WsMortarLeadS2267; hc = new Vector2(Mathf.Clamp(hc.x, lo.x + 1.2f, hi.x - 1.2f), Mathf.Clamp(hc.y, lo.y + 1.2f, hi.y - 1.2f)); } // t2267 aimed ahead of the hero's movement
            Vector2 best = hc;
            for (int tries = 0; tries < 10; tries++)
            {
                float a = (baseA + tries * 41f) * Mathf.Deg2Rad, rr = T.bp2239WsMortarSpreadU * (tries < 6 ? 1f : 1.6f);
                Vector2 c = hc + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.8f) * rr;
                c = new Vector2(Mathf.Clamp(c.x, lo.x + 1.2f, hi.x - 1.2f), Mathf.Clamp(c.y, lo.y + 1.2f, hi.y - 1.2f)); ClampToRoom(ref c, 12);
                best = c; bool ok = true;
                foreach (var q in _mortTargets2239) if ((q - c).magnitude < T.bp2239WsMortarSpacingU) { ok = false; break; }
                if (ok) break;
            }
            _mortTargets2239.Add(best); return best;
        }
        void LaunchMortar2239(WS2239 w, BossPat2239 p)
        {
            var T = T2239; int n = Mathf.Max(1, p.count);
            for (int k = 0; k < n; k++)
            {
                Vector2 to = MortarSpot2239(w, k); float flight = Mathf.Max(T.bp2239MinTellS, T.bp2239WsMortarFlightS) + k * T.bp2239WsMortarShellGapS;
                var m = new Mort2239 { a = w.muzzle + w.dir * 0.3f, b = to, t = 0f, T = flight, dmg = BulletDmg2239(p), sparkDmg = BulletDmg2239(p) * T.bp2239WsMortarSparkDmgMul, idx = w.idx + k, pat = p };
                m.vis = NewBullet49(true);
                if (m.vis != null) { StyleWsShell2239(m.vis, p); }
                if (!Sign2239("landing", to, 0f, 0f, flight)) PWarn984(0, to, flight, 24f);
                _mort2239.Add(m); ws2239Shells++;
            }
        } // launch sound = the shooter's volley sound played by UpdateWallShooter2239
        void StyleWsShell2239(EB49 v, BossPat2239 p)
        {
            v.own1998 = true; if (v.core != null) v.core.enabled = false; v.sr.color = Color.white;
            var strip = BossWsArt2239.BulletStrip(BossWsShotArt2239.Theme());
            if (strip != null) { v.wsFr2239 = strip; v.sr.sprite = strip[0]; v.sr.transform.localScale = Vector3.one; return; }
            var sp = BossWsShotArt2239.Bullet(); if (sp != null) v.sr.sprite = sp;
            v.sr.transform.localScale = Vector3.one * Mathf.Max(0.1f, T2239.bp2239ShooterBulletVis);
        }
        void UpdateMortars2239(float dt)
        {
            var T = T2239;
            for (int i = _mort2239.Count - 1; i >= 0; i--)
            {
                var m = _mort2239[i];
                if (!BossAlive) { if (m.vis != null) KillBullet49(m.vis, false); _mort2239.RemoveAt(i); continue; }
                m.t += dt; float u = Mathf.Clamp01(m.t / Mathf.Max(0.05f, m.T));
                if (m.vis != null)
                {
                    if (!m.vis.alive) m.vis = null;
                    else
                    {
                        Vector2 pos = Vector2.Lerp(m.a, m.b, u); float h = 4f * u * (1f - u) * T.bp2239WsMortarArcU;
                        m.vis.sr.transform.position = new Vector3(pos.x, pos.y + 0.6f + h, 0f);
                        var f = m.vis.wsFr2239; if (f != null && f.Length > 0) m.vis.sr.sprite = f[Mathf.FloorToInt(m.t / Mathf.Max(0.02f, T.bp2239WsBulletFrameS)) % f.Length];
                    }
                }
                if (u < 1f) continue;
                if (m.vis != null) KillBullet49(m.vis, false);
                _mort2239.RemoveAt(i); LandMortar2239(m);
            }
        }
        void LandMortar2239(Mort2239 m)
        {
            var T = T2239; var p = m.pat; ws2239ShellLands++;
            HordeFX.CheapBurst(m.b + Vector2.up * 0.3f, E32(p.colorHex), 8); ScreenShake.Add(0.8f, 0.08f); HellordAudio.Play("magma_throw_land", 1f);
            if (mode == Mode.Play && (_heroPos - m.b).magnitude < T.bp2239WsMortarHitR + 0.2f * HeroHitK47) HurtHero(m.dmg, "mortar_shell");
            int n = Mathf.Max(0, T.bp2239WsMortarSparks); float off = (m.idx & 1) == 1 ? 45f : 0f; // alternate cardinal / diagonal bursts
            for (int k = 0; k < n; k++)
            {
                Vector2 d = Rot49(Vector2.right, off + 360f * k / n);
                var b = Fire49(m.b + d * 0.4f, d * T.bp2239WsMortarSparkSpeed, Mathf.Min(p.radius, 0.2f), m.sparkDmg, E32(p.colorHex), p.bullet);
                if (b == null) break; // enemy bullet cap reached
                b.boss2239 = true; b.wsShot2239 = true; b.wsIn2239 = true; b.vis2003 = Mathf.Max(0.1f, T.bp2239ShooterBulletVis); StyleWsBullet2239(b); b.life = T.bp2239WsMortarSparkLifeS; bp2239Fired++;
            }
        }

        /// <summary>KillEnemy hook: the shooter breaks (broken frame stays as a room remain for the fight), no XP, no kill count.</summary>
        void OnShooterBroken2239(Enemy e)
        {
            var w = WsOf2239(e); DetachFx(e); StopStatuses(e); e.nest = false; e.ws2239 = 0; e.tr.localScale = Vector3.one; e.sr.gameObject.SetActive(false);
            ws2239Broken++;
            if (w != null)
            {
                w.st = 0;
                if (w.fr != null) { var r = FloorSR("ws2239_broken_" + w.idx, w.fr[3], new Vector2(w.art.x * HArt.PPU, -w.art.y * HArt.PPU), HellordRoom.BaseOrder + 302); r.flipX = w.flip; }
            }
            HordeFX.CheapBurst(e.pos + Vector2.up * 0.6f, new Color(0.5f, 0.45f, 0.4f), 10); ScreenShake.Add(1.5f, 0.12f); HellordAudio.Play("magma_rock_hit", 0.8f);
        }
        /// <summary>Boss gone (killed / room left): live shooters close for good (closed frame stays as decor), no break effects.</summary>
        void CloseShooter2239(Enemy e, WS2239 w)
        {
            e.alive = false; e.nest = false; e.ws2239 = 0; e.tr.localScale = Vector3.one; DetachFx(e); StopStatuses(e); e.sr.gameObject.SetActive(false);
            if (w != null && w.fr != null) { var r = FloorSR("ws2239_closed_" + w.idx, w.fr[0], new Vector2(w.art.x * HArt.PPU, -w.art.y * HArt.PPU), HellordRoom.BaseOrder + 302); r.flipX = w.flip; }
        }
    
        // ================= t2267 bullet-hell upgrade: wall layer, trails =================
        /// <summary>t2267 slow wall-shooter layer (script suffix +n, now also in phase 1): every idle shooter fires count bullets in a fan straight-ish across the arena at bp2239ComboSpeed,
        /// with its own lane sign, every bp2239ComboEveryS. Slow zoning from the edges while the boss runs its own skill.</summary>
        void ComboLayer2239()
        {
            var T = T2239; _comboT2239 = T.bp2239ComboEveryS; var set = Set2239(); BossPat2239 src = null;
            if (set != null) foreach (var q in set) if (q != null && q.kind == 6) { src = q; break; }
            if (src == null) return;
            int fired = 0;
            foreach (var w in _ws2239)
            {
                if (!w.e.alive || w.e.ws2239 <= 0 || w.st != 0) continue;
                if (!T.bp2239ComboAllWalls2267 && w.wall != 0) continue;
                var p = new BossPat2239 { name = src.name + " layer", kind = 6, bullet = src.bullet, colorHex = src.colorHex, count = Mathf.Max(1, T.bp2239ComboCount2267), speed = T.bp2239ComboSpeed, spreadDeg = T.bp2239ComboSpread2267, volleys = 1, volleyGapS = 0.2f, radius = src.radius, dmgMul = src.dmgMul, fireSfx = src.fireSfx, fireSfxPitch = src.fireSfxPitch };
                StartShooter2239(w, p, T.bp2239ComboChargeS, true); fired++;
            }
            if (fired > 0) { HellordAudio.Play(T.bp2239ShooterChargeSfx, T.bp2239ShooterChargePitch * 1.2f); sc2239Combos++; }
        }
        float _trailT2239; int _trailN2239;
        /// <summary>t2267 Ox-Head charge: a trail of slow embers dropped behind the charging boss that cuts the orbit path. Qilin charge: slow fire patches (near-still embers) where the chariot drove.</summary>
        void UpdateTrail2239(float dt)
        {
            var T = T2239;
            if (!BossAlive || _bs != BS.Charge || !(IsQilin || (!IsGorilla && !IsHorse))) { _trailT2239 = 0f; return; }
            _trailT2239 -= dt; if (_trailT2239 > 0f) return;
            _trailT2239 = T.bp2239TrailEveryS; _trailN2239++;
            var set = Set2239(); if (set == null || set.Length == 0) return; var src = set[0];
            Vector2 perp = new Vector2(-_chargeDir.y, _chargeDir.x);
            int n = IsQilin ? 1 : 2;
            for (int i = 0; i < n; i++)
            {
                Vector2 d = n == 1 ? Vector2.zero : perp * (i == 0 ? 1f : -1f);
                float sp = IsQilin ? T.bp2239PatchSpeed : T.bp2239TrailSpeed;
                var b = Fire49(_boss.pos - _chargeDir * 0.8f + d * 0.3f, d * sp, 0.24f, BulletDmg2239(src) * 0.8f, E32(src.colorHex), src.bullet);
                if (b == null) break;
                b.boss2239 = true; b.life = IsQilin ? T.bp2239PatchLifeS : T.bp2239TrailLifeS; bp2239Fired++;
            }
        }
    }
}
