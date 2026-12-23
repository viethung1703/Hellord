using UnityEngine;

// HM-46: Berserk Batch 4 (Floor 5 Mire Leech + Lantern Siphon, Floor 6 Mirror Wraith + Bronze Censor, Floor 7 Oil Imp + Vat Brute).
// The 6 floor-demon sheets are now 24-frame horizontal Berserk strips: walk S/E/N/W = 0-15 (4 frames each), gore death = 16-23.
// The floor demons run their own update / death code (HellordFloor5/6/7*.cs), so this helper gives them the same directional walk
// (west is its own row, no flipX) and the same 8-frame gore death (12 fps) as the Batch 1-3 bodies.
namespace Hellord
{
    public partial class HellordGame
    {
        static bool Bz4Strip46(Sprite[] fr) => fr != null && fr.Length >= 24;

        /// <summary>Directional walk frame for a Batch 4 floor demon. move = this frame's movement (zero = keep last facing); face = fallback facing when it has not moved yet.</summary>
        void Bz4Walk46(Enemy e, Sprite[] fr, Vector2 move, Vector2 face, float animFrames)
        {
            if (!Bz4Strip46(fr)) return;
            if (move.sqrMagnitude > 1e-6f) e.walkRow = HArt.WalkRow(move);
            else if (face.sqrMagnitude > 1e-6f) e.walkRow = HArt.WalkRow(face); // standing still: face the hero
            int row = e.walkRow; if (row != 0 && row != 4 && row != 8 && row != 12) row = 0;
            int k = move.sqrMagnitude > 1e-6f ? ((Mathf.FloorToInt(animFrames) % HArt.EnemyWalkN) + HArt.EnemyWalkN) % HArt.EnemyWalkN : 0; // HM-51: standing still holds frame 0
            e.sr.sprite = fr[row + k];
            e.sr.flipX = false;
        }

        /// <summary>Like Bz4Walk46 but always faces the given direction (attack tells face their aim).</summary>
        void Bz4Face46(Enemy e, Sprite[] fr, Vector2 face, float animFrames, Vector2 move)
        {
            if (!Bz4Strip46(fr)) return;
            if (face.sqrMagnitude > 1e-6f) e.walkRow = HArt.WalkRow(face);
            int row = e.walkRow; if (row != 0 && row != 4 && row != 8 && row != 12) row = 0;
            int k = move.sqrMagnitude > 1e-6f ? ((Mathf.FloorToInt(animFrames) % HArt.EnemyWalkN) + HArt.EnemyWalkN) % HArt.EnemyWalkN : 0; // HM-51: standing tell / wind-up holds frame 0, a moving lunge still cycles
            e.sr.sprite = fr[row + k];
            e.sr.flipX = false;
        }

        /// <summary>8-frame gore death (16-23) at 12 fps for a Batch 4 floor demon. Returns false when the body is not a 24-frame strip (old fade path).</summary>
        bool Bz4Death46(Enemy e, float dt)
        {
            if (e.frames == null || !Bz4Strip46(e.frames)) return false;
            if (e.deathT <= 0.0001f) { e.tr.localScale = Vector3.one; e.tr.rotation = Quaternion.identity; e.sr.flipX = false; e.sr.color = Color.white; }
            e.deathT += dt;
            int k = (int)(e.deathT * HArt.EnemyDeathFps);
            if (k >= HArt.EnemyDeathN || e.deathT > 2f)
            {
                e.dying = false; e.sr.enabled = false; e.sr.gameObject.SetActive(false);
                e.tr.localScale = Vector3.one; e.tr.rotation = Quaternion.identity; e.sr.color = Color.white;
                e.bp5 = 0; e.mc6 = 0; e.bo7 = 0;
                return true;
            }
            e.sr.sprite = e.frames[HArt.EnemyDeath0 + k];
            e.sr.color = Color.white;
            return true;
        }

        /// <summary>True when this enemy is one of the 6 Berserk Batch 4 floor demons.</summary>
        bool BerserkBatch4_46(Enemy e)
        {
            if (e == null || e.boss || e.nest) return false;
            return ((e.bp5 == 1 || e.bp5 == 2) && Bz4Strip46(e.frames)) || ((e.mc6 == 1 || e.mc6 == 2) && Bz4Strip46(e.frames)) || ((e.bo7 == 1 || e.bo7 == 2) && Bz4Strip46(e.frames));
        }
    }
}
