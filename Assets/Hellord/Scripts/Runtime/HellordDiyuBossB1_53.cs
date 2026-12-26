using System.Collections.Generic;
using UnityEngine;

// HM-53: Boss Batch 1 (Floors 1-4) Chinese Diyu + Berserk gore PixelLab boss animations.
// 6 horizontal strips per boss in Resources/HellordArt/DiyuBossesB1/<prefix>_{idle_4f,walk_6f,attack_6f,cast_6f,hurt_2f,death_6f}.png
// (same layout as Floor 10 King Wheel-Turner 2D), native 1x at PPU 16, ground pivot at the feet row (max_y = H-2 -> pivot y = 2/H).
//   Floor 1 Ox-Head Butcher 96x96 (kind 0, faces SE/right)   Floor 2 Frostbound Ape-Fiend 104x104 (kind 3, faces S)
//   Floor 3 Scorched Qilin War-Chariot 160x144 (kind 4, faces SW/left)   Floor 4 Horse-Face Pestle Warden 96x96 (kind 2, faces SE/right)
// The old boss sheets stay in Resources untouched; this override simply draws last in AnimateBoss.
namespace Hellord
{
    public partial class HellordGame
    {
        public const bool DiyuBossB1On53 = true;
        const string DiyuBossB1Dir53 = "HellordArt/DiyuBossesB1/";
        static readonly string[] DiyuBossB1Suffix53 = { "idle_4f", "walk_6f", "attack_6f", "cast_6f", "hurt_2f", "death_6f" };
        static readonly int[] DiyuBossB1Count53 = { 4, 6, 6, 6, 2, 6 };
        static readonly Dictionary<int, Sprite[][]> _db1Sets53 = new Dictionary<int, Sprite[][]>();

        /// <summary>Strip prefix for a BossKind44, or null when that boss is not part of Diyu Boss Batch 1.</summary>
        static string DiyuBossB1Prefix53(int kind)
        {
            switch (kind) { case 0: return "boss_oxhead"; case 3: return "boss_ice_gorilla"; case 4: return "boss_qilin_chariot"; case 2: return "boss_horseface"; default: return null; }
        }

        static Sprite[][] DiyuBossB1Load53(int kind)
        {
            if (_db1Sets53.TryGetValue(kind, out var set)) return set;
            string pre = DiyuBossB1Prefix53(kind);
            set = null;
            if (pre != null)
            {
                var s = new Sprite[6][];
                bool ok = true;
                for (int i = 0; i < 6 && ok; i++)
                {
                    string path = DiyuBossB1Dir53 + pre + "_" + DiyuBossB1Suffix53[i];
                    var tex = Resources.Load<Texture2D>(path);
                    int n = DiyuBossB1Count53[i];
                    if (tex == null || tex.height < 8 || tex.width / tex.height < n) { ok = false; Debug.LogWarning("[DiyuBossB1] missing/short strip " + path); break; }
                    tex.filterMode = FilterMode.Point; tex.wrapMode = TextureWrapMode.Clamp;
                    int fw = tex.width / n, h = tex.height;
                    var piv = new Vector2(0.5f, 2f / h); // feet row H-2 from top = 2 px above the bottom edge
                    s[i] = new Sprite[n];
                    for (int f = 0; f < n; f++) { s[i][f] = Sprite.Create(tex, new Rect(f * fw, 0, fw, h), piv, HArt.PPU, 0, SpriteMeshType.FullRect); s[i][f].name = pre + "_" + DiyuBossB1Suffix53[i] + "_" + f; }
                }
                if (ok) set = s;
            }
            _db1Sets53[kind] = set;
            return set;
        }

        /// <summary>True when the current boss draws the new Diyu Boss Batch 1 strips.</summary>
        bool DiyuBossB1Active53() => DiyuBossB1On53 && _bossBody != null && DiyuBossB1Prefix53(BossKind44) != null && DiyuBossB1Load53(BossKind44) != null;

        // animation state
        float _db1AnimT53, _db1HurtCd53, _db1Clock53, _db1StateT53, _db1HurtT53, _db1DeathT53, _db1HpLast53 = -1f;
        int _db1PrevBs53 = -1, _db1PrevKind53 = -1, _db1Cat53 = -1; float _db1CatT53;
        string _db1PrevAnim53;
        Vector2 _db1PrevPos53;
        bool _db1Moving53, _db1Dead53, _db1FaceWest53;
        /// <summary>Telemetry for the playtest driver: current strip name + frame, and per-state frame counts.</summary>
        public string db1Anim53 = "none";
        public int db1Frame53 = -1;
        public readonly Dictionary<string, int> db1Seen53 = new Dictionary<string, int>();
        public int db1ForeignSprite53; // frames where the body showed a sprite that is not from the new set

        static Sprite Db1Pick53(Sprite[] fr, int f) => fr == null || fr.Length == 0 ? null : fr[Mathf.Clamp(f, 0, fr.Length - 1)];

        /// <summary>Called at the end of AnimateBoss: overrides the body sprite with the Diyu Boss Batch 1 strip for the current state.</summary>
        void AnimateDiyuBossB1_53(float dt, bool faceWest)
        {
            if (!DiyuBossB1On53 || _bossBody == null || _boss == null) return;
            int kind = BossKind44;
            if (DiyuBossB1Prefix53(kind) == null) return;
            var S = DiyuBossB1Load53(kind);
            if (S == null) return;

            if (kind != _db1PrevKind53) { _db1PrevKind53 = kind; _db1Clock53 = 0f; _db1HpLast53 = -1f; _db1PrevPos53 = _boss.pos; _db1Dead53 = false; _db1DeathT53 = 0f; _db1HurtT53 = 0f; }
            _db1Clock53 += dt;

            // native 1x (VH asked for bigger Ox-Head / Gorilla); cancels the old Qilin 0.6 on-screen scale
            _bossBody.transform.localScale = Vector3.one;
            if (kind != 2 && _bossBody.transform.localPosition != Vector3.zero && !_air44) _bossBody.transform.localPosition = Vector3.zero;

            bool dead = _boss.dying || !BossAlive || anim0Death53();
            Sprite sp = null; int f;
            string anim = _anim ?? "";
            bool anim0Death53() => _anim == "death";
            if (dead)
            {
                if (!_db1Dead53) { _db1Dead53 = true; _db1DeathT53 = 0f; } else _db1DeathT53 += dt;
                f = Mathf.Min(5, Mathf.FloorToInt(_db1DeathT53 * 7f));
                sp = Db1Pick53(S[5], f); db1Anim53 = "death";
            }
            else
            {
                _db1Dead53 = false; _db1DeathT53 = 0f;
                int bs = (int)_bs;
                if (bs != _db1PrevBs53) { _db1StateT53 = 0f; _db1PrevBs53 = bs; }
                if (anim != _db1PrevAnim53) { _db1AnimT53 = 0f; _db1PrevAnim53 = anim; } else _db1AnimT53 += dt;

                float moved = (_boss.pos - _db1PrevPos53).magnitude;
                _db1PrevPos53 = _boss.pos;
                if (dt > 0f) _db1Moving53 = moved / dt > 0.30f;

                // hit recoil
                if (_db1HpLast53 >= 0f && _boss.hp < _db1HpLast53 - 0.01f && _db1HurtCd53 <= 0f) { _db1HurtT53 = 0.16f; _db1HurtCd53 = 0.75f; }
                if (_db1HurtCd53 > 0f) _db1HurtCd53 -= dt;
                _db1HpLast53 = _boss.hp;
                if (_db1HurtT53 > 0f) _db1HurtT53 -= dt;

                bool dash = _bs == BS.Charge || _bs == BS.Lunge;
                bool melee = _bs == BS.Sweep || _bs == BS.Stomp || _bs == BS.ChargeTell || _bs == BS.LungeTell
                             || anim.StartsWith("horn_") || anim.StartsWith("stomp_") || anim.StartsWith("gore_windup")
                             || (anim.StartsWith("gore_loop") && !dash);
                bool cast = ((anim == "roar" || anim == "phase_change") && (_bossIntroT > 0f || _db1AnimT53 < 1.0f)) || _bs == BS.IceTell || _bs == BS.IceBreath || _bs == BS.Herd;
                if (_bs == BS.X44)
                {
                    // Gorilla: G slam, L leap, S slide = melee; B boulder throw, R roar = cast. Qilin: C charge / W wheel ram / D drift = attack (gallop = walk), F breath = cast.
                    char c = _atk44;
                    if (kind == 3) { if (c == 'B' || c == 'R') { cast = true; melee = false; } else { melee = true; cast = false; } }
                    else if (kind == 4) { if (c == 'F') { cast = true; melee = false; } else if (c == 'D') { melee = false; cast = false; } else { melee = true; cast = false; } }
                    else { melee = true; }
                }
                // scripted rework moves whose shared _anim names do not say melee vs cast
                if (kind == 0 && OxReworkActive)
                {
                    if (_oxSt == OxStChargeRun) { dash = true; melee = false; cast = false; }
                    else if (_oxSt == OxStOrbTell || _oxSt == OxStOrbMarch || _oxSt == OxStFanTell || _oxSt == OxStFanFire) { cast = true; melee = false; } // HM-58: fire fans cast from open mouth
                    else if (_oxSt == OxStChargeTell) { melee = true; cast = false; }
                }
                else if (kind == 3 && GorillaReworkActive)
                {
                    if (_gorSt == GorStBoulderTell || _gorSt == GorStBreathTell || _gorSt == GorStBreathSweep || _gorSt == GorStGateTell || _gorSt == GorStGateRun) { cast = true; melee = false; }
                    else if (_gorSt == GorStFissureTell || _gorSt == GorStFissureRun) { melee = true; cast = false; }
                }
                else if (kind == 2 && HorseReworkActive)
                {
                    if (_hfSt == HorseStCrossTell || _hfSt == HorseStCrossRun || _hfSt == HorseStSpiralTell || _hfSt == HorseStSpiralRun || _hfSt == HorseStMortarTell || _hfSt == HorseStMortarRun || _hfSt == HorseStSackTell || _hfSt == HorseStSackRun) { cast = true; melee = false; } // HM-58: spiral volley casts from open mouth
                }
                else if (kind == 4 && QilinReworkActive)
                {
                    // HM-58 v2: only play cast during active mouth/front-casting tells & launches; never freeze in cast pose during PincerRun/WallRun
                    if (_qSt == QilinStMortarTell || _qSt == QilinStMortarRun || _qSt == QilinStWheelTell || _qSt == QilinStWheelRun || _qSt == QilinStBreathTell || _qSt == QilinStBreathRun
                        || _qSt == QilinStPincerTell || _qSt == QilinStWallTell) { cast = true; melee = false; }
                }
                if (_bossIntroT > 0f) { cast = true; melee = false; }

                int cat = melee ? 2 : cast ? 3 : (_db1HurtT53 > 0f && _bs != BS.Stun) ? 4 : ((dash || _db1Moving53) && _bs != BS.Stun) ? 1 : 0;
                if (cat != _db1Cat53) { _db1Cat53 = cat; _db1CatT53 = 0f; } else _db1CatT53 += dt;
                if (melee)
                {
                    f = Mathf.Min(5, Mathf.FloorToInt(_db1CatT53 * 9f));
                    sp = Db1Pick53(S[2], f); db1Anim53 = "attack";
                }
                else if (cast)
                {
                    f = _bossIntroT > 0f ? Mathf.FloorToInt(_db1Clock53 * 7f) % 6 : Mathf.Min(5, Mathf.FloorToInt(_db1CatT53 * 8f));
                    // HM-53 gorilla mouth: Frost Breath opens through the tell and holds the open-mouth roar (cast frame 4, VH's marked pose)
                    // for the whole sweep; frame 5 (mouth closed) is skipped. Cast outranks the hurt frames, so hits do not break the hold.
                    if (kind == 3 && GorillaReworkActive && _bossIntroT <= 0f && (_gorSt == GorStBreathTell || _gorSt == GorStBreathSweep))
                        f = Mathf.Min(4, Mathf.FloorToInt(_db1CatT53 * 8f));
                    // HM-58 v5 Qilin fire breath: mouth opens through the charge-up and stays open (cast frames 3/4) for the whole sweep; closes only after firing stops
                    if (kind == 4 && QilinReworkActive && _bossIntroT <= 0f && (_qSt == QilinStBreathTell || _qSt == QilinStBreathRun))
                        f = _db1CatT53 < 0.30f ? Mathf.Min(3, Mathf.FloorToInt(_db1CatT53 * 10f)) : 3 + (Mathf.FloorToInt((_db1CatT53 - 0.30f) * 5f) & 1);
                    // HM-58 horse-face mouth: hold open-mouth roaring frames (f3/f4) while firing spirals or cross-volleys; close only when done
                    if (kind == 2 && HorseReworkActive && _bossIntroT <= 0f && (_hfSt == HorseStSpiralTell || _hfSt == HorseStSpiralRun || _hfSt == HorseStCrossTell || _hfSt == HorseStCrossRun))
                        f = _db1CatT53 < 0.36f ? Mathf.Min(3, Mathf.FloorToInt(_db1CatT53 * 9f)) : 3 + (Mathf.FloorToInt((_db1CatT53 - 0.36f) * 4f) & 1);
                    sp = Db1Pick53(S[3], f); db1Anim53 = "cast";
                }
                else if (_db1HurtT53 > 0f && _bs != BS.Stun)
                {
                    f = _db1HurtT53 > 0.09f ? 0 : 1;
                    sp = Db1Pick53(S[4], f); db1Anim53 = "hurt";
                }
                else if ((dash || _db1Moving53) && _bs != BS.Stun)
                {
                    f = Mathf.FloorToInt(_db1Clock53 * 9f) % 6;
                    sp = Db1Pick53(S[1], f); db1Anim53 = "walk";
                }
                else
                {
                    f = Mathf.FloorToInt(_db1Clock53 * 6f) % 4;
                    sp = Db1Pick53(S[0], f); db1Anim53 = "idle";
                }
            }

            if (sp != null) { _bossBody.sprite = sp; _bossBody.enabled = true; }
            db1Frame53 = f;

            // facing: Qilin default art faces SW/left -> flip when facing east; the other three face SE/right -> flip when facing west.
            // During death UpdateBossDeath passes the CURRENT flipX back in as faceWest, which would invert the Qilin every frame: hold the last live facing.
            // HM-58 v6: lock facing across ALL Batch 1 bosses (Ox, Horse, Gorilla, Qilin) for the entire windup + active execution of every skill
            if (!dead)
            {
                if (kind == 0 && OxReworkActive && _oxSt != OxStPunish && _oxSt != OxStChainGap)
                    faceWest = OxCharging2277 ? (_chargeDir.x < 0f) : (_bs == BS.LungeTell || _bs == BS.Lunge || _bs == BS.ChargeTell || _bs == BS.Charge) ? (_chargeDir.x < 0f) : _oxLockFaceWest;
                else if (kind == 2 && HorseReworkActive && _hfSt != HorseStCool && _hfSt != HorseStComboGap)
                    faceWest = (_bs == BS.LungeTell || _bs == BS.Lunge || _bs == BS.ChargeTell || _bs == BS.Charge) ? (_chargeDir.x < 0f) : _hfLockFaceWest;
                else if (kind == 3 && GorillaReworkActive && _gorSt != GorStCool && _gorSt != GorStComboGap)
                    faceWest = (_bs == BS.X44) ? _x44LockFaceWest : _gorLockFaceWest;
                else if (kind == 4 && QilinReworkActive && _qSt != QilinStCool && _qSt != QilinStComboGap)
                    faceWest = (_bs == BS.X44) ? _x44LockFaceWest : _qLockFaceWest;
            }
            if (!dead) _db1FaceWest53 = faceWest;
            _bossBody.flipX = kind == 4 ? !_db1FaceWest53 : _db1FaceWest53;

            // blood-rage / enrage: subtle crimson tint that keeps the palette readable
            bool rage = _raging || _enr44 || _phase2 || _p2_2239;
            _bossBody.color = rage && !dead ? new Color(1f, 0.80f, 0.78f, 1f) : Color.white;
        }

        /// <summary>Playtest telemetry: is the sprite currently on the body one of this boss's new strips?</summary>
        bool DiyuBossB1OwnsSprite53(Sprite sp)
        {
            var S = DiyuBossB1Load53(BossKind44); if (S == null || sp == null) return false;
            for (int i = 0; i < 6; i++) for (int k = 0; k < S[i].Length; k++) if (S[i][k] == sp) return true;
            return false;
        }
    
        // ---- HM-53 cast-point fix (VH: "it look like it's coming from their dick") ----
        // Body-cast projectiles of the four Diyu Boss Batch 1 bosses leave a measured point on the NEW sprites instead of
        // the shared Muzzle2239 (_boss.pos + up*0.2, at the feet/crotch) or the old Qilin mouth scaled by qilinScale46 0.6.
        // Offsets are world units from the feet pivot (PPU 16, pivot 2 px above the bottom edge), measured on the unflipped
        // cast frames; x is mirrored when the drawn sprite is flipped (_bossBody.flipX).
        static Vector2 Db1Px53(float px, float pyTop, float w, float h) => new Vector2((px - w * 0.5f) / 16f, (h - pyTop - 2f) / 16f);
        bool DiyuBossB1CastFix53(int kind) => DiyuBossB1On53 && _boss != null && _bossBody != null && BossKind44 == kind && DiyuBossB1Prefix53(kind) != null;
        void DiyuBossB1FaceDir53(int kind, float dx)
        {
            if (Mathf.Abs(dx) < 0.01f) return;
            _db1FaceWest53 = dx < 0f;
            if (_bossBody != null) _bossBody.flipX = kind == 4 ? !_db1FaceWest53 : _db1FaceWest53;
        }
        Vector2 DiyuBossB1Mirror53(Vector2 off) { if (_bossBody != null && _bossBody.flipX) off.x = -off.x; return _boss.pos + off; }
        /// <summary>HM-58 measured open-mouth points on the NEW Batch 1 cast frames (bulletLift=true compensates the +0.6u / 9.6px Fire49 bullet render lift):
        /// Ox-Head (63,30 of 96x96); Ice Gorilla (75,34.8 of 104x104); Qilin (24,52 of 160x144, art faces left); Horse-Face (85,18 of 96x96).</summary>
        Vector2 DiyuBossB1Mouth53(bool bulletLift = true)
        {
            float lift = bulletLift ? 9.6f : 0f;
            switch (BossKind44)
            {
                case 0: return DiyuBossB1Mirror53(Db1Px53(63f, 30f + lift, 96f, 96f));
                case 3: return DiyuBossB1Mirror53(Db1Px53(75f, 34.8f + lift, 104f, 104f));
                case 4: return DiyuBossB1Mirror53(Db1Px53(24f, 52f + lift, 160f, 144f));
                case 2: return DiyuBossB1Mirror53(Db1Px53(85f, 18f + lift, 96f, 96f));
            }
            return _boss.pos + Vector2.up * 0.2f;
        }
        /// <summary>Hand/prop: Ice Gorilla front icy fist (88,72 of 104x104, +9.6px lift comp); Qilin has no rider on the new sprite so mortar bombs lob from the raised open mouth (24,52).</summary>
        Vector2 DiyuBossB1Hand53()
        {
            switch (BossKind44)
            {
                case 3: return DiyuBossB1Mirror53(Db1Px53(88f, 81.6f, 104f, 104f));
                case 4: return DiyuBossB1Mouth53(false);
            }
            return DiyuBossB1Mouth53();
        }
        /// <summary>HM-58 v2: Qilin ricochet wheels launch cleanly from the Qilin's fiery front chest/forelegs (~px 34,106 of 160x144, art faces left), never from the cart behind it.</summary>
        Vector2 DiyuBossB1QilinWheel53() => DiyuBossB1Mirror53(Db1Px53(34f, 106f, 160f, 144f));
        /// <summary>HM-58 v3 (VH: breath warning "maybe come from the front legs"): ground point on the floor at the Qilin's front hooves (~px 40,141 of 160x144, art faces left), used as the apex of the fire-breath ground warning cone.</summary>
        Vector2 DiyuBossB1QilinFrontLegs53() => DiyuBossB1Mirror53(Db1Px53(40f, 141f, 160f, 144f));
    }
}
