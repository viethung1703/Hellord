using System;
using System.Collections.Generic;
using UnityEngine;

// t1971 enemy attack rows: Hellord Art PixelLab attack animations (batch 1: Imp shoot / Imp lunge / Ghoul grab / Ghoul spit / Brute plant+slam)
// replace the t1970 code tells (VH: "fake"). Data-driven: everything comes from Resources/HellordArt/enemy_attacks/attacks_*.json, which
// tools/sync_enemy_attacks_1971.py generates from Art/enemy_attacks/<batch>/attacks.json + its sheets (cell, feet pivot, rows S/E/N/W,
// row start frames, frames, fps, strike frame, loop, strike_px = hand / mouth point on the strike frame). A rerolled sheet (e.g. the north
// rows) = re-run the sync tool; no code change.
// Gameplay is driven by the art: the tell lasts strike_frame / fps (= the wind-up frames), the bullet / hit / lunge / slam happens on the
// strike frame, the row plays to its last frame (= the walk pose) and the enemy falls back to its walk row. Non-looping.
// Toggles: HellordTuning "t1971 enemy attack rows" (attackRows1971 off = the t1967 timings and code decals exactly as before).
namespace Hellord
{
    [Serializable] public class AtkJson1971 { public string enemy, attack, option, sheet; public int grid_cols; public string[] rows; public int[] row_start; public int[] cell; public float[] pivot_px; public int frames, fps, strike_frame; public bool loop; public float[] strike_px; public float[] strike_px_frames; public float hold_s; public bool no_min_tell; public int tint_kit; public string[] temp; } // t1975 hold / min tell / kit tint / temp (reroll) directions
    [Serializable] public class AtkFile1971 { public AtkJson1971[] attacks; }

    /// <summary>One attack animation: all direction rows sliced from one sheet.</summary>
    public class AtkRow1971
    {
        public string enemy, attack, sheet; public int frames, fps, strike, w, h; public bool loop; public Vector2 pivot;
        public float holdS; public bool minTell = true; public int tintKit; public string[] temp; /* t1975 */ public Sprite[] sp; public int[] start = { -1, -1, -1, -1 }; public bool[] flip = new bool[4]; public Vector2[] strikePx = new Vector2[4]; public Vector2[] strikePxFrames;
        public float StrikeS => strike / (float)Mathf.Max(1, fps); public float TotalS => frames / (float)Mathf.Max(1, fps);
        Vector2 PxOff(Vector2 p, int d) { float x = (p.x - pivot.x) / HArt.PPU; if (flip[d]) x = -x; return new Vector2(x, (pivot.y - p.y) / HArt.PPU); }
        /// <summary>Official strike_px (hand / mouth / sack on the strike frame) in world units from the feet pivot, for direction row d (0 S, 1 E, 2 N, 3 W).</summary>
        public Vector2 StrikeOffset(int d) => PxOff(strikePx[d], d);
        /// <summary>Official strike_px_frames point for this frame (charge-FX anchor); falls back to the strike-frame point.</summary>
        public Vector2 StrikeOffsetAt(int d, int f)
        {
            if (strikePxFrames != null && frames > 0) { int i = d * frames + Mathf.Clamp(f, 0, frames - 1); if (i >= 0 && i < strikePxFrames.Length) return PxOff(strikePxFrames[i], d); }
            return StrikeOffset(d);
        }
    }

    public static class EnemyAttacks1971
    {
        public const string Dir = "enemy_attacks"; // under Resources/HellordArt
        /// <summary>Load hooks (default Resources). A test harness can point them at the Art folder on disk.</summary>
        public static Func<TextAsset[]> LoadJson = () => Resources.LoadAll<TextAsset>("HellordArt/" + Dir);
        public static Func<string, Texture2D> LoadTex = name => Resources.Load<Texture2D>("HellordArt/" + name);
        static Dictionary<string, AtkRow1971> _rows; static readonly List<string> _log = new List<string>();
        public static IReadOnlyList<string> Log => _log;
        public static void Reset() { _rows = null; _log.Clear(); }
        static string Key(string enemy, string attack) => enemy + "/" + attack;
        public static string EnemyKey(EType t) => t == EType.Imp ? "imp" : t == EType.Ghoul ? "ghoul" : t == EType.Brute ? "brute" : t == EType.SplitChild ? "child" : t == EType.Elite ? "wraith" : null; // t1975: Split Child J, Elite Wraith I
        static int DirIdx(string r) { switch ((r ?? "").ToLowerInvariant()) { case "south": case "s": return 0; case "east": case "e": return 1; case "north": case "n": return 2; case "west": case "w": return 3; } return -1; }
        /// <summary>Direction row (0 S, 1 E, 2 N, 3 W) for an aim vector, same rule as HArt.WalkRow.</summary>
        public static int DirOf(Vector2 v) => HArt.WalkRow(v) / 4;

        public static AtkRow1971 Get(EType t, string attack)
        {
            if (_rows == null) Load();
            string k = EnemyKey(t); return k != null && _rows.TryGetValue(Key(k, attack), out var r) ? r : null;
        }
        /// <summary>t1975: a row by its attacks-json keys (kit rows: imp/gunner_fan, archer/shot, wraith/sniper_aim, imp/ember_gather, wraith/flame_hop, wraith/flame_ring).</summary>
        public static AtkRow1971 GetKey(string enemy, string attack) { if (_rows == null) Load(); return enemy != null && _rows.TryGetValue(Key(enemy, attack), out var r) ? r : null; }
        public static int Count { get { if (_rows == null) Load(); return _rows.Count; } }

        static void Load()
        {
            _rows = new Dictionary<string, AtkRow1971>(); TextAsset[] files = null;
            try { files = LoadJson(); } catch (Exception ex) { _log.Add("json load failed: " + ex.Message); }
            if (files == null || files.Length == 0) { _log.Add("no attack json in Resources/HellordArt/" + Dir + " (attack rows off, walk rows + old timings)"); Flush(); return; }
            foreach (var f in files)
            {
                AtkFile1971 data = null;
                try { data = JsonUtility.FromJson<AtkFile1971>(f.text); } catch (Exception ex) { _log.Add(f.name + ": bad json " + ex.Message); }
                if (data?.attacks == null) continue;
                foreach (var a in data.attacks) { var r = Build(a, f.name); if (r != null) _rows[Key(r.enemy, r.attack)] = r; } // later files override (batch2 rerolls)
            }
            Flush();
        }
        static void Flush() { foreach (var s in _log) Debug.Log("[t1971] " + s); }

        static AtkRow1971 Build(AtkJson1971 a, string file)
        {
            if (a == null || string.IsNullOrEmpty(a.enemy) || string.IsNullOrEmpty(a.attack) || a.cell == null || a.cell.Length < 2 || a.rows == null || a.frames <= 0) { _log.Add(file + ": skipped an incomplete entry"); return null; }
            var r = new AtkRow1971 { enemy = a.enemy, attack = a.attack, sheet = a.sheet, frames = a.frames, fps = a.fps > 0 ? a.fps : 10, strike = Mathf.Clamp(a.strike_frame, 0, a.frames - 1), w = a.cell[0], h = a.cell[1], loop = a.loop };
            r.pivot = a.pivot_px != null && a.pivot_px.Length >= 2 ? new Vector2(a.pivot_px[0], a.pivot_px[1]) : new Vector2(r.w * 0.5f, r.h - 1);
            int total = 0;
            for (int i = 0; i < a.rows.Length; i++) { int s = a.row_start != null && i < a.row_start.Length ? a.row_start[i] : i * a.frames; total = Mathf.Max(total, s + a.frames); }
            var tex = LoadTex(a.sheet);
            if (tex == null) { _log.Add(Key(a.enemy, a.attack) + ": sheet '" + a.sheet + "' missing"); return null; }
            int cols = tex.width / r.w, rowsN = tex.height / r.h;
            if (cols * rowsN < total) { _log.Add(Key(a.enemy, a.attack) + ": " + tex.width + "x" + tex.height + " cannot hold " + total + " frames of " + r.w + "x" + r.h); return null; }
            tex.filterMode = FilterMode.Point; tex.wrapMode = TextureWrapMode.Clamp;
            r.holdS = Mathf.Max(0f, a.hold_s); r.minTell = !a.no_min_tell; r.tintKit = a.tint_kit; r.temp = a.temp; // t1975
            if (a.tint_kit > 0) { Texture2D tt = null; try { tt = KitTint1975.Kit(a.tint_kit, tex); } catch (Exception ex) { _log.Add(Key(a.enemy, a.attack) + ": kit tint failed " + ex.Message); } if (tt != null) tex = tt; } // t1975 same runtime recolour as the kit's walk frames
            var piv = new Vector2(r.pivot.x / r.w, (r.h - r.pivot.y) / r.h);
            r.sp = new Sprite[total];
            for (int i = 0; i < total; i++) { int cx = i % cols, cy = i / cols; r.sp[i] = Sprite.Create(tex, new Rect(cx * r.w, tex.height - r.h * (cy + 1), r.w, r.h), piv, HArt.PPU, 0, SpriteMeshType.FullRect); r.sp[i].name = a.sheet + "_" + i; }
            for (int i = 0; i < a.rows.Length; i++)
            {
                int d = DirIdx(a.rows[i]); if (d < 0) continue;
                r.start[d] = a.row_start != null && i < a.row_start.Length ? a.row_start[i] : i * a.frames;
                r.strikePx[d] = a.strike_px != null && a.strike_px.Length >= i * 2 + 2 ? new Vector2(a.strike_px[i * 2], a.strike_px[i * 2 + 1]) : new Vector2(r.pivot.x, r.pivot.y - r.h * 0.5f);
                if (a.strike_px_frames != null && a.strike_px_frames.Length >= (i + 1) * a.frames * 2)
                {
                    if (r.strikePxFrames == null) r.strikePxFrames = new Vector2[4 * a.frames];
                    for (int f = 0; f < a.frames; f++) { int k = (i * a.frames + f) * 2; r.strikePxFrames[d * a.frames + f] = new Vector2(a.strike_px_frames[k], a.strike_px_frames[k + 1]); }
                }
            }
            // a missing west row = the east row flipped (flipX keeps the feet pivot: pivot x is the cell centre); missing east = west flipped
            if (r.start[3] < 0 && r.start[1] >= 0) { r.start[3] = r.start[1]; r.flip[3] = true; r.strikePx[3] = r.strikePx[1]; if (r.strikePxFrames != null) for (int f = 0; f < a.frames; f++) r.strikePxFrames[3 * a.frames + f] = r.strikePxFrames[1 * a.frames + f]; }
            if (r.start[1] < 0 && r.start[3] >= 0) { r.start[1] = r.start[3]; r.flip[1] = true; r.strikePx[1] = r.strikePx[3]; if (r.strikePxFrames != null) for (int f = 0; f < a.frames; f++) r.strikePxFrames[1 * a.frames + f] = r.strikePxFrames[3 * a.frames + f]; }
            for (int d = 0; d < 4; d++) if (r.start[d] < 0) { _log.Add(Key(a.enemy, a.attack) + ": no " + new[] { "south", "east", "north", "west" }[d] + " row (falls back to south)"); r.start[d] = Mathf.Max(0, r.start[0]); }
            _log.Add(Key(a.enemy, a.attack) + " (" + (a.option ?? "") + ") " + a.sheet + " " + r.w + "x" + r.h + " pivot " + r.pivot.x + "," + r.pivot.y + " " + r.frames + "f @" + r.fps + " strike f" + r.strike + " (" + r.StrikeS.ToString("0.00") + " s) rows " + string.Join("/", a.rows) + (r.flip[3] ? " W=E flipped" : "") + (r.holdS > 0 ? " hold f" + (r.strike - 1) + " " + r.holdS.ToString("0.00") + " s" : "") + (r.tintKit > 0 ? " tint kit " + r.tintKit : "") + (!r.minTell ? " (no min tell)" : "") + (r.temp != null && r.temp.Length > 0 ? " TEMP " + string.Join("; ", r.temp) : ""));
            return r;
        }
    }

    public partial class HellordGame
    {
        // ---- per-enemy state lives on Enemy: atk1971 (row playing or null), atkT1971 (s since the tell started), atkDir1971 (0 S 1 E 2 N 3 W, locked at the tell start) ----
        public int atkStrikes1971, atkStrikeMiss1971; // test counters: strikes fired on the strike frame / off it
        bool Rows1971 => HellordTuning.I.attackRows1971;
        bool Deco1971(Enemy e) => e.atk1971 == null || HellordTuning.I.attackRowDecals1971; // old faint decals / tint / squash only without an art row (or tunable on)

        /// <summary>Starts an attack row for a base demon (variant 0, kit 0). Returns the tell length = wind-up frames (strike_frame / fps), or the fallback when no row plays.</summary>
        float AtkBegin1971(Enemy e, string attack, Vector2 aim, float fallback)
        {
            if (!Rows1971 || e.variant != 0 || e.k49 != 0 || e.boss || e.nest) return fallback; // t1994: a variant's own row (Bomber fuse) is not cancelled by a base-row start it cannot play
            e.atk1971 = null;
            var r = EnemyAttacks1971.Get(e.type, attack); if (r == null) return fallback;
            return AtkStart1975(e, r, aim); // t1975 shared start (HellordEnemyWire1975.cs): hold = max(row hold_s, min tell - wind-up; t1972 preset raises the min), direction locked from the aim
        }
        /// <summary>Call where the strike happens (bullet / hit test / lunge start / slam). Counts whether it lands on the strike frame.</summary>
        void AtkStrike1971(Enemy e)
        {
            var r = e.atk1971; if (r == null) return;
            // Think runs before AtkAnim1971, so atkT is still last frame's time (one game frame short of the tell timer that just hit 0).
            // Snap the row onto the strike frame: the strike frame is what shows on the frame the hit / bullet happens, at any frame rate.
            float sT = r.StrikeS + e.atkHold1971; // t1972 hold (0 when the preset is off)
            float gap = sT - e.atkT1971; int f = Mathf.FloorToInt(AtkShowT1971(e, r) * r.fps + 1e-3f);
            if (gap <= 1f / r.fps + 1e-3f && gap >= -1e-3f) atkStrikes1971++; else { atkStrikeMiss1971++; Debug.LogWarning("[t1971] " + r.enemy + "/" + r.attack + " strike fired " + gap.ToString("0.000") + " s off the strike frame (was on frame " + f + ", strike frame " + r.strike + ")"); }
            if (e.atkT1971 < sT) e.atkT1971 = sT; e.atkNew1971 = true; // shown this frame without another dt
            AtkTrace1971?.Invoke(e, "strike was f" + f + " gap " + gap.ToString("0.000"));
        }
        /// <summary>World point the projectile leaves from (hand / mouth on the strike frame), as a ground-plane position (bullets draw +0.6 u above it).</summary>
        Vector2 AtkMuzzle1971(Enemy e)
        {
            var r = e.atk1971; if (r == null || !HellordTuning.I.attackRowHandSpawn1971) return e.pos;
            float s = BodyScale2003(e); Vector2 o = r.StrikeOffset(e.atkDir1971) * s; // official attacks.json strike_px of this direction
            return e.pos + new Vector2(o.x, o.y - 0.6f);
        }
        /// <summary>Cancel (death, stun interrupt of a non-committed tell, state reset).</summary>
        void AtkStop1971(Enemy e) { e.atk1971 = null; }
        public Action<Enemy, string> AtkTrace1971; // test hook

        /// <summary>UpdateEnemies, after the walk frame is chosen: shows the attack frame. Advances only while the enemy's Think runs (freeze / non-committed stun pause both).</summary>
        /// <summary>t1972: row clock -> shown time. With a hold, frame strike-1 stays up until StrikeS + hold, then the row plays on unchanged.</summary>
        static float AtkShowT1971(Enemy e, AtkRow1971 r)
        {
            float h = e.atkHold1971, t = e.atkT1971; if (h <= 0f) return t;
            float S = r.StrikeS; if (t < S) return Mathf.Min(t, S - 1e-3f / r.fps); if (t < S + h) return S - 1e-3f / r.fps; return t - h;
        }
        void AtkAnim1971(Enemy e, float dt, bool thinking)
        {
            var r = e.atk1971; if (r == null) return;
            if (!e.alive || e.dying) { e.atk1971 = null; return; }
            if (e.atkNew1971) e.atkNew1971 = false; // the tell timer was set this frame and is first decremented next frame: same clock
            else if (thinking) e.atkT1971 += dt;
            int f = Mathf.FloorToInt(AtkShowT1971(e, r) * r.fps + 1e-3f);
            if (f >= r.frames) { if (r.loop) { e.atkT1971 = 0; e.atkHold1971 = 0; f = 0; } else { e.atk1971 = null; AtkTrace1971?.Invoke(e, "end"); return; } } // last frame = walk pose -> walk row
            int d = e.atkDir1971; if (BerserkCore46(e)) { e.walkRow = d * 4; return; } // HM-46: keep the Berserk body (the row still drives tell / strike timing, muzzle and FX anchors)
            e.sr.sprite = r.sp[r.start[d] + f]; e.sr.flipX = r.flip[d];
        }
    }
}
