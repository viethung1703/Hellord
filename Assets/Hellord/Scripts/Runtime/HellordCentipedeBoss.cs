using System.Collections.Generic;
using PixelFXPack;
using UnityEngine;

// Boss 5: The Blood-Pool Centipede (Pool of Blood Hell, BossKind44 == 5)
// - Articulated multi-segment body: Head (boss_centipede_head.png, 4f @ 10fps) + 5 trailing body segments (boss_centipede_seg.png)
//   + barbed tail (boss_centipede_tail.png), chained along a smooth breadcrumb ring buffer (~1.35 u spacing).
// - All 6 trailing segment proxies are real Enemy slots (bp5 == 3) that forward player damage straight to _boss with per-segment hit flash.
// - 5 distinct shooter patterns (ZERO spirals, ZERO generic fans, ZERO generic gapped rings, Phase 2 at 50% HP, shuffle-bag pacing):
//     0. S-Curve Mire Surge (centipede_surge): submerges (boss_centipede_ripple.png), erupts in a sweeping sinusoidal S-curve across the room
//        pushing a rolling cresting tide-wave of ws_bullet_blood.png with a clean surf-gap to dodge-roll through (2 sweeps in P2).
//     1. Rippling Segment Zipper (centipede_zipper): coils smoothly in an arc while its 5 body segments flash sequentially head-to-tail,
//        each firing perpendicular pairs of ws_bullet_blood.png droplets like a rhythmic moving zipper wave (2 passes in P2).
//     2. Pulsing Mire Sacs (centipede_sacs): plants 3 (P1) / 4 (P2) destructible blood_sac.png pods (bp5 == 4); player skills can destroy
//        them early, or after ~3.2s each bursts with blood_splash_burst.png into a 6-way ws_bullet_blood.png cross.
//     3. Splitting Clot Barrage (centipede_clots): snaps mandibles and lobs 3 (P1) / 5 (P2) slow blood_clot_orb.png spheres that pop
//        mid-flight and split perpendicularly into twin-wave corridors of ws_bullet_blood.png.
//     4. Bone-Spout Wall Barrage (centipede_wall_barrage, wsMode = 6): wakes Pool of Blood's 4 pale-bone skull wall shooters
//        (wallshooter_blood_{N,W,E}.png) to pour slow, steady dripping vertical/horizontal curtain lanes while the Centipede stalks calmly.
namespace Hellord
{
    public partial class HellordGame
    {
        bool IsCentipede => BossKind44 == 5;
        bool CentipedeReworkActive => On2239 && Script2239 && T2239.centipedeReworkOn && BossKind44 == 5;

        // ---------------- Centipede State ----------------
        const int CpStCool = 0, CpStSurgeSub = 1, CpStSurgeRun = 2, CpStZipper = 3, CpStSacs = 4, CpStClots = 5, CpStWall = 6;
        const int CpTrailCap = 512;
        const int CpSegCount = 6; // 5 body segments + 1 barbed tail
        const float CpSegSpacing = 1.35f;
        const float CpSacFuse5 = 2.4f; // HM-54 timing pass: mire sacs burst after 2.4 s (was 3.2 s)

        int _cp5St;
        float _cp5T, _cp5AnimT, _cp5HeadAngle;
        bool _cp5Submerged;
        int _cp5LastMove = -1;
        readonly List<int> _cp5Bag = new List<int>();
        readonly Vector2[] _cp5Trail = new Vector2[CpTrailCap];
        int _cp5TrailHead, _cp5TrailCount;
        readonly Enemy[] _cp5Segs = new Enemy[CpSegCount];
        readonly float[] _cp5SegFlash = new float[CpSegCount];

        // Sub-move timers/params
        int _cp5SubLeft, _cp5SubI;
        float _cp5SubT, _cp5MoveDur, _cp5MoveElap;
        Vector2 _cp5StartPos, _cp5EndPos, _cp5Perp;
        float _cp5SinAmp, _cp5ArcAngle, _cp5ArcDir;
        Vector2 _cp5ArcCenter;
        float _cp5ArcR;
        float _cp5WaveCd;

        // Telemetry
        public int cp5Moves, cp5SacsPlanted, cp5SacsKilled, cp5SacsBurst, cp5ClotSplits;
        public int[] cp5MoveCounts = new int[5];
        public float cp5Phase2T;
        public string cp5LastMove = "none";
        public int Cp5State => _cp5St;

        static readonly string[] Cp5MoveNames = { "centipede_surge", "centipede_zipper", "centipede_sacs", "centipede_clots", "centipede_wall_barrage" };

        bool CentipedeHold5 => CentipedeReworkActive; // Centipede drives its own smooth serpentine movement
        float CentipedeWalkMul5 => 0f;

        // ---------------- Lifecycle ----------------
        void ResetCentipede5()
        {
            CleanupCentipede5();
            _cp5St = CpStCool;
            _cp5T = 0.85f;
            _cp5AnimT = 0f;
            _cp5HeadAngle = -90f;
            _cp5Submerged = false;
            _cp5LastMove = -1;
            _cp5Bag.Clear();
            cp5Moves = cp5SacsPlanted = cp5SacsKilled = cp5SacsBurst = cp5ClotSplits = 0;
            for (int i = 0; i < 5; i++) cp5MoveCounts[i] = 0;
            cp5Phase2T = 0f;
            cp5LastMove = "none";
            if (IsCentipede && BossAlive)
            {
                SeedCentipedeTrail5(_boss.pos);
                SpawnCentipedeSegments5();
            }
        }

        void CleanupCentipede5()
        {
            for (int i = 0; i < CpSegCount; i++)
            {
                var s = _cp5Segs[i];
                if (s != null)
                {
                    s.alive = false; s.dying = false; s.bp5 = 0;
                    if (s.tr != null) s.tr.rotation = Quaternion.identity;
                    if (s.sr != null) { s.sr.enabled = false; s.sr.gameObject.SetActive(false); }
                    _cp5Segs[i] = null;
                }
                _cp5SegFlash[i] = 0f;
            }
            // Clear any remaining destructible sacs
            if (_en != null)
            {
                for (int i = 0; i < maxEnemies; i++)
                {
                    var o = _en[i];
                    if (o != null && o.bp5 == 4)
                    {
                        o.alive = false; o.dying = false; o.bp5 = 0;
                        if (o.sr != null) { o.sr.enabled = false; o.sr.gameObject.SetActive(false); }
                    }
                }
            }
            if (_bossBody != null) _bossBody.transform.localRotation = Quaternion.identity;
        }

        void SeedCentipedeTrail5(Vector2 headPos)
        {
            _cp5TrailHead = 0;
            _cp5TrailCount = 0;
            // Pre-seed graceful S-curve trailing behind the head (HM-54: longer horizontal trail for bigger Batch 2 chain)
            int steps = DiyuBossB2On54 ? 175 : 130;
            for (int i = steps; i >= 0; i--)
            {
                float d = i * 0.10f;
                Vector2 p = DiyuBossB2On54
                    ? headPos + new Vector2(-d * 0.90f, Mathf.Sin(d * 0.55f) * 1.0f)
                    : headPos + new Vector2(Mathf.Sin(d * 0.75f) * 1.1f, d * 0.45f);
                BossClampCentipede5(ref p);
                PushCentipedeTrail5(p);
            }
        }

        void PushCentipedeTrail5(Vector2 p)
        {
            if (_cp5TrailCount > 0)
            {
                Vector2 last = _cp5Trail[_cp5TrailHead];
                float dist = (p - last).magnitude;
                if (dist < 0.08f) return;
                int sub = Mathf.Min(12, Mathf.Max(1, Mathf.FloorToInt(dist / 0.10f)));
                for (int k = 1; k <= sub; k++)
                {
                    _cp5TrailHead = (_cp5TrailHead + 1) % CpTrailCap;
                    _cp5Trail[_cp5TrailHead] = Vector2.Lerp(last, p, k / (float)sub);
                    if (_cp5TrailCount < CpTrailCap) _cp5TrailCount++;
                }
                return;
            }
            _cp5TrailHead = 0;
            _cp5Trail[0] = p;
            _cp5TrailCount = 1;
        }

        Vector2 SampleCentipedeTrail5(float distBack, out Vector2 tangent)
        {
            tangent = new Vector2(Mathf.Cos(_cp5HeadAngle * Mathf.Deg2Rad), Mathf.Sin(_cp5HeadAngle * Mathf.Deg2Rad));
            if (_cp5TrailCount <= 1) return _boss != null ? _boss.pos : Vector2.zero;
            float acc = 0f;
            int idx = _cp5TrailHead;
            Vector2 prev = _cp5Trail[idx];
            for (int step = 1; step < _cp5TrailCount; step++)
            {
                int ni = (idx - 1 + CpTrailCap) % CpTrailCap;
                Vector2 cur = _cp5Trail[ni];
                float seg = (prev - cur).magnitude;
                if (acc + seg >= distBack && seg > 0.0001f)
                {
                    float u = (distBack - acc) / seg;
                    Vector2 pos = Vector2.Lerp(prev, cur, u);
                    tangent = (prev - cur) / seg;
                    return pos;
                }
                acc += seg;
                prev = cur;
                idx = ni;
            }
            return prev;
        }

        Enemy AllocCentipedeSlot5()
        {
            for (int k = 0; k < maxEnemies; k++)
            {
                var c = _en[(_nextEnemy + k) % maxEnemies];
                if (c.id != BossSlot && !c.alive && !c.dying && c.ws2239 == 0 && c.bp5 == 0)
                {
                    _nextEnemy = (c.id + 1) % maxEnemies;
                    return c;
                }
            }
            return null;
        }

        void SpawnCentipedeSegments5()
        {
            var segFr = BloodPoolArt5.CentipedeSeg();
            var tailFr = BloodPoolArt5.CentipedeTail();
            for (int i = 0; i < CpSegCount; i++)
            {
                if (_cp5Segs[i] != null && _cp5Segs[i].alive) continue;
                var s = AllocCentipedeSlot5();
                if (s == null) break;
                bool isTail = i == CpSegCount - 1;
                s.type = EType.Elite; s.elite = false; s.boss = false; s.nest = false; s.ws2239 = 0;
                s.bp5 = 3; s.bp5Idx = i;
                s.alive = true; s.dying = false;
                s.maxHp = s.hp = 999999f;
                s.radius = isTail ? 0.72f : 0.85f;
                s.hitY = 0.0f;
                s.dmg = 14f;
                s.xp = 0;
                s.hitT = 0f;
                s.burnT = s.chillT = s.shockT = s.bleedT = s.curseT = s.freezeT = s.stun53 = 0f;
                s.frames = isTail ? tailFr : segFr;
                s.sr.sprite = (s.frames != null && s.frames.Length > 0) ? s.frames[0] : null;
                s.sr.color = Color.white;
                s.sr.flipX = false;
                s.sr.enabled = true;
                s.sr.gameObject.SetActive(true);
                HordeFX.Prepare(s.sr);
                _cp5Segs[i] = s;
            }
            SyncCentipedeSegments5(0f);
        }

        void SyncCentipedeSegments5(float dt)
        {
            var segFr = BloodPoolArt5.CentipedeSeg();
            var tailFr = BloodPoolArt5.CentipedeTail();
            var ripFr = BloodPoolArt5.CentipedeRipple();
            for (int i = 0; i < CpSegCount; i++)
            {
                var s = _cp5Segs[i];
                if (s == null || !s.alive) continue;
                s.hitT -= dt;
                if (_cp5SegFlash[i] > 0f) _cp5SegFlash[i] -= dt;
                float segDist = DiyuBossB2Active54() ? Db2CentipedeDist54(i) : (i + 1) * CpSegSpacing;
                Vector2 pos = SampleCentipedeTrail5(segDist, out var tan);
                s.pos = pos;
                float ang = Mathf.Atan2(tan.y, tan.x) * Mathf.Rad2Deg;
                bool isTail = i == CpSegCount - 1;

                if (_cp5Submerged)
                {
                    if (ripFr != null && ripFr.Length > 0)
                        s.sr.sprite = ripFr[Mathf.FloorToInt(_cp5AnimT * 8f + i) % ripFr.Length];
                    s.tr.rotation = Quaternion.identity;
                    s.sr.color = new Color(1f, 1f, 1f, 0.85f);
                    s.sr.sortingOrder = HellordRoom.BaseOrder + 42;
                }
                else
                {
                    var fr = isTail ? tailFr : segFr;
                    if (fr != null && fr.Length > 0)
                        s.sr.sprite = fr[Mathf.FloorToInt(_cp5AnimT * 10f + i) % fr.Length];
                    s.tr.rotation = Quaternion.Euler(0f, 0f, ang);
                    bool flash = s.hitT > 0f || _cp5SegFlash[i] > 0f;
                    s.sr.color = flash ? new Color(1f, 0.92f, 0.72f, 1f) : Color.white;
                    s.sr.sortingOrder = YSort(pos.y) - (i + 1);
                    // Segment contact damage
                    if ((pos - _heroPos).sqrMagnitude < (s.radius + 0.36f) * (s.radius + 0.36f))
                        HurtHero(_boss.dmg * 0.7f, "CentipedeSeg", false, true);
                }
                s.tr.position = new Vector3(Snap(pos.x), Snap(pos.y), 0f);
            }
        }

        void UpdateCentipedeSegProxy5(Enemy e, float dt)
        {
            // Driven by SyncCentipedeSegments5 from UpdateCentipede5; just clean up if boss died
            bool bossStillDying = _boss != null && _boss.dying && IsCentipede && DiyuBossB2Active54();
            if ((!BossAlive && !bossStillDying) || !IsCentipede)
            {
                e.alive = false; e.bp5 = 0;
                if (e.sr != null) { e.sr.enabled = false; e.sr.gameObject.SetActive(false); }
            }
        }

        // ---------------- Destructible Pulsing Mire Sacs (bp5 == 4) ----------------
        void PlantCentipedeSac5(Vector2 pos)
        {
            var fr = BloodPoolArt5.BloodSac();
            if (fr == null || fr.Length == 0) return;
            var s = AllocCentipedeSlot5();
            if (s == null) return;
            s.type = EType.Ghoul; s.elite = false; s.boss = false; s.nest = false; s.ws2239 = 0;
            s.bp5 = 4; s.bp5T = CpSacFuse5; s.animT = 0f;
            s.pos = pos;
            s.maxHp = s.hp = 38f * (1f + 0.12f * FloorIdx);
            s.radius = 0.65f; s.hitY = 0.65f; s.dmg = 10f; s.xp = 0;
            s.alive = true; s.dying = false; s.hitT = 0f;
            s.burnT = s.chillT = s.shockT = s.bleedT = s.curseT = s.freezeT = s.stun53 = 0f;
            s.frames = fr;
            s.sr.sprite = fr[0];
            s.sr.color = Color.white;
            s.sr.flipX = false;
            s.sr.enabled = true;
            s.sr.gameObject.SetActive(true);
            s.tr.position = new Vector3(Snap(pos.x), Snap(pos.y), 0f);
            s.tr.rotation = Quaternion.identity;
            s.sr.sortingOrder = YSort(pos.y);
            HordeFX.Prepare(s.sr);
            SpawnBloodSplash5(pos, 0.15f, true);
            cp5SacsPlanted++;
        }

        void UpdateCentipedeSac5(Enemy e, float dt)
        {
            if (!BossAlive || !IsCentipede)
            {
                e.alive = false; e.bp5 = 0;
                if (e.sr != null) { e.sr.enabled = false; e.sr.gameObject.SetActive(false); }
                return;
            }
            e.hitT -= dt;
            e.bp5T -= dt;
            e.animT += dt * 8f;
            var fr = BloodPoolArt5.BloodSac();
            if (fr != null && fr.Length > 0) e.sr.sprite = fr[Mathf.FloorToInt(e.animT) % fr.Length];
            // Swell pulse as burst approaches
            float urg = 1f - Mathf.Clamp01(e.bp5T / CpSacFuse5);
            float sc = 1f + urg * 0.22f * Mathf.Abs(Mathf.Sin(e.animT * 2.2f));
            e.tr.localScale = new Vector3(sc, sc, 1f);
            e.sr.color = e.hitT > 0f ? new Color(1f, 0.85f, 0.85f, 1f) : (urg > 0.72f ? new Color(1f, 0.82f, 0.82f, 1f) : Color.white);
            e.tr.position = new Vector3(Snap(e.pos.x), Snap(e.pos.y), 0f);
            e.sr.sortingOrder = YSort(e.pos.y);

            if (e.bp5T <= 0f)
            {
                // Burst into 6-way cross of ws_bullet_blood
                SpawnBloodSplash5(e.pos, 0.25f, true);
                float dmg = CentipedeBulletDmg5(0.90f);
                float baseDeg = (e.id & 1) == 0 ? 0f : 30f;
                for (int k = 0; k < 6; k++)
                {
                    float rad = (baseDeg + k * 60f) * Mathf.Deg2Rad;
                    FireBloodDroplet5(e.pos + Vector2.up * 0.35f, new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)), 8.0f, 0.24f, dmg, true);
                }
                cp5SacsBurst++;
                HellordAudio.Play("enemy_hit", 0.72f);
                e.tr.localScale = Vector3.one;
                e.alive = false; e.bp5 = 0;
                e.sr.enabled = false; e.sr.gameObject.SetActive(false);
            }
        }

        void OnCentipedeSacKilled5(Enemy e)
        {
            SpawnBloodSplash5(e.pos, 0.25f, true);
            cp5SacsKilled++;
            HellordAudio.Play("enemy_death", 1.15f);
            e.tr.localScale = Vector3.one;
            e.alive = false; e.dying = false; e.bp5 = 0;
            e.sr.enabled = false; e.sr.gameObject.SetActive(false);
        }

        // ---------------- Helpers ----------------
        float CentipedeBulletDmg5(float mul = 1f) => BBulletDmg * T2239.bossDamageMul * (1f + T2239.floorBossDmgGrowth * FloorIdx) * mul;

        void BossClampCentipede5(ref Vector2 p)
        {
            Arena2239(out var lo, out var hi);
            float padX = 1.4f, padY = 1.1f;
            p.x = Mathf.Clamp(p.x, lo.x + padX, hi.x - padX);
            p.y = Mathf.Clamp(p.y, lo.y + padY, hi.y - padY);
            BossKitClamp2174(ref p);
        }

        void MoveCentipedeHead5(Enemy e, Vector2 targetPos, float speed, float dt)
        {
            Vector2 d = targetPos - e.pos;
            float dist = d.magnitude;
            if (dist > 0.02f)
            {
                Vector2 step = d / dist * Mathf.Min(dist, speed * dt);
                e.pos += step;
                BossClampCentipede5(ref e.pos);
                float wantAng = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                _cp5HeadAngle = Mathf.MoveTowardsAngle(_cp5HeadAngle, wantAng, 420f * dt);
                PushCentipedeTrail5(e.pos);
            }
        }

        void StalkCentipede5(Enemy e, float dt, float speed)
        {
            // Smooth serpentine figure-8 / orbit stalking at comfortable mid-range (~5.5-7.0 u from hero)
            Arena2239(out var lo, out var hi);
            Vector2 center = (lo + hi) * 0.5f;
            float t = runTime * 0.85f;
            Vector2 fig8 = center + new Vector2(Mathf.Sin(t) * (hi.x - lo.x) * 0.28f, Mathf.Sin(t * 2f) * (hi.y - lo.y) * 0.22f);
            Vector2 awayHero = (e.pos - _heroPos).normalized;
            if ((e.pos - _heroPos).magnitude < 4.0f) fig8 += awayHero * 3.0f;
            BossClampCentipede5(ref fig8);
            MoveCentipedeHead5(e, fig8, speed, dt);
        }

        int NextCentipedeMove5()
        {
            if (_cp5Bag.Count == 0)
            {
                for (int i = 0; i < 5; i++) _cp5Bag.Add(i);
                for (int i = _cp5Bag.Count - 1; i > 0; i--)
                {
                    int j = Random.Range(0, i + 1);
                    int tmp = _cp5Bag[i]; _cp5Bag[i] = _cp5Bag[j]; _cp5Bag[j] = tmp;
                }
                if (_cp5LastMove >= 0 && _cp5Bag[0] == _cp5LastMove)
                {
                    int tmp = _cp5Bag[0]; _cp5Bag[0] = _cp5Bag[1]; _cp5Bag[1] = tmp;
                }
            }
            int mv = _cp5Bag[0];
            _cp5Bag.RemoveAt(0);
            _cp5LastMove = mv;
            return mv;
        }

        // ---------------- Boss Head Rendering ----------------
        void AnimateCentipede5(float dt, bool faceWest)
        {
            if (!IsCentipede || _bossBody == null) return;
            _cp5AnimT += dt;
            if (_cp5Submerged)
            {
                var rip = BloodPoolArt5.CentipedeRipple();
                if (rip != null && rip.Length > 0)
                    _bossBody.sprite = rip[Mathf.FloorToInt(_cp5AnimT * 8f) % rip.Length];
                _bossBody.flipX = false;
                _bossBody.transform.localRotation = Quaternion.identity;
                _bossBody.sortingOrder = HellordRoom.BaseOrder + 44;
                _bossBody.color = new Color(1f, 1f, 1f, 0.9f);
            }
            else
            {
                var fr = BloodPoolArt5.CentipedeHead();
                if (fr != null && fr.Length > 0)
                    _bossBody.sprite = fr[Mathf.FloorToInt(_cp5AnimT * 10f) % fr.Length];
                _bossBody.flipX = false;
                _bossBody.transform.localRotation = Quaternion.Euler(0f, 0f, _cp5HeadAngle);
                _bossBody.color = (_boss != null && _boss.hitT > 0f) ? new Color(1f, 0.85f, 0.85f, 1f) : Color.white;
            }
        }

        // ---------------- Main Boss AI Update ----------------
        void UpdateCentipede5(float dt)
        {
            var e = _boss;
            if (e == null || !e.alive) return;
            UpdateSigns2239(dt);
            UpdateWsFlash2239(dt);

            if (_cp5Segs[0] == null)
            {
                SeedCentipedeTrail5(e.pos);
                SpawnCentipedeSegments5();
            }

            // Phase 2 trigger at 50% HP
            if (!_p2_2239 && e.hp <= e.maxHp * 0.50f)
            {
                _p2_2239 = true;
                _phase2 = true;
                cp5Phase2T = runTime - _bossSpawnT;
                _hpFlashF = 2; _hpFlashT = 0.6f;
                ScreenShake.Add(2.2f, 0.25f);
                HellordAudio.Play("oxhead_phase_change");
            }

            if (_bossIntroT > 0f)
            {
                SyncCentipedeSegments5(dt);
                return;
            }

            bool p2 = _p2_2239;
            Arena2239(out var lo, out var hi);
            Vector2 center = (lo + hi) * 0.5f;

            switch (_cp5St)
            {
                case CpStCool:
                    _cp5Submerged = false;
                    StalkCentipede5(e, dt, p2 ? 4.4f : 3.6f);
                    _cp5T -= dt;
                    if (_cp5T <= 0f) StartCentipedeMove5(e, NextCentipedeMove5(), lo, hi, center, p2);
                    break;

                case CpStSurgeSub: // Underwater flank reposition before S-curve eruption
                    _cp5Submerged = true;
                    MoveCentipedeHead5(e, _cp5StartPos, 9.5f, dt);
                    _cp5T -= dt;
                    if (_cp5T <= 0f || (e.pos - _cp5StartPos).magnitude < 0.6f)
                    {
                        _cp5Submerged = false;
                        SpawnBloodSplash5(e.pos, 0.25f, true);
                        ScreenShake.Add(1.4f, 0.16f);
                        HellordAudio.Play("oxhead_roar", 1.15f);
                        _cp5St = CpStSurgeRun;
                        _cp5MoveElap = 0f;
                        _cp5MoveDur = p2 ? 1.45f : 1.65f;
                        _cp5WaveCd = 0.22f;
                    }
                    break;

                case CpStSurgeRun: // Sweeping sinusoidal S-curve pushing rolling tide-wave with surf-gap
                    _cp5MoveElap += dt;
                    float u = Mathf.Clamp01(_cp5MoveElap / _cp5MoveDur);
                    Vector2 baseP = Vector2.Lerp(_cp5StartPos, _cp5EndPos, u);
                    Vector2 sPos = baseP + _cp5Perp * (Mathf.Sin(u * Mathf.PI * 2f) * _cp5SinAmp);
                    BossClampCentipede5(ref sPos);
                    MoveCentipedeHead5(e, sPos, 12.5f, dt);

                    _cp5WaveCd -= dt;
                    if (_cp5WaveCd <= 0f)
                    {
                        _cp5WaveCd = p2 ? 0.22f : 0.25f;
                        // Rolling cresting tide-wave perpendicular to travel with a clean central surf-gap
                        Vector2 fwd = (_cp5EndPos - _cp5StartPos).normalized;
                        Vector2 side = new Vector2(-fwd.y, fwd.x);
                        Vector2 toH = (_heroPos - e.pos);
                        float sign = Vector2.Dot(toH, side) >= 0f ? 1f : -1f;
                        Vector2 waveDir = side * sign;
                        float dmg = CentipedeBulletDmg5(0.85f);
                        // 4-droplet wave bar with a ~2.6 u gap in the middle for dodge-rolling / weaving
                        float[] offsets = { -2.4f, -1.5f, 1.5f, 2.4f };
                        for (int k = 0; k < offsets.Length; k++)
                        {
                            Vector2 spPos = e.pos + fwd * offsets[k];
                            FireBloodDroplet5(spPos, (waveDir + fwd * 0.15f).normalized, (p2 ? 8.6f : 7.8f) * T2239.cp5SpeedMul, 0.24f, dmg, true);
                        }
                    }

                    if (_cp5MoveElap >= _cp5MoveDur)
                    {
                        _cp5SubLeft--;
                        if (_cp5SubLeft > 0)
                        {
                            // Second sweep in Phase 2: flip direction
                            var tmp = _cp5StartPos; _cp5StartPos = _cp5EndPos; _cp5EndPos = tmp;
                            _cp5Perp = -_cp5Perp;
                            _cp5St = CpStSurgeSub;
                            _cp5T = 0.50f;
                            SpawnBloodSplash5(e.pos, 0.2f, true);
                        }
                        else EndCentipedeMove5(p2);
                    }
                    break;

                case CpStZipper: // Coiling arc + head-to-tail sequential segment perpendicular zipper fire
                    _cp5ArcAngle += _cp5ArcDir * (p2 ? 1.85f : 1.55f) * dt;
                    Vector2 arcTgt = _cp5ArcCenter + new Vector2(Mathf.Cos(_cp5ArcAngle), Mathf.Sin(_cp5ArcAngle)) * _cp5ArcR;
                    BossClampCentipede5(ref arcTgt);
                    MoveCentipedeHead5(e, arcTgt, p2 ? 6.8f : 5.8f, dt);

                    _cp5SubT -= dt;
                    if (_cp5SubT <= 0f)
                    {
                        _cp5SubT = p2 ? 0.11f : 0.13f;
                        if (_cp5SubI < 5 && _cp5Segs[_cp5SubI] != null && _cp5Segs[_cp5SubI].alive)
                        {
                            var seg = _cp5Segs[_cp5SubI];
                            _cp5SegFlash[_cp5SubI] = 0.22f;
                            SampleCentipedeTrail5(DiyuBossB2Active54() ? Db2CentipedeDist54(_cp5SubI) : (_cp5SubI + 1) * CpSegSpacing, out var tan);
                            Vector2 perp = new Vector2(-tan.y, tan.x);
                            float dmg = CentipedeBulletDmg5(0.85f);
                            float spd = p2 ? 8.8f : 8.0f;
                            FireBloodDroplet5(seg.pos + perp * 0.35f, perp, spd, 0.23f, dmg, true);
                            FireBloodDroplet5(seg.pos - perp * 0.35f, -perp, spd, 0.23f, dmg, true);
                            HellordAudio.Play("enemy_hit", 0.90f + _cp5SubI * 0.06f);
                        }
                        _cp5SubI++;
                        if (_cp5SubI >= 5)
                        {
                            _cp5SubLeft--;
                            if (_cp5SubLeft > 0) { _cp5SubI = 0; _cp5SubT = 0.38f; }
                            else EndCentipedeMove5(p2);
                        }
                    }
                    break;

                case CpStSacs: // Plant 3 (P1) / 4 (P2) destructible blood_sac pods
                    StalkCentipede5(e, dt, p2 ? 5.2f : 4.4f);
                    _cp5SubT -= dt;
                    if (_cp5SubT <= 0f && _cp5SubLeft > 0)
                    {
                        _cp5SubT = 0.26f;
                        _cp5SubLeft--;
                        // Pick well-spaced sac spot inside arena, never on top of hero
                        Vector2 spot = center;
                        for (int tries = 0; tries < 20; tries++)
                        {
                            var cand = new Vector2(Random.Range(lo.x + 2.4f, hi.x - 2.4f), Random.Range(lo.y + 1.8f, hi.y - 1.8f));
                            BossClampCentipede5(ref cand);
                            if ((cand - _heroPos).sqrMagnitude < 3.0f * 3.0f) continue;
                            spot = cand; break;
                        }
                        PlantCentipedeSac5(spot);
                    }
                    if (_cp5SubLeft <= 0)
                    {
                        _cp5T -= dt;
                        if (_cp5T <= 0f) EndCentipedeMove5(p2);
                    }
                    break;

                case CpStClots: // Lob 3 (P1) / 5 (P2) splitting blood_clot_orb spheres
                    StalkCentipede5(e, dt, p2 ? 4.2f : 3.5f);
                    _cp5SubT -= dt;
                    if (_cp5SubT <= 0f && _cp5SubLeft > 0)
                    {
                        _cp5SubT = p2 ? 0.20f : 0.24f;
                        int total = p2 ? 5 : 3;
                        int k = total - _cp5SubLeft;
                        _cp5SubLeft--;
                        Vector2 toH = (_heroPos - e.pos);
                        Vector2 aim = toH.sqrMagnitude > 0.01f ? toH.normalized : Vector2.down;
                        float spread = total > 1 ? Mathf.Lerp(-44f, 44f, k / (float)(total - 1)) : 0f;
                        float rad = spread * Mathf.Deg2Rad;
                        float cs = Mathf.Cos(rad), sn = Mathf.Sin(rad);
                        Vector2 dir = new Vector2(aim.x * cs - aim.y * sn, aim.x * sn + aim.y * cs);
                        // HM-54 timing pass (VH Dec 24: boss skill look too slow and weak): faster clot, brief 0.12 s swell before the split, faster twin-wave split droplets
                        LaunchClotOrb5(DiyuBossB2Active54() ? DiyuBossB2CentipedeMouth54(false) : e.pos, dir, (p2 ? 6.8f : 6.2f) * T2239.cp5SpeedMul, Random.Range(3.8f, 5.0f), 0.12f, CentipedeBulletDmg5(0.9f), (p2 ? 9.0f : 8.2f) * T2239.cp5SpeedMul, true, true);
                        HellordAudio.Play("enemy_hit", 0.85f);
                    }
                    if (_cp5SubLeft <= 0)
                    {
                        _cp5T -= dt;
                        if (_cp5T <= 0f) EndCentipedeMove5(p2);
                    }
                    break;

                case CpStWall: // Bone-Spout Wall Barrage (wsMode = 6) while Centipede stalks calmly
                    StalkCentipede5(e, dt, p2 ? 3.8f : 3.2f);
                    _cp5T -= dt;
                    if (!ShootersBusy2239(false) || _cp5T <= 0f) EndCentipedeMove5(p2);
                    break;
            }

            // Head contact damage (when surfaced)
            if (!_cp5Submerged && (e.pos - _heroPos).sqrMagnitude < 1.35f * 1.35f)
                HurtHero(e.dmg, "BloodPoolCentipede", false, true);

            SyncCentipedeSegments5(dt);
        }

        void StartCentipedeMove5(Enemy e, int mv, Vector2 lo, Vector2 hi, Vector2 center, bool p2)
        {
            cp5Moves++;
            if (mv >= 0 && mv < 5) cp5MoveCounts[mv]++;
            cp5LastMove = Cp5MoveNames[Mathf.Clamp(mv, 0, 4)];
            sc2239Steps++;
            sc2239Last = cp5LastMove;

            switch (mv)
            {
                case 0: // S-Curve Mire Surge
                {
                    bool fromLeft = _heroPos.x >= center.x;
                    float yOff = Random.Range(-1.4f, 1.4f);
                    _cp5StartPos = new Vector2(fromLeft ? lo.x + 2.2f : hi.x - 2.2f, Mathf.Clamp(center.y + yOff, lo.y + 2.0f, hi.y - 2.0f));
                    _cp5EndPos = new Vector2(fromLeft ? hi.x - 2.2f : lo.x + 2.2f, Mathf.Clamp(center.y - yOff, lo.y + 2.0f, hi.y - 2.0f));
                    Vector2 fwd = (_cp5EndPos - _cp5StartPos).normalized;
                    _cp5Perp = new Vector2(-fwd.y, fwd.x);
                    _cp5SinAmp = 2.6f;
                    _cp5SubLeft = p2 ? 2 : 1;
                    _cp5St = CpStSurgeSub;
                    _cp5T = 0.65f;
                    SpawnBloodSplash5(e.pos, 0.25f, true);
                    break;
                }
                case 1: // Rippling Segment Zipper
                {
                    _cp5ArcCenter = Vector2.Lerp(center, _heroPos, 0.25f);
                    _cp5ArcR = Mathf.Min((hi.x - lo.x) * 0.28f, (hi.y - lo.y) * 0.34f);
                    Vector2 d = e.pos - _cp5ArcCenter;
                    _cp5ArcAngle = Mathf.Atan2(d.y, d.x);
                    _cp5ArcDir = Random.value < 0.5f ? 1f : -1f;
                    _cp5SubLeft = p2 ? 2 : 1;
                    _cp5SubI = 0;
                    _cp5SubT = 0.35f;
                    _cp5St = CpStZipper;
                    break;
                }
                case 2: // Pulsing Mire Sacs
                {
                    _cp5SubLeft = p2 ? 4 : 3;
                    _cp5SubT = 0.15f;
                    _cp5T = 0.55f;
                    _cp5St = CpStSacs;
                    break;
                }
                case 3: // Splitting Clot Barrage
                {
                    _cp5SubLeft = p2 ? 5 : 3;
                    _cp5SubT = 0.20f;
                    _cp5T = 0.55f;
                    _cp5St = CpStClots;
                    break;
                }
                case 4: // Bone-Spout Wall Barrage (wsMode = 6)
                {
                    var pat = new BossPat2239
                    {
                        name = "centipede_wall_barrage",
                        kind = 6,
                        wsMode = 6,
                        bullet = "ember_pearl",
                        colorHex = 0xa22633,
                        count = 1,
                        speed = p2 ? 8.2f : 7.4f,
                        spreadDeg = 0f,
                        volleys = p2 ? 7 : 5,
                        volleyGapS = p2 ? 0.27f : 0.31f,
                        radius = 0.24f,
                        dmgMul = 0.85f,
                        fireSfx = "enemy_hit",
                        fireSfxPitch = 0.78f
                    };
                    ShootersFire2239(pat, 0.75f, false);
                    sc2239WallSkills++;
                    _cp5St = CpStWall;
                    _cp5T = 4.6f;
                    break;
                }
            }
        }

        void EndCentipedeMove5(bool p2)
        {
            _cp5Submerged = false;
            _cp5St = CpStCool;
            _cp5T = (p2 ? Random.Range(0.75f, 1.05f) : Random.Range(1.05f, 1.35f)) * T2239.cp5CoolMul;
        }

        // ---------------- wsMode 6: Bone-Spout Dripping Curtain Lanes ----------------
        void CentipedeWallShot5(WS2239 w, BossPat2239 p)
        {
            // Steady straight dripping stream down fixed lanes (gentle lateral alternating drip offset so player reads & weaves)
            Vector2 perp = new Vector2(-w.dir.y, w.dir.x);
            float dripOff = ((w.shotI & 1) == 0 ? -0.22f : 0.22f);
            Vector2 origin = w.muzzle + perp * dripOff;
            var b = Fire49(origin, w.dir * p.speed, p.radius, BulletDmg2239(p), E32(p.colorHex), p.bullet);
            if (b != null)
            {
                b.boss2239 = true;
                b.wsShot2239 = true;
                b.vis2003 = 1f;
                StyleWsBullet2239(b);
                var b2fx = Db2FxOn54() ? Db2FxBloodDrop54() : null; // HM-54: stronger Centipede bone-spout droplets
                if (b2fx != null && b2fx.Length > 0 && b.sr != null)
                {
                    b.wsFr2239 = b2fx; b.wsAge2239 = 0f; b.sr.sprite = b2fx[0];
                    b.lanceRot2294 = true; AimLance2294(b); Db2FxShade54(b.sr, 5, 0.06f);
                }
                b.wg2239 = (w.edgeU + 0.3f) / Mathf.Max(0.5f, p.speed);
                b.life = Mathf.Max(b.life, T2239.bp2239LifeS);
                ws2239Shots++;
                bp2239Fired++;
            }
            w.shotI++;
        }
    }
}
