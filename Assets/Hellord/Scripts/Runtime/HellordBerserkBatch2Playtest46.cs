using System.Collections.Generic;
using UnityEngine;

// HM-46: CLI-gated smooth 30 fps playtest of the Berserk Batch 2 enemies (-berserkBatch2Playtest <outDir>):
// Splitter (+ Split Children), Mortar Bloater, Frost Caster, Fire Wheel. Full unlocked 4-slot kit (LMB Fireball + SPACE / RMB / R run picks).
// Same capture pattern as HellordBerserkBatch1Playtest46.cs (Time.captureFramerate = 30, one JPG per rendered frame).
namespace Hellord
{
    public partial class HellordGame
    {
        readonly HashSet<Enemy> _bz2Mine = new HashSet<Enemy>();
        readonly Dictionary<Enemy, int> _bz2Kind = new Dictionary<Enemy, int>();
        readonly int[] _bz2Spawned = new int[5], _bz2Killed = new int[5], _bz2GoreShown = new int[5];
        readonly int[,] _bz2Dirs = new int[5, 4];
        readonly int[] _bz2Cartoon = new int[3]; // 0 alive non-sheet, 1 attack non-sheet, 2 death non-sheet
        readonly int[] _bz2Oor = new int[1];
        readonly HashSet<Sprite>[] _bz2Sheet = new HashSet<Sprite>[5];
        readonly HashSet<Sprite> _bz2Old = new HashSet<Sprite>();
        int _bz2OldShown, _bz2Splits;
        static readonly string[] Bz2Names = { "splitter", "split_child", "bloater", "frost_caster", "fire_wheel" };

        int Bz2KindOf(Enemy e)
        {
            if (e == null) return -1;
            if (e.m53 == 1) return 2;
            if (e.m53 > 0) return -1;
            if (e.variant == 3) return 3;
            if (e.variant == 4) return 4;
            if (e.type == EType.Splitter) return 0;
            if (e.type == EType.SplitChild) return 1;
            return -1;
        }

        Enemy Bz2Spawn(int kind, Vector2 at)
        {
            EType t = kind == 0 ? EType.Splitter : kind == 1 ? EType.SplitChild : kind == 4 ? EType.Brute : EType.Ghoul;
            var e = SpawnEnemyAt(t, at);
            if (e == null) return null;
            e.variant = 0; e.k49 = 0;
            if (kind == 2) ApplyMortarKind2036(e, 0);
            else if (kind == 3) MakeVariant44(e, 3);
            else if (kind == 4) MakeVariant44(e, 4);
            _bz2Mine.Add(e); _bz2Kind[e] = kind; _bz2Spawned[kind]++;
            return e;
        }

        void Bz2TrackChildren()
        {
            for (int i = 0; i < _en.Length; i++)
            {
                var e = _en[i]; if (e == null || e.type != EType.SplitChild || _bz2Mine.Contains(e)) continue;
                if (!(e.alive || e.dying || e.sr.gameObject.activeSelf)) continue;
                _bz2Mine.Add(e); _bz2Kind[e] = 1; _bz2Spawned[1]++; _bz2Splits++;
            }
        }

        void Bz2ClearForeign()
        {
            for (int i = 0; i < _en.Length; i++)
            {
                var e = _en[i]; if (e == null || e.boss) continue;
                if (_bz2Mine.Contains(e)) continue;
                if (e.alive || e.dying || e.sr.gameObject.activeSelf) { e.alive = false; e.dying = false; e.sr.gameObject.SetActive(false); }
            }
        }

        System.Collections.IEnumerator BerserkBatch2PlaytestCo46(string outDir)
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

            int dd = DepthForTheme42(0); // Floor 1 Ox-Pit: no floor-specific demon conversions
            _bossKind44 = -1;
            if (FloorIdx != dd) { TmJumpFloor(dd); for (int w = 0; w < 120 && FloorIdx != dd; w++) yield return null; }
            for (int w = 0; w < 18; w++) yield return null;
            TmJumpRoom(RoomType.Survive);
            for (int w = 0; w < 90 && (Cur == null || Cur.type != RoomType.Survive); w++) yield return null;
            for (int w = 0; w < 18; w++) yield return null;

            // FULL 4-slot kit: real run picks (as if picked on level-up), after every reset above
            ChooseKit1639(new Card { kind = CardKind.NewSkill, kit = 1, kitPick = 1 });
            ChooseKit1639(new Card { kind = CardKind.NewSkill, kit = 2, kitPick = 1 });
            ChooseKit1639(new Card { kind = CardKind.NewSkill, kit = 3, kitPick = 1 });
            skills.Clear();
            skills.Add(new SkillInst { def = HData.Skill(SkillId.Fireball), level = 2 });
            SetHeroLayers();
            Debug.Log("[BZ2] kit move=" + ZhRunMove1639 + " spec=" + ZhRunSpec1639 + " ult=" + ZhRunUlt1639 + " ZhMove=" + ZhMove1618 + " ZhSpec=" + ZhSpec1618 + " ZhUlt=" + ZhUlt1618 + " room " + (Cur != null ? Cur.type.ToString() : "null") + " floor " + FloorIdx);
            Bz2ClearForeign();

            // sheet sprite sets (+ old art from the backups, to detect any old cartoon frame)
            string[] files = { "enemy_splitter", "enemy_split_child", "enemy_bloater", "enemy_frost_caster", "enemy_fire_wheel" };
            for (int i = 0; i < 5; i++) { _bz2Sheet[i] = new HashSet<Sprite>(); foreach (var s in HArt.Sheet(files[i])) _bz2Sheet[i].Add(s); }
            string bk = "/workspace/hm46_berserk_batch2/backup_old_batch2/";
            int[] ow = { 60, 27, 38, 38, 40 }, oh = { 40, 25, 32, 32, 40 };
            for (int i = 0; i < 5; i++)
            {
                try
                {
                    var tx = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    if (!tx.LoadImage(System.IO.File.ReadAllBytes(bk + files[i] + ".png"))) continue;
                    int cols = tx.width / ow[i];
                    int n = cols * (tx.height / oh[i]);
                    for (int f = 0; f < n; f++) { int cx = f % cols, cy = f / cols; _bz2Old.Add(Sprite.Create(tx, new Rect(cx * ow[i], tx.height - oh[i] * (cy + 1), ow[i], oh[i]), new Vector2(0.5f, 0.5f), 16)); }
                }
                catch (System.Exception ex) { Debug.LogWarning("[BZ2] backup load " + ex.Message); }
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

            const int Total = 570; // 19 s
            float phaseT = 0f;
            int rollCd = 0;
            int[] waveAt = { 2, 150, 300, 440 };
            int[][] waveKinds = { new[] { 0, 2, 3, 4, 0, 2 }, new[] { 4, 3, 0, 2, 4, 3 }, new[] { 2, 0, 4, 3, 2, 0 }, new[] { 3, 4, 2, 0, 3, 4 } };
            int[] kitUse = new int[3];
            for (int k = 0; k < Total; k++)
            {
                pendingLevels = 0;
                if (mode != Mode.Play) mode = Mode.Play;
                if (hp < maxHp * 0.45f) hp = maxHp * 0.85f;
                Bz2TrackChildren();
                Bz2ClearForeign();

                for (int w = 0; w < waveAt.Length; w++)
                {
                    if (k != waveAt[w]) continue;
                    var kinds = waveKinds[w];
                    float baseAng = w * 90f + 25f;
                    for (int j = 0; j < kinds.Length; j++)
                    {
                        float a = (baseAng + j * (360f / kinds.Length)) * Mathf.Deg2Rad;
                        float rad = 6.2f + (j % 2) * 0.8f;
                        Vector2 p = _heroPos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rad;
                        p.x = Mathf.Clamp(p.x, lo.x + 0.8f, hi.x - 0.8f); p.y = Mathf.Clamp(p.y, lo.y + 0.8f, hi.y - 0.8f);
                        Bz2Spawn(kinds[j], p);
                    }
                }
                // showcase only: soften Batch 2 HP inside the playtest so all 5 die on camera
                foreach (var e in _bz2Mine) if (e.alive && !hpMul.ContainsKey(e)) { hpMul[e] = true; int kd = _bz2Kind[e]; float m = kd == 1 ? 0.6f : 0.32f; e.maxHp *= m; e.hp = e.maxHp; }

                // telemetry
                foreach (var e in _bz2Mine)
                {
                    int kind = _bz2Kind[e];
                    bool wasAlive = alivePrev.TryGetValue(e, out var pv) && pv;
                    if (wasAlive && !e.alive) _bz2Killed[kind]++;
                    alivePrev[e] = e.alive;
                    var sp = e.sr.sprite; bool vis = e.sr.enabled && e.sr.gameObject.activeSelf && sp != null;
                    if (vis && _bz2Old.Contains(sp)) _bz2OldShown++;
                    if (e.alive) { _bz2Dirs[kind, (e.walkRow >> 2) & 3]++; }
                    if (e.dying && e.frames != null && e.frames.Length > HArt.EnemyDeath0 + 2 && sp == e.frames[HArt.EnemyDeath0 + 2] && seenDying.Add(e)) _bz2GoreShown[kind]++;
                    if (e.dying && e.frames != null && sp != null)
                    {
                        bool gore = false; for (int f = HArt.EnemyDeath0; f < Mathf.Min(e.frames.Length, HArt.EnemyDeath0 + HArt.EnemyDeathN); f++) if (e.frames[f] == sp) { gore = true; break; }
                        if (gore && seenDying.Add(e)) _bz2GoreShown[kind]++;
                    }
                    if (vis && !_bz2Sheet[kind].Contains(sp))
                    {
                        if (e.dying) _bz2Cartoon[2]++; else if (e.atk1971 != null) _bz2Cartoon[1]++; else if (e.alive) _bz2Cartoon[0]++;
                    }
                    if (e.frames != null && e.frames.Length < 24 && (e.alive || e.dying)) _bz2Oor[0]++;
                }

                // pro steering: kite at mid range, strafe, dodge bullets, keep inside the arena
                Enemy nearest = null; float bestD = 999f; Vector2 avg = Vector2.zero; int cnt = 0;
                foreach (var e in _bz2Mine) { if (!e.alive) continue; avg += e.pos; cnt++; float d = (e.pos - _heroPos).sqrMagnitude; if (d < bestD) { bestD = d; nearest = e; } }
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
                HInput.AtRmb = (k % 70 == 35);
                HInput.AtUlt = (k == 230 || k == 450);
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
            for (int i = 0; i < 5; i++) sb.Append("  \"" + Bz2Names[i] + "\": {\"spawned\": " + _bz2Spawned[i] + ", \"killed\": " + _bz2Killed[i] + ", \"goreDeathShown\": " + _bz2GoreShown[i] + ", \"walkDirSamples_S_E_N_W\": [" + _bz2Dirs[i, 0] + ", " + _bz2Dirs[i, 1] + ", " + _bz2Dirs[i, 2] + ", " + _bz2Dirs[i, 3] + "]},\n");
            int[] tot = new int[4]; for (int i = 0; i < 5; i++) for (int d = 0; d < 4; d++) tot[d] += _bz2Dirs[i, d];
            sb.Append("  \"walkDirSamples_S_E_N_W\": [" + tot[0] + ", " + tot[1] + ", " + tot[2] + ", " + tot[3] + "],\n");
            sb.Append("  \"splitChildrenFromSplits\": " + _bz2Splits + ",\n");
            sb.Append("  \"framesWithNonSheetSpriteAlive\": " + _bz2Cartoon[0] + ",\n  \"framesWithNonSheetSpriteDuringAttack\": " + _bz2Cartoon[1] + ",\n  \"framesWithNonSheetSpriteDuringDeath\": " + _bz2Cartoon[2] + ",\n");
            sb.Append("  \"framesShowingOldCartoonSheetSprite\": " + _bz2OldShown + ",\n  \"shortFrameArraySamples\": " + _bz2Oor[0] + ",\n");
            sb.Append("  \"kit\": {\"lmb\": \"" + (skills.Count > 0 ? skills[0].def.id.ToString() : "none") + "\", \"spaceMovePick\": " + ZhRunMove1639 + ", \"rmbSpecialPick\": " + ZhRunSpec1639 + ", \"rUltPick\": " + ZhRunUlt1639 + ", \"activeMove\": " + ZhMove1618 + ", \"activeSpec\": " + ZhSpec1618 + ", \"activeUlt\": " + ZhUlt1618 + ", \"slotOverride\": " + (T.kitSlotOverride1639 ? "true" : "false") + ", \"dashPresses\": " + kitUse[0] + ", \"rmbPresses\": " + kitUse[1] + ", \"ultPresses\": " + kitUse[2] + "},\n");
            sb.Append("  \"heroHpEnd\": " + hp.ToString("0") + "\n}\n");
            System.IO.File.WriteAllText(System.IO.Path.Combine(outDir, "capture_meta.json"), sb.ToString());
            Debug.Log("[BerserkBatch2Playtest] Done! " + sb.ToString().Replace("\n", " "));
            Application.Quit(0);
        }
    }
}
