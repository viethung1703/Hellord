// v5j Earthshaker QUAKE: REFERENCE helper for the hook at XtEsStompAt1853 (t1942u: wired at XtEsStompAt1853 behind XtTotFx5j1930).
// Spawns the v5j set where the v5g quake set spawns (totem feet, at the stomp damage tick) when XtTotFx5j1930() is on:
//   XTFX5j_QuakeGround (+ XTFX5j_QuakeGround_Glow), ground tier (under sprites), quad rect GroundRect(R), _FxTime = FxTime(sinceTick), alive while < GroundLife
//   XTFX5j_QuakeDebris, over tier, at DebrisSpawn(o.p) (v5j.2: the foot contact point), quad rect DebrisRect(R), same _FxTime, alive while < DebrisLife
//   per spawn: _Radius = R (the LIVE stomp radius in px = units * 16; 6 u = 96 since v5j.3; was 5.5 u = 88, 7 u = 112), _Seed = the v5g per-stomp seed, _GroundSq = 0.6.
// Sync: the FX's time 0 is the body's impact frame. Re-sync to a new body = change BodyImpactFrame (one key, = quake_defaults.json).
// Mechanics untouched: damage, knock-back, period and radius are read from the game, never set here.
using UnityEngine;
namespace Hellord
{
public static class XtQuake1930
{
    public const int BodyImpactFrame = 16;      // v5j.3: Hellord Art PixelLab stomp ES-M, impact = in-row f2 = atlas 16 (first ground contact). quake_defaults.json body_impact_frame
    public const int SquashFrame = 17;          // deepest squash (f3); the foot bite heaves on it (material-side, no hook work)
    // Foot contact on the impact frame: cell (41,74) vs pivot (48,74) -> 7 px left, 0 up (screen px, y up). Debris + flash spawn here;
    // cracks + foot bite use the same offset from the material (_QkO.xy). The shock front stays on o.p (the stomp hit centre). The body never flips.
    public static readonly Vector2 ContactOffset = new Vector2(-7f, 0f);   // quake_defaults.json contact_offset_px
    // ContactOffset is screen px; the game's o.p is world units (16 px/u). The FX reference added raw px;
    // dividing here keeps the debris/flash on the front foot (7 px left). If the Earthshaker is ever flipped, negate x first.
    public static Vector2 DebrisSpawn(Vector2 totemPos) => totemPos + ContactOffset / 16f;
    public const int StompFirstFrame = 14;      // quake_defaults.json stomp_first_frame
    public const float Fps = 15f;
    public const int LeadFrames = 2;            // the game starts the stomp clip 2/15 s before the damage tick (quake_defaults.json lead_frames)
    public const float GroundLife = 1.45f, DebrisLife = 0.6f;
    public const float Sq = 0.6f;
    // FX time offset: positive = the FX is ahead of the tick (impact frame earlier than the tick frame), negative = it waits.
    public static float SyncOffset() => (BodyImpactFrame - StompFirstFrame - LeadFrames) / Fps;   // integer frames: exactly 0 for the placeholder
    public static float FxTime(float sinceTick) => sinceTick + SyncOffset();
    public static bool GroundAlive(float sinceTick) { float t = FxTime(sinceTick); return t >= -1e-4f && t < GroundLife; }
    public static bool DebrisAlive(float sinceTick) { float t = FxTime(sinceTick); return t >= -1e-4f && t < DebrisLife; }
    // quad rects in px relative to the totem feet (x, y, w, h; y up), same as mats8.rect8
    public static Vector4 GroundRect(float R) { float hx = 1.12f * R + 12f, hy = 1.12f * R * Sq + 12f; return new Vector4(-hx, -hy, 2f * hx, 2f * hy + 6f); }
    public static Vector4 DebrisRect(float R) { return new Vector4(-R * 0.45f - 16f, -R * 0.45f * Sq - 16f, 2f * (R * 0.45f + 16f), R * 0.45f * Sq + 16f + 40f); }
    public static float RadiusPx(float units) => units * 16f;
}

}
