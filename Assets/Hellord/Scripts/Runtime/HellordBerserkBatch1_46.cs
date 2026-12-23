using UnityEngine;

// HM-46: Berserk-style Batch 1 v1 core enemies (Imp, Shambler/Ghoul, Brute, Wraith/Elite, Archer).
// The 5 core sheets now carry the Berserk v1 art (24 frames: walk S/E/N/W 0-15, gore death 16-23).
// The old cartoon override strips (PixelLab Enemies/*_{hit,death,corpse}_*_pl.png incl. the *_var1/_var2/_k1.._k7 recolours,
// the Hellord Art Enemies/*_{stagger,death,corpse}_*.png collapses, and the enemy_attacks/* cartoon attack rows) would swap the
// old art back in on hit / attack / death, so every core body skips them and stays on its own Berserk sheet from spawn to gore death.
// Bodies that are NOT the core sheets keep their own art untouched: the t1994 demon-variant bodies (enemy_variants/*), the
// own-sheet demons (variant 3/4, mortar m53), Floor 5-10 converted demons, bosses and nests.
namespace Hellord
{
    public partial class HellordGame
    {
        /// <summary>True when this enemy wears one of the 5 Berserk core bodies (base sheet or a code recolour of it).</summary>
        bool BerserkCore46(Enemy e)
        {
            if (e == null || e.boss || e.nest || e.frames == null) return false;
            if (e.variant >= 3 || e.m53 > 0) return false;
            if (e.bp5 != 0 || e.mc6 != 0 || e.bo7 != 0 || e.nb8 != 0 || e.jh9 != 0 || e.sh10 != 0) return false; // floor-specific demons
            if (DvKey1994(e) != null) return false; // t1994 own-body demon variants
            if (e.k49 == 8) return true; // Archer
            if (e.k49 >= 1 && e.k49 <= 7) return true; // range-kit recolours of the core sheets (only reached when the v2 bodies are off)
            return e.type == EType.Imp || e.type == EType.Ghoul || e.type == EType.Brute || e.type == EType.Elite;
        }
    }
}
