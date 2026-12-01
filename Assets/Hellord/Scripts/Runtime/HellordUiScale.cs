using UnityEngine;

namespace Hellord
{
    // =====================================================================================================================
    // t1962: ONE source of truth for how every IMGUI screen in Hellord scales to the window (VH: "all UI").
    //
    //   * Pixel UI is authored on a 640x360 design canvas (HUD, cards, death / won, pause, controls, menus).
    //   * Zoom = the largest WHOLE number at which 640x360 fits the window (1280x720 -> 2, 1920x1080 -> 3, 2560x1440 -> 4,
    //     3840x2160 -> 6, 2560x1080 -> 3). Only a window smaller than 640x360 gets a fractional zoom (as before).
    //   * The canvas then GROWS to fill the whole window at that zoom (2560x1080 -> 853x360, 1680x1050 -> 840x525), so
    //     nothing is letterboxed: Anchored(ax, ay) places the authored 640x360 layout at a corner / edge / centre of the
    //     real canvas. ax, ay are 0 = left / top, 0.5 = centre, 1 = right / bottom. At an exact 16:9 multiple every anchor
    //     is the same matrix, so 720p / 1080p / 1440p / 4K draw pixel-for-pixel as before.
    //   * Blocks that must FIT (the card rows) ask WholeFit / FitZoom for their own size; they get the largest whole zoom
    //     that fits, and only if no whole zoom >= 2 fits the largest half step (1.5x) that fits (never below the whole one).
    //   * Menu-theme screens keep their t1555 rule (whole zoom, rounded up when the 640x360 art still fits 90%): MenuZoom.
    // Everything here reads UnityEngine.Screen; the struct is cached per window size.
    // =====================================================================================================================
    public static class HellordUiScale
    {
        public const int DesignW = 640, DesignH = 360;
        public const float FracStep = 0.5f; // half steps: 1.5x keeps 150 / 8 / 158 px layouts on whole screen px

        public struct Canvas
        {
            public float z;            // zoom (whole unless the window is smaller than 640x360)
            public bool whole;         // z is a whole number
            public int w, h;           // canvas size in game px (>= 640x360)
            public float ox, oy;       // canvas origin on screen (whole px; the < z px remainder split evenly)
            public int sw, sh;         // window size this was computed for
        }

        static Canvas _c; static int _cw = -1, _ch = -1;

        /// <summary>Largest whole zoom at which a w x h block fits sw x sh (0 = not even 1x).</summary>
        public static int WholeFit(float w, float h, float sw, float sh) => Mathf.Max(0, Mathf.Min(Mathf.FloorToInt(sw / Mathf.Max(1f, w) + 1e-4f), Mathf.FloorToInt(sh / Mathf.Max(1f, h) + 1e-4f)));
        /// <summary>Largest zoom quantised down to FracStep at which w x h fits (pixel art stays on a regular pattern).</summary>
        public static float FracFit(float w, float h, float sw, float sh) { float s = Mathf.Min(sw / Mathf.Max(1f, w), sh / Mathf.Max(1f, h)); float q = Mathf.Floor(s / FracStep + 1e-4f) * FracStep; return q > 0 ? q : s; }

        /// <summary>The window canvas (640x360 design, whole zoom, grown to the window).</summary>
        public static Canvas Cur
        {
            get
            {
                int sw = Screen.width, sh = Screen.height;
                if (sw == _cw && sh == _ch) return _c;
                _cw = sw; _ch = sh; _c = Make(sw, sh); return _c;
            }
        }
        public static Canvas Make(int sw, int sh)
        {
            var c = new Canvas { sw = sw, sh = sh };
            int zi = WholeFit(DesignW, DesignH, sw, sh);
            c.whole = zi >= 1; c.z = c.whole ? zi : Mathf.Max(0.01f, Mathf.Min(sw / (float)DesignW, sh / (float)DesignH));
            c.w = Mathf.Max(DesignW, Mathf.FloorToInt(sw / c.z + 1e-4f)); c.h = Mathf.Max(DesignH, Mathf.FloorToInt(sh / c.z + 1e-4f));
            c.ox = Mathf.Round((sw - c.w * c.z) / 2f); c.oy = Mathf.Round((sh - c.h * c.z) / 2f);
            return c;
        }
        public static float Zoom => Cur.z;
        public static int CanvasW => Cur.w;
        public static int CanvasH => Cur.h;

        /// <summary>Design-canvas offset (game px) of the 640x360 layout at anchor (ax, ay) inside the real canvas (whole px).</summary>
        public static Vector2 AnchorOff(float ax, float ay) { var c = Cur; return new Vector2(Mathf.Round(ax * (c.w - DesignW)), Mathf.Round(ay * (c.h - DesignH))); }
        /// <summary>GUI matrix that draws 640x360 design coordinates anchored at (ax, ay). (0.5, 0.5) = the old centred canvas.</summary>
        public static Matrix4x4 Anchored(float ax, float ay)
        {
            var c = Cur; var o = AnchorOff(ax, ay);
            return Matrix4x4.TRS(new Vector3(c.ox + o.x * c.z, c.oy + o.y * c.z, 0), Quaternion.identity, new Vector3(c.z, c.z, 1));
        }
        public static Matrix4x4 Centre => Anchored(0.5f, 0.5f);
        /// <summary>Screen px (top-left origin, GUI space) -> design px at anchor (ax, ay).</summary>
        public static Vector2 ScreenToDesign(Vector2 guiScreen, float ax = 0.5f, float ay = 0.5f)
        {
            var c = Cur; var o = AnchorOff(ax, ay);
            return new Vector2((guiScreen.x - c.ox) / c.z - o.x, (guiScreen.y - c.oy) / c.z - o.y);
        }
        /// <summary>The whole canvas in centre-anchored design px (x from -(w-640)/2 .. 640 + ...): for world-attached UI clamps.</summary>
        public static Rect CentreBounds { get { var c = Cur; var o = AnchorOff(0.5f, 0.5f); return new Rect(-o.x, -o.y, c.w, c.h); } }

        /// <summary>Zoom for a block of w x h game px that must fit the window: the largest whole zoom (>= minWhole) that fits,
        /// else the largest FracStep zoom that fits (never smaller than the whole zoom that does fit).</summary>
        public static float FitZoom(float w, float h, int minWhole = 2) => FitZoom(w, h, Screen.width, Screen.height, minWhole);
        public static float FitZoom(float w, float h, float sw, float sh, int minWhole)
        {
            int zi = WholeFit(w, h, sw, sh); if (zi >= minWhole) return zi;
            float f = FracFit(w, h, sw, sh); return Mathf.Max(f, zi);
        }

        /// <summary>t1555 menu-theme rule (single copy of the four duplicates): whole zoom of 640x360, rounded UP when the window
        /// still shows at least 576x324 game px at the higher zoom. override > 0 forces a zoom.</summary>
        public static int MenuZoom(int forced = 0)
        {
            float W = Screen.width, H = Screen.height, fit = Mathf.Min(W / DesignW, H / DesignH);
            int s = Mathf.Max(1, Mathf.FloorToInt(fit + 0.001f)), sr = Mathf.RoundToInt(fit);
            if (sr > s && W / sr >= 576f && H / sr >= 324f) s = sr;
            return forced > 0 ? forced : s;
        }

        /// <summary>The old 960x540 F9 debug / TEST menu canvas: fractional fit, centred (it uses Unity's own font).</summary>
        public static float DebugFit(float vw, float vh) => Mathf.Min(Screen.width / vw, Screen.height / vh);
        public static Matrix4x4 DebugMatrix(float vw, float vh) { float sc = DebugFit(vw, vh); return Matrix4x4.TRS(new Vector3(Mathf.Round((Screen.width - vw * sc) / 2), Mathf.Round((Screen.height - vh * sc) / 2), 0), Quaternion.identity, new Vector3(sc, sc, 1)); }
    }

    public partial class HellordGame
    {
        // t1962: HUD anchors (fractions of the free canvas around the 640x360 layout)
        const float UiL = 0f, UiC = 0.5f, UiR = 1f;
        /// <summary>Draw the following 640x360-design HUD code anchored at (ax, ay). Call UiAnchorCentre() after.</summary>
        static void UiAnchor(float ax, float ay) => GUI.matrix = HellordUiScale.Anchored(ax, ay);
        static void UiAnchorCentre() => GUI.matrix = HellordUiScale.Centre;
        /// <summary>Canvas width / height in game px (>= 640 / 360) at the live window size.</summary>
        static int UiCW => HellordUiScale.CanvasW;
        static int UiCH => HellordUiScale.CanvasH;
        /// <summary>A centre-anchored HUD point (WorldToHud, RoomToCanvas) in the coordinates of anchor (ax, ay).</summary>
        static Vector2 HudToAnchor(Vector2 p, float ax, float ay) => p + HellordUiScale.AnchorOff(0.5f, 0.5f) - HellordUiScale.AnchorOff(ax, ay);
    }
}
