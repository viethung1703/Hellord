using PixelFXPack;
using System.Collections.Generic;
using UnityEngine;

// HM-59 v9: High-contrast Judge Cui (Floor 9) skill visuals & mechanics.
// Replaces dark muddy ink sprites with luminous Endesga 32 pixel art + PixelFXPack bursts/cleaves/shatters:
//   0. Crimson Verdict Cross-Slash (Brush Execution): bright vermilion-gold brush flare + ReactionFX crimson cleave +
//      fast 2-beat (P1) / 3-beat (P2) razor-sharp white/gold/vermilion slash wave combos with live ember trails.
//   1. Death Sentence — Falling Execution Blades (Book of Life & Death): aerial glowing spectral Jian blades materialize
//      high in the air above target spots (ZERO floor warnings!), tremble overhead, and slam down sequentially with
//      explosive crimson-gold shockwave rings + PixelFXPack sparks & shatter bursts.
//   2. Talisman Decree: tightened 1-of-4 move with golden book flare (never back-to-back).
//   3. Soul-Shackle Judgment Sweep: rotating 4-arm (P1) / 6-arm (P2) ghostly jade-cyan spectral chain cross with
//      spinning soul-lantern anchor heads and an outward shatter + soul-shard finale.
namespace Hellord
{
    public partial class HellordGame
    {
        const int JcStRibbon = 4;

        // ---------------- Crisp Endesga 32 v9 Strip Loaders ----------------
        static readonly Dictionary<string, Sprite[]> _jc59Cache = new Dictionary<string, Sprite[]>();
        static Sprite[] Jc59Strip(string name, int frames, Vector2 pivot)
        {
            if (_jc59Cache.TryGetValue(name, out var cached)) return cached;
            var tex = Resources.Load<Texture2D>(YamaArt9.Dir + name);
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
                    arr[i].name = name + "_" + i;
                }
            }
            _jc59Cache[name] = arr;
            return arr;
        }

        static Sprite[] Jc9CrimsonSlash() => Jc59Strip("cui9v9_crimson_slash_6f", 6, new Vector2(0.55f, 0.50f));
        static Sprite[] Jc9JudgeBlade()   => Jc59Strip("cui9v9_judge_blade_6f",   6, new Vector2(0.50f, 0.08f));
        static Sprite[] Jc9ImpactRing()   => Jc59Strip("cui9v9_impact_ring_6f",   6, new Vector2(0.50f, 0.36f));
        static Sprite[] Jc9JadeChain()    => Jc59Strip("cui9v9_jade_chain_4f",    4, new Vector2(0.50f, 0.50f));
        static Sprite[] Jc9JadeAnchor()   => Jc59Strip("cui9v9_jade_anchor_4f",   4, new Vector2(0.50f, 0.50f));
        static Sprite[] Jc9CastFlare()    => Jc59Strip("cui9v9_cast_flare_4f",    4, new Vector2(0.50f, 0.50f));

        // ---------------- PixelFXPack Burst Presets ----------------
        static PixelBurstSettings _cui9CrimsonBurst, _cui9CrimsonTrail, _cui9GoldBurst, _cui9JadeBurst, _cui9JadeTrail;
        static readonly Color32 Cui9ColCrimson = new Color32(255, 72, 64, 255);
        static readonly Color32 Cui9ColGold    = new Color32(254, 210, 78, 255);
        static readonly Color32 Cui9ColJade    = new Color32(64, 240, 255, 255);

        static Gradient Cui9Grad(Color a, Color b, Color c)
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(a, 0f), new GradientColorKey(b, 0.48f), new GradientColorKey(c, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.72f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        static PixelBurstSettings Cui9CrimsonBurst() => _cui9CrimsonBurst ?? (_cui9CrimsonBurst = new PixelBurstSettings
        {
            count = 22, speed = new Vector2(3.2f, 9.5f), lifetime = new Vector2(0.16f, 0.36f), drag = 5.5f,
            sizePixels = new Vector2Int(1, 3), colorSteps = 4, additive = true,
            colorOverLife = Cui9Grad(Color.white, new Color32(254, 231, 97, 255), new Color32(228, 59, 68, 255))
        });

        static PixelBurstSettings Cui9CrimsonTrail() => _cui9CrimsonTrail ?? (_cui9CrimsonTrail = new PixelBurstSettings
        {
            count = 4, speed = new Vector2(0.8f, 2.8f), lifetime = new Vector2(0.12f, 0.24f), drag = 4.0f,
            sizePixels = new Vector2Int(1, 2), colorSteps = 3, additive = true,
            colorOverLife = Cui9Grad(new Color32(254, 231, 97, 255), new Color32(247, 118, 34, 255), new Color32(228, 59, 68, 255))
        });

        static PixelBurstSettings Cui9GoldBurst() => _cui9GoldBurst ?? (_cui9GoldBurst = new PixelBurstSettings
        {
            count = 28, speed = new Vector2(2.8f, 9.2f), lifetime = new Vector2(0.18f, 0.42f), drag = 4.8f,
            sizePixels = new Vector2Int(1, 3), colorSteps = 4, additive = true,
            colorOverLife = Cui9Grad(Color.white, new Color32(254, 231, 97, 255), new Color32(247, 118, 34, 255))
        });

        static PixelBurstSettings Cui9JadeBurst() => _cui9JadeBurst ?? (_cui9JadeBurst = new PixelBurstSettings
        {
            count = 24, speed = new Vector2(2.6f, 8.6f), lifetime = new Vector2(0.18f, 0.40f), drag = 4.5f,
            sizePixels = new Vector2Int(1, 3), colorSteps = 4, additive = true,
            colorOverLife = Cui9Grad(Color.white, new Color32(44, 232, 245, 255), new Color32(0, 149, 233, 255))
        });

        static PixelBurstSettings Cui9JadeTrail() => _cui9JadeTrail ?? (_cui9JadeTrail = new PixelBurstSettings
        {
            count = 2, speed = new Vector2(0.5f, 2.0f), lifetime = new Vector2(0.12f, 0.24f), drag = 3.5f,
            sizePixels = new Vector2Int(1, 2), colorSteps = 3, additive = true,
            colorOverLife = Cui9Grad(Color.white, new Color32(44, 232, 245, 255), new Color32(18, 78, 137, 255))
        });

        // ---------------- Cast Points & Flare Overlay ----------------
        SpriteRenderer _jc59FlareSr;

        Vector2 CuiBrushTip59() => DiyuBossB3Active55() ? DiyuBossB3CuiBrushTip55() : _boss.pos + Vector2.up * 1.45f;
        Vector2 CuiBookPos59()  => DiyuBossB3Active55() ? DiyuBossB3CuiBook55(false) : _boss.pos + Vector2.up * 1.85f;
        Vector2 CuiCenter59()   => _boss.pos + Vector2.up * 0.95f;

        void CuiCastFlare59(Vector2 pos, float t, bool on, Color tint, float scale = 1.25f)
        {
            var fr = Jc9CastFlare();
            if (!on || !BossAlive || fr == null || fr.Length == 0)
            {
                if (_jc59FlareSr != null) _jc59FlareSr.enabled = false;
                return;
            }
            if (_jc59FlareSr == null) _jc59FlareSr = NewSR("jc9v9_cast_flare", transform, fr[0], YSort(_boss.pos.y) + 8);
            _jc59FlareSr.enabled = true;
            float tt = Mathf.Max(0f, t);
            _jc59FlareSr.sprite = fr[Mathf.FloorToInt(tt * 14f) % fr.Length];
            _jc59FlareSr.transform.position = new Vector3(pos.x, pos.y, 0f);
            _jc59FlareSr.transform.localRotation = Quaternion.Euler(0f, 0f, t * 140f);
            _jc59FlareSr.transform.localScale = Vector3.one * scale;
            _jc59FlareSr.color = tint;
            _jc59FlareSr.sortingOrder = YSort(_boss.pos.y) + 8;
        }

        // ---------------- Skill 0: Crimson Verdict Cross-Slash Waves ----------------
        class CrimsonSlashWave59
        {
            public SpriteRenderer sr;
            public Vector2 pos, vel;
            public float t, life, scale, dmg, trailT;
            public bool hit;
        }
        readonly List<CrimsonSlashWave59> _jc59Waves = new List<CrimsonSlashWave59>();

        void SpawnCrimsonWave59(Vector2 pos, Vector2 dir, float angleOff, float speed, float scale, float dmgMul = 1.0f)
        {
            var fr = Jc9CrimsonSlash();
            if (fr == null || fr.Length == 0) return;
            Vector2 d = Rot49(dir, angleOff).normalized;
            var sr = NewSR("jc9v9_crimson_slash", transform, fr[0], YSort(pos.y) + 6);
            sr.transform.position = new Vector3(pos.x, pos.y, 0f);
            sr.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            sr.transform.localScale = Vector3.one * scale;
            sr.color = Color.white;
            _jc59Waves.Add(new CrimsonSlashWave59
            {
                sr = sr, pos = pos, vel = d * speed, t = 0f, life = 1.85f, scale = scale,
                dmg = CuiDmg9(dmgMul), trailT = 0f, hit = false
            });
        }

        void LaunchCrimsonSlashCombo59(int beatIdx)
        {
            Vector2 tip = CuiBrushTip59();
            Vector2 start = tip + _jc9AimDir * 0.40f;
            float aimDeg = Mathf.Atan2(_jc9AimDir.y, _jc9AimDir.x) * Mathf.Rad2Deg;

            // Instant PixelFXPack blazing vermilion brush-cleave arc + sparks off the brush tip
            ReactionFX.FrostCleave(tip, aimDeg, 52f, 132f, 0.22f, (beatIdx & 1) == 0, null, Cui9ColCrimson, YSort(_boss.pos.y) + 6);
            PixelParticles.Burst(Cui9CrimsonBurst(), tip);

            if (beatIdx == 0)
            {
                // Beat 1: wide 3-way blazing crimson slash fan
                float spread = _phase2 ? 28f : 24f;
                float spd = _phase2 ? 11.4f : 10.4f;
                SpawnCrimsonWave59(start, _jc9AimDir, -spread, spd, 1.18f, 0.96f);
                SpawnCrimsonWave59(start, _jc9AimDir, 0f, spd + 0.8f, 1.32f, 1.05f);
                SpawnCrimsonWave59(start, _jc9AimDir, spread, spd, 1.18f, 0.96f);
            }
            else if (beatIdx == 1)
            {
                // Beat 2: fast twin cross-slash carving straight down the hero's lane
                float spd = _phase2 ? 12.8f : 11.8f;
                SpawnCrimsonWave59(start, _jc9AimDir, -10.5f, spd, 1.28f, 1.02f);
                SpawnCrimsonWave59(start, _jc9AimDir, 10.5f, spd, 1.28f, 1.02f);
            }
            else
            {
                // Beat 3 (Phase 2 finisher): giant center Verdict Execution wave flanked by outer arcs
                SpawnCrimsonWave59(start, _jc9AimDir, 0f, 13.4f, 1.52f, 1.18f);
                SpawnCrimsonWave59(start, _jc9AimDir, -34f, 11.2f, 1.16f, 0.95f);
                SpawnCrimsonWave59(start, _jc9AimDir, 34f, 11.2f, 1.16f, 0.95f);
            }
        }

        void UpdateCrimsonWaves59(float dt)
        {
            var fr = Jc9CrimsonSlash();
            Arena2239(out var lo, out var hi);
            for (int i = _jc59Waves.Count - 1; i >= 0; i--)
            {
                var w = _jc59Waves[i];
                w.t += dt;
                w.pos += w.vel * dt;
                w.trailT += dt;
                bool outArena = w.pos.x < lo.x - 0.6f || w.pos.x > hi.x + 0.6f || w.pos.y < lo.y - 0.6f || w.pos.y > hi.y + 0.6f;
                if (w.sr == null || fr == null || w.t >= w.life || outArena)
                {
                    if (outArena) PixelParticles.Burst(Cui9CrimsonTrail(), w.pos);
                    if (w.sr != null) Destroy(w.sr.gameObject);
                    _jc59Waves.RemoveAt(i);
                    continue;
                }
                if (w.trailT >= 0.065f)
                {
                    w.trailT = 0f;
                    PixelParticles.Burst(Cui9CrimsonTrail(), w.pos);
                }
                w.sr.sprite = fr[Mathf.FloorToInt(w.t * 16f) % fr.Length];
                w.sr.transform.position = new Vector3(w.pos.x, w.pos.y, 0f);
                w.sr.sortingOrder = YSort(w.pos.y) + 6;
                float fade = w.t > w.life - 0.22f ? Mathf.Clamp01((w.life - w.t) / 0.22f) : 1f;
                w.sr.color = new Color(1f, 1f, 1f, fade);
                float hitR = 0.78f * w.scale;
                if (!w.hit && mode == Mode.Play && (_heroPos - w.pos).sqrMagnitude <= hitR * hitR)
                {
                    w.hit = true;
                    HurtHero(w.dmg, "cui_crimson_slash");
                    PixelParticles.Burst(Cui9CrimsonBurst(), w.pos);
                    ScreenShake.Add(1.1f, 0.10f);
                }
            }
        }

        // ---------------- Skill 3: Soul-Shackle Judgment Sweep (Rotating Jade-Cyan Chain Cross) ----------------
        class SoulShackleCross59
        {
            public int arms;
            public int linksPerArm;
            public float t, dur, baseDeg, degPerSec, hitCd, sparkT;
            public SpriteRenderer[,] links;
            public SpriteRenderer[] anchors;
        }
        SoulShackleCross59 _jc59Shackle;
        int _jc59ShackleSign = 1;

        class JadeShard59
        {
            public SpriteRenderer sr;
            public Vector2 pos, vel;
            public float t, life, dmg, trailT;
            public bool hit;
        }
        readonly List<JadeShard59> _jc59Shards = new List<JadeShard59>();

        void StartCuiRibbon59()
        {
            _jc9St = JcStRibbon;
            _jc9Sub = 0;
            _jc9SubT = 0.46f;
            jc9LastMove = "soul_shackle_sweep";
            bp2239Last = "cui_shackle";
            PixelParticles.Burst(Cui9JadeBurst(), CuiBookPos59());
            HellordAudio.Play("enemy_hit", 0.90f);
        }

        void DestroySoulShackle59()
        {
            if (_jc59Shackle == null) return;
            if (_jc59Shackle.links != null)
            {
                for (int a = 0; a < _jc59Shackle.arms; a++)
                    for (int q = 0; q < _jc59Shackle.linksPerArm; q++)
                        if (_jc59Shackle.links[a, q] != null) Destroy(_jc59Shackle.links[a, q].gameObject);
            }
            if (_jc59Shackle.anchors != null)
            {
                for (int a = 0; a < _jc59Shackle.arms; a++)
                    if (_jc59Shackle.anchors[a] != null) Destroy(_jc59Shackle.anchors[a].gameObject);
            }
            _jc59Shackle = null;
        }

        void LaunchSoulShackle59()
        {
            DestroySoulShackle59();
            var chainFr = Jc9JadeChain();
            var ancFr = Jc9JadeAnchor();
            if (chainFr == null || chainFr.Length == 0 || ancFr == null || ancFr.Length == 0) return;

            int arms = _phase2 ? 6 : 4;
            const int linksPerArm = 5;
            Vector2 toH = _heroPos - CuiCenter59();
            float aimDeg = toH.sqrMagnitude > 0.01f ? Mathf.Atan2(toH.y, toH.x) * Mathf.Rad2Deg : 0f;
            // Start offset halfway between arms so the player isn't insta-hit on frame 0 and gets a clean dodge lane!
            float offsetDeg = (360f / arms) * 0.5f;
            _jc59ShackleSign = -_jc59ShackleSign;

            var sh = new SoulShackleCross59
            {
                arms = arms,
                linksPerArm = linksPerArm,
                t = 0f,
                dur = _phase2 ? 2.65f : 2.25f,
                baseDeg = aimDeg + offsetDeg,
                degPerSec = (_phase2 ? 62f : 52f) * _jc59ShackleSign,
                hitCd = 0f,
                sparkT = 0f,
                links = new SpriteRenderer[arms, linksPerArm],
                anchors = new SpriteRenderer[arms]
            };

            Vector2 c = CuiCenter59();
            for (int a = 0; a < arms; a++)
            {
                for (int q = 0; q < linksPerArm; q++)
                {
                    var sr = NewSR("jc9v9_jade_link", transform, chainFr[0], YSort(c.y) + 5);
                    sr.color = Color.white;
                    sh.links[a, q] = sr;
                }
                var asr = NewSR("jc9v9_jade_anchor", transform, ancFr[0], YSort(c.y) + 6);
                asr.color = Color.white;
                sh.anchors[a] = asr;
            }
            _jc59Shackle = sh;

            PixelParticles.Burst(Cui9JadeBurst(), c);
            ScreenShake.Add(1.4f, 0.16f);
            HellordAudio.Play("boss_roar", 1.18f);
        }

        void SpawnJadeShard59(Vector2 pos, Vector2 dir)
        {
            var fr = Jc9JadeAnchor();
            if (fr == null || fr.Length == 0) return;
            var sr = NewSR("jc9v9_jade_shard", transform, fr[0], YSort(pos.y) + 6);
            sr.transform.position = new Vector3(pos.x, pos.y, 0f);
            sr.transform.localScale = Vector3.one * 0.92f;
            sr.color = Color.white;
            _jc59Shards.Add(new JadeShard59
            {
                sr = sr, pos = pos, vel = dir.normalized * (_phase2 ? 10.8f : 9.6f),
                t = 0f, life = 1.65f, dmg = CuiDmg9(0.92f), trailT = 0f, hit = false
            });
        }

        void UpdateSoulShackle59(float dt)
        {
            var sh = _jc59Shackle;
            if (sh == null) return;
            if (!BossAlive) { DestroySoulShackle59(); return; }

            var chainFr = Jc9JadeChain();
            var ancFr = Jc9JadeAnchor();
            sh.t += dt;
            sh.sparkT += dt;
            if (sh.hitCd > 0f) sh.hitCd -= dt;

            Vector2 center = CuiCenter59();
            float stepDeg = 360f / sh.arms;
            float curBase = sh.baseDeg + sh.degPerSec * sh.t;

            if (sh.t >= sh.dur)
            {
                // Dramatic shatter finale: each anchor head detonates into jade sparks + flings an outward soul-shard
                for (int a = 0; a < sh.arms; a++)
                {
                    float rad = (curBase + a * stepDeg) * Mathf.Deg2Rad;
                    Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                    Vector2 tip = center + dir * 6.55f;
                    ReactionFX.FrostShatter(tip, 6, 15f, Cui9ColJade, YSort(tip.y) + 7);
                    PixelParticles.Burst(Cui9JadeBurst(), tip);
                    SpawnJadeShard59(tip, dir);
                }
                ScreenShake.Add(1.5f, 0.14f);
                HellordAudio.Play("enemy_hit", 1.15f);
                DestroySoulShackle59();
                return;
            }

            // Rapid smooth whip-out extension over first 0.28 s
            float uExt = Mathf.Clamp01(sh.t / 0.28f);
            float ext = 1f - (1f - uExt) * (1f - uExt);
            bool emitSpark = sh.sparkT >= 0.08f;
            if (emitSpark) sh.sparkT = 0f;

            bool touched = false;
            int cf = Mathf.FloorToInt(sh.t * 12f);
            int af = Mathf.FloorToInt(sh.t * 16f);

            for (int a = 0; a < sh.arms; a++)
            {
                float deg = curBase + a * stepDeg;
                float rad = deg * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));

                for (int q = 0; q < sh.linksPerArm; q++)
                {
                    float r = (1.25f + q * 1.05f) * ext;
                    Vector2 p = center + dir * r;
                    var sr = sh.links[a, q];
                    if (sr == null) continue;
                    sr.sprite = chainFr[(cf + q) % chainFr.Length];
                    sr.transform.position = new Vector3(p.x, p.y, 0f);
                    sr.transform.localRotation = Quaternion.Euler(0f, 0f, deg + sh.t * 180f);
                    float pulse = 0.88f + 0.14f * Mathf.Sin(sh.t * 11f - q * 0.8f);
                    sr.transform.localScale = Vector3.one * (pulse * Mathf.Max(0.35f, ext));
                    sr.sortingOrder = YSort(p.y) + 5;
                    if (!touched && sh.hitCd <= 0f && uExt > 0.65f && mode == Mode.Play && (_heroPos - p).sqrMagnitude <= 0.46f * 0.46f)
                        touched = true;
                }

                Vector2 tip = center + dir * (6.55f * ext);
                var asr = sh.anchors[a];
                if (asr != null)
                {
                    asr.sprite = ancFr[(af + a) % ancFr.Length];
                    asr.transform.position = new Vector3(tip.x, tip.y, 0f);
                    asr.transform.localRotation = Quaternion.Euler(0f, 0f, -sh.t * 360f * _jc59ShackleSign);
                    asr.transform.localScale = Vector3.one * (1.20f * Mathf.Max(0.40f, ext));
                    asr.sortingOrder = YSort(tip.y) + 6;
                }
                if (emitSpark && (a == (cf % sh.arms)))
                    PixelParticles.Burst(Cui9JadeTrail(), tip);

                if (!touched && sh.hitCd <= 0f && uExt > 0.65f && mode == Mode.Play && (_heroPos - tip).sqrMagnitude <= 0.60f * 0.60f)
                    touched = true;
            }

            if (touched)
            {
                sh.hitCd = 0.65f;
                HurtHero(CuiDmg9(0.95f), "cui_soul_shackle");
                PixelParticles.Burst(Cui9JadeBurst(), _heroPos);
            }
        }

        void UpdateJadeShards59(float dt)
        {
            var fr = Jc9JadeAnchor();
            Arena2239(out var lo, out var hi);
            for (int i = _jc59Shards.Count - 1; i >= 0; i--)
            {
                var s = _jc59Shards[i];
                s.t += dt;
                s.pos += s.vel * dt;
                s.trailT += dt;
                bool outArena = s.pos.x < lo.x - 0.6f || s.pos.x > hi.x + 0.6f || s.pos.y < lo.y - 0.6f || s.pos.y > hi.y + 0.6f;
                if (s.sr == null || fr == null || s.t >= s.life || outArena)
                {
                    if (outArena) PixelParticles.Burst(Cui9JadeTrail(), s.pos);
                    if (s.sr != null) Destroy(s.sr.gameObject);
                    _jc59Shards.RemoveAt(i);
                    continue;
                }
                if (s.trailT >= 0.08f)
                {
                    s.trailT = 0f;
                    PixelParticles.Burst(Cui9JadeTrail(), s.pos);
                }
                s.sr.sprite = fr[Mathf.FloorToInt(s.t * 16f) % fr.Length];
                s.sr.transform.position = new Vector3(s.pos.x, s.pos.y, 0f);
                s.sr.transform.localRotation = Quaternion.Euler(0f, 0f, s.t * 420f);
                s.sr.sortingOrder = YSort(s.pos.y) + 6;
                if (!s.hit && mode == Mode.Play && (_heroPos - s.pos).sqrMagnitude <= 0.50f * 0.50f)
                {
                    s.hit = true;
                    HurtHero(s.dmg, "cui_jade_shard");
                    PixelParticles.Burst(Cui9JadeBurst(), s.pos);
                }
            }
        }

        void UpdateCuiRibbon59(float dt)
        {
            if (_jc9Sub == 0)
            {
                CuiCastFlare59(CuiBookPos59(), 0.46f - _jc9SubT, true, Cui9ColJade, 1.45f);
                _jc9SubT -= dt;
                if (_jc9SubT <= 0f)
                {
                    CuiCastFlare59(Vector2.zero, 0f, false, Color.white);
                    LaunchSoulShackle59();
                    _jc9Sub = 1;
                    _jc9SubT = _phase2 ? 2.75f : 2.35f;
                }
            }
            else
            {
                _jc9SubT -= dt;
                if (_jc9SubT <= 0f) EnterCuiCool9(0.24f);
            }
        }

        // ---------------- Cleanup & Per-Frame FX Pump ----------------
        void CleanupCui59()
        {
            foreach (var w in _jc59Waves) if (w.sr != null) Destroy(w.sr.gameObject);
            _jc59Waves.Clear();
            DestroySoulShackle59();
            foreach (var s in _jc59Shards) if (s.sr != null) Destroy(s.sr.gameObject);
            _jc59Shards.Clear();
            if (_jc59FlareSr != null) { Destroy(_jc59FlareSr.gameObject); _jc59FlareSr = null; }
        }

        void UpdateCuiFx59(float dt)
        {
            UpdateCrimsonWaves59(dt);
            UpdateSoulShackle59(dt);
            UpdateJadeShards59(dt);
            if (!BossAlive || _jc9St == JcStCool)
            {
                if (_jc59FlareSr != null) _jc59FlareSr.enabled = false;
            }
        }
    }
}
