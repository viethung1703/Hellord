# Gungeon-feel balance (t1972 / t1980, 2026-12-03 UTC+7) — compiled clean, NOT committed, NOT play-tested by a human

VH asked for balance "like Gungeon: hard, but you can dodge it, and fun", and whether our attacks are too fast and whether Gungeon's dash has a cooldown.

Short answer:
- **Yes, our enemy bullets are fast.** Relative to the hero's walk speed, our common shots are about 1.4–2.7× hero speed. Gungeon's are about 0.9–1.3×.
- **Our bullets are also "fat".** The bullet + hero collision radius is about 2.4× Gungeon's, measured in seconds of sidestep.
- **Gungeon's roll has no cooldown.** It is invulnerable for the first half (~0.35 s of ~0.7 s) and vulnerable for the second half, and you can't steer or re-roll mid-roll.
- **Our old dash** was 0.16 s with 0.25 s i-frames, then a 1.2 s cooldown.

**t1980 (VH, 2026-12-03 UTC+7):** both toggles are **ON by default**. The Gungeon-feel numbers are now the live balance, and the Gungeon roll replaces the cooldown dash as the default dodge (this supersedes the locked v0.2 dash cooldown). Off still restores the pre-t1972 numbers and the old dash.

## 1. Numbers table (ratios, because the units differ)

1 Hellord unit = 16 px = 1 Gungeon tile (both games use 16 px tiles; the ETG modding guide "Pixel Measurement Conversions" uses 16 px/tile).

| Quantity | Gungeon | Hellord before the preset | Gungeon-feel preset (default as of t1980) |
|---|---|---|---|
| Player walk speed | 7 tiles/s (all characters) [1][2] | 4.5 u/s (`baseSpeed`) | 4.5 u/s (unchanged; `gfHeroSpeedMul1972` = 1) |
| Common enemy shot / player speed | ~1.29 (speed 9 / 7) [4]; slow shots ~0.86 (6 / 7) [4] | Imp 8 → **1.78**; Gunner fan 10 → 2.2; Gunner v49 12 → 2.67; Frost bolt 9 → 2.0; Ember 11 → 2.44; Brute arc / Elite ring 8 → 1.78; Ghoul spit 5 → 1.11 | Imp 5.76 → **1.28**; Gunner fan 7.2 → 1.6; Gunner v49 8.64 → 1.92; Frost bolt 6.48 → 1.44; Ember 7.9 → 1.76; Brute / Elite ring 5.76 → 1.28; Ghoul spit 3.6 → 0.8 |
| Sniper shots / player speed | (no direct analogue; snipers are rare) | Archer 26 → 5.8; Ice Sniper 28 → 6.2 (laser-telegraphed) | ×0.85: 22.1 → 4.9; 23.8 → 5.3 |
| Bullet + hero collision radius | ≈0.4 tile (estimate: torso box about head-wide, bullets hit with their centre pixels) [5] | Imp shot 0.2 + 0.35×1.2 = **0.62 u**; Frost bolt 0.35 + 0.42 = 0.77; Hook hurl 0.87 | Imp 0.1 + 0.2×1.2 = **0.34 u**; Frost bolt 0.415; Hook hurl 0.465 (sprites unchanged) |
| Sidestep time (radius / walk speed) | ≈0.06 s | 0.14 s (Imp) | 0.076 s |
| Dodge | Roll ≈0.7 s; first half invulnerable (bullets + contact); no cooldown; no steering after commit [3][6] | (pre-t1980) Dash 3.2 u in 0.16 s; 0.25 s i-frames; 1.2 s cooldown (i-frame uptime ≈21%) | **Default as of t1980:** `gungeonRoll1972` ON. 0.7 s, 0.35 s i-frames (50%), 4 u, 0 cooldown, direction locked, no walking or re-roll mid-roll. Off = the old cooldown dash |
| Minimum tell (wind-up before a shot or strike) | Not documented (unsourced). Genre refs: Hades median telegraph ~0.8 s, Brotato 0.4 s (Docs/Enemy_Tell_Research.md) | 0.5 s (`minTellS1967`); art rows strike at 0.5 s (Brute 0.7 s) | 0.65 s; art rows hold the anticipation frame (strike−1) for the extra 0.15 s; the strike frame itself is unchanged |
| Enemy fire rate | Bullet Kin fire "occasionally"; Veteran fires 4 quickly with 62% lead [7] (no numbers) | Imp cd 2.8 s, Ghoul 3.5, Gunner 2.5–3.2 | Cooldowns tick ×1.2 faster (Imp ≈2.33 s), since the bullets are slower |
| Live-bullet budget | Not documented | Shooters hold fire above 45 (pool 80) | 32 (`gfBulletBudget1972`) |
| Enemies per room | Not documented | 2.6 per 100 u² of walk area (~8–29 at room start) | ×0.75 |
| Shooter mix | (Gungeon: almost every enemy shoots) | Ranged-kit chance 0.2, max 4 alive | Chance ×1.75 (0.35), max +2 (6) |
| Elite / cursed scaling | Jammed: 2× damage (full heart), +50% move and shoot speed, cooldowns −33%, HP×3.5+10. Chance by curse: 1% … 50% [8][9] | Cursed: dmg ×1.5, HP ×2.5, rate ×1.25; chance 0–25% by floor | unchanged |

Sources:
1. https://enterthegungeon.wiki.gg/wiki/Movement_Speed
2. https://enterthegungeon.fandom.com/wiki/Stats
3. https://enterthegungeon.wiki.gg/wiki/Dodge_Roll_(Move)
4. ETG BulletScript speeds as dumped in https://github.com/spcreat/EnemyAPI (e.g. BulletManShroomed: ±40° at speed 6, then ±20° at 9). Assumed to be tiles/s, consistent with MovementSpeed 7.
5. https://enterthegungeon.wiki.gg/wiki/Hitbox and https://enterthegungeon.wiki.gg/wiki/Projectiles (Bullet Kin bullet sprite 10×10 px; the hitbox is the centre pixels)
6. PlayStation Blog, "The Gungeoneer's Guide" (2016): the roll is invulnerable for the first half. https://blog.playstation.com/archive/2016/04/05/the-gungeoneers-guide/
7. https://enterthegungeon.wiki.gg/wiki/Veteran_Bullet_Kin
8. https://enterthegungeon.wiki.gg/wiki/Curse
9. https://enterthegungeon.wiki.gg/wiki/The_Jammed

**Unsourced or estimated:**
- Gungeon's roll distance (4 u in the preset is a guess)
- the player hitbox in pixels (the wiki gives only a description; the image was blocked)
- the BulletScript speed unit (tiles/s is inferred)
- Bullet Kin's exact speed and cooldown
- Gungeon body height in tiles (used for the body-heights/s comparison in section 4)
- enemy tell times, enemies per room, and any bullet cap

## 2. Toggles (HellordTuning, header "t1972 Gungeon-feel preset")

`gungeonFeel1972` (**on** as of t1980) sets:
- `gfBulletSpeedMul1972` 0.72
- `gfSniperSpeedMul1972` 0.85 (sources `archer` and `ice_sniper`)
- `gfBulletMaxRatio1972` 2.0 × hero speed (cap)
- `gfBulletMinRatio1972` 0.6 × hero speed (floor; never speeds a bullet up)
- `gfBulletHitMul1972` 0.5 (bullet collision radius; visual unchanged)
- `gfHeroBulletR1972` 0.2 (was `bulletHeroR49` 0.35; both × `heroHitScale47` 1.2)
- `gfMinTellS1972` 0.65
- `gfFireRateMul1972` 1.2
- `gfBulletBudget1972` 32
- `gfDensityMul1972` 0.75
- `gfRangeChanceMul1972` 1.75
- `gfRangeMaxAdd1972` 2
- `gfHeroSpeedMul1972` 1.0

Coverage:
- It applies to every regular enemy bullet (`Fire49`) and to Frost Caster bolts (`Shot44`, minion only).
- Boss bullets, grenades, ground zones and melee are unchanged.

`gungeonRoll1972` (**on** as of t1980) sets (**t2007: with `rollFeel2007` on, the default, the numbers in section 7 are used instead; these are the OFF path**):
- `rollTimeS1972` 0.7
- `rollIFrameS1972` 0.35
- `rollDistU1972` 4
- `rollRecoverS1972` 0

Behaviour:
- It is the default dodge as of t1980. It works with or without the preset. Off restores the v0.2 cooldown dash.
- The cooldown bar is hidden.
- Pact and sin on-dash procs are gated by `rollProcCdS1980` = 1.2 s (assumed for now; 0 = off). Kit movement slots already have `ZhMoveCd` and are not gated here. See section 5.

Code:
- New `Scripts/Runtime/HellordGungeonFeel1972.cs`, plus small hooks in:
  - HellordV49 (Fire49, the bullet hit test, Dash49, Density49, range kits, Frost Caster fan)
  - HellordV44 (Frost bolt speed and hit test)
  - HellordEnemyRedo1967 (Tell1967, RateMul1967, the budget)
  - HellordEnemyAttacks1971 (anticipation hold: `atkHold1971`, `AtkShowT1971`; the strike snap and miss check use StrikeS + hold)
  - HellordGame (the Enemy field `atkHold1971`; walk speed × `GfHeroSpeedMul1972` × `RollWalkMul1972`)

## 3. Dodgeability test (scripted dodging bot, Nov 25 Linux player, fixed 60 fps clock)

**Fight setup:**
- Floor 2, Hunt room, room spawning off.
- The same 10 demons every run: 3 Imp, 2 Ghoul, Gunner, Brute, Elite, Frost Caster, Archer.
- Enemies are refilled to full HP, so the fight lasts the whole 25 s.

**The bot:**
- It replans every 0.15 s ("avg") or 0.25 s ("weak").
- It ignores each bullet for its first 0.3 s / 0.4 s (reaction time).
- It tries 8 walk directions + stand + 8 dash/roll directions over a 1 s horizon, and kites at ~5.5 u.
- It knows the active hitbox.

**Metric:**
- Would-be bullet hits = bullets that hit + bullets that passed through during post-hit i-frames.
- Avoid% = 1 − would-be hits / bullets fired (and / bullets that came within 2 u).
- Two seeds × 25 s per cell.

| Setup | Bot | Bullets/s | Threats (<2 u) | Would-be bullet hits | per min | Avoid all | Avoid threats | Melee/other hits | Dashes |
|---|---|---|---|---|---|---|---|---|---|
| current | avg | 6.8 | 85 | 4 | 4.8 | 98.8% | 95.3% | 5 | 6 |
| preset | avg | 7.4 | 78 | 1 | 1.2 | 99.7% | 98.7% | 3 | 4 |
| preset + roll | avg | 7.2 | 93 | 5 | 6.0 | 98.6% | 94.6% | 5 | 15 |
| current | weak | 7.0 | 78 | 4 | 4.8 | 98.9% | 94.9% | 3 | 12 |
| preset | weak | 6.9 | 83 | 1 | 1.2 | 99.7% | 98.8% | 4 | 7 |
| preset + roll | weak | 7.1 | 78 | 1 | 1.2 | 99.7% | 98.7% | 2 | 14 |

Natural room (room spawns on, enemies die, avg bot, 1 run × 25 s each), would-be bullet hits per min:
- current: 2.4 (4.2 bullets/s)
- preset: 12.0 (3.7 bullets/s, 40 threats vs 23, because of the bigger shooter share)
- preset + roll: 2.4

**Reading:**
- With the same fight, the preset cuts bullet hits by about 4× (4 → 1 per 50 s) while keeping bullets per second the same or higher. In other words, more fire that is easier to read: the Gungeon trade.
- The roll is mixed: the avg bot sometimes landed in the vulnerable half. That is the Gungeon skill test; a bot is bad at it.
- Samples are small (2 × 25 s), so treat the differences as direction, not precise values.
- Most remaining real damage is Elite melee (`wraith_xslash`), which neither toggle touches.

Clips (1920×1080, 60 fps, 1200 frames = 20 s; same fight, avg bot; files in /workspace/Hellord/Docs/previews/). Each clip's own run:

| Clip | Bullets/s | Would-be bullet hits | Melee/other hits | Dashes / rolls |
|---|---|---|---|---|
| `t1972_current.mp4` | 6.8 | 2 (imp_gunner, archer) | 2 | 3 |
| `t1972_preset.mp4` | 7.4 | 2 (frost_bolt, archer) | 0 | 4 |
| `t1972_preset_roll.mp4` | 6.1 | 0 | 2 (Imp, Brute contact) | 7 |

The HUD shows "CLEAR" in the clips. That is the harness turning room spawning off (goal met), not a bug.

Default-on clip (t1980, 1920×1080, 60 fps, 1200 frames = 20 s, same 10-demon fight, avg bot, both toggles on as they now ship):
- `/workspace/Hellord/Docs/previews/t1980_roll_default.mp4` (also copied to HellordProject and HellordRepo Docs/previews/)
- This run: 7.5 bullets/s, 2 would-be bullet hits (`wraith_reflection`, `brute_arc`), 2 other hits (Imp contact, `lava`), 10 rolls, max 32 live bullets, avoid 98.7%.

## 5. t1980 on-dash procs and boss check

Mash-roll test, 8 s each, scripted press every time the roll is finished.

| Setup | Proc CD | Rolls in 8 s | Pact/sin procs | Skips | Notes |
|---|---|---|---|---|---|
| Pact Stormcaller Thunder Step | 0 | **197** | 197 | 0 | The blink sets `_dashT49 = 0`, so you can roll again the next frame. A hard spam. |
| Pact Stormcaller Thunder Step | 1.2 | 17 | 6 | 11 | About 0.75 procs/s, in line with the old dash rate. |
| Pact Pyromancer fire trail | 0 | 11 | 11 | 0 | One new 1.5 s fire line per roll (~1.4/s). Live trails cap at 4. |
| Pact Pyromancer fire trail | 1.2 | 11 | 6 | 5 | |
| Sin 19 (Fire Wheel / burn patch) | 0 | 12 | 12 | 0 | Hook ran every roll. Patch visuals were not confirmed in the log. |
| Sin 19 | 1.2 | 11 | 6 | 5 | |
| Kit Zhurong Ember Effigy | 0 and 1.2 | 11 | (kit) 1 | — | `ZhMoveCd` already holds it. Same with or without the new CD. |
| Kit Leizu Thunder Step | 0 and 1.2 | 12 | (kit) 1 blink | — | Same: kit cooldown, no spam. |

`rollProcCdS1980` = 1.2 is **assumed for now**. It only gates pact and sin on-dash hooks. The roll itself has no cooldown.

Boss check: Frozen floor 2 boss room, 20 s, avg dodging bot, defaults on. Boss spawned. 0 would-be bullet hits, 2 contact-style hits (`leap_smash`, `boss_contact`), 7 rolls, max 8 live boss bullets. A few trash demons were still in the room at 24 u+. Not a clean boss-only fight, and only one floor's boss.

## 6. Not tested / open

- No human play-test. The Unity Editor licence is expired, so the Inspector toggles have not been seen in the Editor. The Linux player uses the C# / asset defaults (the test-player patcher also forces C# defaults).
- Every kit movement slot beyond Zhurong Ember Effigy and Leizu Thunder Step (Gonggong, Zhong Kui, Xingtian leap / stampede) with the roll. Their `ZhMoveCd` should already prevent spam; not mash-tested.
- A clean boss-only fight, the other floor bosses, and a human in a boss room.
- Hero walk speed. Gungeon's player moves ~4.7 body-heights/s; ours ~2.0. That is a big part of the Gungeon feel but a global change, so it is a separate knob (`gfHeroSpeedMul1972`, left at 1).
- Some kit after-hooks still use `T49.dashDistU49` (3.2 u) for blink / trail length instead of the 4 u roll distance.

## 7. t2007 roll feel: snappy, readable, tunable (2026-12-03 evening UTC+7) — compiled clean, smoke-run in the old Linux player, NOT play-tested by a human, NOT in the Editor, NOT pushed

**Why.** VH: "the roll can not be noticed at all, I just see a small effect to show can't be hit, the dash before is clear effect, and the roll is short". The t1980 roll covered 4 u in 0.7 s = 5.7 u/s (1.27× the 4.5 u/s walk speed), so it read as a slow slide. The old dash was 20 u/s for 0.16 s. VH asked for art and FX (Hellord Art / Hellord FX make those) and for the roll to be balanced; he will say whether to keep it.

### 7.1 What Enter the Gungeon actually does (sourced)
| Fact | Value | Source |
|---|---|---|
| Total roll length | "about 0.7 seconds" ("from the moment you press it to the moment you regain control") | [A] wiki.gg Dodge Roll (Move); [C] Gungeon Guide combat tips |
| Invulnerable part | the first half (about 0.35 s), "save for a frame or two" at the very start; the second half keeps moving in the same direction and is vulnerable | [A], [C], [B] Antewise; the tutorial NPC says "INVULNERABLE TO GUNFIRE during the FIRST HALF ... vulnerable again when you hit the ground" [D] wiki.gg Asset strings |
| Steering | none after commit; keyboard = 8 directions, pad = 360° | [A] |
| Cooldown | none (can roll again as soon as control returns) | [A], [C] |
| Roll speed is its own stat | "Dodge Roll Speed" is separate from Movement Speed (7); Riddle of Lead +15 %, Cloranthy Ring +15.8 % (also more i-frame time and shorter recovery) | [E] Movement Speed, [A], [F] Cloranthy Ring |
| Distance | **not published.** The game exposes `DodgeRollStats.GetModifiedTime / GetModifiedDistance` (Sunglasses +25 % to both) but no number is on the wiki | [G] Sunglasses (class `DodgeRollStats`) |
| Roll vs walking, measured by a player | crossing the first chamber: run 2.73 s, roll 2.40 s with +0 % items, so a chained roll averages about **1.14× walk speed** (about 8 u/s if walk is 7 u/s). That includes the recovery at the end of each roll, which is why the player concluded rolling only barely beats running | [H] reddit r/EnterTheGungeon "fastest speed" test (2017) |
| Speed curve | **not published.** Nothing on the wiki or in the search results gives the roll's AnimationCurve | searched, nothing found |
| Generic rule of thumb | dodge-roll i-frames "roughly 0.2–0.4 s inside a 0.5–0.8 s roll, starting a few frames in" | [I] GDCS game-feel cheat sheet (generic, not Gungeon) |

What this means for us. Gungeon's roll is long (0.7 s) but its walk is fast (7 u/s) and its sprite visibly tumbles and kicks up dust, which is what makes it readable. Our walk is 4.5 u/s and the roll had no animation, so a copy of 0.7 s / 50 % is not enough. The real Gungeon speed curve and distance are not known, so the new curve and the 4.5 u distance are **assumptions** (below), picked to match VH's brief.

Sources: [A] https://enterthegungeon.wiki.gg/wiki/Dodge_Roll_(Move) · [B] https://antewise.com/enterthegungeon/dodge-roll-guide/ · [C] https://gungeonguide.com/en/guides/combat-tips/ · [D] https://enterthegungeon.wiki.gg/wiki/Asset_strings · [E] https://enterthegungeon.wiki.gg/wiki/Movement_Speed · [F] https://enterthegungeon.wiki.gg/wiki/Cloranthy_Ring · [G] https://enterthegungeon.wiki.gg/wiki/Sunglasses · [H] https://www.reddit.com/r/EnterTheGungeon/comments/6w83rq/the_complicatedly_long_answer_to_the_rather/ · [I] https://gdcs.coody.app/game-feel/timing/invincibility-frames

### 7.2 New values (all ASSUMED for now; `rollFeel2007` ON by default, OFF = the t1980 roll exactly)
| Tuning (HellordTuning) | t1980 roll (OFF) | t2007 (ON) | Note |
|---|---|---|---|
| total time (`rollTimeS1972` -> `rollTimeS2007`) | 0.70 s | **0.50 s** | includes the end-lag |
| moving part | 0.70 s | 0.42 s | total minus `rollEndLagS2007` |
| end-lag (`rollEndLagS2007`) | none | **0.08 s** | hero stopped, vulnerable, can't walk or roll |
| distance (`rollDistU1972` -> `rollDistU2007`) | 4.0 u | **4.5 u** | old dash 3.2 u |
| i-frames (`rollIFrameS1972` -> `rollIFrameS2007`) | 0.35 s (50 %) | **0.3125 s (62.5 %)** | from the first frame. Was 0.29 s (58 %) in t2007; t2008 raised it (assumed) |
| speed curve | linear 5.7 u/s | distance = 1 - (1 - u)^`rollCurveExp2007` | `rollCurveExp2007` 1.8: peak 19 u/s (about the old dash's 20), mean 9 u/s, eases to 0 at landing. `rollUseCurve2007` + `rollCurve2007` swaps in an Inspector AnimationCurve |
| recovery before the next roll (`rollRecoverS1972`) | 0 | 0 (unchanged) | roll is possible again when control returns |
| pact / sin on-dash proc gate (`rollProcCdS1980`) | 1.2 s | 1.2 s (unchanged) | |

Hero walk speed is unchanged (4.5 u/s). Roll peak speed is about 4.2× walk, mean 2× walk. With rollIFrameS2007 0.3125 (t2008, assumed), the i-frames cover about 91 % of the distance (4.1 u of 4.5 u). The vulnerable part is the last 0.19 s (0.11 s of slowing to a stop and 0.08 s of lag) and about 0.4 u. If VH wants a riskier landing like Gungeon's moving second half, lower `rollCurveExp2007` (1.4 gives about 81 %), raise `rollEndLagS2007`, or lower `rollIFrameS2007`.

Code: new `Scripts/Runtime/HellordRollFeel2007.cs` (state, curve, events, anim hook); small hooks in HellordV49 `Dash49` (`RollWatch2007`, `RollBegin2007`, `RollStep2007`, `RollEnd2007`), HellordGungeonFeel1972 (the three roll accessors pick the t2007 numbers), HellordGame `UpdateHero` (anim hook) and 13 new tuning fields (header "t2007 roll feel"). `_dashT49` still means "the roll is locked" and runs for the TOTAL time, so walk lock, the dash-ring FX, kit hooks and every `_dashT49 = 0` interrupt behave as before. A Gonggong Ride the Flood keeps the old linear 4 u / 0.7 s speed.

### 7.3 Measured (old Linux player under xvfb, fixed 60 fps clock, 5 directions, no human)
Harness `t2007` (test build only, not in the repo; `/workspace/t2007_wire/`, log `out/smoke4/rt.txt`). Distance is the hero position at the last locked frame (so up to one frame of motion, 0.1 u at old speeds, is not counted).
| | OFF (t1980) | ON (t2007) |
|---|---|---|
| distance (E / NE / N / W / S all equal) | 3.90 u (4.0 minus the last frame) | **4.50 u** (the game's own count 4.50) |
| locked time | 0.700 s | **0.500 s** |
| i-frames (last frame with i-frames) | 0.333 s (48 %) | **0.283 s (57 %)** (game event: ends at 0.30 s, frame-rounded) |
| peak speed | 5.7 u/s (constant) | **19.0 u/s** in the first frame |
| speed at 25 / 50 / 75 % of the moving time | 5.7 / 5.7 / 5.7 | 15.2 / 9.7 / 4.2 u/s |
| mean speed while moving | 5.6 u/s | 9.0 u/s |
| parked enemy bullet hits (hero rolls past a bullet at 1.5 / 2.5 / 3.4 / 3.9 / 4.3 u) | miss at 1.5, hit from 2.5 | miss at 1.5, 2.5 and 3.4, **hit at 3.9 and 4.3** |
Event order for one roll: Takeoff@0.00 > IFrameTravel (every moving frame, 18 of them) > IFramesEnd@0.30 > Landing@0.43 (movement stops) > Recovered@0.50.

t2008 (HA's 8×5 roll sheet in, `rollIFrameS2007` 0.3125, same player, fixed 60 fps): locked time and distance unchanged (0.500 s / 4.50 u). The game's i-frame-end event is **0.313 s** (62.5 % of the total). A last-frame sample of `_iframe > 0` still reads 0.283 s (the same rounding as t2007).

On-dash procs and ring (feel ON vs OFF, same results): plain roll, Pact Pyromancer (fire trail +1) and Sin 19 each ran their hook once per roll (`procCalls` 1, skips 0) and the HFX dash ring (`ETG_HeroDash`) was drawn. Pact Stormcaller Thunder Step blinks at the start and ends the roll at once (`_dashT49 = 0`), as it did before; the roll events then fire Takeoff > Landing > Recovered with `interrupted = true`, and no ring is drawn (also the same as OFF). Gonggong Ride the Flood: 1 ride, 0.60 s, 3.3 u, 5.5 u/s (old roll speed 5.7), no roll-anim override. Sin 19 spawned no burn patch in this empty room in either mode (same as the t1980 note: hook ran, patch not confirmed).

### 7.4 Hooks for HA's roll sheet and HFX's roll FX (empty / null-safe)
- **Hero roll anim row** (`HeroRollAnim2007`, called in `UpdateHero` after the attack pose): when `Resources/HellordArt/Hero36/hero_36_roll.png` exists it replaces the base sprite while a roll is in flight. Sheet: 36x36 cells, pivot (18, 35), a row-major grid (top row first). `rollSheetCols2007` frames per row (default 8), `rollSheetRows2007` direction rows (**default 5** as of t2008, when HA's sheet landed; 1 = side only; 3 = side, up, down; 5 = side, up, down, up-diagonal, down-diagonal). Side and diagonal rows face EAST and are mirrored for west (`flipX` from the roll direction; up / down rows keep the last facing). Direction sectors: rows 3: up if the angle to horizontal is at least 60°, down at -60° or below; rows 5: up at 67.5°+, diagonal 22.5°-67.5°, side below 22.5°. Frame = floor(roll progress of the TOTAL time x cols), so the animation follows the roll, not the clock. Optional `Hero36/hero_36_roll_outline.png` (same layout) for the outline; without it the outline is off during the roll. The 16-frame trait overlays (`hero_36_t_*`) are hidden during the roll sheet (`rollHideOverlays2007`, default on) because they are aligned to the 16-frame base sheet. **No sheet = nothing changes**.
- **t2008 smoke (HA's real sheet, 288x180, 8 cols x 5 rows, pivot 18,35, east-facing, plus `hero_36_roll_outline.png`):** Linux player, all 8 directions plus an extra north roll that started facing west. `fails=0`, `errors=0`. Every roll used the expected row and frame (`hero_36_roll_{row*8+frame}` and the matching outline). West / NW / SW were the east / NE / SE rows with `flipX`. The north row kept the last facing (east and west both checked). The 4 trait overlays (Fireball + Storm Ring, front and behind) were hidden on every roll frame and were back after the roll. Grounded frames (idle, roll f0, f5-f7, after) have the sprite's lowest opaque pixel 1 art-px below the pivot, the same as the 36 px idle/walk sheet; mid-roll frames lift off by up to 2 px, which is the somersault, not a pivot jump. Contact sheet: `Docs/previews/t2008_roll_contact.png` (also `/workspace/t2007_wire/chk/t2008_roll_contact.png`). The Nov 25 player does not contain the new sheets; `HArt.LoadTex` (null in production) lets the test build load them from the project folder.

- **Roll FX events**: `public static event System.Action<RollFxInfo2007> HellordGame.RollFx2007` plus the empty method `RollFxBuiltin2007(RollFxInfo2007)` for HFX to fill in. Events: `Takeoff`, `IFrameTravel` (every frame the hero moves with i-frames), `IFramesEnd`, `Landing` (movement stops; also fired if a blink interrupts, with `interrupted = true`), `Recovered` (control back). `RollFxInfo2007` has the event, position, direction, roll id, time, total, progress of the total and of the moving part, speed, i-frame time left and `interrupted`. `rollFxHooks2007` turns the hooks off. The hooks draw nothing.

### 7.5 Not tested
- No human play-test; the feel (is 0.5 s / 4.5 u / 1.8 snappy and readable, and does HA's roll read clearly?) is VH's call. (t2009: HFX's roll FX are now hooked into `RollFxBuiltin2007`, see 7.6. The old HFX dash ring `ETG_HeroDash` and the take-off white burst are hidden during a roll by default.)
- Unity Editor and Inspector (the new AnimationCurve field and tooltips were not seen); a real GPU.
- (t2008: HA's 5-row sheet and outline were drawn in the Linux player in all 8 directions. Still untested in the Editor, and still no HFX roll FX.)
- Rolling into walls and props (the old code does the same clamp; the curve was not run against a wall), rolling while hooked or frozen, Xingtian leap / stampede, Zhong Kui and Nezha kit dashes with the new timing. Kit after-hooks still use `dashDistU49` 3.2 u for their own blink / trail length.
- Boss rooms and a full dodging-bot A/B with the new curve (the t1972 bot planner still plans with the old linear roll model, so do not read its numbers).
- ETG's real speed curve and distance are unknown (section 7.1); 1.8 and 4.5 u are assumptions.

### 7.6 t2009 roll FX (HFX `Art/fx_roll`) wired (2026-12-03 ~23:55 UTC+7). Compiled clean (both scripts), smoke-run in the old Linux player, NOT tested in the Editor, NOT play-tested by a human, NOT pushed
VH 22:41 UTC+7: "make art and effect for the roll and balance it and I will see if we will keep it or not". The roll now has HA's art (t2008), the t2007 timing and HFX's FX. **No gameplay number changed in t2009**; the FX only read the roll.
- **Code.** `Runtime/HellordRollFx2009.cs` (the wiring) and `Runtime/HellordRollFxPort2009.cs` (HFX's `port/RollFX_Port.cs`, maths unchanged). It is hooked in `RollFxBuiltin2007`, draws from `Fx2002End`, and clears in `Fx2002Clear`. The masks `RG_Kick` / `RG_Skid` / `RG_Touch` / `RD_Puff` are in `Resources/HellordArt/fx_roll/` (readable, point filter). It is a CPU port like t2002, so no new GPU shader is in the build.
- **What reads what (live values only, re-read at every event).** T = `DashTime1972` (0.50), I = `DashIFrame1972` (0.3125), mt = `RollMoveTime2007` (0.42), D = `DashDist1972 x XtDashDistMul1838` (4.5 u), ex = `rollCurveExp2007` (1.8; with `rollUseCurve2007` the curve slope at 0 and a streak length exponent of 0.6), peak = ex·D/mt (19.3 u/s), vavg = D·16/mt (171 px/s), F = 0.45 u footprint (7.2 px).
  - Take-off: kick scuff (radius 2F, life 0.9T, ground) and kick dust (6 chunks + 3 puffs thrown back, life min(0.6T, 0.48)).
  - I-frame travel: the streak (half width 0.8F) grows from the take-off point while the hero is invulnerable, then stops growing and fades by 1.5T. Two steel echoes of the roll frame showing now drop at t ≥ I/3 and 2I/3 (0.117 s and 0.217 s at 60 fps). They hold until the i-frames end, then thin out.
  - I-frames end: touch-down ring (radius 1.6F, one rim pop of at most 0.13 s) and touch-down dust (5 + 2).
  - Landing: stop dust (4 + 2). If the roll was interrupted (blink): no stop dust, the streak dissolves at now + 0.5T, and the echoes keep their hold.
  - Recovered: cleanup only.
- **Per floor.** HFX `roll_materials.json`: K Ox Pit 1.1 / Frozen 1.3 / Burning 1.15 / Mortar 1.0. Kick, streak and ring Dark / Lift / GlowHit per floor; a dust colour ramp per floor; embers on Burning only (0.35). Echo colours are the same on all floors.
- **Draw order.** The kick, streak and ring draw at the ground order (`Fx02Ground0`, the old dash ring's slot, 2x multiply body + additive glow twin), under the hero and every actor. Echoes and dust are y-sorted at their drop / burst point, so the hero (sort 32000) is always on top.
- **Toggles (HellordTuning header "t2009 roll FX", all ON).** Master `rollFx2009`. Pieces: `rollFxKick2009`, `rollFxKickDust2009`, `rollFxStreak2009`, `rollFxEchoes2009`, `rollFxTouch2009`, `rollFxTouchDust2009`, `rollFxStopDust2009`. Also `rollFxBlinkRing2009`, `rollFxPosFix2009`, `rollFxHideOldDisc2009` and `rollFxHideOldBurst2009`. The old disc and burst only hide while the roll FX actually draw; master off brings both back.
- **One-tick position lag (WIRE_NOTES §1).** `rollFxPosFix2009` ON: the events emitted inside `RollStep2007` (travel, i-frames end, landing) carry `_heroPos + this tick's step`, so the echoes, ring and stop dust sit where the hero is drawn that frame. This also applies to the public `RollFx2007` event (no other subscriber exists). OFF = HFX's lagging position (≤ 0.3 u at peak).
- **Blink cuts the roll before the i-frames end** (Thunder Step etc.; `IFramesEnd` never fires). Assumed: `rollFxBlinkRing2009` ON plays the touch-down ring + dust where the hero is when `_iframe` runs out (HFX's WIRE_NOTES option). OFF = no ring for such rolls.
- **CPU cost (old Linux player, llvmpipe, Mono; not representative of a real PC).** About 1.4 ms per frame on average while a roll's FX live (≤ 7 pieces), with spikes of 4-9 ms when an echo or a diagonal streak is first rastered, and one 38 ms frame (probably GC). To keep it down: each piece keeps its own sprite, and the ground and echo images only re-raster when their stepped time terms change. Dust and echoes use exact re-orderings of the port's maths (`RasterDustFast` / `RasterGhostFast`), checked in the harness against the per-pixel port: dust 0 mismatches in 778k px; echoes 0 mismatches in 5.6M px, apart from 160 px where the port's CPU `Hash()` returned a negative number from float precision. There the port drops the pixel and the GPU `frac()` would not, so the fast path keeps it.
- **Smoke (`/workspace/t2007_wire`, `-rtOnly t2009`, run t2009f, fixed 60 fps).** errors 0, no exceptions. All 4 floors, east and west, plus NE / SW / N / S on Ox Pit. Each roll gave Takeoff@0 > IFrameTravel > IFramesEnd@0.317 > Landing@0.433 > Recovered@0.500 and spawned kick 1, streak 1, ring 1, dust 3, echoes 2. The old disc was never drawn during a roll. West echoes are mirrored (`flip=True`). Cut at 0.20 s (blink stand-in, +2 u): no IFramesEnd, no stop dust, 1 echo, streak life cut to 0.45 s, blink ring fired once at the new position; west the same. Cut at 0.36 s: IFramesEnd already fired, no blink ring. Blink ring OFF: no ring. Echo + stop dust OFF: neither spawned. Master OFF: nothing spawned, old disc + burst back. Keep-old toggles: both draw again. Live what-if 0.7 s / 0.35 s / 4 u / exp 1: kick life 0.63, i-frames end at 0.350, landing at 0.633, all sizes from the live numbers.

### 7.7 t2010 roll FX v2 (HFX `Art/fx_roll/v2`) wired on top of 7.6 (2026-12-04 UTC+7). Compiled clean (both scripts), smoke-run in the old Linux player, NOT tested in the Editor, NOT play-tested by a human, NOT pushed, no version bump
HFX answered the t2009 review (streak read as a hard line, weak Frozen echoes, kick pasted on). **No gameplay number changed**; only `HellordRollFx2009.cs`, two masks and a one-line hash clamp.
- **Streak** = a soft, floor-tinted stipple smudge: new mask `RG_Skid` (32x20, dissolve rank in alpha), half width 1.4F (was 0.8F), life T (was 1.5T), per-floor Shade `GroundShade` (24151f / 0a2036 / 2a0a10 / 1a100e) and `StreakF` Dark / Lift, `CapPx` 10, `EndK` 0.35, `OutSteps` 4. Interrupted (blink): cut at now + 0.3T (was 0.5T).
- **Echoes** lighter on Frozen only (`Ghost(theme)`); the outline `181425` stays.
- **Kick** = back-fan: new mask `RG_Kick` (32x24), `KickF` per floor, life 0.6T (was 0.9T), grow 0.2T, dissolve 0.3T; kick dust speed 0.8 vavg (2.3x), puff travel 0.3 D (3x), spread 100 deg; touch / stop dust a bit faster and longer (0.35 / 0.25 vavg, puffs 0.14 / 0.10 D, life 0.55 / 0.50 T).
- **Dust colours** from the real floor: new `DustRamp` per theme (Ox Pit = the grey stone room). The brown dirt rooms of Ox Pit use the grey ramp for now (see Decisions t2010).
- **Hash clamp.** `Hash()` in `HellordRollFxPort2009.cs` and `EnemyTellFX1975.Hash` (HellordEnemyWire1975.cs) now return 0 instead of a tiny negative number. `EnemyTellFX1975.Hash` is also what the t1975 tells and the t2002 ground / patch ports use, so they get the same one-line fix.
- **Tests (old Linux player, xvfb).** Smoke `-rtOnly t2009`: errors 0; every roll Takeoff > IFrameTravel > IFramesEnd@0.317 > Landing@0.433 > Recovered@0.500 and spawned kick 1, streak 1, ring 1, dust 3, echo 2; interrupted rolls (cut 0.20 / 0.36): streak life cut to now + 0.3T. Fast raster vs port: DUSTCHECK 1008 cases and GHOSTCHECK 7040 cases (incl. the Frozen ramp) 0 mismatches. Hash clamp: 480000 positions, never negative, identical to the old value wherever the old value was not negative (619 positions went below 0 in a fused-product emulation, the clamp fixes them). t1975 / t2002 ground + patch rasters give a bit-identical checksum with and without the clamp; t2002 jobs snowball_frozen, bomber_burning, field_frozen, sack_mortar: errors 0, same `seen=[...]` as before. Contact sheets: `/workspace/t2007_wire/chk/t2010_*.png`.
- **Not tested:** Editor, a real GPU / PC frame time, a human play-test, a real Thunder Step blink, the Ox Pit dirt rooms with a dirt dust ramp (not wired).

### 7.8 t2013 roll FX v3 + sRGB-off masks + west-echo FlipX (2026-12-04 ~04:30 UTC+7). Compiled clean (both scripts), smoke-run in the old Linux player, NOT tested in the Editor, NOT play-tested, no push, no version bump
HFX `Art/fx_roll/v3` (TEXTURE_IMPORT_LIST.md, WIRE_NOTES_delta.md). No gameplay timing or distance changed.
- **A. Import.** sRGB OFF and Alpha Is Transparency OFF on the 46 data masks listed in TEXTURE_IMPORT_LIST.md (`fx_roll` RG_*/RD_Puff, `fx_enemy_tells` all ETG_mat_*, TP_*, ETF_*, TF_*). `hero_36_roll.png` stays sRGB ON. Read/Write left as it was. GUIDs unchanged. The CPU ports (`V37Recolor.Pixels` -> `Texture2D.GetPixels32`) read the stored bytes, so their output does not change with the import flag (the flag only changes GPU sampling).
- **B. West echoes on the GPU path.** `RollFX_Ghost` gained `_FlipX` (HFX shader, FXC/DXC pass). The hook sets `_FlipX` from `p.flip` and always binds the normal roll sheet. The west-echo CPU fallback is gone.
- **C. v3 leftovers, CPU and GPU (live tables).** New `RG_Skid.png` (core alpha raised so N/S centre rows dissolve earlier). Ox Pit `DustRamp` is now `25130e 533d39 624b48 947a76` (one ramp for grey stone and brown dirt). Burning `StreakF` Dark 0.90 -> 0.72.
- **Not tested:** the Editor / a real GPU, the GPU look of the 46 masks after the sRGB change, `_FlipX` on the GPU (the Nov 25 player does not contain the shaders), the new `RG_Skid` pixels in the old player (its packed textures are unchanged).
