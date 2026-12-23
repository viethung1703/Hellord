using System;
using System.Collections.Generic;
using PixelFXPack;
using UnityEngine;

// t2239 (VH Dec 16: "bosses feel too easy and redo a bit to match new shoot em up style and room"): ONE shared, data-driven boss
// bullet-pattern layer for every boss (Ox-Head / Ice Gorilla / Qilin Chariot / Horse-Face), built on the regular demons' bullets
// (Fire49 + their t1975 / t2002 bullet art by src key) instead of the v0.0.46 code-drawn PLACEHOLDER46 sprites.
//   * Each boss has its own pattern list in HellordTuning (bp2239Ox / Gorilla / Qilin / Horse). A pattern = kind + bullet art + numbers.
//     kinds: 0 aimed burst, 1 ring with a gap, 2 rotating spiral, 3 fan (alternating offsets), 4 wall of bullets with a dodge lane
//     (spawned from the arena wall behind the boss), 5 bouncing fan (bullets reflect off the arena walls 'bounces' times).
//   * Every pattern: the boss stops, plays its own windup row (anim) for tellS (>= bp2239MinTellS), PixelBossWarn decal under it,
//     dust puff at the muzzle; only then the volleys fire. The melee cycle (charges / stomps / sweeps) is held while a pattern runs
//     (v0.0.46 scheduler _busy46), so the two never overlap.
//   * Phase 2 below bp2239Phase2At HP: roar, a short add wave from the floor's own roster (SpawnBossAdds1006), the phase2Only patterns
//     join the rotation, counts x p2CountMul, + p2VolleysAdd volleys, cooldown x bp2239P2CdMul.
// Toggle: HellordTuning.bossPatterns2239 (off = the v0.0.46 / older layers exactly as before).
namespace Hellord
{
    [Serializable]
    public class BossPat2239
    {
        [Tooltip("Name for logs / notes")] public string name = "pattern";
        [Tooltip("0 aimed burst, 1 ring with gap, 2 rotating spiral, 3 fan (alternating half-step offsets), 4 wall with a dodge lane (from the arena wall behind the boss), 5 bouncing fan (reflects off the arena walls), 6 WALL SHOOTERS (t2239c: the arena wall shooters charge and fire count bullets x volleys straight out of the wall, spread = degrees), 7 landing burst (t2239c: lands on the spot the hero stood on at the tell, then a ring of count bullets from there)")] public int kind;
        [Tooltip("Enemy bullet art key (etf_materials_1975 bullets: imp_shot, imp_gunner, brute_arc, ember_pearl, frost_ring, frost_mist, wraith_spiral, hook_orbit, gossip_glyph, ghoul_bile, archer, ice_sniper, hook_hurl)")] public string bullet = "imp_gunner";
        [Tooltip("Hit puff colour (hex) - the bullet itself draws with its art")] public int colorHex = 0xf77622;
        [Tooltip("Boss windup row played during the tell (stomp_windup / horn_windup / roar)")] public string anim = "stomp_windup";
        [Tooltip("Wind-up seconds before the first volley (never below bp2239MinTellS)")] public float tellS = 0.7f;
        [Tooltip("Bullets per volley (ring / fan / burst / spiral arms / wall bullets across the arena)")] public int count = 12;
        [Tooltip("Bullet speed u/s")] public float speed = 5f;
        [Tooltip("Fan / burst spread in degrees; ring: gap width in degrees; wall: lane width in units x 10")] public float spreadDeg = 60f;
        [Tooltip("Volleys per pattern and seconds between them")] public int volleys = 1; public float volleyGapS = 0.3f;
        [Tooltip("Degrees the pattern turns per volley (spiral spin, ring gap drift, wall lane shift in units x 10)")] public float spinDeg;
        [Tooltip("Wall bounces (kind 5)")] public int bounces;
        [Tooltip("Bullet hit radius u")] public float radius = 0.2f;
        [Tooltip("Damage x (base = bossBulletDamage x bossDamageMul x floor growth)")] public float dmgMul = 1f;
        [Tooltip("Only used in phase 2")] public bool phase2Only;
        [Tooltip("t2239c: tell sound (existing SFX hook) played when the pose starts; pitch 1 = normal")] public string sfx = ""; public float sfxPitch = 1f;
        [Tooltip("t2239c: sound per volley (existing SFX hook)")] public string fireSfx = "fireball_cast"; public float fireSfxPitch = 1.3f;
        [Tooltip("t2267 bullet-hell upgrade (VH Dec 18 approved bullet_hell_boss_design_v2): aim mode for aimed kinds 0 / 3 / 5 / 7: 0 = at the hero (old), 1 = LEAD (aim where the hero is heading: hero pos + hero velocity x distance / bullet speed x bp2239LeadK), 2 = BRACKET (fans on both sides of the hero's aim, +-(spreadDeg/2 + bp2239BracketPadDeg), no shot straight at the hero, so circling either way runs into a fan), 3 = kind 0 alternates an aimed burst (even volleys) with a slow ring of layerCount bullets (odd volleys)")] public int aimMode;
        [Tooltip("t2267 ring gap placement (kind 1): 0 = gap centred on the hero (old), 1 = gap ALTERNATES sides: hero angle +- bp2239RingGapOffDeg on odd / even volleys, 2 = gap ROTATES bp2239RingGapStepDeg further each volley from an offset start")] public int gapMode;
        [Tooltip("t2267 paired waves (roll check): every volley also fires a second wave this many seconds later (0 = off), turned pairTurnDeg, so one SPACE roll (0.31 s invulnerable) cannot pass both")] public float pairDelayS; public float pairTurnDeg;
        [Tooltip("t2267 secondary slow zoning layer fired together with this pattern's volleys (own floor sign): layerKind 0 = none, 1 = slow ring of layerCount bullets with a gapMode gap at layerSpeed, 2 = slow counter-spiral of layerCount arms turning -spinDeg per volley (phase 2 only) " )] public int layerKind; public int layerCount; public float layerSpeed;
        [Tooltip("t2267 spiral (kind 2): reverse the spin direction halfway through the volleys")] public bool reverseHalf;
        [Tooltip("t2267 landing burst (kind 7): sacks thrown in a line across the arena through the hero's spot (this many sacks, bp2239SackLineSpacingU apart), each bursting its ring; 0 / 1 = one sack at the hero's spot (old)")] public int lineCount;
        [Tooltip("t2267 bullet life multiplier for this pattern (1 = bp2239LifeS)")] public float lifeMul = 1f;
        [Tooltip("t2264 wall-shooter mode (kind 6 only, HellordBossScript2239.cs): 0 = the shared burst straight out of the wall (also the phase-2 +n combo shots), 1 = Ox-Head alternating cross-sweep (N shooters first, W/E bp2239WsOxSideDelayS later), 2 = Ice Gorilla aimed bouncing lances (lock on the hero at charge start, count shots, bounces wall bounces), 3 = Qilin sweeping flame arc (volleys single shots sweeping spreadDeg across the aim), 4 = Horse-Face lobbed mortar barrage (count shells per shooter onto warn_landing spots around the hero)")] public int wsMode;
    }

    public partial class HellordGame
    {
        bool _p2_2239; float _cd2239 = 2f, _tell2239 = -1f, _vol2239T; int _cnt2239, _vol2239Left, _vol2239I; BossPat2239 _pat2239, _run2239;
        Vector2 _aim2239; float _gapDeg2239, _lane2239;
        // t2267: paired waves (second wave after pairDelayS), spiral running angle (reverse halfway), ring volley counter, alternating gap side
        BossPat2239 _pairPat2239; float _pairT2239; int _pairVi2239; float _spiralAng2239; int _ringVol2239, _ringSide2239 = 1;
        public int bp2239Fired, bp2239Patterns, bp2239Phase2s; public string bp2239Last = "";
        static HellordTuning T2239 => HellordTuning.I;
        bool On2239 => T2239 != null && T2239.bossPatterns2239;
        /// <summary>True while the boss stands for a pattern tell (BS.Walk does not move / re-pick its walk row).</summary>
        bool Hold2239 => On2239 && BossAlive && (_tell2239 >= 0f || OxHold2277 || GorillaHold2283 || HorseHold2292 || QilinHold2295 || CentipedeHold5 || MirrorJudgeHold6 || CauldronWardenHold7 || WhiteImpermanenceHold8 || JudgeCuiHold9 || ZhuanlunHold10);
        /// <summary>Walk speed multiplier while a pattern's volleys run.</summary>
        float Walk2239 => OxReworkActive ? OxWalkMul2277 : GorillaReworkActive ? GorillaWalkMul2283 : HorseReworkActive ? HorseWalkMul2292 : QilinReworkActive ? QilinWalkMul2295 : CentipedeReworkActive ? CentipedeWalkMul5 : MirrorJudgeReworkActive ? MirrorJudgeWalkMul6 : CauldronWardenReworkActive ? CauldronWardenWalkMul7 : WhiteImpermanenceReworkActive ? WhiteImpermanenceWalkMul8 : JudgeCuiReworkActive ? JudgeCuiWalkMul9 : ZhuanlunReworkActive ? ZhuanlunWalkMul10 : (On2239 && _run2239 != null ? T2239.bp2239FireWalkMul : 1f);
        BossPat2239[] Set2239() { var T = T2239; return IsGorilla ? T.bp2239Gorilla : IsQilin ? T.bp2239Qilin : IsHorse ? T.bp2239Horse : T.bp2239Ox; }
        void Reset2239() { _p2_2239 = false; _cd2239 = T2239 != null ? T2239.bp2239FirstS : 2f; _tell2239 = -1f; _run2239 = null; _pat2239 = null; _cnt2239 = 0; ResetScript2239(); }
        void Arena2239(out Vector2 lo, out Vector2 hi) { if (_bossArenaOn1006) { lo = _bossArenaLo1006; hi = _bossArenaHi1006; } else RoomBox44(out lo, out hi); }
        float BulletDmg2239(BossPat2239 p) => BBulletDmg * T2239.bossDamageMul * (1f + T2239.floorBossDmgGrowth * FloorIdx) * p.dmgMul;
        int Count2239(BossPat2239 p) => Mathf.Max(1, Mathf.RoundToInt(p.count * (_p2_2239 && !Script2239 ? T2239.bp2239P2CountMul : 1f)));
        Vector2 Muzzle2239 => _boss.pos + Vector2.up * 0.2f;

        void UpdateBossPatterns2239(float dt)
        {
            if (Script2239) { UpdateScript2239(dt); return; } // t2239c strict script (HellordBossScript2239.cs)
            var T = T2239; var e = _boss;
            if (_bs == BS.Walk) _walk46 += dt; else _walk46 = 0;
            if (_busy46 > 0) { _busy46 -= dt; if (_busy46 <= 0 && _bs == BS.Walk) _bsT = Mathf.Max(_bsT, T.bossMeleeMinWalkS); }
            if (!_p2_2239 && e.hp < e.maxHp * T.bp2239Phase2At) Phase2_2239();
            if (_run2239 != null)
            {
                _vol2239T -= dt;
                if (_vol2239T <= 0f) { Volley2239(_run2239, _vol2239I++); _vol2239Left--; _vol2239T = _run2239.volleyGapS * (_p2_2239 ? T.bp2239P2TempoMul : 1f); if (_vol2239Left <= 0) { _run2239 = null; _busy46 = Mathf.Max(_busy46, T.bossGapAfterPatternS); } }
                return;
            }
            if (_tell2239 >= 0f)
            {
                _tell2239 -= dt; _squash = Mathf.MoveTowards(_squash, -0.08f, dt);
                if (_tell2239 < 0f && _pat2239 != null) { _run2239 = _pat2239; _vol2239I = 0; _vol2239Left = Mathf.Max(1, _pat2239.volleys + (_p2_2239 ? T.bp2239P2VolleysAdd : 0)); _vol2239T = 0f; ScreenShake.Add(0.6f, 0.1f); }
                return;
            }
            if (_bs == BS.Stun || _bossIntroT > 0f) return;
            if (!(_bs == BS.Walk && _walk46 >= T.bossGapAfterMeleeS)) return;
            _cd2239 -= dt; if (_cd2239 > 0f) return;
            var set = Set2239(); if (set == null || set.Length == 0) return;
            BossPat2239 p = null;
            for (int k = 0; k < set.Length && p == null; k++) { var c = set[(_cnt2239 + k) % set.Length]; if (c != null && (!c.phase2Only || _p2_2239)) { p = c; _cnt2239 += k; } }
            _cnt2239++; if (p == null) return;
            StartTell2239(p);
            float cd = (_p2_2239 ? T.bp2239CdP2 : T.bp2239CdP1) / (1f + T.floorBossPatternRate * FloorIdx);
            _cd2239 = cd; _busy46 = _tell2239 + p.volleys * p.volleyGapS + T.bossGapAfterPatternS + 0.5f;
        }

        /// <summary>t2239b shared tell-anim fallback. The Gorilla sheet draws only roar / phase_change from _anim, and the Qilin sheet draws no _anim tell at all (its tells show the breath wind-up while Hold2239), so a tell anim the current boss sheet does not draw maps to roar. Horse-Face remaps all Ox-Head slots, so it keeps its own.</summary>
        static readonly string[] Tells2239 = { "horn_windup", "stomp_windup", "roar", "phase_change" };
        string TellAnim2239(string a)
        {
            // t2239c: AnimateGorilla44 / AnimateQilin44 now map all four tell names to their own sheet rows while Hold2239 (see HellordV44.cs),
            // so only names outside that set fall back to roar. Ox-Head / Frost Ox use HArt.BossAnims; Horse-Face remaps all four (HorseMap53).
            if ((GorillaSheetOn44 || QilinSheetOn44) && Array.IndexOf(Tells2239, a) < 0) return "roar";
            if (Array.IndexOf(Tells2239, a) < 0 && !HArt.BossAnims.ContainsKey(a)) return "roar";
            return a;
        }

        void StartTell2239(BossPat2239 p)
        {
            var T = T2239; _pat2239 = p; float tell = Mathf.Max(T.bp2239MinTellS, p.tellS * (_p2_2239 && !Script2239 ? T.bp2239P2TempoMul : 1f)); _tell2239 = tell;
            Vector2 m = Muzzle2239; _aim2239 = _heroPos; Vector2 d = _heroPos - m; float deg = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            Play(TellAnim2239(p.anim), true); TellFX.DustPuff(BBMuzzle, 6, 12);
            if (Script2239)
            {
                // t2239c: deterministic (ring gap centred on the hero, spiral arms start at the hero), own sound, own floor sign shaped like the attack.
                _gapDeg2239 = deg; _lane2239 = 0f;
                if (Up2239 && (p.kind == 1 || p.layerKind == 1) && p.gapMode != 0) { _ringSide2239 = -_ringSide2239; _gapDeg2239 = deg; } // t2267 gap off the hero
                if (!string.IsNullOrEmpty(p.sfx)) HellordAudio.Play(p.sfx, p.sfxPitch > 0f ? p.sfxPitch : -1f);
                Vector2 f = _boss.pos; bool ok = true;
                switch (p.kind)
                {
                    case 0: ok = Sign2239("aim", f, deg, T.bp2239SignAimU, tell); break;
                    case 1: ok = Sign2239("ring_gap", f, Up2239 && p.gapMode != 0 ? RingGap2239(p, 0) : deg, 0f, tell); break;
                    case 2: ok = Sign2239(Count2239(p) % 4 == 0 ? "spiral4" : "spiral3", f, 0f, 0f, tell); break;
                    case 3: case 5: ok = Sign2239("cone", f, deg, 0f, tell); break;
                    case 7:
                        if (Up2239 && p.lineCount > 1) { ok = true; foreach (var c in SackLine2239(p)) { if (!Sign2239("landing", c, 0f, 0f, tell)) PWarn984(0, c, tell, 24f); } break; }
                        ok = Sign2239("landing", _aim2239, 0f, 0f, tell); if (!ok) { PWarn984(0, _aim2239, tell, 24f); ok = true; } break;
                    case 6: break; // the shooters draw their own lane signs
                }
                if (Up2239 && p.layerKind == 1) Sign2239("ring_gap", f, RingGap2239(p, 0), 0f, tell); // t2267 second layer gets its own ring sign
                if (!ok) { if (p.kind == 0 || p.kind == 3 || p.kind == 5) PWarn984(1, BBMuzzle, tell, 72f, deg, Mathf.Max(16f, p.kind == 0 ? p.spreadDeg * 2f : p.spreadDeg)); else PWarn984(0, BBMuzzle, tell, 30f); }
                bp2239Patterns++; bp2239Last = p.name;
                if (showDebug) Debug.Log("[t2239c] pattern " + p.name + " tell " + tell.ToString("0.00") + " p2 " + _p2_2239);
                return;
            }
            _gapDeg2239 = deg + UnityEngine.Random.Range(-35f, 35f); _lane2239 = UnityEngine.Random.Range(-1f, 1f);
            if (p.kind == 0 || p.kind == 3 || p.kind == 5) PWarn984(1, BBMuzzle, tell, 72f, deg, Mathf.Max(16f, p.kind == 0 ? p.spreadDeg * 2f : p.spreadDeg));
            else PWarn984(0, BBMuzzle, tell, p.kind == 4 ? 40f : 30f);
            bp2239Patterns++; bp2239Last = p.name;
            if (showDebug) Debug.Log("[t2239] pattern " + p.name + " tell " + tell.ToString("0.00") + " p2 " + _p2_2239);
        }

        void Phase2_2239()
        {
            var T = T2239; _p2_2239 = true; bp2239Phase2s++;
            Play("roar", true); HellordAudio.Play("oxhead_roar"); ScreenShake.Add(1.5f, 0.25f);
            if (Script2239) _phase2 = true; else Toast(BossName37() + " IS FURIOUS!"); // t2239c: no on-screen skill / phase text (VH)
            if (T.bp2239AddWave > 0 && T.bossAdds1006) SpawnBossAdds1006(T.bp2239AddWave);
            _cd2239 = Mathf.Min(_cd2239, 0.6f);
        }

        void Shot2239(BossPat2239 p, Vector2 at, Vector2 dir)
        {
            var b = Fire49(at, dir.normalized * p.speed, p.radius, BulletDmg2239(p), E32(p.colorHex), p.bullet);
            if (b != null) { b.boss2239 = true; b.bnc2239 = p.kind == 5 ? p.bounces : 0; b.life = Mathf.Max(b.life, T2239.bp2239LifeS * (p.lifeMul > 0f ? p.lifeMul : 1f)); bp2239Fired++; }
        }

        // ================= t2267 bullet-hell upgrade helpers =================
        bool Up2239 => T2239 != null && T2239.bp2239BulletHell2267;
        int RingK2239 => Script2239 ? _ringVol2239 : 0;
        /// <summary>Ring gap centre angle for volley vi of ring pattern p.</summary>
        float RingGap2239(BossPat2239 p, int vi)
        {
            var T = T2239;
            if (Up2239 && p.gapMode == 1) return _gapDeg2239 + (_ringSide2239 * ((vi & 1) == 0 ? 1f : -1f)) * T.bp2239RingGapOffDeg;
            if (Up2239 && p.gapMode == 2) return _gapDeg2239 + T.bp2239RingGapOffDeg * _ringSide2239 + T.bp2239RingGapStepDeg * vi;
            return _gapDeg2239 + p.spinDeg * vi;
        }
        void RingShot2239(BossPat2239 p, Vector2 c, int n, float gap, float speed, float rad)
        {
            float gw = p.kind == 1 ? p.spreadDeg : Mathf.Max(60f, p.spreadDeg); // t2267 layer rings on non-ring patterns: gap at least 60 deg
            float half = gw * 0.5f;
            for (int i = 0; i < n; i++) { float a = gap + half + (360f - gw) * (i + 0.5f) / n; var b = Fire49(c, Rot49(Vector2.right, a) * speed, rad, BulletDmg2239(p), E32(p.colorHex), p.bullet); if (b != null) { b.boss2239 = true; b.life = Mathf.Max(b.life, T2239.bp2239LifeS); bp2239Fired++; } }
        }
        /// <summary>Lead point: where the hero is heading (hero pos + velocity x flight time x bp2239LeadK), clamped to the arena.</summary>
        Vector2 Lead2239(Vector2 from, float speed)
        {
            float t = (_heroPos - from).magnitude / Mathf.Max(1f, speed * 0.72f);
            Vector2 q = _heroPos + _heroVel37 * Mathf.Min(t, 1.2f) * T2239.bp2239LeadK;
            Arena2239(out var lo, out var hi); q = new Vector2(Mathf.Clamp(q.x, lo.x + 0.5f, hi.x - 0.5f), Mathf.Clamp(q.y, lo.y + 0.5f, hi.y - 0.5f)); return q;
        }
        void UpdatePairs2239(float dt)
        {
            if (_pairPat2239 == null) return;
            _pairT2239 -= dt; if (_pairT2239 > 0f) return;
            var p = _pairPat2239; _pairPat2239 = null; if (!BossAlive) return;
            VolleyCore2239(p, _pairVi2239, p.pairTurnDeg);
        }

        void Volley2239(BossPat2239 p, int vi)
        {
            VolleyCore2239(p, vi, 0f);
            if (Up2239 && p.layerKind != 0) Layer2239(p, vi);
            if (p.kind == 1 || p.layerKind == 1 || (p.kind == 0 && p.aimMode == 3)) _ringVol2239++;
            if (Up2239 && p.pairDelayS > 0f) { _pairPat2239 = p; _pairT2239 = p.pairDelayS; _pairVi2239 = vi; }
        }

        void VolleyCore2239(BossPat2239 p, int vi, float turn)
        {
            var T = T2239; Vector2 m = Muzzle2239; int n = Count2239(p);
            Vector2 aimP = _heroPos; if (Up2239 && p.aimMode == 1 && (p.kind == 0 || p.kind == 3 || p.kind == 5)) aimP = Lead2239(m, p.speed); // t2267 lead
            Vector2 aim = (p.kind == 0 || p.kind == 3 || p.kind == 5) ? aimP - m : _aim2239 - m; if (aim.sqrMagnitude < 0.01f) aim = Vector2.down;
            float a0 = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg + turn; bool up = Up2239;
            switch (p.kind)
            {
                case 0: // aimed burst: tight cone re-aimed every volley
                    if (up && p.aimMode == 3 && (vi & 1) == 1 && turn == 0f) { RingShot2239(p, m, Mathf.Max(6, p.layerCount), RingGap2239(p, vi), p.layerSpeed > 0f ? p.layerSpeed : 3.6f, p.radius); break; } // t2267 alternating slow ring
                    if (up && p.aimMode == 2) // t2267 bracket: a fan on each side of the hero's aim
                    {
                        float bs = p.spreadDeg * 0.5f + T.bp2239BracketPadDeg; int nb = Mathf.Max(2, n);
                        for (int sd = -1; sd <= 1; sd += 2) for (int i = 0; i < nb; i++) { float a = nb > 1 ? -p.spreadDeg * 0.5f + p.spreadDeg * i / (nb - 1) : 0f; Shot2239(p, m, Rot49(Vector2.right, a0 + sd * bs + a)); }
                        break;
                    }
                    for (int i = 0; i < n; i++) { float a = n > 1 ? -p.spreadDeg * 0.5f + p.spreadDeg * i / (n - 1) : 0f; Shot2239(p, m, Rot49(Vector2.right, a0 + a)); }
                    break;
                case 1: // ring with a gap that drifts spinDeg per volley (t2267: gapMode moves the gap off the hero)
                {
                    float gap = RingGap2239(p, vi) + turn, half = p.spreadDeg * 0.5f;
                    for (int i = 0; i < n; i++) { float a = gap + half + (360f - p.spreadDeg) * (i + 0.5f) / n; Shot2239(p, m, Rot49(Vector2.right, a)); }
                    break;
                }
                case 2: // rotating spiral: n arms, turning spinDeg each volley (t2267 reverseHalf: the running angle turns back after half the volleys)
                {
                    float ang;
                    if (up && p.reverseHalf) { if (vi == 0) _spiralAng2239 = _gapDeg2239; else { int tot = Mathf.Max(2, p.volleys); _spiralAng2239 += (vi < (tot + 1) / 2 ? 1f : -1f) * p.spinDeg; } ang = _spiralAng2239; }
                    else ang = _gapDeg2239 + p.spinDeg * vi;
                    for (int i = 0; i < n; i++) Shot2239(p, m, Rot49(Vector2.right, ang + turn + 360f * i / n));
                    break;
                }
                case 3: case 5: // fan; odd volleys shift half a step so the safe gaps move
                {
                    float step = n > 1 ? p.spreadDeg / (n - 1) : 0f, off = (vi & 1) == 1 ? step * 0.5f : 0f;
                    if (up && p.aimMode == 2 && p.kind == 3) // t2267 bracket fan: one fan each side of the hero, last volley adds the centre shot
                    {
                        float bs = p.spreadDeg * 0.5f + T.bp2239BracketPadDeg;
                        for (int sd = -1; sd <= 1; sd += 2) for (int i = 0; i < n; i++) Shot2239(p, m, Rot49(Vector2.right, a0 + sd * bs - p.spreadDeg * 0.5f + step * i + off));
                        if (vi >= Mathf.Max(1, p.volleys) - 1) Shot2239(p, m, Rot49(Vector2.right, a0));
                        break;
                    }
                    for (int i = 0; i < n; i++) Shot2239(p, m, Rot49(Vector2.right, a0 - p.spreadDeg * 0.5f + step * i + off));
                    break;
                }
                case 4: // wall with a dodge lane, launched from the arena wall behind the boss toward the hero's side
                {
                    Arena2239(out var lo, out var hi); Vector2 d = _aim2239 - _boss.pos; bool horiz = Mathf.Abs(d.x) * 0.75f >= Mathf.Abs(d.y);
                    float lane = p.spreadDeg * 0.1f, shift = p.spinDeg * 0.1f * ((vi & 1) == 1 ? 1f : -1f) * (vi > 0 ? 1f : 0f);
                    if (horiz)
                    {
                        float x = d.x > 0 ? lo.x + 0.2f : hi.x - 0.2f, laneC = Mathf.Clamp(_aim2239.y + _lane2239 * 1.5f + shift, lo.y + lane, hi.y - lane);
                        Vector2 v = new Vector2(Mathf.Sign(d.x), 0f);
                        for (int i = 0; i < n; i++) { float y = Mathf.Lerp(lo.y, hi.y, (i + 0.5f) / n); if (Mathf.Abs(y - laneC) < lane * 0.5f) continue; Shot2239(p, new Vector2(x, y), v); }
                    }
                    else
                    {
                        float y = d.y > 0 ? lo.y + 0.2f : hi.y - 0.2f, laneC = Mathf.Clamp(_aim2239.x + _lane2239 * 1.5f + shift, lo.x + lane, hi.x - lane);
                        Vector2 v = new Vector2(0f, Mathf.Sign(d.y));
                        for (int i = 0; i < n; i++) { float x = Mathf.Lerp(lo.x, hi.x, (i + 0.5f) / n); if (Mathf.Abs(x - laneC) < lane * 0.5f) continue; Shot2239(p, new Vector2(x, y), v); }
                    }
                    break;
                }
                case 7: // t2239c landing burst: a ring of n bullets out of the locked landing spot (t2267 lineCount > 1: one ring per sack of a line across the arena)
                {
                    if (up && p.lineCount > 1)
                    {
                        foreach (var c2 in SackLine2239(p)) { for (int i = 0; i < n; i++) Shot2239(p, c2, Rot49(Vector2.right, _gapDeg2239 + p.spinDeg * vi + 360f * (i + 0.5f) / n)); HordeFX.CheapBurst(c2 + Vector2.up * 0.6f, E32(p.colorHex), 8); }
                        ScreenShake.Add(0.8f, 0.1f); break;
                    }
                    Vector2 c = _aim2239;
                    for (int i = 0; i < n; i++) Shot2239(p, c, Rot49(Vector2.right, _gapDeg2239 + p.spinDeg * vi + 360f * (i + 0.5f) / n));
                    HordeFX.CheapBurst(c + Vector2.up * 0.6f, E32(p.colorHex), 8); ScreenShake.Add(0.8f, 0.1f);
                    break;
                }
                case 6: return; // fired by the wall shooters (HellordBossScript2239.cs)
            }
            if (!string.IsNullOrEmpty(p.fireSfx)) HellordAudio.Play(p.fireSfx, p.fireSfxPitch > 0f ? p.fireSfxPitch : -1f);
        }

        /// <summary>t2267 secondary slow zoning layer, fired with each volley of p.</summary>
        void Layer2239(BossPat2239 p, int vi)
        {
            Vector2 m = Muzzle2239;
            if (p.layerKind == 1 && (p.kind != 2 || vi % 3 == 0)) RingShot2239(p, m, Mathf.Max(6, p.layerCount), RingGap2239(p, vi + 1), p.layerSpeed > 0f ? p.layerSpeed : 3.5f, p.radius); // t2267 spiral: slow ring every 3rd volley only (density)
            if ((p.layerKind == 2 || (p.layerKind == 1 && p.kind == 2)) && _p2_2239 && vi % 2 == 0)
            {
                int n = p.kind == 2 && p.layerKind == 1 ? Mathf.Max(2, p.count) : Mathf.Max(2, p.layerCount); // counter-spiral arms = the spiral's own arm count
                float sp = p.layerSpeed > 0f ? p.layerSpeed : 3.5f;
                for (int i = 0; i < n; i++) { var b = Fire49(m, Rot49(Vector2.right, -_gapDeg2239 - p.spinDeg * vi * 0.8f + 360f * (i + 0.5f) / n) * sp, p.radius, BulletDmg2239(p), E32(p.colorHex), p.bullet); if (b != null) { b.boss2239 = true; b.life = Mathf.Max(b.life, T2239.bp2239LifeS); bp2239Fired++; } }
            }
        }
        /// <summary>t2267 sack line: lineCount spots bp2239SackLineSpacingU apart on the line through the hero's spot at the tell, perpendicular to the boss -> hero direction (divides the arena), clamped inside.</summary>
        List<Vector2> SackLine2239(BossPat2239 p)
        {
            var L = new List<Vector2>(); Arena2239(out var lo, out var hi);
            Vector2 d = _aim2239 - _boss.pos; if (d.sqrMagnitude < 0.01f) d = Vector2.down; Vector2 nrm = new Vector2(-d.y, d.x).normalized;
            int k = Mathf.Max(1, p.lineCount);
            for (int i = 0; i < k; i++) { Vector2 c = _aim2239 + nrm * (i - (k - 1) * 0.5f) * T2239.bp2239SackLineSpacingU; c = new Vector2(Mathf.Clamp(c.x, lo.x + 1f, hi.x - 1f), Mathf.Clamp(c.y, lo.y + 1f, hi.y - 1f)); L.Add(c); }
            return L;
        }

        /// <summary>Called from UpdateBullets49's wall check: true = the bullet bounced (keep it).</summary>
        bool Bounce2239(EB49 b, Vector2 q)
        {
            if (b.bnc2239 <= 0) return false;
            if (Mathf.Abs(q.x - b.p.x) > 1e-3f) b.v.x = -b.v.x; if (Mathf.Abs(q.y - b.p.y) > 1e-3f) b.v.y = -b.v.y;
            b.p = q + b.v.normalized * 0.05f; b.bnc2239--; HordeFX.CheapBurst(b.p + Vector2.up * 0.6f, b.sr.color, 2); return true;
        }
    }
}
