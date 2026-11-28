using System.Collections.Generic;
using UnityEngine;

namespace Hellord
{
    public partial class HellordGame
    {
        // =================================================================================================================
        // t1837: "rows that already fit stay pixel-identical". Fixed (non random) 3 / 4 card rows - level-up, chest, boss reward, kit,
        // WHICH SKILL picker - drawn after the FX settled and saved as PNG. Uses only API that exists before and after the t1837 row
        // router, so the SAME file runs on the old code (baseline) and on the new code; the PNGs are then compared byte for byte.
        //   -executeMethod Hellord.EditorTools.HellordMenu.RunCardsDPlaytest1831 -levelUpIdentity <outDir>
        // =================================================================================================================
        System.Collections.IEnumerator LevelUpIdentityCo1837(string dir)
        {
            yield return null;
#if UNITY_EDITOR
            try { var t = System.Type.GetType("Hellord.EditorTools.HellordMenu, Hellord.Editor"); t?.GetMethod("ForceGameView1920x1080_1808", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)?.Invoke(null, null); }
            catch (System.Exception e) { Debug.LogWarning("[t1837] ForceGameView invoke failed: " + e.Message); }
            for (int _gv = 0; _gv < 8; _gv++) yield return null;
#endif
            System.IO.Directory.CreateDirectory(dir);
            var T = HellordTuning.I; T.testMenuEnabled = false; T.cardsD1831 = true; T.kit1618 = true; T.nkKit1713 = true; T.kitAnyPact1618 = false; T.kitBar1641 = true; T.skillBelt720 = true;
            PreloadStop1675(); yield return null; GlyphInk1831();
            UnityEngine.Random.InitState(1837); ResetRun(); PreloadStop1675(); pendingLevels = 0; level = 4; _tmOpen = false; _tp = null;
            skills.Clear(); foreach (var id in new[] { SkillId.Teeth, SkillId.Fireball, SkillId.SkeletonWarriors }) skills.Add(new SkillInst { def = HData.Skill(id), level = 1 }); SetHeroLayers();
            Card Sup(SupportId s) => new Card { kind = CardKind.Support, support = HData.Support(s) };
            var all = new List<Card> {
                new Card { kind = CardKind.SkillLevel, skill = skills[0].def, skillIndex = 0 }, Sup(SupportId.Executioner), new Card { kind = CardKind.NewSkill, skill = HData.Skill(SkillId.ChainLightning) },
                Sup(SupportId.Bleed), new Card { kind = CardKind.NewSkill, kit = 2, kitPick = 4 }, new Card { kind = CardKind.NewSkill, kit = 3, kitPick = 1 } };
            System.Collections.IEnumerator Row(string name, Mode m, int n, bool boss, string warn = null)
            {
                cards.Clear(); for (int i = 0; i < n; i++) cards.Add(all[i % all.Count]); warning = warn; _tp = null; _bossReward37 = boss; _chestTitle = boss ? "BOSS REWARD" : null; _chestSub = boss ? "TAKE 1  -  THE TEST BOSS'S SPOILS" : null;
                mode = m; _luH = -2; _sndHover = -1; freeRerolls = 1; if (m == Mode.LevelUp) FX26LevelOpen();
                float t0 = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t0 < 1.4f) yield return null;
                yield return Rects(name); yield return Shot1822(dir + "/id_" + name + ".png");
            }
            System.Collections.IEnumerator Rects(string name)
            {   // where every card was drawn ({x, y, cardH} in game px) - the backdrop behind the cards is random, the cards must not differ
                _auditD1831 = new List<AuditRecD>(); for (int i = 0; i < 4 && _auditD1831.Count == 0; i++) yield return new WaitForEndOfFrame();
                var sb = new System.Text.StringBuilder(); foreach (var r in _auditD1831) sb.AppendLine(r.x + "," + r.y + "," + CardW + "," + r.cardH); _auditD1831 = null;
                System.IO.File.WriteAllText(dir + "/id_" + name + ".rects.txt", sb.ToString());
            }
            yield return Row("levelup3", Mode.LevelUp, 3, false); yield return Row("levelup4", Mode.LevelUp, 4, false);
            yield return Row("chest3", Mode.Chest, 3, false); yield return Row("boss3", Mode.Chest, 3, true); yield return Row("boss4", Mode.Chest, 4, true);
            yield return Row("kit4", Mode.LevelUp, 4, false);
            yield return Row("levelup4_warn", Mode.LevelUp, 4, false, "NO SKILL CAN TAKE IT"); yield return Row("chest3_warn", Mode.Chest, 3, false, "NO SKILL CAN TAKE IT");
            // picker: 3 and 4 targets
            foreach (int n in new[] { 3, 4 })
            {
                skills.Clear(); foreach (var id in new[] { SkillId.Teeth, SkillId.Fireball, SkillId.SkeletonWarriors, SkillId.ChainLightning }) skills.Add(new SkillInst { def = HData.Skill(id), level = 1 }); SetHeroLayers();
                cards.Clear(); mode = Mode.LevelUp; var tg = new List<int>(); for (int i = 0; i < n; i++) tg.Add(i);
                OpenTargetPick(HData.Support(SupportId.Executioner), tg, false, ix => { }); _luH = -2;
                float t0 = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t0 < 1.0f) yield return null;
                yield return Rects("picker" + n); yield return Shot1822(dir + "/id_picker" + n + ".png"); _tp = null;
            }
            Debug.Log("[t1837] identity shots done");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false; UnityEditor.EditorApplication.Exit(0);
#endif
        }
    }
}
