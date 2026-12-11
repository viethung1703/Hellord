using System.Collections.Generic;
using UnityEngine;

// t2041 (VH Dec 6): minimap styles + hold-key big map + code-drawn frames.
//   mapStyle2041: 0 = old (cells + 5px icons), 1 = Isaac (even rounded boxes), 2 = Gungeon (rooms drawn at their real proportions).
//   Both new styles draw icons ONLY on special rooms (boss, elite, shop, treasure, curse, secret), also on rooms you have only seen.
//   bigMapKey2041 (hold) shows a big see-through map of the whole floor, auto-fitted to the 640x360 design canvas.
//   mapFrame2041: 0 = old panel texture, 1 well, 2 ember, 3 ash, 4 backing. Each option has a small corner (HUD) and a thicker big-map corner.
//   A frame = ONE corner sprite (top-left, mirrored to all four corners) whose last column is also the edge profile.
//   To make another frame the default: set mapFrame2041.
// Drawing runs in the shared 640x360 design px (UiAnchor / UiAnchorCentre), whole px only. Layouts are cached per floor.
namespace Hellord
{
    public partial class HellordGame
    {
        // ---------------- colours (Endesga 32) ----------------
        static Color32 Pal2041(char c)
        {
            switch (c)
            {
                case 'K': return new Color32(0x18, 0x14, 0x25, 255); case 'S': return new Color32(0x26, 0x2b, 0x44, 255); case 'D': return new Color32(0x3a, 0x44, 0x66, 255);
                case 'M': return new Color32(0x5a, 0x69, 0x88, 255); case 'G': return new Color32(0x8b, 0x9b, 0xb4, 255); case 'C': return new Color32(0xea, 0xd4, 0xaa, 255);
                case 'Y': return new Color32(0xfe, 0xe7, 0x61, 255); case 'A': return new Color32(0xfe, 0xae, 0x34, 255); case 'B': return new Color32(0xb8, 0x6f, 0x50, 255);
                case 'N': return new Color32(0x73, 0x3e, 0x39, 255); case 'V': return new Color32(0x3e, 0x27, 0x31, 255); case 'R': return new Color32(0xe4, 0x3b, 0x44, 255); case 'H': return new Color32(0xa2, 0x26, 0x33, 255);
                case 'P': return new Color32(0xb5, 0x50, 0x88, 255); case 'Q': return new Color32(0x2c, 0xe8, 0xf5, 255); case 'W': return new Color32(255, 255, 255, 255);
                default: return new Color32(0xf7, 0x76, 0x22, 255);
            }
        }

        // ---------------- icons: 5x5 shapes, scaled by slices, 1px ink outline added ----------------
        static readonly RoomType[] IconRooms2041 = { RoomType.Boss, RoomType.Elite, RoomType.Shrine, RoomType.Treasure, RoomType.Curse, RoomType.Secret };
        static readonly string[][] IconShapes2041 =
        {
            new[] { ".RRR.", "RRRRR", "RKRKR", ".RRR.", ".YKY." },   // boss: red skull, gold teeth
            new[] { "C.C.C", "CCCCC", "CCCCC", "YYYYY", "YYYYY" },   // elite: cream crown, gold band
            new[] { ".CCC.", "..C..", ".CCC.", "CCCCC", ".CCC." },   // shop: sack
            new[] { ".AAA.", "AAAAA", "KKYKK", "BBBBB", "BBBBB" },   // treasure: chest
            new[] { "..P..", ".PPP.", "PPPPP", "PPQPP", ".PPP." },   // curse: flame
            new[] { "..G..", ".GGG.", "GG.GG", ".GGG.", "..G.." },   // secret: spark
        };
        // 7 and 11 are the 5x5 shapes scaled by slices. 17 and 27 are hand-drawn (their own size, not the small ones scaled up).
        static readonly int[] IconSizes2041 = { 7, 11, 17, 27 };           // includes the 1px outline
        static readonly int[][] IconSlices2041 = { new[] { 1, 1, 1, 1, 1 }, new[] { 2, 2, 1, 2, 2 } };
        static readonly int[] IconRowOff2041 = { 0, 7, 18, 35 }; const int IconBlockH2041 = 62, IconCellW2041 = 27;
        static readonly string[][] IconInner17_2041 =
        {
            new[] { "...............", ".....RRRRR.....", "....RRRRRRR....", "...RRRRRRRRR...", "..RRKKRRRKKRR..", "..RKKKKRKKKKR..", "..RKKKKRKKKKR..", "..RRKKRRRKKRR..", "...RRRRRRRRR...", "...RRRYRYRRR...", "....RRYYYRR....", ".....RYKYR.....", "......RRR......", "...............", "..............." },  // Boss 15,
            new[] { "...C...C...C...", "...C...C...C...", "..CCC.CCC.CCC..", "..CCCCCCCCCCC..", ".CCCCCCCCCCCCC.", ".CCCCCCCCCCCCC.", ".CCYYYYYYYYYCC.", ".CYYYYYYYYYYYC.", "..YYYYYYYYYYY..", "..YYYYYYYYYYY..", "...YYYYYYYYY...", "...............", "...............", "...............", "..............." },  // Elite 15,
            new[] { "...............", "......CCC......", "......CCC......", ".......C.......", "......CCC......", ".....CCCCC.....", "....CCCCCCC....", "...CCCCCCCCC...", "..CCCCCCCCCCC..", "..CCCCCCCCCCC..", "...CC.....CC...", "...CC.....CC...", "....C.....C....", "...............", "..............." },  // Shrine 15,
            new[] { "...............", "....AAAAAAA....", "...AAAAAAAAA...", "..AAAAAAAAAAA..", "..AAAAAAAAAAA..", "..KKKKKYKKKKK..", "..KKKKKYKKKKK..", "..BBBBBYBBBBB..", "..BBBBBBBBBBB..", "..BBBBBBBBBBB..", "..BBBBBBBBBBB..", "..BBBBBBBBBBB..", "...BBBBBBBBB...", "...............", "..............." },  // Treasure 15,
            new[] { "...............", ".......P.......", "......PPP......", ".....PPPPP.....", ".....PPPPP.....", "....PPPPPPP....", "....PPPQPPP....", "....PPQQQPP....", "....PPPQPPP....", ".....PPPPP.....", "......PPP......", ".......P.......", "...............", "...............", "..............." },  // Curse 15,
            new[] { "...............", ".......G.......", "......GGG......", ".....GGGGG.....", "....GGG.GGG....", "...GGG...GGG...", "..GGG.....GGG..", ".GGG.......GGG.", "..GGG.....GGG..", "...GGG...GGG...", "....GGG.GGG....", ".....GGGGG.....", "......GGG......", ".......G.......", "..............." },  // Secret 15
        };
        static readonly string[][] IconInner27_2041 =
        {
            new[] { ".........................", ".........................", ".........................", "..........RRRRR..........", "........RRRRRRRRR........", ".......RRRRRRRRRRR.......", "......RRRRRRRRRRRRR......", ".....RRRRRRRRRRRRRRR.....", ".....RRRKKKRRRKKKRRR.....", "....RRKKKKKRRRKKKKKRR....", "....RRKKKKKRRRKKKKKRR....", "....RRKKKKKRRRKKKKKRR....", ".....RRRKKKRRRKKKRRR.....", ".....RRRRRRRRRRRRRRR.....", ".....RRRRRRRRRRRRRRR.....", "......RRRRRYRYRRRRR......", "......RRRRYYYYYRRRR......", ".......RRRYYYYYRRR.......", "........RRYYKYYRR........", ".........RRYKYRR.........", "..........RRRRR..........", "...........RRR...........", ".........................", ".........................", "........................." },  // Boss 25,
            new[] { ".........................", ".........................", ".........................", ".........................", "......C.....C.....C......", "......C.....C.....C......", ".....CCC...CCC...CCC.....", ".....CCC...CCC...CCC.....", "....CCCCCCCCCCCCCCCCC....", "....CCCCCCCCCCCCCCCCC....", "...CCCCCCCCCCCCCCCCCCC...", "...CCCCCCCCCCCCCCCCCCC...", "...CCCYYYYYYYYYYYYYCCC...", "...CCYYYYYYYYYYYYYYYCC...", "...CYYYYYYYYYYYYYYYYYC...", "....YYYYYYYYYYYYYYYYY....", "....YYYYYYYYYYYYYYYYY....", ".....YYYYYYYYYYYYYYY.....", ".....YYYYYYYYYYYYYYY.....", "......YYYYYYYYYYYYY......", ".........................", ".........................", ".........................", ".........................", "........................." },  // Elite 25,
            new[] { ".........................", ".........................", ".........................", ".........................", "...........CCC...........", "...........CCC...........", "...........CCC...........", "............C............", "...........CCC...........", "..........CCCCC..........", ".........CCCCCCC.........", "........CCCCCCCCC........", ".......CCCCCCCCCCC.......", "......CCCCCCCCCCCCC......", ".....CCCCCCCCCCCCCCC.....", ".....CCCCCCCCCCCCCCC.....", ".....CCCCCCCCCCCCCCC.....", "......CCC.......CCC......", "......CCC.......CCC......", "......CCC.......CCC......", ".......CC.......CC.......", ".........................", ".........................", ".........................", "........................." },  // Shrine 25,
            new[] { ".........................", ".........................", ".........................", ".........................", "........AAAAAAAAA........", ".......AAAAAAAAAAA.......", "......AAAAAAAAAAAAA......", "......AAAAAAAAAAAAA......", "......AAAAAAAAAAAAA......", "......KKKKKKYKKKKKK......", "......KKKKKKYKKKKKK......", "......BBBBBBYBBBBBB......", "......BBBBBBBBBBBBB......", "......BBBBBBBBBBBBB......", "......BBBBBBBBBBBBB......", "......BBBBBBBBBBBBB......", "......BBBBBBBBBBBBB......", "......BBBBBBBBBBBBB......", "......BBBBBBBBBBBBB......", ".......BBBBBBBBBBB.......", ".........................", ".........................", ".........................", ".........................", "........................." },  // Treasure 25,
            new[] { ".........................", ".........................", ".........................", ".........................", "............P............", "...........PPP...........", "..........PPPPP..........", ".........PPPPPPP.........", ".........PPPPPPP.........", "........PPPPPPPPP........", "........PPPQQQPPP........", "........PPQQQQQPP........", "........PPQQQQQPP........", "........PPPQQQPPP........", "........PPPPPPPPP........", ".........PPPPPPP.........", ".........PPPPPPP.........", "..........PPPPP..........", "...........PPP...........", "............P............", ".........................", ".........................", ".........................", ".........................", "........................." },  // Curse 25,
            new[] { ".........................", ".........................", ".........................", "............G............", "...........GGG...........", "..........GGGGG..........", ".........GGG.GGG.........", "........GGG...GGG........", ".......GGG.....GGG.......", "......GGG.......GGG......", ".....GGG.........GGG.....", "....GGG...........GGG....", "...GGG.............GGG...", "....GGG...........GGG....", ".....GGG.........GGG.....", "......GGG.......GGG......", ".......GGG.....GGG.......", "........GGG...GGG........", ".........GGG.GGG.........", "..........GGGGG..........", "...........GGG...........", "............G............", ".........................", ".........................", "........................." },  // Secret 25
        };
        Texture2D _tIcons2041;
        void EnsureMapTex2041()
        {
            if (_tIcons2041 != null) return;
            int W = IconRooms2041.Length * IconCellW2041, H = 2 * IconBlockH2041; var px = new Color32[W * H];
            for (int v = 0; v < 2; v++)
                for (int t = 0; t < IconRooms2041.Length; t++)
                    for (int s = 0; s < IconSizes2041.Length; s++)
                    {
                        int size = IconSizes2041[s]; var grid = new char[size, size];
                        if (s >= 2)
                        {
                            var inner = s == 2 ? IconInner17_2041[t] : IconInner27_2041[t];
                            for (int r = 0; r < inner.Length; r++)
                                for (int c = 0; c < inner[r].Length; c++)
                                {
                                    char ch = inner[r][c]; if (ch == '.') continue; if (v == 1 && t != 0 && ch != 'K') ch = 'G';
                                    grid[c + 1, r + 1] = ch;
                                }
                        }
                        else
                        {
                            var sl = IconSlices2041[s]; var ed = new int[6]; for (int k = 0; k < 5; k++) ed[k + 1] = ed[k] + sl[k];
                            var shape = IconShapes2041[t];
                            for (int r = 0; r < 5; r++)
                                for (int c = 0; c < 5; c++)
                                {
                                    char ch = shape[r][c]; if (ch == '.') continue; if (v == 1 && t != 0 && ch != 'K') ch = 'G'; // seen-only rooms: grey (the boss keeps its colours)
                                    for (int y = ed[r]; y < ed[r + 1]; y++) for (int x = ed[c]; x < ed[c + 1]; x++) grid[x + 1, y + 1] = ch;
                                }
                        }
                        for (int y = 0; y < size; y++)
                            for (int x = 0; x < size; x++)
                            {
                                if (grid[x, y] != 0) continue;
                                bool nb = (x > 0 && grid[x - 1, y] != 0 && grid[x - 1, y] != 'o') || (x < size - 1 && grid[x + 1, y] != 0 && grid[x + 1, y] != 'o') || (y > 0 && grid[x, y - 1] != 0 && grid[x, y - 1] != 'o') || (y < size - 1 && grid[x, y + 1] != 0 && grid[x, y + 1] != 'o');
                                if (nb) grid[x, y] = 'o'; // outline mark (set after the scan of this pixel only reads real fill, never other outline marks)
                            }
                        for (int y = 0; y < size; y++)
                            for (int x = 0; x < size; x++)
                            {
                                char ch = grid[x, y]; if (ch == 0) continue;
                                int ty = v * IconBlockH2041 + IconRowOff2041[s] + y; px[(H - 1 - ty) * W + t * IconCellW2041 + x] = Pal2041(ch == 'o' ? 'K' : ch);
                            }
                    }
            _tIcons2041 = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; _tIcons2041.SetPixels32(px); _tIcons2041.Apply(false);
        }
        static int IconIx2041(RoomType t) { for (int i = 0; i < IconRooms2041.Length; i++) if (IconRooms2041[i] == t) return i; return -1; }
        /// <summary>Largest icon whose outline still leaves one clear pixel inside the room stroke.</summary>
        static int IconPick2041(int w, int h, int stroke) { int best = 0; for (int s = 0; s < IconSizes2041.Length; s++) if (IconSizes2041[s] + 2 * (stroke + 1) <= Mathf.Min(w, h)) best = s; return best; }

        // ---------------- frames: top-left corner sprite; last column = edge profile; F = panel fill; '.' = empty ----------------
        // 1 well (recessed iron + ram-horn curls), 2 ember (same + thin dark-red inner line), 3 ash (thinner rim, horns carry the motif), 4 backing (dark fill, small hooks).
        // Each option has a small HUD corner and a thicker big-map corner. Corners are identical (mirrored); edges are a constant stroke.
        static readonly string[][] Frames2041 =
        {
            new[] { ".KKKKKKKKKKKKK", "KSVNNNNNNNSSSS", "KVDVVVVVVNDDDD", "KNVSSSSSVNSSSS", "KNVSKKKVVNKKKK", "KNVSKFVNNVFFFF", "KNVSKVFFFFFFFF", "KNVSVNFFFFFFFF", "KNVVVNFFFFFFFF", "KNNNNVFFFFFFFF", "KSDSKFFFFFFFFF", "KSDSKFFFFFFFFF", "KSDSKFFFFFFFFF", "KSDSKFFFFFFFFF" },  // 1 well small,
            new[] { ".KKKKKKKKKKKKK", "KSVNNNNNNNSSSS", "KVDVVVVVVNDDDD", "KNVHHHHHVNHHHH", "KNVHKKKVVNKKKK", "KNVHKFVNNVFFFF", "KNVHKVFFFFFFFF", "KNVHVNFFFFFFFF", "KNVVVNFFFFFFFF", "KNNNNVFFFFFFFF", "KSDHKFFFFFFFFF", "KSDHKFFFFFFFFF", "KSDHKFFFFFFFFF", "KSDHKFFFFFFFFF" },  // 2 ember small,
            new[] { ".KKKKKKKKKKKKK", "KSVNNNNNNNSSSS", "KVKVVVVVVNKKKK", "KNVFFFFFVNFFFF", "KNVFFFFVVNFFFF", "KNVFFFVNNVFFFF", "KNVFFVFFFFFFFF", "KNVFVNFFFFFFFF", "KNVVVNFFFFFFFF", "KNNNNVFFFFFFFF", "KSKFFFFFFFFFFF", "KSKFFFFFFFFFFF", "KSKFFFFFFFFFFF", "KSKFFFFFFFFFFF" },  // 3 ash small,
            new[] { ".KKKKKKKK", "KSVNNNSSS", "KVFFFNFFF", "KNFVNVFFF", "KNFNFFFFF", "KNNVFFFFF", "KSFFFFFFF", "KSFFFFFFF", "KSFFFFFFF" },  // 4 back small
        };
        static readonly string[][] FramesBig2041 =
        {
            new[] { ".KKKKKKKKKKKKKKKKKKKKKKK", "KKKKKKKKKKKKKKKKKKKKKKKK", "KKSSVNNNNNNNNNNNNSSSSSSS", "KKSSNNNNNNNNNNNNNSSSSSSS", "KKVNDVVVVVVVVVVNNDDDDDDD", "KKNNVVVVVVVVVVVNNDDDDDDD", "KKNNVVSSSSSSSSVNNSSSSSSS", "KKNNVVSSSSSSSSVNNSSSSSSS", "KKNNVVSSKKKNVVVNNKKKKKKK", "KKNNVVSSKKVVNNNNVKKKKKKK", "KKNNVVSSKVFFFFFFFFFFFFFF", "KKNNVVSSNVFFFFFFFFFFFFFF", "KKNNVVSSVNFFFFFFFFFFFFFF", "KKNNVVSSVNFFFFFFFFFFFFFF", "KKNNVVVVVNFFFFFFFFFFFFFF", "KKNNNNNNNNFFFFFFFFFFFFFF", "KKNNNNNNNVFFFFFFFFFFFFFF", "KKSSDDSSKKFFFFFFFFFFFFFF", "KKSSDDSSKKFFFFFFFFFFFFFF", "KKSSDDSSKKFFFFFFFFFFFFFF", "KKSSDDSSKKFFFFFFFFFFFFFF", "KKSSDDSSKKFFFFFFFFFFFFFF", "KKSSDDSSKKFFFFFFFFFFFFFF", "KKSSDDSSKKFFFFFFFFFFFFFF" },  // 1 well big,
            new[] { ".KKKKKKKKKKKKKKKKKKKKKKK", "KKKKKKKKKKKKKKKKKKKKKKKK", "KKSSVNNNNNNNNNNNNSSSSSSS", "KKSSNNNNNNNNNNNNNSSSSSSS", "KKVNDVVVVVVVVVVNNDDDDDDD", "KKNNVVVVVVVVVVVNNDDDDDDD", "KKNNVVHHHHHHHHVNNHHHHHHH", "KKNNVVHKKKKKKKVNNKKKKKKK", "KKNNVVHKKKKNVVVNNKKKKKKK", "KKNNVVHKKFVVNNNNVFFFFFFF", "KKNNVVHKKVFFFFFFFFFFFFFF", "KKNNVVHKNVFFFFFFFFFFFFFF", "KKNNVVHKVNFFFFFFFFFFFFFF", "KKNNVVHKVNFFFFFFFFFFFFFF", "KKNNVVVVVNFFFFFFFFFFFFFF", "KKNNNNNNNNFFFFFFFFFFFFFF", "KKNNNNNNNVFFFFFFFFFFFFFF", "KKSSDDHKKFFFFFFFFFFFFFFF", "KKSSDDHKKFFFFFFFFFFFFFFF", "KKSSDDHKKFFFFFFFFFFFFFFF", "KKSSDDHKKFFFFFFFFFFFFFFF", "KKSSDDHKKFFFFFFFFFFFFFFF", "KKSSDDHKKFFFFFFFFFFFFFFF", "KKSSDDHKKFFFFFFFFFFFFFFF" },  // 2 ember big,
            new[] { ".KKKKKKKKKKKKKKKKKKKKK", "KKKKKKKKKKKKKKKKKKKKKK", "KKSSVNNNNNNNNNNNNSSSSS", "KKSSNNNNNNNNNNNNNSSSSS", "KKVNKVVVVVVVVVVNNKKKKK", "KKNNVVVVVVVVVVVNNKKKKK", "KKNNVVFFFFFFFFVNNFFFFF", "KKNNVVFFFFFFFFVNNFFFFF", "KKNNVVFFFFFNVVVNNFFFFF", "KKNNVVFFFFVVNNNNVFFFFF", "KKNNVVFFFVFFFFFFFFFFFF", "KKNNVVFFNVFFFFFFFFFFFF", "KKNNVVFFVNFFFFFFFFFFFF", "KKNNVVFFVNFFFFFFFFFFFF", "KKNNVVVVVNFFFFFFFFFFFF", "KKNNNNNNNNFFFFFFFFFFFF", "KKNNNNNNNVFFFFFFFFFFFF", "KKSSKKFFFFFFFFFFFFFFFF", "KKSSKKFFFFFFFFFFFFFFFF", "KKSSKKFFFFFFFFFFFFFFFF", "KKSSKKFFFFFFFFFFFFFFFF", "KKSSKKFFFFFFFFFFFFFFFF" },  // 3 ash big,
            new[] { ".KKKKKKKKKKKKKKK", "KKKKKKKKKKKKKKKK", "KKSVNNNNNNNNSSSS", "KKVNNNNNNNNNSSSS", "KKNNFFFFFFNNFFFF", "KKNNFFFFFFNNFFFF", "KKNNFFFFVFNNFFFF", "KKNNFFFVNNNVFFFF", "KKNNFFVNFFFFFFFF", "KKNNFFFNFFFFFFFF", "KKNNNNNNFFFFFFFF", "KKNNNNNVFFFFFFFF", "KKSSFFFFFFFFFFFF", "KKSSFFFFFFFFFFFF", "KKSSFFFFFFFFFFFF", "KKSSFFFFFFFFFFFF" },  // 4 back big
        };
        readonly Dictionary<string, Texture2D> _frameTex2041 = new Dictionary<string, Texture2D>();
        Texture2D FrameTex2041(int idx, int w, int h, int fillA, bool big)
        {
            string key = idx + ":" + (big ? "B" : "S") + ":" + w + "x" + h + ":" + fillA; if (_frameTex2041.TryGetValue(key, out var tex)) return tex;
            var g = (big ? FramesBig2041 : Frames2041)[idx - 1]; int cs = g.Length; var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int sx = x < cs ? x : x >= w - cs ? w - 1 - x : cs - 1, sy = y < cs ? y : y >= h - cs ? h - 1 - y : cs - 1; char ch = g[sy][sx]; if (ch == '.') continue;
                    px[(h - 1 - y) * w + x] = ch == 'F' ? new Color32(0x18, 0x14, 0x25, (byte)Mathf.Clamp(fillA, 0, 255)) : Pal2041(ch);
                }
            tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; tex.SetPixels32(px); tex.Apply(false);
            _frameTex2041[key] = tex; return tex;
        }
        /// <summary>Pad so room boxes clear the corner horns of the current frame.</summary>
        int FramePad2041(bool big)
        {
            int idx = Mathf.Clamp(HellordTuning.I.mapFrame2041, 0, Frames2041.Length);
            if (idx == 0) return big ? BigPad2041 : MapPad2041;
            var g = (big ? FramesBig2041 : Frames2041)[idx - 1]; int cs = g.Length, last = 0;
            for (int i = 0; i < cs - 1; i++)
                for (int j = 0; j < cs - 1; j++)
                {
                    char ch = g[i][j];
                    if (ch == 'N' || ch == 'V' || ch == 'B') { if (i > last) last = i; if (j > last) last = j; }
                }
            return Mathf.Max(8, last + 2);
        }
        /// <summary>Panel + frame. idx 0 = the old ui_minimap_panel 9-slice.</summary>
        void DrawMapFrame2041(float x, float y, float w, float h, bool big)
        {
            var T = HellordTuning.I; int idx = Mathf.Clamp(T.mapFrame2041, 0, Frames2041.Length);
            if (idx == 0) { GUI.color = new Color(1, 1, 1, big ? 0.85f * _guiA : _guiA); Nine(_tPanel, 0, 48, 40, 5, 5, 4, 4, x, y, w, h); }
            else { GUI.color = new Color(1, 1, 1, _guiA); GUI.DrawTexture(new Rect(x, y, w, h), FrameTex2041(idx, (int)w, (int)h, big ? T.bigMapFillAlpha2041 : 0xC8, big)); }
            GUI.color = new Color(1, 1, 1, _guiA);
        }

        // ---------------- layout (cached per floor) ----------------
        sealed class MapLay2041 { public FloorRoom first; public int count, style, pad; public bool big; public int[] x, y, w, h; public int pw, ph, stroke, conn, k; }
        MapLay2041 _lay2041, _layBig2041;
        public int MapStyle2041 => !_pathMode42 && floor.Count > 0 ? Mathf.Clamp(HellordTuning.I.mapStyle2041, 0, 2) : 0;
        public float MapScale2041 => MapStyle2041 == 0 ? Mathf.Clamp(HellordTuning.I.hudMinimapScale, 1f, 3f) : 1f; // new styles are drawn at whole px, no 1.5x
        public float MapW2041() => MapStyle2041 == 0 ? floorCols * 10 + 9 : Lay2041(MapStyle2041, false).pw;
        public float MapH2041() => MapStyle2041 == 0 ? floorRows * 8 + 9 : Lay2041(MapStyle2041, false).ph;
        const int MapPad2041 = 8, MapGap2041 = 3, BigPad2041 = 12, BigMaxW2041 = 604, BigMaxH2041 = 332, BigMaxK2041 = 6;

        static int Odd2041(float v) => (int)(2 * Mathf.Floor(v / 2f) + 1);
        static void RoomDim2041(FloorRoom r, int style, int k, out int w, out int h)
        {
            int bw = 13, bh = 11;
            if (style == 2)
            {
                int aw = r.type == RoomType.Boss ? 1536 : 640, ah = r.type == RoomType.Boss ? 864 : 368;
                if (!string.IsNullOrEmpty(r.art)) { var m = System.Text.RegularExpressions.Regex.Match(r.art, @"(\d+)x(\d+)"); if (m.Success) { aw = int.Parse(m.Groups[1].Value); ah = int.Parse(m.Groups[2].Value); } }
                bw = Odd2041(Mathf.Clamp(13f * aw / 640f, 13f, 21f)); bh = Odd2041(Mathf.Clamp(11f * ah / 368f, 11f, 17f)); // real proportions, never below the Isaac box
            }
            w = bw * k; h = bh * k; if (w % 2 == 0) w++; if (h % 2 == 0) h++; // odd sizes: connectors and icons sit on the true centre pixel
        }
        MapLay2041 PackLay2041(int style, int k, int gap, int pad, bool big)
        {
            int n = floor.Count, cols = 1, rows = 1; for (int i = 0; i < n; i++) { cols = Mathf.Max(cols, floor[i].gx + 1); rows = Mathf.Max(rows, floor[i].gy + 1); }
            var L = new MapLay2041 { first = floor[0], count = n, style = style, big = big, x = new int[n], y = new int[n], w = new int[n], h = new int[n], k = k };
            var cw = new int[cols]; var rh = new int[rows];
            for (int i = 0; i < n; i++) { RoomDim2041(floor[i], style, k, out L.w[i], out L.h[i]); cw[floor[i].gx] = Mathf.Max(cw[floor[i].gx], L.w[i]); rh[floor[i].gy] = Mathf.Max(rh[floor[i].gy], L.h[i]); } // every room reserves space: the panel never jumps when a room is revealed
            var xs = new int[cols]; var ys = new int[rows]; xs[0] = pad; ys[0] = pad;
            for (int i = 1; i < cols; i++) xs[i] = xs[i - 1] + cw[i - 1] + gap; for (int i = 1; i < rows; i++) ys[i] = ys[i - 1] + rh[i - 1] + gap;
            L.pad = pad; L.pw = xs[cols - 1] + cw[cols - 1] + pad; L.ph = ys[rows - 1] + rh[rows - 1] + pad;
            for (int i = 0; i < n; i++) { var r = floor[i]; L.x[i] = xs[r.gx] + (cw[r.gx] - L.w[i]) / 2; L.y[i] = ys[r.gy] + (rh[r.gy] - L.h[i]) / 2; }
            L.stroke = big ? (k + 1) / 2 : 1; L.conn = big && k > 1 ? 3 : 1;
            return L;
        }
        MapLay2041 Lay2041(int style, bool big)
        {
            int pad = FramePad2041(big);
            var c = big ? _layBig2041 : _lay2041;
            if (c != null && c.count == floor.Count && c.style == style && c.pad == pad && ReferenceEquals(c.first, floor[0])) return c;
            if (!big) c = PackLay2041(style, 1, MapGap2041, pad, false);
            else
            {
                for (int k = BigMaxK2041; k >= 1; k--) { c = PackLay2041(style, k, k > 1 ? k + 2 : MapGap2041, pad, true); if (c.pw <= BigMaxW2041 && c.ph <= BigMaxH2041) break; } // biggest whole scale that fits with margins
            }
            if (big) _layBig2041 = c; else _lay2041 = c; return c;
        }

        // ---------------- drawing ----------------
        static void MapFill2041(float x, float y, float w, float h, Color32 c)
        {
            if (w <= 0 || h <= 0) return; var tc = (Color)c; tc.a *= _guiA; GUI.color = tc; GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
        }
        /// <summary>Rounded box: constant stroke s, the four outer corner blocks (s x s) are empty, so all corners are identical.</summary>
        static void MapBox2041(float x, float y, int w, int h, int s, Color32 outline, bool fill, Color32 fillC)
        {
            if (fill) MapFill2041(x + s, y + s, w - 2 * s, h - 2 * s, fillC);
            MapFill2041(x + s, y, w - 2 * s, s, outline); MapFill2041(x + s, y + h - s, w - 2 * s, s, outline);
            MapFill2041(x, y + s, s, h - 2 * s, outline); MapFill2041(x + w - s, y + s, s, h - 2 * s, outline);
        }
        /// <summary>0 current, 1 cleared, 2 visited (not cleared), 3 seen only.</summary>
        int MapState2041(int i) { var r = floor[i]; return i == curRoom ? 0 : r.visited ? (r.cleared ? 1 : 2) : 3; }
        void DrawMapBody2041(MapLay2041 L, float ox, float oy)
        {
            EnsureMapTex2041(); Color32 cMid = Pal2041('M'), cDark = Pal2041('D');
            for (int i = 0; i < floor.Count; i++) // corridors first (they only cover the gaps)
            {
                if (!RoomShown(i)) continue; var r = floor[i]; int st = MapState2041(i);
                for (int dn = 1; dn <= 2; dn++)
                {
                    int n = r.nb[dn]; if (n < 0 || !RoomShown(n)) continue; Color32 c = st != 3 && MapState2041(n) != 3 ? cMid : cDark;
                    if (dn == 1) MapFill2041(ox + L.x[i] + L.w[i], oy + L.y[i] + L.h[i] / 2 - L.conn / 2, L.x[n] - (L.x[i] + L.w[i]), L.conn, c);
                    else MapFill2041(ox + L.x[i] + L.w[i] / 2 - L.conn / 2, oy + L.y[i] + L.h[i], L.conn, L.y[n] - (L.y[i] + L.h[i]), c);
                }
            }
            for (int i = 0; i < floor.Count; i++)
            {
                if (!RoomShown(i)) continue; var r = floor[i]; int st = MapState2041(i);
                Color32 o = st == 0 ? Pal2041('W') : st == 1 ? Pal2041('G') : st == 2 ? cMid : cDark, f = st == 0 ? Pal2041('C') : st == 1 ? cMid : cDark;
                float bx = ox + L.x[i], by = oy + L.y[i]; MapBox2041(bx, by, L.w[i], L.h[i], L.stroke, o, st != 3, f);
                int ti = IconIx2041(r.type); if (ti < 0) continue;
                int sz = IconPick2041(L.w[i], L.h[i], L.stroke), S = IconSizes2041[sz]; GUI.color = new Color(1, 1, 1, _guiA);
                Blit(_tIcons2041, ti * IconCellW2041, (st == 3 ? IconBlockH2041 : 0) + IconRowOff2041[sz], S, S, bx + (L.w[i] - S) / 2, by + (L.h[i] - S) / 2);
            }
            GUI.color = new Color(1, 1, 1, _guiA);
        }
        /// <summary>Corner map for styles 1 / 2 (called from DrawMinimapB, drawn at scale 1, right edge x 636, top y 4).</summary>
        void DrawMinimap2041(int style)
        {
            var L = Lay2041(style, false); float mw = L.pw, mh = L.ph, mx = 636 - mw, my = 4;
            DrawMapFrame2041(mx, my, mw, mh, false);
            if (HellordTuning.I.hudFloorNumber) { string fl = "FLOOR " + (FloorIdx + 1) + "/" + FloorCount + " " + FloorLabel53(ThemeSlot53, false); Text(fl, 636 - TextW(fl), my + mh + 3 + FloorLblDy45(), FloorIdx == 0 ? Color.white : new Color32(0xfe, 0xe7, 0x61, 255)); }
            if (HellordTuning.I.hudRoomSize2029 && Cur != null && !string.IsNullOrEmpty(Cur.art)) { var ap = Cur.art.Split('_'); string rs = _room != null ? "ROOM " + _room.D.w + "X" + _room.D.h /* t2155: the loaded room's real size */ : "ROOM " + (ap.Length > 1 ? ap[1].ToUpperInvariant() : Cur.art.ToUpperInvariant()); Text(rs, 636 - TextW(rs), my + mh + 3 + FloorLblDy45() + (HellordTuning.I.hudFloorNumber ? 10 : 0), new Color32(0x8b, 0x9b, 0xb4, 255)); }
            DrawMapBody2041(L, mx, my);
        }

        // ---------------- hold-key big map ----------------
        /// <summary>Key check for BOTH input paths (HInput.BindHeld has an Input System and a legacy version). Default C. t2043: Tab is never the big-map key (Tab always toggles auto-aim). If the tuning string is Tab or empty, C is used instead. M is the F10 map-reveal alias.</summary>
        static bool IsTabKey2043(string k) => !string.IsNullOrEmpty(k) && string.Equals(k, "Tab", System.StringComparison.OrdinalIgnoreCase);
        static string BigMapKey2043()
        {
            var T = HellordTuning.I; string k = string.IsNullOrEmpty(T.bigMapKey2041) ? "C" : T.bigMapKey2041;
            return IsTabKey2043(k) ? "C" : k;
        }
        bool BigMapHeld2041()
        {
            var T = HellordTuning.I; if (!T.bigMapOn2041 || floor.Count == 0 || _pathMode42 || mode != Mode.Play || Time.timeScale <= 0f || _tmOpen) return false;
            string k = BigMapKey2043(); if (IsTabKey2043(k) || !HInput.BindHeld(k)) return false;
            if (!Manual716) return true;
            if (Bind716(Act716.Map) == k) return true; // t2043: Map now defaults to C, so it must not block the hold-C map
            return Free716(k);
        }
        /// <summary>Drawn first in DrawHudB so the HUD (goal box, HP) stays on top. Style 0 uses the Isaac shapes here.</summary>
        void DrawBigMap2041()
        {
            if (!BigMapHeld2041()) return; var T = HellordTuning.I; int style = MapStyle2041 == 2 ? 2 : 1;
            UiAnchorCentre(); var cb = HellordUiScale.CentreBounds; MapFill2041(cb.x, cb.y, cb.width, cb.height, new Color32(0x18, 0x14, 0x25, (byte)Mathf.Clamp(Mathf.RoundToInt(T.bigMapVeil2041 * 255f), 0, 255)));
            var L = Lay2041(style, true); float x = Mathf.Floor((HW - L.pw) / 2f), y = Mathf.Floor((HH - L.ph) / 2f);
            DrawMapFrame2041(x, y, L.pw, L.ph, true); DrawMapBody2041(L, x, y); GUI.color = Color.white;
        }
    }
}
