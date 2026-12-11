using UnityEngine;

// t2155 (VH approved STEP 20 Ox Pit room art, Dec 11 2026): every Ox Pit fight / start room uses the hand-made room kit
// (Resources/HellordArt/OxPitKit, layout in OxPitKit/oxpit_kit_layout.json) instead of the baked v26 base + low walls.
// Room = the full 720x376 art canvas (old 640x368 room + 40 px left/right, 8 px top padding), so the camera bounds are the
// whole art and the closed outer edges are reachable. Walkable floor = the kit's floor trapezoid (layout floorPoly):
// rect clamp from the room data (wallN 90, wallS 37, wallSide 91) plus the sloped side walls in ClampToRoom.
// Doors / torches / flames / torch lights come from the layout json. Camera background = the padding colour #181425.
namespace Hellord
{
    [System.Serializable] public class OxKitDoor2155 { public string side; public int x, y; }
    [System.Serializable] public class OxKitTorch2155 { public string n; public int d, x, y, ax, ay; public float seed; public int w, h; /* t2159: sprite size from the STEP 22/22-B json */ }
    [System.Serializable] public class OxKitLight2155 { public int t; public float dx, dy; }
    [System.Serializable] public class OxKitLayout2155
    {
        public string wall, floor; public int[] floorPoly; public OxKitDoor2155[] doors; public OxKitTorch2155[] torches; public OxKitLight2155[] lights;
        public float flameUpPx = 6, glowUpPx = 7, flameScale = 1; /* t2164: flame sprite scale (0.7 = shorter flame in the coal bed) */ public RoomData room;
    }

    public static class OxPitKit2155
    {
        public const string Room = "oxpit_kit_720x376";
        public static readonly Color32 Bg = new Color32(0x18, 0x14, 0x25, 255); // the art's padding colour
        static readonly Color32 BgOld = new Color32(14, 6, 9, 255);
        public static Color CamBg(bool kit) => kit ? (Color)Bg : (Color)BgOld;
        static OxKitLayout2155 _l;
        public static OxKitLayout2155 L
        {
            get
            {
                if (_l != null) return _l;
                var ta = Resources.Load<TextAsset>("HellordArt/OxPitKit/oxpit_kit_layout");
                if (ta == null) { Debug.LogWarning("[Hellord] t2155 missing OxPitKit/oxpit_kit_layout"); return null; }
                return _l = JsonUtility.FromJson<OxKitLayout2155>(ta.text);
            }
        }
        public static bool IsKit(string roomName) => roomName == Room;
        public static bool Available => L != null && L.room != null && L.room.w > 0 && L.floorPoly != null && L.floorPoly.Length >= 8;
        /// <summary>Room data for the kit room (layout json "room"); a fresh copy because LoadRoom callers may edit it.</summary>
        public static RoomData Data() => L != null && L.room != null ? JsonUtility.FromJson<RoomData>(JsonUtility.ToJson(L.room)) : null;
        // floorPoly = TL, TR, BR, BL (room px). Floor edge x at row y along the sloped side walls.
        public static float EdgeL(float y) { var p = L.floorPoly; return Mathf.Lerp(p[0], p[6], Mathf.InverseLerp(p[1], p[7], y)); }
        public static float EdgeR(float y) { var p = L.floorPoly; return Mathf.Lerp(p[2], p[4], Mathf.InverseLerp(p[3], p[5], y)); }
        /// <summary>Walkable floor area in world units^2 (trapezoid).</summary>
        public static float AreaU2() { var p = L.floorPoly; float top = p[2] - p[0], bot = p[4] - p[6], h = p[7] - p[1]; return (top + bot) * 0.5f * h / 256f; }

        /// <summary>Static layers: v7 floor (opaque, VH's approved floor) at BaseOrder, wall border (transparent over the floor) above it.
        /// Both stay under the grade quad and the room lights, so the whole room, the south wall band included, keeps the room darkness.
        /// No floor tint / recolour: the kit art is drawn with its own approved colours.</summary>
        public static void BuildLayers(HellordRoom r)
        {
            var l = L; if (l == null) return;
            Layer(r, "kit_floor", l.floor, HellordRoom.BaseOrder);
            Layer(r, "kit_wall", l.wall, HellordRoom.BaseOrder + 250);
        }
        static void Layer(HellordRoom r, string n, string tex, int order)
        {
            var s = HellordRoom.Single(tex); if (!s) return;
            var go = new GameObject(n); go.transform.SetParent(r.Root, false); go.transform.position = HellordRoom.Px(0, 0);
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = s; sr.sortingOrder = order;
        }
        // torch flame (HFX OxPitTorchFlame shader + OTF sheet) and its soft glow
        static Sprite _flame, _glow; static Material _flameMat, _glowMat; static bool _fxTried;
        public static void FlameAssets(out Sprite flame, out Material flameMat, out Sprite glow, out Material glowMat)
        {
            if (!_fxTried)
            {
                _fxTried = true;
                _flameMat = Resources.Load<Material>("OxPitTorchFlame/Materials/OTF_TorchFlame");
                _glowMat = Resources.Load<Material>("OxPitTorchFlame/Materials/OTF_TorchGlow");
                foreach (var s in Resources.LoadAll<Sprite>("OxPitTorchFlame/Textures/OTF_Flame_Sheet")) if (s.name == "OTF_Flame_Sheet_0") _flame = s;
                if (_flame == null) { var t = Resources.Load<Texture2D>("OxPitTorchFlame/Textures/OTF_Flame_Sheet"); if (t) _flame = Sprite.Create(t, new Rect(0, 0, 16, 24), new Vector2(0.5f, 0f), HArt.PPU, 0, SpriteMeshType.FullRect); }
                _glow = Resources.Load<Sprite>("OxPitTorchFlame/Textures/OTF_Glow");
                if (_flameMat && _flameMat.shader && !_flameMat.shader.isSupported) Debug.LogWarning("[Hellord] t2155 torch flame shader not supported");
                Debug.Log("[Hellord] t2155 torch fx flame " + (_flame ? "ok" : "MISSING") + " mat " + (_flameMat ? _flameMat.shader.name : "MISSING") + " glow " + (_glow && _glowMat ? "ok" : "MISSING"));
            }
            flame = _flame; flameMat = _flameMat; glow = _glow; glowMat = _glowMat;
        }
    }

    public partial class HellordGame
    {
        /// <summary>t2155: Ox Pit (theme 0, not the Mortar torture skin) rooms use the room kit.</summary>
        bool KitOn2155 => HellordTuning.I.oxPitRoomKit2155 && floorMode && Theme == 0 && !Mortar52 && OxPitKit2155.Available;
        bool KitRoom2155 => _room != null && OxPitKit2155.IsKit(_room.Name);
        /// <summary>v26 fight/start art -> the kit room (boss arena, shrine and secret rooms keep their own art).</summary>
        string KitArt2155(string art) => KitOn2155 && art != null && art.StartsWith("v26_") && art != ClipRoom ? OxPitKit2155.Room : art;
        /// <summary>Called after a floor is generated: kit rooms have no v0.0.42 pit shapes (the pits are laid out for rectangular rooms).</summary>
        void KitAssignArt2155()
        {
            if (!KitOn2155) return;
            foreach (var r in floor) { var a = KitArt2155(r.art); if (a != r.art) { r.art = a; r.shape = 0; } }
        }
        bool KitInside2155(Vector2 p, float marginPx)
        {
            if (!KitRoom2155) return true; float x = p.x * HArt.PPU, y = -p.y * HArt.PPU;
            return x >= OxPitKit2155.EdgeL(y) + marginPx && x <= OxPitKit2155.EdgeR(y) - marginPx;
        }
        /// <summary>Sloped side walls: keep x inside the floor trapezoid at this row (after the rect clamp).</summary>
        void KitClamp2155(ref Vector2 p, float marginPx)
        {
            if (!KitRoom2155) return; float y = -p.y * HArt.PPU, l = OxPitKit2155.EdgeL(y) + marginPx, r = OxPitKit2155.EdgeR(y) - marginPx, x = p.x * HArt.PPU;
            x = l <= r ? Mathf.Clamp(x, l, r) : (l + r) * 0.5f; p.x = x / HArt.PPU;
        }
        Vector2 KitDoorPivot2155(int d)
        {
            var D = _room.D;
            switch (d) { case 0: return new Vector2(DoorX, D.wallN); case 2: return new Vector2(DoorX, D.h - D.wallS); case 1: return new Vector2(OxPitKit2155.EdgeR(DoorY), DoorY); default: return new Vector2(OxPitKit2155.EdgeL(DoorY), DoorY); }
        }
        Vector2 KitArrive2155(int d)
        {
            var D = _room.D;
            switch (d) { case 0: return new Vector2(DoorX, D.wallN + 20); case 2: return new Vector2(DoorX, D.h - D.wallS - 20); case 1: return new Vector2(OxPitKit2155.EdgeR(DoorY) - 20, DoorY); default: return new Vector2(OxPitKit2155.EdgeL(DoorY) + 20, DoorY); }
        }
        bool KitDoorPush2155(int dir, Vector2 hp, Vector2 mv)
        {
            float m = HeroMarginPx + 2;
            if (dir == 1) return mv.x > 0.5f && hp.x >= OxPitKit2155.EdgeR(hp.y) - m && Mathf.Abs(hp.y - DoorY) < DoorTol;
            return mv.x < -0.5f && hp.x <= OxPitKit2155.EdgeL(hp.y) + m && Mathf.Abs(hp.y - DoorY) < DoorTol;
        }
        static readonly string[] KitSide2155 = { "n", "e", "s", "w" };
        /// <summary>Door type art by destination (special_v2): boss / elite / shrine / curse / treasure, else the plain kit door.</summary>
        string KitDoorType2155(FDoor fd)
        {
            if (fd.boss) return "boss_";
            var t = fd.to >= 0 && fd.to < floor.Count ? floor[fd.to].type : RoomType.Survive;
            return t == RoomType.Elite ? "elite_" : t == RoomType.Shrine ? "shrine_" : t == RoomType.Curse ? "curse_" : t == RoomType.Treasure ? "treasure_" : "";
        }
        bool KitDoor2155(FDoor fd)
        {
            var L = OxPitKit2155.L; if (L == null || L.doors == null) return false;
            OxKitDoor2155 kd = null; foreach (var d in L.doors) if (d.side == KitSide2155[fd.dir]) kd = d; if (kd == null) return false;
            string pre = "OxPitKit/oxpit_door_" + KitDoorType2155(fd) + KitSide2155[fd.dir];
            var cl = HellordRoom.Single(pre + "_closed"); var op = HellordRoom.Single(pre + "_open"); if (!cl || !op) return false;
            fd.kitClosed = cl; fd.kitOpen = op;
            fd.sr = FloorSR("kitdoor_" + KitSide2155[fd.dir], cl, new Vector2(kd.x, kd.y), HellordRoom.BaseOrder + 300);
            return true;
        }
        /// <summary>Wall torches flank every real (non-secret) door: torch sprite, HFX flame + glow, and the game-light sources tuned in t2106.</summary>
        void KitTorches2155()
        {
            var L = OxPitKit2155.L; if (L == null || L.torches == null) return;
            OxPitKit2155.FlameAssets(out var flame, out var flameMat, out var glow, out var glowMat);
            var T = HellordTuning.I; bool[] side = new bool[4];
            foreach (var d in _doors) if (!d.secret) side[d.dir] = true;
            int baseOrd = HellordRoom.BaseOrder + 300;
            for (int i = 0; i < L.torches.Length; i++)
            {
                var t = L.torches[i]; if (t.d < 0 || t.d > 3 || !side[t.d]) continue;
                var s = HellordRoom.Single("OxPitKit/oxpit_torch_" + t.n); if (!s) continue;
                if (t.w > 0 && t.h > 0 && ((int)s.rect.width != t.w || (int)s.rect.height != t.h))
                    Debug.LogWarning("[Hellord] t2159 torch " + t.n + " sprite " + s.rect.width + "x" + s.rect.height + " but layout json says " + t.w + "x" + t.h);
                var sr = FloorSR("kittorch_" + t.n, s, new Vector2(t.x, t.y), baseOrd + 2); sr.spriteSortPoint = SpriteSortPoint.Pivot;
                Debug.Log("[Hellord] t2159 torch " + t.n + " at (" + t.x + "," + t.y + ") size " + s.rect.width + "x" + s.rect.height + " flame anchor (" + (t.x + t.ax) + "," + (t.y + t.ay) + ") order " + sr.sortingOrder);
                float fx = t.x + t.ax + 0.5f, fy = t.y + t.ay + 0.5f; // flame anchor pixel centre
                if (glow && glowMat)
                {
                    var gg = new GameObject("glow"); gg.transform.SetParent(sr.transform, false); gg.transform.position = HellordRoom.Px(fx, fy - L.glowUpPx);
                    var gs = gg.AddComponent<SpriteRenderer>(); gs.sprite = glow; gs.sharedMaterial = glowMat; gs.sortingOrder = baseOrd + 1;
                }
                if (flame && flameMat)
                {
                    var fg = new GameObject("flame"); fg.transform.SetParent(sr.transform, false); fg.transform.position = HellordRoom.Px(fx, fy); if (L.flameScale > 0.05f && L.flameScale != 1f) fg.transform.localScale = new Vector3(L.flameScale, L.flameScale, 1f);
                    var fs = fg.AddComponent<SpriteRenderer>(); fs.sprite = flame; fs.sharedMaterial = flameMat; fs.sortingOrder = baseOrd + 3;
                    var mpb = new MaterialPropertyBlock(); fs.GetPropertyBlock(mpb); mpb.SetFloat("_Seed", t.seed); fs.SetPropertyBlock(mpb);
                }
                if (L.lights != null) foreach (var c in L.lights) if (c.t == i)
                    HellordRoom.SourceGlow46(sr.transform, fx + c.dx, fy - L.flameUpPx + c.dy, T.bossArenaFillRPx1021, T.bossArenaFillK1021, HellordRoom.LightOrder + 300 + i);
            }
        }
        void KitCamBg2155() { var c = OxPitKit2155.CamBg(KitRoom2155); if (_cam) _cam.backgroundColor = c; if (_displayCam) _displayCam.backgroundColor = c; }
    }
}
