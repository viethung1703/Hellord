using System;
using System.Collections.Generic;
using UnityEngine;

// t1994 (VH approved Dec 3 2026, 07:39 UTC+7): Hellord Art "demon variants v2" - every demon kit gets its own body + its own attack row, so the
// player can tell them apart (VH: "each demon should have their own art and unique way to attack").
//  * Bodies: Resources/HellordArt/enemy_variants/enemy_variant_<kit>.png (24 cells, v0.6 enemy layout: walk S/E/N/W 0-15 @12 fps, death 16-23
//    @12 fps) + variants_1994.json (cell, pivot), written by tools/sync_enemy_attacks_1971.py --all from Art/demon_variants/v2. Colours are
//    baked in, so the code recolour (V37Recolor / KitTint1975, incl. the Bomber v37 tint and the Ice Sniper tint) is OFF for these kits.
//  * Rows: Resources/HellordArt/enemy_attacks/attacks_demon_variants_v2.json, keyed by kit (gunner/gunner_fan, ember/ember_gather,
//    icesniper/sniper_aim, flamewraith/flame_hop + flame_ring, frostbrute/frost_dash + frost_slam, snowball/snowball_lob, frostimp/frost_burst,
//    sack/sack_throw, bomber/bomber_fuse). Cells, pivots, frames, strike frames and strike_px come from HA's attacks.json (no code sizes).
//  * Which kit an enemy is = which body sheet it wears (e.frames), so it survives the Bomber resetting e.variant before its death row.
// Toggle: HellordTuning "t1994 demon variants" (demonVariants1994 off = the old recoloured Imp / Wraith / Brute bodies and rows exactly as before).
namespace Hellord
{
    [Serializable] public class DvJson1994 { public string kit, sheet; public int[] cell; public float[] pivot_px; public int frames; public bool ghost; }
    [Serializable] public class DvFile1994 { public DvJson1994[] kits; }

    public static class DemonVariants1994
    {
        public const string Dir = "enemy_variants"; // under Resources/HellordArt
        /// <summary>Load hooks (default Resources). A test harness can point them at the project folder on disk.</summary>
        public static Func<TextAsset> LoadJson = () => Resources.Load<TextAsset>("HellordArt/" + Dir + "/variants_1994");
        public static Func<string, Texture2D> LoadTex = name => Resources.Load<Texture2D>("HellordArt/" + name);
        static Dictionary<string, Sprite[]> _f; static Dictionary<Sprite[], string> _rev; static HashSet<string> _ghost; static readonly List<string> _log = new List<string>();
        public static IReadOnlyList<string> Log => _log;
        public static void Reset() { _f = null; _rev = null; _ghost = null; _log.Clear(); }
        public static int Count { get { if (_f == null) Load(); return _f.Count; } }
        /// <summary>The kit's 24 body frames, or null (no art: the caller keeps the old recolour).</summary>
        public static Sprite[] Frames(string kit) { if (_f == null) Load(); return kit != null && _f.TryGetValue(kit, out var f) ? f : null; }
        /// <summary>Kit key of a body frame set (reference), or null when it is not a v2 body.</summary>
        public static string KeyOf(Sprite[] frames) { if (frames == null) return null; if (_f == null) Load(); return _rev.TryGetValue(frames, out var k) ? k : null; }
        public static bool Ghost(string kit) { if (_f == null) Load(); return kit != null && _ghost.Contains(kit); }

        static void Load()
        {
            _f = new Dictionary<string, Sprite[]>(); _rev = new Dictionary<Sprite[], string>(); _ghost = new HashSet<string>();
            TextAsset ta = null; try { ta = LoadJson(); } catch (Exception ex) { _log.Add("json load failed: " + ex.Message); }
            if (ta == null) { _log.Add("no Resources/HellordArt/" + Dir + "/variants_1994.json (demon variants off: old recolours)"); Flush(); return; }
            DvFile1994 data = null; try { data = JsonUtility.FromJson<DvFile1994>(ta.text); } catch (Exception ex) { _log.Add("bad json " + ex.Message); }
            if (data?.kits != null) foreach (var k in data.kits)
            {
                if (k == null || string.IsNullOrEmpty(k.kit) || string.IsNullOrEmpty(k.sheet) || k.cell == null || k.cell.Length < 2) { _log.Add("skipped an incomplete entry"); continue; }
                int w = k.cell[0], h = k.cell[1], n = k.frames > 0 ? k.frames : 24;
                if (n < HArt.EnemyDeath0 + HArt.EnemyDeathN) { _log.Add(k.kit + ": " + n + " frames, needs " + (HArt.EnemyDeath0 + HArt.EnemyDeathN)); continue; }
                var tex = LoadTex(k.sheet); if (tex == null) { _log.Add(k.kit + ": sheet '" + k.sheet + "' missing"); continue; }
                int cols = tex.width / w, rows = tex.height / h; if (cols * rows < n) { _log.Add(k.kit + ": " + tex.width + "x" + tex.height + " cannot hold " + n + " frames of " + w + "x" + h); continue; }
                tex.filterMode = FilterMode.Point; tex.wrapMode = TextureWrapMode.Clamp;
                Vector2 pv = k.pivot_px != null && k.pivot_px.Length >= 2 ? new Vector2(k.pivot_px[0], k.pivot_px[1]) : new Vector2(w * 0.5f, h - 1);
                var piv = new Vector2(pv.x / w, (h - pv.y) / h); var s = new Sprite[n];
                for (int i = 0; i < n; i++) { int cx = i % cols, cy = i / cols; s[i] = Sprite.Create(tex, new Rect(cx * w, tex.height - h * (cy + 1), w, h), piv, HArt.PPU, 0, SpriteMeshType.FullRect); s[i].name = k.sheet + "_" + i; }
                _f[k.kit] = s; _rev[s] = k.kit; if (k.ghost) _ghost.Add(k.kit);
                _log.Add(k.kit + " " + k.sheet + " " + w + "x" + h + " pivot " + pv.x + "," + pv.y + " " + n + " frames" + (k.ghost ? " (ghost: no blood)" : ""));
            }
            Flush();
        }
        static void Flush() { foreach (var s in _log) Debug.Log("[t1994] " + s); }
    }

    public partial class HellordGame
    {
        static readonly string[] DvKit49_1994 = { null, "gunner", "snowball", "ember", "flamewraith", "icesniper", "frostbrute", "sack" }; // k49 1-7
        static bool Dv1994 => HellordTuning.I.demonVariants1994;
        /// <summary>v2 body for range kit k (1-7), or null = the old recolour.</summary>
        static Sprite[] DvKitFrames1994(int k) => Dv1994 && k >= 1 && k < DvKit49_1994.Length ? DemonVariants1994.Frames(DvKit49_1994[k]) : null;
        /// <summary>v2 body for a v0.0.37 variant (1 Frost Imp, 2 Bomber). Only the Imp has v2 art; Ghoul / Brute / Splitter variants keep the recolour.</summary>
        static Sprite[] DvVarFrames1994(EType t, int variant) => Dv1994 && t == EType.Imp && (variant == 1 || variant == 2) ? DemonVariants1994.Frames(variant == 1 ? "frostimp" : "bomber") : null;
        /// <summary>Kit key of the body this enemy wears (gunner, snowball, ember, flamewraith, icesniper, frostbrute, sack, frostimp, bomber) or null.</summary>
        static string DvKey1994(Enemy e) => e == null ? null : DemonVariants1994.KeyOf(e.frames);
        /// <summary>Row key: the kit's own rows on a v2 body, else the old shared key (imp / wraith).</summary>
        static string DvK1994(Enemy e, string old) => DvKey1994(e) ?? old;
        /// <summary>D2 art key of a v2 body (no PixelLab hit / death / corpse strips exist for it, so the death plays the sheet's own death row).</summary>
        static string DvSheet1994(Enemy e) { var k = DvKey1994(e); return k != null ? "enemy_variant_" + k : null; }
        static bool DvGhost1994(Enemy e) => DemonVariants1994.Ghost(DvKey1994(e));
        /// <summary>Code floor decals (lanes / rings / discs) of the v2 demons only with enemyFloorTells1975 on (VH Dec 3: the attack animation is the tell).</summary>
        bool DvFloor1994(Enemy e) => DvKey1994(e) == null || T75.enemyFloorTells1975;

        /// <summary>Starts the v2 kit's own row (any variant: the Frost Imp / Bomber are variants 1 / 2). tell &gt; wind-up = hold frame strike-1 until the game's own tell.
        /// Returns the tell length, or fallback when no row plays.</summary>
        float AtkBeginDv1994(Enemy e, string attack, Vector2 aim, float fallback, float tell = 0f)
        {
            var k = DvKey1994(e); if (!Rows1971 || k == null || e.boss || e.nest) return fallback;
            var r = EnemyAttacks1971.GetKey(k, attack); if (r == null) return fallback;
            float L = AtkStart1975(e, r, aim);
            if (r.strike > 0 && tell > L + 1e-4f) { e.atkHold1971 += tell - L; L = tell; }
            return L;
        }
        /// <summary>Frost Brute dash: frames strike..strike+1 (f7-f8) loop while the body travels (HA hook), then the row plays on.</summary>
        void DvDashLoop1994(Enemy e, float dt)
        {
            var r = e.atk1971; if (r == null || r.attack != "frost_dash" || r.frames < r.strike + 3) return;
            float a = r.StrikeS + e.atkHold1971, step = 2f / Mathf.Max(1, r.fps);
            if (e.atkT1971 + dt >= a + step - 1e-4f) e.atkT1971 -= step;
        }
        /// <summary>Snowball / Sack: the throw leaves the hand on the strike frame (HA: release f4), not at the start of the attack.</summary>
        void DvThrow1994(Enemy e, int k)
        {
            var T = T49; AtkStrike1971(e); Vector2 from = e.atk1971 != null ? AtkMuzzle1971(e) : e.pos; float dmg = T.gnDmg49 * EDmg49;
            Lob49(from, _heroPos + _heroVel37 * T.gnFlightS49 * T.leadAim49, (T.gnRadiusU49 * EArea49), dmg, k == 2 ? 0 : 2);
            HellordAudio.Play("bone_orbit_hit", 0.7f); e.s49 = 0; e.cd49 = T.gnCdS49;
        }
    }
}
