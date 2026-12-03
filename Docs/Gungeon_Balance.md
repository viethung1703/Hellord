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

`gungeonRoll1972` (**on** as of t1980) sets:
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
