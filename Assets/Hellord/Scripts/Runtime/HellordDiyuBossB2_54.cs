using System.Collections.Generic;
using UnityEngine;

// HM-54: Boss Batch 2 (Floors 5-7) Chinese Diyu + Berserk gore PixelLab boss animations.
// 6 horizontal strips per part in Resources/HellordArt/DiyuBossesB2/<prefix>_{idle_4f,walk_6f,attack_6f,cast_6f,hurt_2f,death_6f}.png
// Native 1x at PPU 16, ground pivot at the feet row (max_y = H-2 -> pivot y = 2/H).
//   Floor 5 Blood-Pool Centipede (kind 5, faces E): head 112x96 + 5x seg 80x80 + tail 88x80
//   Floor 6 Karma Mirror Judge Option A (kind 6, faces SE/right): 112x112 (back mirror, upright brush, open book)
//   Floor 7 Oil-Cauldron Yaksha (kind 7, faces SE/right): 112x112 (iron ladle, no baked fire)
// Old boss sheets remain untouched in Resources; this override draws last in AnimateBoss.
namespace Hellord
{
    public partial class HellordGame
    {
        public const bool DiyuBossB2On54 = true;
        const string DiyuBossB2Dir54 = "HellordArt/DiyuBossesB2/";
        static readonly string[] DiyuBossB2Suffix54 = { "idle_4f", "walk_6f", "attack_6f", "cast_6f", "hurt_2f", "death_6f" };
        static readonly int[] DiyuBossB2Count54 = { 4, 6, 6, 6, 2, 6 };
        static readonly Dictionary<string, Sprite[][]> _db2Sets54 = new Dictionary<string, Sprite[][]>();

        static string DiyuBossB2Prefix54(int kind)
        {
            switch (kind)
            {
                case 5: return "boss_centipede_head";
                case 6: return "boss_mirror_judge";
                case 7: return "boss_yaksha";
                default: return null;
            }
        }

        static Sprite[][] DiyuBossB2LoadByPrefix54(string pre)
        {
            if (string.IsNullOrEmpty(pre)) return null;
            if (_db2Sets54.TryGetValue(pre, out var set)) return set;
            set = null;
            var s = new Sprite[6][];
            bool ok = true;
            for (int i = 0; i < 6 && ok; i++)
            {
                string path = DiyuBossB2Dir54 + pre + "_" + DiyuBossB2Suffix54[i];
                var tex = Resources.Load<Texture2D>(path);
                int n = DiyuBossB2Count54[i];
                if (tex == null || tex.height < 8 || tex.width < n * 8) { ok = false; Debug.LogWarning("[DiyuBossB2] missing/short strip " + path); break; }
                tex.filterMode = FilterMode.Point; tex.wrapMode = TextureWrapMode.Clamp;
                int fw = tex.width / n, h = tex.height;
                var piv = new Vector2(0.5f, 2f / h); // feet row H-2 from top = 2 px above bottom edge
                s[i] = new Sprite[n];
                for (int f = 0; f < n; f++)
                {
                    s[i][f] = Sprite.Create(tex, new Rect(f * fw, 0, fw, h), piv, HArt.PPU, 0, SpriteMeshType.FullRect);
                    s[i][f].name = pre + "_" + DiyuBossB2Suffix54[i] + "_" + f;
                }
            }
            if (ok) set = s;
            _db2Sets54[pre] = set;
            return set;
        }

        static Sprite[][] DiyuBossB2Load54(int kind) => DiyuBossB2LoadByPrefix54(DiyuBossB2Prefix54(kind));

        /// <summary>True when the current boss draws the new Diyu Boss Batch 2 strips.</summary>
        bool DiyuBossB2Active54() => DiyuBossB2On54 && _bossBody != null && DiyuBossB2Prefix54(BossKind44) != null && DiyuBossB2Load54(BossKind44) != null;

        /// <summary>Cumulative trail distance behind the Centipede head pivot for segment i (0..4 body, 5 tail).
        /// Derived from approved 357x100 assembly (head->seg0 56 px, seg->seg 40 px, seg4->tail 40 px), tightened ~3-4 px so curves stay seamless.</summary>
        static float Db2CentipedeDist54(int i)
        {
            if (i <= 0) return 3.25f;
            if (i < 5) return 3.25f + i * 2.30f;
            return 3.25f + 4 * 2.30f + 2.40f; // tail (i == 5)
        }

        // animation state
        float _db2HurtCd54, _db2Clock54, _db2HurtT54, _db2DeathT54, _db2HpLast54 = -1f;
        int _db2PrevKind54 = -1, _db2Cat54 = -1, _db2PrevSub54 = -1;
        float _db2CatT54;
        Vector2 _db2PrevPos54;
        bool _db2Moving54, _db2Dead54, _db2CentWest54;
        readonly bool[] _db2SegWest54 = new bool[6];
        int _db2CentStripIdx54, _db2CentFrame54;

        /// <summary>Telemetry for the playtest driver.</summary>
        public string db2Anim54 = "none";
        public int db2Frame54 = -1;

        static Sprite Db2Pick54(Sprite[] fr, int f) => fr == null || fr.Length == 0 ? null : fr[Mathf.Clamp(f, 0, fr.Length - 1)];

        /// <summary>Called at the end of AnimateBoss: overrides the body sprite with Diyu Boss Batch 2 strips.</summary>
        void AnimateDiyuBossB2_54(float dt, bool faceWest)
        {
            if (!DiyuBossB2On54 || _bossBody == null || _boss == null) return;
            int kind = BossKind44;
            if (DiyuBossB2Prefix54(kind) == null) return;
            var S = DiyuBossB2Load54(kind);
            if (S == null) return;

            if (kind != _db2PrevKind54)
            {
                _db2PrevKind54 = kind; _db2Clock54 = 0f; _db2HpLast54 = -1f;
                _db2PrevPos54 = _boss.pos; _db2Dead54 = false; _db2DeathT54 = 0f;
                _db2HurtT54 = 0f; _db2Cat54 = -1; _db2CatT54 = 0f; _db2PrevSub54 = -1;
                _db2CentWest54 = false;
                for (int i = 0; i < 6; i++) _db2SegWest54[i] = false;
            }
            _db2Clock54 += dt;

            // Native 1x scale, upright 3/4 view, ground pivot at _boss.pos (clears Yaksha's old -1.5375f localPosition offset & Centipede's old Z rotation)
            _bossBody.transform.localScale = Vector3.one;
            _bossBody.transform.localPosition = Vector3.zero;
            _bossBody.transform.localRotation = Quaternion.identity;

            // Centipede submerged: keep the blood-pool ripple sprite during underwater reposition
            if (kind == 5 && _cp5Submerged && !_boss.dying && BossAlive)
            {
                db2Anim54 = "walk"; db2Frame54 = 0;
                return;
            }

            bool dead = _boss.dying || !BossAlive || _anim == "death";
            Sprite sp = null; int stripIdx = 0; int f = 0;

            if (dead)
            {
                if (!_db2Dead54) { _db2Dead54 = true; _db2DeathT54 = 0f; } else _db2DeathT54 += dt;
                stripIdx = 5;
                f = Mathf.Min(5, Mathf.FloorToInt(_db2DeathT54 * 7f));
                sp = Db2Pick54(S[5], f); db2Anim54 = "death";
            }
            else
            {
                _db2Dead54 = false; _db2DeathT54 = 0f;

                float moved = (_boss.pos - _db2PrevPos54).magnitude;
                _db2PrevPos54 = _boss.pos;
                if (dt > 0f) _db2Moving54 = moved / dt > 0.25f;

                // hit recoil
                if (_db2HpLast54 >= 0f && _boss.hp < _db2HpLast54 - 0.01f && _db2HurtCd54 <= 0f) { _db2HurtT54 = 0.18f; _db2HurtCd54 = 0.75f; }
                if (_db2HurtCd54 > 0f) _db2HurtCd54 -= dt;
                _db2HpLast54 = _boss.hp;
                if (_db2HurtT54 > 0f) _db2HurtT54 -= dt;

                bool melee = false, cast = false;
                bool holdCast4 = false;
                int subKey = 0;

                if (kind == 5) // Floor 5 Blood-Pool Centipede
                {
                    if (_cp5St == CpStClots || _cp5St == CpStWall)
                    {
                        cast = true;
                        holdCast4 = (_cp5St == CpStClots && _cp5SubLeft > 0);
                    }
                    else if (_cp5St == CpStSurgeRun || _cp5St == CpStZipper || _cp5St == CpStSacs)
                    {
                        melee = true;
                    }
                    subKey = _cp5St;
                }
                else if (kind == 6) // Floor 6 Karma Mirror Judge Option A
                {
                    if (_mj6St == MjStRelay || _mj6St == MjStTwin || _mj6St == MjStWall)
                    {
                        cast = true;
                        holdCast4 = (_mj6St == MjStRelay && _mj6Sub == 1 && _mj6ShotsLeft > 0)
                                    || (_mj6St == MjStTwin && _mj6ShotsLeft > 0);
                    }
                    else if (_mj6St == MjStPrism || _mj6St == MjStShatter)
                    {
                        melee = true;
                    }
                    subKey = _mj6St * 10 + _mj6Sub;
                }
                else if (kind == 7) // Floor 7 Oil-Cauldron Yaksha
                {
                    if (_cw7St == CwStCleave)
                    {
                        if (_cw7Sub >= 1) melee = true; // _cw7Sub == 0 is closing-in walk
                    }
                    else if (_cw7St == CwStGeyser || _cw7St == CwStRings)
                    {
                        cast = true;
                        holdCast4 = (_cw7St == CwStRings && _cw7WavesLeft > 0)
                                    || (_cw7St == CwStGeyser && _cw7Sub == 0);
                    }
                    subKey = _cw7St * 10 + _cw7Sub;
                }

                if (_bossIntroT > 0f && !melee) { cast = true; holdCast4 = false; }

                int cat = melee ? 2 : cast ? 3 : (_db2HurtT54 > 0f) ? 4 : _db2Moving54 ? 1 : 0;
                if (cat != _db2Cat54 || (cat >= 2 && subKey != _db2PrevSub54 && kind == 7 && _cw7St == CwStCleave))
                {
                    _db2Cat54 = cat; _db2CatT54 = 0f; _db2PrevSub54 = subKey;
                }
                else
                {
                    _db2CatT54 += dt;
                    _db2PrevSub54 = subKey;
                }

                if (melee)
                {
                    stripIdx = 2;
                    if (kind == 7 && _cw7St == CwStCleave)
                    {
                        if (_cw7Sub == 1)
                        {
                            // Overhead ladle wind-up during cone telegraph: frames 0 -> 1 -> 2 -> 3
                            float tell = _phase2 ? 0.56f : 0.66f;
                            float u = Mathf.Clamp01(_db2CatT54 / Mathf.Max(0.1f, tell));
                            f = Mathf.Min(3, Mathf.FloorToInt(u * 4f));
                        }
                        else
                        {
                            // Impact frame 4 (ladle slammed low) held briefly, then recovery frame 5
                            f = _db2CatT54 < 0.28f ? 4 : 5;
                        }
                    }
                    else if (kind == 5)
                    {
                        // Looping mandible bite during surge / zipper / sacs
                        f = Mathf.FloorToInt(_db2CatT54 * 9f) % 6;
                    }
                    else
                    {
                        // Judge attack: wind up to brush strike frame 3, finish through frame 5
                        f = Mathf.Min(5, Mathf.FloorToInt(_db2CatT54 * 9f));
                    }
                    sp = Db2Pick54(S[2], f); db2Anim54 = "attack";
                }
                else if (cast)
                {
                    stripIdx = 3;
                    if (_bossIntroT > 0f)
                    {
                        f = Mathf.FloorToInt(_db2Clock54 * 7f) % 6;
                    }
                    else if (holdCast4)
                    {
                        // Open up through frames 0..3 and hold frame 4 (open mouth / brush on book / forward ladle) while firing
                        f = Mathf.Min(4, Mathf.FloorToInt(_db2CatT54 * 10f));
                    }
                    else
                    {
                        f = Mathf.Min(5, Mathf.FloorToInt(_db2CatT54 * 8f));
                    }
                    sp = Db2Pick54(S[3], f); db2Anim54 = "cast";
                }
                else if (_db2HurtT54 > 0f)
                {
                    stripIdx = 4;
                    f = _db2HurtT54 > 0.09f ? 0 : 1;
                    sp = Db2Pick54(S[4], f); db2Anim54 = "hurt";
                }
                else if (_db2Moving54)
                {
                    stripIdx = 1;
                    f = Mathf.FloorToInt(_db2Clock54 * 9f) % 6;
                    sp = Db2Pick54(S[1], f); db2Anim54 = "walk";
                }
                else
                {
                    stripIdx = 0;
                    f = Mathf.FloorToInt(_db2Clock54 * 5.5f) % 4;
                    sp = Db2Pick54(S[0], f); db2Anim54 = "idle";
                }
            }

            if (sp != null) _bossBody.sprite = sp;
            db2Frame54 = f;

            if (kind == 5)
            {
                // Centipede head faces east in art; flipX when moving west (never rotate upside-down)
                if (!dead)
                {
                    float hx = Mathf.Cos(_cp5HeadAngle * Mathf.Deg2Rad);
                    if (hx < -0.10f) _db2CentWest54 = true;
                    else if (hx > 0.10f) _db2CentWest54 = false;
                }
                _bossBody.flipX = _db2CentWest54;
                _bossBody.sortingOrder = YSort(_boss.pos.y) + 8;
                _db2CentStripIdx54 = stripIdx;
                _db2CentFrame54 = f;
                SyncDiyuCentipedeSegs54(dead);
            }
            else if (!dead)
            {
                // Mirror Judge and Yaksha face SE/right in art -> flipX when facing west
                if (kind == 7 && ((_cw7St == CwStCleave && _cw7Sub >= 1) || _cw7St == CwStGeyser || _cw7St == CwStRings))
                    faceWest = _cw7LockFaceWest; // HM-58 v6: stay facing locked direction through windup & execution of all Yaksha skills
                _bossBody.flipX = faceWest;
            }
        }

        /// <summary>Updates Centipede trailing segments and tail with the new Batch 2 strips, upright 3/4 facing, and back-to-front draw order.</summary>
        void SyncDiyuCentipedeSegs54(bool dead)
        {
            var segSet = DiyuBossB2LoadByPrefix54("boss_centipede_seg");
            var tailSet = DiyuBossB2LoadByPrefix54("boss_centipede_tail");
            if (segSet == null || tailSet == null) return;
            for (int i = 0; i < CpSegCount; i++)
            {
                var s = _cp5Segs[i];
                if (s == null || (!s.alive && !dead) || s.sr == null) continue;
                bool isTail = i == CpSegCount - 1;
                Vector2 pos = SampleCentipedeTrail5(Db2CentipedeDist54(i), out var tan);
                s.pos = pos;
                s.tr.position = new Vector3(Snap(pos.x), Snap(pos.y), 0f);
                s.tr.rotation = Quaternion.identity;
                s.tr.localScale = Vector3.one;

                if (!dead)
                {
                    if (tan.x < -0.12f) _db2SegWest54[i] = true;
                    else if (tan.x > 0.12f) _db2SegWest54[i] = false;
                    else _db2SegWest54[i] = (i == 0 ? _db2CentWest54 : _db2SegWest54[i - 1]);
                }
                s.sr.flipX = _db2SegWest54[i];

                var set = isTail ? tailSet : segSet;
                int si = Mathf.Clamp(_db2CentStripIdx54, 0, 5);
                // Slight wave phase on walk/idle only; attack/cast/hurt/death stay locked in sync with head
                int fr = _db2CentFrame54;
                if (si == 0 || si == 1) fr = (_db2CentFrame54 + i) % set[si].Length;
                s.sr.sprite = Db2Pick54(set[si], fr);
                // Draw order back to front: tail (+1), seg 4 (+2) .. seg 0 (+6), head (+8)
                s.sr.sortingOrder = YSort(pos.y) + (isTail ? 1 : (6 - i));
                s.sr.enabled = true;
                if (!s.sr.gameObject.activeSelf) s.sr.gameObject.SetActive(true);
            }
        }

        /// <summary>True when sprite belongs to the current Diyu Boss Batch 2 strip set.</summary>
        bool DiyuBossB2OwnsSprite54(Sprite sp)
        {
            if (sp == null) return false;
            var S = DiyuBossB2Load54(BossKind44);
            if (S == null) return false;
            for (int i = 0; i < 6; i++) for (int j = 0; j < S[i].Length; j++) if (S[i][j] == sp) return true;
            return false;
        }

        // ---------------- Exact sprite-pixel projectile / attack release points ----------------
        // Same formula as Batch 1 Db1Px53: cell pixel (px from left, pyTop from top) -> world offset from ground pivot (w*0.5, h-2).
        static Vector2 Db2Px54(float px, float pyTop, float w, float h) => new Vector2((px - w * 0.5f) / HArt.PPU, (h - pyTop - 2f) / HArt.PPU);
        Vector2 DiyuBossB2Mirror54(Vector2 off) { if (_bossBody != null && _bossBody.flipX) off.x = -off.x; return _boss.pos + off; }

        /// <summary>Centipede Head cast frame 4 open mouth at (74, 68) of 112x96. LaunchClotOrb5 has no +0.6u lift.</summary>
        Vector2 DiyuBossB2CentipedeMouth54(bool bulletLift = false)
            => DiyuBossB2Mirror54(Db2Px54(74f, bulletLift ? 68f + 9.6f : 68f, 112f, 96f));

        /// <summary>Mirror Judge cast frame 4 brush tip on open book at (82, 68) of 112x112.
        /// bulletLift=true compensates +0.6u (9.6 px) Fire49 bullet render lift.</summary>
        Vector2 DiyuBossB2JudgeBrush54(bool bulletLift)
            => DiyuBossB2Mirror54(Db2Px54(82f, bulletLift ? 68f + 9.6f : 68f, 112f, 112f));

        /// <summary>Yaksha cast frame 4 forward ladle bowl at (72, 52) of 112x112.
        /// bulletLift=true compensates +0.6u (9.6 px) Fire49 bullet render lift.</summary>
        Vector2 DiyuBossB2YakshaLadleCast54(bool bulletLift)
            => DiyuBossB2Mirror54(Db2Px54(74f, bulletLift ? 54f + 9.6f : 54f, 112f, 112f)); // HM-58: exact cast f4 ladle bowl

        /// <summary>Yaksha attack frame 4 slammed ladle bowl at (96, 98) of 112x112 (no lift on cleave arc).</summary>
        Vector2 DiyuBossB2YakshaLadleSlam54()
            => DiyuBossB2Mirror54(Db2Px54(96f, 98f, 112f, 112f));
    
        // ---------------- HM-54 Boss Batch 2 stronger skill FX (MoneyMaker, Dec 24 2026) ----------------
        // Boss-only: Floor 5-7 normal demons keep their existing strips. Native 1x, 16 PPU, Point filter.
        const string Db2FxDir54 = "HellordArt/DiyuBossesB2/SkillFX/";
        static readonly Dictionary<string, Sprite[]> _db2Fx54 = new Dictionary<string, Sprite[]>();
        static Sprite[] Db2FxLoad54(string key, int frames, Vector2 pivot)
        {
            if (_db2Fx54.TryGetValue(key, out var cached)) return cached;
            var tex = Resources.Load<Texture2D>(Db2FxDir54 + key);
            Sprite[] arr = null;
            if (tex != null && tex.width >= frames * 4)
            {
                tex.filterMode = FilterMode.Point; tex.wrapMode = TextureWrapMode.Clamp;
                int fw = tex.width / frames;
                arr = new Sprite[frames];
                for (int i = 0; i < frames; i++)
                {
                    arr[i] = Sprite.Create(tex, new Rect(i * fw, 0, fw, tex.height), pivot, HArt.PPU, 0, SpriteMeshType.FullRect);
                    arr[i].name = "db2fx_" + key + "_" + i;
                }
            }
            _db2Fx54[key] = arr;
            return arr;
        }
        static Sprite[] Db2FxClot54() => Db2FxLoad54("blood_clot_orb_6f", 6, new Vector2(0.5f, 0.5f));
        static Sprite[] Db2FxBloodDrop54() => Db2FxLoad54("ws_bullet_blood_6f", 6, new Vector2(0.5f, 0.5f));
        static Sprite[] Db2FxBloodSplash54() => Db2FxLoad54("blood_splash_burst_6f", 6, new Vector2(0.5f, 0.5f));
        static Sprite[] Db2FxRelayBolt54() => Db2FxLoad54("mirror_relay_bolt_6f", 6, new Vector2(0.5f, 0.5f));
        static Sprite[] Db2FxMirrorShard54() => Db2FxLoad54("ws_bullet_mirror_6f", 6, new Vector2(0.5f, 0.5f));
        static Sprite[] Db2FxMirrorShatter54() => Db2FxLoad54("mirror_shatter_burst_6f", 6, new Vector2(0.5f, 0.5f));
        static Sprite[] Db2FxOilDrop54() => Db2FxLoad54("oil_drop_proj_6f", 6, new Vector2(0.62f, 0.5f));
        static Sprite[] Db2FxCleaveArc54() => Db2FxLoad54("oil_cleave_arc_6f", 6, new Vector2(0.25f, 0.5f));
        static Sprite[] Db2FxGeyserErupt54() => Db2FxLoad54("oil_geyser_erupt_8f", 8, new Vector2(0.5f, 0.08f));

        /// <summary>True while a Boss Batch 2 boss (kinds 5-7) is the active boss and its art is loaded.</summary>
        bool Db2FxOn54() => DiyuBossB2On54 && BossKind44 >= 5 && BossKind44 <= 7 && DiyuBossB2Load54(BossKind44) != null;

        static Material _db2FxMat54; static bool _db2FxMatTried54;
        static readonly int Db2FlashId54 = Shader.PropertyToID("_Flash");
        static readonly int Db2FlashColId54 = Shader.PropertyToID("_FlashColor");
        static readonly int Db2TexelId54 = Shader.PropertyToID("_TexelSizePx");
        static readonly int Db2WarpId54 = Shader.PropertyToID("_WarpAmpPx");
        static readonly int Db2WarpSpeedId54 = Shader.PropertyToID("_WarpSpeed");
        Material Db2FxMat54()
        {
            if (_db2FxMatTried54) return _db2FxMat54;
            _db2FxMatTried54 = true;
            var sh = Resources.Load<Shader>("HellordShaders/HellordBossB2SkillFX");
            if (sh == null) sh = Shader.Find("Hellord/BossB2SkillFX");
            if (sh != null) _db2FxMat54 = new Material(sh) { name = "HellordBossB2SkillFX (shared)", hideFlags = HideFlags.DontSave };
            else Debug.LogWarning("[DiyuBossB2] skill FX shader missing; drawing strips with the default sprite material");
            return _db2FxMat54;
        }

        class Db2FxFlash54 { public SpriteRenderer sr; public float t, dur, warp, warpSpeed; public Color col; public MaterialPropertyBlock mpb; }
        readonly List<Db2FxFlash54> _db2FxFlash54 = new List<Db2FxFlash54>();

        /// <summary>Put the companion shader on a boss skill FX renderer and start a brief spawn flash (SHADER_NOTES.md presets).</summary>
        void Db2FxShade54(SpriteRenderer sr, int boss, float flashS, float warp = 0f, float warpSpeed = 14f)
        {
            if (sr == null) return;
            var m = Db2FxMat54();
            if (m == null) return;
            sr.sharedMaterial = m;
            Color col = boss == 5 ? new Color(234f / 255f, 212f / 255f, 170f / 255f, 1f) : boss == 7 ? new Color(254f / 255f, 231f / 255f, 97f / 255f, 1f) : Color.white;
            for (int i = _db2FxFlash54.Count - 1; i >= 0; i--) if (_db2FxFlash54[i].sr == sr) _db2FxFlash54.RemoveAt(i);
            _db2FxFlash54.Add(new Db2FxFlash54 { sr = sr, t = 0f, dur = Mathf.Max(0.01f, flashS), warp = warp, warpSpeed = warpSpeed, col = col, mpb = new MaterialPropertyBlock() });
        }

        void UpdateDb2FxFlash54()
        {
            float dt = Time.deltaTime;
            for (int i = _db2FxFlash54.Count - 1; i >= 0; i--)
            {
                var f = _db2FxFlash54[i];
                if (f.sr == null) { _db2FxFlash54.RemoveAt(i); continue; }
                f.t += dt;
                float flash = Mathf.Clamp01(1f - f.t / f.dur);
                f.sr.GetPropertyBlock(f.mpb);
                f.mpb.SetFloat(Db2FlashId54, flash);
                f.mpb.SetColor(Db2FlashColId54, f.col);
                f.mpb.SetFloat(Db2WarpId54, f.warp);
                f.mpb.SetFloat(Db2WarpSpeedId54, f.warpSpeed);
                var sp = f.sr.sprite;
                f.mpb.SetVector(Db2TexelId54, sp != null ? new Vector4(sp.rect.width, sp.rect.height, 0f, 0f) : new Vector4(32f, 32f, 0f, 0f));
                f.sr.SetPropertyBlock(f.mpb);
                if (flash <= 0f && (f.warp <= 0f || !Db2FxOn54())) _db2FxFlash54.RemoveAt(i);
            }
        }
}
}
