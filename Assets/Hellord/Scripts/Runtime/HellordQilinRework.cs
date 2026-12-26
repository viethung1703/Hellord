using System.Collections.Generic;
using PixelFXPack;
using UnityEngine;

// Boss 4: Qilin Chariot (Burning Hell) v2 rework:
// Drops all recycled spiral / generic fan / gapped-ring patterns and old procedural fire overlays (Bs950Breath, QilinChariotFX).
// Uses MoneyMaker's 7 hand-pixelled Endesga 32 native 1x assets in Resources/HellordArt/QilinFX2301/ + Burning Hell ws_bullet_burning.png,
// standard unlit alpha-blended SpriteRenderers, room-bounds clamping, QilinWallUnstick2295, Phase 2 at 50% HP, and a 6-move shuffle bag:
//   0. Twin Chariot Wheel Ruts (qilin_wheel_ruts): lane tell -> chariot rush stamping qilin_wheel_rut.png decals along the path ->
//      tracks ignite sequentially tail-to-head with qilin_impact_burst.png, launching perpendicular staggered qilin_dart.png fire curtains
//      with rhythmic safe weave gaps (Phase 2: quick enraged double-charge drift).
//   1. Splitting Magma Mortars (qilin_magma_mortars): rears up and lobs 3 (P1) / 5 (P2) qilin_bomb.png cluster bombs along parabolic arcs
//      (ground shadow + rising/falling Y) onto spread-out telegraphed spots -> qilin_stomp_scorch.png + qilin_impact_burst.png +
//      geometric 4-way (+ / x alternating; P2 double-pulse + then x) qilin_dart.png burst.
//   2. Ricochet Flaming Chariot Wheels (qilin_ricochet_wheels): launches 2 (P1) / 3 (P2) qilin_wheel.png (4f @ 12fps, pre-spun spokes)
//      that ricochet off inner room walls 2 (P1) / 3 (P2) times, playing qilin_impact_burst.png + 3-ember ws_bullet_burning.png inward spray.
//   3. Sweeping Dragon Breath (qilin_breath_whip): NO floor warning (HM-58 v5, VH: "try no skill warning") -> Gungeon-style mouth charge-up
//      (pulsing flame core + inward-pulled embers at the open mouth, ~0.6s) -> long layered flame jet from the mouth sweeping 90 deg (P1) / 120 deg (P2)
//      (VH v5: "fire breath should like before with rotate but longer like right now").
//   4. Pincer Ember Gates (qilin_pincer_gates): hoof slam (qilin_stomp_scorch.png + qilin_impact_burst.png) summoning opposing edge-to-edge
//      curtains of qilin_dart.png bolts (alternating L<->R and T<->B, 2 waves P1 / 3 waves P2, ~2.4u staggered safe corridors) while Qilin stalks.
//   5. Checkerboard Wall Barrage (qilin_wall_barrage): Burning Hell's 4 dragon-head wall shooters (wsMode 5) firing alternating
//      North/South and West/East synchronized crossing-gate volleys of ws_bullet_burning.png while Qilin calmly stalks.
namespace Hellord
{
    public static class QilinFxArt2301
    {
        public const string Dir = "HellordArt/QilinFX2301/";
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
            else
            {
                Debug.LogWarning("[qilin2301] missing art: Resources/" + Dir + key + ".png");
            }
            _c[key] = arr;
            return arr;
        }

        public static Sprite[] BreathJet() => Slice("qilin_breath_jet", 6, new Vector2(0f, 0.5f));
        public static Sprite WheelRut() { var a = Slice("qilin_wheel_rut", 1, new Vector2(0.5f, 0.5f)); return a != null ? a[0] : null; }
        public static Sprite StompScorch() { var a = Slice("qilin_stomp_scorch", 1, new Vector2(0.5f, 0.5f)); return a != null ? a[0] : null; }
        public static Sprite[] Wheel() => Slice("qilin_wheel", 4, new Vector2(0.5f, 0.5f));
        public static Sprite[] Bomb() => Slice("qilin_bomb", 4, new Vector2(0.5f, 0.5f));
        public static Sprite[] Dart() => Slice("qilin_dart", 4, new Vector2(0.5f, 0.5f));
        public static Sprite[] ImpactBurst() => Slice("qilin_impact_burst", 5, new Vector2(0.5f, 0.5f));
        public static void ClearCache() => _c.Clear();
    }

    public partial class HellordGame
    {
        const int QilinStCool = 0, QilinStComboGap = 1,
            QilinStMeleeWait = 2,
            QilinStMortarTell = 3, QilinStMortarRun = 4,
            QilinStWheelTell = 5, QilinStWheelRun = 6,
            QilinStBreathTell = 7, QilinStBreathRun = 8,
            QilinStPincerTell = 9, QilinStPincerRun = 10,
            QilinStWallTell = 11, QilinStWallRun = 12;

        class QilinDecal2301
        {
            public SpriteRenderer sr;
            public float age, life, baseAlpha;
        }

        class QilinBurst2301
        {
            public SpriteRenderer sr;
            public float age, dur;
        }

        class QilinRutNode2301
        {
            public Vector2 pos, dir;
            public float timer;
            public int seq;
        }

        class QilinBomb2301
        {
            public Vector2 start, target;
            public float age, flightS, arcH;
            public bool diag;
            public SpriteRenderer sr, shadowSr;
        }

        class QilinSplitEcho2301
        {
            public Vector2 pos;
            public float timer;
            public bool diag;
        }

        class QilinWheel2301
        {
            public Vector2 pos, vel;
            public float age, life, hitCd;
            public int bouncesLeft;
            public SpriteRenderer sr;
        }

        int _qSt, _qLastMove = -1, _qComboLeft, _qSubI, _qSubLeft;
        float _qT, _qSubT, _qBreathT, _qAimDeg, _qBreathStartDeg, _qBreathSweepDeg, _qBreathDur, _qBreathAge, _qBreathDmgCd, _qBreathEmberCd;
        bool _qLockFaceWest;
        // HM-58 v3: Qilin fire breath size (VH: "too small and short, make it longer"). Jet art is 96x36 px per frame (~90 px = 5.6u long, ~26 px = 1.6u thick) at PPU 16; was drawn at 1.05x.
        const float QilinBreathLenScale58 = 1.70f, QilinBreathWidScale58 = 1.45f;
        const float QilinBreathReach58 = 9.6f, QilinBreathHalfW58 = 1.30f;
        const float QilinBreathConeScale58 = 2.0f;
        // HM-58 v4: forward flame BURST, no sweep. Surge out of the mouth -> roar hold -> break-up fade.
        const float QilinBurstSurge58 = 0.16f, QilinBurstHoldEnd58 = 0.92f, QilinBurstEnd58 = 1.28f, QilinBurstEndP258 = 1.42f;
        const float QilinBurstLaneHalfH58 = 1.30f; // warning lane half-height = hitbox half-width
        SpriteRenderer _qBreathCoreSr, _qBreathGlowSr, _qMuzzleSr;
        bool _qBurstScorched;
        // HM-58 v5: no floor warning on fire breath; Gungeon-style mouth charge-up tell (flame core + inward-pulled embers) instead.
        const float QilinBreathTellS58 = 0.60f;
        const float QilinSweepDur58 = 1.50f, QilinSweepDurP258 = 1.70f; // pre-v4 sweep durations
        const float QilinSweepFadeS58 = 0.24f;
        class QilinChargeSpark58 { public SpriteRenderer sr; public Vector2 from; public float age, life, size; }
        readonly List<QilinChargeSpark58> _qChargeSparks58 = new List<QilinChargeSpark58>();
        SpriteRenderer _qChargeCoreSr58, _qChargeHaloSr58;
        float _qChargeSparkCd58, _qChargeT58;
        Vector2 _qLastRutPos;
        bool _qHasLastRut;
        int _qRutSeq;
        bool _qPincerVertical;

        readonly List<int> _qBag = new List<int>();
        readonly List<QilinDecal2301> _qDecals = new List<QilinDecal2301>();
        readonly List<QilinBurst2301> _qBursts = new List<QilinBurst2301>();
        readonly List<QilinRutNode2301> _qRutNodes = new List<QilinRutNode2301>();
        readonly List<QilinBomb2301> _qBombs = new List<QilinBomb2301>();
        readonly List<QilinSplitEcho2301> _qSplitEchoes = new List<QilinSplitEcho2301>();
        readonly List<QilinWheel2301> _qWheels = new List<QilinWheel2301>();
        SpriteRenderer _qBreathSr;

        // Telemetry counters
        public int qilinMoves2295;
        public int qilinRuts2301, qilinMortars2301, qilinWheels2301, qilinBreaths2301, qilinPincers2301, qilinWalls2301;
        public int qilinWheelBounces2301, qilinBombSplits2301;

        bool QilinReworkActive => On2239 && Script2239 && T2239.qilinReworkOn && BossKind44 == 4;

        // Stand still during tells, planted breath/mortar/wheel windups, melee wait, and short post-move breath pause.
        // During Pincer Ember Gates (run) and Checkerboard Wall Barrage (run), Qilin stalks calmly!
        bool QilinHold2295 => QilinReworkActive && (
            _qSt == QilinStMeleeWait ||
            _qSt == QilinStMortarTell || _qSt == QilinStMortarRun ||
            _qSt == QilinStWheelTell || _qSt == QilinStWheelRun ||
            _qSt == QilinStBreathTell || _qSt == QilinStBreathRun ||
            _qSt == QilinStPincerTell ||
            _qSt == QilinStWallTell ||
            (_qSt == QilinStCool && _qBreathT > 0f));

        float QilinWalkMul2295
        {
            get
            {
                if (!QilinReworkActive) return 1f;
                if (_qSt == QilinStWallRun || _qSt == QilinStPincerRun) return T2239.qilinWallWalkMul;
                return _p2_2239 ? 0.86f : 0.74f;
            }
        }

        void ClearQilinVfx2301()
        {
            for (int i = 0; i < _qDecals.Count; i++) if (_qDecals[i].sr != null) Destroy(_qDecals[i].sr.gameObject);
            _qDecals.Clear();
            for (int i = 0; i < _qBursts.Count; i++) if (_qBursts[i].sr != null) Destroy(_qBursts[i].sr.gameObject);
            _qBursts.Clear();
            for (int i = 0; i < _qBombs.Count; i++)
            {
                if (_qBombs[i].sr != null) Destroy(_qBombs[i].sr.gameObject);
                if (_qBombs[i].shadowSr != null) Destroy(_qBombs[i].shadowSr.gameObject);
            }
            _qBombs.Clear();
            for (int i = 0; i < _qWheels.Count; i++) if (_qWheels[i].sr != null) Destroy(_qWheels[i].sr.gameObject);
            _qWheels.Clear();
            _qRutNodes.Clear();
            _qSplitEchoes.Clear();
            HideQilinBurst58();
        }

        void ResetQilinRework2295()
        {
            ClearQilinVfx2301();
            _qSt = QilinStCool;
            _qT = T2239 != null ? Mathf.Max(0.60f, T2239.bp2239FirstS - 0.75f) : 0.95f;
            _qBreathT = 0f;
            _qLastMove = -1; _qComboLeft = 0; _qSubI = 0; _qSubLeft = 0; _qSubT = 0f;
            _qHasLastRut = false; _qRutSeq = 0; _qPincerVertical = false;
            _qBag.Clear();
            qilinMoves2295 = 0;
            qilinRuts2301 = qilinMortars2301 = qilinWheels2301 = qilinBreaths2301 = qilinPincers2301 = qilinWalls2301 = 0;
            qilinWheelBounces2301 = qilinBombSplits2301 = 0;
        }

        float QilinBulletDmg(float mul = 1f) => BBulletDmg * T2239.bossDamageMul * (1f + T2239.floorBossDmgGrowth * FloorIdx) * mul;

        /// <summary>Fire a native 1x Burning Hell projectile: dart=true uses MoneyMaker's qilin_dart.png rotated to velocity;
        /// dart=false uses Burning Hell's ws_bullet_burning.png flame orb.</summary>
        EB49 QilinFire1x(Vector2 at, Vector2 dir, float speed, float radius, float dmgMul = 1f, bool dart = false, float drag = 0f, float lifeOverride = 0f)
        {
            var b = Fire49(at, dir.normalized * speed, radius, QilinBulletDmg(dmgMul), E32(dart ? 0xfee761 : 0xf77622), "ember_pearl");
            if (b != null)
            {
                b.boss2239 = true;
                b.drag1998 = drag;
                b.life = lifeOverride > 0f ? lifeOverride : Mathf.Max(b.life, T2239.bp2239LifeS);
                bp2239Fired++;
                StyleQilinBullet2301(b, dart);
            }
            return b;
        }

        void StyleQilinBullet2301(EB49 b, bool dart)
        {
            if (b.sr == null) return;
            var strip = dart ? QilinFxArt2301.Dart() : BossWsArt2239.BulletStrip("burning");
            if (strip == null) strip = BossWsArt2239.BulletStrip("burning");
            if (strip == null) return;
            b.own1998 = true;
            b.wsFr2239 = strip;
            b.wsAge2239 = 0f;
            b.lanceRot2294 = dart;
            b.sr.sprite = strip[0];
            b.sr.color = Color.white;
            if (b.core != null) b.core.enabled = false;
            b.sr.transform.localScale = Vector3.one;
            b.sr.transform.localRotation = Quaternion.identity;
            if (b.lanceRot2294) AimLance2294(b);
        }

        // ---------------- Pooled/Managed VFX helpers (native 1x MoneyMaker art) ----------------
        void SpawnQilinDecal2301(Sprite sp, Vector2 worldPos, float rotDeg, float lifeS, float alpha = 1f)
        {
            if (sp == null) return;
            var sr = NewSR("qilin_decal", transform, sp, T2239.bossWarnOrder948 - 5);
            sr.transform.position = new Vector3(worldPos.x, worldPos.y, 0f);
            sr.transform.rotation = Quaternion.Euler(0f, 0f, rotDeg);
            sr.transform.localScale = Vector3.one;
            sr.color = new Color(1f, 1f, 1f, alpha);
            _qDecals.Add(new QilinDecal2301 { sr = sr, age = 0f, life = lifeS, baseAlpha = alpha });
        }

        void SpawnQilinImpact2301(Vector2 worldPos, float yOffset = 0.45f)
        {
            var fr = QilinFxArt2301.ImpactBurst();
            if (fr == null || fr.Length == 0) return;
            var sr = NewSR("qilin_burst", transform, fr[0], T2239.bulletSort49 + 3);
            sr.transform.position = new Vector3(worldPos.x, worldPos.y + yOffset, 0f);
            sr.transform.localScale = Vector3.one;
            sr.color = Color.white;
            _qBursts.Add(new QilinBurst2301 { sr = sr, age = 0f, dur = fr.Length / 15f });
        }

        void UpdateQilinVfx2301(float dt)
        {
            // Decals (wheel ruts + stomp scorches)
            for (int i = _qDecals.Count - 1; i >= 0; i--)
            {
                var d = _qDecals[i];
                d.age += dt;
                if (d.age >= d.life || d.sr == null)
                {
                    if (d.sr != null) Destroy(d.sr.gameObject);
                    _qDecals.RemoveAt(i);
                    continue;
                }
                float fadeStart = d.life * 0.55f;
                float a = d.age > fadeStart ? d.baseAlpha * Mathf.Clamp01(1f - (d.age - fadeStart) / Mathf.Max(0.01f, d.life - fadeStart)) : d.baseAlpha;
                d.sr.color = new Color(1f, 1f, 1f, a);
            }

            // One-shot impact bursts (5 frames @ 15 fps)
            var burstFr = QilinFxArt2301.ImpactBurst();
            for (int i = _qBursts.Count - 1; i >= 0; i--)
            {
                var b = _qBursts[i];
                b.age += dt;
                if (b.age >= b.dur || b.sr == null || burstFr == null)
                {
                    if (b.sr != null) Destroy(b.sr.gameObject);
                    _qBursts.RemoveAt(i);
                    continue;
                }
                int idx = Mathf.Clamp(Mathf.FloorToInt((b.age / b.dur) * burstFr.Length), 0, burstFr.Length - 1);
                b.sr.sprite = burstFr[idx];
            }

            // Sequential tail-to-head wheel rut ignitions -> perpendicular staggered qilin_dart fire curtains
            for (int i = _qRutNodes.Count - 1; i >= 0; i--)
            {
                var n = _qRutNodes[i];
                n.timer -= dt;
                if (n.timer > 0f) continue;
                SpawnQilinImpact2301(n.pos, 0.20f);
                if ((n.seq & 1) == 0) HellordAudio.Play("fire_pillar_erupt", 1.25f);
                Vector2 perp = new Vector2(-n.dir.y, n.dir.x);
                float spd = _p2_2239 ? 5.1f : 4.4f;
                // Rhythmic weave stagger: alternate slight forward/back offset + small speed delta between even/odd nodes
                float alongOff = (n.seq & 1) == 0 ? 0.30f : -0.30f;
                float spdMul = (n.seq & 1) == 0 ? 1.0f : 0.86f;
                Vector2 origin = n.pos + n.dir * alongOff;
                QilinFire1x(origin + perp * 0.35f, perp, spd * spdMul, 0.17f, 0.85f, true);
                QilinFire1x(origin - perp * 0.35f, -perp, spd * spdMul, 0.17f, 0.85f, true);
                _qRutNodes.RemoveAt(i);
            }

            // Parabolic Magma Cluster Bombs
            var bombFr = QilinFxArt2301.Bomb();
            for (int i = _qBombs.Count - 1; i >= 0; i--)
            {
                var m = _qBombs[i];
                m.age += dt;
                float u = Mathf.Clamp01(m.age / Mathf.Max(0.1f, m.flightS));
                Vector2 gPos = Vector2.Lerp(m.start, m.target, u);
                float yArc = 4f * m.arcH * u * (1f - u);
                if (m.sr != null)
                {
                    m.sr.transform.position = new Vector3(gPos.x, gPos.y + 0.55f + yArc, 0f);
                    if (bombFr != null && bombFr.Length > 0)
                        m.sr.sprite = bombFr[Mathf.FloorToInt(m.age * 9f) % bombFr.Length];
                }
                if (m.shadowSr != null)
                {
                    m.shadowSr.transform.position = new Vector3(gPos.x, gPos.y, 0f);
                    float s = Mathf.Lerp(0.45f, 1.0f, 1f - 0.55f * (4f * u * (1f - u)));
                    m.shadowSr.transform.localScale = new Vector3(s * 0.9f, s * 0.5f, 1f);
                }
                if (u >= 1f)
                {
                    if (m.sr != null) Destroy(m.sr.gameObject);
                    if (m.shadowSr != null) Destroy(m.shadowSr.gameObject);
                    DetonateQilinBomb2301(m.target, m.diag);
                    _qBombs.RemoveAt(i);
                }
            }

            // Phase 2 second-pulse geometric echoes (+ then x)
            for (int i = _qSplitEchoes.Count - 1; i >= 0; i--)
            {
                var s = _qSplitEchoes[i];
                s.timer -= dt;
                if (s.timer > 0f) continue;
                FireQilinCrossDarts2301(s.pos, s.diag, _p2_2239 ? 4.8f : 4.2f);
                SpawnQilinImpact2301(s.pos, 0.30f);
                _qSplitEchoes.RemoveAt(i);
            }

            // Ricochet Flaming Chariot Wheels
            var wheelFr = QilinFxArt2301.Wheel();
            Arena2239(out var lo, out var hi);
            float pad = 0.65f;
            float minX = lo.x + pad, maxX = hi.x - pad, minY = lo.y + pad, maxY = hi.y - pad;
            for (int i = _qWheels.Count - 1; i >= 0; i--)
            {
                var w = _qWheels[i];
                w.age += dt;
                w.life -= dt;
                if (w.hitCd > 0f) w.hitCd -= dt;
                w.pos += w.vel * dt;

                bool bounced = false;
                Vector2 inward = Vector2.zero;
                if (w.pos.x < minX) { w.pos.x = minX; w.vel.x = Mathf.Abs(w.vel.x); bounced = true; inward += Vector2.right; }
                else if (w.pos.x > maxX) { w.pos.x = maxX; w.vel.x = -Mathf.Abs(w.vel.x); bounced = true; inward += Vector2.left; }
                if (w.pos.y < minY) { w.pos.y = minY; w.vel.y = Mathf.Abs(w.vel.y); bounced = true; inward += Vector2.up; }
                else if (w.pos.y > maxY) { w.pos.y = maxY; w.vel.y = -Mathf.Abs(w.vel.y); bounced = true; inward += Vector2.down; }

                if (bounced)
                {
                    if (w.bouncesLeft > 0)
                    {
                        w.bouncesLeft--;
                        qilinWheelBounces2301++;
                        SpawnQilinImpact2301(w.pos, 0.45f);
                        HellordAudio.Play("fireball_impact", 1.15f);
                        ScreenShake.Add(0.6f, 0.10f);
                        // Shed 3-ember ws_bullet_burning spray inward on each wall bounce
                        if (inward.sqrMagnitude < 0.01f) inward = -w.vel.normalized;
                        float baseDeg = Mathf.Atan2(inward.y, inward.x) * Mathf.Rad2Deg;
                        for (int k = -1; k <= 1; k++)
                        {
                            float a = (baseDeg + k * 32f) * Mathf.Deg2Rad;
                            QilinFire1x(w.pos, new Vector2(Mathf.Cos(a), Mathf.Sin(a)), 3.9f, 0.18f, 0.80f, false);
                        }
                    }
                    else
                    {
                        SpawnQilinImpact2301(w.pos, 0.45f);
                        if (w.sr != null) Destroy(w.sr.gameObject);
                        _qWheels.RemoveAt(i);
                        continue;
                    }
                }

                if (w.life <= 0f)
                {
                    SpawnQilinImpact2301(w.pos, 0.45f);
                    if (w.sr != null) Destroy(w.sr.gameObject);
                    _qWheels.RemoveAt(i);
                    continue;
                }

                if (w.sr != null)
                {
                    w.sr.transform.position = new Vector3(w.pos.x, w.pos.y + 0.55f, 0f);
                    if (wheelFr != null && wheelFr.Length > 0)
                        w.sr.sprite = wheelFr[Mathf.FloorToInt(w.age * 12f) % wheelFr.Length];
                }

                if (mode == Mode.Play && w.hitCd <= 0f)
                {
                    float dh = (_heroPos - w.pos).magnitude;
                    if (dh < 0.55f + GfHeroBulletR1972)
                    {
                        int h0 = heroHits;
                        HurtHero(QilinBulletDmg(1.05f), "qilin_wheel");
                        if (heroHits > h0) w.hitCd = 0.45f;
                    }
                }
            }
        }

        void DetonateQilinBomb2301(Vector2 at, bool diag)
        {
            qilinBombSplits2301++;
            SpawnQilinDecal2301(QilinFxArt2301.StompScorch(), at, 0f, 3.8f, 1.0f);
            SpawnQilinImpact2301(at, 0.35f);
            HellordAudio.Play("fireball_impact", 0.95f);
            ScreenShake.Add(0.8f, 0.12f);

            if (mode == Mode.Play && (_heroPos - at).magnitude < 0.92f)
                HurtHero(QilinBulletDmg(0.95f), "qilin_mortar");

            float spd = _p2_2239 ? 4.8f : 4.3f;
            FireQilinCrossDarts2301(at, diag, spd);
            if (_p2_2239)
            {
                _qSplitEchoes.Add(new QilinSplitEcho2301 { pos = at, timer = 0.30f, diag = !diag });
            }
        }

        void FireQilinCrossDarts2301(Vector2 at, bool diag, float speed)
        {
            float baseDeg = diag ? 45f : 0f;
            for (int k = 0; k < 4; k++)
            {
                float a = (baseDeg + k * 90f) * Mathf.Deg2Rad;
                QilinFire1x(at, new Vector2(Mathf.Cos(a), Mathf.Sin(a)), speed, 0.18f, 0.85f, true);
            }
        }

        void QilinWallUnstick2295(float dt)
        {
            if (_boss == null || QilinHold2295 || _bs != BS.Walk) return;
            BossBounds(out var lo, out var hi);
            Vector2 c = (lo + hi) * 0.5f;
            Vector2 p = _boss.pos;
            Vector2 push = Vector2.zero;
            if (p.x < lo.x + 1.5f) push.x += (lo.x + 1.5f - p.x);
            else if (p.x > hi.x - 1.5f) push.x -= (p.x - (hi.x - 1.5f));
            if (p.y < lo.y + 1.3f) push.y += (lo.y + 1.3f - p.y);
            else if (p.y > hi.y - 1.3f) push.y -= (p.y - (hi.y - 1.3f));
            Vector2 probe = p;
            if (BossKitClamp2174(ref probe))
            {
                Vector2 toC = c - p;
                if (toC.sqrMagnitude > 0.01f) push += toC.normalized * 1.6f;
            }
            if (push.sqrMagnitude > 0.001f)
            {
                _boss.pos += push.normalized * Mathf.Min(push.magnitude, _boss.speed * 0.90f) * dt;
                BossKitClamp2174(ref _boss.pos);
            }
        }

        // ---------------- hooks from HellordV44 Blazing Charge ('C') -> Twin Chariot Wheel Ruts ----------------
        void QilinChargeWakeTick2295(Vector2 at, Vector2 dir, float dt)
        {
            if (!QilinReworkActive) return;
            if (_qHasLastRut && (at - _qLastRutPos).magnitude < 1.55f) return;
            _qLastRutPos = at;
            _qHasLastRut = true;
            float deg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            SpawnQilinDecal2301(QilinFxArt2301.WheelRut(), at, deg, 3.8f, 1.0f);
            // Queue sequential tail-to-head ignition after ~0.50s
            _qRutNodes.Add(new QilinRutNode2301
            {
                pos = at,
                dir = dir.normalized,
                timer = 0.50f + _qRutSeq * 0.11f,
                seq = _qRutSeq
            });
            _qRutSeq++;
        }

        void QilinChargeWallBurst2295(Vector2 at, Vector2 dir)
        {
            if (!QilinReworkActive) return;
            _qHasLastRut = false;
            SpawnQilinDecal2301(QilinFxArt2301.StompScorch(), at, 0f, 3.5f, 1.0f);
            SpawnQilinImpact2301(at, 0.35f);
        }

        // ---------------- wsMode 5: Checkerboard Wall Barrage (called from HellordBossScript2239) ----------------
        void QilinCheckerWallShot2301(WS2239 w, BossPat2239 p)
        {
            Arena2239(out var lo, out var hi);
            float spd = p.speed;
            int parity = w.shotI & 1;

            if (w.wall == 0)
            {
                // Synchronized N->S checkerboard columns (only FirstNorth spawns the full row so both N heads animate cleanly)
                if (w != FirstNorth2239()) { w.shotI++; return; }
                int cols = 9;
                float y = Mathf.Max(w.muzzle.y, hi.y - 0.15f);
                for (int i = 0; i < cols; i++)
                {
                    if ((i & 1) != parity) continue; // alternating checkerboard columns (~2.4-2.8u safe lanes)
                    float x = Mathf.Lerp(lo.x + 0.7f, hi.x - 0.7f, (i + 0.5f) / cols);
                    var b = Fire49(new Vector2(x, y), Vector2.down * spd, p.radius, BulletDmg2239(p), E32(p.colorHex), p.bullet);
                    if (b == null) break;
                    b.boss2239 = true; b.wsShot2239 = true; b.wsIn2239 = true;
                    StyleWsBullet2239(b);
                    b.life = Mathf.Max(b.life, T2239.bp2239LifeS);
                    ws2239Shots++; bp2239Fired++;
                }
                w.shotI++;
            }
            else
            {
                // Synchronized W->E (wall==1) and E->W (wall==2) checkerboard rows, opposite parity between W and E!
                int rows = 6;
                bool isWest = w.wall == 1;
                float x = isWest ? Mathf.Min(w.muzzle.x, lo.x + 0.15f) : Mathf.Max(w.muzzle.x, hi.x - 0.15f);
                Vector2 dir = isWest ? Vector2.right : Vector2.left;
                int wantParity = isWest ? parity : (1 - parity);
                for (int i = 0; i < rows; i++)
                {
                    if ((i & 1) != wantParity) continue;
                    float y = Mathf.Lerp(lo.y + 0.75f, hi.y - 0.75f, (i + 0.5f) / rows);
                    var b = Fire49(new Vector2(x, y), dir * spd, p.radius, BulletDmg2239(p), E32(p.colorHex), p.bullet);
                    if (b == null) break;
                    b.boss2239 = true; b.wsShot2239 = true; b.wsIn2239 = true;
                    StyleWsBullet2239(b);
                    b.life = Mathf.Max(b.life, T2239.bp2239LifeS);
                    ws2239Shots++; bp2239Fired++;
                }
                w.shotI++;
            }
        }

        // ---------------- Move selection (6-move shuffle bag, zero recycled patterns) ----------------
        void RefillQilinBag2295()
        {
            _qBag.Clear();
            // Interleave chariot/physical moves (0 Ruts, 2 Wheels, 3 BreathWhip) with arena-control moves (1 Mortars, 4 PincerGates, 5 CheckerWall)
            var grpA = new List<int> { 0, 2, 3 };
            var grpB = new List<int> { 1, 4 };
            if (ShooterReady2239()) grpB.Add(5);
            for (int i = grpA.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); int t = grpA[i]; grpA[i] = grpA[j]; grpA[j] = t; }
            for (int i = grpB.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); int t = grpB[i]; grpB[i] = grpB[j]; grpB[j] = t; }
            bool aFirst = _qLastMove < 0 ? (Random.value < 0.5f) : (_qLastMove == 1 || _qLastMove == 4 || _qLastMove == 5);
            int max = Mathf.Max(grpA.Count, grpB.Count);
            for (int i = 0; i < max; i++)
            {
                if (aFirst)
                {
                    if (i < grpA.Count) _qBag.Add(grpA[i]);
                    if (i < grpB.Count) _qBag.Add(grpB[i]);
                }
                else
                {
                    if (i < grpB.Count) _qBag.Add(grpB[i]);
                    if (i < grpA.Count) _qBag.Add(grpA[i]);
                }
            }
            if (_qBag.Count > 1 && _qBag[0] == _qLastMove) { int f = _qBag[0]; _qBag.RemoveAt(0); _qBag.Add(f); }
        }

        int PickQilinMove2295()
        {
            if (_qBag.Count == 0) RefillQilinBag2295();
            for (int k = 0; k < _qBag.Count; k++)
            {
                int m = _qBag[k];
                if (m == 5 && !ShooterReady2239()) continue;
                if (m == _qLastMove && _qBag.Count > 1) continue;
                _qBag.RemoveAt(k);
                return m;
            }
            int fb = _qBag[0];
            _qBag.RemoveAt(0);
            return fb == 5 && !ShooterReady2239() ? 1 : fb;
        }

        void StartQilinMove2295(int move)
        {
            var T = T2239; var e = _boss;
            _qLastMove = move; qilinMoves2295++; sc2239Steps++; bp2239Patterns++;
            Vector2 toHero = _heroPos - e.pos;
            float dist = toHero.magnitude;
            _qAimDeg = toHero.sqrMagnitude > 0.001f ? Mathf.Atan2(toHero.y, toHero.x) * Mathf.Rad2Deg : -90f;
            _qLockFaceWest = toHero.x < 0f;
            if (DiyuBossB1CastFix53(4)) DiyuBossB1FaceDir53(4, toHero.x);
            else if (_bossBody != null) _bossBody.flipX = toHero.x < 0f;

            switch (move)
            {
                case 0: // Twin Chariot Wheel Ruts
                    qilinRuts2301++; sc2239Melee++; bp2239Last = sc2239Last = "qilin_wheel_ruts";
                    _qHasLastRut = false;
                    _qRutSeq = 0;
                    StartAtk44('C');
                    _qSt = QilinStMeleeWait;
                    _qSubT = 0f;
                    break;

                case 1: // Splitting Magma Mortars
                    qilinMortars2301++; sc2239Pats++; bp2239Last = sc2239Last = "qilin_magma_mortars";
                    _qSt = QilinStMortarTell;
                    _qT = 0.55f;
                    Play("stomp_windup", true);
                    HellordAudio.Play("oxhead_stomp_windup", 1.15f);
                    TellFX.DustPuff(e.pos, 5, 10);
                    break;

                case 2: // Ricochet Flaming Chariot Wheels
                    qilinWheels2301++; sc2239Pats++; bp2239Last = sc2239Last = "qilin_ricochet_wheels";
                    _qSt = QilinStWheelTell;
                    _qT = 0.65f;
                    Play("horn_windup", true);
                    HellordAudio.Play("oxhead_horn_windup", 1.2f);
                    {
                        if (DiyuBossB1CastFix53(4)) DiyuBossB1FaceDir53(4, toHero.x);
                        Vector2 wTellOrg = DiyuBossB1CastFix53(4) ? DiyuBossB1QilinWheel53() : e.pos; // HM-58: align wheel warning lanes with chariot wheel hub
                        Vector2 toW = _heroPos - wTellOrg;
                        if (toW.sqrMagnitude > 1e-4f) _qAimDeg = Mathf.Atan2(toW.y, toW.x) * Mathf.Rad2Deg;
                        int n = (_p2_2239 ? 3 : 2) + T2239.qilinExtraWheels57;
                        float spread = _p2_2239 ? 64f : 48f;
                        for (int k = 0; k < n; k++)
                        {
                            float deg = _qAimDeg + (n == 1 ? 0f : Mathf.Lerp(-spread * 0.5f, spread * 0.5f, k / (float)(n - 1)));
                            Vector2 d = new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad));
                            /* HM-58 v7: no floor lane warning on Boomerang Wheel */
                        }
                    }
                    TellFX.DustPuff(e.pos, 4, 8);
                    break;

                case 3: // Sweeping Dragon Breath (HM-58 v5: no floor warning, mouth charge-up tell, rotating sweep with v4 long reach)
                    qilinBreaths2301++; sc2239Melee++; bp2239Last = sc2239Last = "qilin_breath_whip";
                    _qSt = QilinStBreathTell;
                    _qT = QilinBreathTellS58;
                    // aim the sweep centre at the hero; the sweep starts half the arc to one side and rotates through the aim
                    Vector2 bMouthVis = DiyuBossB1CastFix53(4) ? DiyuBossB1Mouth53(false) : e.pos;
                    Vector2 toBM = _heroPos - bMouthVis;
                    if (toBM.sqrMagnitude > 1e-4f) _qAimDeg = Mathf.Atan2(toBM.y, toBM.x) * Mathf.Rad2Deg;
                    if (Mathf.Abs(toBM.x) > 0.01f) _qLockFaceWest = toBM.x < 0f;
                    if (DiyuBossB1CastFix53(4)) DiyuBossB1FaceDir53(4, toBM.x);
                    _qBreathSweepDeg = (_p2_2239 ? 120f : 90f) * (Random.value < 0.5f ? 1f : -1f);
                    _qBreathStartDeg = _qAimDeg - _qBreathSweepDeg * 0.5f;
                    _qBreathDur = _p2_2239 ? QilinSweepDurP258 : QilinSweepDur58;
                    _qBurstScorched = false;
                    _qChargeSparkCd58 = 0f; _qChargeT58 = 0f;
                    Play("horn_windup", true);
                    HellordAudio.Play("fire_pillar_telegraph", 1.05f);
                    // HM-58 v5: NO floor warning lane/cone for the fire breath; the mouth charge-up is the tell.
                    break;

                case 4: // Pincer Ember Gates
                    qilinPincers2301++; sc2239Pats++; bp2239Last = sc2239Last = "qilin_pincer_gates";
                    _qSt = QilinStPincerTell;
                    _qT = 0.58f;
                    _qSubI = 0;
                    _qSubLeft = _p2_2239 ? 3 : 2;
                    _qPincerVertical = Random.value < 0.5f;
                    Play("stomp_windup", true);
                    HellordAudio.Play("oxhead_stomp_windup", 1.1f);
                    TellFX.DustPuff(e.pos, 5, 10);
                    break;

                case 5: // Checkerboard Wall Barrage
                    qilinWalls2301++; sc2239WallSkills++; bp2239Last = sc2239Last = "qilin_wall_barrage";
                    _qSt = QilinStWallTell;
                    _qT = T.qilinWallTellS;
                    Play("roar", true);
                    HellordAudio.Play("oxhead_roar", 1.2f);
                    TellFX.DustPuff(e.pos, 6, 12);
                    break;
            }
            if (showDebug) Debug.Log("[qilin2301] move=" + bp2239Last + " p2=" + _p2_2239 + " dist=" + dist.ToString("0.1") + " t=" + runTime.ToString("0.0"));
        }

        void HideQilinBurst58()
        {
            if (_qBreathSr != null) _qBreathSr.enabled = false;
            if (_qBreathCoreSr != null) _qBreathCoreSr.enabled = false;
            if (_qBreathGlowSr != null) _qBreathGlowSr.enabled = false;
            if (_qMuzzleSr != null) _qMuzzleSr.enabled = false;
            HideQilinCharge58();
        }

        void HideQilinCharge58()
        {
            if (_qChargeCoreSr58 != null) _qChargeCoreSr58.enabled = false;
            if (_qChargeHaloSr58 != null) _qChargeHaloSr58.enabled = false;
            for (int i = 0; i < _qChargeSparks58.Count; i++)
            {
                if (_qChargeSparks58[i].sr != null) Destroy(_qChargeSparks58[i].sr.gameObject);
            }
            _qChargeSparks58.Clear();
        }

        /// <summary>HM-58 v5: Gungeon-style charge-up at Qilin's open mouth: pulsing bright flame core + halo, with embers pulled inward into the mouth.</summary>
        void UpdateQilinCharge58(Vector2 mouth, Vector2 aimDir, float dt)
        {
            _qChargeT58 += dt;
            float p = Mathf.Clamp01(_qChargeT58 / QilinBreathTellS58); // 0..1 through the windup
            var impFr = QilinFxArt2301.ImpactBurst();
            var dartFr = QilinFxArt2301.Dart();
            int order = T2239.bulletSort49 + 3;
            Vector2 core = mouth + aimDir * 0.12f; // right at the mouth, a touch ahead
            float flick = 0.92f + 0.08f * Mathf.Sin(_qChargeT58 * 42f);
            if (impFr != null && impFr.Length > 2)
            {
                if (_qChargeHaloSr58 == null) _qChargeHaloSr58 = NewSR("qilin_charge_halo58", transform, impFr[1], order - 1);
                if (_qChargeCoreSr58 == null) _qChargeCoreSr58 = NewSR("qilin_charge_core58", transform, impFr[0], order + 1);
                // outer orange halo grows and pulses faster as the breath gets close
                float hs = Mathf.Lerp(0.55f, 1.45f, p) * (1f + (0.06f + 0.08f * p) * Mathf.Sin(_qChargeT58 * (18f + 22f * p)));
                _qChargeHaloSr58.enabled = true;
                _qChargeHaloSr58.sprite = impFr[p < 0.5f ? 1 : 2];
                _qChargeHaloSr58.transform.position = new Vector3(core.x, core.y, 0f);
                _qChargeHaloSr58.transform.rotation = Quaternion.Euler(0f, 0f, _qChargeT58 * 140f);
                _qChargeHaloSr58.transform.localScale = new Vector3(hs, hs, 1f);
                _qChargeHaloSr58.color = new Color(1f, 0.62f, 0.45f, 0.55f + 0.35f * p);
                // bright white-yellow core
                float cs = Mathf.Lerp(0.35f, 1.05f, p * p * 0.6f + p * 0.4f) * flick;
                _qChargeCoreSr58.enabled = true;
                _qChargeCoreSr58.sprite = impFr[0];
                _qChargeCoreSr58.transform.position = new Vector3(core.x, core.y, 0f);
                _qChargeCoreSr58.transform.rotation = Quaternion.Euler(0f, 0f, -_qChargeT58 * 90f);
                _qChargeCoreSr58.transform.localScale = new Vector3(cs, cs, 1f);
                _qChargeCoreSr58.color = Color.white;
            }
            // inward-pulled embers
            _qChargeSparkCd58 -= dt;
            if (dartFr != null && dartFr.Length > 0 && _qChargeSparkCd58 <= 0f)
            {
                _qChargeSparkCd58 = Mathf.Lerp(0.075f, 0.035f, p);
                int n = p > 0.5f ? 2 : 1;
                for (int k = 0; k < n; k++)
                {
                    float a = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                    float r = Random.Range(1.3f, 2.3f);
                    Vector2 from = core + new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.8f);
                    var sr = NewSR("qilin_charge_ember58", transform, dartFr[Random.Range(0, dartFr.Length)], order);
                    sr.enabled = true;
                    sr.color = Color.white;
                    _qChargeSparks58.Add(new QilinChargeSpark58 { sr = sr, from = from, age = 0f, life = Random.Range(0.20f, 0.30f), size = Random.Range(0.55f, 0.85f) });
                }
            }
            for (int i = _qChargeSparks58.Count - 1; i >= 0; i--)
            {
                var sp = _qChargeSparks58[i];
                sp.age += dt;
                float u = sp.life > 0f ? sp.age / sp.life : 1f;
                if (u >= 1f || sp.sr == null)
                {
                    if (sp.sr != null) Destroy(sp.sr.gameObject);
                    _qChargeSparks58.RemoveAt(i);
                    continue;
                }
                float eu = u * u; // accelerate into the mouth
                Vector2 pos = Vector2.Lerp(sp.from, core, eu);
                Vector2 v = core - sp.from;
                sp.sr.transform.position = new Vector3(pos.x, pos.y, 0f);
                sp.sr.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg);
                float sc = sp.size * (1f - 0.55f * u);
                sp.sr.transform.localScale = new Vector3(sc, sc, 1f);
                sp.sr.sprite = dartFr != null && dartFr.Length > 0 ? dartFr[Mathf.FloorToInt(sp.age * 16f) % dartFr.Length] : sp.sr.sprite;
            }
        }

        /// <summary>HM-58 v4: one-shot qilin_impact_burst.png played at a chosen scale / fps (muzzle blast, flame pops along the burst).</summary>
        void SpawnQilinBurstScaled58(Vector2 worldPos, float scale, float fps)
        {
            var fr = QilinFxArt2301.ImpactBurst();
            if (fr == null || fr.Length == 0) return;
            var sr = NewSR("qilin_burst58", transform, fr[0], T2239.bulletSort49 + 3);
            sr.transform.position = new Vector3(worldPos.x, worldPos.y, 0f);
            sr.transform.localScale = new Vector3(scale, scale, 1f);
            sr.color = Color.white;
            _qBursts.Add(new QilinBurst2301 { sr = sr, age = 0f, dur = fr.Length / Mathf.Max(1f, fps) });
        }

        void EndQilinMove2295()
        {
            var T = T2239;
            HideQilinBurst58();
            if (_qComboLeft > 0)
            {
                _qComboLeft--;
                _qSt = QilinStComboGap;
                _qT = T.qilinComboGapS;
                if (_bs == BS.Walk) Play("idle", true);
                return;
            }
            _qSt = QilinStCool;
            _qT = _p2_2239
                ? Random.Range(T.qilinCoolP2Min, T.qilinCoolP2Max)
                : Random.Range(T.qilinCoolP1Min, T.qilinCoolP1Max);
            _qBreathT = T.qilinBreathPauseS;
            sc2239Rests++;
            if (_bs == BS.Walk) Play("idle", true);
        }

        void LaunchQilinMagmaMortars2301()
        {
            var e = _boss;
            Arena2239(out var lo, out var hi);
            int count = (_p2_2239 ? 5 : 3) + T2239.qilinExtraMortars57;
            float pad = 1.8f;
            var spots = new List<Vector2>(count);
            for (int i = 0; i < count; i++)
            {
                Vector2 cand = Vector2.zero;
                for (int tries = 0; tries < 24; tries++)
                {
                    if (i == 0 && tries < 8)
                    {
                        float a = Random.value * Mathf.PI * 2f;
                        cand = _heroPos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(1.4f, 2.8f);
                    }
                    else
                    {
                        cand = new Vector2(Random.Range(lo.x + pad, hi.x - pad), Random.Range(lo.y + pad, hi.y - pad));
                    }
                    cand.x = Mathf.Clamp(cand.x, lo.x + pad, hi.x - pad);
                    cand.y = Mathf.Clamp(cand.y, lo.y + pad, hi.y - pad);
                    bool ok = true;
                    for (int j = 0; j < spots.Count; j++) if ((spots[j] - cand).magnitude < 3.0f) { ok = false; break; }
                    if (ok) break;
                }
                spots.Add(cand);
            }

            var bombFr = QilinFxArt2301.Bomb();
            Sprite bombSp = (bombFr != null && bombFr.Length > 0) ? bombFr[0] : null;
            Sprite shadSp = Disc49();
            bool cf53 = DiyuBossB1CastFix53(4); Vector2 hand53 = cf53 ? DiyuBossB1Hand53() : e.pos; // HM-53 cast fix: bombs lobbed from the rider's raised hand
            for (int i = 0; i < spots.Count; i++)
            {
                float flightS = 1.05f + i * 0.14f;
                /* HM-58 v7: no floor landing warning on Fire Bomb */
                SpriteRenderer sr = bombSp != null ? NewSR("qilin_bomb", transform, bombSp, T2239.bulletSort49 + 2) : null;
                if (sr != null) { sr.color = Color.white; sr.transform.localScale = Vector3.one; sr.transform.position = cf53 ? new Vector3(hand53.x, hand53.y, 0f) : new Vector3(e.pos.x, e.pos.y + 0.7f, 0f); }
                SpriteRenderer sh = shadSp != null ? NewSR("qilin_bomb_sh", transform, shadSp, T2239.bossWarnOrder948 - 2) : null;
                if (sh != null) { sh.color = new Color(0.09f, 0.08f, 0.14f, 0.42f); sh.transform.position = new Vector3(e.pos.x, e.pos.y, 0f); }
                _qBombs.Add(new QilinBomb2301
                {
                    start = cf53 ? hand53 - Vector2.up * 0.55f : e.pos, // flight adds +0.55 visual lift
                    target = spots[i],
                    age = 0f,
                    flightS = flightS,
                    arcH = 2.6f,
                    diag = (i & 1) == 1,
                    sr = sr,
                    shadowSr = sh
                });
            }
            Play("stomp_strike", true);
            HellordAudio.Play("magma_throw_cast", 1.05f);
            ScreenShake.Add(0.9f, 0.14f);
        }

        void LaunchQilinRicochetWheels2301()
        {
            var e = _boss;
            int n = (_p2_2239 ? 3 : 2) + T2239.qilinExtraWheels57;
            int bounces = _p2_2239 ? 3 : 2;
            float spread = _p2_2239 ? 64f : 48f;
            float spd = _p2_2239 ? 6.4f : 5.7f;
            var wheelFr = QilinFxArt2301.Wheel();
            bool cfw53 = DiyuBossB1CastFix53(4); Vector2 worg53 = cfw53 ? DiyuBossB1QilinWheel53() : e.pos; // HM-53 cast fix: wheels leave the chariot front
            Sprite wSp = (wheelFr != null && wheelFr.Length > 0) ? wheelFr[0] : null;
            for (int k = 0; k < n; k++)
            {
                float deg = _qAimDeg + (n == 1 ? 0f : Mathf.Lerp(-spread * 0.5f, spread * 0.5f, k / (float)(n - 1)));
                Vector2 dir = new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad));
                SpriteRenderer sr = wSp != null ? NewSR("qilin_wheel", transform, wSp, T2239.bulletSort49 + 2) : null;
                if (sr != null)
                {
                    sr.color = Color.white;
                    sr.transform.localScale = Vector3.one;
                    sr.transform.localRotation = Quaternion.identity; // pre-spun 6-spoke frames, do NOT spin Transform
                    sr.transform.position = cfw53 ? new Vector3(worg53.x, worg53.y, 0f) : new Vector3(e.pos.x, e.pos.y + 0.55f, 0f);
                }
                _qWheels.Add(new QilinWheel2301
                {
                    pos = cfw53 ? worg53 - Vector2.up * 0.55f : e.pos, // HM-58: UpdateQilinWheels adds +0.55 visual lift
                    vel = dir * spd,
                    age = 0f,
                    life = 7.5f,
                    hitCd = 0f,
                    bouncesLeft = bounces,
                    sr = sr
                });
            }
            Play("horn_strike", true);
            HellordAudio.Play("fireball_impact", 0.85f);
            ScreenShake.Add(0.9f, 0.14f);
        }

        void SpawnPincerGateWave2301(bool vertical, int waveIdx)
        {
            Arena2239(out var lo, out var hi);
            float spd = _p2_2239 ? 4.8f : 4.3f;
            if (!vertical)
            {
                // Left <-> Right opposing ember-dart curtains with staggered ~2.4u safe corridors
                int slots = 7;
                int gapL = (waveIdx * 2 + 1) % slots;
                int gapR = (waveIdx * 2 + 4) % slots;
                for (int i = 0; i < slots; i++)
                {
                    float y = Mathf.Lerp(lo.y + 0.7f, hi.y - 0.7f, (i + 0.5f) / slots);
                    if (i != gapL && i != (gapL + 1) % slots)
                    {
                        Vector2 pL = new Vector2(lo.x + 0.25f, y);
                        QilinFire1x(pL, Vector2.right, spd, 0.17f, 0.85f, true);
                    }
                    if (i != gapR && i != (gapR + 1) % slots)
                    {
                        Vector2 pR = new Vector2(hi.x - 0.25f, y);
                        QilinFire1x(pR, Vector2.left, spd, 0.17f, 0.85f, true);
                    }
                }
                SpawnQilinImpact2301(new Vector2(lo.x + 0.35f, (lo.y + hi.y) * 0.5f), 0.35f);
                SpawnQilinImpact2301(new Vector2(hi.x - 0.35f, (lo.y + hi.y) * 0.5f), 0.35f);
            }
            else
            {
                // Top <-> Bottom opposing ember-dart curtains with staggered ~2.4u safe corridors
                int slots = 10;
                int gapT = (waveIdx * 3 + 2) % slots;
                int gapB = (waveIdx * 3 + 6) % slots;
                for (int i = 0; i < slots; i++)
                {
                    float x = Mathf.Lerp(lo.x + 0.7f, hi.x - 0.7f, (i + 0.5f) / slots);
                    if (i != gapT && i != (gapT + 1) % slots)
                    {
                        Vector2 pT = new Vector2(x, hi.y - 0.25f);
                        QilinFire1x(pT, Vector2.down, spd, 0.17f, 0.85f, true);
                    }
                    if (i != gapB && i != (gapB + 1) % slots)
                    {
                        Vector2 pB = new Vector2(x, lo.y + 0.25f);
                        QilinFire1x(pB, Vector2.up, spd, 0.17f, 0.85f, true);
                    }
                }
                SpawnQilinImpact2301(new Vector2((lo.x + hi.x) * 0.5f, hi.y - 0.35f), 0.35f);
                SpawnQilinImpact2301(new Vector2((lo.x + hi.x) * 0.5f, lo.y + 0.35f), 0.35f);
            }
            HellordAudio.Play("fire_pillar_erupt", 1.15f);
        }

        void UpdateQilinRework2295(float dt)
        {
            var T = T2239; var e = _boss;
            UpdateSigns2239(dt);
            UpdateWsFlash2239(dt);
            UpdateMortars2239(dt);
            UpdateQilinVfx2301(dt);
            QilinWallUnstick2295(dt);

            if (!_p2_2239 && e.hp < e.maxHp * T.bp2239Phase2At)
            {
                _enr44 = true;
                Phase2_2239();
            }

            switch (_qSt)
            {
                case QilinStCool:
                    _qT -= dt; sc2239RestTime += dt;
                    if (_qBreathT > 0f) _qBreathT -= dt;
                    if (_bossIntroT > 0f || _bs != BS.Walk || _qT > 0f) return;
                    _qComboLeft = (_p2_2239 && Random.value < T.qilinComboChanceP2) ? 1 : 0;
                    StartQilinMove2295(PickQilinMove2295());
                    return;

                case QilinStComboGap:
                    _qT -= dt;
                    if (_bs != BS.Walk || _qT > 0f) return;
                    StartQilinMove2295(PickQilinMove2295());
                    return;

                case QilinStMeleeWait:
                    _qSubT += dt;
                    if ((_bs == BS.Walk && _qSubT > 0.15f) || _qSubT > 9.0f)
                    {
                        if (_bs != BS.Walk) { StopH(ref _speedH); StopH(ref _dustH); EndTrail44(); Go(BS.Walk, 0f); }
                        BossKitClamp2174(ref e.pos);
                        EndQilinMove2295();
                    }
                    return;

                case QilinStMortarTell:
                    _qT -= dt; sc2239TellTime += dt;
                    _squash = Mathf.MoveTowards(_squash, -0.14f, dt * 0.7f);
                    if (_qT > 0f) return;
                    LaunchQilinMagmaMortars2301();
                    _qSt = QilinStMortarRun;
                    _qSubT = 0.65f;
                    return;

                case QilinStMortarRun:
                    _qSubT -= dt;
                    if (_qSubT > 0f) return;
                    EndQilinMove2295();
                    return;

                case QilinStWheelTell:
                    _qT -= dt; sc2239TellTime += dt;
                    _squash = Mathf.MoveTowards(_squash, -0.10f, dt * 0.6f);
                    if (_qT > 0f) return;
                    LaunchQilinRicochetWheels2301();
                    _qSt = QilinStWheelRun;
                    _qSubT = 0.55f;
                    return;

                case QilinStWheelRun:
                    _qSubT -= dt;
                    if (_qSubT > 0f) return;
                    EndQilinMove2295();
                    return;

                case QilinStBreathTell:
                    _qT -= dt; sc2239TellTime += dt;
                    _squash = Mathf.MoveTowards(_squash, -0.12f, dt * 0.6f);
                    {
                        // keep facing locked to the aimed sweep centre through the windup (Qilin stands still: QilinHold2295)
                        Vector2 aimD0 = new Vector2(Mathf.Cos(_qAimDeg * Mathf.Deg2Rad), Mathf.Sin(_qAimDeg * Mathf.Deg2Rad));
                        if (Mathf.Abs(aimD0.x) > 0.01f) _qLockFaceWest = aimD0.x < 0f;
                        if (_bossBody != null && DiyuBossB1CastFix53(4)) DiyuBossB1FaceDir53(4, aimD0.x);
                        Vector2 m0 = DiyuBossB1CastFix53(4) ? DiyuBossB1Mouth53(false) : QMouth44(e.pos, aimD0);
                        UpdateQilinCharge58(m0, aimD0, dt);
                    }
                    if (_qT > 0f) return;
                    HideQilinCharge58();
                    _qSt = QilinStBreathRun;
                    _qBreathAge = 0f;
                    _qBreathDmgCd = 0f;
                    _qBreathEmberCd = 0f;
                    _qBurstScorched = false;
                    Play("roar", true);
                    HellordAudio.Play("fire_pillar_erupt", 0.9f);
                    HellordAudio.Play("fireball_impact", 0.7f);
                    ScreenShake.Add(2.6f, 0.22f);
                    {
                        var jetFr = QilinFxArt2301.BreathJet();
                        if (jetFr != null && jetFr.Length > 0)
                        {
                            if (_qBreathGlowSr == null) { _qBreathGlowSr = NewSR("qilin_breath_glow", transform, jetFr[0], T2239.bulletSort49); _qBreathGlowSr.color = new Color(1f, 0.55f, 0.45f, 0.85f); }
                            if (_qBreathSr == null) { _qBreathSr = NewSR("qilin_breath_jet", transform, jetFr[0], T2239.bulletSort49 + 1); _qBreathSr.color = Color.white; }
                            if (_qBreathCoreSr == null) { _qBreathCoreSr = NewSR("qilin_breath_core", transform, jetFr[0], T2239.bulletSort49 + 2); _qBreathCoreSr.color = Color.white; }
                            _qBreathGlowSr.enabled = true; _qBreathSr.enabled = true; _qBreathCoreSr.enabled = true;
                        }
                        // muzzle blast at the mouth, along the sweep's starting direction
                        Vector2 stD1 = new Vector2(Mathf.Cos(_qBreathStartDeg * Mathf.Deg2Rad), Mathf.Sin(_qBreathStartDeg * Mathf.Deg2Rad));
                        Vector2 m1 = DiyuBossB1CastFix53(4) ? DiyuBossB1Mouth53(false) : QMouth44(e.pos, stD1);
                        SpawnQilinBurstScaled58(m1 + stD1 * 0.3f, 2.3f, 22f);
                    }
                    return;

                case QilinStBreathRun:
                {
                    _qBreathAge += dt;
                    float age = _qBreathAge;
                    float endT = Mathf.Max(0.2f, _qBreathDur);
                    // HM-58 v5: rotating sweep restored (pre-v4): start half the arc to one side, rotate through the aimed centre
                    float u = Mathf.Clamp01(age / endT);
                    float curDeg = _qBreathStartDeg + _qBreathSweepDeg * u;
                    Vector2 dir = new Vector2(Mathf.Cos(curDeg * Mathf.Deg2Rad), Mathf.Sin(curDeg * Mathf.Deg2Rad));
                    // HM-58 v6: keep Qilin facing strictly locked to _qLockFaceWest throughout the rotating breath sweep (no mid-breath left/right snapping!)
                    if (_bossBody != null) { if (DiyuBossB1CastFix53(4)) DiyuBossB1FaceDir53(4, _qLockFaceWest ? -1f : 1f); else _bossBody.flipX = _qLockFaceWest; }
                    Vector2 mouth = DiyuBossB1CastFix53(4) ? DiyuBossB1Mouth53(false) : QMouth44(e.pos, dir);

                    // surge: front races out of the mouth (ease-out), hold, then break-up fade
                    float surge = Mathf.Clamp01(age / QilinBurstSurge58);
                    float ease = 1f - (1f - surge) * (1f - surge) * (1f - surge);
                    float lenK = Mathf.Lerp(0.10f, 1f, ease);
                    float fadeFrom = Mathf.Max(QilinBurstSurge58, endT - QilinSweepFadeS58);
                    float fade = age > fadeFrom ? Mathf.Clamp01((age - fadeFrom) / Mathf.Max(0.05f, endT - fadeFrom)) : 0f;
                    float pulse = 1f + 0.06f * Mathf.Sin(age * 38f);
                    float widK = (surge < 1f ? Mathf.Lerp(0.75f, 1.12f, ease) : 1f) * pulse * (1f - 0.35f * fade);
                    float alpha = 1f - fade * fade;

                    var jetFr2 = QilinFxArt2301.BreathJet();
                    int fi = jetFr2 != null && jetFr2.Length > 0 ? Mathf.FloorToInt(age * 16f) % jetFr2.Length : 0;
                    Quaternion rot = Quaternion.Euler(0f, 0f, curDeg);
                    Vector3 mpos = new Vector3(mouth.x, mouth.y, 0f);
                    if (_qBreathSr != null && jetFr2 != null && jetFr2.Length > 0)
                    {
                        _qBreathSr.sprite = jetFr2[fi];
                        _qBreathSr.transform.position = mpos; _qBreathSr.transform.rotation = rot;
                        _qBreathSr.transform.localScale = new Vector3(QilinBreathLenScale58 * lenK, QilinBreathWidScale58 * widK, 1f);
                        _qBreathSr.color = new Color(1f, 1f, 1f, alpha);
                    }
                    if (_qBreathCoreSr != null && jetFr2 != null && jetFr2.Length > 0)
                    {
                        // bright inner core, slightly shorter, pulsing
                        _qBreathCoreSr.sprite = jetFr2[(fi + 2) % jetFr2.Length];
                        _qBreathCoreSr.transform.position = mpos; _qBreathCoreSr.transform.rotation = rot;
                        _qBreathCoreSr.transform.localScale = new Vector3(QilinBreathLenScale58 * lenK * 0.80f, QilinBreathWidScale58 * 0.58f * (1f + 0.10f * Mathf.Sin(age * 45f + 1f)), 1f);
                        _qBreathCoreSr.color = new Color(1f, 1f, 0.92f, alpha);
                    }
                    if (_qBreathGlowSr != null && jetFr2 != null && jetFr2.Length > 0)
                    {
                        // wider outer flame plume
                        _qBreathGlowSr.sprite = jetFr2[(fi + 4) % jetFr2.Length];
                        _qBreathGlowSr.transform.position = mpos; _qBreathGlowSr.transform.rotation = rot;
                        _qBreathGlowSr.transform.localScale = new Vector3(QilinBreathLenScale58 * lenK * 1.02f, QilinBreathWidScale58 * 1.32f * widK, 1f);
                        _qBreathGlowSr.color = new Color(1f, 0.50f, 0.42f, 0.80f * alpha);
                    }

                    // roaring muzzle flash at the mouth while the burst is live
                    var impFr2 = QilinFxArt2301.ImpactBurst();
                    if (_qMuzzleSr != null || (impFr2 != null && impFr2.Length > 0))
                    {
                        if (_qMuzzleSr == null) _qMuzzleSr = NewSR("qilin_breath_muzzle", transform, impFr2[0], T2239.bulletSort49 + 3);
                        if (fade < 0.6f && impFr2 != null && impFr2.Length >= 3)
                        {
                            float ms = (surge < 1f ? Mathf.Lerp(2.4f, 1.7f, surge) : 1.55f) * (1f + 0.08f * Mathf.Sin(age * 50f));
                            _qMuzzleSr.enabled = true;
                            _qMuzzleSr.sprite = impFr2[1 + (Mathf.FloorToInt(age * 18f) % 2)];
                            _qMuzzleSr.transform.position = new Vector3(mouth.x + dir.x * 0.35f, mouth.y + dir.y * 0.35f, 0f);
                            _qMuzzleSr.transform.localScale = new Vector3(ms, ms, 1f);
                            _qMuzzleSr.color = new Color(1f, 1f, 1f, 1f - fade / 0.6f);
                        }
                        else _qMuzzleSr.enabled = false;
                    }

                    // embers / sparks streaming forward along the jet
                    _qBreathEmberCd -= dt;
                    if (_qBreathEmberCd <= 0f && fade <= 0f)
                    {
                        _qBreathEmberCd = 0.07f;
                        Vector2 emberOrg = DiyuBossB1CastFix53(4) ? DiyuBossB1Mouth53(true) : mouth; // HM-58: compensate +0.6u Fire49 lift
                        // embers ride out along the current sweep direction from the mouth (short-lived, low damage so the whip stays readable)
                        float off = Random.Range(-5f, 5f);
                        float dd = (curDeg + off) * Mathf.Deg2Rad;
                        Vector2 dv = new Vector2(Mathf.Cos(dd), Mathf.Sin(dd));
                        QilinFire1x(emberOrg + dir * 0.9f, dv, _p2_2239 ? 7.0f : 6.5f, 0.15f, 0.35f, Random.value < 0.5f, 1.95f, 1.1f);
                    }


                    // rotating jet hitbox: oriented along the current sweep direction, length = visible jet length, live only while the flame is out
                    _qBreathDmgCd -= dt;
                    if (mode == Mode.Play && _qBreathDmgCd <= 0f && fade < 0.5f)
                    {
                        Vector2 toH = (_heroPos + Vector2.up * 0.4f) - mouth;
                        float alongH = Vector2.Dot(toH, dir);
                        float perpH = Mathf.Abs(toH.x * dir.y - toH.y * dir.x);
                        float reachNow = QilinBreathReach58 * lenK;
                        if (alongH > 0.2f && alongH < reachNow && perpH < QilinBreathHalfW58)
                        {
                            int h0 = heroHits;
                            HurtHero(QilinBulletDmg(1.0f), "qilin_breath_jet");
                            if (heroHits > h0) _qBreathDmgCd = 0.32f;
                        }
                    }

                    if (age >= endT)
                    {
                        HideQilinBurst58();
                        EndQilinMove2295();
                    }
                    return;
                }

                case QilinStPincerTell:
                    _qT -= dt; sc2239TellTime += dt;
                    _squash = Mathf.MoveTowards(_squash, -0.14f, dt * 0.6f);
                    if (_qT > 0f) return;
                    Play("stomp_strike", true);
                    HellordAudio.Play("oxhead_stomp_strike", 1.15f);
                    ScreenShake.Add(1.1f, 0.16f);
                    SpawnQilinDecal2301(QilinFxArt2301.StompScorch(), e.pos, 0f, 3.8f, 1.0f);
                    SpawnQilinImpact2301(DiyuBossB1CastFix53(4) ? DiyuBossB1Mouth53(false) : e.pos, DiyuBossB1CastFix53(4) ? 0f : 0.25f); // HM-58 v2: visible roar burst at mouth
                    _qSt = QilinStPincerRun;
                    _qSubT = 0.05f;
                    return;

                case QilinStPincerRun:
                    _qSubT -= dt;
                    if (_qSubT > 0f) return;
                    SpawnPincerGateWave2301(_qPincerVertical, _qSubI);
                    _qPincerVertical = !_qPincerVertical;
                    _qSubI++;
                    _qSubLeft--;
                    if (_qSubLeft <= 0) { EndQilinMove2295(); return; }
                    _qSubT = _p2_2239 ? 1.05f : 1.20f;
                    return;

                case QilinStWallTell:
                    _qT -= dt; sc2239TellTime += dt;
                    if (_qT > 0f) return;
                    {
                        var pat = new BossPat2239
                        {
                            name = "Checkerboard Wall Barrage",
                            kind = 6,
                            wsMode = 5,
                            bullet = "ember_pearl",
                            colorHex = 0xf77622,
                            fireSfx = "fire_pillar_erupt",
                            fireSfxPitch = 1.2f,
                            tellS = T.qilinWallChargeS,
                            count = 1,
                            speed = _p2_2239 ? 5.1f : 4.6f,
                            spreadDeg = 0f,
                            volleys = _p2_2239 ? 4 : 3,
                            volleyGapS = _p2_2239 ? 0.65f : 0.78f,
                            radius = 0.18f,
                            dmgMul = 0.85f,
                        };
                        SpawnQilinImpact2301(DiyuBossB1CastFix53(4) ? DiyuBossB1Mouth53(false) : e.pos, DiyuBossB1CastFix53(4) ? 0f : 0.25f); // HM-58 v2: visible roar burst when summoning wall barrage
                        ShootersFire2239(pat, T.qilinWallChargeS, false);
                        _qSt = QilinStWallRun;
                        _qSubT = 0f;
                    }
                    return;

                case QilinStWallRun:
                    _qSubT += dt;
                    if (ShootersBusy2239(false) && _qSubT < 6.5f) return;
                    EndQilinMove2295();
                    return;
            }
        }
    }
}
