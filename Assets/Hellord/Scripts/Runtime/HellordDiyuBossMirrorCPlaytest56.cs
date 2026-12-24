using System.Collections.Generic;
using UnityEngine;

// HM-56: CLI-gated smooth 30 fps playtest of the Floor 6 living karma mirror (-mirrorCPlaytest <outDir>):
// Floor 6 Mirror of Retribution Hell (theme 5, kind 6), real boss arena, 840 frames (28.0 s). Scripted showcase hero.
namespace Hellord
{
    public partial class HellordGame
    {
        static readonly string[] Mc56PStates = { "idle", "walk", "attack", "cast", "hurt", "death" };

        System.Collections.IEnumerator Mc56PGoBoss(int theme)
        {
            int dd = DepthForTheme42(theme);
            _bossKind44 = -1;
            if (FloorIdx != dd) { TmJumpFloor(dd); for (int w = 0; w < 180 && FloorIdx != dd; w++) yield return null; }
            for (int w = 0; w < 18; w++) yield return null;
            TmJumpBoss();
            for (int w = 0; w < 180 && !BossAlive; w++) yield return null;
            for (int w = 0; w < 10; w++) yield return null;
        }

        void Mc56PSeedBag()
        {
            // relay, prism (melee anim), twin, shatter (melee anim), wall barrage, relay
            if (_mj6Bag.Count < 2) { _mj6Bag.Clear(); _mj6Bag.Add(0); _mj6Bag.Add(2); _mj6Bag.Add(1); _mj6Bag.Add(3); _mj6Bag.Add(4); _mj6Bag.Add(0); }
        }

        void Mc56PClearAdds()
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

        void Mc56PKit()
        {
            ChooseKit1639(new Card { kind = CardKind.NewSkill, kit = 1, kitPick = 1 });
            ChooseKit1639(new Card { kind = CardKind.NewSkill, kit = 2, kitPick = 1 });
            ChooseKit1639(new Card { kind = CardKind.NewSkill, kit = 3, kitPick = 1 });
            skills.Clear();
            skills.Add(new SkillInst { def = HData.Skill(SkillId.Fireball), level = 2 });
            SetHeroLayers();
        }

        System.Collections.IEnumerator MirrorCPlaytestCo56(string outDir)
        {
            string fdir = System.IO.Path.Combine(outDir, "frames");
            System.IO.Directory.CreateDirectory(outDir);
            System.IO.Directory.CreateDirectory(fdir);
            foreach (var old in System.IO.Directory.GetFiles(fdir, "f*.jpg")) System.IO.File.Delete(old);

            Time.captureFramerate = 30;
            var T = HellordTuning.I;
            T.kit1618 = true; T.kitBar1641 = true; T.kitSlotOverride1639 = false;
            T.bossAdds1006 = false;
            T.camResHud636 = false; // hide the CAM / SAFE debug overlay in the review clip

            yield return null; yield return null;
            PreloadStop1675();
            _pactPath51 = 0; _pactSel51 = 0; _pactSealed51 = true;
            ResetRun();
            _pactPath51 = 0; _pactSel51 = 0; _pactSealed51 = true; PactApply51();
            PreloadStop1675();

            var tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            var wof = new WaitForEndOfFrame();
            int fIdx = 0;
            const int Seg = 840;
            const int KillFrom = 770;
            var sb = new System.Text.StringBuilder();
            sb.Append("{\n  \"fps\": 30,\n");
            float phaseT = 0f; int rollCd = 0;
            int[] kitUse = new int[3];

            yield return Mc56PGoBoss(5);
            Mc56PKit();
            hp = maxHp;
            int kind = BossKind44;
            int[] cnt = new int[6];
            int foreign = 0, deathStart = -1;
            int idleWhileWalk = 0;
            float hp0 = _boss != null ? _boss.maxHp : 0f;
            bool scaled = false;
            string room = _room != null ? _room.Name : "null";
            Debug.Log("[MC56] floor " + FloorIdx + " theme " + ThemeSlot53 + " bossKind " + kind + " room " + room + " bossAlive " + BossAlive + " hp " + hp0 + " screen " + Screen.width + "x" + Screen.height + " active " + MirrorCActive56());
            Mc56PSeedBag();
            float hpFloor = 0f; int side = 1;
            var trace = new System.Text.StringBuilder("ks,subSt,anim,frame,strike,bs,hp,alive,dying,flip,bx,by,hx,hy,move\n");
            var movesSeen = new HashSet<string>();
            Vector2 prevB = _boss != null ? _boss.pos : Vector2.zero;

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
                if (_boss != null && BossAlive && ks < KillFrom && _boss.hp < hpFloor) _boss.hp = hpFloor;
                if (_boss != null && BossAlive && ks >= KillFrom) Damage(_boss, _boss.maxHp * 0.075f, false, false, false);
                if (_boss != null && BossAlive && ks % 60 == 0) Mc56PSeedBag();
                Mc56PClearAdds();

                Arena2239(out var lo, out var hi);
                Vector2 bPos = (_boss != null) ? _boss.pos : (lo + hi) * 0.5f;
                if (bPos.x > hi.x - 6.0f) side = -1; else if (bPos.x < lo.x + 6.0f) side = 1;
                float dist = 5.0f;
                Vector2 anchor = bPos + new Vector2(side * dist, -1.2f + 0.7f * Mathf.Sin(phaseT * 1.1f));
                Vector2 toB = bPos - _heroPos; float dB = toB.magnitude;
                Vector2 move = anchor - _heroPos;
                if (move.magnitude < 0.35f) move = Vector2.zero;
                if (dB < 2.6f) move += (_heroPos - bPos).normalized * 1.8f + new Vector2(0f, _heroPos.y >= bPos.y ? 1.2f : -1.2f);
                if (_heroPos.x < lo.x + 1.4f) move.x += 1.2f; if (_heroPos.x > hi.x - 1.4f) move.x -= 1.2f;
                if (_heroPos.y < lo.y + 1.4f) move.y += 1.2f; if (_heroPos.y > hi.y - 1.4f) move.y -= 1.2f;
                _f10PlayMove = move.sqrMagnitude > 0.01f ? move.normalized * Mathf.Clamp01(move.magnitude) : Vector2.zero;
                atMouse986 = bPos;
                HInput.AtLmb = _boss != null && BossAlive;
                HInput.AtRmb = ks % 115 == 65;
                HInput.AtUlt = ks % 210 == 150;
                bool danger = dB < 1.9f || (_mj6St == MjStShatter && dB < 3.0f);
                HInput.AtDash = (danger || ks % 150 == 100) && rollCd <= 0; // HM-56: show the SPACE roll in the showcase
                if (HInput.AtDash) { rollCd = 42; kitUse[0]++; } else if (rollCd > 0) rollCd--;
                if (HInput.AtRmb) kitUse[1]++;
                if (HInput.AtUlt) kitUse[2]++;

                yield return wof;
                if (tex.width != Screen.width || tex.height != Screen.height) { Destroy(tex); tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false); }
                tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0, false);
                tex.Apply(false, false);
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(fdir, "f" + fIdx.ToString("00000") + ".jpg"), tex.EncodeToJPG(93));
                fIdx++;
                phaseT += 1f / 30f;

                float bMove = _boss != null ? (_boss.pos - prevB).magnitude * 30f : 0f;
                if (_boss != null) prevB = _boss.pos;
                if (!string.IsNullOrEmpty(mj6LastMove)) movesSeen.Add(mj6LastMove);

                if (_bossBody != null && _bossBody.sprite != null && _bossRoot != null && _bossRoot.gameObject.activeSelf && _bossBody.enabled)
                {
                    bool owns = MirrorCOwnsSprite56(_bossBody.sprite);
                    if (!owns) foreign++;
                    string a = mc56Anim;
                    for (int i = 0; i < 6; i++) if (Mc56PStates[i] == a) cnt[i]++;
                    if (a == "death" && deathStart < 0) deathStart = ks;
                    if (a == "walk" && bMove < 0.25f) idleWhileWalk++;
                }
                trace.Append(ks + "," + (_mj6St * 10 + _mj6Sub) + "," + mc56Anim + "," + mc56Frame + "," + (mc56StrikeFrame ? 1 : 0) + "," + _bs + "," + (_boss != null ? _boss.hp.ToString("0") : "") + "," + BossAlive + "," + (_boss != null && _boss.dying) + "," + (_bossBody != null && _bossBody.flipX) + "," + (_boss != null ? _boss.pos.x.ToString("0.0") : "") + "," + (_boss != null ? _boss.pos.y.ToString("0.0") : "") + "," + _heroPos.x.ToString("0.0") + "," + _heroPos.y.ToString("0.0") + "," + bMove.ToString("0.00") + "\n");
                if (ks == Seg - 1) System.IO.File.WriteAllText(System.IO.Path.Combine(outDir, "trace_mirror_c.csv"), trace.ToString());
            }

            sb.Append("  \"living_karma_mirror\": {\"floor\": " + FloorIdx + ", \"theme\": " + ThemeSlot53 + ", \"bossKind\": " + kind + ", \"room\": \"" + room + "\", \"hpAtSpawn\": " + hp0.ToString("0") + ", \"deathStartFrame\": " + deathStart + ", \"frames\": {");
            for (int i = 0; i < 6; i++) sb.Append((i > 0 ? ", " : "") + "\"" + Mc56PStates[i] + "\": " + cnt[i]);
            sb.Append("}, \"framesShowingNonMirrorCSprite\": " + foreign + ", \"walkFramesWhileStill\": " + idleWhileWalk + ", \"moves\": \"" + string.Join("|", movesSeen) + "\"},\n");
            HInput.AtLmb = HInput.AtRmb = HInput.AtDash = HInput.AtUlt = false;
            _f10PlayMove = Vector2.zero;

            atMouse986 = null;
            Time.captureFramerate = 0;
            Destroy(tex);
            sb.Append("  \"totalFrames\": " + fIdx + ", \"width\": " + Screen.width + ", \"height\": " + Screen.height + ", \"heroHpEnd\": " + hp.ToString("0") + ", \"dashPresses\": " + kitUse[0] + ", \"rmbPresses\": " + kitUse[1] + ", \"rPresses\": " + kitUse[2] + "\n}\n");
            System.IO.File.WriteAllText(System.IO.Path.Combine(outDir, "capture_meta.json"), sb.ToString());
            Debug.Log("[MirrorCPlaytest] Done! " + sb.ToString().Replace("\n", " "));
            Application.Quit(0);
        }
    }
}
