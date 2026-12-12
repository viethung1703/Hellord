#if HELLORD_AUTOTEST
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
namespace Hellord
{
    /// <summary>t2170 support x skill VISUAL check (scenario sup2170). sup1651 proves a support changes what a skill HITS; this proves it also changes what the
    /// player SEES. For every pickable skill (all pact basics + all 5 kits) and every area / count support that fits, the skill is cast in the same dummy field
    /// as sup1651 with no support and with the support at max level, while every live skill renderer (sprite / mesh / line, any FX system) is sampled each frame:
    /// its largest world size and its most copies on screen, keyed by FX object + texture + material.
    ///  - Area supports (Bigger Area grows, Concentrated Wrath shrinks): every skill FX piece seen in both casts must change size the same way, except the
    ///    generic per-hit / status / caster pieces in VzExempt2170 (hit sparks on demons, burn / chill icons, the cast flash on the hero).
    ///  - Count supports (Multi Projectiles, Nova Volley): some skill FX piece must show more copies at once.
    /// Output: sup2170_vis.tsv (every piece and ratio) + PASS / FAIL lines. Run: -atOnly sup2170 [-smSkills A,B].</summary>
    public partial class HellordGame
    {
        class Vz2170 { public float size; public int peak; }
        readonly Dictionary<string, Vz2170> _vz2170 = new Dictionary<string, Vz2170>();
        readonly Dictionary<string, int> _vzN2170 = new Dictionary<string, int>();
        bool _vzOn2170;
        static readonly string[] VzSkipRoots2170 = { "Horde", "Hero", "Pickups", "CameraRig", "HellAtmos", "FloorObjects", "HellordAudio", "Main Camera", "Global Light 2D (Hellord)", "BossRoomProps", "TongueTraps", "GoreLaneTell", "ETF1975_TellFX" };
        /// <summary>Generic pieces that are not the skill's area (they belong to the demon hit or the caster): never expected to scale with area.</summary>
        static readonly string[] VzExempt2170 = { "BurnFX/", "chest/chest/" /* the elite-kill chest (reward pickup), not the skill */, "HordeFX/", "PixelParticles/", "Z#_Decals/", "eb#/", "D#Feel#/", "IceFX#/ice#/", "HellFX/hfx/ring#", "xp_", "_cast", "_Tick", "_Mark", "_Empowered", "_Cursed", "Dazzled", "_Glints", "_Node", "pbHit", "XtLive/XTFX_StampedeShield/r" /* strip length = the dash distance, not an area */, "OssuaryNova_Burst" /* caster burst at the hero */, "ZKFX_ClaySlam" /* the Clay Golem minion's own slam */, "ZKFX_SoulBolt" /* projectile body */, "HeadsmanMark" /* status glyph over the head */, "zfx//XTFX_StampedeShield" /* legacy strip quad = a square bounding box of max(length, width); the width is read from XtLive below */, "Hellord/pb//pbAdd" /* pact-basic light flash disc at the hit point */, "skid_dust" /* hero footing dust */, "_zap_L", "_chain_L" /* zap / chain lines: length = distance to the demon hit */, "thunder_javelin_impact", "thunder_javelin_chain_hit", "ball_lightning_zap_hit" /* hit bursts on the demon */, "ball_lightning_orb", "ball_lightning_spawn", "ball_lightning_fade", "ball_lightning_shadow" /* carrier orb: it never hits, its zap reach is the area (gameplay check) */, "EliteKill/", "LightPop/", "TellFX/", "bone_skull", "bone_shard", "FrostArcFX/", "ReactionFX/", "ChainFX/", "HellFX/hfx/glow", "_Bolt", "_Link", "_Arc", "_Pips", "_hit", "hit_", "spark", "status", "castAura", "castSpark", "cast_ring", "muzzle", "corpse" }; /* demon status overlays (burn flames, ember bits), damage numbers / horde bursts, generic hit particles / reactions / impact glows and blood decals, hit sparks, the cast flash on the hero; lines drawn between two points (sky bolts, chain arcs, links: their length is set by the targets) and the hero charge pips */
        /// <summary>Props, not area shapes: the decoy body, the drum and static-field core objects, the falling sun, the hero's ground light. Their area (lure radius, pulse ring, field, impact) is a separate piece and is checked.</summary>
        static readonly string[] VzProps2170 = { "ZFX_EmberEffigy", "ZFX_EmberEffigy_Glow", "ZFX_HearthBlessing_Light", "ZFX_SunsWrath_Sun", "ZFX_SunsWrath_Sun_Glow", "LZFX_ThunderDrum", "LZFX_ThunderDrum_Glow", "LZFX_StaticField_Core", "LZFX_StaticField_Core_Glow", "LZFX_Tribunal", "LZFX_Tribunal_Glow" /* the storm cloud over the hero */, "GGFX_EternalWinter" /* screen-wide frost wash */, "GGFX_EternalWinter_Frost" /* frost cap on each demon */, "LZFX_JudgementWarp_Out" /* the hero vanishing */ };
        static string VzStrip2170(string n) { var sb = new StringBuilder(n.Length); bool d = false; foreach (char c in n) { if (char.IsDigit(c)) { if (!d) sb.Append('#'); d = true; } else { sb.Append(c); d = false; } } return sb.ToString(); }
        void VzSample2170()
        {
            if (!_vzOn2170) return; _vzN2170.Clear(); VzMeshSample2170();
            if (_vzShot2170 != null) { _vzShotN2170++; foreach (int f in VzShotF2170) if (_vzShotN2170 == f) ScreenCapture.CaptureScreenshot(_vzShot2170 + "_f" + f + ".png"); }
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                var root = r.transform.root; string rn = root.name; if (rn.StartsWith("Room_") || System.Array.IndexOf(VzSkipRoots2170, rn) >= 0) continue;
                string tex = "";
                if (r is SpriteRenderer sr) { if (sr.sprite == null || sr.color.a < 0.02f) continue; tex = sr.sprite.texture != null ? sr.sprite.texture.name : sr.sprite.name; }
                string mat = r.sharedMaterial != null ? r.sharedMaterial.name.Replace(" (Instance)", "") : "";
                string key = (tex.StartsWith("fring40_") || tex.StartsWith("disk13_") ? "EliteKill/" : "") /* the elite death Hellfire Nova (HellordGame, fixed 40 px by design) is not the skill */ + VzStrip2170(rn) + "/" + VzStrip2170(r.gameObject.name) + "/" + VzStrip2170(tex) + "/" + VzStrip2170(mat);
                var b = r.bounds.size; float s = Mathf.Max(b.x, b.y); if (s <= 0.02f || s > 60f) continue;
                if (!_vz2170.TryGetValue(key, out var v)) _vz2170[key] = v = new Vz2170();
                if (s > v.size) v.size = s; _vzN2170.TryGetValue(key, out int n); _vzN2170[key] = ++n; if (n > v.peak) v.peak = n;
            }
            // Xingtian: the live hitbox numbers its FX are drawn from (XtFxLastRW1838: radius or strip length, width; arc widths in degrees are skipped)
            foreach (var kv in XtFxLastRW1838) { VzAdd2170("XtLive/" + kv.Key + "/r", kv.Value.x); if (kv.Value.y > 0f && kv.Value.y < 30f) VzAdd2170("XtLive/" + kv.Key + "/w", kv.Value.y); }
        }
        string _vzShot2170; int _vzShotN2170; static readonly int[] VzShotF2170 = { 12, 18, 24, 30, 40 }; // -vzShot <dir>: screenshots of the Infernal Boulder none / Bigger Area runs
        // ---- t2170 gameplay side: hit-query radii used during the cast (Query / QueryBody1595), plus batched HeroSkillFX mesh vertices
        readonly Dictionary<float, int> _vzQ2170 = new Dictionary<float, int>();
        readonly Dictionary<string, float> _vzMesh2170 = new Dictionary<string, float>();
        // t2170: longest lifetime a cracked-ground field was planted with during a sup1651 cast (every shared crack planter records it). Duration on crack skills is measured on this.
        float _atCrackLife2170;
        void AtCrackLife2170(float life) { if (life > _atCrackLife2170) _atCrackLife2170 = life; }
        void VzQuery2170(float r)
        {
            if (!_vzOn2170 || r <= 0.01f || r > 40f || float.IsNaN(r)) return; float k = Mathf.Round(r * 1000f) / 1000f; _vzQ2170.TryGetValue(k, out int n); _vzQ2170[k] = n + 1;
        }
        static readonly List<Vector3> _vzVerts2170 = new List<Vector3>();
        void VzMeshSample2170()
        {
            // HeroSkillFX draws Blood Whip and other basics into two batched meshes (no per-effect renderer): the distance of the farthest vertex from the hero is the drawn reach
            foreach (var mf in FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                if (mf == null || mf.transform.root.name != "HeroSkillFX") continue; var mr = mf.GetComponent<MeshRenderer>(); if (mr == null || !mr.enabled || mf.sharedMesh == null) continue;
                mf.sharedMesh.GetVertices(_vzVerts2170); if (_vzVerts2170.Count == 0) continue;
                var l2w = mf.transform.localToWorldMatrix; float far = 0f; Vector2 h = _heroPos;
                foreach (var v in _vzVerts2170) { Vector3 w = l2w.MultiplyPoint3x4(v); float d = Vector2.Distance(new Vector2(w.x, w.y), h); if (d > far && d < 40f) far = d; }
                string key = "HeroSkillFXMesh/" + mf.gameObject.name; _vzMesh2170.TryGetValue(key, out float o); if (far > o) _vzMesh2170[key] = far;
            }
        }
        void VzAdd2170(string key, float s)
        {
            if (s <= 0.02f) return; if (!_vz2170.TryGetValue(key, out var v)) _vz2170[key] = v = new Vz2170();
            if (s > v.size) v.size = s; if (v.peak < 1) v.peak = 1;
        }
        Dictionary<string, Vz2170> VzTake2170()
        {
            var d = new Dictionary<string, Vz2170>(_vz2170); _vz2170.Clear(); XtFxLastRW1838.Clear();
            foreach (var kv in _vzQ2170) d["HitQuery/r=" + kv.Key.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)] = new Vz2170 { size = kv.Key, peak = kv.Value };
            _vzQ2170.Clear();
            foreach (var kv in _vzMesh2170) if (kv.Value > 0.05f) d[kv.Key] = new Vz2170 { size = kv.Value, peak = 1 };
            _vzMesh2170.Clear();
            return d;
        }
        /// <summary>The Linux test player has no ZhongKuiFX / XingtianFX materials (Resources not in that old build), so those kits drew nothing measurable.
        /// Each missing kit material gets a plain Sprites/Default stand-in with the same name: the kit's own FX code then draws its real quad rect (from the live
        /// radius / length / width), which is what the sampler measures. Only missing names are filled; the v5 Xingtian set (XTFX5_*) stays absent, so the
        /// kit-rect route runs. Names are the literals the kit code passes.</summary>
        static readonly string[] VzNkMats2170 = { "ZKFX_BoneArmour", "ZKFX_BoneArmour_Back", "ZKFX_BoneArmour_Front", "ZKFX_BoneColossus_Merge", "ZKFX_BoneColossus_Split", "ZKFX_BoneColossus_Stomp", "ZKFX_BoneColossus_Stomp_Back", "ZKFX_BoneColossus_Stomp_Ground", "ZKFX_BoneWall", "ZKFX_BoneWall_Ground", "ZKFX_ClaySlam", "ZKFX_Decrepify", "ZKFX_Decrepify_Mark", "ZKFX_Decrepify_MarkFeet", "ZKFX_GhostStep", "ZKFX_GraveLegion_Armed", "ZKFX_GraveLegion_Cast", "ZKFX_GraveLegion_Crumble", "ZKFX_GraveLegion_Rise", "ZKFX_GraveLegion_RiseGround", "ZKFX_HellGate", "ZKFX_HellGate_Floor", "ZKFX_OssuaryNova_BurstBack", "ZKFX_OssuaryNova_BurstFront", "ZKFX_OssuaryNova_Ground", "ZKFX_OssuaryNova_Spear", "ZKFX_SoulBolt", "ZKFX_SoulBurst", "ZKFX_SoulPlague", "ZKFX_SoulPlague_Spread" };
        static readonly string[] VzXtMats2170 = { "XTFX_Aftershock", "XTFX_BloodRite", "XTFX_CleaverFall", "XTFX_CleaverImpact", "XTFX_Dance", "XTFX_Fissure", "XTFX_Fury", "XTFX_GuardBolt", "XTFX_GuardShield", "XTFX_HeadsmanBurst", "XTFX_HeadsmanMark", "XTFX_LeapSlam", "XTFX_Roar", "XTFX_StampedeShield", "XTFX_SunderCurse", "XTFX_WhirlSpin" };
        [System.NonSerialized] public int VzStandInN2170;
        void VzStandIns2170()
        {
            var sh = Shader.Find("Sprites/Default"); if (sh == null) { ALog("[sup2170] no Sprites/Default shader: no kit stand-ins"); return; }
            foreach (var n in VzNkMats2170) if (NkFxMat1736(n) == null) { _nkMat1736[n] = new Material(sh) { name = n }; VzStandInN2170++; }
            if (XtFxMat1838("XTFX5_Shield") == null) foreach (var n in VzXtMats2170) if (XtFxMat1838(n) == null) { _xtMat1838[n] = new Material(sh) { name = n }; VzStandInN2170++; }
            ALog("[sup2170] kit material stand-ins: " + VzStandInN2170);
        }
        static string VzArg2170(string n) { var av = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(av, n); return i >= 0 && i + 1 < av.Length ? av[i + 1] : null; }
        static bool VzIsGameplay2170(string key) => key.StartsWith("HitQuery/") || key.StartsWith("HeroSkillFXMesh/"); // evaluated on their own (batched meshes span the screen, so they are reported, not judged)
        static bool VzIsExempt2170(string key) { foreach (var x in VzProps2170) if (key.EndsWith("/" + x) || key.EndsWith("/" + x + "_Glow")) return true; string k = key.ToLowerInvariant(); foreach (var x in VzExempt2170) if (k.Contains(x.ToLowerInvariant())) return true; return false; }

        // ---- kit casts for the two kits sup1651 did not cover (conditions pre-met, like the Leizu / Gonggong casts)
        float _smXnP2170;
        IEnumerator SmXtCast2170(int i)
        {
            _smXnP2170 = 0f; _atCrackLife2170 = 0f; var T = TZ;
            if (i < 4) { _dashDir49 = Vector2.right; ZhDashStart1618(_heroPos); AtCd1651 = ZhMoveCd; XtDashAfter1838(); _dashT49 = DashTime1972; } // t2170: the dash itself runs (as Dash49 does), so a leap lands and slams
            else if (i < 9)
            {
                ZhSpecCd = 0f; XtSpecial1838(); AtCd1651 = ZhSpecCd;
                if (i == 4 && _xtMark1838 != null) { _xtMarkUntil1838 = runTime; yield return null; yield return null; } // t2170: Mark of the Headsman bursts when the mark ends (8 s, past the 2.5 s window): end it now so the burst area is measured
            }
            else { ZhUltCd = 0f; XtCleaverHits1838 = Mathf.Max(1, T.xtCleaverNeed1838); XtRage1838 = Mathf.Max(1, T.xtRageNeed1838); _xtFuryUntil1838 = 0f; _xtFightLatch1838 = true; _xtFightUntil1838 = 0f; XtUltimate1838(); AtCd1651 = ZhUltCd; }
            yield return null;
        }
        IEnumerator SmNkCast2170(int i)
        {
            _smXnP2170 = 0f; _atCrackLife2170 = 0f;
            if (i < 3) { _dashDir49 = Vector2.right; ZhDashStart1618(_heroPos); AtCd1651 = ZhMoveCd; NkDashAfter1713(); _dashT49 = DashTime1972; } // t2170: the dash itself runs
            else if (i < 7) { ZhSpecCd = 0f; NkSpecial1713(); AtCd1651 = ZhSpecCd; }
            else
            {
                int guard = 0; while (_nmin536.Count < NCap536() && guard++ < 40) NSpawn536(_nmin536.Count % 3 == 2 ? 1 : 0, false, _heroPos + new Vector2(-1.5f - 0.5f * (_nmin536.Count % 4), 0.6f * (_nmin536.Count / 4 - 1)));
                NkFillUlt1713(); NkUltimate1713(); AtCd1651 = ZhUltCd;
            }
            yield return null;
        }

        IEnumerator AtSup2170()
        {
            string scen = "sup2170"; var T = HellordTuning.I;
            { var ki = new List<SkillId>(ZkIds1651); ki.AddRange(LzIds1666); for (int gi = 0; gi < GgIds1682.Length; gi++) if (GgIdOn1682(gi)) ki.Add(GgIds1682[gi]); ki.AddRange(NkIds1713); ki.AddRange(XtIds1838); SmKitIds1651 = ki.ToArray(); }
            _smPath0 = 0; SmKitSet1651 = (g, si) => { g.skills.Clear(); g.SmKitSetI1651(si); } /* t2170: only the kit skill casts (a basic left in the list from the previous test drew its own, unsupported FX) */; SmKitCast1651 = (g, id) => g.SmKitCastI1651(id); SmKitProbe1651 = (g, id) => g.SmKitProbeI1651(id);
            yield return ZhStart1618(scen, null, SkillId.Fireball); _zKeepHp = false; VzStandIns2170(); if (VzArg2170("-vzShot") != null) { Screen.SetResolution(1920, 1080, false); for (int w = 0; w < 10; w++) yield return null; } // t2170 shot mode: 1920x1080, sparse demons so the boulder is visible
            float crit0 = crit; int cf0 = Time.captureFramerate; Time.captureFramerate = 30; bool pa0 = _pactActive51; _pactActive51 = false; bool ko0 = TZ.kitSlotOverride1639; TZ.kitSlotOverride1639 = false;
            if (_room != null) { _room.Walkable(6, out var lo, out var hi); _smH1651 = new Vector2(Mathf.Lerp(lo.x, hi.x, 0.5f) - 3.8f, Mathf.Lerp(lo.y, hi.y, 0.5f)); } else _smH1651 = _heroPos;
            var ids = SmSkills1651(); ids.AddRange(SmKitIds1651);
            { var av = System.Environment.GetCommandLineArgs(); int ai = System.Array.IndexOf(av, "-smSkills"); if (ai >= 0 && ai + 1 < av.Length) { var keep = new List<string>(av[ai + 1].Split(',')); ids.RemoveAll(x => !keep.Contains(x.ToString())); } }
            var tsv = new StringBuilder(); tsv.AppendLine("skill\tsupport\tpiece\tsize_none\tsize_sup\tratio\tpeak_none\tpeak_sup\tverdict");
            var sups = new[] { SupportId.BiggerArea, SupportId.ConcentratedWrath, SupportId.MultipleProjectiles, SupportId.NovaVolley };
            int pairs = 0, pass = 0, fail = 0, blind = 0; var failL = new List<string>(); var blindL = new List<string>();
            foreach (var id in ids)
            {
                var def = HData.Skill(id); var line = new StringBuilder(); bool skOk = true;
                foreach (var sid in sups)
                {
                    var sd = HData.Support(sid); if (sd == null || !HData.Offered1654(sd) || !HData.Fits(sd, def)) continue; pairs++;
                    bool area = sid == SupportId.BiggerArea || sid == SupportId.ConcentratedWrath; bool grow = sid != SupportId.ConcentratedWrath;
                    _smSt1651 = Status.None; var m0 = new SmM1651(); var m1 = new SmM1651();
                    _vz2170.Clear(); _vzQ2170.Clear(); _vzMesh2170.Clear(); XtFxLastRW1838.Clear(); string shotDir = VzArg2170("-vzShot"); bool shot = shotDir != null && id == SkillId.RollingMagmaRock && sid == SupportId.BiggerArea; _vzShot2170 = shot ? shotDir + "/none" : null; _vzShotN2170 = 0; _vzOn2170 = true; yield return SmRun1651(id, null, 1, shot ? SmFix1651.SparseLine : SmFix1651.Dense, m0); var v0 = VzTake2170();
                    _vzShot2170 = shot ? shotDir + "/bigger_area" : null; _vzShotN2170 = 0; _vzOn2170 = true; yield return SmRun1651(id, sd, SkillInst.MaxSupLevel, shot ? SmFix1651.SparseLine : SmFix1651.Dense, m1); var v1 = VzTake2170(); _vzOn2170 = false; _vzShot2170 = null;
                    int checkedN = 0, okN = 0; var bad = new List<string>(); bool anyMore = false;
                    var keys = new SortedSet<string>(v0.Keys); keys.UnionWith(v1.Keys);
                    foreach (var k in keys)
                    {
                        v0.TryGetValue(k, out var a); v1.TryGetValue(k, out var b); string verdict = "-";
                        if (a != null && b != null)
                        {
                            float ratio = b.size / Mathf.Max(1e-4f, a.size);
                            if (area && !VzIsGameplay2170(k) && !VzIsExempt2170(k) && a.size >= 0.25f) { checkedN++; bool ok = grow ? ratio >= 1.04f : ratio <= 0.97f; verdict = ok ? "scales" : "SAME SIZE"; if (ok) okN++; else bad.Add(k + " x" + ratio.ToString("0.00")); }
                            if (!area && b.peak > a.peak) { anyMore = true; verdict = "more copies"; }
                            tsv.AppendLine($"{def.name}\t{sd.name}\t{k}\t{a.size:0.###}\t{b.size:0.###}\t{ratio:0.###}\t{a.peak}\t{b.peak}\t{verdict}");
                        }
                        else tsv.AppendLine($"{def.name}\t{sd.name}\t{k}\t{(a != null ? a.size.ToString("0.###") : "-")}\t{(b != null ? b.size.ToString("0.###") : "-")}\t-\t{(a != null ? a.peak : 0)}\t{(b != null ? b.peak : 0)}\tonly in one cast");
                    }
                    // t2170 gameplay side: hit-query radii. A radius seen only without the support and a different one seen only with it = that hit radius changed.
                    string gp = ""; bool gpSeen = false, gpScaled = false, gpStuck = false;
                    if (area)
                    {
                        var q0 = new List<float>(); var q1 = new List<float>(); var both = new List<float>();
                        foreach (var k in keys)
                        {
                            if (!k.StartsWith("HitQuery/r=")) continue; bool in0 = v0.ContainsKey(k), in1 = v1.ContainsKey(k);
                            float rv = float.Parse(k.Substring(11), System.Globalization.CultureInfo.InvariantCulture);
                            if (in0 && in1) both.Add(rv); else if (in0) q0.Add(rv); else if (in1) q1.Add(rv);
                        }
                        gpSeen = q0.Count + q1.Count + both.Count > 0;
                        if (q0.Count > 0 && q1.Count > 0)
                        {
                            foreach (float x in q0) foreach (float y in q1) { float rt = y / Mathf.Max(1e-4f, x); if (grow ? rt >= 1.04f : rt <= 0.97f) gpScaled = true; }
                        }
                        gpStuck = gpSeen && !gpScaled && q0.Count + q1.Count == 0;
                        gp = !gpSeen ? "hit queries: none" : gpScaled ? $"hit radius scales ({string.Join("/", q0.ConvertAll(x => x.ToString("0.##")))} -> {string.Join("/", q1.ConvertAll(x => x.ToString("0.##")))})" : gpStuck ? "hit radius unchanged" : "hit queries differ but not in the area direction";
                        tsv.AppendLine($"{def.name}\t{sd.name}\t*GAMEPLAY*\t-\t-\t-\t-\t-\t{gp}");
                    }
                    bool cellOk; string note;
                    if (area && checkedN > 0 && gpSeen && !gpScaled) { cellOk = false; note = $"{okN}/{checkedN} pieces scale, but {gp}"; if (bad.Count > 0) note += " | same size: " + string.Join(", ", bad); }
                    else if (area && checkedN == 0 && gpSeen) { cellOk = gpScaled; note = "no FX piece; " + gp; if (!gpScaled) { } }
                    else if (area) { if (checkedN == 0) { blind++; blindL.Add(def.name + "/" + sd.name); cellOk = true; note = "no measurable FX piece"; } else { cellOk = bad.Count == 0; note = $"{okN}/{checkedN} pieces scale" + (bad.Count > 0 ? " | same size: " + string.Join(", ", bad) : ""); } }
                    else { cellOk = anyMore; note = anyMore ? "more copies on screen" : "NO extra copies seen"; }
                    if (cellOk) pass++; else { fail++; skOk = false; failL.Add($"{def.name}/{sd.name} ({note})"); }
                    line.Append(sd.name).Append(cellOk ? " ok (" : " BROKEN (").Append(note).Append(") | ");
                    tsv.AppendLine($"{def.name}\t{sd.name}\t*CELL*\t-\t-\t-\t-\t-\t{(cellOk ? "PASS" : "FAIL")} {note}");
                }
                if (line.Length > 0) ARes(scen + ":" + def.name, skOk, line.ToString());
                System.IO.File.WriteAllText(System.IO.Path.Combine(_atOut, "sup2170_vis.tsv"), tsv.ToString());
            }
            // ---- t2170 resolved-stats matrix: every skill x every offered support. The support is socketed on a SkillInst and Resolve() (the one fold) is read
            // with and without it. Fits = the support may be socketed; a cell that does not fit must stay un-socketable. A fitting support must change at least one resolved stat.
            {
                var st = new StringBuilder(); st.AppendLine("skill\tsupport\tfits\tchanged_stats\tverdict");
                int sp = 0, sf = 0, sn = 0, dead = 0; var deadL = new List<string>();
                foreach (var id in ids)
                {
                    var def = HData.Skill(id);
                    foreach (SupportId sid in System.Enum.GetValues(typeof(SupportId)))
                    {
                        var sd = HData.Support(sid); if (sd == null || !HData.Offered1654(sd)) continue;
                        bool fits = HData.Fits(sd, def);
                        var a0 = new SkillInst { def = def, level = 1 }; var a1 = new SkillInst { def = def, level = 1 }; a1.AddSupport(sid); a1.supLvl[(int)sid] = SkillInst.MaxSupLevel;
                        var r0 = a0.Resolve(); var r1 = a1.Resolve(); var ch = new List<string>();
                        for (int i = 0; i < r0.all.Length; i++) if (Mathf.Abs(r0.all[i] - r1.all[i]) > 1e-4f) ch.Add(((SStat1651)i) + " " + r0.all[i].ToString("0.###") + ">" + r1.all[i].ToString("0.###"));
                        string v; bool beh = sd.status1651 != Status.None || sd.metric1651 == SupMetric1651.Leech || sd.metric1651 == SupMetric1651.Execute || sd.metric1651 == SupMetric1651.KillHook || sd.metric1651 == SupMetric1651.Custom1868;
                        if (!fits) { sn++; v = "n/a (blocked)"; }
                        else if (ch.Count > 0) { sp++; v = "resolves"; }
                        else if (beh) { sp++; v = "behaviour support (status / leech / execute / kill hook / custom playtest), not a stat"; }
                        else { sf++; dead++; v = "DEAD (fits but no resolved stat changes)"; deadL.Add(def.name + "/" + sd.name); }
                        st.AppendLine($"{def.name}\t{sd.name}\t{(fits ? 1 : 0)}\t{string.Join(", ", ch)}\t{v}");
                    }
                }
                System.IO.File.WriteAllText(System.IO.Path.Combine(_atOut, "sup2170_stats.tsv"), st.ToString());
                ARes(scen + ":stats", dead == 0, $"fitting cells {sp + sf}: resolve {sp}, dead {sf}; n/a (blocked) {sn}" + (dead > 0 ? " | DEAD: " + string.Join(", ", deadL) : ""));
            }
            ARes(scen + ":totals", fail == 0, $"pairs {pairs}: pass {pass}, fail {fail}, no measurable FX {blind} ({string.Join(", ", blindL)}) | FAIL: {string.Join("; ", failL)}");
            SmClear1651(); Time.captureFramerate = cf0; crit = crit0; _zKeepHp = true; _pactActive51 = pa0; TZ.kitSlotOverride1639 = ko0;
            ZhEnd1618(scen, null);
        }
    }
}
#endif
