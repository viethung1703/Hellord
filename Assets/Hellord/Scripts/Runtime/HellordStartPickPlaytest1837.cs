using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Hellord
{
    public partial class HellordGame
    {
        // =================================================================================================================
        // t1837: 1920x1080 Play-mode test of the start pick layout (DrawStartPickD1837) for every pact: Zhurong 5, Leizu 7,
        // Gonggong 7, Zhong Kui 4. Layout audit (margins, gaps, equal heights, symmetric top / bottom, whole screen px), per-card
        // text audit, then HOVER (Game view mouse events), CLICK and number KEYS on both rows, each checked against what the run
        // actually got. Writes /workspace/tmp/startpick_impl/*.png, startpick_impl_metrics.txt and startpick_geo.txt.
        //   -executeMethod Hellord.EditorTools.HellordMenu.RunCardsDPlaytest1831 -startPickPlaytest
        // =================================================================================================================
        System.Collections.IEnumerator StartPickPlaytestCo1837()
        {
            const string dir = "/workspace/tmp/startpick_impl";
            string ex = null; Application.logMessageReceived += (c, s, typ) => { if (typ != LogType.Exception || ex != null) return; if ((s != null && s.IndexOf("UnityEditor.Search") >= 0) || (c != null && c.IndexOf("UnityEditor.Search") >= 0)) return; ex = c + " | " + s; };
            yield return null;
#if UNITY_EDITOR
            try { var t = System.Type.GetType("Hellord.EditorTools.HellordMenu, Hellord.Editor"); t?.GetMethod("ForceGameView1920x1080_1808", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)?.Invoke(null, null); }
            catch (System.Exception e) { Debug.LogWarning("[t1837] ForceGameView invoke failed: " + e.Message); }
            for (int _gv = 0; _gv < 8; _gv++) yield return null;
#endif
            System.IO.Directory.CreateDirectory(dir);
            var met = new StringBuilder(); var geo = new StringBuilder(); int fails = 0, checks = 0;
            void F(string m) { fails++; met.AppendLine("  FAIL " + m); Debug.Log("[t1837] FAIL " + m); }
            void Ok(bool c, string m) { checks++; if (!c) F(m); }
            void Note(string m) { met.AppendLine(m); Debug.Log("[t1837] " + m); }
            Ok(Screen.width == 1920 && Screen.height == 1080, "screen is " + Screen.width + "x" + Screen.height + ", not 1920x1080");
            var T = HellordTuning.I; T.testMenuEnabled = false; T.cardsD1831 = true;
            T.kit1618 = true; T.nkKit1713 = true; T.kitAnyPact1618 = false; T.kitSlotOverride1639 = false; T.kitBar1641 = true; T.skillBelt720 = true;
            PreloadStop1675();
            if (_unlock51 != null) for (int p = 0; p < _unlock51.Length; p++) _unlock51[p] = int.MaxValue;
            yield return null; GlyphInk1831();

            var pacts = new[] { new { tag = "zhurong", p = 0, want = 5 }, new { tag = "leizu", p = 2, want = 7 }, new { tag = "gonggong", p = 4, want = 7 }, new { tag = "zhongkui", p = 1, want = 4 } };
            bool mouseReported = false;
            foreach (var pc in pacts)
            {
                string tag = pc.tag;
                List<AuditRecD> recs = null;
                System.Collections.IEnumerator Show()
                {
                    _souls51 = 1700; _sigils51 = 15; _pactPath51 = pc.p; _pactSel51 = 1; _pactSealed51 = true; PactSave51();
                    ResetRun(); _pactPath51 = pc.p; _pactSel51 = 1; _pactSealed51 = true; PactApply51(); PreloadStop1675();
                    _dfRunPick1559 = pc.p; DescendRunPact1555 = pc.p; _altarRun1561 = true;
                    pendingLevels = 0; level = 1; _tmOpen = false; _tp = null; _luH = -2; freeRerolls = 0; skills.Clear(); ZhRunReset1639(); SetHeroLayers();
                    BuildStartCards(); mode = Mode.StartPick; _luH = -2; warning = null; _sndHover = -1;
                    for (int i = 0; i < 12; i++) yield return null;
                    _auditD1831 = new List<AuditRecD>(); for (int i = 0; i < 3 && _auditD1831.Count == 0; i++) yield return new WaitForEndOfFrame();
                    recs = _auditD1831; _auditD1831 = null;
                }
                yield return Show();
                int n = cards.Count; Note("== " + tag + " pact " + pc.p + ": " + n + " cards: " + string.Join(", ", cards.ConvertAll(c => c.skill != null ? c.skill.name : "?")));
                Ok(n == pc.want, tag + " offers " + n + " cards, expected " + pc.want);
                Ok(mode == Mode.StartPick, tag + " not in start pick");
                var ids = cards.ConvertAll(c => c.skill != null ? c.skill.id : SkillId.Fireball);
                bool legacy = SpLegacy1837; float z = legacy ? HellordUiScale.Zoom : SpZ1837; // t1962: shared UI scale; float (half steps)
                // ---------- geometry (game px) from what was actually drawn
                var rects = new List<int[]>(); // {x,y,w,h,row}
                if (legacy) { for (int i = 0; i < n; i++) rects.Add(new[] { CardRowX0(n) + i * (CardW + CardGap), CardRowY(), CardW, recs[i].cardH + 0, 0 }); }
                else rects.AddRange(SpRects1837);
                int mw = legacy ? HW : SpMW1837, mh = legacy ? HH : SpMH1837, offX = legacy ? Mathf.RoundToInt((Screen.width - HW * z) / 2) : SpOffX1837, offY = legacy ? Mathf.RoundToInt((Screen.height - HH * z) / 2) : SpOffY1837;
                Note("  path " + (legacy ? "LEGACY (fits as before)" : SpCompact1837 ? "B two rows, compact header" : "A one row, whole zoom") + "  zoom " + z + "x  canvas " + mw + "x" + mh + "  origin " + offX + "," + offY + "  fitsFlag " + (legacy || SpFits1837));
                Ok(legacy || SpFits1837, tag + " layout reports it does not fit");
                Ok(recs != null && recs.Count == n, tag + " drew " + (recs?.Count ?? 0) + " of " + n + " cards");
                var rowsIdx = new SortedDictionary<int, List<int>>(); for (int i = 0; i < rects.Count; i++) { int r = rects[i][4]; if (!rowsIdx.ContainsKey(r)) rowsIdx[r] = new List<int>(); rowsIdx[r].Add(i); }
                int hRef = rects[0][3], top = int.MaxValue, bot = 0; string rowDesc = "";
                foreach (var kv in rowsIdx)
                {
                    var l = kv.Value; int first = l[0], last = l[l.Count - 1]; int left = rects[first][0], right = mw - (rects[last][0] + CardW);
                    Ok(left == right, tag + " row " + kv.Key + " margins L" + left + " R" + right);
                    for (int k = 1; k < l.Count; k++) { int gp = rects[l[k]][0] - (rects[l[k - 1]][0] + CardW); Ok(gp == CardGap, tag + " row " + kv.Key + " gap " + k + " = " + gp); }
                    foreach (int i in l) { Ok(rects[i][3] == hRef, tag + " card " + (i + 1) + " height " + rects[i][3] + " vs " + hRef); Ok(rects[i][2] == CardW, tag + " card width"); Ok(rects[i][1] == rects[first][1], tag + " card " + (i + 1) + " y differs inside its row"); top = Mathf.Min(top, rects[i][1]); bot = Mathf.Max(bot, rects[i][1] + rects[i][3]); }
                    rowDesc += " row" + kv.Key + "[n" + l.Count + " L" + left + " R" + right + " y" + rects[first][1] + " h" + rects[first][3] + "]";
                    // whole screen px: the zoomed rect must sit inside the real screen
                    Ok(offX + rects[first][0] * z >= 0 && offX + (rects[last][0] + CardW) * z <= Screen.width, tag + " row " + kv.Key + " leaves the screen horizontally");
                }
                int prevB = -1; foreach (var kv in rowsIdx) { int y0 = rects[kv.Value[0]][1]; if (prevB >= 0) Ok(y0 - prevB == CardGap, tag + " row gap " + (y0 - prevB)); prevB = y0 + hRef; }
                int topGap = top, botGap = mh - bot; Note("  cards:" + rowDesc + "  top gap " + topGap + "  bottom gap " + botGap + "  gap " + CardGap);
                if (!legacy) Ok(topGap == botGap, tag + " top gap " + topGap + " vs bottom gap " + botGap);
                Ok(offY + top * z >= 0 && offY + bot * z <= Screen.height, tag + " cards leave the screen vertically");
                if (!legacy) { Ok(mw % 2 == 0 && mh % 2 == 0, tag + " odd canvas"); Ok(Mathf.Abs(Screen.width - mw * z - 2 * offX) <= 1 && Mathf.Abs(Screen.height - mh * z - 2 * offY) <= 1, tag + " canvas not centred on the screen"); /* t1962: +-1 px for odd windows */ }
                if (!legacy && !SpCompact1837) { Ok(SpTitleY1837 >= CardGap, tag + " title too high"); Ok(SpFootY1837 + CardGlyph <= mh - CardGap, tag + " footer too low"); Note("  header: title y " + SpTitleY1837 + " sub y " + SpSubY1837 + " cards y " + SpRowsY1837 + " footer y " + SpFootY1837); }
                if (!legacy && SpCompact1837) Note("  header line y " + SpHdrY1837 + " (" + SpHdrY1837 + " above, " + (SpRowsY1837 - SpHdrY1837 - CardGlyph) + " below)");
                geo.AppendLine(tag + " z " + z + " mw " + mw + " mh " + mh + " offX " + offX + " offY " + offY + " legacy " + legacy + " rects " + string.Join(";", rects.ConvertAll(r => r[0] + "," + r[1] + "," + r[2] + "," + r[3] + "," + r[4])));
                // ---------- per-card text / icon audit (same checks as the row audit, per card)
                for (int i = 0; i < recs.Count; i++)
                {
                    var r = recs[i]; string who = tag + "#" + (i + 1) + " " + r.name;
                    foreach (var c in r.centred)
                    {
                        int L = c[0] - r.x, R = r.x + CardW - 1 - c[1];
                        Ok(L >= CardTextPad && R >= CardTextPad, who + " " + SecD[c[3]] + " ink " + L + "/" + R + " from the edge");
                        Ok(R - L == 0 || R - L == 1, who + " " + SecD[c[3]] + " not ink-centred L" + L + " R" + R);
                    }
                    for (int q = 0; q < r.rows.Count; q++) { var w = r.rows[q]; int L = w[0] - r.x, R = r.x + CardW - 1 - w[3]; Ok(L == CardTextPad && R == CardTextPad, who + " row " + q + " insets " + L + "/" + R); }
                    if (r.icon != null) { int il = r.icon[0] - r.x, ir = r.x + CardW - (r.icon[0] + CardIconD1910) /* t1910 */; Ok(il == ir, who + " icon not centred L" + il + " R" + ir); }
                    if (r.tagsBottom >= 0) Ok(r.tagsBottom + CardPad == r.cardH - CardPad - CardDot, who + " tags bottom");
                }
                yield return Shot1822(dir + "/startpick_" + tag + "_layout.png");
                // ---------- mouse calibration (Game view window coords -> this layout's GUI coords)
                float ax = 0, ay = 0, sx = 1, sy = 1; bool mouseOk = false;
#if UNITY_EDITOR
                                string Send(int k, float x, float y)
                {   // real pointer events on the X display the Editor runs on (the Game view fills it); falls back to nothing
                    string a = k == 0 ? "mousemove " + Mathf.RoundToInt(x) + " " + Mathf.RoundToInt(y) : k == 1 ? "mousedown 1" : "mouseup 1";
                    try { var ps = new System.Diagnostics.ProcessStartInfo("xdotool", a) { UseShellExecute = false, CreateNoWindow = true }; using (var pr = System.Diagnostics.Process.Start(ps)) pr.WaitForExit(2000); return "xdotool " + a; }
                    catch (System.Exception e) { return "xdotool failed: " + e.Message; }
                }
                string r1 = Send(0, 700, 400); for (int i = 0; i < 4; i++) yield return null; var g1 = SpLastMouse1837;
                string r2 = Send(0, 1100, 640); for (int i = 0; i < 4; i++) yield return null; var g2 = SpLastMouse1837;
                if (!mouseReported) { Note("  mouse seam: " + r1 + " -> gui " + g1 + " ; " + r2 + " -> gui " + g2); mouseReported = true; }
                sx = (g2.x - g1.x) / 400f; sy = (g2.y - g1.y) / 240f;   // GUI px per X px (the Editor's Game view window is smaller than the 1920x1080 target, so this is not 1/z)
                mouseOk = sx > 0.1f && Mathf.Abs(sx - sy) < 0.02f && (g1 - g2).sqrMagnitude > 1f;
                ax = 700 - g1.x / sx; ay = 400 - g1.y / sy;
                Ok(mouseOk, tag + " mouse calibration failed: gui per X px " + sx + "," + sy);
                Note("  mouse calibration " + (mouseOk ? "ok" : "FAILED") + ": " + sx.ToString("0.000") + " gui px per pointer px (zoom " + z + "), origin (" + ax.ToString("0.0") + "," + ay.ToString("0.0") + ")");
#endif
                Vector2 WinG(float gx, float gy) => new Vector2(ax + gx / sx, ay + gy / sy);
                Vector2 Win(int i) => WinG(rects[i][0] + CardW / 2, rects[i][1] + rects[i][3] / 2);
                int row2 = rowsIdx.Count > 1 ? rowsIdx[1][0] : Mathf.Min(n - 1, 2);
                var hoverIdx = new List<int> { 0, n - 1 }; if (!hoverIdx.Contains(row2)) hoverIdx.Add(row2);
                var clickIdx = new List<int> { 0, n - 1 }; if (!clickIdx.Contains(row2)) clickIdx.Add(row2);
                var keyIdx = new List<int> { n - 1, row2 }; if (n > 1 && !keyIdx.Contains(0)) keyIdx.Add(0);
#if UNITY_EDITOR
                if (mouseOk)
                {
                    foreach (int i in hoverIdx)
                    {
                        var w = Win(i); Send(0, w.x, w.y); for (int f = 0; f < 3; f++) yield return null;
                        _auditD1831 = new List<AuditRecD>(); for (int f = 0; f < 3 && _auditD1831.Count == 0; f++) yield return new WaitForEndOfFrame(); var hr = _auditD1831; _auditD1831 = null;
                        Ok(_sndHover == i, tag + " hover card " + (i + 1) + ": hover index is " + _sndHover);
                        if (hr != null && hr.Count == n) { Ok(hr[i].y == rects[i][1] - CardHover, tag + " hover card " + (i + 1) + " lift y " + hr[i].y + " vs " + (rects[i][1] - CardHover)); for (int k = 0; k < n; k++) if (k != i) Ok(hr[k].y == rects[k][1], tag + " card " + (k + 1) + " lifted while card " + (i + 1) + " is hovered"); }
                        if (i == n - 1 || i == row2) yield return Shot1822(dir + "/startpick_" + tag + "_hover_card" + (i + 1) + ".png");
                        Note("  hover card " + (i + 1) + " (" + (rects[i][4] == 0 ? "row 1" : "row 2") + ") ok=" + (_sndHover == i));
                    }
                    { var ew = WinG(6, 6); Send(0, ew.x, ew.y); } for (int f = 0; f < 3; f++) yield return null; Ok(_sndHover == -1, tag + " hover not cleared (" + _sndHover + ")");
                    foreach (int i in clickIdx)
                    {
                        yield return Show(); var want = ids[i]; var w = Win(i);
                        Send(0, w.x, w.y); for (int f = 0; f < 3; f++) yield return null; Send(1, w.x, w.y); for (int f = 0; f < 2; f++) yield return null; Send(2, w.x, w.y); for (int f = 0; f < 4; f++) yield return null;
                        bool got = skills.Exists(s => s.def.id == want); Ok(mode == Mode.Play && got && skills.Count == 1, tag + " CLICK card " + (i + 1) + ": mode " + mode + " skills [" + string.Join(",", skills.ConvertAll(s => s.def.name)) + "] wanted " + want);
                        Note("  click card " + (i + 1) + " (" + (rects[i][4] == 0 ? "row 1" : "row 2") + "): " + (got ? "got " + want : "FAILED") + " mode " + mode);
                    }
                    // a click on empty space must not pick
                    yield return Show(); { var ew = WinG(6, 6); float ex0 = ew.x, ey0 = ew.y; Send(0, ex0, ey0); yield return null; Send(1, ex0, ey0); yield return null; Send(2, ex0, ey0); for (int f = 0; f < 3; f++) yield return null; }
                    Ok(mode == Mode.StartPick && skills.Count == 0, tag + " a click on empty space changed state (mode " + mode + ")");
                }
#endif
                foreach (int i in keyIdx)
                {
                    yield return Show(); var want = ids[i];
                    bool done = false;
#if ENABLE_INPUT_SYSTEM && HELLORD_INPUT_SYSTEM
                    var kb = UnityEngine.InputSystem.Keyboard.current; if (kb == null) kb = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>();
                    var key = (UnityEngine.InputSystem.Key)((int)UnityEngine.InputSystem.Key.Digit1 + i);
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState(key)); yield return null; yield return null;
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState()); for (int f = 0; f < 4; f++) yield return null; done = true;
#endif
                    bool got = skills.Exists(s => s.def.id == want);
                    Ok(done, tag + " keyboard injection unavailable in this build");
                    Ok(mode == Mode.Play && got && skills.Count == 1, tag + " KEY " + (i + 1) + ": mode " + mode + " skills [" + string.Join(",", skills.ConvertAll(s => s.def.name)) + "] wanted " + want);
                    Note("  key " + (i + 1) + " (" + (rects[i][4] == 0 ? "row 1" : "row 2") + "): " + (got ? "got " + want : "FAILED") + " mode " + mode);
                }
                // a key past the last card must do nothing
                if (n < 7)
                {
                    yield return Show();
#if ENABLE_INPUT_SYSTEM && HELLORD_INPUT_SYSTEM
                    { var kb = UnityEngine.InputSystem.Keyboard.current; var key = (UnityEngine.InputSystem.Key)((int)UnityEngine.InputSystem.Key.Digit1 + n);
                      UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState(key)); yield return null; yield return null; UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState()); for (int f = 0; f < 3; f++) yield return null; }
#endif
                    Ok(mode == Mode.StartPick && skills.Count == 0, tag + " key " + (n + 1) + " (no such card) changed state");
                }
            }
            met.Insert(0, "start pick playtest t1837: " + checks + " checks, " + fails + " FAIL" + (ex != null ? "  EXCEPTION " + ex : "  no exceptions") + "\n");
            System.IO.File.WriteAllText(dir + "/startpick_impl_metrics.txt", met.ToString()); System.IO.File.WriteAllText(dir + "/startpick_geo.txt", geo.ToString());
            Debug.Log("[t1837] done: " + checks + " checks, " + fails + " fail");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false; UnityEditor.EditorApplication.Exit(fails == 0 ? 0 : 1);
#endif
        }
    }
}
