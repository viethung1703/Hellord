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
