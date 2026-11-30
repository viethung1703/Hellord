using System.Collections.Generic;
using UnityEngine;

namespace Hellord
{
    // t1853: 1920x1080 Play-mode verification of the two Xingtian totem LMB basics (v5f HFX flipbooks).
    // Flag: -xtTotemPlaytest (HellordMenu.RunXtTotemPlaytest1853). Time.captureFramerate = 60.
    // Writes /workspace/tmp/xingtian_impl/totems/v5f/report.txt, shots and clip frames under /tmp/xt_totem_frames/.
    public partial class HellordGame
    {
        System.Collections.IEnumerator XtTotemPlaytestCo1853()
        {
            const string dir = "/workspace/tmp/xingtian_impl/totems/v4body" /* t1895 (v5f evidence kept) */, fdir = "/tmp/xt_totem_frames";
            var rep = new System.Text.StringBuilder(); int pass = 0, fail = 0; string ex = null;
            void Log(string m) { Debug.Log("[t1853] " + m); rep.AppendLine(m); }
            void Chk(string name, bool ok, string info) { if (ok) pass++; else fail++; Log((ok ? "PASS " : "FAIL ") + name + " | " + info); }
            Application.logMessageReceived += (c, st, ty) => { if (ty == LogType.Exception && ex == null && (st == null || !st.Contains("UnityEditor."))) ex = c + " @ " + st; };
            yield return null;
#if UNITY_EDITOR
            try
            {
                var t = System.Type.GetType("Hellord.EditorTools.HellordMenu, Hellord.Editor");
                t?.GetMethod("ForceGameView1920x1080_1808", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)?.Invoke(null, null);
            }
            catch (System.Exception e) { Debug.LogWarning("[t1853] ForceGameView invoke failed: " + e.Message); }
            for (int g = 0; g < 8; g++) yield return null;
#endif
            System.IO.Directory.CreateDirectory(dir); System.IO.Directory.CreateDirectory(fdir);
            Log("screen " + Screen.width + "x" + Screen.height);
            Time.captureFramerate = 60; bool man0 = Manual716; Manual716 = false;
            var T = HellordTuning.I; T.xtFxHitStop1838 = false;
            T.kit1618 = true; T.xtKit1838 = true; T.kitAnyPact1618 = false; T.kitSlotOverride1639 = false; T.kitBar1641 = true;
            PreloadStop1675();
            if (_unlock51 != null) for (int p = 0; p < _unlock51.Length; p++) _unlock51[p] = 0;
            _souls51 = 0; _sigils51 = 0; _pactPath51 = 3; _pactSel51 = 3; _pactSealed51 = true;
            ResetRun();
            _pactPath51 = 3; _pactSel51 = 3; _pactSealed51 = true; PactApply51();
            PreloadStop1675();
            pendingLevels = 0; mode = Mode.Play; _tmOpen = false; crit = 0f;
            var hw = new SkillInst { def = HData.Skill(SkillId.HeadlessWarriorTotem), level = 1 };
            var es = new SkillInst { def = HData.Skill(SkillId.EarthshakerTotem), level = 1 };
            skills.Clear(); skills.Add(hw); SetHeroLayers();
            XtTotemDefs1853();
            Log("XtOn=" + XtOn1838 + " path=" + _pactPath51 + " hw=" + (hw.def != null ? hw.def.name : "null") + " es=" + (es.def != null ? es.def.name : "null"));

            Vector2 lo = _heroPos + new Vector2(-200, -200), hi = _heroPos + new Vector2(200, 200); ClampToRoom(ref lo, 6); ClampToRoom(ref hi, 6);
            Vector2 O = (lo + hi) * 0.5f; Log("room " + lo + " .. " + hi + " centre " + O);
            var placed = new List<Enemy>();
            void ClearAll() { foreach (var e in _en) if (e != null && e.alive) { e.alive = false; e.sr.gameObject.SetActive(false); } placed.Clear(); _blasts.Clear(); ClearXtTotems1853(); ClearXtFx1838(); }
            Enemy Put(Vector2 p, EType t = EType.Imp) { var e = SpawnEnemyAt(t, p); if (e == null) return null; e.pos = p; e.dmg = 0f; e.speed = 0.0001f; e.hp = e.maxHp = 1e5f; e.elite = false; placed.Add(e); return e; }
            void Home() { _heroPos = O; _heroVel37 = Vector2.zero; _dashT49 = 0f; _dashCd49 = 0f; hp = maxHp; _iframe = 0f; SnapCamera(); }
            void ProbeReset() { XtProbeOn1838 = true; XtProbeDmg1838.Clear(); XtProbeN1838.Clear(); XtProbeLast1838.Clear(); }
            int PN(Enemy e) => e != null && XtProbeN1838.TryGetValue(e.id, out int n) ? n : 0;
            float PL(Enemy e) => e != null && XtProbeLast1838.TryGetValue(e.id, out float v) ? v : 0f;
            System.Collections.IEnumerator F(int n)
            {
                for (int i = 0; i < n; i++)
                {
                    pendingLevels = 0; if (mode != Mode.Play && mode != Mode.Dead) mode = Mode.Play;
                    hw.cd = 999f; es.cd = 999f;
                    foreach (var e in _en) if (e != null && e.alive && !placed.Contains(e)) { e.alive = false; e.sr.gameObject.SetActive(false); }
                    yield return null;
                }
            }
            System.Collections.IEnumerator Clip(string name, int n, int shotAt = -1, int atF = -1, System.Action at = null)
            {
                string cd = fdir + "/" + name; System.IO.Directory.CreateDirectory(cd);
                foreach (var f in System.IO.Directory.GetFiles(cd, "*.png")) System.IO.File.Delete(f);
                for (int i = 0; i < n; i++)
                {
                    ScreenCapture.CaptureScreenshot(cd + "/f" + i.ToString("0000") + ".png");
                    yield return F(1); if (at != null && i + 1 == atF) at();
                }
                yield return null; yield return null;
                if (shotAt >= 0) { string src = cd + "/f" + Mathf.Min(shotAt, n - 1).ToString("0000") + ".png"; for (int w = 0; w < 30 && !System.IO.File.Exists(src); w++) yield return null; if (System.IO.File.Exists(src)) System.IO.File.Copy(src, dir + "/" + name + ".png", true); }
            }
            bool Near(float a, float b, float tol = 0.02f) => Mathf.Abs(a - b) <= tol * Mathf.Max(1f, Mathf.Abs(b));

            // ----- offer pool / test menu -----
            { bool ph = false; foreach (var id in T.descendBasicsXingtian1555) if (id == SkillId.PhantomAxes) ph = true;
              bool hwOff = false, esOff = false; foreach (var id in T.descendBasicsXingtian1555) { if (id == SkillId.HeadlessWarriorTotem) hwOff = true; if (id == SkillId.EarthshakerTotem) esOff = true; }
              Chk("Phantom Axes is no longer in descendBasicsXingtian1555", !ph, "pool " + T.descendBasicsXingtian1555.Length);
              Chk("Headless Warrior Totem and Earthshaker Totem are in the Xingtian offer pool", hwOff && esOff && T.descendBasicsXingtian1555.Length == 6, "len " + T.descendBasicsXingtian1555.Length);
            }
            { bool phOffer = false; var pool = new List<SkillId>(T.descendBasicsXingtian1555);
              var filtered = new List<SkillId>(); foreach (var id in pool) { if (IsLmbBasic1563(id)) filtered.Add(id); if (id == SkillId.PhantomAxes) phOffer = true; }
              Chk("Phantom Axes is not offered as a start-pick / descend basic", !phOffer && !filtered.Contains(SkillId.PhantomAxes), "filtered " + filtered.Count);
            }
            { bool hwLmb = System.Array.IndexOf(T.lmbBasicIds1517, SkillId.HeadlessWarriorTotem) >= 0;
              bool esLmb = System.Array.IndexOf(T.lmbBasicIds1517, SkillId.EarthshakerTotem) >= 0;
              Chk("both totems are in lmbBasicIds1517 (left-click basics)", hwLmb && esLmb && IsLmbBasic1563(SkillId.HeadlessWarriorTotem) && IsLmbBasic1563(SkillId.EarthshakerTotem), "hw " + hwLmb + " es " + esLmb);
            }
            { bool hwMenu = false, esMenu = false, phMenu = false; foreach (var id in XtLmbIds1853) { if (id == SkillId.HeadlessWarriorTotem) hwMenu = true; if (id == SkillId.EarthshakerTotem) esMenu = true; if (id == SkillId.PhantomAxes) phMenu = true; }
              bool hwSkill = false, esSkill = false;
              foreach (var d in HData.Skills) { if (d.id == SkillId.HeadlessWarriorTotem && !HData.IsKit1651(d.id)) hwSkill = true; if (d.id == SkillId.EarthshakerTotem && !HData.IsKit1651(d.id)) esSkill = true; }
              Chk("both totems are selectable in the TEST MENU (SKILLS tab Give list + Xingtian LMB basics picker)", hwMenu && esMenu && !phMenu && hwSkill && esSkill, "picker hw/es " + hwMenu + "/" + esMenu + " skills tab " + hwSkill + "/" + esSkill);
            }
            { var hwD = HData.Skill(SkillId.HeadlessWarriorTotem); var esD = HData.Skill(SkillId.EarthshakerTotem);
              Chk("Headless Warrior Totem tags Melee|Strike|Hit|Physical|Blood|Totem|Duration, innate Bleed (t1868)", hwD != null && (hwD.tags & (STag.Melee | STag.Strike | STag.Hit | STag.Physical | STag.Blood | STag.Totem | STag.Duration)) == (STag.Melee | STag.Strike | STag.Hit | STag.Physical | STag.Blood | STag.Totem | STag.Duration) && hwD.innate == Status.Bleed, hwD == null ? "null" : hwD.tags.ToString());
              Chk("Earthshaker Totem tags Area|Slam|Hit|Physical|Totem|Duration (t1868)", esD != null && (esD.tags & (STag.Area | STag.Slam | STag.Hit | STag.Physical | STag.Totem | STag.Duration)) == (STag.Area | STag.Slam | STag.Hit | STag.Physical | STag.Totem | STag.Duration), esD == null ? "null" : esD.tags.ToString());
              Chk("t1868 totem numbers: Warrior 8 s / 0.7 s / 8 dmg, Earthshaker 10 s / 1.5 s / 14 dmg, shared limit 1 (max 2); t1944u first attack 0.2 s for both", Near(T.xtHwLifeS1853, 8f) && Near(T.xtHwPeriodS1853, 0.7f) && Near(T.xtHwFirstS1853, 0.2f) && Near(T.xtHwDmg1853, 8f) && Near(hwD.baseDmg, 8f) && Near(T.xtEsLifeS1853, 10f) && Near(T.xtEsPeriodS1853, 1.5f) && Near(T.xtEsFirstS1853, 0.2f) && Near(T.xtEsDmg1853, 14f) && T.xtTotemLimit1868 == 1 && T.xtTotemMax1868 == 2, "hw " + T.xtHwLifeS1853 + "/" + T.xtHwPeriodS1853 + "/" + T.xtHwFirstS1853 + "/" + hwD.baseDmg + " es " + T.xtEsLifeS1853 + "/" + T.xtEsPeriodS1853 + "/" + T.xtEsFirstS1853 + "/" + esD.baseDmg + " limit " + T.xtTotemLimit1868 + "/" + T.xtTotemMax1868);
              Chk("t1868 Echo no longer fits the totems (excludes Totem)", !HData.Fits(HData.Support(SupportId.Echo), hwD) && !HData.Fits(HData.Support(SupportId.Echo), esD), "echo excludes " + HData.Support(SupportId.Echo).excludes);
              Chk("card copy A and D exist for both totems", CardCopyA1825.Skill.ContainsKey(SkillId.HeadlessWarriorTotem) && CardCopyA1825.Skill.ContainsKey(SkillId.EarthshakerTotem) && CardCopyD1831.Skill.ContainsKey(SkillId.HeadlessWarriorTotem) && CardCopyD1831.Skill.ContainsKey(SkillId.EarthshakerTotem), "");
            }
            { int loaded = 0; var miss = new List<string>();
              foreach (var m in XtTotemMats1853) { if (XtFxMat1838(m) != null) loaded++; else miss.Add(m); }
              Chk("all " + XtTotemMats1853.Length + " totem FX materials load (v5f + t1907 v5g + t1942u v5i.3/v5j.3)", loaded == XtTotemMats1853.Length && XtTotemFxOn1853(), "loaded " + loaded + "/" + XtTotemMats1853.Length + (miss.Count > 0 ? " miss " + string.Join(",", miss) : ""));
              { // t1895: v4 body art, cells / pivots / clips read from the layout json
                bool ok = XtTotArtOk1895(); var L = XtTotLayout1895Data; string inf = ok ? "" : XtTotArtErr1895;
                bool cells = ok && L.fps == 15 && L.warrior.cell[0] == 80 && L.warrior.cell[1] == 80 && L.warrior.pivot[0] == 40 && L.warrior.pivot[1] == 76 && L.warrior.grid[0] == 9 && L.warrior.grid[1] == 6 && L.warrior.grid[0] * L.warrior.grid[1] == 54
                    && L.earthshaker.cell[0] == 96 && L.earthshaker.cell[1] == 80 && L.earthshaker.pivot[0] == 48 && L.earthshaker.pivot[1] == 74 && L.earthshaker.grid[0] * L.earthshaker.grid[1] == 30
                    && L.warrior.anims.chop.frames[0] == 14 && L.warrior.anims.chop.frames[1] == 18 && L.earthshaker.anims.stomp.frames[0] == 14 && L.earthshaker.anims.stomp.frames[1] == 20 && XtTotImpactIdx1895(1) == 2 && XtTotImpactIdx1895(0) == T.xtHwChopImpactIdx1895;
                if (ok) inf = "fps " + L.fps + " warrior " + L.warrior.cell[0] + "x" + L.warrior.cell[1] + " piv " + L.warrior.pivot[0] + "," + L.warrior.pivot[1] + " es " + L.earthshaker.cell[0] + "x" + L.earthshaker.cell[1] + " piv " + L.earthshaker.pivot[0] + "," + L.earthshaker.pivot[1] + " impact chop " + XtTotImpactIdx1895(0) + " stomp " + XtTotImpactIdx1895(1) + " lead " + XtTotLead1895(0).ToString("0.###") + "/" + XtTotLead1895(1).ToString("0.###");
                Chk("t1895 v4 totem bodies: both atlases + layout json load; cells, pivots, fps and clips come from the layout", cells, inf); }
              var icoHw = XtIcon1838("headlesswarriortotem"); var icoEs = XtIcon1838("earthshakertotem");
              Chk("HA totem icons load (not the code-drawn placeholder)", icoHw != null && icoEs != null && !XtIconIsPlaceholder1838("headlesswarriortotem") && !XtIconIsPlaceholder1838("earthshakertotem"), "hw " + (icoHw != null ? icoHw.name : "null") + " es " + (icoEs != null ? icoEs.name : "null"));
            }

            // ----- t1868 shared totem limit (VH-approved PoE 2 design): 1 totem across BOTH totem skills, Twin Idols -> 2, never more -----
            ClearAll(); Home(); hw.level = 1; skills.Clear(); skills.Add(hw); SetHeroLayers();
            Vector2 p0 = O + new Vector2(-2f, 0f), p1 = O + new Vector2(0f, 0f), p2 = O + new Vector2(2f, 0f);
            float dmgHw = SkillDamage(hw);
            bool a0 = XtPlantTotemAt1853(hw, dmgHw, 0, p0);
            Chk("Headless Warrior: 1 totem plants (shared limit 1)", a0 && XtHwAlive1853 == 1 && XtTotemCap1853(hw, 0) == 1, "alive " + XtHwAlive1853 + " cap " + XtTotemCap1853(hw, 0));
            int rep0 = XtHwReplaced1853; XtPlantTotemAt1853(hw, dmgHw, 0, p1);
            bool firstGone = true; foreach (var o in _xtTotems1853) if ((o.p - p0).sqrMagnitude < 0.01f) firstGone = false;
            Chk("Headless Warrior: a second plant replaces the oldest", XtHwAlive1853 == 1 && firstGone && XtHwReplaced1853 == rep0 + 1, "alive " + XtHwAlive1853 + " firstGone " + firstGone + " replaced " + XtHwReplaced1853);
            hw.level = 5; ClearXtTotems1853(); XtPlantTotemAt1853(hw, dmgHw, 0, p0); XtPlantTotemAt1853(hw, dmgHw, 0, p1);
            Chk("the old free caps by level are gone (Lv5 Warrior still 1)", XtHwAlive1853 == 1 && XtTotemCap1853(hw, 0) == 1, "alive " + XtHwAlive1853);
            hw.level = 1; ClearXtTotems1853();
            XtPlantTotemAt1853(hw, dmgHw, 0, p0); XtPlantTotemAt1853(es, SkillDamage(es), 1, p2);
            Chk("the limit is shared: an Earthshaker plant replaces the Warrior", _xtTotems1853.Count == 1 && XtHwAlive1853 == 0 && XtEsAlive1853 == 1, "hw " + XtHwAlive1853 + " es " + XtEsAlive1853);
            ClearXtTotems1853(); hw.sup.Clear(); for (int i = 0; i < hw.supLvl.Length; i++) hw.supLvl[i] = 0; hw.level = 2;
            hw.AddSupport(SupportId.TwinIdols); hw.supLvl[(int)SupportId.TwinIdols] = SkillInst.MaxSupLevel;
            XtPlantTotemAt1853(hw, dmgHw, 0, p0); XtPlantTotemAt1853(es, SkillDamage(es), 1, p2); XtPlantTotemAt1853(hw, dmgHw, 0, p1);
            Chk("Twin Idols raises the shared limit to 2 (Warrior + Earthshaker side by side), never 3", XtTotemCap1853(hw, 0) == 2 && _xtTotems1853.Count == 2, "cap " + XtTotemCap1853(hw, 0) + " alive " + _xtTotems1853.Count + " (hw " + XtHwAlive1853 + " es " + XtEsAlive1853 + ")");
            hw.sup.Clear(); for (int i = 0; i < hw.supLvl.Length; i++) hw.supLvl[i] = 0; hw.level = 1; ClearXtTotems1853();

            // ----- Headless Warrior: chop interval / range / damage / bleed -----
            ClearAll(); Home(); skills.Clear(); skills.Add(hw); SetHeroLayers(); ProbeReset();
            Vector2 tot = O + new Vector2(1.5f, 0f);
            var inR = Put(tot + new Vector2(1.2f, 0f)); var outR = Put(tot + new Vector2(T.xtHwChopRU1853 + 1.6f, 0f));
            XtPlantTotemAt1853(hw, SkillDamage(hw), 0, tot);
            yield return F(Mathf.RoundToInt(T.xtHwFirstS1853 * 60f) + 2);
            float wantR = hw.R(T.xtHwChopRU1853);
            Chk("Headless Warrior: first chop at xtHwFirstS, hits the nearest in range", PN(inR) == 1 && PN(outR) == 0 && XtHwChop1853 >= 1, "in " + PN(inR) + " out " + PN(outR) + " chops " + XtHwChop1853 + " r " + wantR.ToString("0.##"));
            Chk("Headless Warrior: chop damage = the usual pipeline (SkillDamage)", Near(PL(inR), SkillDamage(hw)), PL(inR).ToString("0.##") + " vs " + SkillDamage(hw).ToString("0.##"));
            Chk("Headless Warrior: chop applies Bleed", inR != null && inR.bleedT > 0f, "bleedT " + (inR != null ? inR.bleedT.ToString("0.##") : "null"));
            int n1 = PN(inR); yield return F(Mathf.RoundToInt(T.xtHwPeriodS1853 * 60f) + 2);
            Chk("Headless Warrior: next chop one interval later", PN(inR) == n1 + 1, "hits " + n1 + " -> " + PN(inR));
            if (XtTotArtOk1895()) { int wantDir = XtDirSlash1930.Dir((inR.pos - tot) * 16f); int want = XtDirSlash1930.BodyClipStart(XtDirSlash1930.Rows[wantDir].bodyDir) + XtDirSlash1930.BodyStrikeIdx;
              Chk("t1942u Headless Warrior: the chop lands on the directional strike frame (atlas " + want + ", dir " + wantDir + "), the clip started " + XtTotLead1895(0).ToString("0.###") + " s before the tick", XtHwHitFrame1895 == want && XtHwChopAnims1895 >= 1 && Mathf.Abs(XtTotLead1895(0) - 3f / 15f) < 1e-4f, "frame at hit " + XtHwHitFrame1895 + " want " + want + " swings " + XtHwChopAnims1895); }
            int nWar = 0, nBase = 0, nChop = 0; XtHByMat1838.TryGetValue("XTFX5_TotemWarrior", out nWar); XtHByMat1838.TryGetValue("XTFX5_TotemWarriorBase", out nBase); XtHByMat1838.TryGetValue(XtTotChopMat1907, out nChop);
            Chk("Headless Warrior: body (t1895 v4 sprite, else v5e), base and chop slash drawn (no PH)", (XtTotArtOk1895() ? XtTotArtDraws1895 >= 1 : nWar >= 1) && nBase >= 1 && nChop >= 1 && XtTotemPhDraws1853 == 0, "warrior " + nWar + " v4 " + XtTotArtDraws1895 + " base " + nBase + " chop " + nChop + " (" + XtTotChopMat1907 + ") ph " + XtTotemPhDraws1853);
            if (XtTotFx5i1930()) { int nHit = 0, nImp = 0, nRiseG = 0, nRiseD = 0; XtHByMat1838.TryGetValue("XTFX5i_TotemHitHeavy", out nHit); XtHByMat1838.TryGetValue("XTFX5i_TotemImpact", out nImp); XtHByMat1838.TryGetValue("XTFX5_TotemRiseGround", out nRiseG); XtHByMat1838.TryGetValue("XTFX5_TotemRiseDust", out nRiseD);
              float slR = XtHLast1838.TryGetValue("XTFX5i_TotemSlashHeavy", out var sv) ? sv.x : -1f;
              Chk("t1942u v5i.3 chop FX: SlashHeavy + HitHeavy + Impact drawn, SlashHeavy _Radius = live chop range x 16; rise ground + dust drawn at plant", nChop >= 1 && nHit >= 1 && nImp >= 1 && nRiseG >= 1 && nRiseD >= 1 && Mathf.Abs(slR - wantR * 16f) < 0.6f, "slash " + nChop + " hit " + nHit + " impact " + nImp + " riseG " + nRiseG + " riseD " + nRiseD + " _Radius " + slR.ToString("0.##") + " want " + (wantR * 16f).ToString("0.##")); }
            else if (XtTotFx5g1907()) { int nHit = 0, nCut = 0, nRiseG = 0, nRiseD = 0; XtHByMat1838.TryGetValue("XTFX5_TotemHit", out nHit); XtHByMat1838.TryGetValue("XTFX5_TotemHitCut", out nCut); XtHByMat1838.TryGetValue("XTFX5_TotemRiseGround", out nRiseG); XtHByMat1838.TryGetValue("XTFX5_TotemRiseDust", out nRiseD);
              float slR = XtHLast1838.TryGetValue("XTFX5_TotemSlash", out var sv) ? sv.x : -1f;
              Chk("t1907 v5g chop FX: Slash + Hit + HitCut drawn, Slash _Radius = live chop range x 16; rise ground + dust drawn at plant", nChop >= 1 && nHit >= 1 && nCut >= 1 && nRiseG >= 1 && nRiseD >= 1 && Mathf.Abs(slR - wantR * 16f) < 0.6f, "slash " + nChop + " hit " + nHit + " cut " + nCut + " riseG " + nRiseG + " riseD " + nRiseD + " _Radius " + slR.ToString("0.##") + " want " + (wantR * 16f).ToString("0.##")); }

            // live radius scaling
            ClearAll(); Home(); ProbeReset();
            hw.sup.Clear(); for (int i = 0; i < hw.supLvl.Length; i++) hw.supLvl[i] = 0;
            float rBase = hw.R(T.xtHwChopRU1853);
            hw.AddSupport(SupportId.BiggerArea); hw.supLvl[(int)SupportId.BiggerArea] = 1; // Area tag is not on this skill; AddSupport still applies AreaMul so we can verify s.R
            float rBig = hw.R(T.xtHwChopRU1853);
            var far = Put(tot + new Vector2((rBase + rBig) * 0.5f, 0f)); // between base and scaled range
            XtPlantTotemAt1853(hw, SkillDamage(hw), 0, tot);
            yield return F(Mathf.RoundToInt(T.xtHwFirstS1853 * 60f) + 2);
            Chk("Headless Warrior: chop range reads the skill's live radius (area scaling)", rBig > rBase + 0.05f && PN(far) >= 1 && Mathf.Abs(XtHwLastR1853 - rBig) < 0.05f, "r " + rBase.ToString("0.##") + " -> " + rBig.ToString("0.##") + " last " + XtHwLastR1853.ToString("0.##") + " hits " + PN(far));
            hw.sup.Clear(); for (int i = 0; i < hw.supLvl.Length; i++) hw.supLvl[i] = 0;

            // lifetime
            ClearAll(); Home();
            XtPlantTotemAt1853(hw, SkillDamage(hw), 0, O); int cr0 = XtTotCrumbleDraws1895;
            yield return F(Mathf.RoundToInt(T.xtHwLifeS1853 * 60f) - 8);
            Chk("Headless Warrior: still alive just before xtHwLifeS", XtHwAlive1853 == 1, "alive " + XtHwAlive1853 + " t=" + (_xtTotems1853.Count > 0 ? _xtTotems1853[0].t.ToString("0.##") : "-"));
            yield return F(20);
            Chk("Headless Warrior: times out at xtHwLifeS (untargetable, not an enemy)", XtHwAlive1853 == 0, "alive " + XtHwAlive1853);
            int nEnd = 0; XtHByMat1838.TryGetValue("XTFX5_TotemWarriorEnd", out nEnd);
            Chk("Headless Warrior: crumble draws on despawn (t1895 v4 crumble clip, else v5e End)", XtTotArtOk1895() ? XtTotCrumbleDraws1895 > cr0 : nEnd >= 1, "end " + nEnd + " v4 crumble draws " + (XtTotCrumbleDraws1895 - cr0));
            if (XtTotFx5g1907()) { int nWc = 0, nCg = 0; XtHByMat1838.TryGetValue("XTFX5_TotemWarriorCrumble", out nWc); XtHByMat1838.TryGetValue("XTFX5_TotemCrumbleGround", out nCg);
              Chk("t1907 v5g crumble FX: WarriorCrumble + CrumbleGround drawn on despawn", nWc >= 1 && nCg >= 1, "crumble " + nWc + " ground " + nCg); }

            // ----- Earthshaker: shared limit / replace -----
            ClearAll(); Home(); es.level = 1; skills.Clear(); skills.Add(es); SetHeroLayers();
            float dmgEs = SkillDamage(es);
            XtPlantTotemAt1853(es, dmgEs, 1, p0);
            Chk("Earthshaker Totem: 1 totem (shared limit 1)", XtEsAlive1853 == 1, "alive " + XtEsAlive1853);
            var esFirst = _xtTotems1853[0].p; int esRep0 = XtEsReplaced1853;
            XtPlantTotemAt1853(es, dmgEs, 1, p2);
            bool esFirstGone = true; foreach (var o in _xtTotems1853) if (o.kind == 1 && (o.p - esFirst).sqrMagnitude < 0.01f) esFirstGone = false;
            Chk("Earthshaker Totem: planting past the limit replaces the oldest", XtEsAlive1853 == 1 && esFirstGone && XtEsReplaced1853 == esRep0 + 1, "alive " + XtEsAlive1853 + " replaced " + XtEsReplaced1853);
            es.level = 5; ClearXtTotems1853();
            XtPlantTotemAt1853(es, dmgEs, 1, p0); XtPlantTotemAt1853(es, dmgEs, 1, p2);
            Chk("Earthshaker Totem: no free cap by level any more (Lv5 still 1)", XtEsAlive1853 == 1, "alive " + XtEsAlive1853);
            es.level = 1;

            // ----- Earthshaker: stomp interval / radius / damage / knock-back -----
            ClearAll(); Home(); skills.Clear(); skills.Add(es); SetHeroLayers(); ProbeReset();
            Vector2 et = O + new Vector2(1.2f, 0f);
            var ein = Put(et + new Vector2(1.4f, 0f)); var eout = Put(et + new Vector2(T.xtEsStompRU1853 + 2.0f, 0f));
            Vector2 ein0 = ein.pos;
            XtPlantTotemAt1853(es, SkillDamage(es), 1, et);
            yield return F(Mathf.RoundToInt(T.xtEsFirstS1853 * 60f) + 2);
            float wantEsR = es.RA(T.xtEsStompRU1853);
            Chk("Earthshaker Totem: first stomp at xtEsFirstS, hits the live-radius oval", PN(ein) == 1 && PN(eout) == 0 && XtEsStomp1853 >= 1, "in " + PN(ein) + " out " + PN(eout) + " stomps " + XtEsStomp1853 + " r " + wantEsR.ToString("0.##"));
            Chk("Earthshaker Totem: stomp damage = the usual pipeline (SkillDamage)", Near(PL(ein), SkillDamage(es)), PL(ein).ToString("0.##") + " vs " + SkillDamage(es).ToString("0.##"));
            yield return F(45); // let the push slide
            float moved = ein != null ? (ein.pos - ein0).magnitude : 0f;
            float outward = 0f; if (ein != null) { Vector2 want = (ein0 - et); if (want.sqrMagnitude < 0.0001f) want = Vector2.right; outward = Vector2.Dot(ein.pos - ein0, want.normalized); }
            Chk("Earthshaker Totem: knock-back about xtEsKnockU u, outward", moved >= 0.45f && outward > 0f, "moved " + moved.ToString("0.##") + " u outward " + outward.ToString("0.##") + " want ~" + T.xtEsKnockU1853.ToString("0.##"));
            int sn1 = PN(ein); yield return F(Mathf.RoundToInt(T.xtEsPeriodS1853 * 60f) + 2);
            Chk("Earthshaker Totem: next stomp one interval later", PN(ein) == sn1 + 1, "hits " + sn1 + " -> " + PN(ein));
            if (XtTotArtOk1895()) { var sa = XtTotLayout1895Data.earthshaker.anims.stomp; int want = sa.impact_frame > 0 ? sa.impact_frame : sa.frames[0] + XtTotImpactIdx1895(1);
              Chk("t1895 Earthshaker Totem: the stomp damage + shockwave ring land on impact frame " + want + " (clip started " + XtTotLead1895(1).ToString("0.###") + " s before the tick)", XtEsHitFrame1895 == want && want == 16 && XtEsStompAnims1895 >= 1, "frame at stomp " + XtEsHitFrame1895 + " stomps " + XtEsStompAnims1895); }
            int nQ = 0, nQB = 0, nR = 0, nD = 0; XtHByMat1838.TryGetValue("XTFX5_TotemQuake", out nQ); XtHByMat1838.TryGetValue("XTFX5_TotemQuakeBase", out nQB); XtHByMat1838.TryGetValue(XtTotRingMat1907, out nR); XtHByMat1838.TryGetValue(XtTotDebMat1907, out nD);
            float ringR = XtHLast1838.TryGetValue(XtTotRingMat1907, out var rr) ? rr.x : -1f;
            float wantRing = wantEsR * 16f;
            Chk("Earthshaker Totem: body (t1895 v4 sprite, else v5e), base, ring and debris drawn; ring _Radius = live radius x 16", (XtTotArtOk1895() ? XtTotArtDraws1895 >= 1 : nQ >= 1) && nQB >= 1 && nR >= 1 && nD >= 1 && Mathf.Abs(ringR - wantRing) < 0.6f && XtTotemPhDraws1853 == 0, "quake " + nQ + " base " + nQB + " ring " + nR + " (" + XtTotRingMat1907 + ") debris " + nD + " _Radius " + ringR.ToString("0.##") + " want " + wantRing.ToString("0.##"));
            if (XtTotFx5j1930()) { float qR = XtHLast1838.TryGetValue("XTFX5j_QuakeGround", out var qv) ? qv.x : -1f;
              Chk("t1942u v5j.3 stomp FX: QuakeGround + QuakeDebris drawn, QuakeGround _Radius = live stomp radius x 16", nR >= 1 && nD >= 1 && Mathf.Abs(qR - wantRing) < 0.6f, "ground " + nR + " debris " + nD + " _Radius " + qR.ToString("0.##")); }
            else if (XtTotFx5g1907()) { int nCr = 0; XtHByMat1838.TryGetValue("XTFX5_TotemQuakeCrack", out nCr); float crR = XtHLast1838.TryGetValue("XTFX5_TotemQuakeCrack", out var cv) ? cv.x : -1f;
              Chk("t1907 v5g stomp FX: QuakeCrack drawn with _Radius = live stomp radius x 16", nCr >= 1 && Mathf.Abs(crR - wantRing) < 0.6f, "crack " + nCr + " _Radius " + crR.ToString("0.##")); }

            // live radius (Bigger Area fits: Area tag)
            ClearAll(); Home(); ProbeReset();
            es.sup.Clear(); for (int i = 0; i < es.supLvl.Length; i++) es.supLvl[i] = 0;
            float erBase = es.RA(T.xtEsStompRU1853);
            es.AddSupport(SupportId.BiggerArea); es.supLvl[(int)SupportId.BiggerArea] = SkillInst.MaxSupLevel;
            float erBig = es.RA(T.xtEsStompRU1853);
            var eMid = Put(et + new Vector2((erBase + erBig) * 0.5f, 0f));
            XtPlantTotemAt1853(es, SkillDamage(es), 1, et);
            yield return F(Mathf.RoundToInt(T.xtEsFirstS1853 * 60f) + 2);
            Chk("Earthshaker Totem: stomp radius reads the skill's live radius (area scaling / Bigger Area)", erBig > erBase + 0.05f && PN(eMid) >= 1 && Mathf.Abs(XtEsLastR1853 - erBig) < 0.05f, "r " + erBase.ToString("0.##") + " -> " + erBig.ToString("0.##") + " last " + XtEsLastR1853.ToString("0.##") + " hits " + PN(eMid));
            es.sup.Clear(); for (int i = 0; i < es.supLvl.Length; i++) es.supLvl[i] = 0;

            // lifetime (t1868: 10 s; t1944u first stomp 0.2 s, then every 1.5 s: 0.2, 1.7 ... 9.2 s = 7 stomps, then it crumbles)
            ClearAll(); Home();
            int st0 = XtEsStomp1853; int ring0 = 0; int ecr0 = XtTotCrumbleDraws1895; XtHByMat1838.TryGetValue(XtTotRingMat1907, out ring0);
            XtPlantTotemAt1853(es, SkillDamage(es), 1, O);
            yield return F(Mathf.RoundToInt(T.xtEsLifeS1853 * 60f) - 8);
            Chk("Earthshaker Totem: still alive just before xtEsLifeS", XtEsAlive1853 == 1, "alive " + XtEsAlive1853);
            yield return F(20);
            int nQEnd = 0, ring1 = 0; XtHByMat1838.TryGetValue("XTFX5_TotemQuakeEnd", out nQEnd); XtHByMat1838.TryGetValue(XtTotRingMat1907, out ring1);
            Chk("Earthshaker Totem: times out at xtEsLifeS", XtEsAlive1853 == 0, "alive " + XtEsAlive1853);
            int wantSt = Mathf.FloorToInt((T.xtEsLifeS1853 - T.xtEsFirstS1853) / T.xtEsPeriodS1853 + 1e-4f) + 1;
            Chk("Earthshaker Totem: " + wantSt + " stomps over its life; End crumble spawns", XtEsAlive1853 == 0 && XtEsStomp1853 == st0 + wantSt && (XtTotArtOk1895() ? XtTotCrumbleDraws1895 > ecr0 : nQEnd >= 1) && ring1 > ring0, "stomps " + st0 + " -> " + XtEsStomp1853 + " end " + nQEnd + " ring " + ring0 + " -> " + ring1);

            Chk("v5e totem hook never drew the old PH pips / rings / segments / discs", XtTotemPhDraws1853 == 0, "ph " + XtTotemPhDraws1853);

            // ----- v5f in-game clips (1080p / 60; full 6 s life + crumble) -----
            // Hero stands to the left of the totem (same staging as the HFX preview) so the body is not hidden under the hero sprite.
            // Crowd is recorded twice: Frozen Hell, then Mortar Hell sand (HFX flagged the terracotta warrior can read pale on sand).
            Log("VISUALS: t1895/t1942u bodies = Hellord Art v4 sprite clips (" + (XtTotArtOk1895() ? "loaded M2/ES-M" : "NOT loaded: " + XtTotArtErr1895) + "); " + (XtTotFx5i1930() ? "v5i.3 heavy chop; " : XtTotFx5g1907() ? "v5g chop; " : "v5f chop; ") + (XtTotFx5j1930() ? "v5j.3 quake; rise + crumble stay v5g; v5f base decal kept." : XtTotFx5g1907() ? "v5g stomp QuakeWave/Crack/Debris, rise + crumble; v5f base decal kept." : "v5f shockwave ring (v5g/v5j off or missing)."));
            void Stage(Vector2 heroOff)
            {
                Home(); _heroPos = O + heroOff; _heroVel37 = Vector2.zero; SnapCamera();
            }
            System.Collections.IEnumerator GoTheme(int slot)
            {
                T.mortarFloor52 = true;
                if (_themeOrder42 == null) PlanRun42();
                _floorIdx = 0; _themeOrder42[0] = slot;
                BuildFloor(); mode = Mode.Play;
                yield return F(4);
                Vector2 lo2 = _heroPos + new Vector2(-200, -200), hi2 = _heroPos + new Vector2(200, 200);
                ClampToRoom(ref lo2, 6); ClampToRoom(ref hi2, 6);
                O = (lo2 + hi2) * 0.5f;
                Log("clip floor " + FloorLabel53(ThemeSlot53, true) + " TileTheme=" + HellordRoom.TileTheme + " Mortar52=" + Mortar52 + " centre " + O);
            }
            void Crowd()
            {
                for (int k = 0; k < 10; k++) { float ang = k * 0.62f; Put(O + new Vector2(Mathf.Cos(ang) * 2.4f, Mathf.Sin(ang) * 1.4f)); }
            }
            System.Action PlantCrowd = () => { // t1868: shared limit; Twin Idols on the Warrior lets both stand
                hw.sup.Clear(); hw.level = 2; hw.AddSupport(SupportId.TwinIdols); hw.supLvl[(int)SupportId.TwinIdols] = SkillInst.MaxSupLevel;
                XtPlantTotemAt1853(es, SkillDamage(es), 1, O + new Vector2(0.15f, 0.1f));
                XtPlantTotemAt1853(hw, SkillDamage(hw), 0, O + new Vector2(-1.6f, 0.2f));
            };
            Vector2 heroL = new Vector2(-3.4f, 0f);

            yield return GoTheme(1); // Frozen Hell
            ClearAll(); skills.Clear(); skills.Add(hw); SetHeroLayers(); Stage(heroL);
            Put(O + new Vector2(1.8f, 0.3f)); Put(O + new Vector2(-1.1f, 1.1f)); Put(O + new Vector2(0.9f, -1.2f)); Put(O + new Vector2(2.2f, 1.2f));
            yield return Clip("headless_warrior_totem_v4body", 420, 46, 8, () => { XtPlantTotemAt1853(hw, SkillDamage(hw), 0, O); });

            ClearAll(); skills.Clear(); skills.Add(es); SetHeroLayers(); Stage(heroL);
            Put(O + new Vector2(1.6f, 0.3f)); Put(O + new Vector2(-1.2f, 0.9f)); Put(O + new Vector2(0.6f, -1.2f)); Put(O + new Vector2(2.2f, 1.1f)); Put(O + new Vector2(-0.8f, -1.0f));
            yield return Clip("earthshaker_totem_v4body", 420, 106, 8, () => { XtPlantTotemAt1853(es, SkillDamage(es), 1, O); });

            ClearAll(); hw.level = 3; skills.Clear(); skills.Add(hw); skills.Add(es); SetHeroLayers(); Stage(heroL);
            Crowd();
            yield return Clip("totems_crowd_twinidols_warrior_earthshaker_frozenhell", 420, 106, 8, PlantCrowd);

            yield return GoTheme(3); // Mortar Hell sand
            ClearAll(); hw.level = 3; skills.Clear(); skills.Add(hw); skills.Add(es); SetHeroLayers(); Stage(heroL);
            Crowd();
            yield return Clip("totems_crowd_twinidols_warrior_earthshaker_mortarhell", 420, 106, 8, PlantCrowd);
            hw.level = 1; hw.sup.Clear();

            XtProbeOn1838 = false; Manual716 = man0;
            Log("exception: " + (ex ?? "none"));
            Log("RESULT pass " + pass + " fail " + fail + (fail == 0 && ex == null ? " PASS" : " FAIL"));
            System.IO.File.WriteAllText(dir + "/report.txt", rep.ToString());
            yield return null;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(fail == 0 && ex == null ? 0 : 1);
#else
            Application.Quit(fail == 0 && ex == null ? 0 : 1);
#endif
        }
    }
}
