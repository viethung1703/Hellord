using System.Collections.Generic;
using UnityEngine;

// Floor 8: Naihe Bridge / Ghost-Wind Hell (奈何桥)
// - Art loader for MoneyMaker's Version B bridge room kit (v3 hand-weathered flagstones + flush y=29 North door),
//   PixelLab enemies, Option 4C White Impermanence animations, and bespoke Ghost-Wind & Spirit-Lantern FX in
//   Resources/HellordArt/Floor8NaiheBridge/ (native 1x, 16 PPU, Point filter, Endesga 32, Color.white).
// - Two distinct Floor 8 demons (~48% in normal fight rooms alongside core demons, 100% in Floor 8 boss room):
//     1. Lantern-Wisp Ferryman (enemy_lantern_ferryman.png, 32x32): keeps mid-range and fires a slow-curving
//        spectral bai_soul_wisp_6f projectile (rotated to velocity, 12 fps, bai_wisp_burst_5f on impact).
//     2. Hanged-Soul Specter (enemy_hanged_specter.png, 36x36): stalks in and performs a brief telegraphed
//        ghost-dash lunge with a subtle pale-teal mist burst.
namespace Hellord
{
    public static class NaiheArt8
    {
        public const string Dir = "HellordArt/Floor8NaiheBridge/";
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

        public static Sprite[] Ferryman() => SlicePath(Dir + "enemy_lantern_ferryman", 24, new Vector2(18f / 36f, (42f - 40f) / 42f)); // HM-46 Berserk Batch 5: 24-frame strip (walk S/E/N/W 0-15, gore death 16-23), feet pivot (18, 40)
        public static Sprite[] Specter() => SlicePath(Dir + "enemy_hanged_specter", 24, new Vector2(18f / 36f, (40f - 38f) / 40f)); // HM-46 Berserk Batch 5: 24-frame strip, feet pivot (18, 38)

        // White Impermanence (Option 4C, VH pick Dec 23 2026): PixelLab 64x64 strips, feet baseline y=62 from top
        // (= 1 px above cell bottom). Pivot sits on that baseline so every frame shares one ground line with 0 jitter.
        static readonly Vector2 BaiPivot8 = new Vector2(30f / 64f, 1f / 64f);
        public static Sprite[] BaiIdle() => SlicePath(Dir + "boss_bai_idle_4f", 4, BaiPivot8);
        public static Sprite[] BaiWalk() => SlicePath(Dir + "boss_bai_walk_6f", 6, BaiPivot8);
        public static Sprite[] BaiWhip() => SlicePath(Dir + "boss_bai_whip_6f", 6, BaiPivot8);
        public static Sprite[] BaiCast() => SlicePath(Dir + "boss_bai_cast_6f", 6, BaiPivot8);
        public static Sprite[] BaiHurt() => SlicePath(Dir + "boss_bai_hurt_2f", 2, BaiPivot8);
        public static Sprite[] BaiDeath() => SlicePath(Dir + "boss_bai_death_6f", 6, BaiPivot8);

        // Bespoke MoneyMaker Ghost-Wind & Spirit-Lantern FX (Dec 23 2026), Endesga 32, drawn at Color.white
        public static Sprite[] ChainWhip() => SlicePath(Dir + "bai_chain_whip_6f", 6, new Vector2(0.25f, 0.50f)); // +X facing
        public static Sprite[] WindTell() => SlicePath(Dir + "bai_wind_tell_6f", 6, new Vector2(0.50f, 0.50f));
        public static Sprite[] Cyclone() => SlicePath(Dir + "bai_cyclone_6f", 6, new Vector2(0.50f, 0.185f)); // v3 strip: 64x72 per cell, base pivot
        public static Sprite[] SoulWisp() => SlicePath(Dir + "bai_soul_wisp_6f", 6, new Vector2(0.65f, 0.50f)); // +X facing
        public static Sprite[] WispBurst() => SlicePath(Dir + "bai_wisp_burst_5f", 5, new Vector2(0.50f, 0.50f));
    }

    public partial class HellordGame
    {
        public bool NaiheBridge8 => floorMode && ThemeSlot53 == 7;

        // ---------------- Floor 8 Telemetry ----------------
        public int nb8FerrymenSpawned, nb8FerrymanShots, nb8SpectersSpawned, nb8SpecterLunges, nb8BurstsSpawned;
        int _nb8SpawnToggle;

        // ---------------- One-Shot Wisp Bursts (bai_wisp_burst_5f @ 14 fps) ----------------
        class WispBurst8
        {
            public SpriteRenderer sr;
            public Sprite[] fr;
            public float t, fps;
        }
        readonly List<WispBurst8> _nb8Bursts = new List<WispBurst8>();

        // ---------------- Curving Soul-Wisp Projectiles (continuous rotation + burst on end) ----------------
        class CurvingWisp8
        {
            public EB49 b;
            public Vector2 lastPos;
            public float degPerSec;
            public float speed;
        }
        readonly List<CurvingWisp8> _nb8Wisps = new List<CurvingWisp8>();

        void ClearNaiheBridgeRoom8()
        {
            foreach (var b in _nb8Bursts) if (b.sr != null) Destroy(b.sr.gameObject);
            _nb8Bursts.Clear();
            _nb8Wisps.Clear();
        }

        void OnNaiheBridgeRoomEnter8(FloorRoom r)
        {
            ClearNaiheBridgeRoom8();
        }

        // ---------------- Shared Naihe Bridge FX & Curving Wisp Helpers ----------------
        void SpawnWispBurst8(Vector2 pos, float yOff = 0.25f, float scale = 0.92f)
        {
            var fr = NaiheArt8.WispBurst();
            if (fr == null || fr.Length == 0) return;
            var sr = NewSR("nb8_wisp_burst", transform, fr[0], YSort(pos.y) + 5);
            sr.transform.position = new Vector3(pos.x, pos.y + yOff, 0f);
            sr.transform.localScale = Vector3.one * scale;
            sr.color = Color.white;
            _nb8Bursts.Add(new WispBurst8 { sr = sr, fr = fr, t = 0f, fps = 14f });
            nb8BurstsSpawned++;
        }

        EB49 FireSoulWisp8(Vector2 pos, Vector2 dir, float speed, float curveDegPerSec, float radius, float dmg, bool fromBoss, float life = 4.6f)
        {
            if (dir.sqrMagnitude < 1e-5f) dir = Vector2.right;
            dir.Normalize();
            var b = Fire49(pos, dir * speed, radius, dmg, E32(0x2ce8f5), "soul_wisp");
            if (b == null) return null;
            b.boss2239 = fromBoss;
            b.life = Mathf.Max(b.life, life);
            b.v = dir * speed;
            b.drag1998 = 0f;
            var strip = NaiheArt8.SoulWisp();
            if (strip != null && strip.Length > 0 && b.sr != null)
            {
                b.own1998 = true;
                b.wsFr2239 = strip;
                b.wsAge2239 = 0f;
                b.lanceRot2294 = true;
                b.sr.sprite = strip[0];
                b.sr.color = Color.white;
                if (b.core != null) b.core.enabled = false;
                b.sr.transform.localScale = Vector3.one * (fromBoss ? 0.98f : 0.88f);
                AimLance2294(b);
            }
            _nb8Wisps.Add(new CurvingWisp8 { b = b, lastPos = pos, degPerSec = curveDegPerSec, speed = speed });
            return b;
        }

        void UpdateNaiheBridgeRoom8(float dt, FloorRoom r)
        {
            // 1. Update curving soul-wisp projectiles (rotate velocity + sprite continuously; burst on impact)
            for (int i = _nb8Wisps.Count - 1; i >= 0; i--)
            {
                var w = _nb8Wisps[i];
                if (w.b == null || !w.b.alive)
                {
                    SpawnWispBurst8(w.lastPos, 0.45f, 0.82f);
                    _nb8Wisps.RemoveAt(i);
                    continue;
                }
                w.lastPos = w.b.p;
                if (Mathf.Abs(w.degPerSec) > 0.01f && w.b.v.sqrMagnitude > 1e-4f)
                {
                    Vector2 nd = Rot49(w.b.v.normalized, w.degPerSec * dt).normalized;
                    w.b.v = nd * w.speed;
                    w.b.drag1998 = 0f;
                    AimLance2294(w.b);
                }
            }

            // 2. Update one-shot wisp impact bursts
            for (int i = _nb8Bursts.Count - 1; i >= 0; i--)
            {
                var s = _nb8Bursts[i];
                s.t += dt;
                if (s.sr == null || s.fr == null || s.fr.Length == 0) { _nb8Bursts.RemoveAt(i); continue; }
                int f = Mathf.FloorToInt(s.t * s.fps);
                if (f >= s.fr.Length) { Destroy(s.sr.gameObject); _nb8Bursts.RemoveAt(i); continue; }
                s.sr.sprite = s.fr[f];
            }
        }

        // ---------------- Floor 8 Demons: Lantern-Wisp Ferryman & Hanged-Soul Specter ----------------
        void MaybeConvertToNaiheDemon8(Enemy e)
        {
            if (!NaiheBridge8 || e == null || e.boss || e.nest || e.elite) return;
            bool bossRoom8 = Cur != null && Cur.type == RoomType.Boss;
            if (Cur == null || (!bossRoom8 && !IsFightRoomType5(Cur.type))) return;
            if (e.type == EType.Splitter || e.type == EType.SplitChild) return;
            // ~48% Floor 8 demons alongside core demons in normal rooms; 100% in Floor 8 boss room
            if (!bossRoom8 && Random.value > 0.48f) return;

            var TT = HellordTuning.I;
            int fl = FloorIdx;
            bool makeSpecter = ((_nb8SpawnToggle++) & 1) == 1;
            var fr = makeSpecter ? NaiheArt8.Specter() : NaiheArt8.Ferryman();
            if (fr == null || fr.Length == 0) return;

            e.nb8 = (byte)(makeSpecter ? 2 : 1);
            e.nb8St = 0;
            e.nb8T = Random.Range(0.40f, 0.85f);
            e.nb8P = e.pos;
            e.frames = fr;
            e.sr.sprite = fr[0];
            e.tr.localScale = Vector3.one;
            e.sr.color = Color.white;
            e.tr.rotation = Quaternion.identity;

            float hpScale = 1f + TT.floorEnemyHpGrowth * fl;
            float dmgScale = 1f + TT.floorEnemyDmgGrowth * fl;
            if (makeSpecter)
            {
                e.maxHp = e.hp = 62f * hpScale;
                e.speed = 2.15f;
                e.radius = 0.56f;
                e.hitY = 0.62f;
                e.dmg = 10.5f * dmgScale;
                e.xp = 5;
                nb8SpectersSpawned++;
            }
            else
            {
                e.maxHp = e.hp = 44f * hpScale;
                e.speed = 2.40f;
                e.radius = 0.48f;
                e.hitY = 0.55f;
                e.dmg = 8.5f * dmgScale;
                e.xp = 4;
                nb8FerrymenSpawned++;
            }
        }

        void UpdateNaiheDemon8(Enemy e, float dt)
        {
            e.hitT -= dt;
            e.animT += dt;
            if (e.nb8 == 1) UpdateLanternFerryman8(e, dt);
            else if (e.nb8 == 2) UpdateHangedSpecter8(e, dt);
        }

        void UpdateLanternFerryman8(Enemy e, float dt)
        {
            var fr = NaiheArt8.Ferryman();
            if (fr == null || fr.Length == 0) return;
            e.sr.sprite = fr[0];
            Vector2 bz5P0 = e.pos; // HM-46 Berserk Batch 5

            Vector2 toH = _heroPos - e.pos;
            float dH = toH.magnitude;
            Vector2 dirH = dH > 0.05f ? toH / dH : Vector2.right;
            float sp = (e.freezeT > 0 || e.stun53 > 0 || e.stag1434 > 0) ? 0f
                : e.speed * (e.chillT > 0 ? EnemyChillMul1825 : 1f) * (e.slowT > 0 ? 1f - e.slowAmt : 1f);

            float sx = 1f, sy = 1f, rotZ = 0f;
            if (e.nb8St == 0)
            {
                // Mid-range lantern caster: hold 4.0..6.5 u and drift sideways
                Vector2 move = Vector2.zero;
                if (dH > 6.5f) move = dirH;
                else if (dH < 3.8f) move = -dirH * 0.78f;
                else move = new Vector2(-dirH.y, dirH.x) * ((e.id & 1) == 0 ? 0.70f : -0.70f);

                e.pos += move * (sp * dt);
                ClampToRoom(ref e.pos, 12);
                KitClamp2155(ref e.pos, 14);
                float bob = Mathf.Sin(e.animT * 7.5f);
                sx = 1f + bob * 0.04f;
                sy = 1f - bob * 0.04f;
                rotZ = bob * 3.5f;

                e.nb8T -= dt;
                if (e.nb8T <= 0f && dH < 10.5f && sp > 0f)
                {
                    e.nb8St = 1;
                    e.nb8T = 0.45f; // lantern glow wind-up
                    e.nb8P = dirH;
                }
            }
            else if (e.nb8St == 1)
            {
                // Brief lantern-raise wind-up
                float p = 1f - Mathf.Clamp01(e.nb8T / 0.45f);
                sx = 1f - p * 0.08f;
                sy = 1f + p * 0.14f;
                e.nb8T -= dt;
                if (e.nb8T <= 0f)
                {
                    // HM-48: double-wisp pincer (-20 deg curving right, +20 deg curving left)
                    Vector2 dL = Rot49(dirH, -20f).normalized;
                    Vector2 dR = Rot49(dirH, 20f).normalized;
                    FireSoulWisp8(e.pos + dL * 0.45f, dL, 3.95f, 26f, 0.20f, e.dmg * 0.82f, false, 4.2f);
                    FireSoulWisp8(e.pos + dR * 0.45f, dR, 3.95f, -26f, 0.20f, e.dmg * 0.82f, false, 4.2f);
                    SpawnWispBurst8(e.pos + dirH * 0.45f, 0.42f, 0.72f);
                    nb8FerrymanShots++;
                    HellordAudio.Play("enemy_hit", 1.12f);
                    e.nb8St = 2;
                    e.nb8T = 0.32f;
                }
            }
            else
            {
                e.nb8T -= dt;
                if (e.nb8T <= 0f)
                {
                    e.nb8St = 0;
                    e.nb8T = Random.Range(1.35f, 1.90f);
                }
            }

            if (Bz5Strip46(fr)) Bz5Walk46(e, fr, e.pos - bz5P0, dirH, e.animT * 9f); // HM-46 Berserk Batch 5 directional walk
            e.tr.position = new Vector3(e.pos.x, e.pos.y, 0f);
            e.tr.localScale = new Vector3(sx, sy, 1f);
            e.tr.rotation = Quaternion.Euler(0f, 0f, rotZ);
            e.sr.flipX = toH.x < 0f && !Bz5Strip46(fr); // HM-46 Berserk Batch 5: west is its own row, no flip
            e.sr.sortingOrder = YSort(e.pos.y);
            e.sr.color = e.hitT > 0 ? Color.white : (e.nb8St == 1 ? new Color(0.88f, 1f, 1f, 1f) : Color.white);

            if ((_heroPos - e.pos).sqrMagnitude < (e.radius + 0.38f) * (e.radius + 0.38f))
                HurtHero(e.dmg * 0.70f, "lantern_ferryman");
        }

        void UpdateHangedSpecter8(Enemy e, float dt)
        {
            var fr = NaiheArt8.Specter();
            if (fr == null || fr.Length == 0) return;
            e.sr.sprite = fr[0];
            Vector2 bz5P0 = e.pos; // HM-46 Berserk Batch 5

            Vector2 toH = _heroPos - e.pos;
            float dH = toH.magnitude;
            Vector2 dirH = dH > 0.05f ? toH / dH : Vector2.right;
            float sp = (e.freezeT > 0 || e.stun53 > 0 || e.stag1434 > 0) ? 0f
                : e.speed * (e.chillT > 0 ? EnemyChillMul1825 : 1f) * (e.slowT > 0 ? 1f - e.slowAmt : 1f);

            float sx = 1f, sy = 1f, rotZ = 0f, hoverY = Mathf.Sin(e.animT * 5.5f) * 0.10f;
            if (e.nb8St == 0)
            {
                // Stalking float toward player
                e.pos += dirH * (sp * dt);
                ClampToRoom(ref e.pos, 12);
                KitClamp2155(ref e.pos, 14);
                rotZ = Mathf.Sin(e.animT * 5.5f) * 4f;

                e.nb8T -= dt;
                if (e.nb8T <= 0f && dH < 6.2f && dH > 1.2f && sp > 0f)
                {
                    e.nb8St = 1;
                    e.nb8T = 0.38f; // HM-48: crisp ghost-dash coil telegraph
                    e.nb8P = dirH;
                    SpawnWispBurst8(e.pos, 0.30f, 0.74f);
                }
            }
            else if (e.nb8St == 1)
            {
                // Brief telegraph
                float p = 1f - Mathf.Clamp01(e.nb8T / 0.38f);
                sx = 1f + p * 0.12f;
                sy = 1f - p * 0.10f;
                e.nb8T -= dt;
                if (e.nb8T <= 0f)
                {
                    e.nb8St = 2;
                    e.nb8T = 0.34f; // ghost-dash lunge
                    nb8SpecterLunges++;
                    SpawnWispBurst8(e.pos, 0.35f, 0.85f);
                    HellordAudio.Play("enemy_hit", 0.92f);
                }
            }
            else if (e.nb8St == 2)
            {
                // Fast ghost-dash lunge (light stagger does not stall active dash)
                float dashBase = (e.freezeT > 0 || e.stun53 > 0) ? 0f : e.speed * (e.chillT > 0 ? EnemyChillMul1825 : 1f) * (e.slowT > 0 ? 1f - e.slowAmt : 1f);
                float dashSp = dashBase * 3.25f;
                e.pos += e.nb8P * (dashSp * dt);
                ClampToRoom(ref e.pos, 12);
                KitClamp2155(ref e.pos, 14);
                sx = 1.15f;
                sy = 0.90f;
                rotZ = (e.nb8P.x >= 0f ? -12f : 12f);
                e.nb8T -= dt;
                if (e.nb8T <= 0f)
                {
                    // HM-48: trailing soul-wisp burst at lunge peak
                    Vector2 aimPk = e.nb8P.sqrMagnitude > 0.01f ? e.nb8P.normalized : dirH;
                    FireSoulWisp8(e.pos + aimPk * 0.30f, Rot49(aimPk, -28f), 3.35f, 18f, 0.19f, e.dmg * 0.72f, false, 2.4f);
                    FireSoulWisp8(e.pos + aimPk * 0.30f, Rot49(aimPk, 28f), 3.35f, -18f, 0.19f, e.dmg * 0.72f, false, 2.4f);
                    SpawnWispBurst8(e.pos, 0.35f, 0.88f);
                    e.nb8St = 3;
                    e.nb8T = 0.46f; // recovery pause
                }
            }
            else
            {
                e.nb8T -= dt;
                if (e.nb8T <= 0f)
                {
                    e.nb8St = 0;
                    e.nb8T = Random.Range(1.20f, 1.75f);
                }
            }

            if (Bz5Strip46(fr)) { if (e.nb8St == 2) Bz5Face46(e, fr, e.nb8P, e.animT * 9f, e.pos - bz5P0); else Bz5Walk46(e, fr, e.pos - bz5P0, dirH, e.animT * 9f); } // HM-46 Berserk Batch 5 directional walk
            e.tr.position = new Vector3(e.pos.x, e.pos.y + hoverY, 0f);
            e.tr.localScale = new Vector3(sx, sy, 1f);
            e.tr.rotation = Quaternion.Euler(0f, 0f, rotZ);
            e.sr.flipX = (e.nb8St == 2 ? e.nb8P.x : toH.x) < 0f && !Bz5Strip46(fr); // HM-46 Berserk Batch 5: west is its own row, no flip
            e.sr.sortingOrder = YSort(e.pos.y);
            e.sr.color = e.hitT > 0 ? Color.white : (e.nb8St == 1 ? new Color(0.85f, 1f, 1f, 1f) : Color.white);

            float hitRad = e.nb8St == 2 ? e.radius + 0.50f : e.radius + 0.38f;
            if ((_heroPos - e.pos).sqrMagnitude < hitRad * hitRad)
                HurtHero(e.nb8St == 2 ? e.dmg * 1.12f : e.dmg * 0.85f, "hanged_specter");
        }

        bool DeathNaiheDemon8(Enemy e, float dt)
        {
            if (e.nb8 != 1 && e.nb8 != 2) return false;
            if (Bz5Death46(e, dt)) return true; // HM-46 Berserk Batch 5: 8-frame gore death 16-23
            e.deathT += dt;
            float u = Mathf.Clamp01(e.deathT / 0.28f);
            e.sr.color = new Color(0.75f, 1f, 1f, 1f - u);
            e.tr.localScale = new Vector3(1f + u * 0.15f, 1f - u * 0.30f, 1f);
            if (u >= 1f)
            {
                SpawnWispBurst8(e.pos, 0.30f, 0.88f);
                e.dying = false;
                e.nb8 = 0;
                e.tr.gameObject.SetActive(false);
            }
            return true;
        }
    }
}
