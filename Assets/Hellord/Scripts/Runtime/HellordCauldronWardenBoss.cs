using System.Collections.Generic;
using UnityEngine;

// Boss 7: The Cauldron Warden (油锅大厨魔 — Floor 7: Boiling Oil Cauldron Hell)
// - Rendered with MoneyMaker's horn-free PixelLab boss_cauldron_warden.png (64x64, native 1x, 16 PPU, Point filter, Endesga 32).
// - Distinct 3-move kit with melee/slam pressure, fair cooldowns (no nonstop shooting), Phase 2 at 50% HP, and wall-safe movement:
//     0. Heavy Ladle Cleave / Slam (Melee): closes in toward the player, telegraphs a wide 110 deg cone cleave (Sign2239("cone")),
//        slams down with a sizzling 3-puddle oil trench + melee cleave arc, followed by a clear punish recovery window.
//     1. Boiling Oil Geysers (Telegraphed Floor Zones): slams his skimmer onto the iron grate, lighting 4 (P1) / 6 (P2) subtle
//        bubbling amber floor rings (1 leading the player + arena spots) with a 1.0s (P1) / 0.9s (P2) tell before erupting.
//     2. Staggered Flaming Oil-Drop Rings (Distinct Bullet Pattern): spins his ladle to sling 2 (P1) / 3 (P2) staggered slow-to-fast
//        accelerating amber oil-droplet rings with 2 wide 52 deg weave lanes rotated each wave, followed by a breathing cooldown.
namespace Hellord
{
    public partial class HellordGame
    {
        public bool IsCauldronWarden => BossKind44 == 7;
        public bool CauldronWardenReworkActive => On2239 && IsCauldronWarden && BossAlive && T2239.cauldronWardenReworkOn;
        public bool CauldronWardenHold7 => CauldronWardenReworkActive && _cw7St != CwStCool;
        public float CauldronWardenWalkMul7 => _cw7St == CwStCool ? 0.92f : 0f;

        // ---------------- Boss 7 Telemetry ----------------
        public int cw7Moves, cw7Cleaves, cw7GeysersErupted, cw7RingWaves;
        public readonly int[] cw7MoveCounts = new int[3];
        public float cw7Phase2T;
        public string cw7LastMove = "none";

        const int CwStCool = 0, CwStCleave = 1, CwStGeyser = 2, CwStRings = 3;
        int _cw7St = CwStCool;
        int _cw7Sub;
        float _cw7T, _cw7SubT, _cw7AnimT;
        int _cw7WavesLeft;
        int _cw7LastMove = -1;
        readonly List<int> _cw7Bag = new List<int>(6);
        Vector2 _cw7AimDir = Vector2.down;
        float _cw7RingBaseDeg;

        // --- Move 1: Telegraphed Boiling Oil Geysers ---
        class OilGeyser7
        {
            public SpriteRenderer tellSr, eruptSr;
            public Vector2 pos;
            public float t, tellDur, eruptDur, radius, dmg;
            public bool erupted, hitHero;
        }
        readonly List<OilGeyser7> _cw7Geysers = new List<OilGeyser7>();

        // --- Move 2: Accelerating Oil-Drop Ring Bullets (slow-to-fast rhythm) ---
        class AccelOilDrop7
        {
            public EB49 b;
            public Vector2 dir;
            public float age, startSpd, endSpd, rampDur;
        }
        readonly List<AccelOilDrop7> _cw7AccelDrops = new List<AccelOilDrop7>();

        void ResetCauldronWarden7()
        {
            CleanupCauldronWarden7();
            _cw7St = CwStCool;
            _cw7Sub = 0;
            _cw7T = 0.95f;
            _cw7SubT = 0f;
            _cw7AnimT = 0f;
            _cw7WavesLeft = 0;
            _cw7LastMove = -1;
            _cw7Bag.Clear();
            cw7Moves = cw7Cleaves = cw7GeysersErupted = cw7RingWaves = 0;
            for (int i = 0; i < 3; i++) cw7MoveCounts[i] = 0;
            cw7Phase2T = 0f;
            cw7LastMove = "none";
        }

        void CleanupCauldronWarden7()
        {
            foreach (var g in _cw7Geysers)
            {
                if (g.tellSr != null) Destroy(g.tellSr.gameObject);
                if (g.eruptSr != null) Destroy(g.eruptSr.gameObject);
            }
            _cw7Geysers.Clear();
            _cw7AccelDrops.Clear();
            foreach (var a in _cw7Arcs) if (a.sr != null) Destroy(a.sr.gameObject);
            _cw7Arcs.Clear();
            ClearBoilingOilRoom7();
        }

        // ---------------- Oil-Cauldron Yaksha frame-by-frame animation ----------------
        // idle 4f @6 | walk 6f @9.5 | cleave 6f (0-1 wind-up during cone tell, 2-4 golden slash on impact, 5 recovery)
        // cast 6f @9.5 (geysers + oil-drop rings) | hurt 2f @10 (only while idle/walking) | death 6f @8
        float _yk7Clock, _yk7HurtT, _yk7DeathT, _yk7StateT;
        int _yk7PrevSt = -1, _yk7PrevSub = -1;
        bool _yk7PrevHit;
        Vector2 _yk7PrevPos;
        bool _yk7Moving;
        public string yk7Anim = "none";
        public int yk7Frame = -1;

        static Sprite YkPick7(Sprite[] fr, int f)
        {
            if (fr == null || fr.Length == 0) return null;
            return fr[Mathf.Clamp(f, 0, fr.Length - 1)];
        }

        void AnimateCauldronWarden7(float dt, bool faceWest)
        {
            if (!IsCauldronWarden || _bossBody == null || _boss == null) return;
            var idle = BoilingOilArt7.YakshaIdle();
            if (idle == null || idle.Length == 0)
            {
                var fr = BoilingOilArt7.Warden();
                if (fr != null && fr.Length > 0) _bossBody.sprite = fr[0];
                return;
            }
            _yk7Clock += dt;
            _bossBody.transform.localScale = Vector3.one;
            _bossBody.transform.localRotation = Quaternion.identity;
            // old Warden pivot sat 0.40 up the cell; the Yaksha pivot is on the feet baseline, so drop the body by the
            // same amount to keep the feet exactly where the previous Floor 7 boss stood (on its ground position).
            _bossBody.transform.localPosition = new Vector3(0f, -(0.40f - 1f / 64f) * 64f / HArt.PPU, 0f);

            bool dead = _boss.dying || !BossAlive;
            Sprite sp = null;
            if (dead)
            {
                var d = BoilingOilArt7.YakshaDeath();
                _yk7DeathT += dt;
                int f = Mathf.Min(5, Mathf.FloorToInt(_yk7DeathT * 8f));
                sp = YkPick7(d, f); yk7Anim = "death"; yk7Frame = f;
            }
            else
            {
                _yk7DeathT = 0f;
                if (_cw7St != _yk7PrevSt || _cw7Sub != _yk7PrevSub) { _yk7StateT = 0f; _yk7PrevSt = _cw7St; _yk7PrevSub = _cw7Sub; }
                else _yk7StateT += dt;

                float moved = (_boss.pos - _yk7PrevPos).magnitude;
                _yk7PrevPos = _boss.pos;
                if (dt > 0f) _yk7Moving = moved / dt > 0.25f;

                bool hit = _boss.hitT > 0f;
                bool attacking = _cw7St != CwStCool;
                if (hit && !_yk7PrevHit && !attacking) _yk7HurtT = 0.2f; // 2 frames @ 10 fps
                _yk7PrevHit = hit;
                if (attacking) _yk7HurtT = 0f;
                else if (_yk7HurtT > 0f) _yk7HurtT -= dt;

                if (_bossIntroT > 0f && !attacking)
                {
                    int f = Mathf.FloorToInt(_yk7Clock * 6f) % 4;
                    sp = YkPick7(idle, f); yk7Anim = "idle"; yk7Frame = f;
                }
                else if (_cw7St == CwStCleave)
                {
                    var c = BoilingOilArt7.YakshaCleave();
                    int f;
                    if (_cw7Sub == 0)
                    {
                        // closing in to cleave reach: stomping walk
                        f = Mathf.FloorToInt(_yk7Clock * 9.5f) % 6;
                        sp = YkPick7(BoilingOilArt7.YakshaWalk(), f); yk7Anim = "walk"; yk7Frame = f;
                    }
                    else if (_cw7Sub == 1)
                    {
                        // cone telegraph: overhead wind-up frames 0 -> 1
                        float tell = _phase2 ? 0.56f : 0.66f;
                        f = _yk7StateT < tell * 0.45f ? 0 : 1;
                        sp = YkPick7(c, f); yk7Anim = "cleave"; yk7Frame = f;
                    }
                    else
                    {
                        // impact: sweeping golden slash frames 2-4 (~11 fps), then frame 5 recovery
                        int k = Mathf.FloorToInt(_yk7StateT * 11f);
                        f = k < 3 ? 2 + k : 5;
                        sp = YkPick7(c, f); yk7Anim = "cleave"; yk7Frame = f;
                    }
                }
                else if (_cw7St == CwStGeyser || _cw7St == CwStRings)
                {
                    // pouring oil onto the floor, played from the start of the move, holds the last frame
                    var c = BoilingOilArt7.YakshaCast();
                    float t = _cw7St == CwStGeyser && _cw7Sub == 1 ? _yk7StateT + 0.36f : _yk7StateT;
                    int f = Mathf.Min(5, Mathf.FloorToInt(t * 9.5f));
                    sp = YkPick7(c, f); yk7Anim = "cast"; yk7Frame = f;
                }
                else if (_yk7HurtT > 0f)
                {
                    int f = _yk7HurtT > 0.1f ? 0 : 1;
                    sp = YkPick7(BoilingOilArt7.YakshaHurt(), f); yk7Anim = "hurt"; yk7Frame = f;
                }
                else if (_yk7Moving)
                {
                    int f = Mathf.FloorToInt(_yk7Clock * 9.5f) % 6;
                    sp = YkPick7(BoilingOilArt7.YakshaWalk(), f); yk7Anim = "walk"; yk7Frame = f;
                }
                else
                {
                    int f = Mathf.FloorToInt(_yk7Clock * 6f) % 4;
                    sp = YkPick7(idle, f); yk7Anim = "idle"; yk7Frame = f;
                }
            }
            if (sp != null) _bossBody.sprite = sp;
            if (!dead) _bossBody.flipX = ((_cw7St == CwStCleave && _cw7Sub >= 1) || _cw7St == CwStGeyser || _cw7St == CwStRings) ? _cw7LockFaceWest : faceWest;
        }
        int NextCauldronWardenMove7()
        {
            // HM-42 fix: fixed rotation cleave -> geysers -> oil-drop rings, so every move (incl. the geysers) reliably
            // shows within a few seconds and the cleave keeps melee pressure between the two ranged moves.
            {
                int nx = (_cw7LastMove + 1) % 3;
                if (_cw7LastMove < 0) nx = 0;
                _cw7LastMove = nx;
                return nx;
            }
            if (_cw7Bag.Count == 0)
            {
                var list = new List<int> { 0, 1, 2 };
                for (int i = list.Count - 1; i > 0; i--)
                {
                    int j = Random.Range(0, i + 1);
                    int tmp = list[i]; list[i] = list[j]; list[j] = tmp;
                }
                if (list[0] == _cw7LastMove)
                {
                    int tmp = list[0]; list[0] = list[1]; list[1] = tmp;
                }
                _cw7Bag.AddRange(list);
            }
            int pick = _cw7Bag[0];
            _cw7Bag.RemoveAt(0);
            _cw7LastMove = pick;
            return pick;
        }

        float WardenDmg7(float mul = 1f)
        {
            return 12f * mul * (1f + HellordTuning.I.floorBossDmgGrowth * FloorIdx);
        }

        // ---------------- Main Boss 7 Update ----------------
        void UpdateCauldronWarden7(float dt)
        {
            if (!BossAlive) { CleanupCauldronWarden7(); return; }
            UpdateSigns2239(dt);
            UpdateWardenGeysers7(dt);
            UpdateAccelOilDrops7(dt);
            UpdateOilCleaveArcs7(dt);

            if (!_phase2 && _boss.maxHp > 0f && _boss.hp <= _boss.maxHp * 0.5f)
            {
                _phase2 = true;
                cw7Phase2T = Mathf.Max(0.01f, runTime - _bossSpawnT);
                SpawnOilSplash7(_boss.pos, 0.55f, 1.35f);
                HellordAudio.Play("oxhead_phase_change");
            }

            // Keep Cauldron Warden strictly inside the walkable boss arena (never stuck on walls)
            Arena2239(out var alo, out var ahi);
            ClampWardenPos7(alo, ahi);

            if (_cw7St == CwStCool)
            {
                // Stalk the hero around the arena (HM-42 fix: the old mid-range branch steered toward the arena CENTRE,
                // which parked the boss on the centre ring while the hero fought at mid range)
                StalkWarden7(dt, alo, ahi, _phase2 ? 2.75f : 2.35f, 3.0f);

                _cw7T -= dt;
                if (_cw7T <= 0f && _bossIntroT <= 0f)
                {
                    int mv = NextCauldronWardenMove7();
                    StartCauldronWardenMove7(mv, alo, ahi);
                }
                return;
            }

            if (_cw7St == CwStCleave) StepWardenCleave7(dt, alo, ahi);
            else if (_cw7St == CwStGeyser) StepWardenGeyser7(dt, alo, ahi);
            else if (_cw7St == CwStRings) { StepWardenRings7(dt); StalkWarden7(dt, alo, ahi, 0.95f, 3.4f); } // keep drifting while slinging rings, never frozen
            if (_cw7St == CwStGeyser && _cw7Sub == 1) StalkWarden7(dt, alo, ahi, 0.9f, 3.4f);

            ClampWardenPos7(alo, ahi);
            _bossRoot.position = _boss.pos;
        }

        float _cw7OrbitSign = 1f, _cw7OrbitT;
        /// <summary>Walk toward the hero, easing into a slow orbit at ~keepDist so the Warden keeps pressure and never stands still.</summary>
        void StalkWarden7(float dt, Vector2 alo, Vector2 ahi, float spd, float keepDist)
        {
            _cw7OrbitT -= dt;
            if (_cw7OrbitT <= 0f) { _cw7OrbitT = Random.Range(2.2f, 3.6f); if (Random.value < 0.5f) _cw7OrbitSign = -_cw7OrbitSign; }
            Vector2 toH = _heroPos - _boss.pos;
            float dH = toH.magnitude;
            Vector2 dir = dH > 0.05f ? toH / dH : Vector2.down;
            Vector2 tang = new Vector2(-dir.y, dir.x) * _cw7OrbitSign;
            Vector2 move;
            if (dH > keepDist + 0.6f) move = (dir + tang * 0.35f).normalized;          // close the gap
            else if (dH < keepDist - 0.9f) move = (-dir * 0.55f + tang * 0.85f).normalized; // back off a little, circling
            else move = (tang + dir * 0.18f).normalized;                              // circle the hero at melee-threat range
            Vector2 next = _boss.pos + move * spd * dt;
            // wall avoidance: if the step gets clamped, flip the orbit so the boss slides along instead of pinning on a wall
            Vector2 cl = next; cl.x = Mathf.Clamp(cl.x, alo.x + 1.15f, ahi.x - 1.15f); cl.y = Mathf.Clamp(cl.y, alo.y + 1.05f, ahi.y - 1.05f); KitClamp2155(ref cl, 20);
            if ((cl - next).sqrMagnitude > 1e-6f) _cw7OrbitSign = -_cw7OrbitSign;
            _boss.pos = cl;
            _bossRoot.position = _boss.pos;
        }

        void ClampWardenPos7(Vector2 alo, Vector2 ahi)
        {
            _boss.pos.x = Mathf.Clamp(_boss.pos.x, alo.x + 1.15f, ahi.x - 1.15f);
            _boss.pos.y = Mathf.Clamp(_boss.pos.y, alo.y + 1.05f, ahi.y - 1.05f);
            KitClamp2155(ref _boss.pos, 20);
        }

        void EnterWardenCool7(float extra = 0f)
        {
            _cw7St = CwStCool;
            _cw7Sub = 0;
            _cw7T = ((_phase2 ? Random.Range(0.95f, 1.30f) : Random.Range(1.20f, 1.60f)) + extra) * T2239.cw7CoolMul;
        }

        bool _cw7LockFaceWest;
        void StartCauldronWardenMove7(int mv, Vector2 alo, Vector2 ahi)
        {
            cw7Moves++;
            _cw7LockFaceWest = (_heroPos.x < _boss.pos.x);
            cw7MoveCounts[mv]++;
            _cw7Sub = 0;
            _cw7SubT = 0f;

            if (mv == 0)
            {
                // Move 0: Heavy Ladle Cleave / Slam (Melee)
                cw7LastMove = "ladle_cleave";
                _cw7St = CwStCleave;
                _cw7SubT = 0.72f; // Max approach window before planting feet to cleave
                return;
            }

            if (mv == 1)
            {
                // Move 1: Boiling Oil Geysers (Telegraphed Floor Zones)
                cw7LastMove = "oil_geysers";
                _cw7St = CwStGeyser;
                _cw7SubT = 0.36f; // Lift ladle before slamming grate
                return;
            }

            // Move 2: Staggered Flaming Oil-Drop Rings
            cw7LastMove = "oil_drop_rings";
            _cw7St = CwStRings;
            _cw7WavesLeft = _phase2 ? 3 : 2;
            _cw7SubT = 0.42f; // Spin-up tell
            Vector2 toH = _heroPos - _boss.pos;
            _cw7RingBaseDeg = Mathf.Atan2(toH.y, toH.x) * Mathf.Rad2Deg;
        }

        // ---------------- Move 0: Heavy Ladle Cleave / Slam ----------------
        void StepWardenCleave7(float dt, Vector2 alo, Vector2 ahi)
        {
            if (_cw7Sub == 0)
            {
                // Close in toward hero until within melee cleave reach (~3.0 u) or timeout
                Vector2 toH = _heroPos - _boss.pos;
                float dH = toH.magnitude;
                if (dH > 0.05f)
                {
                    _boss.pos += (toH / dH) * ((_phase2 ? 5.2f : 4.5f) * dt);
                    ClampWardenPos7(alo, ahi);
                }
                _cw7SubT -= dt;
                if (dH <= 2.95f || _cw7SubT <= 0f)
                {
                    // HM-58 v2: anchor ground cleave cone cleanly to Yaksha's centered stance/ground pivot (matches melee hitbox & feels balanced, never lopsided at the off-center weapon stop)
                    _cw7AimDir = dH > 0.05f ? toH / dH : Vector2.down;
                    _cw7LockFaceWest = _cw7AimDir.x < 0f;
                    if (DiyuBossB2Active54() && _bossBody != null) _bossBody.flipX = _cw7LockFaceWest;
                    Vector2 cleaveOrg = _boss.pos + Vector2.up * 0.45f;
                    float deg = Mathf.Atan2(_cw7AimDir.y, _cw7AimDir.x) * Mathf.Rad2Deg;
                    float tell = _phase2 ? 0.56f : 0.66f;
                    /* HM-58 v7: no floor cone warning on Heavy Ladle Cleave */
                    _cw7Sub = 1;
                    _cw7SubT = tell;
                }
            }
            else if (_cw7Sub == 1)
            {
                // Telegraph wind-up before heavy bronze ladle slam
                _cw7SubT -= dt;
                if (_cw7SubT <= 0f)
                {
                    cw7Cleaves++;
                    HellordAudio.Play("enemy_hit", 0.65f);

                    // Melee arc hit check (radius 3.35 u, +-58 deg cone — cleanly rollable)
                    Vector2 toH = _heroPos - _boss.pos;
                    float dH = toH.magnitude;
                    if (mode == Mode.Play && dH <= 3.35f)
                    {
                        float dot = dH > 0.05f ? Vector2.Dot(toH / dH, _cw7AimDir) : 1f;
                        if (dot >= 0.53f || dH <= 1.25f)
                            HurtHero(WardenDmg7(1.25f), "warden_ladle_cleave");
                    }

                    // Molten-oil crescent slash wave right inside the balanced cleave cone (HM-58 v2)
                    SpawnOilCleaveArc7(_boss.pos + Vector2.up * 0.45f + _cw7AimDir * 0.85f, _cw7AimDir);

                    // Sizzling 3-puddle oil trench + splashes along the cleave arc
                    for (int k = -1; k <= 1; k++)
                    {
                        Vector2 d = Rot49(_cw7AimDir, k * 34f).normalized;
                        Vector2 p = _boss.pos + d * 2.15f;
                        SpawnOilSplash7(p, 0.25f, 1.05f);
                        SpawnOilPuddle7(p, 0.90f, 3.0f, WardenDmg7(0.45f));
                    }

                    // Recovery window so player can punish the heavy slam
                    _cw7Sub = 2;
                    _cw7SubT = _phase2 ? 0.55f : 0.70f;
                }
            }
            else
            {
                _cw7SubT -= dt;
                if (_cw7SubT <= 0f) EnterWardenCool7(0.10f);
            }
        }

        // ---------------- Move 1: Boiling Oil Geysers ----------------
        void StepWardenGeyser7(float dt, Vector2 alo, Vector2 ahi)
        {
            if (_cw7Sub == 0)
            {
                _cw7SubT -= dt;
                if (_cw7SubT <= 0f)
                {
                    // Slam skimmer on grate and summon 4 (P1) / 6 (P2) telegraphed bubbling geysers
                    HellordAudio.Play("enemy_hit", 0.72f);
                    SpawnOilSplash7(_boss.pos, 0.2f, 0.95f);
                    int count = _phase2 ? 6 : 4;
                    float tellDur = _phase2 ? 0.80f : 0.90f; // HM-54 timing pass: was 0.92 / 1.05 s, still a readable tell
                    var spots = new List<Vector2>(count);

                    // Spot 0: near/leading the hero
                    Vector2 lead = _heroPos + new Vector2(Random.Range(-0.55f, 0.55f), Random.Range(-0.55f, 0.55f));
                    lead.x = Mathf.Clamp(lead.x, alo.x + 1.1f, ahi.x - 1.1f);
                    lead.y = Mathf.Clamp(lead.y, alo.y + 1.0f, ahi.y - 1.0f);
                    KitClamp2155(ref lead, 18);
                    spots.Add(lead);

                    // Remaining spots: well-spaced across the arena so there are always clear safe paths
                    for (int k = 1; k < count; k++)
                    {
                        Vector2 pick = (alo + ahi) * 0.5f;
                        for (int tries = 0; tries < 14; tries++)
                        {
                            Vector2 cand = new Vector2(
                                Random.Range(alo.x + 1.3f, ahi.x - 1.3f),
                                Random.Range(alo.y + 1.2f, ahi.y - 1.2f));
                            KitClamp2155(ref cand, 20);
                            bool farEnough = true;
                            for (int j = 0; j < spots.Count; j++)
                                if ((spots[j] - cand).sqrMagnitude < 2.6f * 2.6f) { farEnough = false; break; }
                            if (farEnough) { pick = cand; break; }
                        }
                        spots.Add(pick);
                    }

                    var tellFr = BoilingOilArt7.GeyserTell();
                    for (int i = 0; i < spots.Count; i++)
                    {
                        Vector2 spPos = spots[i];
                        // HM-42 FX: no pink warn_landing ellipse on top; the bespoke dark bubbling oil seepage tell is the warning
                        // HM-58 v7: no pre-eruption floor warning ring on Boiling Oil Geysers
                        SpriteRenderer tsr = null;
                        _cw7Geysers.Add(new OilGeyser7
                        {
                            tellSr = tsr, eruptSr = null, pos = spPos,
                            t = 0f, tellDur = tellDur, eruptDur = 8f / 12f,
                            radius = 1.12f, dmg = WardenDmg7(1.05f), erupted = false, hitHero = false
                        });
                    }

                    _cw7Sub = 1;
                    _cw7SubT = 0.58f; // Brief hold after grate slam
                }
            }
            else
            {
                _cw7SubT -= dt;
                if (_cw7SubT <= 0f) EnterWardenCool7(0.25f);
            }
        }

        void UpdateWardenGeysers7(float dt)
        {
            var tellFr = BoilingOilArt7.GeyserTell();
            var eruptFr = BoilingOilArt7.GeyserErupt();
            var eruptFx = Db2FxOn54() ? Db2FxGeyserErupt54() : null; // HM-54: stronger Yaksha geyser eruption
            if (eruptFx != null && eruptFx.Length > 0) eruptFr = eruptFx;

            for (int i = _cw7Geysers.Count - 1; i >= 0; i--)
            {
                var g = _cw7Geysers[i];
                g.t += dt;
                if (!g.erupted)
                {
                    if (g.tellSr != null && tellFr != null && tellFr.Length > 0)
                    {
                        int f = Mathf.Clamp(Mathf.FloorToInt((g.t / g.tellDur) * tellFr.Length), 0, tellFr.Length - 1);
                        g.tellSr.sprite = tellFr[f];
                        float pulse = 0.78f + 0.18f * Mathf.Clamp01(g.t / g.tellDur); // subtle ramp 0.78 -> 0.96, untinted bespoke art
                        g.tellSr.color = new Color(1f, 1f, 1f, pulse);
                    }
                    if (g.t >= g.tellDur)
                    {
                        g.erupted = true;
                        g.t = 0f;
                        cw7GeysersErupted++;
                        if (g.tellSr != null) { Destroy(g.tellSr.gameObject); g.tellSr = null; }
                        if (eruptFr != null && eruptFr.Length > 0)
                        {
                            g.eruptSr = NewSR("cw7_geyser_erupt", transform, eruptFr[0], YSort(g.pos.y) + 2);
                            if (eruptFr == eruptFx) Db2FxShade54(g.eruptSr, 7, 0.05f, 0.8f, 18f);
                            g.eruptSr.transform.position = new Vector3(g.pos.x, g.pos.y, 0f);
                            g.eruptSr.transform.localScale = Vector3.one * 1.15f;
                            g.eruptSr.color = Color.white;
                        }
                        SpawnOilPuddle7(g.pos, 0.86f, 2.3f, WardenDmg7(0.40f));
                        HellordAudio.Play("enemy_hit", 0.88f);
                    }
                }
                else
                {
                    if (g.eruptSr != null && eruptFr != null && eruptFr.Length > 0)
                    {
                        int f = Mathf.Clamp(Mathf.FloorToInt((g.t / g.eruptDur) * eruptFr.Length), 0, eruptFr.Length - 1);
                        g.eruptSr.sprite = eruptFr[f];
                    }
                    if (!g.hitHero && g.t <= 0.24f && mode == Mode.Play)
                    {
                        if ((_heroPos - g.pos).sqrMagnitude <= g.radius * g.radius)
                        {
                            g.hitHero = true;
                            HurtHero(g.dmg, "warden_oil_geyser");
                        }
                    }
                    if (g.t >= g.eruptDur)
                    {
                        if (g.eruptSr != null) Destroy(g.eruptSr.gameObject);
                        _cw7Geysers.RemoveAt(i);
                    }
                }
            }
        }

        // ---------------- Move 2: Staggered Flaming Oil-Drop Rings ----------------
        void StepWardenRings7(float dt)
        {
            _cw7SubT -= dt;
            if (_cw7SubT > 0f) return;

            if (_cw7WavesLeft > 0)
            {
                _cw7WavesLeft--;
                cw7RingWaves++;
                // 10 droplets around 360 deg with 2 wide 52 deg opposite weave corridors, rotated each wave
                int slots = 12;
                float stepDeg = 360f / slots;
                float gapA = _cw7RingBaseDeg;
                float gapB = _cw7RingBaseDeg + 180f;
                for (int k = 0; k < slots; k++)
                {
                    float ang = _cw7RingBaseDeg + k * stepDeg;
                    float dA = Mathf.Abs(Mathf.DeltaAngle(ang, gapA));
                    float dB = Mathf.Abs(Mathf.DeltaAngle(ang, gapB));
                    if (dA < 26f || dB < 26f) continue; // Clean weave lanes

                    Vector2 dir = Rot49(Vector2.right, ang).normalized;
                    // HM-42 fix: Fire49 applies the Gungeon-feel slow (x0.72) and the old ramp only overwrote velocity for 0.85 s,
                    // after which drops crawled at ~1.8 u/s and looked stalled. Now the ramp owns the speed for the drop's whole life.
                    float startSpd = 5.4f * T2239.cw7SpeedMul;
                    float endSpd = (_phase2 ? 8.6f : 8.0f) * T2239.cw7SpeedMul;
                    Vector2 ringOrigin = DiyuBossB2Active54() ? DiyuBossB2YakshaLadleCast54(true) : _boss.pos; // HM-54: forward ladle bowl
                    var b = FireOilDrop7(ringOrigin + dir * 0.40f, dir, startSpd, 0.22f, WardenDmg7(0.85f), true, 4.8f);
                    if (b != null)
                    {
                        _cw7AccelDrops.Add(new AccelOilDrop7
                        {
                            b = b, dir = dir, age = 0f, startSpd = startSpd, endSpd = endSpd, rampDur = 0.45f
                        });
                        b.v = dir * startSpd; b.drag1998 = 0f;
                    }
                }
                _cw7RingBaseDeg += 48f; // Rotate weave lanes cleanly for next staggered ring
                HellordAudio.Play("enemy_hit", 1.06f);
                _cw7SubT = _phase2 ? 0.40f : 0.46f;
            }
            else
            {
                // Clear breathing cooldown after the ring sequence
                EnterWardenCool7(0.20f);
            }
        }

        // ---------------- Bespoke molten-oil cleave arc (one-shot, 6f @ 14 fps) ----------------
        class OilCleaveArc7 { public SpriteRenderer sr; public float t; public Sprite[] fr; }
        readonly List<OilCleaveArc7> _cw7Arcs = new List<OilCleaveArc7>();

        void SpawnOilCleaveArc7(Vector2 pos, Vector2 dir)
        {
            var fr = BoilingOilArt7.CleaveArc();
            var arcFx = Db2FxOn54() ? Db2FxCleaveArc54() : null; // HM-54: stronger Yaksha ladle cleave arc
            if (arcFx != null && arcFx.Length > 0) fr = arcFx;
            if (fr == null || fr.Length == 0) return;
            if (dir.sqrMagnitude < 1e-5f) dir = Vector2.down;
            dir.Normalize();
            var sr = NewSR("cw7_cleave_arc", transform, fr[0], YSort(_boss.pos.y) + 4);
            sr.transform.position = new Vector3(pos.x, pos.y, 0f);
            sr.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            sr.transform.localScale = Vector3.one * 0.95f;
            sr.color = Color.white;
            if (fr == arcFx) Db2FxShade54(sr, 7, 0.05f);
            _cw7Arcs.Add(new OilCleaveArc7 { sr = sr, t = 0f, fr = fr });
            cw7CleaveArcs++;
        }

        void UpdateOilCleaveArcs7(float dt)
        {
            var frDefault = BoilingOilArt7.CleaveArc();
            for (int i = _cw7Arcs.Count - 1; i >= 0; i--)
            {
                var a = _cw7Arcs[i];
                var fr = a.fr ?? frDefault;
                a.t += dt;
                int f = Mathf.FloorToInt(a.t * (a.fr != null ? 18f : 14f));
                if (a.sr == null || fr == null || f >= fr.Length)
                {
                    if (a.sr != null) Destroy(a.sr.gameObject);
                    _cw7Arcs.RemoveAt(i);
                    continue;
                }
                a.sr.sprite = fr[f];
            }
        }
        public int cw7CleaveArcs;

        void UpdateAccelOilDrops7(float dt)
        {
            for (int i = _cw7AccelDrops.Count - 1; i >= 0; i--)
            {
                var d = _cw7AccelDrops[i];
                if (d.b == null || !d.b.alive) { _cw7AccelDrops.RemoveAt(i); continue; }
                d.age += dt;
                float u = Mathf.Clamp01(d.age / d.rampDur);
                // Smooth slow-to-fast quadratic acceleration
                float spd = Mathf.Lerp(d.startSpd, d.endSpd, u * u);
                if (d.b.v.sqrMagnitude > 1e-4f) d.dir = d.b.v.normalized; // follow bounces
                d.b.v = d.dir * spd;
                d.b.drag1998 = 0f;
            }
        }
    }
}
