using System.Collections.Generic;
using PixelFXPack;
using UnityEngine;

// Horse-Face (Boss 3 - Pestle Warden / Mortar Pit Cavalry) rework:
// Distinct from Ox-Head (heavy fans/orbs/stomp/charge) and Ice Gorilla (frost fissures/breath/gates/leap/glacier-slam/belly-slide).
// Interleaves 3 classic physical/melee Horse-Face threats with 3 distinct Mortar Pit geometric/artillery shooter moves,
// clean 1x projectiles ONLY (rice_grain, hook_orbit, archer, native 1x ws_bullet_mortar.png; zero ice_sniper),
// paced cooldowns with real breathing room, wall-clamped mobility, and zero movement stalls.
//   0. Spinning Multi-Thrust Combo (horse_spear_combo): classic _spear BS.LungeTell -> BS.Lunge chain (2 thrusts P1 / 3 P2)
//      using spin_loop + narrow locked red lanes + 2 perpendicular 1x rice_grain wake darts per thrust.
//   1. Whirlwind Pestle Spiral (horse_spiral): planted spin_loop firing a readable 3-arm (P1) / 4-arm (P2) rotating spiral
//      of 1x hook_orbit / rice_grain bolts (6 volleys P1 / 8 P2).
//   2. Piercing Cross-Volley (horse_cross_lanes): leap-in hop + alternating cardinal (+) and diagonal (x) 8-way lance waves
//      of crisp 1x archer darts (2 waves P1 / 3 waves P2).
//   3. Mortar Wall Barrage (horse_mortar_barrage): calls Mortar Pit's 4 themed Mortar wall shooters (mode 4 LaunchMortar2239)
//      to lob native 1x ws_bullet_mortar.png shells onto warn_landing rings while Horse-Face stalks calmly (no boss bullet spam).
//   4. Pestle Overhead Slam (horse_pestle_slam): classic BS.Sweep (pestle_overhead_slam + 130-deg cone + HorseSlamHit53)
//      with gap-closer lunge when far, plus a crisp 5-dart (P1) / 7-dart (P2) 1x archer shockwave wedge on strike.
//   5. Rice Sack Barrage (horse_sack_lob): classic animated boss_horseface_rice_sack throw (2 sacks P1 / 3 P2) with
//      warn_landing tells; each sack deals AoE damage and pops into a crisp 6-grain (P1) / 8-grain (P2) 1x rice_grain ring.
namespace Hellord
{
    public partial class HellordGame
    {
        const int HorseStCool = 0, HorseStComboGap = 1,
            HorseStSpiralTell = 2, HorseStSpiralRun = 3,
            HorseStCrossTell = 4, HorseStCrossRun = 5,
            HorseStMortarTell = 6, HorseStMortarRun = 7,
            HorseStSackTell = 8, HorseStSackRun = 9,
            HorseStMeleeWait = 10;

        int _hfSt, _hfLastMove = -1, _hfComboLeft, _hfSubI, _hfSubLeft;
        float _hfT, _hfSubT, _hfBreathT, _hfAimDeg, _hfSpinDeg;
        readonly List<int> _hfBag = new List<int>();
        public int horseMoves2292, horseSpears2292, horsePestleSlams2292, horseSacks2292, horseSpirals2292, horseCrosses2292, horseMortars2292;

        bool HorseReworkActive => On2239 && Script2239 && T2239.horseReworkOn && BossKind44 == 2;

        // Stand still only during tells, planted spiral/cross/sack animations, melee wait, and the short breath pause after a move.
        bool HorseHold2292 => HorseReworkActive && (
            _hfSt == HorseStSpiralTell || _hfSt == HorseStSpiralRun ||
            _hfSt == HorseStCrossTell || _hfSt == HorseStCrossRun ||
            _hfSt == HorseStMortarTell ||
            _hfSt == HorseStSackTell || _hfSt == HorseStSackRun ||
            _hfSt == HorseStMeleeWait ||
            (_hfSt == HorseStCool && _hfBreathT > 0f));

        float HorseWalkMul2292
        {
            get
            {
                if (!HorseReworkActive) return 1f;
                if (_hfSt == HorseStMortarRun) return T2239.horseMortarWalkMul;
                return _p2_2239 ? 0.88f : 0.76f;
            }
        }

        void ResetHorseRework2292()
        {
            _hfSt = HorseStCool;
            _hfT = T2239 != null ? Mathf.Max(0.65f, T2239.bp2239FirstS - 0.7f) : 1.0f;
            _hfBreathT = 0f;
            _hfLastMove = -1; _hfComboLeft = 0; _hfSubI = 0; _hfSubLeft = 0; _hfSubT = 0f;
            _hfBag.Clear();
            horseMoves2292 = horseSpears2292 = horsePestleSlams2292 = horseSacks2292 = horseSpirals2292 = horseCrosses2292 = horseMortars2292 = 0;
        }

        float HorseBulletDmg(float mul = 1f) => BBulletDmg * T2239.bossDamageMul * (1f + T2239.floorBossDmgGrowth * FloorIdx) * mul;

        EB49 HorseFire1x(Vector2 at, Vector2 dir, float speed, float radius, string art, int colorHex, float dmgMul = 1f, bool lance = false)
        {
            var b = Fire49(at, dir.normalized * speed, radius, HorseBulletDmg(dmgMul), E32(colorHex), art);
            if (b != null)
            {
                b.boss2239 = true;
                b.life = Mathf.Max(b.life, T2239.bp2239LifeS);
                bp2239Fired++;
                StyleHorseBullet2293(b, lance);
            }
            return b;
        }

        /// <summary>v2 (VH: arrow-like bullets too small and bad, burst bullets super small) used Mortar Pit's ws_bullet_mortar.png for every
        /// Horse-Face bullet; VH then said he didn't like how those projectiles look (grey iron bomb pot). v3 uses MoneyMaker's custom
        /// Horse-Face strips: horse_bullet_orb (crimson-gold orb, never rotated) or horse_bullet_lance (spearhead bolt facing +X,
        /// rotated to its velocity). Both native 1x, 4 frames at bp2239WsBulletFrameS. Falls back to the v2 mortar strip if missing.
        /// Hit radius unchanged.</summary>
        void StyleHorseBullet2293(EB49 b, bool lance)
        {
            if (b.sr == null) return;
            var strip = BossWsArt2239.HorseBulletStrip2294(lance ? "horse_bullet_lance" : "horse_bullet_orb");
            if (strip == null) strip = BossWsArt2239.BulletStrip("mortar");
            else b.lanceRot2294 = lance;
            if (strip == null) return;
            b.own1998 = true; b.wsFr2239 = strip; b.wsAge2239 = 0f;
            b.sr.sprite = strip[0]; b.sr.color = Color.white;
            if (b.core != null) b.core.enabled = false;
            b.sr.transform.localScale = Vector3.one;
            b.sr.transform.localRotation = Quaternion.identity;
            if (b.lanceRot2294) AimLance2294(b);
        }

        /// <summary>HM-38 v3: point a Horse-Face lance (drawn facing +X) along its current velocity.</summary>
        void AimLance2294(EB49 b)
        {
            if (b.sr == null || b.v.sqrMagnitude < 1e-6f) return;
            b.sr.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(b.v.y, b.v.x) * Mathf.Rad2Deg);
        }

        void HorseWallUnstick2292(float dt)
        {
            if (_boss == null || HorseHold2292) return;
            BossBounds(out var lo, out var hi);
            Vector2 c = (lo + hi) * 0.5f;
            Vector2 p = _boss.pos;
            Vector2 push = Vector2.zero;
            if (p.x < lo.x + 1.4f) push.x += (lo.x + 1.4f - p.x);
            else if (p.x > hi.x - 1.4f) push.x -= (p.x - (hi.x - 1.4f));
            if (p.y < lo.y + 1.2f) push.y += (lo.y + 1.2f - p.y);
            else if (p.y > hi.y - 1.2f) push.y -= (p.y - (hi.y - 1.2f));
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

        // ---------------- hooks from BS.Lunge / BS.Sweep / Sack landing ----------------
        void HorseSpearWake2292(Vector2 at, Vector2 dir)
        {
            if (!HorseReworkActive) return;
            Vector2 perp = new Vector2(-dir.y, dir.x);
            float spd = T2239.horseWakeSpeed;
            HorseFire1x(at + perp * 0.35f, perp, spd, 0.17f, "mortar_orb", 0xfeae34, 0.85f);
            HorseFire1x(at - perp * 0.35f, -perp, spd, 0.17f, "mortar_orb", 0xfeae34, 0.85f);
        }

        void HorseSweepShock2292(Vector2 origin, float aimDeg)
        {
            if (!HorseReworkActive) return;
            int n = _p2_2239 ? 7 : 5;
            float arc = _p2_2239 ? 78f : 60f;
            float spd = T2239.horseSweepWaveSpeed;
            for (int i = 0; i < n; i++)
            {
                float a = aimDeg + (n > 1 ? Mathf.Lerp(-arc * 0.5f, arc * 0.5f, i / (float)(n - 1)) : 0f);
                Vector2 d = Rot49(Vector2.right, a);
                HorseFire1x(origin + d * 0.8f, d, spd, 0.18f, "mortar_orb", 0xfee761, 0.90f, true); // lance
            }
        }

        void HorseSackPop2292(Vector2 at)
        {
            if (!HorseReworkActive) return;
            int n = _p2_2239 ? T2239.horseSackPopP2 : T2239.horseSackPopP1;
            float off = Random.Range(0f, 360f / Mathf.Max(1, n));
            for (int i = 0; i < n; i++)
            {
                Vector2 d = Rot49(Vector2.right, off + 360f * i / n);
                var b = HorseFire1x(at + d * 0.3f, d, T2239.horseSackPopSpeed, 0.16f, "mortar_orb", 0xfeae34, 0.80f);
                if (b != null) b.life = 2.6f;
            }
        }

        // ---------------- move picking ----------------
        int PickNextHorseMove2292()
        {
            if (_hfBag.Count == 0)
            {
                // Interleave 3 physical threats (0: Spear Multi-Thrust, 4: Pestle Overhead Slam, 5: Rice Sack Barrage)
                // with 3 Mortar Pit shooter moves (1: Whirlwind Spiral, 2: Piercing Cross-Volley, 3: Mortar Wall Barrage).
                int[] phys = { 0, 4, 5 };
                int[] shoot = { 1, 2, 3 };
                for (int i = phys.Length - 1; i > 0; i--) { int j = Random.Range(0, i + 1); int t = phys[i]; phys[i] = phys[j]; phys[j] = t; }
                for (int i = shoot.Length - 1; i > 0; i--) { int j = Random.Range(0, i + 1); int t = shoot[i]; shoot[i] = shoot[j]; shoot[j] = t; }
                for (int i = 0; i < 3; i++) { _hfBag.Add(phys[i]); _hfBag.Add(shoot[i]); }
                if (_hfBag[0] == _hfLastMove && _hfBag.Count > 1) { int t = _hfBag[0]; _hfBag[0] = _hfBag[1]; _hfBag[1] = t; }
            }
            int pickIdx = 0;
            if (_hfBag[0] == _hfLastMove && _hfBag.Count > 1) pickIdx = 1;
            if (_hfBag[pickIdx] == 3 && !ShooterReady2239() && _hfBag.Count > 1)
                pickIdx = (pickIdx + 1) % _hfBag.Count;
            int mv = _hfBag[pickIdx];
            _hfBag.RemoveAt(pickIdx);
            _hfLastMove = mv;
            return mv;
        }

        float HorseCooldown2292()
        {
            var T = T2239;
            return _p2_2239 ? Random.Range(T.horseCoolP2Min, T.horseCoolP2Max) : Random.Range(T.horseCoolP1Min, T.horseCoolP1Max);
        }

        bool _hfLockFaceWest;
        void StartHorseMove2292(int mv)
        {
            var T = T2239; var e = _boss;
            Vector2 to = _heroPos - e.pos;
            Vector2 dir = to.sqrMagnitude > 0.01f ? to.normalized : Vector2.down;
            float deg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            _hfLockFaceWest = to.x < 0f;
            sc2239Steps++; bp2239Patterns++; horseMoves2292++;

            switch (mv)
            {
                case 0: // Spinning Multi-Thrust Combo (classic Horse-Face _spear combo)
                    _hfSt = HorseStMeleeWait;
                    _hfT = 0f;
                    sc2239Last = "horse_spear_combo"; bp2239Last = "Spear Multi-Thrust"; sc2239Melee++; horseSpears2292++;
                    _spear = true;
                    _spearLeft = _p2_2239 ? 3 : 2;
                    _spearThenCharge = false;
                    _spearFollow = false;
                    StartAttack(BS.LungeTell);
                    break;

                case 1: // Whirlwind Pestle Spiral
                    _hfSt = HorseStSpiralTell;
                    _hfT = T.horseSpiralTellS;
                    _hfSpinDeg = deg;
                    _hfSubLeft = _p2_2239 ? T.horseSpiralVolleysP2 : T.horseSpiralVolleysP1;
                    _hfSubI = 0;
                    _hfSubT = 0f;
                    sc2239Last = "horse_spiral"; bp2239Last = "Whirlwind Spiral"; sc2239Pats++; horseSpirals2292++;
                    Play("gore_windup_E", true);
                    HellordAudio.Play("oxhead_horn_windup", 1.15f);
                    /* HM-58 v7: no floor warning on Horse Soul-Spiral */
                    break;

                case 2: // Piercing Cross-Volley (+ / x alternating 8-way lance waves)
                    _hfSt = HorseStCrossTell;
                    _hfT = T.horseCrossTellS;
                    _hfSubLeft = _p2_2239 ? 3 : 2;
                    _hfSubI = 0;
                    _hfSubT = 0f;
                    sc2239Last = "horse_cross_lanes"; bp2239Last = "Piercing Cross-Volley"; sc2239Pats++; horseCrosses2292++;
                    Play("roar", true); // triggers Horse-Face's leap_in hop animation!
                    HellordAudio.Play("oxhead_roar", 1.2f);
                    /* HM-58 v7: no floor warning on Horse Cross-Volley */
                    break;

                case 3: // Mortar Wall Barrage (themed Mortar Pit wall shooters, mode 4 shells)
                    _hfSt = HorseStMortarTell;
                    _hfT = T.horseMortarTellS;
                    sc2239Last = "horse_mortar_barrage"; bp2239Last = "Mortar Barrage"; sc2239WallSkills++; horseMortars2292++;
                    Play("roar", true);
                    HellordAudio.Play("oxhead_roar", 1.05f);
                    break;

                case 4: // Pestle Overhead Slam (classic BS.Sweep + gap closer if far + shockwave wedge)
                    _hfSt = HorseStMeleeWait;
                    _hfT = 0f;
                    sc2239Last = "horse_pestle_slam"; bp2239Last = "Pestle Overhead Slam"; sc2239Melee++; horsePestleSlams2292++;
                    _spear = false; _spearLeft = 0; _spearThenCharge = false; _spearFollow = false;
                    StartAttack(to.magnitude > HornReach * 1.15f ? BS.LungeTell : BS.Sweep);
                    break;

                case 5: // Rice Sack Barrage (classic animated rice sack throws with grain-burst landing)
                    _hfSt = HorseStSackTell;
                    _hfT = T.horseSackTellS;
                    _hfSubLeft = _p2_2239 ? 3 : 2;
                    _hfSubI = 0;
                    _hfSubT = 0f;
                    _hfAimDeg = deg;
                    sc2239Last = "horse_sack_lob"; bp2239Last = "Rice Sack Barrage"; sc2239Melee++; horseSacks2292++;
                    Play("stomp_windup", true);
                    HellordAudio.Play("oxhead_stomp_windup", 1.15f);
                    break;
            }
            if (showDebug) Debug.Log("[horseRework] start " + sc2239Last + " p2=" + _p2_2239 + " t=" + runTime.ToString("0.0"));
        }

        void EndHorseMove2292()
        {
            var T = T2239;
            if (_hfComboLeft > 0)
            {
                _hfComboLeft--;
                _hfSt = HorseStComboGap;
                _hfT = T.horseComboGapS;
                return;
            }
            _hfSt = HorseStCool;
            _hfT = HorseCooldown2292();
            _hfBreathT = T.horseBreathPauseS;
            sc2239Rests++;
            Play("idle", true);
        }

        int HorseMortarFire2292()
        {
            var T = T2239;
            _mortTargets2239.Clear();
            int shells = _p2_2239 ? 3 : 2;
            var p = new BossPat2239
            {
                name = "Mortar Wall Barrage",
                kind = 6,
                wsMode = 4,
                bullet = "mortar_orb",
                colorHex = 0xfeae34,
                count = 1,
                speed = 7.5f,
                spreadDeg = 0f,
                volleys = 1,
                volleyGapS = 0.45f,
                radius = 0.20f,
                dmgMul = 0.95f,
                fireSfx = "magma_rock_launch",
                fireSfxPitch = 1.05f
            };
            int fired = 0;
            for (int i = 0; i < _ws2239.Count && fired < shells; i++)
            {
                var w = _ws2239[(i + horseMortars2292) % _ws2239.Count];
                if (!w.e.alive || w.e.ws2239 <= 0 || w.st != 0) continue;
                float delay = fired * 0.28f;
                if (delay > 0.01f) { w.pat = p; w.st = 3; w.t = delay; w.charge = T.horseMortarChargeS; w.combo = false; }
                else StartShooter2239(w, p, T.horseMortarChargeS, false);
                fired++;
            }
            if (fired > 0) HellordAudio.Play(T.bp2239ShooterChargeSfx, T.bp2239ShooterChargePitch);
            return fired;
        }

        void UpdateHorseRework2292(float dt)
        {
            var T = T2239; var e = _boss;
            UpdateSigns2239(dt);
            UpdateWsFlash2239(dt);
            UpdateMortars2239(dt);

            if (!_p2_2239 && !_p2Pend2239 && e.hp < e.maxHp * T.bp2239Phase2At) _p2Pend2239 = true;
            if (_bossIntroT > 0f) return;

            if (_hfSt == HorseStMeleeWait)
            {
                _hfT += dt;
                if (_bs != BS.Walk && _hfT < 8.5f) return;
                if (_bs != BS.Walk) { _spear = false; _spearLeft = 0; _spearThenCharge = false; Go(BS.Walk, 0f); }
                EndHorseMove2292();
                return;
            }
            if (_bs != BS.Walk) return;

            HorseWallUnstick2292(dt);

            switch (_hfSt)
            {
                case HorseStCool:
                    if (_p2Pend2239)
                    {
                        _p2Pend2239 = false;
                        Phase2_2239();
                        _hfT = Mathf.Max(_hfT, 0.80f);
                        _hfBreathT = 0.35f;
                    }
                    if (_hfBreathT > 0f) _hfBreathT -= dt;
                    _hfT -= dt;
                    sc2239RestTime += dt;
                    if (_hfT > 0f) return;
                    _hfComboLeft = (_p2_2239 && Random.value < T.horseComboChanceP2) ? 1 : 0;
                    StartHorseMove2292(PickNextHorseMove2292());
                    return;

                case HorseStComboGap:
                    _hfT -= dt;
                    if (_hfT > 0f) return;
                    StartHorseMove2292(PickNextHorseMove2292());
                    return;

                case HorseStSpiralTell:
                    _hfT -= dt; sc2239TellTime += dt;
                    _squash = Mathf.MoveTowards(_squash, -0.10f, dt * 0.5f);
                    if (_hfT > 0f) return;
                    _hfSt = HorseStSpiralRun;
                    _hfSubT = 0f;
                    Play("gore_loop_E");
                    return;

                case HorseStSpiralRun:
                    _hfSubT -= dt;
                    if (_hfSubT > 0f) return;
                    {
                        Vector2 m = DiyuBossB1CastFix53(2) ? DiyuBossB1Mouth53() : Muzzle2239; // HM-53 cast fix
                        int arms = _p2_2239 ? 4 : 3;
                        float stepDeg = (_p2_2239 ? 16f : 19f) * ((horseSpirals2292 & 1) == 0 ? 1f : -1f);
                        float ang = _hfSpinDeg + _hfSubI * stepDeg;
                        string art = (_hfSubI & 1) == 0 ? "mortar_orb" : "mortar_orb";
                        int hex = (_hfSubI & 1) == 0 ? 0xfee761 : 0xfeae34;
                        for (int i = 0; i < arms; i++)
                        {
                            Vector2 d = Rot49(Vector2.right, ang + 360f * i / arms);
                            HorseFire1x(m + d * 0.7f, d, T.horseSpiralSpeed, 0.19f, art, hex, 0.90f);
                        }
                        if (_hfSubI % 2 == 0) HellordAudio.Play("oxhead_horn_strike", 1.25f);
                        _squash = 0.06f;
                        _hfSubI++;
                        _hfSubLeft--;
                        if (_hfSubLeft <= 0) { EndHorseMove2292(); return; }
                        _hfSubT = T.horseSpiralGapS;
                    }
                    return;

                case HorseStCrossTell:
                    _hfT -= dt; sc2239TellTime += dt;
                    if (_hfT > 0f) return;
                    _hfSt = HorseStCrossRun;
                    _hfSubT = 0f;
                    return;

                case HorseStCrossRun:
                    _hfSubT -= dt;
                    if (_hfSubT > 0f) return;
                    {
                        Vector2 m = DiyuBossB1CastFix53(2) ? DiyuBossB1Mouth53() : Muzzle2239; // HM-53 cast fix
                        float baseDeg = (_hfSubI & 1) == 0 ? 0f : 22.5f;
                        int rays = 8;
                        for (int i = 0; i < rays; i++)
                        {
                            Vector2 d = Rot49(Vector2.right, baseDeg + 360f * i / rays);
                            HorseFire1x(m + d * 0.8f, d, T.horseCrossSpeed, 0.18f, "mortar_orb", (_hfSubI & 1) == 0 ? 0xfee761 : 0xf77622, 0.95f, true); // lance
                        }
                        Play("horn_strike", true);
                        HellordAudio.Play("oxhead_horn_strike", 1.15f);
                        ScreenShake.Add(0.9f, 0.12f);
                        _squash = 0.14f;
                        _hfSubI++;
                        _hfSubLeft--;
                        if (_hfSubLeft <= 0) { EndHorseMove2292(); return; }
                        _hfSubT = T.horseCrossGapS;
                    }
                    return;

                case HorseStMortarTell:
                    _hfT -= dt; sc2239TellTime += dt;
                    if (_hfT > 0f) return;
                    _hfSt = HorseStMortarRun;
                    _hfSubT = 0f;
                    if (HorseMortarFire2292() == 0) { EndHorseMove2292(); return; }
                    return;

                case HorseStMortarRun:
                    _hfSubT += dt;
                    if ((ShootersBusy2239(false) || _mort2239.Count > 0) && _hfSubT < 6.5f) return;
                    EndHorseMove2292();
                    return;

                case HorseStSackTell:
                    _hfT -= dt; sc2239TellTime += dt;
                    _squash = Mathf.MoveTowards(_squash, -0.14f, dt * 0.6f);
                    if (_hfT > 0f) return;
                    _hfSt = HorseStSackRun;
                    _hfSubT = 0f;
                    return;

                case HorseStSackRun:
                    _hfSubT -= dt;
                    if (_hfSubT > 0f) return;
                    {
                        Arena2239(out var lo, out var hi);
                        Vector2 tgt = _heroPos;
                        if (_hfSubI > 0)
                        {
                            // Bracket the player's strafe direction cleanly
                            float sign = (_hfSubI & 1) == 1 ? 1f : -1f;
                            Vector2 perp = new Vector2(-(_heroPos - e.pos).y, (_heroPos - e.pos).x);
                            if (perp.sqrMagnitude > 0.01f) perp.Normalize(); else perp = Vector2.right;
                            tgt = _heroPos + _heroVel37 * 0.45f + perp * sign * 2.4f;
                            tgt.x = Mathf.Clamp(tgt.x, lo.x + 1.2f, hi.x - 1.2f);
                            tgt.y = Mathf.Clamp(tgt.y, lo.y + 1.2f, hi.y - 1.2f);
                        }
                        bool west = tgt.x < e.pos.x;
                        Play("stomp_strike", true);
                        HellordAudio.Play("oxhead_stomp_strike", 1.15f);
                        HorseThrowSackAt2292(west, tgt);
                        _squash = 0.14f;
                        _hfSubI++;
                        _hfSubLeft--;
                        if (_hfSubLeft <= 0) { EndHorseMove2292(); return; }
                        _hfSubT = T.horseSackGapS;
                    }
                    return;
            }
        }
    }
}
