using System.Collections.Generic;
using UnityEngine;

// Floor 9: Ten-Kings Judgement Hall (阎罗殿外庭)
// - Art loader for MoneyMaker's Version B palace hall room kit (weathered black-marble flagstones + crimson pillars +
//   flush y=29 North door), high-contrast v2 PixelLab enemies, Option 1 Judge Cui animations, and bespoke Vermilion
//   Brush / Ink-Seal / Talisman FX in Resources/HellordArt/Floor9JudgementHall/ (native 1x, 16 PPU, Point filter,
//   Endesga 32, Color.white).
// - Two distinct Floor 9 demons (~48% in normal fight rooms alongside core demons, 100% in Floor 9 boss room):
//     1. Underworld Talisman-Scribe (enemy_scroll_clerk.png, 40x40): keeps mid-range and fires fluttering
//        cui_talisman_proj_6f talisman bolts (rotated to velocity, 12 fps, cui_ink_burst_5f on impact).
//     2. Yama Iron-Mask Bailiff (enemy_halberd_bailiff.png, 44x44): sturdy melee bruiser that closes in and performs
//        a brief telegraphed halberd lunge slash.
namespace Hellord
{
    public static class YamaArt9
    {
        public const string Dir = "HellordArt/Floor9JudgementHall/";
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

        // High-contrast v2 PixelLab court enemies (feet at y=38 on 40x40, y=42 on 44x44)
        public static Sprite[] ScrollClerk() => SlicePath(Dir + "enemy_scroll_clerk", 24, new Vector2(18f / 36f, (40f - 38f) / 40f)); // HM-46 Berserk Batch 5: 24-frame strip (walk S/E/N/W 0-15, gore death 16-23), feet pivot (18, 38)
        public static Sprite[] HalberdBailiff() => SlicePath(Dir + "enemy_halberd_bailiff", 24, new Vector2(22f / 44f, (46f - 44f) / 46f)); // HM-46 Berserk Batch 5: 24-frame strip, feet pivot (22, 44)

        // Judge Cui (Option 1, VH pick Dec 23 2026): PixelLab 64x64 strips, feet baseline locked to y=62 from top
        // (= 1 px above cell bottom). Pivot sits on that baseline so every frame shares one ground line with 0 jitter.
        static readonly Vector2 CuiPivot9 = new Vector2(32f / 64f, 1f / 64f);
        public static Sprite[] CuiIdle() => SlicePath(Dir + "boss_cui_idle_4f", 4, CuiPivot9);
        public static Sprite[] CuiWalk() => SlicePath(Dir + "boss_cui_walk_6f", 6, CuiPivot9);
        public static Sprite[] CuiBrush() => SlicePath(Dir + "boss_cui_brush_6f", 6, CuiPivot9);
        public static Sprite[] CuiCast() => SlicePath(Dir + "boss_cui_cast_6f", 6, CuiPivot9);
        public static Sprite[] CuiHurt() => SlicePath(Dir + "boss_cui_hurt_2f", 2, CuiPivot9);
        public static Sprite[] CuiDeath() => SlicePath(Dir + "boss_cui_death_6f", 6, CuiPivot9);

        // Bespoke MoneyMaker Vermilion Brush, Ink-Seal & Talisman FX (Dec 23 2026), Endesga 32, drawn at Color.white
        public static Sprite[] BrushSlash() => SlicePath(Dir + "cui_brush_slash_6f", 6, new Vector2(0.25f, 0.50f)); // +X facing
        public static Sprite[] SealTell() => SlicePath(Dir + "cui_seal_tell_6f", 6, new Vector2(0.50f, 0.50f));
        public static Sprite[] SealBurst() => SlicePath(Dir + "cui_seal_burst_6f", 6, new Vector2(0.50f, 0.185f)); // 64x72, base pivot
        public static Sprite[] TalismanProj() => SlicePath(Dir + "cui_talisman_proj_6f", 6, new Vector2(0.60f, 0.50f)); // +X facing
        public static Sprite[] InkBurst() => SlicePath(Dir + "cui_ink_burst_5f", 5, new Vector2(0.50f, 0.50f));
    }

    public partial class HellordGame
    {
        public bool JudgementHall9 => floorMode && ThemeSlot53 == 8;

        // ---------------- Floor 9 Telemetry ----------------
        public int jh9ScribesSpawned, jh9ScribeShots, jh9BailiffsSpawned, jh9BailiffLunges, jh9BurstsSpawned;
        int _jh9SpawnToggle;

        // ---------------- One-Shot Ink Bursts (cui_ink_burst_5f @ 14 fps) ----------------
        class InkBurst9
        {
            public SpriteRenderer sr;
            public Sprite[] fr;
            public float t, fps;
        }
        readonly List<InkBurst9> _jh9Bursts = new List<InkBurst9>();

        // ---------------- Tracked Talisman Projectiles (burst on hit/expire) ----------------
        class TalismanBolt9
        {
            public EB49 b;
            public Vector2 lastPos;
        }
        readonly List<TalismanBolt9> _jh9Talismans = new List<TalismanBolt9>();

        void ClearJudgementHallRoom9()
        {
            foreach (var b in _jh9Bursts) if (b.sr != null) Destroy(b.sr.gameObject);
            _jh9Bursts.Clear();
            _jh9Talismans.Clear();
        }

        void OnJudgementHallRoomEnter9(FloorRoom r)
        {
            ClearJudgementHallRoom9();
        }

        // ---------------- Shared Judgement Hall FX & Talisman Helpers ----------------
        void SpawnInkBurst9(Vector2 pos, float yOff = 0.25f, float scale = 0.94f)
        {
            var fr = YamaArt9.InkBurst();
            if (fr == null || fr.Length == 0) return;
            var sr = NewSR("jh9_ink_burst", transform, fr[0], YSort(pos.y) + 5);
            sr.transform.position = new Vector3(pos.x, pos.y + yOff, 0f);
            sr.transform.localScale = Vector3.one * scale;
            sr.color = Color.white;
            _jh9Bursts.Add(new InkBurst9 { sr = sr, fr = fr, t = 0f, fps = 14f });
            jh9BurstsSpawned++;
        }

        EB49 FireTalisman9(Vector2 pos, Vector2 dir, float speed, float radius, float dmg, bool fromBoss, float life = 4.6f)
        {
            if (dir.sqrMagnitude < 1e-5f) dir = Vector2.right;
            dir.Normalize();
            var b = Fire49(pos, dir * speed, radius, dmg, E32(0xe43b44), "talisman_proj");
            if (b == null) return null;
            b.boss2239 = fromBoss;
            b.life = Mathf.Max(b.life, life);
            b.v = dir * speed;
            b.drag1998 = 0f;
            var strip = YamaArt9.TalismanProj();
            if (strip != null && strip.Length > 0 && b.sr != null)
            {
                b.own1998 = true;
                b.wsFr2239 = strip;
                b.wsAge2239 = 0f;
                b.lanceRot2294 = true;
                b.sr.sprite = strip[0];
                b.sr.color = Color.white;
                if (b.core != null) b.core.enabled = false;
                b.sr.transform.localScale = Vector3.one * (fromBoss ? 1.00f : 0.90f);
                AimLance2294(b);
            }
            _jh9Talismans.Add(new TalismanBolt9 { b = b, lastPos = pos });
            return b;
        }

        void UpdateJudgementHallRoom9(float dt, FloorRoom r)
        {
            // 1. Track talisman projectiles for impact ink bursts
            for (int i = _jh9Talismans.Count - 1; i >= 0; i--)
            {
                var w = _jh9Talismans[i];
                if (w.b == null || !w.b.alive)
                {
                    SpawnInkBurst9(w.lastPos, 0.42f, 0.84f);
                    _jh9Talismans.RemoveAt(i);
                    continue;
                }
                w.lastPos = w.b.p;
            }

            // 2. Update one-shot ink impact bursts
            for (int i = _jh9Bursts.Count - 1; i >= 0; i--)
            {
                var s = _jh9Bursts[i];
                s.t += dt;
                if (s.sr == null || s.fr == null || s.fr.Length == 0) { _jh9Bursts.RemoveAt(i); continue; }
                int f = Mathf.FloorToInt(s.t * s.fps);
                if (f >= s.fr.Length) { Destroy(s.sr.gameObject); _jh9Bursts.RemoveAt(i); continue; }
                s.sr.sprite = s.fr[f];
            }
        }

        // ---------------- Floor 9 Demons: Underworld Talisman-Scribe & Yama Iron-Mask Bailiff ----------------
        void MaybeConvertToJudgementDemon9(Enemy e)
        {
            if (!JudgementHall9 || e == null || e.boss || e.nest || e.elite) return;
            bool bossRoom9 = Cur != null && Cur.type == RoomType.Boss;
            if (Cur == null || (!bossRoom9 && !IsFightRoomType5(Cur.type))) return;
            if (e.type == EType.Splitter || e.type == EType.SplitChild) return;
            // ~48% Floor 9 demons alongside core demons in normal rooms; 100% in Floor 9 boss room
            if (!bossRoom9 && Random.value > 0.48f) return;

            var TT = HellordTuning.I;
            int fl = FloorIdx;
            bool makeBailiff = bossRoom9 || (((_jh9SpawnToggle++) & 1) == 1); // HM-59 v9: melee Bailiffs in Floor 9 boss room so yellow talismans belong to Judge Cui
            var fr = makeBailiff ? YamaArt9.HalberdBailiff() : YamaArt9.ScrollClerk();
            if (fr == null || fr.Length == 0) return;

            e.jh9 = (byte)(makeBailiff ? 2 : 1);
            e.jh9St = 0;
            e.jh9T = Random.Range(0.40f, 0.85f);
            e.jh9P = e.pos;
            e.frames = fr;
            e.sr.sprite = fr[0];
            e.tr.localScale = Vector3.one;
            e.sr.color = Color.white;
            e.tr.rotation = Quaternion.identity;

            float hpScale = 1f + TT.floorEnemyHpGrowth * fl;
            float dmgScale = 1f + TT.floorEnemyDmgGrowth * fl;
            if (makeBailiff)
            {
                e.maxHp = e.hp = 68f * hpScale;
                e.speed = 2.10f;
                e.radius = 0.58f;
                e.hitY = 0.66f;
                e.dmg = 11.0f * dmgScale;
                e.xp = 5;
                jh9BailiffsSpawned++;
            }
            else
            {
                e.maxHp = e.hp = 46f * hpScale;
                e.speed = 2.35f;
                e.radius = 0.50f;
                e.hitY = 0.58f;
                e.dmg = 9.0f * dmgScale;
                e.xp = 4;
                jh9ScribesSpawned++;
            }
        }

        void UpdateJudgementDemon9(Enemy e, float dt)
        {
            e.hitT -= dt;
            e.animT += dt;
            if (e.jh9 == 1) UpdateTalismanScribe9(e, dt);
            else if (e.jh9 == 2) UpdateHalberdBailiff9(e, dt);
        }

        void UpdateTalismanScribe9(Enemy e, float dt)
        {
            var fr = YamaArt9.ScrollClerk();
            if (fr == null || fr.Length == 0) return;
            e.sr.sprite = fr[0];
            Vector2 bz5P0 = e.pos; // HM-46 Berserk Batch 5

            Vector2 toH = _heroPos - e.pos;
            float dH = toH.magnitude;
            Vector2 dirH = dH > 0.05f ? toH / dH : Vector2.right;
            float sp = (e.freezeT > 0 || e.stun53 > 0 || e.stag1434 > 0) ? 0f
                : e.speed * (e.chillT > 0 ? EnemyChillMul1825 : 1f) * (e.slowT > 0 ? 1f - e.slowAmt : 1f);

            float sx = 1f, sy = 1f, rotZ = 0f;
            if (e.jh9St == 0)
            {
                // Mid-range scroll caster: hold 4.2..6.6 u and drift laterally
                Vector2 move = Vector2.zero;
                if (dH > 6.6f) move = dirH;
                else if (dH < 4.0f) move = -dirH * 0.78f;
                else move = new Vector2(-dirH.y, dirH.x) * ((e.id & 1) == 0 ? 0.68f : -0.68f);

                e.pos += move * (sp * dt);
                ClampToRoom(ref e.pos, 12);
                KitClamp2155(ref e.pos, 14);
                float bob = Mathf.Sin(e.animT * 7.0f);
                sx = 1f + bob * 0.04f;
                sy = 1f - bob * 0.04f;
                rotZ = bob * 3.0f;

                e.jh9T -= dt;
                if (e.jh9T <= 0f && dH < 10.8f && sp > 0f)
                {
                    e.jh9St = 1;
                    e.jh9T = 0.45f; // scroll-raise wind-up
                    e.jh9P = dirH;
                }
            }
            else if (e.jh9St == 1)
            {
                float p = 1f - Mathf.Clamp01(e.jh9T / 0.45f);
                sx = 1f - p * 0.08f;
                sy = 1f + p * 0.14f;
                e.jh9T -= dt;
                if (e.jh9T <= 0f)
                {
                    // HM-48: 3-talisman fan decree (-18, 0, +18 deg)
                    Vector2 aim = dH > 0.05f ? toH / dH : e.jh9P;
                    for (int k = -1; k <= 1; k++)
                    {
                        Vector2 td = Rot49(aim, k * 18f).normalized;
                        FireTalisman9(e.pos + td * 0.48f, td, 4.45f, 0.20f, e.dmg * 0.80f, false, 4.0f);
                    }
                    SpawnInkBurst9(e.pos + aim * 0.48f, 0.45f, 0.78f);
                    jh9ScribeShots++;
                    HellordAudio.Play("enemy_hit", 1.12f);
                    e.jh9St = 2;
                    e.jh9T = 0.34f;
                }
            }
            else
            {
                e.jh9T -= dt;
                if (e.jh9T <= 0f)
                {
                    e.jh9St = 0;
                    e.jh9T = Random.Range(1.35f, 1.90f);
                }
            }

            if (Bz5Strip46(fr)) Bz5Walk46(e, fr, e.pos - bz5P0, dirH, e.animT * 9f); // HM-46 Berserk Batch 5 directional walk
            e.tr.position = new Vector3(e.pos.x, e.pos.y, 0f);
            e.tr.localScale = new Vector3(sx, sy, 1f);
            e.tr.rotation = Quaternion.Euler(0f, 0f, rotZ);
            e.sr.flipX = toH.x < 0f && !Bz5Strip46(fr); // HM-46 Berserk Batch 5: west is its own row, no flip
            e.sr.sortingOrder = YSort(e.pos.y);
            e.sr.color = Color.white;

            if ((_heroPos - e.pos).sqrMagnitude < (e.radius + 0.38f) * (e.radius + 0.38f))
                HurtHero(e.dmg * 0.70f, "talisman_scribe");
        }

        void UpdateHalberdBailiff9(Enemy e, float dt)
        {
            var fr = YamaArt9.HalberdBailiff();
            if (fr == null || fr.Length == 0) return;
            e.sr.sprite = fr[0];
            Vector2 bz5P0 = e.pos; // HM-46 Berserk Batch 5

            Vector2 toH = _heroPos - e.pos;
            float dH = toH.magnitude;
            Vector2 dirH = dH > 0.05f ? toH / dH : Vector2.right;
            float sp = (e.freezeT > 0 || e.stun53 > 0 || e.stag1434 > 0) ? 0f
                : e.speed * (e.chillT > 0 ? EnemyChillMul1825 : 1f) * (e.slowT > 0 ? 1f - e.slowAmt : 1f);

            float sx = 1f, sy = 1f, rotZ = 0f;
            if (e.jh9St == 0)
            {
                // Steady marching advance toward player
                e.pos += dirH * (sp * dt);
                ClampToRoom(ref e.pos, 12);
                KitClamp2155(ref e.pos, 14);
                float march = Mathf.Sin(e.animT * 8.0f);
                sx = 1f + march * 0.04f;
                sy = 1f - march * 0.04f;
                rotZ = march * 2.8f;

                e.jh9T -= dt;
                if (e.jh9T <= 0f && dH < 6.0f && dH > 1.2f && sp > 0f)
                {
                    e.jh9St = 1;
                    e.jh9T = 0.40f; // HM-48: crisp armored halberd charge telegraph
                    e.jh9P = dirH;
                    SpawnInkBurst9(e.pos, 0.32f, 0.72f);
                }
            }
            else if (e.jh9St == 1)
            {
                float p = 1f - Mathf.Clamp01(e.jh9T / 0.40f);
                sx = 1f + p * 0.14f;
                sy = 1f - p * 0.10f;
                e.jh9T -= dt;
                if (e.jh9T <= 0f)
                {
                    e.jh9St = 2;
                    e.jh9T = 0.32f; // halberd lunge slash
                    jh9BailiffLunges++;
                    SpawnInkBurst9(e.pos + e.jh9P * 0.45f, 0.38f, 0.86f);
                    HellordAudio.Play("enemy_hit", 0.90f);
                }
            }
            else if (e.jh9St == 2)
            {
                float dashBase = (e.freezeT > 0 || e.stun53 > 0) ? 0f : e.speed * (e.chillT > 0 ? EnemyChillMul1825 : 1f) * (e.slowT > 0 ? 1f - e.slowAmt : 1f);
                float dashSp = dashBase * 3.15f;
                e.pos += e.jh9P * (dashSp * dt);
                ClampToRoom(ref e.pos, 12);
                KitClamp2155(ref e.pos, 14);
                sx = 1.16f;
                sy = 0.90f;
                rotZ = (e.jh9P.x >= 0f ? -11f : 11f);
                e.jh9T -= dt;
                if (e.jh9T <= 0f)
                {
                    // HM-48: wide 3-bolt sweep in normal rooms; skip talisman spam in Judge Cui's boss room (HM-59 v9)
                    Vector2 aimSw = e.jh9P.sqrMagnitude > 0.01f ? e.jh9P.normalized : dirH;
                    if (Cur == null || Cur.type != RoomType.Boss)
                    {
                        for (int k = -1; k <= 1; k++)
                        {
                            Vector2 sd = Rot49(aimSw, k * 25f).normalized;
                            FireTalisman9(e.pos + sd * 0.45f, sd, 4.55f, 0.21f, e.dmg * 0.82f, false, 2.6f);
                        }
                    }
                    SpawnInkBurst9(e.pos + aimSw * 0.40f, 0.38f, 0.88f);
                    e.jh9St = 3;
                    e.jh9T = 0.48f; // recovery pause
                }
            }
            else
            {
                e.jh9T -= dt;
                if (e.jh9T <= 0f)
                {
                    e.jh9St = 0;
                    e.jh9T = Random.Range(1.25f, 1.80f);
                }
            }

            if (Bz5Strip46(fr)) { if (e.jh9St == 2) Bz5Face46(e, fr, e.jh9P, e.animT * 9f, e.pos - bz5P0); else Bz5Walk46(e, fr, e.pos - bz5P0, dirH, e.animT * 9f); } // HM-46 Berserk Batch 5 directional walk
            e.tr.position = new Vector3(e.pos.x, e.pos.y, 0f);
            e.tr.localScale = new Vector3(sx, sy, 1f);
            e.tr.rotation = Quaternion.Euler(0f, 0f, rotZ);
            e.sr.flipX = (e.jh9St == 2 ? e.jh9P.x : toH.x) < 0f && !Bz5Strip46(fr); // HM-46 Berserk Batch 5: west is its own row, no flip
            e.sr.sortingOrder = YSort(e.pos.y);
            e.sr.color = Color.white;

            float hitRad = e.jh9St == 2 ? e.radius + 0.52f : e.radius + 0.38f;
            if ((_heroPos - e.pos).sqrMagnitude < hitRad * hitRad)
                HurtHero(e.jh9St == 2 ? e.dmg * 1.15f : e.dmg * 0.85f, "halberd_bailiff");
        }

        bool DeathJudgementDemon9(Enemy e, float dt)
        {
            if (e.jh9 != 1 && e.jh9 != 2) return false;
            if (Bz5Death46(e, dt)) return true; // HM-46 Berserk Batch 5: 8-frame gore death 16-23
            e.deathT += dt;
            float u = Mathf.Clamp01(e.deathT / 0.28f);
            e.sr.color = new Color(1f, 1f, 1f, 1f - u);
            e.tr.localScale = new Vector3(1f + u * 0.14f, 1f - u * 0.28f, 1f);
            if (u >= 1f)
            {
                SpawnInkBurst9(e.pos, 0.32f, 0.90f);
                e.dying = false;
                e.jh9 = 0;
                e.tr.gameObject.SetActive(false);
            }
            return true;
        }
    }
}
