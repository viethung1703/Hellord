using UnityEngine;

// t2346u (VH Dec 22 2026: "good can apply these doors"): approved Pass 24 modular 3D door kit on all 6 floors.
// One doorway = 3 sprite layers, drawn in the mock-up order  L1 gate  ->  L0 frame  ->  L2 crest :
//   L1  ModularDoors/door_gate_<side>_closed | _open   shared wrought-iron gate (closed while the room is locked, open when cleared)
//   L0  ModularDoors/door_frame_<side>               shared neutral slate stone arch (never tinted)
//   L2  ModularDoors/door_crest_<floor>_<side>       per-floor crest, picked by theme slot (0..5)
// Art: Resources/HellordArt/ModularDoors. Placement: the kit layout's door top-left, plus the Pass 24 side offsets
// (W +3 px, E -2 px; W/E sprites are 82 px tall instead of the old 79). Missing art = the old kit door, unchanged.
namespace Hellord
{
    public partial class HellordGame
    {
        public static bool ModularDoors2246 = true; // false = old per-theme kit doors
        static readonly string[] ModSide2246 = { "n", "e", "s", "w" };
        // theme slot 0..5 -> crest name
        static readonly string[] ModCrest2246 = { "f1", "f2", "f3", "f4", "f5", "mirror", "oil", "naihe", "yama", "samsara" };

        /// <summary>True when all 4 sides of shared modular door frame/gate + this floor slot's crest exist.</summary>
        public static bool HasModularDoorsForSlot2246(int slot)
        {
            if (!ModularDoors2246 || slot < 0 || slot >= ModCrest2246.Length) return false;
            string crestKey = ModCrest2246[slot];
            for (int i = 0; i < 4; i++)
            {
                string s = ModSide2246[i];
                if (!HellordRoom.HasArt2173(ModDir2246 + "door_frame_" + s)) return false;
                if (!HellordRoom.HasArt2173(ModDir2246 + "door_gate_" + s + "_closed")) return false;
                if (!HellordRoom.HasArt2173(ModDir2246 + "door_gate_" + s + "_open")) return false;
                if (!HellordRoom.HasArt2173(ModDir2246 + "door_crest_" + crestKey + "_" + s)) return false;
            }
            return true;
        }
        const string ModDir2246 = "ModularDoors/";

        static Sprite ModSprite2246(string n) => HellordRoom.HasArt2173(ModDir2246 + n) ? HellordRoom.Single(ModDir2246 + n) : null;

        /// <summary>Top-left offset (room px) of the Pass 24 door versus the old kit door anchor in the layout json.</summary>
        static Vector2 ModOffset2246(int dir) => dir == 3 ? new Vector2(3, 0) : dir == 1 ? new Vector2(-2, 0) : Vector2.zero;

        bool ModularDoor2246(FDoor fd, OxKitDoor2155 kd, int slot)
        {
            if (!ModularDoors2246 || fd.dir < 0 || fd.dir > 3) return false;
            string s = ModSide2246[fd.dir];
            var frame = ModSprite2246("door_frame_" + s);
            var closed = ModSprite2246("door_gate_" + s + "_closed");
            var open = ModSprite2246("door_gate_" + s + "_open");
            var crest = ModSprite2246("door_crest_" + ModCrest2246[Mathf.Clamp(slot, 0, ModCrest2246.Length - 1)] + "_" + s);
            if (!frame || !closed || !open || !crest) return false;
            int ord = HellordRoom.BaseOrder + 300; // old kit door order: above the wall border (+250)
            var tl = new Vector2(kd.x, kd.y) + ModOffset2246(fd.dir);
            fd.kitClosed = closed; fd.kitOpen = open;
            fd.sr = FloorSR("moddoor_gate_" + s, closed, tl, ord);
            var fr = FloorSR("moddoor_frame_" + s, frame, tl, ord + 1);
            var cr = FloorSR("moddoor_crest_" + s, crest, tl, ord + 2);
            fr.transform.SetParent(fd.sr.transform, true); cr.transform.SetParent(fd.sr.transform, true);
            return true;
        }
    }
}
