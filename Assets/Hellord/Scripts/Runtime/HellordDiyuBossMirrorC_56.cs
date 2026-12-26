using UnityEngine;

// HM-56: Floor 6 Mirror boss redesign. VH chose Option C, the living karma mirror (Dec 25 2026).
// Replaces the Floor 6 Mirror Judge appearance (Batch 2 Option A strips stay in DiyuBossesB2 untouched, but no longer draw for kind 6).
// 6 horizontal strips in Resources/HellordArt/DiyuBossMirrorC/boss_mirror_c_{idle_4f,walk_6f,attack_6f,cast_6f,hurt_2f,death_6f}.png
// 112x112 cells, native 1x at PPU 16, feet baseline y=110 (pivot y = 2/H), art faces forward / slightly right (flipX when facing west).
//   attack f3 claw tips (52,74) -> melee (Prism Refraction, Shattered Mirror Curtain)
//   cast f3 open fanged mouth (58,90), f3/f4 holdable -> Relay, Twin, Wall Barrage projectiles / relay start
// Skills and the faster Batch 2 skill timings are unchanged. Draws last in AnimateBoss (after Batch 2).
namespace Hellord
{
    public partial class HellordGame
    {
        public const bool MirrorCOn56 = true;
        const string MirrorCDir56 = "HellordArt/DiyuBossMirrorC/";
        static readonly string[] MirrorCSuffix56 = { "idle_4f", "walk_6f", "attack_6f", "cast_6f", "hurt_2f", "death_6f" };
        static readonly int[] MirrorCCount56 = { 4, 6, 6, 6, 2, 6 };
        static Sprite[][] _mc56;

        static Sprite[][] MirrorCLoad56()
        {
            if (_mc56 != null) return _mc56;
            var s = new Sprite[6][];
            for (int i = 0; i < 6; i++)
            {
                string path = MirrorCDir56 + "boss_mirror_c_" + MirrorCSuffix56[i];
                var tex = Resources.Load<Texture2D>(path);
                int n = MirrorCCount56[i];
                if (tex == null || tex.height < 8 || tex.width < n * 8) { Debug.LogWarning("[MirrorC56] missing/short strip " + path); return null; }
                tex.filterMode = FilterMode.Point; tex.wrapMode = TextureWrapMode.Clamp;
                int fw = tex.width / n, h = tex.height;
                var piv = new Vector2(0.5f, 2f / h);
                s[i] = new Sprite[n];
                for (int f = 0; f < n; f++)
                {
                    s[i][f] = Sprite.Create(tex, new Rect(f * fw, 0, fw, h), piv, HArt.PPU, 0, SpriteMeshType.FullRect);
                    s[i][f].name = "boss_mirror_c_" + MirrorCSuffix56[i] + "_" + f;
                }
            }
            _mc56 = s;
            return _mc56;
        }

        /// <summary>True when the Floor 6 boss draws the living karma mirror strips.</summary>
        bool MirrorCActive56() => MirrorCOn56 && _bossBody != null && BossKind44 == 6 && MirrorCLoad56() != null;

        float _mc56Clock, _mc56HurtT, _mc56HurtCd, _mc56DeathT, _mc56HpLast = -1f, _mc56CatT;
        int _mc56PrevKind = -1, _mc56Cat = -1;
        bool _mc56Dead, _mc56Moving;
        Vector2 _mc56PrevPos;

        /// <summary>Telemetry for the playtest driver.</summary>
        public string mc56Anim = "none";
        public int mc56Frame = -1;
        public bool mc56StrikeFrame;

        static Sprite Mc56Pick(Sprite[] fr, int f) => fr == null || fr.Length == 0 ? null : fr[Mathf.Clamp(f, 0, fr.Length - 1)];

        /// <summary>Called at the end of AnimateBoss: overrides the Floor 6 body sprite with the living karma mirror strips.</summary>
        void AnimateMirrorC56(float dt, bool faceWest)
        {
            if (!MirrorCOn56 || _bossBody == null || _boss == null) return;
            if (BossKind44 != 6) return;
            var S = MirrorCLoad56();
            if (S == null) return;

            if (_mc56PrevKind != 6)
            {
                _mc56PrevKind = 6; _mc56Clock = 0f; _mc56HpLast = -1f;
                _mc56PrevPos = _boss.pos; _mc56Dead = false; _mc56DeathT = 0f;
                _mc56HurtT = 0f; _mc56HurtCd = 0f; _mc56Cat = -1; _mc56CatT = 0f;
            }
            _mc56Clock += dt;

            _bossBody.transform.localScale = Vector3.one;
            _bossBody.transform.localPosition = Vector3.zero;
            _bossBody.transform.localRotation = Quaternion.identity;

            bool dead = _boss.dying || !BossAlive || _anim == "death";
            Sprite sp = null; int f = 0;
            mc56StrikeFrame = false;

            if (dead)
            {
                if (!_mc56Dead) { _mc56Dead = true; _mc56DeathT = 0f; } else _mc56DeathT += dt;
                f = Mathf.Min(5, Mathf.FloorToInt(_mc56DeathT * 7f));
                sp = Mc56Pick(S[5], f); mc56Anim = "death";
            }
            else
            {
                _mc56Dead = false; _mc56DeathT = 0f;

                float moved = (_boss.pos - _mc56PrevPos).magnitude;
                _mc56PrevPos = _boss.pos;
                if (dt > 0f) _mc56Moving = moved / dt > 0.25f;

                if (_mc56HpLast >= 0f && _boss.hp < _mc56HpLast - 0.01f && _mc56HurtCd <= 0f) { _mc56HurtT = 0.18f; _mc56HurtCd = 0.75f; }
                if (_mc56HurtCd > 0f) _mc56HurtCd -= dt;
                _mc56HpLast = _boss.hp;
                if (_mc56HurtT > 0f) _mc56HurtT -= dt;

                bool melee = _mj6St == MjStPrism || _mj6St == MjStShatter;
                bool cast = _mj6St == MjStRelay || _mj6St == MjStTwin || _mj6St == MjStWall;
                bool intro = _bossIntroT > 0f && !melee && !cast;

                int cat = melee ? 2 : (cast || intro) ? 3 : (_mc56HurtT > 0f) ? 4 : _mc56Moving ? 1 : 0;
                if (cat != _mc56Cat) { _mc56Cat = cat; _mc56CatT = 0f; } else _mc56CatT += dt;

                const int strike = 3; // claw-tip strike frame

                if (melee)
                {
                    // Wind up 0..2, claw strike f3, follow-through 4..5, then hold f5 until the skill ends
                    f = _mc56CatT < 0.30f ? Mathf.Min(2, Mathf.FloorToInt(_mc56CatT / 0.10f))
                        : _mc56CatT < 0.42f ? strike
                        : _mc56CatT < 0.54f ? 4 : 5;
                    mc56StrikeFrame = f == strike;
                    sp = Mc56Pick(S[2], f); mc56Anim = "attack";
                }
                else if (cast)
                {
                    // Open the fanged mouth through frames 0..3, hold f3/f4 (mouth open) for the whole cast skill,
                    // mouth closes only when the skill ends (state back to cool). f5 is the closing frame.
                    if (_mc56CatT < 0.30f) f = Mathf.Min(3, Mathf.FloorToInt(_mc56CatT / 0.10f));
                    else f = 3 + (Mathf.FloorToInt((_mc56CatT - 0.30f) * 4f) & 1);
                    sp = Mc56Pick(S[3], f); mc56Anim = "cast";
                }
                else if (intro)
                {
                    f = Mathf.FloorToInt(_mc56Clock * 7f) % 6;
                    sp = Mc56Pick(S[3], f); mc56Anim = "cast";
                }
                else if (_mc56HurtT > 0f)
                {
                    f = _mc56HurtT > 0.09f ? 0 : 1;
                    sp = Mc56Pick(S[4], f); mc56Anim = "hurt";
                }
                else if (_mc56Moving)
                {
                    f = Mathf.FloorToInt(_mc56Clock * 9f) % 6;
                    sp = Mc56Pick(S[1], f); mc56Anim = "walk";
                }
                else
                {
                    f = Mathf.FloorToInt(_mc56Clock * 5.5f) % 4;
                    sp = Mc56Pick(S[0], f); mc56Anim = "idle";
                }
            }

            if (sp != null) _bossBody.sprite = sp;
            mc56Frame = f;
            if (!dead) _bossBody.flipX = (_mj6St != MjStCool) ? _mj6LockFaceWest : faceWest;
        }

        /// <summary>True when sprite belongs to the living karma mirror strip set.</summary>
        bool MirrorCOwnsSprite56(Sprite sp)
        {
            if (sp == null || BossKind44 != 6) return false;
            var S = MirrorCLoad56();
            if (S == null) return false;
            for (int i = 0; i < 6; i++) for (int j = 0; j < S[i].Length; j++) if (S[i][j] == sp) return true;
            return false;
        }

        // ---------------- Exact sprite-pixel release points ----------------
        static Vector2 Mc56Px(float px, float pyTop, float w, float h) => new Vector2((px - w * 0.5f) / HArt.PPU, (h - pyTop - 2f) / HArt.PPU);
        Vector2 MirrorCMirror56(Vector2 off) { if (_bossBody != null && _bossBody.flipX) off.x = -off.x; return _boss.pos + off; }

        /// <summary>Cast f3/f4 open fanged mouth, (58, 90) of 112x112. bulletLift compensates the +0.6 u bullet render lift.</summary>
        Vector2 MirrorCMouth56(bool bulletLift)
            => MirrorCMirror56(Mc56Px(58f, bulletLift ? 90f + 9.6f : 90f, 112f, 112f));

        /// <summary>HM-58: open fanged mouth for any living karma mirror instance (e.g. Mirrored Twin clones).</summary>
        static Vector2 MirrorCMouthAt56(Vector2 pos, bool flipX, bool bulletLift)
        {
            Vector2 off = Mc56Px(58f, bulletLift ? 90f + 9.6f : 90f, 112f, 112f);
            if (flipX) off.x = -off.x;
            return pos + off;
        }

        /// <summary>Attack f3 claw tips, (52, 74) of 112x112.</summary>
        Vector2 MirrorCClaw56()
            => MirrorCMirror56(Mc56Px(52f, 74f, 112f, 112f));

        /// <summary>Mirrored Twin clones: ghostly copies of the living karma mirror (idle strip) instead of the old judge clone art.</summary>
        Sprite[] MirrorCCloneFrames56()
        {
            if (!MirrorCOn56) return null;
            var S = MirrorCLoad56();
            return S != null ? S[0] : null;
        }
    }
}
