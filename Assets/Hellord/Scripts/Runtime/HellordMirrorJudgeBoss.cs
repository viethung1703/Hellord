using System.Collections.Generic;
using UnityEngine;

// Boss 6: The Karma Mirror Judge (孽镜判官 — Floor 6: Mirror of Retribution Hell)
// - Rendered with MoneyMaker's hand-pixelled boss_mirror_judge.png (8x64x64, native 1x, 16 PPU, Point filter).
// - 5 distinct shooter patterns (ZERO spirals, ZERO generic fans, ZERO generic gapped rings, Phase 2 at 50% HP, shuffle-bag pacing):
//     0. Mirror Relay Ricochet (mirror_relay): summons 2 (P1) / 3 (P2) floating Bronze Mirrors with a subtle silver-teal bounce-path
//        telegraph, then fires 6 (P1) / 9 (P2) Karma Shards that visibly ricochet mirror-to-mirror along that exact path.
//     1. Mirrored Twin Illusion (mirror_twin): spawns 1 (P1) / 2 (P2) destructible pale silver-teal Mirror Clones (boss_mirror_clone.png)
//        on opposite sides; Judge & Clones fire synchronized converging mirror-symmetry cross-lines with clean weave gaps.
//     2. Prism Refraction Beams (mirror_prism): summons a central rotating mirror_prism.png firing 2 (P1) / 3 (P2) paired waves of
//        mirror_prism_orb.png toward opposite walls; on wall contact, each orb refracts into a 45 deg bounced pair of Karma Shards.
//     3. Shattered Mirror Curtain (mirror_shatter): summons a line of 4 (P1) / 5 (P2) hanging mirror_pane.png mirrors (intact -> cracking tell),
//        then shatters them sequentially into staggered sweeping silver-shard waves with clear safe corridors.
//     4. Karma Mirror Wall Barrage (mirror_wall_barrage, wsMode = 7): wakes Mirror Hell's 4 bronze wall-mirror sconces firing diagonal
//        45 deg ricochet Karma Shards that bounce once off the opposite wall while the Judge calmly stalks.
namespace Hellord
{
    public partial class HellordGame
    {
        public bool IsMirrorJudge => BossKind44 == 6;
        public bool MirrorJudgeReworkActive => On2239 && IsMirrorJudge && BossAlive && T2239.mirrorJudgeReworkOn;
        public bool MirrorJudgeHold6 => MirrorJudgeReworkActive && _mj6St != MjStCool;
        public float MirrorJudgeWalkMul6 => _mj6St == MjStCool ? 0.88f : 0f;

        // ---------------- Boss 6 Telemetry ----------------
        public int mj6Moves, mj6RelayBounces, mj6ClonesSpawned, mj6ClonesShattered, mj6PrismRefractions, mj6PaneShatters, mj6WallShots;
        public readonly int[] mj6MoveCounts = new int[5];
        public float mj6Phase2T;
        public string mj6LastMove = "none";

        const int MjStCool = 0, MjStRelay = 1, MjStTwin = 2, MjStPrism = 3, MjStShatter = 4, MjStWall = 5;
        int _mj6St = MjStCool;
        int _mj6Sub;
        float _mj6T, _mj6SubT, _mj6AnimT;
        int _mj6ShotsLeft;
        int _mj6LastMove = -1;
        readonly List<int> _mj6Bag = new List<int>(8);
        bool _mj6Casting;

        // --- Move 0: Mirror Relay Ricochet ---
        class RelayNode6 { public SpriteRenderer sr, sigil; public Vector2 pos; public float flashT, age; }
        readonly List<RelayNode6> _mj6RelayNodes = new List<RelayNode6>();
        readonly List<SpriteRenderer> _mj6RelayLines = new List<SpriteRenderer>();
        class RelayBolt6
        {
            public SpriteRenderer sr;
            public Vector2 pos;
            public int segIdx; // 0 = Judge -> Node[0], 1 = Node[0] -> Node[1], ..., last = Node[last] -> exit
            public float speed, dmg, age;
        }
        readonly List<RelayBolt6> _mj6RelayBolts = new List<RelayBolt6>();
        Vector2 _mj6RelayExitDir = Vector2.down;
        Vector2 _mj6RelayOrigin;

        // --- Move 1: Mirrored Twin Illusion Clones ---
        class MirrorCloneRef6 { public Enemy e; public SpriteRenderer sigil; public float life; }
        readonly List<MirrorCloneRef6> _mj6Clones = new List<MirrorCloneRef6>();

        // --- Move 2: Central Prism Refraction Core ---
        SpriteRenderer _mj6PrismSr, _mj6PrismSigil;
        Vector2 _mj6PrismPos;
        float _mj6PrismAge;

        // --- Move 3: Shattered Mirror Curtain Panes ---
        class MirrorPane6 { public SpriteRenderer sr; public Vector2 pos, fireDir; public float age; public bool shattered; }
        readonly List<MirrorPane6> _mj6Panes = new List<MirrorPane6>();
        int _mj6PaneSide;

        void ResetMirrorJudge6()
        {
            CleanupMirrorJudge6();
            _mj6St = MjStCool;
            _mj6Sub = 0;
            _mj6T = 0.85f;
            _mj6SubT = 0f;
            _mj6AnimT = 0f;
            _mj6ShotsLeft = 0;
            _mj6LastMove = -1;
            _mj6Casting = false;
            _mj6Bag.Clear();
            mj6Moves = mj6RelayBounces = mj6ClonesSpawned = mj6ClonesShattered = mj6PrismRefractions = mj6PaneShatters = mj6WallShots = 0;
            for (int i = 0; i < 5; i++) mj6MoveCounts[i] = 0;
            mj6Phase2T = 0f;
            mj6LastMove = "none";
        }

        void CleanupMirrorJudge6()
        {
            ClearRelay6();
            ClearClones6();
            ClearPrismCore6();
            ClearPanes6();
            ClearMirrorOrbsAndFx6();
            _mj6Casting = false;
        }

        void ClearRelay6()
        {
            foreach (var n in _mj6RelayNodes)
            {
                if (n.sr != null) Destroy(n.sr.gameObject);
                if (n.sigil != null) Destroy(n.sigil.gameObject);
            }
            _mj6RelayNodes.Clear();
            foreach (var ln in _mj6RelayLines) if (ln != null) Destroy(ln.gameObject);
            _mj6RelayLines.Clear();
            foreach (var b in _mj6RelayBolts) if (b.sr != null) Destroy(b.sr.gameObject);
            _mj6RelayBolts.Clear();
        }

        void ClearClones6()
        {
            foreach (var c in _mj6Clones)
            {
                if (c.sigil != null) Destroy(c.sigil.gameObject);
                if (c.e != null && c.e.mc6 == 3)
                {
                    c.e.alive = false; c.e.dying = false; c.e.mc6 = 0;
                    if (c.e.sr != null) { c.e.sr.enabled = false; c.e.sr.gameObject.SetActive(false); }
                }
            }
            _mj6Clones.Clear();
        }

        void ClearPrismCore6()
        {
            if (_mj6PrismSr != null) { Destroy(_mj6PrismSr.gameObject); _mj6PrismSr = null; }
            if (_mj6PrismSigil != null) { Destroy(_mj6PrismSigil.gameObject); _mj6PrismSigil = null; }
        }

        void ClearPanes6()
        {
            foreach (var p in _mj6Panes) if (p.sr != null) Destroy(p.sr.gameObject);
            _mj6Panes.Clear();
        }

        bool _mj6LockFaceWest;
        void AnimateMirrorJudge6(float dt, bool faceWest)
        {
            if (!IsMirrorJudge || _bossBody == null) return;
            var fr = MirrorCourtArt6.Judge();
            if (fr == null || fr.Length < 8) return;
            _mj6AnimT += dt;
            int f = _mj6Casting
                ? 4 + (Mathf.FloorToInt(_mj6AnimT * 10f) % 4)
                : (Mathf.FloorToInt(_mj6AnimT * 7f) % 4);
            _bossBody.sprite = fr[f];
            _bossBody.flipX = (_mj6St != MjStCool) ? _mj6LockFaceWest : faceWest;
            _bossBody.transform.localScale = Vector3.one;
            _bossBody.transform.localRotation = Quaternion.identity;
        }

        // ---------------- Destructible Mirror Clone Proxy Hooks ----------------
        void UpdateMirrorCloneProxy6(Enemy e, float dt)
        {
            e.hitT -= dt; e.animT += dt;
            var fr = MirrorCCloneFrames56() ?? MirrorCourtArt6.Clone(); // HM-56: clones mirror the living karma mirror
            if (fr != null && fr.Length > 0)
                e.sr.sprite = fr[Mathf.FloorToInt(e.animT * 7f) % fr.Length];
            e.sr.flipX = (_heroPos.x < e.pos.x);
            e.sr.color = e.hitT > 0f ? Color.white : new Color(0.92f, 0.98f, 1f, 0.92f);
            e.tr.position = e.pos;
        }

        void OnMirrorCloneKilled6(Enemy e)
        {
            SpawnMirrorShatter6(e.pos, 0.65f, true);
            mj6ClonesShattered++;
            HellordAudio.Play("enemy_hit", 1.32f);
            for (int i = _mj6Clones.Count - 1; i >= 0; i--)
            {
                if (_mj6Clones[i].e == e)
                {
                    if (_mj6Clones[i].sigil != null) Destroy(_mj6Clones[i].sigil.gameObject);
                    _mj6Clones.RemoveAt(i);
                }
            }
            e.alive = false; e.dying = true; e.deathT = 0f;
        }

        // ---------------- Wall Shooter Mode 7: Diagonal 45 deg Ricochet Sconces ----------------
        void MirrorWallShot6(WS2239 w, BossPat2239 p)
        {
            // Alternating +40 deg / -40 deg diagonal ricochet Karma Shards bouncing once off the opposite wall
            float sign = ((w.shotI + w.idx) & 1) == 0 ? 1f : -1f;
            float deg = sign * 40f;
            Vector2 d = Rot49(w.dir, deg).normalized;
            var b = FireKarmaShard6(w.muzzle, d, p.speed, p.radius, BulletDmg2239(p), true, 1, 5.2f, true);
            if (b != null)
            {
                b.wsShot2239 = true;
                b.wg2239 = (w.edgeU + 0.35f) / Mathf.Max(0.5f, p.speed);
                ws2239Shots++; bp2239Fired++; mj6WallShots++;
            }
            w.shotI++;
        }

        // ---------------- Shuffle Bag & Helper ----------------
        int NextMirrorJudgeMove6()
        {
            if (_mj6Bag.Count == 0)
            {
                bool hasWs = AnyLiveShooters6();
                var list = new List<int> { 0, 1, 2, 3 };
                if (hasWs) list.Add(4);
                for (int i = list.Count - 1; i > 0; i--)
                {
                    int j = Random.Range(0, i + 1);
                    int tmp = list[i]; list[i] = list[j]; list[j] = tmp;
                }
                if (list.Count > 1 && list[0] == _mj6LastMove)
                {
                    int tmp = list[0]; list[0] = list[1]; list[1] = tmp;
                }
                _mj6Bag.AddRange(list);
            }
            int pick = _mj6Bag[0];
            _mj6Bag.RemoveAt(0);
            _mj6LastMove = pick;
            return pick;
        }

        bool AnyLiveShooters6()
        {
            foreach (var w in _ws2239) if (w.e != null && w.e.alive && w.e.ws2239 > 0) return true;
            return false;
        }

        float JudgeBulletDmg6(float mul = 1f)
        {
            return 11f * mul * (1f + HellordTuning.I.floorEnemyDmgGrowth * FloorIdx);
        }

        SpriteRenderer AddRelayLine6(Vector2 a, Vector2 b)
        {
            Vector2 d = b - a;
            float len = d.magnitude;
            if (len < 0.05f) return null;
            var sr = NewSR("mj6_relay_line", transform, HArt.Pixel(), HellordRoom.BaseOrder + 50);
            Vector2 mid = (a + b) * 0.5f;
            sr.transform.position = new Vector3(mid.x, mid.y + 0.5f, 0f);
            sr.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            sr.transform.localScale = new Vector3(len * HArt.PPU, 2f, 1f);
            sr.color = new Color(0.17f, 0.91f, 0.96f, 0.42f); // subtle ghostly silver-teal bounce guide
            _mj6RelayLines.Add(sr);
            return sr;
        }

        // ---------------- Main Boss 6 Update ----------------
        void UpdateMirrorJudge6(float dt)
        {
            if (!BossAlive) { CleanupMirrorJudge6(); return; }
            if (!_phase2 && _boss.maxHp > 0f && _boss.hp <= _boss.maxHp * 0.5f)
            {
                _phase2 = true;
                mj6Phase2T = Mathf.Max(0.01f, runTime - _bossSpawnT);
                SpawnMirrorShatter6(_boss.pos, MirrorCActive56() ? 3.2f : 0.7f, true); // HM-58: living mirror center
                HellordAudio.Play("oxhead_phase_change");
            }

            // Always update persistent ambient boss helpers (relay bolts, clones, prism core, panes)
            UpdateRelayActors6(dt);
            UpdateClonesLife6(dt);
            UpdatePrismVisual6(dt);

            // Clamp Judge cleanly inside boss room with anti-stall
            Arena2239(out var alo, out var ahi);
            _boss.pos.x = Mathf.Clamp(_boss.pos.x, alo.x + 1.1f, ahi.x - 1.1f);
            _boss.pos.y = Mathf.Clamp(_boss.pos.y, alo.y + 1.0f, ahi.y - 1.0f);
            KitClamp2155(ref _boss.pos, 18);

            if (_mj6St == MjStCool)
            {
                _mj6Casting = false;
                // Gentle dignified stalk toward comfortable court distance (~5.5 u)
                Vector2 toH = _heroPos - _boss.pos;
                float dH = toH.magnitude;
                Vector2 center = (alo + ahi) * 0.5f;
                Vector2 dir = dH > 6.4f ? toH / dH : (dH < 3.4f ? -toH / Mathf.Max(0.1f, dH) : (center - _boss.pos).normalized * 0.35f);
                _boss.pos += dir * (2.35f * dt);
                KitClamp2155(ref _boss.pos, 18);
                _bossRoot.position = _boss.pos;

                _mj6T -= dt;
                if (_mj6T <= 0f)
                {
                    int mv = NextMirrorJudgeMove6();
                    StartMirrorJudgeMove6(mv, alo, ahi);
                }
                return;
            }

            if (_mj6St == MjStRelay) StepRelayMove6(dt);
            else if (_mj6St == MjStTwin) StepTwinMove6(dt);
            else if (_mj6St == MjStPrism) StepPrismMove6(dt, alo, ahi);
            else if (_mj6St == MjStShatter) StepShatterMove6(dt);
            else if (_mj6St == MjStWall) StepWallMove6(dt, alo, ahi);

            _bossRoot.position = _boss.pos;
        }

        void StartMirrorJudgeMove6(int mv, Vector2 alo, Vector2 ahi)
        {
            mj6Moves++;
            mj6MoveCounts[mv]++;
            _mj6Sub = 0;
            _mj6SubT = 0f;
            _mj6Casting = true;
            _mj6LockFaceWest = (_heroPos.x < _boss.pos.x);
            Vector2 mid = (alo + ahi) * 0.5f;
            float rx = (ahi.x - alo.x) * 0.33f;
            float ry = (ahi.y - alo.y) * 0.31f;

            if (mv == 0)
            {
                // 0. Mirror Relay Ricochet
                mj6LastMove = "mirror_relay";
                _mj6St = MjStRelay;
                ClearRelay6();
                int count = _phase2 ? 3 : 2;
                bool flip = (mj6Moves & 1) == 1;
                Vector2[] pts = count == 3
                    ? new[]
                    {
                        new Vector2(mid.x + (flip ? -rx : rx), mid.y + ry * 0.7f),
                        new Vector2(mid.x + (flip ? rx : -rx), mid.y - ry * 0.1f),
                        new Vector2(mid.x + (flip ? -rx * 0.55f : rx * 0.55f), mid.y - ry * 0.85f),
                    }
                    : new[]
                    {
                        new Vector2(mid.x + (flip ? -rx : rx), mid.y + ry * 0.65f),
                        new Vector2(mid.x + (flip ? rx : -rx), mid.y - ry * 0.65f),
                    };

                var totFr = MirrorCourtArt6.Totem();
                var sigFr = MirrorCourtArt6.SigilGround();
                if (pts.Length > 0) _mj6LockFaceWest = pts[0].x < _boss.pos.x;
                if (MirrorCActive56() && _bossBody != null && pts.Length > 0) _bossBody.flipX = _mj6LockFaceWest; // HM-58 v6: lock facing to first relay node for entire relay skill
                _mj6RelayOrigin = MirrorCActive56() ? (MirrorCMouth56(false) - Vector2.up * 0.55f) : DiyuBossB2Active54() ? (DiyuBossB2JudgeBrush54(false) - Vector2.up * 0.55f) : _boss.pos; // HM-54: brush tip on open book; HM-56: open fanged mouth of the living karma mirror
                for (int i = 0; i < pts.Length; i++)
                {
                    var p = pts[i];
                    KitClamp2155(ref p, 22);
                    SpriteRenderer sig = null;
                    if (sigFr != null && sigFr.Length > 0)
                    {
                        sig = NewSR("mj6_rel_sig", transform, sigFr[0], HellordRoom.BaseOrder + 42);
                        sig.transform.position = new Vector3(p.x, p.y - 0.06f, 0f);
                    }
                    var sr = NewSR("mj6_rel_node", transform, totFr != null ? totFr[0] : HArt.Pixel(), HellordRoom.BaseOrder + 200);
                    sr.transform.position = new Vector3(p.x, p.y, 0f);
                    _mj6RelayNodes.Add(new RelayNode6 { sr = sr, sigil = sig, pos = p, flashT = 0.25f, age = 0f });
                }

                // Exit ray from final mirror toward hero's current area
                Vector2 lastP = _mj6RelayNodes[_mj6RelayNodes.Count - 1].pos;
                Vector2 toH = _heroPos - lastP;
                _mj6RelayExitDir = toH.sqrMagnitude > 0.1f ? toH.normalized : Vector2.down;

                // HM-58 v7: no floor bounce-path warning lines on Mirror Relay

                _mj6T = 0.46f; // HM-54 timing pass: telegraph before firing the train (was 0.72 s), still readable from the bounce-path lines
                _mj6ShotsLeft = _phase2 ? 9 : 6;
                HellordAudio.Play("enemy_hit", 1.15f);
            }
            else if (mv == 1)
            {
                // 1. Mirrored Twin Illusion
                mj6LastMove = "mirror_twin";
                _mj6St = MjStTwin;
                ClearClones6();
                int count = _phase2 ? 2 : 1;
                var clFr = MirrorCourtArt6.Clone();
                var sigFr = MirrorCourtArt6.SigilGround();
                Vector2[] spots = count == 2
                    ? new[]
                    {
                        new Vector2(mid.x - rx * 0.95f, mid.y + ry * 0.55f),
                        new Vector2(mid.x + rx * 0.95f, mid.y - ry * 0.55f),
                    }
                    : new[]
                    {
                        new Vector2(mid.x + (_boss.pos.x < mid.x ? rx * 0.95f : -rx * 0.95f), mid.y + (_boss.pos.y < mid.y ? ry * 0.5f : -ry * 0.5f)),
                    };

                for (int i = 0; i < spots.Length; i++)
                {
                    var p = spots[i];
                    KitClamp2155(ref p, 24);
                    var ce = SpawnEnemyAt(EType.Imp, p);
                    if (ce == null) continue;
                    ce.mc6 = 3;
                    ce.nest = false;
                    ce.maxHp = ce.hp = Mathf.Max(45f, _boss.maxHp * 0.045f);
                    ce.speed = 0f;
                    ce.radius = MirrorCActive56() ? 1.4f : 0.85f; // HM-58: 112x112 living mirror clone hurtbox
                    ce.hitY = MirrorCActive56() ? 2.6f : 0.65f;
                    ce.dmg = 0f;
                    ce.xp = 0;
                    if (clFr != null && clFr.Length > 0) { ce.frames = clFr; ce.sr.sprite = clFr[0]; }
                    ce.tr.localScale = Vector3.one;
                    ce.sr.color = new Color(0.92f, 0.98f, 1f, 0.92f);
                    SpriteRenderer sig = null;
                    if (sigFr != null && sigFr.Length > 0)
                    {
                        sig = NewSR("mj6_clone_sig", transform, sigFr[0], HellordRoom.BaseOrder + 42);
                        sig.transform.position = new Vector3(p.x, p.y - 0.1f, 0f);
                    }
                    SpawnMirrorShatter6(p, 0.65f, true);
                    _mj6Clones.Add(new MirrorCloneRef6 { e = ce, sigil = sig, life = 5.5f });
                    mj6ClonesSpawned++;
                }
                _mj6T = 0.46f;
                _mj6ShotsLeft = _phase2 ? 3 : 2;
                HellordAudio.Play("enemy_hit", 1.25f);
            }
            else if (mv == 2)
            {
                // 2. Prism Refraction Beams
                mj6LastMove = "mirror_prism";
                _mj6St = MjStPrism;
                ClearPrismCore6();
                _mj6PrismPos = mid;
                _mj6PrismAge = 0f;
                var pFr = MirrorCourtArt6.Prism();
                var sigFr = MirrorCourtArt6.SigilGround();
                if (sigFr != null && sigFr.Length > 0)
                {
                    _mj6PrismSigil = NewSR("mj6_prism_sig", transform, sigFr[0], HellordRoom.BaseOrder + 42);
                    _mj6PrismSigil.transform.position = new Vector3(mid.x, mid.y - 0.08f, 0f);
                }
                _mj6PrismSr = NewSR("mj6_prism_core", transform, pFr != null ? pFr[0] : HArt.Pixel(), HellordRoom.BaseOrder + 220);
                _mj6PrismSr.transform.position = new Vector3(mid.x, mid.y + 0.55f, 0f);
                SpawnMirrorShatter6(mid, 0.55f, true);
                _mj6T = 0.46f;
                _mj6ShotsLeft = _phase2 ? 3 : 2;
                HellordAudio.Play("enemy_hit", 1.05f);
            }
            else if (mv == 3)
            {
                // 3. Shattered Mirror Curtain
                mj6LastMove = "mirror_shatter";
                _mj6St = MjStShatter;
                ClearPanes6();
                int count = _phase2 ? 5 : 4;
                int side = (_mj6PaneSide++) % 3; // 0 = North->South, 1 = West->East, 2 = East->West
                var paneFr = MirrorCourtArt6.Pane();
                for (int i = 0; i < count; i++)
                {
                    float u = count > 1 ? (float)i / (count - 1) : 0.5f;
                    Vector2 p, fdir;
                    if (side == 0)
                    {
                        p = new Vector2(Mathf.Lerp(alo.x + 2.2f, ahi.x - 2.2f, u), ahi.y - 1.35f);
                        fdir = Vector2.down;
                    }
                    else if (side == 1)
                    {
                        p = new Vector2(alo.x + 1.85f, Mathf.Lerp(alo.y + 1.6f, ahi.y - 1.6f, u));
                        fdir = Vector2.right;
                    }
                    else
                    {
                        p = new Vector2(ahi.x - 1.85f, Mathf.Lerp(alo.y + 1.6f, ahi.y - 1.6f, u));
                        fdir = Vector2.left;
                    }
                    KitClamp2155(ref p, 20);
                    var sr = NewSR("mj6_pane_" + i, transform, paneFr != null ? paneFr[0] : HArt.Pixel(), HellordRoom.BaseOrder + 210);
                    sr.transform.position = new Vector3(p.x, p.y + 0.55f, 0f);
                    _mj6Panes.Add(new MirrorPane6 { sr = sr, pos = p, fireDir = fdir, age = 0f, shattered = false });
                }
                _mj6T = 0.64f; // crack telegraph (HM-54 timing pass: was 0.85 s)
                _mj6Sub = 0;   // next pane index to shatter
                HellordAudio.Play("enemy_hit", 1.22f);
            }
            else
            {
                // 4. Karma Mirror Wall Barrage (wsMode = 7)
                mj6LastMove = "mirror_wall_barrage";
                _mj6St = MjStWall;
                _mj6Casting = false;
                var pat = new BossPat2239
                {
                    name = "Karma Mirror Wall Barrage",
                    kind = 6,
                    wsMode = 7,
                    bullet = "ws_bullet_mirror",
                    colorHex = 0xc0cbdc,
                    count = 1,
                    speed = _phase2 ? 8.6f : 7.8f,
                    spreadDeg = 0f,
                    volleys = _phase2 ? 4 : 3,
                    volleyGapS = _phase2 ? 0.32f : 0.38f,
                    radius = 0.23f,
                    dmgMul = 0.95f,
                    bounces = 1,
                    fireSfx = "enemy_hit",
                    fireSfxPitch = 1.2f,
                };
                ShootersFire2239(pat, 0.72f, false);
                sc2239WallSkills++;
                _mj6T = _phase2 ? 2.05f : 1.95f;
            }
        }

        // ---------------- Move 0: Mirror Relay Ricochet ----------------
        void StepRelayMove6(float dt)
        {
            _mj6T -= dt;
            if (_mj6Sub == 0)
            {
                // Telegraph pulse on lines
                float pulse = 0.30f + 0.22f * Mathf.Sin(runTime * 14f);
                foreach (var ln in _mj6RelayLines) if (ln != null) ln.color = new Color(0.17f, 0.91f, 0.96f, pulse);
                if (_mj6T <= 0f) { _mj6Sub = 1; _mj6SubT = 0f; }
                return;
            }
            if (_mj6Sub == 1)
            {
                _mj6SubT -= dt;
                if (_mj6SubT <= 0f && _mj6ShotsLeft > 0)
                {
                    _mj6ShotsLeft--;
                    _mj6SubT = _phase2 ? 0.07f : 0.08f; // HM-54 timing pass: faster bolt train (was 0.13 / 0.16 s)
                    var shFr = MirrorCourtArt6.KarmaShard();
                    var relFx = Db2FxOn54() ? Db2FxRelayBolt54() : null; // HM-54: stronger Mirror Judge relay bolt
                    if (relFx != null && relFx.Length > 0) shFr = relFx;
                    var sr = NewSR("mj6_rel_bolt", transform, shFr != null ? shFr[0] : HArt.Pixel(), T2239.bulletSort49 + 3);
                    if (shFr == relFx && relFx != null) Db2FxShade54(sr, 6, 0.05f);
                    sr.transform.position = new Vector3(_mj6RelayOrigin.x, _mj6RelayOrigin.y + 0.55f, 0f);
                    _mj6RelayBolts.Add(new RelayBolt6
                    {
                        sr = sr, pos = _mj6RelayOrigin, segIdx = 0,
                        speed = _phase2 ? 18.5f : 17.0f, dmg = JudgeBulletDmg6(0.95f), age = 0f // HM-54 timing pass: relay bolts 7.0 -> 17.0 u/s (the ~40 u mirror-to-mirror path made the relay last ~4.5 s even at 11.5)
                    });
                    HellordAudio.Play("enemy_hit", 1.32f);
                }
                if (_mj6ShotsLeft <= 0 && _mj6RelayBolts.Count == 0)
                {
                    ClearRelay6();
                    FinishJudgeMove6(_phase2 ? 0.78f : 1.02f);
                }
            }
        }

        void UpdateRelayActors6(float dt)
        {
            var totFr = MirrorCourtArt6.Totem();
            var sigFr = MirrorCourtArt6.SigilGround();
            for (int i = 0; i < _mj6RelayNodes.Count; i++)
            {
                var n = _mj6RelayNodes[i];
                n.age += dt;
                if (n.flashT > 0f) n.flashT = Mathf.Max(0f, n.flashT - dt);
                if (n.sr != null && totFr != null && totFr.Length >= 4)
                    n.sr.sprite = totFr[n.flashT > 0f ? 2 + (Mathf.FloorToInt(n.age * 16f) & 1) : (Mathf.FloorToInt(n.age * 6f) & 1)];
                if (n.sigil != null && sigFr != null && sigFr.Length > 0)
                    n.sigil.sprite = sigFr[Mathf.FloorToInt(n.age * 7f) % sigFr.Length];
            }

            var shFrDefault6 = MirrorCourtArt6.KarmaShard();
            var relFxU = Db2FxOn54() ? Db2FxRelayBolt54() : null;
            var shFr = relFxU != null && relFxU.Length > 0 ? relFxU : shFrDefault6;
            for (int i = _mj6RelayBolts.Count - 1; i >= 0; i--)
            {
                var b = _mj6RelayBolts[i];
                b.age += dt;
                if (b.sr == null || _mj6RelayNodes.Count == 0) { _mj6RelayBolts.RemoveAt(i); continue; }
                if (shFr != null && shFr.Length > 0)
                    b.sr.sprite = shFr[Mathf.FloorToInt(b.age * 12f) % shFr.Length];

                if (b.segIdx < _mj6RelayNodes.Count)
                {
                    var target = _mj6RelayNodes[b.segIdx];
                    Vector2 to = target.pos - b.pos;
                    float dist = to.magnitude;
                    float step = b.speed * dt;
                    Vector2 dir = dist > 0.01f ? to / dist : Vector2.right;
                    b.sr.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);

                    if (step >= dist)
                    {
                        b.pos = target.pos;
                        target.flashT = 0.28f;
                        SpawnMirrorShatter6(target.pos, 0.55f, true);
                        mj6RelayBounces++;
                        b.segIdx++;
                        if (b.segIdx >= _mj6RelayNodes.Count)
                        {
                            // Launch real EB49 Karma Shard along the final exit ray!
                            FireKarmaShard6(target.pos + _mj6RelayExitDir * 0.25f, _mj6RelayExitDir, b.speed * 0.86f, 0.24f, b.dmg, true, 0, 3.8f, true);
                            Destroy(b.sr.gameObject);
                            _mj6RelayBolts.RemoveAt(i);
                            continue;
                        }
                    }
                    else
                    {
                        b.pos += dir * step;
                    }
                    b.sr.transform.position = new Vector3(b.pos.x, b.pos.y + 0.55f, 0f);

                    if (mode == Mode.Play && (_heroPos - b.pos).sqrMagnitude < 0.48f * 0.48f)
                    {
                        HurtHero(b.dmg, "mirror_relay");
                        SpawnMirrorShatter6(b.pos, 0.55f, true);
                        Destroy(b.sr.gameObject);
                        _mj6RelayBolts.RemoveAt(i);
                    }
                }
                else
                {
                    Destroy(b.sr.gameObject);
                    _mj6RelayBolts.RemoveAt(i);
                }
            }
        }

        // ---------------- Move 1: Mirrored Twin Illusion ----------------
        void StepTwinMove6(float dt)
        {
            _mj6T -= dt;
            if (_mj6T > 0f) return;

            if (_mj6ShotsLeft > 0)
            {
                _mj6ShotsLeft--;
                float spd = _phase2 ? 8.8f : 8.0f; // HM-54 timing pass (Fire49 x0.72 -> ~5.8 / 6.3 u/s actual)
                float dmg = JudgeBulletDmg6(0.9f);
                // Real Judge fires a paired parallel cross-line with a clean weave gap
                FireSymmetryPair6(MirrorCActive56() ? MirrorCMouth56(true) : DiyuBossB2Active54() ? DiyuBossB2JudgeBrush54(true) : _boss.pos, _heroPos, spd, dmg); // HM-54: brush tip on open book; HM-56: open fanged mouth
                // Every surviving Mirror Clone fires its synchronized mirrored cross-line
                for (int i = 0; i < _mj6Clones.Count; i++)
                {
                    var ce = _mj6Clones[i].e;
                    if (ce != null && ce.alive && ce.mc6 == 3)
                        FireSymmetryPair6(MirrorCActive56() ? MirrorCMouthAt56(ce.pos, ce.sr != null && ce.sr.flipX, true) : ce.pos, _heroPos, spd, dmg * 0.85f); // HM-58: clone fires from open belly mouth
                }
                HellordAudio.Play("enemy_hit", 1.24f);
                _mj6T = _phase2 ? 0.42f : 0.50f;
            }
            else
            {
                FinishJudgeMove6(_phase2 ? 0.82f : 1.05f);
            }
        }

        void FireSymmetryPair6(Vector2 from, Vector2 toward, float speed, float dmg)
        {
            Vector2 d = toward - from;
            if (d.sqrMagnitude < 0.05f) d = Vector2.down;
            d.Normalize();
            Vector2 perp = new Vector2(-d.y, d.x);
            // 2 parallel offset lanes leaving a clean center gap to weave through
            FireKarmaShard6(from + perp * 0.58f, d, speed, 0.22f, dmg, true, 0, 4.2f, true);
            FireKarmaShard6(from - perp * 0.58f, d, speed, 0.22f, dmg, true, 0, 4.2f, true);
        }

        void UpdateClonesLife6(float dt)
        {
            var sigFr = MirrorCourtArt6.SigilGround();
            for (int i = _mj6Clones.Count - 1; i >= 0; i--)
            {
                var c = _mj6Clones[i];
                c.life -= dt;
                if (c.sigil != null && sigFr != null && sigFr.Length > 0)
                    c.sigil.sprite = sigFr[Mathf.FloorToInt(runTime * 7f) % sigFr.Length];
                if (c.e == null || !c.e.alive || c.life <= 0f)
                {
                    if (c.e != null && c.e.alive && c.e.mc6 == 3)
                    {
                        SpawnMirrorShatter6(c.e.pos, 0.65f, true);
                        c.e.alive = false; c.e.dying = false; c.e.mc6 = 0;
                        if (c.e.sr != null) { c.e.sr.enabled = false; c.e.sr.gameObject.SetActive(false); }
                    }
                    if (c.sigil != null) Destroy(c.sigil.gameObject);
                    _mj6Clones.RemoveAt(i);
                }
            }
        }

        // ---------------- Move 2: Prism Refraction Beams ----------------
        void StepPrismMove6(float dt, Vector2 alo, Vector2 ahi)
        {
            _mj6T -= dt;
            if (_mj6T > 0f) return;

            if (_mj6ShotsLeft > 0)
            {
                _mj6ShotsLeft--;
                // Alternating cardinal (+) and diagonal (x) paired opposite-wall prism orbs
                float baseDeg = (_mj6Sub++ & 1) == 0 ? 18f : 63f;
                float orbSpd = _phase2 ? 7.6f : 6.8f;
                float splitSpd = _phase2 ? 8.4f : 7.6f;
                float dmg = JudgeBulletDmg6(0.95f);
                for (int k = 0; k < 4; k++)
                {
                    float rad = (baseDeg + k * 90f) * Mathf.Deg2Rad;
                    Vector2 d = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                    LaunchMirrorPrismOrb6(_mj6PrismPos + d * 0.35f, d, orbSpd, 20f, dmg, splitSpd, true, true);
                }
                HellordAudio.Play("enemy_hit", 1.08f);
                _mj6T = _phase2 ? 0.50f : 0.58f;
            }
            else
            {
                SpawnMirrorShatter6(_mj6PrismPos, 0.55f, true);
                ClearPrismCore6();
                FinishJudgeMove6(_phase2 ? 0.85f : 1.08f);
            }
        }

        void UpdatePrismVisual6(float dt)
        {
            if (_mj6PrismSr == null) return;
            _mj6PrismAge += dt;
            var pFr = MirrorCourtArt6.Prism();
            if (pFr != null && pFr.Length > 0)
                _mj6PrismSr.sprite = pFr[Mathf.FloorToInt(_mj6PrismAge * 8f) % pFr.Length];
            var sigFr = MirrorCourtArt6.SigilGround();
            if (_mj6PrismSigil != null && sigFr != null && sigFr.Length > 0)
                _mj6PrismSigil.sprite = sigFr[Mathf.FloorToInt(_mj6PrismAge * 7f) % sigFr.Length];
        }

        // ---------------- Move 3: Shattered Mirror Curtain ----------------
        void StepShatterMove6(float dt)
        {
            var paneFr = MirrorCourtArt6.Pane();
            for (int i = 0; i < _mj6Panes.Count; i++)
            {
                var p = _mj6Panes[i];
                if (p.shattered || p.sr == null || paneFr == null || paneFr.Length < 4) continue;
                p.age += dt;
                int f = p.age < 0.35f ? (Mathf.FloorToInt(p.age * 6f) & 1) : (p.age < 0.65f ? 2 : 3);
                p.sr.sprite = paneFr[f];
            }

            _mj6T -= dt;
            if (_mj6T > 0f) return;

            if (_mj6Sub < _mj6Panes.Count)
            {
                var pane = _mj6Panes[_mj6Sub++];
                pane.shattered = true;
                if (pane.sr != null) { Destroy(pane.sr.gameObject); pane.sr = null; }
                SpawnMirrorShatter6(pane.pos, 0.55f, true);
                mj6PaneShatters++;

                // Launch a crisp 3-shard staggered sweeping ribbon with safe gaps between panes
                Vector2 perp = new Vector2(-pane.fireDir.y, pane.fireDir.x);
                float spd = _phase2 ? 8.6f : 7.8f;
                float dmg = JudgeBulletDmg6(0.9f);
                FireKarmaShard6(pane.pos, pane.fireDir, spd, 0.22f, dmg, true, 0, 4.4f, true);
                FireKarmaShard6(pane.pos + perp * 0.42f, pane.fireDir, spd * 0.88f, 0.22f, dmg, true, 0, 4.4f, true);
                FireKarmaShard6(pane.pos - perp * 0.42f, pane.fireDir, spd * 0.88f, 0.22f, dmg, true, 0, 4.4f, true);
                HellordAudio.Play("enemy_hit", 1.35f);
                _mj6T = _phase2 ? 0.13f : 0.15f;
            }
            else
            {
                ClearPanes6();
                FinishJudgeMove6(_phase2 ? 0.82f : 1.05f);
            }
        }

        // ---------------- Move 4: Karma Mirror Wall Barrage ----------------
        void StepWallMove6(float dt, Vector2 alo, Vector2 ahi)
        {
            // Calm dignified stalk while wall-mirror sconces fire diagonal ricochets
            Vector2 toH = _heroPos - _boss.pos;
            float dH = toH.magnitude;
            if (dH > 5.8f) _boss.pos += (toH / dH) * (1.9f * dt);
            else if (dH < 3.5f) _boss.pos -= (toH / Mathf.Max(0.1f, dH)) * (1.4f * dt);
            KitClamp2155(ref _boss.pos, 18);

            _mj6T -= dt;
            if (_mj6T <= 0f) FinishJudgeMove6(_phase2 ? 0.85f : 1.05f);
        }

        void FinishJudgeMove6(float coolS)
        {
            _mj6St = MjStCool;
            _mj6Casting = false;
            _mj6T = coolS * T2239.mj6CoolMul;
        }
    }
}
