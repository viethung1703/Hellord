using System.Collections.Generic;
using UnityEngine;

// HM-46: CLI-gated smooth 30 fps playtest of the Berserk Batch 4 floor demons (-berserkBatch4Playtest <outDir>):
// Floor 5 Blood Pool: Mire Leech + Lantern Siphon; Floor 6 Mirror Court: Mirror Wraith + Bronze Censor; Floor 7 Boiling Oil: Oil Imp + Vat Brute.
// Three ~6.5 s segments, one per floor, each on its own floor's rooms. Full unlocked 4-slot kit (LMB Fireball + SPACE / RMB / R run picks).
// Same capture pattern as HellordBerserkBatch3Playtest46.cs (Time.captureFramerate = 30, one JPG per rendered frame).
namespace Hellord
{
    public partial class HellordGame
    {
        readonly HashSet<Enemy> _bz4Mine = new HashSet<Enemy>();
        readonly Dictionary<Enemy, int> _bz4Kind = new Dictionary<Enemy, int>();
        readonly int[] _bz4Spawned = new int[6], _bz4Killed = new int[6], _bz4GoreShown = new int[6];
        readonly int[,] _bz4Dirs = new int[6, 4];
        readonly int[] _bz4NonSheet = new int[3]; // 0 alive non-sheet (incl. submerged Mire Leech ripple), 1 attack non-sheet, 2 death non-sheet
        readonly int[] _bz4Oor = new int[1];
        readonly HashSet<Sprite>[] _bz4Sheet = new HashSet<Sprite>[6];
        readonly HashSet<Sprite> _bz4Old = new HashSet<Sprite>();
        int _bz4OldShown, _bz4RippleShown;
        static readonly string[] Bz4Names = { "mire_leech", "lantern_siphon", "mirror_wraith", "bronze_censor", "oil_imp", "vat_brute" };

        /// <summary>kind: 0 Mire Leech, 1 Lantern Siphon, 2 Mirror Wraith, 3 Bronze Censor, 4 Oil Imp, 5 Vat Brute.</summary>
        Enemy Bz4Spawn(int kind, Vector2 at)
        {
            EType t = (kind == 3 || kind == 5) ? EType.Brute : (kind == 1 || kind == 2) ? EType.Ghoul : EType.Imp;
            var e = SpawnEnemyAt(t, at);
            if (e == null) return null;
            e.variant = 0; e.k49 = 0; e.m53 = 0; e.bp5 = 0; e.mc6 = 0; e.bo7 = 0;
            e.tr.localScale = Vector3.one; e.tr.rotation = Quaternion.identity; e.sr.flipX = false; e.sr.color = Color.white;
            Sprite[] fr;
            if (kind <= 1)
            {
                fr = kind == 0 ? BloodPoolArt5.MireLeech() : BloodPoolArt5.LanternSiphon();
                e.bp5 = (byte)(kind + 1); e.bp5St = 0; e.bp5T = Random.Range(1.2f, 2.2f); e.bp5P = e.pos;
                e.maxHp = kind == 0 ? 54f : 56f; e.speed = kind == 0 ? 2.15f : 1.75f; e.radius = 0.55f; e.hitY = kind == 0 ? 0.72f : 0.95f; e.dmg = 8f;
            }
            else if (kind <= 3)
            {
                fr = kind == 2 ? MirrorCourtArt6.MirrorWraith() : MirrorCourtArt6.BronzeCensor();
                e.mc6 = (byte)(kind - 1); e.mc6St = 0; e.mc6T = Random.Range(0.6f, 1.2f); e.mc6P = e.pos;
                e.maxHp = kind == 2 ? 44f : 56f; e.speed = kind == 2 ? 2.55f : 1.75f; e.radius = kind == 2 ? 0.52f : 0.58f; e.hitY = 0.6f; e.dmg = 9f;
            }
            else
            {
                fr = kind == 4 ? BoilingOilArt7.OilImp() : BoilingOilArt7.VatHulk();
                e.bo7 = (byte)(kind - 3); e.bo7St = 0; e.bo7T = Random.Range(0.8f, 1.4f); e.bo7P = e.pos;
                e.maxHp = kind == 4 ? 42f : 74f; e.speed = kind == 4 ? 2.65f : 1.65f; e.radius = kind == 4 ? 0.48f : 0.64f; e.hitY = 0.6f; e.dmg = 9f;
            }
            if (fr == null || fr.Length == 0) { e.alive = false; e.sr.gameObject.SetActive(false); return null; }
            e.frames = fr; e.sr.sprite = fr[0]; e.hp = e.maxHp; e.xp = 3; e.walkRow = 0; e.animT = Random.value * 4f;
            _bz4Mine.Add(e); _bz4Kind[e] = kind; _bz4Spawned[kind]++;
            return e;
        }

        void Bz4ClearForeign()
        {
            for (int i = 0; i < _en.Length; i++)
            {
                var e = _en[i]; if (e == null || e.boss) continue;
                if (_bz4Mine.Contains(e)) continue;
                if (e.alive || e.dying || e.sr.gameObject.activeSelf) { e.alive = false; e.dying = false; e.sr.gameObject.SetActive(false); }
            }
        }

        System.Collections.IEnumerator Bz4GoFloor(int theme)
        {
            int dd = DepthForTheme42(theme);
            _bossKind44 = -1;
            if (FloorIdx != dd) { TmJumpFloor(dd); for (int w = 0; w < 120 && FloorIdx != dd; w++) yield return null; }
            for (int w = 0; w < 18; w++) yield return null;
            TmJumpRoom(RoomType.Survive);
            for (int w = 0; w < 90 && (Cur == null || Cur.type != RoomType.Survive); w++) yield return null;
            for (int w = 0; w < 18; w++) yield return null;
        }

        System.Collections.IEnumerator BerserkBatch4PlaytestCo46(string outDir)
        {
            string fdir = System.IO.Path.Combine(outDir, "frames");
            System.IO.Directory.CreateDirectory(outDir);
            System.IO.Directory.CreateDirectory(fdir);
            foreach (var old in System.IO.Directory.GetFiles(fdir, "f*.jpg")) System.IO.File.Delete(old);

            Time.captureFramerate = 30;
            var T = HellordTuning.I;
            T.kit1618 = true;
            T.kitBar1641 = true;
            T.kitSlotOverride1639 = false;

            yield return null;
            yield return null;

            PreloadStop1675();
            _pactPath51 = 0; _pactSel51 = 0; _pactSealed51 = true;
            ResetRun();
            _pactPath51 = 0; _pactSel51 = 0; _pactSealed51 = true; PactApply51();
            PreloadStop1675();
            pendingLevels = 0; mode = Mode.Play; _tmOpen = false;
            skills.Clear();
            skills.Add(new SkillInst { def = HData.Skill(SkillId.Fireball), level = 2 });
            SetHeroLayers();
            hp = maxHp;

            yield return Bz4GoFloor(4); // Floor 5 Blood Pool

            // FULL 4-slot kit: real run picks (as if picked on level-up), after every reset above
            ChooseKit1639(new Card { kind = CardKind.NewSkill, kit = 1, kitPick = 1 });
            ChooseKit1639(new Card { kind = CardKind.NewSkill, kit = 2, kitPick = 1 });
            ChooseKit1639(new Card { kind = CardKind.NewSkill, kit = 3, kitPick = 1 });
            skills.Clear();
            skills.Add(new SkillInst { def = HData.Skill(SkillId.Fireball), level = 2 });
            SetHeroLayers();
            Debug.Log("[BZ4] kit move=" + ZhRunMove1639 + " spec=" + ZhRunSpec1639 + " ult=" + ZhRunUlt1639 + " ZhMove=" + ZhMove1618 + " ZhSpec=" + ZhSpec1618 + " ZhUlt=" + ZhUlt1618 + " room " + (Cur != null ? Cur.type.ToString() : "null") + " floor " + FloorIdx + " theme " + ThemeSlot53);
            Bz4ClearForeign();

            // sheet sprite sets (+ old art from the backups, to detect any old sprite)
            for (int i = 0; i < 6; i++)
            {
                _bz4Sheet[i] = new HashSet<Sprite>();
                Sprite[] sh = i == 0 ? BloodPoolArt5.MireLeech() : i == 1 ? BloodPoolArt5.LanternSiphon() : i == 2 ? MirrorCourtArt6.MirrorWraith() : i == 3 ? MirrorCourtArt6.BronzeCensor() : i == 4 ? BoilingOilArt7.OilImp() : BoilingOilArt7.VatHulk();
                if (sh != null) foreach (var sp0 in sh) _bz4Sheet[i].Add(sp0);
                Debug.Log("[BZ4] sheet " + Bz4Names[i] + " frames " + (sh != null ? sh.Length : 0) + (sh != null && sh.Length > 0 ? " cell " + sh[0].rect.width + "x" + sh[0].rect.height + " pivot " + sh[0].pivot : ""));
            }
            var rip = BloodPoolArt5.GeyserTell(); var ripSet = new HashSet<Sprite>(); if (rip != null) foreach (var r0 in rip) ripSet.Add(r0);
            string bk = "/workspace/hm46_berserk_batch4/backup_old_batch4/";
            int[] ow = { 28, 32, 28, 32, 32, 36 }; // old layouts: F5/F6 8-frame strips, F7 single frames
            for (int i = 0; i < 6; i++)
            {
                try
                {
                    var tx = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    if (!tx.LoadImage(System.IO.File.ReadAllBytes(bk + "enemy_" + Bz4Names[i] + ".png"))) continue;
                    int cols = tx.width / ow[i];
                    int n = cols * (tx.height / (tx.height));
                    for (int f = 0; f < n; f++) _bz4Old.Add(Sprite.Create(tx, new Rect(f * ow[i], 0, ow[i], tx.height), new Vector2(0.5f, 0.5f), 16));
                    Debug.Log("[BZ4] old backup " + Bz4Names[i] + " " + tx.width + "x" + tx.height + " frames " + n);
                }
                catch (System.Exception ex) { Debug.LogWarning("[BZ4] backup load " + ex.Message); }
            }

            Arena2239(out var lo, out var hi);
            Vector2 center = (lo + hi) * 0.5f;
            _heroPos = center; _hero.position = new Vector3(center.x, center.y, 0);

            int fIdx = 0;
            var tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            var wof = new WaitForEndOfFrame();
            var seenDying = new HashSet<Enemy>();
            var alivePrev = new Dictionary<Enemy, bool>();
            var hpMul = new Dictionary<Enemy, bool>();

            const int Seg = 200;           // ~6.67 s per floor
            const int Total = Seg * 3;     // 20 s
            float phaseT = 0f;
            int rollCd = 0;
            int[] kitUse = new int[3];
            int seg = 0;

            for (int k = 0; k < Total; k++)
            {
                int newSeg = k / Seg;
                if (newSeg != seg)
                {
                    seg = newSeg;
                    foreach (var e in _bz4Mine) { e.alive = false; e.dying = false; e.bp5 = 0; e.mc6 = 0; e.bo7 = 0; e.sr.gameObject.SetActive(false); }
                    _bz4Mine.Clear();
                    yield return Bz4GoFloor(seg == 1 ? 5 : 6);
                    ChooseKit1639(new Card { kind = CardKind.NewSkill, kit = 1, kitPick = 1 });
                    ChooseKit1639(new Card { kind = CardKind.NewSkill, kit = 2, kitPick = 1 });
                    ChooseKit1639(new Card { kind = CardKind.NewSkill, kit = 3, kitPick = 1 });
                    skills.Clear();
                    skills.Add(new SkillInst { def = HData.Skill(SkillId.Fireball), level = 2 });
                    SetHeroLayers();
                    Arena2239(out lo, out hi);
                    center = (lo + hi) * 0.5f;
                    _heroPos = center; _hero.position = new Vector3(center.x, center.y, 0);
                    hp = maxHp;
                    Debug.Log("[BZ4] segment " + seg + " floor " + FloorIdx + " theme " + ThemeSlot53 + " room " + (Cur != null ? Cur.type.ToString() : "null"));
                }
                int ks = k - seg * Seg;
                pendingLevels = 0;
                if (mode != Mode.Play) mode = Mode.Play;
                if (hp < maxHp * 0.45f) hp = maxHp * 0.85f;
                Bz4ClearForeign();

                int k0 = seg * 2, k1 = seg * 2 + 1;
                if (ks == 2 || ks == 100)
                {
                    int[] kinds = ks == 2 ? new[] { k0, k1, k0, k1, k0, k1 } : new[] { k1, k0, k1, k0 };
                    float baseAng = ks == 2 ? 20f : 200f;
                    for (int j = 0; j < kinds.Length; j++)
                    {
                        float a = (baseAng + j * (360f / kinds.Length)) * Mathf.Deg2Rad;
                        float rad = 5.6f + (j % 2) * 0.8f;
                        Vector2 p = _heroPos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rad;
                        p.x = Mathf.Clamp(p.x, lo.x + 0.8f, hi.x - 0.8f); p.y = Mathf.Clamp(p.y, lo.y + 0.8f, hi.y - 0.8f);
                        Bz4Spawn(kinds[j], p);
                    }
                }
                // showcase only: soften Batch 4 HP inside the playtest so they die on camera
                foreach (var e in _bz4Mine) if (e.alive && !hpMul.ContainsKey(e)) { hpMul[e] = true; float m = 0.30f; e.maxHp *= m; e.hp = e.maxHp; }
                // showcase only: finish off the segment's survivors near its end so every kind shows its gore death
                if (ks >= 150) foreach (var e in _bz4Mine) if (e.alive && (ks % 12 == 0)) Damage(e, e.maxHp * 0.5f, false, false, false);

                // telemetry
                foreach (var e in _bz4Mine)
                {
                    if (!_bz4Kind.TryGetValue(e, out int kind)) continue;
                    bool wasAlive = alivePrev.TryGetValue(e, out var pv) && pv;
                    if (wasAlive && !e.alive) _bz4Killed[kind]++;
                    alivePrev[e] = e.alive;
                    var sp = e.sr.sprite; bool vis = e.sr.enabled && e.sr.gameObject.activeSelf && sp != null;
                    if (vis && sp.texture != null && (sp.texture.width == 224 || sp.texture.width == 256 || sp.texture.width == 32 || sp.texture.width == 36)) _bz4OldShown++; // old F5/F6 8-frame strips (224/256 wide) and old F7 single frames (32/36 wide)
                    if (e.alive) _bz4Dirs[kind, (e.walkRow >> 2) & 3]++;
                    if (e.dying && e.frames != null && sp != null)
                    {
                        bool gore = false; for (int f = HArt.EnemyDeath0; f < Mathf.Min(e.frames.Length, HArt.EnemyDeath0 + HArt.EnemyDeathN); f++) if (e.frames[f] == sp) { gore = true; break; }
                        if (gore && seenDying.Add(e)) _bz4GoreShown[kind]++;
                    }
                    if (vis && !_bz4Sheet[kind].Contains(sp))
                    {
                        if (ripSet.Contains(sp)) _bz4RippleShown++;
                        if (e.dying) _bz4NonSheet[2]++; else if (e.alive) _bz4NonSheet[0]++;
                    }
                    if (e.frames != null && e.frames.Length < 24 && (e.alive || e.dying)) _bz4Oor[0]++;
                }

                // pro steering: kite at mid range, strafe, dodge bullets, keep inside the arena
                Enemy nearest = null; float bestD = 999f; Vector2 avg = Vector2.zero; int cnt = 0;
                foreach (var e in _bz4Mine) { if (!e.alive) continue; avg += e.pos; cnt++; float d = (e.pos - _heroPos).sqrMagnitude; if (d < bestD) { bestD = d; nearest = e; } }
                Vector2 tgt = nearest != null ? nearest.pos : center;
                Vector2 move = Vector2.zero;
                Vector2 toT = tgt - _heroPos; float dT = toT.magnitude; Vector2 dirT = dT > 0.05f ? toT / dT : Vector2.right;
                Vector2 tang = new Vector2(-dirT.y, dirT.x) * (Mathf.Sin(phaseT * 0.55f) >= 0f ? 1f : -1f);
                float ideal = 4.4f;
                if (dT < ideal - 1.2f) move -= dirT * 1.2f; else if (dT > ideal + 1.6f) move += dirT * 0.8f;
                move += tang * 0.9f;
                if (cnt > 0) { Vector2 away = _heroPos - avg / cnt; if (away.magnitude < 2.6f && away.sqrMagnitude > 0.001f) move += away.normalized * 1.0f; }
                bool bulletClose = false;
                if (_eb49 != null)
                {
                    for (int i = 0; i < _eb49.Count; i++)
                    {
                        var b = _eb49[i]; if (b == null || !b.alive) continue;
                        Vector2 rel = _heroPos - b.p; float d = rel.magnitude;
                        if (d < 2.6f)
                        {
                            Vector2 bv = b.v.sqrMagnitude > 0.01f ? b.v.normalized : Vector2.right;
                            Vector2 perp = new Vector2(-bv.y, bv.x); float side = Vector2.Dot(rel, perp) >= 0f ? 1f : -1f;
                            move += (perp * side * 2.2f + rel.normalized * 0.9f) * (1f - d / 2.6f);
                            if (d < 1.3f) bulletClose = true;
                        }
                    }
                }
                Vector2 toC = center - _heroPos; if (toC.magnitude > 6.0f) move += toC.normalized * 1.2f;
                if (_heroPos.x < lo.x + 1.5f) move.x += 1f; if (_heroPos.x > hi.x - 1.5f) move.x -= 1f;
                if (_heroPos.y < lo.y + 1.5f) move.y += 1f; if (_heroPos.y > hi.y - 1.5f) move.y -= 1f;
                _f10PlayMove = move.sqrMagnitude > 0.01f ? move.normalized : tang;

                atMouse986 = tgt;
                HInput.AtLmb = true;
                HInput.AtRmb = (ks % 70 == 35);
                HInput.AtUlt = (ks == 120);
                bool danger = bulletClose || (nearest != null && dT < 1.6f);
                HInput.AtDash = danger && rollCd <= 0;
                if (HInput.AtDash) { rollCd = 40; kitUse[0]++; } else if (rollCd > 0) rollCd--;
                if (HInput.AtRmb) kitUse[1]++; if (HInput.AtUlt) kitUse[2]++;

                yield return wof;
                if (tex.width != Screen.width || tex.height != Screen.height) { Destroy(tex); tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false); }
                tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0, false);
                tex.Apply(false, false);
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(fdir, "f" + fIdx.ToString("00000") + ".jpg"), tex.EncodeToJPG(92));
                fIdx++;
                phaseT += 1f / 30f;
            }

            HInput.AtLmb = HInput.AtRmb = HInput.AtDash = HInput.AtUlt = false;
            _f10PlayMove = Vector2.zero;
            atMouse986 = null;
            Time.captureFramerate = 0;
            Destroy(tex);

            var sb = new System.Text.StringBuilder();
            sb.Append("{\n  \"totalFrames\": " + fIdx + ",\n  \"fps\": 30,\n  \"width\": " + Screen.width + ",\n  \"height\": " + Screen.height + ",\n");
            for (int i = 0; i < 6; i++) sb.Append("  \"" + Bz4Names[i] + "\": {\"spawned\": " + _bz4Spawned[i] + ", \"killed\": " + _bz4Killed[i] + ", \"goreDeathShown\": " + _bz4GoreShown[i] + ", \"walkDirSamples_S_E_N_W\": [" + _bz4Dirs[i, 0] + ", " + _bz4Dirs[i, 1] + ", " + _bz4Dirs[i, 2] + ", " + _bz4Dirs[i, 3] + "]},\n");
            int[] tot = new int[4]; for (int i = 0; i < 6; i++) for (int d = 0; d < 4; d++) tot[d] += _bz4Dirs[i, d];
            sb.Append("  \"walkDirSamples_S_E_N_W\": [" + tot[0] + ", " + tot[1] + ", " + tot[2] + ", " + tot[3] + "],\n");
            sb.Append("  \"framesWithNonSheetSpriteAlive\": " + _bz4NonSheet[0] + ",\n  \"framesWithNonSheetSpriteDuringDeath\": " + _bz4NonSheet[2] + ",\n");
            sb.Append("  \"nonSheetSamplesThatAreSubmergedMireRipple\": " + _bz4RippleShown + ",\n");
            sb.Append("  \"framesShowingOldSprite\": " + _bz4OldShown + ",\n  \"shortFrameArraySamples\": " + _bz4Oor[0] + ",\n");
            sb.Append("  \"kit\": {\"lmb\": \"" + (skills.Count > 0 ? skills[0].def.id.ToString() : "none") + "\", \"spaceMovePick\": " + ZhRunMove1639 + ", \"rmbSpecialPick\": " + ZhRunSpec1639 + ", \"rUltPick\": " + ZhRunUlt1639 + ", \"activeMove\": " + ZhMove1618 + ", \"activeSpec\": " + ZhSpec1618 + ", \"activeUlt\": " + ZhUlt1618 + ", \"slotOverride\": " + (T.kitSlotOverride1639 ? "true" : "false") + ", \"dashPresses\": " + kitUse[0] + ", \"rmbPresses\": " + kitUse[1] + ", \"ultPresses\": " + kitUse[2] + "},\n");
            sb.Append("  \"heroHpEnd\": " + hp.ToString("0") + "\n}\n");
            System.IO.File.WriteAllText(System.IO.Path.Combine(outDir, "capture_meta.json"), sb.ToString());
            Debug.Log("[BerserkBatch4Playtest] Done! " + sb.ToString().Replace("\n", " "));
            Application.Quit(0);
        }
    }
}
