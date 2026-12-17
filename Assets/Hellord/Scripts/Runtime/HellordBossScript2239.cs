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
            ClearSigns2239(); SpawnShooters2239();
        }

        void UpdateScript2239(float dt)
        {
            var T = T2239; var e = _boss;
            UpdateSigns2239(dt); UpdateWsFlash2239(dt);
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
                g.sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(a) * T.bp2239SignAlpha);
            }
        }
        void ClearSigns2239() { foreach (var g in _signs2239) if (g.sr) Destroy(g.sr.gameObject); _signs2239.Clear(); }

        // ================= wall shooters =================
        class WS2239 { public Enemy e; public int wall, idx; public Vector2 art, muzzle, dir; public int st; public float t; public int volLeft; public BossPat2239 pat; public Sprite[] fr; public bool combo, dbg, flip; public float edgeU; public Vector2 aim; }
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
            var T = T2239; if (!Script2239 || !T.bp2239Shooters) return;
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
        bool ShootersBusy2239(bool combos) { foreach (var w in _ws2239) if (w.e.alive && w.e.ws2239 > 0 && w.st != 0 && (combos || !w.combo)) return true; return false; }
        void ShootersFire2239(BossPat2239 p, float charge, bool combo)
        {
            bool any = false;
            foreach (var w in _ws2239) if (w.e.alive && w.e.ws2239 > 0 && w.st == 0) { StartShooter2239(w, p, charge, combo); any = true; }
            if (any) HellordAudio.Play(T2239.bp2239ShooterChargeSfx, T2239.bp2239ShooterChargePitch);
        }
        void StartShooter2239(WS2239 w, BossPat2239 p, float charge, bool combo)
        {
            var T = T2239; w.pat = p; w.st = 1; w.t = Mathf.Max(T.bp2239MinTellS, charge); w.volLeft = Mathf.Max(1, p.volleys); w.combo = combo;
            Vector2 st = w.muzzle + w.dir * w.edgeU; float deg = Mathf.Atan2(w.dir.y, w.dir.x) * Mathf.Rad2Deg, len = RayToWall(st + w.dir * 0.05f, w.dir);
            w.aim = AimShooter2239(w);
            if (w.aim != w.dir) { deg = Mathf.Atan2(w.aim.y, w.aim.x) * Mathf.Rad2Deg; len = RayToWall(st + w.aim * 0.05f, w.aim); }
            if (!Sign2239("lane", st, deg, len, w.t)) PWarn984(1, st, w.t, Mathf.Min(len, 12f) * HArt.PPU, deg, Mathf.Max(8f, p.spreadDeg));
        }
        void UpdateCombo2239(float dt)
        {
            if (!_comboOn2239) return;
            _comboT2239 -= dt; if (_comboT2239 > 0f) return;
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
            if (w.st == 1) { w.t -= dt; if (w.t <= 0f) { w.st = 2; w.t = 0f; } }
            else if (w.st == 2)
            {
                w.t -= dt;
                if (w.t <= 0f)
                {
                    var p = w.pat; int n = Mathf.Max(1, p.count);
                    for (int i = 0; i < n; i++)
                    {
                        float a = n > 1 ? -p.spreadDeg * 0.5f + p.spreadDeg * i / (n - 1) : 0f;
                        var b = Fire49(w.muzzle, Rot49(w.aim == Vector2.zero ? w.dir : w.aim, a) * p.speed, p.radius, BulletDmg2239(p), E32(p.colorHex), p.bullet);
                        if (b != null) { b.boss2239 = true; b.wsShot2239 = true; b.vis2003 = Mathf.Max(1f, T2239.bp2239ShooterBulletVis); StyleWsBullet2239(b); b.bnc2239 = 0; b.wg2239 = (w.edgeU + 0.3f) / Mathf.Max(0.5f, p.speed); b.life = Mathf.Max(b.life, T2239.bp2239LifeS); ws2239Shots++; bp2239Fired++; }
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
            var sp = BossWsShotArt2239.Bullet(); if (sp == null || b.sr == null) return;
            b.own1998 = true; b.sr.sprite = sp; b.sr.color = Color.white; if (b.core != null) b.core.enabled = false;
            b.sr.transform.localScale = Vector3.one * Mathf.Max(1f, T2239.bp2239ShooterBulletVis);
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
    }
}
