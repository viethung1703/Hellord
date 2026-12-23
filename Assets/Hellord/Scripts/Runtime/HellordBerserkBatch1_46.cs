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
            if (BerserkBatch2_46(e)) return true; // HM-46 Batch 2: Splitter, Split Child, Mortar Bloater, Frost Caster, Fire Wheel
            if (BerserkBatch3_46(e)) return true; // HM-46 Batch 3: Mortar Grinder Monk, Rice Ghost, and any body wearing the Hellcat / Calf / Herder Berserk sheets
            if (e.variant >= 3 || e.m53 > 0) return false;
            if (e.bp5 != 0 || e.mc6 != 0 || e.bo7 != 0 || e.nb8 != 0 || e.jh9 != 0 || e.sh10 != 0) return false; // floor-specific demons
            if (DvKey1994(e) != null) return false; // t1994 own-body demon variants
            if (e.k49 == 8) return true; // Archer
            if (e.k49 >= 1 && e.k49 <= 7) return true; // range-kit recolours of the core sheets (only reached when the v2 bodies are off)
            return e.type == EType.Imp || e.type == EType.Ghoul || e.type == EType.Brute || e.type == EType.Elite;
        }
    }

    // HM-46: Berserk Batch 2 (Splitter, Split Child, Bloater, Frost Caster, Fire Wheel) - same rule as the Batch 1 core bodies:
    // the 5 sheets carry the Berserk art (24 frames: walk S/E/N/W 0-15, gore death 16-23), so they stay on their own sheet from spawn to gore death.
    public partial class HellordGame
    {
        /// <summary>True when this enemy wears one of the 5 Berserk Batch 2 bodies.</summary>
        bool BerserkBatch2_46(Enemy e)
        {
            if (e == null || e.boss || e.nest) return false;
            if (e.bp5 != 0 || e.mc6 != 0 || e.bo7 != 0 || e.nb8 != 0 || e.jh9 != 0 || e.sh10 != 0) return false; // floor-specific demons
            if (e.m53 == 1) return true;                       // Mortar Bloater (enemy_bloater)
            if (e.m53 > 0) return false;                       // Rice Ghost / Grinder Monk: see BerserkBatch3_46
            if (e.variant == 3 || e.variant == 4) return true; // Frost Caster / Fire Wheel
            if (DvKey1994(e) != null) return false;            // t1994 own-body demon variants
            return e.type == EType.Splitter || e.type == EType.SplitChild;
        }
    }

    // HM-46: Berserk Batch 3 (Grinder Monk, Rice Ghost, Hellcat, Calf, Herder) - same rule as Batches 1/2:
    // the 5 sheets are 24-frame Berserk strips (walk S/E/N/W 0-15, gore death 16-23), so they stay on their own sheet from spawn to gore death.
    public partial class HellordGame
    {
        static Sprite[] _bz3Hellcat46, _bz3Calf46, _bz3Herder46;
        /// <summary>HM-46 Batch 3: Hellcat / Calf / Herder have no gameplay type yet; any enemy whose body frames ARE one of their Berserk sheets counts.</summary>
        static bool Bz3SheetBody46(Sprite[] fr)
        {
            if (fr == null || fr.Length < 24 || fr[0] == null) return false;
            if (_bz3Hellcat46 == null && !HArt.Missing("enemy_hellcat")) _bz3Hellcat46 = HArt.Sheet("enemy_hellcat");
            if (_bz3Calf46 == null && !HArt.Missing("enemy_calf")) _bz3Calf46 = HArt.Sheet("enemy_calf");
            if (_bz3Herder46 == null && !HArt.Missing("enemy_herder")) _bz3Herder46 = HArt.Sheet("enemy_herder");
            return fr == _bz3Hellcat46 || fr == _bz3Calf46 || fr == _bz3Herder46;
        }
        /// <summary>True when this enemy wears one of the Berserk Batch 3 bodies.</summary>
        bool BerserkBatch3_46(Enemy e)
        {
            if (e == null || e.boss || e.nest) return false;
            if (e.m53 == 2 || e.m53 == 3) return MortarArt49e.Berserk46((MortarKind49e)(e.m53 - 1)); // Rice Ghost / Grinder Monk
            if (e.bp5 != 0 || e.mc6 != 0 || e.bo7 != 0 || e.nb8 != 0 || e.jh9 != 0 || e.sh10 != 0) return false; // floor-specific demons
            return Bz3SheetBody46(e.frames);
        }
    }
}
