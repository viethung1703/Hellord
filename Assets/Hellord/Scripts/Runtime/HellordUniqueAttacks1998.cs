using PixelFXPack;
using System.Collections.Generic;
using UnityEngine;

// t1998 (VH Dec 3 2026 09:22 "ok try it"): every demon attacks its own way (Docs/Unique_Attacks_Options_t1995.md picks 1A, 2A, 3A, 4).
//  1A uniqueLob1998      Snowball: real (code-drawn) snowball, same lob, then shatters into sliding chill shards.
//                        Sack: real (code-drawn) sack lands, sits >= the min tell, then a short rice fan; on Mortar it lands next to a pit.
//     emberNoGrenade1998 Ember Spitter: no more 35% lava grenade (its pearl attack, row K, every time).
//  2A iceSniperFlak1998  Ice Sniper shard bursts into slow chill flakes on a wall / at max range (Gungeon Professional). Archer unchanged.
//  3A noBorrowedLunge1998 Frost Imp / Bomber: no base Imp lunge (burst / fuse only); Bomber lit time >= bomberMinLitS1998.
//  4  noRecolourBasics1998 no frost / fire recolour Ghoul, Brute, Splitter (they spawn plain).
// Every number comes from HellordTuning (gameplay data). New bullets obey the live bullet budget (HoldFireAbove1972). No floor tells are added.
namespace Hellord
{
    public partial class HellordGame
    {
        static HellordTuning T98 => HellordTuning.I;
        bool UL98 => T98.uniqueLob1998;
        public int Flak98Ricochets; public int Snow98Shards, Sack98Bursts, Sack98Grains, Sack98PitAims, Flak98Bursts, Flak98Flakes, Budget98Cuts; // test counters

        /// <summary>How many of n new bullets fit under the live bullet budget (the same budget the shooters hold fire at).</summary>
        int Budget1998(int n) { int k = Mathf.Clamp(HoldFireAbove1972 - _ebAlive49, 0, Mathf.Max(0, n)); if (k < n) Budget98Cuts += n - k; return k; }

        // ---------------- code-drawn projectiles (placeholder until Hellord Art draws them) ----------------
        Sprite _snow98, _sack98;
        static Sprite Pix98(string[] rows, Dictionary<char, Color32> pal, string name)
        {
            int h = rows.Length, w = rows[0].Length; var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { char c = rows[h - 1 - y][x]; t.SetPixel(x, y, pal.TryGetValue(c, out var col) ? (Color)col : Color.clear); }
            t.Apply(); var s = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), HArt.PPU, 0, SpriteMeshType.FullRect); s.name = name; return s;
        }
        static Color32 C98(int hex) => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);
        Sprite Snow1998()
        {
            if (_snow98 != null) return _snow98; // 10x10 packed snowball, 1 px dark outline (palette: frost ramp)
            _snow98 = Pix98(new[] {
                "...oooo...",
                "..owwwwo..",
                ".owwhwwwo.",
                "owwhhwwwso",
                "owwwwwwwso",
                "owwwwwwsso",
                "owwwwwssbo",
                ".owwsssbo.",
                "..osbbbo..",
                "...oooo..." }, new Dictionary<char, Color32> { { 'o', C98(0x181425) }, { 'w', C98(0xc0cbdc) }, { 'h', C98(0xffffff) }, { 's', C98(0x8b9bb4) }, { 'b', C98(0x0099db) } }, "t1998_snowball");
            return _snow98;
        }
        Sprite Sack1998()
        {
            if (_sack98 != null) return _sack98; // 12x13 tied rice sack, 1 px dark outline (palette: Mortar sack props)
            _sack98 = Pix98(new[] {
                "....oooo....",
                "....orro....",
                ".....oo.....",
                "...oottoo...",
                "..otttttto..",
                ".otthttttto.",
                ".othhtttdto.",
                "otthttttddto",
                "otttttttddto",
                "ottttttdddto",
                ".otttdddddo.",
                "..oddddddo..",
                "...oooooo..." }, new Dictionary<char, Color32> { { 'o', C98(0x3e2731) }, { 't', C98(0xead4aa) }, { 'h', C98(0xffffff) }, { 'd', C98(0xc28569) }, { 'r', C98(0xa22633) } }, "t1998_sack");
            return _sack98;
        }
        /// <summary>Gives a flying Snowball / Sack grenade its own sprite (the t1994 lob drew a tinted disc).</summary>
        void GrenVis1998(Gren49 g)
        {
            if (!g.u1998 || g.vis == null || (g.kind != 0 && g.kind != 2)) return;
            var b = g.vis; b.own1998 = true; b.sr.sprite = g.kind == 0 ? Snow1998() : Sack1998(); b.sr.color = Color.white; b.core.enabled = false; b.sr.transform.localScale = Vector3.one;
        }

        // ---------------- 1A throw ----------------
        /// <summary>Snowball (k 2) / Sack (k 7) throw: the t1994 lead point; the Sack prefers a spot next to a mortar pit near that point.</summary>
        void LobKit1998(Enemy e, int k, Vector2 from, float dmg)
        {
            var T = T49; Vector2 to = _heroPos + _heroVel37 * T.gnFlightS49 * T.leadAim49; int kind = k == 2 ? 0 : 2;
            if (!UL98) { Lob49(from, to, (T.gnRadiusU49 * EArea49), dmg, kind); return; }
            float r = kind == 2 ? T98.sackImpactR1998 * EArea49 : T.gnRadiusU49 * EArea49;
            if (kind == 2) to = SackPit1998(to);
            Lob49(from, to, r, dmg, kind); _gr49[_gr49.Count - 1].u1998 = true;
        }
        /// <summary>Mortar: the closest live pit within sackPitPullU1998 of the aim point; the sack lands on the pit's rim on the hero's side (the pit itself is solid).</summary>
        Vector2 SackPit1998(Vector2 aim)
        {
            if (!Mortar52 || T98.sackPitPullU1998 <= 0f) return aim; float best = T98.sackPitPullU1998; Vector2? pit = null;
            foreach (var t in _tort52) { if (t.sr == null || !t.sr.enabled || !t.sr.gameObject.activeInHierarchy || t.sr.gameObject.name != "m_pit") continue; Vector2 c = t.sr.transform.position; float d = (c - aim).magnitude; if (d < best) { best = d; pit = c; } }
            if (pit == null) return aim; Vector2 side = aim - pit.Value; if (side.sqrMagnitude < 1e-3f) side = _heroPos - pit.Value; if (side.sqrMagnitude < 1e-3f) side = Vector2.down;
            Vector2 q = pit.Value + side.normalized * 2f; ClampToRoom(ref q, 8); Sack98PitAims++; return q;
        }

        // ---------------- 1A landing ----------------
        class Sack98 { public Vector2 c; public float t, T, dmg; public EB49 vis; public int room; public bool sit2002; /* t2002 drawn as TF_SackSit */ public Vector2 dir2003; /* t2003 thrower -> landing */ }
        readonly List<Sack98> _sack98s = new List<Sack98>();
        /// <summary>Landing of a t1998 Snowball / Sack. True = handled (the caller skips the shared t1994 landing).</summary>
        bool GrenLand1998(Gren49 g)
        {
            if (!g.u1998) return false;
            if (g.kind == 0)
            {   // same hit + chill + ice patch as before, then the shatter
                if (!(T02.thrownBurstFx2002 && Fx02OneShot("TF_SnowImpact", g.b, YSort(g.b.y)))) HordeFX.CheapBurst(g.b + Vector2.up * 0.3f, E32(0xc0cbdc), 10); HellordAudio.Play("frost_cleave", 1.3f); // t2002 TF_SnowImpact
                if (mode == Mode.Play && (_heroPos - g.b).magnitude < g.r + 0.2f * HeroHitK47) { int h0 = heroHits; HurtHero(g.dmg, "snowball"); if (heroHits > h0) AddChill44(1); }
                AddZone49(g.b, g.r * 0.8f, 0);
                int n = Budget1998(T98.snowShardN1998); Vector2 aim = _heroPos - g.b; aim = aim.sqrMagnitude > 0.04f ? aim.normalized : Rot49(Vector2.right, Random.value * 360f);
                Vector2 fwd = g.b - g.a; bool fan = T02.burstFanFx2003 && fwd.sqrMagnitude > 0.04f; if (fan) fwd.Normalize(); // t2003: the chill shards keep the throw's direction (thrower -> landing), fanned
                for (int i = 0; i < n; i++)
                {
                    Vector2 d = fan ? Rot49(fwd, Fan2003(i, n, T02.snowShardFanDeg2003)) : Rot49(aim, 360f * i / Mathf.Max(1, T98.snowShardN1998));
                    var b = Fire49(g.b + d * 0.4f, d * T02.snowShardSpeed2003, T98.snowShardR1998, g.dmg * T98.snowShardDmgMul1998, E32(0xc0cbdc), "snow_shard", T98.snowShardChill1998);
                    if (b != null) { b.drag1998 = T02.snowShardDrag2003; b.life = T98.snowShardLifeS1998; Snow98Shards++; Burst2003(b); L2003(fan ? "shard" : "shard(old)", fan ? fwd : aim, d); }
                }
                return true;
            }
            if (g.kind == 2)
            {   // small thump, then the sack sits on the floor (the sack is the tell)
                if (!(T02.thrownBurstFx2002 && Fx02OneShot("TF_SackThump", g.b, YSort(g.b.y)))) HordeFX.CheapBurst(g.b + Vector2.up * 0.2f, E32(0xead4aa), 6); HellordAudio.Play("bone_orbit_hit", 0.5f); // t2002 TF_SackThump ScreenShake.Add(0.6f, 0.08f);
                if (mode == Mode.Play && (_heroPos - g.b).magnitude < g.r + 0.2f * HeroHitK47) HurtHero(g.dmg, "rice_sack");
                bool sit02 = T02.thrownBurstFx2002 && EnemyTellFX1975.Get("TF_SackSit") != null; // t2002 TF_SackSit replaces the Pix98 sack + its squash
                var s = new Sack98 { dir2003 = g.b - g.a, c = g.b, t = 0f, T = Mathf.Max(T98.sackSitS1998, GfMinTell1972), dmg = g.dmg, room = curRoom, vis = sit02 ? null : NewBullet49(true), sit2002 = sit02 };
                if (s.vis != null) { s.vis.own1998 = true; s.vis.sr.sprite = Sack1998(); s.vis.sr.color = Color.white; s.vis.core.enabled = false; s.vis.sr.transform.localScale = Vector3.one; s.vis.sr.transform.position = new Vector3(g.b.x, g.b.y + 0.35f, 0); }
                _sack98s.Add(s); return true;
            }
            return false;
        }
        void UpdateSacks1998(float dt)
        {
            for (int i = _sack98s.Count - 1; i >= 0; i--)
            {
                var s = _sack98s[i];
                if (s.room != curRoom) { if (s.vis != null) KillBullet49(s.vis, false); _sack98s.RemoveAt(i); continue; }
                if (s.vis != null && !s.vis.alive) s.vis = null;
                if (s.vis != null && s.vis.sr.sprite != Sack1998()) s.vis = null; // pool reuse safety
                s.t += dt; float p = Mathf.Clamp01(s.t / Mathf.Max(0.05f, s.T));
                if (s.vis != null) { float wob = Mathf.Sin(s.t * 26f) * 0.05f * p * p, sq = 1f + 0.12f * p * p; s.vis.sr.transform.position = new Vector3(s.c.x + wob, s.c.y + 0.35f, 0); s.vis.sr.transform.localScale = new Vector3(sq, 2f - sq, 1f); }
                if (s.sit2002 && s.t < s.T && !Fx02Sprite("TF_SackSit", s.c, s.t, s.T, 0f, YSort(s.c.y))) s.sit2002 = false;
                if (s.t < s.T) continue;
                _sack98s.RemoveAt(i); if (s.vis != null) KillBullet49(s.vis, false);
                if (!(s.sit2002 && Fx02OneShot("TF_SackSit", s.c, YSort(s.c.y), s.T, s.T, s.T + 0.32f))) HordeFX.CheapBurst(s.c + Vector2.up * 0.4f, E32(0xead4aa), 10); // t2002 TF_SackSit release (0.32 s past the burst)
                HellordAudio.Play("bone_orbit_hit", 0.8f); Sack98Bursts++;
                Vector2 aim = _heroPos - s.c; aim = aim.sqrMagnitude > 0.04f ? aim.normalized : Rot49(Vector2.right, Random.value * 360f);
                bool fan = T02.burstFanFx2003 && s.dir2003.sqrMagnitude > 0.04f; if (fan) aim = s.dir2003.normalized; // t2003: the rice fan keeps the throw's direction (thrower -> landing), not the hero's current position
                float spread = fan ? T02.sackRiceFanDeg2003 : T98.sackRiceDeg1998;
                int n = Budget1998(T98.sackRiceN1998), N = Mathf.Max(1, T98.sackRiceN1998);
                for (int j = 0; j < n; j++)
                {
                    float a = Fan2003(j, n < N ? n : N, spread); Vector2 d = Rot49(aim, a);
                    var b = Fire49(s.c + d * 0.3f, d * T98.sackRiceSpeed1998, T98.sackRiceR1998, s.dmg * T98.sackRiceDmgMul1998, E32(0xead4aa), "rice_grain");
                    if (b != null) { b.life = T98.sackRiceLifeS1998; Sack98Grains++; Burst2003(b); L2003(fan ? "rice" : "rice(old)", aim, d); }
                }
                AddZone49(s.c, T49.gnRadiusU49 * EArea49 * 0.8f, 2); // the rice patch the t1994 sack left on landing
            }
        }

        // ---------------- 2A Ice Sniper flak ----------------
        struct Flak98 { public Vector2 p, back, fwd; public float dmg; } // fwd = the fan axis (t2003)
        readonly List<Flak98> _flak98 = new List<Flak98>();
        /// <summary>Called where a bullet ends (wall, obstacle, max range, hero hit). Queues the flak burst (spawned next update: no pool change inside the bullet loop).</summary>
        void BulletEnd1998(EB49 b, Vector2 at, bool hero)
        {
            if (b.burst1998 <= 0 || (hero && !T98.isFlakOnHeroHit1998)) return;
            Vector2 d = b.v.sqrMagnitude > 1e-4f ? b.v.normalized : Vector2.right; Vector2 p = at - d * 0.35f, fwd = d;
            Vector2 n = at - b.p; // t2003: the room-wall clamp moved the bullet back inside -> n = the wall's inward normal (zero at max range / Floodgate / Bone Wall)
            if (!hero && T02.flakRicochet2003 && n.sqrMagnitude > 1e-6f) { n.Normalize(); fwd = d - 2f * Vector2.Dot(d, n) * n; p = at + n * 0.15f; Flak98Ricochets++; }
            _flak98.Add(new Flak98 { p = p, back = -d, fwd = fwd, dmg = b.dmg }); b.burst1998 = 0;
        }
        void SpawnFlak1998()
        {
            if (_flak98.Count == 0) return; var q = _flak98.ToArray(); _flak98.Clear();
            foreach (var f in q)
            {
                int N = Mathf.Max(1, T98.isFlakN1998), n = Budget1998(N); Flak98Bursts++; if (!(T02.thrownBurstFx2002 && Fx02OneShot("TF_FlakPop", f.p + Vector2.up * 0.6f, YSort(f.p.y)))) HordeFX.CheapBurst(f.p + Vector2.up * 0.6f, E32(0x2ce8f5), 8); /* t2002 TF_FlakPop */ HellordAudio.Play("frost_cleave", 1.6f);
                for (int i = 0; i < n; i++)
                {
                    Vector2 d = T02.burstFanFx2003 ? Rot49(f.fwd, Fan2003(i, n, T02.isFlakFanDeg2003)) : Rot49(f.back, 180f / N + 360f * i / N); // t2003: a fan around the shard's travel vector; off = an even ring, no flake straight back up the aim line
                    var b = Fire49(f.p, d * T98.isFlakSpeed1998, T98.isFlakR1998, f.dmg * T98.isFlakDmgMul1998, E32(0x2ce8f5), "ice_flak", T98.isFlakChill1998);
                    if (b != null) { b.life = T98.isFlakLifeS1998; Flak98Flakes++; Burst2003(b); L2003("flake", f.fwd, d); }
                }
            }
        }
        /// <summary>Art for the new bullet sources: reuse Hellord FX bullets (snow shard = frost ring ball, flak = frost mist). Rice grains keep the cream disc.</summary>
        public static string BulletAlias1998(string src) => src == "snow_shard" ? "frost_ring" : src == "ice_flak" ? "frost_mist" : null;

        // ---------------- 3A / 4 ----------------
        /// <summary>True = this enemy does not run the base Imp lunge (Frost Imp / Bomber with noBorrowedLunge1998).</summary>
        bool NoLunge1998(Enemy e) => T98.noBorrowedLunge1998 && e.type == EType.Imp && (e.variant == 1 || e.variant == 2) && e.m53 == 0;
        float BomberFuse1998 => T98.noBorrowedLunge1998 ? Mathf.Max(T37.bomberFuseS, T98.bomberMinLitS1998) : T37.bomberFuseS;
        /// <summary>True = no frost / fire recolour variant for this basic (only the Imp has its own Frost Imp / Bomber).</summary>
        bool NoRecolour1998(EType t) => T98.noRecolourBasics1998 && t != EType.Imp;

        void Update1998(float dt) { SpawnFlak1998(); UpdateSacks1998(dt); }
        void Clear1998() { _sack98s.Clear(); _flak98.Clear(); }
    }
}
