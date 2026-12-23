using System.Collections.Generic;
using UnityEngine;

// Floor 10: Wheel of Reincarnation / Samsara Hall (六道轮回殿)
// - Art loader for MoneyMaker's Version B Samsara Hall room kit (samsara stone + flush y=29 North door + modular
//   samsara crests), PixelLab enemies (Samsara Bell-Monk & Dharma-Wheel Warden), King Wheel-Turner (2D — Bloated
//   Relic Sovereign) animations, and 5 bespoke Blood-Dharma / Samsara VFX strips in
//   Resources/HellordArt/Floor10SamsaraHall/ (native 1x, 16 PPU, Point filter, Endesga 32, Color.white).
// - Two distinct Floor 10 demons (~55% in normal fight rooms alongside core demons, 100% in Floor 10 boss room):
//     1. Samsara Bell-Monk (enemy_karma_monk.png, 40x40, feet y=38): mid-range karma caster that drifts laterally and
//        tolls cursed zhuanlun_karma_orb_4f orbs (12 fps, Color.white).
//     2. Dharma-Wheel Warden (enemy_wheel_warden.png, 44x44, feet y=42): sturdy melee bruiser that closes in, flashes
//        a restrained zhuanlun_karma_ring_4f ground tell, and performs an armored wheel-slam lunge.
namespace Hellord
{
    public static class SamsaraArt10
    {
        public const string Dir = "HellordArt/Floor10SamsaraHall/";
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

        // PixelLab Floor 10 enemies (feet at y=38 on 40x40, y=42 on 44x44)
        public static Sprite[] KarmaMonk() => SlicePath(Dir + "enemy_karma_monk", 24, new Vector2(19f / 38f, (42f - 40f) / 42f)); // HM-46 Berserk Batch 5: 24-frame strip (walk S/E/N/W 0-15, gore death 16-23), feet pivot (19, 40)
        public static Sprite[] WheelWarden() => SlicePath(Dir + "enemy_wheel_warden", 24, new Vector2(23f / 46f, (48f - 46f) / 48f)); // HM-46 Berserk Batch 5: 24-frame strip, feet pivot (23, 46)

        // King Wheel-Turner (2D — Bloated/Rotting Relic Sovereign): PixelLab 64x64 strips, feet locked y=62 from top
        static readonly Vector2 ZhuanlunPivot10 = new Vector2(32f / 64f, 1f / 64f);
        public static Sprite[] ZhuanlunIdle() => SlicePath(Dir + "zhuanlun_idle_4f", 4, ZhuanlunPivot10);
        public static Sprite[] ZhuanlunWalk() => SlicePath(Dir + "zhuanlun_walk_6f", 6, ZhuanlunPivot10);
        public static Sprite[] ZhuanlunAttack() => SlicePath(Dir + "zhuanlun_attack_6f", 6, ZhuanlunPivot10);
        public static Sprite[] ZhuanlunCast() => SlicePath(Dir + "zhuanlun_cast_6f", 6, ZhuanlunPivot10);
        public static Sprite[] ZhuanlunHurt() => SlicePath(Dir + "zhuanlun_hurt_2f", 2, ZhuanlunPivot10);
        public static Sprite[] ZhuanlunDeath() => SlicePath(Dir + "zhuanlun_death_6f", 6, ZhuanlunPivot10);

        // Bespoke MoneyMaker Floor 10 Blood-Dharma & Samsara Wheel VFX (Endesga 32, Color.white)
        public static Sprite[] WheelSpin() => SlicePath(Dir + "zhuanlun_wheel_spin_6f", 6, new Vector2(0.50f, 0.50f));
        public static Sprite[] StaffCleave() => SlicePath(Dir + "zhuanlun_staff_cleave_6f", 6, new Vector2(0.30f, 0.50f)); // +X facing
        public static Sprite[] KarmaRing() => SlicePath(Dir + "zhuanlun_karma_ring_4f", 4, new Vector2(0.50f, 0.50f));
        public static Sprite[] GoreBurst() => SlicePath(Dir + "zhuanlun_gore_burst_6f", 6, new Vector2(0.50f, 0.185f)); // 64x72, base pivot
        public static Sprite[] KarmaOrb() => SlicePath(Dir + "zhuanlun_karma_orb_4f", 4, new Vector2(0.50f, 0.50f)); // 32x32, 4f loop
    }

    public partial class HellordGame
    {
        public bool SamsaraHall10 => floorMode && ThemeSlot53 == 9;
        Vector2 _f10PlayMove;

        // ---------------- Floor 10 Telemetry ----------------
        public int sh10MonksSpawned, sh10MonkShots, sh10WardensSpawned, sh10WardenSlams, sh10FlashesSpawned;
        int _sh10SpawnToggle;

        // ---------------- One-Shot Floor 10 Visual FX (karma ring pulse / mini gore pop) ----------------
        class SamsaraFx10
        {
            public SpriteRenderer sr;
            public Sprite[] fr;
            public float t, fps, alpha;
        }
        readonly List<SamsaraFx10> _sh10Fx = new List<SamsaraFx10>();
        class CurvingKarmaOrb10 { public EB49 b; public float degPerSec, speed; }
        readonly List<CurvingKarmaOrb10> _sh10CurvingOrbs = new List<CurvingKarmaOrb10>();

        void ClearSamsaraHallRoom10()
        {
            foreach (var f in _sh10Fx) if (f.sr != null) Destroy(f.sr.gameObject);
            _sh10Fx.Clear();
            _sh10CurvingOrbs.Clear();
        }

        void OnSamsaraHallRoomEnter10(FloorRoom r)
        {
            ClearSamsaraHallRoom10();
        }

        // ---------------- Shared Floor 10 FX & Karma Orb Helpers ----------------
        void SpawnKarmaRingPulse10(Vector2 pos, float scale = 0.72f, float fps = 10f, float alpha = 0.86f)
        {
            var fr = SamsaraArt10.KarmaRing();
            if (fr == null || fr.Length == 0) return;
            var sr = NewSR("sh10_karma_ring", transform, fr[0], T2239.bossWarnOrder948);
            sr.transform.position = new Vector3(pos.x, pos.y, 0f);
            sr.transform.localScale = Vector3.one * scale;
            sr.color = new Color(1f, 1f, 1f, alpha);
            _sh10Fx.Add(new SamsaraFx10 { sr = sr, fr = fr, t = 0f, fps = fps, alpha = alpha });
            sh10FlashesSpawned++;
        }

        void SpawnMiniGorePop10(Vector2 pos, float scale = 0.62f, float fps = 14f)
        {
            var fr = SamsaraArt10.GoreBurst();
            if (fr == null || fr.Length == 0) return;
            var sr = NewSR("sh10_gore_pop", transform, fr[0], YSort(pos.y) + 4);
            sr.transform.position = new Vector3(pos.x, pos.y, 0f);
            sr.transform.localScale = Vector3.one * scale;
            sr.color = Color.white;
            _sh10Fx.Add(new SamsaraFx10 { sr = sr, fr = fr, t = 0f, fps = fps, alpha = 1f });
            sh10FlashesSpawned++;
        }

        EB49 FireKarmaOrb10(Vector2 pos, Vector2 dir, float speed, float radius, float dmg, bool fromBoss, float life = 5.2f)
        {
            if (dir.sqrMagnitude < 1e-5f) dir = Vector2.down;
            dir.Normalize();
            var b = Fire49(pos, dir * speed, radius, dmg, E32(0xe43b44), "karma_orb");
            if (b == null) return null;
            b.boss2239 = fromBoss;
            b.life = Mathf.Max(b.life, life);
            b.v = dir * speed;
            b.drag1998 = 0f;
            var strip = SamsaraArt10.KarmaOrb();
            if (strip != null && strip.Length > 0 && b.sr != null)
            {
                b.own1998 = true;
                b.wsFr2239 = strip;
                b.wsAge2239 = 0f;
                b.lanceRot2294 = false;
                b.sr.sprite = strip[0];
                b.sr.color = Color.white;
                if (b.core != null) b.core.enabled = false;
                b.sr.transform.localScale = Vector3.one * (fromBoss ? 1.00f : 0.88f);
                b.sr.transform.localRotation = Quaternion.identity;
            }
            return b;
        }

        void UpdateSamsaraHallRoom10(float dt, FloorRoom r)
        {
            for (int i = _sh10CurvingOrbs.Count - 1; i >= 0; i--)
            {
                var c = _sh10CurvingOrbs[i];
                if (c.b == null || !c.b.alive) { _sh10CurvingOrbs.RemoveAt(i); continue; }
                if (Mathf.Abs(c.degPerSec) > 0.01f && c.b.v.sqrMagnitude > 1e-4f)
                {
                    c.b.v = Rot49(c.b.v.normalized, c.degPerSec * dt).normalized * c.speed;
                    c.b.drag1998 = 0f;
                }
            }
            for (int i = _sh10Fx.Count - 1; i >= 0; i--)
            {
                var s = _sh10Fx[i];
                s.t += dt;
                if (s.sr == null || s.fr == null || s.fr.Length == 0) { _sh10Fx.RemoveAt(i); continue; }
                int f = Mathf.FloorToInt(s.t * s.fps);
                if (f >= s.fr.Length) { Destroy(s.sr.gameObject); _sh10Fx.RemoveAt(i); continue; }
                s.sr.sprite = s.fr[f];
                s.sr.color = new Color(1f, 1f, 1f, s.alpha);
            }
        }

        // ---------------- Floor 10 Demons: Samsara Bell-Monk & Dharma-Wheel Warden ----------------
        void MaybeConvertToSamsaraDemon10(Enemy e)
        {
            if (!SamsaraHall10 || e == null || e.boss || e.nest || e.elite) return;
            bool bossRoom10 = Cur != null && Cur.type == RoomType.Boss;
            if (Cur == null || (!bossRoom10 && !IsFightRoomType5(Cur.type))) return;
            if (e.type == EType.Splitter || e.type == EType.SplitChild) return;
            // ~55% Floor 10 demons alongside core demons in normal rooms; 100% in Floor 10 boss room
            if (!bossRoom10 && Random.value > 0.55f) return;

            var TT = HellordTuning.I;
            int fl = FloorIdx;
            bool makeWarden = ((_sh10SpawnToggle++) & 1) == 1;
            var fr = makeWarden ? SamsaraArt10.WheelWarden() : SamsaraArt10.KarmaMonk();
            if (fr == null || fr.Length == 0) return;

            e.sh10 = (byte)(makeWarden ? 2 : 1);
            e.sh10St = 0;
            e.sh10T = Random.Range(0.40f, 0.85f);
            e.sh10P = e.pos;
            e.frames = fr;
            e.sr.sprite = fr[0];
            e.tr.localScale = Vector3.one;
            e.sr.color = Color.white;
            e.tr.rotation = Quaternion.identity;

            float hpScale = 1f + TT.floorEnemyHpGrowth * fl;
            float dmgScale = 1f + TT.floorEnemyDmgGrowth * fl;
            if (makeWarden)
            {
                e.maxHp = e.hp = 74f * hpScale;
                e.speed = 2.08f;
                e.radius = 0.60f;
                e.hitY = 0.68f;
                e.dmg = 11.5f * dmgScale;
                e.xp = 5;
                sh10WardensSpawned++;
            }
            else
            {
                e.maxHp = e.hp = 48f * hpScale;
                e.speed = 2.30f;
                e.radius = 0.50f;
                e.hitY = 0.58f;
                e.dmg = 9.5f * dmgScale;
                e.xp = 4;
                sh10MonksSpawned++;
            }
        }

        void UpdateSamsaraDemon10(Enemy e, float dt)
        {
            e.hitT -= dt;
            e.animT += dt;
            if (e.sh10 == 1) UpdateKarmaMonk10(e, dt);
            else if (e.sh10 == 2) UpdateWheelWarden10(e, dt);
        }

        void UpdateKarmaMonk10(Enemy e, float dt)
        {
            var fr = SamsaraArt10.KarmaMonk();
            if (fr == null || fr.Length == 0) return;
            e.sr.sprite = fr[0];
            Vector2 bz5P0 = e.pos; // HM-46 Berserk Batch 5

            Vector2 toH = _heroPos - e.pos;
            float dH = toH.magnitude;
            Vector2 dirH = dH > 0.05f ? toH / dH : Vector2.right;
            float sp = (e.freezeT > 0 || e.stun53 > 0 || e.stag1434 > 0) ? 0f
                : e.speed * (e.chillT > 0 ? EnemyChillMul1825 : 1f) * (e.slowT > 0 ? 1f - e.slowAmt : 1f);

            float sx = 1f, sy = 1f, rotZ = 0f;
            if (e.sh10St == 0)
            {
                // Mid-range karma bell caster: hold 4.3..6.8 u and drift laterally
                Vector2 move = Vector2.zero;
                if (dH > 6.8f) move = dirH;
                else if (dH < 4.1f) move = -dirH * 0.78f;
                else move = new Vector2(-dirH.y, dirH.x) * ((e.id & 1) == 0 ? 0.66f : -0.66f);

                e.pos += move * (sp * dt);
                ClampToRoom(ref e.pos, 12);
                KitClamp2155(ref e.pos, 14);
                float bob = Mathf.Sin(e.animT * 6.8f);
                sx = 1f + bob * 0.04f;
                sy = 1f - bob * 0.04f;
                rotZ = bob * 2.8f;

                e.sh10T -= dt;
                if (e.sh10T <= 0f && dH < 11.2f && sp > 0f)
                {
                    e.sh10St = 1;
                    e.sh10T = 0.46f; // bell-raise wind-up
                    e.sh10P = dirH;
                    SpawnKarmaRingPulse10(e.pos, 0.56f, 10f, 0.80f);
                }
            }
            else if (e.sh10St == 1)
            {
                float p = 1f - Mathf.Clamp01(e.sh10T / 0.46f);
                sx = 1f - p * 0.08f;
                sy = 1f + p * 0.14f;
                e.sh10T -= dt;
                if (e.sh10T <= 0f)
                {
                    // HM-48: 3-orb karma volley (-20, 0, +20 deg) with subtle inward curve pressure
                    Vector2 aim = dH > 0.05f ? toH / dH : e.sh10P;
                    FireKarmaOrb10(e.pos + aim * 0.48f, aim, 3.95f, 0.23f, e.dmg * 0.82f, false, 4.2f);
                    var bL = FireKarmaOrb10(e.pos + Rot49(aim, -20f) * 0.48f, Rot49(aim, -20f), 3.85f, 0.22f, e.dmg * 0.78f, false, 4.2f);
                    if (bL != null) _sh10CurvingOrbs.Add(new CurvingKarmaOrb10 { b = bL, degPerSec = 13f, speed = 3.85f });
                    var bR = FireKarmaOrb10(e.pos + Rot49(aim, 20f) * 0.48f, Rot49(aim, 20f), 3.85f, 0.22f, e.dmg * 0.78f, false, 4.2f);
                    if (bR != null) _sh10CurvingOrbs.Add(new CurvingKarmaOrb10 { b = bR, degPerSec = -13f, speed = 3.85f });
                    sh10MonkShots++;
                    HellordAudio.Play("enemy_hit", 1.08f);
                    e.sh10St = 2;
                    e.sh10T = 0.34f;
                }
            }
            else
            {
                e.sh10T -= dt;
                if (e.sh10T <= 0f)
                {
                    e.sh10St = 0;
                    e.sh10T = Random.Range(1.40f, 1.95f);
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
                HurtHero(e.dmg * 0.70f, "karma_monk");
        }

        void UpdateWheelWarden10(Enemy e, float dt)
        {
            var fr = SamsaraArt10.WheelWarden();
            if (fr == null || fr.Length == 0) return;
            e.sr.sprite = fr[0];
            Vector2 bz5P0 = e.pos; // HM-46 Berserk Batch 5

            Vector2 toH = _heroPos - e.pos;
            float dH = toH.magnitude;
            Vector2 dirH = dH > 0.05f ? toH / dH : Vector2.right;
            float sp = (e.freezeT > 0 || e.stun53 > 0 || e.stag1434 > 0) ? 0f
                : e.speed * (e.chillT > 0 ? EnemyChillMul1825 : 1f) * (e.slowT > 0 ? 1f - e.slowAmt : 1f);

            float sx = 1f, sy = 1f, rotZ = 0f;
            if (e.sh10St == 0)
            {
                e.pos += dirH * (sp * dt);
                ClampToRoom(ref e.pos, 12);
                KitClamp2155(ref e.pos, 14);
                float march = Mathf.Sin(e.animT * 7.6f);
                sx = 1f + march * 0.04f;
                sy = 1f - march * 0.04f;
                rotZ = march * 2.5f;

                e.sh10T -= dt;
                if (e.sh10T <= 0f && dH < 6.0f && dH > 1.2f && sp > 0f)
                {
                    e.sh10St = 1;
                    e.sh10T = 0.40f; // HM-48: crisp wheel-slam telegraph
                    e.sh10P = dirH;
                    SpawnKarmaRingPulse10(e.pos, 0.68f, 9f, 0.84f);
                }
            }
            else if (e.sh10St == 1)
            {
                float p = 1f - Mathf.Clamp01(e.sh10T / 0.40f);
                sx = 1f + p * 0.14f;
                sy = 1f - p * 0.10f;
                e.sh10T -= dt;
                if (e.sh10T <= 0f)
                {
                    e.sh10St = 2;
                    e.sh10T = 0.32f; // armored wheel-slam lunge
                    sh10WardenSlams++;
                    HellordAudio.Play("enemy_hit", 0.88f);
                }
            }
            else if (e.sh10St == 2)
            {
                float dashBase = (e.freezeT > 0 || e.stun53 > 0) ? 0f : e.speed * (e.chillT > 0 ? EnemyChillMul1825 : 1f) * (e.slowT > 0 ? 1f - e.slowAmt : 1f);
                float dashSp = dashBase * 3.15f;
                e.pos += e.sh10P * (dashSp * dt);
                ClampToRoom(ref e.pos, 12);
                KitClamp2155(ref e.pos, 14);
                sx = 1.15f;
                sy = 0.90f;
                rotZ = (e.sh10P.x >= 0f ? -10f : 10f);
                e.sh10T -= dt;
                if (e.sh10T <= 0f)
                {
                    // HM-48: 6-spoke radial karma-orb ring on slam impact
                    float baseDeg = Mathf.Atan2(e.sh10P.y, e.sh10P.x) * Mathf.Rad2Deg;
                    for (int k = 0; k < 6; k++)
                    {
                        Vector2 rd = Rot49(Vector2.right, baseDeg + k * 60f).normalized;
                        FireKarmaOrb10(e.pos + rd * 0.42f, rd, 3.55f, 0.22f, e.dmg * 0.80f, false, 3.2f);
                    }
                    SpawnKarmaRingPulse10(e.pos, 0.88f, 11f, 0.90f);
                    SpawnMiniGorePop10(e.pos + e.sh10P * 0.35f, 0.62f, 15f);
                    e.sh10St = 3;
                    e.sh10T = 0.50f; // recovery pause
                }
            }
            else
            {
                e.sh10T -= dt;
                if (e.sh10T <= 0f)
                {
                    e.sh10St = 0;
                    e.sh10T = Random.Range(1.30f, 1.85f);
                }
            }

            if (Bz5Strip46(fr)) { if (e.sh10St == 2) Bz5Face46(e, fr, e.sh10P, e.animT * 9f, e.pos - bz5P0); else Bz5Walk46(e, fr, e.pos - bz5P0, dirH, e.animT * 9f); } // HM-46 Berserk Batch 5 directional walk
            e.tr.position = new Vector3(e.pos.x, e.pos.y, 0f);
            e.tr.localScale = new Vector3(sx, sy, 1f);
            e.tr.rotation = Quaternion.Euler(0f, 0f, rotZ);
            e.sr.flipX = (e.sh10St == 2 ? e.sh10P.x : toH.x) < 0f && !Bz5Strip46(fr); // HM-46 Berserk Batch 5: west is its own row, no flip
            e.sr.sortingOrder = YSort(e.pos.y);
            e.sr.color = Color.white;

            float hitRad = e.sh10St == 2 ? e.radius + 0.52f : e.radius + 0.38f;
            if ((_heroPos - e.pos).sqrMagnitude < hitRad * hitRad)
                HurtHero(e.sh10St == 2 ? e.dmg * 1.15f : e.dmg * 0.85f, "wheel_warden");
        }

        bool DeathSamsaraDemon10(Enemy e, float dt)
        {
            if (e.sh10 != 1 && e.sh10 != 2) return false;
            if (Bz5Death46(e, dt)) return true; // HM-46 Berserk Batch 5: 8-frame gore death 16-23
            e.deathT += dt;
            float u = Mathf.Clamp01(e.deathT / 0.28f);
            e.sr.color = new Color(1f, 1f, 1f, 1f - u);
            e.tr.localScale = new Vector3(1f + u * 0.14f, 1f - u * 0.28f, 1f);
            if (u >= 1f)
            {
                SpawnMiniGorePop10(e.pos, 0.54f, 15f);
                e.dying = false;
                e.sh10 = 0;
                e.tr.gameObject.SetActive(false);
            }
            return true;
        }

        // ---------------- CLI-gated Smooth 30fps Pro-Playtest Capture (-floor10Playtest <outDir>) ----------------
        System.Collections.IEnumerator Floor10PlaytestCo(string outDir)
        {
            string fdir = System.IO.Path.Combine(outDir, "frames");
            System.IO.Directory.CreateDirectory(outDir);
            System.IO.Directory.CreateDirectory(fdir);
            foreach (var old in System.IO.Directory.GetFiles(fdir, "f*.jpg")) System.IO.File.Delete(old);

            Time.captureFramerate = 30;
            var T = HellordTuning.I;
            T.samsaraHallFloor = true;
            T.samsaraHallRoomKit = true;
            T.zhuanlunReworkOn = true;
            T.kit1618 = true;
            T.kitBar1641 = true;

            yield return null;
            yield return null;

            // Real loadout: Pyromancer pact (path 0) with 1 LMB basic (Fireball) + real SPACE/RMB/R kit slots
            PreloadStop1675();
            _pactPath51 = 0; _pactSel51 = 0; _pactSealed51 = true;
            ResetRun();
            _pactPath51 = 0; _pactSel51 = 0; _pactSealed51 = true; PactApply51();
            PreloadStop1675();
            pendingLevels = 0; mode = Mode.Play; _tmOpen = false;
            skills.Clear();
            skills.Add(new SkillInst { def = HData.Skill(SkillId.Fireball), level = 2 });
            SetHeroLayers();
            hp = maxHp;

            // Jump to Floor 10 Normal (Samsara Hall) and wait for transition to complete
            int dd10 = DepthForTheme42(9);
            _bossKind44 = -1;
            if (FloorIdx != dd10)
            {
                TmJumpFloor(dd10);
                for (int w = 0; w < 90 && !SamsaraHall10; w++) yield return null;
                for (int w = 0; w < 18; w++) yield return null;
            }
            TmJumpRoom(RoomType.Survive);
            for (int w = 0; w < 90 && (Cur == null || Cur.type != RoomType.Survive); w++) yield return null;
            for (int w = 0; w < 18; w++) yield return null;

            // Ensure both Floor 10 enemies are immediately visible in the normal room
            int fIdx = 0;
            int normShotF = -1, cleaveShotF = -1, wheelShotF = -1, eruptShotF = -1;
            var tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            var wof = new WaitForEndOfFrame();

            System.Collections.IEnumerator GrabFrame()
            {
                yield return wof;
                if (tex.width != Screen.width || tex.height != Screen.height)
                {
                    Destroy(tex);
                    tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
                }
                tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0, false);
                tex.Apply(false, false);
                byte[] jpg = tex.EncodeToJPG(92);
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(fdir, "f" + fIdx.ToString("00000") + ".jpg"), jpg);
                fIdx++;
            }

            // Helper: pro-player steering vector (strafe, dodge orbs/wheels/rings/cleave, stay inside arena)
            Vector2 SteerPro(Vector2 center, Vector2 target, bool inBoss, float phaseT)
            {
                Vector2 move = Vector2.zero;
                Vector2 toT = target - _heroPos;
                float dT = toT.magnitude;
                Vector2 dirT = dT > 0.05f ? toT / dT : Vector2.right;
                Vector2 tang = new Vector2(-dirT.y, dirT.x) * (Mathf.Sin(phaseT * 0.65f) >= 0f ? 1f : -1f);

                float ideal = inBoss ? 5.1f : 4.6f;
                if (dT < ideal - 1.2f) move -= dirT * 1.15f;
                else if (dT > ideal + 1.5f) move += dirT * 0.85f;
                move += tang * 0.95f;

                // Dodge enemy bullets (karma orbs, imp shots)
                if (_eb49 != null)
                {
                    for (int i = 0; i < _eb49.Count; i++)
                    {
                        var b = _eb49[i]; if (b == null || !b.alive) continue;
                        Vector2 rel = _heroPos - b.p;
                        float d = rel.magnitude;
                        if (d < 2.6f)
                        {
                            Vector2 bv = b.v.sqrMagnitude > 0.01f ? b.v.normalized : Vector2.right;
                            Vector2 perp = new Vector2(-bv.y, bv.x);
                            float side = Vector2.Dot(rel, perp) >= 0f ? 1f : -1f;
                            move += (perp * side * 2.2f + rel.normalized * 0.9f) * (1f - d / 2.6f);
                        }
                    }
                }

                // Dodge Floor 10 boss hazards (boomerang wheels + karma rings + melee cleave)
                if (inBoss)
                {
                    for (int i = 0; i < _zl10Wheels.Count; i++)
                    {
                        var w = _zl10Wheels[i];
                        Vector2 rel = _heroPos - w.pos;
                        float d = rel.magnitude;
                        if (d < 3.4f) move += rel.normalized * (3.2f * (1f - d / 3.4f));
                    }
                    for (int i = 0; i < _zl10Spokes.Count; i++)
                    {
                        var s = _zl10Spokes[i];
                        Vector2 rel = _heroPos - s.pos;
                        float d = rel.magnitude;
                        if (d < 2.2f) move += rel.normalized * (3.6f * (1f - d / 2.2f));
                    }
                    if (_zl10St == ZlStCleave && dT < 4.2f)
                        move -= dirT * 2.2f;
                }

                // Soft arena centering pull so hero never hugs corners
                Vector2 toC = center - _heroPos;
                if (toC.magnitude > 6.5f) move += toC.normalized * 1.1f;

                return move.sqrMagnitude > 0.01f ? move.normalized : tang;
            }

            // ---- Segment 1: Floor 10 Normal Fight Room (5.0 s = 150 frames) ----
            Arena2239(out var nLo, out var nHi);
            Vector2 nCenter = (nLo + nHi) * 0.5f;
            float normT = 0f;
            for (int k = 0; k < 150; k++)
            {
                pendingLevels = 0;
                if (mode != Mode.Play) mode = Mode.Play;
                if (hp < maxHp * 0.45f) hp = maxHp * 0.85f;

                Enemy nearest = null; float bestD = 999f;
                if (_en != null)
                {
                    for (int i = 0; i < _en.Length; i++)
                    {
                        var e = _en[i]; if (e == null || !e.alive || e.boss) continue;
                        float d = (e.pos - _heroPos).sqrMagnitude;
                        if (d < bestD) { bestD = d; nearest = e; }
                    }
                }
                Vector2 tgt = nearest != null ? nearest.pos : nCenter + new Vector2(3f, 0f);
                _f10PlayMove = SteerPro(nCenter, tgt, false, normT);
                atMouse986 = tgt;
                HInput.AtLmb = true;
                HInput.AtRmb = (k == 55 || k == 120);
                HInput.AtDash = (k == 80);
                HInput.AtUlt = false;

                yield return GrabFrame();
                if (k == 65) normShotF = fIdx - 1;
                normT += 1f / 30f;
            }

            // ---- Segment 2: Floor 10 Boss Room — King Wheel-Turner (19.0 s = 570 frames) ----
            HInput.AtLmb = HInput.AtRmb = HInput.AtDash = HInput.AtUlt = false;
            _f10PlayMove = Vector2.zero;
            _bossKind44 = -1;
            TmJumpBoss();
            for (int w = 0; w < 90 && !BossAlive; w++) yield return null;
            for (int w = 0; w < 16; w++) yield return null;
            // Deterministic move bag order for showcase: 0 (Relic Staff Cleave) -> 1 (Boomerang Wheel) -> 2 (Six-Paths Gore Eruption)
            _zl10Bag.Clear();
            _zl10Bag.Add(0);
            _zl10Bag.Add(1);
            _zl10Bag.Add(2);
            _zl10T = 0.70f;

            Arena2239(out var bLo, out var bHi);
            Vector2 bCenter = (bLo + bHi) * 0.5f;
            float bossT = 0f;
            int rollCd = 0;
            for (int k = 0; k < 570; k++)
            {
                pendingLevels = 0;
                if (mode != Mode.Play) mode = Mode.Play;
                if (hp < maxHp * 0.40f) hp = maxHp * 0.80f;
                // Keep boss alive through the full 3-move showcase so all 3 attacks shine
                if (_boss != null && BossAlive && _boss.hp < _boss.maxHp * 0.35f) _boss.hp = _boss.maxHp * 0.42f;

                Vector2 bPos = (_boss != null && BossAlive) ? _boss.pos : bCenter;
                float dBoss = (bPos - _heroPos).magnitude;

                _f10PlayMove = SteerPro(bCenter, bPos, true, bossT);
                atMouse986 = bPos;
                HInput.AtLmb = true;

                // Timed pro roll when cleave is about to strike or boomerang wheel sweeps close
                bool threatClose = (_zl10St == ZlStCleave && _zl10Sub == 1 && _zl10SubT < 0.16f && dBoss < 4.1f);
                if (!threatClose)
                {
                    for (int i = 0; i < _zl10Wheels.Count; i++)
                        if ((_zl10Wheels[i].pos - _heroPos).magnitude < 1.9f) { threatClose = true; break; }
                }
                HInput.AtDash = (threatClose && rollCd <= 0);
                if (HInput.AtDash) rollCd = 42;
                else if (rollCd > 0) rollCd--;

                // Punish openings with RMB / R
                HInput.AtRmb = (k % 95 == 45);
                HInput.AtUlt = (k == 260);

                yield return GrabFrame();

                // Record prime verification frame indices
                if (cleaveShotF < 0 && _zl10Arcs.Count > 0) cleaveShotF = fIdx - 1;
                if (wheelShotF < 0 && _zl10Wheels.Count > 0 && _zl10Wheels[0].t > 0.45f) wheelShotF = fIdx - 1;
                if (eruptShotF < 0 && _zl10Spokes.Count > 0)
                {
                    int er = 0;
                    for (int i = 0; i < _zl10Spokes.Count; i++) if (_zl10Spokes[i].erupted) er++;
                    if (er >= 2) eruptShotF = fIdx - 1;
                }
                bossT += 1f / 30f;
            }

            HInput.AtLmb = HInput.AtRmb = HInput.AtDash = HInput.AtUlt = false;
            _f10PlayMove = Vector2.zero;
            atMouse986 = null;
            Time.captureFramerate = 0;
            Destroy(tex);

            string meta = "{\n"
                + "  \"totalFrames\": " + fIdx + ",\n"
                + "  \"fps\": 30,\n"
                + "  \"width\": " + Screen.width + ",\n"
                + "  \"height\": " + Screen.height + ",\n"
                + "  \"normShotF\": " + normShotF + ",\n"
                + "  \"cleaveShotF\": " + cleaveShotF + ",\n"
                + "  \"wheelShotF\": " + wheelShotF + ",\n"
                + "  \"eruptShotF\": " + eruptShotF + ",\n"
                + "  \"monksSpawned\": " + sh10MonksSpawned + ",\n"
                + "  \"wardensSpawned\": " + sh10WardensSpawned + ",\n"
                + "  \"zl10Moves\": " + zl10Moves + ",\n"
                + "  \"zl10Cleaves\": " + zl10Cleaves + ",\n"
                + "  \"zl10WheelsThrown\": " + zl10WheelsThrown + ",\n"
                + "  \"zl10GorePillars\": " + zl10GorePillars + ",\n"
                + "  \"zl10OrbRings\": " + zl10OrbRings + "\n"
                + "}\n";
            System.IO.File.WriteAllText(System.IO.Path.Combine(outDir, "capture_meta.json"), meta);
            Debug.Log("[Floor10Playtest] Done! " + meta.Replace("\n", " "));
            Application.Quit(0);
        }
    }
}
