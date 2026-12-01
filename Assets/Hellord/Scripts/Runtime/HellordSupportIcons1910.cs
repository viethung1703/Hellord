using UnityEngine;

namespace Hellord
{
    // =====================================================================================================================
    // t1910 (VH ok t1909): Hellord Art's 32 px support icons replace the 20 px ones wherever a support icon is drawn.
    //   sheets   : Resources/HellordArt/ui_v44_supports_32.png      (56 cells, same order as ui_v44_supports_20; cell 44 = Heightened Curse,
    //                                                                 53-55 = Executioner / Soul Harvest / Explode on Kill)
    //              Resources/HellordArt/ui_t1910_supports_new13_32.png (13 cells, same order as ui_t1886_supports_new13_20 / SupNewOrder1886)
    //              sources + order files: Assets/Hellord/Art/Supports_t1910_32
    //   one size : SupIconPx1910. Every 32 px layout number below derives from it (card well, tooltip rows, old skill bar pips).
    //   cells    : every support sheet is 10 cells per row, so the cell size is read from the sheet itself (width / 10): 32 for the new
    //              sheets, 20 for the kept 20 px sheets and the code-made PH sheet. No blit site has its own 20 or 32.
    //   fallback : HellordTuning.supportIcons32_1910 = false (or a missing 32 px sheet) = the 20 px sheets and the 48 px card well, as before.
    //   pixel    : cards draw the icon at a WHOLE zoom (2x = 64 px) centred in a 72 px well (4 px each side, the old 48/40 ratio);
    //              the belt tooltip draws 1:1. The 20 px files stay in place.
    //   t1917    : the option A belt draws 16 px gems (HellordKitBar1917) from ui_v44_supports_16 / ui_t1910_supports_new13_16 (Art's padded set, VH ok); missing sheets fall back to a 2:1 point decimation of these 32 px sheets.
    // =====================================================================================================================
    public partial class HellordGame
    {
        /// <summary>THE support icon size (px): the 32 px sheets' cell and the 1:1 size in the HUD tooltip / old skill bar.</summary>
        public const int SupIconPx1910 = 32;
        /// <summary>The old support cell (fallback sheets).</summary>
        public const int SupIconPx20_1910 = 20;
        /// <summary>Support sheets are 10 cells per row.</summary>
        public const int SupSheetCols1910 = 10;
        /// <summary>Frame D card: the support icon is drawn at this whole zoom (the 20 px icons were 2x = 40 too).</summary>
        public const int CardIconZoom1910 = 2;
        /// <summary>Frame D card: gap between the icon and the well box edge, each side (old: (48 - 2 x 20) / 2 = 4).</summary>
        public const int CardIconInset1910 = (CardIcon - CardIconZoom1910 * SupIconPx20_1910) / 2;
        /// <summary>Card well: the well plate sits this far inside the icon box (old: (48 - 42) / 2 = 3); 1 px dark border + fill.</summary>
        public const int CardWellInset1910 = (CardIcon - CardWell) / 2;

        Texture2D _tSupV44_32, _tSupNew32; bool _sup32Tried1910;
        void LoadSup32_1910() { if (_sup32Tried1910) return; _sup32Tried1910 = true; _tSupV44_32 = UiTex("v44_supports_32"); _tSupNew32 = UiTex("t1910_supports_new13_32"); }
        /// <summary>true = the 32 px sheets are live (switch on and both sheets found).</summary>
        public bool Sup32_1910 { get { if (!HellordTuning.I.supportIcons32_1910) return false; LoadSup32_1910(); return _tSupV44_32 != null && _tSupNew32 != null; } }
        /// <summary>The sheet for the 56 step26 cells (index &lt; 1000): 32 px when live and the v44 set is loaded, else the 20 px sheet.</summary>
        Texture2D SupV44Tex1910 => Sup32_1910 && _icons44 ? _tSupV44_32 : _tSup20;
        /// <summary>The sheet for the 13 t1886 supports (index 2000 + cell).</summary>
        Texture2D SupNewTex1910 => Sup32_1910 ? _tSupNew32 : SupNewSheet1886();
        /// <summary>Cell size of support icon si on its sheet (sheet width / 10): 32 or 20.</summary>
        int SupCellPx1910(int si) { var t = SupTex1868(si); return t != null ? t.width / SupSheetCols1910 : SupIconPx20_1910; }
        /// <summary>Source cell of support icon si (x, y from the top, size).</summary>
        void SupCell1910(int si, out int sx, out int sy, out int c) { c = SupCellPx1910(si); int k = si % 1000; sx = (k % SupSheetCols1910) * c; sy = (k / SupSheetCols1910) * c; }
        /// <summary>Draw support icon si into (x, y, dw, dh). HUD gems / pips: same call for every sheet.</summary>
        void BlitSup1910(int si, float x, float y, float dw, float dh) { SupCell1910(si, out int sx, out int sy, out int c); Blit(SupTex1868(si), sx, sy, c, c, x, y, dw, dh); }
        /// <summary>Old (A / B) card well: 32 px icons at the largest whole zoom that fits the box, centred on whole pixels;
        /// the 20 px fallback keeps the old stretch exactly.</summary>
        void BlitSupCard1910(int si, float ix, float iy, int box)
        {
            SupCell1910(si, out int sx, out int sy, out int c); var t = SupTex1868(si); if (t == null) return;
            if (c != SupIconPx1910) { BlitInset(t, sx, sy, c, c, ix, iy, box, box); return; }
            int z = Mathf.Max(1, box / c), d = c * z, m = (box - d) / 2;
            GUI.DrawTextureWithTexCoords(new Rect(Mathf.Round(ix) + m, Mathf.Round(iy) + m, d, d), t, new Rect(sx / (float)t.width, 1f - (sy + c) / (float)t.height, c / (float)t.width, c / (float)t.height));
        }
        /// <summary>Frame D icon box (px): 72 with the 32 px icons (2 x 32 + 2 x 4), else the old CardIcon (48).</summary>
        int CardIconD1910 => Sup32_1910 ? CardIconZoom1910 * SupIconPx1910 + 2 * CardIconInset1910 : CardIcon;
        /// <summary>Frame D well: the old 42 px art well for the 48 box, else the same well drawn by code at the box size
        /// (1 px #181425 border, #3a4466 fill, CardWellInset1910 inside the box on every side).</summary>
        void StampWellD1910(int ix, int iy)
        {
            int box = CardIconD1910; if (box == CardIcon) { StampCardWell(0, ix, iy); return; }
            float a = GUI.color.a; var g = GUI.color; int w = box - 2 * CardWellInset1910, wx = ix + CardWellInset1910, wy = iy + CardWellInset1910;
            GUI.color = new Color(24 / 255f, 20 / 255f, 37 / 255f, a); GUI.DrawTexture(new Rect(wx, wy, w, w), Texture2D.whiteTexture);
            GUI.color = new Color(58 / 255f, 68 / 255f, 102 / 255f, a); GUI.DrawTexture(new Rect(wx + 1, wy + 1, w - 2, w - 2), Texture2D.whiteTexture);
            GUI.color = g;
        }

        // ---- belt tooltip with 1:1 icons (DrawTip716 calls this when the 32 px icons are live)
        /// <summary>Tooltip padding (px) on all four sides and between the icon and its text.</summary>
        const int TipPad1910 = 6, TipRowGap1910 = 2, TipGlyphH1910 = 8; // glyph 7 + 1 px shadow
        public int[] TipGeo1910; // last tooltip {x, y, w, h, rowsY, rowH, rows} for the playtests
        void DrawTip32_1910(SkillInst k, Rect cell, System.Collections.Generic.List<string> lines, string head)
        {
            int P = TipPad1910, S = SupIconPx1910, n = k.sup.Count, tw = TextW(head);
            // the 32 px rows leave room for the full support text: cut only when a line would leave the 640 canvas (old path cut every desc at 44)
            int maxCh = (HW - 8 - (P + S + P + P) + 1) / 6;
            for (int i = 0; i < n; i++)
            {
                var sd = HData.Supports[(int)k.sup[i]]; string l = (i + 1) + " " + sd.name.ToUpperInvariant() + " " + k.Lvl(k.sup[i]) + ": " + (sd.desc ?? "").ToUpperInvariant();
                if (l.Length > maxCh) l = l.Substring(0, maxCh - 1) + "."; lines[i] = l;
                tw = Mathf.Max(tw, S + P + TextW(l));
            }
            int w = P + tw + P, rowsY0 = P + TipGlyphH1910 + P, h = rowsY0 + n * S + (n - 1) * TipRowGap1910 + P;
            int x = Mathf.RoundToInt(Mathf.Min(cell.x, UiCW - w - 4)), y /* t1962: belt space (bottom-left anchor), canvas right edge */ = Mathf.RoundToInt(Cell716(0).y - h - 6);
            Fill716(x - 1, y - 1, w + 2, h + 2, Color.black); Fill716(x, y, w, h, C716(0x181425)); Frame716(x, y, w, h, C716(0x3a4466));
            Text(head, x + P, y + P, C716(0xfeae34));
            for (int i = 0; i < n; i++)
            {
                int ry = y + rowsY0 + i * (S + TipRowGap1910); int si = SupIx(k.sup[i]);
                GUI.color = Color.white; BlitSup1910(si, x + P, ry, S, S);
                Text(lines[i], x + P + S + P, ry + (S - TipGlyphH1910) / 2, Color.white);
            }
            TipGeo1910 = new[] { x, y, w, h, rowsY0, S, n };
            GUI.color = Color.white;
        }
    }
}
