using System.Collections.Generic;
using UnityEngine;

namespace Hellord
{
    // t1868: 1920x1080 Play-mode verification of the PoE 2 support batch (14): each support's effect, its numbers (from HellordTuning),
    // tag gating (HData.Fits, by tag only), exclusions / categories / conflicts, test-menu SUPPORTS tab, and card / icon screenshots.
    // Flag: -supportPlaytest1868 (HellordMenu.RunSupportPlaytest1868). Time.captureFramerate = 60.
    // Writes /workspace/tmp/hellord_supports/playtest/report.txt and shots in the same folder.
    public partial class HellordGame
    {
        System.Collections.IEnumerator SupportPlaytestCo1868()
        {
            const string dir = "/workspace/tmp/hellord_supports/playtest";
            var rep = new System.Text.StringBuilder(); int pass = 0, fail = 0; string ex = null;
            void Log(string m) { Debug.Log("[t1868] " + m); rep.AppendLine(m); }
            void Chk(string name, bool ok, string info) { if (ok) pass++; else fail++; Log((ok ? "PASS " : "FAIL ") + name + " | " + info); }
            Application.logMessageReceived += (c, st, ty) => { if (ty == LogType.Exception && ex == null && (st == null || !st.Contains("UnityEditor."))) ex = c + " @ " + st; };
            yield return null;
#if UNITY_EDITOR
            try
            {
                var t = System.Type.GetType("Hellord.EditorTools.HellordMenu, Hellord.Editor");
                t?.GetMethod("ForceGameView1920x1080_1808", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)?.Invoke(null, null);
            }
            catch (System.Exception e) { Debug.LogWarning("[t1868] ForceGameView invoke failed: " + e.Message); }
            for (int g = 0; g < 8; g++) yield return null;
#endif
            System.IO.Directory.CreateDirectory(dir);
            Log("screen " + Screen.width + "x" + Screen.height);
            Time.captureFramerate = 60; bool man0 = Manual716; Manual716 = true; // skills only fire when the test casts them
            var T = HellordTuning.I; T.xtFxHitStop1838 = false;
            T.kit1618 = true; T.xtKit1838 = true; T.kitAnyPact1618 = false; T.kitSlotOverride1639 = false; T.kitBar1641 = true;
            PreloadStop1675();
            if (_unlock51 != null) for (int p = 0; p < _unlock51.Length; p++) _unlock51[p] = 0;
            _souls51 = 0; _sigils51 = 0; _pactPath51 = 3; _pactSel51 = 3; _pactSealed51 = true;
            ResetRun();
            _pactPath51 = 3; _pactSel51 = 3; _pactSealed51 = true; PactApply51();
            PreloadStop1675();
            pendingLevels = 0; mode = Mode.Play; _tmOpen = false; crit = 0f;
            XtTotemDefs1853();
            SkillInst Mk(SkillId id, int lv = 3) => new SkillInst { def = HData.Skill(id), level = lv };
            void Sock(SkillInst s, SupportId id, int lv) { s.AddSupport(id); s.supLvl[(int)id] = lv; }
            void Clr(SkillInst s) { s.sup.Clear(); for (int i = 0; i < s.supLvl.Length; i++) s.supLvl[i] = 0; }
            Vector2 lo = _heroPos + new Vector2(-200, -200), hi = _heroPos + new Vector2(200, 200); ClampToRoom(ref lo, 6); ClampToRoom(ref hi, 6);
            Vector2 O = (lo + hi) * 0.5f;
            var placed = new List<Enemy>();
            void ClearAll() { foreach (var e in _en) if (e != null && e.alive) { e.alive = false; e.sr.gameObject.SetActive(false); } placed.Clear(); _blasts.Clear(); ClearXtTotems1853(); ClearXtFx1838(); ClearSupports1868(); foreach (var p in _pr) p.alive = false; }
            Enemy Put(Vector2 p, EType t = EType.Imp, bool grid = true) { var e = SpawnEnemyAt(t, p); if (e == null) return null; e.pos = p; e.dmg = 0f; e.speed = 0.0001f; e.hp = e.maxHp = 1e5f; e.elite = false; placed.Add(e); if (grid) RebuildGrid(); return e; }
            void Home() { _heroPos = O; _heroVel37 = Vector2.zero; _dashT49 = 0f; _dashCd49 = 0f; hp = maxHp; _iframe = 0f; SnapCamera(); }
            System.Collections.IEnumerator F(int n)
            {
                for (int i = 0; i < n; i++)
                {
                    pendingLevels = 0; if (mode != Mode.Play && mode != Mode.Dead) mode = Mode.Play;
                    foreach (var s in skills) s.cd = 999f;
                    foreach (var e in _en) if (e != null && e.alive && !placed.Contains(e)) { e.alive = false; e.sr.gameObject.SetActive(false); }
                    yield return null;
                }
            }
            bool Near(float a, float b, float tol = 0.02f) => Mathf.Abs(a - b) <= tol * Mathf.Max(1f, Mathf.Abs(b));
            float HitDelta(Enemy e, float dmg, SkillInst s) { e.burnT = e.bleedT = e.chillT = e.shockT = e.freezeT = 0f; e.chillHits = 0; float h0 = e.hp; Hit(e, dmg, s, Vector2.zero); return h0 - e.hp; }

            // ===================== 1) table / copy / numbers =====================
            var ids = new[] { SupportId.TwinIdols, SupportId.WarDrum, SupportId.SecondChop, SupportId.ConcentratedWrath, SupportId.SwiftAffliction, SupportId.SecondWind, SupportId.ElementalPurity, SupportId.Brutality, SupportId.NovaVolley, SupportId.Aftershock, SupportId.FeedingFrenzy, SupportId.CorpsePyre, SupportId.HeightenedCurse, SupportId.FesteringWounds };
            { int ok = 0; var miss = new List<string>();
              foreach (var id in ids) { var sd = HData.Support(id); bool g = sd != null && sd.id == id && HData.Offered1654(sd) && CardCopyA1825.Support.ContainsKey(id) && CardCopyD1831.Support.ContainsKey(id) && sd.metric1651 != SupMetric1651.None && !string.IsNullOrEmpty(sd.category); if (g) ok++; else miss.Add(id.ToString()); }
              Chk("all 14 supports are in the table, offered, have a category and card copy A + D", ok == 14 && HData.Supports.Length == 35, ok + "/14, table " + HData.Supports.Length + (miss.Count > 0 ? " miss " + string.Join(",", miss) : ""));
              var errs = new List<string>(); var ctx = new CardCtx1825();
              foreach (var id in ids) for (int l = 1; l <= SkillInst.MaxSupLevel; l++) { ctx.L = l; CardEval1825.Lines(CardCopyA1825.Support[id], "SDFXU", ctx, errs); CardEval1825.Lines(CardCopyD1831.Support[id], "HRFX", ctx, errs); }
              Chk("every card token resolves to a HellordTuning field (no unknown names)", errs.Count == 0, errs.Count == 0 ? "ok" : string.Join(" ; ", errs.GetRange(0, Mathf.Min(5, errs.Count))));
              Chk("STag widened to long: Totem = bit 31, Slam = bit 32, LifeCost = bit 33, no collisions", (long)STag.Totem == (1L << 31) && (long)STag.Slam == (1L << 32) && (long)STag.LifeCost == (1L << 33) && (STag.Totem & STag.Any) == 0 && System.Enum.GetUnderlyingType(typeof(STag)) == typeof(long), "Totem " + (long)STag.Totem + " Slam " + (long)STag.Slam + " LifeCost " + (long)STag.LifeCost);
              Chk("tag wiring: Strike on Headsman's Chop / Blood Whip / Frost Cleave / Warrior Totem; Slam on Earth-Splitting Slam / Earthshaker Leap / Heaven-Cleaver / Earthshaker Totem; LifeCost on Blood Rite / Mountain-Splitter",
                  (HData.Skill(SkillId.HeadsmansChop).tags & STag.Strike) != 0 && (HData.Skill(SkillId.BloodWhip).tags & STag.Strike) != 0 && (HData.Skill(SkillId.FrostCleave).tags & STag.Strike) != 0 && (HData.Skill(SkillId.HeadlessWarriorTotem).tags & STag.Strike) != 0
                  && (HData.Skill(SkillId.EarthSplittingSlam).tags & STag.Slam) != 0 && (HData.Skill(SkillId.XtEarthshakerLeap).tags & STag.Slam) != 0 && (HData.Skill(SkillId.XtHeavenCleaver).tags & STag.Slam) != 0 && (HData.Skill(SkillId.EarthshakerTotem).tags & STag.Slam) != 0
                  && (HData.Skill(SkillId.XtBloodRite).tags & STag.LifeCost) != 0 && (HData.Skill(SkillId.XtMountainSplitter).tags & STag.LifeCost) != 0
                  && (HData.Skill(SkillId.HeadlessWarriorTotem).tags & STag.Duration) != 0 && (HData.Skill(SkillId.EarthshakerTotem).tags & STag.Duration) != 0, "");
              Chk("Bigger Area card text matches supAreaMul", HData.SupportCardDesc(HData.Support(SupportId.BiggerArea)).Contains("+" + Mathf.RoundToInt((T.supAreaMul[0] - 1f) * 100f) + "%") && HData.Support(SupportId.BiggerArea).desc.Contains(Mathf.RoundToInt((T.supAreaMul[0] - 1f) * 100f) + "%"), HData.Support(SupportId.BiggerArea).desc);
            }
            // numbers: the socketed stat equals the tuning array at every level
            { var bad = new List<string>();
              void Num(SkillId sk, SupportId id, SStat1651 st, System.Func<int, float> want) { for (int l = 1; l <= 3; l++) { var s = Mk(sk); Sock(s, id, l); float v = s.Stat(st), w = want(l); if (!Near(v, w, 0.001f)) bad.Add(id + " " + st + " L" + l + " " + v + " vs " + w); } }
              Num(SkillId.HeadlessWarriorTotem, SupportId.TwinIdols, SStat1651.TotemLimit, l => HData.At(T.supTwinLimit1868, l)); Num(SkillId.HeadlessWarriorTotem, SupportId.TwinIdols, SStat1651.DurMul, l => HData.At(T.supTwinDur1868, l));
              Num(SkillId.HeadlessWarriorTotem, SupportId.WarDrum, SStat1651.TotemRateMul, l => HData.At(T.supDrumRate1868, l)); Num(SkillId.HeadlessWarriorTotem, SupportId.WarDrum, SStat1651.DurMul, l => HData.At(T.supDrumDur1868, l));
              Num(SkillId.HeadsmansChop, SupportId.SecondChop, SStat1651.StrikeExtra, l => HData.At(T.supChopExtra1868, l)); Num(SkillId.HeadsmansChop, SupportId.SecondChop, SStat1651.StrikeDmg, l => HData.At(T.supChopDmg1868, l));
              Num(SkillId.Fireball, SupportId.ConcentratedWrath, SStat1651.DmgMul, l => HData.At(T.supConcDmg1868, l)); Num(SkillId.Fireball, SupportId.ConcentratedWrath, SStat1651.AreaMul, l => HData.At(T.supConcArea1868, l));
              Num(SkillId.CurseRune, SupportId.SwiftAffliction, SStat1651.DmgMul, l => HData.At(T.supSwiftDmg1868, l)); Num(SkillId.CurseRune, SupportId.SwiftAffliction, SStat1651.DurMul, l => HData.At(T.supSwiftDur1868, l));
              Num(SkillId.XtEarthshakerLeap, SupportId.SecondWind, SStat1651.Charges, l => HData.At(T.supWindCharges1868, l)); Num(SkillId.XtEarthshakerLeap, SupportId.SecondWind, SStat1651.CdMul, l => HData.At(T.supWindCd1868, l)); Num(SkillId.XtEarthshakerLeap, SupportId.SecondWind, SStat1651.ChargeHeal, l => HData.At(T.supWindHeal1868, l));
              Num(SkillId.Fireball, SupportId.ElementalPurity, SStat1651.DmgMul, l => HData.At(T.supPurityDmg1868, l)); Num(SkillId.HeadsmansChop, SupportId.Brutality, SStat1651.DmgMul, l => HData.At(T.supBrutalDmg1868, l));
              Num(SkillId.Fireball, SupportId.NovaVolley, SStat1651.ProjExtra, l => HData.At(T.supNovaExtra1868, l)); Num(SkillId.Fireball, SupportId.NovaVolley, SStat1651.DmgMul, l => HData.At(T.supNovaDmg1868, l));
              Num(SkillId.EarthSplittingSlam, SupportId.Aftershock, SStat1651.AftershockChance, l => HData.At(T.supShockChance1868, l)); Num(SkillId.EarthSplittingSlam, SupportId.Aftershock, SStat1651.AftershockDmg, l => HData.At(T.supShockDmg1868, l));
              Num(SkillId.SkeletonWarriors, SupportId.FeedingFrenzy, SStat1651.MinionDmgMul, l => HData.At(T.supFrenzyDmg1868, l)); Num(SkillId.SkeletonWarriors, SupportId.FeedingFrenzy, SStat1651.MinionTakenMul, l => HData.At(T.supFrenzyTaken1868, l));
              Num(SkillId.SkeletonWarriors, SupportId.CorpsePyre, SStat1651.PyreFrac, l => HData.At(T.supPyreFrac1868, l)); Num(SkillId.SkeletonWarriors, SupportId.CorpsePyre, SStat1651.PyreR, l => HData.At(T.supPyreR1868, l));
              Num(SkillId.CurseRune, SupportId.HeightenedCurse, SStat1651.CurseMul, l => HData.At(T.supCurseMul1868, l));
              Num(SkillId.Fireball, SupportId.FesteringWounds, SStat1651.AilMul, l => HData.At(T.supFesterAil1868, l)); Num(SkillId.Fireball, SupportId.FesteringWounds, SStat1651.HitOnlyMul, l => HData.At(T.supFesterHit1868, l));
              Chk("numbers: every socketed stat equals its HellordTuning array at Lv1 / Lv2 / Lv3 (report values: Twin 0.50-0.60, Drum 0.85-0.75, Chop +1/+2/+2 x0.70-0.85, Wrath 1.30-1.40 / 0.75-0.80, Swift 1.25-1.35 / 0.80-0.85, Wind 2 / 1.80-1.60, Purity / Brutality 1.25-1.35, Nova +2-+4 x0.60-0.70, Aftershock 25-35% x0.65-0.75, Frenzy 1.25-1.35 / 1.20-1.10, Pyre 25-35% r1.5-2.0, Curse 1.20-1.30, Festering 1.75-2.00 / 0.75-0.70)", bad.Count == 0, bad.Count == 0 ? "ok" : string.Join(" ; ", bad));
              bool rv = Near(T.supTwinDur1868[0], 0.5f) && Near(T.supDrumRate1868[2], 0.75f) && T.supChopExtra1868[0] == 1 && T.supChopExtra1868[2] == 2 && Near(T.supChopDmg1868[2], 0.85f) && Near(T.supConcDmg1868[0], 1.3f) && Near(T.supConcArea1868[0], 0.75f) && Near(T.supSwiftDur1868[0], 0.8f) && T.supWindCharges1868[0] == 2 && Near(T.supWindCd1868[0], 1.8f) && Near(T.supWindHeal1868[2], 0.005f) && T.supNovaExtra1868[2] == 4 && Near(T.supNovaDmg1868[0], 0.6f) && Near(T.supShockChance1868[0], 0.25f) && Near(T.supShockDelayS1868, 0.3f) && Near(T.supFrenzyTaken1868[0], 1.2f) && Near(T.supPyreR1868[2], 2f) && Near(T.supCurseMul1868[2], 1.3f) && Near(T.supFesterAil1868[0], 1.75f) && Near(T.supFesterHit1868[2], 0.7f) && Near(T.supChopRadiusU1868, 2.5f);
              Chk("tuning defaults are the report's numbers", rv, "");
            }

            // ===================== 2) tag gating (Fits = tags only) and exclusions =====================
            { var bad = new List<string>();
              void Fit(SupportId id, bool want, params SkillId[] sk) { foreach (var k in sk) if (HData.Fits(HData.Support(id), HData.Skill(k)) != want) bad.Add(id + (want ? " should fit " : " must not fit ") + k); }
              SkillDef Syn(STag t) => new SkillDef { id = SkillId.Fireball, name = "Synthetic", tags = t };
              Fit(SupportId.TwinIdols, true, SkillId.HeadlessWarriorTotem, SkillId.EarthshakerTotem); Fit(SupportId.TwinIdols, false, SkillId.Fireball, SkillId.EarthSplittingSlam);
              if (HData.Fits(HData.Support(SupportId.TwinIdols), Syn(STag.Totem | STag.Hit))) bad.Add("TwinIdols fits a Totem without Duration");
              Fit(SupportId.WarDrum, true, SkillId.HeadlessWarriorTotem, SkillId.EarthshakerTotem); Fit(SupportId.WarDrum, false, SkillId.FrostCleave, SkillId.Hydra);
              Fit(SupportId.SecondChop, true, SkillId.HeadlessWarriorTotem, SkillId.HeadsmansChop, SkillId.BloodWhip, SkillId.FrostCleave); Fit(SupportId.SecondChop, false, SkillId.EarthSplittingSlam, SkillId.Fireball, SkillId.SkeletonWarriors);
              if (HData.Fits(HData.Support(SupportId.SecondChop), Syn(STag.Strike | STag.Hit | STag.Minion))) bad.Add("SecondChop fits a Minion strike");
              Fit(SupportId.ConcentratedWrath, true, SkillId.Fireball, SkillId.EarthshakerTotem, SkillId.EarthSplittingSlam); Fit(SupportId.ConcentratedWrath, false, SkillId.ZkFlammability, SkillId.HeadlessWarriorTotem);
              Fit(SupportId.SwiftAffliction, true, SkillId.CurseRune, SkillId.HeadlessWarriorTotem, SkillId.EarthshakerTotem); Fit(SupportId.SwiftAffliction, false, SkillId.ZkFlammability, SkillId.Fireball);
              Fit(SupportId.SecondWind, true, SkillId.XtEarthshakerLeap, SkillId.XtSunderingCurse, SkillId.ZkBackdraft); Fit(SupportId.SecondWind, false, SkillId.XtHeavenCleaver, SkillId.Fireball, SkillId.HeadlessWarriorTotem);
              Fit(SupportId.ElementalPurity, true, SkillId.Fireball, SkillId.FrostCleave, SkillId.ChainLightning); Fit(SupportId.ElementalPurity, false, SkillId.HeadlessWarriorTotem, SkillId.ZkFlammability);
              Fit(SupportId.Brutality, true, SkillId.HeadlessWarriorTotem, SkillId.HeadsmansChop, SkillId.EarthSplittingSlam); Fit(SupportId.Brutality, false, SkillId.Fireball, SkillId.XtSunderingCurse);
              Fit(SupportId.NovaVolley, true, SkillId.Fireball, SkillId.SparkSpray, SkillId.TwinAxeThrow); Fit(SupportId.NovaVolley, false, SkillId.SkeletonArchers, SkillId.NkSkeletalMage, SkillId.FrostCleave);
              Fit(SupportId.Aftershock, true, SkillId.EarthSplittingSlam, SkillId.EarthshakerTotem, SkillId.XtEarthshakerLeap); Fit(SupportId.Aftershock, false, SkillId.XtHeavenCleaver, SkillId.HeadsmansChop, SkillId.Fireball);
              Fit(SupportId.FeedingFrenzy, true, SkillId.SkeletonWarriors, SkillId.SkeletonArchers, SkillId.NkSkeletalMage); Fit(SupportId.FeedingFrenzy, false, SkillId.Fireball, SkillId.HeadlessWarriorTotem);
              Fit(SupportId.CorpsePyre, true, SkillId.SkeletonWarriors, SkillId.SkeletonArchers); Fit(SupportId.CorpsePyre, false, SkillId.Fireball);
              Fit(SupportId.HeightenedCurse, true, SkillId.CurseRune, SkillId.NkDecrepify, SkillId.XtSunderingCurse, SkillId.ZkFlammability, SkillId.LzConductivity, SkillId.GgHypothermia); Fit(SupportId.HeightenedCurse, false, SkillId.Fireball, SkillId.XtMarkOfTheHeadsman);
              Fit(SupportId.FesteringWounds, true, SkillId.Fireball, SkillId.HeadsmansChop, SkillId.HeadlessWarriorTotem); Fit(SupportId.FesteringWounds, false, SkillId.ZkFlammability, SkillId.XtBerserkerFury);
              Fit(SupportId.Echo, false, SkillId.HeadlessWarriorTotem, SkillId.EarthshakerTotem); Fit(SupportId.Echo, true, SkillId.EarthSplittingSlam);
              Chk("tag gating: every support fits exactly the tagged skills (by tag, never by skill id)", bad.Count == 0, bad.Count == 0 ? "ok" : string.Join(" ; ", bad));
              var src = System.IO.File.Exists(Application.dataPath + "/Hellord/Scripts/Runtime/HellordData.cs") ? System.IO.File.ReadAllText(Application.dataPath + "/Hellord/Scripts/Runtime/HellordData.cs") : "";
              int a = src.IndexOf("// ---- t1868: PoE 2 batch"), b = a >= 0 ? src.IndexOf("};", a) : -1; string block = a >= 0 && b > a ? src.Substring(a, b - a) : "";
              Chk("the 14 support definitions name no skill id (no when = predicate, tags only)", block.Length > 0 && !block.Contains("SkillId.") && !block.Contains("when ="), "block " + block.Length + " chars");
            }
            { var bad = new List<string>();
              void No(SkillId sk, SupportId first, SupportId then, string why) { var s = Mk(sk, 4); Sock(s, first, 1); string w = s.CanSocket(HData.Support(then)); if (w == null) bad.Add(then + " socketed next to " + first + " on " + sk + " (" + why + ")"); else Log("  refused as expected: " + w); }
              No(SkillId.Fireball, SupportId.BiggerArea, SupportId.ConcentratedWrath, "Area category");
              No(SkillId.Fireball, SupportId.ConcentratedWrath, SupportId.BiggerArea, "Area category");
              No(SkillId.CurseRune, SupportId.Duration, SupportId.SwiftAffliction, "Duration category");
              No(SkillId.EarthSplittingSlam, SupportId.Echo, SupportId.Aftershock, "Repeat category");
              No(SkillId.EarthSplittingSlam, SupportId.Aftershock, SupportId.Echo, "Repeat category");
              No(SkillId.Fireball, SupportId.ElementalPurity, SupportId.Burn, "Purity stops Burn");
              No(SkillId.Fireball, SupportId.Burn, SupportId.ElementalPurity, "Purity stops Burn");
              No(SkillId.FrostCleave, SupportId.ElementalPurity, SupportId.Chill, "Purity stops Chill");
              No(SkillId.HeadsmansChop, SupportId.Brutality, SupportId.Shock, "Brutality stops Shock");
              No(SkillId.GgToppledPillar, SupportId.ElementalPurity, SupportId.Brutality, "opposite focus");
              No(SkillId.GgToppledPillar, SupportId.Brutality, SupportId.ElementalPurity, "opposite focus");
              No(SkillId.HeadlessWarriorTotem, SupportId.Duration, SupportId.SwiftAffliction, "Duration category on a totem");
              { var s = Mk(SkillId.HeadsmansChop, 4); Sock(s, SupportId.Brutality, 1); if (s.CanSocket(HData.Support(SupportId.Bleed)) != null) bad.Add("Brutality blocked Bleed (only elemental ailments are blocked)"); }
              { var s = Mk(SkillId.Fireball, 4); Sock(s, SupportId.FesteringWounds, 1); if (s.CanSocket(HData.Support(SupportId.Burn)) != null) bad.Add("Festering blocked Burn"); }
              Chk("exclusions: shared categories (Area / Duration / Repeat), Purity / Brutality vs Burn / Chill / Shock and each other", bad.Count == 0, bad.Count == 0 ? "ok" : string.Join(" ; ", bad));
            }

            // ===================== 2b) enemy grid root cause (t1874) =====================
            {   // the t1868 hang: _head / _next used to start zero-filled, so before the first RebuildGrid every bucket head was slot 0 and _next[0] == 0 (a self-loop).
                var hNew = NewGrid1874(Buckets); var nNew = NewGrid1874(maxEnemies); bool allNeg = true; foreach (var v in hNew) if (v != -1) allNeg = false; foreach (var v in nNew) if (v != -1) allNeg = false;
                Chk("enemy grid starts empty (-1), not zero-filled", allNeg && hNew.Length == Buckets && nNew.Length == maxEnemies, "heads " + hNew.Length + " next " + nNew.Length);
                var hs = (int[])_head.Clone(); var ns = (int[])_next.Clone(); var q = new List<int>();
                for (int b = 0; b < _head.Length; b++) _head[b] = 0; for (int i = 0; i < _next.Length; i++) _next[i] = 0; // the old never-built state
                int d0 = AtGridDiag1874; Query(O, 3.5f, q); bool caught = AtGridDiag1874 == d0 + 1 && (GridDiagMsg1874 ?? "").Contains("chain");
                System.Array.Copy(hs, _head, hs.Length); System.Array.Copy(ns, _next, ns.Length);
                Chk("root cause reproduced: the old zero-filled grid makes Query loop on slot 0 (now caught by the guard instead of hanging)", caught, GridDiagMsg1874 ?? "no diag");
                for (int i = 0; i < _head.Length; i++) _head[i] = -1; for (int i = 0; i < _next.Length; i++) _next[i] = -1; int d1 = AtGridDiag1874; Query(O, 3.5f, q);
                Chk("a never-built grid (-1) is simply empty: Query returns at once, no diag", q.Count == 0 && AtGridDiag1874 == d1, "found " + q.Count);
                ClearAll(); var g1 = Put(O + new Vector2(2f, 0f), EType.Imp, false); int d2 = AtGridDiag1874; Query(g1.pos, 1f, q); bool staleOk = AtGridDiag1874 == d2;
                RebuildGrid(); Query(g1.pos, 1f, q);
                Chk("stale grid (spawned after the last rebuild): no hang; found after RebuildGrid", staleOk && q.Contains(g1.id), "after rebuild " + q.Count);
                ClearAll();
            }

            // ===================== 3) effects in play =====================
            ClearAll(); Home();
            // --- stat supports: damage / area / duration multipliers on the live helpers
            { var a = Mk(SkillId.Fireball); var b = Mk(SkillId.Fireball); Sock(b, SupportId.ConcentratedWrath, 1);
              Chk("Concentrated Wrath Lv1: More() x1.30, AreaMul x0.75, skill damage x1.30", Near(b.More() / a.More(), 1.3f) && Near(b.AreaMul / a.AreaMul, 0.75f) && Near(SkillDamage(b) / SkillDamage(a), 1.3f), (b.More() / a.More()).ToString("0.###") + " / " + (b.AreaMul / a.AreaMul).ToString("0.###"));
              var c = Mk(SkillId.CurseRune); var d = Mk(SkillId.CurseRune); Sock(d, SupportId.SwiftAffliction, 1);
              Chk("Swift Affliction Lv1: damage x1.25, Dur() x0.80", Near(d.More() / c.More(), 1.25f) && Near(d.Dur(10f), 8f), d.More().ToString("0.###") + " / " + d.Dur(10f).ToString("0.##"));
              var e1 = Mk(SkillId.Fireball); Sock(e1, SupportId.ElementalPurity, 3); var f1 = Mk(SkillId.HeadsmansChop); Sock(f1, SupportId.Brutality, 2);
              Chk("Elemental Purity Lv3 x1.35 / Brutality Lv2 x1.30 damage", Near(e1.More(), 1.35f) && Near(f1.More(), 1.3f), e1.More() + " / " + f1.More());
            }
            // --- Elemental Purity / Brutality: no Burn / Chill / Shock (innate too); Bleed still works
            { var tgt = Put(O + new Vector2(3f, 0f));
              var fb = Mk(SkillId.Fireball); HitDelta(tgt, 10f, fb); bool burnBase = tgt.burnT > 0f;
              Sock(fb, SupportId.ElementalPurity, 1); int blk0 = AtNoElemBlock1868; HitDelta(tgt, 10f, fb); bool burnEP = tgt.burnT > 0f;
              Chk("Elemental Purity: Fireball's innate Burn no longer applies", burnBase && !burnEP && AtNoElemBlock1868 == blk0 + 1, "burn without " + burnBase + " with " + burnEP);
              var syn = new SkillInst { def = new SkillDef { id = SkillId.Fireball, name = "Cold axe (synthetic Physical+Cold, innate Chill)", tags = STag.Physical | STag.Cold | STag.Hit | STag.Melee, innate = Status.Chill, baseDmg = 10, cooldown = 1f }, level = 1 };
              HitDelta(tgt, 10f, syn); bool chillBase = tgt.chillT > 0f; Sock(syn, SupportId.Brutality, 1); HitDelta(tgt, 10f, syn); bool chillBr = tgt.chillT > 0f;
              var hc = Mk(SkillId.HeadsmansChop); Sock(hc, SupportId.Brutality, 1); HitDelta(tgt, 10f, hc); bool bleedBr = tgt.bleedT > 0f;
              Chk("Brutality: a Physical+Cold skill's innate Chill is stripped; Bleed still applies", chillBase && !chillBr && bleedBr, "chill " + chillBase + " -> " + chillBr + ", bleed with Brutality " + bleedBr);
            }
            // --- Festering Wounds: Burn / Bleed x1.75, hit x0.75
            { ClearAll(); var tgt = Put(O + new Vector2(3f, 0f));
              var fb = Mk(SkillId.Fireball); float h0 = HitDelta(tgt, 20f, fb); float bd0 = tgt.burnDps;
              Sock(fb, SupportId.FesteringWounds, 1); float h1 = HitDelta(tgt, 20f, fb); float bd1 = tgt.burnDps;
              var hc = Mk(SkillId.HeadsmansChop); HitDelta(tgt, 20f, hc); float bl0 = tgt.bleedDps; Sock(hc, SupportId.FesteringWounds, 3); HitDelta(tgt, 20f, hc); float bl1 = tgt.bleedDps;
              Chk("Festering Wounds Lv1: Burn x1.75 from the full hit, the hit itself x0.75", bd0 > 0f && Near(bd1 / bd0, 1.75f) && Near(h1 / h0, 0.75f), "burn " + bd0.ToString("0.##") + " -> " + bd1.ToString("0.##") + " hit " + h0.ToString("0.##") + " -> " + h1.ToString("0.##"));
              Chk("Festering Wounds Lv3: Bleed x2.00", bl0 > 0f && Near(bl1 / bl0, 2f), "bleed " + bl0.ToString("0.##") + " -> " + bl1.ToString("0.##"));
            }
            // --- Second Chop: +1 at x0.70 within 2.5 u; dedupe; never chains; Lv3 +2 at x0.85
            { ClearAll(); Vector2 c0 = O + new Vector2(3f, 0f);
              var e0 = Put(c0); var e1 = Put(c0 + new Vector2(1.0f, 0f)); var e2 = Put(c0 + new Vector2(0f, 1.8f)); var e3 = Put(c0 + new Vector2(-4.5f, 0f));
              var hc = Mk(SkillId.HeadsmansChop); Sock(hc, SupportId.SecondChop, 1); int sc0 = AtSecondChop1868;
              float h0 = e0.hp, h1 = e1.hp, h2 = e2.hp, h3 = e3.hp; Hit(e0, 100f, hc, Vector2.zero);
              float d0 = h0 - e0.hp, d1 = h1 - e1.hp, d2 = h2 - e2.hp, d3 = h3 - e3.hp;
              Chk("Second Chop Lv1: one more demon (the nearest within 2.5 u) is struck at x0.70; the far one is not", AtSecondChop1868 == sc0 + 1 && d1 > 0f && Near(d1 / d0, 0.7f) && d2 == 0f && d3 == 0f, "main " + d0.ToString("0.#") + " near " + d1.ToString("0.#") + " (" + (d1 / Mathf.Max(0.01f, d0)).ToString("0.###") + ") second " + d2 + " far " + d3);
              h2 = e2.hp; Hit(e0, 100f, hc, Vector2.zero); d2 = h2 - e2.hp;
              Chk("Second Chop: a demon struck in the last 0.25 s is not picked again (next nearest instead)", d2 > 0f && AtSecondChop1868 == sc0 + 2, "second demon " + d2.ToString("0.#"));
              h1 = e1.hp; h2 = e2.hp; Hit(e0, 100f, hc, Vector2.zero);
              Chk("Second Chop: no double dipping inside the window, and the extra strikes never chain", e1.hp == h1 && e2.hp == h2 && AtSecondChop1868 == sc0 + 2, "chops " + (AtSecondChop1868 - sc0));
              Hit(e0, 100f, hc, Vector2.zero, true); Chk("Second Chop: tick damage never triggers it", AtSecondChop1868 == sc0 + 2, "");
              yield return F(20);
              var h3c = Mk(SkillId.HeadsmansChop); Sock(h3c, SupportId.SecondChop, 3); h1 = e1.hp; h2 = e2.hp; h0 = e0.hp; Hit(e0, 100f, h3c, Vector2.zero); d0 = h0 - e0.hp; d1 = h1 - e1.hp; d2 = h2 - e2.hp;
              Chk("Second Chop Lv3: two more demons at x0.85", d1 > 0f && d2 > 0f && Near(d1 / d0, 0.85f) && Near(d2 / d0, 0.85f), (d1 / d0).ToString("0.###") + " / " + (d2 / d0).ToString("0.###"));
              var hw = Mk(SkillId.HeadlessWarriorTotem, 2); Sock(hw, SupportId.SecondChop, 1); skills.Clear(); skills.Add(hw); SetHeroLayers(); yield return F(20); int sc1 = AtSecondChop1868;
              XtPlantTotemAt1853(hw, SkillDamage(hw), 0, c0 + new Vector2(0.6f, -0.6f)); yield return F(Mathf.RoundToInt(T.xtHwFirstS1853 * 60f) + 3);
              Chk("Second Chop works on the Headless Warrior Totem's chops (Strike tag)", AtSecondChop1868 > sc1, "chops " + (AtSecondChop1868 - sc1));
            }
            // --- Twin Idols / War Drum on the totems
            { ClearAll(); Home(); var hw = Mk(SkillId.HeadlessWarriorTotem, 2); var es = Mk(SkillId.EarthshakerTotem, 2); skills.Clear(); skills.Add(hw); skills.Add(es); SetHeroLayers();
              Sock(hw, SupportId.TwinIdols, 1); XtPlantTotemAt1853(hw, SkillDamage(hw), 0, O + new Vector2(-2f, 0f)); XtPlantTotemAt1853(es, SkillDamage(es), 1, O + new Vector2(2f, 0f)); XtPlantTotemAt1853(hw, SkillDamage(hw), 0, O + new Vector2(0f, 2f));
              float life = -1f; foreach (var o in _xtTotems1853) if (o.kind == 0) life = o.life;
              Chk("Twin Idols Lv1: shared limit 2 (never 3), Warrior life 8 s x0.50 = 4 s", XtTotemCap1853(hw) == 2 && _xtTotems1853.Count == 2 && Near(life, T.xtHwLifeS1853 * 0.5f), "cap " + XtTotemCap1853(hw) + " alive " + _xtTotems1853.Count + " life " + life.ToString("0.##"));
              ClearAll(); Clr(hw); var tgt = Put(O + new Vector2(1.2f, 0f)); XtPlantTotemAt1853(hw, SkillDamage(hw), 0, O); int c0 = XtHwChop1853; float nextBase = _xtTotems1853[0].next;
              ClearAll(); tgt = Put(O + new Vector2(1.2f, 0f)); Sock(hw, SupportId.WarDrum, 1); XtPlantTotemAt1853(hw, SkillDamage(hw), 0, O); float nextWd = _xtTotems1853[0].next, lifeWd = _xtTotems1853[0].life;
              int wait = Mathf.RoundToInt(T.xtHwPeriodS1853 * 0.85f * 60f) + 2; c0 = XtHwChop1853; yield return F(wait); int c1 = XtHwChop1853; yield return F(Mathf.RoundToInt(T.xtHwPeriodS1853 * 0.85f * 60f)); int c2 = XtHwChop1853;
              Chk("War Drum Lv1: chop interval 0.7 s x0.85 (first chop at xtHwFirstS x0.85), life x0.85", Near(nextWd, nextBase * 0.85f) && c1 == c0 + 1 && c2 == c0 + 2 && Near(lifeWd, T.xtHwLifeS1853 * 0.85f) && wait < Mathf.RoundToInt(T.xtHwPeriodS1853 * 60f), "first " + nextBase.ToString("0.###") + " -> " + nextWd.ToString("0.###") + " chops " + (c1 - c0) + "," + (c2 - c0) + " life " + lifeWd.ToString("0.##"));
              ClearAll(); Clr(es); Sock(es, SupportId.WarDrum, 3); XtPlantTotemAt1853(es, SkillDamage(es), 1, O);
              Chk("War Drum Lv3 on Earthshaker: first stomp xtEsFirstS x0.75, life 10 s x0.90", Near(_xtTotems1853[0].next, T.xtEsFirstS1853 * 0.75f) && Near(_xtTotems1853[0].life, T.xtEsLifeS1853 * 0.9f), _xtTotems1853[0].next.ToString("0.###") + " / " + _xtTotems1853[0].life.ToString("0.##"));
              Clr(hw); Clr(es);
            }
            // --- Aftershock: chance, delay, same spot, damage x0.65; Earthshaker Totem stomp + Earth-Splitting Slam
            { ClearAll(); Home(); var es = Mk(SkillId.EarthshakerTotem, 2); skills.Clear(); skills.Add(es); SetHeroLayers(); Sock(es, SupportId.Aftershock, 1);
              ForceAftershock1868 = false; int wins = 0, N = 4000; for (int i = 0; i < N; i++) if (AftershockWins1868(es)) wins++; float rate = wins / (float)N;
              Chk("Aftershock Lv1: about 25% of slams roll an aftershock", Mathf.Abs(rate - 0.25f) < 0.03f, "rate " + rate.ToString("0.###") + " over " + N);
              ForceAftershock1868 = true; Vector2 et = O + new Vector2(1.5f, 0f); var ein = Put(et + new Vector2(1.2f, 0f)); ein.elite = true; /* no knock-back: stays in the ring */
              XtPlantTotemAt1853(es, SkillDamage(es), 1, et); yield return F(Mathf.RoundToInt(T.xtEsFirstS1853 * 60f) + 2);
              float hA = ein.hp; float d1 = ein.maxHp - hA; int f0 = AtAftershockFire1868, h0 = AtAftershockHit1868;
              yield return F(Mathf.RoundToInt(T.supShockDelayS1868 * 60f) - 4); bool early = AtAftershockFire1868 == f0;
              yield return F(8); float d2 = hA - ein.hp;
              Chk("Aftershock on Earthshaker Totem: lands 0.3 s after the stomp on the same ring at x0.65", early && AtAftershockFire1868 == f0 + 1 && AtAftershockHit1868 > h0 && Near(d2 / d1, 0.65f, 0.03f), "stomp " + d1.ToString("0.#") + " aftershock " + d2.ToString("0.#") + " (" + (d2 / Mathf.Max(0.01f, d1)).ToString("0.###") + ") early-safe " + early);
              ClearAll(); Home(); var sl = Mk(SkillId.EarthSplittingSlam, 2); skills.Clear(); skills.Add(sl); SetHeroLayers(); Sock(sl, SupportId.Aftershock, 2);
              for (int k = 0; k < 12; k++) { float ang = k * Mathf.PI / 6f; for (int r = 1; r <= 3; r++) { var q = Put(O + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (1.2f * r)); if (q != null) q.elite = true; } }
              int sf0 = AtAftershockFire1868, sh0 = AtAftershockHit1868; CastEarthSlam1567(sl, SkillDamage(sl)); yield return F(Mathf.RoundToInt(T.supShockDelayS1868 * 60f) + 4);
              Chk("Aftershock on Earth-Splitting Slam: the fissure repeats after 0.3 s and hits demons on it", AtAftershockFire1868 == sf0 + 1 && AtAftershockHit1868 > sh0, "fires " + (AtAftershockFire1868 - sf0) + " hits " + (AtAftershockHit1868 - sh0));
              var noA = Mk(SkillId.EarthSplittingSlam, 2); skills.Clear(); skills.Add(noA); int sf1 = AtAftershockFire1868, roll1 = AtAftershockRoll1868; CastEarthSlam1567(noA, SkillDamage(noA)); yield return F(25);
              Chk("no Aftershock support = no roll, no repeat", AtAftershockFire1868 == sf1 && AtAftershockRoll1868 == roll1, "");
              ForceAftershock1868 = false;
            }
            // --- Nova Volley: +2 projectiles in an even ring, damage x0.60
            { ClearAll(); Home(); var fb = Mk(SkillId.Fireball, 1); skills.Clear(); skills.Add(fb); SetHeroLayers(); Put(O + new Vector2(4f, 0.5f));
              int baseN = HData.At(T.fbProjectiles, 1) + PCount49; Sock(fb, SupportId.NovaVolley, 1); foreach (var p in _pr) p.alive = false;
              int nr0 = AtNovaRing1868; Cast(fb, 1f); var vs = new List<float>(); float pd = 0f; foreach (var p in _pr) if (p.alive && p.s == fb) { vs.Add(Mathf.Atan2(p.vel.y, p.vel.x) * Mathf.Rad2Deg); pd = p.dmg; }
              vs.Sort(); bool even = vs.Count >= 3; for (int i = 0; i < vs.Count && even; i++) { float g = (i + 1 < vs.Count ? vs[i + 1] : vs[0] + 360f) - vs[i]; if (Mathf.Abs(g - 360f / vs.Count) > 2f) even = false; }
              Chk("Nova Volley Lv1 on Fireball: base + 2 projectiles spread evenly over 360 deg, damage x0.60", vs.Count == baseN + 2 && even && AtNovaRing1868 == nr0 + 1 && Near(pd / (SkillDamage(fb) / 0.6f), 0.6f), "projectiles " + vs.Count + " (base " + baseN + ") angles " + string.Join(",", vs.ConvertAll(a => a.ToString("0"))) + " dmg " + pd.ToString("0.##"));
              var sp = Mk(SkillId.SparkSpray); Sock(sp, SupportId.NovaVolley, 2); Chk("Nova Volley heading helper: ring on any projectile skill (NovaDeg / NovaDir)", Near(NovaDeg1868(sp, 1, 4, 5f), 90f) && Near(NovaDeg1868(sp, 3, 4, 5f), 270f) && Near(NovaDeg1868(Mk(SkillId.SparkSpray), 1, 4, 5f), 5f), "");
              foreach (var p in _pr) p.alive = false;
            }
            // --- Feeding Frenzy / Corpse Pyre
            { ClearAll(); Home(); var sw = Mk(SkillId.SkeletonWarriors, 1); skills.Clear(); skills.Add(sw); SetHeroLayers(); yield return F(5);
              float m0 = NDmg536(0), t0 = MinionTaken1868(0); Sock(sw, SupportId.FeedingFrenzy, 1); float m1 = NDmg536(0), t1 = MinionTaken1868(0);
              Chk("Feeding Frenzy Lv1: minion damage x1.25, minions take x1.20", Near(m1 / m0, 1.25f) && Near(t0, 1f) && Near(t1, 1.2f), "dmg " + m0.ToString("0.##") + " -> " + m1.ToString("0.##") + " taken " + t1);
              Clr(sw); Sock(sw, SupportId.CorpsePyre, 1); var near = Put(O + new Vector2(3f + 1.0f, 0f)); var far = Put(O + new Vector2(3f + 2.6f, 0f));
              float hn = near.hp, hf = far.hp; int py0 = AtPyre1868; CorpsePyre1868(O + new Vector2(3f, 0f), 0, 100f);
              Chk("Corpse Pyre Lv1: a fallen minion (100 max life) blasts 25 Fire in r 1.5 and burns", AtPyre1868 == py0 + 1 && Near(hn - near.hp, 25f) && near.burnT > 0f && far.hp == hf, "near " + (hn - near.hp).ToString("0.#") + " burn " + near.burnT.ToString("0.##") + " far " + (hf - far.hp));
              int py1 = AtPyre1868; NSpawn536(0, true, O + new Vector2(-3f, 0f), 0.1f); yield return F(20);
              Chk("Corpse Pyre: an expiring summoned minion explodes (Necro tick hook)", AtPyre1868 > py1, "pyres " + (AtPyre1868 - py1));
              Clr(sw);
            }
            // --- Heightened Curse
            { ClearAll(); Home(); var cr = Mk(SkillId.CurseRune); skills.Clear(); skills.Add(cr); SetHeroLayers(); float k0 = CurseMul1868(SkillId.CurseRune); Sock(cr, SupportId.HeightenedCurse, 1); float k1 = CurseMul1868(SkillId.CurseRune);
              Chk("Heightened Curse Lv1 on Curse Rune: curse magnitude x1.20 (cursed-death blast)", Near(k0, 1f) && Near(k1, 1.2f), k0 + " -> " + k1);
              int spPick = 0; for (int p = 1; p <= 5; p++) { ZhRunSpec1639 = p; var si = ZkSlotInst1651(1); if (si != null && si.def.id == SkillId.XtSunderingCurse) { spPick = p; break; } }
              var sc = ZkSlotInst1651(1);
              if (spPick > 0 && sc != null)
              {
                  Clr(sc); float a0 = CurseMul1868(SkillId.XtSunderingCurse); Sock(sc, SupportId.HeightenedCurse, 3); float a1 = CurseMul1868(SkillId.XtSunderingCurse);
                  Chk("Heightened Curse Lv3 on the Sundering Curse kit special: Armour Broken amp x1.30", Near(a0, 1f) && Near(a1, 1.3f) && Near(T.xtBreakAmp1838 * a1, T.xtBreakAmp1838 * 1.3f), a0 + " -> " + a1 + " (amp " + (T.xtBreakAmp1838 * a1).ToString("0.###") + ")");
                  Clr(sc);
              }
              else Chk("Heightened Curse on Sundering Curse (kit special)", false, "could not pick Sundering Curse (pick " + spPick + ")");
              ZhRunSpec1639 = 0; Clr(cr);
            }
            // --- Second Wind on the Earthshaker Leap (movement slot)
            { ClearAll(); Home(); skills.Clear(); skills.Add(Mk(SkillId.HeadsmansChop)); SetHeroLayers();
              int mvPick = 0; for (int p = 1; p <= 4; p++) { ZhRunMove1639 = p; var si = ZkSlotInst1651(0); if (si != null && si.def.id == SkillId.XtEarthshakerLeap) { mvPick = p; break; } }
              var lp = ZkSlotInst1651(0);
              if (mvPick > 0 && lp != null)
              {
                  Clr(lp); float cdm0 = lp.CdMul; Sock(lp, SupportId.SecondWind, 3); float cdm1 = lp.CdMul; ZhMoveCd = 0f; yield return F(3);
                  Chk("Second Wind Lv3: 2 uses stored, cooldown x1.60", WindCharges1868(0) == 2 && Near(cdm1 / cdm0, 1.6f), "charges " + WindCharges1868(0) + " cdMul " + cdm0 + " -> " + cdm1);
                  float simCd = 2f; hp = maxHp * 0.5f; float hp0 = hp; ZhMoveCd = simCd; yield return F(1);
                  float healWant = maxHp * T.supWindHeal1868[2] * (simCd - 1f / 60f);
                  Chk("Second Wind: first use leaves a stored one (slot ready after a short gap); Lv3 heals 0.5% life per s of cooldown", WindCharges1868(0) == 1 && ZhMoveCd <= T.supWindGapS1868 + 0.001f && Near(hp - hp0, healWant, 0.05f), "charges " + WindCharges1868(0) + " cd " + ZhMoveCd.ToString("0.###") + " heal " + (hp - hp0).ToString("0.##") + " want ~" + healWant.ToString("0.##"));
                  yield return F(20); ZhMoveCd = simCd; yield return F(1);
                  Chk("Second Wind: second use spends the last one; the slot waits for the recharge", WindCharges1868(0) == 0 && ZhMoveCd > 1f, "charges " + WindCharges1868(0) + " cd " + ZhMoveCd.ToString("0.##") + " recharge " + WindRecharge1868(0).ToString("0.##"));
                  yield return F(Mathf.CeilToInt(WindRecharge1868(0) * 60f) + 3);
                  Chk("Second Wind: one use refills after one cooldown and the slot is ready", WindCharges1868(0) == 1 && ZhMoveCd <= 0.001f, "charges " + WindCharges1868(0) + " cd " + ZhMoveCd.ToString("0.###"));
                  yield return F(Mathf.CeilToInt(simCd * 60f) + 3);
                  Chk("Second Wind: both uses back after a second cooldown", WindCharges1868(0) == 2, "charges " + WindCharges1868(0));
                  Clr(lp); yield return F(2);
                  Chk("Second Wind removed: the slot is a normal single-use cooldown again", WindCharges1868(0) == -1, "charges " + WindCharges1868(0));
              }
              else Chk("Second Wind on Earthshaker Leap", false, "could not pick Earthshaker Leap (pick " + mvPick + ")");
              ZhRunMove1639 = 0; hp = maxHp;
            }

            // ===================== 3b) t1874: previously untested paths =====================
            int path0 = _pactPath51;
            SkillInst KitPick(int slot, SkillId id)
            {
                for (int p = 1; p <= 6; p++)
                {
                    if (slot == 0) ZhRunMove1639 = p; else if (slot == 1) ZhRunSpec1639 = p; else ZhRunUlt1639 = p;
                    var si = ZkSlotInst1651(slot); if (si != null && si.def.id == id) return si;
                }
                if (slot == 0) ZhRunMove1639 = 0; else if (slot == 1) ZhRunSpec1639 = 0; else ZhRunUlt1639 = 0; return null;
            }
            int KitPickNo(int slot) => slot == 0 ? ZhRunMove1639 : slot == 1 ? ZhRunSpec1639 : ZhRunUlt1639;
            // --- Heightened Curse on each pact's curse (kit special), through the real game functions
            { ClearAll(); Home(); skills.Clear(); skills.Add(Mk(SkillId.HeadsmansChop)); SetHeroLayers(); var tgt = Put(O + new Vector2(2.5f, 0f));
              void HcCurse(int path, SkillId id, string what, System.Func<float> measure, float lv1)
              {
                  _pactPath51 = path; ZhRunMove1639 = ZhRunSpec1639 = ZhRunUlt1639 = 0; SkillInst k = null; for (int sl = 0; sl < 3 && k == null; sl++) k = KitPick(sl, id);
                  if (k == null) { Chk("Heightened Curse on " + id, false, "pact " + path + ": could not pick it in a kit slot"); _pactPath51 = path0; return; }
                  Clr(k); float v0 = measure(); Sock(k, SupportId.HeightenedCurse, 1); float v1 = measure(); Sock(k, SupportId.HeightenedCurse, 3); k.supLvl[(int)SupportId.HeightenedCurse] = 3; float v3 = measure(); Clr(k);
                  ZhRunMove1639 = ZhRunSpec1639 = ZhRunUlt1639 = 0; _pactPath51 = path0;
                  bool ok = v0 > 1.0001f && Near(v1 - 1f, (v0 - 1f) * lv1, 0.01f) && Near(v3 - 1f, (v0 - 1f) * T.supCurseMul1868[2], 0.01f);
                  Chk("Heightened Curse on " + id + " (" + what + "): bonus x" + lv1.ToString("0.00") + " at Lv1, x" + T.supCurseMul1868[2].ToString("0.00") + " at Lv3", ok, "x" + v0.ToString("0.###") + " -> Lv1 x" + v1.ToString("0.###") + " -> Lv3 x" + v3.ToString("0.###"));
              }
              float lv = T.supCurseMul1868[0];
              HcCurse(0, SkillId.ZkFlammability, "burn taken, ZhBurnK1618", () => { tgt.zFlam1618 = runTime + 5f; return ZhBurnK1618(tgt); }, lv);
              HcCurse(0, SkillId.ZkFlammability, "burn tick, ZhBurnTick1618", () => { tgt.zFlam1618 = runTime + 5f; return ZhBurnTick1618(tgt, 10f); }, lv);
              var cl = Mk(SkillId.ChainLightning);
              HcCurse(2, SkillId.LzConductivity, "shock amp, LzOnShock1666", () => { tgt.lzCond1666 = runTime + 5f; tgt.shockAmp = 0f; tgt.shockT = 1f; LzOnShock1666(tgt, cl); return 1f + tgt.shockAmp; }, lv);
              HcCurse(4, SkillId.GgHypothermia, "freeze time, GgFreezeMul1682", () => { tgt.ggHypo1682 = runTime + 5f; return GgFreezeMul1682(tgt); }, lv);
              HcCurse(1, SkillId.NkDecrepify, "damage taken, NkVuln1713", () => { tgt.nkDecr1713 = runTime + 5f; return NkVuln1713(tgt); }, lv);
              tgt.zFlam1618 = tgt.lzCond1666 = tgt.ggHypo1682 = tgt.nkDecr1713 = 0f; tgt.shockAmp = 0f; tgt.shockT = 0f;
              // Curse Rune: the cursed-death blast
              float Blast(bool hcOn)
              {
                  var cr = Mk(SkillId.CurseRune); if (hcOn) Sock(cr, SupportId.HeightenedCurse, 1); skills.Clear(); skills.Add(cr);
                  var v = Put(O + new Vector2(-3f, 2f)); v.hp = v.maxHp = 50f; v.curseT = 5f; _blasts.Clear(); Hit(v, 500f, Mk(SkillId.HeadsmansChop), Vector2.zero);
                  float d = -1f; foreach (var b in _blasts) if (b.kind == 3) d = b.dmg; return d;
              }
              float b0 = Blast(false), b1 = Blast(true); _blasts.Clear();
              Chk("Heightened Curse on Curse Rune: the cursed-death blast deals x1.20", b0 > 0f && Near(b1 / b0, lv, 0.01f), b0.ToString("0.#") + " -> " + b1.ToString("0.#"));
              _pactPath51 = path0; skills.Clear(); skills.Add(Mk(SkillId.HeadsmansChop)); SetHeroLayers();
            }
            // --- Nova Volley on every projectile skill (not minions), through each skill's real cast path
            {   var proj = new[] { SkillId.Fireball, SkillId.SoulSpears, SkillId.MagmaThrow, SkillId.RollingMagmaRock, SkillId.SparkSpray, SkillId.ThunderJavelin, SkillId.TwinAxeThrow, SkillId.Hydra, SkillId.Teeth, SkillId.EyeOfTheBlackWaters };
                int listed = 0; foreach (var d in HData.Skills) if ((d.tags & STag.Projectile) != 0 && (d.tags & STag.Minion) == 0) { listed++; if (System.Array.IndexOf(proj, d.id) < 0) Chk("Nova Volley: projectile skill " + d.id + " is in the test list", false, "missing"); }
                Chk("Nova Volley: the test covers every non-minion Projectile skill", listed == proj.Length, listed + " in data, " + proj.Length + " tested");
                foreach (var id in proj)
                {
                    bool done = false; string info = "";
                    foreach (int path in new[] { path0, 0, 1, 2, 4 })
                    {
                        ClearAll(); Home(); _pactPath51 = path; var s = Mk(id, 1); Sock(s, SupportId.NovaVolley, 1); skills.Clear(); skills.Add(s); SetHeroLayers();
                        for (int k = 0; k < 6; k++) Put(O + new Vector2(Mathf.Cos(k * 1.05f), Mathf.Sin(k * 1.05f)) * 4f);
                        _ggShardP1682.Clear(); NovaLog1874.Clear(); NovaLogOn1874 = true; int pr0 = 0; foreach (var p in _pr) p.alive = false;
                        int es0 = GgEyeShards1682; Cast(s, 1f); yield return F(id == SkillId.Hydra ? 150 : id == SkillId.EyeOfTheBlackWaters ? 30 : 45); /* the eye's shards live well under 2 s: count them while the orb is still spraying */ NovaLogOn1874 = false;
                        if (id == SkillId.EyeOfTheBlackWaters)
                        {   // the eye already sprays a ring of ProjCount shards: Nova adds +2 shards to every pulse
                            var byT = new Dictionary<int, int>(); foreach (var sh in _ggShardP1682) if (sh.s == s) { int key = Mathf.RoundToInt(sh.t * 1000f) * 0 + Mathf.RoundToInt(sh.life * 1000f); }
                            int shards = 0; foreach (var sh in _ggShardP1682) if (sh.s == s) shards++;
                            int perPulse = ProjCount1651(s, 1);
                            int fired = GgEyeShards1682 - es0; if (shards > 0 || fired > 0) { done = perPulse == 3 && fired > 0 && fired % 3 == 0; info = "pact " + path + ": " + perPulse + " shards per pulse (base 1 + 2), fired " + fired + ", alive " + shards; break; }
                            info = "pact " + path + ": no shards"; continue;
                        }
                        var ns = new Dictionary<int, HashSet<int>>(); foreach (var v in NovaLog1874) if ((int)v.x == (int)id) { int n = (int)v.z; if (!ns.ContainsKey(n)) ns[n] = new HashSet<int>(); ns[n].Add((int)v.y); }
                        if (ns.Count == 0) { info = "pact " + path + ": no Nova headings"; continue; }
                        bool ring = true; var parts = new List<string>(); foreach (var kv in ns) { parts.Add(kv.Key + " shots (" + kv.Value.Count + " headings)"); if (kv.Key < 3 || kv.Value.Count != kv.Key) ring = false; }
                        done = ring; info = "pact " + path + ": " + string.Join(", ", parts); break;
                    }
                    _pactPath51 = path0; Chk("Nova Volley Lv1 on " + id + ": a full even ring with +2 shots", done, info);
                }
                foreach (var p in _pr) p.alive = false; _ggShardP1682.Clear(); ClearAll(); skills.Clear(); skills.Add(Mk(SkillId.HeadsmansChop)); SetHeroLayers();
            }
            // --- Earthshaker Leap through the real dash path: Aftershock on the landing; Second Wind charges + HUD counter
            {   ClearAll(); Home(); _pactPath51 = 3; ZhRunMove1639 = ZhRunSpec1639 = ZhRunUlt1639 = 0;
                var lp = KitPick(0, SkillId.XtEarthshakerLeap);
                if (lp == null) Chk("Earthshaker Leap kit pick", false, "not found");
                else
                {
                    Clr(lp); Sock(lp, SupportId.Aftershock, 1); ForceAftershock1868 = true;
                    for (int gx = -6; gx <= 6; gx += 2) for (int gy = -4; gy <= 4; gy += 2) { if (gx == 0 && gy == 0) continue; var q = Put(O + new Vector2(gx * 1.0f, gy * 1.0f)); if (q != null) q.elite = true; }
                    System.Collections.IEnumerator Dash()
                    {
                        ZhDashStart1618(_heroPos); _dashDir49 = Vector2.right; _dashT49 = T49.dashTimeS49; _dashCd49 = 0f; XtDashAfter1838();
                        yield return F(Mathf.CeilToInt(T49.dashTimeS49 * 60f) + 2);
                    }
                    int r0 = AtAftershockRoll1868, f0 = AtAftershockFire1868, h0 = AtAftershockHit1868; ZhMoveCd = 0f;
                    yield return Dash(); int r1 = AtAftershockRoll1868; yield return F(Mathf.RoundToInt(T.supShockDelayS1868 * 60f) + 4);
                    Chk("Aftershock on Earthshaker Leap (real dash -> landing): rolled on landing, repeated 0.3 s later and hit demons", r1 == r0 + 1 && AtAftershockFire1868 == f0 + 1 && AtAftershockHit1868 > h0, "rolls " + (r1 - r0) + " fires " + (AtAftershockFire1868 - f0) + " hits " + (AtAftershockHit1868 - h0));
                    ForceAftershock1868 = false; Clr(lp); ClearAll(); Home(); yield return F(30);
                    // Second Wind: real uses + the HUD counter
                    Sock(lp, SupportId.SecondWind, 1); ZhMoveCd = 0f; yield return F(4);
                    bool hud0 = AtWindHudSlot1874 == 0 && AtWindHudMax1874 == 2 && AtWindHudFill1874 == 2 && AtWindHudX1874 == 7 && AtWindHudBar1874 == 0;
                    Chk("Second Wind HUD: 2 gold pips centred on the movement icon (row x 7..16 of 24), no refill bar", hud0, "slot " + AtWindHudSlot1874 + " pips " + AtWindHudFill1874 + "/" + AtWindHudMax1874 + " x " + AtWindHudX1874 + " bar " + AtWindHudBar1874);
                    yield return Shot1822(dir + "/secondwind_counter_2of2_1920x1080.png");
                    Home(); yield return Dash(); yield return F(12);
                    int fA = AtWindHudFill1874, barA = AtWindHudBar1874; float cdA = ZhMoveCd; yield return F(90); int barB = AtWindHudBar1874;
                    Chk("Second Wind HUD after a real leap: 1 of 2 pips, the slot is ready again, the refill bar (22x4, centred under the icon) grows", WindCharges1868(0) == 1 && fA == 1 && cdA <= T.supWindGapS1868 + 0.001f && barB > barA && barB <= WindBarW1886 && AtWindBarX1886 == 1, "pips " + fA + " cd " + cdA.ToString("0.##") + " bar " + barA + " -> " + barB + " of " + WindBarW1886 + " x " + AtWindBarX1886);
                    yield return Shot1822(dir + "/secondwind_counter_1of2_refilling_1920x1080.png");
                    Home(); yield return Dash(); yield return F(12);
                    Chk("Second Wind HUD after the second leap: 0 of 2 pips, the slot shows its cooldown countdown", WindCharges1868(0) == 0 && AtWindHudFill1874 == 0 && ZhMoveCd > 1f, "pips " + AtWindHudFill1874 + " cd " + ZhMoveCd.ToString("0.##"));
                    yield return Shot1822(dir + "/secondwind_counter_0of2_cooldown_1920x1080.png");
                    yield return F(Mathf.CeilToInt(WindRecharge1868(0) * 60f) + 6);
                    Chk("Second Wind HUD: one pip comes back after the refill", WindCharges1868(0) == 1 && AtWindHudFill1874 == 1, "pips " + AtWindHudFill1874);
                    Clr(lp); yield return F(4); int dr = AtWindHudDraws1874; yield return F(6);
                    Chk("Second Wind HUD: no counter once the support is removed", AtWindHudDraws1874 == dr && WindCharges1868(0) == -1, "draws " + (AtWindHudDraws1874 - dr));
                }
                ZhRunMove1639 = 0; _pactPath51 = path0; ClearAll(); Home();
            }

            // ===================== 4) test menu + cards + icons (screens) =====================
            { int listed = 0; foreach (var sd in HData.Supports) if (HData.Offered1654(sd) && System.Array.IndexOf(ids, sd.id) >= 0) listed++;
              Chk("test menu SUPPORTS tab lists all 14 (it walks HData.Supports, Offered only)", listed == 14, listed + "/14"); }
            ClearAll(); Home(); var hwS = Mk(SkillId.HeadlessWarriorTotem, 4); skills.Clear(); skills.Add(hwS); skills.Add(Mk(SkillId.EarthSplittingSlam, 4)); SetHeroLayers();
            Sock(hwS, SupportId.TwinIdols, 1); Sock(hwS, SupportId.WarDrum, 2); Sock(hwS, SupportId.SecondChop, 3); Sock(hwS, SupportId.FesteringWounds, 1);
            ZhRunMove1639 = 2; ZhRunSpec1639 = 2;
            { // t1886: Hellord Art's final icons replace the PH cells; Heightened Curse keeps the step13 eye (v44 cell 44). t1910: 32 px sheets when live
              bool s32 = Sup32_1910; var nw = SupNewTex1910; bool all = nw != null && (s32 ? nw.width == 320 && nw.height == 64 : nw.width == 200 && nw.height == 40); var bad = new List<string>();
              for (int q = 0; q < SupNewOrder1886.Length; q++) { int k = SupIx(SupNewOrder1886[q]); if (k != SupNewBase1886 + q || SupTex1868(k) != nw) { all = false; bad.Add(SupNewOrder1886[q] + "=" + k); } }
              int hc = SupIx(SupportId.HeightenedCurse);
              Chk("support icons: the 13 final icons draw from " + (s32 ? "ui_t1910_supports_new13_32" : "ui_t1886_supports_new13_20") + " (sheet order = ORDER.txt), Heightened Curse = v44 cell 44, old ones unchanged",
                  all && SupNewOrder1886.Length == 13 && hc == SupHcCell1886 && SupTex1868(hc) == SupV44Tex1910 && SupIx(SupportId.BiggerArea) < SupPhBase1868, "sheet " + (nw != null ? nw.width + "x" + nw.height : "missing") + " HC " + hc + (bad.Count > 0 ? " bad " + string.Join(",", bad) : "")); }
            { // t1910: 32 px sheets, point / no mips, one cell size (32), Executioner / Soul Harvest / Explode on Kill keep cells 53-55, frame D well 72 = 2 x 32 + 2 x 4
              var v = _tSupV44_32; bool s32 = Sup32_1910;
              bool sh = v != null && v.width == 320 && v.height == 192 && v.filterMode == FilterMode.Point && v.mipmapCount == 1 && _tSupNew32 != null && _tSupNew32.mipmapCount == 1 && _tSupNew32.filterMode == FilterMode.Point;
              int c0 = SupCellPx1910(SupIx(SupportId.BiggerArea)), c1 = SupCellPx1910(SupIx(SupportId.TwinIdols)), c2 = SupCellPx1910(SupIx(SupportId.HeightenedCurse));
              bool cells = SupIx(SupportId.Executioner) == 53 && SupIx(SupportId.SoulHarvest) == 54 && SupIx(SupportId.ExplodeOnKill) == 55;
              var src = CardIconSrcD1831(new Card { kind = CardKind.Support, support = HData.Support(SupportId.TwinIdols) });
              int box = CardIconD1910, sc = Mathf.Min(box / Mathf.Max(1, src.sw), box / Mathf.Max(1, src.sh)), m = box - src.sw * sc;
              Chk("t1910 support icons: 32 px sheets live (320x192 + 320x64, point, no mips), every support cell 32 px, cells 53-55 kept, card well 72 with the icon 2x = 64 centred (4 px each side)",
                  s32 && sh && c0 == SupIconPx1910 && c1 == SupIconPx1910 && c2 == SupIconPx1910 && cells && box == 72 && src.sw == 32 && sc == CardIconZoom1910 && m == 8,
                  "live " + s32 + " sheet " + (v != null ? v.width + "x" + v.height + " f" + v.filterMode + " mips" + v.mipmapCount : "missing") + " cells " + c0 + "/" + c1 + "/" + c2 + " 53-55 " + cells + " box " + box + " src " + src.sw + " x" + sc + " margin " + m);
              HellordTuning.I.supportIcons32_1910 = false; int fbBox = CardIconD1910; var fbT = SupTex1868(SupIx(SupportId.BiggerArea)); bool fb = fbBox == CardIcon && fbT == _tSup20 && SupCellPx1910(SupIx(SupportId.BiggerArea)) == SupIconPx20_1910; HellordTuning.I.supportIcons32_1910 = true;
              Chk("t1910 fallback switch: supportIcons32_1910 off = 20 px sheets + the 48 px well", fb, "box " + fbBox + " tex " + (fbT != null ? fbT.name : "null")); }
            _tmOpen = true; _tmTab = 3; _tmTarget = 0; for (int i = 0; i < 6; i++) yield return null;
            yield return Shot1822(dir + "/testmenu_supports_tab_1920x1080.png"); _tmScroll = new Vector2(0f, 99999f); for (int i = 0; i < 6; i++) yield return null; yield return Shot1822(dir + "/testmenu_supports_tab_scrolled_1920x1080.png"); _tmScroll = Vector2.zero; _tmOpen = false; yield return null;
            // level-up cards: 4 screens of support cards
            T.levelUpCardChoices1057 = 4;
            for (int g = 0; g < 4; g++)
            {
                cards.Clear(); for (int i = g * 4; i < Mathf.Min(14, g * 4 + 4); i++) cards.Add(new Card { kind = CardKind.Support, support = HData.Support(ids[i]) });
                pendingLevels = 0; _tp = null; warning = null; _sndHover = -1; _luH = -2; mode = Mode.LevelUp; FX26LevelOpen();
                for (int f = 0; f < 80; f++) yield return null;
                yield return Shot1822(dir + "/support_cards_" + (g + 1) + "_1920x1080.png");
            }
            { // totem cards (corrected design) + Bigger Area (+20% text) + Echo (not for totems)
                var keep = new List<SkillInst>(skills); skills.Clear(); skills.Add(Mk(SkillId.EarthSplittingSlam, 4)); SetHeroLayers();
                cards.Clear(); cards.Add(new Card { kind = CardKind.NewSkill, skill = HData.Skill(SkillId.HeadlessWarriorTotem) }); cards.Add(new Card { kind = CardKind.NewSkill, skill = HData.Skill(SkillId.EarthshakerTotem) });
                cards.Add(new Card { kind = CardKind.Support, support = HData.Support(SupportId.BiggerArea) }); cards.Add(new Card { kind = CardKind.Support, support = HData.Support(SupportId.Echo) });
                pendingLevels = 0; _tp = null; warning = null; _sndHover = -1; _luH = -2; mode = Mode.LevelUp; FX26LevelOpen();
                for (int f = 0; f < 80; f++) yield return null;
                yield return Shot1822(dir + "/totem_cards_biggerarea_echo_1920x1080.png");
                skills.Clear(); skills.AddRange(keep); SetHeroLayers();
            }
            mode = Mode.Play; cards.Clear();
            for (int i = 0; i < 8; i++) yield return null;
            yield return Shot1822(dir + "/skillbar_support_icons_t1886_1920x1080.png");
            ZhRunMove1639 = 0; ZhRunSpec1639 = 0;
            // t1874: the 5 Xingtian kit cards whose text was shortened (frame D, 1920x1080)
            {   _pactPath51 = 3; ZhRunMove1639 = ZhRunSpec1639 = ZhRunUlt1639 = 0; int Pk(int sl, SkillId id) { var k = KitPick(sl, id); int p = KitPickNo(sl); ZhRunMove1639 = ZhRunSpec1639 = ZhRunUlt1639 = 0; return k != null ? p : 0; }
                int pMark = Pk(1, SkillId.XtMarkOfTheHeadsman), pSund = Pk(1, SkillId.XtSunderingCurse), pRite = Pk(1, SkillId.XtBloodRite), pFury = Pk(2, SkillId.XtBerserkerFury), pFight = Pk(2, SkillId.XtFightOnHeadless);
                Chk("kit picks found for the 5 fixed cards", pMark > 0 && pSund > 0 && pRite > 0 && pFury > 0 && pFight > 0, pMark + "," + pSund + "," + pRite + "," + pFury + "," + pFight);
                for (int g = 0; g < 2; g++)
                {
                    cards.Clear();
                    if (g == 0) { cards.Add(new Card { kind = CardKind.NewSkill, kit = 2, kitPick = pMark }); cards.Add(new Card { kind = CardKind.NewSkill, kit = 2, kitPick = pSund }); cards.Add(new Card { kind = CardKind.NewSkill, kit = 2, kitPick = pRite }); }
                    else { cards.Add(new Card { kind = CardKind.NewSkill, kit = 3, kitPick = pFury }); cards.Add(new Card { kind = CardKind.NewSkill, kit = 3, kitPick = pFight }); }
                    pendingLevels = 0; _tp = null; warning = null; _sndHover = -1; _luH = -2; mode = Mode.LevelUp; FX26LevelOpen();
                    for (int f = 0; f < 80; f++) yield return null;
                    yield return Shot1822(dir + "/xingtian_kit_cards_fixed_" + (g + 1) + "_1920x1080.png");
                }
                mode = Mode.Play; cards.Clear(); for (int i = 0; i < 4; i++) yield return null;
            }
            // t1874: general Play-mode run (1920x1080) with supports on basics and kit, live spawns, normal casting, 60 s
            {   ClearAll(); Home(); _pactPath51 = 3; Manual716 = false;
                var hw = Mk(SkillId.HeadlessWarriorTotem, 4); var es = Mk(SkillId.EarthshakerTotem, 4); var ch = Mk(SkillId.HeadsmansChop, 4);
                Sock(hw, SupportId.TwinIdols, 1); Sock(hw, SupportId.WarDrum, 2); Sock(hw, SupportId.SecondChop, 3); Sock(hw, SupportId.SwiftAffliction, 1);
                Sock(es, SupportId.Aftershock, 3); Sock(es, SupportId.ConcentratedWrath, 1); Sock(es, SupportId.Brutality, 1);
                Sock(ch, SupportId.FesteringWounds, 2); Sock(ch, SupportId.SecondChop, 1);
                skills.Clear(); skills.Add(ch); skills.Add(hw); skills.Add(es); SetHeroLayers();
                var lp2 = KitPick(0, SkillId.XtEarthshakerLeap); if (lp2 != null) { Clr(lp2); Sock(lp2, SupportId.SecondWind, 3); Sock(lp2, SupportId.Aftershock, 1); }
                var sc2 = KitPick(1, SkillId.XtSunderingCurse); if (sc2 != null) { Clr(sc2); Sock(sc2, SupportId.HeightenedCurse, 2); }
                int c0 = AtSecondChop1868, a0 = AtAftershockFire1868, w0 = AtWindSpend1868, k0 = kills, g0 = AtGridDiag1874, maxT = 0; float dtSum = 0f, dtMax = 0f; int frames = 0; string ex0 = ex;
                foreach (var e in _en) if (e != null && e.alive) { e.alive = false; e.sr.gameObject.SetActive(false); }
                placed.Clear();
                for (int f = 0; f < 3600; f++)
                {
                    pendingLevels = 0; if (mode != Mode.Play) mode = Mode.Play; hp = maxHp; // god mode for the run
                    if (f % 30 == 0) for (int q = 0; q < 4; q++) { float a = Random.value * Mathf.PI * 2f; var e = SpawnEnemyAt(q == 3 ? EType.Brute : EType.Imp, _heroPos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 7.5f); }
                    if (f % 200 == 100 && ZhMoveCd <= 0f) { ZhDashStart1618(_heroPos); _dashDir49 = Random.insideUnitCircle.normalized; _dashT49 = T49.dashTimeS49; XtDashAfter1838(); }
                    if (f % 240 == 120 && ZhSpecCd <= 0f) XtSpecial1838();
                    if (f == 1200 || f == 2400 || f == 3590) yield return Shot1822(dir + "/playmode_supports_" + (f == 1200 ? 1 : f == 2400 ? 2 : 3) + "_1920x1080.png");
                    maxT = Mathf.Max(maxT, _xtTotems1853.Count);
                    yield return null; frames++; float dt = Time.unscaledDeltaTime; dtSum += dt; dtMax = Mathf.Max(dtMax, dt);
                }
                Chk("general Play-mode run (60 s game time, supports on basics + kit, live spawns): no exception, no grid diag, effects fired, totems never above 2",
                    ex == ex0 && AtGridDiag1874 == g0 && AtSecondChop1868 > c0 && AtAftershockFire1868 > a0 && AtWindSpend1868 > w0 && maxT <= 2 && kills > k0,
                    "kills " + (kills - k0) + " second chops " + (AtSecondChop1868 - c0) + " aftershocks " + (AtAftershockFire1868 - a0) + " wind uses " + (AtWindSpend1868 - w0) + " max totems " + maxT + " frame avg " + (1000f * dtSum / Mathf.Max(1, frames)).ToString("0.0") + " ms max " + (1000f * dtMax).ToString("0") + " ms");
                Manual716 = true; ZhRunMove1639 = ZhRunSpec1639 = 0; ClearAll();
            }

            Manual716 = man0;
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
        static Texture2D ScaleTex1868(Texture2D t, int k)
        {
            var src = t.GetPixels32(); var o = new Texture2D(t.width * k, t.height * k, TextureFormat.RGBA32, false); var px = new Color32[o.width * o.height];
            for (int y = 0; y < o.height; y++) for (int x = 0; x < o.width; x++) { var c = src[(y / k) * t.width + x / k]; px[y * o.width + x] = c.a == 0 ? new Color32(40, 40, 40, 255) : c; }
            o.SetPixels32(px); o.Apply(); return o;
        }
    }
}
