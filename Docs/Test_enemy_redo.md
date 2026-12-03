# Hellord Tester: enemy redo t1967 (Gungeon-style on the existing skins)

**What changed:** enemies keep their old skins but attack, spawn and telegraph differently. There is no new art: every warning is a pause, a squash or stretch, a colour pulse, or a shape drawn on the floor.
**Toggle:** `HellordTuning` → `enemyRedo1967` (on by default). For a quick A/B, use Test menu → ENEMIES → "Enemy redo: ON/OFF"; it lasts this session only.
**Tools:** open the Test menu with F1, Shift+1 or `.
- FLOOR tab: jump to a floor theme (Ox, Frozen, Burning) or a room type (Elite, Curse altar, Nests).
- ENEMIES tab, bottom section "T1967 ENEMY REDO":
  - range-kit spawn buttons
  - "New demons get:" (force Cursed, Final Gasp, Echo or all three)
  - "Room rules:" (treat this room as Elite/Curse or Nest/Curse)
  - a live counter line (bullets, shots, echoes, gasps, holds, sniper waits, dash-check waits, waves, orbit cancels)

**How to report:** mark each line PASS or FAIL. For a FAIL, add the floor, room type, what you saw, and a clip if you can. "Tell" means the warning before the attack. Every tell should last at least half a second. Count it out loud ("one-and") if you are unsure.

**Before you start:** God mode or Full heal (PLAYER tab) helps. Unless a step says otherwise, go to floor 2 or deeper (FLOOR tab), because floor 1 keeps the plain Imps and Ghouls melee-only.

## A. Basics
1. PASS / FAIL: The game starts and plays a few rooms without errors in the Console.
2. PASS / FAIL: Fresh shooters (Imp Gunner, Archer, Ice Sniper, Snowball, Ember, Flame Wraith, Hook Thrower, Gossip, Frost Caster, Fire Wheel) show a red reticle ring with 4 ticks for about 0.8 s when they appear.
3. PASS / FAIL: No enemy fires within 1 s of appearing. Spawn a Gunner right next to you and count.
4. PASS / FAIL: While an enemy squats (squash) or flashes before an attack, hitting it does NOT cancel or delay the attack (committed shot). Freezing it should still pause it.
5. PASS / FAIL: Enemies squash down while winding up and stretch up for a moment when they release. Nothing stays stretched or squashed afterwards.

## B. Per enemy (tell / pattern / counterplay)
6. Imp (floor 2+)
   - PASS / FAIL: At mid range it stops, flashes orange and shows a growing glint (about 0.5 s), then fires ONE slow orange bullet.
   - PASS / FAIL: Up close it still lunges.
   - PASS / FAIL: Sidestepping dodges the shot.
7. Imp (floor 1)
   - PASS / FAIL: Plain Imps never shoot on floor 1.
8. Ghoul (floor 2+)
   - PASS / FAIL: It still grabs.
   - PASS / FAIL: Right after a grab (grab on cooldown), at 3-5 u, it pauses and spits ONE slow green bullet.
   - PASS / FAIL: It never spits while its grab is ready.
9. Brute
   - PASS / FAIL: The step lane shows, it steps, then it plants for about 0.7 s while showing an orange 90° sector aimed in one of 8 directions.
   - PASS / FAIL: It fires 9 bullets across that sector, plus the old cleave.
   - PASS / FAIL: Stepping out of the sector before it fires avoids the bullets.
10. Splitter (floor 2+)
    - PASS / FAIL: On death, its 2 children land clearly apart (about 1.5 u), and each lunges on its own.
11. Elite Wraith (FLOOR → Elite room)
    - PASS / FAIL: Blink, X-slash and 2 rings work as before.
    - PASS / FAIL: After the rings, 3 purple arm lines grow for about 1 s, then a 3-arm spiral sweeps for about 3 s.
    - PASS / FAIL: You can walk around the spiral, or through the gaps between the arms.
12. Elite Wraith (normal room: ENEMIES → Elite, Room rules: real room)
    - PASS / FAIL: About half its X-slashes also drop a purple disc 3-5 u from you. After about 0.9 s the disc bursts into 8 bullets.
    - PASS / FAIL: The spiral never happens in normal rooms.
13. Hook Thrower
    - PASS / FAIL: 8 purple bullets circle it at a fixed distance.
    - PASS / FAIL: The hook still works.
    - PASS / FAIL: Killing it makes the circling bullets vanish. This is the ONE allowed exception.
    - PASS / FAIL: If it is the last shooter alive, it flashes red for about 0.8 s and throws one big bullet that leads your movement.
14. Gossip Imp
    - PASS / FAIL: Sometimes it still shouts (aim scramble).
    - PASS / FAIL: Other times it draws a yellow + or × on the floor for about 0.7 s, then those points fly outward along the arms. The diagonal gaps between the arms are safe.
15. Frost demon (FLOOR → Frozen, floor 2+, the pale-blue Imps and Ghouls)
    - PASS / FAIL: About every 4 s it swells up for about 0.8 s with a pale disc, then puffs about 10 slow pale bullets.
    - PASS / FAIL: Getting hit by a puff bullet chills you.
16. Bomber (FLOOR → Burning, the exploding Imps and Ghouls)
    - PASS / FAIL: Killing it before it blows up leaves a row of 5 flashing discs running AWAY from you, which explode one after another.
    - PASS / FAIL: If it blows up by itself, the row runs TOWARD you.
    - PASS / FAIL: Each disc flashes before it explodes.
17. Frost Caster (normal room)
    - PASS / FAIL: Its old 3-bolt fan is unchanged.
18. Frost Caster (Elite or Curse room, or Room rules "as Elite/Curse")
    - PASS / FAIL: A ring of blue dots gathers around it for about 0.7 s, then 3 rings of 10 shards fly out.
    - PASS / FAIL: Shards stick to the walls, flash for about 1 s, then fly back at you.
    - PASS / FAIL: Dashing as they come back avoids them.
19. Fire Wheel (normal room)
    - PASS / FAIL: It still rolls along its lane as before.
20. Fire Wheel (Nests or Curse room, or Room rules "as Nest/Curse")
    - PASS / FAIL: On most attacks it stays in place and plays the spin animation while 4 red arm lines grow (about 0.8 s).
    - PASS / FAIL: It then fires a slowly turning 4-arm cross for about 2 s, then plays the dizzy animation for about 2 s.
21. Imp Gunner
    - PASS / FAIL: A yellow cone shows for about 0.5 s, then 5 bullets fan out (3 on floor 1).
    - PASS / FAIL: On floor 3+, sometimes a wider fan comes, followed by 4 more bullets that fill its gaps.
    - PASS / FAIL: You can stand in a gap or sidestep the fan.
22. Archer and Ice Sniper
    - PASS / FAIL: The laser line tracks you, then locks and flashes before the fast shot (0.8 s for the Archer, 1.0 s for the Ice Sniper).
    - PASS / FAIL: With 3 of them spawned, only ONE laser shows at a time.
23. Ember Spitter (FLOOR → Burning)
    - PASS / FAIL: Usually 6 golden pearls circle it for about 1 s, then launch at you one by one.
    - PASS / FAIL: Sometimes it lobs the old 2 lava grenades instead.
    - PASS / FAIL: Killing it while the pearls still circle makes them vanish.
24. Flame Wraith
    - PASS / FAIL: It flashes and hops sideways 3 times (a short lane decal before each hop).
    - PASS / FAIL: Then an orange ring grows (about 0.5 s) and a 16-bullet ring with 4 gaps fires.
    - PASS / FAIL: Floors 1-3 fire one ring. Floor 4+ fires a second, rotated ring.
25. Snowball Imp, Sack Lobber, Frost Brute
    - PASS / FAIL: Attacks are unchanged, except they also obey A2-A4.

## C. Room tokens and budget
26. PASS / FAIL: Sniper token. With 3 or more Archers or Ice Snipers alive, lasers take turns. Two never fire at once (the "sniper waits" counter climbs).
27. PASS / FAIL: Dash-check token. With 2 or more Frost Casters in an Elite or Curse room, only one does the wall-stick rings at a time (the "dash-check waits" counter climbs). The others fall back to the fan.
28. PASS / FAIL: Bullet budget. Spawn 10 Gunners (Count x10) plus an Elite. When the live bullets go above 45, no NEW warnings start (the "holds" counter climbs). Bullets never exceed 80.
29. PASS / FAIL: No bullet-cancel on kill. Killing a shooter right after it fires leaves its bullets flying. The only exception is the circling bullets of a Hook Thrower or Ember Spitter (A13 / B23).

## D. Elite and Curse rooms (authored waves)
30. Elite room (each theme: Ox, Frozen, Burning)
    - PASS / FAIL: The Elite spawns, then guards appear after reticles.
    - PASS / FAIL: When only 2 or fewer remain (or after 25 s), the next wave arrives after its reticles. There are 3 waves in total.
    - PASS / FAIL: The doors open only after the last wave is dead.
31. PASS / FAIL: Elite room. Wave demons never spawn on top of you (at least about 4 u away).
32. Curse altar room
    - PASS / FAIL: On top of the normal horde, a small shooter group drops in (with reticles) near the start, around 40%, and around 75% of the timer.
33. PASS / FAIL: Leaving a room while a wave reticle is showing does not spawn that demon in the next room.

## E. Modifiers (ENEMIES → "New demons get:", then spawn a Gunner)
34. Cursed
    - PASS / FAIL: Crimson tint, black smoke puffs, and dark-red bullets with black centres.
    - PASS / FAIL: It takes clearly longer to kill (about 2.5×).
    - PASS / FAIL: It shoots a bit more often.
35. Final Gasp
    - PASS / FAIL: It pulses orange.
    - PASS / FAIL: On death it releases a ring of 6 bullets.
36. Echo
    - PASS / FAIL: Every attack repeats itself about 0.6 s later, slightly rotated.
37. All three
    - PASS / FAIL: The effects stack without errors.
38. PASS / FAIL: Natural rolls. On floors 3-5 you occasionally meet Cursed, Final Gasp or Echo enemies without forcing them. They are rarer on early floors, and floor 1 has none.

## F. Toggle (old behaviour)
39. Toggle OFF (ENEMIES → "Enemy redo: OFF")
    - PASS / FAIL: Imp Gunner fires its old quick 3-shot burst.
    - PASS / FAIL: Imps and Ghouls never shoot.
    - PASS / FAIL: The Brute has no arc.
    - PASS / FAIL: The Elite has no spiral.
    - PASS / FAIL: The Hook has no orbit.
    - PASS / FAIL: The Frost Caster has no rings.
    - PASS / FAIL: Elite rooms spawn the old elite + guards at once.
40. PASS / FAIL: Toggle OFF. No reticles, no squash/stretch, no modifier tints.
41. PASS / FAIL: Flipping the toggle back ON mid-room works without errors (new attacks start on the next cycle).

## G. Free bug hunt (10 minutes)
42. PASS / FAIL: Play floors 2-4 normally with the redo ON. Note anything that feels unfair (an attack with no visible warning, bullets you could not see, a spawn on top of you), anything stuck (an enemy frozen in a pose, a wheel spinning forever), and any Console errors.
43. PASS / FAIL: Performance holds up in a busy Curse room (no big FPS drops when the counter shows 40+ bullets).
44. Fun check (not PASS/FAIL): which enemy felt the best and which the worst, in one line each.

## H. Gungeon-feel preset + Gungeon roll (t1980 defaults, ON)

These are now the default (`gungeonFeel1972` and `gungeonRoll1972` are on). To compare the old feel, turn them off in the Inspector (or the F1 test menu if a toggle is shown). Details: Docs/Gungeon_Balance.md.

45. PASS / FAIL: A new run starts with the Gungeon roll, not the 1.2 s cooldown dash.
    - Space / pad B starts a roll (0.7 s at t1980; t2007 makes it 0.5 s, see section M). You cannot steer or roll again until it ends.
    - You are invulnerable for about the first half, and can be hit in the second half.
    - There is no cooldown bar under the hero, and you can roll again as soon as you land.
46. PASS / FAIL: Enemy shots look slower and a bit easier to slip between than the pre-t1972 numbers (common shots are about 1.3–1.9× walk speed instead of 1.8–2.7×). Tells last at least about 0.65 s. Art rows hold the pose before the strike, then strike on the same frame as before.
47. PASS / FAIL: A busy room still fires, but shooters hold fire once about 32 enemy bullets are live (was 45). Rooms feel a little less packed, with more of the demons shooting.
48. PASS / FAIL: Rolling with a kit movement slot (Zhurong Ember Effigy, Leizu Thunder Step, etc.) procs the kit once, then the kit's own cooldown, not on every roll.
49. PASS / FAIL: Rolling with Pact Stormcaller Thunder Step or Pyromancer fire trails, or with Sin 19 Fire Wheel, does **not** proc on every roll. About one proc per 1.2 s (`rollProcCdS1980`). Thunder Step must not let you blink every frame.
50. PASS / FAIL: A boss fight is still readable with the roll. You can roll through bullet patterns; you can still be hit by contact or a slam if you land in the vulnerable half.
51. Optional compare: turn both toggles off, play the same room, then turn them back on. The old dash cooldown and the old (faster, fatter) bullets should return, then leave again.

## H. t1975 batch 2 attack rows + tell FX (2026-12-03, UTC+7)
Spawn each enemy from ENEMIES with the redo ON, on floor 2 or deeper. Watch one attack from each side (enemy north, south, east and west of you).
45. Imp Gunner (row F)
    - PASS / FAIL: It raises the gun with a charge glow, and a dark cone with spokes shows the real fan.
    - PASS / FAIL: The fan leaves the gun tip on the strike frame. No old yellow wedge.
46. Archer (row G)
    - PASS / FAIL: It draws the bow for 0.8 s, with a dark band under the red laser and a glint at the bow.
    - PASS / FAIL: The arrow leaves the bow (not the feet) as the string releases.
47. Ice Sniper Wraith (row H)
    - PASS / FAIL: It is pale blue but keeps its dark outline and robe shading (no near-white blob).
    - PASS / FAIL: The aim pose holds about 1 s, with a cyan laser and a backing band. The shard leaves its hand.
48. Elite Wraith in an Elite or Curse room (row I)
    - PASS / FAIL: Before the spiral it casts for about 1 s, with a sigil above its head and faint arms on the floor.
    - PASS / FAIL: The spiral starts from its hands.
    - PASS / FAIL: The blink shows a disc where it will land. The X-slash shows two dark lanes.
49. Flame Wraith (rows L + I*)
    - PASS / FAIL: Each hop is quick (a short squash, then about 0.2 s in the air).
    - PASS / FAIL: After 3 hops it casts quickly (0.5 s) and the fire ring leaves its hands. A second ring follows from the same point.
50. Split Child (row J)
    - PASS / FAIL: It winds up for about 0.5 s with a lane on the floor, then lunges along that lane.
    - Note: the south view will change to HA's ALT take (approved, coming).
51. Ember Spitter (row K)
    - PASS / FAIL: It gathers for about 1 s (glow at the hands, ring at the pearl orbit), then the pearls launch one by one.
52. Imp / Ghoul / Brute (batch 1 rows with the FX)
    - PASS / FAIL: Imp shot and Ghoul spit charge at the hand / mouth.
    - PASS / FAIL: The lunge shows a lane and the grab a disc of the real reach.
    - PASS / FAIL: The Brute shows its step lane, then the cleave + arc notches + slam cracks at the sack.
53. Toggles
    - PASS / FAIL: `tellFxV2LungeGrab1975` ON shows HFX's textured lunge gouge / grab grave (mockup), and OFF shows the v1 lane and disc.
    - PASS / FAIL: `tellFx1975` OFF brings back the old code decals.
    - PASS / FAIL: `tellFxBullets1975` OFF brings back the plain bullet discs.
    - PASS / FAIL: `iceSniperTint1975` OFF brings back the old near-white Ice Sniper.
54. PASS / FAIL: `tellFxGpu1975` ON (Editor or new build only): the FX look the same as with it OFF, and there are no pink (missing shader) quads.
55. PASS / FAIL: No Console errors, and no frame drop in a busy room with 6+ shooters winding up together.

56. t1975 update (floor tells off, readable Ice Sniper shot)
    - PASS / FAIL: With the default (`enemyFloorTells1975` OFF) no enemy draws a lane, disc, cone, ring or crack on the floor. The Archer and Ice Sniper still show their aim line, and the spawn reticle still shows.
    - PASS / FAIL: `enemyFloorTells1975` ON brings the floor FX back.
    - PASS / FAIL: The Ice Sniper shot reads instantly on Frozen, Mortar and Burning floors: a bright core, a dark outline and a soft glow, clearly bigger than before and still crisp. Its hit still feels as small as before (a near miss does not hurt).
    - PASS / FAIL: `enemyBulletVisualScale1975` = 1 gives the old size. `enemyBulletVisualSrc1975` = all gives every enemy bullet the same readable look.
    - PASS / FAIL: Brute slam N: the sack is held overhead, and the hit and arc land in front (up-screen) on the strike frame.

## I. t1994 HA v2 art for the nine demons (2026-12-03, UTC+7)
Spawn each from ENEMIES (redo ON) on its home floor. Watch it walk in all 4 directions, attack from each side of you (north, south, east, west), and die. Default `demonVariants1994` ON.
57. Imp Gunner (Ox Pit, Burning)
    - PASS / FAIL: Own red gunner body with the blunderbuss, no orange tint. The fan leaves the gun tip on the aim frame.
58. Snowball Imp (Frozen)
    - PASS / FAIL: White body, no blue tint. It winds up (about 0.65 s) and the snowball leaves its hands on the throw frame. Ice patch where it lands.
59. Ember Spitter (Burning)
    - PASS / FAIL: Gathers about 1 s with its own glow, then the pearls launch. Note: its grenade (35 %) still fires with no wind-up.
60. Flame Wraith (Burning)
    - PASS / FAIL: Own flame-robed body. Hops are quick; the ring leaves its hands on the cast frame. No blood on hit or death.
61. Ice Sniper Wraith (Frozen)
    - PASS / FAIL: Own pale body with dark outline, no extra tint. Aim pose about 1 s with the aim line; the big readable shard leaves its hand. No blood.
62. Frost Brute (Frozen)
    - PASS / FAIL: Own ice brute body. Dash tell, then the dash (loops f7-f8), then the slam lands on its impact frame. Ice patches along the dash. No floor lane or ring.
63. Sack Lobber (Ox Pit, Mortar)
    - PASS / FAIL: Own body with the sack. Winds up, and the sack leaves its hands on the throw frame.
64. Frost Imp (Frozen)
    - PASS / FAIL: Spiky ice imp body, no blue recolour. It inflates and the burst happens on the burst frame. No floor disc.
65. Bomber (Burning)
    - PASS / FAIL: Bomb-carrying imp body, no red tint while the fuse row plays. The row plays once as the fuse lights, then it walks slowly, blinks, and blows up about 1 s after lighting.
66. Base Imp
    - PASS / FAIL: The rim fix shows: no stray light rim around the body in walk and attacks.
67. All
    - PASS / FAIL: Death plays the demon's own 8-frame death and leaves its own corpse (no old body flashing at death).
    - PASS / FAIL: `demonVariants1994` OFF brings back the old recoloured bodies.
    - PASS / FAIL: Frost / Bomber Ghoul, Brute or Splitter still look like before (recoloured, no v2 art).
    - PASS / FAIL: No Console errors, and no missing (pink / empty) sprites in the Editor.

## J. t1998 unique attacks + no recolours (2026-12-03, UTC+7)
Spawn each from ENEMIES (redo ON) on its home floor. Defaults ON (`uniqueLob1998`, `emberNoGrenade1998`, `iceSniperFlak1998`, `noBorrowedLunge1998`, `noRecolourBasics1998`).
68. Snowball Imp (Frozen)
    - PASS / FAIL: A white snowball flies (not a disc). On landing: hit + ice patch, then 3 small shards slide out and slow down. A shard hit chills.
69. Sack Lobber (Ox Pit, Mortar)
    - PASS / FAIL: A sack flies, lands, wobbles about 0.65 s, then 5 rice grains fan at you and rice stays on the floor. You can step away while it sits.
    - PASS / FAIL (only with decor ON): near a Mortar pit the sack lands on the pit rim.
70. Ember Spitter (Burning)
    - PASS / FAIL: Only pearls, never a lobbed grenade.
71. Ice Sniper Wraith (Frozen)
    - PASS / FAIL: When the shard hits a wall or runs out, 6 slow blue flakes spread out; they chill. When the shard hits you: no flakes.
72. Archer
    - PASS / FAIL: Plain arrow, no burst at the end.
73. Frost Imp (Frozen)
    - PASS / FAIL: Never lunges at you. Only the inflate + burst.
74. Bomber (Burning)
    - PASS / FAIL: Never lunges. The fuse is lit for about 1 s (at least 0.65 s) before it blows.
75. Ghoul, Brute, Splitter (Frozen and Burning floors)
    - PASS / FAIL: No blue / red tint, no frost mist, no exploding Brute. They look the same on every floor.
    - PASS / FAIL: Splitter children still lunge.
76. All
    - PASS / FAIL: Each switch OFF brings back the t1994 behaviour.
    - PASS / FAIL: In a busy room the extra shards / rice / flakes don't flood the screen (32-bullet cap).
    - PASS / FAIL: No Console errors.

## K. t2002 HFX throw + ground FX (2026-12-03, UTC+7)
Defaults ON (16 switches, header "t2002 HFX thrown + ground FX"). Check on Ox Pit, Burning and Frozen. No flat white / orange code discs, rings or lines anywhere below.
77. Snowball Imp (Frozen)
    - PASS / FAIL: Snowball art flies with a soft shadow; a frosty landing mark the size of the hit grows under it. Landing: snow impact puff, then the ice patch (TP_Ice) the size of the slow zone. No white disc / ring.
78. Sack Lobber (Ox Pit, Burning, Frozen)
    - PASS / FAIL: Sack art flies, lands, sits (sack art, not a code sprite), thumps, rice grains are grain art, rice patch fits the zone. Burning rice looks scorched, Frozen rice darker.
79. Ice Sniper Wraith (Frozen)
    - PASS / FAIL: Flak pop at the burst point; shards / flakes use the new chill art.
80. Bomber (Burning)
    - PASS / FAIL: Scorched blast mark with embers the size of the blast radius; no flat ring.
81. Spawn
    - PASS / FAIL: A soot ring with ember ticks the size of the enemy's body circle while it spawns.
82. Storm Ring
    - PASS / FAIL: The persistent field is a teal broken ring at the aura radius; the old aura sprite is hidden while ON and comes back when the skill ends. The strikes look as before.
83. Pyromancer pact / Zhong Kui
    - PASS / FAIL: Fire trail behind the dash fits its width; meteor warning circle the size of the blast; inferno ring at the aura radius; anchor pool and Sin #19 patch fit their radius.
    - PASS / FAIL: Zhong Kui army lane follows the lane length / width (NOTE: nothing in game starts the army today; check when it is hooked up).
84. Hero + LevelUp
    - PASS / FAIL: Hold and dash rings are subtle but visible; the LevelUp ground ring is dusty gold, not an opaque ring.
85. All
    - PASS / FAIL: Each t2002 switch OFF brings back the t1998 draw for that effect.
    - PASS / FAIL: Effects read but blend with each floor; sizes match the hitboxes.
    - PASS / FAIL: No Console errors, no pink / missing materials in the Editor (never tested in the Editor yet).

## L. t2003 review fixes (2026-12-03, UTC+7)
Defaults ON (9 switches, header "t2003 HFX review fixes"). Check on Frozen, Ox Pit, Burning, Mortar. Clips: `Docs/previews/t2003_*.mp4`.
86. Frozen ice patch + landing mark (Snowball Imp, Sack Lobber)
    - PASS / FAIL: The ice patch is clearly visible at 1x on Frozen (not faint). The landing mark is fully visible within the first fifth of the throw and darker than before; it still has soft edges.
    - PASS / FAIL: No hard black core in the landing mark (t2003b: `TP_Land` v2). Soft darker-in-the-middle pool. On Ox Pit the mark should still read at 1x (MatDark 1.9).
87. Meteor warning (Pyromancer pact, Ox Pit and Burning)
    - PASS / FAIL: The warning circle reads clearly on the Ox Pit and Burning floors during the wind-up; Mortar and Frozen look as before.
88. Hero dash / hold rings
    - PASS / FAIL: Both rings are visible around / under the hero (they are the hitbox size, so partly under the sprite). Say if they should be drawn bigger than the hitbox.
89. Ice Sniper size
    - PASS / FAIL: The Ice Sniper (Frozen) is no bigger than the other demons, in the room and in the lineup (`t2003_sizecmp_frozen.mp4`). Its hitbox is unchanged.
90. Burst bullets follow the throw
    - PASS / FAIL: Snowball chill shards (3) fly on in the throw's direction, fanned, not in a ring.
    - PASS / FAIL: Sack rice grains (5) fan in the direction thrower -> landing point, not toward the hero.
    - PASS / FAIL: Ice Sniper flakes (6) fan along the shard's direction; at a wall they come back into the room (ricochet).
    - PASS / FAIL: Flakes and rice grains are clearly bigger (1.75x) and the art is the same. Snowball chill shards are only about 1.25x (t2003b; 1.75 was too big).
91. Hitbox (balance)
    - PASS / FAIL: Flakes / rice hit at 0.34 u (was 0.28, +21 %). Shards hit at 0.3125 u (was 0.29, +8 %). Confirm that is OK, or switch `burstHitScale2003` OFF.
92. Spread values (assumed)
    - PASS / FAIL: 60 deg (shards, rice) and 90 deg (flakes) feel right; tune `snowShardFanDeg2003`, `sackRiceFanDeg2003`, `isFlakFanDeg2003`.
93. Snowball shard travel (t2003b, assumed)
    - PASS / FAIL: The 3 shards slide about twice as far as before (~3 u, was ~1.5 u). Tune `snowShardSpeed2003` (7) and `snowShardDrag2003` (1.4). Life is still 1.4 s.
94. All
    - PASS / FAIL: `strengthFx2003`, `burstFanFx2003`, `iceSniperScale2003` = 1, `burstScale2003` = 1, `snowShardScale2003` = 1, `snowShardSpeed2003` / `snowShardDrag2003` = 5 / 2.2, `flakRicochet2003` OFF each bring back the t2002 behaviour.
    - PASS / FAIL: No Console errors, no pink / missing materials in the Editor (never tested in the Editor yet).

## M. t2007 roll feel (2026-12-03, UTC+7). Default ON (`rollFeel2007`). All values assumed, VH decides after playing
Compare with `rollFeel2007` OFF in the Inspector (OFF = the t1980 roll). Details: Docs/Gungeon_Balance.md section 7.
95. Roll length and speed
    - PASS / FAIL: Space / pad B gives a short, fast roll: it starts with a burst and slows to a stop, about 0.5 s in total, about 4.5 u (about one second of walking). It is clearly noticeable, not a slow slide.
    - PASS / FAIL: Compared with `rollFeel2007` OFF, the new roll is faster at the start and shorter overall (0.5 s vs 0.7 s).
96. I-frames and the vulnerable end
    - PASS / FAIL: You pass through bullets for about the first 0.3125 s (about 62.5 % of the roll, most of the distance) and can be hit in the last 0.19 s.
    - PASS / FAIL: The hero stops for a very short moment at the end (0.08 s), can't walk or roll in it, and you can roll again right after.
    - Is the landing too safe? About 91 % of the distance is covered with i-frames (t2008). Tune `rollCurveExp2007` (1.8), `rollEndLagS2007` (0.08), `rollIFrameS2007` (0.3125), `rollTimeS2007` (0.5), `rollDistU2007` (4.5).
97. Pact / sin procs and the dash ring
    - PASS / FAIL: Pact Pyromancer fire trail and Sin 19 still proc about once per 1.2 s while rolling, Thunder Step still blinks (and ends the roll at once), a kit movement slot procs once. (t2009: the old HFX dash ring and the white take-off burst are now hidden during a roll; `rollFxHideOldDisc2009` / `rollFxHideOldBurst2009` OFF bring them back.)
98. Hero roll art (t2008: HA's 8x5 sheet is in; Linux-player smoke passed, still needs a human / Editor look)
    - PASS / FAIL: With `Hero36/hero_36_roll.png` (8 cols x 5 rows, plus `hero_36_roll_outline.png`) the hero plays the roll rows by progress (side / up / down / up-diag / down-diag), faces the roll direction (west is the mirrored east; up and down keep the last facing), the frames end when the roll ends, the outline draws, and the trait overlays are hidden while rolling and come back after.
    - PASS / FAIL: The pivot does not jump against idle and walk (grounded frames sit 1 art-px below the pivot, same as the 36 px base sheet).
    - PASS / FAIL: With no roll sheet nothing changes (hero slides as before).
99. Roll FX (t2009: HFX's roll FX are wired. Smoke passed in the Linux player; needs a human look in the game. All toggles are in HellordTuning, header "t2009 roll FX")
    - PASS / FAIL: Take-off: a dark scuff kicks up under the feet and a few small dust bits fly backwards. No white burst and no pale dash disc any more.
    - PASS / FAIL: (t2010 v2) The streak is a soft, floor-tinted dither (not a hard black line) on Ox Pit, Frozen, Burning, Mortar, east / west and on diagonals; it is gone by 0.5 s. On up / down rolls the centre row may still look like a thin dark line for a moment: note it.
    - PASS / FAIL: (t2010 v2) On Frozen the two echoes are clearly lighter than the blue floor and read at 1x. The kick scuff fans out backwards and breaks up in about 0.3 s, the dust chunks and puff travel away from the feet (not a blob stuck to the floor), and the dust colour follows the floor (grey stone, blue, red, sand). In the brown dirt rooms of Ox Pit the dust is a bit cool (assumed, see Decisions t2010).
    - PASS / FAIL: While invulnerable: a ground streak grows behind the hero and stops growing when the i-frames end. Two pale steel copies of the roll pose (echoes) stay where they dropped and do not blink. They are the "can't be hit" read. They fade together when the i-frames end.
    - PASS / FAIL: I-frames end (about 0.31 s): a small ring opens under the feet with one short light pop, and dust kicks out sideways. This is the "can be hit again" read. It should match the moment bullets start hitting.
    - PASS / FAIL: The slide ends (about 0.43 s): a small puff where the hero stops. Everything is gone by about 0.75 s.
    - PASS / FAIL: All four floors (Ox Pit, Frozen, Burning with a few orange embers, Mortar): the ground marks look pressed into the floor, not pasted on. The echoes and dust are readable but quieter than enemy bullets and tells.
    - PASS / FAIL: Rolling west mirrors the echoes; diagonal, up and down rolls look right (the streak follows the direction, the echoes sit behind the hero).
    - PASS / FAIL: Thunder Step blink mid-roll: no stop puff, the streak fades early. The ring + dust appear where you land once the i-frames run out (`rollFxBlinkRing2009`, assumed).
    - PASS / FAIL: Each toggle removes only its own piece. `rollFx2009` OFF = no roll FX and the old disc + burst back. `rollFxHooks2007` OFF = no roll FX either.
    - PASS / FAIL: No frame hitch when rolling a lot (CPU-drawn FX; the Linux player showed about 1.4 ms per frame on average, with spikes up to about 9 ms). No Console errors.
100. Off switch
    - PASS / FAIL: `rollFeel2007` OFF gives exactly the t1980 roll (0.7 s, 4 u, linear). `gungeonRoll1972` OFF gives the old 1.2 s cooldown dash. No Console errors (never tested in the Editor yet).

