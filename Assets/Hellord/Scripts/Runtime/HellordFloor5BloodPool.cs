using System.Collections.Generic;
using UnityEngine;

// Floor 5: Pool of Blood Hell (血池地狱)
// - Art loader for MoneyMaker's 27-PNG Endesga 32 pack in Resources/HellordArt/Floor5BloodPool/ (native 1x, 16 PPU, Point filter).
// - Fight-room gimmick: quiet wine-plum Mire Patches (light ~27% Mire Drag, bypassed by dodge-roll & slow-immunity passives)
//   + periodic bubbling Blood Geysers (blood_geyser_tell -> blood_splash_burst -> slow 4-drop +/x splash of ws_bullet_blood).
// - Two new distinct demons introduced gradually alongside core demons:
//     1. Mire Burrower (enemy_mire_leech.png): crawls, submerges into a quiet mire ripple, flanks underwater, emerges with splash & 3-droplet arc.
//     2. Lantern Siphon (enemy_lantern_siphon.png): hovers at mid-range, lobs a slow pulsing blood_clot_orb that halts & splits perpendicularly left/right.
namespace Hellord
{
    public static class BloodPoolArt5
    {
        public const string Dir = "HellordArt/Floor5BloodPool/";
        static readonly Dictionary<string, Sprite[]> _c = new Dictionary<string, Sprite[]>();

        static Sprite[] Slice(string key, int frames, Vector2 pivot)
        {
            if (_c.TryGetValue(key, out var cached)) return cached;
            var tex = Resources.Load<Texture2D>(Dir + key);
            Sprite[] arr = null;
            if (tex != null && tex.width >= frames)
            {
                tex.filterMode = FilterMode.Point;
                tex.wrapMode = TextureWrapMode.Clamp;
                int fw = tex.width / frames;
                arr = new Sprite[frames];
                for (int i = 0; i < frames; i++)
                {
                    arr[i] = Sprite.Create(tex, new Rect(i * fw, 0, fw, tex.height), pivot, HArt.PPU, 0, SpriteMeshType.FullRect);
                    arr[i].name = key + "_" + i;
                }
            }
            _c[key] = arr;
            return arr;
        }

        static Sprite Single(string key, Vector2 pivot)
        {
            var a = Slice(key, 1, pivot);
            return a != null && a.Length > 0 ? a[0] : null;
        }

        public static Sprite[] MireLeech() => Slice("enemy_mire_leech", 24, new Vector2(14f / 28f, (28f - 26f) / 28f)); // HM-46 Berserk Batch 4: 24-frame strip (walk S/E/N/W 0-15, gore death 16-23), feet pivot (14, 26)
        public static Sprite[] LanternSiphon() => Slice("enemy_lantern_siphon", 24, new Vector2(16f / 32f, (36f - 34f) / 36f)); // HM-46 Berserk Batch 4: 24-frame strip, feet pivot (16, 34)
        public static Sprite[] CentipedeHead() => Slice("boss_centipede_head", 4, new Vector2(0.45f, 0.5f));
        public static Sprite[] CentipedeSeg() => Slice("boss_centipede_seg", 4, new Vector2(0.5f, 0.5f));
        public static Sprite[] CentipedeTail() => Slice("boss_centipede_tail", 4, new Vector2(0.58f, 0.5f));
        public static Sprite[] CentipedeRipple() => Slice("boss_centipede_ripple", 4, new Vector2(0.5f, 0.5f));
        public static Sprite MirePatch() => Single("blood_mire_patch", new Vector2(0.5f, 0.5f));
        public static Sprite[] GeyserTell() => Slice("blood_geyser_tell", 4, new Vector2(0.5f, 0.5f));
        public static Sprite[] BloodSac() => Slice("blood_sac", 4, new Vector2(0.5f, 0.18f));
        public static Sprite[] BloodBullet() => Slice("ws_bullet_blood", 4, new Vector2(0.5f, 0.5f));
        public static Sprite[] ClotOrb() => Slice("blood_clot_orb", 4, new Vector2(0.5f, 0.5f));
        public static Sprite[] SplashBurst() => Slice("blood_splash_burst", 5, new Vector2(0.5f, 0.5f));
    }

    public partial class HellordGame
    {
        public bool BloodPool5 => floorMode && ThemeSlot53 == 4;

        // ---------------- Floor 5 Telemetry ----------------
        public int bp5MiresSpawned, bp5GeyserPops, bp5BurrowersSpawned, bp5BurrowerSpits, bp5SiphonsSpawned, bp5SiphonCasts, bp5ClotSplits;
        public float bp5MireDragS;
        int _bp5SpawnToggle;

        // ---------------- Mire Patches ----------------
        class MirePatch5 { public SpriteRenderer sr; public Vector2 pos; public float rx, ry; }
        readonly List<MirePatch5> _bp5Mires = new List<MirePatch5>();

        // ---------------- Blood Geysers ----------------
        class BloodGeyser5 { public SpriteRenderer sr; public Vector2 pos; public float age, dur; public bool diag; }
        readonly List<BloodGeyser5> _bp5Geysers = new List<BloodGeyser5>();
        float _bp5GeyserCd;
        int _bp5GeyserSeq;

        // ---------------- Splitting Clot Orbs (shared by Lantern Siphon & Centipede) ----------------
        class ClotOrb5
        {
            public SpriteRenderer sr;
            public Vector2 pos, dir;
            public float speed, travelled, maxDist, pauseT, pauseDur, age, dmg, splitSpeed;
            public bool paused, twinWave, fromBoss;
            public Sprite[] fr; // HM-54: Boss Batch 2 stronger clot strip for boss clots (null = default)
        }
        readonly List<ClotOrb5> _bp5Clots = new List<ClotOrb5>();

        // ---------------- One-shot Blood Splash Bursts ----------------
        class BloodSplash5 { public SpriteRenderer sr; public float age, dur; public Sprite[] fr; }
        readonly List<BloodSplash5> _bp5Splashes = new List<BloodSplash5>();

        // ---------------- Shared Blood Droplet & Splash Helpers ----------------
        EB49 FireBloodDroplet5(Vector2 at, Vector2 dir, float speed, float radius, float dmg, bool isBoss, float lifeOverride = 0f)
        {
            var b = Fire49(at, dir.normalized * speed, radius, dmg, E32(0xa22633), "ember_pearl");
            if (b != null)
            {
                if (isBoss) { b.boss2239 = true; bp2239Fired++; }
                b.life = lifeOverride > 0f ? lifeOverride : Mathf.Max(b.life, isBoss ? T2239.bp2239LifeS : 4.2f);
                var strip = BloodPoolArt5.BloodBullet();
                var b2fx = isBoss && Db2FxOn54() ? Db2FxBloodDrop54() : null; // HM-54: stronger boss blood droplet (drawn facing +X)
                if (b2fx != null && b2fx.Length > 0) strip = b2fx;
                if (strip != null && strip.Length > 0 && b.sr != null)
                {
                    b.own1998 = true;
                    b.wsFr2239 = strip;
                    b.wsAge2239 = 0f;
                    b.sr.sprite = strip[0];
                    b.sr.color = Color.white;
                    if (b.core != null) b.core.enabled = false;
                    b.sr.transform.localScale = Vector3.one;
                    b.sr.transform.localRotation = Quaternion.identity;
                    if (strip == b2fx) { b.lanceRot2294 = true; AimLance2294(b); Db2FxShade54(b.sr, 5, 0.06f); }
                }
            }
            return b;
        }

        internal void SpawnBloodSplash5(Vector2 worldPos, float yOffset = 0.25f, bool bossFx = false)
        {
            var fr = BloodPoolArt5.SplashBurst();
            var b2fx = bossFx && Db2FxOn54() ? Db2FxBloodSplash54() : null; // HM-54: stronger Centipede splash burst
            if (b2fx != null && b2fx.Length > 0) fr = b2fx;
            if (fr == null || fr.Length == 0) return;
            var sr = NewSR("bp5_splash", transform, fr[0], T2239 != null ? T2239.bulletSort49 + 3 : 2003);
            sr.transform.position = new Vector3(worldPos.x, worldPos.y + yOffset, 0f);
            sr.transform.localScale = Vector3.one;
            sr.color = Color.white;
            if (fr == b2fx) Db2FxShade54(sr, 5, 0.06f);
            _bp5Splashes.Add(new BloodSplash5 { sr = sr, age = 0f, dur = fr.Length / (fr == b2fx ? 18f : 14f), fr = fr });
        }

        internal void LaunchClotOrb5(Vector2 start, Vector2 dir, float speed, float maxDist, float pauseDur, float dmg, float splitSpeed, bool twinWave, bool fromBoss)
        {
            var fr = BloodPoolArt5.ClotOrb();
            var b2fx = fromBoss && Db2FxOn54() ? Db2FxClot54() : null; // HM-54: stronger Centipede clot orb
            if (b2fx != null && b2fx.Length > 0) fr = b2fx;
            if (fr == null || fr.Length == 0) return;
            var sr = NewSR("bp5_clot", transform, fr[0], T2239 != null ? T2239.bulletSort49 + 2 : 2002);
            if (fr == b2fx) Db2FxShade54(sr, 5, 0.06f, 0.6f, 14f);
            sr.transform.position = new Vector3(start.x, start.y, 0f);
            sr.transform.localScale = Vector3.one;
            sr.color = Color.white;
            _bp5Clots.Add(new ClotOrb5
            {
                sr = sr,
                pos = start,
                dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right,
                speed = speed,
                travelled = 0f,
                maxDist = maxDist,
                pauseT = 0f,
                pauseDur = pauseDur,
                age = 0f,
                dmg = dmg,
                splitSpeed = splitSpeed,
                paused = false,
                twinWave = twinWave,
                fromBoss = fromBoss,
                fr = fr
            });
        }

        // ---------------- Room Lifecycle ----------------
        void ClearBloodPoolRoom5()
        {
            for (int i = 0; i < _bp5Mires.Count; i++) if (_bp5Mires[i].sr != null) Destroy(_bp5Mires[i].sr.gameObject);
            _bp5Mires.Clear();
            ClearBloodPoolGeysers5();
            for (int i = 0; i < _bp5Clots.Count; i++) if (_bp5Clots[i].sr != null) Destroy(_bp5Clots[i].sr.gameObject);
            _bp5Clots.Clear();
            for (int i = 0; i < _bp5Splashes.Count; i++) if (_bp5Splashes[i].sr != null) Destroy(_bp5Splashes[i].sr.gameObject);
            _bp5Splashes.Clear();
        }

        void ClearBloodPoolGeysers5()
        {
            for (int i = 0; i < _bp5Geysers.Count; i++) if (_bp5Geysers[i].sr != null) Destroy(_bp5Geysers[i].sr.gameObject);
            _bp5Geysers.Clear();
        }

        static bool IsFightRoomType5(RoomType t) => t == RoomType.Survive || t == RoomType.Hunt || t == RoomType.Nests || t == RoomType.Elite || t == RoomType.Curse;

        void OnBloodPoolRoomEnter5(FloorRoom r)
        {
            ClearBloodPoolRoom5();
            if (!BloodPool5 || r == null || !IsFightRoomType5(r.type)) return;

            _bp5GeyserCd = 2.4f;
            var sp = BloodPoolArt5.MirePatch();
            if (sp == null) return;

            RoomBox44(out var lo, out var hi);
            float padX = 2.8f, padY = 2.0f;
            Vector2 mid = (lo + hi) * 0.5f;
            int want = 4;
            for (int k = 0; k < want; k++)
            {
                Vector2 best = mid;
                bool placed = false;
                for (int tries = 0; tries < 28; tries++)
                {
                    float px = Random.Range(lo.x + padX, hi.x - padX);
                    float py = Random.Range(lo.y + padY, hi.y - padY);
                    var cand = new Vector2(px, py);
                    KitClamp2155(ref cand, 24);
                    // Avoid hero spawn and door thresholds
                    if ((cand - _heroPos).sqrMagnitude < 2.6f * 2.6f) continue;
                    bool nearDoor = false;
                    foreach (var d in _doors)
                    {
                        if (d.sr == null) continue;
                        Vector2 dp = d.sr.transform.position;
                        if ((cand - dp).sqrMagnitude < 3.0f * 3.0f) { nearDoor = true; break; }
                    }
                    if (nearDoor) continue;
                    bool overlap = false;
                    for (int j = 0; j < _bp5Mires.Count; j++)
                        if ((cand - _bp5Mires[j].pos).sqrMagnitude < 3.4f * 3.4f) { overlap = true; break; }
                    if (overlap) continue;
                    best = cand; placed = true; break;
                }
                if (!placed) continue;
                var sr = NewSR("bp5_mire_" + k, transform, sp, HellordRoom.BaseOrder + 30);
                sr.transform.position = new Vector3(best.x, best.y, 0f);
                sr.transform.localScale = Vector3.one;
                sr.color = Color.white;
                _bp5Mires.Add(new MirePatch5 { sr = sr, pos = best, rx = 1.85f, ry = 1.10f });
                bp5MiresSpawned++;
            }
        }

        /// <summary>Mire Drag (~27% slow) when standing inside a Floor 5 mire patch. Bypassed by dodge-roll and slow-immunity passives (ZhNoSlow1618).</summary>
        float MireSlowMul5()
        {
            if (!BloodPool5 || _bp5Mires.Count == 0) return 1f;
            for (int i = 0; i < _bp5Mires.Count; i++)
            {
                var m = _bp5Mires[i];
                float dx = (_heroPos.x - m.pos.x) / m.rx;
                float dy = (_heroPos.y - m.pos.y) / m.ry;
                if (dx * dx + dy * dy <= 1f) return 0.73f;
            }
            return 1f;
        }

        void UpdateBloodPoolRoom5(float dt, FloorRoom r)
        {
            // Track Mire Drag time
            if (BloodPool5 && _bp5Mires.Count > 0 && !ZhNoSlow1618 && RollWalkMul1972 > 0.5f && MireSlowMul5() < 0.99f)
                bp5MireDragS += dt;

            // Update splash bursts
            var spFrDefault = BloodPoolArt5.SplashBurst();
            for (int i = _bp5Splashes.Count - 1; i >= 0; i--)
            {
                var s = _bp5Splashes[i];
                var spFr = s.fr ?? spFrDefault;
                s.age += dt;
                if (s.sr == null || s.age >= s.dur || spFr == null || spFr.Length == 0)
                {
                    if (s.sr != null) Destroy(s.sr.gameObject);
                    _bp5Splashes.RemoveAt(i);
                    continue;
                }
                int idx = Mathf.Clamp(Mathf.FloorToInt(s.age / s.dur * spFr.Length), 0, spFr.Length - 1);
                s.sr.sprite = spFr[idx];
            }

            // Update splitting Clot Orbs (both Lantern Siphon & Centipede)
            var cFrDefault = BloodPoolArt5.ClotOrb();
            RoomBox44(out var rlo, out var rhi);
            for (int i = _bp5Clots.Count - 1; i >= 0; i--)
            {
                var c = _bp5Clots[i];
                var cFr = c.fr ?? cFrDefault;
                c.age += dt;
                if (c.sr == null) { _bp5Clots.RemoveAt(i); continue; }
                if (cFr != null && cFr.Length > 0)
                    c.sr.sprite = cFr[Mathf.FloorToInt(c.age * 10f) % cFr.Length];

                if (!c.paused)
                {
                    float step = c.speed * dt;
                    c.pos += c.dir * step;
                    c.travelled += step;
                    c.sr.transform.position = new Vector3(c.pos.x, c.pos.y, 0f);
                    // Direct hit check on hero
                    if ((c.pos - _heroPos).sqrMagnitude < 0.72f * 0.72f)
                    {
                        HurtHero(c.dmg, "blood_clot", false, false);
                        SpawnBloodSplash5(c.pos, 0.1f, c.fromBoss);
                        Destroy(c.sr.gameObject);
                        _bp5Clots.RemoveAt(i);
                        continue;
                    }
                    bool hitWall = c.pos.x <= rlo.x + 0.35f || c.pos.x >= rhi.x - 0.35f || c.pos.y <= rlo.y + 0.35f || c.pos.y >= rhi.y - 0.35f;
                    if (c.travelled >= c.maxDist || hitWall)
                    {
                        c.pos.x = Mathf.Clamp(c.pos.x, rlo.x + 0.45f, rhi.x - 0.45f);
                        c.pos.y = Mathf.Clamp(c.pos.y, rlo.y + 0.45f, rhi.y - 0.45f);
                        c.sr.transform.position = new Vector3(c.pos.x, c.pos.y, 0f);
                        c.paused = true;
                        c.pauseT = 0f;
                    }
                }
                else
                {
                    c.pauseT += dt;
                    float pulse = 1f + 0.18f * Mathf.Sin(c.pauseT * 28f);
                    c.sr.transform.localScale = new Vector3(pulse, pulse, 1f);
                    if (c.pauseT >= c.pauseDur)
                    {
                        SpawnBloodSplash5(c.pos, 0.1f, c.fromBoss);
                        Vector2 perp = new Vector2(-c.dir.y, c.dir.x);
                        if (c.twinWave)
                        {
                            // Centipede: twin-wave perpendicular corridors (2 left + 2 right)
                            FireBloodDroplet5(c.pos + perp * 0.22f, perp, c.splitSpeed, 0.24f, c.dmg * 0.85f, c.fromBoss);
                            FireBloodDroplet5(c.pos + perp * 0.22f, perp, c.splitSpeed * 0.72f, 0.24f, c.dmg * 0.85f, c.fromBoss);
                            FireBloodDroplet5(c.pos - perp * 0.22f, -perp, c.splitSpeed, 0.24f, c.dmg * 0.85f, c.fromBoss);
                            FireBloodDroplet5(c.pos - perp * 0.22f, -perp, c.splitSpeed * 0.72f, 0.24f, c.dmg * 0.85f, c.fromBoss);
                        }
                        else
                        {
                            // Lantern Siphon: clean perpendicular left & right split
                            FireBloodDroplet5(c.pos, perp, c.splitSpeed, 0.23f, c.dmg * 0.85f, false);
                            FireBloodDroplet5(c.pos, -perp, c.splitSpeed, 0.23f, c.dmg * 0.85f, false);
                        }
                        bp5ClotSplits++;
                        if (c.fromBoss) cp5ClotSplits++;
                        HellordAudio.Play("enemy_hit", 0.78f);
                        Destroy(c.sr.gameObject);
                        _bp5Clots.RemoveAt(i);
                    }
                }
            }

            // Update active Blood Geysers in fight rooms
            var gFr = BloodPoolArt5.GeyserTell();
            for (int i = _bp5Geysers.Count - 1; i >= 0; i--)
            {
                var g = _bp5Geysers[i];
                g.age += dt;
                if (g.sr == null) { _bp5Geysers.RemoveAt(i); continue; }
                if (gFr != null && gFr.Length > 0)
                    g.sr.sprite = gFr[Mathf.FloorToInt(g.age * 8f) % gFr.Length];
                if (g.age >= g.dur)
                {
                    SpawnBloodSplash5(g.pos, 0.2f);
                    float baseDeg = g.diag ? 45f : 0f;
                    float dmg = 9f * (1f + HellordTuning.I.floorEnemyDmgGrowth * FloorIdx);
                    for (int k = 0; k < 4; k++)
                    {
                        float rad = (baseDeg + k * 90f) * Mathf.Deg2Rad;
                        FireBloodDroplet5(g.pos, new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)), 3.75f, 0.24f, dmg, false, 3.6f);
                    }
                    bp5GeyserPops++;
                    HellordAudio.Play("enemy_hit", 0.72f);
                    Destroy(g.sr.gameObject);
                    _bp5Geysers.RemoveAt(i);
                }
            }

            // Spawn periodic Blood Geysers during active Pool of Blood fight rooms
            if (BloodPool5 && r != null && r.active && r.type != RoomType.Boss && IsFightRoomType5(r.type))
            {
                _bp5GeyserCd -= dt;
                if (_bp5GeyserCd <= 0f)
                {
                    _bp5GeyserCd = Random.Range(4.5f, 6.0f);
                    int cnt = Random.value < 0.45f ? 2 : 1;
                    for (int n = 0; n < cnt; n++) SpawnBloodGeyser5(rlo, rhi);
                }
            }
        }

        void SpawnBloodGeyser5(Vector2 lo, Vector2 hi)
        {
            var gFr = BloodPoolArt5.GeyserTell();
            if (gFr == null || gFr.Length == 0) return;
            Vector2 pos = _heroPos + Vector2.right * 3.5f;
            for (int tries = 0; tries < 18; tries++)
            {
                float ang = Random.Range(0f, Mathf.PI * 2f);
                float dist = Random.Range(2.8f, 5.4f);
                var cand = _heroPos + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * dist;
                cand.x = Mathf.Clamp(cand.x, lo.x + 1.5f, hi.x - 1.5f);
                cand.y = Mathf.Clamp(cand.y, lo.y + 1.3f, hi.y - 1.3f);
                KitClamp2155(ref cand, 16);
                if ((cand - _heroPos).sqrMagnitude < 2.2f * 2.2f) continue;
                pos = cand; break;
            }
            var sr = NewSR("bp5_geyser", transform, gFr[0], HellordRoom.BaseOrder + 45);
            sr.transform.position = new Vector3(pos.x, pos.y, 0f);
            sr.transform.localScale = Vector3.one;
            sr.color = Color.white;
            _bp5Geysers.Add(new BloodGeyser5 { sr = sr, pos = pos, age = 0f, dur = 1.1f, diag = (_bp5GeyserSeq++ & 1) == 1 });
        }

        // ---------------- Floor 5 Demons: Mire Burrower & Lantern Siphon ----------------
        void MaybeConvertToBloodPoolDemon5(Enemy e)
        {
            if (!BloodPool5 || e == null || e.boss || e.nest || e.elite) return;
            if (Cur == null || Cur.type == RoomType.Boss || !IsFightRoomType5(Cur.type)) return;
            if (e.type == EType.Splitter || e.type == EType.SplitChild) return;
            // Gradual mix (~45% Floor 5 demons alongside core demons, alternating Burrower / Siphon)
            if (Random.value > 0.48f) return;

            var TT = HellordTuning.I;
            int fl = FloorIdx;
            float hpMul = (1f + TT.enemyHpPerMinute * (runTime / 60f)) * (1f + (TT.combatV49 ? TT.floorEnemyHpGrowth49i : TT.floorEnemyHpGrowth) * fl);
            bool makeSiphon = (_bp5SpawnToggle++ & 1) == 1;
            if (!makeSiphon)
            {
                var fr = BloodPoolArt5.MireLeech();
                if (fr == null || fr.Length < 8) return;
                e.bp5 = 1; e.bp5St = 0; e.bp5T = Random.Range(0.40f, 0.80f); e.bp5P = e.pos;
                e.frames = fr;
                e.maxHp = e.hp = 54f * hpMul;
                e.speed = 2.15f * TT.enemySpeedMul * (1f + TT.floorSpeedGrowth * fl);
                e.radius = 0.55f; e.hitY = 0.72f;
                e.dmg = 9f * TT.contactDamageMul * (1f + (TT.soften679 ? TT.enemyDmgGrowth679 : TT.floorEnemyDmgGrowth) * fl);
                e.xp = 3;
                e.sr.sprite = fr[0];
                e.sr.color = Color.white;
                bp5BurrowersSpawned++;
            }
            else
            {
                var fr = BloodPoolArt5.LanternSiphon();
                if (fr == null || fr.Length < 8) return;
                e.bp5 = 2; e.bp5St = 0; e.bp5T = Random.Range(1.0f, 1.5f); e.bp5P = e.pos;
                e.frames = fr;
                e.maxHp = e.hp = 56f * hpMul;
                e.speed = 1.75f * TT.enemySpeedMul * (1f + TT.floorSpeedGrowth * fl);
                e.radius = 0.55f; e.hitY = 0.95f;
                e.dmg = 8f * TT.contactDamageMul * (1f + (TT.soften679 ? TT.enemyDmgGrowth679 : TT.floorEnemyDmgGrowth) * fl);
                e.xp = 3;
                e.sr.sprite = fr[0];
                e.sr.color = Color.white;
                bp5SiphonsSpawned++;
            }
        }

        void UpdateBloodPoolDemon5(Enemy e, float dt)
        {
            Vector2 to = _heroPos - e.pos;
            float dist = to.magnitude;
            D2Aggro1447(e, dist, dt);
            e.hitT -= dt;

            float sp = e.freezeT > 0 || e.stun53 > 0 || e.stag1434 > 0 ? 0f : e.speed * (e.chillT > 0 ? EnemyChillMul1825 : 1f) * (e.slowT > 0 ? 1f - e.slowAmt : 1f);
            Vector2 vel = Vector2.zero;
            bool submerged = false;
            Vector2 bz4Move = Vector2.zero; bool bz4Walk = false; Vector2 bz4P0 = e.pos; // HM-46 Berserk Batch 4

            if (e.bp5 == 1) // Mire Burrower
            {
                var fr = BloodPoolArt5.MireLeech();
                var rip = BloodPoolArt5.GeyserTell();
                if (e.bp5St == 0) // Crawl toward hero
                {
                    if (dist > 0.1f) vel = to / dist * sp;
                    e.animT += dt * 8f;
                    e.bp5T -= dt;
                    if (fr != null && !Bz4Strip46(fr)) { e.sr.sprite = fr[vel.sqrMagnitude > 0.01f && e.freezeT <= 0 ? Mathf.FloorToInt(e.animT) % 4 : 0]; e.sr.flipX = to.x < 0f; } // HM-51: stand = frame 0
                    else bz4Move = vel; // HM-46 Berserk Batch 4: directional walk applied after movement
                    if (e.bp5T <= 0f && sp > 0.01f)
                    {
                        // HM-48: brisker burrow/flank cadence
                        e.bp5St = 1; e.bp5T = 0.95f;
                        SpawnBloodSplash5(e.pos, 0.15f);
                        float ang = Mathf.Atan2(-to.y, -to.x) + (Random.value < 0.5f ? 1.15f : -1.15f) + Random.Range(-0.35f, 0.35f);
                        float flDist = Random.Range(3.5f, 4.5f);
                        Vector2 tgt = _heroPos + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * flDist;
                        ClampToRoom(ref tgt, 14);
                        e.bp5P = tgt;
                    }
                }
                else if (e.bp5St == 1) // Submerged ripple glide
                {
                    submerged = true;
                    Vector2 dTgt = e.bp5P - e.pos;
                    float dd = dTgt.magnitude;
                    if (dd > 0.25f) vel = dTgt / dd * 5.4f;
                    e.animT += dt * 8f;
                    e.bp5T -= dt;
                    if (rip != null && rip.Length > 0) e.sr.sprite = rip[Mathf.FloorToInt(e.animT) % rip.Length];
                    e.sr.flipX = false;
                    if (e.bp5T <= 0f || dd < 0.45f)
                    {
                        e.bp5St = 2; e.bp5T = 0.85f; e.animT = 0f;
                        e.v44St = 0; // reuse flag: 0 = hasn't spit yet
                        SpawnBloodSplash5(e.pos, 0.25f);
                    }
                }
                else // Emerge & rear-up spit (frames 4..7)
                {
                    e.animT += dt * 10f;
                    e.bp5T -= dt;
                    int fIdx = 4 + Mathf.Clamp(Mathf.FloorToInt(e.animT), 0, 3);
                    if (Bz4Strip46(fr)) Bz4Face46(e, fr, to, e.animT * 0.6f, vel); // HM-46 Berserk Batch 4: no attack frames on the strip, face the hero on its walk cycle; HM-51 vel = 0 here so it holds frame 0
                    else { if (fr != null && fIdx < fr.Length) e.sr.sprite = fr[fIdx]; e.sr.flipX = to.x < 0f; }
                    if (e.v44St == 0 && e.bp5T <= 0.42f)
                    {
                        e.v44St = 1;
                        Vector2 aim = dist > 0.05f ? to / dist : Vector2.right;
                        for (int k = -1; k <= 1; k++)
                        {
                            float rad = k * 22f * Mathf.Deg2Rad;
                            float cs = Mathf.Cos(rad), sn = Mathf.Sin(rad);
                            Vector2 d = new Vector2(aim.x * cs - aim.y * sn, aim.x * sn + aim.y * cs);
                            FireBloodDroplet5(e.pos + Vector2.up * 0.45f, d, 4.2f, 0.22f, e.dmg, false, 3.6f);
                        }
                        SpawnBloodSplash5(e.pos + aim * 0.35f, 0.25f);
                        bp5BurrowerSpits++;
                        HellordAudio.Play("enemy_hit", 1.15f);
                    }
                    if (e.bp5T <= 0f) { e.bp5St = 0; e.bp5T = Random.Range(1.15f, 1.65f); }
                }
            }
            else if (e.bp5 == 2) // Lantern Siphon
            {
                var fr = BloodPoolArt5.LanternSiphon();
                if (e.bp5St == 0) // Hover at mid-range (~5-7 u)
                {
                    if (dist > 6.8f) vel = to / Mathf.Max(0.01f, dist) * sp;
                    else if (dist < 4.2f) vel = -to / Mathf.Max(0.01f, dist) * (sp * 0.75f);
                    else
                    {
                        Vector2 strafe = new Vector2(-to.y, to.x) / Mathf.Max(0.01f, dist);
                        vel = strafe * (sp * 0.55f * ((e.id & 1) == 0 ? 1f : -1f));
                    }
                    e.animT += dt * 6f;
                    e.bp5T -= dt;
                    if (fr != null && !Bz4Strip46(fr)) { e.sr.sprite = fr[vel.sqrMagnitude > 0.01f && e.freezeT <= 0 ? Mathf.FloorToInt(e.animT) % 4 : 0]; e.sr.flipX = to.x < 0f; } // HM-51: stand = frame 0
                    else bz4Move = vel; // HM-46 Berserk Batch 4
                    if (e.bp5T <= 0f && sp > 0.01f && dist < 12f)
                    {
                        e.bp5St = 1; e.bp5T = 0.80f; e.animT = 0f; e.v44St = 0;
                    }
                }
                else // Cast splitting blood clot orb (frames 4..7)
                {
                    e.animT += dt * 10f;
                    e.bp5T -= dt;
                    int fIdx = 4 + Mathf.Clamp(Mathf.FloorToInt(e.animT), 0, 3);
                    if (Bz4Strip46(fr)) Bz4Face46(e, fr, to, e.animT * 0.6f, vel); // HM-46 Berserk Batch 4; HM-51 standing cast holds frame 0
                    else { if (fr != null && fIdx < fr.Length) e.sr.sprite = fr[fIdx]; e.sr.flipX = to.x < 0f; }
                    if (e.v44St == 0 && e.bp5T <= 0.34f)
                    {
                        e.v44St = 1;
                        Vector2 aim = dist > 0.05f ? to / dist : Vector2.right;
                        // HM-48: 3-orb crimson spread (-16, 0, +16 deg)
                        LaunchClotOrb5(e.pos + Vector2.up * 0.65f, aim, 3.65f, 3.5f, 0.24f, e.dmg, 3.9f, false, false);
                        FireBloodDroplet5(e.pos + Vector2.up * 0.65f, Rot49(aim, -16f), 4.15f, 0.20f, e.dmg * 0.85f, false, 3.6f);
                        FireBloodDroplet5(e.pos + Vector2.up * 0.65f, Rot49(aim, 16f), 4.15f, 0.20f, e.dmg * 0.85f, false, 3.6f);
                        SpawnBloodSplash5(e.pos + aim * 0.35f, 0.45f);
                        bp5SiphonCasts++;
                        HellordAudio.Play("enemy_hit", 0.95f);
                    }
                    if (e.bp5T <= 0f) { e.bp5St = 0; e.bp5T = Random.Range(1.55f, 2.10f); }
                }
            }

            // Apply movement + push + room clamp
            bz4Walk = bz4Move != Vector2.zero || (e.bp5 == 1 && e.bp5St == 0) || (e.bp5 == 2 && e.bp5St == 0);
            e.pos += (vel + (submerged ? Vector2.zero : e.push)) * dt;
            e.push = Vector2.Lerp(e.push, Vector2.zero, 1f - Mathf.Exp(-8f * dt));
            if (e.kbDist1434 > 0f && !submerged) D2Knock1434(e, dt);
            ClampToRoom(ref e.pos, 8);
            if (_bossArenaOn1006) ClampToArena(ref e.pos);

            // Contact damage (not while Burrower is submerged)
            if (!submerged && e.stun53 <= 0 && e.stag1434 <= 0 && dist < e.radius + 0.4f * HeroHitK47)
            {
                _hurtBy53 = e;
                HurtHero(e.dmg, e.bp5 == 1 ? "MireBurrower" : "LanternSiphon", false, true);
            }

            // Color / hit flash / status
            Color col = e.hitT > 0f ? new Color(1f, 0.85f, 0.85f, 1f) : e.freezeT > 0 ? new Color(0.7f, 0.9f, 1f, 1f) : Color.white;
            SetCol(e.sr, col);
            UpdateStatusFx(e);
            UpdateStatusHandles(e);
            if (bz4Walk && !submerged) Bz4Walk46(e, e.bp5 == 1 ? BloodPoolArt5.MireLeech() : BloodPoolArt5.LanternSiphon(), e.pos - bz4P0, to, e.animT); // HM-46 Berserk Batch 4 directional walk
            e.tr.position = new Vector3(Snap(e.pos.x), Snap(e.pos.y), 0f);
            e.tr.rotation = Quaternion.identity;
            e.sr.sortingOrder = submerged ? HellordRoom.BaseOrder + 40 : YSort(e.pos.y);
        }

        bool DeathBloodPoolDemon5(Enemy e, float dt)
        {
            if (e.bp5 != 1 && e.bp5 != 2) return false;
            if (e.deathT <= 0.001f) SpawnBloodSplash5(e.pos, 0.35f);
            if (Bz4Death46(e, dt)) return true; // HM-46 Berserk Batch 4: 8-frame gore death 16-23
            e.deathT += dt;
            float a = Mathf.Clamp01(1f - e.deathT / 0.25f);
            e.sr.color = new Color(1f, 1f, 1f, a);
            if (e.deathT >= 0.25f)
            {
                e.dying = false;
                e.bp5 = 0;
                e.sr.enabled = false;
                e.sr.gameObject.SetActive(false);
            }
            return true;
        }
    }
}
