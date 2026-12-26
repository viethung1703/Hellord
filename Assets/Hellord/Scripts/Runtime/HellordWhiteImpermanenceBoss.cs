using PixelFXPack;
using System.Collections.Generic;
using UnityEngine;

// Boss 8: White Impermanence (白无常 — Floor 8: Naihe Bridge / Ghost-Wind Hell)
// - Rendered with MoneyMaker's Option 4C PixelLab strips (64x64/cell, feet baseline y=62, 0 jitter, native 1x, 16 PPU, Endesga 32).
// - Distinct 3-move kit with melee pressure, fair cooldowns, Phase 2 at 50% HP, and wall-safe stalking movement:
//     0. Soul-Chain Lantern Whip (Melee/Mid-Range Sweep): closes in toward hero, brief 0.55s telegraph, whips iron chain &
//        palace lantern in a wide 120 deg arc (radius 3.5 u, rollable) spawning bai_chain_whip_6f at Color.white (14 fps) +
//        bai_wisp_burst_5f at arc tips, followed by a clear punish recovery window.
//     1. Ghost-Wind Cyclones (Drifting Floor Vortices): plays bai_cast_6f and spawns 3 (P1) / 4 (P2) restrained dark-teal
//        bai_wind_tell_6f swirls on the floor (0.95s tell, NO red landing circle) that erupt into slowly drifting bai_cyclone_6f
//        vortices (12 fps, Color.white, scale 1.05, lasting 2.8s) moving along curved paths clamped inside the room.
//     2. Spirit-Lantern Soul-Bell Spirals (Curving Dual-Spiral Projectiles): plays bai_cast_6f and releases 2 (P1) / 3 (P2)
//        waves of curving ghostly bai_soul_wisp_6f projectiles (12 fps, Color.white, continuously rotated to match velocity)
//        alternating CW and CCW spiral curve with wide weave lanes, followed by a clear breathing cooldown.
namespace Hellord
{
    public partial class HellordGame
    {
        public bool IsWhiteImpermanence => BossKind44 == 8;
        public bool WhiteImpermanenceReworkActive => On2239 && IsWhiteImpermanence && BossAlive && T2239.whiteImpermanenceReworkOn;
        public bool WhiteImpermanenceHold8 => WhiteImpermanenceReworkActive && _wi8St != WiStCool;
        public float WhiteImpermanenceWalkMul8 => _wi8St == WiStCool ? 0.96f : 0f;

        // ---------------- Boss 8 Telemetry ----------------
        public int wi8Moves, wi8Whips, wi8CyclonesErupted, wi8SpiralWaves, wi8WhipArcs;
        public readonly int[] wi8MoveCounts = new int[3];
        public float wi8Phase2T;
        public string wi8LastMove = "none";

        const int WiStCool = 0, WiStWhip = 1, WiStCyclone = 2, WiStSpirals = 3;
        int _wi8St = WiStCool;
        int _wi8Sub;
        float _wi8T, _wi8SubT;
        int _wi8WavesLeft;
        int _wi8LastMove = -1;
        readonly List<int> _wi8Bag = new List<int>(6);
        Vector2 _wi8AimDir = Vector2.down;
        float _wi8SpiralBaseDeg;
        int _wi8SpiralDir = 1;

        // --- Move 1: Drifting Ghost-Wind Cyclones ---
        class WindCyclone8
        {
            public SpriteRenderer tellSr, cycSr;
            public Vector2 pos, vel;
            public float curveDegPerSec;
            public float t, tellDur, cycDur, radius, dmg, tickCd;
            public bool erupted;
        }
        readonly List<WindCyclone8> _wi8Cyclones = new List<WindCyclone8>();

        // --- Move 0: Bespoke Soul-Chain Whip Arc (one-shot, 6f @ 14 fps) ---
        class ChainWhipArc8 { public SpriteRenderer sr; public float t; }
        readonly List<ChainWhipArc8> _wi8Arcs = new List<ChainWhipArc8>();

        void ResetWhiteImpermanence8()
        {
            CleanupWhiteImpermanence8();
            _wi8St = WiStCool;
            _wi8Sub = 0;
            _wi8T = 0.95f;
            _wi8SubT = 0f;
            _wi8WavesLeft = 0;
            _wi8LastMove = -1;
            _wi8SpiralDir = 1;
            _wi8Bag.Clear();
            wi8Moves = wi8Whips = wi8CyclonesErupted = wi8SpiralWaves = wi8WhipArcs = 0;
            for (int i = 0; i < 3; i++) wi8MoveCounts[i] = 0;
            wi8Phase2T = 0f;
            wi8LastMove = "none";
        }

        void CleanupWhiteImpermanence8()
        {
            foreach (var c in _wi8Cyclones)
            {
                if (c.tellSr != null) Destroy(c.tellSr.gameObject);
                if (c.cycSr != null) Destroy(c.cycSr.gameObject);
            }
            _wi8Cyclones.Clear();
            foreach (var a in _wi8Arcs) if (a.sr != null) Destroy(a.sr.gameObject);
            _wi8Arcs.Clear();
            ClearNaiheBridgeRoom8();
        }

        // ---------------- White Impermanence frame-by-frame animation ----------------
        // idle 4f @6 | walk 6f @9 | whip 6f @11 (0-1 wind-up during tell, 2-4 sweeping chain slash, 5 recovery)
        // cast 6f @9.5 (cyclones + lantern spirals) | hurt 2f @10 (while idle/walk) | death 6f @8
        float _bai8Clock, _bai8HurtT, _bai8DeathT, _bai8StateT;
        int _bai8PrevSt = -1, _bai8PrevSub = -1;
        bool _bai8PrevHit;
        Vector2 _bai8PrevPos;
        bool _bai8Moving;
        public string bai8Anim = "none";
        public int bai8Frame = -1;

        static Sprite BaiPick8(Sprite[] fr, int f)
        {
            if (fr == null || fr.Length == 0) return null;
            return fr[Mathf.Clamp(f, 0, fr.Length - 1)];
        }

        void AnimateWhiteImpermanence8(float dt, bool faceWest)
        {
            if (!IsWhiteImpermanence || _bossBody == null || _boss == null) return;
            var idle = NaiheArt8.BaiIdle();
            if (idle == null || idle.Length == 0) return;

            _bai8Clock += dt;
            _bossBody.transform.localScale = Vector3.one;
            _bossBody.transform.localRotation = Quaternion.identity;
            // Feet baseline pivot at y=1/64; offset matches Floor 7 Yaksha ground placement cleanly.
            _bossBody.transform.localPosition = new Vector3(0f, -(0.40f - 1f / 64f) * 64f / HArt.PPU, 0f);

            bool dead = _boss.dying || !BossAlive;
            Sprite sp = null;
            if (dead)
            {
                var d = NaiheArt8.BaiDeath();
                _bai8DeathT += dt;
                int f = Mathf.Min(5, Mathf.FloorToInt(_bai8DeathT * 8f));
                sp = BaiPick8(d, f); bai8Anim = "death"; bai8Frame = f;
            }
            else
            {
                _bai8DeathT = 0f;
                if (_wi8St != _bai8PrevSt || _wi8Sub != _bai8PrevSub) { _bai8StateT = 0f; _bai8PrevSt = _wi8St; _bai8PrevSub = _wi8Sub; }
                else _bai8StateT += dt;

                float moved = (_boss.pos - _bai8PrevPos).magnitude;
                _bai8PrevPos = _boss.pos;
                if (dt > 0f) _bai8Moving = moved / dt > 0.25f;

                bool hitNow = _boss.hitT > 0.08f;
                if (hitNow && !_bai8PrevHit && _wi8St == WiStCool) _bai8HurtT = 0.20f;
                _bai8PrevHit = hitNow;
                if (_bai8HurtT > 0f) _bai8HurtT -= dt;

                if (_wi8St == WiStWhip)
                {
                    if (_wi8Sub == 0)
                    {
                        int f = Mathf.FloorToInt(_bai8Clock * 9f) % 6;
                        sp = BaiPick8(NaiheArt8.BaiWalk(), f); bai8Anim = "walk"; bai8Frame = f;
                    }
                    else
                    {
                        var w = NaiheArt8.BaiWhip();
                        int f = _wi8Sub == 1
                            ? Mathf.Min(1, Mathf.FloorToInt(_bai8StateT * 3.6f))   // 0..1 wind-up during 0.55s tell
                            : Mathf.Min(5, 2 + Mathf.FloorToInt(_bai8StateT * 11f)); // 2..5 slash + recovery @11fps
                        sp = BaiPick8(w, f); bai8Anim = "whip"; bai8Frame = f;
                    }
                }
                else if (_wi8St == WiStCyclone || _wi8St == WiStSpirals)
                {
                    var c = NaiheArt8.BaiCast();
                    int f = Mathf.FloorToInt(_bai8StateT * 9.5f) % 6;
                    sp = BaiPick8(c, f); bai8Anim = "cast"; bai8Frame = f;
                }
                else if (_bai8HurtT > 0f)
                {
                    int f = _bai8HurtT > 0.10f ? 0 : 1;
                    sp = BaiPick8(NaiheArt8.BaiHurt(), f); bai8Anim = "hurt"; bai8Frame = f;
                }
                else if (_bai8Moving)
                {
                    int f = Mathf.FloorToInt(_bai8Clock * 9f) % 6;
                    sp = BaiPick8(NaiheArt8.BaiWalk(), f); bai8Anim = "walk"; bai8Frame = f;
                }
                else
                {
                    int f = Mathf.FloorToInt(_bai8Clock * 6f) % 4;
                    sp = BaiPick8(idle, f); bai8Anim = "idle"; bai8Frame = f;
                }
            }

            if (sp != null) _bossBody.sprite = sp;
            if (!dead) _bossBody.flipX = ((_wi8St == WiStWhip && _wi8Sub >= 1) || _wi8St == WiStCyclone || _wi8St == WiStSpirals) ? _wi8LockFaceWest : faceWest;
            _bossBody.color = (_boss.hitT > 0f && !dead) ? Color.white : (_phase2 && !dead ? new Color(0.94f, 1f, 1f, 1f) : Color.white);
        }

        // ---------------- Boss 8 Helper Math ----------------
        float BaiDmg8(float mul) => BBulletDmg * T2239.bossDamageMul * (1f + T2239.floorBossDmgGrowth * FloorIdx) * mul;

        void ClampBaiPos8(ref Vector2 p, float pad = 0.65f)
        {
            Arena2239(out var lo, out var hi);
            p.x = Mathf.Clamp(p.x, lo.x + pad, hi.x - pad);
            p.y = Mathf.Clamp(p.y, lo.y + pad, hi.y - pad);
            KitClamp2155(ref p, 14);
        }

        void EnterBaiCool8(float extra = 0f)
        {
            _wi8St = WiStCool;
            _wi8Sub = 0;
            _wi8T = ((_phase2 ? 1.10f : 1.40f) + extra) * T2239.wi8CoolMul;
        }

        int PickNextBaiMove8()
        {
            // Shuffle-bag over all 3 moves so every move shows up cleanly with zero back-to-back repeats
            if (_wi8Bag.Count == 0)
            {
                _wi8Bag.Add(0);
                _wi8Bag.Add(1);
                _wi8Bag.Add(2);
                for (int i = _wi8Bag.Count - 1; i > 0; i--)
                {
                    int j = Random.Range(0, i + 1);
                    int tmp = _wi8Bag[i]; _wi8Bag[i] = _wi8Bag[j]; _wi8Bag[j] = tmp;
                }
                if (_wi8LastMove >= 0 && _wi8Bag[0] == _wi8LastMove && _wi8Bag.Count > 1)
                {
                    int tmp = _wi8Bag[0]; _wi8Bag[0] = _wi8Bag[1]; _wi8Bag[1] = tmp;
                }
            }
            int pick = _wi8Bag[0];
            _wi8Bag.RemoveAt(0);
            _wi8LastMove = pick;
            return pick;
        }

        // ---------------- Main Update Loop ----------------
        void UpdateWhiteImpermanence8(float dt)
        {
            UpdateWindCyclones8(dt);
            UpdateChainWhipArcs8(dt);

            if (!BossAlive) return;

            if (!_phase2 && _boss.hp <= _boss.maxHp * 0.50f)
            {
                _phase2 = true;
                wi8Phase2T = runTime;
                bp2239Phase2s++;
                SpawnWispBurst8(_boss.pos, 0.55f, 1.35f);
                HellordAudio.Play("boss_roar", 1.10f);
                ScreenShake.Add(2.0f, 0.22f);
                PostBanner("WHITE IMPERMANENCE — PHASE 2", "GHOST-WINDS HOWL — FASTER WHIPS AND DUAL SPIRALS", BannerKind.Danger);
            }

            if (_wi8St == WiStCool)
            {
                // Wall-safe stalking glide toward mid-close range
                Vector2 toH = _heroPos - _boss.pos;
                float dH = toH.magnitude;
                if (dH > 2.3f)
                {
                    Vector2 dir = toH / dH;
                    float spd = (_phase2 ? 2.50f : 2.10f);
                    _boss.pos += dir * (spd * dt);
                    ClampBaiPos8(ref _boss.pos, 0.70f);
                }
                _wi8T -= dt;
                if (_wi8T <= 0f) StartBaiMove8(PickNextBaiMove8());
                return;
            }

            if (_wi8St == WiStWhip) UpdateBaiWhip8(dt);
            else if (_wi8St == WiStCyclone) UpdateBaiCyclones8(dt);
            else if (_wi8St == WiStSpirals) UpdateBaiSpirals8(dt);
        }

        bool _wi8LockFaceWest;
        void StartBaiMove8(int move)
        {
            wi8Moves++;
            _wi8LockFaceWest = (_heroPos.x < _boss.pos.x);
            wi8MoveCounts[Mathf.Clamp(move, 0, 2)]++;
            bp2239Patterns++;

            if (move == 0)
            {
                // Move 0: Soul-Chain Lantern Whip (melee/mid-range 120 deg sweep)
                _wi8St = WiStWhip;
                _wi8Sub = 0;
                _wi8SubT = 0.78f; // max close-in approach window
                wi8LastMove = "chain_whip";
                bp2239Last = "bai_whip";
            }
            else if (move == 1)
            {
                // Move 1: Ghost-Wind Cyclones (3 P1 / 4 P2 drifting floor vortices)
                _wi8St = WiStCyclone;
                _wi8Sub = 0;
                _wi8SubT = 0.35f;
                wi8LastMove = "ghost_cyclones";
                bp2239Last = "bai_cyclones";
            }
            else
            {
                // Move 2: Spirit-Lantern Soul-Bell Spirals (2 P1 / 3 P2 curving waves)
                _wi8St = WiStSpirals;
                _wi8Sub = 0;
                _wi8SubT = 0.42f;
                _wi8WavesLeft = (_phase2 ? 3 : 2) + T2239.wi8ExtraSpiralWaves;
                _wi8SpiralBaseDeg = Random.Range(0f, 360f);
                _wi8SpiralDir = -_wi8SpiralDir;
                wi8LastMove = "lantern_spirals";
                bp2239Last = "bai_spirals";
            }
        }

        // ---------------- Move 0: Soul-Chain Lantern Whip ----------------
        void UpdateBaiWhip8(float dt)
        {
            const float whipRange = 3.5f;
            const float halfArcDeg = 60f; // 120 deg wide sweep

            if (_wi8Sub == 0)
            {
                // Close in toward hero until within striking distance
                Vector2 toH = _heroPos - _boss.pos;
                float dH = toH.magnitude;
                _wi8SubT -= dt;
                if (dH > 2.85f && _wi8SubT > 0f)
                {
                    Vector2 dir = toH / Mathf.Max(0.01f, dH);
                    _boss.pos += dir * ((_phase2 ? 4.35f : 3.75f) * dt);
                    ClampBaiPos8(ref _boss.pos, 0.70f);
                    return;
                }
                // Lock aim & show brief 0.55s telegraph
                _wi8LockFaceWest = toH.x < 0f;
                if (DiyuBossB3Active55() && _bossBody != null) _bossBody.flipX = _wi8LockFaceWest;
                Vector2 whipTellOrg = DiyuBossB3Active55() ? DiyuBossB3BaiChainTip55() : _boss.pos; // HM-58: align chain-whip cone with whip tip
                Vector2 toWhip = _heroPos - whipTellOrg;
                _wi8AimDir = toWhip.sqrMagnitude > 0.0025f ? toWhip.normalized : (dH > 0.05f ? toH / dH : Vector2.down);
                float deg = Mathf.Atan2(_wi8AimDir.y, _wi8AimDir.x) * Mathf.Rad2Deg;
                float tell = 0.55f;
                /* HM-58 v7: no floor cone warning on Soul-Chain Lantern Whip */
                HellordAudio.Play("enemy_hit", 0.85f);
                _wi8Sub = 1;
                _wi8SubT = tell;
            }
            else if (_wi8Sub == 1)
            {
                _wi8SubT -= dt;
                if (_wi8SubT <= 0f)
                {
                    wi8Whips++;
                    ScreenShake.Add(1.6f, 0.18f);
                    HellordAudio.Play("boss_roar", 1.18f);

                    // Spawn bespoke molten-spectral chain-whip slash wave at Color.white (14 fps)
                    SpawnChainWhipArc8(DiyuBossB3Active55() ? DiyuBossB3BaiChainTip55() + _wi8AimDir * 0.15f : _boss.pos + _wi8AimDir * 0.45f, _wi8AimDir); // HM-55: from the chain-whip tip

                    // Wisp bursts at the two arc tips + forward center tip (HM-58: anchored to chain-whip origin)
                    Vector2 whipOrg = DiyuBossB3Active55() ? DiyuBossB3BaiChainTip55() : _boss.pos;
                    Vector2 leftTip = whipOrg + Rot49(_wi8AimDir, halfArcDeg * 0.78f) * (whipRange * 0.78f);
                    Vector2 rightTip = whipOrg + Rot49(_wi8AimDir, -halfArcDeg * 0.78f) * (whipRange * 0.78f);
                    Vector2 midTip = whipOrg + _wi8AimDir * (whipRange * 0.82f);
                    ClampBaiPos8(ref leftTip, 0.4f);
                    ClampBaiPos8(ref rightTip, 0.4f);
                    ClampBaiPos8(ref midTip, 0.4f);
                    SpawnWispBurst8(leftTip, 0.30f, 0.92f);
                    SpawnWispBurst8(rightTip, 0.30f, 0.92f);
                    SpawnWispBurst8(midTip, 0.30f, 1.05f);

                    // 120 deg melee arc damage check (rollable via i-frames)
                    Vector2 toH = _heroPos - _boss.pos;
                    float dH = toH.magnitude;
                    if (mode == Mode.Play && dH <= whipRange + 0.32f &&
                        (dH < 0.75f || Vector2.Angle(_wi8AimDir, toH) <= halfArcDeg))
                    {
                        HurtHero(BaiDmg8(1.15f), "bai_chain_whip");
                    }

                    _wi8Sub = 2;
                    _wi8SubT = _phase2 ? 0.56f : 0.70f; // clear punish recovery window
                }
            }
            else
            {
                _wi8SubT -= dt;
                if (_wi8SubT <= 0f) EnterBaiCool8(0.18f);
            }
        }

        // ---------------- Move 1: Ghost-Wind Cyclones ----------------
        void UpdateBaiCyclones8(float dt)
        {
            if (_wi8Sub == 0)
            {
                _wi8SubT -= dt;
                if (_wi8SubT <= 0f)
                {
                    int count = (_phase2 ? 4 : 3) + T2239.wi8ExtraCyclones;
                    float tellDur = 0.95f;
                    float cycDur = 2.8f;
                    float radius = 0.95f;

                    Arena2239(out var lo, out var hi);
                    var spots = new List<Vector2>(count);

                    // 1st cyclone leads near hero; rest spread cleanly across the bridge
                    Vector2 lead = _heroPos + _heroVel37 * 0.40f;
                    lead.x = Mathf.Clamp(lead.x, lo.x + 1.4f, hi.x - 1.4f);
                    lead.y = Mathf.Clamp(lead.y, lo.y + 1.4f, hi.y - 1.4f);
                    KitClamp2155(ref lead, 18);
                    spots.Add(lead);

                    for (int k = 1; k < count; k++)
                    {
                        Vector2 best = (lo + hi) * 0.5f;
                        for (int tries = 0; tries < 14; tries++)
                        {
                            Vector2 c = new Vector2(Random.Range(lo.x + 1.5f, hi.x - 1.5f), Random.Range(lo.y + 1.5f, hi.y - 1.5f));
                            KitClamp2155(ref c, 18);
                            bool farEnough = true;
                            for (int j = 0; j < spots.Count; j++)
                                if ((c - spots[j]).sqrMagnitude < 3.1f * 3.1f) { farEnough = false; break; }
                            if ((c - _boss.pos).sqrMagnitude < 1.8f * 1.8f) farEnough = false;
                            if (farEnough) { best = c; break; }
                        }
                        spots.Add(best);
                    }

                    var tellFr = NaiheArt8.WindTell();
                    for (int k = 0; k < spots.Count; k++)
                    {
                        Vector2 sp = spots[k];
                        // Restrained dark-teal floor tell (NO red Sign2239 landing circle!)
                        // HM-58 v7: no pre-eruption floor warning swirl on Ghost-Wind Cyclones
                        SpriteRenderer tSr = null;
                        // Pick a smooth curved drift vector
                        Vector2 toCenter = ((lo + hi) * 0.5f - sp);
                        Vector2 baseDir = toCenter.sqrMagnitude > 0.25f ? toCenter.normalized : Rot49(Vector2.right, k * 110f);
                        baseDir = Rot49(baseDir, Random.Range(-35f, 35f)).normalized;
                        float driftSpd = (_phase2 ? 2.15f : 1.75f) * T2239.wi8SpeedMul;
                        float curveSign = (k & 1) == 0 ? 1f : -1f;
                        _wi8Cyclones.Add(new WindCyclone8
                        {
                            tellSr = tSr,
                            cycSr = null,
                            pos = sp,
                            vel = baseDir * driftSpd,
                            curveDegPerSec = curveSign * Random.Range(26f, 40f),
                            t = 0f,
                            tellDur = tellDur,
                            cycDur = cycDur,
                            radius = radius,
                            dmg = BaiDmg8(0.85f),
                            tickCd = 0f,
                            erupted = false
                        });
                    }

                    HellordAudio.Play("enemy_hit", 0.90f);
                    _wi8Sub = 1;
                    _wi8SubT = tellDur + 0.55f;
                }
            }
            else
            {
                _wi8SubT -= dt;
                if (_wi8SubT <= 0f) EnterBaiCool8(0.28f);
            }
        }

        void UpdateWindCyclones8(float dt)
        {
            var tellFr = NaiheArt8.WindTell();
            var cycFr = NaiheArt8.Cyclone();
            Arena2239(out var lo, out var hi);

            for (int i = _wi8Cyclones.Count - 1; i >= 0; i--)
            {
                var c = _wi8Cyclones[i];
                c.t += dt;
                if (!c.erupted)
                {
                    if (c.tellSr != null && tellFr != null && tellFr.Length > 0)
                    {
                        float p = Mathf.Clamp01(c.t / c.tellDur);
                        int f = Mathf.FloorToInt(c.t * 8f) % tellFr.Length;
                        c.tellSr.sprite = tellFr[f];
                        c.tellSr.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.75f, 0.92f, p));
                    }
                    if (c.t >= c.tellDur)
                    {
                        c.erupted = true;
                        c.t = 0f;
                        wi8CyclonesErupted++;
                        if (c.tellSr != null) { Destroy(c.tellSr.gameObject); c.tellSr = null; }
                        if (cycFr != null && cycFr.Length > 0)
                        {
                            c.cycSr = NewSR("wi8_cyclone", transform, cycFr[0], YSort(c.pos.y) + 2);
                            c.cycSr.transform.position = new Vector3(c.pos.x, c.pos.y, 0f);
                            c.cycSr.transform.localScale = Vector3.one * 1.05f;
                            c.cycSr.color = Color.white;
                        }
                        SpawnWispBurst8(c.pos, 0.25f, 0.85f);
                        HellordAudio.Play("enemy_hit", 0.98f);
                    }
                }
                else
                {
                    // Drift along curved path, softly bouncing off arena walls so it stays inside the bridge
                    c.vel = Rot49(c.vel, c.curveDegPerSec * dt);
                    Vector2 next = c.pos + c.vel * dt;
                    if (next.x < lo.x + 1.0f || next.x > hi.x - 1.0f) { c.vel.x = -c.vel.x; next.x = Mathf.Clamp(next.x, lo.x + 1.0f, hi.x - 1.0f); }
                    if (next.y < lo.y + 1.0f || next.y > hi.y - 1.0f) { c.vel.y = -c.vel.y; next.y = Mathf.Clamp(next.y, lo.y + 1.0f, hi.y - 1.0f); }
                    KitClamp2155(ref next, 16);
                    c.pos = next;

                    if (c.cycSr != null && cycFr != null && cycFr.Length > 0)
                    {
                        int f = Mathf.FloorToInt(c.t * 12f) % cycFr.Length;
                        c.cycSr.sprite = cycFr[f];
                        c.cycSr.transform.position = new Vector3(c.pos.x, c.pos.y, 0f);
                        c.cycSr.sortingOrder = YSort(c.pos.y) + 2;
                        float fade = c.t > c.cycDur - 0.35f ? Mathf.Clamp01((c.cycDur - c.t) / 0.35f) : 1f;
                        c.cycSr.color = new Color(1f, 1f, 1f, fade);
                    }

                    c.tickCd -= dt;
                    if (c.tickCd <= 0f && mode == Mode.Play && (_heroPos - c.pos).sqrMagnitude <= c.radius * c.radius)
                    {
                        c.tickCd = 0.55f;
                        HurtHero(c.dmg, "bai_ghost_cyclone");
                    }

                    if (c.t >= c.cycDur)
                    {
                        if (c.cycSr != null) Destroy(c.cycSr.gameObject);
                        _wi8Cyclones.RemoveAt(i);
                    }
                }
            }
        }

        // ---------------- Move 2: Spirit-Lantern Soul-Bell Spirals ----------------
        void UpdateBaiSpirals8(float dt)
        {
            _wi8SubT -= dt;
            if (_wi8SubT > 0f) return;

            if (_wi8WavesLeft > 0)
            {
                _wi8WavesLeft--;
                wi8SpiralWaves++;
                // Dual-spiral curving soul wisps with 2 wide 54 deg opposite weave lanes, alternating CW/CCW
                int slots = 10 + T2239.wi8ExtraWisps;
                float stepDeg = 360f / slots;
                float gapA = _wi8SpiralBaseDeg;
                float gapB = _wi8SpiralBaseDeg + 180f;
                float spd = (_phase2 ? 8.2f : 7.4f) * T2239.wi8SpeedMul;
                float curveDeg = _wi8SpiralDir * (_phase2 ? 24f : 20f);

                for (int k = 0; k < slots; k++)
                {
                    float ang = _wi8SpiralBaseDeg + k * stepDeg;
                    float dA = Mathf.Abs(Mathf.DeltaAngle(ang, gapA));
                    float dB = Mathf.Abs(Mathf.DeltaAngle(ang, gapB));
                    if (dA < T2239.wi8GapHalfDeg || dB < T2239.wi8GapHalfDeg) continue; // wide weave lanes (HM-57: half-width tunable, was 27) // wide weave lanes

                    Vector2 dir = Rot49(Vector2.right, ang).normalized;
                    FireSoulWisp8(DiyuBossB3Active55() ? DiyuBossB3BaiMouth55(true) + dir * 0.15f : _boss.pos + dir * 0.65f, dir, spd, curveDeg, 0.21f, BaiDmg8(0.85f), true, 4.8f); // HM-55: from the open mouth
                }

                SpawnWispBurst8(DiyuBossB3Active55() ? DiyuBossB3BaiMouth55(false) : _boss.pos, 0.0f, 0.95f); // HM-55: burst at the open mouth
                _wi8SpiralBaseDeg += 42f;
                _wi8SpiralDir = -_wi8SpiralDir; // alternate CW / CCW each wave
                HellordAudio.Play("enemy_hit", 1.10f);
                _wi8SubT = _phase2 ? 0.62f : 0.74f;
            }
            else
            {
                // Clear breathing cooldown after the spiral sequence
                EnterBaiCool8(0.26f);
            }
        }

        // ---------------- Bespoke Soul-Chain Whip Arc (one-shot, 6f @ 14 fps) ----------------
        void SpawnChainWhipArc8(Vector2 pos, Vector2 dir)
        {
            var fr = NaiheArt8.ChainWhip();
            if (fr == null || fr.Length == 0) return;
            if (dir.sqrMagnitude < 1e-5f) dir = Vector2.down;
            dir.Normalize();
            var sr = NewSR("wi8_chain_whip", transform, fr[0], YSort(_boss.pos.y) + 4);
            sr.transform.position = new Vector3(pos.x, pos.y, 0f);
            sr.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            sr.transform.localScale = Vector3.one * 1.0f;
            sr.color = Color.white;
            _wi8Arcs.Add(new ChainWhipArc8 { sr = sr, t = 0f });
            wi8WhipArcs++;
        }

        void UpdateChainWhipArcs8(float dt)
        {
            var fr = NaiheArt8.ChainWhip();
            for (int i = _wi8Arcs.Count - 1; i >= 0; i--)
            {
                var a = _wi8Arcs[i];
                a.t += dt;
                int f = Mathf.FloorToInt(a.t * 14f);
                if (a.sr == null || fr == null || f >= fr.Length)
                {
                    if (a.sr != null) Destroy(a.sr.gameObject);
                    _wi8Arcs.RemoveAt(i);
                    continue;
                }
                a.sr.sprite = fr[f];
            }
        }
    }
}
