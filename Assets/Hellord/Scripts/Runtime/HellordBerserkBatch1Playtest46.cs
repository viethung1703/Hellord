using System.Collections.Generic;
using UnityEngine;

// HM-46: CLI-gated smooth 30 fps playtest of the Berserk Batch 1 v1 core enemies (-berserkBatch1Playtest <outDir>).
// Same capture pattern as HellordFloor10SamsaraHall.cs (Time.captureFramerate = 30, one JPG per rendered frame).
namespace Hellord
{
    public partial class HellordGame
    {
        readonly HashSet<Enemy> _bz46Mine = new HashSet<Enemy>();
        readonly Dictionary<Enemy, int> _bz46Kind = new Dictionary<Enemy, int>();
        readonly int[] _bz46Spawned = new int[5], _bz46Killed = new int[5], _bz46GoreShown = new int[5];
        readonly int[] _bz46Dirs = new int[4];
        int _bz46CartoonRows, _bz46CartoonDeaths;

        static int Bz46KindOf(Enemy e) => e.k49 == 8 ? 4 : e.type == EType.Imp ? 0 : e.type == EType.Brute ? 1 : e.type == EType.Ghoul ? 2 : e.type == EType.Elite ? 3 : -1;
        static readonly string[] Bz46Names = { "imp", "brute", "shambler", "wraith", "archer" };

        Enemy Bz46Spawn(int kind, Vector2 at)
        {
            EType t = kind == 1 ? EType.Brute : kind == 2 ? EType.Ghoul : kind == 3 ? EType.Elite : EType.Imp;
            var e = SpawnEnemyAt(t, at);
            if (e == null) return null;
            if (kind == 4) SetKind49(e, 8);
            e.variant = 0;
            _bz46Mine.Add(e); _bz46Kind[e] = kind; _bz46Spawned[kind]++;
            return e;
        }

        void Bz46ClearForeign()
        {
            for (int i = 0; i < _en.Length; i++)
            {
                var e = _en[i]; if (e == null || e.boss) continue;
                if (_bz46Mine.Contains(e)) continue;
                if (e.alive || e.dying || e.sr.gameObject.activeSelf) { e.alive = false; e.dying = false; e.sr.gameObject.SetActive(false); }
            }
        }

        System.Collections.IEnumerator BerserkBatch1PlaytestCo46(string outDir)
        {
            string fdir = System.IO.Path.Combine(outDir, "frames");
            System.IO.Directory.CreateDirectory(outDir);
            System.IO.Directory.CreateDirectory(fdir);
            foreach (var old in System.IO.Directory.GetFiles(fdir, "f*.jpg")) System.IO.File.Delete(old);

            Time.captureFramerate = 30;
            Debug.Log("[BZ46] start");
            var T = HellordTuning.I;
            T.kit1618 = true;
            T.kitBar1641 = true;

            yield return null;
            Debug.Log("[BZ46] y1");
            yield return null;
            Debug.Log("[BZ46] y2");

            // Real loadout: Pyromancer pact with 1 LMB basic (Fireball) + real SPACE / RMB / R kit slots
            Debug.Log("[BZ46] pre preload");
            PreloadStop1675();
            Debug.Log("[BZ46] pre reset");
            _pactPath51 = 0; _pactSel51 = 0; _pactSealed51 = true;
            ResetRun();
            Debug.Log("[BZ46] post reset");
            _pactPath51 = 0; _pactSel51 = 0; _pactSealed51 = true; PactApply51();
            PreloadStop1675();
            pendingLevels = 0; mode = Mode.Play; _tmOpen = false;
            skills.Clear();
            skills.Add(new SkillInst { def = HData.Skill(SkillId.Fireball), level = 2 });
            SetHeroLayers();
            hp = maxHp;
            Debug.Log("[BZ46] loadout ok floor " + FloorIdx);

            int dd = DepthForTheme42(0); // Floor 1 Ox-Pit: core demons only, no floor conversions
            _bossKind44 = -1;
            if (FloorIdx != dd) { TmJumpFloor(dd); for (int w = 0; w < 120 && FloorIdx != dd; w++) yield return null; }
            for (int w = 0; w < 18; w++) yield return null;
            TmJumpRoom(RoomType.Survive);
            for (int w = 0; w < 90 && (Cur == null || Cur.type != RoomType.Survive); w++) yield return null;
            for (int w = 0; w < 18; w++) yield return null;
            Debug.Log("[BZ46] room " + (Cur != null ? Cur.type.ToString() : "null") + " floor " + FloorIdx);
            Bz46ClearForeign();

            Arena2239(out var lo, out var hi);
            Vector2 center = (lo + hi) * 0.5f;
            _heroPos = center; _hero.position = new Vector3(center.x, center.y, 0);

            int fIdx = 0;
            var tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            var wof = new WaitForEndOfFrame();
            var seenDying = new HashSet<Enemy>();
            var alivePrev = new Dictionary<Enemy, bool>();

            const int Total = 570; // 19 s
            float phaseT = 0f;
            int rollCd = 0;
            // waves: frame -> list of (kind, angle deg)
            for (int k = 0; k < Total; k++)
            {
                pendingLevels = 0;
                if (mode != Mode.Play) mode = Mode.Play;
                if (hp < maxHp * 0.45f) hp = maxHp * 0.85f;
                Bz46ClearForeign();

                // scripted waves from alternating sides so all 5 walk in several directions
                int[] waveAt = { 2, 150, 300, 440 };
                int[][] waveKinds = { new[] { 0, 1, 2, 3, 4, 0 }, new[] { 4, 2, 1, 3, 0, 2 }, new[] { 3, 0, 4, 1, 2, 3 }, new[] { 1, 4, 0, 2, 3, 1 } };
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
                        var e = Bz46Spawn(kinds[j], p);
                        if (e != null && kinds[j] == 3) { e.maxHp *= 0.16f; e.hp = e.maxHp; } // showcase only: the Elite Wraith dies within the clip
                        if (e != null && kinds[j] == 1) { e.maxHp *= 0.3f; e.hp = e.maxHp; }
                    }
                }

                // telemetry
                int aliveMine = 0;
                foreach (var e in _bz46Mine)
                {
                    int kind = _bz46Kind[e];
                    bool wasAlive = alivePrev.TryGetValue(e, out var pv) && pv;
                    if (wasAlive && !e.alive) _bz46Killed[kind]++;
                    alivePrev[e] = e.alive;
                    if (e.alive) { aliveMine++; _bz46Dirs[(e.walkRow >> 2) & 3]++; }
                    if (e.dying && e.frames != null && e.frames.Length > HArt.EnemyDeath0 + 2 && e.sr.sprite == e.frames[HArt.EnemyDeath0 + 2] && seenDying.Add(e)) _bz46GoreShown[kind]++;
                    if (e.dying && e.sr.sprite != null && e.frames != null)
                    {
                        bool own = false; for (int f = 0; f < e.frames.Length; f++) if (e.frames[f] == e.sr.sprite) { own = true; break; }
                        if (!own && e.sr.enabled && e.sr.gameObject.activeSelf) _bz46CartoonDeaths++;
                    }
                    if (e.alive && e.atk1971 != null && e.sr.sprite != null && e.frames != null)
                    {
                        bool own = false; for (int f = 0; f < e.frames.Length; f++) if (e.frames[f] == e.sr.sprite) { own = true; break; }
                        if (!own) _bz46CartoonRows++;
                    }
                }

                // pro steering: kite at mid range, strafe, dodge bullets, keep inside the arena
                Enemy nearest = null; float bestD = 999f; Vector2 avg = Vector2.zero; int cnt = 0;
                foreach (var e in _bz46Mine) { if (!e.alive) continue; avg += e.pos; cnt++; float d = (e.pos - _heroPos).sqrMagnitude; if (d < bestD) { bestD = d; nearest = e; } }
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
                // stay off walls
                if (_heroPos.x < lo.x + 1.5f) move.x += 1f; if (_heroPos.x > hi.x - 1.5f) move.x -= 1f;
                if (_heroPos.y < lo.y + 1.5f) move.y += 1f; if (_heroPos.y > hi.y - 1.5f) move.y -= 1f;
                _f10PlayMove = move.sqrMagnitude > 0.01f ? move.normalized : tang;

                atMouse986 = tgt;
                HInput.AtLmb = true;
                HInput.AtRmb = (k % 80 == 40);
                HInput.AtUlt = (k == 250 || k == 470);
                bool danger = bulletClose || (nearest != null && dT < 1.4f);
                HInput.AtDash = danger && rollCd <= 0;
                if (HInput.AtDash) rollCd = 40; else if (rollCd > 0) rollCd--;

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
            for (int i = 0; i < 5; i++) sb.Append("  \"" + Bz46Names[i] + "\": {\"spawned\": " + _bz46Spawned[i] + ", \"killed\": " + _bz46Killed[i] + ", \"goreDeathShown\": " + _bz46GoreShown[i] + "},\n");
            sb.Append("  \"walkDirSamples_S_E_N_W\": [" + _bz46Dirs[0] + ", " + _bz46Dirs[1] + ", " + _bz46Dirs[2] + ", " + _bz46Dirs[3] + "],\n");
            sb.Append("  \"framesWithNonSheetSpriteDuringAttack\": " + _bz46CartoonRows + ",\n  \"framesWithNonSheetSpriteDuringDeath\": " + _bz46CartoonDeaths + ",\n");
            sb.Append("  \"heroHpEnd\": " + hp.ToString("0") + "\n}\n");
            System.IO.File.WriteAllText(System.IO.Path.Combine(outDir, "capture_meta.json"), sb.ToString());
            Debug.Log("[BerserkBatch1Playtest] Done! " + sb.ToString().Replace("\n", " "));
            Application.Quit(0);
        }
    }
}
