using System.Collections.Generic;
using PixelFXPack;
using UnityEngine;

// Ice Gorilla v2 (Boss 2 - Heavy Frozen Hell Brute / Terrain Shaper), VH Dec 21 feedback on v1:
// v1 shards were 2.5x ice_sniper art, cooldowns too fast (nonstop shooting) and the kit copied Ox-Head (leap-into-ring, fan waves, aimed bursts).
// v2: one move at a time, 0.70-0.80 s tells, real cooldown / punish windows, NO ice_sniper bullets anywhere, crisp 1x frost_ring / frost_mist
// and MoneyMaker's native 1x ws_bullet_frozen.png wall-shooter lances. Zero movement stalls (GorillaWallUnstick2283 kept).
//   0. Ice Boulder Ricochet (gor_boulder): 2 (P1) / 3 (P2) heavy frost_ring boulders in a ~36 deg spread, 3 / 4 wall bounces,
//      each shatters into a 6-bullet frost_mist burst when it runs out of bounces at a wall or expires.
//   1. Permafrost Fissure Slam (gor_fissure): ground pound, 3 (P1) / 5 (P2) lane telegraphs ~28 deg apart, each lane marches outward in
//      staggered frost_ring pulses and leaves 1-2 subtle real TP_Ice patches.
//   2. Frost Breath Sweep (gor_breath): planted, telegraphs ~55 deg to one side of the player, then sweeps a narrow frost cone across
//      ~115 deg (P1) / ~155 deg (P2); flanking behind it is the punish.
//   3. Frost Gate Cross-Lanes (gor_gate): opposite wall-shooter pairs lay slow moving corridor lanes (W+E in P1; N pair then W+E in P2)
//      while the Gorilla stalks slowly - no extra boss bullets.
namespace Hellord
{
    public partial class HellordGame
    {
        const int GorStCool = 0, GorStComboGap = 1,
            GorStBoulderTell = 2,
            GorStFissureTell = 3, GorStFissureRun = 4,
            GorStBreathTell = 5, GorStBreathSweep = 6,
            GorStGateTell = 7, GorStGateRun = 8,
            GorStMeleeWait = 9;

        int _gorSt, _gorLastMove = -1, _gorSubI, _gorComboLeft, _gorPulse, _gorGateWave;
        float _gorT, _gorSubT, _gorAimDeg, _gorBreathT, _gorSweepT, _gorSweepFrom, _gorSweepSpan, _gorSweepDur;
        readonly List<int> _gorBag = new List<int>();
        readonly List<float> _gorFisDeg = new List<float>();
        readonly List<EB49> _gorBoulders = new List<EB49>();
        struct GorShatterQ { public Vector2 p; public float dmg; }
        readonly List<GorShatterQ> _gorShatters = new List<GorShatterQ>();
        public int gorMoves2288, gorBoulders2288, gorShatters2288, gorLeaps2290, gorGlacierSlams2290, gorBellySlides2290;

        bool GorillaReworkActive => On2239 && Script2239 && T2239.gorillaReworkOn && BossKind44 == 3;

        // Stand still during wind-up tells, the fissure pulses, the whole breath sweep (planted = flank reward) and the 0.35 s breath after a move.
        bool GorillaHold2283 => GorillaReworkActive && (
            _gorSt == GorStBoulderTell || _gorSt == GorStFissureTell || _gorSt == GorStFissureRun ||
            _gorSt == GorStBreathTell || _gorSt == GorStBreathSweep || _gorSt == GorStGateTell || _gorSt == GorStMeleeWait ||
            (_gorSt == GorStCool && _gorBreathT > 0f));

        float GorillaWalkMul2283
        {
            get
            {
                if (!GorillaReworkActive) return 1f;
                if (_gorSt == GorStGateRun) return T2239.gorGateWalkMul;
                return _p2_2239 ? 0.80f : 0.70f; // slow deliberate stalking in the cooldown
            }
        }

        void ResetGorillaRework2283()
        {
            _gorSt = GorStCool;
            _gorT = T2239 != null ? Mathf.Max(0.6f, T2239.bp2239FirstS - 0.8f) : 1.0f;
            _gorBreathT = 0f;
            _gorLastMove = -1; _gorSubI = 0; _gorComboLeft = 0; _gorPulse = 0; _gorGateWave = 0; _gorSubT = 0f;
            _gorBag.Clear(); _gorFisDeg.Clear(); _gorBoulders.Clear(); _gorShatters.Clear();
            gorMoves2288 = gorBoulders2288 = gorShatters2288 = gorLeaps2290 = gorGlacierSlams2290 = gorBellySlides2290 = 0;
            if (_bossBody != null) _bossBody.transform.localPosition = Vector3.zero;
        }

        float GorBulletDmg(float mul = 1f) => BBulletDmg * T2239.bossDamageMul * (1f + T2239.floorBossDmgGrowth * FloorIdx) * mul;

        EB49 GorFireFrost(Vector2 at, Vector2 dir, float speed, float radius, string art, int colorHex, float dmgMul = 1f, int chill = 1)
        {
            var b = Fire49(at, dir.normalized * speed, radius, GorBulletDmg(dmgMul), E32(colorHex), art);
            if (b != null)
            {
                b.boss2239 = true;
                b.chill = chill;
                b.life = Mathf.Max(b.life, T2239.bp2239LifeS);
                bp2239Fired++;
            }
            return b;
        }

        void GorSpawnFrostZone2283(Vector2 center, float radius, float life)
        {
            _zones49.Add(new Zone49 { c = center, r = radius, t = life, kind = 0 });
            _ice.Add(new Ice37 { c = center, r = radius, sr = null, fx = -1 });
        }

        void GorillaWallUnstick2283(float dt)
        {
            if (_boss == null || GorillaHold2283) return;
            BossBounds(out var lo, out var hi);
            Vector2 c = (lo + hi) * 0.5f;
            Vector2 p = _boss.pos;
            Vector2 push = Vector2.zero;
            if (p.x < lo.x + 1.5f) push.x += (lo.x + 1.5f - p.x);
            else if (p.x > hi.x - 1.5f) push.x -= (p.x - (hi.x - 1.5f));
            if (p.y < lo.y + 1.3f) push.y += (lo.y + 1.3f - p.y);
            else if (p.y > hi.y - 1.3f) push.y -= (p.y - (hi.y - 1.3f));
            Vector2 probe = p;
            if (BossKitClamp2174(ref probe))
            {
                Vector2 toC = c - p;
                if (toC.sqrMagnitude > 0.01f) push += toC.normalized * 1.5f;
            }
            if (push.sqrMagnitude > 0.001f)
            {
                _boss.pos += push.normalized * Mathf.Min(push.magnitude, _boss.speed * 0.90f) * dt;
                BossKitClamp2174(ref _boss.pos);
            }
        }

        // ---------------- boulder shatter (hooked from UpdateBullets49 next to the Ox split calls) ----------------
        /// <summary>Called when a boss bullet expires or hits a wall with no bounces left. Gorilla boulders (oxSplit2277 == GorBoulderTag) queue a shatter.
        /// Ox split orbs use small positive counts, so the two never mix.</summary>
        const int GorBoulderTag = -7;
        void QueueGorShatter2288(EB49 b, Vector2 at)
        {
            if (b == null || b.oxSplit2277 != GorBoulderTag) return;
            b.oxSplit2277 = 0;
            _gorBoulders.Remove(b);
            Arena2239(out var lo, out var hi);
            Vector2 p = new Vector2(Mathf.Clamp(at.x, lo.x + 0.6f, hi.x - 0.6f), Mathf.Clamp(at.y, lo.y + 0.6f, hi.y - 0.6f));
            _gorShatters.Add(new GorShatterQ { p = p, dmg = b.dmg * 0.8f });
        }

        void FlushGorShatters2288()
        {
            // A boulder that hit the hero is gone without a shatter: just forget it.
            for (int i = _gorBoulders.Count - 1; i >= 0; i--) if (_gorBoulders[i] == null || !_gorBoulders[i].alive) _gorBoulders.RemoveAt(i);
            if (_gorShatters.Count == 0) return;
            var T = T2239;
            int n = Mathf.Max(3, T.gorBoulderShatterCount);
            for (int k = 0; k < _gorShatters.Count; k++)
            {
                var q = _gorShatters[k];
                float off = Random.Range(0f, 360f / n);
                for (int i = 0; i < n; i++)
                {
                    Vector2 d = Rot49(Vector2.right, off + 360f * i / n);
                    var sb = Fire49(q.p + d * 0.3f, d * T.gorBoulderShatterSpeed, 0.17f, q.dmg, E32(0xc0cbdc), "frost_mist");
                    if (sb != null) { sb.boss2239 = true; sb.chill = 1; sb.wg2239 = 0.06f; sb.life = 2.4f; bp2239Fired++; }
                }
                HellordAudio.Play("ice_shatter", 1.05f);
                gorShatters2288++;
            }
            _gorShatters.Clear();
        }

        // ---------------- move picking ----------------
        int PickNextGorMove2283()
        {
            if (_gorBag.Count == 0)
            {
                // Interleave 3 classic physical threats (0: Leap Smash, 4: Glacier Slam + Icicles, 5: Belly Slide)
                // with 3 distinct frost shooter/terrain moves (1: Fissure, 2: Frost Breath, 3: Frost Gate Cross-Lanes).
                int[] phys = { 0, 4, 5 };
                int[] shoot = { 1, 2, 3 };
                for (int i = phys.Length - 1; i > 0; i--) { int j = Random.Range(0, i + 1); int t = phys[i]; phys[i] = phys[j]; phys[j] = t; }
                for (int i = shoot.Length - 1; i > 0; i--) { int j = Random.Range(0, i + 1); int t = shoot[i]; shoot[i] = shoot[j]; shoot[j] = t; }
                for (int i = 0; i < 3; i++) { _gorBag.Add(phys[i]); _gorBag.Add(shoot[i]); }
                // no back-to-back repeats across bag boundaries
                if (_gorBag[0] == _gorLastMove && _gorBag.Count > 1) { int t = _gorBag[0]; _gorBag[0] = _gorBag[1]; _gorBag[1] = t; }
            }
            int pickIdx = 0;
            if (_gorBag[0] == _gorLastMove && _gorBag.Count > 1) pickIdx = 1;
            if (_gorBag[pickIdx] == 3 && !ShooterReady2239() && _gorBag.Count > 1)
                pickIdx = (pickIdx + 1) % _gorBag.Count;
            int mv = _gorBag[pickIdx];
            _gorBag.RemoveAt(pickIdx);
            _gorLastMove = mv;
            return mv;
        }

        float GorCooldown2288()
        {
            var T = T2239;
            return _p2_2239 ? Random.Range(T.gorCoolP2Min, T.gorCoolP2Max) : Random.Range(T.gorCoolP1Min, T.gorCoolP1Max);
        }

        bool _gorLockFaceWest;
        void StartGorMove2283(int mv)
        {
            var T = T2239; var e = _boss;
            Vector2 to = _heroPos - e.pos;
            Vector2 dir = to.sqrMagnitude > 0.01f ? to.normalized : Vector2.down;
            float deg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            _gorLockFaceWest = to.x < 0f;
            sc2239Steps++; bp2239Patterns++; gorMoves2288++;

            switch (mv)
            {
                case 0: // Leap Smash (classic Gorilla44 'L': parabolic jump, tracking shadow, clamped heavy AoE slam)
                    _gorSt = GorStMeleeWait;
                    _gorT = 0f;
                    sc2239Last = "gor_leap"; bp2239Last = "Leap Smash"; sc2239Melee++; gorLeaps2290++;
                    StartAtk44('L');
                    break;

                case 1: // Permafrost Fissure Slam
                    _gorSt = GorStFissureTell;
                    _gorT = T.gorFissureTellS;
                    _gorFisDeg.Clear();
                    {
                        int n = _p2_2239 ? T.gorFissureLanesP2 : T.gorFissureLanesP1;
                        float off = Random.value < 0.5f ? 0f : T.gorFissureSpacingDeg * 0.5f; // sometimes the player stands between lanes
                        for (int i = 0; i < n; i++)
                        {
                            float a = deg + (i - (n - 1) * 0.5f) * T.gorFissureSpacingDeg + off;
                            _gorFisDeg.Add(a);
                            Vector2 st = e.pos + Rot49(Vector2.right, a) * 1.2f;
                            /* HM-58 v7: no floor lane warning on Ice Fissure spell */
                        }
                    }
                    sc2239Last = "gor_fissure"; bp2239Last = "Permafrost Fissure"; sc2239Melee++;
                    Play("stomp_windup", true);
                    break;

                case 2: // Frost Breath Sweep
                    _gorSt = GorStBreathTell;
                    _gorT = T.gorBreathTellS;
                    if (DiyuBossB1CastFix53(3)) DiyuBossB1FaceDir53(3, to.x);
                    Vector2 gorMouthVis = DiyuBossB1CastFix53(3) ? DiyuBossB1Mouth53(false) : e.pos; // HM-58: align breath warning cone with open mouth
                    {
                        Vector2 toM = _heroPos - gorMouthVis;
                        float mDeg = toM.sqrMagnitude > 1e-4f ? Mathf.Atan2(toM.y, toM.x) * Mathf.Rad2Deg : deg;
                        float side = Random.value < 0.5f ? -1f : 1f;
                        _gorSweepSpan = (_p2_2239 ? T.gorBreathSweepP2 : T.gorBreathSweepP1) * -side; // sweep back across the player toward the other side
                        _gorSweepFrom = mDeg + side * T.gorBreathStartOffDeg;
                        _gorSweepDur = _p2_2239 ? T.gorBreathDurP2 : T.gorBreathDurP1;
                    }
                    sc2239Last = "gor_breath"; bp2239Last = "Frost Breath"; sc2239Pats++;
                    Play("roar", true);
                    HellordAudio.Play("frost_cleave", 0.75f);
                    /* HM-58 v7: no floor cone warning on Frost Breath */
                    break;

                case 3: // Frost Gate Cross-Lanes
                    _gorSt = GorStGateTell;
                    _gorT = T.gorGateTellS;
                    _gorGateWave = 0;
                    sc2239Last = "gor_gate"; bp2239Last = "Frost Gate Cross-Lanes"; sc2239WallSkills++;
                    Play("roar", true);
                    HellordAudio.Play("oxhead_roar", 0.85f);
                    break;

                case 4: // Glacier Slam + Falling Icicles (classic Gorilla44 'G')
                    _gorSt = GorStMeleeWait;
                    _gorT = 0f;
                    sc2239Last = "gor_glacier_slam"; bp2239Last = "Glacier Slam"; sc2239Melee++; gorGlacierSlams2290++;
                    StartAtk44('G');
                    break;

                case 5: // Belly Slide (classic Gorilla44 'S': fast ice-trail gap closer)
                    _gorSt = GorStMeleeWait;
                    _gorT = 0f;
                    sc2239Last = "gor_belly_slide"; bp2239Last = "Belly Slide"; sc2239Melee++; gorBellySlides2290++;
                    StartAtk44('S');
                    break;
            }
            if (showDebug) Debug.Log("[gorRework2] start " + sc2239Last + " p2=" + _p2_2239 + " t=" + runTime.ToString("0.0"));
        }

        void EndGorMove2283()
        {
            var T = T2239;
            if (_gorComboLeft > 0)
            {
                _gorComboLeft--;
                _gorSt = GorStComboGap;
                _gorT = T.gorComboGapS;
                return;
            }
            _gorSt = GorStCool;
            _gorT = GorCooldown2288();
            _gorBreathT = T.gorBreathPauseS;
            sc2239Rests++;
            Play("idle", true);
        }

        // ---------------- moves ----------------
        void GorThrowBoulders2288()
        {
            var T = T2239; var e = _boss;
            Vector2 m = DiyuBossB1CastFix53(3) ? DiyuBossB1Hand53() : Muzzle2239; // HM-53 cast fix: thrown from the fist
            Vector2 lead = Lead2239(m, T.gorBoulderSpeed) - m;
            float deg = lead.sqrMagnitude > 0.01f ? Mathf.Atan2(lead.y, lead.x) * Mathf.Rad2Deg : _gorAimDeg;
            int n = _p2_2239 ? T.gorBoulderCountP2 : T.gorBoulderCountP1;
            int bnc = _p2_2239 ? T.gorBoulderBouncesP2 : T.gorBoulderBouncesP1;
            for (int i = 0; i < n; i++)
            {
                float a = deg + (i - (n - 1) * 0.5f) * T.gorBoulderSpreadDeg;
                Vector2 d = Rot49(Vector2.right, a);
                var b = GorFireFrost(DiyuBossB1CastFix53(3) ? m : m + d * 0.9f, d, T.gorBoulderSpeed, // HM-53 gorilla cast: boulder starts on the fist
                T.gorBoulderRadius, T.gorBoulderArt, 0x2ce8f5, 1.15f, 1);
                if (b == null) continue;
                b.bnc2239 = Mathf.Max(1, bnc);
                b.oxSplit2277 = GorBoulderTag;
                b.life = T.gorBoulderLifeS;
                _gorBoulders.Add(b);
                gorBoulders2288++;
            }
            Play("horn_strike", true);
            HellordAudio.Play("frost_cleave", 0.8f);
            _squash = 0.16f;
            ScreenShake.Add(0.8f, 0.12f);
        }

        void GorFissurePulse2288(int pulse)
        {
            var T = T2239; var e = _boss;
            int pulses = Mathf.Max(2, T.gorFissurePulses);
            Arena2239(out var lo, out var hi);
            for (int k = 0; k < _gorFisDeg.Count; k++)
            {
                Vector2 d = Rot49(Vector2.right, _gorFisDeg[k]);
                float dist = 1.4f + pulse * T.gorFissureSpacingU;
                Vector2 p = e.pos + d * dist;
                if (p.x < lo.x + 0.3f || p.x > hi.x - 0.3f || p.y < lo.y + 0.3f || p.y > hi.y - 0.3f) continue;
                // frost node bursting out of the floor: a short-lived frost_ring plus two small frost_mist shards creeping outward along the lane
                var node = GorFireFrost(p, d, T.gorFissureNodeSpeed, 0.20f, "frost_ring", 0x2ce8f5, 1f, 1);
                if (node != null) node.life = T.gorFissureNodeLifeS;
                bool patch = pulses >= 4 ? (pulse == 1 || pulse == 3) : pulse == 1;
                if (patch) GorSpawnFrostZone2283(p, T.gorFissureIceR, T.gorFissureIceLifeS);
            }
            HellordAudio.Play("ice_shatter", 1.25f - pulse * 0.05f);
        }

        void GorBreathPacket2288(float deg)
        {
            var T = T2239;
            Vector2 m = DiyuBossB1CastFix53(3) ? DiyuBossB1Mouth53() : Muzzle2239; // HM-53 cast fix: breath from the mouth
            for (int i = -1; i <= 1; i++)
            {
                float a = deg + i * T.gorBreathConeDeg * 0.5f;
                Vector2 d = Rot49(Vector2.right, a);
                float sp = T.gorBreathSpeed * (i == 0 ? 1f : 0.94f);
                var b = GorFireFrost(DiyuBossB1CastFix53(3) ? m : m + d * 0.8f, d, sp, // HM-53 gorilla cast: first breath packet starts on the mouth
                0.18f, i == 0 ? "frost_ring" : "frost_mist", i == 0 ? 0x2ce8f5 : 0xc0cbdc, 0.9f, 1);
                if (b != null) b.life = 3.2f;
            }
        }

        BossPat2239 GorGatePat2288(int volleys)
        {
            var T = T2239;
            return new BossPat2239
            {
                name = "Frost Gate Cross-Lanes", kind = 6, wsMode = 1, bullet = "frost_ring", colorHex = 0x2ce8f5,
                count = 1, speed = T.gorGateShotSpeed, spreadDeg = 0f, volleys = Mathf.Max(1, volleys), volleyGapS = T.gorGateVolleyGapS,
                bounces = 0, radius = 0.20f, dmgMul = 1.0f, fireSfx = "ice_shatter", fireSfxPitch = 1.1f
            };
        }

        /// <summary>Start the ready shooters on the given walls straight out of the wall (corridor lanes), with lane telegraphs.</summary>
        int GorGateFire2288(bool north, int volleys, float delay)
        {
            var p = GorGatePat2288(volleys);
            int fired = 0;
            foreach (var w in _ws2239)
            {
                if (!w.e.alive || w.e.ws2239 <= 0 || w.st != 0) continue;
                bool isN = w.wall == 0;
                if (isN != north) continue;
                if (delay > 0.01f) { w.pat = p; w.st = 3; w.t = delay; w.delay = delay; w.charge = T2239.gorGateChargeS; w.combo = false; w.volLeft = 0; w.shotI = 0; }
                else StartShooter2239(w, p, T2239.gorGateChargeS, false);
                fired++;
            }
            if (fired > 0) HellordAudio.Play(T2239.bp2239ShooterChargeSfx, T2239.bp2239ShooterChargePitch);
            return fired;
        }

        void UpdateGorillaRework2283(float dt)
        {
            var T = T2239; var e = _boss;
            UpdateSigns2239(dt);
            UpdateWsFlash2239(dt);
            FlushGorShatters2288();

            if (!_p2_2239 && !_p2Pend2239 && e.hp < e.maxHp * T.bp2239Phase2At) _p2Pend2239 = true;
            if (_bossIntroT > 0f) return;
            if (_gorSt == GorStMeleeWait)
            {
                _gorT += dt;
                if (_bs != BS.Walk && _gorT < 8.5f) return;
                if (_bs != BS.Walk) { _air44 = false; if (_bossBody) _bossBody.transform.localPosition = Vector3.zero; EndTrail44(); Go(BS.Walk, 0f); }
                EndGorMove2283();
                return;
            }
            if (_bs != BS.Walk) return;

            GorillaWallUnstick2283(dt);

            switch (_gorSt)
            {
                case GorStCool:
                    if (_p2Pend2239)
                    {
                        _p2Pend2239 = false;
                        Phase2_2239();
                        _gorT = Mathf.Max(_gorT, 0.9f);
                        _gorBreathT = 0.35f;
                    }
                    if (_gorBreathT > 0f) _gorBreathT -= dt;
                    _gorT -= dt;
                    sc2239RestTime += dt;
                    if (_gorT > 0f) return;
                    // Phase 2: an occasional 2-move combo (clear 0.60 s gap), never more.
                    _gorComboLeft = _p2_2239 && Random.value < T.gorComboChanceP2 ? 1 : 0;
                    StartGorMove2283(PickNextGorMove2283());
                    return;

                case GorStComboGap:
                    _gorT -= dt;
                    if (_gorT > 0f) return;
                    StartGorMove2283(PickNextGorMove2283());
                    return;

                case GorStBoulderTell:
                    _gorT -= dt; sc2239TellTime += dt;
                    _squash = Mathf.MoveTowards(_squash, -0.14f, dt * 0.5f);
                    if (_gorT > 0f) return;
                    GorThrowBoulders2288();
                    EndGorMove2283();
                    return;

                case GorStFissureTell:
                    _gorT -= dt; sc2239TellTime += dt;
                    _squash = Mathf.MoveTowards(_squash, -0.18f, dt * 0.5f);
                    if (_gorT > 0f) return;
                    _gorSt = GorStFissureRun;
                    _gorPulse = 0;
                    _gorSubT = 0f;
                    Play("stomp_strike", true);
                    HellordAudio.Play("oxhead_stomp_strike", 0.9f);
                    ScreenShake.Add(1.4f, 0.16f);
                    _squash = 0.20f;
                    return;

                case GorStFissureRun:
                    _gorSubT -= dt;
                    if (_gorSubT > 0f) return;
                    GorFissurePulse2288(_gorPulse);
                    _gorPulse++;
                    if (_gorPulse >= Mathf.Max(2, T.gorFissurePulses)) { EndGorMove2283(); return; }
                    _gorSubT = T.gorFissurePulseGapS;
                    return;

                case GorStBreathTell:
                    _gorT -= dt; sc2239TellTime += dt;
                    _squash = Mathf.MoveTowards(_squash, -0.10f, dt * 0.4f);
                    if (_gorT > 0f) return;
                    _gorSt = GorStBreathSweep;
                    _gorSweepT = 0f;
                    _gorSubT = 0f;
                    return;

                case GorStBreathSweep:
                {
                    _gorSweepT += dt;
                    float u = Mathf.Clamp01(_gorSweepT / Mathf.Max(0.1f, _gorSweepDur));
                    float deg = _gorSweepFrom + _gorSweepSpan * u;
                    _gorSubT -= dt;
                    if (_gorSubT <= 0f)
                    {
                        GorBreathPacket2288(deg);
                        _gorSubT += Mathf.Max(0.05f, T.gorBreathPacketGapS);
                        _squash = 0.05f;
                    }
                    if (_gorSweepT < _gorSweepDur) return;
                    EndGorMove2283();
                    return;
                }

                case GorStGateTell:
                    _gorT -= dt; sc2239TellTime += dt;
                    if (_gorT > 0f) return;
                    _gorSt = GorStGateRun;
                    _gorSubT = 0f;
                    {
                        int fired;
                        if (_p2_2239)
                        {
                            // N pair first, W+E pair follows after a clear gap
                            fired = GorGateFire2288(true, 2, 0f);
                            int side = GorGateFire2288(false, 2, T.gorGateChargeS + 2 * T.gorGateVolleyGapS + T.gorGateP2PairGapS);
                            if (fired == 0 && side > 0) { }
                            _gorGateWave = 1;
                        }
                        else fired = GorGateFire2288(false, T.gorGateVolleysP1, 0f);
                        if (fired == 0 && !_p2_2239) GorGateFire2288(true, T.gorGateVolleysP1, 0f); // side shooters broken: use the N pair
                    }
                    return;

                case GorStGateRun:
                    _gorSubT += dt;
                    if (ShootersBusy2239(false)) { if (_gorSubT < 8f) return; }
                    EndGorMove2283();
                    return;
            }
        }
    }
}
