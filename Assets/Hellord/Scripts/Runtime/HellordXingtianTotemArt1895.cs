using System.Collections.Generic;
using UnityEngine;

// =====================================================================================================================
// t1895 (VH t1895u): Hellord Art v4 totem BODY animations replace the Hellord FX v5f body flipbooks
// (XTFX5_TotemWarrior / XTFX5_TotemQuake + their End crumbles). Hellord FX keeps the ground crack (…Base),
// the chop slash (XTFX5_TotemChop) and the shockwave ring + debris (XTFX5_TotemRing*).
// Art: Resources/HellordArt/Xingtian1895/{xingtian_totem_warrior,xingtian_totem_earthshaker}.png + xingtian_totems_layout.json.
// Cells, grid, pivots, fps and the clip ranges are read from the layout json (nothing hard-coded here):
//   warrior 80x80 9x6 pivot (40,76): rise 0-5, idle 6-13, superseded front chop 14-18, crumble 19-26,
//     directional chop rows S27-32 / E33-38 / N39-44 / W45-50, strike f3 (atlas 30/36/42/48). W is pre-flipped: flipX off.
//   earthshaker 96x80 10x3 pivot (48,74): rise 0-5, idle 6-13, stomp 14-20 (impact 16), crumble 21-28; 15 fps. (t1942u ES-M)
// Timing: the attack clip starts lead = impactIndex / fps before the damage tick, so the impact frame is on screen
// from the tick on. Stomp impact comes from the layout (impact_frame 16). Directional chop lead stays 3/15 s
// (xtHwChopImpactIdx1895 = 3, same as the superseded 14-18 clip).
// If the json or an atlas fails to load (or xtTotemArtV4_1895 is off) the v5f flipbook bodies are used as before.
// =====================================================================================================================
namespace Hellord
{
    public partial class HellordGame
    {
        [System.Serializable] public class XtTotAnim1895 { public int[] frames; public int count; public int impact_frame; public int impact_index_in_clip; }
        [System.Serializable] public class XtTotAnims1895 { public XtTotAnim1895 rise, idle, chop, stomp, crumble; }
        [System.Serializable] public class XtTotKind1895 { public string atlas; public int[] cell, pivot, grid, atlas_size; public XtTotAnims1895 anims; }
        [System.Serializable] public class XtTotLayout1895 { public string version; public int fps; public XtTotKind1895 warrior, earthshaker; }

        public const string XtTotArtDir1895 = "Xingtian1895/";
        static XtTotLayout1895 _xtTotLayout1895; static Sprite[][] _xtTotSpr1895; static bool _xtTotTried1895; public static string XtTotArtErr1895 = "";

        /// <summary>Loads the layout json + both atlases once. False = use the old v5f flipbook bodies.</summary>
        public static bool XtTotArtOk1895()
        {
            var T = HellordTuning.I; if (T != null && !T.xtTotemArtV4_1895) return false;
            if (_xtTotTried1895) return _xtTotSpr1895 != null;
            _xtTotTried1895 = true;
            var js = Resources.Load<TextAsset>("HellordArt/" + XtTotArtDir1895 + "xingtian_totems_layout");
            if (js == null) { XtTotArtErr1895 = "layout json missing"; Debug.LogWarning("[t1895] " + XtTotArtErr1895); return false; }
            XtTotLayout1895 L; try { L = JsonUtility.FromJson<XtTotLayout1895>(js.text); } catch (System.Exception e) { XtTotArtErr1895 = "layout parse " + e.Message; Debug.LogWarning("[t1895] " + XtTotArtErr1895); return false; }
            if (L == null || L.fps <= 0 || !KindOk(L.warrior, false) || !KindOk(L.earthshaker, true)) { XtTotArtErr1895 = "layout incomplete"; Debug.LogWarning("[t1895] " + XtTotArtErr1895); return false; }
            var spr = new Sprite[2][];
            for (int k = 0; k < 2; k++)
            {
                var d = k == 0 ? L.warrior : L.earthshaker; string nm = XtTotArtDir1895 + System.IO.Path.GetFileNameWithoutExtension(d.atlas);
                var tex = Resources.Load<Texture2D>("HellordArt/" + nm);
                if (tex == null || tex.width != d.cell[0] * d.grid[0] || tex.height != d.cell[1] * d.grid[1]) { XtTotArtErr1895 = nm + " missing or not " + d.cell[0] * d.grid[0] + "x" + d.cell[1] * d.grid[1]; Debug.LogWarning("[t1895] " + XtTotArtErr1895); return false; }
                spr[k] = HArt.Strip(nm, d.grid[0] * d.grid[1], d.cell[0], d.cell[1], new Vector2(d.pivot[0], d.pivot[1]));
            }
            _xtTotLayout1895 = L; _xtTotSpr1895 = spr; XtTotArtErr1895 = ""; return true;

            bool ClipOk(XtTotAnim1895 a) => a != null && a.frames != null && a.frames.Length == 2 && a.frames[1] >= a.frames[0];
            bool KindOk(XtTotKind1895 d, bool es) => d != null && !string.IsNullOrEmpty(d.atlas) && d.cell != null && d.cell.Length == 2 && d.pivot != null && d.pivot.Length == 2 && d.grid != null && d.grid.Length == 2
                && d.anims != null && ClipOk(d.anims.rise) && ClipOk(d.anims.idle) && ClipOk(d.anims.crumble) && (es ? ClipOk(d.anims.stomp) : ClipOk(d.anims.chop));
        }
        public static XtTotLayout1895 XtTotLayout1895Data => XtTotArtOk1895() ? _xtTotLayout1895 : null;
        static XtTotKind1895 XtTotKind1895Of(int kind) => kind == 0 ? _xtTotLayout1895.warrior : _xtTotLayout1895.earthshaker;
        static XtTotAnim1895 XtTotAtk1895(int kind) { var a = XtTotKind1895Of(kind).anims; return kind == 0 ? a.chop : a.stomp; }
        static int XtTotLen1895(XtTotAnim1895 a) => a.frames[1] - a.frames[0] + 1;
        /// <summary>Index (inside the attack clip) of the frame that must be on screen when the damage lands.</summary>
        public static int XtTotImpactIdx1895(int kind)
        {
            if (!XtTotArtOk1895()) return 0; var a = XtTotAtk1895(kind); int n = XtTotLen1895(a);
            int idx = a.impact_frame > 0 ? a.impact_frame - a.frames[0] : a.impact_index_in_clip > 0 ? a.impact_index_in_clip : (kind == 0 && HellordTuning.I != null ? HellordTuning.I.xtHwChopImpactIdx1895 : 0);
            return Mathf.Clamp(idx, 0, n - 1);
        }
        /// <summary>How long before the damage tick the attack clip starts (impact index / fps).</summary>
        public static float XtTotLead1895(int kind) => XtTotArtOk1895() ? XtTotImpactIdx1895(kind) / (float)_xtTotLayout1895.fps : 0f;

        // ---- per-totem animation state lives on XtTotem1853 (atkStart / atkOn / flip); crumble ghosts after despawn ----
        class XtTotGhost1895 { public Vector2 p; public int kind; public float t; public bool flip; }
        readonly List<XtTotGhost1895> _xtTotGhosts1895 = new List<XtTotGhost1895>();
        readonly List<SpriteRenderer> _xtTotSr1895 = new List<SpriteRenderer>();
        Transform _xtTotRoot1895; int _xtTotUsed1895;
        // probes (playtests)
        public static int XtTotArtDraws1895, XtTotCrumbleDraws1895, XtHwHitFrame1895 = -1, XtEsHitFrame1895 = -1, XtTotLastFrame1895 = -1;
        public static int XtHwChopAnims1895, XtEsStompAnims1895;

        /// <summary>Atlas frame for a living totem at its own clock.</summary>
        int XtTotFrame1895(XtTotem1853 o)
        {
            var d = XtTotKind1895Of(o.kind); float fps = _xtTotLayout1895.fps; var atk = XtTotAtk1895(o.kind);
            if (o.atkOn1895 && o.t >= o.atkStart1895)
            {
                int i = Mathf.FloorToInt((o.t - o.atkStart1895) * fps + 1e-4f);
                if (o.kind == 0)
                {
                    // t1942u: play the 6-frame directional row (S27 E33 N39 W45). Diagonals use the E/W body.
                    if (i < XtDirSlash1930.BodyClipLen)
                    {
                        int dir = ((o.dir1930 % 8) + 8) % 8;
                        return XtDirSlash1930.BodyClipStart(XtDirSlash1930.Rows[dir].bodyDir) + i;
                    }
                }
                else if (i < XtTotLen1895(atk)) return atk.frames[0] + i;
            }
            int nr = XtTotLen1895(d.anims.rise); int ri = Mathf.FloorToInt(o.t * fps + 1e-4f);
            if (ri < nr) return d.anims.rise.frames[0] + ri;
            int ni = XtTotLen1895(d.anims.idle); float ti = o.t - nr / fps;
            return d.anims.idle.frames[0] + (Mathf.FloorToInt(ti * fps + 1e-4f) % ni);
        }

        /// <summary>Called once per totem per frame before the damage-tick check: starts the attack clip lead s before the tick.
        /// The warrior only swings when a target is already in reach (and faces it); the earthshaker always stomps.</summary>
        void XtTotAtkClock1895(XtTotem1853 o)
        {
            if (!XtTotArtOk1895()) return; float st = o.next - XtTotLead1895(o.kind);
            if (o.t + 1e-5f < st || o.atkStart1895 >= st - 1e-5f) return;
            o.atkStart1895 = st;
            if (o.kind == 1) { o.atkOn1895 = true; XtEsStompAnims1895++; return; }
            Enemy best = XtHwTarget1895(o); o.atkOn1895 = best != null;
            if (best != null)
            {
                // t1942u: face the enemy with the directional row; W is baked, so flipX stays off. Spawn the v5i.3 SlashHeavy here so it follows the swing (seed matches the tick: hits+1).
                var g = XtDirSlash1930.SolvePath((best.pos - o.p) * 16f, o.hitR * 16f, XtSq1838);
                o.dir1930 = g.dir;
                o.flip1895 = false;
                XtHwChopAnims1895++;
                if (XtTotFx5i1930())
                {
                    var rc = XtDirSlash1930.SlashRectHeavy(g, o.hitR * 16f);
                    XtSeed1907(XtHAdd1838("XTFX5i_TotemSlashHeavy", o.p, XtRcF1907(rc.x, rc.y, rc.z, rc.w),
                        g.behind ? XtTB : XtTO, g.life,
                        h => new[] { ZP.F("_Radius", o.hitR * 16f), ZP.F("_Mode", 7f), ZP.V4("_Hit", g.Hit), ZP.V4("_PathA", g.PathA), ZP.V4("_PathB", g.PathB),
                                     ZP.V4("_PathC", g.PathC), ZP.V4("_PathD", g.PathD), ZP.V4("_PathK", g.PathK), ZP.V4("_ArcT", g.ArcT) }),
                        Mathf.Repeat(o.seed + (o.hits + 1) * 0.618f, 1f));
                }
            }
        }
        Enemy XtHwTarget1895(XtTotem1853 o)
        {
            float r = o.hitR + 0.3f; Query(o.p, r + 1.5f, _xtTq1853, true); Enemy best = null; float bd = float.MaxValue;
            foreach (int ei in _xtTq1853) { var e = _en[ei]; if (!XtOk1838(e)) continue; float dd = (e.pos - o.p).magnitude; if (dd > r + e.radius) continue; if (dd < bd) { bd = dd; best = e; } }
            return best;
        }

        SpriteRenderer XtTotSr1895()
        {
            if (_xtTotRoot1895 == null) { _xtTotRoot1895 = new GameObject("XtTotems1895").transform; _xtTotSr1895.Clear(); }
            if (_xtTotUsed1895 >= _xtTotSr1895.Count) _xtTotSr1895.Add(NewSR("xtTotem1895_" + _xtTotSr1895.Count, _xtTotRoot1895, null, 0));
            var sr = _xtTotSr1895[_xtTotUsed1895++]; if (!sr.gameObject.activeSelf) sr.gameObject.SetActive(true); return sr;
        }
        void XtTotPut1895(Vector2 p, int kind, int frame, bool flip)
        {
            var spr = _xtTotSpr1895[kind]; if (frame < 0 || frame >= spr.Length) return;
            var sr = XtTotSr1895(); sr.sprite = spr[frame]; sr.flipX = flip; sr.color = Color.white;
            sr.transform.position = new Vector3(Snap(p.x), Snap(p.y), 0f); sr.sortingOrder = YSort(p.y); sr.spriteSortPoint = SpriteSortPoint.Pivot;
            XtTotLastFrame1895 = frame;
        }
        /// <summary>Begin / end of the per-frame sprite pass (UpdateXtTotems1853 calls Begin before its loop and End after it).</summary>
        void XtTotArtBegin1895() { _xtTotUsed1895 = 0; }
        void XtTotArtEnd1895(float dt)
        {
            if (XtTotArtOk1895())
            {
                float fps = _xtTotLayout1895.fps;
                for (int i = _xtTotGhosts1895.Count - 1; i >= 0; i--)
                {
                    var g = _xtTotGhosts1895[i]; g.t += dt; var c = XtTotKind1895Of(g.kind).anims.crumble; int n = XtTotLen1895(c);
                    int f = Mathf.FloorToInt(g.t * fps + 1e-4f);
                    float hold = HellordTuning.I != null ? HellordTuning.I.xtTotemRubbleHoldS1895 : 0.2f;
                    if (g.t >= n / fps + hold) { _xtTotGhosts1895.RemoveAt(i); continue; }
                    XtTotPut1895(g.p, g.kind, c.frames[0] + Mathf.Min(f, n - 1), g.flip); XtTotCrumbleDraws1895++;
                }
            }
            for (int i = _xtTotUsed1895; i < _xtTotSr1895.Count; i++) if (_xtTotSr1895[i] != null && _xtTotSr1895[i].gameObject.activeSelf) _xtTotSr1895[i].gameObject.SetActive(false);
        }
        void XtTotDrawBody1895(XtTotem1853 o) { XtTotPut1895(o.p, o.kind, XtTotFrame1895(o), o.kind == 0 && o.flip1895); XtTotArtDraws1895++; }
        void XtTotCrumble1895(XtTotem1853 o) { if (XtTotArtOk1895()) _xtTotGhosts1895.Add(new XtTotGhost1895 { p = o.p, kind = o.kind, t = 0f, flip = o.kind == 0 && o.flip1895 }); }
        void XtTotArtClear1895()
        {
            _xtTotGhosts1895.Clear(); _xtTotUsed1895 = 0;
            foreach (var sr in _xtTotSr1895) if (sr != null && sr.gameObject.activeSelf) sr.gameObject.SetActive(false);
        }
    }
}
