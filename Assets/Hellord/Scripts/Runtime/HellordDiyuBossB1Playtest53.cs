using System.Collections.Generic;
using UnityEngine;

// HM-53: CLI-gated smooth 30 fps playtest of Diyu Boss Batch 1 (-diyuBossB1Playtest <outDir>):
// Floor 1 Ox-Pit (Ox-Head) -> Floor 2 Frozen Hell (Ice Gorilla) -> Floor 3 Burning Hell (Qilin Chariot) -> Floor 4 Mortar Hell (Horse-Face),
// each on its real boss arena, 180 frames (6.0 s) per boss = 720 frames / 24 s. Full unlocked kit (LMB Fireball + SPACE / RMB / R picks).
// Boss HP is scaled ONLY inside this flag so each boss fights ~4.5 s and dies in the last ~1.5 s. Normal gameplay HP is untouched.
namespace Hellord
{
    public partial class HellordGame
    {
        static readonly string[] Db1BossNames53 = { "oxhead", "gorilla", "qilin", "horseface" };
        static readonly int[] Db1BossKinds53 = { 0, 3, 4, 2 };
        static readonly string[] Db1States53 = { "idle", "walk", "attack", "cast", "hurt", "death" };

        System.Collections.IEnumerator Db1GoBoss53(int theme)
        {
            int dd = DepthForTheme42(theme);
            _bossKind44 = -1;
            if (FloorIdx != dd) { TmJumpFloor(dd); for (int w = 0; w < 150 && FloorIdx != dd; w++) yield return null; }
            for (int w = 0; w < 18; w++) yield return null;
            TmJumpBoss();
            for (int w = 0; w < 150 && !BossAlive; w++) yield return null;
            for (int w = 0; w < 10; w++) yield return null;
        }

        void Db1LongBag53(int seg)
        {
            // showcase order alternating melee and cast moves (playtest only)
            if (seg == 0 && _oxBag.Count < 2) { _oxBag.Clear(); _oxBag.Add(2); _oxBag.Add(3); _oxBag.Add(4); _oxBag.Add(3); _oxBag.Add(1); _oxBag.Add(3); }
            if (seg == 1 && _gorBag.Count < 2) { _gorBag.Clear(); _gorBag.Add(4); _gorBag.Add(2); _gorBag.Add(0); _gorBag.Add(3); _gorBag.Add(5); _gorBag.Add(2); }
            if (seg == 2 && _qBag.Count < 2) { _qBag.Clear(); _qBag.Add(0); _qBag.Add(1); _qBag.Add(0); _qBag.Add(3); _qBag.Add(0); _qBag.Add(2); }
            if (seg == 3 && _hfBag.Count < 2) { _hfBag.Clear(); _hfBag.Add(4); _hfBag.Add(2); _hfBag.Add(0); _hfBag.Add(3); _hfBag.Add(5); _hfBag.Add(1); }
        }

        void Db1ClearAdds53()
        {
            if (_en == null) return;
            for (int i = 0; i < _en.Length; i++)
            {
                var e = _en[i]; if (e == null || e.boss) continue;
                if (e.alive || e.dying || (e.sr != null && e.sr.gameObject.activeSelf)) { e.alive = false; e.dying = false; if (e.sr != null) e.sr.gameObject.SetActive(false); }
            }
        }

        void Db1Kit53()
        {
            ChooseKit1639(new Card { kind = CardKind.NewSkill, kit = 1, kitPick = 1 });
            ChooseKit1639(new Card { kind = CardKind.NewSkill, kit = 2, kitPick = 1 });
            ChooseKit1639(new Card { kind = CardKind.NewSkill, kit = 3, kitPick = 1 });
            skills.Clear();
            skills.Add(new SkillInst { def = HData.Skill(SkillId.Fireball), level = 2 });
            SetHeroLayers();
        }

        System.Collections.IEnumerator DiyuBossB1PlaytestCo53(string outDir)
        {
            string fdir = System.IO.Path.Combine(outDir, "frames");
            System.IO.Directory.CreateDirectory(outDir);
            System.IO.Directory.CreateDirectory(fdir);
            foreach (var old in System.IO.Directory.GetFiles(fdir, "f*.jpg")) System.IO.File.Delete(old);

            Time.captureFramerate = 30;
            var T = HellordTuning.I;
            T.kit1618 = true; T.kitBar1641 = true; T.kitSlotOverride1639 = false;
            T.bossAdds1006 = false; // longer cut: no trash adds covering the boss (playtest only)

            yield return null; yield return null;
            PreloadStop1675();
            _pactPath51 = 0; _pactSel51 = 0; _pactSealed51 = true;
            ResetRun();
            _pactPath51 = 0; _pactSel51 = 0; _pactSealed51 = true; PactApply51();
            PreloadStop1675();
            pendingLevels = 0; mode = Mode.Play; _tmOpen = false;

            var tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            var wof = new WaitForEndOfFrame();
            int fIdx = 0;
            const int Seg = 450, Total = Seg * 4; // longer cut: 15.0 s per boss = 60 s
            var sb = new System.Text.StringBuilder();
            sb.Append("{\n  \"fps\": 30,\n");
            float phaseT = 0f; int rollCd = 0;
            int[] kitUse = new int[3];

            for (int seg = 0; seg < 4; seg++)
            {
                yield return Db1GoBoss53(seg);
                Db1Kit53();
                hp = maxHp;
                int kind = BossKind44;
                int[,] cnt = new int[1, 6];
                int foreign = 0, deathFrames = 0, walkWhileStill = 0;
                int deathStart = -1;
                float hp0 = _boss != null ? _boss.maxHp : 0f;
                bool scaled = false;
                string room = _room != null ? _room.Name : "null";
                Vector2 prevBoss = _boss != null ? _boss.pos : Vector2.zero;
                Debug.Log("[DB1] segment " + seg + " floor " + FloorIdx + " theme " + ThemeSlot53 + " bossKind " + kind + " room " + room + " bossAlive " + BossAlive + " hp " + hp0 + " screen " + Screen.width + "x" + Screen.height + " active " + DiyuBossB1Active53());
                db1Seen53.Clear();
                Db1LongBag53(seg);
                float hpFloor = 0f; int side = 1; int pauseLeft = 0; Vector2 pinPos = Vector2.zero; bool pinned = false;
                int idlePauseFrames = 0;
                var trace = new System.Text.StringBuilder("ks,gorSt,anim,frame,bs,animName,hp,alive,dying,flip,bx,by,hx,hy\n");

                for (int ks = 0; ks < Seg; ks++)
                {
                    pendingLevels = 0;
                    if (mode != Mode.Play) mode = Mode.Play;
                    if (hp < maxHp * 0.45f) hp = maxHp * 0.85f;

                    // playtest-only HP: first hit of the segment rescales so the boss lasts ~4.5 s
                    if (_boss != null && BossAlive && !scaled && ks >= 2)
                    {
                        scaled = true;
                        _boss.maxHp *= 3.0f; _boss.hp = _boss.maxHp; hpFloor = _boss.maxHp * 0.55f; // longer cut: tanky so the fight lasts ~13.5 s
                    }
                    // finish: from 4.6 s chip the boss down so the death_6f collapse plays inside the last ~1.4 s
                    if (_boss != null && BossAlive && ks < 405 && _boss.hp < hpFloor) _boss.hp = hpFloor;
                    // finish: from 13.5 s chip the boss down so the death_6f collapse plays and holds the corpse in the last ~1.5 s
                    if (_boss != null && BossAlive && ks >= 396) Damage(_boss, _boss.maxHp * 0.08f, false, false, false);
                    if (_boss != null && BossAlive && ks % 60 == 0) Db1LongBag53(seg);
                    Db1ClearAdds53();

                    // visible idle pauses: ~0.9 s standing still between moves (only while the boss is walking, never mid-move)
                    bool pauseWindow = (ks >= 128 && ks < 156) || (ks >= 236 && ks < 264) || (ks >= 344 && ks < 372);
                    if (pauseWindow && pauseLeft == 0 && !pinned && _boss != null && BossAlive && _bs == BS.Walk && _bossIntroT <= 0f) { pauseLeft = 27; pinPos = _boss.pos; pinned = true; }
                    if (pinned)
                    {
                        if (pauseLeft > 0 && _boss != null && BossAlive && _bs == BS.Walk)
                        {
                            _boss.pos = pinPos; if (_bossRoot) _bossRoot.position = new Vector3(pinPos.x, pinPos.y, 0);
                            _bsT = Mathf.Max(_bsT, 0.5f);
                            if (_st2239 == StRest2239) _stT2239 = Mathf.Max(_stT2239, 0.5f);
                            pauseLeft--; idlePauseFrames++;
                        }
                        else { pinned = false; pauseLeft = 0; }
                    }

                    // pro steering: stay beside the boss (left or right, slightly below) so the boss body is never covered by the hero
                    Arena2239(out var lo, out var hi);
                    Vector2 center = (lo + hi) * 0.5f;
                    Vector2 bPos = (_boss != null) ? _boss.pos : center;
                    if (bPos.x > hi.x - 6.5f) side = -1; else if (bPos.x < lo.x + 6.5f) side = 1;
                    float dist = 4.6f;
                    Vector2 anchor = bPos + new Vector2(side * dist, -1.1f + 0.5f * Mathf.Sin(phaseT * 0.9f));
                    bool charging = _bs == BS.Charge || _bs == BS.Lunge || _bs == BS.ChargeTell || _bs == BS.LungeTell || OxCharging2277;
                    Vector2 toB = bPos - _heroPos; float dB = toB.magnitude;
                    Vector2 move = anchor - _heroPos;
                    if (move.magnitude < 0.35f) move = Vector2.zero;
                    if (charging && dB < 3.6f) move += new Vector2(0f, _heroPos.y >= bPos.y ? 1.5f : -1.5f); // sidestep a charge vertically, stay off the body
                    if (dB < 2.6f) move += (_heroPos - bPos).normalized * 1.5f;
                    if (_heroPos.x < lo.x + 1.2f) move.x += 1f; if (_heroPos.x > hi.x - 1.2f) move.x -= 1f;
                    if (_heroPos.y < lo.y + 1.2f) move.y += 1f; if (_heroPos.y > hi.y - 1.2f) move.y -= 1f;
                    _f10PlayMove = move.sqrMagnitude > 0.01f ? move.normalized * Mathf.Clamp01(move.magnitude) : Vector2.zero;
                    atMouse986 = bPos;
                    HInput.AtLmb = _boss != null && BossAlive && !pinned; // hold fire during the idle pauses so hurt frames do not break the idle
                    HInput.AtRmb = (ks % 110 == 60) && !pinned;
                    HInput.AtUlt = false; // no big ult FX covering the boss
                    bool danger = (charging && dB < 3.2f) || dB < 1.7f || (_bs == BS.Sweep && dB < 3.4f);
                    HInput.AtDash = danger && rollCd <= 0;
                    if (HInput.AtDash) { rollCd = 40; kitUse[0]++; } else if (rollCd > 0) rollCd--;
                    if (HInput.AtRmb) kitUse[1]++; if (HInput.AtUlt) kitUse[2]++;

                    yield return wof;
                    if (tex.width != Screen.width || tex.height != Screen.height) { Destroy(tex); tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false); }
                    tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0, false);
                    tex.Apply(false, false);
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(fdir, "f" + fIdx.ToString("00000") + ".jpg"), tex.EncodeToJPG(93));
                    fIdx++;
                    phaseT += 1f / 30f;

                    // telemetry (after the frame rendered)
                    if (_bossBody != null && _bossBody.sprite != null && _bossRoot != null && _bossRoot.gameObject.activeSelf && _bossBody.enabled)
                    {
                        bool owns = DiyuBossB1OwnsSprite53(_bossBody.sprite);
                        if (!owns) foreign++;
                        string a = db1Anim53;
                        for (int i = 0; i < 6; i++) if (Db1States53[i] == a) cnt[0, i]++;
                        if (a == "death" && deathStart < 0) deathStart = ks;
                        if (a == "death") deathFrames++;
                        if (_boss != null) prevBoss = _boss.pos;
                    }
                    trace.Append(ks + "," + (seg == 1 ? _gorSt.ToString() : "-") + "," + db1Anim53 + "," + db1Frame53 + "," + _bs + "," + _anim + "," + (_boss != null ? _boss.hp.ToString("0") : "") + "," + BossAlive + "," + (_boss != null && _boss.dying) + "," + (_bossBody != null && _bossBody.flipX) + "," + (_boss != null ? _boss.pos.x.ToString("0.0") : "") + "," + (_boss != null ? _boss.pos.y.ToString("0.0") : "") + "," + _heroPos.x.ToString("0.0") + "," + _heroPos.y.ToString("0.0") + "\n");
                    if (ks == Seg - 1) System.IO.File.WriteAllText(System.IO.Path.Combine(outDir, "trace_" + Db1BossNames53[seg] + ".csv"), trace.ToString());
                    if (ks % 15 == 0) Debug.Log("[DB1] seg " + seg + " ks " + ks + " anim " + db1Anim53 + " f" + db1Frame53 + " bs " + _bs + " _anim " + _anim + " hp " + (_boss != null ? _boss.hp.ToString("0") : "-") + " alive " + BossAlive + " dying " + (_boss != null && _boss.dying) + " flip " + (_bossBody != null && _bossBody.flipX) + " scale " + (_bossBody != null ? _bossBody.transform.localScale.x.ToString("0.00") : "-") + " spr " + (_bossBody != null && _bossBody.sprite != null ? _bossBody.sprite.name : "null"));
                }

                sb.Append("  \"" + Db1BossNames53[seg] + "\": {\"floor\": " + (seg + 1) + ", \"bossKind\": " + kind + ", \"expectedKind\": " + Db1BossKinds53[seg] + ", \"room\": \"" + room + "\", \"hpAtSpawn\": " + hp0.ToString("0") + ", \"deathStartFrameInSeg\": " + deathStart + ", \"frames\": {");
                for (int i = 0; i < 6; i++) sb.Append((i > 0 ? ", " : "") + "\"" + Db1States53[i] + "\": " + cnt[0, i]);
                sb.Append("}, \"framesShowingNonBatch1Sprite\": " + foreign + ", \"idlePauseFrames\": " + idlePauseFrames + "},\n");
                HInput.AtLmb = HInput.AtRmb = HInput.AtDash = HInput.AtUlt = false;
                _f10PlayMove = Vector2.zero;
            }

            atMouse986 = null;
            Time.captureFramerate = 0;
            Destroy(tex);
            sb.Append("  \"totalFrames\": " + fIdx + ", \"width\": " + Screen.width + ", \"height\": " + Screen.height + ", \"heroHpEnd\": " + hp.ToString("0") + ", \"dashPresses\": " + kitUse[0] + ", \"rmbPresses\": " + kitUse[1] + ", \"ultPresses\": " + kitUse[2] + "\n}\n");
            System.IO.File.WriteAllText(System.IO.Path.Combine(outDir, "capture_meta.json"), sb.ToString());
            Debug.Log("[DiyuBossB1Playtest] Done! " + sb.ToString().Replace("\n", " "));
            Application.Quit(0);
        }
    }
}
