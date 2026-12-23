using System.Collections.Generic;
using UnityEngine;

// v0.0.49e: PixelLab v14 Mortar enemy sheets (Bloater, Rice Ghost, Grinder Monk). Art only: no Mortar floor / spawns / combat yet.
// Layout (same as Frost Caster): 38x32 cells, 8 cols x 12 rows, pivot (19,27), PPU 16. Rows from the top:
// 0-2 idle S/E/N, 3-5 walk S/E/N, 6-8 cast S/E/N, 9-10 hurt S/E, 11 death S. W = flip E.
namespace Hellord
{
    public enum MortarKind49e { Bloater, RiceGhost, GrinderMonk }
    public enum MortarAnim49e { Idle = 0, Walk = 3, Cast = 6, Hurt = 9, Death = 11 }

    public static class MortarArt49e
    {
        static readonly string[] Names = { "enemy_bloater", "enemy_rice_ghost", "enemy_grinder_monk" };
        /// <summary>Real frame counts per row (from the v14 json), so loops skip empty cells.</summary>
        static readonly int[][] RowFrames =
        {
            new[] { 8, 8, 8, 8, 8, 8, 8, 8, 8, 6, 6, 8 },
            new[] { 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8 },
            new[] { 8, 8, 8, 8, 8, 8, 8, 8, 8, 6, 6, 7 },
        };
        static readonly Dictionary<int, Sprite[]> _cache = new Dictionary<int, Sprite[]>();
        public static string SheetName(MortarKind49e k) => Names[(int)k];
        /// <summary>All 96 frames, or null when the sheet is off / missing.</summary>
        public static Sprite[] Frames(MortarKind49e k)
        {
            if (!HellordTuning.I.mortarSheets49e) return null;
            if (_cache.TryGetValue((int)k, out var f)) return f;
            f = HArt.Missing(Names[(int)k]) ? null : HArt.Sheet(Names[(int)k]);
            if (f != null && f.Length < 96) f = f.Length >= 24 ? f : null; // HM-46 Berserk Batch 2/3: all 3 Mortar demons = 24-frame strips
            _cache[(int)k] = f; return f;
        }
        /// <summary>dir: 0 S, 1 E, 2 N, 3 W (flipX). Hurt has no N (uses S); death is S only.</summary>
        public static int Row(MortarAnim49e a, int dir)
        {
            int d = dir == 3 ? 1 : dir;
            if (a == MortarAnim49e.Death) return 11;
            if (a == MortarAnim49e.Hurt) return 9 + (d == 1 ? 1 : 0);
            return (int)a + d;
        }
        public static int FrameCount(MortarKind49e k, int row) => Mathf.Min(8, RowFrames[(int)k][row]);
        /// <summary>Sprite index for anim time t (seconds) at fps; loops unless Death.</summary>
        public static int Index(MortarKind49e k, MortarAnim49e a, int dir, float t, float fps = 8f)
        {
            if (Berserk46(k)) return IndexBerserk46(a, dir, t, fps); // HM-46 Berserk Batch 2/3: all 3 Mortar sheets are 24-frame strips
            int row = Row(a, dir), n = FrameCount(k, row), f = Mathf.FloorToInt(t * fps);
            f = a == MortarAnim49e.Death || a == MortarAnim49e.Hurt ? Mathf.Min(f, n - 1) : ((f % n) + n) % n;
            return row * 8 + f;
        }
        public static bool FlipX(int dir) => dir == 3;
        /// <summary>HM-46 Berserk Batch 2 Bloater strip: walk S/E/N/W 0-3/4-7/8-11/12-15 (west is its own row), gore death 16-23.</summary>
        static int IndexBerserk46(MortarAnim49e a, int dir, float t, float fps)
        {
            int f = Mathf.FloorToInt(t * fps);
            if (a == MortarAnim49e.Death) return HArt.EnemyDeath0 + Mathf.Clamp(f, 0, HArt.EnemyDeathN - 1);
            int d = dir & 3; int fw = Mathf.FloorToInt(t * HArt.EnemyWalkFps); int w = a == MortarAnim49e.Walk ? ((fw % HArt.EnemyWalkN) + HArt.EnemyWalkN) % HArt.EnemyWalkN : 0; // HM-51: Idle / Cast / Hurt hold standing frame 0 (only Walk cycles)
            return d * HArt.EnemyWalkN + w;
        }
        public static bool BloaterBerserk46 => Berserk46(MortarKind49e.Bloater);
        /// <summary>HM-46 Berserk Batch 3: true when this Mortar demon's sheet is the 24-frame Berserk strip (Bloater, Rice Ghost, Grinder Monk).</summary>
        public static bool Berserk46(MortarKind49e k) { var f = Frames(k); return f != null && f.Length >= 24 && f.Length < 96; }
    }
}
