using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Hellord
{
    // =====================================================================================================================
    // t1917 (VH option A, t1917u): same-height kit bar without the LV text; 16 px 2x2 supports; hover re-read tooltip.
    //  Geometry (HUD px, 640x360), measured from mockup_t1913 option A: cell 67 x 48 (inner 65 x 46, odd width so every
    //   5x7 key label centres exactly), gap 2, bar 276 x 50 including the black outline. Height unchanged vs t1641.
    //   inner rows: pad 2 | label 7 + shadow 1 | gap 2 | content 32 | pad 2.
    //   inner cols: pad 2 | 26 px icon frame | gap 3 | 2x2 block 32 (16 px icons, no gap) | pad 2.
    //   The group is 61 px, centred: (67-61)/2 = 3, so the icon frame stays at cell x+3 (same as the 57 px bar).
    //  Locked kit slots use the same group (padlock in the icon frame + 4 locked sockets) so the bar stays symmetric.
    //  Hover tooltip (every filled slot): 6 px pad on all sides, 24 px skill icon at 2x (48), name + LV (right), tags,
    //   description; then each support at 32 px 1:1 with name, LV and effect. Line step 10, support row at least 32,
    //   row gap 4, 6 px above the bar. Widens to fit; wraps only when a line would leave the 640 canvas.
    //  16 px icons (VH ok, Art's padded set): runtime sheets Resources/HellordArt/ui_v44_supports_16.png (56 cells,
    //   160x96) and ui_t1910_supports_new13_16.png (13 cells, 160x32), same cell order as the 32 px sheets. Sources +
    //   ORDER: Assets/Hellord/Art/Supports_t1917_16. Drawn 1:1 at 16x16 HUD canvas px via GUI blit (sprite PPU is unused
    //   on this path). Importer: 16 PPU, point filter, no mipmaps, no compression. If a sheet is missing, a 2:1 point
    //   decimation (every 2nd texel, phase 0 from the top, no blending) of the 32 px sheet is the fallback.
    //  Fallback: HellordTuning.kitBarA1917 = false = the old 57x48 bar, 10 px gems, LV tag, and the previous tooltip.
    // =====================================================================================================================
    public partial class HellordGame
    {
        public const int KbCellW1917 = 67, KbCellH1917 = 48, KbPad1917 = 2, KbLabelGap1917 = 2, KbIconGemGap1917 = 3;
        public const int KbGem1917 = 16, KbContent1917 = 32, KbFrame1917 = 26, KbLabelY1917 = 3, KbContentY1917 = 13;
        public const int KbGrp1917 = KbFrame1917 + KbIconGemGap1917 + KbContent1917; // 61
        const int TipPad1917 = 6, TipRowGap1917 = 4, TipLine1917 = 10, TipGlyphH1917 = 8, TipSkill1917 = 48, TipSup1917 = 32, TipGapBar1917 = 6;
        static readonly Color32 TipGold1917 = new Color32(0xfe, 0xae, 0x34, 255), TipYel1917 = new Color32(0xfe, 0xe7, 0x61, 255), TipDim1917 = new Color32(0x8b, 0x9b, 0xb4, 255);

        bool KitBarA1917 => KitBar1641 && HellordTuning.I.kitBarA1917;

        SkillInst KbInst1917(int i) => i == 0 ? (_slot716[0] ?? (skills.Count > 0 ? skills[0] : null)) : ZkSlotInst1651(i - 1);

        // ---------------------------------------------------------------- 16 px support icons
        public const int SupIconPx16_1917 = 16;
        static readonly string[] Art16Dir1917 =
        {
            "/workspace/Hellord/Art/supports_t1874/icons_16",
            "/workspace/HellordRepo/Art/supports_t1874/icons_16",
            "/workspace/HellordProject/Art/supports_t1874/icons_16"
        };
        static readonly string[] SupV44Snake1917 =
        {
            "multiple_projectiles","pierce","fork","bounce","homing","faster_projectiles","bigger_area","echo","pulse","more_orbitals",
            "faster_spin","burn","chill","shock","bleed","curse","fire_ground","shatter","chain_arc","added_damage",
            "faster_casting","life_leech","knockback","elemental_swap","fire_penetration","wildfire","searing_flame","burning_ground","detonate","deep_freeze",
            "freezefork","frost_nexus","creeping_chill","coursing_current","shock_conduction","thrill_of_the_kill","overcharge","shock_siphon","bone_shrapnel","impale",
            "maim","ruthless","fortress","withering_touch","heightened_curse","abiding_hex","minion_pact","elemental_army","last_gasp","spell_echo",
            "spell_cascade","unleash","cast_on_crit","executioner","soul_harvest","explode_on_kill"
        };
        static readonly string[] SupNewSnake1917 =
        {
            "twin_idols","war_drum","second_chop","concentrated_wrath","swift_affliction","second_wind",
            "elemental_purity","brutality","nova_volley","aftershock","feeding_frenzy","corpse_pyre","festering_wounds"
        };
        Texture2D _tSupV44_16, _tSupNew16, _tSupPh16; bool _sup16Tried1917, _sup16FromArt1917, _sup16Decim1917;

        static bool IsSheet16_1917(Texture2D t) => t != null && t.width >= SupSheetCols1910 * SupIconPx16_1917 && t.width / SupSheetCols1910 == SupIconPx16_1917;

        static Texture2D LoadPng1917(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            try
            {
                var raw = File.ReadAllBytes(path); if (raw == null || raw.Length == 0) return null;
                var t = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave, name = Path.GetFileNameWithoutExtension(path) };
                if (!t.LoadImage(raw)) { Object.Destroy(t); return null; }
                t.filterMode = FilterMode.Point; t.wrapMode = TextureWrapMode.Clamp; return t;
            }
            catch { return null; }
        }

        static List<string> Art16DirsLive1917()
        {
            var seen = new HashSet<string>(); var list = new List<string>();
            void add(string d)
            {
                if (string.IsNullOrEmpty(d)) return;
                try { d = Path.GetFullPath(d); } catch { return; }
                if (seen.Add(d) && Directory.Exists(d)) list.Add(d);
            }
            foreach (var d in Art16Dir1917) add(d);
            try { if (!string.IsNullOrEmpty(Application.dataPath)) add(Path.Combine(Application.dataPath, "../Art/supports_t1874/icons_16")); } catch { }
            return list;
        }

        static readonly string[] V44SheetNames1917 = { "ui_v44_supports_16.png", "v44_supports_16.png" };
        static readonly string[] NewSheetNames1917 = { "ui_t1910_supports_new13_16.png", "ui_t1917_supports_new13_16.png", "t1910_supports_new13_16.png", "t1917_supports_new13_16.png", "ui_supports_new13_16.png", "supports_new13_16.png" };

        Texture2D PackIcons16_1917(string dir, string[] snakes)
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir) || snakes == null || snakes.Length == 0) return null;
            int n = snakes.Length, cols = SupSheetCols1910, rows = (n + cols - 1) / cols, c = SupIconPx16_1917;
            var t = new Texture2D(cols * c, rows * c, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            var clear = new Color32[t.width * t.height]; t.SetPixels32(clear);
            int got = 0;
            for (int i = 0; i < n; i++)
            {
                var ic = LoadPng1917(Path.Combine(dir, "support_" + snakes[i] + "_16.png")); if (ic == null) continue;
                if (ic.width != c || ic.height != c) { Object.Destroy(ic); continue; }
                int sx = (i % cols) * c, syTop = (i / cols) * c;
                // GetPixels32 is already Unity bottom-up; SetPixels y is from the bottom of the sheet.
                t.SetPixels32(sx, t.height - syTop - c, c, c, ic.GetPixels32());
                Object.Destroy(ic); got++;
            }
            if (got == 0) { Object.Destroy(t); return null; }
            t.Apply(false, false); return t;
        }

        /// <summary>2:1 point decimation, phase 0 from the top of the image (every 2nd texel, no blending). src pixels are Unity bottom-up.</summary>
        static Texture2D Decimate2_1917(Texture2D src)
        {
            if (src == null || src.width < 2 || src.height < 2) return null;
            int sw = src.width, sh = src.height, dw = sw / 2, dh = sh / 2; if (dw < 1 || dh < 1) return null;
            Color32[] s = null;
            try { s = src.GetPixels32(); } catch { s = null; }
            if (s == null || s.Length < sw * sh)
            {
                s = ReadPixels1917(src); if (s == null) return null;
            }
            var d = new Color32[dw * dh];
            // dst (x,y) bottom-up = visual (x, dh-1-y) = src visual (2x, 2(dh-1-y)) = src tex (2x, 2y+1) when sh is even
            for (int y = 0; y < dh; y++)
            {
                int sy = 2 * y + 1; if (sy >= sh) sy = sh - 1;
                for (int x = 0; x < dw; x++) d[y * dw + x] = s[sy * sw + 2 * x];
            }
            var t = new Texture2D(dw, dh, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave, name = src.name + "_16decim" };
            t.SetPixels32(d); t.Apply(false, false); return t;
        }

        static Color32[] ReadPixels1917(Texture2D src)
        {
            if (src == null) return null;
            RenderTexture rt = null; var prev = RenderTexture.active;
            try
            {
                rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32);
                rt.filterMode = FilterMode.Point; Graphics.Blit(src, rt); RenderTexture.active = rt;
                var tmp = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
                tmp.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0); tmp.Apply(false, false);
                var p = tmp.GetPixels32(); Object.Destroy(tmp); return p;
            }
            catch { return null; }
            finally { RenderTexture.active = prev; if (rt != null) RenderTexture.ReleaseTemporary(rt); }
        }

        Texture2D DecimateSheet1917(Texture2D src)
        {
            if (src == null) return null;
            int cell = src.width / SupSheetCols1910;
            if (cell == SupIconPx1910)
            {
                // Prefer the loose PNG so phase 0 matches the file (Resources textures are often not readable).
                var loose = LoadPng1917(PngPathOf1917(src));
                var t = Decimate2_1917(loose != null ? loose : src);
                if (loose != null) Object.Destroy(loose);
                return t;
            }
            return null;
        }

        static string PngPathOf1917(Texture2D src)
        {
            if (src == null) return null;
            string n = src.name ?? "";
            string file = n.StartsWith("ui_") ? n + ".png" : "ui_" + n + ".png";
            string[] roots =
            {
                "/workspace/Hellord/Assets/Hellord/Resources/HellordArt",
                "/workspace/HellordRepo/Assets/Hellord/Resources/HellordArt",
                "/workspace/HellordProject/Assets/Hellord/Resources/HellordArt"
            };
            foreach (var r in roots)
            {
                string p = Path.Combine(r, file); if (File.Exists(p)) return p;
                if (!n.StartsWith("ui_")) { p = Path.Combine(r, n + ".png"); if (File.Exists(p)) return p; }
            }
            try
            {
                if (!string.IsNullOrEmpty(Application.dataPath))
                {
                    string p = Path.Combine(Application.dataPath, "Hellord/Resources/HellordArt", file);
                    if (File.Exists(p)) return p;
                }
            }
            catch { }
            return null;
        }

        void LoadSup16_1917()
        {
            if (_sup16Tried1917) return; _sup16Tried1917 = true;
            LoadSup32_1910();
            _tSupV44_16 = UiTex("v44_supports_16");
            _tSupNew16 = UiTex("t1910_supports_new13_16") ?? UiTex("t1917_supports_new13_16") ?? UiTex("supports_new13_16");
            if (!IsSheet16_1917(_tSupV44_16)) _tSupV44_16 = null;
            if (!IsSheet16_1917(_tSupNew16)) _tSupNew16 = null;
            foreach (var dir in Art16DirsLive1917())
            {
                if (_tSupV44_16 == null)
                {
                    foreach (var n in V44SheetNames1917) { var t = LoadPng1917(Path.Combine(dir, n)); if (IsSheet16_1917(t)) { _tSupV44_16 = t; _sup16FromArt1917 = true; break; } if (t != null) Object.Destroy(t); }
                    if (_tSupV44_16 == null) { var t = PackIcons16_1917(dir, SupV44Snake1917); if (IsSheet16_1917(t)) { _tSupV44_16 = t; _sup16FromArt1917 = true; } else if (t != null) Object.Destroy(t); }
                }
                if (_tSupNew16 == null)
                {
                    foreach (var n in NewSheetNames1917) { var t = LoadPng1917(Path.Combine(dir, n)); if (IsSheet16_1917(t)) { _tSupNew16 = t; _sup16FromArt1917 = true; break; } if (t != null) Object.Destroy(t); }
                    if (_tSupNew16 == null) { var t = PackIcons16_1917(dir, SupNewSnake1917); if (IsSheet16_1917(t)) { _tSupNew16 = t; _sup16FromArt1917 = true; } else if (t != null) Object.Destroy(t); }
                }
            }
            if (_tSupV44_16 == null)
            {
                var src = _tSupV44_32 != null ? _tSupV44_32 : _tSup20;
                _tSupV44_16 = DecimateSheet1917(src); if (_tSupV44_16 != null) _sup16Decim1917 = true;
            }
            if (_tSupNew16 == null)
            {
                var src = _tSupNew32 != null ? _tSupNew32 : SupNewSheet1886();
                _tSupNew16 = DecimateSheet1917(src); if (_tSupNew16 != null) _sup16Decim1917 = true;
            }
        }

        Texture2D Sup16Tex1917(int si)
        {
            LoadSup16_1917();
            if (si >= SupNewBase1886) return _tSupNew16;
            if (si >= SupPhBase1868)
            {
                if (_tSupPh16 == null) { var ph = SupPhSheet1868(); _tSupPh16 = DecimateSheet1917(ph); }
                return _tSupPh16;
            }
            return _tSupV44_16;
        }

        void BlitSup16_1917(int si, float x, float y)
        {
            var t = Sup16Tex1917(si); int c = SupIconPx16_1917;
            if (t != null && t.width / SupSheetCols1910 == c)
            {
                int k = si % 1000; int sx = (k % SupSheetCols1910) * c, sy = (k / SupSheetCols1910) * c;
                Blit(t, sx, sy, c, c, x, y, c, c); return;
            }
            BlitSup1910(si, x, y, c, c); // last resort: GPU scale of the live sheet
        }

        // ---------------------------------------------------------------- gems (no LV tag)
        void KbDrawGems1917(SkillInst k, float fx, float cy)
        {
            float gx0 = fx + KbFrame1917 + KbIconGemGap1917, gy0 = cy; int gm = KbGem1917;
            for (int p = 0; p < 4; p++)
            {
                float sx = gx0 + (p % 2) * gm, sy = gy0 + (p / 2) * gm;
                bool open = k != null && p < Mathf.Min(k.level, 4), fill = k != null && p < k.sup.Count;
                if (fill) { int si = SupIx(k.sup[p]); GUI.color = Color.white; BlitSup16_1917(si, sx, sy); }
                else { Frame716(sx, sy, gm, gm, open ? C716(0x5a6988) : C716(0x262b44)); if (!open) Fill716(sx + 1, sy + 1, gm - 2, gm - 2, C716(0x262b44)); }
            }
            GUI.color = Color.white;
        }

        void KbPadlock1917(float ix, float iy)
        {
            var lc = C716(0x3a4466); Fill716(ix + 9, iy + 6, 6, 1, lc); Fill716(ix + 9, iy + 7, 1, 3, lc); Fill716(ix + 14, iy + 7, 1, 3, lc);
            Fill716(ix + 7, iy + 10, 10, 8, lc); Fill716(ix + 11, iy + 12, 2, 3, C716(0x181425));
        }

        void BlitSkill48_1917(int slot, SkillInst k, float x, float y)
        {
            const int dw = TipSkill1917; if (k == null) return; GUI.color = Color.white;
            if (slot > 0)
            {
                string key = slot == 1 ? KitMoveKey1666() : slot == 2 ? KitSpecKey1666() : KitUltKey1666();
                var tex = KitIcon1666(key); if (tex != null) { GUI.DrawTexture(new Rect(x, y, dw, dw), tex); return; }
            }
            if (IceArt.IsIce(k.def.id) || IsFb1481(k.def.id) || IsPb1567(k.def.id))
            {
                if (!IceIconBlit(k.def.id, x, y, dw) && _tSkill24 != null) BlitInset(_tSkill24, 0, 0, 24, 24, x, y, dw, dw);
                return;
            }
            if (ZhCardIcon1625(k.def.id) != null) { GUI.DrawTexture(new Rect(x, y, dw, dw), ZhCardIcon1625(k.def.id)); return; }
            if (_tSkill24 != null)
            {
                int ic = _icons44 ? (int)k.def.id : BarTile(k.def.id); GUI.color = _icons44 ? Color.white : PhTint(k.def.id);
                BlitInset(_tSkill24, ic * 28, 0, 24, 24, x, y, dw, dw); GUI.color = Color.white;
            }
        }

        static List<string> WrapTip1917(string s, int maxCh)
        {
            var lines = new List<string>(); if (string.IsNullOrEmpty(s) || maxCh < 1) { if (!string.IsNullOrEmpty(s)) lines.Add(s); return lines; }
            string cur = "";
            foreach (var w0 in Sanitize(s).Split(' '))
            {
                if (w0.Length == 0) continue;
                string w = w0;
                while (w.Length > maxCh) { if (cur.Length > 0) { lines.Add(cur); cur = ""; } lines.Add(w.Substring(0, maxCh)); w = w.Substring(maxCh); }
                if (w.Length == 0) continue;
                if (cur.Length == 0) cur = w; else if (cur.Length + 1 + w.Length <= maxCh) cur += " " + w; else { lines.Add(cur); cur = w; }
            }
            if (cur.Length > 0) lines.Add(cur); return lines;
        }

        void DrawTip1917(SkillInst k, Rect cell, int slot)
        {
            if (k == null || k.def == null) return;
            const int P = TipPad1917, SK = TipSkill1917, S = TipSup1917, LN = TipLine1917, RG = TipRowGap1917;
            int maxW = HW - 8 - 2 * P; // 4 px canvas margin each side, inside the pad
            int headMax = Mathf.Max(8, (maxW - SK - P + 1) / 6);
            int supMax = Mathf.Max(8, (maxW - S - P + 1) / 6);
            string name = Sanitize(k.def.name ?? "").ToUpperInvariant();
            string lv = "LV " + k.level;
            string tags = Sanitize(HData.TagText(k.def.tags, "  ", true)).ToUpperInvariant();
            var head = new List<(string t, Color c)>();
            head.Add((name, TipGold1917));
            if (!string.IsNullOrEmpty(tags)) foreach (var line in WrapTip1917(tags, headMax)) head.Add((line, TipDim1917));
            string desc = k.def.desc ?? "";
            if (!string.IsNullOrEmpty(desc))
            {
                // leave room on the name row for "LV n" (the wrap budget for body lines is the text column)
                foreach (var line in WrapTip1917(desc.ToUpperInvariant(), headMax)) head.Add((line, Color.white));
            }
            int n = k.sup != null ? k.sup.Count : 0;
            var rows = new List<(int si, string nm, string slv, List<string> eff)>();
            for (int i = 0; i < n; i++)
            {
                var sd = HData.Supports[(int)k.sup[i]];
                string nm = Sanitize(sd.name ?? "").ToUpperInvariant();
                string slv = "LV " + k.Lvl(k.sup[i]);
                var eff = WrapTip1917((sd.desc ?? "").ToUpperInvariant(), supMax);
                if (eff.Count == 0) eff.Add("");
                rows.Add((SupIx(k.sup[i]), nm, slv, eff));
            }
            int tw = SK + P + TextW(name) + P + TextW(lv);
            for (int i = 1; i < head.Count; i++) tw = Mathf.Max(tw, SK + P + TextW(head[i].t));
            for (int i = 0; i < rows.Count; i++)
            {
                tw = Mathf.Max(tw, S + P + TextW(rows[i].nm) + P + TextW(rows[i].slv));
                for (int j = 0; j < rows[i].eff.Count; j++) tw = Mathf.Max(tw, S + P + TextW(rows[i].eff[j]));
            }
            tw = Mathf.Min(tw, maxW);
            int hb = head.Count * LN - LN + TipGlyphH1917; if (hb < TipGlyphH1917) hb = TipGlyphH1917;
            int hdrH = Mathf.Max(SK, hb);
            int[] rowH = new int[rows.Count]; int rowsH = 0;
            for (int i = 0; i < rows.Count; i++)
            {
                // name/LV + effect lines: block = (lineCount-1)*LN + glyph 8. One effect line => 18, centred 7/7 in a 32 row.
                int tb = rows[i].eff.Count * LN + TipGlyphH1917;
                rowH[i] = Mathf.Max(S, tb); rowsH += rowH[i]; if (i > 0) rowsH += RG;
            }
            int w = P + tw + P; int h = P + hdrH + P; if (rows.Count > 0) h += 1 + P + rowsH; h += P;
            int x = Mathf.RoundToInt(cell.x), y = Mathf.RoundToInt(Cell716(0).y - h - TipGapBar1917);
            if (x + w > UiCW - 4) x = UiCW - w - 4; if (x < 4) x = 4; if (y < 4 + HH - UiCH) y = 4 + HH - UiCH; // t1962: belt space (bottom-left anchor): canvas right / top edges
            Fill716(x - 1, y - 1, w + 2, h + 2, Color.black); Fill716(x, y, w, h, C716(0x181425)); Frame716(x, y, w, h, C716(0x3a4466));
            int iconY = y + P + (hdrH - SK) / 2; BlitSkill48_1917(slot, k, x + P, iconY);
            int ty = y + P + (hdrH - hb) / 2, tx = x + P + SK + P;
            Text(name, tx, ty, TipGold1917); Text(lv, x + w - P - TextW(lv), ty, TipYel1917);
            for (int i = 1; i < head.Count; i++) Text(head[i].t, tx, ty + i * LN, head[i].c);
            int ry = y + P + hdrH + P;
            if (rows.Count > 0)
            {
                Fill716(x + P, ry, w - 2 * P, 1, C716(0x3a4466)); ry += 1 + P;
                for (int i = 0; i < rows.Count; i++)
                {
                    int rh = rowH[i], tb = rows[i].eff.Count * LN + TipGlyphH1917, t0 = ry + (rh - tb) / 2;
                    GUI.color = Color.white; BlitSup1910(rows[i].si, x + P, ry + (rh - S) / 2, S, S);
                    Text(rows[i].nm, x + P + S + P, t0, TipGold1917); Text(rows[i].slv, x + P + S + P + TextW(rows[i].nm) + P, t0, TipYel1917);
                    for (int j = 0; j < rows[i].eff.Count; j++) Text(rows[i].eff[j], x + P + S + P, t0 + (j + 1) * LN, Color.white);
                    ry += rh + RG;
                }
            }
            TipGeo1910 = new[] { x, y, w, h, rows.Count > 0 ? P + hdrH + P + 1 + P : 0, rows.Count > 0 ? rowH[0] : 0, n };
            GUI.color = Color.white;
        }

        void DrawKitBelt1917()
        {
            var g = GUI.color; Vector2 mp = Event.current.mousePosition; int hov = -1;
            int[] pick = { 0, KitMove1666, KitSpec1666, KitUlt1666 };
            float[] cd = { 0f, ZhMoveCd, ZhSpecCd, ZhUltCd };
            string[] key = { null, KitMoveKey1666(), KitSpecKey1666(), KitUltKey1666() };
            for (int i = 0; i < KbN1641; i++)
            {
                var r = Cell716(i); float x = r.x, y = r.y; if (r.Contains(mp)) hov = i;
                Fill716(x - 1, y - 1, r.width + 2, r.height + 2, Color.black); Fill716(x, y, r.width, r.height, C716(0x3a4466)); Fill716(x + 1, y + 1, r.width - 2, r.height - 2, C716(0x181425));
                if (hov == i) Frame716(x, y, r.width, r.height, C716(0xead4aa));
                var k = i == 0 ? KbInst1917(0) : null;
                bool filled = i == 0 ? k != null : pick[i] > 0;
                string lb = KbLabel1641(i); GUI.color = Color.white;
                Text(lb, x + Mathf.Floor((r.width - TextW(lb)) / 2f), y + KbLabelY1917, filled ? C716(0xc0cbdc) : C716(0x5a6988));
                float cy = y + KbContentY1917;
                float fx = x + Mathf.Floor((r.width - KbGrp1917) / 2f), ix = fx + 1, iy = cy + (KbContent1917 - 24) / 2; // 3 px
                Frame716(ix - 1, iy - 1, KbFrame1917, KbFrame1917, C716(0x3a4466, 0.9f));
                if (i == 0)
                {
                    if (k == null)
                    {
                        Fill716(ix + 11, iy + 7, 2, 10, C716(0x3a4466)); Fill716(ix + 7, iy + 11, 10, 2, C716(0x3a4466));
                        KbDrawGems1917(null, fx, cy); continue;
                    }
                    int ic = _icons44 ? (int)k.def.id : BarTile(k.def.id);
                    if (IceArt.IsIce(k.def.id) || IsFb1481(k.def.id) || IsPb1567(k.def.id)) { GUI.color = Color.white; if (!IceIconBlit(k.def.id, ix, iy, 24) && _tSkill24 != null) Blit(_tSkill24, 0, 0, 24, 24, ix, iy); }
                    else if (ZhCardIcon1625(k.def.id) != null) { GUI.color = Color.white; GUI.DrawTexture(new Rect(ix, iy, 24, 24), ZhCardIcon1625(k.def.id)); }
                    else if (_tSkill24 != null) { var pt = _icons44 ? Color.white : PhTint(k.def.id); GUI.color = pt; Blit(_tSkill24, ic * 28, 0, 24, 24, ix, iy); }
                    float full = Mathf.Max(0.05f, k.def.cooldown * k.CdMul); bool cont = k.def.id == SkillId.BoneOrbit || (HData.Summon561(k.def) && k != _basic1517);
                    float cdf = cont ? 0 : Mathf.Clamp01(k.cd / full);
                    if ((cdf > 0.02f && k.cd > 0.15f || BeltSweep1517(k)) && _tCdMask != null) { int nf = _tCdMask.Length - 1; int fr = Mathf.Clamp(Mathf.FloorToInt((1 - cdf) * nf), 0, nf); GUI.color = Color.white; GUI.DrawTexture(new Rect(ix, iy, 24, 24), _tCdMask[fr]); if (full >= 1.5f) CdNumber(Mathf.CeilToInt(k.cd), ix, iy, true); }
                    float rdy = BeltReady1517(k); if (rdy > 0f) { Frame716(ix - 1, iy - 1, 26, 26, C716(0xfee761, rdy)); Frame716(ix - 2, iy - 2, 28, 28, C716(0xfeae34, rdy * 0.6f)); }
                    KbDrawGems1917(k, fx, cy);
                    continue;
                }
                {
                    var kk = filled ? ZkSlotInst1651(i - 1) : null;
                    if (!filled)
                    {
                        KbPadlock1917(ix, iy); KbDrawGems1917(null, fx, cy);
                        _kbFull1641[i] = _kbPrev1641[i] = 0f; continue;
                    }
                    var tex = KitIcon1666(key[i]); GUI.color = Color.white;
                    if (tex != null) GUI.DrawTexture(new Rect(ix, iy, 24, 24), tex); else BlitInset(_tRoomIcons, 0, 0, 8, 8, ix + 4, iy + 4, 16, 16);
                    float c = Mathf.Max(0f, cd[i]); if (c > _kbPrev1641[i] + 0.01f) _kbFull1641[i] = c; _kbPrev1641[i] = c; float fl = Mathf.Max(0.05f, _kbFull1641[i]);
                    if (_tCdMask != null && c > 0.05f)
                    {
                        int nf = _tCdMask.Length - 1; int fr = Mathf.Clamp(Mathf.FloorToInt((1 - Mathf.Clamp01(c / fl)) * nf), 0, nf);
                        GUI.color = Color.white; GUI.DrawTexture(new Rect(ix, iy, 24, 24), _tCdMask[fr]); if (fl >= 1.5f) CdNumber(Mathf.CeilToInt(c), ix, iy, true);
                    }
                    if (i == 2 && NkSpecSummonHud1713(out float _, out float _, out int shave, out int _, out float sresp))
                    {
                        if (shave <= 0 && c <= 0.05f && sresp > 0.05f)
                        {
                            if (_tCdMask != null)
                            {
                                float rfull = Mathf.Max(0.05f, NkSpec1713 == 4 ? TZ.nkGolemResp1713 : TZ.nkMageResp1713);
                                int nf = _tCdMask.Length - 1; int fr = Mathf.Clamp(Mathf.FloorToInt((1 - Mathf.Clamp01(sresp / rfull)) * nf), 0, nf);
                                GUI.color = Color.white; GUI.DrawTexture(new Rect(ix, iy, 24, 24), _tCdMask[fr]);
                            }
                            CdNumber(Mathf.CeilToInt(sresp), ix, iy, true);
                        }
                    }
                    if (i == 1 || i == 2) KbWind1874(i - 1, ix, iy);
                    if (i == 3) KbUltProgress1646(ix, iy, c > 0.05f);
                    KbDrawGems1917(kk, fx, cy);
                }
            }
            DrawSinHud818(Cell716(0).x, Cell716(0).y - 1);
            if (hov >= 0 && HellordTuning.I.beltTooltip716 && !_ctrlOpen716)
            {
                var hk = KbInst1917(hov); if (hk != null) DrawTip1917(hk, Cell716(hov), hov);
            }
            GUI.color = g;
        }
    }
}
