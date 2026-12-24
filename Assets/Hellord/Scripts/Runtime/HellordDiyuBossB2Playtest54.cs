using System.Collections.Generic;
using UnityEngine;

// HM-54: CLI-gated smooth 30 fps playtest of Diyu Boss Batch 2 (-diyuBossB2Playtest <outDir>):
// Floor 5 Pool of Blood Hell (Blood-Pool Centipede, theme 4, kind 5)
// -> Floor 6 Mirror of Retribution Hell (Karma Mirror Judge Option A, theme 5, kind 6)
// -> Floor 7 Boiling Oil Cauldron Hell (Oil-Cauldron Yaksha, theme 6, kind 7)
// Each boss on its own real boss arena, 480 frames (16.0 s) per boss = 1440 frames / 48 s.
namespace Hellord
{
    public partial class HellordGame
    {
        static readonly string[] Db2BossNames54 = { "centipede", "mirror_judge", "yaksha" };
        static readonly int[] Db2Themes54 = { 4, 5, 6 };
        static readonly int[] Db2BossKinds54 = { 5, 6, 7 };
        static readonly string[] Db2States54 = { "idle", "walk", "attack", "cast", "hurt", "death" };

        System.Collections.IEnumerator Db2GoBoss54(int theme)
        {
            int dd = DepthForTheme42(theme);
            _bossKind44 = -1;
            if (FloorIdx != dd) { TmJumpFloor(dd); for (int w = 0; w < 180 && FloorIdx != dd; w++) yield return null; }
            for (int w = 0; w < 18; w++) yield return null;
            TmJumpBoss();
            for (int w = 0; w < 180 && !BossAlive; w++) yield return null;
            for (int w = 0; w < 10; w++) yield return null;
        }

        void Db2SeedBag54(int seg)
        {
            if (seg == 0 && _cp5Bag.Count < 2) { _cp5Bag.Clear(); _cp5Bag.Add(3); _cp5Bag.Add(1); _cp5Bag.Add(3); _cp5Bag.Add(0); _cp5Bag.Add(2); }
            if (seg == 1 && _mj6Bag.Count < 2) { _mj6Bag.Clear(); _mj6Bag.Add(0); _mj6Bag.Add(2); _mj6Bag.Add(1); _mj6Bag.Add(3); _mj6Bag.Add(0); }
        }

        void Db2ClearAdds54()
        {
            if (_en == null) return;
            for (int i = 0; i < _en.Length; i++)
            {
                var e = _en[i];
                if (e == null || e.boss || e.bp5 == 3 || e.bp5 == 4 || e.mc6 == 3) continue;
                if (e.alive || e.dying || (e.sr != null && e.sr.gameObject.activeSelf))
                {
                    e.alive = false; e.dying = false;
                    if (e.sr != null) e.sr.gameObject.SetActive(false);
                }
            }
        }

        void Db2Kit54()
        {
            ChooseKit1639(new Card { kind = CardKind.NewSkill, kit = 1, kitPick = 1 });
            ChooseKit1639(new Card { kind = CardKind.NewSkill, kit = 2, kitPick = 1 });
            ChooseKit1639(new Card { kind = CardKind.NewSkill, kit = 3, kitPick = 1 });
            skills.Clear();
            skills.Add(new SkillInst { def = HData.Skill(SkillId.Fireball), level = 2 });
            SetHeroLayers();
        }

        System.Collections.IEnumerator DiyuBossB2PlaytestCo54(string outDir)
        {
            string fdir = System.IO.Path.Combine(outDir, "frames");
            System.IO.Directory.CreateDirectory(outDir);
            System.IO.Directory.CreateDirectory(fdir);
            foreach (var old in System.IO.Directory.GetFiles(fdir, "f*.jpg")) System.IO.File.Delete(old);

            Time.captureFramerate = 30;
            var T = HellordTuning.I;
            T.kit1618 = true; T.kitBar1641 = true; T.kitSlotOverride1639 = false;
            T.bossAdds1006 = false;
            T.camResHud636 = false; // HM-54: hide the CAM / SAFE debug overlay in the review clip

            yield return null; yield return null;
            PreloadStop1675();
            _pactPath51 = 0; _pactSel51 = 0; _pactSealed51 = true;
            ResetRun();
            _pactPath51 = 0; _pactSel51 = 0; _pactSealed51 = true; PactApply51();
            PreloadStop1675();

            var tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            var wof = new WaitForEndOfFrame();
            int fIdx = 0;
            const int Seg = 480;
            var sb = new System.Text.StringBuilder();
            sb.Append("{\n  \"fps\": 30,\n");
            float phaseT = 0f; int rollCd = 0;
            int[] kitUse = new int[3];

            for (int seg = 0; seg < 3; seg++)
            {
                yield return Db2GoBoss54(Db2Themes54[seg]);
                Db2Kit54();
                hp = maxHp;
                int kind = BossKind44;
                int[] cnt = new int[6];
                int foreign = 0, deathStart = -1, idlePauseFrames = 0;
                float hp0 = _boss != null ? _boss.maxHp : 0f;
                bool scaled = false;
                string room = _room != null ? _room.Name : "null";
                Debug.Log("[DB2] segment " + seg + " floor " + FloorIdx + " theme " + ThemeSlot53 + " bossKind " + kind + " room " + room + " bossAlive " + BossAlive + " hp " + hp0 + " screen " + Screen.width + "x" + Screen.height + " active " + DiyuBossB2Active54());
                Db2SeedBag54(seg);
                float hpFloor = 0f; int side = 1; int pauseLeft = 0; int pausesDone = 0; Vector2 pinPos = Vector2.zero; bool pinned = false;
                var trace = new System.Text.StringBuilder("ks,subSt,anim,frame,bs,hp,alive,dying,flip,bx,by,hx,hy\n");

                for (int ks = 0; ks < Seg; ks++)
                {
                    pendingLevels = 0;
                    if (mode != Mode.Play) mode = Mode.Play;
                    if (hp < maxHp * 0.45f) hp = maxHp * 0.85f;

                    if (_boss != null && BossAlive && !scaled && ks >= 2)
                    {
                        scaled = true;
                        _boss.maxHp *= 3.5f; _boss.hp = _boss.maxHp; hpFloor = _boss.maxHp * 0.55f;
                    }
                    if (_boss != null && BossAlive && ks < 425 && _boss.hp < hpFloor) _boss.hp = hpFloor;
                    if (_boss != null && BossAlive && ks >= 425) Damage(_boss, _boss.maxHp * 0.075f, false, false, false); // HM-54 timing pass: let the boss survive past its hurt frames so the death is shown
                    if (_boss != null && BossAlive && ks % 60 == 0) Db2SeedBag54(seg);
                    Db2ClearAdds54();

                    bool inCool = (seg == 0 && _cp5St == CpStCool) || (seg == 1 && _mj6St == MjStCool) || (seg == 2 && _cw7St == CwStCool);
                    bool pauseWindow = false; // HM-54 timing pass: no artificial idle pauses in the showcase (was pinning the boss idle for 28 frames)
                    if (pauseWindow && pauseLeft == 0 && !pinned && _boss != null && BossAlive && inCool && _bossIntroT <= 0f)
                    {
                        pauseLeft = 28; pausesDone++; pinPos = _boss.pos; pinned = true;
                    }
                    if (pinned)
                    {
                        if (pauseLeft > 0 && _boss != null && BossAlive && inCool)
                        {
                            _boss.pos = pinPos; if (_bossRoot) _bossRoot.position = new Vector3(pinPos.x, pinPos.y, 0);
                            if (seg == 0) _cp5T = Mathf.Max(_cp5T, 0.4f);
                            if (seg == 1) _mj6T = Mathf.Max(_mj6T, 0.4f);
                            if (seg == 2) _cw7T = Mathf.Max(_cw7T, 0.4f);
                            pauseLeft--; idlePauseFrames++;
                        }
                        else { pinned = false; pauseLeft = 0; }
                    }

                    Arena2239(out var lo, out var hi);
                    Vector2 center = (lo + hi) * 0.5f;
                    Vector2 bPos = (_boss != null) ? _boss.pos : center;
                    if (bPos.x > hi.x - 6.0f) side = -1; else if (bPos.x < lo.x + 6.0f) side = 1;
                    float dist = seg == 0 ? 5.6f : 4.8f;
                    Vector2 anchor = bPos + new Vector2(side * dist, -1.2f + 0.7f * Mathf.Sin(phaseT * 1.1f));
                    Vector2 toB = bPos - _heroPos; float dB = toB.magnitude;
                    Vector2 move = anchor - _heroPos;
                    if (move.magnitude < 0.35f) move = Vector2.zero;
                    bool threatClose = (seg == 2 && _cw7St == CwStCleave && dB < 3.8f) || (seg == 0 && _cp5St == CpStSurgeRun && dB < 3.8f) || dB < 2.6f;
                    if (threatClose) move += (_heroPos - bPos).normalized * 1.8f + new Vector2(0f, _heroPos.y >= bPos.y ? 1.2f : -1.2f);
                    if (_heroPos.x < lo.x + 1.4f) move.x += 1.2f; if (_heroPos.x > hi.x - 1.4f) move.x -= 1.2f;
                    if (_heroPos.y < lo.y + 1.4f) move.y += 1.2f; if (_heroPos.y > hi.y - 1.4f) move.y -= 1.2f;
                    _f10PlayMove = move.sqrMagnitude > 0.01f ? move.normalized * Mathf.Clamp01(move.magnitude) : Vector2.zero;
                    atMouse986 = bPos;
                    HInput.AtLmb = _boss != null && BossAlive && !pinned;
                    HInput.AtRmb = (ks % 115 == 65) && !pinned;
                    HInput.AtUlt = false;
                    bool danger = (seg == 2 && _cw7St == CwStCleave && _cw7Sub == 1 && dB < 3.6f) || dB < 1.9f;
                    HInput.AtDash = danger && rollCd <= 0;
                    if (HInput.AtDash) { rollCd = 42; kitUse[0]++; } else if (rollCd > 0) rollCd--;
                    if (HInput.AtRmb) kitUse[1]++;

                    yield return wof;
                    if (tex.width != Screen.width || tex.height != Screen.height) { Destroy(tex); tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false); }
                    tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0, false);
                    tex.Apply(false, false);
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(fdir, "f" + fIdx.ToString("00000") + ".jpg"), tex.EncodeToJPG(93));
                    fIdx++;
                    phaseT += 1f / 30f;

                    if (_bossBody != null && _bossBody.sprite != null && _bossRoot != null && _bossRoot.gameObject.activeSelf && _bossBody.enabled)
                    {
                        bool owns = DiyuBossB2OwnsSprite54(_bossBody.sprite) || (kind == 5 && _cp5Submerged);
                        if (!owns) foreign++;
                        string a = db2Anim54;
                        for (int i = 0; i < 6; i++) if (Db2States54[i] == a) cnt[i]++;
                        if (a == "death" && deathStart < 0) deathStart = ks;
                    }
                    int subSt = seg == 0 ? _cp5St : seg == 1 ? _mj6St : _cw7St;
                    trace.Append(ks + "," + subSt + "," + db2Anim54 + "," + db2Frame54 + "," + _bs + "," + (_boss != null ? _boss.hp.ToString("0") : "") + "," + BossAlive + "," + (_boss != null && _boss.dying) + "," + (_bossBody != null && _bossBody.flipX) + "," + (_boss != null ? _boss.pos.x.ToString("0.0") : "") + "," + (_boss != null ? _boss.pos.y.ToString("0.0") : "") + "," + _heroPos.x.ToString("0.0") + "," + _heroPos.y.ToString("0.0") + "\n");
                    if (ks == Seg - 1) System.IO.File.WriteAllText(System.IO.Path.Combine(outDir, "trace_" + Db2BossNames54[seg] + ".csv"), trace.ToString());
                }

                sb.Append("  \"" + Db2BossNames54[seg] + "\": {\"floor\": " + (seg + 5) + ", \"theme\": " + ThemeSlot53 + ", \"bossKind\": " + kind + ", \"expectedKind\": " + Db2BossKinds54[seg] + ", \"room\": \"" + room + "\", \"hpAtSpawn\": " + hp0.ToString("0") + ", \"deathStartFrameInSeg\": " + deathStart + ", \"frames\": {");
                for (int i = 0; i < 6; i++) sb.Append((i > 0 ? ", " : "") + "\"" + Db2States54[i] + "\": " + cnt[i]);
                sb.Append("}, \"framesShowingNonBatch2Sprite\": " + foreign + ", \"idlePauseFrames\": " + idlePauseFrames + "},\n");
                HInput.AtLmb = HInput.AtRmb = HInput.AtDash = HInput.AtUlt = false;
                _f10PlayMove = Vector2.zero;
            }

            atMouse986 = null;
            Time.captureFramerate = 0;
            Destroy(tex);
            sb.Append("  \"totalFrames\": " + fIdx + ", \"width\": " + Screen.width + ", \"height\": " + Screen.height + ", \"heroHpEnd\": " + hp.ToString("0") + ", \"dashPresses\": " + kitUse[0] + ", \"rmbPresses\": " + kitUse[1] + "\n}\n");
            System.IO.File.WriteAllText(System.IO.Path.Combine(outDir, "capture_meta.json"), sb.ToString());
            Debug.Log("[DiyuBossB2Playtest] Done! " + sb.ToString().Replace("\n", " "));
            Application.Quit(0);
        }
    }
}
