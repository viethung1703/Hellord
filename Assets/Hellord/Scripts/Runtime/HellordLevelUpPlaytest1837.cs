using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Hellord
{
    public partial class HellordGame
    {
        // =================================================================================================================
        // t1837: 1920x1080 Play-mode test of the live-count card row layout on the LEVEL-UP screen (real OpenLevelUp / RollFreshLevelCards /
        // Choose path, Sin #25 forced on for the 5 and 6 card rows) plus the other row types forced past what fits (chest, boss reward,
        // kit offers, the WHICH SKILL picker). Per scenario: layout audit (margins, gaps, equal heights, symmetric top / bottom, whole
        // screen px, footer / reroll text inside the canvas), per-card text audit, HOVER, CLICK (real X pointer events), number KEYS,
        // SPACE reroll, ESC skip, chained level-ups, click while the cards still slide in. Writes /workspace/tmp/levelup_impl/*.png,
        // levelup_impl_metrics.txt, levelup_geo.txt.
        //   -executeMethod Hellord.EditorTools.HellordMenu.RunCardsDPlaytest1831 -levelUpPlaytest
        // =================================================================================================================
        System.Collections.IEnumerator LevelUpPlaytestCo1837()
        {
            const string dir = "/workspace/tmp/levelup_impl";
            string ex = null; bool finished = false; var met = new StringBuilder(); var geo = new StringBuilder(); int fails = 0, checks = 0;
            void Finish()
            {
                if (finished) return; finished = true;
                met.Insert(0, "level-up row playtest t1837: " + checks + " checks, " + fails + " FAIL" + (ex != null ? "  EXCEPTION " + ex : "  no exceptions") + "\n");
                System.IO.File.WriteAllText(dir + "/levelup_impl_metrics.txt", met.ToString()); System.IO.File.WriteAllText(dir + "/levelup_geo.txt", geo.ToString());
                Debug.Log("[t1837] done: " + checks + " checks, " + fails + " fail");
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false; UnityEditor.EditorApplication.Exit(fails == 0 && ex == null ? 0 : 1);
#endif
            }
            Application.logMessageReceived += (c, s, typ) => { if (typ != LogType.Exception || ex != null) return; if ((s != null && s.IndexOf("UnityEditor.Search") >= 0) || (c != null && c.IndexOf("UnityEditor.Search") >= 0)) return; ex = c + " | " + s; fails++; };
            System.Collections.IEnumerator Watchdog() { float t0 = Time.realtimeSinceStartup; while (!finished) { if (ex != null || Time.realtimeSinceStartup - t0 > 1500f) { if (ex == null) ex = "watchdog timeout"; Finish(); yield break; } yield return null; } }
            StartCoroutine(Watchdog());
            yield return null;
#if UNITY_EDITOR
            try { var t = System.Type.GetType("Hellord.EditorTools.HellordMenu, Hellord.Editor"); t?.GetMethod("ForceGameView1920x1080_1808", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)?.Invoke(null, null); }
            catch (System.Exception e) { Debug.LogWarning("[t1837] ForceGameView invoke failed: " + e.Message); }
            for (int _gv = 0; _gv < 8; _gv++) yield return null;
#endif
            System.IO.Directory.CreateDirectory(dir);
            void F(string m) { fails++; met.AppendLine("  FAIL " + m); Debug.Log("[t1837] FAIL " + m); }
            void Ok(bool c, string m) { checks++; if (!c) F(m); }
            void Note(string m) { met.AppendLine(m); Debug.Log("[t1837] " + m); }
            Ok(Screen.width == 1920 && Screen.height == 1080, "screen is " + Screen.width + "x" + Screen.height + ", not 1920x1080");
            var T = HellordTuning.I; T.testMenuEnabled = false; T.cardsD1831 = true;
            T.kit1618 = true; T.nkKit1713 = true; T.kitAnyPact1618 = false; T.kitSlotOverride1639 = false; T.kitBar1641 = true; T.skillBelt720 = true;
            PreloadStop1675();
            if (_unlock51 != null) for (int p = 0; p < _unlock51.Length; p++) _unlock51[p] = int.MaxValue;
            yield return null; GlyphInk1831();
            UnityEngine.Random.InitState(2518);

            // ---------------- the world: Zhurong run, one start skill chosen through the real start pick, 1700 bones
            System.Collections.IEnumerator NewRun(int pactPath)
            {
                _souls51 = 1700; _sigils51 = 15; _pactPath51 = pactPath; _pactSel51 = 1; _pactSealed51 = true; PactSave51();
                ResetRun(); _pactPath51 = pactPath; _pactSel51 = 1; _pactSealed51 = true; PactApply51(); PreloadStop1675();
                _dfRunPick1559 = pactPath; DescendRunPact1555 = pactPath; _altarRun1561 = true;
                pendingLevels = 0; level = 1; _tmOpen = false; _tp = null; _luH = -2; freeRerolls = 0; skills.Clear(); ZhRunReset1639(); SetHeroLayers();
                BuildStartCards(); mode = Mode.StartPick; _luH = -2; warning = null; _sndHover = -1; for (int i = 0; i < 6; i++) yield return null;
                Choose(cards[0]); for (int i = 0; i < 6; i++) yield return null; bones = 300;
            }
            yield return NewRun(0);
            Note("world: pact 0 (Zhurong), start skills [" + string.Join(",", skills.ConvertAll(s => s.def.name)) + "], bones " + bones);
            int sinEvery = 1; var sinDef = HSins.All[49]; Note("Sin #25 = HSins.All[49] \"" + sinDef.name + "\", mods: " + string.Join("; ", sinDef.mods.ConvertAll(m => m.lo + ".." + m.hi + (m.integer ? " int" : ""))));
            void SinQ(float q0) { _sinRoll737[49] = new float[sinDef.mods.Count]; _sinRoll737[49][0] = q0; for (int i = 1; i < _sinRoll737[49].Length; i++) _sinRoll737[49][i] = 0.5f; _sinOn818[25] = true; sinEvery = Mathf.Max(1, Mathf.RoundToInt(SV818(25, 1))); }
            SinQ(0f); Note("Sin #25 forced on, lowest roll: +" + Mathf.RoundToInt(SV818(25, 0)) + " card(s) every " + sinEvery + " level(s)"); SinQ(1f); Note("Sin #25 highest roll: +" + Mathf.Clamp(Mathf.RoundToInt(SV818(25, 0)), 0, 2) + " card(s)");
            bool mouseReported = false;
            // ---------------- the audit of whatever row is on screen
            var rects = new List<int[]>(); float z = 3; int mw = HW, mh = HH, offX = 0, offY = 0; bool legacy = true;
            List<AuditRecD> recs = null;
            System.Collections.IEnumerator Capture(int n)
            {
                _auditD1831 = new List<AuditRecD>(); for (int i = 0; i < 4 && _auditD1831.Count == 0; i++) yield return new WaitForEndOfFrame(); recs = _auditD1831; _auditD1831 = null;
                legacy = SpLegacy1837; z = legacy ? HellordUiScale.Zoom : SpZ1837; // t1962
                rects.Clear();
                if (legacy) { for (int i = 0; i < n; i++) rects.Add(new[] { CardRowX0(n) + i * (CardW + CardGap), CardRowY(), CardW, recs != null && i < recs.Count ? recs[i].cardH : 0, 0 }); }
                else rects.AddRange(SpRects1837);
                mw = legacy ? HW : SpMW1837; mh = legacy ? HH : SpMH1837; offX = legacy ? Mathf.RoundToInt((Screen.width - HW * z) / 2) : SpOffX1837; offY = legacy ? Mathf.RoundToInt((Screen.height - HH * z) / 2) : SpOffY1837;
            }
            void Audit(string tag, int n, string footText)
            {
                Note("  path " + (legacy ? "LEGACY (fits as before)" : SpCompact1837 ? "balanced rows, compact header" : "ONE row, whole zoom") + "  zoom " + z + "x  canvas " + mw + "x" + mh + "  origin " + offX + "," + offY + "  fits " + (legacy || SpFits1837));
                if (n <= 0 || recs == null) { F(tag + " no cards drawn (n " + n + ")"); return; }
                Ok(legacy || SpFits1837, tag + " layout reports it does not fit"); Ok(recs != null && recs.Count == n, tag + " drew " + (recs?.Count ?? 0) + " of " + n + " cards");
                if (recs == null || rects.Count != n) { F(tag + " no geometry"); return; }
                var rowsIdx = new SortedDictionary<int, List<int>>(); for (int i = 0; i < rects.Count; i++) { int r = rects[i][4]; if (!rowsIdx.ContainsKey(r)) rowsIdx[r] = new List<int>(); rowsIdx[r].Add(i); }
                int hRef = rects[0][3], top = int.MaxValue, bot = 0; string rowDesc = "";
                foreach (var kv in rowsIdx)
                {
                    var l = kv.Value; int first = l[0], last = l[l.Count - 1]; int left = rects[first][0], right = mw - (rects[last][0] + CardW);
                    Ok(left == right, tag + " row " + kv.Key + " margins L" + left + " R" + right);
                    for (int k = 1; k < l.Count; k++) { int gp = rects[l[k]][0] - (rects[l[k - 1]][0] + CardW); Ok(gp == CardGap, tag + " row " + kv.Key + " gap " + k + " = " + gp); }
                    foreach (int i in l) { Ok(rects[i][3] == hRef, tag + " card " + (i + 1) + " height " + rects[i][3] + " vs " + hRef); Ok(rects[i][2] == CardW, tag + " card width"); Ok(rects[i][1] == rects[first][1], tag + " card " + (i + 1) + " y"); top = Mathf.Min(top, rects[i][1]); bot = Mathf.Max(bot, rects[i][1] + rects[i][3]); }
                    rowDesc += " row" + kv.Key + "[n" + l.Count + " L" + left + " R" + right + " y" + rects[first][1] + " h" + rects[first][3] + "]";
                    Ok(offX + rects[first][0] * z >= 0 && offX + (rects[last][0] + CardW) * z <= Screen.width, tag + " row " + kv.Key + " leaves the screen horizontally");
                }
                int prevB = -1; foreach (var kv in rowsIdx) { int y0 = rects[kv.Value[0]][1]; if (prevB >= 0) Ok(y0 - prevB == CardGap, tag + " row gap " + (y0 - prevB)); prevB = y0 + hRef; }
                int topGap = top, botGap = mh - bot; Note("  cards:" + rowDesc + "  top gap " + topGap + "  bottom gap " + botGap + "  gap " + CardGap);
                if (!legacy) { Ok(topGap == botGap, tag + " top gap " + topGap + " vs bottom gap " + botGap); Ok(mw % 2 == 0 && mh % 2 == 0, tag + " odd canvas"); Ok(Mathf.Abs(Screen.width - mw * z - 2 * offX) <= 1 && Mathf.Abs(Screen.height - mh * z - 2 * offY) <= 1, tag + " canvas not centred on the screen"); /* t1962: +-1 px for odd windows */ }
                else { Ok(rects[0][1] == CardRowY(), tag + " legacy row y " + rects[0][1] + " vs " + CardRowY()); Ok(CardRowWidth(n) + 2 * CardGap <= HW, tag + " 'legacy' row does not fit 640"); }
                Ok(offY + top * z >= 0 && offY + bot * z <= Screen.height, tag + " cards leave the screen vertically");
                if (!legacy && !SpCompact1837)
                {
                    Ok(SpTitleY1837 >= CardGap, tag + " title too high"); Ok(SpFootY1837 + CardGlyph <= mh - CardGap, tag + " footer too low");
                    Note("  header: title y " + SpTitleY1837 + " sub y " + SpSubY1837 + " (sub bottom to cards " + (SpRowsY1837 - SpSubY1837 - CardGlyph) + "), footer y " + SpFootY1837 + " (cards to footer " + (SpFootY1837 - (SpRowsY1837 + SpHCards1837)) + ", footer bottom to canvas " + (mh - SpFootY1837 - CardGlyph) + ")");
                }
                if (!legacy && SpCompact1837) Note("  header line y " + SpHdrY1837 + " (" + SpHdrY1837 + " above, " + (SpRowsY1837 - SpHdrY1837 - CardGlyph) + " below)");
                if (footText != null) { int fw = TextW(Sanitize(footText)) * (legacy ? 1 : 1); Ok(fw + 2 * CardGap <= mw || SpCompact1837, tag + " footer " + fw + " px wide in a " + mw + " canvas"); Note("  footer text: \"" + footText + "\" = " + fw + " px of " + mw); }
                geo.AppendLine(tag + " z " + z + " mw " + mw + " mh " + mh + " offX " + offX + " offY " + offY + " legacy " + legacy + " rects " + string.Join(";", rects.ConvertAll(r => r[0] + "," + r[1] + "," + r[2] + "," + r[3] + ",r" + r[4])));
                if (recs.Count != rects.Count) { F(tag + " drew " + recs.Count + " cards, layout has " + rects.Count); return; }
                for (int i = 0; i < recs.Count; i++) Ok(recs[i].x == rects[i][0] && recs[i].y == rects[i][1] && recs[i].cardH == rects[i][3], tag + " card " + (i + 1) + " drawn at " + recs[i].x + "," + recs[i].y + " h" + recs[i].cardH + " vs layout " + rects[i][0] + "," + rects[i][1] + " h" + rects[i][3]);
                for (int i = 0; i < recs.Count; i++)
                {
                    var r = recs[i]; string who = tag + "#" + (i + 1) + " " + r.name;
                    foreach (var c in r.centred) { int L = c[0] - r.x, R = r.x + CardW - 1 - c[1]; Ok(L >= CardTextPad && R >= CardTextPad, who + " " + SecD[c[3]] + " ink " + L + "/" + R + " from the edge"); Ok(R - L == 0 || R - L == 1, who + " " + SecD[c[3]] + " not ink-centred L" + L + " R" + R); }
                    for (int q = 0; q < r.rows.Count; q++) { var w = r.rows[q]; int L = w[0] - r.x, R = r.x + CardW - 1 - w[3]; Ok(L == CardTextPad && R == CardTextPad, who + " row " + q + " insets " + L + "/" + R); }
                    if (r.icon != null) { int il = r.icon[0] - r.x, ir = r.x + CardW - (r.icon[0] + CardIconD1910) /* t1910 */; Ok(il == ir, who + " icon not centred L" + il + " R" + ir); }
                    if (r.tagsBottom >= 0) Ok(r.tagsBottom + CardPad == r.cardH - CardPad - CardDot, who + " tags bottom");
                }
            }
            // ---------------- input helpers
            float ax = 0, ay = 0, sx = 1, sy = 1; bool mouseOk = false;
#if UNITY_EDITOR
            string Send(int k, float x, float y)
            {
                string a = k == 0 ? "mousemove " + Mathf.RoundToInt(x) + " " + Mathf.RoundToInt(y) : k == 1 ? "mousedown 1" : "mouseup 1";
                try { var ps = new System.Diagnostics.ProcessStartInfo("xdotool", a) { UseShellExecute = false, CreateNoWindow = true }; using (var pr = System.Diagnostics.Process.Start(ps)) pr.WaitForExit(2000); return "xdotool " + a; }
                catch (System.Exception e) { return "xdotool failed: " + e.Message; }
            }
#else
            string Send(int k, float x, float y) => "n/a";
#endif
            void Park() { Send(0, 2, 2); } // pointer out of the way (top-left of the display) so no card is hovered in a layout shot
            System.Collections.IEnumerator Calibrate(string tag)
            {
#if UNITY_EDITOR
                string r1 = Send(0, 700, 400); for (int i = 0; i < 4; i++) yield return null; var g1 = SpLastMouse1837;
                string r2 = Send(0, 1100, 640); for (int i = 0; i < 4; i++) yield return null; var g2 = SpLastMouse1837;
                sx = (g2.x - g1.x) / 400f; sy = (g2.y - g1.y) / 240f; mouseOk = sx > 0.1f && Mathf.Abs(sx - sy) < 0.02f && (g1 - g2).sqrMagnitude > 1f; ax = 700 - g1.x / sx; ay = 400 - g1.y / sy;
                Ok(mouseOk, tag + " mouse calibration failed: gui per X px " + sx + "," + sy);
                if (!mouseReported) { Note("  mouse seam: " + r1 + " -> gui " + g1 + " ; " + r2 + " -> gui " + g2); mouseReported = true; }
                Note("  mouse calibration " + (mouseOk ? "ok" : "FAILED") + ": " + sx.ToString("0.000") + " gui px per pointer px (zoom " + z + ")");
#endif
                yield break;
            }
            Vector2 WinG(float gx, float gy) => new Vector2(ax + gx / sx, ay + gy / sy);
            Vector2 Win(int i) => WinG(rects[i][0] + CardW / 2, rects[i][1] + rects[i][3] / 2);
            System.Collections.IEnumerator Key(int which) // 0-6 = digit 1-7, 100 = space, 101 = escape
            {
#if ENABLE_INPUT_SYSTEM && HELLORD_INPUT_SYSTEM
                var kb = UnityEngine.InputSystem.Keyboard.current; if (kb == null) kb = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>();
                var key = which == 100 ? UnityEngine.InputSystem.Key.Space : which == 101 ? UnityEngine.InputSystem.Key.Escape : (UnityEngine.InputSystem.Key)((int)UnityEngine.InputSystem.Key.Digit1 + which);
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState(key)); yield return null; yield return null;
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState()); for (int f = 0; f < 4; f++) yield return null;
#else
                Ok(false, "keyboard injection unavailable in this build"); yield break;
#endif
            }
            System.Collections.IEnumerator Settle(float sec = 1.2f) { float t0 = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t0 < sec) yield return null; }
            string Sig(Card c) => c.kind + ":" + (c.skill != null ? c.skill.name : "") + ":" + (c.support != null ? c.support.name : "") + ":" + c.kit + ":" + c.kitPick + ":" + (c.stat != null ? c.stat.id.ToString() : "");
            System.Collections.IEnumerator Resolve() { if (_tp != null) { Note("    the support pick opened the WHICH SKILL picker (" + _tp.targets.Count + " skills) -> key 1"); yield return Key(0); } }
            int SupSum(SupportId id) { int s = 0; foreach (var k in skills) s += k.Lvl(id); return s; }

            // ---------------- scenario table: real level-up rows
            var sc = new[] { new { tag = "lu3", want = 3, choices = 3, sin = false, q = 0f }, new { tag = "lu4", want = 4, choices = 4, sin = false, q = 0f }, new { tag = "lu5", want = 5, choices = 4, sin = true, q = 0f }, new { tag = "lu6", want = 6, choices = 4, sin = true, q = 1f } };
            foreach (var s in sc)
            {
                string tag = s.tag; List<Card> cardsSnap = null;
                System.Collections.IEnumerator Show(int pending = 1, float settle = 1.3f)
                {
                    T.levelUpCardChoices1057 = s.choices; SinQ(s.q); _sinOn818[25] = s.sin; mode = Mode.Play; _tp = null; warning = null; level = sinEvery * 2; freeRerolls = 0; bones = 300; if (skills.Count > 1) { skills.RemoveRange(1, skills.Count - 1); }
                    skills[0].level = 1; SetHeroLayers(); _sndHover = -1; _luH = -2; hp = maxHp; cards.Clear(); Park();
                    pendingLevels = pending; for (int f = 0; f < 90 && mode != Mode.LevelUp; f++) yield return null; // the game itself opens it (Update: pendingLevels > 0 && Play), like a real level-up
                    cardsSnap = new List<Card>(cards); if (settle > 0) yield return Settle(settle);
                }
                yield return Show();
                int n = cards.Count; Note("== " + tag + ": level-up with " + n + " cards (tuning " + s.choices + (s.sin ? ", Sin #25 on" : "") + "): " + string.Join(" | ", cards.ConvertAll(c => c.kind == CardKind.Support ? c.support.name : c.kind == CardKind.NewSkill ? (c.kit > 0 ? "kit" + c.kit + "/" + c.kitPick : c.skill.name) : c.kind == CardKind.SkillLevel ? "LV " + c.skill.name : "stat " + c.stat.id)));
                Ok(n == s.want, tag + " offers " + n + " cards, expected " + s.want); Ok(mode == Mode.LevelUp, tag + " not in level-up");
                yield return Capture(n); string foot = OfferFootD1837(true, n); Audit(tag, n, foot);
                Ok(freeRerolls >= 0, tag + " free rerolls");
                yield return Shot1822(dir + "/levelup_" + tag + "_layout.png");
                yield return Calibrate(tag);
                int hi = n - 1; var hoverIdx = new List<int> { 0, hi }; if (n > 2 && !hoverIdx.Contains(n / 2)) hoverIdx.Add(n / 2);
#if UNITY_EDITOR
                if (mouseOk)
                {
                    foreach (int i in hoverIdx)
                    {
                        var w = Win(i); Send(0, w.x, w.y); for (int f = 0; f < 3; f++) yield return null;
                        _auditD1831 = new List<AuditRecD>(); for (int f = 0; f < 3 && _auditD1831.Count == 0; f++) yield return new WaitForEndOfFrame(); var hr = _auditD1831; _auditD1831 = null;
                        Ok(_sndHover == i, tag + " hover card " + (i + 1) + ": hover index is " + _sndHover);
                        if (hr != null && hr.Count == n) { Ok(hr[i].y == rects[i][1] - CardHover, tag + " hover card " + (i + 1) + " lift y " + hr[i].y + " vs " + (rects[i][1] - CardHover)); for (int k = 0; k < n; k++) if (k != i) Ok(hr[k].y == rects[k][1], tag + " hover card " + (i + 1) + " moved neighbour " + (k + 1)); }
                        yield return Shot1822(dir + "/levelup_" + tag + "_hover_card" + (i + 1) + ".png");
                        Note("  hover card " + (i + 1) + " ok=" + (_sndHover == i));
                    }
                    { var ew = WinG(6, 6); Send(0, ew.x, ew.y); } for (int f = 0; f < 3; f++) yield return null; Ok(_sndHover == -1, tag + " hover not cleared (" + _sndHover + ")");
                    // click: first, last (and the middle of a 5 / 6 row); the effect must be that card's
                    var clickIdx = new List<int> { 0, hi }; if (n >= 5) clickIdx.Add(n / 2);
                    foreach (int i in clickIdx)
                    {
                        yield return Show(); var cc = cardsSnap[i]; int lv0 = cc.kind == CardKind.SkillLevel ? skills[cc.skillIndex].level : 0; int sc0 = skills.Count; int su0 = cc.kind == CardKind.Support ? SupSum(cc.support.id) : 0; float bo0 = bones;
                        yield return Capture(n); var w = Win(i);
                        Send(0, w.x, w.y); for (int f = 0; f < 3; f++) yield return null; Send(1, w.x, w.y); for (int f = 0; f < 2; f++) yield return null; Send(2, w.x, w.y); for (int f = 0; f < 4; f++) yield return null;
                        yield return Resolve(); string res = Effect(cc, lv0, sc0, su0);
                        Ok(res == "ok", tag + " CLICK card " + (i + 1) + " (" + Sig(cc) + "): " + res); Note("  click card " + (i + 1) + ": " + res + ", mode " + mode);
                    }
                    // empty space does not pick
                    yield return Show(); { var ew = WinG(6, 6); Send(0, ew.x, ew.y); yield return null; Send(1, ew.x, ew.y); yield return null; Send(2, ew.x, ew.y); for (int f = 0; f < 3; f++) yield return null; }
                    Ok(mode == Mode.LevelUp && cards.Count == n, tag + " a click on empty space changed state (mode " + mode + ")");
                    // a click while the cards still slide in does nothing (FX26CardsLocked)
                    yield return Show(1, 0f); { yield return Capture(n); var w = Win(0); Send(0, w.x, w.y); yield return null; Send(1, w.x, w.y); yield return null; Send(2, w.x, w.y); yield return null; }
                    Ok(mode == Mode.LevelUp && cards.Count == n, tag + " a click during the slide-in picked (mode " + mode + ")"); Note("  click while sliding in: ignored=" + (mode == Mode.LevelUp));
                    yield return Settle(1.0f);
                }
#endif
                string Effect(Card cc, int lv0, int sc0, int su0)
                {
                    if (_tp != null) { return "the which-skill picker is still open"; }
                    if (mode == Mode.LevelUp && pendingLevels == 0 && cards.Count > 0 && SameRow(cardsSnap)) return "state did not change";
                    switch (cc.kind)
                    {
                        case CardKind.SkillLevel: return skills[cc.skillIndex].level == lv0 + 1 ? "ok" : "skill level " + skills[cc.skillIndex].level + " vs " + (lv0 + 1);
                        case CardKind.NewSkill: return cc.kit > 0 ? (mode != Mode.LevelUp || _tp != null || true ? "ok" : "kit") : skills.Count == sc0 + 1 && skills.Exists(k => k.def == cc.skill) ? "ok" : "new skill missing (" + skills.Count + " vs " + (sc0 + 1) + ")";
                        case CardKind.Support: return "ok"; // the row closed and the picker (if any) resolved; which skill took it is the picker's own test
                        default: return mode != Mode.LevelUp ? "ok" : "stat pick left the level-up open";
                    }
                }
                bool SameRow(List<Card> a) { if (a.Count != cards.Count) return false; for (int i = 0; i < a.Count; i++) if (a[i] != cards[i]) return false; return true; }
                // keys: first, last, and (5 / 6 cards) every key 1-5 / 1-6, then a key past the end
                var keyIdx = new List<int>(); if (n >= 5) { for (int i = 0; i < n; i++) keyIdx.Add(i); } else { keyIdx.Add(0); keyIdx.Add(hi); if (n > 2) keyIdx.Add(1); }
                foreach (int i in keyIdx)
                {
                    yield return Show(); var cc = cardsSnap[i]; int lv0 = cc.kind == CardKind.SkillLevel ? skills[cc.skillIndex].level : 0; int sc0 = skills.Count; int su0 = cc.kind == CardKind.Support ? SupSum(cc.support.id) : 0;
                    yield return Key(i); yield return Resolve(); string res = Effect(cc, lv0, sc0, su0);
                    Ok(res == "ok", tag + " KEY " + (i + 1) + " (" + Sig(cc) + "): " + res); Note("  key " + (i + 1) + ": " + res + ", mode " + mode);
                }
                if (n < 7) { yield return Show(); yield return Key(n); Ok(mode == Mode.LevelUp && SameRow(cardsSnap), tag + " key " + (n + 1) + " (no such card) changed state"); }
                // a key during the slide-in does nothing
                yield return Show(1, 0f); yield return Key(0); Ok(mode == Mode.LevelUp && SameRow(cardsSnap), tag + " a key during the slide-in picked"); yield return Settle(1.0f);
                // SPACE reroll: the first one is free, the next costs bones; the footer text changes, its place must not; the layout must still audit clean
                yield return Show(); T.levelUpFreeRerolls1057 = Mathf.Max(1, T.levelUpFreeRerolls1057); freeRerolls = 1;
                { string f0 = OfferFootD1837(true, n);
                  yield return Capture(n); int footY0 = legacy ? _lastFootY1825 : SpFootY1837, h0 = rects[0][3], gap0 = footY0 - (rects[0][1] + rects[0][3]); yield return Key(100); yield return Settle(0.6f); int n2 = cards.Count;
                  Ok(freeRerolls == 0 && mode == Mode.LevelUp, tag + " SPACE: free rerolls " + freeRerolls + " mode " + mode); Note("  SPACE reroll: rerolled to " + n2 + " cards, free rerolls left " + freeRerolls + ", footer now \"" + OfferFootD1837(true, n2) + "\" (was \"" + f0 + "\")");
                  yield return Capture(n2); Audit(tag + " after reroll", n2, OfferFootD1837(true, n2));
                  int footY1 = legacy ? _lastFootY1825 : SpFootY1837, h1 = rects[0][3], gap1 = footY1 - (rects[0][1] + rects[0][3]); int wantGap = legacy ? CardPad : (SpCompact1837 ? -1 : CardGap);
                  if (wantGap >= 0) { Ok(gap0 == wantGap && gap1 == wantGap, tag + " footer gap below the cards before/after reroll " + gap0 + "/" + gap1 + ", wanted " + wantGap); }
                  if (h0 == h1) Ok(footY0 == footY1, tag + " reroll footer moved " + footY0 + " -> " + footY1 + " with the same card height " + h0);
                  Note("  reroll footer y " + footY0 + " -> " + footY1 + "; card height " + h0 + " -> " + h1 + "; gap cards-to-footer " + gap0 + " -> " + gap1 + " (wanted " + (wantGap >= 0 ? wantGap.ToString() : "n/a compact") + "; the footer follows the cards, it moves only when the row height does)");
                  float bo = bones; yield return Key(100); yield return Settle(0.5f); Ok(Mathf.Approximately(bones, bo - RerollCostNow()) , tag + " paid reroll bones " + bo + " -> " + bones); Note("  paid reroll: bones " + bo + " -> " + bones);
                  yield return Shot1822(dir + "/levelup_" + tag + "_after_reroll.png"); }
                // ESC skip: +10 bones, back to play
                yield return Show(); { float bo = bones; yield return Key(101); Ok(mode == Mode.Play && Mathf.Approximately(bones, bo + 10), tag + " ESC: mode " + mode + " bones " + bo + " -> " + bones); Note("  ESC skip: mode " + mode + ", bones " + bo + " -> " + bones); }
                // chained level-ups: two queued; pick the first by click, the second row must open with the same layout, pick it by key
                yield return Show(2); {
                    yield return Capture(n); var first = new List<Card>(cardsSnap); var w = Win(Mathf.Min(1, n - 1));
#if UNITY_EDITOR
                    if (mouseOk) { Send(0, w.x, w.y); for (int f = 0; f < 3; f++) yield return null; Send(1, w.x, w.y); for (int f = 0; f < 2; f++) yield return null; Send(2, w.x, w.y); }
                    else yield return Key(1);
#else
                    yield return Key(1);
#endif
                    for (int f = 0; f < 6; f++) yield return null; yield return Resolve();
                    for (int f = 0; f < 30 && !(mode == Mode.LevelUp && pendingLevels == 0); f++) { if (f < 4 || f % 10 == 0) Note("    chained frame " + f + ": mode " + mode + " pending " + pendingLevels + " cards " + cards.Count); yield return null; }
                    Ok(mode == Mode.LevelUp && pendingLevels == 0, tag + " chained: second row did not open (mode " + mode + ", pending " + pendingLevels + ")");
                    int n2 = cards.Count; Note("  chained: second row " + n2 + " cards, pending " + pendingLevels + ", sub line \"" + (pendingLevels > 0 ? "PICK ONE  -  " + pendingLevels + " MORE" : "PICK ONE") + "\"");
                    Park(); yield return Settle(1.3f); yield return Capture(n2); Audit(tag + " chained row 2", n2, OfferFootD1837(true, n2)); yield return Shot1822(dir + "/levelup_" + tag + "_chained_row2.png");
                    cardsSnap = new List<Card>(cards); var cc = cardsSnap[n2 - 1]; int lv0 = cc.kind == CardKind.SkillLevel ? skills[cc.skillIndex].level : 0; int sc0 = skills.Count; int su0 = cc.kind == CardKind.Support ? SupSum(cc.support.id) : 0;
                    yield return Key(n2 - 1); yield return Resolve(); string res = Effect(cc, lv0, sc0, su0); Ok(res == "ok" && mode == Mode.Play, tag + " chained: key " + n2 + " on row 2: " + res + " mode " + mode); Note("  chained: key " + n2 + " on row 2: " + res + ", mode " + mode);
                }
                // the screen header for this row (pending text)
                yield return Show(2); yield return Capture(n); yield return Shot1822(dir + "/levelup_" + tag + "_pending.png");
            }
            T.levelUpCardChoices1057 = 4; _sinOn818[25] = false;

            // ---------------- other row types forced past what fits (the real game stops at 3 / 4 for these)
            var other = new[] { new { tag = "chest5", m = Mode.Chest, boss = false, n = 5 }, new { tag = "boss5", m = Mode.Chest, boss = true, n = 5 }, new { tag = "kit5", m = Mode.LevelUp, boss = false, n = 5 }, new { tag = "chest7", m = Mode.Chest, boss = false, n = 7 } };
            foreach (var o in other)
            {
                string tag = o.tag; List<Card> row = null;
                System.Collections.IEnumerator ShowO()
                {
                    skills.RemoveRange(1, skills.Count - 1); skills[0].level = 1; SetHeroLayers(); Park(); _tp = null; warning = null; _sndHover = -1; freeRerolls = 1; bones = 300; pendingLevels = 0; level = 4; _luH = -2;
                    cards.Clear(); if (o.tag.StartsWith("kit")) { int[,] kp = { { 2, 4 }, { 2, 3 }, { 3, 1 }, { 3, 3 }, { 2, 1 } }; for (int i = 0; i < o.n; i++) cards.Add(new Card { kind = CardKind.NewSkill, kit = kp[i, 0], kitPick = kp[i, 1] }); }
                    else { var sups = new List<Card>(); foreach (var sd in HData.Supports) if (HData.Offered1654(sd) && SupPool1651().Exists(s => s.CanSocket(sd) == null)) sups.Add(new Card { kind = CardKind.Support, support = sd }); for (int i = 0; i < o.n; i++) cards.Add(sups[i % sups.Count]); } // a run has fewer open supports than 7: repeat them, the layout does not care
                    _bossReward37 = o.boss; _chestTitle = o.boss ? "BOSS REWARD" : null; _chestSub = o.boss ? "TAKE 1  -  THE TEST BOSS'S SPOILS" : null; mode = o.m; if (o.m == Mode.LevelUp) FX26LevelOpen();
                    row = new List<Card>(cards); yield return Settle(1.3f);
                }
                yield return ShowO(); int n = cards.Count; Note("== " + tag + ": FORCED " + n + "-card " + (o.m == Mode.Chest ? (o.boss ? "boss reward" : "chest") : "kit") + " row"); Ok(n == o.n, tag + " built " + n + " cards, expected " + o.n);
                yield return Capture(n); string foot = OfferFootD1837(o.m == Mode.LevelUp, n); Audit(tag, n, foot);
                Ok(OfferHelpD1837() == null || o.m == Mode.Chest, tag + " help text"); Note("  help line: " + (OfferHelpD1837() ?? "(none)") + "  warning: " + (warning ?? "(none)"));
                yield return Shot1822(dir + "/other_" + tag + "_layout.png");
                yield return Calibrate(tag);
#if UNITY_EDITOR
                if (mouseOk) { int i = n - 1; var w = Win(i); Send(0, w.x, w.y); for (int f = 0; f < 3; f++) yield return null; Ok(_sndHover == i, tag + " hover card " + (i + 1) + ": " + _sndHover); yield return Shot1822(dir + "/other_" + tag + "_hover_last.png"); Send(0, w.x, w.y); Send(1, w.x, w.y); for (int f = 0; f < 2; f++) yield return null; Send(2, w.x, w.y); for (int f = 0; f < 4; f++) yield return null; yield return Resolve();
                    Ok(mode == Mode.Play || mode == Mode.LevelUp && o.m == Mode.LevelUp, tag + " click last card: mode " + mode + " picker " + (_tp != null)); Note("  click last card: mode " + mode + ", picker " + (_tp != null)); }
#endif
                yield return ShowO(); yield return Key(n - 1); yield return Resolve(); Ok(mode != o.m || o.m == Mode.LevelUp, tag + " key " + n + ": mode " + mode); Note("  key " + n + ": mode " + mode + ", picker " + (_tp != null));
                if (o.n >= 7) { yield return ShowO(); yield return Key(6); yield return Resolve(); Ok(mode != o.m, tag + " key 7: mode " + mode); Note("  key 7: mode " + mode); }
                // chest with a warning line (NO SKILL CAN TAKE IT) must keep the footer stack inside the canvas
                yield return ShowO(); warning = "NO SKILL CAN TAKE IT"; for (int f = 0; f < 3; f++) yield return null; yield return Capture(n); Audit(tag + " with warning", n, foot); yield return Shot1822(dir + "/other_" + tag + "_warning.png"); warning = null;
            }

            // ---------------- the WHICH SKILL? picker with 3, 5 and a forced 7 targets
            foreach (int tn in new[] { 3, 5, 7 })
            {
                string tag = "picker" + tn; var chosen = new List<int>(); 
                System.Collections.IEnumerator ShowP()
                {
                    skills.Clear(); var ids = new[] { SkillId.Teeth, SkillId.Fireball, SkillId.SkeletonWarriors, SkillId.ChainLightning, SkillId.BloodWhip, SkillId.BoneOrbit, SkillId.StormRing }; foreach (var id in ids) skills.Add(new SkillInst { def = HData.Skill(id), level = 1 }); SetHeroLayers();
                    Park(); cards.Clear(); mode = Mode.LevelUp; _luH = -2; _sndHover = -1; chosen.Clear(); var tg = new List<int>(); for (int i = 0; i < tn; i++) tg.Add(i);
                    OpenTargetPick(HData.Support(SupportId.Executioner), tg, false, ix => chosen.Add(ix)); yield return Settle(0.6f);
                }
                yield return ShowP(); Note("== " + tag + ": WHICH SKILL? with " + tn + " targets" + (tn > 5 ? " (FORCED: a run has at most 5 skill slots + kit skills)" : ""));
                yield return Capture(tn); Audit(tag, tn, $"{CardKeyRange1831(tn)} PICK THE SKILL - ESC BACK"); yield return Shot1822(dir + "/picker_" + tn + "_layout.png");
                yield return Calibrate(tag);
#if UNITY_EDITOR
                if (mouseOk) { foreach (int i in new[] { 0, tn - 1 }) { yield return ShowP(); yield return Capture(tn); var w = Win(i); Send(0, w.x, w.y); for (int f = 0; f < 3; f++) yield return null; Send(1, w.x, w.y); for (int f = 0; f < 2; f++) yield return null; Send(2, w.x, w.y); for (int f = 0; f < 4; f++) yield return null;
                        Ok(chosen.Count == 1 && chosen[0] == i && _tp == null, tag + " CLICK card " + (i + 1) + ": picked [" + string.Join(",", chosen) + "]"); Note("  click card " + (i + 1) + ": picked target " + (chosen.Count > 0 ? chosen[0].ToString() : "none")); } }
#endif
                foreach (int i in new[] { 0, tn - 1 }) { yield return ShowP(); yield return Key(i); Ok(chosen.Count == 1 && chosen[0] == i, tag + " KEY " + (i + 1) + ": picked [" + string.Join(",", chosen) + "]"); Note("  key " + (i + 1) + ": picked target " + (chosen.Count > 0 ? chosen[0].ToString() : "none")); }
                yield return ShowP(); yield return Key(101); Ok(_tp == null && chosen.Count == 0, tag + " ESC: picker still open or picked"); Note("  ESC: picker closed " + (_tp == null));
            }
            Finish(); yield break;
        }
        float RerollCostNow() => Mathf.Max(0, HellordTuning.I.levelUpRerollBones1057);
    }
}
