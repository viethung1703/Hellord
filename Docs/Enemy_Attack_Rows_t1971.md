# Enemy attack rows: wiring (t1971, 2026-12-02 UTC+7)

VH rejected the t1970 code tells (red flash, crouch, lane, '!', glint) as fake. They are removed: `HellordEnemyTell1970.cs` is deleted, and HellordGame / HellordTuning / HellordEnemyRedo1967 are back to HEAD e0467dd before the t1971 edits. The tell is now Hellord Art's PixelLab attack rows, batch 1 A-E.

The art is still marked MOCKUP. A v2 drop (2026-12-02 05:20 UTC+7) replaced the sheets and `attacks.json` in place: north was rerolled to a real back view, f0 and the last frame ease into the shipped walk pose, Imp and Brute cells are taller, and official `strike_px` / `strike_px_frames` were added. VH has not approved the new north yet. The wiring below is ready for that approval (re-run the sync if HA drops another sheet).

## Data flow (rerolls are drop-in)
1. Hellord Art writes `Art/enemy_attacks/<batch>/attacks.json` and the combined sheets in `sheets/`. Each sheet is one horizontal strip, rows S/E/N/W, with W baked as a mirror of E.
2. Run `python3 tools/sync_enemy_attacks_1971.py` (defaults: `--art Art/enemy_attacks/batch1`, all 3 project folders). It:
   - copies each sheet to `Assets/Hellord/Resources/HellordArt/enemy_attacks/<sheet>.png`. Sheets wider than 2048 px (the Brute's 2760 px) are re-packed into a grid; `HArt` already reads grids.
   - writes texture metas: Sprite type, Point filter, no compression (Default, Standalone and WebGL), PPU 16, no mips. GUIDs are derived from the file name, so they stay the same on every re-sync.
   - writes `attacks_<batch>.json` (TextAsset). It holds cell, feet pivot, rows, row start frames, frames, fps, strike frame, loop, official `strike_px` (flat S/E/N/W) and `strike_px_frames` (flat 4 dirs x frames x 2), all copied from attacks.json. A missing `strike_px` falls back to a pixel measure and is flagged in the report.
   - prints a pivot / pop check: the feet row of every frame, and f0 plus the last frame compared against the shipped walk frame at `walk_offset_in_attack_cell` (centroid dx/dy and silhouette IoU, same metric as `work/pops.py`).
3. In game, `EnemyAttacks1971` loads every `attacks_*.json` under that folder. A later file overrides an earlier one, so a batch 2 reroll can just add a file. It slices the sheet with the JSON's cell and pivot.

There is no code change for a reroll: replace the sheet (and attacks.json if timings or points change), then re-run the sync.

Current v2 cells: Imp 49x46 pivot (24.5, 45), Ghoul 42x42 (21, 41), Brute 69x64 (34.5, 63). Walk offsets 9,8 / 10,3 / 11,14. Frames, fps 10, strike index (5,5,5,5,7) and wind-up length are unchanged.

## Gameplay sync (`HellordEnemyAttacks1971.cs` plus small hooks in HellordV49 and HellordEnemyRedo1967)
- **Tell length.** It is `strike_frame / fps`, which equals the wind-up frames: 0.5 s for Imp and Ghoul, 0.7 s for the Brute. Same as the old t1967 timings.
- **Facing.** The direction row is locked at the start of the tell:
  - Lunge: the lunge direction.
  - Shot, spit and grab: the direction to the hero.
  - Slam: the raw hero direction. The 8-way snapped aim sits exactly on the S/E/N/W boundary at 45 degrees.
- **Imp shoot.** The bullet fires on f5 from the official `strike_px` of that row (the hand), at the enemy's scale. It is spawned as a ground point 0.6 u below the hand, because bullets are drawn 0.6 u up. The Imp stands still through recover f6-7. `strike_px_frames` is loaded as a charge-FX anchor for every frame; the bullet itself still leaves at the strike-frame point.
- **Ghoul spit.** Same as the Imp shoot, with the official mouth point (including E/W, which HA set at the mouth).
- **Imp lunge.** The travel (impLungeTimeS49 0.2 s) runs on f5-6.
- **Ghoul grab.** The reach hit test runs on f5. During the row the Ghoul is planted (v = 0, was v x 0.25), and it stands still through f6-7.
- **Brute slam.** The cleave hit test and the 90-degree arc bullets fire on f7. Recover f8-9 overlaps the stuck phase.
- **Strike sync.** On the frame the hit or bullet happens, the row is snapped to the strike frame. This holds at any frame rate, because the tell timer and the animation clock cannot drift apart. A strike more than one art frame off is logged as a warning.
- **End of the row.** The row is non-looping. It ends on its last frame (the walk pose), and the enemy returns to its walk row, facing the attack direction.
- **Pauses.** Freeze and non-committed stun pause the row together with the tell timer.
- **Where the rows apply.** Base demons only: variant 0, kit k49 0. Frost, exploding, v44 variants, Imp Gunner/Ember/Snowball (shared Imp sheet), Frost Brute and SplitChild keep the walk row and the old timing until their own batches arrive.

## Tuning (`HellordTuning`, header "t1971 enemy attack rows")
- `attackRows1971` (on). Off = walk rows plus the t1967 timings and decals, exactly as before.
- `attackRowDecals1971` (off). On = keep the old faint decals: lunge line, grab disc and ring, plant wedges and arc sector, shot/spit glint, the Brute pre-step line and wedge, plus the tell tint and squash. Off (default) = the animation alone tells the attack; the Brute pre-step stop still happens, just with no red decal.
- `attackRowHandSpawn1971` (on). Off = bullets leave from the feet, as before.

## Pivot / pop check (v2 sheets, 2026-12-02 UTC+7)
Feet are STEADY inside every row (the feet row never changes), and the attack pivot sits on the same ground row as the walk sheets. All official `strike_px` values were used (none measured).

f0 and the last frame vs the shipped walk frame (centroid dx/dy in px, silhouette IoU):

| Attack | Dir | f0 dx, dy, IoU | last dx, dy, IoU |
|---|---|---|---|
| Imp shoot | S | 0.0, -0.2, 0.95 | -0.1, +0.2, 0.98 |
| Imp shoot | E/W | 0.1, 0.0, 0.95 | 0.3, 0.3, 0.94 |
| Imp shoot | N | 0.0, 0.0, 1.00 | -0.1, 0.0, 0.83 |
| Imp lunge | S | 0.0, -0.1, 0.89 | 0.0, 0.1, 0.99 |
| Imp lunge | E/W | 0.0, 0.0, 1.00 | 0.0, 0.0, 1.00 |
| Imp lunge | N | 0.0, 0.2, 0.98 | 0.0, -1.0, 0.85 |
| Ghoul grab | S | 0.0, 0.0, 1.00 | 0.2, 0.0, 0.97 |
| Ghoul grab | E/W | 0.5, -0.1, 0.86 | 0.0, 0.0, 1.00 |
| Ghoul grab | N | 0.0, 0.6, 0.93 | 0.0, 0.0, 1.00 |
| Ghoul spit | S | 0.0, -0.5, 0.92 | 0.0, 0.0, 1.00 |
| Ghoul spit | E/W | 0.5, 0.0, 0.91 | 0.0, 0.0, 1.00 |
| Ghoul spit | N | 0.0, 0.4, 0.93 | 0.0, 0.0, 1.00 |
| Brute slam | S | 0.0, 0.0, 1.00 | 0.0, 0.0, 1.00 |
| Brute slam | E/W | 0.5, 0.7, 0.83 | 0.0, 0.0, 1.00 |
| Brute slam | N | 0.1, -0.3, 0.85 | 0.1, -0.4, 0.90 |

The old start pop (Brute E/W ~10 px, Ghoul spit E/W ~6 px, Imp ~3 px) is gone. What is left is under 1 px, except:
- the largest start pop is Brute E/W (0.5 / 0.7 px, IoU 0.83) and Ghoul grab E/W (0.5 px, IoU 0.86);
- the largest end pop is Imp lunge north (dy -1.0 px, IoU 0.85) and Imp shoot north (IoU 0.83).

These match HA's `pop_check` / `work/pops.py`.

## Verification
- Nov 25 Linux player with a fresh test DLL. The harness loads the synced Resources copy from disk, because the old build's Resources do not have the new files.
- Clips are Hunt-room fights with one enemy on each cardinal (so north is in every shot), 60 fps, 1920x1080, in `Docs/previews/`:
  - `t1971_mortar_{shoot,lunge,grab,spit,slam}.mp4`
  - `t1971_frozen_{shoot,lunge,grab,spit,slam}.mp4`
- Every logged strike landed on the art strike frame (Mortar 31, Frozen 40, 0 off-frame, 0 errors). All 5 attacks played in all 4 directions on both floors.

## t1975: batch 2 F-L, kit tints, HFX tell FX v1 (2026-12-03, UTC+7). VH approved Dec 2
The batch 1 rows (A-E) stay as they are, with the v2 north. Batch 2 (F-L) is wired from `Art/enemy_attacks/batch2/`.

**Sync.** One command does both batches: `python3 tools/sync_enemy_attacks_1971.py --all`. It writes `attacks_batch1.json` and `attacks_batch2.json` plus the sheets into all 3 folders. The script's `WIRE` table holds what is not in HA's attacks.json:
- game timing: `hold_s`, `fps`, `no_min_tell`
- kit tint: `tint_kit`
- temporary views: `temp`

**Rerolls are drop-in.** HA saves a rerolled direction strip as `Art/enemy_attacks/<batch>/rerolls/<sheet stem without enemy_>_<south|east|north|west>_pl.png`, for example `rerolls/brute_v2_attack_slam_north_pl.png`. New points can go in an optional `rerolls/strike_px.json` (`{"brute/slam": {"north": {"strike_px": [x, y], "strike_px_frames": [[x, y], ...]}}}`). Re-run the sync. It swaps that row in the sheet (an east swap re-mirrors west) and drops the TEMP flag for that direction. A one-off swap also works: `--swap brute/slam:north=/path/strip.png`. No code change is needed.

| Row | Game enemy (kit) | Rows key | Frames @ fps, strike | Tell in game | Bullet / hit leaves from |
|---|---|---|---|---|---|
| F Gunner fan | Imp Gunner (k1, Fire tint) | imp/gunner_fan | 8 @ 10, f5 | 0.5 s (= t1967 gunFanTell) | gun (strike_px), fan on f5 |
| G Archer shot | Archer (k8) | archer/shot | 11 @ 10, f8 | 0.8 s = laser (was arLaserS49 0.8) | bow (strike_px), arrow on f8 |
| H Ice Sniper aim | Ice Sniper Wraith (k5, new frost tint) | wraith/sniper_aim | 11 @ 10, f8, **hold f7 0.2 s** | **1.0 s** = laser (was isLaserS49 1.0) | hand, shard on f8 |
| I Elite cast | Elite Wraith spiral | wraith/cast | 11 @ 10, f8, **hold f7 0.2 s** | **1.0 s** (spiral tell) | spiral centre = cast hands on f8 |
| I* Flame ring | Flame Wraith (k4, Fire tint) | wraith/flame_ring | cast sheet @ **16 fps**, f8 | 0.5 s (= fwrTellS49) | ring centre = hands on f8 |
| J Split Child lunge | SplitChild | child/lunge | 8 @ 10, f4 | 0.4 s wind-up + 0.1 s min-tell hold on f3 = 0.5 s | lunge on f4 |
| K Ember gather | Ember Spitter (k3, Fire tint) | imp/ember_gather | 11 @ 10, f8, **hold f7 0.2 s** | **1.0 s** (pearl gather) | launch phase starts on f8 |
| L Flame hop | Flame Wraith (k4) | wraith/flame_hop | 8 @ **20 fps**, f4 | flash 0.2 s, air 0.2 s = **0.4 s per hop (assumed for now)** | lift-off on f4 |

**Rerolls in (2026-12-03 03:00 UTC+7).** HA replaced 5 directions in place, and all are wired:
- Brute slam N: strike_px [28,3], the sack peaks above the head
- Ghoul spit N: [20,2]
- Gunner S: [22,25], the fan origin between the hands
- Ice Sniper S: [25,30], the fist at the camera
- Split Child S: [22,31]

The pop check is clean (IoU 0.94-1.00).

VH approved two more changes, and both have since landed (see the t1975 update below):
- a Brute cell of 69x72 with pivot y 71 (HA is re-exporting)
- HA's ALT take for Split Child S

Cell, pivot, frames and strike_px are all read from the JSON (nothing about them is hard-coded), so each one is just a re-sync. Until then, those two directions keep a TEMP note in the json.

**Holds.** HA's timing notes ask for f7 held 0.2 s on H, I and K, so the tell reaches 1.0 s. A general hold (frame strike-1) also covers the game's minimum tell (`minTellS1967` 0.5, or the t1972 preset's 0.65): wind-up shorter than that holds f(strike-1) for the difference. That only affects J. The hop opts out (`no_min_tell`: it is movement, not an attack tell).

**Kit tints.** Rows use the same recolour as the kit's walk frames (Gunner Fire quantised, Ember Fire x1.5, Flame Wraith Fire x1.2, Ice Sniper frost), so a row never flashes the base colours. The Ice Sniper's tint changed (next section).

**Pop check (batch 2, v2 sheets).** All feet rows are steady, and the last frame matches the walk (IoU 1.00) on all rows except Elite cast north (IoU 0.90, 0.5 px). f0 steps of 1 px or more:
- Archer north: dy -1.2, IoU 0.69 (HA's f0 eases in)
- Flame hop south / north: dy -1.0 / -1.3 (the squash start of the hop)
- Split Child E/W: dx 0.8

**Fixed on the way.** In `AtkBegin1971` the line that sets the attack direction (`e.atkDir1971 = ...`) had ended up inside a `//` comment after the t1972 hold line, so the row direction was never set from the aim. The new shared start (`AtkStart1975`) sets it again.

## t1975: Ice Sniper frost tint
The old kit tint was frost ramp x gain 1.82 (spriteRecolorGain 1.35 x 1.35). It mapped most of the Elite sheet to the top of the frost ramp, near-white, and the outline and robe shading were lost. Now the ramp gain is 1.0, mixed 70 % with the original colours (`iceSniperFrostGain1975` 1.0, `iceSniperFrostMix1975` 0.7, toggle `iceSniperTint1975`). It still reads icy blue, and the dark outline and shading stay. The same tint is used on the walk frames and the H row. Comparison: `/workspace/t1975_wire/tint/frost_compare2.png`.

## t1975: Hellord FX enemy tell FX v1 (`HellordEnemyWire1975.cs`)
- **Data.** `python3 tools/sync_enemy_tells_1975.py` converts HFX's `Art/fx_enemy_tells/Materials/etf_materials.json` into `Resources/HellordArt/fx_enemy_tells/etf_materials_1975.json`. It also copies the ETF/ETG textures (linear, Point, Clamp, readable) and the shaders into `Resources/HellordShaders`.
- **Slots.** The json maps each game slot to an HFX material. Lunge = `ETG_LungeLane` and Grab = `ETG_GrabReach` (v1, approved). HFX's v2 mockups `ETG_LungeGouge` / `ETG_GrabGrave` are already in the json. To swap: `sync_enemy_tells_1975.py --slot Lunge=ETG_LungeGouge --slot Grab=ETG_GrabGrave`, no code change. The CPU renderer already handles the v2 material texture, rim, lift and glow.
- **Sizes come from live numbers.** Each frame reads them from the current tuning, so a balance change (HM-17) resizes the FX.
- **v2 swap.** HFX v2 textured lunge / grab is one switch: `tellFxV2LungeGrab1975` (off = v1, approved; on = ETG_LungeGouge / ETG_GrabGrave, MOCKUP pending VH). The `--slot` sync option also still works.

What each FX is sized from:

  | FX | Sized from |
  |---|---|
  | Lunge lane | impLungeDistU49 + body radius, half width = radius |
  | Grab disc | live grab reach |
  | Brute lane | the real step target |
  | Brute cleave | bruteCleaveU49 x area, half angle |
  | Brute arc | bruteArcDecalU1967, bruteArcN / Deg spokes |
  | Gunner cone | gunFanConeU1967, spokes = the real fan count and step |
  | Ember ring | emPearlOrbitU1967, pearl radius |
  | Laser backing | 18 u along the live aim |
  | Wraith spiral arms | arm count, 0.5 s of bullet travel |
  | Wraith blink disc / X-slash | eliteSlashLen / HalfW x area |

- **Timing comes from the rows.** Each FX's clock is the row's tell (wind-up + hold), so the FX peaks on the strike frame. After the strike it plays its release, then frees itself.
- **Anchors.** Charges and glints sit on HA's `strike_px_frames` point for the current frame. Without a row they use HFX's WIRE_NOTES offsets. The Brute slam fissures sit on the sack's floor point.
- **What they replace.** With the FX on, they replace the code decals they supersede: the Gunner wedge, the Elite blink and slash discs and lines, the Elite spiral arms and ring, and the Brute plant wedges. The laser line itself stays.
- **Bullets.** Enemy bullets use the ETF_Bullet_* art (`tellFxBullets1975`). Position, hit size and sort are unchanged.
- **Renderer.** The Nov 25 Linux player cannot contain new shaders, so the default draws HFX's shader maths on the CPU into small sprites: a wash layer plus an additive glow layer. `tellFxGpu1975` switches to the real shaders (`Hellord/EnemyTell/Ground` and `Sprite`) on a quad with property blocks. That path is untested until the Editor builds.
- **Tuning** (header "t1975 enemy tell FX + Ice Sniper tint"): `tellFx1975` (on), `tellFxGpu1975` (off), `tellFxBullets1975` (on), `tellFxV2LungeGrab1975` (off), `iceSniperTint1975` (on), `iceSniperFrostGain1975` 1.0, `iceSniperFrostMix1975` 0.7.

### t1975 verification
- Test DLL on the Nov 25 Linux player (own copy, own xvfb display), 60 fps capture (`Time.captureFramerate` 60), 1920x1080.
- The harness loads the synced Resources (rows, FX json, textures) from disk.
- Setup: Start room (no waves), one enemy on each cardinal, god mode, with the t1972 Gungeon preset + roll ON (the new defaults). With the preset on, the minimum tell is 0.65 s, so 0.5 s wind-ups hold f(strike-1) 0.15 s.
- Clips (60 fps, 1920x1080, floor tells OFF = the new default, Gungeon preset + roll ON), in `Docs/previews/`:
  - `t1975_archer_shot.mp4`
  - `t1975_brute_slam.mp4`
  - `t1975_elite_spiral.mp4`
  - `t1975_ember_gather.mp4`
  - `t1975_flamewraith_hop_ring.mp4`
  - `t1975_ghoul_grab.mp4`
  - `t1975_gunner_fan.mp4`
  - `t1975_icesniper_aim.mp4`
  - `t1975_imp_lunge.mp4`
  - `t1975_imp_shoot.mp4`
  - `t1975_mixed_room.mp4`
  - `t1975_splitchild_lunge.mp4`
  - `t1975_mixed_room.mp4` is 8 demons (2 Ice Snipers, 2 Gunners, Brute, Imp, Archer, Ghoul) in one room.
  - Recorded after the final art sync (Brute 69x72, Split Child S ALT, Gunner charge points).
  - `t1975_ghoul_spit` from the first pass was removed: it was 720p with floor FX on.
- Strikes on the art strike frame, all 0 off-frame:
  - Gunner 8, Archer 5, Ice Sniper 5, Elite spiral 1, Flame Wraith 32 (hops + rings), Split Child 8, Ember 8
  - Imp shoot 4, Imp lunge 8, Ghoul grab 8, Ghoul spit 4, Brute slam 4
- Result: every strike was on the art strike frame (0 off-frame), 0 errors.

## t1975 update (2026-12-03, UTC+7): final art, floor tells off, readable Ice Sniper shot

**Final art in (VH approved, all synced).** Run `tools/sync_enemy_attacks_1971.py --all`; every number comes from the JSON:
- **Brute slam:** cell 69x72, pivot (34.5, 71). N is SK-BS-N5, with strike_px N [29,1] (the sack held overhead) and S/E/W y +8. Nothing in the code hard-codes a Brute cell or pivot (I grepped for 69x64 and pivot y 63: none).
- **Split Child S:** HA's ALT take.
- **Gunner:** the strike_px_frames charge-point fix.
- All TEMP notes are dropped.

**Brute N, ground hit.** The N strike point is overhead (about 4.4 u above the feet), not on the floor, so the Brute's ground FX no longer follows the sack there. Damage was never tied to it: the cleave hit test and the arc bullets use the code geometry (`bruteCleaveU49`, `e.a49`) on the strike frame. The slam crack FX (only visible with `enemyFloorTells1975` on) uses `BruteSlamPt1975`. For S/E/W it still uses the row's sack point. For any direction whose strike point is more than 1 u above the feet (N), it uses a floor point half the cleave reach in front.

**Floor tells OFF for normal enemies (VH Dec 3).** `enemyFloorTells1975` (default **false**) turns off every HFX ground tell. The attack animation is the tell. The code is kept, and `true` brings the floor FX back.
- Off: lunge lane, grab disc, Brute lane / cleave / arc / slam cracks, Gunner cone, Ember ring, Wraith blink disc / slash / spiral arms.
- Stays: the Archer / Ice Sniper aim line (the ZSeg laser plus its dark backing band), the spawn reticle, and the non-floor FX (hand / mouth charge glows, glint, sigil, bullet art).
- The old code decals that HFX replaced also stay off. The switch does not touch other enemies' own decals (Frost mist, Caster, Hook, etc.).

**Readable Ice Sniper shot (VH: "super small").**
- **Cause (source fix).** The shot is r 0.2 u, so the old disc was 2.6 x 0.2 x 16 = 8.3 px across. My bullet restyle then read the digit in the art name (`bullet_shard_12` = 12 px LONG) as a diameter and scaled the shard by 0.69, to about 8 px long and non-integer (the Archer arrow, `bullet_arrow_12`, was shrunk the same way). The Gungeon preset only shrinks the hit radius (0.5 x r), never the sprite. Elongated art is now drawn 1:1, which fixes both.
- **New look.** `enemyBulletVisualScale1975` (default 2.5) sets the target size: old on-screen size x multiplier = 2.6 x r x 16 x 2.5 = 20.8 px. It is rounded to whole pixels of the art (the shard is x2), nearest-neighbour, so it stays crisp. Added: the art's own dark ring thinned to 1 px, a bright core, and a soft additive halo (about 4 px).
- **Which bullets.** `enemyBulletVisualSrc1975` (default `ice_sniper`; a comma list of src names or `all`). Only the flagged shot is restyled.
- **Hitbox.** Unchanged: the Gungeon preset's radius is 0.1 u (1.6 px) against the new visual, which is 24 px long.
- **Size.** About 9 px long before, about 26 px long after (outline included), roughly 3x. At 1080p (x3) that is about 28 px and 78 px on screen.
- Stills: `Docs/previews/t1975_icesniper_bullet_{frozen,mortar,burning}_before_after.png`. Each has 1x native on the left and 4x on the right, with before on top and after below.

**Tuning:** `enemyFloorTells1975`, `enemyBulletVisualScale1975`, `enemyBulletVisualSrc1975` (header "t1975 enemy tell FX + Ice Sniper tint").
