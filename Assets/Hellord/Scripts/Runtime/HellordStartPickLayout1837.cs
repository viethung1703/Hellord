using System.Collections.Generic;
using UnityEngine;

namespace Hellord
{
    public partial class HellordGame
    {
        // =================================================================================================================
        // t1837: live-count layout for every frame D card row (start pick, level-up, chest / boss reward / kit offers, the WHICH SKILL
        // picker). VH's mix of mockups A and B:
        //   row fits the 640x360 canvas (<= 4 cards at 150 + 8 gaps) : NOT TOUCHED. The old code draws it, pixel for pixel as before.
        //   up to StartPickOneRowMax1837 cards                        : ONE row at the largest WHOLE zoom that fits (2x at 1920x1080), full header.
        //   more cards                                                : balanced rows (7 = 4+3, 6 = 3+3), each row centred, ONE compact 1x
        //                                                               header line (title - sub - footer), every card padded to the same height.
        // Everything derives from the live card count + CardW / CardGap / CardPad / CardGlyph / CardLine (no positions of its own).
        // Gaps = CardGap; side margins and the top / bottom gaps are symmetric.
        // =================================================================================================================
        const int StartPickOneRowMax1837 = 6;

        sealed class SpGeo1837
        {
            public bool legacy;                         // fits as today: the old code path draws it
            public float z; public int mw, mh, offX, offY; // t1962: zoom (whole, or a 1/2 step when no whole zoom >= 2 fits), canvas size in game px, canvas origin on screen
            public int[] rowN; public RowD[] lay;       // cards per row, layout per row (equal heights)
            public int hCards, rowsY, titleY, subY, footY, hdrY; public bool compact, fits;
        }
        /// <summary>What differs between the card rows: texts, the dim, the card icon, which cards to skip, what a pick does.</summary>
        sealed class RowCfg1837
        {
            public string title, sub, foot, help; public bool levelUp; public System.Func<float> dim;
            public System.Action pre; public System.Func<int, IconSrcD> icon; public System.Func<int, bool> skip; public System.Action<int> pick; public System.Func<bool> locked;
        }
        public readonly List<int[]> SpRects1837 = new List<int[]>();   // {x, y, w, h, row} of the last drawn row (game px), for the playtests
        public float SpZ1837; public int SpMW1837, SpMH1837, SpOffX1837, SpOffY1837, SpRowsY1837, SpHCards1837, SpHdrY1837, SpTitleY1837, SpSubY1837, SpFootY1837; public bool SpCompact1837, SpLegacy1837 = true, SpFits1837 = true;
        public Vector2 SpLastMouse1837 = new Vector2(-1, -1); public EventType SpLastMouseType1837;

        static int EvenFloor1837(int v) => v & ~1;
        static int[] SplitRows1837(int n)
        {
            int r = Mathf.Max(1, (n + StartPickOneRowMax1837 - 1) / StartPickOneRowMax1837), b = n / r, x = n % r; var a = new int[r];
            for (int i = 0; i < r; i++) a[i] = b + (i < x ? 1 : 0);
            return a;
        }
        /// <summary>footLines = lines under the cards in the one-row layout (footer, warning, chest help).</summary>
        SpGeo1837 SpPlan1837(IList<CardFaceD> faces, int footLines)
        {
            int n = faces.Count; var g = new SpGeo1837 { rowN = SplitRows1837(n) };
            int R = g.rowN.Length;
            float zf = HellordUiScale.WholeFit(HW, HH, Screen.width, Screen.height); // t1962: shared UI scale (same whole zoom as the HUD)
            if (R == 1 && zf >= 1 && CardRowWidth(n) + 2 * CardGap <= HW && LegacyFitsH1910(faces, footLines)) { g.legacy = true; return g; } // t1910: and the taller 32 px icon row still fits 360 high
            // layout per row; with several rows every card takes the tallest row's height (the extra goes above the tags, like a shorter card in a row)
            g.lay = new RowD[R]; int at = 0, maxH = 0;
            for (int i = 0; i < R; i++) { var sub = new List<CardFaceD>(); for (int k = 0; k < g.rowN[i]; k++) sub.Add(faces[at + k]); at += g.rowN[i]; g.lay[i] = LayoutRowD1831(sub); maxH = Mathf.Max(maxH, g.lay[i].cardH); }
            if (R > 1) for (int i = 0; i < R; i++) { var r = g.lay[i]; int ex = maxH - r.cardH; r.tagsY += ex; r.dotsY += ex; r.cardH += ex; g.lay[i] = r; }
            g.hCards = R * maxH + (R - 1) * CardGap; g.compact = R > 1;
            int hTitle = CardGlyph * 2, hSub = CardGlyph, perRow = g.rowN[0], below = CardGap + (Mathf.Max(1, footLines) - 1) * CardLine + CardGlyph + CardGap;
            // t1962: the block this layout needs (game px): widest row + a CardGap margin each side; cards + the header / footer
            // bands, symmetric (compact: one 1x header line + air above and below; full: title, sub, footer + 8 px margin).
            int band = g.compact ? CardGlyph + CardGap : Mathf.Max(hTitle + CardGap + hSub + CardGap + CardGap, below);
            int needW = CardRowWidth(perRow) + 2 * CardGap, needH = g.hCards + 2 * band;
            // Zoom = the shared fit rule: the largest WHOLE zoom >= 2 that fits; else the largest half step (1.5x keeps every card,
            // gap and margin a whole number of screen px: 150 -> 225, 8 -> 12); never below 1x. (t1910's 72 px icon well + the
            // t1868 totem copy made a 6-7 card row 270-300 px tall, so two rows no longer fit 540 at 2x and the old loop fell to 1x.)
            float z = Mathf.Max(1f, HellordUiScale.FitZoom(needW, needH, Screen.width, Screen.height, 2));
            int mw = EvenFloor1837(Mathf.FloorToInt(Screen.width / z + 1e-4f)), mh = EvenFloor1837(Mathf.FloorToInt(Screen.height / z + 1e-4f));
            g.z = z; g.mw = mw; g.mh = mh; g.rowsY = (mh - g.hCards) / 2; g.fits = needW <= mw && needH <= mh;
            g.offX = Mathf.RoundToInt((Screen.width - g.mw * g.z) / 2f); g.offY = Mathf.RoundToInt((Screen.height - g.mh * g.z) / 2f);
            if (g.compact) g.hdrY = (g.rowsY - CardGlyph) / 2;
            else { g.subY = g.rowsY - CardGap - hSub; g.titleY = g.subY - CardGap - hTitle; g.footY = g.rowsY + g.hCards + CardGap; }
            return g;
        }

        /// <summary>t1910: the old one-row code keeps the row only if its cards + footer lines (+1 px text shadow) end inside the 360 px canvas.
        /// Checked only with the 32 px support icons live (their 72 px card well makes every card 24 px taller); the 20 px fallback is unchanged.</summary>
        bool LegacyFitsH1910(IList<CardFaceD> faces, int footLines)
        {
            if (!Sup32_1910) return true;
            int bottom = CardRowY() + LayoutRowD1831(faces).cardH + CardPad + (Mathf.Max(1, footLines) - 1) * CardLine + CardGlyph + 1;
            return bottom <= HH;
        }

        // ---- the texts the old row code and this one share (single source)
        string OfferFootD1837(bool levelUp, int n)
        {
            if (levelUp)
            {
                string rr;
                if (freeRerolls > 0) rr = $"SPACE REROLL (FREE x{freeRerolls})";
                else if (CanReroll1058()) rr = $"SPACE REROLL ({RerollBoneCost1058()} BONES)";
                else rr = $"SPACE REROLL ({RerollBoneCost1058()} BONES) - NEED MORE";
                return $"{rr} - ESC SKIP (+10 BONES) - {CardKeyRange1831(n)} PICK";
            }
            return mode == Mode.Chest ? (_bossReward37 ? $"{CardKeyRange1831(n)} TAKE" : $"{CardKeyRange1831(n)} TAKE - ESC SKIP (+10 BONES)") : $"{CardKeyRange1831(n)} PICK";
        }
        string OfferHelpD1837() => mode == Mode.Chest ? (_bossReward37 ? "BOSS REWARD: THIS PICK CANNOT BE SKIPPED" : "PICK A SUPPORT. IF SEVERAL SKILLS CAN TAKE IT YOU CHOOSE WHICH") : null;
        void PickOfferD1837(Card c)
        {
            if (c.kind == CardKind.Support) PickSupTarget1831u(c.support, SupportTargets(c.support), false, tIx => Choose(c, tIx)); /* t1831u */
            else Choose(c);
        }
        RowCfg1837 OfferCfgD1837(string title, string sub, bool levelUp)
        {
            int n = cards.Count;
            return new RowCfg1837
            {
                title = title, sub = sub, levelUp = levelUp, foot = OfferFootD1837(levelUp, n), help = OfferHelpD1837(), dim = () => 0.69f * (levelUp ? FX26Dim : 1f),
                pre = FloorTex, icon = i => CardIconSrcD1831(cards[i]), skip = i => false, pick = i => PickOfferD1837(cards[i]), locked = () => FX26CardsLocked
            };
        }

        /// <summary>true = drawn here; false = the old row code draws it (the row fits as it is, or no cards).</summary>
        bool TryDrawRowsD1837(IList<CardFaceD> faces, RowCfg1837 cf)
        {
            int n = faces.Count; if (n <= 0) { SpLegacy1837 = true; return false; }
            int footLines = 1 + (string.IsNullOrEmpty(warning) ? 0 : 1) + (string.IsNullOrEmpty(cf.help) ? 0 : 1);
            var g = SpPlan1837(faces, footLines); SpLegacy1837 = g.legacy; SpLastMouse1837 = Event.current.mousePosition; SpLastMouseType1837 = Event.current.type; if (g.legacy) return false;
            SpZ1837 = g.z; SpMW1837 = g.mw; SpMH1837 = g.mh; SpOffX1837 = g.offX; SpOffY1837 = g.offY; SpRowsY1837 = g.rowsY; SpHCards1837 = g.hCards; SpHdrY1837 = g.hdrY; SpTitleY1837 = g.titleY; SpSubY1837 = g.subY; SpFootY1837 = g.footY; SpCompact1837 = g.compact; SpFits1837 = g.fits;
            var m0 = GUI.matrix; GUI.matrix = Matrix4x4.TRS(new Vector3(g.offX, g.offY, 0), Quaternion.identity, new Vector3(g.z, g.z, 1));
            cf.pre?.Invoke();
            DimScreen(new Color(HInk.r, HInk.g, HInk.b, cf.dim()));
            float hdrA = cf.levelUp ? FX26Reveal(-1) : 1f;
            string t = Sanitize(cf.title), s2 = Sanitize(cf.sub), f = Sanitize(cf.foot), hp = string.IsNullOrEmpty(cf.help) ? null : Sanitize(cf.help);
            if (g.compact)
            {   // one 1x line: TITLE  -  SUB  -  FOOTER  (the chest help joins it when it fits)
                var l = new List<CSeg>(); Add(l, t, HCyan); Add(l, Sanitize("  -  " + cf.sub), Color.white); Add(l, Sanitize("  -  " + cf.foot), CDim);
                if (hp != null && TextW(LineStr(l)) + TextW("  -  " + hp) + 1 + 2 * CardGap <= g.mw) Add(l, "  -  " + hp, CDim);
                _guiA = hdrA; SegsD(l, BoxCenterX(0, g.mw, TextW(LineStr(l))), g.hdrY); _guiA = 1f;
            }
            else
            {
                _guiA = hdrA; Text(t, BoxCenterX(0, g.mw, TextW(t) * 2), g.titleY, HCyan, true, 2); Text(s2, BoxCenterX(0, g.mw, TextW(s2)), g.subY, Color.white, true, 1); _guiA = 1f;
                int fy = g.footY; Text(f, BoxCenterX(0, g.mw, TextW(f)), fy, CDim, true, 1);
                if (!string.IsNullOrEmpty(warning)) { fy += CardLine; string w = Sanitize(warning); Text(w, BoxCenterX(0, g.mw, TextW(w)), fy, CRed, true, 1); }
                if (hp != null) { fy += CardLine; Text(hp, BoxCenterX(0, g.mw, TextW(hp)), fy, CDim, true, 1); }
            }
            var ev = Event.current; int picked = -1; SpRects1837.Clear();
            SpLastMouse1837 = ev.mousePosition; SpLastMouseType1837 = ev.type; // in this layout's own (zoomed) GUI space
            int y = g.rowsY, idx = 0;
            for (int ri = 0; ri < g.rowN.Length; ri++)
            {
                int k = g.rowN[ri], x0 = (g.mw - CardRowWidth(k)) / 2; var r = g.lay[ri];
                for (int j = 0; j < k; j++, idx++)
                {
                    int x = x0 + j * (CardW + CardGap); SpRects1837.Add(new[] { x, y, CardW, r.cardH, ri });
                    if (cf.skip(idx)) continue;
                    var rect = new Rect(x, y, CardW, r.cardH);
                    float ra = cf.levelUp ? FX26Reveal(idx) : 1f; if (ra <= 0.001f) continue; _guiA = ra; GUI.color = new Color(1, 1, 1, ra);
                    bool hover = rect.Contains(ev.mousePosition); if (ev.type == EventType.Repaint) { if (hover && _sndHover != idx) { _sndHover = idx; HellordAudio.Play("ui_card_select"); } else if (!hover && _sndHover == idx) _sndHover = -1; }
                    int cy = y - (hover ? CardHover : 0) + (cf.levelUp ? FX26Slide(idx) : 0);
                    DrawCardD1831(faces[idx], r, x, cy, idx, ra, cf.icon(idx));
                    if (ev.type == EventType.MouseDown && ev.button == 0 && hover && !cf.locked()) { picked = idx; ev.Use(); }
                    _guiA = 1f; GUI.color = Color.white;
                }
                y += r.cardH + CardGap;
            }
            _lastFootY1825 = g.compact ? g.rowsY + g.hCards + CardPad : g.footY; _lastCardH1825 = g.lay[0].cardH;
            if (g.compact && !string.IsNullOrEmpty(warning)) { string w = Sanitize(warning); Text(w, BoxCenterX(0, g.mw, TextW(w)), g.rowsY + g.hCards + (g.rowsY - CardGlyph) / 2, CRed, true, 1); }
            GUI.matrix = m0;
            if (picked >= 0) cf.pick(picked);
            return true;
        }
    }
}
