using PixelFXPack;
using System.Collections.Generic;
using UnityEngine;

// Boss 10: King Wheel-Turner (转轮王 — Floor 10: Wheel of Reincarnation / Samsara Hall / 六道轮回殿)
// - Rendered with MoneyMaker's 2D (Bloated/Rotting Relic Sovereign) PixelLab strips (64x64/cell, feet baseline y=62,
//   0 jitter, native 1x, 16 PPU, Endesga 32, Color.white).
// - Completely distinct 3-move kit with melee pressure, fair recovery cooldowns, Phase 2 at 50% HP, and clean
//   arena-clamped movement so he never gets stuck:
//     0. Relic Staff Cleave (Melee Lunge + Arc Slash): closes distance toward the player, brief 0.52s cone telegraph,
//        lunges forward slightly, plays zhuanlun_attack_6f, and spawns zhuanlun_staff_cleave_6f (14 fps, pivot 0.30/0.50,
//        oriented toward player, Color.white, YSort + 4) for a sweeping 120 deg melee arc hit (rollable). Phase 2 adds
//        a swift follow-up cleave.
//     1. Blood-Dharma Boomerang Wheel: plays zhuanlun_cast_6f, hurls a large spinning zhuanlun_wheel_spin_6f wheel
//        (14 fps loop, Color.white) that curves outward along a wide lateral arc toward the player, briefly hovers and
//        spins at the apex, then curves back along the opposite arc to King Wheel-Turner (hitting on both outbound and
//        return paths, rollable). Phase 2 hurls two staggered wheels with opposite curve bows.
//     2. Six-Paths Gore Eruption: plays zhuanlun_cast_6f, places 6 restrained zhuanlun_karma_ring_4f ground telegraphs
//        (8 fps, Color(1,1,1,0.92f), NO harsh red circle) in a Six-Paths wheel ring around the arena, then erupts
//        zhuanlun_gore_burst_6f pillars (64x72, base pivot 0.50/0.185, 12 fps, Color.white) sequentially around the
//        6 spokes while releasing a small ring of slow, readable zhuanlun_karma_orb_4f projectiles from the center.
namespace Hellord
{
    public partial class HellordGame
    {
        public bool IsKingWheelTurner => BossKind44 == 10;
        public bool ZhuanlunReworkActive => On2239 && IsKingWheelTurner && BossAlive && T2239.zhuanlunReworkOn;
        public bool ZhuanlunHold10 => ZhuanlunReworkActive && _zl10St != ZlStCool;
        public float ZhuanlunWalkMul10 => _zl10St == ZlStCool ? 0.94f : 0f;

        // ---------------- Boss 10 Telemetry ----------------
        public int zl10Moves, zl10Cleaves, zl10WheelsThrown, zl10GorePillars, zl10OrbRings;
        public readonly int[] zl10MoveCounts = new int[3];
        public float zl10Phase2T;
        public string zl10LastMove = "none";

        const int ZlStCool = 0, ZlStCleave = 1, ZlStWheel = 2, ZlStErupt = 3;
        int _zl10St = ZlStCool;
        int _zl10Sub;
        float _zl10T, _zl10SubT;
        int _zl10CleavesLeft;
        int _zl10WheelsLeft;
        int _zl10WheelSign = 1;
        int _zl10LastMove = -1;
        readonly List<int> _zl10Bag = new List<int>(6);
        Vector2 _zl10AimDir = Vector2.down;

        // --- Move 0: Bespoke Relic Staff Cleave Arc (one-shot, 6f @ 14 fps) ---
        class StaffCleaveArc10 { public SpriteRenderer sr; public float t; }
        readonly List<StaffCleaveArc10> _zl10Arcs = new List<StaffCleaveArc10>();

        // --- Move 1: Curving Blood-Dharma Boomerang Wheel (6f @ 14 fps loop) ---
        class BoomerangWheel10
        {
            public SpriteRenderer sr;
            public Vector2 start, apex, pos;
            public float bowSign, t, outDur, hoverDur, retDur, hitCd, dmg, hitRadius;
        }
        readonly List<BoomerangWheel10> _zl10Wheels = new List<BoomerangWheel10>();

        // --- Move 2: Sequential Six-Paths Karma Ring + Gore Burst Pillars ---
        class GoreSpoke10
        {
            public SpriteRenderer ringSr, burstSr;
            public Vector2 pos;
            public float t, tellDur, radius, dmg;
            public bool erupted, hitDone;
        }
        readonly List<GoreSpoke10> _zl10Spokes = new List<GoreSpoke10>();

        void ResetZhuanlun10()
        {
            CleanupZhuanlun10();
            _zl10St = ZlStCool;
            _zl10Sub = 0;
            _zl10T = 0.90f;
            _zl10SubT = 0f;
            _zl10CleavesLeft = 0;
            _zl10WheelsLeft = 0;
            _zl10WheelSign = 1;
            _zl10LastMove = -1;
            _zl10Bag.Clear();
            zl10Moves = zl10Cleaves = zl10WheelsThrown = zl10GorePillars = zl10OrbRings = 0;
            for (int i = 0; i < 3; i++) zl10MoveCounts[i] = 0;
            zl10Phase2T = 0f;
            zl10LastMove = "none";
        }

        void CleanupZhuanlun10()
        {
            foreach (var a in _zl10Arcs) if (a.sr != null) Destroy(a.sr.gameObject);
            _zl10Arcs.Clear();
            foreach (var w in _zl10Wheels) if (w.sr != null) Destroy(w.sr.gameObject);
            _zl10Wheels.Clear();
            foreach (var s in _zl10Spokes)
            {
                if (s.ringSr != null) Destroy(s.ringSr.gameObject);
                if (s.burstSr != null) Destroy(s.burstSr.gameObject);
            }
            _zl10Spokes.Clear();
            ClearSamsaraHallRoom10();
        }

        // ---------------- King Wheel-Turner (2D) frame-by-frame animation ----------------
        // idle 4f @6 | walk 6f @8.5 | attack 6f @11 (0-1 wind-up, 2-5 cleave + recovery)
        // cast 6f @10 | hurt 2f @10 | death 6f @8
        float _zl10Clock, _zl10HurtT, _zl10DeathT, _zl10StateT;
        int _zl10PrevSt = -1, _zl10PrevSub = -1;
        bool _zl10PrevHit;
        Vector2 _zl10PrevPos;
        bool _zl10Moving;
        public string zl10Anim = "none";
        public int zl10Frame = -1;

        static Sprite ZlPick10(Sprite[] fr, int f)
        {
            if (fr == null || fr.Length == 0) return null;
            return fr[Mathf.Clamp(f, 0, fr.Length - 1)];
        }

        void AnimateZhuanlun10(float dt, bool faceWest)
        {
            if (!IsKingWheelTurner || _bossBody == null || _boss == null) return;
            var idle = SamsaraArt10.ZhuanlunIdle();
            if (idle == null || idle.Length == 0) return;

            _zl10Clock += dt;
            // HM-59: VH "the king wheel is too small, make it bigger like other bosses". 64 px strips -> 1.5x (~96 px tall,
            // matching the 112 px Diyu bosses). 1.5x stays crisp: the 2x camera zoom turns each art pixel into 3 screen px.
            _bossBody.transform.localScale = Vector3.one * ZlScale59;
            _bossBody.transform.localRotation = Quaternion.identity;
            _bossBody.transform.localPosition = new Vector3(0f, -(0.40f - 1f / 64f) * 64f / HArt.PPU, 0f); // unchanged: feet stay planted, body grows upward from the pivot

            bool dead = _boss.dying || !BossAlive;
            Sprite sp = null;
            if (dead)
            {
                var d = SamsaraArt10.ZhuanlunDeath();
                _zl10DeathT += dt;
                int f = Mathf.Min(5, Mathf.FloorToInt(_zl10DeathT * 8f));
                sp = ZlPick10(d, f); zl10Anim = "death"; zl10Frame = f;
            }
            else
            {
                _zl10DeathT = 0f;
                if (_zl10St != _zl10PrevSt || _zl10Sub != _zl10PrevSub) { _zl10StateT = 0f; _zl10PrevSt = _zl10St; _zl10PrevSub = _zl10Sub; }
                else _zl10StateT += dt;

                float moved = (_boss.pos - _zl10PrevPos).magnitude;
                _zl10PrevPos = _boss.pos;
                if (dt > 0f) _zl10Moving = moved / dt > 0.25f;

                bool hitNow = _boss.hitT > 0.08f;
                if (hitNow && !_zl10PrevHit && _zl10St == ZlStCool) _zl10HurtT = 0.20f;
                _zl10PrevHit = hitNow;
                if (_zl10HurtT > 0f) _zl10HurtT -= dt;

                if (_zl10St == ZlStCleave)
                {
                    if (_zl10Sub == 0)
                    {
                        int f = Mathf.FloorToInt(_zl10Clock * 8.5f) % 6;
                        sp = ZlPick10(SamsaraArt10.ZhuanlunWalk(), f); zl10Anim = "walk"; zl10Frame = f;
                    }
                    else
                    {
                        var atk = SamsaraArt10.ZhuanlunAttack();
                        int f = (_zl10Sub == 1 || _zl10Sub == 3)
                            ? Mathf.Min(1, Mathf.FloorToInt(_zl10StateT * 3.8f))
                            : Mathf.Min(5, 2 + Mathf.FloorToInt(_zl10StateT * 11f));
                        sp = ZlPick10(atk, f); zl10Anim = "attack"; zl10Frame = f;
                    }
                }
                else if (_zl10St == ZlStWheel || _zl10St == ZlStErupt)
                {
                    var c = SamsaraArt10.ZhuanlunCast();
                    int f = Mathf.FloorToInt(_zl10StateT * 10f) % 6;
                    sp = ZlPick10(c, f); zl10Anim = "cast"; zl10Frame = f;
                }
                else if (_zl10HurtT > 0f)
                {
                    int f = _zl10HurtT > 0.10f ? 0 : 1;
                    sp = ZlPick10(SamsaraArt10.ZhuanlunHurt(), f); zl10Anim = "hurt"; zl10Frame = f;
                }
                else if (_zl10Moving)
                {
                    int f = Mathf.FloorToInt(_zl10Clock * 8.5f) % 6;
                    sp = ZlPick10(SamsaraArt10.ZhuanlunWalk(), f); zl10Anim = "walk"; zl10Frame = f;
                }
                else
                {
                    int f = Mathf.FloorToInt(_zl10Clock * 6f) % 4;
                    sp = ZlPick10(idle, f); zl10Anim = "idle"; zl10Frame = f;
                }
            }

            if (sp != null) _bossBody.sprite = sp;
            if (!dead) _bossBody.flipX = ((_zl10St == ZlStCleave && _zl10Sub >= 1) || _zl10St == ZlStWheel || _zl10St == ZlStErupt) ? _zl10LockFaceWest : faceWest;
            _bossBody.color = Color.white;
        }

        // ---------------- HM-59 scale alignment ----------------
        public const float ZlScale59 = 1.5f;
        // Old 64 px sheets draw with a -1.5375 u local offset; scaling around the sprite pivot moves the drawn body.
        // Drawn feet shift by (1 - scale) * offset. Skills are lifted by the same amount so they stay on the body.
        static float ZlFxLift59 => 0f; // feet offset unchanged, pivot is at the feet -> no extra lift
        /// <summary>Held dharma wheel beside the body (cast frames: wheel centre ~ (52, 22) px from cell left/top, mirrored by facing).</summary>
        Vector2 ZlWheelHand59(Vector2 dir)
        {
            bool west = _bossBody != null && _bossBody.flipX;
            float side = west ? -1f : 1f;
            // wheel centre is ~20 px right and ~40 px above the feet on the 64 px cell
            Vector2 off = new Vector2(side * 20f / HArt.PPU, 40f / HArt.PPU) * ZlScale59;
            float baseOff = -(0.40f - 1f / 64f) * 64f / HArt.PPU; // same feet offset as the body sprite
            return _boss.pos + off + Vector2.up * baseOff;
        }

        // ---------------- Boss 10 Helpers ----------------
        float ZlDmg10(float mul) => BBulletDmg * T2239.bossDamageMul * (1f + T2239.floorBossDmgGrowth * FloorIdx) * mul;

        void ClampZlPos10(ref Vector2 p, float pad = 0.72f)
        {
            Arena2239(out var lo, out var hi);
            p.x = Mathf.Clamp(p.x, lo.x + pad, hi.x - pad);
            p.y = Mathf.Clamp(p.y, lo.y + pad, hi.y - pad);
            KitClamp2155(ref p, 14);
        }

        void EnterZlCool10(float extra = 0f)
        {
            _zl10St = ZlStCool;
            _zl10Sub = 0;
            _zl10T = ((_phase2 ? 1.12f : 1.42f) + extra) * T2239.zl10CoolMul;
        }

        int PickNextZlMove10()
        {
            if (_zl10Bag.Count == 0)
            {
                _zl10Bag.Add(0);
                _zl10Bag.Add(1);
                _zl10Bag.Add(2);
                for (int i = _zl10Bag.Count - 1; i > 0; i--)
                {
                    int j = Random.Range(0, i + 1);
                    int tmp = _zl10Bag[i]; _zl10Bag[i] = _zl10Bag[j]; _zl10Bag[j] = tmp;
                }
                if (_zl10LastMove >= 0 && _zl10Bag[0] == _zl10LastMove && _zl10Bag.Count > 1)
                {
                    int tmp = _zl10Bag[0]; _zl10Bag[0] = _zl10Bag[1]; _zl10Bag[1] = tmp;
                }
            }
            int pick = _zl10Bag[0];
            _zl10Bag.RemoveAt(0);
            _zl10LastMove = pick;
            return pick;
        }

        // ---------------- Main Update Loop ----------------
        void UpdateZhuanlun10(float dt)
        {
            UpdateStaffCleaveArcs10(dt);
            UpdateBoomerangWheels10(dt);
            UpdateGoreSpokes10(dt);

            if (!BossAlive) return;

            if (!_phase2 && _boss.hp <= _boss.maxHp * 0.50f)
            {
                _phase2 = true;
                zl10Phase2T = runTime;
                bp2239Phase2s++;
                SpawnMiniGorePop10(_boss.pos, 1.10f, 12f);
                HellordAudio.Play("boss_roar", 0.96f);
                ScreenShake.Add(2.2f, 0.24f);
                PostBanner("KING WHEEL-TURNER — PHASE 2", "BLOOD-DHARMA TURNS — TWIN WHEELS AND DOUBLE CLEAVES", BannerKind.Danger);
            }

            if (_zl10St == ZlStCool)
            {
                // Wall-safe lumbering stalk toward mid-close pressure range
                Vector2 toH = _heroPos - _boss.pos;
                float dH = toH.magnitude;
                if (dH > 2.4f)
                {
                    Vector2 dir = toH / dH;
                    float spd = (_phase2 ? 2.45f : 2.05f);
                    _boss.pos += dir * (spd * dt);
                    ClampZlPos10(ref _boss.pos, 0.72f);
                }
                _zl10T -= dt;
                if (_zl10T <= 0f) StartZlMove10(PickNextZlMove10());
                return;
            }

            if (_zl10St == ZlStCleave) UpdateZlCleave10(dt);
            else if (_zl10St == ZlStWheel) UpdateZlWheel10(dt);
            else if (_zl10St == ZlStErupt) UpdateZlErupt10(dt);
        }

        bool _zl10LockFaceWest;
        void StartZlMove10(int move)
        {
            zl10Moves++;
            _zl10LockFaceWest = (_heroPos.x < _boss.pos.x);
            zl10MoveCounts[Mathf.Clamp(move, 0, 2)]++;
            bp2239Patterns++;

            if (move == 0)
            {
                // Move 0: Relic Staff Cleave (melee lunge + arc slash)
                _zl10St = ZlStCleave;
                _zl10Sub = 0;
                _zl10SubT = 0.85f;
                _zl10CleavesLeft = _phase2 ? 2 : 1;
                zl10LastMove = "relic_staff_cleave";
                bp2239Last = "zl10_cleave";
            }
            else if (move == 1)
            {
                // Move 1: Blood-Dharma Boomerang Wheel
                _zl10St = ZlStWheel;
                _zl10Sub = 0;
                _zl10SubT = 0.42f;
                _zl10WheelsLeft = _phase2 ? 2 : 1;
                _zl10WheelSign = -_zl10WheelSign;
                zl10LastMove = "boomerang_wheel";
                bp2239Last = "zl10_wheel";
            }
            else
            {
                // Move 2: Six-Paths Gore Eruption + Karma Orb Ring
                _zl10St = ZlStErupt;
                _zl10Sub = 0;
                _zl10SubT = 0.36f;
                zl10LastMove = "six_paths_eruption";
                bp2239Last = "zl10_erupt";
            }
        }

        // ---------------- Move 0: Relic Staff Cleave ----------------
        void ExecuteStaffCleave10(float cleaveRange, float halfArcDeg)
        {
            zl10Cleaves++;
            // Forward melee lunge step, cleanly arena-clamped
            _boss.pos += _zl10AimDir * 0.58f;
            ClampZlPos10(ref _boss.pos, 0.72f);

            ScreenShake.Add(1.8f, 0.18f);
            HellordAudio.Play("boss_roar", 1.12f);

            SpawnStaffCleaveArc10(_boss.pos + _zl10AimDir * 0.42f * ZlScale59 + Vector2.up * ZlFxLift59, _zl10AimDir); // HM-59: aligned to bigger sprite

            // 120 deg sweeping melee arc hit (rollable via i-frames)
            Vector2 toH = _heroPos - _boss.pos;
            float dH = toH.magnitude;
            if (mode == Mode.Play && dH <= cleaveRange + 0.32f &&
                (dH < 0.78f || Vector2.Angle(_zl10AimDir, toH) <= halfArcDeg))
            {
                HurtHero(ZlDmg10(1.18f), "zhuanlun_staff_cleave");
            }
        }

        void UpdateZlCleave10(float dt)
        {
            const float cleaveRange = 3.7f + 0.9f; // HM-59: reach follows the 1.5x bigger body/cleave arc
            const float halfArcDeg = 60.0f; // 120 deg arc

            if (_zl10Sub == 0)
            {
                Vector2 toH = _heroPos - _boss.pos;
                float dH = toH.magnitude;
                _zl10SubT -= dt;
                if (dH > 3.05f && _zl10SubT > 0f)
                {
                    Vector2 dir = toH / Mathf.Max(0.01f, dH);
                    _boss.pos += dir * ((_phase2 ? 4.40f : 3.85f) * dt);
                    ClampZlPos10(ref _boss.pos, 0.72f);
                    return;
                }
                _zl10AimDir = dH > 0.05f ? toH / dH : Vector2.down;
                _zl10LockFaceWest = _zl10AimDir.x < 0f;
                float deg = Mathf.Atan2(_zl10AimDir.y, _zl10AimDir.x) * Mathf.Rad2Deg;
                float tell = 0.52f;
                /* HM-58 v7: no floor cone warning on Great Wheel Cleave */
                HellordAudio.Play("enemy_hit", 0.86f);
                _zl10Sub = 1;
                _zl10SubT = tell;
            }
            else if (_zl10Sub == 1)
            {
                _zl10SubT -= dt;
                if (_zl10SubT <= 0f)
                {
                    ExecuteStaffCleave10(cleaveRange, halfArcDeg);
                    _zl10CleavesLeft--;
                    if (_zl10CleavesLeft > 0)
                    {
                        Vector2 toH = _heroPos - _boss.pos;
                        _zl10AimDir = toH.sqrMagnitude > 0.0025f ? toH.normalized : _zl10AimDir;
                        _zl10LockFaceWest = _zl10AimDir.x < 0f;
                        float deg = Mathf.Atan2(_zl10AimDir.y, _zl10AimDir.x) * Mathf.Rad2Deg;
                        float tell2 = 0.36f;
                        /* HM-58 v7: no floor cone warning on Great Wheel Cleave 2 */
                        _zl10Sub = 3;
                        _zl10SubT = tell2;
                    }
                    else
                    {
                        _zl10Sub = 2;
                        _zl10SubT = _phase2 ? 0.56f : 0.68f; // clear punish window
                    }
                }
            }
            else if (_zl10Sub == 3)
            {
                _zl10SubT -= dt;
                if (_zl10SubT <= 0f)
                {
                    ExecuteStaffCleave10(cleaveRange, halfArcDeg);
                    _zl10Sub = 2;
                    _zl10SubT = 0.64f;
                }
            }
            else
            {
                _zl10SubT -= dt;
                if (_zl10SubT <= 0f) EnterZlCool10(0.20f);
            }
        }

        // ---------------- Move 1: Blood-Dharma Boomerang Wheel ----------------
        void SpawnBoomerangWheel10(float bowSign)
        {
            var fr = SamsaraArt10.WheelSpin();
            if (fr == null || fr.Length == 0) return;

            Vector2 toH = _heroPos - _boss.pos;
            Vector2 dir = toH.sqrMagnitude > 0.01f ? toH.normalized : Vector2.down;
            float dist = Mathf.Clamp(toH.magnitude + 2.4f, 5.2f, 9.2f);
            Vector2 apex = _boss.pos + dir * dist;
            ClampZlPos10(ref apex, 1.15f);

            var sr = NewSR("zl10_boomerang_wheel", transform, fr[0], YSort(_boss.pos.y) + 6);
            Vector2 hand59 = ZlWheelHand59(dir); // HM-59: launch from the held wheel at hand height on the bigger sprite
            sr.transform.position = new Vector3(hand59.x, hand59.y, 0f);
            sr.transform.localScale = Vector3.one * 1.12f * 1.25f;
            sr.color = Color.white;

            _zl10Wheels.Add(new BoomerangWheel10
            {
                sr = sr,
                start = ZlWheelHand59(dir), // HM-59
                apex = apex,
                pos = _boss.pos,
                bowSign = bowSign,
                t = 0f,
                outDur = (_phase2 ? 0.96f : 1.06f) / Mathf.Max(0.5f, T2239.zl10WheelSpeedMul),
                hoverDur = 0.42f,
                retDur = (_phase2 ? 0.96f : 1.06f) / Mathf.Max(0.5f, T2239.zl10WheelSpeedMul),
                hitCd = 0f,
                dmg = ZlDmg10(1.05f),
                hitRadius = 1.02f
            });
            zl10WheelsThrown++;
            HellordAudio.Play("enemy_hit", 1.16f);
            ScreenShake.Add(1.1f, 0.12f);
        }

        void UpdateZlWheel10(float dt)
        {
            if (_zl10Sub == 0)
            {
                _zl10SubT -= dt;
                if (_zl10SubT <= 0f)
                {
                    SpawnBoomerangWheel10(_zl10WheelSign);
                    _zl10WheelsLeft--;
                    if (_zl10WheelsLeft > 0)
                    {
                        _zl10WheelSign = -_zl10WheelSign;
                        _zl10Sub = 1;
                        _zl10SubT = 0.38f;
                    }
                    else
                    {
                        _zl10Sub = 2;
                        _zl10SubT = 2.65f; // wait for wheel return + fair recovery
                    }
                }
            }
            else if (_zl10Sub == 1)
            {
                _zl10SubT -= dt;
                if (_zl10SubT <= 0f)
                {
                    SpawnBoomerangWheel10(_zl10WheelSign);
                    _zl10WheelsLeft = 0;
                    _zl10Sub = 2;
                    _zl10SubT = 2.60f;
                }
            }
            else
            {
                _zl10SubT -= dt;
                // Slowly reposition while wheel is out so return arc feels dynamic
                Vector2 toH = _heroPos - _boss.pos;
                if (toH.magnitude > 4.0f)
                {
                    _boss.pos += toH.normalized * (0.95f * dt);
                    ClampZlPos10(ref _boss.pos, 0.72f);
                }
                if (_zl10SubT <= 0f || (_zl10Wheels.Count == 0 && _zl10SubT < 2.2f))
                    EnterZlCool10(0.28f);
            }
        }

        void UpdateBoomerangWheels10(float dt)
        {
            var fr = SamsaraArt10.WheelSpin();
            for (int i = _zl10Wheels.Count - 1; i >= 0; i--)
            {
                var w = _zl10Wheels[i];
                w.t += dt;
                if (w.hitCd > 0f) w.hitCd -= dt;

                float total = w.outDur + w.hoverDur + w.retDur;
                if (w.sr == null || fr == null || fr.Length == 0 || w.t >= total)
                {
                    if (w.sr != null) Destroy(w.sr.gameObject);
                    _zl10Wheels.RemoveAt(i);
                    continue;
                }

                Vector2 p;
                if (w.t < w.outDur)
                {
                    // Quadratic Bezier outbound curve
                    float u = w.t / Mathf.Max(0.01f, w.outDur);
                    float ease = 1f - (1f - u) * (1f - u);
                    Vector2 chord = w.apex - w.start;
                    Vector2 perp = chord.sqrMagnitude > 0.01f
                        ? new Vector2(-chord.y, chord.x).normalized
                        : Vector2.right;
                    Vector2 ctrl = (w.start + w.apex) * 0.5f + perp * (w.bowSign * 2.15f);
                    float omt = 1f - ease;
                    p = omt * omt * w.start + 2f * omt * ease * ctrl + ease * ease * w.apex;
                }
                else if (w.t < w.outDur + w.hoverDur)
                {
                    // Fierce hover-spin at apex with tiny orbital wobble
                    float ht = (w.t - w.outDur) / Mathf.Max(0.01f, w.hoverDur);
                    float ang = ht * Mathf.PI * 4f;
                    p = w.apex + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 0.16f;
                }
                else
                {
                    // Curving return path back to King Wheel-Turner's current position
                    float u = (w.t - w.outDur - w.hoverDur) / Mathf.Max(0.01f, w.retDur);
                    float ease = u * u;
                    Vector2 dest = (_boss != null && BossAlive) ? _boss.pos : w.start;
                    Vector2 chord = dest - w.apex;
                    Vector2 perp = chord.sqrMagnitude > 0.01f
                        ? new Vector2(-chord.y, chord.x).normalized
                        : Vector2.right;
                    Vector2 ctrl = (w.apex + dest) * 0.5f + perp * (w.bowSign * 2.05f);
                    float omt = 1f - ease;
                    p = omt * omt * w.apex + 2f * omt * ease * ctrl + ease * ease * dest;
                }

                w.pos = p;
                w.sr.transform.position = new Vector3(p.x, p.y, 0f); // HM-59: path already starts at hand height
                w.sr.sortingOrder = YSort(p.y) + 6;
                int f = Mathf.FloorToInt(w.t * 14f) % fr.Length;
                w.sr.sprite = fr[f];

                if (mode == Mode.Play && w.hitCd <= 0f && (_heroPos - p).sqrMagnitude <= w.hitRadius * w.hitRadius)
                {
                    w.hitCd = 0.45f;
                    HurtHero(w.dmg, "zhuanlun_boomerang_wheel");
                }
            }
        }

        // ---------------- Move 2: Six-Paths Gore Eruption + Karma Orb Ring ----------------
        void UpdateZlErupt10(float dt)
        {
            if (_zl10Sub == 0)
            {
                _zl10SubT -= dt;
                if (_zl10SubT <= 0f)
                {
                    Arena2239(out var lo, out var hi);
                    Vector2 arenaCenter = (lo + hi) * 0.5f;
                    Vector2 ringCenter = Vector2.Lerp(arenaCenter, _heroPos, 0.35f);
                    ringCenter.x = Mathf.Clamp(ringCenter.x, lo.x + 3.8f, hi.x - 3.8f);
                    ringCenter.y = Mathf.Clamp(ringCenter.y, lo.y + 3.1f, hi.y - 3.1f);
                    KitClamp2155(ref ringCenter, 20);

                    var ringFr = SamsaraArt10.KarmaRing();
                    const int spokeCount = 6;
                    const float baseTell = 0.86f;
                    const float stagger = 0.16f;
                    float ringR = 3.20f;
                    float startDeg = Random.Range(0f, 60f);

                    for (int k = 0; k < spokeCount; k++)
                    {
                        float rad = (startDeg + k * (360f / spokeCount)) * Mathf.Deg2Rad;
                        Vector2 sp = ringCenter + new Vector2(Mathf.Cos(rad) * ringR, Mathf.Sin(rad) * (ringR * 0.82f));
                        sp.x = Mathf.Clamp(sp.x, lo.x + 1.35f, hi.x - 1.35f);
                        sp.y = Mathf.Clamp(sp.y, lo.y + 1.35f, hi.y - 1.35f);
                        KitClamp2155(ref sp, 18);

                        // HM-58 v7: no pre-eruption floor warning ring on Six-Paths Gore Spokes
                        SpriteRenderer rSr = null;

                        _zl10Spokes.Add(new GoreSpoke10
                        {
                            ringSr = rSr,
                            burstSr = null,
                            pos = sp,
                            t = 0f,
                            tellDur = baseTell + k * stagger,
                            radius = 0.98f,
                            dmg = ZlDmg10(1.02f),
                            erupted = false,
                            hitDone = false
                        });
                    }

                    HellordAudio.Play("enemy_hit", 0.94f);
                    _zl10Sub = 1;
                    _zl10SubT = baseTell;
                }
            }
            else if (_zl10Sub == 1)
            {
                _zl10SubT -= dt;
                if (_zl10SubT <= 0f)
                {
                    // Release a small ring of slow, readable zhuanlun_karma_orb_4f projectiles from King Wheel-Turner
                    int orbCount = (_phase2 ? 8 : 6) + T2239.zl10ExtraOrbs;
                    float orbSpd = (_phase2 ? 3.45f : 3.10f) * T2239.zl10OrbSpeedMul;
                    Vector2 toH = _heroPos - _boss.pos;
                    float baseDeg = toH.sqrMagnitude > 0.01f
                        ? Mathf.Atan2(toH.y, toH.x) * Mathf.Rad2Deg
                        : -90f;
                    float step = 360f / orbCount;
                    // Offset by half-step so there is a clean weave lane directly along the hero's line
                    for (int k = 0; k < orbCount; k++)
                    {
                        float rad = (baseDeg + step * (k + 0.5f)) * Mathf.Deg2Rad;
                        Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                        FireKarmaOrb10(_boss.pos + dir * 0.72f * ZlScale59 + Vector2.up * ZlFxLift59, dir, orbSpd, 0.24f, ZlDmg10(0.84f), true, 5.4f); // HM-59: from the body/wheel height of the bigger sprite
                    }
                    zl10OrbRings++;
                    HellordAudio.Play("enemy_hit", 1.10f);

                    _zl10Sub = 2;
                    _zl10SubT = 5 * 0.16f + 0.55f; // let the sequential wheel spokes finish erupting + breathing room
                }
            }
            else
            {
                _zl10SubT -= dt;
                if (_zl10SubT <= 0f) EnterZlCool10(0.28f);
            }
        }

        void UpdateGoreSpokes10(float dt)
        {
            var ringFr = SamsaraArt10.KarmaRing();
            var burstFr = SamsaraArt10.GoreBurst();

            for (int i = _zl10Spokes.Count - 1; i >= 0; i--)
            {
                var s = _zl10Spokes[i];
                s.t += dt;
                if (!s.erupted)
                {
                    if (s.ringSr != null && ringFr != null && ringFr.Length > 0)
                    {
                        float p = Mathf.Clamp01(s.t / Mathf.Max(0.01f, s.tellDur));
                        int f = Mathf.FloorToInt(s.t * 8f) % ringFr.Length;
                        s.ringSr.sprite = ringFr[f];
                        s.ringSr.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.76f, 0.92f, p));
                    }
                    if (s.t >= s.tellDur)
                    {
                        s.erupted = true;
                        s.t = 0f;
                        zl10GorePillars++;
                        if (s.ringSr != null) { Destroy(s.ringSr.gameObject); s.ringSr = null; }
                        if (burstFr != null && burstFr.Length > 0)
                        {
                            s.burstSr = NewSR("zl10_gore_burst", transform, burstFr[0], YSort(s.pos.y) + 3);
                            s.burstSr.transform.position = new Vector3(s.pos.x, s.pos.y, 0f);
                            s.burstSr.transform.localScale = Vector3.one * 1.06f;
                            s.burstSr.color = Color.white;
                        }
                        ScreenShake.Add(1.1f, 0.12f);
                        HellordAudio.Play("enemy_hit", 1.00f);

                        if (!s.hitDone && mode == Mode.Play && (_heroPos - s.pos).sqrMagnitude <= s.radius * s.radius)
                        {
                            s.hitDone = true;
                            HurtHero(s.dmg, "zhuanlun_gore_eruption");
                        }
                    }
                }
                else
                {
                    int f = Mathf.FloorToInt(s.t * 12f);
                    if (!s.hitDone && s.t < 0.22f && mode == Mode.Play && (_heroPos - s.pos).sqrMagnitude <= s.radius * s.radius)
                    {
                        s.hitDone = true;
                        HurtHero(s.dmg, "zhuanlun_gore_eruption");
                    }
                    if (s.burstSr == null || burstFr == null || f >= burstFr.Length)
                    {
                        if (s.burstSr != null) Destroy(s.burstSr.gameObject);
                        _zl10Spokes.RemoveAt(i);
                        continue;
                    }
                    s.burstSr.sprite = burstFr[f];
                }
            }
        }

        // ---------------- Bespoke Relic Staff Cleave Arc (one-shot, 6f @ 14 fps) ----------------
        void SpawnStaffCleaveArc10(Vector2 pos, Vector2 dir)
        {
            var fr = SamsaraArt10.StaffCleave();
            if (fr == null || fr.Length == 0) return;
            if (dir.sqrMagnitude < 1e-5f) dir = Vector2.down;
            dir.Normalize();
            var sr = NewSR("zl10_staff_cleave", transform, fr[0], YSort(_boss.pos.y) + 4);
            sr.transform.position = new Vector3(pos.x, pos.y, 0f);
            sr.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            sr.transform.localScale = Vector3.one * 1.08f * ZlScale59; // HM-59
            sr.color = Color.white;
            _zl10Arcs.Add(new StaffCleaveArc10 { sr = sr, t = 0f });
        }

        void UpdateStaffCleaveArcs10(float dt)
        {
            var fr = SamsaraArt10.StaffCleave();
            for (int i = _zl10Arcs.Count - 1; i >= 0; i--)
            {
                var a = _zl10Arcs[i];
                a.t += dt;
                int f = Mathf.FloorToInt(a.t * 14f);
                if (a.sr == null || fr == null || f >= fr.Length)
                {
                    if (a.sr != null) Destroy(a.sr.gameObject);
                    _zl10Arcs.RemoveAt(i);
                    continue;
                }
                a.sr.sprite = fr[f];
            }
        }
    }
}
