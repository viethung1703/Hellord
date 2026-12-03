using UnityEngine;

// t1972 / t1980 Gungeon-feel balance preset + Gungeon-style dodge roll (Docs/Gungeon_Balance.md).
// VH Dec 3 2026: both are ON by default. Off still returns the pre-t1972 number / the old cooldown dash.
//  * gungeonFeel1972: enemy bullets slower (Gungeon bullet / player speed ratios), smaller bullet-vs-hero collision (Gungeon:
//    bullet hitbox = its centre pixels, small torso hitbox), longer minimum tells (art rows hold the anticipation frame, the
//    strike frame is unchanged), slightly faster enemy fire, a lower per-room bullet budget, fewer but more often ranged demons.
//  * gungeonRoll1972: the dash becomes a Gungeon roll: no cooldown, i-frames for the first part only, vulnerable at the end,
//    direction locked, no walking or re-roll while rolling. This replaces the v0.2 cooldown dash as the default dodge.
//  * rollProcCdS1980: internal cooldown on pact / sin on-dash procs only (kit slots already have ZhMoveCd).
namespace Hellord
{
    public partial class HellordGame
    {
        static HellordTuning TG72 => HellordTuning.I;
        bool Gf1972 => TG72.gungeonFeel1972;
        bool Roll1972 => TG72.gungeonRoll1972;

        /// <summary>Enemy bullet velocity (Fire49). Snipers (laser-telegraphed) keep most of their speed.</summary>
        Vector2 GfBulletVel1972(Vector2 v, string src)
        {
            if (!Gf1972) return v;
            var T = TG72; float s = v.magnitude; if (s < 1e-4f) return v;
            bool sniper = src == "archer" || src == "ice_sniper";
            float k = sniper ? T.gfSniperSpeedMul1972 : T.gfBulletSpeedMul1972;
            float ns = s * k;
            if (!sniper && T.gfBulletMaxRatio1972 > 0f) ns = Mathf.Min(ns, T.gfBulletMaxRatio1972 * baseSpeed);
            if (!sniper && T.gfBulletMinRatio1972 > 0f) ns = Mathf.Max(ns, Mathf.Min(s, T.gfBulletMinRatio1972 * baseSpeed)); // never speeds a bullet up
            return v * (ns / s);
        }
        /// <summary>Bullet collision radius vs the hero (the visual size is unchanged).</summary>
        float GfBulletHitR1972(float r) => Gf1972 ? r * TG72.gfBulletHitMul1972 : r;
        /// <summary>Hero radius vs enemy bullets (before the 36 px hero hit scale).</summary>
        float GfHeroBulletR1972 => (Gf1972 ? TG72.gfHeroBulletR1972 : T49.bulletHeroR49) * HeroHitK47;
        float GfMinTell1972 => Gf1972 ? Mathf.Max(T67.minTellS1967, TG72.gfMinTellS1972) : T67.minTellS1967;
        float GfFireRate1972 => Gf1972 ? Mathf.Max(0.1f, TG72.gfFireRateMul1972) : 1f;
        int HoldFireAbove1972 => Gf1972 ? TG72.gfBulletBudget1972 : T67.holdFireAbove1967;
        float GfDensityMul1972 => Gf1972 ? TG72.gfDensityMul1972 : 1f;
        float GfRangeChanceMul1972 => Gf1972 ? TG72.gfRangeChanceMul1972 : 1f;
        int GfRangeMaxAdd1972 => Gf1972 ? TG72.gfRangeMaxAdd1972 : 0;
        float GfHeroSpeedMul1972 => Gf1972 ? TG72.gfHeroSpeedMul1972 : 1f;

        // ---------------- Gungeon roll ----------------
        public int Rolls1972; // test counter
        /// <summary>Walking is off while rolling (direction locked at the roll start).</summary>
        float RollWalkMul1972 => Roll1972 && V49 && _dashT49 > 0f ? 0f : 1f;
        // t2007: rollFeel2007 (default on) swaps the three roll numbers for the snappier rollXxx2007 set (HellordRollFeel2007.cs); off = the t1972 numbers
        float DashTime1972 => Roll1972 ? Mathf.Max(0.05f, RollFeel2007 ? TG72.rollTimeS2007 : TG72.rollTimeS1972) : T49.dashTimeS49;
        float DashDist1972 => Roll1972 ? (RollFeel2007 ? TG72.rollDistU2007 : TG72.rollDistU1972) : T49.dashDistU49;
        float DashIFrame1972 => Roll1972 ? Mathf.Clamp(RollFeel2007 ? TG72.rollIFrameS2007 : TG72.rollIFrameS1972, 0f, DashTime1972) : T49.dashIFrameS49;
        float DashCd1972 => Roll1972 ? Mathf.Max(0f, TG72.rollRecoverS1972) : T49.dashCooldownS49;
        // t1980: pact / sin on-dash proc gate (the roll itself has no cooldown)
        public int RollProcCalls1980, RollProcSkips1980;
        float _rollProcCd1980;
        void TickRollProc1980(float dt) { if (_rollProcCd1980 > 0f) _rollProcCd1980 -= dt; }
        /// <summary>False when a no-cooldown roll is still inside rollProcCdS1980, so pact/sin hooks must not fire. Kits are not gated here.</summary>
        bool RollProcReady1980()
        {
            if (!Roll1972 || TG72.rollProcCdS1980 <= 0f || _rollProcCd1980 <= 0f) return true;
            RollProcSkips1980++; return false;
        }
        void ArmRollProc1980()
        {
            RollProcCalls1980++; // a pact/sin on-dash hook actually ran
            if (Roll1972 && TG72.rollProcCdS1980 > 0f && (_pactActive51 || SinOn818(19))) _rollProcCd1980 = TG72.rollProcCdS1980;
        }
    }
}
