using UnityEngine;

// HM-46: Berserk Batch 5 Chinese Diyu gore (Floor 8 Suoyi Boatman / Lantern Ferryman + Diaosigui / Hanged Specter,
// Floor 9 Panguan / Scroll Clerk + Yaksha Jailer / Halberd Bailiff, Floor 10 Fallen Luohan / Karma Monk + Asura Warden / Wheel Warden).
// The 6 floor-demon sheets are now 24-frame horizontal Berserk strips: walk S/E/N/W = 0-15 (4 frames each), gore death = 16-23.
// The floor demons run their own update / death code (HellordFloor8/9/10*.cs), so this helper gives them the same directional walk
// (west is its own row, no flipX) and the same 8-frame gore death (12 fps) as the Batch 1-4 bodies.
namespace Hellord
{
    public partial class HellordGame
    {
        static bool Bz5Strip46(Sprite[] fr) => fr != null && fr.Length >= 24;

        /// <summary>Directional walk frame for a Batch 5 floor demon. move = this frame's movement (zero = keep last facing); face = fallback facing when it has not moved yet.</summary>
        void Bz5Walk46(Enemy e, Sprite[] fr, Vector2 move, Vector2 face, float animFrames)
        {
            if (!Bz5Strip46(fr)) return;
            if (move.sqrMagnitude > 1e-6f) e.walkRow = HArt.WalkRow(move);
            else if (face.sqrMagnitude > 1e-6f) e.walkRow = HArt.WalkRow(face); // standing still: face the hero
            int row = e.walkRow; if (row != 0 && row != 4 && row != 8 && row != 12) row = 0;
            int k = move.sqrMagnitude > 1e-6f ? ((Mathf.FloorToInt(animFrames) % HArt.EnemyWalkN) + HArt.EnemyWalkN) % HArt.EnemyWalkN : 0; // HM-51: standing still holds frame 0
            e.sr.sprite = fr[row + k];
            e.sr.flipX = false;
        }

        /// <summary>Like Bz5Walk46 but always faces the given direction (lunges / attack tells face their aim).</summary>
        void Bz5Face46(Enemy e, Sprite[] fr, Vector2 face, float animFrames, Vector2 move)
        {
            if (!Bz5Strip46(fr)) return;
            if (face.sqrMagnitude > 1e-6f) e.walkRow = HArt.WalkRow(face);
            int row = e.walkRow; if (row != 0 && row != 4 && row != 8 && row != 12) row = 0;
            int k = move.sqrMagnitude > 1e-6f ? ((Mathf.FloorToInt(animFrames) % HArt.EnemyWalkN) + HArt.EnemyWalkN) % HArt.EnemyWalkN : 0; // HM-51: standing tell / wind-up holds frame 0, a moving lunge still cycles
            e.sr.sprite = fr[row + k];
            e.sr.flipX = false;
        }

        /// <summary>8-frame gore death (16-23) at 12 fps for a Batch 5 floor demon. Returns false when the body is not a 24-frame strip (old fade path).</summary>
        bool Bz5Death46(Enemy e, float dt)
        {
            if (e.frames == null || !Bz5Strip46(e.frames)) return false;
            if (e.deathT <= 0.0001f) { e.tr.localScale = Vector3.one; e.tr.rotation = Quaternion.identity; e.sr.flipX = false; e.sr.color = Color.white; }
            e.deathT += dt;
            int k = (int)(e.deathT * HArt.EnemyDeathFps);
            if (k >= HArt.EnemyDeathN || e.deathT > 2f)
            {
                e.dying = false; e.sr.enabled = false; e.sr.gameObject.SetActive(false);
                e.tr.localScale = Vector3.one; e.tr.rotation = Quaternion.identity; e.sr.color = Color.white;
                e.nb8 = 0; e.jh9 = 0; e.sh10 = 0;
                return true;
            }
            e.sr.sprite = e.frames[HArt.EnemyDeath0 + k];
            e.sr.color = Color.white;
            return true;
        }
    }
}
