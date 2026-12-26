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
        public readonly int[] jc9MoveCounts = new int[4]; // HM-59: 4-skill rotation
        public float jc9Phase2T;
        public string jc9LastMove = "none";

        const int JcStCool = 0, JcStBrush = 1, JcStSeals = 2, JcStTalisman = 3; // HM-59: JcStRibbon = 4 (HellordJudgeCui59.cs)
        int _jc9St = JcStCool;
        int _jc9Sub;
        float _jc9T, _jc9SubT;
        int _jc9WavesLeft;
        int _jc9SweepsLeft;
        int _jc9BeatIdx;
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
            for (int i = 0; i < 4; i++) jc9MoveCounts[i] = 0;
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
            CleanupCui59(); // HM-59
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
                else if (_jc9St == JcStSeals || _jc9St == JcStTalisman || _jc9St == JcStRibbon)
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
            if (!dead) _bossBody.flipX = ((_jc9St == JcStBrush && _jc9Sub >= 1) || _jc9St == JcStSeals || _jc9St == JcStTalisman || _jc9St == JcStRibbon) ? _jc9LockFaceWest : faceWest;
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
            _jc9T = ((_phase2 ? 1.08f : 1.38f) + extra) * T2239.jc9CoolMul;
        }

        int PickNextCuiMove9()
        {
            // HM-59: shuffle-bag over all 4 moves so every move shows up cleanly with zero back-to-back repeats
            if (_jc9Bag.Count == 0)
            {
                _jc9Bag.Add(0);
                _jc9Bag.Add(1);
                _jc9Bag.Add(2);
                _jc9Bag.Add(3);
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
            UpdateCuiFx59(dt); // HM-59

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
            else if (_jc9St == JcStRibbon) UpdateCuiRibbon59(dt); // HM-59
        }

        bool _jc9LockFaceWest;
        void StartCuiMove9(int move)
        {
            jc9Moves++;
            _jc9LockFaceWest = (_heroPos.x < _boss.pos.x);
            jc9MoveCounts[Mathf.Clamp(move, 0, 3)]++;
            bp2239Patterns++;

            if (move == 0)
            {
                // Move 0: Crimson Verdict Cross-Slash (P1: 2-beat fan + cross-slash; P2: 3-beat execution combo)
                _jc9St = JcStBrush;
                _jc9Sub = 0;
                _jc9SubT = 0.56f; // brisk close-in approach
                _jc9SweepsLeft = _phase2 ? 3 : 2;
                _jc9BeatIdx = 0;
                jc9LastMove = "crimson_cross_slash";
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
            else if (move == 3)
            {
                StartCuiRibbon59(); // HM-59: Calligraphy Ribbon Sweep
            }
            else
            {
                // Move 2: Book-of-Death Talisman Decree (tightened 2 crisp staggered talisman fans)
                _jc9St = JcStTalisman;
                _jc9Sub = 0;
                _jc9SubT = 0.36f;
                _jc9WavesLeft = 2;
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

            // HM-59 v9: Crimson Verdict Cross-Slash combo (ReactionFX crimson cleave + razor-sharp white/gold/vermilion waves)
            CuiCastFlare59(Vector2.zero, 0f, false, Color.white);
            LaunchCrimsonSlashCombo59(_jc9BeatIdx++);

            // Ink splatters at arc tips + forward center (HM-58: anchored to vermilion brush tip)
            Vector2 brushOrg = DiyuBossB3Active55() ? DiyuBossB3CuiBrushTip55() : _boss.pos;
            Vector2 leftTip = brushOrg + Rot49(_jc9AimDir, halfArcDeg * 0.76f) * (brushRange * 0.78f);
            Vector2 rightTip = brushOrg + Rot49(_jc9AimDir, -halfArcDeg * 0.76f) * (brushRange * 0.78f);
            Vector2 midTip = brushOrg + _jc9AimDir * (brushRange * 0.84f);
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
                _jc9LockFaceWest = toH.x < 0f;
                if (DiyuBossB3Active55() && _bossBody != null) _bossBody.flipX = _jc9LockFaceWest;
                Vector2 brushTellOrg = DiyuBossB3Active55() ? DiyuBossB3CuiBrushTip55() : _boss.pos; // HM-58: align brush-sweep cone with brush tip
                Vector2 toBrush = _heroPos - brushTellOrg;
                _jc9AimDir = toBrush.sqrMagnitude > 0.0025f ? toBrush.normalized : (dH > 0.05f ? toH / dH : Vector2.down);
                float deg = Mathf.Atan2(_jc9AimDir.y, _jc9AimDir.x) * Mathf.Rad2Deg;
                float tell = 0.55f;
                /* HM-58 v7: no floor cone warning on Vermilion Brush Sweep */
                HellordAudio.Play("enemy_hit", 0.85f);
                _jc9Sub = 1;
                _jc9SubT = tell;
            }
            else if (_jc9Sub == 1)
            {
                CuiCastFlare59(CuiBrushTip59(), 0.55f - _jc9SubT, true, Cui9ColCrimson, 1.38f); // HM-59 v9: blazing vermilion-gold brush flare
                _jc9SubT -= dt;
                if (_jc9SubT <= 0f)
                {
                    ExecuteBrushSweep9(brushRange, halfArcDeg);
                    _jc9SweepsLeft--;
                    if (_jc9SweepsLeft > 0)
                    {
                        // Follow-up combo beat (keep facing locked through entire skill!)
                        Vector2 toH = _heroPos - _boss.pos;
                        Vector2 brushTellOrg2 = DiyuBossB3Active55() ? DiyuBossB3CuiBrushTip55() : _boss.pos; // HM-58: align 2nd sweep cone with brush tip
                        Vector2 toBrush2 = _heroPos - brushTellOrg2;
                        _jc9AimDir = toBrush2.sqrMagnitude > 0.0025f ? toBrush2.normalized : (toH.sqrMagnitude > 0.0025f ? toH.normalized : _jc9AimDir);
                        float deg = Mathf.Atan2(_jc9AimDir.y, _jc9AimDir.x) * Mathf.Rad2Deg;
                        float tell2 = 0.36f;
                        /* HM-58 v7: no floor cone warning on Vermilion Brush Sweep 2 */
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
                CuiCastFlare59(CuiBrushTip59(), 0.34f - _jc9SubT, true, Cui9ColCrimson, 1.30f); // HM-59 v9
                _jc9SubT -= dt;
                if (_jc9SubT <= 0f)
                {
                    ExecuteBrushSweep9(brushRange, halfArcDeg);
                    _jc9SweepsLeft--;
                    if (_jc9SweepsLeft > 0)
                    {
                        Vector2 toH = _heroPos - _boss.pos;
                        Vector2 brushTellOrg3 = DiyuBossB3Active55() ? DiyuBossB3CuiBrushTip55() : _boss.pos;
                        Vector2 toBrush3 = _heroPos - brushTellOrg3;
                        _jc9AimDir = toBrush3.sqrMagnitude > 0.0025f ? toBrush3.normalized : (toH.sqrMagnitude > 0.0025f ? toH.normalized : _jc9AimDir);
                        _jc9Sub = 3;
                        _jc9SubT = 0.32f;
                    }
                    else
                    {
                        _jc9Sub = 2;
                        _jc9SubT = _phase2 ? 0.52f : 0.60f;
                    }
                }
            }
            else
            {
                _jc9SubT -= dt;
                if (_jc9SubT <= 0f) EnterCuiCool9(0.18f);
            }
        }

        // ---------------- Move 1: Death Sentence — Falling Execution Blades (HM-59 v9) ----------------
        void UpdateCuiSeals9(float dt)
        {
            if (_jc9Sub == 0)
            {
                CuiCastFlare59(CuiBookPos59(), 0.34f - _jc9SubT, true, Cui9ColGold, 1.42f);
                _jc9SubT -= dt;
                if (_jc9SubT <= 0f)
                {
                    CuiCastFlare59(Vector2.zero, 0f, false, Color.white);
                    PixelParticles.Burst(Cui9GoldBurst(), CuiBookPos59());

                    Arena2239(out var lo, out var hi);
                    Vector2 center = (lo + hi) * 0.5f;
                    var spots = new List<Vector2>(6);

                    Vector2 toH = _heroPos - _boss.pos;
                    Vector2 lineDir = toH.sqrMagnitude > 0.04f ? toH.normalized : Vector2.down;

                    if (!_phase2)
                    {
                        // Phase 1: 4 falling spectral Judge Blades sweeping through the hero's lane
                        Vector2 origin = _heroPos - lineDir * 2.10f;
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
                        // Phase 2: 6 falling spectral Judge Blades (center + 5-point enclosing execution ring)
                        Vector2 xCenter = Vector2.Lerp(_heroPos + _heroVel37 * 0.28f, center, 0.20f);
                        xCenter.x = Mathf.Clamp(xCenter.x, lo.x + 2.4f, hi.x - 2.4f);
                        xCenter.y = Mathf.Clamp(xCenter.y, lo.y + 2.1f, hi.y - 2.1f);
                        KitClamp2155(ref xCenter, 18);
                        spots.Add(xCenter);
                        float arm = 2.25f;
                        float baseA = Random.Range(0f, 72f);
                        for (int k = 0; k < 5; k++)
                        {
                            float rad = (baseA + k * 72f) * Mathf.Deg2Rad;
                            Vector2 p = xCenter + new Vector2(Mathf.Cos(rad) * arm, Mathf.Sin(rad) * arm * 0.78f);
                            p.x = Mathf.Clamp(p.x, lo.x + 1.35f, hi.x - 1.35f);
                            p.y = Mathf.Clamp(p.y, lo.y + 1.35f, hi.y - 1.35f);
                            KitClamp2155(ref p, 18);
                            spots.Add(p);
                        }
                    }

                    var bladeFr = Jc9JudgeBlade();
                    float baseTell = _phase2 ? 0.68f : 0.74f;
                    float stagger  = _phase2 ? 0.16f : 0.20f;
                    for (int k = 0; k < spots.Count; k++)
                    {
                        Vector2 sp = spots[k];
                        // Aerial hovering spectral Judge Blade — ZERO floor warning indicators!
                        SpriteRenderer bSr = null;
                        if (bladeFr != null && bladeFr.Length > 0)
                        {
                            bSr = NewSR("jc9v9_judge_blade", transform, bladeFr[0], YSort(sp.y) + 14);
                            bSr.transform.position = new Vector3(sp.x, sp.y + 3.85f, 0f);
                            bSr.transform.localScale = new Vector3(1.12f, 0.15f, 1f);
                            bSr.color = Color.white;
                        }
                        _jc9Seals.Add(new InkSeal9
                        {
                            tellSr = bSr,
                            burstSr = null,
                            pos = sp,
                            t = 0f,
                            tellDur = baseTell + k * stagger,
                            radius = 1.15f,
                            dmg = CuiDmg9(1.05f),
                            erupted = false,
                            hitDone = false
                        });
                    }

                    HellordAudio.Play("boss_roar", 1.12f);
                    _jc9Sub = 1;
                    _jc9SubT = baseTell + (spots.Count - 1) * stagger + 0.42f;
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
            var bladeFr = Jc9JudgeBlade();
            var ringFr  = Jc9ImpactRing();
            const float hoverH = 3.85f;
            const float dropDur = 0.11f;

            for (int i = _jc9Seals.Count - 1; i >= 0; i--)
            {
                var s = _jc9Seals[i];
                s.t += dt;
                if (!s.erupted)
                {
                    float left = s.tellDur - s.t;
                    if (s.tellSr != null && bladeFr != null && bladeFr.Length > 0)
                    {
                        s.tellSr.sprite = bladeFr[Mathf.FloorToInt(s.t * 14f) % bladeFr.Length];
                        if (left > dropDur)
                        {
                            // Materialize + hover in the air, trembling right before the slam
                            float pop = Mathf.Clamp01(s.t / 0.14f);
                            float tremble = left < 0.28f ? Mathf.Sin(s.t * 68f) * 0.08f * (1f - (left - dropDur) / 0.17f) : 0f;
                            float bob = Mathf.Sin(s.t * 9f + i) * 0.12f;
                            s.tellSr.transform.position = new Vector3(s.pos.x + tremble, s.pos.y + hoverH + bob, 0f);
                            s.tellSr.transform.localScale = new Vector3(1.12f * Mathf.Lerp(0.4f, 1f, pop), 1.12f * pop, 1f);
                            s.tellSr.sortingOrder = YSort(s.pos.y) + 14;
                        }
                        else
                        {
                            // Blistering vertical slam straight into the marble floor!
                            float u = Mathf.Clamp01(1f - left / dropDur);
                            float y = Mathf.Lerp(s.pos.y + hoverH, s.pos.y, u * u);
                            s.tellSr.transform.position = new Vector3(s.pos.x, y, 0f);
                            s.tellSr.transform.localScale = new Vector3(0.88f, 1.38f, 1f);
                            s.tellSr.sortingOrder = YSort(s.pos.y) + 14;
                        }
                    }

                    if (s.t >= s.tellDur)
                    {
                        s.erupted = true;
                        s.t = 0f;
                        jc9SealsErupted++;

                        // Stick the execution blade upright into the floor briefly before shattering
                        if (s.tellSr != null)
                        {
                            s.tellSr.transform.position = new Vector3(s.pos.x, s.pos.y, 0f);
                            s.tellSr.transform.localScale = new Vector3(1.16f, 1.05f, 1f);
                            s.tellSr.sortingOrder = YSort(s.pos.y) + 6;
                        }
                        if (ringFr != null && ringFr.Length > 0)
                        {
                            s.burstSr = NewSR("jc9v9_impact_ring", transform, ringFr[0], YSort(s.pos.y) + 5);
                            s.burstSr.transform.position = new Vector3(s.pos.x, s.pos.y, 0f);
                            s.burstSr.transform.localScale = Vector3.one * 1.24f;
                            s.burstSr.color = Color.white;
                        }

                        PixelParticles.Burst(Cui9GoldBurst(), s.pos);
                        ReactionFX.FrostShatter(s.pos, 7, 16f, Cui9ColGold, YSort(s.pos.y) + 8);
                        ScreenShake.Add(1.45f, 0.13f);
                        HellordAudio.Play("enemy_hit", 1.08f);

                        if (!s.hitDone && mode == Mode.Play && (_heroPos - s.pos).sqrMagnitude <= s.radius * s.radius)
                        {
                            s.hitDone = true;
                            HurtHero(s.dmg, "cui_judge_blade");
                        }
                    }
                }
                else
                {
                    // Impact ring plays 6 frames @ 15 fps (0.40 s); embedded blade shatters cleanly at 0.26 s
                    if (!s.hitDone && s.t < 0.18f && mode == Mode.Play && (_heroPos - s.pos).sqrMagnitude <= s.radius * s.radius)
                    {
                        s.hitDone = true;
                        HurtHero(s.dmg, "cui_judge_blade");
                    }
                    if (s.tellSr != null)
                    {
                        if (s.t >= 0.26f)
                        {
                            ReactionFX.FrostShatter(s.pos + Vector2.up * 0.6f, 5, 11f, Cui9ColCrimson, YSort(s.pos.y) + 7);
                            Destroy(s.tellSr.gameObject);
                            s.tellSr = null;
                        }
                        else
                        {
                            float fade = 1f - Mathf.Clamp01((s.t - 0.14f) / 0.12f);
                            s.tellSr.color = new Color(1f, 1f, 1f, fade);
                        }
                    }
                    int f = Mathf.FloorToInt(s.t * 15f);
                    if (s.burstSr == null || ringFr == null || f >= ringFr.Length)
                    {
                        if (s.tellSr != null) { Destroy(s.tellSr.gameObject); s.tellSr = null; }
                        if (s.burstSr != null) Destroy(s.burstSr.gameObject);
                        _jc9Seals.RemoveAt(i);
                        continue;
                    }
                    s.burstSr.sprite = ringFr[f];
                }
            }
        }

        // ---------------- Move 2: Book-of-Death Talisman Decree ----------------
        void UpdateCuiTalismans9(float dt)
        {
            if (_jc9WavesLeft > 0 && _jc9SubT > 0f)
                CuiCastFlare59(CuiBookPos59(), 0.36f - _jc9SubT, true, Cui9ColGold, 1.22f);
            _jc9SubT -= dt;
            if (_jc9SubT > 0f) return;

            if (_jc9WavesLeft > 0)
            {
                CuiCastFlare59(Vector2.zero, 0f, false, Color.white);
                _jc9WavesLeft--;
                jc9TalismanWaves++;

                Vector2 toH = _heroPos - _boss.pos;
                Vector2 aim = toH.sqrMagnitude > 0.0025f ? toH.normalized : Vector2.down;
                float spd = (_phase2 ? 9.4f : 8.6f) * T2239.jc9SpeedMul;

                // Tightened sweeping talisman fan (1 of 4 skills; clears cleanly before next move)
                int count = _phase2 ? 7 : 5;
                float totalArc = _phase2 ? 108f : 88f;
                float step = totalArc / Mathf.Max(1, count - 1);
                float half = totalArc * 0.5f;
                float offset = _jc9FanParity * (step * 0.35f);

                for (int k = 0; k < count; k++)
                {
                    float deg = -half + k * step + offset;
                    Vector2 dir = Rot49(aim, deg).normalized;
                    FireTalisman9(DiyuBossB3Active55() ? DiyuBossB3CuiBook55(true) + dir * 0.15f : _boss.pos + dir * 0.65f, dir, spd, 0.21f, CuiDmg9(0.85f), true, 2.05f);
                }

                PixelParticles.Burst(Cui9GoldBurst(), CuiBookPos59());
                _jc9FanParity = -_jc9FanParity;
                HellordAudio.Play("enemy_hit", 1.12f);
                _jc9SubT = _phase2 ? 0.50f : 0.58f;
            }
            else
            {
                CuiCastFlare59(Vector2.zero, 0f, false, Color.white);
                EnterCuiCool9(0.24f);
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
