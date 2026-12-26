using System.Collections.Generic;
using UnityEngine;

// HM-55: Boss Batch 3 (Floors 8-9) Chinese Diyu + Berserk gore PixelLab boss animations (approved by VH Dec 24 2026).
// 6 horizontal strips per boss in Resources/HellordArt/DiyuBossesB3/<prefix>_{idle_4f,walk_6f,attack_6f,cast_6f,hurt_2f,death_6f}.png
// 112x112 cells, native 1x at PPU 16, feet baseline y=110 (pivot y = 2/H), art faces right (flipX when facing west).
//   Floor 8 White Impermanence (kind 8): boss_bai_*   attack f4 chain tip (101,68); cast f3/f4 open mouth (84,48)/(85,48)
//   Floor 9 Judge Cui (kind 9):         boss_cui_*   attack f3 brush tip (89,68); cast f3/f4 raised open book (86,48)
// Old 64 px boss strips remain untouched in Resources; this override draws last in AnimateBoss.
// Floor 6 Mirror Judge is not touched here.
namespace Hellord
{
    public partial class HellordGame
    {
        public const bool DiyuBossB3On55 = true;
        const string DiyuBossB3Dir55 = "HellordArt/DiyuBossesB3/";
        static readonly string[] DiyuBossB3Suffix55 = { "idle_4f", "walk_6f", "attack_6f", "cast_6f", "hurt_2f", "death_6f" };
        static readonly int[] DiyuBossB3Count55 = { 4, 6, 6, 6, 2, 6 };
        static readonly Dictionary<string, Sprite[][]> _db3Sets55 = new Dictionary<string, Sprite[][]>();

        static string DiyuBossB3Prefix55(int kind)
        {
            switch (kind)
            {
                case 8: return "boss_bai";
                case 9: return "boss_cui";
                default: return null;
            }
        }

        static Sprite[][] DiyuBossB3Load55(int kind)
        {
            string pre = DiyuBossB3Prefix55(kind);
            if (string.IsNullOrEmpty(pre)) return null;
            if (_db3Sets55.TryGetValue(pre, out var set)) return set;
            set = null;
            var s = new Sprite[6][];
            bool ok = true;
            for (int i = 0; i < 6 && ok; i++)
            {
                string path = DiyuBossB3Dir55 + pre + "_" + DiyuBossB3Suffix55[i];
                var tex = Resources.Load<Texture2D>(path);
                int n = DiyuBossB3Count55[i];
                if (tex == null || tex.height < 8 || tex.width < n * 8) { ok = false; Debug.LogWarning("[DiyuBossB3] missing/short strip " + path); break; }
                tex.filterMode = FilterMode.Point; tex.wrapMode = TextureWrapMode.Clamp;
                int fw = tex.width / n, h = tex.height;
                var piv = new Vector2(0.5f, 2f / h); // feet row H-2 from top = 2 px above bottom edge
                s[i] = new Sprite[n];
                for (int f = 0; f < n; f++)
                {
                    s[i][f] = Sprite.Create(tex, new Rect(f * fw, 0, fw, h), piv, HArt.PPU, 0, SpriteMeshType.FullRect);
                    s[i][f].name = pre + "_" + DiyuBossB3Suffix55[i] + "_" + f;
                }
            }
            if (ok) set = s;
            _db3Sets55[pre] = set;
            return set;
        }

        /// <summary>True when the current boss draws the new Diyu Boss Batch 3 strips.</summary>
        bool DiyuBossB3Active55() => DiyuBossB3On55 && _bossBody != null && DiyuBossB3Prefix55(BossKind44) != null && DiyuBossB3Load55(BossKind44) != null;

        // animation state
        float _db3Clock55, _db3HurtT55, _db3HurtCd55, _db3DeathT55, _db3HpLast55 = -1f, _db3CatT55;
        int _db3PrevKind55 = -1, _db3Cat55 = -1, _db3PrevSub55 = -1;
        bool _db3Dead55, _db3Moving55;
        Vector2 _db3PrevPos55;

        /// <summary>Telemetry for the playtest driver.</summary>
        public string db3Anim55 = "none";
        public int db3Frame55 = -1;
        /// <summary>Set when the shown attack frame is a strike frame (Bai f4 chain tip / Cui f3 brush tip).</summary>
        public bool db3StrikeFrame55;

        static Sprite Db3Pick55(Sprite[] fr, int f) => fr == null || fr.Length == 0 ? null : fr[Mathf.Clamp(f, 0, fr.Length - 1)];

        /// <summary>Called at the end of AnimateBoss: overrides the body sprite with Diyu Boss Batch 3 strips.</summary>
        void AnimateDiyuBossB3_55(float dt, bool faceWest)
        {
            if (!DiyuBossB3On55 || _bossBody == null || _boss == null) return;
            int kind = BossKind44;
            if (DiyuBossB3Prefix55(kind) == null) return;
            var S = DiyuBossB3Load55(kind);
            if (S == null) return;

            if (kind != _db3PrevKind55)
            {
                _db3PrevKind55 = kind; _db3Clock55 = 0f; _db3HpLast55 = -1f;
                _db3PrevPos55 = _boss.pos; _db3Dead55 = false; _db3DeathT55 = 0f;
                _db3HurtT55 = 0f; _db3HurtCd55 = 0f; _db3Cat55 = -1; _db3CatT55 = 0f; _db3PrevSub55 = -1;
            }
            _db3Clock55 += dt;

            // Native 1x, upright, ground pivot at _boss.pos (clears the old 64 px sheets' -1.5375 localPosition offset)
            _bossBody.transform.localScale = Vector3.one;
            _bossBody.transform.localPosition = Vector3.zero;
            _bossBody.transform.localRotation = Quaternion.identity;

            bool dead = _boss.dying || !BossAlive || _anim == "death";
            Sprite sp = null; int f = 0;
            db3StrikeFrame55 = false;

            if (dead)
            {
                if (!_db3Dead55) { _db3Dead55 = true; _db3DeathT55 = 0f; } else _db3DeathT55 += dt;
                f = Mathf.Min(5, Mathf.FloorToInt(_db3DeathT55 * 7f));
                sp = Db3Pick55(S[5], f); db3Anim55 = "death";
            }
            else
            {
                _db3Dead55 = false; _db3DeathT55 = 0f;

                float moved = (_boss.pos - _db3PrevPos55).magnitude;
                _db3PrevPos55 = _boss.pos;
                if (dt > 0f) _db3Moving55 = moved / dt > 0.25f;

                if (_db3HpLast55 >= 0f && _boss.hp < _db3HpLast55 - 0.01f && _db3HurtCd55 <= 0f) { _db3HurtT55 = 0.18f; _db3HurtCd55 = 0.75f; }
                if (_db3HurtCd55 > 0f) _db3HurtCd55 -= dt;
                _db3HpLast55 = _boss.hp;
                if (_db3HurtT55 > 0f) _db3HurtT55 -= dt;

                bool melee = false, cast = false, windup = false, holdCast = false;
                int subKey = 0;
                float tell = 0.55f;

                if (kind == 8) // Floor 8 White Impermanence
                {
                    if (_wi8St == WiStWhip)
                    {
                        if (_wi8Sub >= 1) { melee = true; windup = _wi8Sub == 1; tell = 0.55f; }
                        // _wi8Sub == 0 is the close-in approach: walk only while actually moving, idle when standing
                    }
                    else if (_wi8St == WiStCyclone || _wi8St == WiStSpirals)
                    {
                        cast = true;
                        // mouth stays open for the whole cast skill (wind-up, tell, waves) and closes when the skill ends (back to cool)
                        holdCast = true;
                    }
                    subKey = _wi8St * 10 + _wi8Sub;
                }
                else // Floor 9 Judge Cui
                {
                    if (_jc9St == JcStBrush)
                    {
                        if (_jc9Sub >= 1) { melee = true; windup = _jc9Sub == 1 || _jc9Sub == 3; tell = _jc9Sub == 3 ? 0.36f : 0.55f; }
                    }
                    else if (_jc9St == JcStSeals || _jc9St == JcStTalisman || _jc9St == JcStRibbon) // HM-59
                    {
                        cast = true;
                        holdCast = true; // raised open book held for the whole cast skill
                    }
                    subKey = _jc9St * 10 + _jc9Sub;
                }

                int cat = melee ? (windup ? 2 : 5) : cast ? 3 : (_db3HurtT55 > 0f) ? 4 : _db3Moving55 ? 1 : 0;
                if (cat != _db3Cat55 || (melee && subKey != _db3PrevSub55))
                {
                    _db3Cat55 = cat; _db3CatT55 = 0f;
                }
                else _db3CatT55 += dt;
                _db3PrevSub55 = subKey;

                int strike = kind == 8 ? 4 : 3; // Bai chain-tip peak f4, Cui brush-tip strike f3

                if (melee && windup)
                {
                    // Wind-up through frames 0..2 across the telegraph, strike frame lands on the hit
                    float u = Mathf.Clamp01(_db3CatT55 / Mathf.Max(0.1f, tell));
                    f = Mathf.Min(strike - 1, Mathf.FloorToInt(u * strike));
                    sp = Db3Pick55(S[2], f); db3Anim55 = "attack";
                }
                else if (melee)
                {
                    // Strike frame held briefly, then follow-through / recovery
                    f = _db3CatT55 < 0.10f ? strike : _db3CatT55 < 0.22f ? strike + 1 : 5;
                    db3StrikeFrame55 = f == strike;
                    sp = Db3Pick55(S[2], f); db3Anim55 = "attack";
                }
                else if (cast)
                {
                    // Open up through frames 0..3, then hold f3/f4 (open mouth / raised book) until the skill stops; f5 is the closing frame
                    if (holdCast)
                    {
                        if (_db3CatT55 < 0.30f) f = Mathf.Min(3, Mathf.FloorToInt(_db3CatT55 / 0.10f));
                        else f = 3 + (Mathf.FloorToInt((_db3CatT55 - 0.30f) * 4f) & 1); // gentle f3<->f4 breathing, never closing
                    }
                    else f = Mathf.Min(5, Mathf.FloorToInt(_db3CatT55 * 8f));
                    sp = Db3Pick55(S[3], f); db3Anim55 = "cast";
                }
                else if (_db3HurtT55 > 0f)
                {
                    f = _db3HurtT55 > 0.09f ? 0 : 1;
                    sp = Db3Pick55(S[4], f); db3Anim55 = "hurt";
                }
                else if (_db3Moving55)
                {
                    f = Mathf.FloorToInt(_db3Clock55 * 9f) % 6;
                    sp = Db3Pick55(S[1], f); db3Anim55 = "walk";
                }
                else
                {
                    f = Mathf.FloorToInt(_db3Clock55 * 5.5f) % 4;
                    sp = Db3Pick55(S[0], f); db3Anim55 = "idle";
                }
            }

            if (sp != null) _bossBody.sprite = sp;
            db3Frame55 = f;
            if (!dead)
            {
                if (kind == 8 && ((_wi8St == WiStWhip && _wi8Sub >= 1) || _wi8St == WiStCyclone || _wi8St == WiStSpirals))
                    faceWest = _wi8LockFaceWest;
                else if (kind == 9 && ((_jc9St == JcStBrush && _jc9Sub >= 1) || _jc9St == JcStSeals || _jc9St == JcStTalisman || _jc9St == JcStRibbon)) // HM-59
                    faceWest = _jc9LockFaceWest;
                _bossBody.flipX = faceWest; // art faces right -> flipX when facing west
            }
        }

        /// <summary>True when sprite belongs to the current Diyu Boss Batch 3 strip set.</summary>
        bool DiyuBossB3OwnsSprite55(Sprite sp)
        {
            if (sp == null) return false;
            var S = DiyuBossB3Load55(BossKind44);
            if (S == null) return false;
            for (int i = 0; i < 6; i++) for (int j = 0; j < S[i].Length; j++) if (S[i][j] == sp) return true;
            return false;
        }

        // ---------------- Exact sprite-pixel release points ----------------
        // Same formula as Batch 1/2: cell pixel (px from left, pyTop from top) -> world offset from ground pivot (w*0.5, h-2).
        static Vector2 Db3Px55(float px, float pyTop, float w, float h) => new Vector2((px - w * 0.5f) / HArt.PPU, (h - pyTop - 2f) / HArt.PPU);
        Vector2 DiyuBossB3Mirror55(Vector2 off) { if (_bossBody != null && _bossBody.flipX) off.x = -off.x; return _boss.pos + off; }

        /// <summary>White Impermanence cast f3/f4 open mouth, (84.5, 48) of 112x112. bulletLift compensates the +0.6 u Fire49 bullet render lift.</summary>
        Vector2 DiyuBossB3BaiMouth55(bool bulletLift)
            => DiyuBossB3Mirror55(Db3Px55(84.5f, bulletLift ? 48f + 9.6f : 48f, 112f, 112f));

        /// <summary>White Impermanence attack f4 chain-whip tip, (101, 68) of 112x112.</summary>
        Vector2 DiyuBossB3BaiChainTip55()
            => DiyuBossB3Mirror55(Db3Px55(101f, 68f, 112f, 112f));

        /// <summary>Judge Cui cast f3/f4 raised open book, (86, 48) of 112x112.</summary>
        Vector2 DiyuBossB3CuiBook55(bool bulletLift)
            => DiyuBossB3Mirror55(Db3Px55(86f, bulletLift ? 48f + 9.6f : 48f, 112f, 112f));

        /// <summary>Judge Cui attack f3/f4 vermilion brush tip, (89, 63) of 112x112.</summary>
        Vector2 DiyuBossB3CuiBrushTip55()
            => DiyuBossB3Mirror55(Db3Px55(89f, 63f, 112f, 112f)); // HM-58: exact brush tip
    }
}
