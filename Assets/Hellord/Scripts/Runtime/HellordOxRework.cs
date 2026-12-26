using System.Collections.Generic;
using PixelFXPack;
using UnityEngine;

// Ox-Head (Boss 1) rework: high-tempo Combo -> Punish rhythm (3 moves in Phase 1, 4 moves in Phase 2,
// short chain gaps for live bullet overlap, brief readable breath then active stalking, zero wall-shooters on Floor 1):
//   0. Bull Charge + Ember Wake + Wall Burst (0.43 s lead-aimed tell, 20 u/s charge shedding perpendicular ember wake every 0.11 s,
//      0.95 u wall rebound + 16-bullet ember ring inset from wall; Phase 2 chains 3 fast charges across open floor)
//   1. Relentless Cleaver Fans (3x 7-bullet P1 / 4x 9-bullet P2 alternating spreads with strafe-lead tracking while advancing)
//   2. Hellfire Stomp (36-bullet solid roll-check ring + 0.32 s later 16-bullet gapped ring; Phase 2 adds a 3rd 36-bullet solid ring 0.38 s later + subtle scorch)
//   3. Advancing Bracketing Split-Orbs (0.88x smooth march while lobbing 3 [P2: 4] bracketing big orbs that burst into 8-way ember rings)
namespace Hellord
{
    public partial class HellordGame
    {
        const int OxStPunish = 0, OxStChainGap = 1,
            OxStChargeTell = 2, OxStChargeRun = 3, OxStChargePause = 4,
            OxStFanTell = 5, OxStFanFire = 6,
            OxStStompTell = 7, OxStStompWait = 8, OxStStompWait2 = 9,
            OxStOrbTell = 10, OxStOrbMarch = 11,
            OxStMeleeWait = 12;

        int _oxSt, _oxChainDone, _oxChainLen, _oxLastMove = -1, _oxSubLeft, _oxSubI, _oxChargeLeft;
        public int oxMoves2290, oxLungeSweeps2290, oxStomps2290;
        float _oxT, _oxSubT, _oxAimDeg, _oxScorchTick, _oxWakeT, _oxPunishBreathT;
        readonly List<int> _oxBag = new List<int>();
        struct OxSplitQ { public Vector2 p; public int n; public float speed, dmg; }
        readonly List<OxSplitQ> _oxSplits = new List<OxSplitQ>();
        class OxScorch { public Vector2 c; public float r, t, life; }
        readonly List<OxScorch> _oxScorches = new List<OxScorch>();

        bool OxReworkActive => On2239 && Script2239 && T2239.oxReworkOn && BossKind44 == 0;
        bool OxCharging2277 => OxReworkActive && (_oxSt == OxStChargeTell || _oxSt == OxStChargeRun || _oxSt == OxStChargePause);

        // Hold completely still ONLY during wind-up tells, active charge (which moves e.pos directly),
        // brief charge pause, and the initial 0.28 s breath of OxStPunish. Everywhere else Ox-Head stalks smoothly!
        bool OxHold2277 => OxReworkActive && (
            _oxSt == OxStChargeTell || _oxSt == OxStChargeRun || _oxSt == OxStChargePause ||
            _oxSt == OxStFanTell || _oxSt == OxStStompTell || _oxSt == OxStOrbTell || _oxSt == OxStMeleeWait ||
            (_oxSt == OxStPunish && _oxPunishBreathT > 0f));

        float OxWalkMul2277
        {
            get
            {
                if (!OxReworkActive) return 1f;
                switch (_oxSt)
                {
                    case OxStOrbMarch: return T2239.oxOrbWalkMul;
                    case OxStFanFire: return 0.48f;
                    case OxStStompWait:
                    case OxStStompWait2: return 0.58f;
                    case OxStChainGap: return 0.90f;
                    case OxStPunish: return _p2_2239 ? 0.92f : 0.80f;
                    default: return 1f;
                }
            }
        }

        void ResetOxRework2277()
        {
            _oxSt = OxStPunish;
            _oxT = T2239 != null ? Mathf.Min(T2239.bp2239FirstS, 1.0f) : 1.0f;
            _oxPunishBreathT = 0.25f;
            _oxChainDone = 0;
            _oxChainLen = T2239 != null ? T2239.oxChainP1 : 3;
            _oxLastMove = -1;
            _oxSubLeft = 0; _oxSubI = 0; _oxChargeLeft = 0; _oxSubT = 0f; _oxScorchTick = 0f; _oxWakeT = 0f;
            _oxBag.Clear();
            _oxSplits.Clear();
            _oxScorches.Clear();
            oxMoves2290 = oxLungeSweeps2290 = oxStomps2290 = 0;
        }

        float OxBulletDmg(float mul = 1f) => BBulletDmg * T2239.bossDamageMul * (1f + T2239.floorBossDmgGrowth * FloorIdx) * mul;

        EB49 OxFireEmber(Vector2 at, Vector2 dir, float speed, float radius, string art, int colorHex, float dmgMul = 1f)
        {
            var b = Fire49(at, dir.normalized * speed, radius, OxBulletDmg(dmgMul), E32(colorHex), art);
            if (b != null)
            {
                b.boss2239 = true;
                b.life = Mathf.Max(b.life, T2239.bp2239LifeS);
                bp2239Fired++;
            }
            return b;
        }

        void OxFireSplitOrb(Vector2 at, Vector2 dir, float travelDistU)
        {
            var T = T2239;
            var b = Fire49(at, dir.normalized * T.oxOrbSpeed, T.oxOrbRadius, OxBulletDmg(1.1f), E32(0xfeae34), "brute_arc");
            if (b == null) return;
            b.boss2239 = true;
            float actualSpd = Mathf.Max(1.5f, b.v.magnitude);
            float dist = Mathf.Clamp(travelDistU, T.oxOrbMinRangeU, T.oxOrbMaxRangeU);
            b.life = Mathf.Clamp(dist / actualSpd, 0.95f, 2.4f);
            b.oxSplit2277 = Mathf.Max(6, T.oxOrbSplitCount);
            bp2239Fired++;
            if (b.sr != null) b.sr.transform.localScale *= T.oxOrbVisScale;
        }

        void QueueOxSplit2277(EB49 b, Vector2 at)
        {
            if (b == null || b.oxSplit2277 <= 0) return;
            int n = b.oxSplit2277;
            b.oxSplit2277 = 0;
            Arena2239(out var lo, out var hi);
            Vector2 p = new Vector2(Mathf.Clamp(at.x, lo.x + 0.8f, hi.x - 0.8f), Mathf.Clamp(at.y, lo.y + 0.8f, hi.y - 0.8f));
            _oxSplits.Add(new OxSplitQ { p = p, n = n, speed = T2239.oxOrbSplitSpeed, dmg = OxBulletDmg(0.95f) });
        }

        void FlushOxSplits2277()
        {
            if (_oxSplits.Count == 0) return;
            for (int k = 0; k < _oxSplits.Count; k++)
            {
                var q = _oxSplits[k];
                float off = (k & 1) == 0 ? 0f : (180f / q.n);
                for (int i = 0; i < q.n; i++)
                {
                    Vector2 d = Rot49(Vector2.right, off + 360f * i / q.n);
                    var sb = Fire49(q.p + d * 0.25f, d * q.speed, 0.19f, q.dmg, E32(0xf77622), "imp_gunner");
                    if (sb != null) { sb.boss2239 = true; sb.wg2239 = 0.08f; sb.life = Mathf.Max(sb.life, T2239.bp2239LifeS); bp2239Fired++; }
                }
                HellordAudio.Play("fireball_cast", 1.3f);
            }
            _oxSplits.Clear();
        }

        void UpdateOxScorches2277(float dt)
        {
            if (_oxScorches.Count == 0) return;
            _oxScorchTick -= dt;
            bool tick = _oxScorchTick <= 0f;
            if (tick) _oxScorchTick = 0.45f;
            for (int i = _oxScorches.Count - 1; i >= 0; i--)
            {
                var s = _oxScorches[i];
                s.t += dt;
                if (s.t >= s.life) { _oxScorches.RemoveAt(i); continue; }
                float a = Mathf.Clamp01(1f - s.t / s.life);
                if (tick && mode == Mode.Play && (_heroPos - s.c).magnitude < s.r)
                    HurtHero(OxBulletDmg(0.55f), "ox_scorch", true);
            }
        }

        // Gently keep Ox-Head unstuck from sloped side/corner walls whenever he is walking.
        void OxWallUnstick2277(float dt)
        {
            if (_boss == null || OxHold2277) return;
            BossBounds(out var lo, out var hi);
            Vector2 c = (lo + hi) * 0.5f;
            Vector2 p = _boss.pos;
            Vector2 push = Vector2.zero;
            if (p.x < lo.x + 1.4f) push.x += (lo.x + 1.4f - p.x);
            else if (p.x > hi.x - 1.4f) push.x -= (p.x - (hi.x - 1.4f));
            if (p.y < lo.y + 1.2f) push.y += (lo.y + 1.2f - p.y);
            else if (p.y > hi.y - 1.2f) push.y -= (p.y - (hi.y - 1.2f));
            // Also detect sloped wall clamp (east/west trapezoidal room wall)
            Vector2 probe = p;
            if (BossKitClamp2174(ref probe))
            {
                Vector2 toC = c - p;
                if (toC.sqrMagnitude > 0.01f) push += toC.normalized * 1.5f;
            }
            if (push.sqrMagnitude > 0.001f)
            {
                _boss.pos += push.normalized * Mathf.Min(push.magnitude, _boss.speed * 0.85f) * dt;
                BossKitClamp2174(ref _boss.pos);
            }
        }

        int PickNextOxMove2277()
        {
            if (_oxBag.Count == 0)
            {
                // 5-move bag blending classic melee/slams (4: Lunge->Horn Sweep, 2: Ground Stomp Slam, 0: Bull Charge)
                // with shooter patterns (1: Cleaver Fans, 3: Split-Orbs), interleaved so physical & shooter alternate naturally.
                int[] phys = { 4, 2, 0 };
                int[] shoot = { 1, 3 };
                for (int i = phys.Length - 1; i > 0; i--) { int j = Random.Range(0, i + 1); int t = phys[i]; phys[i] = phys[j]; phys[j] = t; }
                for (int i = shoot.Length - 1; i > 0; i--) { int j = Random.Range(0, i + 1); int t = shoot[i]; shoot[i] = shoot[j]; shoot[j] = t; }
                _oxBag.Add(phys[0]); _oxBag.Add(shoot[0]); _oxBag.Add(phys[1]); _oxBag.Add(shoot[1]); _oxBag.Add(phys[2]);
            }
            int pickIdx = 0;
            if (_oxBag[0] == _oxLastMove && _oxBag.Count > 1) pickIdx = 1;
            int mv = _oxBag[pickIdx];
            _oxBag.RemoveAt(pickIdx);
            _oxLastMove = mv;
            return mv;
        }

        bool _oxLockFaceWest;
        void StartOxMove2277(int mv)
        {
            var T = T2239; var e = _boss;
            Vector2 to = _heroPos - e.pos;
            Vector2 dir = to.sqrMagnitude > 0.01f ? to.normalized : Vector2.down;
            float deg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            _oxLockFaceWest = to.x < 0f;
            sc2239Steps++; bp2239Patterns++; oxMoves2290++;

            switch (mv)
            {
                case 0: // Move 1: Bull Charge + Ember Wake + Wall Burst (Phase 2 chains 3 fast charges!)
                    _oxChargeLeft = _p2_2239 ? 3 : 1;
                    sc2239Last = "ox_charge"; bp2239Last = "Bull Charge"; sc2239Melee++;
                    BeginOxChargeTell2277(T.oxChargeTellS);
                    break;

                case 1: // Move 2: Relentless Cleaver Fans (3x7 P1 / 4x9 P2 alternating spreads with strafe-lead)
                    if (DiyuBossB1CastFix53(0)) DiyuBossB1FaceDir53(0, to.x);
                    Vector2 fanOrg = DiyuBossB1CastFix53(0) ? DiyuBossB1Mouth53(false) : e.pos; // HM-58: align fire-fan warning cone with open mouth
                    Vector2 toFan = _heroPos - fanOrg;
                    float fanDeg = toFan.sqrMagnitude > 1e-4f ? Mathf.Atan2(toFan.y, toFan.x) * Mathf.Rad2Deg : deg;
                    _oxSt = OxStFanTell;
                    _oxT = T.oxFanTellS;
                    _oxAimDeg = fanDeg;
                    _oxSubLeft = _p2_2239 ? T.oxFanSwingsP2 : T.oxFanSwingsP1;
                    _oxSubI = 0;
                    _oxSubT = 0f;
                    sc2239Last = "ox_fans"; bp2239Last = "Cleaver Fans"; sc2239Pats++;
                    Play("horn_windup", true);
                    HellordAudio.Play("oxhead_horn_windup");
                    /* HM-58 v7: no floor cone warning on Ox Cleave Fan */
                    break;

                case 2: // Move 3: Ground Stomp Slam (classic Stomp984 melee shockwave + hitstop + 3 expanding wave bands + bullet rings)
                    _oxSt = OxStMeleeWait;
                    _oxT = 0f;
                    _oxAimDeg = deg;
                    sc2239Last = "ox_stomp"; bp2239Last = "Ground Stomp Slam"; sc2239Melee++; oxStomps2290++;
                    StartAttack(BS.Stomp);
                    break;

                case 3: // Move 4: Advancing Bracketing Split-Orbs (0.88x march, 3 P1 / 4 P2 orbs -> 8-way ember rings)
                    _oxSt = OxStOrbTell;
                    _oxT = T.oxOrbTellS;
                    _oxSubLeft = _p2_2239 ? T.oxOrbCountP2 : T.oxOrbCountP1;
                    _oxSubI = 0;
                    _oxSubT = 0f;
                    sc2239Last = "ox_orbs"; bp2239Last = "Split-Orbs"; sc2239Pats++;
                    Play("roar", true);
                    HellordAudio.Play("oxhead_roar", 1.15f);
                    break;

                case 4: // Move 5: Lunge -> Horn Sweep (classic telegraphed dash into 130-deg melee horn cleave)
                    _oxSt = OxStMeleeWait;
                    _oxT = 0f;
                    sc2239Last = "ox_lunge_sweep"; bp2239Last = "Lunge Horn Sweep"; sc2239Melee++; oxLungeSweeps2290++;
                    StartAttack(to.magnitude > HornReach * 0.9f ? BS.LungeTell : BS.Sweep);
                    break;
            }
            if (showDebug) Debug.Log("[oxRework] start " + sc2239Last + " p2=" + _p2_2239 + " chain=" + (_oxChainDone + 1) + "/" + _oxChainLen + " t=" + runTime.ToString("0.0"));
        }

        void BeginOxChargeTell2277(float tellS)
        {
            var e = _boss;
            // Lead-aim slightly ahead of player's strafe so lazy walking doesn't dodge for free.
            Vector2 leadPos = Lead2239(e.pos, T2239.oxChargeSpeed);
            Vector2 to = leadPos - e.pos;
            Vector2 dir = to.sqrMagnitude > 0.01f ? to.normalized : Vector2.down;
            float lenU = RayToWall(e.pos, dir);

            // Prevent stubby wall-bump charges: if aimed line hits a wall in < 5.5 u, steer across open room.
            if (lenU < 5.5f)
            {
                Arena2239(out var lo, out var hi);
                Vector2 center = (lo + hi) * 0.5f;
                Vector2 away = (center - e.pos).normalized;
                Vector2 blend = (dir * 0.35f + away * 0.65f);
                dir = blend.sqrMagnitude > 0.01f ? blend.normalized : away;
                lenU = RayToWall(e.pos, dir);
            }
            // HM-58 v7: KEEP floor lane warning on Bull Charge + keep v6 facing lock.
            _chargeDir = dir;
            _oxLockFaceWest = dir.x < 0f;
            if (DiyuBossB1CastFix53(0)) DiyuBossB1FaceDir53(0, dir.x);
            _oxSt = OxStChargeTell;
            _oxT = tellS;
            _oxWakeT = 0.06f;
            _squash = -0.18f;
            TellFX.DustPuff(e.pos, 6, 12);
            Play(GoreSide ? "gore_windup_E" : "gore_windup_S", true);
            HellordAudio.Play("oxhead_lunge_windup");
            Sign2239("lane", e.pos, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg, Mathf.Clamp(lenU, 5f, 24f), tellS);
        }

        void OxStompWave2290(int waveIdx)
        {
            var T = T2239; var e = _boss;
            if (T == null || e == null) return;
            Vector2 m = Muzzle2239;
            if (waveIdx == 0)
            {
                // Close-range slam check so hugging Ox-Head during Stomp is genuinely dangerous
                if ((_heroPos - _stompC).magnitude < 3.0f) HurtHero(e.dmg * 1.1f, "boss_stomp_slam", true);
                int solidN = Mathf.Max(24, T.oxStompSolidCount);
                for (int i = 0; i < solidN; i++)
                {
                    Vector2 rd = Rot49(Vector2.right, _oxAimDeg + 360f * i / solidN);
                    OxFireEmber(m + rd * 1.0f, rd, T.oxStompSolidSpeed, 0.21f, "brute_arc", 0xfeae34);
                }
            }
            else if (waveIdx == 1)
            {
                int gapN = Mathf.Max(12, T.oxStompGapCount);
                float off = _oxAimDeg + 180f / gapN;
                for (int i = 0; i < gapN; i++)
                {
                    Vector2 rd = Rot49(Vector2.right, off + 360f * i / gapN);
                    OxFireEmber(m + rd * 1.0f, rd, T.oxStompGapSpeed, 0.20f, "brute_arc", 0xf77622);
                }
            }
            else if (waveIdx == 2 && _p2_2239)
            {
                int solidN = Mathf.Max(24, T.oxStompSolidCount);
                float off = _oxAimDeg + 180f / solidN;
                for (int i = 0; i < solidN; i++)
                {
                    Vector2 rd = Rot49(Vector2.right, off + 360f * i / solidN);
                    OxFireEmber(m + rd * 1.0f, rd, T.oxStompSolidSpeed * 1.04f, 0.21f, "brute_arc", 0xfeae34);
                }
                _oxScorches.Add(new OxScorch { c = _stompC, r = T.oxStompScorchR, t = 0f, life = T.oxStompScorchLifeS });
            }
        }

        void EndOxMove2277()
        {
            var T = T2239;
            _oxChainDone++;
            if (_oxChainDone < _oxChainLen)
            {
                _oxSt = OxStChainGap;
                _oxT = _p2_2239 ? T.oxChainGapP2 : T.oxChainGapP1;
            }
            else
            {
                _oxSt = OxStPunish;
                _oxT = _p2_2239 ? T.oxPunishP2 : T.oxPunishP1;
                _oxPunishBreathT = 0.28f; // brief readable breath, then actively stalks!
                _oxChainDone = 0;
                sc2239Rests++;
                Play("idle", true);
            }
        }

        void UpdateOxRework2277(float dt)
        {
            var T = T2239; var e = _boss;
            UpdateSigns2239(dt);
            UpdateOxScorches2277(dt);
            FlushOxSplits2277();

            if (!_p2_2239 && !_p2Pend2239 && e.hp < e.maxHp * T.bp2239Phase2At) _p2Pend2239 = true;
            if (_bossIntroT > 0f) return;
            if (_oxSt == OxStMeleeWait)
            {
                _oxT += dt;
                if (_bs != BS.Walk && _oxT < 7.5f) return;
                if (_bs != BS.Walk) Go(BS.Walk, 0f);
                EndOxMove2277();
                return;
            }
            if (_bs != BS.Walk) return;

            OxWallUnstick2277(dt);

            switch (_oxSt)
            {
                case OxStPunish:
                    if (_p2Pend2239)
                    {
                        _p2Pend2239 = false;
                        Phase2_2239();
                        _oxT = Mathf.Max(_oxT, 0.75f);
                        _oxPunishBreathT = 0.35f;
                    }
                    if (_oxPunishBreathT > 0f) _oxPunishBreathT -= dt;
                    _oxT -= dt;
                    sc2239RestTime += dt;
                    if (_oxT > 0f) return;
                    _oxChainLen = _p2_2239 ? T.oxChainP2 : T.oxChainP1;
                    _oxChainDone = 0;
                    StartOxMove2277(PickNextOxMove2277());
                    return;

                case OxStChainGap:
                    _oxT -= dt;
                    if (_oxT > 0f) return;
                    StartOxMove2277(PickNextOxMove2277());
                    return;

                case OxStChargeTell:
                    _oxT -= dt; sc2239TellTime += dt;
                    _squash = Mathf.MoveTowards(_squash, -0.14f, dt * 0.7f);
                    if (_oxT > 0f) return;
                    _oxSt = OxStChargeRun;
                    _oxT = 2.0f;
                    _oxWakeT = 0.05f;
                    _squash = 0.14f;
                    Play(GoreSide ? "gore_loop_E" : "gore_loop_S");
                    HellordAudio.Play("oxhead_lunge_dash");
                    _speedH = TellFX.SpeedLines(_bossRoot, 0f, 24, LanePx);
                    _dustH = TellFX.DustTrail(_bossRoot, 0f, 5, 0);
                    if (ScreenShake.Main) ScreenShake.Main.Kick(_chargeDir * 1.4f * ProjectileFX.ShakeScale);
                    return;

                case OxStChargeRun:
                {
                    _oxT -= dt;
                    float spd = T.oxChargeSpeed * (_p2_2239 ? 1.10f : 1f);
                    float want = spd * dt;
                    float step = KitStepLen2174(e.pos, _chargeDir, want);
                    e.pos += _chargeDir * step;
                    if (mode == Mode.Play && (_heroPos - e.pos).magnitude < LanePx / 32f)
                        HurtHero(e.dmg, "boss_charge", true);

                    // Shed fiery ember wake left & right perpendicular to charge path!
                    _oxWakeT -= dt;
                    if (_oxWakeT <= 0f)
                    {
                        _oxWakeT = T.oxChargeWakeEveryS;
                        Vector2 back = -_chargeDir;
                        Vector2 wL = Rot49(back, 75f);
                        Vector2 wR = Rot49(back, -75f);
                        var bL = OxFireEmber(e.pos + wL * 0.55f, wL, T.oxChargeWakeSpeed, 0.18f, "imp_gunner", 0xfeae34, 0.85f);
                        var bR = OxFireEmber(e.pos + wR * 0.55f, wR, T.oxChargeWakeSpeed, 0.18f, "imp_gunner", 0xfeae34, 0.85f);
                        if (bL != null) bL.life = Mathf.Min(bL.life, 2.2f);
                        if (bR != null) bR.life = Mathf.Min(bR.life, 2.2f);
                    }

                    BossBounds(out var lo, out var hi);
                    Vector2 n = Vector2.zero;
                    if (e.pos.x < lo.x) { e.pos.x = lo.x; n.x = 1f; }
                    else if (e.pos.x > hi.x) { e.pos.x = hi.x; n.x = -1f; }
                    if (e.pos.y < lo.y) { e.pos.y = lo.y; n.y = 1f; }
                    else if (e.pos.y > hi.y) { e.pos.y = hi.y; n.y = -1f; }
                    {
                        float px = e.pos.x;
                        if (BossKitClamp2174(ref e.pos) && n == Vector2.zero)
                            n = new Vector2(e.pos.x > px ? 1f : -1f, 0f);
                    }
                    // Also end immediately if KitStepLen2174 blocked us against a sloped wall (prevents wall-stall!).
                    bool wallBlocked = step < want * 0.15f;
                    if (n != Vector2.zero || wallBlocked || _oxT <= 0f)
                    {
                        StopH(ref _speedH); StopH(ref _dustH);
                        Vector2 norm = n == Vector2.zero ? -_chargeDir : n.normalized;
                        Vector2 contact = norm.y < -0.5f
                            ? new Vector2(e.pos.x, HellordRoom.Px(0, _room != null ? _room.D.wallN : 48).y)
                            : e.pos + Vector2.up * BossHurtY - norm * BossRadius;
                        TellFX.WallImpact(contact, norm, _bossRoot, 1.0f);
                        ScreenShake.Add(1.1f, 0.16f);
                        HellordAudio.Play("oxhead_stomp_strike", 0.92f);
                        _squash = Mathf.Abs(norm.x) > 0.5f ? 0.16f : -0.16f;

                        // Rebound Ox-Head 0.95 u inward off the wall so he NEVER stays pinned on a wall!
                        Arena2239(out var alo, out var ahi);
                        e.pos += norm * 0.95f;
                        e.pos = new Vector2(Mathf.Clamp(e.pos.x, alo.x + 1.0f, ahi.x - 1.0f), Mathf.Clamp(e.pos.y, alo.y + 1.0f, ahi.y - 1.0f));
                        BossKitClamp2174(ref e.pos);

                        Vector2 burstC = e.pos + norm * 0.35f;
                        burstC = new Vector2(Mathf.Clamp(burstC.x, alo.x + 0.9f, ahi.x - 0.9f), Mathf.Clamp(burstC.y, alo.y + 0.9f, ahi.y - 0.9f));
                        int cnt = Mathf.Max(8, T.oxChargeBurstCount);
                        float baseDeg = Mathf.Atan2(norm.y, norm.x) * Mathf.Rad2Deg + 11f;
                        for (int i = 0; i < cnt; i++)
                        {
                            var b = OxFireEmber(burstC, Rot49(Vector2.right, baseDeg + 360f * i / cnt), T.oxChargeBurstSpeed, 0.21f, "imp_gunner", 0xf77622);
                            if (b != null) b.wg2239 = 0.06f;
                        }

                        _oxChargeLeft--;
                        if (_oxChargeLeft > 0)
                        {
                            _oxSt = OxStChargePause;
                            _oxT = T.oxChargeP2PauseS;
                            Play("idle", true);
                        }
                        else
                        {
                            EndOxMove2277();
                        }
                    }
                    return;
                }

                case OxStChargePause:
                    _oxT -= dt;
                    if (_oxT > 0f) return;
                    BeginOxChargeTell2277(Mathf.Max(0.36f, T.oxChargeTellS - 0.06f));
                    return;

                case OxStFanTell:
                    _oxT -= dt; sc2239TellTime += dt;
                    _squash = Mathf.MoveTowards(_squash, -0.09f, dt * 0.6f);
                    if (_oxT > 0f) return;
                    _oxSt = OxStFanFire;
                    _oxSubT = 0f;
                    return;

                case OxStFanFire:
                    _oxSubT -= dt;
                    if (_oxSubT > 0f) return;
                    {
                        Vector2 m = DiyuBossB1CastFix53(0) ? DiyuBossB1Mouth53() : Muzzle2239; // HM-53 cast fix
                        // Track player + slight strafe-lead on each swing so lazy circle-strafing gets punished!
                        Vector2 lead = Lead2239(m, _p2_2239 ? T.oxFanSpeedP2 : T.oxFanSpeedP1) - m;
                        if (lead.sqrMagnitude > 0.01f)
                        {
                            float wantDeg = Mathf.Atan2(lead.y, lead.x) * Mathf.Rad2Deg;
                            _oxAimDeg = _oxSubI == 0 ? wantDeg : Mathf.MoveTowardsAngle(_oxAimDeg, wantDeg, 28f);
                        }
                        int n = Mathf.Max(5, _p2_2239 ? T.oxFanCountP2 : T.oxFanCount);
                        float step = T.oxFanSpreadDeg / (n - 1);
                        float halfOff = (_oxSubI & 1) == 1 ? step * 0.5f : 0f;
                        float spd = _p2_2239 ? T.oxFanSpeedP2 : T.oxFanSpeedP1;
                        for (int i = 0; i < n; i++)
                        {
                            float a = _oxAimDeg - T.oxFanSpreadDeg * 0.5f + step * i + halfOff;
                            Vector2 fd = Rot49(Vector2.right, a);
                            OxFireEmber(m + fd * 0.6f, fd, spd, 0.20f, "imp_gunner", 0xf77622);
                        }
                        Play("horn_strike", true);
                        HellordAudio.Play("fireball_cast", _p2_2239 ? 1.35f : 1.24f);
                        _squash = 0.10f;
                        _oxSubI++;
                        _oxSubLeft--;
                        if (_oxSubLeft <= 0) { EndOxMove2277(); return; }
                        _oxSubT = _p2_2239 ? T.oxFanGapP2 : T.oxFanGapP1;
                    }
                    return;

                case OxStStompTell:
                    _oxT -= dt; sc2239TellTime += dt;
                    _squash = Mathf.MoveTowards(_squash, -0.15f, dt * 0.7f);
                    if (_oxT > 0f) return;
                    {
                        // Wave 1: 36-bullet solid roll-check ring.
                        Vector2 m = Muzzle2239;
                        int solidN = Mathf.Max(24, T.oxStompSolidCount);
                        for (int i = 0; i < solidN; i++)
                        {
                            Vector2 rd = Rot49(Vector2.right, _oxAimDeg + 360f * i / solidN);
                            OxFireEmber(m + rd * 1.0f, rd, T.oxStompSolidSpeed, 0.21f, "brute_arc", 0xfeae34);
                        }
                        Play("stomp_strike", true);
                        HellordAudio.Play("oxhead_stomp_strike");
                        ScreenShake.Add(1.2f, 0.15f);
                        _squash = 0.14f;

                        if (_p2_2239)
                        {
                            _oxScorches.Add(new OxScorch { c = e.pos, r = T.oxStompScorchR, t = 0f, life = T.oxStompScorchLifeS });
                            /* HM-58 v7: no floor landing warning on Ox Stomp */
                        }

                        _oxSt = OxStStompWait;
                        _oxT = T.oxStompFollowDelayS;
                    }
                    return;

                case OxStStompWait:
                    _oxT -= dt;
                    if (_oxT > 0f) return;
                    {
                        // Wave 2: 16-bullet gapped walk-weave ring right as the roll finishes.
                        Vector2 m = Muzzle2239;
                        int gapN = Mathf.Max(10, T.oxStompGapCount);
                        float step = 360f / gapN;
                        for (int i = 0; i < gapN; i++)
                        {
                            Vector2 rd = Rot49(Vector2.right, _oxAimDeg + step * (i + 0.5f));
                            OxFireEmber(m + rd * 0.85f, rd, T.oxStompGapSpeed, 0.20f, "imp_gunner", 0xf77622);
                        }
                        HellordAudio.Play("fireball_cast", 1.15f);
                        if (_p2_2239)
                        {
                            // Phase 2 Wave 3: second 36-bullet solid roll-check ring 0.38 s later (Roll -> Weave -> Roll!).
                            _oxSt = OxStStompWait2;
                            _oxT = 0.38f;
                        }
                        else
                        {
                            EndOxMove2277();
                        }
                    }
                    return;

                case OxStStompWait2:
                    _oxT -= dt;
                    if (_oxT > 0f) return;
                    {
                        Vector2 m = Muzzle2239;
                        int solidN = Mathf.Max(24, T.oxStompSolidCount);
                        for (int i = 0; i < solidN; i++)
                        {
                            Vector2 rd = Rot49(Vector2.right, _oxAimDeg + 5f + 360f * i / solidN);
                            OxFireEmber(m + rd * 1.0f, rd, T.oxStompSolidSpeed * 1.04f, 0.21f, "brute_arc", 0xfeae34);
                        }
                        Play("stomp_strike", true);
                        HellordAudio.Play("oxhead_stomp_strike", 1.08f);
                        ScreenShake.Add(1.1f, 0.14f);
                        _squash = 0.14f;
                        EndOxMove2277();
                    }
                    return;

                case OxStOrbTell:
                    _oxT -= dt; sc2239TellTime += dt;
                    if (_oxT > 0f) return;
                    _oxSt = OxStOrbMarch;
                    _oxSubT = 0f;
                    return;

                case OxStOrbMarch:
                    _oxSubT -= dt;
                    if (_oxSubT > 0f) return;
                    {
                        Vector2 m = DiyuBossB1CastFix53(0) ? DiyuBossB1Mouth53() : Muzzle2239; // HM-53 cast fix
                        Vector2 target = Lead2239(m, T.oxOrbSpeed);
                        Vector2 d = target - m;
                        float distToTarget = d.magnitude;
                        if (distToTarget < 0.01f) { d = Vector2.down; distToTarget = 8f; }
                        int total = _p2_2239 ? T.oxOrbCountP2 : T.oxOrbCountP1;
                        // Bracketing spread across player's strafe path with staggered ranges!
                        float frac = total > 1 ? ((float)_oxSubI / (total - 1) - 0.5f) : 0f;
                        float bias = frac * (_p2_2239 ? 36f : 28f);
                        float rangeOff = (_oxSubI & 1) == 0 ? 0.5f : -1.2f;
                        Vector2 fd = Rot49(d.normalized, bias);
                        OxFireSplitOrb(m + fd * 0.7f, fd, distToTarget + rangeOff);
                        HellordAudio.Play("magma_rock_launch", 1.08f);
                        _squash = 0.08f;
                        _oxSubI++;
                        _oxSubLeft--;
                        if (_oxSubLeft <= 0) { EndOxMove2277(); return; }
                        _oxSubT = _p2_2239 ? T.oxOrbGapP2 : T.oxOrbGapP1;
                    }
                    return;
            }
        }
    }
}
