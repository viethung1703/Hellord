using UnityEngine;

// t2007: roll feel (VH Dec 3 2026: "the roll can not be noticed at all ... the roll is short"). Everything here is ASSUMED for now.
//  * speed curve: a fast early burst then ease-out over the MOVING part of the roll (rollCurveExp2007 or rollCurve2007), then an end-lag
//    (rollEndLagS2007) where the hero has stopped, can't walk or roll, and is vulnerable. i-frames = the first rollIFrameS2007.
//  * rollFeel2007 off = the t1972 roll exactly (linear 4 u over 0.7 s, 0.35 s i-frames).
//  * hooks, empty until HA's roll sheet (Hero36/hero_36_roll) and HFX's roll FX exist: HeroRollAnim2007 (UpdateHero) and RollFx2007 / RollFxBuiltin2007.
// The roll keeps using _dashT49 as its "locked" timer (total time incl. the end-lag), so walk lock, FX that read _dashT49, kit hooks and
// every `_dashT49 = 0` interrupt (blinks, rides) keep working.
namespace Hellord
{
    public enum RollFxEv2007 { Takeoff, IFrameTravel, IFramesEnd, Landing, Recovered }
    public struct RollFxInfo2007
    {
        public RollFxEv2007 ev; public Vector2 pos, dir; public int rollId;
        /// <summary>seconds into the roll / total roll time / progress of the total 0..1 / progress of the moving part 0..1 / speed u/s / i-frame seconds left</summary>
        public float t, total, p, moveP, speed, iFrameLeft;
        public bool interrupted;
    }

    public partial class HellordGame
    {
        bool RollFeel2007 => Roll1972 && TG72.rollFeel2007;
        /// <summary>Subscribe from FX code: takeoff / i-frame travel (every frame the hero is moving with i-frames) / i-frames end / landing (movement stops) / recovered (control back).</summary>
        public static event System.Action<RollFxInfo2007> RollFx2007;

        // ---- state of the roll in flight ----
        bool _rollOn2007, _rollIfEnd2007, _rollLanded2007; float _rollEl2007, _rollPrevDist2007; int _rollId2007; Vector2 _rollFrom2007;
        // ---- measurements (read by tests) ----
        public int RollEv0_2007, RollEv1_2007, RollEv2_2007, RollEv3_2007, RollEv4_2007; public float RollLastDist2007, RollLastTime2007, RollLastIFrame2007, RollMaxSpeed2007, RollLastMoveTime2007; public bool RollLastInterrupted2007;

        float RollMoveTime2007 => Mathf.Max(0.05f, DashTime1972 - Mathf.Clamp(TG72.rollEndLagS2007, 0f, DashTime1972 - 0.05f));
        /// <summary>Fraction of the roll distance covered at progress u (0..1) of the moving part. Monotonic 0..1.</summary>
        float RollCurve2007(float u)
        {
            u = Mathf.Clamp01(u);
            if (TG72.rollUseCurve2007 && TG72.rollCurve2007 != null && TG72.rollCurve2007.length >= 2) return Mathf.Clamp01(TG72.rollCurve2007.Evaluate(u));
            float e = Mathf.Max(1f, TG72.rollCurveExp2007);
            return 1f - Mathf.Pow(1f - u, e);
        }

        void RollFxEmit2007(RollFxEv2007 ev, float speed, bool interrupted = false)
        {
            switch (ev) { case RollFxEv2007.Takeoff: RollEv0_2007++; break; case RollFxEv2007.IFrameTravel: RollEv1_2007++; break; case RollFxEv2007.IFramesEnd: RollEv2_2007++; break; case RollFxEv2007.Landing: RollEv3_2007++; break; default: RollEv4_2007++; break; }
            if (!TG72.rollFxHooks2007) return;
            float tot = Mathf.Max(0.05f, DashTime1972), mt = RollMoveTime2007;
            var i = new RollFxInfo2007 { ev = ev, pos = _heroPos + _rollAhead2007 /* t2009: + this tick's step when emitted from RollStep2007 (rollFxPosFix2009) */, dir = _dashDir49, rollId = _rollId2007, t = _rollEl2007, total = tot, p = Mathf.Clamp01(_rollEl2007 / tot), moveP = Mathf.Clamp01(_rollEl2007 / mt), speed = speed, iFrameLeft = Mathf.Max(0f, _iframe), interrupted = interrupted };
            RollFxBuiltin2007(i);
            RollFx2007?.Invoke(i);
        }
        /// <summary>EMPTY hook: HFX drops its roll FX calls in here (takeoff dust, i-frame afterimage, i-frames-end flash, landing dust). Null-safe by construction.</summary>
        void RollFxBuiltin2007(RollFxInfo2007 i) { RollFx2009On(i); } // t2009 HFX roll FX (HellordRollFx2009.cs)

        /// <summary>Called from Dash49 when a roll starts (after _dashT49 / _iframe are set).</summary>
        void RollBegin2007()
        {
            _rollOn2007 = RollFeel2007; if (!_rollOn2007) return;
            _rollEl2007 = 0f; _rollPrevDist2007 = 0f; _rollIfEnd2007 = false; _rollLanded2007 = false; _rollId2007++; _rollFrom2007 = _heroPos; RollMaxSpeed2007 = 0f; RollLastInterrupted2007 = false;
            RollFxEmit2007(RollFxEv2007.Takeoff, 0f);
        }

        /// <summary>True while the t2007 curve owns the roll's movement (not during a Gonggong ride, which still uses the old linear step).</summary>
        bool RollCurveActive2007 => _rollOn2007 && RollFeel2007 && GgRideT1682 <= 0f;

        /// <summary>Movement for this tick (curve), and the roll events. step = seconds of roll left to simulate this frame (<= dt).</summary>
        Vector2 RollStep2007(float step, float dt)
        {
            float tot = DashTime1972, mt = RollMoveTime2007, dist = DashDist1972 * XtDashDistMul1838();
            float e0 = _rollEl2007, e1 = e0 + step; _rollEl2007 = e1;
            float d0 = RollCurve2007(e0 / mt), d1 = RollCurve2007(e1 / mt);
            float dd = (d1 - d0) * dist; float speed = step > 1e-5f ? dd / step : 0f; if (speed > RollMaxSpeed2007) RollMaxSpeed2007 = speed;
            float ifT = DashIFrame1972; _rollAhead2007 = TG72.rollFxPosFix2009 ? _dashDir49 * dd : Vector2.zero; // t2009: events below fire before this tick's move is applied (WIRE_NOTES §1 one-tick lag)
            if (e0 < ifT && dd > 0f) RollFxEmit2007(RollFxEv2007.IFrameTravel, speed);
            if (!_rollIfEnd2007 && e1 >= ifT) { _rollIfEnd2007 = true; RollLastIFrame2007 = ifT; RollFxEmit2007(RollFxEv2007.IFramesEnd, speed); }
            if (!_rollLanded2007 && e1 >= mt) { _rollLanded2007 = true; RollFxEmit2007(RollFxEv2007.Landing, 0f); }
            _rollAhead2007 = Vector2.zero; return _dashDir49 * dd;
        }

        /// <summary>Called when _dashT49 reaches 0 (natural end) or finds it zeroed from outside (blink, mode change): closes the roll and logs the measurements.</summary>
        void RollEnd2007(bool interrupted)
        {
            if (!_rollOn2007) return; _rollOn2007 = false;
            if (!_rollLanded2007) { _rollLanded2007 = true; RollFxEmit2007(RollFxEv2007.Landing, 0f, interrupted); }
            RollLastDist2007 = (_heroPos - _rollFrom2007).magnitude; RollLastTime2007 = _rollEl2007; RollLastMoveTime2007 = RollMoveTime2007; RollLastInterrupted2007 = interrupted;
            RollFxEmit2007(RollFxEv2007.Recovered, 0f, interrupted);
        }
        /// <summary>Top of Dash49: a roll whose _dashT49 was zeroed externally (Thunder Step blink etc.) ends here.</summary>
        void RollWatch2007() { if (_rollOn2007 && _dashT49 <= 0f) RollEnd2007(true); }

        // ---------------- hero roll animation hook ----------------
        string _rollSheetName2007; bool _rollSheetHas2007, _rollOutHas2007; Sprite[] _rollSpr2007, _rollOut2007;
        void RollSheet2007()
        {
            var T = TG72; string n = T.rollSheet2007;
            if (n == _rollSheetName2007) return; _rollSheetName2007 = n; _rollSpr2007 = _rollOut2007 = null; _rollSheetHas2007 = _rollOutHas2007 = false;
            int cols = Mathf.Max(1, T.rollSheetCols2007), rows = Mathf.Max(1, T.rollSheetRows2007), c = T47.hero36CellPx;
            if (string.IsNullOrEmpty(n) || HArt.Missing(n)) return;
            _rollSpr2007 = HArt.Strip(n, cols * rows, c, c, T47.hero36PivotPx); _rollSheetHas2007 = true;
            if (!string.IsNullOrEmpty(T.rollOutlineSheet2007) && !HArt.Missing(T.rollOutlineSheet2007)) { _rollOut2007 = HArt.Strip(T.rollOutlineSheet2007, cols * rows, c, c, T47.hero36PivotPx); _rollOutHas2007 = true; }
        }
        /// <summary>Row of the roll sheet for a roll direction (see rollSheetRows2007): 0 side, 1 up, 2 down, 3 up-diagonal, 4 down-diagonal. West is the mirrored east.</summary>
        public static int RollRow2007(Vector2 dir, int rows)
        {
            if (rows <= 1) return 0;
            float a = Mathf.Atan2(dir.y, Mathf.Abs(dir.x)) * Mathf.Rad2Deg; // -90 (down) .. 90 (up), west folded onto east
            if (rows < 5) return a >= 60f ? 1 : a <= -60f ? 2 : 0;
            return a >= 67.5f ? 1 : a <= -67.5f ? 2 : a >= 22.5f ? 3 : a <= -22.5f ? 4 : 0;
        }
        /// <summary>Roll animation frame for the progress of the total roll (frame follows roll progress, not wall-clock time).</summary>
        public static int RollFrame2007(float progress, int cols) => Mathf.Clamp((int)(Mathf.Clamp01(progress) * cols), 0, Mathf.Max(0, cols - 1));
        bool _rollOvHid2007;
        public int RollAnimRow2007 = -1, RollAnimFrame2007 = -1, RollAnimDraws2007;

        /// <summary>UpdateHero hook: true when the hero sheet roll row should replace the base sprite. Null-safe: no sheet = false, nothing changes.</summary>
        bool HeroRollAnim2007(ref bool flip, out Sprite spr, out Sprite outline)
        {
            spr = null; outline = null; RollAnimRow2007 = RollAnimFrame2007 = -1;
            if (!_rollOn2007 || !RollFeel2007 || !TG72.rollAnim2007 || GgRideT1682 > 0f) return false; // (a Gonggong ride keeps the hero's own look)
            RollSheet2007(); if (!_rollSheetHas2007) return false;
            int cols = Mathf.Max(1, TG72.rollSheetCols2007), rows = Mathf.Max(1, TG72.rollSheetRows2007);
            int row = RollRow2007(_dashDir49, rows), fr = RollFrame2007(_rollEl2007 / Mathf.Max(0.05f, DashTime1972), cols), idx = row * cols + fr;
            if (idx >= _rollSpr2007.Length) return false;
            spr = _rollSpr2007[idx]; if (_rollOutHas2007 && idx < _rollOut2007.Length) outline = _rollOut2007[idx];
            if (Mathf.Abs(_dashDir49.x) > 0.05f) flip = _dashDir49.x < 0f; // up / down rows keep the last facing when the roll is straight vertical
            RollAnimRow2007 = row; RollAnimFrame2007 = fr; RollAnimDraws2007++;
            return true;
        }
    }
}
