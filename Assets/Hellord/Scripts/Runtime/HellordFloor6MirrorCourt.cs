using System.Collections.Generic;
using UnityEngine;

// Floor 6: Mirror of Retribution Hell (孽镜地狱 — Karma Mirror Court)
// - Art loader for MoneyMaker's 26-PNG Endesga 32 pack in Resources/HellordArt/Floor6MirrorCourt/ (native 1x, 16 PPU, Point filter).
// - Fight-room gimmick: 3 Standing Karma Mirror Totems (mirror_totem.png + quiet mirror_sigil_ground.png) placed symmetrically.
//   Enemy Karma Shards (ws_bullet_mirror.png) passing near a totem trigger a bright shimmer + shatter spark and reflect/split
//   toward the hero's flank at a crisp angled bounce (max 1 totem bounce per shot so it never infinite-loops).
// - Two new distinct demons introduced gradually alongside core demons:
//     1. Mirror Wraith (enemy_mirror_wraith.png, 8x28x32): glides, flashes hand-mirror to fire a bouncing Karma Shard, then blinks ~2.2 u laterally.
//     2. Bronze Censor (enemy_bronze_censor.png, 8x32x36): hovers, raises bronze Karma Mirror tablet, projects a slow mirror_prism_orb that travels ~3.6 u and refracts into 2 perpendicular Karma Shards.
namespace Hellord
{
    public static class MirrorCourtArt6
    {
        public const string Dir = "HellordArt/Floor6MirrorCourt/";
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

        public static Sprite[] MirrorWraith() => Slice("enemy_mirror_wraith", 24, new Vector2(18f / 36f, (38f - 36f) / 38f)); // HM-46 Berserk Batch 4: 24-frame strip (walk S/E/N/W 0-15, gore death 16-23), feet pivot (18, 36)
        public static Sprite[] BronzeCensor() => Slice("enemy_bronze_censor", 24, new Vector2(20f / 40f, (42f - 40f) / 42f)); // HM-46 Berserk Batch 4: 24-frame strip, feet pivot (20, 40)
        public static Sprite[] Judge() => Slice("boss_mirror_judge", 8, new Vector2(0.47f, 0.45f));
        public static Sprite[] Clone() => Slice("boss_mirror_clone", 4, new Vector2(0.47f, 0.45f));
        public static Sprite[] Totem() => Slice("mirror_totem", 4, new Vector2(0.5f, 0.14f));
        public static Sprite[] Prism() => Slice("mirror_prism", 4, new Vector2(0.5f, 0.5f));
        public static Sprite[] Pane() => Slice("mirror_pane", 4, new Vector2(0.5f, 0.5f));
        public static Sprite[] KarmaShard() => Slice("ws_bullet_mirror", 4, new Vector2(0.5f, 0.5f));
        public static Sprite[] PrismOrb() => Slice("mirror_prism_orb", 4, new Vector2(0.5f, 0.5f));
        public static Sprite[] ShatterBurst() => Slice("mirror_shatter_burst", 5, new Vector2(0.5f, 0.5f));
        public static Sprite[] SigilGround() => Slice("mirror_sigil_ground", 4, new Vector2(0.5f, 0.5f));
    }

    public partial class HellordGame
    {
        public bool MirrorCourt6 => floorMode && ThemeSlot53 == 5;

        // ---------------- Floor 6 Telemetry ----------------
        public int mc6TotemsSpawned, mc6TotemReflections, mc6WraithsSpawned, mc6WraithShots, mc6WraithBlinks;
        public int mc6CensorsSpawned, mc6CensorCasts, mc6CensorRefractions;
        int _mc6SpawnToggle;
        const int Mc6ReflectedTag = 601;

        // ---------------- Standing Karma Mirror Totems ----------------
        class MirrorTotem6
        {
            public SpriteRenderer sr, sigil;
            public Vector2 pos;
            public float age, flashT, cd;
        }
        readonly List<MirrorTotem6> _mc6Totems = new List<MirrorTotem6>();

        // ---------------- Travelling Mirror Prism Orbs ----------------
        class MirrorPrismOrb6
        {
            public SpriteRenderer sr;
            public Vector2 pos, dir;
            public float speed, travelLeft, dmg, age, splitSpeed;
            public bool bounceWall45; // true = Boss 6 prism orb (refracts 45 deg off wall), false = Bronze Censor (refracts +-90 deg after ~3.6 u)
            public bool fromBoss;
        }
        readonly List<MirrorPrismOrb6> _mc6PrismOrbs = new List<MirrorPrismOrb6>();

        // ---------------- One-shot Glass Shatter Bursts ----------------
        class MirrorShatter6 { public SpriteRenderer sr; public float t; public Sprite[] fr; }
        readonly List<MirrorShatter6> _mc6Shatters = new List<MirrorShatter6>();

        // ---------------- Quiet Temporary Floor Sigils (Wraith blink puffs) ----------------
        class MirrorSigilFx6 { public SpriteRenderer sr; public float t, dur; }
        readonly List<MirrorSigilFx6> _mc6Sigils = new List<MirrorSigilFx6>();

        void ClearMirrorCourtRoom6()
        {
            foreach (var t in _mc6Totems)
            {
                if (t.sr != null) Destroy(t.sr.gameObject);
                if (t.sigil != null) Destroy(t.sigil.gameObject);
            }
            _mc6Totems.Clear();
            ClearMirrorOrbsAndFx6();
        }

        void ClearMirrorOrbsAndFx6()
        {
            foreach (var o in _mc6PrismOrbs) if (o.sr != null) Destroy(o.sr.gameObject);
            _mc6PrismOrbs.Clear();
            foreach (var s in _mc6Shatters) if (s.sr != null) Destroy(s.sr.gameObject);
            _mc6Shatters.Clear();
            foreach (var g in _mc6Sigils) if (g.sr != null) Destroy(g.sr.gameObject);
            _mc6Sigils.Clear();
        }

        void OnMirrorCourtRoomEnter6(FloorRoom r)
        {
            ClearMirrorCourtRoom6();
            if (!MirrorCourt6 || r == null || r.type == RoomType.Boss || !IsFightRoomType5(r.type)) return;

            var totFr = MirrorCourtArt6.Totem();
            var sigFr = MirrorCourtArt6.SigilGround();
            if (totFr == null || totFr.Length == 0) return;

            RoomBox44(out var lo, out var hi);
            Vector2 mid = (lo + hi) * 0.5f;
            float rx = Mathf.Max(3.2f, (hi.x - lo.x) * 0.27f);
            float ry = Mathf.Max(2.0f, (hi.y - lo.y) * 0.24f);

            // 3 Standing Karma Mirror Totems in a balanced court triangle away from doors and hero spawn
            Vector2[] slots = new[]
            {
                new Vector2(mid.x - rx, mid.y + ry * 0.55f),
                new Vector2(mid.x + rx, mid.y + ry * 0.55f),
                new Vector2(mid.x,      mid.y - ry * 0.72f),
            };

            for (int i = 0; i < slots.Length; i++)
            {
                var p = slots[i];
                KitClamp2155(ref p, 24);
                SpriteRenderer sigSr = null;
                if (sigFr != null && sigFr.Length > 0)
                {
                    sigSr = NewSR("mc6_totem_sigil_" + i, transform, sigFr[0], HellordRoom.BaseOrder + 36);
                    sigSr.transform.position = new Vector3(p.x, p.y - 0.06f, 0f);
                    sigSr.transform.localScale = Vector3.one;
                    sigSr.color = Color.white;
                }
                int sortOrd = HellordRoom.BaseOrder + 180 + Mathf.RoundToInt(-p.y * 8f);
                var sr = NewSR("mc6_totem_" + i, transform, totFr[0], sortOrd);
                sr.transform.position = new Vector3(p.x, p.y, 0f);
                sr.transform.localScale = Vector3.one;
                sr.color = Color.white;
                _mc6Totems.Add(new MirrorTotem6 { sr = sr, sigil = sigSr, pos = p, age = i * 0.35f, flashT = 0f, cd = 0f });
                mc6TotemsSpawned++;
            }
        }

        // ---------------- Shared Mirror Projectile & FX Helpers ----------------
        EB49 FireKarmaShard6(Vector2 pos, Vector2 dir, float speed, float radius, float dmg, bool fromBoss, int bounces = 0, float life = 4.5f, bool reflected = false)
        {
            if (dir.sqrMagnitude < 1e-5f) dir = Vector2.right;
            dir.Normalize();
            var b = Fire49(pos, dir * speed, radius, dmg, E32(0xc0cbdc), "mirror_shard");
            if (b == null) return null;
            b.boss2239 = fromBoss;
            b.bnc2239 = bounces;
            b.life = Mathf.Max(b.life, life);
            b.tag1967 = reflected ? Mc6ReflectedTag : 0;
            var strip = MirrorCourtArt6.KarmaShard();
            var b2fx = fromBoss && Db2FxOn54() && BossKind44 == 6 ? Db2FxMirrorShard54() : null; // HM-54: stronger Mirror Judge karma shards
            if (b2fx != null && b2fx.Length > 0) strip = b2fx;
            if (strip != null && strip.Length > 0 && b.sr != null)
            {
                b.own1998 = true;
                b.wsFr2239 = strip;
                b.wsAge2239 = 0f;
                b.lanceRot2294 = true;
                b.sr.sprite = strip[0];
                b.sr.color = Color.white;
                if (b.core != null) b.core.enabled = false;
                b.sr.transform.localScale = Vector3.one;
                AimLance2294(b);
                if (strip == b2fx) Db2FxShade54(b.sr, 6, 0.05f);
            }
            return b;
        }

        void LaunchMirrorPrismOrb6(Vector2 pos, Vector2 dir, float speed, float travelU, float dmg, float splitSpeed, bool bounceWall45, bool fromBoss)
        {
            var fr = MirrorCourtArt6.PrismOrb();
            if (fr == null || fr.Length == 0)
            {
                Vector2 perp = new Vector2(-dir.y, dir.x).normalized;
                FireKarmaShard6(pos, perp, splitSpeed, 0.22f, dmg, fromBoss);
                FireKarmaShard6(pos, -perp, splitSpeed, 0.22f, dmg, fromBoss);
                return;
            }
            if (dir.sqrMagnitude < 1e-5f) dir = Vector2.right;
            dir.Normalize();
            var sr = NewSR("mc6_prism_orb", transform, fr[0], T2239.bulletSort49 + 2);
            sr.transform.position = new Vector3(pos.x, pos.y + 0.55f, 0f);
            sr.transform.localScale = Vector3.one;
            sr.color = Color.white;
            _mc6PrismOrbs.Add(new MirrorPrismOrb6
            {
                sr = sr, pos = pos, dir = dir, speed = speed, travelLeft = travelU,
                dmg = dmg, age = 0f, splitSpeed = splitSpeed, bounceWall45 = bounceWall45, fromBoss = fromBoss
            });
        }

        void SpawnMirrorShatter6(Vector2 pos, float yOff = 0.55f, bool bossFx = false)
        {
            var fr = MirrorCourtArt6.ShatterBurst();
            var b2fx = bossFx && Db2FxOn54() ? Db2FxMirrorShatter54() : null; // HM-54: stronger Mirror Judge shatter burst
            if (b2fx != null && b2fx.Length > 0) fr = b2fx;
            if (fr == null || fr.Length == 0) return;
            var sr = NewSR("mc6_shatter", transform, fr[0], T2239.bulletSort49 + 4);
            sr.transform.position = new Vector3(pos.x, pos.y + yOff, 0f);
            sr.transform.localScale = Vector3.one;
            sr.color = Color.white;
            if (fr == b2fx) Db2FxShade54(sr, 6, 0.05f);
            _mc6Shatters.Add(new MirrorShatter6 { sr = sr, t = 0f, fr = fr });
        }

        void SpawnMirrorSigilFx6(Vector2 pos, float dur = 0.55f)
        {
            var fr = MirrorCourtArt6.SigilGround();
            if (fr == null || fr.Length == 0) return;
            var sr = NewSR("mc6_sigil_fx", transform, fr[0], HellordRoom.BaseOrder + 44);
            sr.transform.position = new Vector3(pos.x, pos.y, 0f);
            sr.transform.localScale = Vector3.one;
            sr.color = Color.white;
            _mc6Sigils.Add(new MirrorSigilFx6 { sr = sr, t = 0f, dur = dur });
        }

        // ---------------- Per-frame Floor 6 Update ----------------
        void UpdateMirrorCourtRoom6(float dt, FloorRoom r)
        {
            var totFr = MirrorCourtArt6.Totem();
            var sigFr = MirrorCourtArt6.SigilGround();

            // 1. Animate Standing Karma Mirror Totems & reflect nearby Karma Shards
            for (int i = 0; i < _mc6Totems.Count; i++)
            {
                var t = _mc6Totems[i];
                t.age += dt;
                if (t.flashT > 0f) t.flashT = Mathf.Max(0f, t.flashT - dt);
                if (t.cd > 0f) t.cd = Mathf.Max(0f, t.cd - dt);

                if (t.sr != null && totFr != null && totFr.Length >= 4)
                {
                    int f = t.flashT > 0f
                        ? 2 + (Mathf.FloorToInt(t.age * 16f) & 1)
                        : (Mathf.FloorToInt(t.age * 4f) & 1);
                    t.sr.sprite = totFr[f];
                }
                if (t.sigil != null && sigFr != null && sigFr.Length > 0)
                    t.sigil.sprite = sigFr[Mathf.FloorToInt(t.age * 6f) % sigFr.Length];
            }

            if (_mc6Totems.Count > 0 && _eb49 != null)
            {
                int nBul = _eb49.Count;
                for (int bi = 0; bi < nBul; bi++)
                {
                    var b = _eb49[bi];
                    if (!b.alive || b.vis || b.tag1967 == Mc6ReflectedTag || b.src != "mirror_shard") continue;
                    for (int ti = 0; ti < _mc6Totems.Count; ti++)
                    {
                        var t = _mc6Totems[ti];
                        if (t.cd > 0f) continue;
                        if ((b.p - t.pos).sqrMagnitude <= 1.35f * 1.35f)
                        {
                            // Reflect & split cleanly toward hero's left/right flanks (+-17 deg)
                            b.tag1967 = Mc6ReflectedTag;
                            t.flashT = 0.36f;
                            t.cd = 0.08f;
                            float spd = Mathf.Max(4.2f, b.v.magnitude * 1.06f);
                            Vector2 toHero = _heroPos - t.pos;
                            if (toHero.sqrMagnitude < 0.04f) toHero = -b.v;
                            toHero.Normalize();

                            Vector2 dA = Rot49(toHero, 17f).normalized;
                            Vector2 dB = Rot49(toHero, -17f).normalized;
                            b.p = t.pos + dA * 0.35f;
                            b.v = dA * spd;
                            b.life = Mathf.Max(b.life, 3.0f);
                            AimLance2294(b);
                            PlaceBullet49(b);

                            FireKarmaShard6(t.pos + dB * 0.35f, dB, spd, b.r, b.dmg * 0.9f, b.boss2239, 0, 3.0f, true);
                            SpawnMirrorShatter6(t.pos, 0.58f);
                            mc6TotemReflections++;
                            HellordAudio.Play("enemy_hit", 1.28f);
                            break;
                        }
                    }
                }
            }

            // 2. Update one-shot shatter bursts
            var shFrDefault = MirrorCourtArt6.ShatterBurst();
            for (int i = _mc6Shatters.Count - 1; i >= 0; i--)
            {
                var s = _mc6Shatters[i];
                var shFr = s.fr ?? shFrDefault;
                s.t += dt;
                if (s.sr == null || shFr == null || shFr.Length == 0) { _mc6Shatters.RemoveAt(i); continue; }
                int f = Mathf.FloorToInt(s.t * (s.fr != null ? 18f : 15f));
                if (f >= shFr.Length) { Destroy(s.sr.gameObject); _mc6Shatters.RemoveAt(i); continue; }
                s.sr.sprite = shFr[f];
            }

            // 3. Update temporary floor sigils
            for (int i = _mc6Sigils.Count - 1; i >= 0; i--)
            {
                var g = _mc6Sigils[i];
                g.t += dt;
                if (g.sr == null || g.t >= g.dur)
                {
                    if (g.sr != null) Destroy(g.sr.gameObject);
                    _mc6Sigils.RemoveAt(i);
                    continue;
                }
                if (sigFr != null && sigFr.Length > 0)
                    g.sr.sprite = sigFr[Mathf.FloorToInt(g.t * 7f) % sigFr.Length];
                float a = 1f - Mathf.Clamp01((g.t - g.dur * 0.55f) / Mathf.Max(0.05f, g.dur * 0.45f));
                g.sr.color = new Color(1f, 1f, 1f, a);
            }

            // 4. Update travelling Mirror Prism Orbs (Bronze Censor & Boss 6 Prism Beams)
            var orbFr = MirrorCourtArt6.PrismOrb();
            RoomBox44(out var rlo, out var rhi);
            for (int i = _mc6PrismOrbs.Count - 1; i >= 0; i--)
            {
                var o = _mc6PrismOrbs[i];
                o.age += dt;
                if (o.sr == null) { _mc6PrismOrbs.RemoveAt(i); continue; }
                if (orbFr != null && orbFr.Length > 0)
                    o.sr.sprite = orbFr[Mathf.FloorToInt(o.age * 9f) % orbFr.Length];

                float step = o.speed * dt;
                Vector2 nextP = o.pos + o.dir * step;
                o.travelLeft -= step;

                // Direct hero hit while travelling
                if (mode == Mode.Play && (_heroPos - nextP).sqrMagnitude < 0.54f * 0.54f)
                {
                    HurtHero(o.dmg, "mirror_prism_orb");
                    SpawnMirrorShatter6(nextP, 0.5f);
                    Destroy(o.sr.gameObject);
                    _mc6PrismOrbs.RemoveAt(i);
                    continue;
                }

                // Check room wall contact
                Vector2 clamped = nextP;
                ClampToRoom(ref clamped, 0);
                bool hitWall = (clamped - nextP).sqrMagnitude > 0.008f;

                if (hitWall || (!o.bounceWall45 && o.travelLeft <= 0f) || o.age > 5.5f)
                {
                    Vector2 at = hitWall ? clamped : nextP;
                    SpawnMirrorShatter6(at, 0.5f);
                    if (o.bounceWall45)
                    {
                        // Boss 6 Prism Refraction: bounce back into arena as a crisp +-45 deg pair off the inward normal
                        Vector2 inward = (new Vector2((rlo.x + rhi.x) * 0.5f, (rlo.y + rhi.y) * 0.5f) - at);
                        bool horizWall = Mathf.Abs(clamped.y - nextP.y) >= Mathf.Abs(clamped.x - nextP.x);
                        Vector2 normal = horizWall
                            ? (inward.y >= 0f ? Vector2.up : Vector2.down)
                            : (inward.x >= 0f ? Vector2.right : Vector2.left);
                        Vector2 d1 = Rot49(normal, 42f).normalized;
                        Vector2 d2 = Rot49(normal, -42f).normalized;
                        FireKarmaShard6(at + normal * 0.25f, d1, o.splitSpeed, 0.23f, o.dmg * 0.9f, o.fromBoss, 0, 4.2f, true);
                        FireKarmaShard6(at + normal * 0.25f, d2, o.splitSpeed, 0.23f, o.dmg * 0.9f, o.fromBoss, 0, 4.2f, true);
                        mj6PrismRefractions++;
                    }
                    else
                    {
                        // Bronze Censor: refract into 2 perpendicular (+-90 deg) Karma Shards
                        Vector2 perp = new Vector2(-o.dir.y, o.dir.x).normalized;
                        FireKarmaShard6(at, perp, o.splitSpeed, 0.22f, o.dmg * 0.88f, false, 0, 3.8f, false);
                        FireKarmaShard6(at, -perp, o.splitSpeed, 0.22f, o.dmg * 0.88f, false, 0, 3.8f, false);
                        mc6CensorRefractions++;
                    }
                    HellordAudio.Play("enemy_hit", 1.18f);
                    Destroy(o.sr.gameObject);
                    _mc6PrismOrbs.RemoveAt(i);
                    continue;
                }

                o.pos = nextP;
                o.sr.transform.position = new Vector3(o.pos.x, o.pos.y + 0.55f, 0f);
            }
        }

        // ---------------- Floor 6 Demons: Mirror Wraith & Bronze Censor ----------------
        void MaybeConvertToMirrorCourtDemon6(Enemy e)
        {
            if (!MirrorCourt6 || e == null || e.boss || e.nest || e.elite) return;
            if (Cur == null || Cur.type == RoomType.Boss || !IsFightRoomType5(Cur.type)) return;
            if (e.type == EType.Splitter || e.type == EType.SplitChild) return;
            // Gradual mix (~48% Floor 6 demons alongside core demons, alternating Wraith / Censor)
            if (Random.value > 0.48f) return;

            var TT = HellordTuning.I;
            int fl = FloorIdx;
            bool makeCensor = ((_mc6SpawnToggle++) & 1) == 1;
            var fr = makeCensor ? MirrorCourtArt6.BronzeCensor() : MirrorCourtArt6.MirrorWraith();
            if (fr == null || fr.Length < 8) return;

            e.mc6 = (byte)(makeCensor ? 2 : 1);
            e.mc6St = 0;
            e.mc6T = Random.Range(0.35f, 0.75f);
            e.mc6P = e.pos;
            e.frames = fr;
            e.sr.sprite = fr[0];
            e.tr.localScale = Vector3.one;
            e.sr.color = Color.white;
            e.tr.rotation = Quaternion.identity;

            float hpScale = 1f + TT.floorEnemyHpGrowth * fl;
            float dmgScale = 1f + TT.floorEnemyDmgGrowth * fl;
            if (makeCensor)
            {
                e.maxHp = e.hp = 56f * hpScale;
                e.speed = 1.75f;
                e.radius = 0.58f;
                e.hitY = 0.6f;
                e.dmg = 10f * dmgScale;
                e.xp = 4;
                mc6CensorsSpawned++;
            }
            else
            {
                e.maxHp = e.hp = 44f * hpScale;
                e.speed = 2.55f;
                e.radius = 0.52f;
                e.hitY = 0.55f;
                e.dmg = 9f * dmgScale;
                e.xp = 3;
                mc6WraithsSpawned++;
            }
        }

        void UpdateMirrorCourtDemon6(Enemy e, float dt)
        {
            e.hitT -= dt; e.animT += dt;
            if (e.mc6 == 1) UpdateMirrorWraith6(e, dt);
            else if (e.mc6 == 2) UpdateBronzeCensor6(e, dt);
        }

        void UpdateMirrorWraith6(Enemy e, float dt)
        {
            var fr = MirrorCourtArt6.MirrorWraith();
            if (fr == null || fr.Length < 8) return;
            Vector2 toH = _heroPos - e.pos;
            float dH = toH.magnitude;
            Vector2 dirH = dH > 0.05f ? toH / dH : Vector2.right;
            Vector2 mc6P0 = e.pos; // HM-51: real displacement this frame (walk cycle only while actually moving)

            if (e.mc6St == 0)
            {
                // Glide toward mid-range (3.6..5.8 u)
                Vector2 move = Vector2.zero;
                if (dH > 5.8f) move = dirH;
                else if (dH < 3.0f) move = -dirH * 0.7f;
                else move = new Vector2(-dirH.y, dirH.x) * ((e.GetHashCode() & 1) == 0 ? 0.65f : -0.65f);

                float sp = e.freezeT > 0 || e.stun53 > 0 || e.stag1434 > 0 ? 0f : e.speed * (e.chillT > 0 ? EnemyChillMul1825 : 1f) * (e.slowT > 0 ? 1f - e.slowAmt : 1f);
                e.pos += move * (sp * dt);
                ClampToRoom(ref e.pos, 10);
                e.mc6T -= dt;
                if (e.mc6T <= 0f && dH < 9.5f)
                {
                    e.mc6St = 1; // Hand-mirror flash telegraph
                    e.mc6T = 0.48f;
                    e.animT = 0f;
                    e.mc6P = dirH;
                }
                if (Bz4Strip46(fr)) Bz4Walk46(e, fr, e.pos - mc6P0, dirH, e.animT * 8f); // HM-46 Berserk Batch 4 directional walk; HM-51 real displacement
                else { e.sr.sprite = fr[(e.pos - mc6P0).sqrMagnitude > 1e-6f ? Mathf.FloorToInt(e.animT * 6f) % 4 : 0]; e.sr.flipX = dirH.x < -0.05f; } // HM-51: stand = frame 0
            }
            else if (e.mc6St == 1)
            {
                // Flash hand-mirror (frames 4-7) -> fire bouncing Karma Shard -> sideways reflection blink
                e.mc6T -= dt;
                int f = 4 + Mathf.Clamp(Mathf.FloorToInt((1f - e.mc6T / 0.48f) * 4f), 0, 3);
                if (Bz4Strip46(fr)) Bz4Face46(e, fr, e.mc6P, e.animT * 8f, e.pos - mc6P0); // HM-46 Berserk Batch 4; HM-51 standing telegraph holds frame 0
                else { e.sr.sprite = fr[f]; e.sr.flipX = e.mc6P.x < -0.05f; }
                if (e.mc6T <= 0f)
                {
                    // Aim toward hero (or slightly toward a nearby totem if aligned)
                    Vector2 aim = (_heroPos - e.pos).sqrMagnitude > 0.05f ? (_heroPos - e.pos).normalized : e.mc6P;
                    // Bank shot off a nearby Standing Karma Mirror Totem when one sits in the forward hemisphere
                    if (_mc6Totems.Count > 0 && ((mc6WraithShots & 1) == 0))
                    {
                        float bestTd = 9.5f;
                        for (int ti = 0; ti < _mc6Totems.Count; ti++)
                        {
                            Vector2 toT = _mc6Totems[ti].pos - e.pos;
                            float td = toT.magnitude;
                            if (td > 1.5f && td < bestTd && Vector2.Dot(toT / td, aim) > 0.15f)
                            {
                                bestTd = td; aim = toT / td;
                            }
                        }
                    }
                    // HM-48: twin pincer mirror-shard bolts (+/-18 deg)
                    Vector2 dL6 = Rot49(aim, -18f).normalized;
                    Vector2 dR6 = Rot49(aim, 18f).normalized;
                    FireKarmaShard6(e.pos + dL6 * 0.35f, dL6, 5.25f, 0.21f, e.dmg * 0.90f, false, 1, 4.2f, false);
                    FireKarmaShard6(e.pos + dR6 * 0.35f, dR6, 5.25f, 0.21f, e.dmg * 0.90f, false, 1, 4.2f, false);
                    mc6WraithShots++;
                    HellordAudio.Play("enemy_hit", 1.15f);

                    // Sideways reflection blink (~2.2 u laterally)
                    SpawnMirrorSigilFx6(e.pos, 0.48f);
                    Vector2 side = new Vector2(-aim.y, aim.x) * (((mc6WraithBlinks & 1) == 0) ? 1f : -1f);
                    Vector2 dest = e.pos + side * 2.2f;
                    ClampToRoom(ref dest, 14);
                    KitClamp2155(ref dest, 16);
                    e.pos = dest;
                    SpawnMirrorSigilFx6(e.pos, 0.48f);
                    mc6WraithBlinks++;

                    e.mc6St = 2;
                    e.mc6T = 0.24f;
                    e.animT = 0f;
                }
            }
            else
            {
                // Brief post-blink settle
                e.mc6T -= dt;
                if (Bz4Strip46(fr)) Bz4Walk46(e, fr, Vector2.zero, dirH, e.animT * 8f); // HM-46 Berserk Batch 4
                else e.sr.sprite = fr[0]; // HM-51: post-blink settle stands still, hold frame 0
                if (e.mc6T <= 0f)
                {
                    e.mc6St = 0;
                    e.mc6T = Random.Range(1.35f, 1.85f);
                }
            }

            e.tr.position = e.pos;
            e.sr.color = e.hitT > 0 ? Color.white : (e.mc6St == 1 ? new Color(0.85f, 1f, 1f, 1f) : Color.white);
            if (dH < e.radius + 0.35f) HurtHero(e.dmg * 0.7f, "mirror_wraith");
        }

        void UpdateBronzeCensor6(Enemy e, float dt)
        {
            var fr = MirrorCourtArt6.BronzeCensor();
            if (fr == null || fr.Length < 8) return;
            Vector2 toH = _heroPos - e.pos;
            float dH = toH.magnitude;
            Vector2 dirH = dH > 0.05f ? toH / dH : Vector2.right;
            float sp = e.freezeT > 0 || e.stun53 > 0 || e.stag1434 > 0 ? 0f : e.speed * (e.chillT > 0 ? EnemyChillMul1825 : 1f) * (e.slowT > 0 ? 1f - e.slowAmt : 1f);
            float dashBase = e.freezeT > 0 || e.stun53 > 0 ? 0f : e.speed * (e.chillT > 0 ? EnemyChillMul1825 : 1f) * (e.slowT > 0 ? 1f - e.slowAmt : 1f);
            Vector2 mc6P0 = e.pos; // HM-51: real displacement this frame

            if (e.mc6St == 0)
            {
                // HM-48: aggressive advance into cleaver lunge range
                e.pos += dirH * (sp * dt);
                ClampToRoom(ref e.pos, 12);
                KitClamp2155(ref e.pos, 14);
                e.mc6T -= dt;
                if (e.mc6T <= 0f && dH < 6.0f && dH > 1.2f && sp > 0f)
                {
                    e.mc6St = 1; // Fast cleaver wind-up
                    e.mc6T = 0.40f;
                    e.animT = 0f;
                    e.mc6P = dirH;
                    SpawnMirrorSigilFx6(e.pos, 0.38f);
                }
                if (Bz4Strip46(fr)) Bz4Walk46(e, fr, e.pos - mc6P0, dirH, e.animT * 8f); // HM-51 real displacement (dirH is nonzero even when frozen / stunned)
                else { e.sr.sprite = fr[(e.pos - mc6P0).sqrMagnitude > 1e-6f ? Mathf.FloorToInt(e.animT * 6f) % 4 : 0]; e.sr.flipX = dirH.x < -0.05f; } // HM-51: stand = frame 0
            }
            else if (e.mc6St == 1)
            {
                e.mc6T -= dt;
                int f = 4 + Mathf.Clamp(Mathf.FloorToInt((1f - e.mc6T / 0.40f) * 4f), 0, 3);
                if (Bz4Strip46(fr)) Bz4Face46(e, fr, e.mc6P, e.animT * 8f, e.pos - mc6P0); // HM-51 standing wind-up holds frame 0
                else { e.sr.sprite = fr[f]; e.sr.flipX = e.mc6P.x < -0.05f; }
                if (e.mc6T <= 0f)
                {
                    e.mc6St = 2; // Cleaver lunge
                    e.mc6T = 0.30f;
                    HellordAudio.Play("enemy_hit", 0.92f);
                }
            }
            else if (e.mc6St == 2)
            {
                e.pos += e.mc6P * (dashBase * 3.05f * dt);
                ClampToRoom(ref e.pos, 12);
                KitClamp2155(ref e.pos, 14);
                if (Bz4Strip46(fr)) Bz4Face46(e, fr, e.mc6P, e.animT * 10f, e.pos - mc6P0); // HM-51 lunge cycles only while it moves
                else { e.sr.sprite = fr[7]; e.sr.flipX = e.mc6P.x < -0.05f; }
                e.mc6T -= dt;
                if (e.mc6T <= 0f)
                {
                    // HM-48: finish cleaver lunge with short-range 3-shard arc cleave (-22, 0, +22 deg)
                    Vector2 aim = e.mc6P.sqrMagnitude > 0.01f ? e.mc6P.normalized : dirH;
                    for (int k = -1; k <= 1; k++)
                    {
                        Vector2 sd = Rot49(aim, k * 22f).normalized;
                        FireKarmaShard6(e.pos + sd * 0.42f, sd, 5.4f, 0.21f, e.dmg * 0.85f, false, 0, 1.35f, false);
                    }
                    SpawnMirrorSigilFx6(e.pos + aim * 0.4f, 0.44f);
                    mc6CensorCasts++;
                    e.mc6St = 3;
                    e.mc6T = 0.45f;
                }
            }
            else
            {
                e.mc6T -= dt;
                if (Bz4Strip46(fr)) Bz4Walk46(e, fr, Vector2.zero, dirH, e.animT * 8f);
                if (e.mc6T <= 0f)
                {
                    e.mc6St = 0;
                    e.mc6T = Random.Range(1.35f, 1.90f);
                }
            }

            e.tr.position = e.pos;
            e.sr.color = Color.white;
            float hitRad = e.mc6St == 2 ? e.radius + 0.50f : e.radius + 0.35f;
            if (dH < hitRad) HurtHero(e.mc6St == 2 ? e.dmg * 1.05f : e.dmg * 0.65f, "bronze_censor");
        }

        bool DeathMirrorCourtDemon6(Enemy e, float dt)
        {
            if (e.mc6 != 1 && e.mc6 != 2 && e.mc6 != 3) return false;
            if ((e.mc6 == 1 || e.mc6 == 2) && Bz4Death46(e, dt)) return true; // HM-46 Berserk Batch 4: 8-frame gore death 16-23 (clones keep the old fade)
            e.deathT += dt;
            float p = Mathf.Clamp01(e.deathT / 0.28f);
            e.sr.color = new Color(0.75f, 0.95f, 1f, 1f - p);
            e.tr.localScale = Vector3.one * (1f - 0.3f * p);
            if (p >= 1f)
            {
                e.dying = false;
                e.mc6 = 0;
                e.sr.gameObject.SetActive(false);
                e.tr.localScale = Vector3.one;
                e.sr.color = Color.white;
            }
            return true;
        }
    }
}
