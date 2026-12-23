using PixelFXPack;
using System.Collections.Generic;
using UnityEngine;

// t1967 enemy redo: Gungeon-style attack / spawn behaviour on the EXISTING enemy skins (Docs/Enemy_Redo_Gungeon_Ideas.md, "v2: existing skins only").
// No new art: every tell is a pause, a code squash/stretch, a tint pulse or a Z37 floor/laser decal drawn from the live HellordTuning values.
// Master toggle: HellordTuning.enemyRedo1967 (off = the old v0.0.49 / v0.0.44 / v0.0.37 behaviour, untouched). All numbers: HellordTuning "t1967 enemy redo".
// Locked rules kept: no bullet-cancel on kill (ONE flagged exception: orbit bullets attached to a Hook Thrower / Ember Spitter vanish with their owner),
// every tell >= minTellS1967, enemy bullet pool capped (bulletMaxRedo1967), room tokens (one sniper shot, one dash-check pattern, hold fire above holdFireAbove1967 bullets).
namespace Hellord
{
    public partial class HellordGame
    {
        static HellordTuning T67 { get { var t = HellordTuning.I; if (!_mig1967) Migrate1967(t); return t; } }
        static bool _mig1967;
        /// <summary>One-time guard: an asset saved before t1967 (or one that loads t1967 numbers as 0) must not leave the redo dead. Resets every field ending in 1967 to its C# default when the version differs or a key number is 0.</summary>
        static void Migrate1967(HellordTuning t)
        {
            _mig1967 = true; if (t == null) return;
            var def = ScriptableObject.CreateInstance<HellordTuning>(); string why = null;
            if (t.redoVer1967 != def.redoVer1967) why = "redoVer1967 " + t.redoVer1967 + " != " + def.redoVer1967;
            else if (t.minTellS1967 <= 0f || t.holdFireAbove1967 <= 0 || t.bulletMaxRedo1967 <= 0 || t.impShotSpeed1967 <= 0f || t.gunFanN1967 <= 0 || t.gunFanSpeed1967 <= 0f || t.eliteSpiralArms1967 <= 0 || t.cursedChance1967 == null || t.cursedChance1967.Length == 0) why = "a key t1967 number loaded as 0 / empty";
            if (why != null)
            {
                int n = 0;
                foreach (var f in typeof(HellordTuning).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
                {
                    if (!f.Name.EndsWith("1967")) continue; object v = f.GetValue(def); if (v is System.Array a) v = a.Clone(); f.SetValue(t, v); n++;
                }
                Debug.LogWarning("[t1967] tuning asset was stale (" + why + "): reset " + n + " t1967 fields to their defaults (not saved to the asset)");
            }
            Object.DestroyImmediate(def);
        }
        readonly HashSet<string> _once1967 = new HashSet<string>(), _src1967 = new HashSet<string>();
        /// <summary>One log line per reason per run, so the Console shows what is gating the redo.</summary>
        void Once1967(string key, string msg) { if (_once1967.Add(key)) Debug.Log("[t1967] " + msg); }
        void StartLog1967()
        {
            var T = T67; _once1967.Clear(); _src1967.Clear();
            Debug.Log("[t1967] enemy redo " + (Redo1967 ? "ON" : "OFF") + " (enemyRedo1967=" + T.enemyRedo1967 + ", combatV49=" + T49.combatV49 + ", testOverride=" + (_tmRedo1967.HasValue ? _tmRedo1967.Value.ToString() : "none") + ") ver=" + T.redoVer1967
                + " minTell=" + T.minTellS1967 + " noFire=" + T.noFireAfterSpawnS1967 + " budget=" + T.holdFireAbove1967 + " pool=" + T.bulletMaxRedo1967 + " impShot floor>=" + (T.redoRangedMinFloor1967 + 1) + " (Brute arc / Elite spiral / lunge floor>=" + (T49.complexFloor49d + 1) + ") impShotSpeed=" + T.impShotSpeed1967 + " gunFan=" + T.gunFanN1967 + "x" + T.gunFanDeg1967 + "deg@" + T.gunFanSpeed1967);
        }
        /// <summary>t1967 master switch (needs the v0.0.49 combat layer it extends).</summary>
        bool Redo1967 => V49 && (_tmRedo1967 ?? T67.enemyRedo1967);
        bool? _tmRedo1967; bool _tmIgnoreFloor1967; int _tmMod1967, _tmRoom1967; // test menu (session only, never written to the tuning asset): redo override, forced modifiers, room-rule override
        Enemy _cur1967; bool _noEcho1967; int _gen1967;
        Enemy _snipeBy1967; int _snipeGen1967; float _snipeFree1967, _dashCheckFree1967;
        struct Echo1967 { public float t; public Vector2 p, v; public float r, dmg; public Color col, core; public string src; public int chill; }
        readonly List<Echo1967> _echo1967 = new List<Echo1967>(64);
        // delayed events: 0 reflection ring (disc tell, owner-gated), 1 bomber blast (disc tell), 2 frost wall-stick ring (owner-gated), 3 gunner second fan (owner-gated)
        class Delay1967 { public float t, tell, speed, rot, step, dmg, r, rad; public Vector2 c, dir; public int kind, n, gen, room; public Enemy own; }
        readonly List<Delay1967> _delay1967 = new List<Delay1967>();
        class Pend1967 { public float t; public Vector2 p; public string what; public int room; }
        readonly List<Pend1967> _pend1967 = new List<Pend1967>();
        string[] _waves1967; int _waveIx1967, _waveRoom1967 = -1, _curseWaveIx1967; float _waveT1967;
        // probe counters (debug / autotest)
        public int RedoShots1967, RedoEchoes1967, RedoGasps1967, RedoHolds1967, RedoSnipeBlocks1967, RedoDashBlocks1967, RedoWaves1967, RedoOrbitCancels1967;

        // ---------------- helpers ----------------
        RoomType? RoomT1967 => floorMode && Cur != null ? Cur.type : (RoomType?)null;
        bool EliteRoom1967 => _tmRoom1967 == 1 || (_tmRoom1967 == 0 && (RoomT1967 == RoomType.Elite || RoomT1967 == RoomType.Curse));
        bool TurretRoom1967 => _tmRoom1967 == 2 || (_tmRoom1967 == 0 && (RoomT1967 == RoomType.Nests || RoomT1967 == RoomType.Curse));
        bool FcRingRoom1967 => EliteRoom1967 || FloorIdx >= T67.fcRingAnyRoomFloor1967;
        float Tell1967(float s) => Mathf.Max(GfMinTell1972, s); // t1972 Gungeon-feel raises the minimum tell (off = minTellS1967)
        float RateMul1967(Enemy e) => (Redo1967 && (e.mod1967 & 1) != 0 ? T67.cursedRateMul1967 : 1f) * GfFireRate1972; // t1972 Gungeon-feel fire rate (off = 1)
        float At1967(float[] a) => a == null || a.Length == 0 ? 0f : a[Mathf.Clamp(FloorIdx, 0, a.Length - 1)];
        static Vector2 Snap1967(Vector2 d, float deg) { if (deg <= 0.01f) return d; float a = Mathf.Round(Deg49(d) / deg) * deg; return Rot49(Vector2.right, a); }
        Vector2 LeadDir1967(Vector2 from, float speed, float lead)
        {
            float d = (_heroPos - from).magnitude, t = speed > 0.1f ? d / speed : 0f; Vector2 q = _heroPos + _heroVel37 * t * lead - from;
            return q.sqrMagnitude > 1e-4f ? q.normalized : Vector2.right;
        }
        static bool IsShooter1967(Enemy e) => (e.k49 >= 1 && e.k49 != 6) || e.variant == 3 || e.variant == 4 || e.type == EType.HookThrower || e.type == EType.GossipImp;
        static bool ModTarget1967(Enemy e) => IsShooter1967(e) || e.type == EType.Elite || e.type == EType.Brute;
        int ShootersAlive1967() { int n = 0; for (int i = 0; i < maxEnemies; i++) { var e = _en[i]; if (e.alive && !e.boss && !e.nest && IsShooter1967(e)) n++; } return n; }
        /// <summary>Shooter survival + bullet budget: a new tell may start only 1 s after the spawn and while the room is under the bullet budget.</summary>
        bool CanStart1967(Enemy e)
        {
            if (runTime - e.born1967 < T67.noFireAfterSpawnS1967) return false;
            if (_ebAlive49 > HoldFireAbove1972) { RedoHolds1967++; Once1967("budget", "shooters are holding fire: " + _ebAlive49 + " live enemy bullets > budget " + HoldFireAbove1972); return false; } // t1972 preset budget
            return true;
        }
        bool SnipeFree1967()
        {
            if (_snipeBy1967 != null && (!_snipeBy1967.alive || _snipeBy1967.gen1967 != _snipeGen1967)) { _snipeBy1967 = null; _snipeFree1967 = runTime; }
            return _snipeBy1967 == null && runTime >= _snipeFree1967;
        }
        bool TakeSnipe1967(Enemy e) { if (!SnipeFree1967()) { RedoSnipeBlocks1967++; Once1967("snipe", "sniper token held (one laser at a time)"); return false; } _snipeBy1967 = e; _snipeGen1967 = e.gen1967; return true; }
        void ReleaseSnipe1967(Enemy e) { if (_snipeBy1967 == e) { _snipeBy1967 = null; _snipeFree1967 = runTime + T67.snipeHoldAfterS1967; } }
        bool TakeDashCheck1967() { if (runTime < _dashCheckFree1967) { RedoDashBlocks1967++; return false; } _dashCheckFree1967 = runTime + T67.dashCheckHoldS1967; return true; }

        /// <summary>Called at the end of SpawnEnemyAt: reset the t1967 state (also when the redo is off, so a toggle mid-run starts clean).</summary>
        void Spawned1967(Enemy e)
        {
            e.s1967 = 0; e.n1967 = 0; e.gen1967 = ++_gen1967; e.mod1967 = 0; e.t1967 = 0; e.cd1967 = 0.30f + Random.value * 0.55f; e.cd2_1967 = 0f; e.born1967 = runTime;
            e.tellT1967 = 0; e.relT1967 = 0; e.inflate1967 = 0; e.fx1967 = 0; e.a1967 = Vector2.zero; e.roll1967 = false; e.tell1967 = false; e.atk1971 = null; // t1971 pooled enemies never resume an old attack row
        }

        // ---------------- modifiers: Cursed / Final Gasp / Echo ----------------
        void RollMods1967(Enemy e)
        {
            e.roll1967 = true; if (!ModTarget1967(e) || e.boss || e.nest) return; var T = T67;
            if (_tmMod1967 != 0) { int f = _tmMod1967 == 4 ? 7 : _tmMod1967 == 3 ? 4 : _tmMod1967; if ((f & 1) != 0) { e.mod1967 |= 1; e.maxHp *= T.cursedHpMul1967; e.hp = e.maxHp; } e.mod1967 |= f & 6; if (e.type == EType.HookThrower) e.cd2_1967 = 0f; return; } // test menu: forced modifiers
            if (Random.value < At1967(T.cursedChance1967)) { e.mod1967 |= 1; e.maxHp *= T.cursedHpMul1967; e.hp = e.maxHp; }
            if (e.type != EType.Brute && Random.value < At1967(T.finalGaspChance1967)) e.mod1967 |= 2;
            if (Random.value < At1967(T.echoChance1967)) e.mod1967 |= 4;
            if (e.type == EType.HookThrower) e.cd2_1967 = 0f; else if (e.variant == 1) e.cd2_1967 = Random.value * T.mistEveryS1967;
        }
        /// <summary>Sprite colour multiply for the modifiers (applied after the per-state tells in UpdateEnemies).</summary>
        Color ModTint1967(Enemy e)
        {
            if (!Redo1967 || e.mod1967 == 0) return Color.white; Color c = Color.white;
            if ((e.mod1967 & 1) != 0) c *= T67.cursedTint1967;
            if ((e.mod1967 & 2) != 0) { float k = 0.5f + 0.5f * Mathf.Sin(runTime * Mathf.PI * 2f / Mathf.Max(0.1f, T67.finalGaspPulseS1967)); c *= Color.Lerp(Color.white, new Color(1f, 0.72f, 0.42f), 0.6f * k); }
            return c;
        }
        /// <summary>Per-frame bits shared by every redo demon: modifier roll, cursed smoke, spawn reticle on fresh shooters.</summary>
        void Common1967(Enemy e, float dt)
        {
            if (!e.roll1967) RollMods1967(e); var T = T67;
            if ((e.mod1967 & 1) != 0) { e.fx1967 -= dt; if (e.fx1967 <= 0) { e.fx1967 = T.cursedSmokeS1967; HordeFX.CheapBurst(e.pos + Vector2.up * e.hitY, E32(0x181425), 3); } }
            if ((e.mod1967 & 8) == 0 && IsShooter1967(e)) { float a = runTime - e.born1967; if (a < T.reticleS1967) Reticle1967(e.pos, a / Mathf.Max(0.05f, T.reticleS1967)); }
        }
        void Reticle1967(Vector2 c, float p)
        {
            if (T02.spawnMarkFx2002 && Fx02Spawn(c, p)) return; // t2002 ETG_SpawnMark (live reticle radius)
            float R = T67.reticleR1967 * (1.5f - 0.5f * p); Color col = E32(0xe43b44, 0.35f + 0.5f * p);
            ZRing(c, R, col, 0.7f, 2);
            for (int i = 0; i < 4; i++) { Vector2 d = Rot49(Vector2.right, 90f * i + 45f * (1f - p)); ZSeg(c + d * R * 0.6f, c + d * R * 1.15f, 0.08f, col, 3); }
        }
        /// <summary>Echo: queue a copy of a shot, rotated, a moment later.</summary>
        void QueueEcho1967(Vector2 p, Vector2 v, float r, float dmg, Color col, Color core, string src, int chill)
        {
            _echo1967.Add(new Echo1967 { t = T67.echoDelayS1967, p = p, v = Rot49(v, T67.echoRotDeg1967), r = r, dmg = dmg, col = col, core = core, src = src, chill = chill });
        }
        /// <summary>Hooked into Fire49: Cursed bullets (darker, x damage) and Echo copies, for the demon currently thinking.</summary>
        void FireMods1967(ref Vector2 p, ref Vector2 v, ref float r, ref float dmg, ref Color col, ref Color core, string src, int chill)
        {
            if (!Redo1967) return; if (_src1967.Add(src)) Debug.Log("[t1967] first bullet from '" + src + "' (floor " + (FloorIdx + 1) + ", room " + (RoomT1967.HasValue ? RoomT1967.Value.ToString() : "none") + ")"); if (_cur1967 == null) return; var e = _cur1967;
            if ((e.mod1967 & 1) != 0) { dmg *= T67.cursedDmgMul1967; col = T67.cursedBullet1967; core = T67.cursedCore1967; }
            if ((e.mod1967 & 4) != 0 && !_noEcho1967) QueueEcho1967(p, v, r, dmg, col, core, src, chill);
            RedoShots1967++;
        }
        /// <summary>Hooked into KillEnemy: Final Gasp ring, bomber blast line (killed before it detonated), token release.</summary>
        void OnKill1967(Enemy e)
        {
            if (!Redo1967) return; var T = T67; var save = _cur1967; _cur1967 = null;
            if ((e.mod1967 & 2) != 0)
            {
                RedoGasps1967++; float a0 = Random.value * 360f;
                for (int i = 0; i < T.finalGaspN1967; i++) Fire49(e.pos, Rot49(Vector2.right, a0 + 360f * i / Mathf.Max(1, T.finalGaspN1967)) * T.finalGaspSpeed1967, T.finalGaspR1967, T.finalGaspDmg1967 * EDmg49, E32(0xf77622), "final_gasp");
                HordeFX.CheapBurst(e.pos + Vector2.up * 0.6f, E32(0xfeae34), 8);
            }
            if (e.variant == 2) { Vector2 away = e.pos - _heroPos; BomberLine1967(e.pos, away.sqrMagnitude > 1e-4f ? away.normalized : Vector2.right); }
            if (_snipeBy1967 == e) ReleaseSnipe1967(e);
            _cur1967 = save;
        }

        // ---------------- bullets ----------------
        /// <summary>Special bullet motion. False = the bullet died this frame.</summary>
        bool Move1967(EB49 b, float dt)
        {
            var T = T67;
            if (b.k1967 == 1)
            {   // orbit: attached to the owner (the flagged exception: it vanishes with the owner)
                var o = b.own1967; if (o == null || !o.alive || o.gen1967 != b.gen1967) { RedoOrbitCancels1967++; KillBullet49(b, true); return false; }
                b.ang1967 += b.spin1967 * dt; b.p = o.pos + Rot49(Vector2.right, b.ang1967) * b.rad1967; b.life = 99f; return true;
            }
            if (b.k1967 == 2)
            {   // wall-stick: fly, stick at the room edge, flash, re-aim at the hero (the dash-check moment)
                b.life = 99f;
                if (b.tag1967 == 0)
                {
                    b.p += b.v * dt; Vector2 q = b.p; ClampToRoom(ref q, 0);
                    if ((q - b.p).sqrMagnitude > 1e-4f) { b.p = q; b.v = Vector2.zero; b.tag1967 = 1; b.t1967 = T.fcStickS1967; }
                    return true;
                }
                b.t1967 -= dt; float fl = Mathf.Clamp01(1f - b.t1967 / Mathf.Max(0.05f, T.fcStickS1967));
                b.core.color = Color.Lerp(new Color(1f, 1f, 1f, 0.95f), E32(0x2ce8f5), Mathf.Sin(runTime * (10f + 30f * fl)) > 0 ? fl : 0f);
                if (b.t1967 <= 0)
                {
                    Vector2 d = _heroPos - b.p; d = d.sqrMagnitude > 1e-4f ? d.normalized : Vector2.right;
                    b.v = d * T.fcReaimSpeed1967; b.p += d * (b.r + 0.2f); b.k1967 = 0; b.tag1967 = 0; b.life = T49.bulletLifeS49; b.core.color = new Color(1f, 1f, 1f, 0.95f);
                }
                return true;
            }
            b.p += b.v * dt; return true;
        }
        EB49 Orbit1967(Enemy own, float ang, float rad, float spin, float r, float dmg, Color col, string src)
        {
            _noEcho1967 = true; var b = Fire49(own.pos + Rot49(Vector2.right, ang) * rad, Vector2.zero, r, dmg, col, src); _noEcho1967 = false;
            if (b == null) return null; b.k1967 = 1; b.own1967 = own; b.gen1967 = own.gen1967; b.ang1967 = ang; b.rad1967 = rad; b.spin1967 = spin; b.life = 99f; return b;
        }
        int OrbitCount1967(Enemy own) { int n = 0; foreach (var b in _eb49) if (b.alive && !b.vis && b.k1967 == 1 && b.own1967 == own && b.gen1967 == own.gen1967) n++; return n; }
        void Fan1967(Vector2 o, Vector2 aim, int n, float stepDeg, float speed, float r, float dmg, Color col, string src)
        {
            for (int i = 0; i < n; i++) { float a = n > 1 ? -stepDeg * (n - 1) * 0.5f + stepDeg * i : 0f; Fire49(o, Rot49(aim, a) * speed, r, dmg, col, src); }
        }

        // ---------------- per-frame (from Update49) ----------------
        void Update1967(float dt)
        {
            if (!Redo1967) { if (_echo1967.Count > 0 || _delay1967.Count > 0 || _pend1967.Count > 0) Clear1967(); return; }
            var T = T67; var save = _cur1967; _cur1967 = null;
            for (int i = _echo1967.Count - 1; i >= 0; i--)
            {
                var q = _echo1967[i]; q.t -= dt; if (q.t > 0) { _echo1967[i] = q; continue; }
                _echo1967.RemoveAt(i); RedoEchoes1967++;
                var b = Fire49(q.p, q.v, q.r, q.dmg, q.col, q.src, q.chill); if (b != null) b.core.color = q.core;
            }
            for (int i = _delay1967.Count - 1; i >= 0; i--)
            {
                var d = _delay1967[i]; d.t += dt; bool gated = d.kind != 1;
                if (d.room != curRoom || (gated && (d.own == null || !d.own.alive || d.own.gen1967 != d.gen))) { _delay1967.RemoveAt(i); continue; } // nothing fired yet: not a bullet cancel
                float p = Mathf.Clamp01(d.t / Mathf.Max(0.05f, d.tell));
                if (d.kind == 0) { ZDisc(d.c, d.rad * p, E32(0x68386c, 0.35f), 0.7f, 0); ZRing(d.c, d.rad, E32(0xb55088, 0.6f + 0.3f * p), 0.7f, 1); }
                else if (d.kind == 1) { if (!(T02.bomberBlastFx2002 && Fx02Bomber(d.c, d.rad, d.t, d.tell))) { ZDisc(d.c, d.rad * p, E32(0xe43b44, 0.25f), 0.7f, 0); ZRing(d.c, d.rad, Mathf.Sin(d.t * (10f + 30f * p)) > 0 ? E32(0xfee761, 0.9f) : E32(0xf77622, 0.8f), 0.7f, 1); } } // t2002 ETG_BomberBlast
                if (d.t < d.tell) continue;
                _delay1967.RemoveAt(i); _cur1967 = gated ? d.own : null;
                switch (d.kind)
                {
                    case 0: for (int k = 0; k < d.n; k++) Fire49(d.c, Rot49(Vector2.right, d.rot + 360f * k / Mathf.Max(1, d.n)) * d.speed, d.r, d.dmg, E32(0xb55088), "wraith_reflection"); HordeFX.CheapBurst(d.c + Vector2.up * 0.6f, E32(0xb55088), 8); HellordAudio.Play("frost_cleave", 0.9f); break;
                    case 1:
                        HordeFX.CheapBurst(d.c + Vector2.up * 0.4f, E32(0xf77622), 14); HordeFX.CheapBurst(d.c + Vector2.up * 0.4f, E32(0xfee761), 6); ScreenShake.Add(1.2f, 0.12f); HellordAudio.Play("fireball_impact", 1.1f);
                        if (mode == Mode.Play && (_heroPos - d.c).magnitude < d.rad + 0.3f * HeroHitK47) HurtHero(d.dmg, "bomber_line");
                        break;
                    case 2: FrostRing1967(d.own, d.rot); break;
                    case 3: Fan1967(d.own.pos, d.dir, d.n, d.step, d.speed, d.r, d.dmg, E32(0xf77622), "imp_gunner"); HellordAudio.Play("fireball_cast", 1.5f); break;
                }
                _cur1967 = null;
            }
            UpdatePending1967(dt);
            _cur1967 = save;
        }
        void Clear1967()
        {
            _once1967.Clear(); _src1967.Clear();
            _echo1967.Clear(); _delay1967.Clear(); _pend1967.Clear(); _snipeBy1967 = null; _snipeFree1967 = 0; _dashCheckFree1967 = 0; _waveRoom1967 = -1; _waves1967 = null;
        }

        // ---------------- tell pose (code squash / stretch, no new art) ----------------
        bool InTell1967(Enemy e)
        {
            if (e.variant == 3) return e.v44St == 1;
            if (e.variant == 4) return e.v44St == 1 && e.s1967 != 2;
            if (e.s1967 == 1) return true;
            if (e.k49 == 6) return e.s49 == 1;
            if (e.k49 >= 1) return e.s49 == 1 || e.s49 == 10;
            switch (e.type)
            {
                case EType.Brute: return e.s49 == 1 || e.s49 == 3;
                case EType.Elite: return e.s49 == 1 || e.s49 == 2 || e.s49 == 5;
                case EType.Imp: case EType.SplitChild: case EType.Ghoul: return e.s49 == 1;
                case EType.GossipImp: return e.gossipSt == 4;
            }
            return false;
        }
        /// <summary>Committed shots: a stagger does not pause a tell that has started.</summary>
        bool Commit1967(Enemy e) => Redo1967 && T67.committedTells1967 && e.stun53 <= 0 && e.stag1434 > 0 && InTell1967(e);
        void Pose1967(Enemy e, float dt)
        {
            if (!Redo1967 || e.boss || e.nest || e.stag1434 > 0 || e.d2scaled1434) return; var T = T67;
            bool tell = InTell1967(e) && Deco1971(e); // t1971: no code squash while an art attack row plays
            if (tell && !e.tell1967) e.tellT1967 = 0f; if (!tell && e.tell1967) e.relT1967 = T.stretchS1967;
            e.tell1967 = tell; float sx = 1f, sy = 1f;
            if (e.variant < 3)
            {
                if (tell) { e.tellT1967 += dt; float p = Mathf.Clamp01(e.tellT1967 / Mathf.Max(0.05f, T.minTellS1967)); sy = 1f - T.squash1967 * p; sx = 1f + T.squash1967 * 0.5f * p; }
                else if (e.relT1967 > 0) { e.relT1967 -= dt; float q = Mathf.Clamp01(e.relT1967 / Mathf.Max(0.02f, T.stretchS1967)); sy = 1f + T.stretch1967 * q; sx = 1f - T.stretch1967 * 0.5f * q; }
                if (e.inflate1967 > 0 && Deco1971(e)) { float k = 1f + T.inflate1967 * e.inflate1967; sx *= k; sy *= k; } // t1994: no code inflate over the Frost Imp burst row
            }
            float bs = BodyScale2003(e); var want = new Vector3(bs * sx, bs * sy, 1f);
            if (e.tr.localScale != want) e.tr.localScale = want;
        }

        // ---------------- Think49 front door ----------------
        /// <summary>Runs at the top of Think49 for v0.0.49 demons (variant 0-2, Hook Thrower, Gossip Imp). True = this frame is fully handled here.</summary>
        bool Pre1967(Enemy e, ref Vector2 v, Vector2 to, float dist, float sp, float dt, ref Color tint)
        {
            Common1967(e, dt);
            if (e.freezeT > 0) return false;
            Vector2 dir = dist > 0.01f ? to / dist : Vector2.right;
            if (e.type == EType.HookThrower) { Hook1967(e, ref v, dir, dist, dt, ref tint); return false; }
            if (e.type == EType.GossipImp || e.k49 != 0) return false;
            if (e.type == EType.Elite && e.s49 >= 5) { EliteSpiral1967(e, ref v, dir, dist, dt, ref tint); return true; }
            if (!_tmIgnoreFloor1967 && FloorIdx < T67.redoRangedMinFloor1967) { if (e.type == EType.Imp || e.type == EType.Ghoul) Once1967("floorgate", "plain Imps / Ghouls do not shoot or spit here: floor " + (FloorIdx + 1) + " < floor " + (T67.redoRangedMinFloor1967 + 1) + " (tunable redoRangedMinFloor1967; Test menu > ENEMIES > 'Floor gates' ignores it)"); return false; } // t1969: no longer also tied to complexFloor49d - with the redo ON, floor 1 Imps shoot / Ghouls spit from the first room (playtest: floor 1 showed zero bullets)
            if (e.variant == 1) return Mist1967(e, ref v, dt, ref tint); // true while inflating (no lunge / grab on top)
            if (e.variant != 0) return false;
            if (e.type == EType.Imp) return Shot1967(e, ref v, dir, dist, dt, ref tint, false);
            if (e.type == EType.Ghoul) return Shot1967(e, ref v, dir, dist, dt, ref tint, true);
            return false;
        }

        /// <summary>Imp single shot (Bullet Kin) / Ghoul bile spit (only while the grab cools down). Own state s1967 1 = pause tell.</summary>
        bool Shot1967(Enemy e, ref Vector2 v, Vector2 dir, float dist, float dt, ref Color tint, bool ghoul)
        {
            var T = T67; e.cd1967 -= dt * ECdDiv49 * RateMul1967(e);
            float L = Tell1967(ghoul ? T.ghoulSpitTellS1967 : T.impShotTellS1967);
            if (e.s1967 == 0)
            {
                if (e.atk1971 != null && (e.atk1971.attack == "shoot" || e.atk1971.attack == "spit")) { v = Vector2.zero; return true; } // t1971 recover frames: stand still until the row ends on the walk pose
                if (e.s49 != 0 || e.cd1967 > 0) return false;
                if (ghoul && e.cd49 <= 0) return false; // HM-48: Floor 1 Ghouls grab when ready, then spit while grab cools down
                float lo = ghoul ? T.ghoulSpitMinU1967 : T.impShotMinU1967, hi = ghoul ? T.ghoulSpitMaxU1967 : T.impShotMaxU1967;
                if (dist < lo || dist > hi || !CanStart1967(e)) return false;
                e.s1967 = 1; e.t1967 = L = AtkBegin1971(e, ghoul ? "spit" : "shoot", dir, L); D2Atk1447(e); // t1971 tell = the art wind-up frames
            }
            if (e.atk1971 != null) L = e.atk1971.StrikeS + e.atkHold1971;
            v = Vector2.zero; e.t1967 -= dt; float p = 1f - Mathf.Clamp01(e.t1967 / L);
            float r = ghoul ? T.ghoulSpitR1967 : T.impShotR1967; int col = ghoul ? 0x63c74d : 0xf77622;
            if (Deco1971(e)) { tint = Color.Lerp(Color.white, ghoul ? new Color(0.7f, 1f, 0.6f) : new Color(1f, 0.7f, 0.45f), p); ZDisc(e.pos + dir * 0.5f, r * p, E32(col, 0.5f + 0.5f * p), 1f, 6); } // the glint grows to the real bullet size (t1971: art row = no code glint / tint)
            EtfCharge1975(e, ghoul ? EtfSlot1975.SpitCharge : EtfSlot1975.ImpCharge, L - e.t1967, L, dir, ghoul ? new Vector2(3f, 14f) : new Vector2(5f, 12f)); // t1975 HFX charge at the hand / mouth
            if (e.t1967 > 0) return true;
            float spd = ghoul ? T.ghoulSpitSpeed1967 : T.impShotSpeed1967;
            AtkStrike1971(e); Vector2 mz = AtkMuzzle1971(e); // t1971 the bullet leaves the hand / mouth on the strike frame
            Fire49(mz, LeadDir1967(mz, spd, ghoul ? 0f : T.impShotLead1967) * spd, r, (ghoul ? T.ghoulSpitDmg1967 : T.impShotDmg1967) * EDmg49, E32(col), ghoul ? "ghoul_bile" : "imp_shot");
            if (ghoul) hm48GhoulSpits++; else hm48ImpShots++;
            HellordAudio.Play(ghoul ? "bone_orbit_hit" : "fireball_cast", ghoul ? 0.6f : 1.8f);
            e.s1967 = 0; e.cd1967 = ghoul ? T.ghoulSpitCdS1967 : T.impShotCdS1967; return true;
        }

        /// <summary>Frost demon (v0.0.37 variant 1): every few s it inflates (code scale) and puffs a slow chilling cloud.</summary>
        bool Mist1967(Enemy e, ref Vector2 v, float dt, ref Color tint)
        {
            var T = T67;
            if (e.s1967 == 0)
            {
                e.inflate1967 = 0; e.cd2_1967 -= dt * RateMul1967(e);
                if (e.cd2_1967 > 0 || e.s49 != 0 || !CanStart1967(e)) return false;
                e.s1967 = 1; e.t1967 = AtkBeginDv1994(e, "frost_burst", _heroPos - e.pos, Tell1967(T.mistTellS1967), Tell1967(T.mistTellS1967)); D2Atk1447(e); // t1994 row Q: inflate f0-f7, burst on the strike frame f8
            }
            float L = AtkL1975(e, Tell1967(T.mistTellS1967)); e.t1967 -= dt; float p = 1f - Mathf.Clamp01(e.t1967 / L);
            v *= 0.3f; e.inflate1967 = p; if (Deco1971(e)) tint = Color.Lerp(Color.white, new Color(0.65f, 0.95f, 1f), p); // t1994: the row draws the inflate (no code tint / scale)
            if (DvFloor1994(e)) { ZDisc(e.pos, T.mistDiscU1967 * p, E32(0xc0cbdc, 0.18f), 0.7f, 0); ZRing(e.pos, T.mistDiscU1967, E32(0x2ce8f5, 0.5f), 0.7f, 1); }
            if (e.t1967 > 0) return true;
            AtkStrike1971(e);
            for (int i = 0; i < T.mistN1967; i++)
            {
                Vector2 o = e.pos + Random.insideUnitCircle * T.mistDiscU1967, d = o - e.pos; d = d.sqrMagnitude > 1e-4f ? d.normalized : Rot49(Vector2.right, Random.value * 360f);
                var b = Fire49(o, d * T.mistSpeed1967, T.mistR1967, T.mistDmg1967 * EDmg49, E32(0xc0cbdc), "frost_mist", T.mistChill1967); if (b != null) b.life = T.mistLifeS1967;
            }
            HellordAudio.Play("frost_cleave", 0.8f); e.s1967 = 0; e.inflate1967 = 0; e.cd2_1967 = T.mistEveryS1967; return true;
        }

        /// <summary>Hook Thrower: a ring of bullets orbits it (attached; they vanish with it - the flagged exception); when it is the last shooter it also hurls a big bullet.</summary>
        void Hook1967(Enemy e, ref Vector2 v, Vector2 dir, float dist, float dt, ref Color tint)
        {
            var T = T67; if (runTime - e.born1967 < T.noFireAfterSpawnS1967) return;
            if (OrbitCount1967(e) == 0)
            {
                e.cd2_1967 -= dt;
                if (e.cd2_1967 <= 0 && _ebAlive49 <= HoldFireAbove1972)
                {
                    float a0 = Random.value * 360f; int n = Mathf.Max(1, T.hookOrbitN1967);
                    for (int i = 0; i < n; i++) Orbit1967(e, a0 + 360f * i / n, T.hookOrbitR1967, T.hookOrbitDegS1967 * e.strafe, T.hookOrbitBulletR1967, T.hookOrbitDmg1967 * EDmg49, E32(0xb55088), "hook_orbit");
                    e.cd2_1967 = T.hookOrbitRefillS1967;
                }
            }
            e.cd1967 -= dt * ECdDiv49 * RateMul1967(e);
            if (e.s1967 == 0)
            {
                if (e.cd1967 > 0 || HookBusy(e) || dist > 13f || ShootersAlive1967() > 1 || !CanStart1967(e)) return;
                e.s1967 = 1; e.t1967 = Tell1967(T.hookHurlTellS1967); D2Atk1447(e); HellordAudio.Play("hook_windup_rattle", 1.3f);
            }
            float L = Tell1967(T.hookHurlTellS1967); v = Vector2.zero; e.t1967 -= dt; float p = 1f - Mathf.Clamp01(e.t1967 / L);
            tint = Mathf.Sin(runTime * (12f + 24f * p)) > 0 ? new Color(1f, 0.45f, 0.4f) : Color.white;
            ZDisc(e.pos + dir * 0.6f, T.hookHurlR1967 * p, E32(0xe43b44, 0.4f + 0.5f * p), 1f, 6);
            if (e.t1967 > 0) return;
            Fire49(e.pos, LeadDir1967(e.pos, T.hookHurlSpeed1967, T.hookHurlLead1967) * T.hookHurlSpeed1967, T.hookHurlR1967, T.hookHurlDmg1967 * EDmg49, E32(0xe43b44), "hook_hurl");
            HellordAudio.Play("hook_chain_throw", 1.2f); e.s1967 = 0; e.cd1967 = T.hookHurlCdS1967;
        }

        // ---------------- Elite Wraith ----------------
        /// <summary>Called from ThinkElite49 after the X-slash in rooms that are not Elite / Curse: a reflection disc that bursts into a ring.</summary>
        void Reflect1967(Enemy e)
        {
            var T = T67; Vector2 c = _heroPos + Rot49(Vector2.right, Random.value * 360f) * Random.Range(T.eliteProjMinU1967, T.eliteProjMaxU1967); ClampToRoom(ref c, 10);
            _delay1967.Add(new Delay1967 { kind = 0, t = 0, tell = Tell1967(T.eliteProjTellS1967), c = c, n = T.eliteProjN1967, speed = T.eliteProjSpeed1967, rot = Random.value * 360f, dmg = e.dmg * 0.5f * EDmgI49, r = 0.2f, rad = T.eliteProjDiscR1967, own = e, gen = e.gen1967, room = curRoom });
        }
        /// <summary>Elite Wraith spiral (Elite / Curse rooms): s49 5 = tell, 6 = spiral.</summary>
        void EliteSpiral1967(Enemy e, ref Vector2 v, Vector2 dir, float dist, float dt, ref Color tint)
        {
            var T = T67; v = Vector2.zero; int arms = Mathf.Max(1, T.eliteSpiralArms1967);
            if (e.s49 == 5)
            {
                float L = AtkL1975(e, Tell1967(T.eliteSpiralTellS1967)); e.t49 -= dt; float p = 1f - Mathf.Clamp01(e.t49 / L); // t1975 L = cast row I wind-up + hold
                if (Deco1971(e)) tint = Color.Lerp(Color.white, new Color(0.85f, 0.55f, 1f), p);
                float len = T.eliteSpiralSpeed1967 * 0.5f * p; // half a second of bullet travel along each starting arm
                if (!Etf1975) { for (int i = 0; i < arms; i++) { Vector2 d = Rot49(Vector2.right, e.n49 + 360f * i / arms); ZSeg(e.pos, e.pos + d * len, T.eliteSpiralR1967 * 2f, E32(0xb55088, 0.25f + 0.5f * p), 2); }
                ZRing(e.pos, T.eliteSpiralR1967 * 2f + len * 0.25f, E32(0xb55088, 0.8f), 0.7f, 2); } else EtfSpiral1975(e, L - e.t49, L); // t1975 HFX sigil + arms
                if (e.t49 <= 0) { AtkStrike1971(e); StoreMuzzle1975(e); /* t1975 the spiral leaves the cast hands */ e.s49 = 6; e.t49 = T.eliteSpiralS1967; e.t1967 = 0; HellordAudio.Play("curse_rune_arm", 0.7f); }
                return;
            }
            e.t49 -= dt; e.t1967 -= dt; float el = T.eliteSpiralS1967 - e.t49;
            tint = new Color(0.9f, 0.7f, 1f);
            if (e.t1967 <= 0)
            {
                e.t1967 += Mathf.Max(0.03f, T.eliteSpiralGapS1967); float a = e.n49 + T.eliteSpiralTurn1967 * el * (e.strafe >= 0 ? 1f : -1f);
                for (int i = 0; i < arms; i++) Fire49(Muzzle1975(e), Rot49(Vector2.right, a + 360f * i / arms) * T.eliteSpiralSpeed1967, T.eliteSpiralR1967, e.dmg * T.eliteSpiralDmgMul1967 * EDmgI49, E32(0xb55088), "wraith_spiral");
            }
            if (e.t49 <= 0) { e.s49 = 0; e.cd49 = T49.eliteCdS49; }
        }

        // ---------------- range kits (hooked inside ThinkRange49, after v = 0 / t49 -= dt) ----------------
        /// <summary>True = handled. Imp Gunner fan, Ember Spitter pearls, Flame Wraith hops.</summary>
        bool Range1967(Enemy e, int k, ref Vector2 v, Vector2 dir, float dist, float dt, ref Color tint)
        {
            var T = T67;
            if (k == 1)
            {
                float L = AtkL1975(e, Tell1967(T.gunFanTellS1967)), p = 1f - Mathf.Clamp01(e.t49 / L); bool wide = e.n1967 == 1; // t1975 L = row F wind-up
                int n = Mathf.Max(1, Complex49 ? T.gunFanN1967 : T.gunFanF0N1967); float step = wide ? T.gunWideDeg1967 : T.gunFanDeg1967;
                if (!Etf1975) ZWedge(e.pos, Deg49(dir), Mathf.Max(2f, step * (n - 1) * 0.5f), T.gunFanConeU1967, E32(0xfee761, 0.08f + 0.22f * p), 0); // t1975 the HFX cone replaces it
                EtfGunner1975(e, L - e.t49, L, dir, n, step);
                if (Deco1971(e)) tint = Color.Lerp(Color.white, new Color(1f, 0.7f, 0.4f), p);
                if (e.t49 > 0) return true;
                AtkStrike1971(e); Vector2 gmz = e.atk1971 != null ? AtkMuzzle1971(e) : e.pos; // t1975 the fan leaves the gun on the strike frame (strike_px)
                Vector2 aim = LeadDir1967(gmz, T.gunFanSpeed1967, T.gunFanLead1967); float dmg = T.gunFanDmg1967 * EDmg49;
                Fan1967(gmz, aim, n, step, T.gunFanSpeed1967, T.gunFanR1967, dmg, E32(0xf77622), "imp_gunner"); HellordAudio.Play("fireball_cast", 1.6f);
                if (wide && T.gunWideN2_1967 > 0) _delay1967.Add(new Delay1967 { kind = 3, t = 0, tell = T.gunWideGapS1967, own = e, gen = e.gen1967, room = curRoom, dir = Rot49(aim, step * 0.5f), n = T.gunWideN2_1967, step = step, speed = T.gunFanSpeed1967, r = T.gunFanR1967, dmg = dmg });
                e.s49 = 0; e.cd49 = T.gunFanCdS1967; e.n1967 = 0; return true;
            }
            if (k == 3 && e.n1967 == 2)
            {
                if (OrbitCount1967(e) == 0) { e.s49 = 0; e.cd49 = T.emPearlCdS1967; e.n1967 = 0; return true; } // every pearl was erased
                if (e.s49 == 1)
                {
                    float L = AtkL1975(e, Tell1967(T.emPearlTellS1967)), p = 1f - Mathf.Clamp01(e.t49 / L); if (Deco1971(e)) tint = Color.Lerp(Color.white, new Color(1f, 0.6f, 0.3f), p); // t1975 L = row K wind-up + hold
                    EtfEmber1975(e, L - e.t49, L, dir);
                    if (e.t49 <= 0) { AtkStrike1971(e); e.s49 = 2; e.t49 = 0; } // t1975 launch phase starts on the strike frame
                    return true;
                }
                if (e.t49 > 0) return true;
                foreach (var b in _eb49)
                {
                    if (!b.alive || b.vis || b.k1967 != 1 || b.own1967 != e || b.gen1967 != e.gen1967) continue;
                    Vector2 d = LeadDir1967(b.p, T.emPearlSpeed1967, T.emPearlLead1967); b.k1967 = 0; b.own1967 = null; b.v = d * T.emPearlSpeed1967; b.life = T49.bulletLifeS49;
                    if ((e.mod1967 & 4) != 0) QueueEcho1967(b.p, b.v, b.r, b.dmg, b.sr.color, b.core.color, "ember_pearl", 0);
                    HellordAudio.Play("bone_orbit_hit", 1.4f); break;
                }
                e.t49 = T.emPearlGapS1967;
                if (OrbitCount1967(e) == 0) { e.s49 = 0; e.cd49 = T.emPearlCdS1967; e.n1967 = 0; }
                return true;
            }
            if (k == 4 && e.s49 >= 10)
            {
                if (e.s49 == 10)
                {
                    e.t1967 -= dt; float p = 1f - Mathf.Clamp01(e.t1967 / Mathf.Max(0.05f, AtkL1975(e, T.fwrHopFlashS1967))); if (Deco1971(e)) tint = Color.Lerp(Color.white, new Color(1f, 0.85f, 0.55f), p); // t1975 row L flash
                    Vector2 hd = e.a1967; float hl = Mathf.Max(0.5f, Mathf.Min(T.fwrHopU1967, RayToBox44(e.pos, hd) - 0.5f));
                    if (DvFloor1994(e)) ZSeg(e.pos, e.pos + hd * hl, e.radius, E32(0xf77622, 0.1f + 0.25f * p), 1); // t1994 v2 body: no hop lane (floor tells off)
                    if (e.t1967 <= 0) { var hr = e.atk1971; float hs = hr != null && hr.attack == "flame_hop" ? Mathf.Max(0.05f, (hr.frames - hr.strike) / (float)Mathf.Max(1, hr.fps)) : T.fwrHopS1967; AtkStrike1971(e); /* t1975 lift-off on the strike frame; travel = the row's air frames (0.2 s, assumed for now) */ e.s49 = 11; e.t1967 = hs; e.cd2_1967 = hl / hs; TellFX.DustPuff(e.pos, 4, 8); }
                    return true;
                }
                v = e.a1967 * e.cd2_1967; e.t1967 -= dt;
                if (e.t1967 <= 0)
                {
                    v = Vector2.zero; if (--e.n1967 > 0) { e.s49 = 10; e.a1967 = HopDir1967(dir); e.t1967 = AtkBeginKey1975(e, DvK1994(e, "wraith"), "flame_hop", e.a1967, T.fwrHopFlashS1967); }
                    else { e.s49 = 1; e.t49 = AtkBeginKey1975(e, DvK1994(e, "wraith"), "flame_ring", dir, Tell1967(T49.fwrTellS49)); HellordAudio.Play("fireball_cast", 0.6f); } // t1975 ring = cast I* at 16 fps, fire tint
                }
                return true;
            }
            return false;
        }
        Vector2 HopDir1967(Vector2 toHero) { Vector2 side = new Vector2(-toHero.y, toHero.x) * (Random.value < 0.5f ? -1f : 1f); return Rot49(side, Random.Range(-35f, 35f)); }
        /// <summary>Start of a range-kit attack (ThinkRange49, s49 0). True = the redo started its own attack.</summary>
        bool RangeStart1967(Enemy e, int k, Vector2 dir)
        {
            var T = T67;
            if (k == 1) { e.s49 = 1; e.t49 = AtkBeginKey1975(e, DvK1994(e, "imp"), "gunner_fan", dir, Tell1967(T.gunFanTellS1967)); /* t1975 row F */ e.n1967 = FloorIdx >= T.gunWideMinFloor1967 && Random.value < T.gunWideChance1967 ? 1 : 0; return true; }
            if (k == 4) { e.s49 = 10; e.n1967 = Mathf.Max(1, T.fwrHops1967); e.a1967 = HopDir1967(dir); e.t1967 = AtkBeginKey1975(e, DvK1994(e, "wraith"), "flame_hop", e.a1967, T.fwrHopFlashS1967); return true; } // t1975 row L: flash = wind-up (0.2 s at 20 fps, assumed for now)
            if (k == 3 && (T98.emberNoGrenade1998 || Random.value >= T.emGrenadeChance1967)) // t1998: no 35% grenade
            {
                e.s49 = 1; e.t49 = AtkBeginKey1975(e, DvK1994(e, "imp"), "ember_gather", dir, Tell1967(T.emPearlTellS1967)); e.n1967 = 2; /* t1975 row K: f0-7 + hold f7 = 1.0 s */ float a0 = Random.value * 360f; int n = Mathf.Max(1, T.emPearlN1967);
                for (int i = 0; i < n; i++) Orbit1967(e, a0 + 360f * i / n, T.emPearlOrbitU1967, T.emPearlSpinDegS1967, T.emPearlR1967, T.emPearlDmg1967 * EDmg49, E32(0xfeae34), "ember_pearl");
                HellordAudio.Play("fireball_cast", 0.9f); return true;
            }
            return false;
        }

        // ---------------- Brute ----------------
        void BruteArc1967(Enemy e)
        {
            var T = T67; int n = Mathf.Max(1, T.bruteArcN1967); float step = n > 1 ? T.bruteArcDeg1967 / (n - 1) : 0f;
            Fan1967(e.pos, e.a49, n, step, T.bruteArcSpeed1967, T.bruteArcR1967, T.bruteArcDmg1967 * EDmg49, E32(0xf77622), "brute_arc");
        }

        // ---------------- Gossip Imp glyph ----------------
        /// <summary>Gossip Imp glyph (gossipSt 4): a + or x of points on the floor around it, then each arm fires outward with gaps between the arms.</summary>
        void Glyph1967(Enemy e, float dt)
        {
            var T = T67; float L = Tell1967(T.gossipGlyphTellS1967); e.gossipT += dt; float p = Mathf.Clamp01(e.gossipT / L);
            int n = Mathf.Max(1, T.gossipGlyphArmN1967); float rot = e.a1967.x;
            for (int a = 0; a < 4; a++)
            {
                Vector2 d = Rot49(Vector2.right, rot + 90f * a);
                ZSeg(e.gossipC + d * T.gossipGlyphStepU1967 * 0.5f, e.gossipC + d * T.gossipGlyphStepU1967 * (n + 0.5f) * p, 0.1f, E32(0x5a6988, 0.4f + 0.4f * p), 1);
                for (int i = 1; i <= n; i++) ZDisc(e.gossipC + d * T.gossipGlyphStepU1967 * i, T.gossipGlyphR1967 * p, E32(0xfee761, 0.5f + 0.5f * p), 0.7f, 2);
            }
            if (e.gossipT < L) return;
            var save = _cur1967; _cur1967 = e;
            for (int a = 0; a < 4; a++) { Vector2 d = Rot49(Vector2.right, rot + 90f * a); for (int i = 1; i <= n; i++) Fire49(e.gossipC + d * T.gossipGlyphStepU1967 * i, d * T.gossipGlyphSpeed1967, T.gossipGlyphR1967, T.gossipGlyphDmg1967 * EDmg49, E32(0xfee761), "gossip_glyph"); }
            _cur1967 = save; HellordAudio.Play("gossip_shout_blast", 1.3f); e.gossipSt = 3; e.gossipT = 0;
        }
        /// <summary>Gossip Imp: called when it would start a shout. True = it drew a glyph instead.</summary>
        bool GlyphStart1967(Enemy e)
        {
            if (!Redo1967 || Random.value >= T67.gossipGlyphChance1967 || !CanStart1967(e)) return false;
            e.gossipSt = 4; e.gossipT = 0; e.gossipC = e.pos; e.a1967 = new Vector2(Random.value < 0.5f ? 0f : 45f, 0f); D2Atk1447(e); HellordAudio.Play("curse_rune_arm", 1.2f); return true;
        }

        // ---------------- bomber blast line ----------------
        void BomberLine1967(Vector2 from, Vector2 dir)
        {
            var T = T67; float dmg = T37.bomberHeroDmg * (1 + (T37.soften679 ? T37.enemyDmgGrowth679 : T37.floorEnemyDmgGrowth) * FloorIdx) * T.bomberLineDmgMul1967;
            for (int i = 0; i < T.bomberLineN1967; i++)
            {
                Vector2 c = from + dir * T.bomberLineStepU1967 * (i + 1); ClampToRoom(ref c, 6);
                _delay1967.Add(new Delay1967 { kind = 1, t = 0, tell = Tell1967(T.bomberLineFirstS1967) + T.bomberLineGapS1967 * i, c = c, rad = T.bomberLineR1967, dmg = dmg, room = curRoom });
            }
        }

        // ---------------- Frost Caster rings / Fire Wheel planted cross (hooked from Think44) ----------------
        void FrostRing1967(Enemy e, float rot)
        {
            var T = T67; int n = Mathf.Max(1, T.fcRingN1967); var save = _cur1967; _cur1967 = e;
            for (int i = 0; i < n; i++)
            {
                Vector2 d = Rot49(Vector2.right, rot + 360f * i / n); _noEcho1967 = true;
                var b = Fire49(e.pos, d * T.fcRingSpeed1967, T.fcRingR1967, T.fcRingDmg1967 * FloorDmg44 * EDmgI49, E32(0x2ce8f5), "frost_ring", 1); _noEcho1967 = false;
                if (b != null) { b.k1967 = 2; b.tag1967 = 0; b.life = 99f; }
            }
            _cur1967 = save; HellordAudio.Play("frost_cleave", 1.4f);
        }
        void FcRings1967(Enemy e)
        {
            var T = T67; float a0 = e.a1967.x;
            for (int r = 0; r < Mathf.Max(1, T.fcRings1967); r++)
            {
                float rot = a0 + T.fcRingRotDeg1967 * r;
                if (r == 0) FrostRing1967(e, rot); else _delay1967.Add(new Delay1967 { kind = 2, t = 0, tell = T.fcRingGapS1967 * r, rot = rot, own = e, gen = e.gen1967, room = curRoom });
            }
        }
        /// <summary>Frost Caster ring tell (shards gather on the circle they will leave from).</summary>
        void FcRingTell1967(Enemy e, float p)
        {
            var T = T67; int n = Mathf.Max(1, T.fcRingN1967); Vector2 o = e.pos;
            for (int i = 0; i < n; i++) ZDisc(o + Rot49(Vector2.right, e.a1967.x + 360f * i / n) * (e.radius + T.fcRingR1967) * (0.6f + 0.6f * p), T.fcRingR1967 * p, E32(0x2ce8f5, 0.4f + 0.5f * p), 0.7f, 3);
            ZRing(o, (e.radius + T.fcRingR1967) * (0.6f + 0.6f * p), E32(0x0099db, 0.5f), 0.7f, 2);
        }
        /// <summary>Fire Wheel planted cross: s1967 1 spin tell, 2 burst, 3 dizzy. Uses the sheet's spin / dizzy rows via v44St.</summary>
        void WheelTurret1967(Enemy e, ref Vector2 v, Vector2 dir, float dist, float dt, ref Color tint)
        {
            var T = T67; var T4 = T44; v = Vector2.zero; int arms = Mathf.Max(1, T.fwTurretArms1967);
            if (e.freezeT > 0) return;
            if (e.s1967 == 1)
            {
                float L = Tell1967(T.fwTurretTellS1967); e.t1967 -= dt; float p = 1f - Mathf.Clamp01(e.t1967 / L);
                e.v44St = 1; e.v44T = T4.fireWheelWindS * (1f - p); WheelRot44(e, -Time.time * (300f + 900f * p)); tint = Color.Lerp(Color.white, new Color(1f, 0.6f, 0.4f), p);
                float len = T.fwTurretSpeed1967 * 0.5f * p;
                for (int i = 0; i < arms; i++) { Vector2 d = Rot49(Vector2.right, e.a1967.x + 360f * i / arms); ZSeg(e.pos, e.pos + d * len, T.fwTurretR1967 * 2f, E32(0xe43b44, 0.2f + 0.4f * p), 1); }
                if (e.t1967 <= 0) { e.s1967 = 2; e.t1967 = T.fwTurretS1967; e.cd2_1967 = 0; HellordAudio.Play("fireball_cast", 1.1f); }
                return;
            }
            if (e.s1967 == 2)
            {
                e.v44St = 1; e.v44T = 0.01f; WheelRot44(e, -Time.time * 1200f); e.t1967 -= dt; e.cd2_1967 -= dt;
                if (e.cd2_1967 <= 0)
                {
                    e.cd2_1967 += Mathf.Max(0.05f, T.fwTurretGapS1967); float a = e.a1967.x + T.fwTurretTurn1967 * (T.fwTurretS1967 - e.t1967);
                    for (int i = 0; i < arms; i++) Fire49(e.pos, Rot49(Vector2.right, a + 360f * i / arms) * T.fwTurretSpeed1967, T.fwTurretR1967, T.fwTurretDmg1967 * EDmg49, E32(0xf77622), "fire_wheel_cross");
                }
                if (e.t1967 <= 0) { e.s1967 = 3; e.t1967 = T.fwTurretDizzyS1967; TellFX.DustPuff(e.pos, 4, 8); }
                return;
            }
            e.v44St = 3; e.t1967 -= dt; e.v44T = Mathf.Max(0.01f, e.t1967); WheelRot44(e, 90f); tint = new Color(0.75f, 0.75f, 0.75f);
            if (e.t1967 <= 0) { e.s1967 = 0; e.n1967 = 0; e.v44St = 0; e.v44T = T4.fireWheelCooldownS / Cd44_49; e.tr.rotation = Quaternion.identity; }
        }
        /// <summary>Fire Wheel case 0 hook. True = the planted cross started (or is waiting for range).</summary>
        bool WheelStart1967(Enemy e, float dist)
        {
            var T = T67; if (!TurretRoom1967 || e.v44T > 0) return false;
            if (e.n1967 == 0) e.n1967 = Random.value < T.fwTurretShare1967 ? 1 : 2;
            if (e.n1967 != 1) return false;
            if (dist > T.fwTurretTriggerU1967 || !CanStart1967(e)) return true;
            e.s1967 = 1; e.t1967 = Tell1967(T.fwTurretTellS1967); e.a1967 = new Vector2(Random.value * 90f, 0f); D2Atk1447(e); HellordAudio.Play("oxhead_horn_windup", 1.6f); return true;
        }

        // ---------------- authored waves (Elite rooms; Curse rooms on top of the horde) ----------------
        string ThemeStr1967(string[] a) => a == null || a.Length == 0 ? "" : a[Mathf.Clamp(Theme, 0, a.Length - 1)];
        /// <summary>Elite room start (StartGoal). True = the redo spawned the room (wave 0; the rest queue).</summary>
        bool StartEliteWaves1967(FloorRoom r, Vector2 elitePos)
        {
            if (!Redo1967) return false; string s = ThemeStr1967(T67.eliteWaves1967); if (string.IsNullOrEmpty(s)) return false;
            _waves1967 = s.Split('|'); _waveIx1967 = 0; _waveRoom1967 = curRoom; _waveT1967 = 0; _pend1967.Clear();
            int n = QueueWave1967(_waves1967[0], elitePos); r.goalN = n; RedoWaves1967++; return n > 0;
        }
        /// <summary>Elite room UpdateGoal hook. True = waves still to come (do not clear yet).</summary>
        bool EliteWavesPending1967(FloorRoom r, float dt)
        {
            if (!Redo1967 || _waves1967 == null || _waveRoom1967 != curRoom) return false;
            _waveT1967 += dt; if (_pend1967.Count > 0) return true;
            if (_waveIx1967 >= _waves1967.Length - 1) return false;
            if (RemainingCount() <= T67.waveNextAtAlive1967 || _waveT1967 > T67.waveMaxS1967) { _waveIx1967++; _waveT1967 = 0; r.goalN += QueueWave1967(_waves1967[_waveIx1967], null); RedoWaves1967++; }
            return true;
        }
        void StartCurseWaves1967() { _curseWaveIx1967 = 0; _waveRoom1967 = curRoom; _waves1967 = null; _pend1967.Clear(); }
        void CurseWaves1967(FloorRoom r)
        {
            if (!Redo1967 || _waveRoom1967 != curRoom) return; var T = T67; if (T.curseWaveAt1967 == null) return;
            string[] w = ThemeStr1967(T.curseWaves1967).Split('|'); float frac = 1f - r.goalT / Mathf.Max(1f, HellordTuning.I.curseSeconds);
            while (_curseWaveIx1967 < T.curseWaveAt1967.Length && _curseWaveIx1967 < w.Length && frac >= T.curseWaveAt1967[_curseWaveIx1967]) { QueueWave1967(w[_curseWaveIx1967], null); _curseWaveIx1967++; RedoWaves1967++; }
        }
        /// <summary>Queues one wave: the elite (if listed and a position is given) spawns now, everyone else after a spawn reticle.</summary>
        int QueueWave1967(string wave, Vector2? elitePos)
        {
            int n = 0; var T = T67;
            foreach (var raw in wave.Split(','))
            {
                string w = raw.Trim().ToLowerInvariant(); if (w.Length == 0) continue;
                if (w == "elite" && elitePos.HasValue) { var el = SpawnEnemyAt(EType.Elite, elitePos.Value); if (el != null) { el.mod1967 |= 8; n++; } continue; }
                Vector2 p = _heroPos; for (int tries = 0; tries < 8; tries++) { p = _heroPos + Rot49(Vector2.right, Random.value * 360f) * Random.Range(T.waveMinHeroU1967, T.waveMaxHeroU1967); ClampToRoom(ref p, 10); if ((p - _heroPos).magnitude >= T.waveMinHeroU1967 * 0.8f) break; }
                _pend1967.Add(new Pend1967 { t = 0, p = p, what = w, room = curRoom }); n++;
            }
            return n;
        }
        void UpdatePending1967(float dt)
        {
            var T = T67;
            for (int i = _pend1967.Count - 1; i >= 0; i--)
            {
                var q = _pend1967[i]; if (q.room != curRoom || !floorMode) { _pend1967.RemoveAt(i); continue; }
                q.t += dt; float p = Mathf.Clamp01(q.t / Mathf.Max(0.05f, T.reticleS1967)); Reticle1967(q.p, p);
                if (q.t < T.reticleS1967) continue;
                _pend1967.RemoveAt(i); var e = SpawnByName1967(q.what, q.p);
                if (e != null) { e.mod1967 |= 8; HordeFX.CheapBurst(e.pos + Vector2.up * 0.6f, E32(0x181425), 8); }
            }
        }
        Enemy SpawnByName1967(string w, Vector2 p)
        {
            Enemy e; int k = 0, v44 = 0, v37 = 0, m36 = -1; EType t;
            if (w.Length > 0 && w[0] == '!') w = w.Substring(1); else w = WaveSub2036(w); // t2036: '!' = the forced newcomer; other unmet names become known demons
            switch (w)
            {
                case "elite": t = EType.Elite; break; case "imp": t = EType.Imp; break; case "ghoul": t = EType.Ghoul; break; case "brute": t = EType.Brute; break;
                case "splitter": t = EType.Splitter; break; case "hook": t = EType.HookThrower; break; case "gossip": t = EType.GossipImp; break;
                case "gunner": t = EType.Imp; k = 1; break; case "snowball": t = EType.Imp; k = 2; break; case "ember": t = EType.Imp; k = 3; break;
                case "flamewraith": t = EType.Ghoul; k = 4; break; case "icesniper": t = EType.Ghoul; k = 5; break; case "frostbrute": t = EType.Brute; k = 6; break;
                case "sack": t = EType.Imp; k = 7; break; case "archer": t = EType.Imp; k = 8; break;
                case "caster": t = EType.Imp; v44 = 3; break; case "wheel": t = EType.Brute; v44 = 4; break;
                case "frostimp": t = EType.Imp; v37 = 1; break; case "bomber": t = EType.Imp; v37 = 2; break;
                case "riceghost": t = EType.Imp; m36 = 1; break; case "bloater": t = EType.Ghoul; m36 = 0; break; case "grindermonk": t = EType.Brute; m36 = 2; break; // t2036 Mortar demons by name
                default: Debug.LogWarning("[t1967] unknown wave demon '" + w + "'"); return null;
            }
            e = SpawnEnemyAt(t, p); if (e == null) return null;
            if (m36 >= 0) ApplyMortarKind2036(e, m36);
            else if (k > 0) SetKind49(e, k);
            else if (v44 > 0) MakeVariant44(e, v44);
            else if (v37 == 1) { e.variant = 1; e.maxHp *= T37.frostHpMul; e.hp = e.maxHp; e.speed *= T37.frostSpeedMul; e.frames = VariantFrames37(e.type, 1); e.sr.sprite = e.frames[0]; }
            else if (v37 == 2) { e.variant = 2; e.maxHp *= T37.bomberHpMul; e.hp = e.maxHp; e.speed *= T37.bomberSpeedMul; e.fuseT = -1; e.frames = VariantFrames37(e.type, 2); e.sr.sprite = e.frames[0]; }
            return e;
        }

        // ---------------- test menu (ENEMIES tab) ----------------
        static readonly string[] TmKits1967 = { "gunner", "archer", "icesniper", "snowball", "ember", "flamewraith", "sack", "frostbrute" };
        static readonly string[] TmModNames1967 = { "random (by floor)", "Cursed", "Final Gasp", "Echo", "all three" };
        static readonly string[] TmRoomNames1967 = { "real room", "as Elite/Curse (spiral, wall-stick rings)", "as Nest/Curse (planted Fire Wheel)" };
        void TabEnemies1967()
        {
            TmLabel("T1967 ENEMY REDO (Gungeon-style, existing skins)");
            if (TmBtn("Enemy redo: " + (Redo1967 ? "ON" : "OFF = old behaviour") + "   (session only; tunable enemyRedo1967)")) { _tmRedo1967 = !Redo1967; TmSay("Enemy redo " + (_tmRedo1967 == true ? "ON" : "OFF")); }
            TmRow();
            foreach (var k in TmKits1967) { string w = k; if (TmBtn(w)) TmAction(() => TmSpawn1967(w)); }
            TmRow();
            if (TmBtn("Floor gates: " + (_tmIgnoreFloor1967 ? "IGNORED (test)" : "on (Brute arc, Elite spiral, lunge / grab need floor 2+; Imp/Ghoul shots from floor " + (T67.redoRangedMinFloor1967 + 1) + ")") + "  (click)")) { _tmIgnoreFloor1967 = !_tmIgnoreFloor1967; TmSay("Floor gates " + (_tmIgnoreFloor1967 ? "ignored" : "on")); }
            if (TmBtn("New demons get: " + TmModNames1967[_tmMod1967] + "  (click to change)")) _tmMod1967 = (_tmMod1967 + 1) % TmModNames1967.Length;
            if (TmBtn("Room rules: " + TmRoomNames1967[_tmRoom1967] + "  (click to change)")) _tmRoom1967 = (_tmRoom1967 + 1) % TmRoomNames1967.Length;
            TmBtn("Live enemy bullets " + _ebAlive49 + "/" + (Redo1967 ? T67.bulletMaxRedo1967 : T49.bulletMax49) + "  shots " + RedoShots1967 + "  echoes " + RedoEchoes1967 + "  gasps " + RedoGasps1967 + "  holds " + RedoHolds1967 + "  sniper waits " + RedoSnipeBlocks1967 + "  dash-check waits " + RedoDashBlocks1967 + "  waves " + RedoWaves1967 + "  orbit cancels " + RedoOrbitCancels1967, false);
        }
        void TmSpawn1967(string w)
        {
            int n = _tmSpawnN, made = 0;
            for (int i = 0; i < n; i++) { var p = _heroPos + Random.insideUnitCircle.normalized * (HellordTuning.I.testSpawnDistU + Random.value * 1.5f); ClampToRoom(ref p, 10); if (SpawnByName1967(w, p) != null) made++; }
            TmSay("Spawned " + made + "/" + n + " x " + w);
        }
    }
}
