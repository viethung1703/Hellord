using System.Collections.Generic;
using UnityEngine;

// HM-48: CLI-gated smooth 30 fps FULL-HP combat playtest (-hm48_skills_playtest <outDir>):
// 4 segments x 6.0s (180 frames each) = 24.0s (720 frames) at 30.0 fps:
//   0: Floor 1 Ox-Pit (Imps, Ghouls/Shamblers, Brutes actively lunging/grabbing/charging/spitting)
//   1: Floor 8 Naihe Bridge (Suoyi Boatman double-wisp pincer + Diaosigui ghost-dash & trailing wisp burst)
//   2: Floor 9 Judgement Hall (Panguan 3-talisman fan + Yaksha Jailer halberd charge & 3-bolt sweep)
//   3: Floor 10 Samsara Hall (Fallen Luohan 3-orb curving volley + Asura Wheel Warden slam & 6-spoke radial ring)
// 100% REAL FULL ENEMY HP (zero HP nerfs, zero scripted kill damage).
namespace Hellord
{
    public partial class HellordGame
    {
        readonly HashSet<Enemy> _hm48Mine = new HashSet<Enemy>();

        void Hm48ClearForeign()
        {
            for (int i = 0; i < _en.Length; i++)
            {
                var e = _en[i]; if (e == null || e.boss) continue;
                if (_hm48Mine.Contains(e)) continue;
                if (e.alive || e.dying || e.sr.gameObject.activeSelf)
                {
                    e.alive = false; e.dying = false; e.sr.gameObject.SetActive(false);
                }
            }
        }

        void Hm48ClearAll()
        {
            foreach (var e in _hm48Mine)
            {
                if (e == null) continue;
                e.alive = false; e.dying = false;
                e.bp5 = 0; e.mc6 = 0; e.bo7 = 0; e.nb8 = 0; e.jh9 = 0; e.sh10 = 0;
                e.sr.gameObject.SetActive(false);
            }
            _hm48Mine.Clear();
            Hm48ClearForeign();
        }

        Enemy Hm48SpawnFloor1(EType t, Vector2 at)
        {
            var e = SpawnEnemyAt(t, at);
            if (e == null) return null;
            e.variant = 0; e.k49 = 0; e.m53 = 0;
            e.bp5 = 0; e.mc6 = 0; e.bo7 = 0; e.nb8 = 0; e.jh9 = 0; e.sh10 = 0;
            e.cd49 = 0.25f + Random.value * 0.45f;
            e.cd1967 = 0.30f + Random.value * 0.50f;
            _hm48Mine.Add(e);
            return e;
        }

        Enemy Hm48SpawnCustom(int seg, int which, Vector2 at)
        {
            // seg 1 = Floor 8 (nb8), seg 2 = Floor 9 (jh9), seg 3 = Floor 10 (sh10)
            // which 0 = caster, which 1 = melee
            EType t = (which == 1 && seg >= 2) ? EType.Brute : (which == 1 ? EType.Ghoul : EType.Imp);
            var e = SpawnEnemyAt(t, at);
            if (e == null) return null;
            e.variant = 0; e.k49 = 0; e.m53 = 0;
            e.bp5 = 0; e.mc6 = 0; e.bo7 = 0; e.nb8 = 0; e.jh9 = 0; e.sh10 = 0;
            e.tr.localScale = Vector3.one; e.tr.rotation = Quaternion.identity; e.sr.flipX = false; e.sr.color = Color.white;

            var TT = HellordTuning.I;
            int fl = FloorIdx;
            float hpScale = 1f + TT.floorEnemyHpGrowth * fl;
            float dmgScale = 1f + TT.floorEnemyDmgGrowth * fl;
            Sprite[] fr = null;
            if (seg == 1)
            {
                bool sp1 = which == 1;
                fr = sp1 ? NaiheArt8.Specter() : NaiheArt8.Ferryman();
                e.nb8 = (byte)(sp1 ? 2 : 1); e.nb8St = 0; e.nb8T = Random.Range(0.35f, 0.75f); e.nb8P = e.pos;
                e.maxHp = (sp1 ? 62f : 44f) * hpScale; e.speed = sp1 ? 2.15f : 2.40f; e.radius = sp1 ? 0.56f : 0.48f; e.hitY = sp1 ? 0.62f : 0.55f; e.dmg = (sp1 ? 10.5f : 8.5f) * dmgScale;
            }
            else if (seg == 2)
            {
                bool bf = which == 1;
                fr = bf ? YamaArt9.HalberdBailiff() : YamaArt9.ScrollClerk();
                e.jh9 = (byte)(bf ? 2 : 1); e.jh9St = 0; e.jh9T = Random.Range(0.35f, 0.75f); e.jh9P = e.pos;
                e.maxHp = (bf ? 68f : 46f) * hpScale; e.speed = bf ? 2.10f : 2.35f; e.radius = bf ? 0.58f : 0.50f; e.hitY = bf ? 0.66f : 0.58f; e.dmg = (bf ? 11f : 9f) * dmgScale;
            }
            else
            {
                bool wd = which == 1;
                fr = wd ? SamsaraArt10.WheelWarden() : SamsaraArt10.KarmaMonk();
                e.sh10 = (byte)(wd ? 2 : 1); e.sh10St = 0; e.sh10T = Random.Range(0.35f, 0.75f); e.sh10P = e.pos;
                e.maxHp = (wd ? 74f : 48f) * hpScale; e.speed = wd ? 2.08f : 2.30f; e.radius = wd ? 0.60f : 0.50f; e.hitY = wd ? 0.68f : 0.58f; e.dmg = (wd ? 11.5f : 9.5f) * dmgScale;
            }
            if (fr == null || fr.Length == 0) { e.alive = false; e.sr.gameObject.SetActive(false); return null; }
            e.frames = fr; e.sr.sprite = fr[0]; e.hp = e.maxHp; e.xp = 3; e.walkRow = 0; e.animT = Random.value * 4f;
            _hm48Mine.Add(e);
            return e;
        }

        System.Collections.IEnumerator Hm48GoFloor(int theme)
        {
            int dd = DepthForTheme42(theme);
            _bossKind44 = -1;
            if (FloorIdx != dd)
            {
                TmJumpFloor(dd);
                for (int w = 0; w < 120 && FloorIdx != dd; w++) yield return null;
            }
            for (int w = 0; w < 16; w++) yield return null;
            TmJumpRoom(RoomType.Survive);
            for (int w = 0; w < 90 && (Cur == null || Cur.type != RoomType.Survive); w++) yield return null;
            for (int w = 0; w < 16; w++) yield return null;
        }

        void Hm48ApplyKit()
        {
            ChooseKit1639(new Card { kind = CardKind.NewSkill, kit = 1, kitPick = 1 });
            ChooseKit1639(new Card { kind = CardKind.NewSkill, kit = 2, kitPick = 1 });
            ChooseKit1639(new Card { kind = CardKind.NewSkill, kit = 3, kitPick = 1 });
            skills.Clear();
            skills.Add(new SkillInst { def = HData.Skill(SkillId.Fireball), level = 2 });
            SetHeroLayers();
        }

        System.Collections.IEnumerator EnemySkillsPlaytestCo48(string outDir)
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
            hp = maxHp;

            // Reset all skill counters before Segment 0
            hm48ImpLunges = hm48GhoulGrabs = hm48BruteCharges = hm48EliteSkills = hm48ImpShots = hm48GhoulSpits = 0;
            nb8FerrymanShots = nb8SpecterLunges = 0;
            jh9ScribeShots = jh9BailiffLunges = 0;
            sh10MonkShots = sh10WardenSlams = 0;

            int[] segThemes = { 0, 7, 8, 9 }; // Floor 1, Floor 8, Floor 9, Floor 10
            const int Seg = 180;              // 6.0s per floor at 30 fps
            const int Total = Seg * 4;        // 24.0s (720 frames)

            yield return Hm48GoFloor(segThemes[0]);
            Hm48ApplyKit();
            Hm48ClearAll();

            Arena2239(out var lo, out var hi);
            Vector2 center = (lo + hi) * 0.5f;
            _heroPos = center; _hero.position = new Vector3(center.x, center.y, 0);
            hp = maxHp;

            int fIdx = 0;
            var tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            var wof = new WaitForEndOfFrame();

            float phaseT = 0f;
            int rollCd = 0;
            int[] kitUse = new int[3];
            int seg = 0;
            int[] peakFrame = new int[4];
            int[] peakBullets = new int[4];
            int[] segKills = new int[4];
            var alivePrev = new Dictionary<Enemy, bool>();

            // Snapshot Floor 1 counters at end of segment 0
            int f1ImpLunges = 0, f1GhoulGrabs = 0, f1BruteCharges = 0, f1ImpShots = 0, f1GhoulSpits = 0;

            for (int k = 0; k < Total; k++)
            {
                int newSeg = k / Seg;
                if (newSeg != seg)
                {
                    if (seg == 0)
                    {
                        f1ImpLunges = hm48ImpLunges; f1GhoulGrabs = hm48GhoulGrabs; f1BruteCharges = hm48BruteCharges;
                        f1ImpShots = hm48ImpShots; f1GhoulSpits = hm48GhoulSpits;
                    }
                    seg = newSeg;
                    Hm48ClearAll();
                    alivePrev.Clear();
                    yield return Hm48GoFloor(segThemes[seg]);
                    Hm48ApplyKit();
                    Hm48ClearAll();
                    Arena2239(out lo, out hi);
                    center = (lo + hi) * 0.5f;
                    _heroPos = center; _hero.position = new Vector3(center.x, center.y, 0);
                    hp = maxHp;
                    Debug.Log("[HM48] segment " + seg + " floor " + FloorIdx + " theme " + ThemeSlot53);
                }

                int ks = k - seg * Seg;
                pendingLevels = 0;
                if (mode != Mode.Play) mode = Mode.Play;
                if (hp < maxHp * 0.40f) hp = maxHp * 0.85f;
                Hm48ClearForeign();

                // Spawn full-HP room packs at start of segment and reinforcement wave mid-segment if needed
                int aliveNow = 0;
                foreach (var e in _hm48Mine) if (e.alive) aliveNow++;
                if (ks == 2 || (ks == 95 && aliveNow < 4))
                {
                    if (seg == 0)
                    {
                        EType[] pack = ks == 2
                            ? new[] { EType.Imp, EType.Ghoul, EType.Brute, EType.Imp, EType.Ghoul, EType.Brute }
                            : new[] { EType.Imp, EType.Ghoul, EType.Brute };
                        float baseAng = ks == 2 ? 15f : 195f;
                        for (int j = 0; j < pack.Length; j++)
                        {
                            float a = (baseAng + j * (360f / pack.Length)) * Mathf.Deg2Rad;
                            float rad = 4.6f + (j % 2) * 0.8f;
                            Vector2 p = _heroPos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rad;
                            p.x = Mathf.Clamp(p.x, lo.x + 0.9f, hi.x - 0.9f);
                            p.y = Mathf.Clamp(p.y, lo.y + 0.9f, hi.y - 0.9f);
                            Hm48SpawnFloor1(pack[j], p);
                        }
                    }
                    else
                    {
                        int[] pack = ks == 2 ? new[] { 0, 1, 0, 1, 0, 1 } : new[] { 1, 0, 1 };
                        float baseAng = ks == 2 ? 25f : 205f;
                        for (int j = 0; j < pack.Length; j++)
                        {
                            float a = (baseAng + j * (360f / pack.Length)) * Mathf.Deg2Rad;
                            float rad = 5.0f + (j % 2) * 0.8f;
                            Vector2 p = _heroPos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rad;
                            p.x = Mathf.Clamp(p.x, lo.x + 0.9f, hi.x - 0.9f);
                            p.y = Mathf.Clamp(p.y, lo.y + 0.9f, hi.y - 0.9f);
                            Hm48SpawnCustom(seg, pack[j], p);
                        }
                    }
                }

                // Track kills & peak action frame (most active enemy projectiles + lunging enemies)
                foreach (var e in _hm48Mine)
                {
                    bool wasAlive = alivePrev.TryGetValue(e, out var pv) && pv;
                    if (wasAlive && !e.alive) segKills[seg]++;
                    alivePrev[e] = e.alive;
                }
                int actBullets = 0;
                if (_eb49 != null) for (int i = 0; i < _eb49.Count; i++) if (_eb49[i] != null && _eb49[i].alive) actBullets++;
                int actLunges = 0;
                foreach (var e in _hm48Mine)
                {
                    if (!e.alive) continue;
                    if ((seg == 0 && (e.s49 == 1 || e.s49 == 2 || e.s49 == 3)) ||
                        (seg == 1 && (e.nb8St == 1 || e.nb8St == 2)) ||
                        (seg == 2 && (e.jh9St == 1 || e.jh9St == 2)) ||
                        (seg == 3 && (e.sh10St == 1 || e.sh10St == 2))) actLunges++;
                }
                int score = actBullets + actLunges * 3;
                if (ks >= 35 && ks <= 155 && score > peakBullets[seg])
                {
                    peakBullets[seg] = score;
                    peakFrame[seg] = fIdx;
                }

                // Pro-player steering: kite cleanly, weave between enemy projectiles, dodge lunges, punish openings
                Enemy nearest = null; float bestD = 999f; Vector2 avg = Vector2.zero; int cnt = 0;
                foreach (var e in _hm48Mine)
                {
                    if (!e.alive) continue;
                    avg += e.pos; cnt++;
                    float d = (e.pos - _heroPos).sqrMagnitude;
                    if (d < bestD) { bestD = d; nearest = e; }
                }
                Vector2 tgt = nearest != null ? nearest.pos : center;
                Vector2 move = Vector2.zero;
                Vector2 toT = tgt - _heroPos; float dT = toT.magnitude; Vector2 dirT = dT > 0.05f ? toT / dT : Vector2.right;
                Vector2 tang = new Vector2(-dirT.y, dirT.x) * (Mathf.Sin(phaseT * 0.65f) >= 0f ? 1f : -1f);
                float ideal = seg == 0 ? 3.4f : 4.2f;
                if (dT < ideal - 1.0f) move -= dirT * 1.15f; else if (dT > ideal + 1.5f) move += dirT * 0.85f;
                move += tang * 0.95f;
                if (cnt > 0)
                {
                    Vector2 away = _heroPos - avg / cnt;
                    if (away.magnitude < 2.5f && away.sqrMagnitude > 0.001f) move += away.normalized * 1.0f;
                }
                bool bulletClose = false;
                if (_eb49 != null)
                {
                    for (int i = 0; i < _eb49.Count; i++)
                    {
                        var b = _eb49[i]; if (b == null || !b.alive) continue;
                        Vector2 rel = _heroPos - b.p; float d = rel.magnitude;
                        if (d < 2.7f)
                        {
                            Vector2 bv = b.v.sqrMagnitude > 0.01f ? b.v.normalized : Vector2.right;
                            Vector2 perp = new Vector2(-bv.y, bv.x);
                            float side = Vector2.Dot(rel, perp) >= 0f ? 1f : -1f;
                            move += (perp * side * 2.4f + rel.normalized * 0.9f) * (1f - d / 2.7f);
                            if (d < 1.35f) bulletClose = true;
                        }
                    }
                }
                Vector2 toC = center - _heroPos; if (toC.magnitude > 5.8f) move += toC.normalized * 1.2f;
                if (_heroPos.x < lo.x + 1.5f) move.x += 1f; if (_heroPos.x > hi.x - 1.5f) move.x -= 1f;
                if (_heroPos.y < lo.y + 1.5f) move.y += 1f; if (_heroPos.y > hi.y - 1.5f) move.y -= 1f;
                _f10PlayMove = move.sqrMagnitude > 0.01f ? move.normalized : tang;

                atMouse986 = tgt;
                HInput.AtLmb = true;
                HInput.AtRmb = (ks % 75 == 40);
                HInput.AtUlt = (ks == 130);
                bool danger = bulletClose || (nearest != null && dT < 1.7f);
                HInput.AtDash = danger && rollCd <= 0;
                if (HInput.AtDash) { rollCd = 38; kitUse[0]++; } else if (rollCd > 0) rollCd--;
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
            sb.Append("{\n");
            sb.Append("  \"frames\": " + fIdx + ", \"fps\": 30, \"seconds\": " + (fIdx / 30f).ToString("0.00") + ",\n");
            sb.Append("  \"fullHp\": true,\n");
            sb.Append("  \"floor1\": {\"impLunges\": " + f1ImpLunges + ", \"ghoulGrabs\": " + f1GhoulGrabs + ", \"bruteCharges\": " + f1BruteCharges + ", \"impShots\": " + f1ImpShots + ", \"ghoulSpits\": " + f1GhoulSpits + ", \"kills\": " + segKills[0] + ", \"peakFrame\": " + peakFrame[0] + ", \"peakScore\": " + peakBullets[0] + "},\n");
            sb.Append("  \"floor8\": {\"ferrymanDoublePincers\": " + nb8FerrymanShots + ", \"specterGhostDashes\": " + nb8SpecterLunges + ", \"kills\": " + segKills[1] + ", \"peakFrame\": " + peakFrame[1] + ", \"peakScore\": " + peakBullets[1] + "},\n");
            sb.Append("  \"floor9\": {\"scribeTalismanFans\": " + jh9ScribeShots + ", \"bailiffHalberdCharges\": " + jh9BailiffLunges + ", \"kills\": " + segKills[2] + ", \"peakFrame\": " + peakFrame[2] + ", \"peakScore\": " + peakBullets[2] + "},\n");
            sb.Append("  \"floor10\": {\"monkKarmaVolleys\": " + sh10MonkShots + ", \"wardenSlamRings\": " + sh10WardenSlams + ", \"kills\": " + segKills[3] + ", \"peakFrame\": " + peakFrame[3] + ", \"peakScore\": " + peakBullets[3] + "},\n");
            sb.Append("  \"kit\": {\"lmb\": \"" + (skills.Count > 0 ? skills[0].def.id.ToString() : "none") + "\", \"dashPresses\": " + kitUse[0] + ", \"rmbPresses\": " + kitUse[1] + ", \"ultPresses\": " + kitUse[2] + "},\n");
            sb.Append("  \"heroHpEnd\": " + hp.ToString("0") + "\n}\n");
            System.IO.File.WriteAllText(System.IO.Path.Combine(outDir, "capture_meta.json"), sb.ToString());
            Debug.Log("[HM48] Done! " + sb.ToString().Replace("\n", " "));
            Application.Quit(0);
        }
    }
}
