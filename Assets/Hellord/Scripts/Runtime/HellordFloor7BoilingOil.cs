using System.Collections.Generic;
using UnityEngine;

// Floor 7: Boiling Oil Cauldron Hell (油锅地狱)
// - Art loader for MoneyMaker's Version B room kit + PixelLab enemies/boss in Resources/HellordArt/Floor7BoilingOil/
//   (native 1x, 16 PPU, Point filter, Endesga 32) plus reused hand-pixelled amber/fire FX strips (zero code-drawn stand-in FX).
// - Subtle ground oil puddles ("enough to see, not too bright, not too clear, not too much").
// - Two new distinct demons introduced gradually (~48% alongside core demons):
//     1. Oil-Ladle Imp (enemy_oil_imp.png, 32x32): nimble skirmisher that lobs small amber oil globs leaving brief sizzling puddles.
//     2. Scalding Vat-Hulk (enemy_vat_brute.png, 36x36): heavy bruiser that telegraphs a short burst charge and splashes a compact
//        amber oil ring + sizzling puddle on impact.
namespace Hellord
{
    public static class BoilingOilArt7
    {
        public const string Dir = "HellordArt/Floor7BoilingOil/";
        static readonly Dictionary<string, Sprite[]> _c = new Dictionary<string, Sprite[]>();

        static Sprite[] SlicePath(string fullPath, int frames, Vector2 pivot)
        {
            if (_c.TryGetValue(fullPath, out var cached)) return cached;
            var tex = Resources.Load<Texture2D>(fullPath);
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
                    arr[i].name = fullPath + "_" + i;
                }
            }
            _c[fullPath] = arr;
            return arr;
        }

        public static Sprite[] OilImp() => SlicePath(Dir + "enemy_oil_imp", 24, new Vector2(18f / 36f, (36f - 34f) / 36f)); // HM-46 Berserk Batch 4: 24-frame strip (walk S/E/N/W 0-15, gore death 16-23), feet pivot (18, 34)
        public static Sprite[] VatHulk() => SlicePath(Dir + "enemy_vat_brute", 24, new Vector2(23f / 46f, (48f - 46f) / 48f)); // HM-46 Berserk Batch 4: 24-frame strip, feet pivot (23, 46)
        public static Sprite[] Warden() => SlicePath(Dir + "boss_cauldron_warden", 1, new Vector2(0.5f, 0.40f));

        // Oil-Cauldron Yaksha (option 2, VH pick Dec 23 2026): PixelLab 64x64 strips, feet baseline y=62 from the top
        // (= 1 px above the cell bottom). Pivot sits on that baseline so every frame of every strip shares one ground line.
        // x pivot = torso / legs centre (~30 px), so flipX turns him in place without a sideways jump.
        static readonly Vector2 YakshaPivot7 = new Vector2(30f / 64f, 1f / 64f);
        public static Sprite[] YakshaIdle() => SlicePath(Dir + "boss_yaksha_idle_4f", 4, YakshaPivot7);
        public static Sprite[] YakshaWalk() => SlicePath(Dir + "boss_yaksha_walk_6f", 6, YakshaPivot7);
        public static Sprite[] YakshaCleave() => SlicePath(Dir + "boss_yaksha_cleave_6f", 6, YakshaPivot7);
        public static Sprite[] YakshaCast() => SlicePath(Dir + "boss_yaksha_cast_6f", 6, YakshaPivot7);
        public static Sprite[] YakshaHurt() => SlicePath(Dir + "boss_yaksha_hurt_2f", 2, YakshaPivot7);
        public static Sprite[] YakshaDeath() => SlicePath(Dir + "boss_yaksha_death_6f", 6, YakshaPivot7);

        // Bespoke MoneyMaker burning-oil FX (Dec 23 2026), Endesga 32, drawn at Color.white (no flat amber tint)
        public static Sprite[] OilGlob() => SlicePath(Dir + "oil_glob_4f", 4, new Vector2(0.50f, 0.50f));
        public static Sprite[] OilDrop() => SlicePath(Dir + "oil_drop_proj_6f", 6, new Vector2(0.68f, 0.50f)); // drawn facing +X
        public static Sprite[] OilSplash() => SlicePath(Dir + "oil_splash_6f", 6, new Vector2(0.50f, 0.50f));
        public static Sprite[] OilPuddle() => SlicePath(Dir + "oil_puddle_6f", 6, new Vector2(0.50f, 0.50f));
        public static Sprite[] GeyserTell() => SlicePath(Dir + "oil_geyser_tell_8f", 8, new Vector2(0.50f, 0.50f));
        public static Sprite[] GeyserErupt() => SlicePath(Dir + "oil_geyser_erupt_8f", 8, new Vector2(0.50f, 0.16f));
        public static Sprite[] CleaveArc() => SlicePath(Dir + "oil_cleave_arc_6f", 6, new Vector2(0.25f, 0.50f)); // drawn facing +X
    }

    public partial class HellordGame
    {
        public bool BoilingOil7 => floorMode && ThemeSlot53 == 6;

        // ---------------- Floor 7 Telemetry ----------------
        public int bo7ImpsSpawned, bo7ImpLobs, bo7HulksSpawned, bo7HulkCharges, bo7PuddlesSpawned;
        int _bo7SpawnToggle;

        // ---------------- Subtle Sizzling Oil Puddles ----------------
        class OilPuddle7
        {
            public SpriteRenderer sr;
            public Vector2 pos;
            public float age, dur, radius, dmg, tickCd;
        }
        readonly List<OilPuddle7> _bo7Puddles = new List<OilPuddle7>();

        // ---------------- Lobbed Parabolic Oil Globs ----------------
        class OilGlob7
        {
            public SpriteRenderer sr, shadow;
            public Vector2 from, to;
            public float t, dur, arcH, dmg, puddleRad, puddleDur;
            public bool fromBoss;
        }
        readonly List<OilGlob7> _bo7Globs = new List<OilGlob7>();

        // ---------------- One-shot Amber Oil Splash Bursts ----------------
        class OilSplash7 { public SpriteRenderer sr; public float t; public float fps; public Sprite[] fr; }
        readonly List<OilSplash7> _bo7Splashes = new List<OilSplash7>();

        void ClearBoilingOilRoom7()
        {
            foreach (var p in _bo7Puddles) if (p.sr != null) Destroy(p.sr.gameObject);
            _bo7Puddles.Clear();
            foreach (var g in _bo7Globs)
            {
                if (g.sr != null) Destroy(g.sr.gameObject);
                if (g.shadow != null) Destroy(g.shadow.gameObject);
            }
            _bo7Globs.Clear();
            foreach (var s in _bo7Splashes) if (s.sr != null) Destroy(s.sr.gameObject);
            _bo7Splashes.Clear();
        }

        void OnBoilingOilRoomEnter7(FloorRoom r)
        {
            ClearBoilingOilRoom7();
        }

        // ---------------- Shared Boiling Oil FX & Projectile Helpers ----------------
        void SpawnOilSplash7(Vector2 pos, float yOff = 0.25f, float scale = 1f)
        {
            var fr = BoilingOilArt7.OilSplash();
            if (fr == null || fr.Length == 0) return;
            var sr = NewSR("bo7_splash", transform, fr[0], T2239.bulletSort49 + 3);
            sr.transform.position = new Vector3(pos.x, pos.y + yOff, 0f);
            sr.transform.localScale = Vector3.one * scale;
            sr.color = Color.white;
            _bo7Splashes.Add(new OilSplash7 { sr = sr, t = 0f, fps = 12f, fr = fr });
        }

        void SpawnOilPuddle7(Vector2 pos, float radius = 0.82f, float dur = 2.8f, float dmg = 6f)
        {
            var fr = BoilingOilArt7.OilPuddle();
            if (fr == null || fr.Length == 0) return;
            ClampToRoom(ref pos, 14);
            KitClamp2155(ref pos, 16);
            // Keep puddle count capped so the floor never gets noisy
            if (_bo7Puddles.Count >= 14)
            {
                if (_bo7Puddles[0].sr != null) Destroy(_bo7Puddles[0].sr.gameObject);
                _bo7Puddles.RemoveAt(0);
            }
            var sr = NewSR("bo7_puddle", transform, fr[0], T2239.bossWarnOrder948 - 1) /* HM-42 fix: was under the floor */;
            sr.transform.position = new Vector3(pos.x, pos.y, 0f);
            float sc = Mathf.Clamp(radius / 0.80f, 0.75f, 1.45f);
            sr.transform.localScale = new Vector3(sc, sc, 1f);
            // VH ground FX rule: "enough to see, not too bright, not too clear, not too much"
            sr.color = new Color(1f, 1f, 1f, 0.80f);
            _bo7Puddles.Add(new OilPuddle7 { sr = sr, pos = pos, age = 0f, dur = dur, radius = radius, dmg = dmg, tickCd = 0.25f });
            bo7PuddlesSpawned++;
        }

        void LaunchOilGlob7(Vector2 from, Vector2 to, float dur, float arcH, float dmg, float puddleRad = 0.78f, float puddleDur = 2.6f, bool fromBoss = false)
        {
            ClampToRoom(ref to, 16);
            KitClamp2155(ref to, 18);
            var fr = BoilingOilArt7.OilGlob();
            Sprite sp = (fr != null && fr.Length > 0) ? fr[0] : HArt.Pixel();
            var sr = NewSR("bo7_glob", transform, sp, T2239.bulletSort49 + 2);
            sr.transform.position = new Vector3(from.x, from.y + 0.45f, 0f);
            sr.transform.localScale = Vector3.one * (fromBoss ? 1.05f : 0.88f);
            sr.color = Color.white;

            var tellFr = BoilingOilArt7.OilPuddle();
            SpriteRenderer sh = null;
            if (tellFr != null && tellFr.Length > 0)
            {
                sh = NewSR("bo7_glob_sh", transform, tellFr[0], T2239.bossWarnOrder948 - 1) /* HM-42 fix: was under the floor */;
                sh.transform.position = new Vector3(to.x, to.y, 0f);
                sh.transform.localScale = Vector3.one * 0.72f;
                sh.color = new Color(1f, 1f, 1f, 0.55f);
            }
            _bo7Globs.Add(new OilGlob7
            {
                sr = sr, shadow = sh, from = from, to = to, t = 0f, dur = Mathf.Max(0.28f, dur),
                arcH = arcH, dmg = dmg, puddleRad = puddleRad, puddleDur = puddleDur, fromBoss = fromBoss
            });
        }

        EB49 FireOilDrop7(Vector2 pos, Vector2 dir, float speed, float radius, float dmg, bool fromBoss, float life = 4.5f)
        {
            if (dir.sqrMagnitude < 1e-5f) dir = Vector2.right;
            dir.Normalize();
            var b = Fire49(pos, dir * speed, radius, dmg, E32(0xfeae34), "oil_drop");
            if (b == null) return null;
            b.boss2239 = fromBoss;
            b.life = Mathf.Max(b.life, life);
            var strip = BoilingOilArt7.OilDrop();
            var b2fx = fromBoss && Db2FxOn54() && BossKind44 == 7 ? Db2FxOilDrop54() : null; // HM-54: stronger Yaksha oil drop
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
                b.sr.transform.localScale = Vector3.one * 0.95f; // 24x24 teardrop at 16 PPU -> ~1.4 u, chunky and readable
                AimLance2294(b);
                if (strip == b2fx) Db2FxShade54(b.sr, 7, 0.05f);
            }
            return b;
        }

        // ---------------- Per-frame Floor 7 Room Update ----------------
        void UpdateBoilingOilRoom7(float dt, FloorRoom r)
        {
            // 1. Update sizzling oil puddles
            var pudFr = BoilingOilArt7.OilPuddle();
            for (int i = _bo7Puddles.Count - 1; i >= 0; i--)
            {
                var p = _bo7Puddles[i];
                p.age += dt;
                if (p.sr == null || p.age >= p.dur)
                {
                    if (p.sr != null) Destroy(p.sr.gameObject);
                    _bo7Puddles.RemoveAt(i);
                    continue;
                }
                if (pudFr != null && pudFr.Length > 0)
                    p.sr.sprite = pudFr[Mathf.FloorToInt(p.age * 7f) % pudFr.Length];
                float fadeIn = Mathf.Clamp01(p.age / 0.18f);
                float fadeOut = 1f - Mathf.Clamp01((p.age - (p.dur - 0.55f)) / 0.55f);
                p.sr.color = new Color(1f, 1f, 1f, 0.80f * fadeIn * fadeOut);

                if (mode == Mode.Play)
                {
                    p.tickCd -= dt;
                    if (p.tickCd <= 0f && (_heroPos - p.pos).sqrMagnitude <= p.radius * p.radius)
                    {
                        p.tickCd = 0.55f;
                        HurtHero(p.dmg, "boiling_oil_puddle");
                    }
                }
            }

            // 2. Update lobbed parabolic oil globs
            var globFr = BoilingOilArt7.OilGlob();
            for (int i = _bo7Globs.Count - 1; i >= 0; i--)
            {
                var g = _bo7Globs[i];
                g.t += dt;
                float u = Mathf.Clamp01(g.t / g.dur);
                Vector2 flat = Vector2.Lerp(g.from, g.to, u);
                float arc = 4f * g.arcH * u * (1f - u);
                if (g.sr != null)
                {
                    g.sr.transform.position = new Vector3(flat.x, flat.y + 0.35f + arc, 0f);
                    if (globFr != null && globFr.Length > 0)
                        g.sr.sprite = globFr[Mathf.FloorToInt(g.t * 9f) % globFr.Length];
                }
                if (g.shadow != null)
                {
                    float sc = Mathf.Lerp(0.55f, 0.95f, u);
                    g.shadow.transform.localScale = new Vector3(sc, sc, 1f);
                    g.shadow.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.40f, 0.65f, u));
                }
                if (u >= 1f)
                {
                    SpawnOilSplash7(g.to, 0.22f, g.fromBoss ? 1.0f : 0.78f);
                    SpawnOilPuddle7(g.to, g.puddleRad, g.puddleDur, g.dmg * 0.55f);
                    if (mode == Mode.Play && (_heroPos - g.to).sqrMagnitude <= (g.puddleRad * 0.9f) * (g.puddleRad * 0.9f))
                        HurtHero(g.dmg, "oil_glob");
                    HellordAudio.Play("enemy_hit", 0.95f);
                    if (g.sr != null) Destroy(g.sr.gameObject);
                    if (g.shadow != null) Destroy(g.shadow.gameObject);
                    _bo7Globs.RemoveAt(i);
                }
            }

            // 3. Update one-shot splash bursts
            for (int i = _bo7Splashes.Count - 1; i >= 0; i--)
            {
                var s = _bo7Splashes[i];
                s.t += dt;
                if (s.sr == null || s.fr == null || s.fr.Length == 0) { _bo7Splashes.RemoveAt(i); continue; }
                int f = Mathf.FloorToInt(s.t * s.fps);
                if (f >= s.fr.Length) { Destroy(s.sr.gameObject); _bo7Splashes.RemoveAt(i); continue; }
                s.sr.sprite = s.fr[f];
            }
        }

        // ---------------- Floor 7 Demons: Oil-Ladle Imp & Scalding Vat-Hulk ----------------
        void MaybeConvertToBoilingOilDemon7(Enemy e)
        {
            if (!BoilingOil7 || e == null || e.boss || e.nest || e.elite) return;
            bool bossRoom7 = Cur != null && Cur.type == RoomType.Boss; // HM-42 fix: boss-room adds were skipped and stayed generic horned imps / ghouls
            if (Cur == null || (!bossRoom7 && !IsFightRoomType5(Cur.type))) return;
            if (e.type == EType.Splitter || e.type == EType.SplitChild) return;
            // Gradual mix (~48% Floor 7 demons alongside core demons, alternating Imp / Vat-Hulk)
            if (!bossRoom7 && Random.value > 0.48f) return; // boss room: every add becomes a Floor 7 demon

            var TT = HellordTuning.I;
            int fl = FloorIdx;
            bool makeHulk = ((_bo7SpawnToggle++) & 1) == 1;
            var fr = makeHulk ? BoilingOilArt7.VatHulk() : BoilingOilArt7.OilImp();
            if (fr == null || fr.Length == 0) return;

            e.bo7 = (byte)(makeHulk ? 2 : 1);
            e.bo7St = 0;
            e.bo7T = Random.Range(0.40f, 0.85f);
            e.bo7P = e.pos;
            e.frames = fr;
            e.sr.sprite = fr[0];
            e.tr.localScale = Vector3.one;
            e.sr.color = Color.white;
            e.tr.rotation = Quaternion.identity;

            float hpScale = 1f + TT.floorEnemyHpGrowth * fl;
            float dmgScale = 1f + TT.floorEnemyDmgGrowth * fl;
            if (makeHulk)
            {
                e.maxHp = e.hp = 74f * hpScale;
                e.speed = 1.65f;
                e.radius = 0.64f;
                e.hitY = 0.65f;
                e.dmg = 11f * dmgScale;
                e.xp = 5;
                bo7HulksSpawned++;
            }
            else
            {
                e.maxHp = e.hp = 42f * hpScale;
                e.speed = 2.65f;
                e.radius = 0.48f;
                e.hitY = 0.55f;
                e.dmg = 8.5f * dmgScale;
                e.xp = 3;
                bo7ImpsSpawned++;
            }
        }

        void UpdateBoilingOilDemon7(Enemy e, float dt)
        {
            e.hitT -= dt;
            e.animT += dt;
            if (e.bo7 == 1) UpdateOilImp7(e, dt);
            else if (e.bo7 == 2) UpdateVatHulk7(e, dt);
        }

        void UpdateOilImp7(Enemy e, float dt)
        {
            var fr = BoilingOilArt7.OilImp();
            if (fr == null || fr.Length == 0) return;
            e.sr.sprite = fr[0];
            Vector2 bz4P0 = e.pos; // HM-46 Berserk Batch 4

            Vector2 toH = _heroPos - e.pos;
            float dH = toH.magnitude;
            Vector2 dirH = dH > 0.05f ? toH / dH : Vector2.right;
            float sp = (e.freezeT > 0 || e.stun53 > 0 || e.stag1434 > 0) ? 0f
                : e.speed * (e.chillT > 0 ? EnemyChillMul1825 : 1f) * (e.slowT > 0 ? 1f - e.slowAmt : 1f);

            float sx = 1f, sy = 1f, rotZ = 0f;
            if (e.bo7St == 0)
            {
                // Nimble skirmisher: keep mid-range 3.6..6.0 u and strafe
                Vector2 move = Vector2.zero;
                if (dH > 6.0f) move = dirH;
                else if (dH < 3.4f) move = -dirH * 0.8f;
                else move = new Vector2(-dirH.y, dirH.x) * ((e.id & 1) == 0 ? 0.75f : -0.75f);

                e.pos += move * (sp * dt);
                ClampToRoom(ref e.pos, 12);
                KitClamp2155(ref e.pos, 14);
                float bob = Mathf.Sin(e.animT * 10f);
                sx = 1f + bob * 0.05f;
                sy = 1f - bob * 0.05f;
                rotZ = bob * 4f;

                e.bo7T -= dt;
                if (e.bo7T <= 0f && dH < 9.5f && sp > 0.01f)
                {
                    e.bo7St = 1; // HM-48: 2-shot staggered boiling-oil volley with slight lead
                    e.bo7T = 0.38f;
                    e.bo7P = _heroPos + _lastDir * 0.80f + new Vector2(Random.Range(-0.35f, 0.35f), Random.Range(-0.35f, 0.35f));
                }
                e.sr.flipX = dirH.x < -0.05f;
            }
            else if (e.bo7St == 1)
            {
                // Wind-up scoop tell (squash back + warm amber tint)
                e.bo7T -= dt;
                float u = 1f - Mathf.Clamp01(e.bo7T / 0.42f);
                sx = 1f + u * 0.14f;
                sy = 1f - u * 0.14f;
                rotZ = (e.sr.flipX ? 1f : -1f) * u * 14f;
                if (e.bo7T <= 0f)
                {
                    LaunchOilGlob7(e.pos, e.bo7P, 0.58f, 1.30f, e.dmg * 0.85f, 0.74f, 2.4f, false);
                    bo7ImpLobs++;
                    HellordAudio.Play("enemy_hit", 1.18f);
                    e.bo7St = 2; // Staggered 2nd shot wind-up
                    e.bo7T = 0.24f;
                }
            }
            else if (e.bo7St == 2)
            {
                e.bo7T -= dt;
                sx = 0.92f; sy = 1.10f;
                if (e.bo7T <= 0f)
                {
                    Vector2 lead2 = _heroPos + _lastDir * 1.45f + new Vector2(Random.Range(-0.35f, 0.35f), Random.Range(-0.35f, 0.35f));
                    ClampToRoom(ref lead2, 12);
                    LaunchOilGlob7(e.pos, lead2, 0.58f, 1.30f, e.dmg * 0.85f, 0.74f, 2.4f, false);
                    bo7ImpLobs++;
                    HellordAudio.Play("enemy_hit", 1.24f);
                    e.bo7St = 3;
                    e.bo7T = 0.22f;
                }
            }
            else
            {
                e.bo7T -= dt;
                sx = 0.94f; sy = 1.06f;
                if (e.bo7T <= 0f)
                {
                    e.bo7St = 0;
                    e.bo7T = Random.Range(1.45f, 2.00f);
                }
            }

            if (Bz4Strip46(fr)) { if (e.bo7St == 0) Bz4Walk46(e, fr, e.pos - bz4P0, dirH, e.animT * 10f); else Bz4Face46(e, fr, dirH, e.animT * 10f, e.pos - bz4P0); } // HM-46 Berserk Batch 4 directional walk; HM-51 standing throw / recover holds frame 0
            e.tr.position = e.pos;
            e.tr.localScale = new Vector3(sx, sy, 1f);
            e.tr.rotation = Quaternion.Euler(0f, 0f, rotZ);
            e.sr.color = e.hitT > 0f ? Color.white : (e.bo7St == 1 ? new Color(1f, 0.88f, 0.62f, 1f) : Color.white);
            if (dH < e.radius + 0.34f) HurtHero(e.dmg * 0.65f, "oil_imp");
        }

        void UpdateVatHulk7(Enemy e, float dt)
        {
            var fr = BoilingOilArt7.VatHulk();
            if (fr == null || fr.Length == 0) return;
            e.sr.sprite = fr[0];
            Vector2 bz4P0 = e.pos; // HM-46 Berserk Batch 4

            Vector2 toH = _heroPos - e.pos;
            float dH = toH.magnitude;
            Vector2 dirH = dH > 0.05f ? toH / dH : Vector2.right;
            float sp = (e.freezeT > 0 || e.stun53 > 0 || e.stag1434 > 0) ? 0f
                : e.speed * (e.chillT > 0 ? EnemyChillMul1825 : 1f) * (e.slowT > 0 ? 1f - e.slowAmt : 1f);

            float sx = 1f, sy = 1f, rotZ = 0f;
            if (e.bo7St == 0)
            {
                // Heavy stalk toward hero
                e.pos += dirH * (sp * dt);
                ClampToRoom(ref e.pos, 14);
                KitClamp2155(ref e.pos, 16);
                float stompy = Mathf.Sin(e.animT * 6.5f);
                sx = 1f + stompy * 0.04f;
                sy = 1f - stompy * 0.04f;
                rotZ = stompy * 3f;
                e.sr.flipX = dirH.x < -0.05f;

                e.bo7T -= dt;
                if (e.bo7T <= 0f && dH < 6.4f && dH > 1.4f && sp > 0.01f)
                {
                    e.bo7St = 1; // HM-48: brisker cauldron-slam charge telegraph
                    e.bo7T = 0.44f;
                    e.bo7P = dirH;
                }
            }
            else if (e.bo7St == 1)
            {
                // Telegraph crouch + amber vat glow
                e.bo7T -= dt;
                float u = 1f - Mathf.Clamp01(e.bo7T / 0.44f);
                sx = 1f + u * 0.16f;
                sy = 1f - u * 0.16f;
                e.sr.flipX = e.bo7P.x < -0.05f;
                if (e.bo7T <= 0f)
                {
                    e.bo7St = 2; // Short burst charge (~0.45s)
                    e.bo7T = 0.44f;
                    bo7HulkCharges++;
                    HellordAudio.Play("enemy_hit", 0.78f);
                }
            }
            else if (e.bo7St == 2)
            {
                // Burst charge forward
                e.bo7T -= dt;
                Vector2 next = e.pos + e.bo7P * (7.2f * dt);
                Vector2 clamped = next;
                ClampToRoom(ref clamped, 14);
                KitClamp2155(ref clamped, 16);
                bool hitWall = (clamped - next).sqrMagnitude > 0.01f;
                e.pos = clamped;
                sx = 1.12f; sy = 0.90f;
                rotZ = (e.bo7P.x < 0f ? 8f : -8f);

                if (e.bo7T <= 0f || hitWall || dH < e.radius + 0.55f)
                {
                    // Impact splash: compact 6-droplet amber oil ring + sizzling puddle
                    SpawnOilSplash7(e.pos, 0.25f, 1.05f);
                    SpawnOilPuddle7(e.pos, 0.92f, 2.8f, e.dmg * 0.55f);
                    float baseAng = Random.Range(0f, 60f);
                    for (int k = 0; k < 6; k++)
                    {
                        Vector2 d = Rot49(Vector2.right, baseAng + k * 60f);
                        FireOilDrop7(e.pos + d * 0.35f, d, 3.85f, 0.21f, e.dmg * 0.85f, false, 2.4f);
                    }
                    HellordAudio.Play("enemy_hit", 0.85f);
                    e.bo7St = 3; // Recovery breath
                    e.bo7T = 0.65f;
                }
            }
            else
            {
                // Post-charge recovery
                e.bo7T -= dt;
                sx = 1.04f; sy = 0.96f;
                if (e.bo7T <= 0f)
                {
                    e.bo7St = 0;
                    e.bo7T = Random.Range(2.1f, 2.8f);
                }
            }

            if (Bz4Strip46(fr)) { if (e.bo7St == 2) Bz4Face46(e, fr, e.bo7P, e.animT * 12f, e.pos - bz4P0); else Bz4Walk46(e, fr, e.pos - bz4P0, e.bo7St == 1 ? e.bo7P : dirH, e.animT * 8f); } // HM-46 Berserk Batch 4 directional walk
            e.tr.position = e.pos;
            e.tr.localScale = new Vector3(sx, sy, 1f);
            e.tr.rotation = Quaternion.Euler(0f, 0f, rotZ);
            e.sr.color = e.hitT > 0f ? Color.white : (e.bo7St == 1 ? new Color(1f, 0.82f, 0.48f, 1f) : Color.white);
            if (dH < e.radius + 0.38f) HurtHero(e.dmg * (e.bo7St == 2 ? 1.0f : 0.72f), "vat_hulk");
        }

        bool DeathBoilingOilDemon7(Enemy e, float dt)
        {
            if (e.bo7 != 1 && e.bo7 != 2) return false;
            if (Bz4Death46(e, dt)) return true; // HM-46 Berserk Batch 4: 8-frame gore death 16-23
            e.deathT += dt;
            float p = Mathf.Clamp01(e.deathT / 0.28f);
            e.sr.color = new Color(1f, 0.75f, 0.32f, 1f - p);
            e.tr.localScale = Vector3.one * (1f - 0.3f * p);
            if (p >= 1f)
            {
                e.dying = false;
                e.bo7 = 0;
                e.sr.gameObject.SetActive(false);
                e.tr.localScale = Vector3.one;
                e.tr.rotation = Quaternion.identity;
                e.sr.color = Color.white;
            }
            return true;
        }
    }
}
