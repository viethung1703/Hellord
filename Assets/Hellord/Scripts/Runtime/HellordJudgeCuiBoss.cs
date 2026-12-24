using PixelFXPack;
using System.Collections.Generic;
using UnityEngine;

// Boss 9: Judge Cui (崔判官 — Floor 9: Ten-Kings Judgement Hall / 阎罗殿外庭)
// - Rendered with MoneyMaker's Option 1 PixelLab strips (64x64/cell, feet baseline y=62, 0 jitter, native 1x, 16 PPU, Endesga 32).
// - Distinct 3-move kit with melee pressure, fair cooldowns, Phase 2 at 50% HP, and wall-safe stalking movement:
//     0. Vermilion Brush Sweep (Melee/Mid-Range Calligraphy Cleave): closes in toward hero, brief 0.55s telegraph, sweeps
//        his Vermilion Brush in a wide 125 deg arc (3.6 u radius, rollable) spawning cui_brush_slash_6f at Color.white
//        (14 fps, rotated to aim dir, YSort(_boss.pos.y) + 4) + cui_ink_burst_5f ink splatters, followed by a clear punish
//        window. In Phase 2, adds a swift second backhand sweep.
//     1. Calligraphy Ink-Seal Lines (Sequential Floor Seal Eruptions): plays cui_cast_6f and paints a line (P1: 4 seals)
//        or X-cross (P2: 5 seals) of restrained dark-crimson cui_seal_tell_6f calligraphy glyphs across the hall (0.90s
//        tell, Color(1,1,1,0.92f), NO red landing circle) that detonate sequentially (0.18s stagger) into tall
//        cui_seal_burst_6f vermilion-gold judgement pillars (64x72, base pivot 0.50/0.185, 12 fps, Color.white, scale 1.05).
//     2. Book-of-Death Talisman Decree (Sweeping Talisman Fan & Volley): plays cui_cast_6f and unleashes 2 (P1) / 3 (P2)
//        staggered fans of fluttering cui_talisman_proj_6f talisman projectiles (12 fps, Color.white, rotated to velocity,
//        cui_ink_burst_5f on hit) with clean weave gaps and a fair breathing cooldown.
namespace Hellord
{
    public partial class HellordGame
    {
        public bool IsJudgeCui => BossKind44 == 9;
        public bool JudgeCuiReworkActive => On2239 && IsJudgeCui && BossAlive && T2239.judgeCuiReworkOn;
        public bool JudgeCuiHold9 => JudgeCuiReworkActive && _jc9St != JcStCool;
        public float JudgeCuiWalkMul9 => _jc9St == JcStCool ? 0.96f : 0f;

        // ---------------- Boss 9 Telemetry ----------------
        public int jc9Moves, jc9BrushSweeps, jc9SealsErupted, jc9TalismanWaves, jc9SlashArcs;
        public readonly int[] jc9MoveCounts = new int[3];
        public float jc9Phase2T;
        public string jc9LastMove = "none";

        const int JcStCool = 0, JcStBrush = 1, JcStSeals = 2, JcStTalisman = 3;
        int _jc9St = JcStCool;
        int _jc9Sub;
        float _jc9T, _jc9SubT;
        int _jc9WavesLeft;
        int _jc9SweepsLeft;
        int _jc9LastMove = -1;
        readonly List<int> _jc9Bag = new List<int>(6);
        Vector2 _jc9AimDir = Vector2.down;
        int _jc9FanParity = 1;

        // --- Move 1: Sequential Calligraphy Ink-Seal Pillars ---
        class InkSeal9
        {
            public SpriteRenderer tellSr, burstSr;
            public Vector2 pos;
            public float t, tellDur, radius, dmg;
            public bool erupted, hitDone;
        }
        readonly List<InkSeal9> _jc9Seals = new List<InkSeal9>();

        // --- Move 0: Bespoke Vermilion Brush Slash Arc (one-shot, 6f @ 14 fps) ---
        class BrushSlashArc9 { public SpriteRenderer sr; public float t; }
        readonly List<BrushSlashArc9> _jc9Arcs = new List<BrushSlashArc9>();

        void ResetJudgeCui9()
        {
            CleanupJudgeCui9();
            _jc9St = JcStCool;
            _jc9Sub = 0;
            _jc9T = 0.90f;
            _jc9SubT = 0f;
            _jc9WavesLeft = 0;
            _jc9SweepsLeft = 0;
            _jc9LastMove = -1;
            _jc9FanParity = 1;
            _jc9Bag.Clear();
            jc9Moves = jc9BrushSweeps = jc9SealsErupted = jc9TalismanWaves = jc9SlashArcs = 0;
            for (int i = 0; i < 3; i++) jc9MoveCounts[i] = 0;
            jc9Phase2T = 0f;
            jc9LastMove = "none";
        }

        void CleanupJudgeCui9()
        {
            foreach (var s in _jc9Seals)
            {
                if (s.tellSr != null) Destroy(s.tellSr.gameObject);
                if (s.burstSr != null) Destroy(s.burstSr.gameObject);
            }
            _jc9Seals.Clear();
            foreach (var a in _jc9Arcs) if (a.sr != null) Destroy(a.sr.gameObject);
            _jc9Arcs.Clear();
            ClearJudgementHallRoom9();
        }

        // ---------------- Judge Cui frame-by-frame animation ----------------
        // idle 4f @6 | walk 6f @9 | brush 6f @11 (0-1 wind-up during tell, 2-5 sweeping brush cleave + recovery)
        // cast 6f @9.5 (ink-seal lines + talisman decree) | hurt 2f @10 (while idle/walk) | death 6f @8
        float _cui9Clock, _cui9HurtT, _cui9DeathT, _cui9StateT;
        int _cui9PrevSt = -1, _cui9PrevSub = -1;
        bool _cui9PrevHit;
        Vector2 _cui9PrevPos;
        bool _cui9Moving;
        public string cui9Anim = "none";
        public int cui9Frame = -1;

        static Sprite CuiPick9(Sprite[] fr, int f)
        {
            if (fr == null || fr.Length == 0) return null;
            return fr[Mathf.Clamp(f, 0, fr.Length - 1)];
        }

        void AnimateJudgeCui9(float dt, bool faceWest)
        {
            if (!IsJudgeCui || _bossBody == null || _boss == null) return;
            var idle = YamaArt9.CuiIdle();
            if (idle == null || idle.Length == 0) return;

            _cui9Clock += dt;
            _bossBody.transform.localScale = Vector3.one;
            _bossBody.transform.localRotation = Quaternion.identity;
            // Feet baseline pivot at y=1/64; offset matches Floor 7/8 boss ground placement cleanly.
            _bossBody.transform.localPosition = new Vector3(0f, -(0.40f - 1f / 64f) * 64f / HArt.PPU, 0f);

            bool dead = _boss.dying || !BossAlive;
            Sprite sp = null;
            if (dead)
            {
                var d = YamaArt9.CuiDeath();
                _cui9DeathT += dt;
                int f = Mathf.Min(5, Mathf.FloorToInt(_cui9DeathT * 8f));
                sp = CuiPick9(d, f); cui9Anim = "death"; cui9Frame = f;
            }
            else
            {
                _cui9DeathT = 0f;
                if (_jc9St != _cui9PrevSt || _jc9Sub != _cui9PrevSub) { _cui9StateT = 0f; _cui9PrevSt = _jc9St; _cui9PrevSub = _jc9Sub; }
                else _cui9StateT += dt;

                float moved = (_boss.pos - _cui9PrevPos).magnitude;
                _cui9PrevPos = _boss.pos;
                if (dt > 0f) _cui9Moving = moved / dt > 0.25f;

                bool hitNow = _boss.hitT > 0.08f;
                if (hitNow && !_cui9PrevHit && _jc9St == JcStCool) _cui9HurtT = 0.20f;
                _cui9PrevHit = hitNow;
                if (_cui9HurtT > 0f) _cui9HurtT -= dt;

                if (_jc9St == JcStBrush)
                {
                    if (_jc9Sub == 0)
                    {
                        int f = Mathf.FloorToInt(_cui9Clock * 9f) % 6;
                        sp = CuiPick9(YamaArt9.CuiWalk(), f); cui9Anim = "walk"; cui9Frame = f;
                    }
                    else
                    {
                        var b = YamaArt9.CuiBrush();
                        int f = (_jc9Sub == 1 || _jc9Sub == 3)
                            ? Mathf.Min(1, Mathf.FloorToInt(_cui9StateT * 3.6f))   // 0..1 brush wind-up during tell
                            : Mathf.Min(5, 2 + Mathf.FloorToInt(_cui9StateT * 11f)); // 2..5 brush slash + recovery @11fps
                        sp = CuiPick9(b, f); cui9Anim = "brush"; cui9Frame = f;
                    }
                }
                else if (_jc9St == JcStSeals || _jc9St == JcStTalisman)
                {
                    var c = YamaArt9.CuiCast();
                    int f = Mathf.FloorToInt(_cui9StateT * 9.5f) % 6;
                    sp = CuiPick9(c, f); cui9Anim = "cast"; cui9Frame = f;
                }
                else if (_cui9HurtT > 0f)
                {
                    int f = _cui9HurtT > 0.10f ? 0 : 1;
                    sp = CuiPick9(YamaArt9.CuiHurt(), f); cui9Anim = "hurt"; cui9Frame = f;
                }
                else if (_cui9Moving)
                {
                    int f = Mathf.FloorToInt(_cui9Clock * 9f) % 6;
                    sp = CuiPick9(YamaArt9.CuiWalk(), f); cui9Anim = "walk"; cui9Frame = f;
                }
                else
                {
                    int f = Mathf.FloorToInt(_cui9Clock * 6f) % 4;
                    sp = CuiPick9(idle, f); cui9Anim = "idle"; cui9Frame = f;
                }
            }

            if (sp != null) _bossBody.sprite = sp;
            _bossBody.flipX = faceWest;
            _bossBody.color = Color.white;
        }

        // ---------------- Boss 9 Helper Math ----------------
        float CuiDmg9(float mul) => BBulletDmg * T2239.bossDamageMul * (1f + T2239.floorBossDmgGrowth * FloorIdx) * mul;

        void ClampCuiPos9(ref Vector2 p, float pad = 0.65f)
        {
            Arena2239(out var lo, out var hi);
            p.x = Mathf.Clamp(p.x, lo.x + pad, hi.x - pad);
            p.y = Mathf.Clamp(p.y, lo.y + pad, hi.y - pad);
            KitClamp2155(ref p, 14);
        }

        void EnterCuiCool9(float extra = 0f)
        {
            _jc9St = JcStCool;
            _jc9Sub = 0;
            _jc9T = (_phase2 ? 1.08f : 1.38f) + extra;
        }

        int PickNextCuiMove9()
        {
            // Shuffle-bag over all 3 moves so every move shows up cleanly with zero back-to-back repeats
            if (_jc9Bag.Count == 0)
            {
                _jc9Bag.Add(0);
                _jc9Bag.Add(1);
                _jc9Bag.Add(2);
                for (int i = _jc9Bag.Count - 1; i > 0; i--)
                {
                    int j = Random.Range(0, i + 1);
                    int tmp = _jc9Bag[i]; _jc9Bag[i] = _jc9Bag[j]; _jc9Bag[j] = tmp;
                }
                if (_jc9LastMove >= 0 && _jc9Bag[0] == _jc9LastMove && _jc9Bag.Count > 1)
                {
                    int tmp = _jc9Bag[0]; _jc9Bag[0] = _jc9Bag[1]; _jc9Bag[1] = tmp;
                }
            }
            int pick = _jc9Bag[0];
            _jc9Bag.RemoveAt(0);
            _jc9LastMove = pick;
            return pick;
        }

        // ---------------- Main Update Loop ----------------
        void UpdateJudgeCui9(float dt)
        {
            UpdateInkSeals9(dt);
            UpdateBrushSlashArcs9(dt);

            if (!BossAlive) return;

            if (!_phase2 && _boss.hp <= _boss.maxHp * 0.50f)
            {
                _phase2 = true;
                jc9Phase2T = runTime;
                bp2239Phase2s++;
                SpawnInkBurst9(_boss.pos, 0.55f, 1.35f);
                HellordAudio.Play("boss_roar", 1.08f);
                ScreenShake.Add(2.0f, 0.22f);
                PostBanner("JUDGE CUI — PHASE 2", "VERMILION DECREE — DOUBLE SWEEPS AND X-CROSS SEALS", BannerKind.Danger);
            }

            if (_jc9St == JcStCool)
            {
                // Wall-safe stalking glide toward mid-close range
                Vector2 toH = _heroPos - _boss.pos;
                float dH = toH.magnitude;
                if (dH > 2.3f)
                {
                    Vector2 dir = toH / dH;
                    float spd = (_phase2 ? 2.50f : 2.10f);
                    _boss.pos += dir * (spd * dt);
                    ClampCuiPos9(ref _boss.pos, 0.70f);
                }
                _jc9T -= dt;
                if (_jc9T <= 0f) StartCuiMove9(PickNextCuiMove9());
                return;
            }

            if (_jc9St == JcStBrush) UpdateCuiBrush9(dt);
            else if (_jc9St == JcStSeals) UpdateCuiSeals9(dt);
            else if (_jc9St == JcStTalisman) UpdateCuiTalismans9(dt);
        }

        void StartCuiMove9(int move)
        {
            jc9Moves++;
            jc9MoveCounts[Mathf.Clamp(move, 0, 2)]++;
            bp2239Patterns++;

            if (move == 0)
            {
                // Move 0: Vermilion Brush Sweep (125 deg melee/mid-range cleave; P2 adds swift backhand sweep)
                _jc9St = JcStBrush;
                _jc9Sub = 0;
                _jc9SubT = 0.78f; // max close-in approach window
                _jc9SweepsLeft = _phase2 ? 2 : 1;
                jc9LastMove = "brush_sweep";
                bp2239Last = "cui_brush";
            }
            else if (move == 1)
            {
                // Move 1: Calligraphy Ink-Seal Lines (P1: 4-seal line, P2: 5-seal X-cross, sequential 0.18s stagger)
                _jc9St = JcStSeals;
                _jc9Sub = 0;
                _jc9SubT = 0.32f;
                jc9LastMove = "ink_seals";
                bp2239Last = "cui_seals";
            }
            else
            {
                // Move 2: Book-of-Death Talisman Decree (2 P1 / 3 P2 staggered talisman fans)
                _jc9St = JcStTalisman;
                _jc9Sub = 0;
                _jc9SubT = 0.40f;
                _jc9WavesLeft = _phase2 ? 3 : 2;
                _jc9FanParity = -_jc9FanParity;
                jc9LastMove = "talisman_decree";
                bp2239Last = "cui_talisman";
            }
        }

        // ---------------- Move 0: Vermilion Brush Sweep ----------------
        void ExecuteBrushSweep9(float brushRange, float halfArcDeg)
        {
            jc9BrushSweeps++;
            ScreenShake.Add(1.6f, 0.18f);
            HellordAudio.Play("boss_roar", 1.16f);

            // Bespoke vermilion brush slash arc at Color.white (14 fps, YSort(_boss.pos.y) + 4)
            SpawnBrushSlashArc9(DiyuBossB3Active55() ? DiyuBossB3CuiBrushTip55() + _jc9AimDir * 0.15f : _boss.pos + _jc9AimDir * 0.45f, _jc9AimDir); // HM-55: from the vermilion brush tip

            // Ink splatters at arc tips + forward center
            Vector2 leftTip = _boss.pos + Rot49(_jc9AimDir, halfArcDeg * 0.76f) * (brushRange * 0.78f);
            Vector2 rightTip = _boss.pos + Rot49(_jc9AimDir, -halfArcDeg * 0.76f) * (brushRange * 0.78f);
            Vector2 midTip = _boss.pos + _jc9AimDir * (brushRange * 0.84f);
            ClampCuiPos9(ref leftTip, 0.4f);
            ClampCuiPos9(ref rightTip, 0.4f);
            ClampCuiPos9(ref midTip, 0.4f);
            SpawnInkBurst9(leftTip, 0.30f, 0.92f);
            SpawnInkBurst9(rightTip, 0.30f, 0.92f);
            SpawnInkBurst9(midTip, 0.30f, 1.06f);

            // 125 deg melee arc damage check (rollable via i-frames)
            Vector2 toH = _heroPos - _boss.pos;
            float dH = toH.magnitude;
            if (mode == Mode.Play && dH <= brushRange + 0.32f &&
                (dH < 0.75f || Vector2.Angle(_jc9AimDir, toH) <= halfArcDeg))
            {
                HurtHero(CuiDmg9(1.15f), "cui_brush_sweep");
            }
        }

        void UpdateCuiBrush9(float dt)
        {
            const float brushRange = 3.6f;
            const float halfArcDeg = 62.5f; // 125 deg wide calligraphy cleave

            if (_jc9Sub == 0)
            {
                // Close in toward hero until within striking distance
                Vector2 toH = _heroPos - _boss.pos;
                float dH = toH.magnitude;
                _jc9SubT -= dt;
                if (dH > 2.95f && _jc9SubT > 0f)
                {
                    Vector2 dir = toH / Mathf.Max(0.01f, dH);
                    _boss.pos += dir * ((_phase2 ? 4.35f : 3.75f) * dt);
                    ClampCuiPos9(ref _boss.pos, 0.70f);
                    return;
                }
                _jc9AimDir = dH > 0.05f ? toH / dH : Vector2.down;
                float deg = Mathf.Atan2(_jc9AimDir.y, _jc9AimDir.x) * Mathf.Rad2Deg;
                float tell = 0.55f;
                Sign2239("cone", _boss.pos, deg, brushRange, tell);
                HellordAudio.Play("enemy_hit", 0.85f);
                _jc9Sub = 1;
                _jc9SubT = tell;
            }
            else if (_jc9Sub == 1)
            {
                _jc9SubT -= dt;
                if (_jc9SubT <= 0f)
                {
                    ExecuteBrushSweep9(brushRange, halfArcDeg);
                    _jc9SweepsLeft--;
                    if (_jc9SweepsLeft > 0)
                    {
                        // Phase 2 swift second backhand sweep
                        Vector2 toH = _heroPos - _boss.pos;
                        _jc9AimDir = toH.sqrMagnitude > 0.0025f ? toH.normalized : _jc9AimDir;
                        float deg = Mathf.Atan2(_jc9AimDir.y, _jc9AimDir.x) * Mathf.Rad2Deg;
                        float tell2 = 0.36f;
                        Sign2239("cone", _boss.pos, deg, brushRange, tell2);
                        _jc9Sub = 3;
                        _jc9SubT = tell2;
                    }
                    else
                    {
                        _jc9Sub = 2;
                        _jc9SubT = _phase2 ? 0.54f : 0.68f; // clear punish window
                    }
                }
            }
            else if (_jc9Sub == 3)
            {
                _jc9SubT -= dt;
                if (_jc9SubT <= 0f)
                {
                    ExecuteBrushSweep9(brushRange, halfArcDeg);
                    _jc9Sub = 2;
                    _jc9SubT = 0.62f; // punish window after P2 double sweep
                }
            }
            else
            {
                _jc9SubT -= dt;
                if (_jc9SubT <= 0f) EnterCuiCool9(0.18f);
            }
        }

        // ---------------- Move 1: Calligraphy Ink-Seal Lines ----------------
        void UpdateCuiSeals9(float dt)
        {
            if (_jc9Sub == 0)
            {
                _jc9SubT -= dt;
                if (_jc9SubT <= 0f)
                {
                    Arena2239(out var lo, out var hi);
                    Vector2 center = (lo + hi) * 0.5f;
                    var spots = new List<Vector2>(5);

                    Vector2 toH = _heroPos - _boss.pos;
                    Vector2 lineDir = toH.sqrMagnitude > 0.04f ? toH.normalized : Vector2.down;

                    if (!_phase2)
                    {
                        // Phase 1: 4-seal calligraphy line painted through hero's lane
                        Vector2 origin = _heroPos - lineDir * 2.25f;
                        for (int k = 0; k < 4; k++)
                        {
                            Vector2 p = origin + lineDir * (k * 1.65f);
                            p.x = Mathf.Clamp(p.x, lo.x + 1.35f, hi.x - 1.35f);
                            p.y = Mathf.Clamp(p.y, lo.y + 1.35f, hi.y - 1.35f);
                            KitClamp2155(ref p, 18);
                            spots.Add(p);
                        }
                    }
                    else
                    {
                        // Phase 2: 5-seal X-cross centered on hero's predicted lane
                        Vector2 xCenter = Vector2.Lerp(_heroPos + _heroVel37 * 0.30f, center, 0.22f);
                        xCenter.x = Mathf.Clamp(xCenter.x, lo.x + 2.4f, hi.x - 2.4f);
                        xCenter.y = Mathf.Clamp(xCenter.y, lo.y + 2.1f, hi.y - 2.1f);
                        KitClamp2155(ref xCenter, 18);
                        spots.Add(xCenter);
                        float arm = 2.05f;
                        Vector2[] diag = { new Vector2(1f, 0.72f).normalized, new Vector2(-1f, 0.72f).normalized, new Vector2(1f, -0.72f).normalized, new Vector2(-1f, -0.72f).normalized };
                        for (int k = 0; k < 4; k++)
                        {
                            Vector2 p = xCenter + diag[k] * arm;
                            p.x = Mathf.Clamp(p.x, lo.x + 1.35f, hi.x - 1.35f);
                            p.y = Mathf.Clamp(p.y, lo.y + 1.35f, hi.y - 1.35f);
                            KitClamp2155(ref p, 18);
                            spots.Add(p);
                        }
                    }

                    var tellFr = YamaArt9.SealTell();
                    const float baseTell = 0.90f;
                    const float stagger = 0.18f;
                    for (int k = 0; k < spots.Count; k++)
                    {
                        Vector2 sp = spots[k];
                        // Restrained dark-crimson calligraphy seal tell (NO red Sign2239 landing circle!)
                        SpriteRenderer tSr = null;
                        if (tellFr != null && tellFr.Length > 0)
                        {
                            tSr = NewSR("jc9_seal_tell", transform, tellFr[0], T2239.bossWarnOrder948);
                            tSr.transform.position = new Vector3(sp.x, sp.y, 0f);
                            tSr.transform.localScale = Vector3.one * 0.98f;
                            tSr.color = new Color(1f, 1f, 1f, 0.92f);
                        }
                        _jc9Seals.Add(new InkSeal9
                        {
                            tellSr = tSr,
                            burstSr = null,
                            pos = sp,
                            t = 0f,
                            tellDur = baseTell + k * stagger,
                            radius = 0.96f,
                            dmg = CuiDmg9(1.00f),
                            erupted = false,
                            hitDone = false
                        });
                    }

                    HellordAudio.Play("enemy_hit", 0.92f);
                    _jc9Sub = 1;
                    _jc9SubT = baseTell + (spots.Count - 1) * stagger + 0.45f;
                }
            }
            else
            {
                _jc9SubT -= dt;
                if (_jc9SubT <= 0f) EnterCuiCool9(0.24f);
            }
        }

        void UpdateInkSeals9(float dt)
        {
            var tellFr = YamaArt9.SealTell();
            var burstFr = YamaArt9.SealBurst();

            for (int i = _jc9Seals.Count - 1; i >= 0; i--)
            {
                var s = _jc9Seals[i];
                s.t += dt;
                if (!s.erupted)
                {
                    if (s.tellSr != null && tellFr != null && tellFr.Length > 0)
                    {
                        float p = Mathf.Clamp01(s.t / Mathf.Max(0.01f, s.tellDur));
                        int f = Mathf.Min(tellFr.Length - 1, Mathf.FloorToInt(s.t * 8f) % tellFr.Length);
                        s.tellSr.sprite = tellFr[f];
                        s.tellSr.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.76f, 0.92f, p));
                    }
                    if (s.t >= s.tellDur)
                    {
                        s.erupted = true;
                        s.t = 0f;
                        jc9SealsErupted++;
                        if (s.tellSr != null) { Destroy(s.tellSr.gameObject); s.tellSr = null; }
                        if (burstFr != null && burstFr.Length > 0)
                        {
                            s.burstSr = NewSR("jc9_seal_burst", transform, burstFr[0], YSort(s.pos.y) + 3);
                            s.burstSr.transform.position = new Vector3(s.pos.x, s.pos.y, 0f);
                            s.burstSr.transform.localScale = Vector3.one * 1.05f;
                            s.burstSr.color = Color.white;
                        }
                        SpawnInkBurst9(s.pos, 0.28f, 0.88f);
                        ScreenShake.Add(1.1f, 0.12f);
                        HellordAudio.Play("enemy_hit", 1.02f);

                        if (!s.hitDone && mode == Mode.Play && (_heroPos - s.pos).sqrMagnitude <= s.radius * s.radius)
                        {
                            s.hitDone = true;
                            HurtHero(s.dmg, "cui_ink_seal");
                        }
                    }
                }
                else
                {
                    // One-shot 6-frame pillar burst @ 12 fps (0.50s)
                    int f = Mathf.FloorToInt(s.t * 12f);
                    if (!s.hitDone && s.t < 0.22f && mode == Mode.Play && (_heroPos - s.pos).sqrMagnitude <= s.radius * s.radius)
                    {
                        s.hitDone = true;
                        HurtHero(s.dmg, "cui_ink_seal");
                    }
                    if (s.burstSr == null || burstFr == null || f >= burstFr.Length)
                    {
                        if (s.burstSr != null) Destroy(s.burstSr.gameObject);
                        _jc9Seals.RemoveAt(i);
                        continue;
                    }
                    s.burstSr.sprite = burstFr[f];
                }
            }
        }

        // ---------------- Move 2: Book-of-Death Talisman Decree ----------------
        void UpdateCuiTalismans9(float dt)
        {
            _jc9SubT -= dt;
            if (_jc9SubT > 0f) return;

            if (_jc9WavesLeft > 0)
            {
                _jc9WavesLeft--;
                jc9TalismanWaves++;

                Vector2 toH = _heroPos - _boss.pos;
                Vector2 aim = toH.sqrMagnitude > 0.0025f ? toH.normalized : Vector2.down;
                float spd = _phase2 ? 8.6f : 7.8f; // HM-55 timing pass (VH Dec 24: boss skill look too slow and weak): talisman fans were 4.65 / 4.15

                // Staggered sweeping talisman fan with generous weave gaps between bolts
                int count = _phase2 ? 7 : 6;
                float totalArc = _phase2 ? 114f : 100f;
                float step = totalArc / Mathf.Max(1, count - 1);
                float half = totalArc * 0.5f;
                float offset = _jc9FanParity * (step * 0.35f);

                for (int k = 0; k < count; k++)
                {
                    float deg = -half + k * step + offset;
                    Vector2 dir = Rot49(aim, deg).normalized;
                    FireTalisman9(DiyuBossB3Active55() ? DiyuBossB3CuiBook55(true) + dir * 0.15f : _boss.pos + dir * 0.65f, dir, spd, 0.21f, CuiDmg9(0.85f), true, 4.8f); // HM-55: from the raised open book
                }

                SpawnInkBurst9(DiyuBossB3Active55() ? DiyuBossB3CuiBook55(false) : _boss.pos + aim * 0.55f, DiyuBossB3Active55() ? 0f : 0.52f, 0.96f); // HM-55: burst at the raised book
                _jc9FanParity = -_jc9FanParity;
                HellordAudio.Play("enemy_hit", 1.12f);
                _jc9SubT = _phase2 ? 0.58f : 0.72f;
            }
            else
            {
                // Fair breathing cooldown after the talisman volley
                EnterCuiCool9(0.26f);
            }
        }

        // ---------------- Bespoke Vermilion Brush Slash Arc (one-shot, 6f @ 14 fps) ----------------
        void SpawnBrushSlashArc9(Vector2 pos, Vector2 dir)
        {
            var fr = YamaArt9.BrushSlash();
            if (fr == null || fr.Length == 0) return;
            if (dir.sqrMagnitude < 1e-5f) dir = Vector2.down;
            dir.Normalize();
            var sr = NewSR("jc9_brush_slash", transform, fr[0], YSort(_boss.pos.y) + 4);
            sr.transform.position = new Vector3(pos.x, pos.y, 0f);
            sr.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            sr.transform.localScale = Vector3.one * 1.0f;
            sr.color = Color.white;
            _jc9Arcs.Add(new BrushSlashArc9 { sr = sr, t = 0f });
            jc9SlashArcs++;
        }

        void UpdateBrushSlashArcs9(float dt)
        {
            var fr = YamaArt9.BrushSlash();
            for (int i = _jc9Arcs.Count - 1; i >= 0; i--)
            {
                var a = _jc9Arcs[i];
                a.t += dt;
                int f = Mathf.FloorToInt(a.t * 14f);
                if (a.sr == null || fr == null || f >= fr.Length)
                {
                    if (a.sr != null) Destroy(a.sr.gameObject);
                    _jc9Arcs.RemoveAt(i);
                    continue;
                }
                a.sr.sprite = fr[f];
            }
        }
    }
}
