# Hellord: enemy redo, Gungeon style (v2 implemented in t1967)

**Status:** v2 IMPLEMENTED in code by t1967 ([pt1967u] VH: "ok try it"). It compiles clean, but it has NOT been play-tested in Unity (the licence has expired) and is not packaged, committed or pushed. See "t1967: what was built" below. The sections after it are the design it was built from.
**Date:** 2026-12-02 (UTC+7). **Asked by:** VH [pt1965u] "redo enemies, gungeon style, research and give me ideas".
**v2 (same day, [pt1966u]):** VH: do not redo skins; use the old skins and redo how enemies attack, spawn and behave. **No new art and no new skins.** Every Gungeon-style behaviour in this doc now lives on an existing sprite.
**Rule:** VH designs everything. Every number below is a starting guess, kept as data, not a decision.
**Diagram:** `Enemy_Redo_Gungeon_Patterns_DIAGRAM.png` (same folder). It is a labelled MOCKUP / diagram, not game art. v2 relabels the six panels to the existing enemies that now own those patterns.

---

## t1967: what was built (2026-12-02, UTC+7)

- **Toggle:** `HellordTuning.enemyRedo1967` (default on). Off restores the old v0.0.49 / v0.0.44 / v0.0.37 enemy behaviour. The Test menu → ENEMIES tab has a session-only flip.
- **Data:** every speed, count, tell, range and size is in `HellordTuning` → "t1967 enemy redo". Decals and hit tests read the same live fields.
- **Code:** `Assets/Hellord/Scripts/Runtime/HellordEnemyRedo1967.cs` (new), with small hooks in `HellordV49.cs`, `HellordV44.cs`, `HellordV37.cs`, `HellordGame.cs`, `HellordFloor.cs`, `HellordGossipImp.cs`, `HellordTestMenu.cs` and `HellordTuning.cs`.
- **Defaults** are logged as "assumed for now" in `Decisions_for_VH.md` (t1967).
- **Tester checklist:** `Test_enemy_redo.md`.
- **Pattern sim (not the game):** `previews/t1967_enemy_redo_pattern_sheet_SIM.png` and `previews/t1967_enemy_redo_patterns_SIM_60fps.mp4`.

| Enemy (skin) | Built behaviour (starting numbers) |
|---|---|
| Imp (floor 2+) | Keeps the lunge. At 4-8 u: 0.5 s pause + glint, then 1 bullet at 8 u/s (no lead), cooldown 2.8 s. The doc's 0.35 s became 0.5 s (min tell). |
| Ghoul (floor 2+) | Keeps the grab. While the grab cools down, at 3-5 u: 0.5 s pause, then 1 bile bullet at 5 u/s, cooldown 3.5 s. |
| Brute | Step (0.5 s lane tell), then a 0.7 s plant with the aim snapped to 8 directions and a 90° sector decal. Fires 9 bullets in a 90° arc at 8 u/s, plus the old cleave. |
| Splitter | 2 children land 1.5 u apart and lunge (floor 2+). |
| Frost Brute, Snowball Imp, Sack Lobber | Unchanged attacks. They now follow the spawn no-fire, bullet budget and modifier rules. |
| Elite Wraith | Keeps the blink, X-slash (tell now 0.5 s) and 2 rings. Elite/Curse rooms: then a 1.0 s arm-line tell and a 3-arm spiral for 3 s (a shot per arm every 0.2 s, 6 u/s, 65°/s). Other rooms: 50% chance the X-slash adds a reflection disc 3-5 u from you (0.9 s), which bursts into an 8-ring at 7 u/s. Never both together. |
| Hook Thrower | Keeps the hook. 8 bullets orbit at 2.6 u (120°/s) and vanish with it (the flagged exception), refilling 6 s after they are all gone. As the last shooter alive: 0.8 s red flash, then a big bullet at 10 u/s with 0.5 lead. |
| Gossip Imp | Keeps the aim-scramble shout. 50% of its attacks are a 0.7 s floor glyph (+ or ×, 4 points per arm) that fires outward at 6 u/s, with gaps between the arms. |
| Frost demon (variant 1) | Every 4 s: a 0.8 s code inflate, then 10 slow chilling bullets (3 u/s, 4 s life) from inside a 2 u disc. |
| Bomber (variant 2) | Line of 5 blasts (1.2 u radius, 1.5 u apart; first at 0.5 s, then every 0.35 s, each with its disc tell). Killed → runs away from you. Self-detonated → runs at you. |
| Frost Caster | Keeps the 3-bolt fan. Elite/Curse rooms (dash-check token): 0.7 s ring tell, then 3 rings of 10 shards (0.35 s apart, 5 u/s, +12° each) that stick to the walls for 1 s, flash, then re-aim at you at 7 u/s. The invulnerable lid is dropped. |
| Fire Wheel | Keeps the roll. Nest/Curse rooms, 60% of attacks: plants, plays the spin row (0.8 s, arm-line tell), then a 2 s 4-arm cross (one bullet per arm every 0.28 s, 4 u/s, 45°/s), then the dizzy row for 2 s. |
| Imp Gunner | 0.5 s cone tell, then a 5-bullet fan 14° apart at 10 u/s, lead 0.3, cooldown 3.2 s (3 bullets on floor 1). Floor 3+: 35% wide variant, 5 at 20°, then 4 offset 0.25 s later. |
| Archer, Ice Sniper | Same laser (0.8 s / 1.0 s), behind the room's sniper token: one sniper shot at a time, held 0.8 s after the shot. |
| Ember Spitter | 65%: 6 pearls orbit at 1.4 u for a 1.0 s gather, then launch one by one (0.12 s apart, 11 u/s, lead 0.5). 35%: the old 2 lava grenades. |
| Flame Wraith | 3 hops (0.3 s flash and a lane decal, 3 u each), then the 0.5 s ring tell and the 16-ring with 4 gaps. The second ring comes only from floor 4 (or with Echo). |

**Room rules built**
- Spawn reticle (0.8 s) on fresh shooters. Wave demons appear only after their reticle.
- 1 s no-fire after any spawn.
- Committed tells: a stagger no longer pauses a started tell.
- Shooters hold fire above 45 live bullets. The pool is 80 while the redo is on.
- One sniper shot at a time. One dash-check pattern (Frost Caster rings) per 4.5 s.
- Elite rooms: authored waves (elite + guards, then 2 shooter waves, by theme). Curse rooms: 3 authored drops on top of the horde. Wave demons spawn 5-10 u from you (elites need room space).

**Modifiers built** (rolled once per shooter, Elite Wraith or Brute; chance by floor)
- **Cursed:** crimson tint, dark-red bullets with black cores, ×1.5 bullet damage, ×2.5 HP, ×1.25 fire rate, black smoke puffs. Chance by floor: 0 / 2 / 5 / 10 / 25%.
- **Final Gasp:** ember glow pulse, then a 6-ring at 6 u/s on death. Chance: 0 / 15 / 20 / 25%. Not on Brutes.
- **Echo:** every shot repeats 0.6 s later, rotated 11°. Chance: 0 / 0 / 10 / 15 / 20%.

**Not built / differences from the doc**
- Ember pearls cannot be popped by your hits. Your projectiles don't collide with enemy bullets in this codebase.
- Echo does not copy Frost Caster wall-stick shards or orbit bullets.
- The Elite room guard count comes from the wave text, not `EliteGuardCount()`.
- Bullet counts in the new patterns are fixed data. They don't scale with Intensity (the old bursts and rings still do).
- Herder, Hell-cat and Calf are not wired. Hound and Skeleton are not in `HArt`.

---

## v2: existing skins only (read this first)

VH's note: the current enemies feel boring because they mostly walk into you. The fix is **behaviour, spawn and tells**, not new bodies. The v1 list (E1 Paper Servant through B5 Hanba as new named demons) is **superseded**. The best of those patterns is folded onto the roster we already have. Spawn rules, elite modifiers (Cursed is a shader tint, which VH said is fine), the data schema and the **A + B-lite** bridge are unchanged; they are in the later sections.

### v2 in one minute
- Keep every current sprite. Recolour tints that already exist (fire, frost, bone, bomber) stay as the only visual difference between variants that share a sheet.
- Sell tells with what we already have: **pause**, **squash/stretch**, **tint pulse**, **floor / laser / disc tells**, and the **real attack rows** on the few sheets that have them (Frost Caster, Fire Wheel, Herder, Calf).
- Imp becomes a Bullet Kin (walk, one readable shot, lunge up close). Imp Gunner becomes the shotgun fan. Brute slams a 90° bullet arc. Hook Thrower gains a chain orbit. Gossip Imp paints glyph barrages. Flame Wraith hops then fires the gapped ring. The bomber's death becomes a line of explosions. Elite Wraith keeps the blink and adds a spiral in Elite rooms.
- Three v1 ideas cannot be sold honestly as a *body*: the Lead Maiden coffin lid, a lantern turret silhouette, and a unique Hanba / fox / soup-maid look. Their *patterns* still run on Frost Caster, Fire Wheel and Elite Wraith / Herder.

### Frame inventory (checked in `Assets/Hellord/Resources/HellordArt` and `HArt.cs`)

Most of the Ox Pit roster is a **24-frame horizontal strip**: walk south 0-3, east 4-7, north 8-11, west 12-15 at 12 fps, death 16-23 at 12 fps. There is **no attack row and no hit frame**. The hit flash is a HordeFX material swap, so we can still pulse `SpriteRenderer` colour for a tell. The last death frame is empty on purpose.

| Sheet | Cell / frames | What the frames actually are | Used today by |
|---|---|---|---|
| `enemy_imp_v2` | 31x38, 24 | walk 4 dir + death. No attack row. | Imp, Imp Gunner (fire tint), Snowball Imp (frost tint), Ember Spitter (fire tint), Archer fallback (bone tint) |
| `enemy_shambler_v2` | 22x39, 24 | walk 4 dir + death. No attack row. | Ghoul, frost / bomber variants of Ghoul |
| `enemy_brute` | 47x50, 24 | walk 4 dir + death. No attack row. | Brute, Frost Brute (frost tint) |
| `enemy_wraith_v2` | 24x41, 24 | walk 4 dir + death. Floats; bob and shadow are baked in. No attack row. | Elite Wraith, Flame Wraith (fire tint), Ice Sniper Wraith (frost tint) |
| `enemy_splitter` / `enemy_split_child` | 60x40 and 27x25, 24 | walk 4 dir + death. Splitter spawns 2 children at death frame 4 (VH: 2, not 3). | Splitter, Split Child |
| `enemy_archer` | 38x38, 24 | walk 4 dir + death. No draw / release row. | Archer (sheet exists; code falls back to a bone-tinted Imp if it fails to load) |
| `enemy_hellcat` | 46x30, 24 | walk 4 dir + death. No pounce row. In Resources and `HArt`, **not spawned**. | unused |
| Hook Thrower placeholder | 24x34, 24, code-drawn | walk 4 dir + death squash. The hook itself is FX (`HookWindup`, `HookChainFX`), not a frame. | Hook Thrower |
| Gossip Imp placeholder | 24 frames, code-drawn | walk 4 dir + death. The shout is FX (`GossipHookFX.Shout`). | Gossip Imp |
| `enemy_frost_caster` | 38x32, 96 (8x12) | **idle S/E/N, walk S/E/N, cast S/E/N, hurt S/E, death S**. West = east flipped. This is the best attack-tell sheet we have. | Frost Caster |
| `enemy_fire_wheel` | 40x40, 40 (8x5) | **roll, spin (wind-up), dizzy, hurt, death**. All east, west = flipped. | Fire Wheel |
| `enemy_herder` | 38x35, 41 | walk 4 dir, **whip east 16-21, west 22-27, south 28-32**, death 33-40. No north whip (use south or east). Designed to haste allies on whip frame 3. In Resources and `HArt`, **not spawned**. | unused |
| `enemy_calf` | 34x34, 54 | walk 4 dir, **wind-up east/west 16-29 (~0.58 s), charge east/west 30-37, stun east/west 38-45**, death 46-53. In Resources; today the Ox-Head herd uses a different hazard sheet. | unused as an enemy |
| `enemy_bloater` / `enemy_rice_ghost` / `enemy_grinder_monk` | 38x32, 96 | same layout as Frost Caster (idle / walk / cast / hurt / death). | Mortar floor only. Leave them there; do not steal them for the 3 floors. |
| `enemy_hound` / `enemy_skeleton` | 520x21 and 360x24 | present in Resources, **not in `HArt`**, older preview-quality side strips, not the 4-direction v2 layout. Do not depend on them. | unused, not recommended |

**How to sell a tell on a walk-only sheet (the 24-frame group):** freeze on one walk frame (stop-to-shoot), squash Y to about 0.85 for the wind-up and stretch to about 1.1 on release, pulse the tint toward white or the floor colour, and always show the ground / laser / landing-disc tell for at least 0.5 s. That is a code pose, not new art.

### Shared skins: how they read apart

When two enemies share a sheet, they must differ by **behaviour + tint + bullet colour + standoff**. No new silhouette.

**Imp sheet (`enemy_imp_v2`)**
| Enemy | Tint (already in code) | Job | Bullets | Standoff |
|---|---|---|---|---|
| Imp | none (base) | fodder: walk in, 1 shot, lunge | 1 orange/bone orb, 8 u/s | walks into you |
| Imp Gunner | fire | shotgunner | 5-bullet fan, 10 u/s, orange | plants at 5-7 u |
| Snowball Imp | frost | grenade | frost snowball, landing disc, ice patch | plants at 6-8 u, lobs |
| Ember Spitter | fire (stronger gain than Gunner) | pearl stream / lava lobs | 6 orbiting embers then a stream, or 2 lava grenades | plants at 6-8 u |
| Archer (fallback only) | bone | sniper | 1 fast arrow after a laser | plants at 8-10 u |

Imp Gunner and Ember Spitter are both fire-tinted Imps. Keep Ember's tint hotter (the code already uses a higher recolour gain) and give it **orbiting embers around the body** during the tell, so it never looks like a second Gunner.

**Wraith sheet (`enemy_wraith_v2`)**
| Enemy | Tint | Job | How you read it |
|---|---|---|---|
| Elite Wraith | none (white) | blink duelist + rings, spiral in Elite rooms | blinks behind you, X-slash, then rings / spiral |
| Flame Wraith | fire | mobile ring caster (Guihuo) | hops three times, then a 16-ring with 4 gaps, lava-red bullets |
| Ice Sniper Wraith | frost | sniper | plants, ice-blue laser, one 28 u/s shard, no hop and no blink |

**Brute sheet (`enemy_brute`)**
| Enemy | Tint | Job |
|---|---|---|
| Brute | none | charge step, then a 90° slam *bullet* arc plus the existing cleave, stuck 1 s |
| Frost Brute | frost | ice dash that leaves a slick, then a slam ring (already the plan) |

**Ghoul sheet:** base Ghoul grabs; frost Ghoul (v37 variant 1, Frozen) exhales a slow mist cloud; bomber Ghoul / Imp (v37 variant 2, Burning) is the fuse-and-line bomber.

### Remap table (every current enemy)

Numbers are starting guesses, untested. Floor 1 early rooms stay melee-only, as they do now. All patterns obey the §4 dash budget (at most one `dashCheck` and one Snipe token at a time).

**Imp** — *folds E1 Paper Servant / Bullet Kin into the base fodder, same sheet.*
- Role: T1 fodder. Movement: walks at you in packs, as now.
- Attack: at 4-8 u, pause 0.35 s (white eye-flash + squash), fire **1 bullet at 8 u/s, lead 0**, cooldown 2.8 s. Inside 3 u, the existing 0.4 s lunge with a red lane tell.
- Counter: walk sideways for the shot; step off the lunge lane. No dash needed.
- Tell on this sheet: freeze a walk frame, squash, tint pulse. Packs still arrive from more than one side.
- Inspired by: Bullet Kin.

**Imp Gunner** — *folds E2 Yecha / Shotgun Kin. Fire-tinted Imp.*
- Role: T1-T2 pressure shooter. Movement: walks to a 5-7 u standoff, then plants.
- Attack: 0.5 s tell (squash, cone flash on the floor, muzzle tint), then a **5-bullet fan, 14° apart, 10 u/s, lead 0.3**, cooldown 3.2 s. A late-floor "wide" roll: 5 at 20°, then 4 offset 0.25 s later (Blue Shotgun Kin).
- Counter: stand in a gap (about 1.5 u at 6 u range) or step outside the cone; dash through only at close range.
- Tell: pause + squash + cone decal. Death burst is modifier M2, not default.
- Inspired by: Shotgun Kin.

**Ghoul** — *keeps the grab; slightly less "just walk in".*
- Role: T2 blocker. Movement: slow walk-in.
- Attack: existing reach grab, 0.5 s arms-up (squash + ring tell), 1 s hold at 30% speed. New: if it is 3-5 u away and the grab is on cooldown, a 0.5 s pause and **1 slow bile shot, 5 u/s**, so mid-range is not empty.
- Counter: dash out of the grab; walk sideways from the slow shot. Kill or keep moving.
- Tell: freeze + squash + ring decal. No attack row on this sheet.
- Inspired by: the grab is ours; the spit is a light Mutant Bullet Kin nod.

**Brute** — *folds E3 Niutou Pit Guard / Gun Nut. Same sheet.*
- Role: T3 positional heavy.
- Attack: existing 3 u charge step (0.5 s lane tell), then a **0.7 s plant**, the floor sector **snaps to 8 directions**, and a **90° arc of 9 bullets at 8 u/s** plus the existing 120° cleave. Stuck 0.9-1 s (vulnerable). Cooldown 4 s.
- Counter: step 2 u out of the sector, or dash through; punish the stuck window.
- Tell: pause on a walk frame, squash down, sector decal, tint pulse to orange-white. The 8-way snap is what makes it readable (Gun Nut).
- Inspired by: Gun Nut.

**Frost Brute** — *frost-tinted Brute, already a kit. Keep, do not replace.*
- Role: T3 Frozen closer. Ice-dash 6 u (0.7 s lane tell) leaves a 3 s slick, then a slam ring radius 2 u.
- Counter: leave the lane; the slick is the anti-kite. Dash if you are already on it.
- Tell: same plant-and-squash as Brute, ice-blue lane and tint.
- Inspired by: a closer with lingering denial (Lead Cube / ice trail), not a new body.

**Splitter / Split Child** — *folds E4 Hundun / Blobulon. Same sheets. VH already locked 2 children, not 3.*
- Role: T2 split puzzle, then T1 children.
- Attack: still no bullets from the parent. On death frame 4, spawn **2 children 1.5 u apart** (wider than today's ±13 px if needed so one AoE tick does not clear both). Each child gets the existing short aimed lunge (0.4 s lane) on spawn.
- Counter: kill it against a wall or inside an AoE; finish the children.
- Tell: the death frames already sell the burst. Children use a lane tell on the lunge.
- Inspired by: Blobulon (2-stage here, because the sheet and VH say 2 children).

**Elite Wraith** — *keeps blink + X-slash + rings; folds B5 Hanba spiral into Elite / Curse rooms. Same sheet.*
- Role: T4 priority duelist.
- Attack: blink behind, 0.6 s X-tell, cross slash; then two 8-bullet rings at 8 u/s, the second rotated 22° after 0.3 s (already planned). **Elite and Curse rooms only:** after the rings, a 1.0 s tint pulse and a **3-arm spiral for 3 s** (1 shot / 0.2 s / arm, 6 u/s, 65°/s sweep, about 45 bullets). Cooldown 5 s. `dashCheck` is off; you walk the lane between arms.
- Counter: bait the blink, punish; step into ring gaps; walk the spiral lane.
- Tell: the blink is an alpha / tint fade (the wraith already floats, no new hop sheet). X-slash is the existing floor X. Spiral: long white-gold pulse and three glowing floor arms before shots start.
- Inspired by: Hollowpoint (blink) + ring casters + Poopulon / Agonizer (spiral).
- Honest limit: it will not look like a drought fiend. The pattern is the identity.

**Hook Thrower** — *folds E5 Chain Jailer / Chain Gunner. Same placeholder skin + existing hook FX.*
- Role: T2-T3 range control.
- Attack: keeps the hook (0.6 s laser, 24 u/s, pull, dash breaks it). **New:** 8 bullets orbit at 2.6 u, 120°/s, as a moving "do not touch" zone while it is alive (attached, they vanish when it dies — the small exception to no-cancel). If it is the last shooter, eyes flash 0.8 s and it **hurls the hook-end** as a big bullet at 10 u/s, lead 0.5, then retracts.
- Counter: stay out of the 3.2 u aura; dash the hook; kill it from range.
- Tell: existing HookWindup whirl over the head + lane. Orbit is the bullets themselves. The placeholder has no throw pose; the FX already sells it.
- Inspired by: Chain Gunner.

**Gossip Imp** — *folds E6 Talisman Scribe / Bookllet. Same placeholder + shout FX.*
- Role: T1-T2 positional caster.
- Attack: 0.7 s tell: a **glyph outline draws on the floor** (cross, well-grid or X — no swastika-like shapes), then that shape fires at the lead point, 6 u/s, gaps built in. Cooldown 4 s. The existing Silence can sit on one "seal" bullet or on the old cone as a rare roll.
- Counter: stand in a gap in the glyph; one dash crosses a single line.
- Tell: floor glyph + the existing shout ring FX + a plant. The placeholder has no cast row.
- Inspired by: Bookllet.

**Frost variant (v37 variant 1, Frozen, any base type it currently tints)** — *folds F4 Fungun mist onto the existing frost recolour, especially on Ghoul.*
- Role: area denial modifier, not a new body.
- Attack: every 4 s, a 0.8 s inflate (scale up slightly, ice tint pulse) and a **cloud of 10 bullets at 3 u/s, life 4 s, in a 2 u disc**, plus the existing ice-slick trail and death ice patch. Low damage, chill.
- Counter: walk around the clouds or dash through; this is the anti-kite.
- Tell: scale pulse + ice tint. No new frames.
- Inspired by: Fungun.

**Bomber variant (v37 variant 2, Burning, Imp or Ghoul)** — *folds B3 Baozhu / Nitra. Same fire recolour and fuse ring.*
- Role: positioning fodder.
- Attack: keeps the fuse tell. Change the payoff: on death or detonation, a **line of 5 explosions, 0.35 s apart, 1.2 u radius**, in a fixed direction **away from the killer** (if the hero is inside 3 u when it lights, the line aims along the killer-to-bomber line flipped).
- Counter: kill at range and step off the line. Where you stand when it dies matters.
- Tell: existing fuse ring + spark tint. No new frames.
- Inspired by: Nitra / m80.

**Frost Caster** — *keeps the locked 3-bolt fan; folds F1 Lead Maiden rings as a second pattern. Same PixelLab sheet, real CAST rows.*
- Role: T1-T2 Frozen zoner. Movement: existing band (back off if too close, close in if too far, otherwise strafe).
- Attack A (default, VH's 3-bolt rule): plant, play **cast rows 6-8**, 0.5 s+ tell, **3 bolts at 9 u/s, 50° fan**.
- Attack B (Elite / Curse rooms on Frozen, or from floor 3): play the same **cast rows**, 0.7 s tell, **3 rings of 10 shards, 0.35 s apart, 5 u/s, +12° per ring**. Shards stick to walls for 1.0 s, flash, then re-aim at the hero at 7 u/s. This is the Lead Maiden *pattern* without a coffin body.
- Counter: walk through the fan's gaps; when shards unstick, dash or break line behind a pillar (`dashCheck` on the unstick).
- Tell: the cast animation is the tell. Floor rings mark the stick points.
- Inspired by: a stop-to-shoot caster, plus Lead Maiden's wall-stick rings.
- Honest limit: **the invulnerable closed lid cannot be sold.** There is no lid or open/close row. Do not fake a coffin. Optional weak stand-in, only if VH wants it: a cyan tint and a small squash while "charging", vulnerable the moment the cast row starts. I would rather drop the invulnerability than lie about a lid.

**Fire Wheel** — *keeps the roll; folds B4 turret cross as a Nest / Curse room mode. Same sheet.*
- Role: T3 lane charger in normal rooms; planted turret in Nest / Curse rooms.
- Attack A (Hunt, Fight, Survive): existing lead-aimed roll, **spin row** as the  wind-up, lava streak, dizzy row on recover. Optional thin side-wake of slow sparks (Bullet Shark), no new body.
- Attack B (Nest / Curse only): it **does not roll**. It plants, plays the **spin row for 0.8 s**, then a 2 s burst: **4 arms, 1 bullet per arm every 0.28 s (7 per arm), 4 u/s, emitter turning 45°/s**, then the **dizzy row** for 2 s.
- Counter: A: leave the lane, punish dizzy. B: walk the slow spiral lanes, or kill the wheel to end it.
- Tell: spin and dizzy frames already exist. That is why this pattern lives here, not on a lantern we do not have.
- Inspired by: the roll is ours; the turret is Tombstoner / Cubulon.
- Honest limit: it will not look like a lantern. Same wheel, two room-gated jobs. If that reads as confusing in play, drop mode B and keep the roll only.

**Archer** — *keep as the Snipe family. `enemy_archer` sheet (walk + death only).*
- Role: T1 sniper. Movement: plants at 8-10 u, kites if you close.
- Attack: laser tell at least 0.8 s (tracks 0.5 s, then locks), **one 26 u/s pierce arrow**. Global `fastShotToken`: only one Snipe in flight or tell at a time. The deferred "elite volley x3" stays deferred, or becomes a late-floor Echo (M3) of a single arrow, not a new pose.
- Counter: leave the locked line, or break line of sight. Dash only if you are already on the line when it locks.
- Tell: the laser *is* the tell. On this sheet, freeze a walk-east/west frame and squash as if drawing. There is no draw/release row.
- Inspired by: Sniper Shell.

**Snowball Imp** — *keep the grenade. Frost-tinted Imp.*
- Role: T1 Frozen grenadier.
- Attack: existing lob, landing disc r 2 u for the full 0.8 s flight, lands at the lead point, chill, ice patch 3 s. No change required; this is already a Gungeon-style grenade (Grenat / lob).
- Counter: walk out of the disc; the patch is anti-kite.
- Tell: landing disc + frost tint + plant/squash. No attack row.
- Inspired by: grenade / area lobbers.

**Ice Sniper Wraith** — *keep the frost sniper. Frost-tinted Wraith. Do not also give it blink (that is Elite's job).*
- Role: T2 Frozen sniper.
- Attack: 1.0 s ice-blue laser (tracks 0.6 s, then locks), **one 28 u/s shard**, 2 chill stacks. Shares the global Snipe token with Archer.
- Counter: leave the locked line.
- Tell: laser + plant + ice tint pulse. Freeze a walk frame; no draw row on the wraith sheet.
- Inspired by: Sniper Shell / Professional (without the explode-on-impact, unless VH wants that as a late-floor roll).

**Ember Spitter** — *folds B2 Taotie / Gunjurer onto the existing fire Imp kit, hotter tint than Imp Gunner.*
- Role: T1 Burning caster.
- Attack: 1.0 s tell, **6 fire pearls orbit at 1.4 u** (visible, a hit pops one), then they fire one by one at the hero, 0.12 s apart, 11 u/s, lead 0.5. Alternate roll (keep the old kit as a 30-40% chance): the existing 2 lava grenades with landing discs and 3 s lava patches.
- Counter: the stream is a line, sidestep once; popping pearls shrinks the volley; walk out of grenade discs.
- Tell: the orbiting pearls *are* the tell, plus plant and a hot tint. No cast row on the Imp sheet. Absorbing the player's bullets stays off unless VH asks (it would touch skill design).
- Inspired by: Gunjurer (without absorb) and the existing ember grenades.

**Flame Wraith** — *folds B1 Guihuo / Muzzle Wisp. Fire-tinted Wraith.*
- Role: T2 mobile ring caster.
- Attack: **3 hops** (0.3 s flash and squash each, 3 u, random directions) then 0.5 s tell and a **16-bullet ring with 4 gaps, 8 u/s**. A second ring (+11°, 0.4 s later) only above floor 3 or with Echo (M3). Burning patch on death, as now.
- Counter: the hops say the ring is coming; step into a gap.
- Tell: hops are **squash + short scale-up + fire tint**, not a new hop row (the wraith sheet has none). The ring gaps are the pattern.
- Inspired by: Muzzle Wisp.

**F2 Fox Mirage / Wizbang** is not a new enemy. Fold a lighter version into **Elite Wraith**: after a blink, it may leave a **reflection** (same wraith sprite, faded tint) with a 0.9 s floor disc, which bursts into an 8-ring at 7 u/s. Reflections die with the real wraith. Used as a roll between slashes, not on top of the Elite-room spiral (token: one of "projection" or "spiral", not both at once).

### Existing unused sheets to wire (not new art)

These are already in the project. Wiring them is using old skins, which is what VH asked for. They are not required for the first pass.

**Herder** (`enemy_herder`, whip rows exist) — *folds F3 Soup Maid / Gunsinger.*
- Role: T2 support. Movement: stays behind shooters; **flees if the hero is within 4 u**.
- Attack: plays **whip** (east/west/south rows). On whip frame 3, buff one nearby demon for 8 s: +35% fire rate, +25% move, visible tether. **Cancel the whip and run if hit**, as Gunsinger does.
- Counter: kill or slap the Herder first.
- Tell: the whip animation is the tell. This is the one support that does not have to fake a cast with a squash.
- Inspired by: Gunsinger. The sheet was already designed to haste allies and not attack the hero.

**Hell-cat** (`enemy_hellcat`, walk + death only) — *the deferred pounce, now with a sold tell.*
- Role: T1 hit-and-run. Movement: circles at about 4 u.
- Attack: 0.6 s crouch (squash + lane tell, lead 0.6), then a 5 u pounce; back-hop after. Lava paw on Burning if VH wants a tinted cat there.
- Counter: step off the lane.
- Tell: squash + lane. No pounce row; motion is a dash tween.
- Inspired by: Tazie / pounce kin.

**Calf** (`enemy_calf`, wind-up / charge / stun rows exist) — *stampede as a real enemy, not only an Ox-Head hazard.*
- Role: T1 lane runner, called by the Herder or spawned in Ox rooms.
- Attack: play **wind-up (~0.58 s)**, then **charge** in a 1 u lane through the hero's lead point; **stun loop** if it hits a wall. Gone or stunned after one pass; it does not chase.
- Counter: leave the lane; punish the wall stun.
- Tell: wind-up frames already exist. This is the best charge-tell sheet we have after Fire Wheel.
- Inspired by: Bullet Shark / charging lane enemies, and the existing Herder + Calf design.

**Hound and Skeleton PNGs:** do not use them for this pass. They are not in `HArt`, and they are not the v2 4-direction layout.

**Mortar Bloater / Rice Ghost / Grinder Monk:** keep on the Mortar floor, where their cast rows already have a plan.

### v1 names, where they went

| v1 idea | v2 home | Same skin? |
|---|---|---|
| E1 Paper Servant / Bullet Kin | Imp (one shot + lunge) | yes, base Imp |
| E2 Yecha / Shotgun Kin | Imp Gunner | yes, fire Imp |
| E3 Niutou Pit Guard / Gun Nut | Brute (slam arc) | yes |
| E4 Hundun / Blobulon | Splitter (2 children, wider split) | yes |
| E5 Chain Jailer / Chain Gunner | Hook Thrower (orbit + hurl) | yes |
| E6 Talisman Scribe / Bookllet | Gossip Imp (glyph barrage) | yes |
| F1 Coffin Hopper / Lead Maiden | Frost Caster, attack B (wall-stick rings). Lid / invuln dropped or optional tint only | yes, existing caster sheet |
| F2 Fox Mirage / Wizbang | Elite Wraith projection roll | yes |
| F3 Soup Maid / Gunsinger | Herder (whip rows, unused sheet) | existing unused sheet |
| F4 Frost-Mist Bloat / Fungun | Frost variant (esp. frost Ghoul) | yes, existing frost recolour |
| B1 Guihuo Wisp / Muzzle Wisp | Flame Wraith | yes, fire Wraith |
| B2 Taotie / Gunjurer | Ember Spitter (orbiting pearls) | yes, hot fire Imp |
| B3 Baozhu / Nitra | Bomber variant (line of explosions) | yes |
| B4 Spirit Lantern turret | Fire Wheel mode B in Nest / Curse rooms | yes, not a lantern |
| B5 Hanba spiral | Elite Wraith in Elite / Curse rooms | yes, not a new elite body |

### What truly cannot work on an existing skin

1. **Lead Maiden's closed iron-maiden body** (invulnerable lid, opens to fire). No sheet has open/close or lid frames. The *ring-that-sticks-to-walls* pattern is fine on Frost Caster's cast rows. The lid is not.
2. **A lantern (or any new turret silhouette).** The rotating-cross *pattern* can sit on a planted Fire Wheel using its spin / dizzy rows. It will still look like a wheel.
3. **New character silhouettes** from v1 (Paper Servant, Coffin Hopper, Fox, Soup Maid look, Hanba, Spirit Lantern, Chain Jailer look). Behaviours remapped above; bodies dropped.
4. **A real draw/release on Archer or Ice Sniper.** Both sheets are walk + death only. The laser line has to carry the tell, plus a freeze and squash.
5. **Hound and Skeleton** as production enemies, unless VH wants those older preview strips cleaned up later. That would be an art pass, which this v2 does not ask for.
6. **Gunjurer absorbing the player's bullets** is not a skin problem, but it would change how skills work, so it stays off.

Everything else in v1 (spawn reticle, 1 s no-fire after spawn, committed shots, threat budgets, tokens, Cursed / Final Gasp / Echo, A + B-lite, data schema, dash budget) still applies and does not need new art. Cursed is a crimson shader and black-red bullets, which is a tint, not a new skin.

### Questions for VH (v2)
1. A + B-lite for Elite and Curse rooms, still OK, with all patterns on existing skins?
2. Wire the unused **Herder, Hell-cat and Calf** sheets this pass (they are old skins, not new ones), or stay on the currently spawned roster only?
3. Frost Caster attack B (wall-stick rings) in Elite / Curse rooms: OK, with no invulnerable lid?
4. Fire Wheel mode B (planted turret) in Nest / Curse rooms: OK, or keep the wheel as a roller only?
5. Imp's new 1-shot (Bullet Kin) starts on floor 2, with floor 1 early rooms still melee-only, as now?

---

## Archive: v1 one-minute and research (superseded names)

The research in §§1-2, the A/B/C bridge in §3, the bullet language in §4, the modifiers in §6, the room rules in §7 and the sources in §10 are still valid. The **named new demons in §5** (Paper Servant, Yecha, Coffin Hopper, and so on) are **not** going in. Their patterns were remapped in the v2 section at the top. Read v2 first.

## 0. One-minute version (v1, superseded by the v2 section at the top)

- Hellord is already closer to Gungeon than it looks: the view is 40 x 22.5 u, there are only 12-26 demons alive at once and at most 60 enemy bullets. What is missing is **enemy identity**: today most demons walk at you, and the ranged ones are mostly recolours with one pattern each.
- Gungeon's trick is not "more bullets". It is **one readable job per enemy**: a grunt that fires one shot, a shotgunner with a fan, a sniper with a laser, a slam arc, a ring that sticks to walls, a caster that teleports, a support that buffs and runs away. Each has a **tell**, a **shape**, a **speed tier** and one **dodge answer**.
- **Recommended bridge:** keep the fodder sea (Imp, Ghoul, Splitter) and add a small number of **shooter slots** with authored patterns (Option A), and turn Elite and Curse rooms into authored "Gungeon rooms" (Option B-lite). Do not convert everything to "few tough enemies, kill all" (Option C).
- Below: 15 new or reworked demons across the 3 floors, 4 elite modifiers, 9 room rules, and a data schema so sizes, ranges, speeds and tells are all tunables.

---

## 1. What Hellord has today (checked against the code and docs)

### 1.1 Camera, hero, dash (from code)
| Item | Value | Source |
|---|---|---|
| Camera | **640 x 360 art px at 1080p (zoom 3) = 40 x 22.5 world units**, 16 px per unit. `camTargetPx49` defaults to (640, 360). The v0.2 doc proposed 480 x 270 and the v0.0.49 note says "about 512 x 288", but t642u moved it to 640 x 360, and the code is what ships. | `HellordTuning.camTargetPx49`, `HellordGame.CamZoom()` |
| Hero | 100 HP, walk 4.5 u/s | `HellordGame.baseMaxHp`, `baseSpeed` |
| Dash | one dash, 3.2 u in 0.16 s, 0.25 s i-frames, 1.2 s cooldown, no charges, no graze reward | `dashDistU49`, `dashTimeS49`, `dashIFrameS49`, `dashCooldownS49` |
| Alive cap | floor 1: starts at 12, +2 per cleared fight room, max 20. Floor 2: 26, then +6 per floor | `AliveCap49i` |
| Enemy bullets | own pool, 60 max; current bolts: radius 0.35 u, fan 9 u/s, rings 8 u/s | `fcBoltSpeed49`, `eliteRingSpeed49`, `fwrSpeed49`, `frostBoltRadiusU` |
| Intensity | enemy side softened by t679u (about 1.0 on floor 1, about 1.12 on floor 2, +0.12 per floor); mercy valve: lose 40% HP in 5 s and enemy fire rate drops 30% for 4 s | Decisions_for_VH.md, t679u |

### 1.2 Combat v0.2 rules that still hold (from Decisions_for_VH.md and code)
- Bullet hell on both sides is OK; the player scales up too.
- Cooldown dash only: no graze reward, no multi-charge.
- Enemy bullets **do not cancel when their shooter dies**. Storm Ring's edge and Frost Cleave erase bullets.
- Every tell lasts at least 0.5 s (`bp46MinTellS`); tells use the floor's colour.
- Floor 1 keeps early rooms melee only; full kits from floor 2 (`complexFloor49d`).
- Floor order is randomised in code and Mortar is a 4th theme. This doc covers the 3 floors VH named (Ox Pit, Frozen, Burning). Mortar is a later add.

### 1.3 Every enemy that exists now
| Enemy | Where | Today (HP / speed / contact before floor scaling) | Attack today |
|---|---|---|---|
| Imp | all | 9 / 3.0 / 5 | melee; lunge with red lane tell (floor 2+) |
| Ghoul | all | 24 / 2.0 / 8 | melee; reach grab with ring tell, 1 s hold (floor 2+) |
| Brute | Ox, Burning | 70 / 1.3 / 14 | charge step, then cleave, stuck 1 s |
| Splitter / Split Child | Ox | 40 / 1.2 / 10 and 10 / 2.6 / 5 | splits into children on death |
| Elite (Wraith) | timed / Elite rooms | 360 / 1.7 / 12 | blinks behind you, X-slash, two offset 8-bullet rings |
| Hook Thrower | Ox and others | tuning block | hook lane, pulls you |
| Gossip Imp | all | tuning block | 5 u cone, 1 s tell, Silence |
| Frost variant, Bomber variant | by floor | +0 | ice trail; fuse ring |
| Frost Caster (variant 3) | Frozen | recolour sheet + PixelLab sheet | 3-bolt fan (-25, 0, +25 deg) at 9 u/s |
| Fire Wheel (variant 4) | Burning | PixelLab sheet | lead-aimed roll, lava trail |
| Range kits (20% of floor spawns, cap 4 + 0.5 per floor, spawn opposite the last one) | | | Ox: Archer (aim-lock laser), Imp Gunner (3-shot burst). Frozen: Snowball Imp (grenade), Ice Sniper Wraith (laser), Frost Brute (ice dash + slam). Burning: Ember Spitter (2 lava grenades), Flame Wraith (16-ring, 4 gaps, twice), Imp Gunner |
| Art only, not spawned | | Archer, Hell-cat, Calf, Herder sheets; Skeleton and Hound PNGs | Calf only runs as an Ox-Head hazard |
| Bosses | | Ox-Head, Ice Gorilla (Frozen), Qilin Chariot (Burning) | not touched by this doc |

HP and speed above are `SpawnEnemyAt` base values. Hook Thrower and Gossip Imp numbers live in `HellordTuning` and I did not re-read them.

---

## 2. Gungeon research digest

Sources are linked in §10. Wiki numbers are for Enter the Gungeon (ETG) base values; the wiki also lists later versions.

### 2.1 Roster archetypes (what each enemy is *for*)
| Gungeon enemy | What it does (wiki) | Design job |
|---|---|---|
| **Bullet Kin** | slowly walks at you, occasionally one bullet; contact damage; flips tables for cover. Artist: "essentially just a bullet with a face... simplicity is really important for readability" | the baseline grunt; teaches "dodge a single shot" |
| Bullet Kin variants | Bandana = rapid fire; Veteran = quick bursts with **62% predictive aim**; Minelet = hides under hat then rings out (40% predictive); Ashen = fast bullets, 30% chance to hide as a breakable; Mutant = vomits a goop cone; Fallen = 3-shot spread | **one dial changed per variant** (rate, aim lead, speed, count) |
| **Shotgun Kin** | tight spread of 5. Blue: wide 5 then wide 4 right after. Veteran: V-spread of 5 fast bullets at **100% predictive aim**. Red has a 30% chance of a 6-bullet death ring, Mutant always | the pressure enemy; "stand between the bullets" |
| **Sniper Shell / Professional** | red (or green) **laser aim line**, then one high-speed bullet (Professional's explodes into a ring) | fast shot only with a clear tell |
| **Bookllet** (and Necronomicon) | fires bullets in **shapes** (R, N, phi, squares, circles, Xs, clover) that can predict your movement | readable geometry; gaps are part of the shape |
| **Gunjurer family** | Gunjurer absorbs bullets, then fires them plus 6 more, teleports; Apprentice fires rotating shapes; High Gunjurer fires large rings | caster that repositions |
| **Wizbang** | teleports; makes a projection near you that **explodes into a ring** | "leave this spot" tell |
| **Gun Nut** (100 HP) | sword slam fires a **90 degree arc**; can only aim in the 8 compass directions | positional threat; the snap makes it readable |
| **Lead Maiden** (60-100 HP) | hops, **invulnerable while closed**, opens to fire **3 rings of spiky bullets that stick to the walls, then re-aim at you**; explodes on death | timing threat; uses the room itself |
| **Fungun / Spogre** | periodic **clouds** of bullets; poison pool on death | area denial |
| **Gat** | bounces around, deflects bullets, opens to fire 3 spreads of 4 | mobile deflector |
| **Bullet Shark** | charges, **wake of bullets** to its sides | lane threat |
| **Muzzle Wisp** | dashes 3 times in random directions, then a ring of flaming bullets; burning goop on death | movement as the tell |
| **Chain Gunner** (90 HP) | swings a ball and chain made of bullets; if it is the last enemy, it hurls it | big "keep away" aura |
| **Gunsinger / Jammomancer / Ammomancer** | buff, jam or summon for other enemies; **cancel the spell and run if you get close or hit them** | priority-kill support |
| **Blobulon line** | Blobulon (20) splits into 2 Blobuloids (10), each into 2 Blobulins (1) | horde-flavour split chain |
| Spent | 4 HP runner with a lunge; killing one makes more crawl out of the ground | swarm |
| Nitra / m80 | walks at you; on death (or when you get close) a **line of explosions** away from you | positioning on kill |
| Executioner | chaotic spreads, stops to fire 3 bullet chains that attach to walls | stop-to-shoot elite |

### 2.2 How patterns are authored
- **One programmer owns the patterns.** Gameplay programmer David Rubel wrote "all of the enemy and boss behaviors, and their bullet patterns" ([Gameranx](https://gameranx.com/features/id/48447/article/enter-the-gungeon-interview-with-dodge-rolls-dave-crooks-the-past-present-and-future/)). For bosses, an artist or the designer pitches, the team agrees the basics, then Rubel prototypes patterns and "the whole team would give feedback" ([Game Developer Q&A](https://www.gamedeveloper.com/design/q-a-the-guns-and-dungeons-of-i-enter-the-gungeon-i-)).
- **Own bullet scripting.** The team started on BulletML and then built its own ("RubelML") because Gungeon's bullets are not just speed + acceleration: "they need to know where the player is in the room, where the other bullets are... complex movement that's not just based on speed and acceleration, but also game rules" ([MetaFilter quoting a long feature](https://www.metafilter.com/175461/intimidating-whirlwinds-of-bullets); same Crooks quote in [AV Club](https://www.avclub.com/what-other-games-can-learn-from-the-bullet-hell-ge)). The same piece says the game wipes some bullets in certain cases so you never get stuck in an unescapable sea.
- **Shape vocabulary** visible on the wiki: single shot, burst, spread/fan, V, ring, arc, rotating cross/diamond, letter and clover shapes, streams, wakes, clouds, chains, bullets that stick to walls then re-aim, homing clusters.
- **Aim is a per-enemy dial.** Predictive aim appears as 0%, 40%, 62% and 100% on different enemies. A basic grunt only punishes standing still; a veteran punishes running in a straight line. (This matches Hellord's anti-kiting rule in combat v0.2.)
- **Speed tiers.** Slow bullets exist on purpose (Knight Bullet Kin "bullets crawling through the air... potentially creating lingering hazards", Arrowkin fires slow arrows). Fast bullets come with a visible aim line (Sniper Shell laser; the Advanced Dragun Knifeguy's kunai are "telegraphed by red trajectory lines").
- **Stop-to-shoot and walk-to-shoot.** Most enemies walk slowly and fire "occasionally"; the strong ones plant to attack (Executioner "occasionally stops to fire", Gun Nut slams, Lead Maiden opens).
- **Tells are the enemy's body:** a weapon lift, a lid opening, a laser, a spawn reticle. The wiki gallery lists an "Enemy Spawn Reticle" and an enemy spawn "shot" VFX, so spawn-in is also telegraphed.

### 2.3 Dodge-roll-friendly rules (what makes it fair)
1. The roll has i-frames and many patterns "were designed specifically to make the player roll" ([Gameranx](https://gameranx.com/features/id/48447/article/enter-the-gungeon-interview-with-dodge-rolls-dave-crooks-the-past-present-and-future/)). The point is *expressive* patterns, not pixel-perfect weaving ([AV Club](https://www.avclub.com/what-other-games-can-learn-from-the-bullet-hell-ge)).
2. Bullets are large and high contrast. They look red but most sprites are white; "the bright white and red colour scheme was chosen very intentionally"; basic bullets were **doubled in size at least twice** during development "to keep the projectiles visible and fair" ([Projectiles wiki](https://enterthegungeon.wiki.gg/wiki/Projectiles)).
3. A visual language so the player knows where to look: "we tried to develop a language so you knew what to look at"; the screen-density limit was simply "when it starts to dip below 30 frames per second" ([GameRevolution](https://www.gamerevolution.com/originals/463743-enter-the-gungeon-developer-what-makes-good-roguelike-interview)). Hellord's 60-bullet cap plays the same role.
4. Tools that delete bullets exist (blanks, flipped tables clear bullets in a small radius per the [Game Developer Q&A](https://www.gamedeveloper.com/design/q-a-the-guns-and-dungeons-of-i-enter-the-gungeon-i-)).
5. Supports are fragile and run away when you approach or hit them (wiki, Gunsinger line), so "kill the buffer first" is a decision, not a chore.
6. A general bullet-hell lesson quoted by AV Club from another studio (Witch Beam, not Gungeon): "easier to dodge 100 bullets that all appear connected in some way than dodge 30 bullets that appear to be moving independently". I use it as a design rule here, but it is not a Gungeon claim.

### 2.4 Spawn mixing and room design
- Rooms are **hand-designed**, typed (combat, trap, secret, boss), assigned to floors, then joined at random by floor-specific rules ([MCV/DEVELOP](https://mcvuk.com/development-news/random-mechanics-and-the-art-of-being-predictably-unpredictable/)). "Reinforcement waves may appear behind the player to ambush them, but not always."
- Rooms use **waves** and **random picks from a family**. Examples on the wiki: a Keep fireplace room has "Wave 1: 4 random Bullet Kin or Shotgun Kin variants. Wave 2: 2 random Bullat variants + 2 enemies from Apprentice Gunjurer / Gigi / Bookllet" ([Keep of the Lead Lord](https://enterthegungeon.wiki.gg/wiki/Keep_of_the_Lead_Lord)); a Gungeon Proper challenge room is Wave 1 = 9 enemies, Wave 2 = 4, Wave 3 = Lead Maiden + AK Bullet Kin ([Challenge Shrine](https://enterthegungeon.wiki.gg/wiki/Challenge_Shrine)). So a Gungeon room is roughly a **handful to about ten enemies**, close to Hellord's 12-26 cap.
- **Strong enemies are gated by room shape.** The wiki's "signature enemy" rules say, for example, Phaser Spider needs a room with internal wall columns, and several elites need a minimum room size ([Cult of the Gundead](https://enterthegungeon.wiki.gg/wiki/Gundead)).
- **Health scales per floor** by a multiplier (for a 100 HP enemy: 100, 110, 122.5, 130, 140, 150 across floors, from the Lead Maiden table). A single projectile can't do more than 300 damage to a regular enemy.
- **Newbie mercy:** until you have beaten the final boss and reached the Forge 5 times, each enemy has a chance to be removed (10%, minus 2% per Forge visit) ([Cult of the Gundead](https://enterthegungeon.wiki.gg/wiki/Gundead)).
- **Variety is a stated goal.** Crooks, on "density of discovery": on Nioh, "every level had two or three enemies types. And then, later, it would be a purple version of it. And I was just like, I am actually shocked..." ([Polygon](https://www.polygon.com/enter-the-gungeon-10-year-anniversary/)). That matters for Hellord's recolour-first plan (§3.4).

### 2.5 Jammed (the elite modifier)
From the [Jammed wiki page](https://enterthegungeon.wiki.gg/wiki/Jammed): a crimson shader with black smoke; **2x damage** (a full heart) for bullets and contact; regular enemy HP = HP x 3.5 + 10; bosses HP x 1.2 + 100; more drops; black-and-red bullets. Chance rises with the player's **Curse**: 0% at 0, 1% at 1-2, 2% at 3-4, 5% at 5-6, 10% at 7-8, 25% at 9, 50% at 10+. At 10 curse an invulnerable chaser (Lord of the Jammed) follows you. Support enemies (Jammomancer, Jamerlengo) can jam others mid-fight.

### 2.6 Limits of this research
- I did not find a GDC talk on enemy design; the sources are the wiki, developer interviews and press analysis.
- I read the wiki's master enemy table and the pages for Bullet Kin, Red Shotgun Kin, Lead Maiden and Jammed in full. Other enemies (Gun Nut, Wizbang, Gunjurer, Fungun, Gat, etc.) come from the master table descriptions, not their own pages. wiki.gg blocked `curl`, so I used the page fetcher.
- Gungeon bullet speeds and room sizes in tiles are not quoted here because I did not find a reliable source.

---

## 3. Bridging two different games

**The difference.** Gungeon: a room-clearing shooter with 3-10 enemies, the player aims by hand and kills slowly, so every enemy gets to fire several times. Hellord: an auto-attack horde game where skills are AoE, minions and orbitals, with a kill-rate target of 90-140 kills per minute. A 15 HP shooter would usually die before its first shot.

### 3.1 Options
| | Idea | Pros | Cons |
|---|---|---|---|
| **A. Shooter slots on a fodder sea** | Keep Imp / Ghoul / Splitter as the horde. Add 2-4 "shooter" demons alive at once (the existing ranged cap is already 4 + 0.5 per floor), each with an authored pattern. | Smallest change; fits Hunt (kill 100) and Survive (60 s); the horde keeps the power fantasy; the shooters give the bullet-hell reading. Already how range kits work. | Shooters can still melt in AoE; needs the survival fixes in §3.2. |
| **B. Authored Gungeon rooms** | Elite, Curse (and maybe Nest) rooms become hand-composed waves: e.g. wave 1 = 2 Paper Servants + Yecha, wave 2 = Coffin Hopper + Soup Maid, with a real spawn reticle. Fewer, tougher enemies. | Closest to Gungeon; lets patterns overlap on purpose; great for elites and pre-boss rooms. | More authoring; less random; needs design time per room. |
| **C. Full conversion** | Every room is "few tough enemies, kill all". | Pure Gungeon. | Fights the whole game: auto-AoE trivialises few-enemy rooms, kills the horde fantasy, makes Hunt (100) and Survive (60 s) meaningless. Not recommended. |

### 3.2 Recommendation: **A everywhere + B-lite for Elite and Curse rooms**
1. **A first**, because the engine for it (range kits, crossfire spawn, bullet pool, tells) already exists. Add the Gungeon-style roster and pattern data on top.
2. **B-lite later** for Elite and Curse rooms (Gungeon's "signature enemy" idea: elites appear only in rooms that suit them).
3. **Make shooters survive long enough to be read** (all data-driven, VH to confirm):
   - **Spawn reticle + spawn-in 0.8 s**, no firing for the first 1.0 s after spawn (`noFireAfterSpawnS`).
   - **Shots are committed.** Once a pattern's tell starts, it fires even if the shooter is hit (exception: supports, which cancel when hit, like Gunsinger).
   - **Bullets outlive the shooter** (the locked no-cancel rule), so killing a shooter after its tell does not delete its bullets. Exception to flag for VH: bullets *attached* to a body (Chain Jailer's orbit) vanish with it.
   - **HP by "shots to be seen":** T1 9-15, T2 24-40, T3 70-100, T4 150-360. Shooters sit one tier above fodder of the same size.
   - **Low-density rooms for elites:** an elite pattern room gets fewer fodder (rule R6).

### 3.3 What Hellord already does that Gungeon does too
Crossfire spawns on opposite sides, tell colours per floor, mercy valve, bullet cap, dash i-frames, per-floor HP growth. Keep them.

### 3.4 One warning from the research
The current plan makes most new ranged kits **recolours** of Imp / Wraith / Brute sheets. Crooks explicitly calls out "a purple version of it" as the weak way to do variety (Polygon). Suggested budget: at least **one new silhouette per floor for the elite/positional slot** (Coffin Hopper, Spirit Lantern, Hanba, Chain Jailer, Fox) and allow recolours only for grunt-tier dial variants (Bandana-style).

---

## 4. Bullet language and data schema (so nothing is hardcoded)

### 4.1 Speed tiers (u/s, world units; hero walks 4.5, dash covers 3.2 u in 0.16 s)
| Tier | u/s | Use | Rule |
|---|---|---|---|
| Crawl | 3-4 | clouds, turret arms, area denial | lingers, never aimed at the hero |
| Slow | 5-6 | wall-stick shards, spirals | readable at any range |
| Normal | 8-10 | fans, rings, single shots (today's 8-9) | the default |
| Fast | 12-14 | pearls, bursts | needs a 0.5 s tell |
| Snipe | 24-28 | one shot | **only after a laser line of at least 0.8 s**, and tracks for the first 0.5 s then locks |

At 9 u/s a bullet crosses half the view (20 u) in about 2.2 s, so ranges matter more than speed: shooters keep a `standoffU` of 6-9 and never fire from off-screen.

### 4.2 Bullet look (shape tells behaviour)
- Round orb = flies straight. Triangle/shard = fast or sticking. Spike = sticks to walls then re-aims. Glow orb = slow/drifting. Black-red core = Cursed (§6).
- Floor colour with a **white core** (current rule); never the hero or XP colours. All bullets at least the current 0.35 u radius; if playtest shows readability trouble, enlarge first (Gungeon doubled theirs twice).

### 4.3 Data schema (design only)
`EnemyDef`: id, name, floors[], tier, hpTier or hpMul, moveSpeedMul, radiusU, standoffU (min, max), moveStyle (walk / hop / float / teleport / planted), noFireAfterSpawnS, cursedAllowed, roomNeeds (minAreaU2, needsWalls), threat points, patterns[].
`PatternDef`: shape (single / burst / fan / arc / ring / cross / spiral / line / cloud / orbit / wall-stick), count, arcDeg, gaps, speedTier or speed, tellS, tellShape, cooldownS, leadAim (0-1), aimSnapDeg, rotateDegPerShot, repeats and repeatRotateDeg, burstIntervalS, lifetimeS, radiusU, dmgMul, status (chill / burn / silence), `dashCheck` (bool), `fastShotToken` (bool).
All lengths in world units so the camera size never leaks into the data; all times in seconds.

### 4.4 Counterplay budget with the cooldown dash
- Dash: 3.2 u, 0.25 s i-frames, 1.2 s cooldown. So **at most one "must dash" pattern may be in its dangerous window every 1.5 s** (a global `dashCheck` token).
- **t1980 (2026-12-03 UTC+7):** the default dodge is now the Gungeon roll (no cooldown, 0.35 s i-frames, vulnerable for the second half). The dash-check token is still in the redo; it is less critical because you can roll more often, but landing in the vulnerable half is the new skill test. The old cooldown dash is still available if `gungeonRoll1972` is off.
- Every pattern must be solvable by **walking** unless it is flagged `dashCheck` (walking: 4.5 u/s vs bullets of 8+ u/s means the gap must be in the pattern, not in the reaction time).
- At most **one Snipe shot in flight or tell at a time** (`fastShotToken`).
- Bullet budget: if more than 45 enemy bullets are alive (cap 60), shooters wait to start their next pattern. This is Hellord's version of Gungeon's "smart bullets".

---

## 5. The enemy ideas (15) (v1 names, superseded — see the v2 remap)

Names are **suggestions** from Chinese and Asian underworld mythology (pinyin given). Every entry: inspired by, replaces/reworks, role and HP tier, movement, pattern with tell, counterplay, floor. "Untested" applies to all of them.

### Ox Pit (orange)

**E1. Paper Servant (zhiren, paper effigy burned for the dead)**
- *Inspired by:* Bullet Kin. *Replaces:* Imp Gunner (and the plain ranged recolour).
- *Role:* grunt shooter, T1 (about 1.3 x Imp HP). Floor 1 safe.
- *Move:* walks at 0.7 x Imp speed toward a standoff of 7-9 u, then shuffles sideways.
- *Pattern:* stops 0.35 s (paper rustle, brief white flash), fires **1 bullet, 8 u/s**, lead 0, cooldown 2.8 s +/- 0.6.
- *Dials (Gungeon-style variants):* Bandana = 3-shot burst 0.15 s apart; Veteran = lead 0.6; Ashen = 12 u/s.
- *Counter:* walk sideways; no dash needed. Teaches reading the flash.

**E2. Yecha Spreader (yecha, Buddhist demon guard)**
- *Inspired by:* Shotgun Kin (Red, Blue, Veteran). *Replaces:* Imp Gunner on the Burning floor (ember skin) and the Archer volley idea. *Role:* pressure, T2.
- *Move:* walks at 0.6 x Imp, standoff 5-7 u.
- *Pattern:* 0.5 s tell (club lifts, 30 degree cone flashes on the floor), then a **5-bullet fan, 14 degrees apart, 10 u/s**, lead 0.3, cooldown 3.2 s. "Wide" variant: 5 bullets at 20 degrees, then 4 bullets offset 0.25 s later (fills the gaps).
- *Counter:* at 6 u the gap between bullets is about 1.5 u, so standing between two bullets is safe; or sidestep outside the cone; dash through at close range.
- *Death burst:* optional (modifier M2).

**E3. Niutou Pit Guard (niutou, ox-head warden)**
- *Inspired by:* Gun Nut (sword slam, 8-direction aim, 90 degree arc). *Reworks:* Brute (keeps charge step and cleave, adds the slam). *Role:* positional, T3.
- *Move:* slow, 0.5 x Imp.
- *Pattern:* plants, 0.7 s lift tell with a **floor sector snapped to 8 directions** (aimSnapDeg 45), slam fires a **90 degree arc of 9 bullets, 8 u/s**; 0.9 s recovery (stuck, vulnerable); cooldown 4 s.
- *Counter:* step 2 u out of the sector or dash through; attack during recovery.

**E4. Hundun Spawn (hundun, the faceless chaos blob)**
- *Inspired by:* Blobulon -> Blobuloid -> Blobulin. *Reworks:* Splitter (now a 3-stage split). *Role:* fodder with a twist, T2 then T1 then T0.
- *Move:* big one 1.2 u/s; mediums 2.0; smalls 3.2.
- *Pattern:* no bullets. Dies into 2 mediums (about 12 HP, short aimed lunge), each into 2 smalls (about 3 HP). Each split hops 1.5 u apart so one AoE tick does not clear them all.
- *Counter:* AoE, or kill it near a wall.

**E5. Chain Jailer (gouhun suo, the soul-hooking chain of the underworld)**
- *Inspired by:* Chain Gunner. *Reworks:* new slot beside the Hook Thrower (which stays). *Role:* elite-lite, T3-T4 (about 90-120 HP).
- *Move:* very slow, 0.4 x Imp.
- *Pattern:* **orbit chain**: 8 bullets on a 2.6 u radius, turning 120 degrees/s, constant (a moving "do not touch" zone about 3.2 u across). If it is the last shooter, eyes glow 0.8 s, then it **hurls the chain end** as a big bullet, 10 u/s, lead 0.5, and retracts after 1.2 s.
- *Counter:* stay out of the 3.2 u aura; dash through the bar once if cornered; kill it from range.
- *Note:* orbit bullets vanish when it dies (attached to the body).

**E6. Talisman Scribe (fu ling, paper-charm spirit)**
- *Inspired by:* Bookllet (shapes). *Reworks:* Gossip Imp (cone blast becomes a glyph barrage; the Silence can stay on one seal bullet). *Role:* positional caster, T2 (about 25 HP).
- *Move:* floats, standoff 6-8 u.
- *Pattern:* **0.7 s tell: the glyph outline draws itself in the air**, then fires the shape at the hero's predicted position: a cross (2 lines of 5 bullets), a "well" grid (2 + 2 lines), or an X, 6 u/s. Cooldown 4 s. The shapes have **gaps built in**.
- *Counter:* read the glyph and stand in a gap; one dash crosses a single line.
- *Art note:* avoid swastika-like glyphs; use cross, well sign, X, eight-spoke.

### Frozen Hell (ice blue)

**F1. Coffin Hopper (bingguan jiangshi, hopping corpse in an ice coffin)**
- *Inspired by:* Lead Maiden. *New elite slot* (Elite room anchor). *Role:* timing threat, T4 (about 150 HP).
- *Move:* hops 2 u every 0.8 s toward the hero (the jiangshi hop is the tell); **invulnerable while the ice lid is closed**.
- *Pattern:* lid cracks (0.7 s tell, white flash), opens for 2.0 s (vulnerable), fires **3 rings of 10 shards, 0.35 s apart, 5 u/s**, each ring rotated 12 degrees. Shards fly to the wall, **stick for 1.0 s** (frost marks), then **re-aim at the hero at 7 u/s**. Death: 8-bullet ring, 6 u/s.
- *Counter:* **dash-check** at the moment the shards unstick (they flash white); or break line from the walls behind a pillar. Needs walls (every Hellord room has them; pillars add cover).

**F2. Fox Mirage (huyao, fox spirit)**
- *Inspired by:* Wizbang. *New.* *Role:* repositioning caster, T2 (about 35 HP).
- *Move:* vanishes in a snow puff (0.4 s untargetable) and reappears 6-9 u away every 3-4 s.
- *Pattern:* every second teleport it conjures a **reflection** at least 3 u from the hero; 0.9 s floor-disc tell, then the reflection **bursts into an 8-ring, 7 u/s**. Reflections die with the real fox.
- *Counter:* leave the tell disc (about 2.5 u radius); dash through the ring; kill the fox to remove its reflections. The Elite Wraith keeps its own blink-slash.

**F3. Soup Maid (Mengpo attendant, serves the soup of forgetting)**
- *Inspired by:* Gunsinger / Jammomancer. *Replaces:* the deferred Hound howl buff. *Role:* support, T1 (about 20 HP), floor 2 and up.
- *Move:* keeps behind the shooters; **flees if the hero is within 4 u**.
- *Pattern:* 3 s channel with a visible steam tether to one nearby shooter; buff for 8 s: +35% fire rate and +25% move. **Cancels the channel when hit.**
- *Counter:* kill her first; it is a "who do I kill" decision, not a pattern.

**F4. Frost-Mist Bloat (hanwu gui, cold-mist ghost)**
- *Inspired by:* Fungun / Spogre. *New.* *Role:* area denial, T2 (about 30 HP).
- *Move:* floats slowly, 0.5 x Imp.
- *Pattern:* inflates 0.8 s, then every 4 s releases a **cloud of 10 slow bullets (3 u/s, life 4 s) in a 2 u disc** that drifts apart; chill stacks, low damage. Leaves the existing ice patch on death.
- *Counter:* the point is anti-kiting: walk around the clouds or dash through; kill it before it fills the room.

*(Keep and tune on this floor: Frost Caster's 3-bolt fan (VH's rule), Snowball Imp grenade, Ice Sniper Wraith, Frost Brute.)*

### Burning Hell (lava red)

**B1. Guihuo Wisp (guihuo, ghost fire)**
- *Inspired by:* Muzzle Wisp. *Reworks:* Flame Wraith (the existing 16-ring with 4 gaps stays; movement is the new part). *Role:* mobile ring caster, T1-T2 (about 15-24 HP).
- *Pattern:* **3 hops** (0.3 s flash before each, 3 u, random directions) then 0.5 s tell and a **16-bullet ring with 4 gaps, 8 u/s**; a second ring (+11 degrees, 0.4 s later) only above floor 3 or with the Echo modifier. Burning patch on death (existing lava patch).
- *Counter:* the hops tell you the ring is coming; step into a gap (diagram panel 4).

**B2. Taotie Pearl Conjurer (taotie, the glutton mask)**
- *Inspired by:* Gunjurer. *New.* *Role:* burst caster, T2 (about 28 HP).
- *Pattern:* summons **6 fire pearls orbiting at 1.4 u** over 1.0 s (visible; any hit pops one), then fires them one by one at the hero, **0.12 s apart, 11 u/s, lead 0.5**, then blinks 6 u away.
- *Counter:* the stream is a line; sidestep once. Popping pearls shrinks the volley.
- *Option needing VH's OK:* the real Gunjurer *absorbs* the player's bullets. That would interact with Hellord's skills, so it is not the default.

**B3. Baozhu Imp (baozhu, firecracker)**
- *Inspired by:* Nitra / m80 / Pinhead. *Reworks:* the Bomber variant. *Role:* positioning fodder, T1 (about 10 HP).
- *Move:* fast runner at Imp speed.
- *Pattern:* if the hero is within 3 u it lights its fuse (0.6 s spark tell) and detonates; on death (or detonation) a **line of 5 explosions, 0.35 s apart, 1.2 u radius** runs in a fixed direction, **away from the killer**. So where you stand when you kill it matters.
- *Counter:* kill at range, step off the line.

**B4. Spirit Lantern (denglong gui, lantern ghost, a turret)**
- *Inspired by:* Tombstoner / KBullet (cross formation) and Cubulon (stationary pattern turret). *Placed by:* Nest and Curse rooms. *Role:* area control, T1 (about 30 HP, killable).
- *Pattern:* glows 0.8 s, then a **2 s burst: 4 arms, 1 bullet per arm every 0.28 s (7 per arm), 4 u/s, emitter turning 45 degrees/s**; pause 2 s. About 28 bullets per burst.
- *Counter:* walk the slow spiral lanes; kill the lantern to end it. Adds a map hazard that is not a chaser.

**B5. Hanba (hanba, drought fiend)**
- *Inspired by:* Poopulon / Agonizer (spiral and all-direction spews). *New elite.* *Role:* area elite, T4 (about 200 HP).
- *Move:* slow float, 0.4 x Imp.
- *Pattern:* ground cracks glow 1.0 s in 3 arms, then a **3 s spiral: 3 arms, 1 shot every 0.2 s per arm, 6 u/s, sweep 65 degrees/s** (45 bullets total); cooldown 5 s.
- *Counter:* walk the lane between two arms (it rotates slowly); no dash needed. Hits hard when mixed with the Wisp rings, which is why rule R2 caps what overlaps.

*(Keep and tune: Fire Wheel, optionally add a thin side wake of slow sparks like Gungeon's Bullet Shark; Ember Spitter grenades; Imp Gunner replaced by E2.)*

*(Keep and tune across floors: Archer and Ice Sniper Wraith as the "Snipe" family: laser at least 0.8 s, tracks 0.5 s then locks, one shot, the global fast-shot token; Hook Thrower; Elite Wraith.)*

### Diagram
`Enemy_Redo_Gungeon_Patterns_DIAGRAM.png` draws: 1 Yecha fan (E2), 2 Pit Guard arc (E3), 3 Coffin Hopper rings (F1), 4 Guihuo ring with gaps (B1), 5 Spirit Lantern cross (B4), 6 Hanba spiral (B5). **MOCKUP / diagram, not game art.** Drawn to scale in world units.

---

## 6. Elite modifiers ("Jammed" ideas)

**M1. Cursed (yezhang, karma-bound), the Jammed analogue**
- Look: crimson shader, black smoke, black and red bullets (the Jammed look is the proven way to say "this one is different").
- Effect (starting guess): bullet damage x1.5 (Gungeon uses x2, a full heart; Hellord's hero has 100 HP, so x2 may be too harsh), HP x2.5 (Gungeon x3.5 + 10), fire rate +25%, more XP/drops.
- Chance: by floor, e.g. 0% floor 1, then 2%, 5%, 10%, up to 25%, **or** tied to a Curse stat or the Curse rooms if VH wants a "push your luck" lever (Gungeon's chance table above).
- Optional "room clock": stay too long in a room and an invulnerable Reaper chaser appears and leaves when the room clears (Gungeon's Gunreaper is an unkillable scythe enemy that disappears when the room is completed; its Lord of the Jammed follows you across floors).

**M2. Final Gasp (yihen, parting grudge)**
- On death: a ring of 6 bullets, 6 u/s (Red Shotgun Kin has a 30% chance, Mutant always; Gungeon also has a "Final Attack" challenge modifier). Visible as an ember glow in the chest. Makes "kill it from the edge" a real choice. Chance 15-25% on shooters of T2+.

**M3. Echo (huixiang, echo)**
- The pattern fires a second time 0.6 s later, rotated 11 degrees (Flame Wraith's second ring is already this idea). Gives high floors more pressure without more enemies.

**M4 (optional). Effigy (disguised)**
- The Ashen idea: spawns as a harmless prop (a paper effigy or urn) for 2-6 s, then bursts into a shooter. Small chance; rewards looking at the room.

---

## 7. Room composition rules (data-driven)

- **R1 Threat budget.** Each enemy has threat points (fodder 1, grunt shooter 2, Yecha/Scribe/Taotie 3, elite 6). A room gets a budget by floor and intensity; the spawner fills it with fodder first, then shooters up to the slot cap (existing 4 + 0.5 per floor).
- **R2 Tokens.** Max 1 `dashCheck` pattern and 1 Snipe shot live at a time; max 2 patterns of the same shape overlapping (ring + ring is out).
- **R3 One job per role.** Every shooter room has at least one pressure and one positional; at most one support, and a support always has something to buff; a lone support does not spawn.
- **R4 Crossfire.** Keep the existing "spawn opposite the previous shooter" rule; add the **spawn reticle** and 1.0 s no-fire window.
- **R5 Authored waves for Elite and Curse rooms.** Composed with random picks inside a family (like Gungeon's "4 random Bullet Kin or Shotgun Kin variants"). Example (Burning elite room): wave 1 = Baozhu Imp x3 + Guihuo Wisp x2; wave 2 = Hanba.
- **R6 Elites need space.** `roomNeeds`: Coffin Hopper needs walls and at least 450 u^2; Hanba at least 400 u^2; a Pit Guard slam room needs room to step out. Elite rooms spawn about half the usual fodder.
- **R7 Reinforcements behind the hero.** Hunt and Survive waves may spawn one small group behind the hero, never in the first 10 s of a room, with a reticle.
- **R8 Mercy.** Keep the existing mercy valve; add a first-run "remove a shooter" chance like Gungeon's newbie mercy if early floors prove too hard.
- **R9 Per-floor ladder.** Floor 1: Paper Servant (single shot), Pit Guard, Hundun. Floor 2: add Yecha, Scribe, Soup Maid. Floor 3+: add elites (Coffin Hopper, Hanba, Chain Jailer), M2, M3, then M1. (Floor order is random in code, so this ladder should key off `FloorIdx`, not the theme.)

---

## 8. Rework map (v1, superseded by the v2 remap table)

| Existing | Idea | Change |
|---|---|---|
| Imp Gunner (Ox, Burning) | E1 Paper Servant, E2 Yecha Spreader | replaced |
| Archer / Ice Sniper Wraith | keep as the Snipe family | tuned (token + laser rule) |
| Brute | E3 Niutou Pit Guard | reworked (adds slam arc) |
| Splitter / Split Child | E4 Hundun Spawn | reworked (3 stages) |
| Gossip Imp | E6 Talisman Scribe | reworked (glyph barrage) |
| Hook Thrower | stays; E5 Chain Jailer added next to it | new |
| Frost Caster (3-bolt) | stays as is | none |
| Snowball Imp, Frost Brute, Ember Spitter | stay | tuned only |
| Flame Wraith | B1 Guihuo Wisp | reworked (adds hops) |
| Fire Wheel | stays (+ optional side wake) | tuned |
| Bomber variant | B3 Baozhu Imp | reworked (line explosion) |
| Elite Wraith | stays; Coffin Hopper and Hanba join the elite pool | new elites |
| Hound howl buff, Skeleton, Herder, Hell-cat (deferred) | F3 Soup Maid takes the buff idea; the rest stay deferred | |
| New | F1 Coffin Hopper, F2 Fox Mirage, F4 Frost-Mist Bloat, B2 Taotie, B4 Spirit Lantern, B5 Hanba | new |

---

## 9. Risks, effort, and questions for VH (v1; use the v2 questions at the top)

**Risks:** untested in Unity; shooters dying before they fire is the main risk (§3.2); 45-bullet patterns (Hanba) collide with the 60-bullet cap; many new silhouettes means a lot of art (about 15 enemies, 5 need real new silhouettes); the Cursed numbers are guesses; Taotie's absorb would touch the player's skills.

**Suggested order if VH picks this:** (1) data schema, tells, spawn reticle and tokens; (2) grunt and pressure tier (E1-E3) on floor 1-2; (3) positional casters; (4) elites and modifiers.

**Questions (max 5):**
1. Bridge: **A + B-lite for Elite and Curse rooms**, OK?
2. Names and tone: Buddhist/Daoist underworld (Yecha, Hanba, Mengpo, jiangshi), OK to use?
3. Cursed modifier: chance by floor, or tied to a Curse stat or rooms?
4. Shooter survival rules: spawn reticle + 1 s no-fire + committed shots, OK? Attached bullets (Chain Jailer orbit) vanishing on death is a tiny exception to the no-cancel rule, OK?
5. Silhouette budget: OK to put new art into the five elite and positional enemies and recolour only the grunts?

---

## 10. Sources
- Cult of the Gundead (master enemy table, signature enemies, health scaling, newbie mercy): https://enterthegungeon.wiki.gg/wiki/Gundead
- Bullet Kin: https://enterthegungeon.wiki.gg/wiki/Bullet_Kin
- Red Shotgun Kin: https://enterthegungeon.wiki.gg/wiki/Red_Shotgun_Kin
- Lead Maiden: https://enterthegungeon.wiki.gg/wiki/Lead_Maiden
- The Jammed: https://enterthegungeon.wiki.gg/wiki/Jammed
- Projectiles (bullet visibility, doubled in size): https://enterthegungeon.wiki.gg/wiki/Projectiles
- Knight Bullet Kin (slow lingering bullets): https://enterthegungeon.wiki.gg/wiki/Knight_Bullet_Kin
- Arrowkin: https://enterthegungeon.wiki.gg/wiki/Arrowkin
- Challenge Shrine (wave composition): https://enterthegungeon.wiki.gg/wiki/Challenge_Shrine
- Keep of the Lead Lord (room waves): https://enterthegungeon.wiki.gg/wiki/Keep_of_the_Lead_Lord
- Gungeon Proper (floor enemy list): https://enterthegungeon.wiki.gg/wiki/Gungeon_Proper
- Game Developer, Q&A with Dave Crooks (boss pattern process, dodge roll, flipped tables delete bullets): https://www.gamedeveloper.com/design/q-a-the-guns-and-dungeons-of-i-enter-the-gungeon-i-
- Gameranx, Dave Crooks interview (Rubel writes all enemy and bullet behaviour; patterns built to make you roll): https://gameranx.com/features/id/48447/article/enter-the-gungeon-interview-with-dodge-rolls-dave-crooks-the-past-present-and-future/
- GameRevolution, Crooks on screen density and visual language: https://www.gamerevolution.com/originals/463743-enter-the-gungeon-developer-what-makes-good-roguelike-interview
- AV Club, what other games can learn from bullet hell (smart bullets, patterns vs weaving): https://www.avclub.com/what-other-games-can-learn-from-the-bullet-hell-ge
- MetaFilter excerpt of a longer feature (BulletML to RubelML, bullets wiped to avoid unescapable seas): https://www.metafilter.com/175461/intimidating-whirlwinds-of-bullets
- MCV/DEVELOP, Crooks on hand-designed rooms, flows, reinforcement waves: https://mcvuk.com/development-news/random-mechanics-and-the-art-of-being-predictably-unpredictable/
- Polygon, 10-year anniversary ("density of discovery", reskin criticism): https://www.polygon.com/enter-the-gungeon-10-year-anniversary/
- Kotaku, artist Joe Harty on Bullet Kin simplicity: https://kotaku.com/why-so-many-video-game-enemies-are-really-cute-1822041427
- Gameranx, Fiends and Foes guide: https://gameranx.com/features/id/47565/article/fiends-and-foes-in-enter-the-gungeon/

Hellord sources read: `Docs/Hellord_enemies_combat_redesign_v0.1.md`, `v0.2.md`, `Docs/Decisions_for_VH.md` (v0.0.49 to 49d, t679u), `HellordGame.cs` (`EType`, `SpawnEnemyAt`, `CamZoom`), `HellordTuning.cs`, `HellordV44.cs`, `HellordV49.cs`, `HellordFloor.cs`, `HArt.cs`.
