using PixelFXPack;
using System.Collections.Generic;
using UnityEngine;

namespace Hellord
{
    // t1838: 1920x1080 Play-mode verification of the Xingtian kit (all 13 skills + Armour Broken + Rage + life floor + supports).
    // Flag: -xingtianPlaytest (any HellordMenu.Run*Playtest method opens the scene and enters Play mode; RunXingtianPlaytest1838 does exactly that).
    // Fixed step: Time.captureFramerate = 60 for the whole run. Writes /workspace/tmp/xingtian_impl/report.txt, shots (*.png) and clip frames
    // under /tmp/xt_frames/<clip>/ (turned into mp4 by ffmpeg outside Unity).
    public partial class HellordGame
    {
        /// <summary>t1838 FX edge probe: renders one XTFX base material alone at pivot (0, 0) into a (2 half)^2 RT at 1 px = 1 world px (16 PPU) on transparent black,
        /// with the hook's live MPB (+ _GroundSq as the game sets it). Returns (opaque bbox width, height, furthest +x px from the pivot).</summary>
        Vector3 XtEdgePx1838(string mat, float fxTime, ZP[] ps, int half)
        {
            var m = XtFxMat1838(mat); if (m == null) return Vector3.zero; ZhFxQuad1625Init();
            int N = 2 * half; var rt = RenderTexture.GetTemporary(N, N, 0, RenderTextureFormat.ARGB32); var cb = new UnityEngine.Rendering.CommandBuffer();
            cb.SetRenderTarget(rt); cb.ClearRenderTarget(true, true, new Color(0, 0, 0, 0));
            float hu = half / 16f; cb.SetViewProjectionMatrices(Matrix4x4.TRS(new Vector3(0, 0, -5), Quaternion.identity, new Vector3(1, 1, -1)).inverse, Matrix4x4.Ortho(-hu, hu, -hu, hu, 0.1f, 20f));
            var mpb = new MaterialPropertyBlock(); mpb.SetVector("_Origin", Vector4.zero); mpb.SetFloat("_FxTime", fxTime); mpb.SetFloat("_Seed", 0.37f);
            if (m.HasProperty("_GroundSq")) mpb.SetFloat("_GroundSq", XtSq1838);
            foreach (var p in ps) mpb.SetFloat(p.n, p.v.x);
            cb.DrawMesh(_zfxQuad1625, Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(N / 16f, N / 16f, 1f)), m, 0, 0, mpb);
            Graphics.ExecuteCommandBuffer(cb); cb.Release();
            var prev = RenderTexture.active; RenderTexture.active = rt; var tx = new Texture2D(N, N, TextureFormat.RGBA32, false); tx.ReadPixels(new Rect(0, 0, N, N), 0, 0); tx.Apply(); RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            var px = tx.GetPixels32(); int x0 = N, y0 = N, x1 = -1, y1 = -1;
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { var c = px[y * N + x]; if (c.a > 127 && (c.r > 4 || c.g > 4 || c.b > 4 || true)) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; } }
            Object.Destroy(tx); if (x1 < 0) return Vector3.zero;
            return new Vector3(x1 - x0 + 1, y1 - y0 + 1, x1 + 1 - half);
        }
        System.Collections.IEnumerator XingtianPlaytestCo1838()
        {
            const string dir = "/workspace/tmp/xingtian_impl/fx_v5", fdir = "/tmp/xt_frames"; // t1838 HFX v5 captures (v4 stays in ../fx)
            var rep = new System.Text.StringBuilder(); int pass = 0, fail = 0; string ex = null;
            void Log(string m) { Debug.Log("[t1838] " + m); rep.AppendLine(m); }
            void Chk(string name, bool ok, string info) { if (ok) pass++; else fail++; Log((ok ? "PASS " : "FAIL ") + name + " | " + info); }
            int fxPass = 0, fxFail = 0; // HFX v3 checks are counted apart from the 71 kit checks
            void ChkFx(string name, bool ok, string info) { if (ok) fxPass++; else fxFail++; Log((ok ? "FX PASS " : "FX FAIL ") + name + " | " + info); }
            float FxSz(string mat, int c) { if (!XtHLast1838.TryGetValue(mat, out var v)) return -9f; return c == 0 ? v.x : c == 1 ? v.y : c == 2 ? v.z : v.w; }
            void FxSize(string name, string mat, int c, float wantPx) { float g = FxSz(mat, c); ChkFx(name + ": " + mat + " " + (c == 0 ? "_Radius" : c == 1 ? "_Length" : c == 2 ? "_Width" : "_ROut/_Reach") + " = live field x 16", Mathf.Abs(g - wantPx) < 0.01f, g.ToString("0.##") + " px vs " + wantPx.ToString("0.##") + " px"); }
            float Pm(string mat, string n) => XtHParams1838.TryGetValue(mat, out var d) && d.TryGetValue(n, out float v) ? v : float.NaN; // last MPB float drawn (v4 hook probe)
            Vector4 Rc(string mat) => XtHRect1838.TryGetValue(mat, out var r) ? r : new Vector4(float.NaN, 0, 0, 0);
            int FxN(string mat) => XtHByMat1838.TryGetValue(mat, out int n) ? n : 0;
            void FxDrawn(string name, params string[] mats) { var sb = new System.Text.StringBuilder(); bool ok = XtHfx1838; foreach (var m in mats) { int n = FxN(m); ok &= n > 0; sb.Append(m + " " + n + "  "); } ChkFx(name + " draws its HFX materials", ok, sb.ToString()); }
            Application.logMessageReceived += (c, st, ty) => { if (ty == LogType.Exception && ex == null && (st == null || !st.Contains("UnityEditor."))) ex = c + " @ " + st; }; // game exceptions only (editor Search indexing noise is ignored)
            yield return null;
#if UNITY_EDITOR
            try
            {
                var t = System.Type.GetType("Hellord.EditorTools.HellordMenu, Hellord.Editor");
                t?.GetMethod("ForceGameView1920x1080_1808", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)?.Invoke(null, null);
            }
            catch (System.Exception e) { Debug.LogWarning("[t1838] ForceGameView invoke failed: " + e.Message); }
            for (int g = 0; g < 8; g++) yield return null;
#endif
            System.IO.Directory.CreateDirectory(dir); System.IO.Directory.CreateDirectory(fdir);
            Log("screen " + Screen.width + "x" + Screen.height);
            Time.captureFramerate = 60; bool man0 = Manual716; Manual716 = false; // move-key dash direction (no player input in batch)
            var T = HellordTuning.I; T.xtFxHitStop1838 = false; /* the clips keep real timings; the hit-stop request is still counted (XtHitStops1838) */
            T.kit1618 = true; T.xtKit1838 = true; T.kitAnyPact1618 = false; T.kitSlotOverride1639 = false; T.kitBar1641 = true;
            PreloadStop1675();
            if (_unlock51 != null) for (int p = 0; p < _unlock51.Length; p++) _unlock51[p] = 0; // no ascendancy nodes: the kit's own numbers only
            _souls51 = 0; _sigils51 = 0; _pactPath51 = 3; _pactSel51 = 3; _pactSealed51 = true;
            ResetRun();
            _pactPath51 = 3; _pactSel51 = 3; _pactSealed51 = true; PactApply51();
            PreloadStop1675();
            pendingLevels = 0; mode = Mode.Play; _tmOpen = false; crit = 0f;
            var chop = new SkillInst { def = HData.Skill(SkillId.HeadsmansChop), level = 1 };
            skills.Clear(); skills.Add(chop); SetHeroLayers();
            Log("XtOn=" + XtOn1838 + " path=" + _pactPath51 + " KitOn=" + KitOn1666 + " offers=" + KitOffers1639().Count);
            Chk("kit active on pact path 3 (Blood Reaver)", XtOn1838 && KitOn1666, "XtOn=" + XtOn1838);
            { var off = KitOffers1639(); int m = 0, s2 = 0, u = 0; foreach (var c in off) { if (c.kit == 1) m++; else if (c.kit == 2) s2++; else u++; } Chk("kit offers 4 / 5 / 4", m == 4 && s2 == 5 && u == 4, m + "/" + s2 + "/" + u); }
            Chk("held axe overlay off for Xingtian (VH: no weapon)", !T.xtHeldAxe1838 && (_axeOv1567 == null || !_axeOv1567.enabled), "xtHeldAxe=" + T.xtHeldAxe1838 + " overlay=" + (_axeOv1567 != null && _axeOv1567.enabled));
            // room centre (ClampToRoom probes) -> the hero stands there; demons are dummies (no damage, no movement)
            Vector2 lo = _heroPos + new Vector2(-200, -200), hi = _heroPos + new Vector2(200, 200); ClampToRoom(ref lo, 6); ClampToRoom(ref hi, 6);
            Vector2 O = (lo + hi) * 0.5f; Log("room " + lo + " .. " + hi + " centre " + O);
            var placed = new List<Enemy>();
            void ClearAll() { foreach (var e in _en) if (e != null && e.alive) { e.alive = false; e.sr.gameObject.SetActive(false); } placed.Clear(); _blasts.Clear(); _xtZones1838.Clear(); _xtFalls1838.Clear(); _xtFis1838.Clear(); _xtBolts1838.Clear(); _pbCracks.Clear(); _xtGuardT1838 = 0f; ClearXtFx1838(); } // earlier skills (and earlier slam cracks erupting, and their FX)' live zones (e.g. the Curse field) must not touch the next check
            Enemy Put(Vector2 p, EType t = EType.Imp) { var e = SpawnEnemyAt(t, p); if (e == null) return null; e.pos = p; e.dmg = 0f; e.speed = 0.0001f; e.hp = e.maxHp = 1e5f; e.elite = false; placed.Add(e); return e; }
            void Home() { _heroPos = O; _heroVel37 = Vector2.zero; _dashT49 = 0f; _dashCd49 = 0f; hp = maxHp; _iframe = 0f; SnapCamera(); }
            void ProbeReset() { XtProbeOn1838 = true; XtProbeDmg1838.Clear(); XtProbeN1838.Clear(); XtProbeLast1838.Clear(); }
            int PN(Enemy e) => e != null && XtProbeN1838.TryGetValue(e.id, out int n) ? n : 0;
            float PL(Enemy e) => e != null && XtProbeLast1838.TryGetValue(e.id, out float v) ? v : 0f;
            System.Collections.IEnumerator F(int n)
            {
                for (int i = 0; i < n; i++)
                {
                    pendingLevels = 0; if (mode != Mode.Play && mode != Mode.Dead) mode = Mode.Play; chop.cd = 999f; /* the auto-cast Chop stays idle: every melee hit in this test is a direct Hit / Cast */
                    foreach (var e in _en) if (e != null && e.alive && !placed.Contains(e)) { e.alive = false; e.sr.gameObject.SetActive(false); }
                    yield return null;
                }
            }
            string clipName = null; int clipF = 0;
            System.Collections.IEnumerator Clip(string name, int n, int shotAt = -1, int atF = -1, System.Action at = null, System.Action<int> each = null)
            {
                string cd = fdir + "/" + name; System.IO.Directory.CreateDirectory(cd);
                foreach (var f in System.IO.Directory.GetFiles(cd, "*.png")) System.IO.File.Delete(f); // own scratch frames from an earlier run of this test
                clipName = name; clipF = 0;
                for (int i = 0; i < n; i++)
                {
                    ScreenCapture.CaptureScreenshot(cd + "/f" + i.ToString("0000") + ".png");
                    yield return F(1); clipF++; if (at != null && clipF == atF) at(); each?.Invoke(clipF);
                }
                yield return null; yield return null;
                if (shotAt >= 0) { string src = cd + "/f" + Mathf.Min(shotAt, n - 1).ToString("0000") + ".png"; for (int w = 0; w < 30 && !System.IO.File.Exists(src); w++) yield return null; if (System.IO.File.Exists(src)) System.IO.File.Copy(src, dir + "/" + name + ".png", true); }
                clipName = null;
            }
            System.Collections.IEnumerator Dash(Vector2 d) { _lastDir = d.normalized; _dashCd49 = 0f; HInput.AtDash = true; yield return F(1); HInput.AtDash = false; }
            System.Collections.IEnumerator Press(int which) { if (which == 1) HInput.AtRmb = true; else HInput.AtUlt = true; yield return F(1); HInput.AtRmb = HInput.AtUlt = false; }
            void Pick(int kit, int p) { ChooseKit1639(new Card { kind = CardKind.NewSkill, kit = kit, kitPick = p }); ZhMoveCd = ZhSpecCd = ZhUltCd = 0f; }
            bool Near(float a, float b, float tol = 0.02f) => Mathf.Abs(a - b) <= tol * Mathf.Max(1f, Mathf.Abs(b));
            // ring layout around c for a ground-oval radius r: in / out points on x and y axes (y uses the ground squash)
            float sq = HellFX.GroundYSquash;
            List<Vector2> RingPts(Vector2 c, float r) => new List<Vector2> { c + new Vector2(r * 0.6f, 0f), c + new Vector2(-r * 0.85f, 0f), c + new Vector2(0f, r * sq * 0.5f), c + new Vector2(r + 1.4f, 0f), c + new Vector2(0f, -(r * sq + 1.2f)), c + new Vector2(-(r + 1.6f), 0.3f) };
            void HitSet(string name, Vector2 c, float r, List<Enemy> es, Vector2[] pos0)
            {
                int bad = 0; var sb = new System.Text.StringBuilder();
                for (int i = 0; i < es.Count; i++) { var e = es[i]; bool want = InGroundOval(c, pos0[i], r, e.radius), hit = PN(e) > 0; if (want != hit) bad++; sb.Append((want ? "in" : "out") + (hit ? "/hit " : "/miss ")); }
                Chk(name + " hits match the live-radius oval (r " + r.ToString("0.##") + " u)", bad == 0 && es.Count > 0, sb.ToString());
            }
            Vector2[] Pos(List<Enemy> es) { var a = new Vector2[es.Count]; for (int i = 0; i < es.Count; i++) a[i] = es[i].pos; return a; }
            float kit = 0f;

            // ===================================================== MOVEMENT
            // M1 Shield Stampede
            ClearAll(); Home(); Pick(1, 1); int k = XtK1838(0, 1); ProbeReset();
            float W = ZkR1651(k, T.xtRushW1838), L = T49.dashDistU49;
            var lane = new List<Enemy> { Put(O + new Vector2(1.2f, 0f)), Put(O + new Vector2(2.4f, W * 0.4f)), Put(O + new Vector2(3.0f, -W * 0.45f)), Put(O + new Vector2(2.0f, W + 1.4f)), Put(O + new Vector2(-1.6f, 0f)), Put(O + new Vector2(L + W + 1.8f, 0f)) };
            var lp0 = Pos(lane); atMouse986 = O + Vector2.right * 4f; SnapCamera(); yield return F(4);
            yield return F(60); /* let the kit-pick banner clear before the capture */ yield return Dash(Vector2.right); yield return Clip("m1_shield_stampede", 40, 6);
            FxDrawn("M1", "XTFX5_Shield", "XTFX5_PathDust", "XTFX5_HitBurst", "XTFX5_StaggerPip"); FxSize("M1", "XTFX5_PathDust", 1, T49.dashDistU49 * 16f); FxSize("M1", "XTFX5_PathDust", 2, W * 16f); ChkFx("M1 PathDust passes the live _DashDur (T49 dash time)", Mathf.Abs(Pm("XTFX5_PathDust", "_DashDur") - T49.dashTimeS49) < 1e-4f, Pm("XTFX5_PathDust", "_DashDur").ToString("0.###"));
            { var fe = Put(O + new Vector2(-5f, 3f)); int fl0 = XtFlashes1838; fe.hitT = 0f; Hit(fe, 1f, ZkI1651(k), Vector2.zero); bool kitNoWhite = fe.hitT <= 0f && XtFlashes1838 == fl0 + 1 && Mathf.Abs(fe.tint948Amt - T.xtFxFlash1838) < 0.2f; fe.hitT = 0f; Hit(fe, 1f, chop, Vector2.zero); bool basicWhite = fe.hitT > 0f;
              ChkFx("flash cap: a kit hit flashes blood-tinted (" + T.xtFxFlash1838 + ", " + T.xtFxFlashS1838 + " s), never the white sprite flash (non-kit hits unchanged)", kitNoWhite && basicWhite, "kit white=" + (!kitNoWhite) + " basic white=" + basicWhite); fe.alive = false; fe.sr.gameObject.SetActive(false); placed.Remove(fe); }
            { int bad = 0; var sb = new System.Text.StringBuilder(); for (int i = 0; i < lane.Count; i++) { var e = lane[i]; Vector2 v = lp0[i] - O; bool want = Mathf.Abs(v.y) <= W * 0.5f + e.radius && v.x >= -e.radius && v.x <= L + W * 0.5f + e.radius; bool hit = PN(e) > 0; if (want != hit) bad++; sb.Append((want ? "in" : "out") + (hit ? "/hit " : "/miss ")); }
              Chk("M1 Shield Stampede strip hits = lane " + L.ToString("0.#") + " u x width " + W.ToString("0.##") + " u", bad == 0, sb.ToString()); }
            kit = ZkHit1651(k); Chk("M1 damage = kit hit x xtRushDmg", Near(PL(lane[0]), kit * T.xtRushDmg1838), PL(lane[0]).ToString("0.##") + " vs " + (kit * T.xtRushDmg1838).ToString("0.##"));
            Chk("M1 shoved sideways + staggered", lane[1].stun53 > 0f || (lane[1].pos - lp0[1]).magnitude > 0.5f, "moved " + (lane[1].pos - lp0[1]).magnitude.ToString("0.##") + " u, stun " + lane[1].stun53.ToString("0.##"));
            Chk("M1 cooldown set (xtRushCd)", Near(ZhMoveCd + 40f / 60f, ZkCd1651(k, T.xtRushCd1838), 0.05f), "ZhMoveCd " + ZhMoveCd.ToString("0.##"));
            Chk("M1 innate Bleed on hit", lane[0].bleedT > 0f, "bleedT " + lane[0].bleedT.ToString("0.##"));

            // M2 Earthshaker Leap (+ damage scaling + Bigger Area support)
            ClearAll(); Home(); Pick(1, 2); k = XtK1838(0, 2); ProbeReset();
            Vector2 aim = O + new Vector2(6f, 0f); atMouse986 = aim; float dist = T49.dashDistU49 * T.xtLeapDistMul1838; Vector2 land = O + Vector2.right * dist;
            float l1 = 0f; float R = ZkR1651(k, T.xtLeapR1838); var ring = new List<Enemy>(); foreach (var p in RingPts(land, R)) ring.Add(Put(p)); var rp0 = Pos(ring);
            int cr0 = _pbCracks.Count; SnapCamera(); yield return F(4);
            yield return Dash(Vector2.up); /* the leap ignores the move key: it goes to the cursor */ yield return Clip("m2_earthshaker_leap", 80, 16, 30, () => l1 = PL(ring[0])); // l1 read before the shared crack erupts (eruptDelayS1567)
            FxDrawn("M2", "XTFX5_LeapKick", "XTFX5_LeapAxe", "XTFX5_LeapImpact", "XTFX5_LeapDebris", "XTFX5_SlamCrack"); FxSize("M2", "XTFX5_LeapImpact", 0, R * 16f); FxSize("M2", "XTFX5_SlamCrack", 0, R * 16f * 0.8f);
            Chk("M2 leap lands toward the cursor at dash x xtLeapDistMul", (_heroPos - land).magnitude < 0.2f, "hero " + _heroPos + " want " + land);
            HitSet("M2 Earthshaker Leap", land, R, ring, rp0);
            kit = ZkHit1651(k); Chk("M2 damage = kit hit x xtLeapDmg", Near(l1, kit * T.xtLeapDmg1838), l1.ToString("0.##") + " vs " + (kit * T.xtLeapDmg1838).ToString("0.##"));
            Chk("M2 plants one shared slam crack at the landing", _pbCracks.Count >= 1 && (_pbCracks[_pbCracks.Count - 1].p - land).magnitude < 0.25f, "cracks " + cr0 + " -> " + _pbCracks.Count);
            // damage scaling Lv1 -> Lv3 and Bigger Area socket
            ZkI1651(k).level = 3; ClearAll(); Home(); ProbeReset(); ring.Clear(); foreach (var p in RingPts(land, R)) ring.Add(Put(p)); ZhMoveCd = 0f; yield return F(2); yield return Dash(Vector2.up); yield return F(30);
            float l3 = PL(ring[0]); Chk("damage scaling: Lv3 / Lv1 = LevelMul(3)", Near(l3 / Mathf.Max(0.01f, l1), HData.LevelMul(3) / HData.LevelMul(1)), (l3 / Mathf.Max(0.01f, l1)).ToString("0.###") + " vs " + (HData.LevelMul(3) / HData.LevelMul(1)).ToString("0.###"));
            ZkI1651(k).level = 1;
            var ba = HData.Support(SupportId.BiggerArea); Chk("supports: Bigger Area fits Leap", HData.Fits(ba, ZkI1651(k).def), "");
            ZkI1651(k).AddSupport(SupportId.BiggerArea); float R2 = ZkR1651(k, T.xtLeapR1838);
            ClearAll(); Home(); ProbeReset(); var edge = Put(land + new Vector2((R + R2) * 0.5f + 0.2f, 0f)); var edgeP = edge.pos; ZhMoveCd = 0f; yield return F(2); yield return Dash(Vector2.up); yield return F(30);
            Chk("supports: Bigger Area socketed widens the live radius and the hit (" + R.ToString("0.##") + " -> " + R2.ToString("0.##") + " u)", R2 > R && PN(edge) > 0 == InGroundOval(land, edgeP, R2, edge.radius), "edge hit=" + (PN(edge) > 0));
            ZkI1651(k).sup.Clear();
            Chk("supports: Bigger Area does NOT fit Gan Shield Guard / Dance / Fury / Fight On", !HData.Fits(ba, HData.Skill(SkillId.XtGanShieldGuard)) && !HData.Fits(ba, HData.Skill(SkillId.XtShieldAndAxeDance)) && !HData.Fits(ba, HData.Skill(SkillId.XtBerserkerFury)) && !HData.Fits(ba, HData.Skill(SkillId.XtFightOnHeadless)), "");
            { var du = HData.Support(SupportId.Duration); var bl = HData.Support(SupportId.Bleed); var fc = HData.Support(SupportId.FasterCasting); bool all = true; foreach (var id in XtIds1838) all &= HData.Fits(fc, HData.Skill(id));
              Chk("supports: Duration not on Stampede / Whirl / Roar; Bleed not on Dance / Fury / Fight On; Faster Casting on all 13", !HData.Fits(du, HData.Skill(SkillId.XtShieldStampede)) && !HData.Fits(du, HData.Skill(SkillId.XtWhirlingDanceStep)) && !HData.Fits(du, HData.Skill(SkillId.XtRoarOfTheHeadless)) && !HData.Fits(bl, HData.Skill(SkillId.XtShieldAndAxeDance)) && !HData.Fits(bl, HData.Skill(SkillId.XtBerserkerFury)) && !HData.Fits(bl, HData.Skill(SkillId.XtFightOnHeadless)) && all, ""); }

            // M3 Whirling Dance Step
            ClearAll(); Home(); Pick(1, 3); k = XtK1838(0, 3); ProbeReset(); R = ZkR1651(k, T.xtWhirlR1838);
            Vector2 endP = O + Vector2.right * T49.dashDistU49;
            var wh = new List<Enemy> { Put(O + new Vector2(-R * 0.5f, 0f)), Put(endP + new Vector2(R * 0.5f, 0f)), Put(O + new Vector2(T49.dashDistU49 * 0.5f, 0.2f)), Put(O + new Vector2(0f, R * sq + 1.5f)) };
            var wp0 = Pos(wh); atMouse986 = O + Vector2.right * 4f; SnapCamera(); yield return F(4);
            yield return Dash(Vector2.right); yield return Clip("m3_whirling_dance_step", 50, 10);
            FxDrawn("M3", "XTFX5_Whirl", "XTFX5_WhirlBack", "XTFX5_WhirlScuff", "XTFX5_HitBurst"); FxSize("M3", "XTFX5_Whirl", 0, R * 16f); FxSize("M3", "XTFX5_WhirlBack", 0, R * 16f);
            { int bad = 0; var sb = new System.Text.StringBuilder(); for (int i = 0; i < wh.Count; i++) { var e = wh[i]; int want = (InGroundOval(O, wp0[i], R, e.radius) ? 1 : 0) + (InGroundOval(endP, wp0[i], R, e.radius) ? 1 : 0); int got = PN(e); if (want != got) bad++; sb.Append(want + "/" + got + " "); }
              Chk("M3 two checks (start + end), each hits the live-radius oval (r " + R.ToString("0.##") + ")", bad == 0, "want/got " + sb); }
            kit = ZkHit1651(k); Chk("M3 damage = kit hit x xtWhirlDmg per check", Near(PL(wh[0]), kit * T.xtWhirlDmg1838), PL(wh[0]).ToString("0.##") + " vs " + (kit * T.xtWhirlDmg1838).ToString("0.##"));

            // M4 Gan Shield Guard
            ClearAll(); Home(); Pick(1, 4); k = XtK1838(0, 4); ProbeReset();
            var target = Put(O + new Vector2(6f, 0f)); atMouse986 = O + new Vector2(5f, 0f); SnapCamera(); yield return F(4);
            yield return Dash(Vector2.up); yield return F(20);
            Vector2 hc = _heroPos; Chk("M4 guard is up after the dash with " + T.xtGuardN1838 + " charges", _xtGuardT1838 > 0f && _xtGuardN1838 == T.xtGuardN1838, "t " + _xtGuardT1838.ToString("0.##") + " n " + _xtGuardN1838);
            atMouse986 = hc + new Vector2(5f, 0f);
            int hh0 = heroHits; float hpG = hp; _iframe = 0f;
            for (int i = 0; i < T.xtGuardN1838; i++) Fire49(hc + new Vector2(3f, 0.1f * i), new Vector2(-8f, 0f), 0.15f, 3f, Color.red, "test");
            yield return Clip("m4_gan_shield_guard", 40, 22);
            FxDrawn("M4", "XTFX5_Guard", "XTFX5_GuardTick", "XTFX5_Absorb", "XTFX5_Bolt"); ChkFx("M4 GuardTick passes _Arc = xtGuardArc and the live paint radius", Mathf.Abs(Pm("XTFX5_GuardTick", "_Arc") - T.xtGuardArc1838) < 1e-3f && Mathf.Abs(Pm("XTFX5_GuardTick", "_Radius") - T.xtFxGuardTickR1838) < 1e-3f, "_Arc " + Pm("XTFX5_GuardTick", "_Arc") + " _Radius " + Pm("XTFX5_GuardTick", "_Radius"));
            Chk("M4 front bullets absorbed (no hero hit) and thrown back as bolts", heroHits == hh0 && XtGuardCatches1838 >= T.xtGuardN1838, "heroHits +" + (heroHits - hh0) + " catches " + XtGuardCatches1838 + " bolts " + XtBolts1838);
            kit = ZkHit1651(k); Chk("M4 bolt hits the nearest demon for kit hit x xtGuardDmg", PN(target) > 0 && Near(PL(target), kit * T.xtGuardDmg1838), "n " + PN(target) + " dmg " + PL(target).ToString("0.##") + " vs " + (kit * T.xtGuardDmg1838).ToString("0.##"));
            _iframe = 0f; hh0 = heroHits; Fire49(_heroPos + new Vector2(3f, 0f), new Vector2(-8f, 0f), 0.15f, 3f, Color.red, "test"); yield return F(30);
            Chk("M4 after the charges are spent, bullets hit you", heroHits > hh0, "heroHits +" + (heroHits - hh0));
            ZhMoveCd = 0f; yield return Dash(Vector2.up); yield return F(20); _iframe = 0f; hh0 = heroHits; atMouse986 = _heroPos + new Vector2(5f, 0f);
            Fire49(_heroPos + new Vector2(-3f, 0f), new Vector2(8f, 0f), 0.15f, 3f, Color.red, "test"); yield return F(30);
            Chk("M4 bullets from behind (outside the " + T.xtGuardArc1838 + " deg front arc) still hit", heroHits > hh0, "heroHits +" + (heroHits - hh0));

            // ===================================================== SPECIALS
            // S1 Mark of the Headsman
            ClearAll(); Home(); Pick(2, 1); k = XtK1838(1, 1); ProbeReset(); R = ZkR1651(k, T.xtMarkR1838);
            Vector2 mc = O + new Vector2(3f, 0f); var markE = Put(mc); var near = new List<Enemy>(); foreach (var p in RingPts(mc, R)) near.Add(Put(p)); var np0 = Pos(near);
            atMouse986 = mc; SnapCamera(); yield return F(4); yield return Press(1); yield return F(2);
            Chk("S1 marks the demon nearest the cursor", _xtMark1838 == markE, "mark " + (_xtMark1838 != null ? _xtMark1838.id.ToString() : "none"));
            markE.hp = markE.maxHp = 300f; Hit(markE, 120f, chop, Vector2.zero); yield return F(2); float bank = _xtMarkBank1838;
            Hit(markE, 1000f, chop, Vector2.zero); float bank2 = 120f + 180f; /* kill: banks only the 180 actually dealt */
            yield return Clip("s1_mark_of_the_headsman", 36, 3);
            HitSet("S1 Mark burst", mc, R, near, np0);
            FxDrawn("S1", "XTFX5_Mark", "XTFX5_MarkPip", "XTFX5_MarkWave");
            { var hr = Rc("XTFX5_Mark"); int ho = XtHOrder1838.TryGetValue("XTFX5_Mark", out int hoo) ? hoo : -99999; float hd = XtHeadPx1838(markE); Vector2 mpv = XtHPivotLast1838.TryGetValue("XTFX5_Mark", out var mpp) ? mpp : Vector2.zero;
              ChkFx("S1 Mark rect = (-23,-2,46,64) from the tuning fields", Mathf.Approximately(hr.x, -23f) && Mathf.Approximately(hr.y, -2f) && Mathf.Approximately(hr.z, 46f) && Mathf.Approximately(hr.w, 64f), hr.ToString());
              ChkFx("S1 Mark sorts above the floating damage numbers (order >= HordeFX.numberSortingOrder + xtFxMarkAboveNum)", ho >= HordeFX.I.numberSortingOrder + T.xtFxMarkAboveNum1838 && ho >= XtHOrd1838(XtTO, markE.pos, false), "glyph " + ho + " vs numbers " + HordeFX.I.numberSortingOrder);
              ChkFx("S1 Mark sits at feet + (0, _Head) (XtHeadPx = the damage-number spawn height)", Mathf.Abs((mpv.y - markE.pos.y) * 16f - hd) < 0.6f, ((mpv.y - markE.pos.y) * 16f).ToString("0.#") + " px vs head " + hd.ToString("0.#") + " px");
              ChkFx("S1 MarkPip is never spawned at 0 (_Count 0 = auto-fill crown)", FxN("XTFX5_MarkPip") > 0 && XtHCountMin1838.TryGetValue("XTFX5_MarkPip", out float mcm) && mcm >= 1f, XtHCountMin1838.TryGetValue("XTFX5_MarkPip", out float mcm2) ? "min _Count " + mcm2 : "no pip drawn"); }
            FxSize("S1", "XTFX5_MarkWave", 0, R * 16f);
            Chk("S1 burst = xtMarkShare x bank (damage actually dealt, banked once)", Near(XtLastMarkBurst1838, T.xtMarkShare1838 * bank2, 0.05f) && XtMarkBursts1838 >= 1, "burst " + XtLastMarkBurst1838.ToString("0.#") + " vs " + (T.xtMarkShare1838 * bank2).ToString("0.#") + " (bank after hit 1: " + bank.ToString("0.#") + ")");
            Chk("S1 burst applies Bleed", near[0].bleedT > 0f, "bleedT " + near[0].bleedT.ToString("0.##"));
            // expiry path (real 8 s wait at 60 fps fixed step)
            ProbeReset(); var m2 = Put(mc + new Vector2(0.5f, 0.2f)); ZhSpecCd = 0f; atMouse986 = m2.pos; yield return F(2); yield return Press(1); Hit(m2, 50f, chop, Vector2.zero); int mb0 = XtMarkBursts1838;
            yield return F(Mathf.CeilToInt(ZkDur1651(k, T.xtMarkLife1838) * 60f) + 10);
            Chk("S1 mark expires after xtMarkLife and bursts once", XtMarkBursts1838 == mb0 + 1 && _xtMark1838 == null, "bursts +" + (XtMarkBursts1838 - mb0));

            // S2 Sundering Curse (+ Armour Broken)
            ClearAll(); Home(); Pick(2, 2); k = XtK1838(1, 2); ProbeReset(); R = ZkR1651(k, T.xtBreakR1838);
            Vector2 cc = O + new Vector2(2.5f, 0f); var cz = new List<Enemy>(); foreach (var p in RingPts(cc, R)) cz.Add(Put(p)); var cp0 = Pos(cz);
            atMouse986 = cc; SnapCamera(); yield return F(4); yield return Press(1); yield return F(Mathf.FloorToInt(T.xtBreakDelay1838 * 60f) - 10);
            bool early = false; foreach (var e in cz) early |= XtBroken1838(e);
            Chk("S2 nothing is broken before xtBreakDelay", !early, ""); ChkFx("S2 SunderZone stays silent until xtBreakDelay (not drawn yet)", FxN("XTFX5_SunderZone") == 0, "draws " + FxN("XTFX5_SunderZone"));
            yield return Clip("s2_sundering_curse", 40, 30);
            { int bad = 0; var sb = new System.Text.StringBuilder(); for (int i = 0; i < cz.Count; i++) { bool want = InGroundOval(cc, cp0[i], R, cz[i].radius), got = XtBroken1838(cz[i]); if (want != got) bad++; sb.Append((want ? "in" : "out") + (got ? "/broken " : "/clean ")); }
              Chk("S2 Armour Broken = inside the live-radius oval (r " + R.ToString("0.##") + ")", bad == 0, sb.ToString()); }
            FxDrawn("S2", "XTFX5_SunderZone", "XTFX5_ArmourBroken"); FxSize("S2", "XTFX5_SunderZone", 0, R * 16f);
            { var bt = cz[0]; Color c0 = bt.sr.color; bt.freezeT = 1f; yield return F(1); Color cF = bt.sr.color; bt.freezeT = 0f; yield return F(1); Color cK = bt.sr.color; var bc = T.xtBreakTint1838; bool brass = Mathf.Abs(c0.r - bc.r) < 0.01f && Mathf.Abs(c0.b - bc.b) < 0.01f;
              ChkFx("Armour Broken tint: SpriteRenderer brass multiply; Frozen wins over Broken", brass && cF == Color.white && Mathf.Abs(cK.b - bc.b) < 0.01f && cz[3].sr.color == Color.white, "broken " + c0 + " frozen " + cF + " clean " + cz[3].sr.color); }
            // amp: Physical x (1 + amp); non-Physical unchanged; x Shock; stacks with Curse (both live, curse still explodes)
            var brk = cz[0]; var cln = Put(O + new Vector2(-6f, 2f)); var fb = new SkillInst { def = HData.Skill(SkillId.Fireball), level = 1 };
            ProbeReset(); Hit(brk, 10f, chop, Vector2.zero); Hit(cln, 10f, chop, Vector2.zero); float rPhys = PL(brk) / Mathf.Max(0.01f, PL(cln));
            ProbeReset(); Hit(brk, 10f, fb, Vector2.zero); Hit(cln, 10f, fb, Vector2.zero); float rFire = PL(brk) / Mathf.Max(0.01f, PL(cln));
            Chk("Armour Broken: Physical hits x (1 + xtBreakAmp), non-Physical x1", Near(rPhys, 1f + T.xtBreakAmp1838) && Near(rFire, 1f), "phys " + rPhys.ToString("0.###") + " fire " + rFire.ToString("0.###"));
            brk.shockT = 2f; brk.shockAmp = 0.25f; cln.shockT = 0f; ProbeReset(); Hit(brk, 10f, chop, Vector2.zero); Hit(cln, 10f, chop, Vector2.zero); float rShock = PL(brk) / Mathf.Max(0.01f, PL(cln)); brk.shockT = 0f;
            Chk("Armour Broken x Shock is multiplicative", Near(rShock, (1f + T.xtBreakAmp1838) * 1.25f), rShock.ToString("0.###") + " vs " + ((1f + T.xtBreakAmp1838) * 1.25f).ToString("0.###"));
            ApplyStatus(brk, Status.Curse, 10f, 1f, chop); ProbeReset(); Hit(brk, 10f, chop, Vector2.zero); Hit(cln, 10f, chop, Vector2.zero); float rCurse = PL(brk) / Mathf.Max(0.01f, PL(cln));
            int bl0 = _blasts.Count; brk.hp = 1f; Hit(brk, 50f, chop, Vector2.zero); bool blast = false; for (int i = bl0; i < _blasts.Count; i++) blast |= _blasts[i].kind == 3;
            Chk("Armour Broken stacks with Curse: both live, amp kept, curse still explodes on death", Near(rCurse, 1f + T.xtBreakAmp1838) && blast, "amp " + rCurse.ToString("0.###") + " curse blast " + blast);
            var brk2 = cz[1]; bool cl2 = brk2.curseT > 0f; ProbeReset(); bl0 = _blasts.Count; brk2.hp = 1f; Hit(brk2, 50f, chop, Vector2.zero); bool blast2 = false; for (int i = bl0; i < _blasts.Count; i++) blast2 |= _blasts[i].kind == 3;
            Chk("Armour Broken alone does NOT explode on death", !cl2 && !blast2, "");
            // weakness: contact and bullets from a broken demon deal xtBreakWeak less
            var b3 = cz[2]; float hpA = maxHp; hp = hpA; _iframe = 0f; _hurtBy53 = b3; HurtHero(10f, "t", false, true); float dB = hpA - hp; hp = hpA; _iframe = 0f; _hurtBy53 = cln; HurtHero(10f, "t", false, true); float dC = hpA - hp; hp = hpA;
            _iframe = 0f; _xtBulletBy1838 = b3; HurtHero(10f, "t"); float bB = hpA - hp; hp = hpA; _iframe = 0f; _xtBulletBy1838 = cln; HurtHero(10f, "t"); float bC = hpA - hp; hp = hpA;
            Chk("Armour Broken: their contact + bullet damage x (1 - xtBreakWeak)", Near(dB / Mathf.Max(0.01f, dC), 1f - T.xtBreakWeak1838) && Near(bB / Mathf.Max(0.01f, bC), 1f - T.xtBreakWeak1838), "contact " + (dB / Mathf.Max(0.01f, dC)).ToString("0.###") + " bullet " + (bB / Mathf.Max(0.01f, bC)).ToString("0.###"));
            { var e = Put(O + new Vector2(-5f, -2f)); XtApplyBreak1838(e, 4f, 0.10f); XtApplyBreak1838(e, 6f, 0.25f); XtApplyBreak1838(e, 4f, 0.15f); Chk("Armour Broken: refresh keeps the higher amp, timer = the new duration", Near(e.xtBrkAmp1838, 0.25f) && Near(e.xtBrk1838 - runTime, 4f, 0.05f), "amp " + e.xtBrkAmp1838 + " left " + (e.xtBrk1838 - runTime).ToString("0.##")); }

            // S3 Roar of the Headless (+ aftershock on Chop)
            ClearAll(); Home(); Pick(2, 3); k = XtK1838(1, 3); ProbeReset(); R = ZkR1651(k, T.xtRoarR1838);
            var rz = new List<Enemy>(); foreach (var p in RingPts(O, R)) rz.Add(Put(p)); var rzp = Pos(rz); SnapCamera(); yield return F(4);
            yield return Press(1); yield return Clip("s3_roar_of_the_headless", 48, 15);
            HitSet("S3 Roar", O, R, rz, rzp);
            FxDrawn("S3", "XTFX5_Roar", "XTFX5_RoarGround", "XTFX5_StunPip"); FxSize("S3", "XTFX5_Roar", 0, R * 16f); FxSize("S3", "XTFX5_RoarGround", 0, R * 16f);
            kit = ZkHit1651(k); Chk("S3 damage = kit hit x xtRoarDmg; stuns; " + T.xtRoarCharges1838 + " aftershock charges", Near(PL(rz[0]), kit * T.xtRoarDmg1838) && _xtRoarN1838 == T.xtRoarCharges1838, PL(rz[0]).ToString("0.##") + " vs " + (kit * T.xtRoarDmg1838).ToString("0.##") + " charges " + _xtRoarN1838);
            ClearAll(); Home(); ProbeReset(); var ch1 = Put(O + new Vector2(1.2f, 0f)); float wr = ZkR1651(k, T.chopWaveRU1567); var ch2 = Put(ch1.pos + new Vector2(wr * 0.6f + 1.2f, 0f)); atMouse986 = O + new Vector2(3f, 0f); yield return F(2);
            int af0 = XtAftershocks1838; _basicAim1517 = true; XtArmAfter1838(); CastHeadsmansChop1567(chop, 10f); yield return F(6);
            FxDrawn("S3 aftershock", "XTFX5_BloodWave"); FxSize("S3 aftershock", "XTFX5_BloodWave", 0, wr * 16f);
            Chk("S3 a Chop that hits spends one charge for one aftershock (r = chopWaveRU x area)", XtAftershocks1838 == af0 + 1 && _xtRoarN1838 == T.xtRoarCharges1838 - 1 && PN(ch2) > 0 == InGroundOval(ch1.pos, ch2.pos, wr, ch2.radius), "aftershocks +" + (XtAftershocks1838 - af0) + " charges " + _xtRoarN1838 + " ch2 hit " + (PN(ch2) > 0));

            // S4 Shield-and-Axe Dance
            ClearAll(); Home(); Pick(2, 4); k = XtK1838(1, 4); ProbeReset(); var dz = Put(O + new Vector2(1.2f, 0f)); atMouse986 = dz.pos; yield return F(2);
            yield return Press(1); for (int i = 0; i < 12; i++) Hit(dz, 1f, chop, Vector2.zero);
            yield return Clip("s4_shield_and_axe_dance", 40, 20);
            FxDrawn("S4", "XTFX5_Dance", "XTFX5_DanceBack", "XTFX5_DanceEcho", "XTFX5_DanceEchoBack", "XTFX5_DancePip");
            { var dr = Rc("XTFX5_Dance"); var pr = Rc("XTFX5_DancePip"); ChkFx("S4 Dance rect (-81,-37,162,130) and pip rect (-44,14,88,46) (HOOKS v5)", dr == new Vector4(-81, -37, 162, 130) && pr == new Vector4(-44, 14, 88, 46), dr + " / " + pr);
              ChkFx("S4 DancePip never spawned at 0 stacks; _Count = the live stacks (cap " + T.xtDanceCap1838 + "), _RingMax = xtDanceCap", XtHCountMin1838.TryGetValue("XTFX5_DancePip", out float dcm) && dcm >= 1f && Mathf.Approximately(Pm("XTFX5_DancePip", "_Count"), XtDanceStacks1838) && Mathf.Approximately(Pm("XTFX5_DancePip", "_RingMax"), T.xtDanceCap1838), "min " + (XtHCountMin1838.TryGetValue("XTFX5_DancePip", out float dcm2) ? dcm2 : -1f) + " last " + Pm("XTFX5_DancePip", "_Count") + " stacks " + XtDanceStacks1838); }
            _basic1517 = chop; float cdk = XtBasicCdK1838(chop), mvm = XtMoveMul1838();
            Chk("S4 melee hits stack up to xtDanceCap; attack + move speed per stack", XtDanceStacks1838 == T.xtDanceCap1838 && Near(cdk, 1f / (1f + T.xtDanceCap1838 * T.xtDanceAtk1838)) && Near(mvm, 1f + T.xtDanceCap1838 * T.xtDanceMove1838), "stacks " + XtDanceStacks1838 + " cdK " + cdk.ToString("0.###") + " move " + mvm.ToString("0.###"));
            yield return F(Mathf.CeilToInt(ZkDur1651(k, T.xtDanceDur1838) * 60f));
            Chk("S4 stacks drop when the dance ends", XtDanceStacks1838 == 0 && Near(XtMoveMul1838(), 1f), "stacks " + XtDanceStacks1838);

            // S5 Blood Rite (+ life floor)
            ClearAll(); Home(); Pick(2, 5); k = XtK1838(1, 5); ProbeReset(); R = ZkR1651(k, T.xtRiteR1838);
            Vector2 rc = O + new Vector2(2.5f, 0f); var rt = new List<Enemy>(); foreach (var p in RingPts(rc, R)) rt.Add(Put(p)); var rtp = Pos(rt); atMouse986 = rc; yield return F(2);
            float hp0 = hp; yield return Press(1); float spent = hp0 - hp;
            Chk("S5 costs xtRiteCost of current life", Near(spent, T.xtRiteCost1838 * hp0), spent.ToString("0.##") + " vs " + (T.xtRiteCost1838 * hp0).ToString("0.##"));
            yield return Clip("s5_blood_rite", 40, 20);
            FxDrawn("S5", "XTFX5_BloodPool", "XTFX5_BloodMotes"); FxSize("S5", "XTFX5_BloodPool", 0, R * 16f); FxSize("S5", "XTFX5_BloodMotes", 0, R * 16f);
            { int bad = 0; var sb = new System.Text.StringBuilder(); for (int i = 0; i < rt.Count; i++) { bool want = InGroundOval(rc, rtp[i], R, rt[i].radius), got = rt[i].bleedT > 0f && rt[i].xtRite1838 > runTime; if (want != got) bad++; sb.Append((want ? "in" : "out") + (got ? "/aggr " : "/no ")); }
              Chk("S5 demons inside the live-radius oval bleed (aggravated)", bad == 0, sb.ToString()); }
            Chk("S5 aggravated bleed ticks x xtRiteAggro", Near(XtBleedK1838(rt[0]), T.xtRiteAggro1838), XtBleedK1838(rt[0]).ToString("0.##"));
            hp = maxHp * 0.5f; float hpH = hp; _xtRiteHealBudget1838 = T.xtRiteHealCap1838; Hit(rt[0], 1f, chop, Vector2.zero);
            Chk("S5 melee hit on a demon inside heals xtRiteHeal", Near(hp - hpH, T.xtRiteHeal1838 * 1f, 0.3f) && hp > hpH, "+" + (hp - hpH).ToString("0.###"));
            hpH = hp; for (int i = 0; i < 20; i++) Hit(rt[0], 1f, chop, Vector2.zero); Chk("S5 heal capped at xtRiteHealCap per second", hp - hpH <= T.xtRiteHealCap1838 + 0.01f, "+" + (hp - hpH).ToString("0.##") + " in one frame");
            ZhSpecCd = 0f; hp = maxHp * (T.xtLifeFloor1838 + 0.02f); hp0 = hp; int z0 = _xtZones1838.Count; yield return Press(1);
            Chk("life floor: spend stops at xtLifeFloor x max", Near(hp, maxHp * T.xtLifeFloor1838, 0.01f) && _xtZones1838.Count == z0 + 1, "hp " + hp.ToString("0.##") + " floor " + (maxHp * T.xtLifeFloor1838).ToString("0.##"));
            ZhSpecCd = 0f; hp = maxHp * 0.3f; hp0 = hp; z0 = _xtZones1838.Count; yield return Press(1);
            Chk("life floor: below the floor the spend is 0 and the skill still fires", Near(hp, hp0, 0.001f) && _xtZones1838.Count == z0 + 1, "hp " + hp0.ToString("0.##") + " -> " + hp.ToString("0.##"));
            hp = maxHp;

            // ===================================================== ULTIMATES
            // U1 Heaven-Cleaver
            ClearAll(); Home(); Pick(3, 1); k = XtK1838(2, 1); ProbeReset(); XtCleaverHits1838 = 0; ZhUltCd = 0f;
            var cv = Put(O + new Vector2(1f, 0f)); cv.bleedT = 0f; Hit(cv, 1f, chop, Vector2.zero); int c1 = XtCleaverHits1838; // first hit: not bleeding yet -> no count
            for (int i = 0; i < 40; i++) Hit(cv, 1f, chop, Vector2.zero);
            var fbI = new SkillInst { def = HData.Skill(SkillId.Fireball), level = 1 }; int c2 = XtCleaverHits1838; Hit(cv, 1f, fbI, Vector2.zero);
            Chk("U1 counts melee hits on bleeding demons only, caps at xtCleaverNeed, arms", c1 == 0 && c2 == T.xtCleaverNeed1838 && XtCleaverHits1838 == c2 && XtUltArmed1838, "first " + c1 + " after " + c2 + " armed " + XtUltArmed1838);
            ClearAll(); Home(); ProbeReset(); Vector2 cvc = O + new Vector2(3f, 0f); R = ZkR1651(k, T.xtCleaverR1838); var cz2 = new List<Enemy>(); foreach (var p in RingPts(cvc, R)) cz2.Add(Put(p)); var cz2p = Pos(cz2); atMouse986 = cvc; yield return F(2);
            int cr1 = _pbCracks.Count; yield return Press(2); int n0 = PN(cz2[0]); yield return Clip("u1_heaven_cleaver", 100, 30);
            FxDrawn("U1", "XTFX5_CleaverShadow", "XTFX5_CleaverTick", "XTFX5_CleaverAxe", "XTFX5_CleaverGround", "XTFX5_CleaverDebris", "XTFX5_SlamCrack"); FxSize("U1", "XTFX5_CleaverShadow", 0, R * 16f); FxSize("U1", "XTFX5_CleaverTick", 0, R * 16f); FxSize("U1", "XTFX5_CleaverGround", 0, R * 16f); ChkFx("U1 CleaverTick _RingT = xtCleaverFall; CleaverAxe rect (-125,-21,250,322)", Mathf.Abs(Pm("XTFX5_CleaverTick", "_RingT") - T.xtCleaverFall1838) < 1e-4f && Rc("XTFX5_CleaverAxe") == new Vector4(-125, -21, 250, 322), Pm("XTFX5_CleaverTick", "_RingT") + " / " + Rc("XTFX5_CleaverAxe"));
            Chk("U1 the axe falls after xtCleaverFall (no hit at press)", n0 == 0, "");
            HitSet("U1 Heaven-Cleaver", cvc, R, cz2, cz2p);
            kit = ZkHit1651(k); Chk("U1 damage = kit hit x xtCleaverDmg; count spent; crack planted", Near(PL(cz2[0]), kit * T.xtCleaverDmg1838) && XtCleaverHits1838 == 0 && _pbCracks.Count >= 1, PL(cz2[0]).ToString("0.#") + " vs " + (kit * T.xtCleaverDmg1838).ToString("0.#"));

            // U2 Berserker Fury (+ Rage)
            ClearAll(); Home(); Pick(3, 2); k = XtK1838(2, 2); ProbeReset(); XtRage1838 = 0; ZhUltCd = 0f;
            var rg = Put(O + new Vector2(1f, 0f)); var rgE = Put(O + new Vector2(1f, 1f)); rgE.elite = true;
            Hit(rg, 1f, chop, Vector2.zero); int r1 = XtRage1838; Hit(rgE, 1f, chop, Vector2.zero); int r2 = XtRage1838; _iframe = 0f; HurtHero(5f, "t"); int r3 = XtRage1838;
            Chk("Rage: +xtRageOnHit normal, +xtRageOnElite elite, +xtRageOnTaken per hit taken", r1 == T.xtRageOnHit1838 && r2 - r1 == T.xtRageOnElite1838 && r3 - r2 == T.xtRageOnTaken1838, r1 + " / " + (r2 - r1) + " / " + (r3 - r2));
            hp = maxHp; float spendHp = hp; XtSpendLife1838(1f); Chk("Rage: life costs do not fill Rage", XtRage1838 == r3, ""); hp = maxHp;
            int rg0 = XtRage1838; yield return F(Mathf.CeilToInt(T.xtRageGrace1838 * 60f) - 6); int rgG = XtRage1838; yield return F(120); int rgD = XtRage1838;
            Chk("Rage: no decay inside xtRageGrace, then xtRageDecay per s", rgG == rg0 && Mathf.Abs((rgG - rgD) - Mathf.Min(rgG, 2f * T.xtRageDecay1838 - 1f)) <= 2f, rg0 + " -> grace " + rgG + " -> +2 s " + rgD);
            for (int i = 0; i < 200; i++) Hit(rg, 1f, chop, Vector2.zero);
            Chk("Rage fills to xtRageNeed (cap) and arms Berserker Fury", XtRage1838 == T.xtRageNeed1838 && XtUltArmed1838, XtRage1838 + "/" + T.xtRageNeed1838);
            yield return Press(2); yield return Clip("u2_berserker_fury", 50, 20);
            FxDrawn("U2", "XTFX5_Fury", "XTFX5_FuryBack"); ChkFx("U2 FuryBack sorts behind the hero, Fury in front", XtHOrder1838["XTFX5_FuryBack"] < ZhHeroOrd1625 && XtHOrder1838["XTFX5_Fury"] > ZhHeroOrd1625, XtHOrder1838["XTFX5_FuryBack"] + " / hero " + ZhHeroOrd1625 + " / " + XtHOrder1838["XTFX5_Fury"]); { var hc2 = _heroBase.color; var ft = T.xtFuryTint1838; ChkFx("U2 hero tint = SpriteRenderer multiply (" + ft + ")", Mathf.Abs(hc2.g - ft.g) < 0.02f && Mathf.Abs(hc2.b - ft.b) < 0.02f, hc2.ToString()); }
            Chk("U2 press spends Rage to 0 and starts the fury", XtRage1838 == 0 && _xtFuryUntil1838 > runTime, "rage " + XtRage1838);
            for (int i = 0; i < 20; i++) Hit(rg, 1f, chop, Vector2.zero); Chk("Rage does not fill during the fury / cooldown", XtRage1838 == 0, "rage " + XtRage1838);
            var plain = Put(O + new Vector2(-4f, 0f)); ProbeReset(); Hit(plain, 10f, fbI, Vector2.zero); float fd = PL(plain);
            hp = maxHp; _iframe = 0f; HurtHero(4f, "t"); float tk = maxHp - hp; hp = maxHp; float fk = XtBleedK1838(plain), fcd = XtBasicCdK1838(chop);
            _xtFuryUntil1838 = 0f; ProbeReset(); Hit(plain, 10f, fbI, Vector2.zero); float nd = PL(plain); _iframe = 0f; HurtHero(4f, "t"); float tn = maxHp - hp; hp = maxHp;
            Chk("U2 fury: damage x xtFuryDmg, taken x xtFuryTaken, bleed ticks x xtFuryBleed, basics +xtFuryAtk", Near(fd / Mathf.Max(0.01f, nd), T.xtFuryDmg1838) && Near(tk / Mathf.Max(0.01f, tn), T.xtFuryTaken1838) && Near(fk, T.xtFuryBleed1838) && Near(fcd, 1f / (1f + T.xtFuryAtk1838)), "dmg " + (fd / Mathf.Max(0.01f, nd)).ToString("0.###") + " taken " + (tk / Mathf.Max(0.01f, tn)).ToString("0.###") + " bleedK " + fk + " cdK " + fcd.ToString("0.###"));

            // U3 Fight On, Headless
            ClearAll(); Home(); Pick(3, 3); k = XtK1838(2, 3); ProbeReset(); ZhUltCd = 0f; _xtFightLatch1838 = false; _xtFightUntil1838 = 0f; _xtFightPayLeft1838 = 0f;
            hp = maxHp * 0.5f; yield return F(2); bool a50 = XtUltArmed1838; hp = maxHp * (T.xtFightArm1838 - 0.05f); yield return F(2); bool aLow = XtUltArmed1838; hp = maxHp * 0.5f; yield return F(2); bool aMid = XtUltArmed1838; hp = maxHp * (T.xtFightDisarm1838 + 0.05f); yield return F(2); bool aHigh = XtUltArmed1838;
            Chk("U3 latch: arms below xtFightArm, stays armed until above xtFightDisarm", !a50 && aLow && aMid && !aHigh, a50 + " " + aLow + " " + aMid + " " + aHigh);
            hp = maxHp * 0.3f; yield return F(2); var fo = Put(O + new Vector2(1f, 0f)); yield return Press(2);
            float hpF = hp; _iframe = 0f; HurtHero(15f, "t"); float bankF = _xtFightBank1838; Hit(fo, 1f, chop, Vector2.zero); float healF = hp - hpF;
            yield return Clip("u3_fight_on_headless", 30, 10);
            FxDrawn("U3", "XTFX5_FightOn", "XTFX5_Absorb");
            Chk("U3 enemy damage is banked (not applied); melee hits heal xtFightHeal x max", bankF > 0f && Near(healF, T.xtFightHeal1838 * maxHp, 0.05f), "bank " + bankF.ToString("0.##") + " heal " + healF.ToString("0.##"));
            hp = 5f; _xtFightBank1838 = 60f; _xtFightUntil1838 = runTime + 0.02f; yield return F(Mathf.CeilToInt(T.xtFightPay1838 * 60f) + 20);
            FxDrawn("U3 payout", "XTFX5_Payout", "XTFX5_PayoutPool");
            Chk("U3 payout bleeds the bank over xtFightPay and cannot take you below 1 HP", hp >= 1f - 1e-3f && hp <= 1.01f && _xtFightPayLeft1838 <= 0.01f && mode != Mode.Dead, "hp " + hp.ToString("0.###"));
            hp = maxHp;

            // U4 Mountain-Splitter
            ClearAll(); Home(); Pick(3, 4); k = XtK1838(2, 4); ProbeReset(); ZhUltCd = 0f; float Ls = ZkR1651(k, T.xtSunderLen1838), Ws = ZkR1651(k, T.xtSunderW1838);
            Vector2 sd = Vector2.right; atMouse986 = O + sd * 6f;
            var fz = new List<Enemy> { Put(O + new Vector2(1.5f, 0.3f)), Put(O + new Vector2(Ls * 0.5f, -Ws * 0.4f)), Put(O + new Vector2(Ls - 0.5f, 0f)), Put(O + new Vector2(4f, Ws + 1.2f)), Put(O + new Vector2(-2f, 0f)) };
            var fzp = Pos(fz); yield return F(2); hp0 = hp; yield return Press(2); float spentS = hp0 - hp;
            Chk("U4 costs xtSunderCost of current life", Near(spentS, T.xtSunderCost1838 * hp0), spentS.ToString("0.##") + " vs " + (T.xtSunderCost1838 * hp0).ToString("0.##"));
            int u4Lead = 0; float u4MaxPr = 0f, u4PrAtErupt = -1f; int u4EruptF = -1, u4nB = -1; bool u4Slow = false; float u4Slow1 = 0f, u4Slow2 = 0f; int[] u4Pn45 = null; float u4Pl45 = 0f; float u4GD = float.NaN, u4Dl = float.NaN, u4WN = float.NaN; int u4SpPrev = 0, u4SpFirst = -1, u4SpMax = 0, u4SpFrames = 0;
            float u4Ground = ZkDur1651(k, T.xtSunderGround1838), u4Last = T.xtSunderGap1838 * (T.xtSunderWaves1838 - 1);
            yield return Clip("u4_mountain_splitter", Mathf.CeilToInt((u4Last + u4Ground + 1.15f) * 60f), Mathf.CeilToInt((u4Last + u4Ground + 0.12f) * 60f), 45, () => { u4Pn45 = new int[fz.Count]; for (int i = 0; i < fz.Count; i++) u4Pn45[i] = PN(fz[i]); u4Slow = fz[1].slowT > 0f && fz[1].slowAmt >= T.xtSunderSlow1838 - 1e-3f; u4Slow1 = fz[1].slowT; u4Pl45 = PL(fz[0]); }, f =>
            {
                if (f == 45) { u4GD = Pm("XTFX5_Fissure", "_GroundDur"); u4Dl = Pm("XTFX5_Fissure", "_WaveGap"); u4WN = Pm("XTFX5_Fissure", "_WaveN"); }
                if (u4EruptF < 0 && f > 50 && u4Pn45 != null && PN(fz[0]) > u4Pn45[0]) u4EruptF = f;
                int spNow = XtHSpires1838; int d = spNow - u4SpPrev; u4SpPrev = spNow; if (d > 0 && u4SpFirst < 0) u4SpFirst = f; if (d > 0) u4SpMax = Mathf.Max(u4SpMax, d); if (d > 0) u4SpFrames++;
            });
            FxDrawn("U4", "XTFX5_Fissure", "XTFX5_FissureSpire");
            ChkFx("U4 Fissure passes _WaveGap = xtSunderGap, _WaveN = xtSunderWaves, _GroundDur = the live ground time (HOOKS v5); no _Progress / _Delay any more", Mathf.Abs(u4Dl - T.xtSunderGap1838) < 1e-4f && Mathf.Approximately(u4WN, T.xtSunderWaves1838) && Mathf.Abs(u4GD - u4Ground) < 1e-4f && float.IsNaN(Pm("XTFX5_Fissure", "_Progress")) && float.IsNaN(Pm("XTFX5_Fissure", "_Delay")), "_WaveGap " + u4Dl + " _WaveN " + u4WN + " _GroundDur " + u4GD + " vs " + u4Ground);
            ChkFx("U4 the erupt lands at about _Delay + _GroundDur (" + (u4Last + u4Ground).ToString("0.00") + " s)", u4EruptF > 0 && Mathf.Abs(u4EruptF / 60f - (u4Last + u4Ground)) < 0.2f, "erupt at clip frame " + u4EruptF + " = " + (u4EruptF / 60f).ToString("0.00") + " s");
            { var sm = XtFxMat1838("XTFX5_Fissure"); int nS = Mathf.RoundToInt(XtFxMat1838("XTFX5_FissureSpire").GetFloat("_SpireN"));
              ChkFx("U4 the ground crack draws no spires (its _SpireIdx stays -1); the spires are " + nS + " separate FissureSpire quads per frame, starting 0.2 s before the erupt", sm != null && sm.GetFloat("_SpireIdx") < 0f && u4SpMax == nS && u4SpFirst > 0 && Mathf.Abs(u4SpFirst / 60f - (u4Last + u4Ground - 0.2f)) < 0.1f, "spires/frame max " + u4SpMax + " of " + nS + ", frames " + u4SpFrames + ", first at " + (u4SpFirst / 60f).ToString("0.00") + " s, _SpireIdx " + (sm != null ? sm.GetFloat("_SpireIdx") : 99f));
              { float lsy = XtHPivotLast1838["XTFX5_FissureSpire"].y; int spO = XtHOrder1838["XTFX5_FissureSpire"]; ChkFx("U4 the last spire sorts at its own base: order = YSort(base y) + 2, and differs from the ground crack", spO != XtHOrder1838["XTFX5_Fissure"] && spO > XtHOrder1838["XTFX5_Fissure"], "spire " + spO + " ground " + XtHOrder1838["XTFX5_Fissure"] + " pivot y " + lsy.ToString("0.##")); } }
            FxSize("U4", "XTFX5_Fissure", 1, Ls * 16f); FxSize("U4", "XTFX5_Fissure", 2, Ws * 16f);
            { int bad = 0; var sb = new System.Text.StringBuilder(); int Wv = Mathf.Max(1, T.xtSunderWaves1838);
              for (int i = 0; i < fz.Count; i++) { int want = 0; for (int w = 0; w < Wv; w++) if (XtInStrip1838(fzp[i], O, sd, Ls * (w + 1) / Wv, Ws * 0.5f, fz[i].radius)) want++; int got = u4Pn45 != null ? u4Pn45[i] : -1; if (want != got) bad++; sb.Append(want + "/" + got + " "); }
              Chk("U4 waves race out; one hit per wave per demon inside the live strip (" + Ls.ToString("0.##") + " x " + Ws.ToString("0.##") + " u)", bad == 0, "want/got " + sb + " positions " + fzp[2]); }
            kit = ZkHit1651(k); Chk("U4 wave damage = kit hit x xtSunderDmg", Near(u4Pl45, kit * T.xtSunderDmg1838), u4Pl45.ToString("0.##") + " vs " + (kit * T.xtSunderDmg1838).ToString("0.##"));
            Chk("U4 jagged ground slows demons on the strip", u4Slow, "slowT " + u4Slow1.ToString("0.##") + " (read mid ground phase)");
            Chk("U4 the ground erupts after xtSunderGround (one erupt hit per demon in the strip, none outside)", u4Pn45 != null && PN(fz[0]) == u4Pn45[0] + 1 && PN(fz[3]) == 0, "hits " + (u4Pn45 != null ? u4Pn45[0] : -1) + " -> " + PN(fz[0]));
            ZhUltCd = 0f; hp = maxHp * 0.3f; hp0 = hp; yield return Press(2); Chk("U4 below the floor: no spend, still fires", Near(hp, hp0, 0.001f) && _xtFis1838.Count >= 1, "hp " + hp.ToString("0.##")); hp = maxHp;

            // ===================================================== kit bar / cards / icons
            Pick(3, 2); XtRage1838 = 45; ZhUltCd = 0f; _xtFuryUntil1838 = 0f; Pick(1, 1); Pick(2, 3); ClearAll(); Home(); for (int i = 0; i < 8; i++) yield return F(1);
            XtRage1838 = 45; yield return F(2); ScreenCapture.CaptureScreenshot(dir + "/kitbar_rage_45of80.png"); yield return F(4);
            { int phN = 0; foreach (var key in XtKeys1838) if (XtIconIsPlaceholder1838(key)) phN++; Log("icons: " + (13 - phN) + "/13 from " + T.xtIconDir1838 + " (HA t1839 MOCKUP, pending VH OK), " + phN + " procedural placeholders");
              int okN = 0; foreach (var key in XtKeys1838) { var tx = XtIcon1838(key); if (tx != null && tx.name == "icon_" + key + "_24" && tx.width == 24 && tx.height == 24 && tx.filterMode == FilterMode.Point) okN++; }
              Chk("icons: all 13 kit icons load through the one lookup (XtIcon1838 / KitIcon), 24x24 point-filtered", okN == 13 && KitIcon1666(XtKeys1838[0]) == XtIcon1838(XtKeys1838[0]), okN + "/13"); }
            { int miss = 0; foreach (var id in XtIds1838) if (!CardCopyD1831.Skill.ContainsKey(id)) miss++; Chk("card copy: 13 D entries", miss == 0, "missing " + miss); }
            { int fxS = XtFxShader1838, fxP = XtFxPlaceholder1838; Log("fx draws: shader " + fxS + ", placeholder " + fxP + " (HFX v5 XTFX5_* materials, Hellord/Xingtian/Flip)"); }
            { var sb = new System.Text.StringBuilder(); int miss = 0, bases = 0, glows = 0; foreach (var f in System.IO.Directory.GetFiles(Application.dataPath + "/Hellord/Resources/XingtianFX/Materials", "XTFX5_*.mat")) { string n = System.IO.Path.GetFileNameWithoutExtension(f); if (n.Contains("Totem")) continue; // t1853 v5e totems: covered by -xtTotemPlaytest, not the 13-skill kit
              if (n.EndsWith("_Glow")) { glows++; continue; } bases++; if (FxN(n) == 0) { miss++; sb.Append(n + " "); } }
              ChkFx("all XTFX5 base materials drawn in play (" + bases + " bases + " + glows + " _Glow twins = " + (bases + glows) + " files; WIRE_READY says 75, + t1960 XTFX5_SunderTell2(+_Glow) = 77)", miss == 0 && bases + glows == 77, miss == 0 ? bases + "+" + glows : "never drawn: " + sb); }
            { int bad = 0, seen = 0; var sb = new System.Text.StringBuilder(); foreach (var f in System.IO.Directory.GetFiles(Application.dataPath + "/Hellord/Resources/XingtianFX/Materials", "XTFX5_*.mat")) { string n = System.IO.Path.GetFileNameWithoutExtension(f); if (n.Contains("Totem")) continue;
              var m = Resources.Load<Material>("XingtianFX/Materials/" + n); if (m == null) { bad++; sb.Append(n + "(null) "); continue; } seen++; if (m.shader == null || m.shader.name != "Hellord/Xingtian/Flip" || !m.shader.isSupported) { bad++; sb.Append(n + " "); } }
              ChkFx("every XTFX5 material loads from Resources and uses the supported shader Hellord/Xingtian/Flip", bad == 0 && seen == 77, seen + " seen, bad " + sb); } // t1960: 75 + SunderTell2 (+_Glow)
            { int bad = 0, n = 0; var sb = new System.Text.StringBuilder(); foreach (var f in System.IO.Directory.GetFiles(Application.dataPath + "/Hellord/Resources/XingtianFX", "XTF5_*.png")) { string nm = System.IO.Path.GetFileNameWithoutExtension(f); if (nm.Contains("Totem")) continue; // v5e totem sheets: totem playtest
              var tx = Resources.Load<Texture2D>("XingtianFX/" + nm); n++; bool data = nm.EndsWith("_Data") || nm == "XTF5_SunderZone"; /* t1960: HA v1b zone sheet is a literal grey multiply map (128 = no change), imported linear like the _Data sheets */ if (tx == null || tx.filterMode != FilterMode.Point || tx.wrapMode != TextureWrapMode.Clamp || tx.mipmapCount != 1 || UnityEngine.Experimental.Rendering.GraphicsFormatUtility.IsSRGBFormat(tx.graphicsFormat) == data) { bad++; sb.Append(nm + " "); } }
              ChkFx("XTF5 flipbook textures keep HFX's import settings (Point, Clamp, no mips; colour sheets sRGB, _Data sheets linear) - " + n + " checked", bad == 0 && n == 70, bad == 0 ? n + " ok" : "off: " + sb); }
            Log("placeholder draws while HFX is installed: " + XtFxPlaceholder1838);
            { var sb = new System.Text.StringBuilder(); int bad = 0, seen = 0; foreach (var gm in new[] { "LeapKick", "LeapImpact", "SlamCrack", "WhirlScuff", "GuardTick", "SunderZone", "BloodPool", "BloodMotes", "MarkWave", "BloodWave", "RoarGround", "CleaverShadow", "CleaverTick", "CleaverGround", "Fissure", "FissureSpire", "PayoutPool", "PathDust" })
              { string mn = "XTFX5_" + gm; float g = Pm(mn, "_GroundSq"); if (float.IsNaN(g) && FxN(mn) == 0) { sb.Append(gm + " (not drawn) "); continue; } seen++; if (Mathf.Abs(g - 0.6f) > 1e-4f || Mathf.Abs(g - HellFX.GroundYSquash) > 1e-4f) { bad++; sb.Append(gm + "=" + g + " "); } }
              ChkFx("every ground material gets _GroundSq 0.6 = HellFX.GroundYSquash (" + seen + " checked)", bad == 0 && seen >= 14, bad == 0 ? sb.ToString() : "wrong: " + sb); }
            { ChkFx("cosmetic juice was requested through the existing HitStop / ScreenShake (hit-stops " + XtHitStops1838 + ", shakes " + XtShakes1838 + "; hit-stop itself off in the capture run)", XtHitStops1838 >= 4 && XtShakes1838 >= 10, "stops " + XtHitStops1838 + " shakes " + XtShakes1838); }
            // FX edge vs hit edge: each round material rendered alone (black, 1 RT px = 1 world px) at the live radius; opaque bbox vs the InGroundOval (rx = R, ry = R x GroundYSquash). Hand-drawn rims and debris: wide tolerance, INFO only for debris sheets.
            foreach (var row in new[] { ("XTFX5_LeapImpact", T.xtLeapR1838, 0.12f, 0.35f), ("XTFX5_SunderZone", T.xtBreakR1838, 1.5f, 0.35f), ("XTFX5_BloodPool", T.xtRiteR1838, 1.0f, 0.35f), ("XTFX5_RoarGround", T.xtRoarR1838, 0.3f, 0.35f), ("XTFX5_MarkWave", T.xtMarkR1838, 0.3f, 0.35f), ("XTFX5_CleaverGround", T.xtCleaverR1838, 0.2f, 0.35f) })
            {
                float Rp = row.Item2 * 16f; var e2 = XtEdgePx1838(row.Item1, row.Item3, new[] { ZP.F("_Radius", Rp) }, Mathf.CeilToInt(Rp * 1.6f + 40f));
                float wx = e2.x * 0.5f, hy = e2.y * 0.5f, ry = Rp * HellFX.GroundYSquash, tol = row.Item4;
                ChkFx("FX edge = hit edge: " + row.Item1 + " half-width vs R, half-height vs R x " + HellFX.GroundYSquash + " (tol " + (tol * 100f).ToString("0") + "% for the hand-drawn rim)", Mathf.Abs(wx - Rp) <= tol * Rp && Mathf.Abs(hy - ry) <= tol * Rp, "x " + wx.ToString("0.#") + " / " + Rp.ToString("0.#") + " px, y " + hy.ToString("0.#") + " / " + ry.ToString("0.#") + " px (aspect " + (hy / Mathf.Max(1f, wx)).ToString("0.00") + ")");
            }
            Log("FX RESULT pass " + fxPass + " fail " + fxFail);

            XtProbeOn1838 = false; atMouse986 = null; Manual716 = man0; Time.captureFramerate = 0;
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
