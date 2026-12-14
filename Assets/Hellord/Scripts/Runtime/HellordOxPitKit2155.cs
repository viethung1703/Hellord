using System.Collections.Generic;
using UnityEngine;

// t2155 (VH approved STEP 20 Ox Pit room art, Dec 11 2026): every Ox Pit fight / start room uses the hand-made room kit
// (Resources/HellordArt/OxPitKit, layout in OxPitKit/oxpit_kit_layout.json) instead of the baked v26 base + low walls.
// Room = the full 720x376 art canvas (old 640x368 room + 40 px left/right, 8 px top padding), so the camera bounds are the
// whole art and the closed outer edges are reachable. Walkable floor = the kit's floor trapezoid (layout floorPoly):
// rect clamp from the room data (wallN 90, wallS 37, wallSide 91) plus the sloped side walls in ClampToRoom.
// Doors / torches / flames / torch lights come from the layout json. Camera background = the padding colour #181425.
//
// t2173 (VH Dec 14 2026: "the new room look good, we need to remake other this way"): the Ox Pit-only kit code is now ONE
// shared, theme-keyed room-kit system (class OxPitKit2155 kept as the name so every call site stays). A kit per theme slot
// (0 Ox Pit, 1 Frozen, 2 Burning, 3 Mortar) = Resources/HellordArt/<Folder>/ with <prefix>_kit_layout.json (same keys as the
// Ox Pit json), <folder>/<prefix>_door_[type_]<side>_closed|open and <folder>/<prefix>_torch_<n>. Optional json keys:
// "bg" (#RRGGBB camera background, default #181425) and "torchFx" ("flame" = the current OxPitTorchFlame, default; "cold" =
// the same flame + glow + torch lights recoloured cyan/white at load, no new FX art).
// A theme uses its kit only when its tuning switch is on AND the kit art is complete (layout, room data, floorPoly, floor,
// wall and the 8 plain door sprites). Otherwise it keeps today's rooms. Missing or broken art never throws.
namespace Hellord
{
    [System.Serializable] public class OxKitDoor2155 { public string side; public int x, y; }
    [System.Serializable] public class OxKitTorch2155 { public string n; public int d, x, y, ax, ay; public float seed; public int w, h; /* t2159: sprite size from the STEP 22/22-B json */ }
    [System.Serializable] public class OxKitLight2155 { public int t; public float dx, dy; }
    [System.Serializable] public class OxKitLayout2155
    {
        public string wall, floor; public int[] floorPoly; public OxKitDoor2155[] doors; public OxKitTorch2155[] torches; public OxKitLight2155[] lights;
        public float flameUpPx = 6, glowUpPx = 7, flameScale = 1; /* t2164: flame sprite scale (0.7 = shorter flame in the coal bed) */ public RoomData room;
        public string bg, torchFx; /* t2173 optional: camera background "#RRGGBB" (empty = #181425); torch FX style "" / "flame" (default) or "cold" */
    }

    /// <summary>t2173: one theme's room kit (folder, file prefix, layout json, room name used as the loaded room's name).</summary>
    public class RoomKit2173
    {
        public int slot; public string folder, prefix, layoutName, roomName;
        public string LayoutPath => "HellordArt/" + folder + "/" + layoutName;
        public string Prefix => folder + "/" + prefix + "_";
        internal OxKitLayout2155 layout; internal bool loaded, avail; internal Color bg = OxPitKit2155.Bg;
    }

    public static class OxPitKit2155
    {
        public const string Room = "oxpit_kit_720x376";
        public static readonly Color32 Bg = new Color32(0x18, 0x14, 0x25, 255); // the art's padding colour
        static readonly Color32 BgOld = new Color32(14, 6, 9, 255);

        // ---- t2173 kit registry (theme slot -> kit) ----
        static readonly RoomKit2173[] Kits =
        {
            new RoomKit2173 { slot = 0, folder = "OxPitKit", prefix = "oxpit", layoutName = "oxpit_kit_layout", roomName = Room },
            new RoomKit2173 { slot = 1, folder = "FrozenKit", prefix = "frozen", layoutName = "frozen_kit_layout", roomName = "frozen_kit_720x376" },
            new RoomKit2173 { slot = 2, folder = "BurningKit", prefix = "burning", layoutName = "burning_kit_layout", roomName = "burning_kit_720x376" },
            new RoomKit2173 { slot = 3, folder = "MortarKit", prefix = "mortar", layoutName = "mortar_kit_layout", roomName = "mortar_kit_720x376" },
        };
        static readonly string[] Sides = { "n", "e", "s", "w" };
        /// <summary>The kit a loaded room name belongs to, or null for a normal room.</summary>
        public static RoomKit2173 KitOf(string roomName) { if (string.IsNullOrEmpty(roomName)) return null; foreach (var k in Kits) if (k.roomName == roomName) return k; return null; }
        public static RoomKit2173 ForSlot(int slot) => slot >= 0 && slot < Kits.Length ? Kits[slot] : null;
        /// <summary>t2173: theme slot of the floor being loaded (set by LoadRoom): 0 Ox Pit, 1 Frozen, 2 Burning, 3 Mortar.</summary>
        public static int LoadSlot;
        /// <summary>Kit of the room being loaded / drawn (layers are built inside HellordRoom.Load, before the game knows the room).</summary>
        static RoomKit2173 _loading;
        /// <summary>Kit of the room the game is in (null = normal room). Set by the game after every room load.</summary>
        public static RoomKit2173 Current;

        static bool SwitchOn(int slot)
        {
            var T = HellordTuning.I;
            switch (slot) { case 0: return T.oxPitRoomKit2155; case 1: return T.frozenRoomKit2173; case 2: return T.burningRoomKit2173; case 3: return T.mortarRoomKit2173; }
            return false;
        }
        /// <summary>The kit this theme slot plays with, or null (switch off or kit art missing) = today's rooms.</summary>
        public static RoomKit2173 ActiveFor(int slot) { var k = ForSlot(slot); return k != null && SwitchOn(slot) && AvailableKit(k) ? k : null; }

        static void LoadKit(RoomKit2173 k)
        {
            if (k.loaded) return; k.loaded = true;
            try
            {
                var ta = Resources.Load<TextAsset>(k.LayoutPath);
                if (ta == null) { if (k.slot == 0) Debug.LogWarning("[Hellord] t2155 missing OxPitKit/oxpit_kit_layout"); return; } // other kits: no art yet = silent fallback
                k.layout = JsonUtility.FromJson<OxKitLayout2155>(ta.text);
            }
            catch (System.Exception e) { k.layout = null; Debug.LogWarning("[Hellord] t2173 room kit " + k.folder + " layout could not be read: " + e.Message); }
        }
        /// <summary>Kit art complete? Layout + room data + floorPoly + floor + wall + the 8 plain door sprites (closed/open x 4 sides).</summary>
        public static bool AvailableKit(RoomKit2173 k)
        {
            if (k == null) return false; LoadKit(k); if (k.avail) return true;
            var l = k.layout; if (l == null || l.room == null || l.room.w <= 0 || l.room.h <= 0 || l.floorPoly == null || l.floorPoly.Length < 8) return false;
            if (string.IsNullOrEmpty(l.floor) || string.IsNullOrEmpty(l.wall) || !HellordRoom.HasArt2173(l.floor) || !HellordRoom.HasArt2173(l.wall)) return false;
            foreach (var s in Sides) if (!HellordRoom.HasArt2173(k.Prefix + "door_" + s + "_closed") || !HellordRoom.HasArt2173(k.Prefix + "door_" + s + "_open")) return false;
            if (!string.IsNullOrEmpty(l.bg) && ColorUtility.TryParseHtmlString(l.bg.StartsWith("#") ? l.bg : "#" + l.bg, out var c)) k.bg = c;
            return k.avail = true;
        }

        // ---- layout of a kit (Ox Pit names kept) ----
        static OxKitLayout2155 LayoutOf(RoomKit2173 k) { if (k == null) return null; LoadKit(k); return k.layout; }
        /// <summary>Ox Pit layout (t2155 callers / tests).</summary>
        public static OxKitLayout2155 L => LayoutOf(Kits[0]);
        /// <summary>Layout of the kit room being loaded or drawn.</summary>
        static OxKitLayout2155 LL => LayoutOf(_loading ?? Current ?? Kits[0]);
        public static bool IsKit(string roomName) => KitOf(roomName) != null;
        public static bool Available => AvailableKit(Kits[0]);
        /// <summary>Room data for a kit room (layout json "room"); a fresh copy because LoadRoom callers may edit it.</summary>
        public static RoomData Data(string roomName) { var l = LayoutOf(KitOf(roomName)); return l != null && l.room != null ? JsonUtility.FromJson<RoomData>(JsonUtility.ToJson(l.room)) : null; }
        public static RoomData Data() => Data(Room);
        /// <summary>HellordRoom.Load: remember which kit (if any) this room name is, so its layers come from that kit.</summary>
        public static void BeginLoad(string roomName) { _loading = KitOf(roomName); }
        // floorPoly = TL, TR, BR, BL (room px). Floor edge x at row y along the sloped side walls.
        public static float EdgeL(float y) { var p = LL.floorPoly; return Mathf.Lerp(p[0], p[6], Mathf.InverseLerp(p[1], p[7], y)); }
        public static float EdgeR(float y) { var p = LL.floorPoly; return Mathf.Lerp(p[2], p[4], Mathf.InverseLerp(p[3], p[5], y)); }
        /// <summary>Walkable floor area in world units^2 (trapezoid).</summary>
        public static float AreaU2() { var p = LL.floorPoly; float top = p[2] - p[0], bot = p[4] - p[6], h = p[7] - p[1]; return (top + bot) * 0.5f * h / 256f; }
        public static Color CamBg(bool kit) => kit && Current != null ? Current.bg : (Color)BgOld;

        /// <summary>Static layers: floor (opaque) at BaseOrder, wall border (transparent over the floor) above it.
        /// Both stay under the grade quad and the room lights, so the whole room, the south wall band included, keeps the room darkness.
        /// No floor tint / recolour: the kit art is drawn with its own approved colours.</summary>
        public static void BuildLayers(HellordRoom r)
        {
            var k = _loading ?? Current; var l = LayoutOf(k); if (l == null) return;
            Layer(r, "kit_floor", l.floor, HellordRoom.BaseOrder);
            Layer(r, "kit_wall", l.wall, HellordRoom.BaseOrder + 250);
        }
        static void Layer(HellordRoom r, string n, string tex, int order)
        {
            var s = HellordRoom.Single(tex); if (!s) return;
            var go = new GameObject(n); go.transform.SetParent(r.Root, false); go.transform.position = HellordRoom.Px(0, 0);
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = s; sr.sortingOrder = order;
        }

        // ---- torch FX styles ----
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
        /// <summary>t2173: torch FX for a kit style. "" / "flame" = the current OxPitTorchFlame (unchanged objects). "cold" = the same
        /// flame sheet, glow and torch light recoloured cyan/white at load (runtime copies, no new FX art). Unknown style = default flame.</summary>
        public static void FlameAssetsFor(string style, out Sprite flame, out Material flameMat, out Sprite glow, out Material glowMat, out bool cold)
        {
            FlameAssets(out flame, out flameMat, out glow, out glowMat); cold = false;
            if (string.IsNullOrEmpty(style) || style == "flame") return;
            if (style != "cold") { Debug.LogWarning("[Hellord] t2173 unknown torchFx '" + style + "', using the default flame"); return; }
            cold = true;
            if (_coldFlame == null && flame) _coldFlame = ColdCopy(flame, true);
            if (_coldGlow == null && glow) _coldGlow = ColdCopy(glow, false);
            if (_coldFlame) flame = _coldFlame;
            if (_coldGlow) glow = _coldGlow;
        }
        static Sprite _coldFlame, _coldGlow, _coldSrc;
        public static Sprite ColdSrcGlow(Sprite warm) { if (_coldSrc == null && warm) _coldSrc = ColdCopy(warm, false); return _coldSrc ? _coldSrc : warm; }
        // cold palette (Frozen braziers): dark #0099db, mid #2ce8f5, light #c0cbdc, core #ffffff, by the warm pixel's brightness
        static readonly Color32[] ColdPal = { new Color32(0x00, 0x99, 0xdb, 255), new Color32(0x2c, 0xe8, 0xf5, 255), new Color32(0xc0, 0xcb, 0xdc, 255), new Color32(0xff, 0xff, 0xff, 255) };
        static Sprite ColdCopy(Sprite src, bool flameSheet)
        {
            try
            {
                var st = src.texture; var rt = RenderTexture.GetTemporary(st.width, st.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                var prev = RenderTexture.active; Graphics.Blit(st, rt); RenderTexture.active = rt;
                var t = new Texture2D(st.width, st.height, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, st.width, st.height), 0, 0); RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
                var px = t.GetPixels32();
                for (int i = 0; i < px.Length; i++)
                {
                    var p = px[i]; if (p.a == 0 && flameSheet) continue;
                    float lum = (0.299f * p.r + 0.587f * p.g + 0.114f * p.b) / 255f;
                    var c = ColdPal[lum < 0.45f ? 0 : lum < 0.65f ? 1 : lum < 0.85f ? 2 : 3];
                    px[i] = new Color32(c.r, c.g, c.b, p.a);
                }
                t.SetPixels32(px); t.Apply(false, false); t.filterMode = st.filterMode; t.wrapMode = TextureWrapMode.Clamp; t.name = st.name + "_cold2173";
                var rect = src.rect; var piv = new Vector2(src.pivot.x / rect.width, src.pivot.y / rect.height);
                var s = Sprite.Create(t, rect, piv, src.pixelsPerUnit, 0, SpriteMeshType.FullRect); s.name = src.name + "_cold2173"; return s;
            }
            catch (System.Exception e) { Debug.LogWarning("[Hellord] t2173 cold torch FX copy failed, using the default flame: " + e.Message); return null; }
        }
    }

    public partial class HellordGame
    {
        /// <summary>t2173: theme slot whose look this floor uses: 0 Ox Pit, 1 Frozen, 2 Burning, 3 Mortar.</summary>
        int KitSlot2173 => !floorMode ? 0 : Mortar52 ? 3 : Mathf.Clamp(ThemeSlot53, 0, 3);
        /// <summary>t2155/t2173: this floor's theme has its room kit switched on and its kit art complete.</summary>
        bool KitOn2155 => floorMode && OxPitKit2155.ActiveFor(KitSlot2173) != null;
        bool KitRoom2155 => _room != null && OxPitKit2155.IsKit(_room.Name);
        RoomKit2173 KitCur2173 => OxPitKit2155.Current ?? OxPitKit2155.ForSlot(0);
        /// <summary>v26 fight/start art -> the kit room (boss arena, shrine and secret rooms keep their own art).</summary>
        string KitArt2155(string art) { var k = KitOn2155 ? OxPitKit2155.ActiveFor(KitSlot2173) : null; return k != null && art != null && art.StartsWith("v26_") && art != ClipRoom ? k.roomName : art; }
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
            var K = KitCur2173; var L = K != null ? K.layout : null; if (L == null || L.doors == null) return false;
            OxKitDoor2155 kd = null; foreach (var d in L.doors) if (d.side == KitSide2155[fd.dir]) kd = d; if (kd == null) return false;
            string pre = K.Prefix + "door_" + KitDoorType2155(fd) + KitSide2155[fd.dir];
            var cl = HellordRoom.HasArt2173(pre + "_closed") ? HellordRoom.Single(pre + "_closed") : null; var op = HellordRoom.HasArt2173(pre + "_open") ? HellordRoom.Single(pre + "_open") : null;
            if (!cl || !op) { pre = K.Prefix + "door_" + KitSide2155[fd.dir]; cl = HellordRoom.Single(pre + "_closed"); op = HellordRoom.Single(pre + "_open"); } // t2173: a missing type door uses the plain kit door of that side
            if (!cl || !op) return false;
            fd.kitClosed = cl; fd.kitOpen = op;
            fd.sr = FloorSR("kitdoor_" + KitSide2155[fd.dir], cl, new Vector2(kd.x, kd.y), HellordRoom.BaseOrder + 300);
            return true;
        }
        /// <summary>Wall torches flank every real (non-secret) door: torch sprite, HFX flame + glow, and the game-light sources tuned in t2106.</summary>
        void KitTorches2155()
        {
            var K = KitCur2173; var L = K != null ? K.layout : null; if (L == null || L.torches == null) return;
            OxPitKit2155.FlameAssetsFor(L.torchFx, out var flame, out var flameMat, out var glow, out var glowMat, out bool cold);
            var T = HellordTuning.I; bool[] side = new bool[4];
            foreach (var d in _doors) if (!d.secret) side[d.dir] = true;
            int baseOrd = HellordRoom.BaseOrder + 300;
            for (int i = 0; i < L.torches.Length; i++)
            {
                var t = L.torches[i]; if (t.d < 0 || t.d > 3 || !side[t.d]) continue;
                string tn = K.Prefix + "torch_" + t.n; if (!HellordRoom.HasArt2173(tn)) continue;
                var s = HellordRoom.Single(tn); if (!s) continue;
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
                    var mpb = new MaterialPropertyBlock(); fs.GetPropertyBlock(mpb); mpb.SetFloat("_Seed", t.seed); if (cold) mpb.SetTexture("_MainTex", flame.texture); /* t2173 cold style: the shader reads the sheet from the material */ fs.SetPropertyBlock(mpb);
                }
                if (L.lights != null) foreach (var c in L.lights) if (c.t == i)
                {
                    var lg = HellordRoom.SourceGlow46(sr.transform, fx + c.dx, fy - L.flameUpPx + c.dy, T.bossArenaFillRPx1021, T.bossArenaFillK1021, HellordRoom.LightOrder + 300 + i);
                    if (cold && lg && lg.sprite) { var cs = OxPitKit2155.ColdSrcGlow(lg.sprite); lg.sprite = cs; var mp = new MaterialPropertyBlock(); lg.GetPropertyBlock(mp); mp.SetTexture("_MainTex", cs.texture); lg.SetPropertyBlock(mp); }
                }
            }
        }
        void KitCamBg2155() { OxPitKit2155.Current = _room != null ? OxPitKit2155.KitOf(_room.Name) : null; var c = OxPitKit2155.CamBg(KitRoom2155); if (_cam) _cam.backgroundColor = c; if (_displayCam) _displayCam.backgroundColor = c; }
    }
}
