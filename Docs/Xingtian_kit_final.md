# Xingtian, the Headless War God — FINAL kit spec

**Status: LOCKED PICKS.** The 13 kit skills are in game (t1838, v5 FX). The two new LMB totems (t1853) are in game with placeholder icons and placeholder visuals until Hellord Art / Hellord FX deliver finals. Every number lives in `HellordTuning` (prefix `xt`). Names below are the locked names VH picked.

Pact: Xingtian / Blood Reaver (path 3), blood and physical. LMB basics (t1853, VH-approved): Blood Whip, Headsman's Chop, Earth-Splitting Slam, Twin Axe Throw, **Headless Warrior Totem** (replaces Phantom Axes in the offer pool; Phantom Axes enum/code kept, not offered), **Earthshaker Totem** (6th basic).

### Headless Warrior Totem (t1853)

Click plants a totem at the cursor, clamped to 7 u reach. Cooldown 1.4 s. Lifetime **8 s** (`xtHwLifeS1853`). Every **0.7 s** (`xtHwPeriodS1853`, first chop at **0.2 s**, `xtHwFirstS1853`; t1944u, was 0.7 s) it chops the nearest enemy within **4 u** (`xtHwChopRU1853`; t1933u, was 2.5 u) for **8 damage** (`xtHwDmg1853`, usual damage pipeline / level) and applies Bleed. **Shared totem limit (t1868):** both totem skills share one limit of **1 totem** (`xtTotemLimit1868`); Twin Idols raises it, hard max **2** (`xtTotemMax1868`). Planting past the limit removes the oldest totem of either kind. The old 2 / 3 caps by skill level are gone. Tags: Melee, Hit, Physical, Blood, Totem, **Strike, Duration**. Untargetable; times out. Radii / reach read the skill's live radius (`s.R`).

### Earthshaker Totem (t1853)

Click plants a totem at the cursor, clamped to 7 u reach. Cooldown 2.5 s. Lifetime **10 s** (`xtEsLifeS1853`). Every 1.5 s (`xtEsPeriodS1853`, first stomp at **0.2 s**, `xtEsFirstS1853`; t1944u, was 1.5 s) it stomps a shockwave ring of radius **6 u** (`xtEsStompRU1853`; t1940u, was 5.5 u, earlier 7 u / 3 u): 14 damage + knock-back about 1 u. Same shared limit as the Warrior Totem (1, max 2 with Twin Idols; no level caps). Tags: Area, Hit, Physical, Totem, **Slam, Duration**. Untargetable; times out. Reach uses `s.R`, the stomp disc uses `s.RA`.

Cut from the options list (not in this kit): M4 Bloodletting Dash, S6 Buried Head Mound, U4 Exsanguinate (Crimson Tide).

---

## 0. Locked loadout

| Slot | Key | Count | Locked skills |
|---|---|---|---|
| Movement | SPACE | 4 | Shield Stampede, Earthshaker Leap, Whirling Dance Step, Gan Shield Guard |
| Special | RMB | 5 | Mark of the Headsman, Sundering Curse, Roar of the Headless, Shield-and-Axe Dance, Blood Rite |
| Ultimate | R | 4 | Heaven-Cleaver, Berserker Fury, Fight On, Headless, Mountain-Splitter |

That is 4 / 5 / 4 (Zhurong is 3 / 5 / 4). One pick per slot per run, through the existing level-up kit cards (`KitOffers1639` shape). When built: a new toggle (e.g. `xtKit`), active on pact path 3 while `kit1618` is on; shares `ZhRun*1639` picks, `ZhMoveCd` / `ZhSpecCd` / `ZhUltCd`, level cards and the kit bar. Skill instances live in the existing `_zkI1651` array after Zhong Kui (`NkK0 = 37`).

Official names are the ones in the table. Earlier flavour alternatives (Gan Rush, Titan's Leap, Beheading Mark, and so on) are discarded.

---

## 1. Conventions (single source of truth)

All of this already exists. New Xingtian numbers copy it; nothing is hardcoded in skill code.

### 1.1 Level, sockets, kit hit

- Kit skill Lv1–5 (`HData.MaxSkillLevel`). Picking the owned skill again levels it. Lv2–4 open support sockets 2–4 (`OpenSlots = min(level, 4) - socketed`, `MaxSupports = 4`).
- Damage scales by `HData.LevelMul` = `1 + skillLevelStep × (Lv-1)` with `skillLevelStep = 0.12`, `skillMaxSpike = 1`: **×1.00 / ×1.12 / ×1.24 / ×1.36 / ×1.48**.
- Kit hit = `ZkHit1651(k)` = `SkillDamage(ZhurongKit) × kitDmgMul1618 × support More() × LevelMul`. Every “× kit hit” below is this value at the shown level.
- Cooldown, radius and duration are fixed tuning values, then multiplied only by the **support** part of `CdMul` / `AreaMul` / `DurMul` (`ZkCd1651` / `ZkR1651` / `ZkDur1651`). Global intensity / sin multipliers stay off the kit, same as the other pacts.
- Card copy uses live tokens (`{kit}`, `{cdm}`, `{dm}`, `{T.xt…}`), no baked numbers.

### 1.2 Numbers this kit reuses

| Role | Value | Copied from |
|---|---|---|
| Movement CD | 8 / 9 / 10 / 12 s | Thunder Step 8, Ghost Step 10, Effigy / Floodgate / Wall 12 |
| Dash distance | `dashDistU49` = 3.2 u | existing dash |
| Leap distance mul | 1.25 × dash | Thunder Step `tsDistMul1666` |
| Boss interrupt | 0.3 s | Rime Coat / Mirror Flash `ggBossStun1682` |
| Special CD | 12 / 14 / 15 / 16 s | marks 12, curses 14, War Cry 15, Smolder Ring 16 |
| Pick radius | 5.5 u | Pyre Mark / Mark of Judgement / Drowning Mark / Soul Plague |
| Curse delay / radius / life | 1.5 s / 3.8 u / 6 s | Flammability `flDelay1618` / `flR1618` / `flDur1618`; Decrepify 3.8 u, 6 s, 14 s |
| Physical vuln | +25% | Decrepify `nkDecrVuln1713` and Shock’s +25% at support Lv1 |
| Ring / zone radius | 3.8–4.9 u | Smolder 3.8, Static Field 4.2, Sun’s Wrath 4.9, War Cry 5.6 |
| Life-cost floor | 0.4 × max HP | Static Field `sfFloor1666` |
| Bleed | 0.25 × hit dmg / s for 3 s | `StBleedDps1825` / `StBleedS1825` |
| Whip heal / cap | 0.4 HP per hit, 1.5 HP/s | Blood Whip Lv1 heal; Life Leech Lv2 cap `supLeechCapPerSec` |
| Chop blood wave | r 2.4 u, ×0.6 | `chopWaveRU1567` / `chopWaveMul1567` |
| Slam cracks | shared field list, cap, life, slow, erupt | existing Earth-Splitting Slam tuning |
| Ult CD | 40 / 45 / 60 s | Heaven-Splitting Arc 40, Sun’s Wrath / Ossuary / Tribunal 45, Molten Heart / Pillars of Ao 60 |
| Ult arm (count) | 30 melee hits on bleeding demons | Ossuary Nova `nkNovaNeed1713` |
| Ult fall / impact | 0.6 s, r 4.9 u, ×8 / boss ×10 | Sun’s Wrath `swFall1618` / `swR1618` / `swDmg1618`; Judgement Warp boss ×10 |
| Low-life arm / disarm | below 35% / above 60% | Pillars of Ao `aoArm1682` / `aoDisarm1682` |
| Fury / dance window | 6–8 s | Gan-Qi Dance 6; Molten Heart / Berserker Fury 8 |
| Screen-long fissure | 12.75 u reach | The Great Flood / Eternal Winter `gfReach1682` |
| Jagged ground | 4 s, 40% slow, erupt ×0.6 | PoE2 Earthquake duration mapped to Frozen River slow 0.4 and Chop wave ×0.6 |

### 1.3 Camera (640×360) and range table

1 world unit = 16 px. The current camera is **640×360** (this spec was first written at 480×270). The screen is about **40 × 22.5 u** (was about 30 × 17 u). The hero is about 2 u tall.

Range table (px at 16 PPU): 2.2 u = 35 px, 2.4 u = 38 px, 3.2 u = 51 px, 3.8 u = 61 px, **4 u = 64 px**, 4.8 u = 77 px, 4.9 u = 78 px, 5.5 u = 88 px, 5.6 u = 90 px, **6 u = 96 px**, 7 u = 112 px, 12.75 u = 204 px.

t1933u (VH-approved, for the 640×360 camera): Earthshaker Totem stomp `xtEsStompRU1853` 3 u → **7 u** (112 px). Headless Warrior Totem chop `xtHwChopRU1853` 2.5 u → **4 u** (64 px). The two totems were added after the skill-range pass and had kept the old small numbers. Pixel notes below that still say “At 480×270” are the original visual sizes at that camera.

t1936u (VH): Earthshaker stomp `xtEsStompRU1853` 7 u → **5.5 u** (88 px). The Headless Warrior chop stays **4 u** (64 px).

t1940u (VH): Earthshaker stomp `xtEsStompRU1853` 5.5 u → **6 u** (96 px). The Headless Warrior chop stays **4 u** (64 px).

t1944u (VH): first attack for both totems `xtHwFirstS1853` / `xtEsFirstS1853` → **0.2 s** (were the intervals, 0.7 s and 1.5 s). The chop / stomp period is unchanged.

### 1.4 Tags and supports (existing)

`STag` has 31 of 32 bits used (`Decoy = 1<<30`). This kit reuses existing tags only. No new tag.

Supports attach by `needs` tag, one per `category`, Lv1–3 from tuning arrays. Echo still excludes Movement / Special / Ultimate (basics only). Multi / Pierce / Fork stay on Twin Axe only (no kit skill is a Projectile).

Buff-only skills (Shield-and-Axe Dance, Berserker Fury, Fight On, Headless) have no Hit tag, so only Faster Casting (Any) and Duration attach. That matches Hearth Blessing, Molten Heart, Grounding Ward, Bone Armour and Storm Stride. This is locked, not an open question.

---

## 2. New status: Armour Broken

VH: a **new** status, with its own legend colour and status word. It is not a reuse of Curse.

### 2.1 Data

- Add `Status.ArmourBroken` to the `Status` enum (after `Curse`).
- Status words (multi-word first, same list as `CardCopyD1831.StatusWords`): **`ARMOUR BROKEN`**, then `BROKEN ARMOUR`.
- Legend colour: **`#d4a04a`** (`Color32(0xd4, 0xa0, 0x4a, 255)`), a brass / broken-bronze that does not collide with burn orange `#f77622`, bleed pink `#f6757a` or curse magenta `#b55088`. `StatusCol` returns this for words starting with `ARMOUR` or equal to `BROKEN ARMOUR`.
- Duration and amp live in tuning, not in code: `xtBreakS` (base 6 s, the curse-life convention), `xtBreakAmp` (0.25, Decrepify / Shock-Lv1), `xtBreakWeak` (0.15, they deal 15% less). Duration support on Sundering Curse stretches `xtBreakS` through `ZkDur1651`. The Armour Break support uses its own duration `xtSupBreakS` (4 s) and amp array `{0.10, 0.15, 0.20}`.

### 2.2 What it does

While a demon is Armour Broken:

1. **Physical hits against it** deal `× (1 + amp)` damage. Applied in `Hit` / `Damage` the same way Decrepify’s vuln is (`dmg *= NkVuln1713(e)`) and Shock is (`dmg *= 1 + e.shockAmp`): a separate multiplier, **multiplicative** with Shock (and with Decrepify, which cannot appear in the same run).
2. **Its outgoing damage** (melee contact and bullets) is `× (1 - xtBreakWeak)`.
3. It does **not** explode on death. That stays exclusive to `Status.Curse` (Curse Rune).
4. It does **not** slow. Slow stays on Slam cracks, Blood Rite’s circle, and so on.

One instance per demon: one timer, one amp. Reapplying refreshes the timer to the new duration and **keeps the higher amp** (so Sundering Curse’s +25% wins over the support’s +10–20%). DoT ticks (bleed) are not Physical *hits* and do not get the amp; the hits that *inflict* or refresh bleed do.

### 2.3 How it stacks with Curse (and everything else)

| Other status | Stacks? | Result |
|---|---|---|
| Curse (`Status.Curse`) | Yes, independent | Curse still explodes on death. Armour Broken still amps Physical hits and weakens the demon while it lives. A cursed-and-broken demon does both. Sundering Curse does **not** apply `Status.Curse`. |
| Shock | Yes, multiplicative | Physical hit × (1 + break amp) × (1 + shock amp). Shock still amps non-Physical hits; Armour Broken does not. |
| Bleed, Burn, Chill, Freeze | Yes, independent | Timers and effects do not overwrite each other. Armour Broken does not change bleed tick damage. |
| Decrepify vuln | Yes, multiplicative | Cannot happen in a legal Xingtian run (different pact). |

### 2.4 Readability

A small cracked-plate pip over the demon, brass-coloured, plus a brief body tint on apply (same idea as `bleedTint948` / `bleedTintS948`, using the brass colour). The status keyword on cards is always the words **ARMOUR BROKEN**, in `#d4a04a`.

t1960 (VH, 1 Dec): the head mark is Hellord Art's **v2 option V2-A "offset split"**: a whole heater shield (13x15, outline never broken) that a jagged black split runs through from the top rim to the point, the right half sagging 1 px. `XTF5_ArmourBroken.png` + `_Data.png` (192x24, 8 cells of 24x24, pivot (12,23), same metas / GUIDs) on `XTFX5_ArmourBroken`: cells 0-3 play once at 10 fps from the moment the status is applied (struck, crack, crack runs, split + 2 chips), then cells 4-7 loop at 4 fps (hold, 1-2 px glint on cell 6). Refreshing a still-broken demon keeps the clock, so the break plays once. The legacy `XTFX_ArmourBroken` material (old art) is never drawn: with the HFX kit off, the placeholder brass discs draw instead.

---

## 3. New meter: Rage

VH: a **new** meter that fills from hits and arms Berserker Fury (U2). One meter, one source of truth.

### 3.1 When it exists

The meter is live only when Berserker Fury is the picked ultimate (same rule as Sun’s Wrath’s burn meter, Ram of Buzhou’s wrath, Ossuary Nova’s bone hits). If U2 is not picked, the meter does not fill and is not drawn. The Rage support still has a job in that case: see §8.2.

### 3.2 Fill, cap, decay (all tuning)

| Tuning | Placeholder | Copied from |
|---|---|---|
| `xtRageNeed` | 80 | between Ossuary Nova 30 and Tribunal 120 |
| `xtRageOnHit` | +1 | a normal demon you hit |
| `xtRageOnElite` | +3 | an elite you hit (Tribunal is 1 / 5 / 15 for shocks; hits are more frequent, so this is smaller) |
| `xtRageOnBoss` | +8 | a boss you hit |
| `xtRageOnTaken` | +2 | a hit **you** take |
| `xtRageGrace` | 4 s | PoE 2 Rage’s 4 s; Ram of Buzhou grace is 2 s |
| `xtRageDecay` | 5 / s | PoE 2’s 5 Rage / s; Ram decays 5% of a full meter / s |

Rules:

- Integer 0 .. `xtRageNeed`. `Mathf.Min` when adding; never negative.
- **Hits you deal:** every Hit-tagged hit from you or your kit (basics and kit skills). Bleed / burn ticks do not count. Use the Tribunal-shaped 1 / 3 / 8 split above. No per-second lockout (Ossuary Nova just counts hits); `xtRageNeed` is the knob if packs fill it too fast.
- **Hits you take:** incoming enemy hits and contact damage only. Your own life costs (Blood Rite, Mountain-Splitter, supports) do **not** grant Rage.
- **Grace and decay:** if no Rage has been gained for `xtRageGrace` seconds, lose `xtRageDecay` per second (Ram of Buzhou’s grace-then-decay). A new gain stops the decay and resets the grace.
- **Carry-over:** the meter carries over rooms and resets per run, same comment as `ZhSunMeter1618` / `NkBoneHits1713` / `GgWrath1682`.
- **Arming:** U2 is armed when `Rage >= xtRageNeed` and the ultimate is off cooldown. Pressing it **spends the meter to 0**, starts the 8 s fury, and starts the 60 s cooldown. Rage does not fill during the fury (the fury *is* the payoff). After the cooldown, it fills from 0 again.

### 3.3 UI (kit bar, existing pattern)

Follow `KbUltProgress1646` / `KbCount1646` exactly. No new bar widget.

- While cooling: the existing dark sweep + countdown, no meter fill (same as every other ult).
- While building: an orange fill rises from the bottom of the 24 px icon (`C716(0xf77622)` at 0.5 alpha, gold top edge `0xfee761`), height = `floor(24 × Rage / Need)`, capped at 23 until armed. Plus the **`n/N` count** overlay (same digits as Ossuary Nova, e.g. `45/80`).
- On the transition to armed: pulsing gold border (`KbGlow1646`) and one `ui_confirm` (the existing one-shot rule; a fresh pick never chimes).
- Armed and ready: the gold pulse, no dim fill.
- During the 8 s fury the slot is already on cooldown, so the sweep covers it; no second buff bar.

---

## 4. Life-cost rule (re-checked after the cuts)

M4 Bloodletting Dash and U4 Exsanguinate are cut. The remaining spends are **Blood Rite (S5, 8% of current HP)** and **Mountain-Splitter (U5, 20% of current HP)**, plus two optional supports (Bloodletting, Corrupting Cry).

One shared rule, one floor, all in tuning:

- Floor `xtLifeFloor` = `0.4` (Static Field `sfFloor1666`). A spend can never take you below `xtLifeFloor × max HP`.
- Actual spend = `min(intended, max(0, hp - floor × maxHp))`.
- **The skill always fires.** If you are already at or below the floor, the spend is 0 and the effect is unchanged (Static Field still pulses at low life).
- Intended costs: S5 = `xtRiteCost` (0.08 × **current** HP); U5 = `xtSunderCost` (0.20 × **current** HP). The Bloodletting support uses a small fraction of **max** HP (`{0.005, 0.0075, 0.01}`), so it stays predictable under Faster Casting. Corrupting Cry uses `xtCryCost` (0.03 × **current** HP).
- Life costs are not “hits taken”: they do not fill Rage, and they are not banked by Fight On, Headless.
- **S5 and U5 may both be picked in one run.** Two different skills, two spends, same floor.
- **One life-cost support per skill.** Bloodletting and Corrupting Cry share category `"Life Cost"`, so they cannot both sit on Roar of the Headless.
- **Bloodletting and Corrupting Cry cannot socket on S5 or U5** (those skills already spend HP). Implement as a `when` / skill-id filter on the support, or a `SkillDef` flag such as `lifeCost` — not a new tag.

---

## 5. MOVEMENT (SPACE)

Common rule: own cooldown via `ZkCd1651`; while cooling, SPACE is the ordinary dash (`dashCooldownS49` = 1.2 s, `dashDistU49` = 3.2 u). Kit movement does not change the 1.2 s dash CD; it has its own.

### 5.1 Shield Stampede

- **Tags:** `Movement | Cooldown | Area | Hit | Physical | Melee`. Innate: Bleed.
- **Behaviour:** SPACE becomes a shield-first bull rush along the dash line (`dashDistU49`). Demons in a strip of width `xtRushW` (1.6 u, 26 px) are shoved sideways about 2 u, staggered `xtRushStag` (0.4 s; bosses: `ggBossStun1682` 0.3 s) and take `xtRushDmg` (×0.6) kit hit. You are not slowed by demons you push. The HA shield sprite is shown for the duration of the rush.
- **Cooldown:** `xtRushCd` = 9 s.
- **Scaling:** damage × `LevelMul` only. Bigger Area widens `xtRushW` (and the shove) through `ZkR1651`.
- **At 480×270:** a 26 px shield wedge ploughs a clear lane ~51 px long. Shoved demons slide ~32 px. Reads as a lane opener, not as Ghost Step’s pass-through.
- **Tuning:** `xtRushCd`, `xtRushW`, `xtRushStag`, `xtRushDmg`. Distance is `dashDistU49` (do not copy the number). Boss interrupt is `ggBossStun1682`.
- **Supports:** Added Damage, Bleed, Bigger Area, Faster Casting, Executioner, Life Leech, Explode on Kill, Soul Harvest, Open Wounds, Vampiric Wounds, Contagion, Armour Break, Heavy Blow, Rage, Bloodletting.
- **FX / art:** HA shield sprite in a rush pose (see §9). HFX: a short dust-and-spark strip along the path, a shield wedge in front of the hero, a stagger pip on shoved demons, a bleed flash on hit. Icon key: `shieldstampede`.

*Card: “H: YOUR DASH BECOMES A SHIELD RUSH THAT SHOVES DEMONS ASIDE.” R: DAMAGE, COOLDOWN. F: HITS CAUSE BLEED.*

### 5.2 Earthshaker Leap

- **Tags:** `Movement | Cooldown | Area | Hit | Physical | Melee`. Innate: Bleed.
- **Behaviour:** SPACE is a leap toward the cursor, distance `dashDistU49 × xtLeapDistMul` (1.25, Thunder Step). You are airborne and untargetable for the leap only (not after landing; Ghost Step’s after-window is not used). On landing: a slam at the end point, `xtLeapDmg` (×2.0) kit hit in radius `xtLeapR` (3.2 u), knockback 2 u, and **one** Earth-Splitting Slam crack field is planted in the **shared** slam-crack list (same cap, life, slow and erupt as the basic; a new field still removes the oldest). The crack is planted even if the player did not pick Earth-Splitting Slam.
- **Cooldown:** `xtLeapCd` = 10 s.
- **Scaling:** landing damage × `LevelMul`. Bigger Area scales `xtLeapR` (the crack uses slam tuning × the skill’s AreaMul as well).
- **At 480×270:** the hero lifts ~1 u; a 51 px dust-and-blood ring at the landing point. The largest Movement hit, a pay-off dash.
- **Tuning:** `xtLeapCd`, `xtLeapDistMul`, `xtLeapDmg`, `xtLeapR`. Distance base `dashDistU49`. Crack fields: existing slam crack tuning (`crackLifeS1567`, slow, erupt, cap).
- **Supports:** same Hit / Area / Melee set as Shield Stampede (Added Damage, Bleed, Bigger Area, Faster Casting, Executioner, Life Leech, Explode on Kill, Soul Harvest, Open Wounds, Vampiric Wounds, Contagion, Armour Break, Heavy Blow, Rage, Bloodletting).
- **FX / art:** a hop arc, landing impact (Earth-Splitting Slam’s impact language, blood-tinted), then the existing crack / erupt FX. Icon key: `earthshakerleap`.

*Card: “H: YOU LEAP AND SLAM WHERE YOU LAND.” R: DAMAGE, COOLDOWN. F: IT LEAVES A CRACK THAT SLOWS, THEN ERUPTS. F: HITS CAUSE BLEED.*

### 5.3 Whirling Dance Step

- **Tags:** `Movement | Cooldown | Area | Hit | Physical | Melee`. Innate: Bleed.
- **Behaviour:** SPACE becomes a spin along the dash line (`dashDistU49`). You cannot be interrupted during the spin. Two hit checks (start and end of the dash — D2 Whirlwind’s two quick checks) each hit every demon within `xtWhirlR` (2.2 u) for `xtWhirlDmg` (×0.8) kit hit. Two checks on an already-bleeding demon can trigger Headsman’s Chop’s blood wave twice (the wave still comes from Chop, not from this skill).
- **Cooldown:** `xtWhirlCd` = 8 s (short end of the movement range: it hits twice and leaves no lasting field).
- **Scaling:** damage × `LevelMul`. Bigger Area scales `xtWhirlR`.
- **At 480×270:** a 35 px axe-and-shield blur along a ~51 px path; two blood flashes, no long trail.
- **Tuning:** `xtWhirlCd`, `xtWhirlR`, `xtWhirlDmg`. Distance is `dashDistU49`.
- **Supports:** same Hit / Area / Melee set as Shield Stampede.
- **FX / art:** a two-frame spin of axe (and shield if the HA overlay is already loaded; this skill does not *require* the shield sprite). Two hit flashes. Icon key: `whirlingdancestep`.

*Card: “H: YOUR DASH BECOMES A SPIN THAT CUTS TWICE.” R: DAMAGE, COOLDOWN. F: HITS CAUSE BLEED.*

### 5.4 Gan Shield Guard

- **Tags:** `Movement | Cooldown | Duration | Buff | Hit | Physical`. No Area, no Projectile, no Melee. Innate: none (returned bolts are plain Physical; Bleed can be added by the Bleed support).
- **Behaviour:** after an ordinary-length dash, you raise the HA shield toward the cursor for `xtGuardDur` (3 s, Rime Coat / Grounding Ward window). Enemy bullets that hit a front arc of `xtGuardArc` (120°) are absorbed, up to `xtGuardN` (4; Grounding Ward absorbs 2 hits). Each absorbed bullet is removed and a Physical bolt is thrown back from the shield face at `xtGuardDmg` (×0.7) kit hit, toward the nearest demon, range `xtGuardBoltR` (8 u), no pierce. If no demon is in range the bolt flies the range and vanishes. When the 4 charges are spent, further bullets hit you as normal. **Melee contact is not blocked** (this is not Bone Armour).
- **Cooldown:** `xtGuardCd` = 12 s.
- **Scaling:** bolt damage × `LevelMul`. Duration support stretches the 3 s window. Faster Casting shortens the CD. Bigger Area does **not** attach (no Area tag, so the arc stays readable).
- **At 480×270:** a ~20 px shield arc facing the cursor; absorbed bullets spark on it; a red-brass bolt flies back. Readable because the shield follows the cursor.
- **Tuning:** `xtGuardCd`, `xtGuardDur`, `xtGuardArc`, `xtGuardN`, `xtGuardDmg`, `xtGuardBoltR`.
- **Supports:** Added Damage, Bleed, Faster Casting, Duration, Executioner, Life Leech, Explode on Kill, Soul Harvest, Open Wounds, Vampiric Wounds, Contagion, Armour Break, Rage, Bloodletting. Not Bigger Area, not Heavy Blow (no Melee tag), not Echo.
- **FX / art:** HA shield sprite held toward the cursor for 3 s (see §9). HFX: shield arc, absorb spark, return-bolt projectile (point-filtered, short life). Icon key: `ganshieldguard`.

*Card: “H: AFTER A DASH THE SHIELD THROWS BULLETS BACK.” R: DAMAGE, COOLDOWN. R: LASTS ~ {T.xtGuardDur*dm|s}S. F: IT CATCHES UP TO {T.xtGuardN|i} BULLETS FROM THE FRONT. F: MELEE HITS STILL LAND.*

---

## 6. SPECIAL (RMB)

Cursor-aimed unless noted. Own cooldown `ZhSpecCd = ZkCd1651(...)`.

### 6.1 Mark of the Headsman

- **Tags:** `Special | Cooldown | Mark | Duration | Area | Hit | Physical | Blood`. Innate: the burst bleeds.
- **Behaviour:** mark the demon nearest the cursor, pick radius `xtMarkPick` (5.5 u). The mark lasts `xtMarkLife` (8 s). All **hit and bleed-tick** damage that demon takes is banked. When it dies, or when the 8 s ends, it detonates: `xtMarkShare` (0.50) of the banked damage is dealt as a blood burst of radius `xtMarkR` (3.8 u, Soul Plague spread) that also applies Bleed to demons it hits. The burst happens once (death and expiry do not double). If the pick misses, the press still goes on cooldown (same as the other marks).
- **Cooldown:** `xtMarkCd` = 12 s.
- **Scaling:** the share is a flat tuning value (optionally a per-level array later; locked as a flat 0.50 for v1). Kit-hit is not the burst’s source — the bank is. Duration stretches the 8 s. Bigger Area stretches the burst radius.
- **At 480×270:** a red axe-blade glyph (~10×16 px) over the marked demon, with a growing gauge ring for the bank; the burst is a 61 px red ring.
- **Tuning:** `xtMarkCd`, `xtMarkPick`, `xtMarkLife`, `xtMarkShare`, `xtMarkR`.
- **Supports:** Added Damage, Bleed, Bigger Area, Duration, Faster Casting, Executioner, Life Leech, Explode on Kill, Soul Harvest, Open Wounds, Vampiric Wounds, Contagion, Armour Break, Rage, Bloodletting. Not Heavy Blow (no Melee).
- **FX / art:** mark glyph + bank ring (drawn each frame, like Pyre Mark’s gauge). Burst: a blood nova, bleed apply flashes. Icon key: `markoftheheadsman`.

*Card: “H: MARK A DEMON TO BANK ITS DAMAGE, THEN BURST.” R: COOLDOWN. R: MARK LASTS ~ {T.xtMarkLife*dm|s}S. F: THE BURST DEALS {T.xtMarkShare|p}% OF THE BANK AND BLEEDS.*

### 6.2 Sundering Curse

- **Tags:** `Special | Cooldown | Area | Duration | Curse | Physical`. No Hit (the curse itself deals no damage). Innate: none; it applies **Armour Broken**, not `Status.Curse`.
- **Behaviour:** after `xtBreakDelay` (1.5 s, Flammability), a zone appears at the cursor, radius `xtBreakR` (3.8 u), lasting `xtBreakDur` (6 s). Demons inside are immediately Armour Broken (amp `xtBreakAmp` 0.25, weakness `xtBreakWeak` 0.15, duration `xtBreakS` 6 s, refreshed while they remain in the zone). No death blast, no slow.
- **Cooldown:** `xtBreakCd` = 14 s.
- **Scaling:** no damage. Duration stretches zone life and the status duration. Bigger Area stretches the zone.
- **At 480×270:** a 61 px cracked-plate rune on the ground, brass-coloured; cursed demons show the Armour Broken pip (§2.4).
- **Tuning:** `xtBreakCd`, `xtBreakDelay`, `xtBreakR`, `xtBreakDur`, plus the status fields in §2.1.
- **Supports:** Bigger Area, Duration, Faster Casting. No damage supports (no Hit). Armour Break support is legal on *other* Physical Hit skills, not on this one (no Hit / the curse already applies the status).
- **FX / art:** delayed cracked-plate zone (Flammability’s delay-then-rune language, brass not fire). Pip + tint on affected demons. Icon key: `sunderingcurse`.
- **FX / art, t1960 (VH OK 1 Dec): HF-4 v6 "dark-fire curse"** (MoneyMaker, PoE2-referenced; replaces the HFX v5 zone and the t1944 stand-in ring tell). All of it is drawn by `XingtianFX5_SunderV6.hlsl` (`zs6Frag`, included by the Flip shader, opt-in `_SunderV6 1`) as an analytic ellipse at the **live radius** (`_Radius = XPx(z.r)`, so Bigger Area etc. resize it; the quad rect is also built from the live R):
  - **Tell (during `xtBreakDelay`, `XTFX5_SunderTell2` + `_Glow`):** an ember spark front runs both ways round the rim from the hero's side over the live delay (`_V6Delay = z.delay`), carving the rune ring as it passes; short dark-fire tongues and embers swell in the last part.
  - **Land:** ember-orange flash on the rim, a collapse ring sweeping rim → centre in 0.28 s with an ember-lit floor wash, then HA's v1b cracks snap open from the fault.
  - **Settled (`XTFX5_SunderZone` + `_Glow`):** a 1 px hot rim with crawling hot spots and gaps (arcs, never a closed decal line), tapered dark-fire tongues (≤ 9 px), up to 10 rising 1 px embers, slow burning 5x5 rune glyphs at 0.8 R, all on the game's fire ramp (3e2731 → 68386c → be4a2f → f77622 → feae34 → fee761); the glow twin is a **2x multiply** (blend 2/3, not additive) that darkens a scorch band under the rim and a faint smoke tint inside, so the floor stays readable. Fade: the last 0.3 s dissolve into embers.
  - **Per floor (by `ThemeSlot53`):** Frozen `_V6FloorK` 1.3 / `_V6Band` 1 / `_V6Tint` 0.30; Mortar (and Ox Pit / Burning until checked) 1.0 / 1 / 0.22.
  - **Switches:** `XtSunderV6Tell1960 = false` brings back the t1944 stand-in ring tell (`XtSunderTell1944`); the zone after the delay stays v6. `XTFX5_SunderZone` is still not drawn before the delay (Playtest1838 S2).

*Card: “H: CURSE AN AREA SO DEMONS ARE ARMOUR BROKEN.” R: COOLDOWN. R: CURSE LASTS ~ {T.xtBreakDur*dm|s}S. F: THEY TAKE {T.xtBreakAmp|p}% MORE DAMAGE FROM PHYSICAL HITS AND DEAL {T.xtBreakWeak|p}% LESS. F: THEY DO NOT EXPLODE ON DEATH.*

### 6.3 Roar of the Headless

- **Tags:** `Special | Cooldown | Area | Warcry | Hit | Physical`. Innate: none.
- **Behaviour:** a roar around you (not cursor-aimed), radius `xtRoarR` (4.8 u). It deals `xtRoarDmg` (×1.0) kit hit, knocks back 2 u, and stuns normal demons for `xtRoarStun` (0.8 s; bosses: `ggBossStun1682` 0.3 s). It also grants `xtRoarCharges` (3) aftershock charges, lasting `xtRoarChargeS` (8 s, Molten Heart’s window). Each of the next Headsman’s Chop or Earth-Splitting Slam casts that hits consumes one charge and adds one extra aftershock ring at the hit point, `xtRoarAfter` (×0.6) kit hit, radius `chopWaveRU1567` (2.4 u). If those basics are not owned, the charges sit unused until they expire. Unlike Zhurong’s War Cry, this does **not** power all basics and does **not** explode corpses.
- **Cooldown:** `xtRoarCd` = 15 s (War Cry `wcCd1625`).
- **Scaling:** roar and aftershock damage × `LevelMul`. Bigger Area scales the roar radius (the aftershock ring uses the Chop wave radius, also × this skill’s AreaMul).
- **At 480×270:** a shock-ring expanding to 77 px from the hero’s belly (the navel-mouth), red-brown, with a 2-frame shake; stunned demons get a star pip; aftershock rings are 38 px, the same size as Chop’s blood wave.
- **Tuning:** `xtRoarCd`, `xtRoarR`, `xtRoarDmg`, `xtRoarStun`, `xtRoarCharges`, `xtRoarChargeS`, `xtRoarAfter`. Boss interrupt `ggBossStun1682`. Aftershock radius `chopWaveRU1567`.
- **Supports:** Added Damage, Bleed, Bigger Area, Faster Casting, Executioner, Life Leech, Explode on Kill, Soul Harvest, Open Wounds, Vampiric Wounds, Contagion, Armour Break, Rage, Bloodletting, **Corrupting Cry**. Not Duration (the roar has no duration tag; the charge window is a fixed follow-up, not a buff this support should stretch — if we want Duration on the 8 s window, add the Duration tag later; locked off for v1 so the roar stays a one-shot). Not Heavy Blow (no Melee).
- **FX / art:** a belly-centred roar ring (not a head shout), knockback dust, stun pip, aftershock rings in Chop’s blood-wave language. Icon key: `roaroftheheadless`.

*Card: “H: A ROAR THAT STUNS, THEN ADDS AN AFTERSHOCK TO CHOP AND SLAM.” R: DAMAGE, COOLDOWN. F: THE NEXT {T.xtRoarCharges|i} CHOPS OR SLAMS EACH GET A SHOCKWAVE.*

### 6.4 Shield-and-Axe Dance

- **Tags:** `Special | Cooldown | Buff | Duration | Melee`. No Hit, no Physical (the buff deals no damage). Innate: none.
- **Behaviour:** for `xtDanceDur` (6 s) you dance. Every melee hit you land (basics and Movement hits tagged Melee) adds one Frenzy stack, cap `xtDanceCap` (10). Each stack: `xtDanceAtk` (+2%) basic attack speed (basic cooldowns ÷ (1 + stacks × 0.02)) and `xtDanceMove` (+1%) move speed. At 10 stacks that is +20% attack / +10% move (Storm Stride is a flat +15% / +35% for 2.5 s; this is slower to build and lasts longer). Stacks drop when the dance ends. A second press during the dance is ignored (on cooldown).
- **Cooldown:** `xtDanceCd` = 14 s.
- **Scaling:** no damage. Duration stretches the 6 s. The cap and per-stack bonuses are flat (no per-level table in v1).
- **At 480×270:** a faster axe loop, a 10-pip counter over the hero, a red afterimage from 5 stacks up.
- **Tuning:** `xtDanceCd`, `xtDanceDur`, `xtDanceCap`, `xtDanceAtk`, `xtDanceMove`.
- **Supports:** Faster Casting, Duration. Heavy Blow and Rage need Melee and *would* be offered if they only checked Melee — but they also need something to hit or a Rage hook. **Lock: Heavy Blow requires Melee + Hit, so it does not appear here. Rage requires Melee and can appear: hits during the dance still fill the U2 meter if U2 is picked, and the support’s extra-fill applies to melee hits while the dance is up if this skill is the socket target. If that reads badly in play, drop Melee from this skill and keep Rage off it; default is Melee on, Rage allowed.** (Flagged in §11.)
- **FX / art:** axe (and shield, if loaded) spin cycle on the hero, stack pips, afterimage at mid stacks. Icon key: `shieldandaxedance`.

*Card: “H: A DANCE THAT SPEEDS YOU WITH EVERY MELEE HIT.” R: COOLDOWN. R: LASTS ~ {T.xtDanceDur*dm|s}S. F: EACH HIT ADDS A STACK, UP TO {T.xtDanceCap|i}: +{T.xtDanceAtk|p}% ATTACK SPEED AND +{T.xtDanceMove|p}% MOVE SPEED EACH.*

### 6.5 Blood Rite

- **Tags:** `Special | Cooldown | Duration | Area | Zone | Hit | Blood | Physical`. Innate: Bleed (aggravated). `lifeCost` flag: yes.
- **Behaviour:** costs `xtRiteCost` (8%) of **current** HP, subject to the §4 floor. A blood circle appears at the cursor, radius `xtRiteR` (3.8 u), lasting `xtRiteDur` (5 s, between Smolder Ring’s 4 s and Plague’s 5 s). Demons inside bleed, and that bleed is **aggravated**: tick damage × `xtRiteAggro` (2.0, PoE 2’s “as if moving”). Your melee hits on demons that are inside the circle heal `xtRiteHeal` (0.4 HP, Blood Whip Lv1), capped at `xtRiteHealCap` (1.5 HP/s, Life Leech Lv2 cap). The cap is per second, not per cast.
- **Cooldown:** `xtRiteCd` = 16 s (Smolder Ring).
- **Scaling:** bleed tick uses kit hit × `StBleedDps1825` × LevelMul × aggravate. Duration stretches the 5 s. Bigger Area stretches the circle.
- **At 480×270:** a 61 px dark-red pool with floating droplets; green heal digits over you; a clear notch on the HP bar at cast.
- **Tuning:** `xtRiteCd`, `xtRiteCost`, `xtRiteR`, `xtRiteDur`, `xtRiteAggro`, `xtRiteHeal`, `xtRiteHealCap`. Floor `xtLifeFloor`. Bleed rate `StBleedDps1825` / `StBleedS1825`.
- **Supports:** Added Damage, Bleed, Bigger Area, Duration, Faster Casting, Executioner, Life Leech, Explode on Kill, Soul Harvest, Open Wounds, Vampiric Wounds, Contagion, Armour Break, Rage. **Not Bloodletting, not Corrupting Cry** (§4). Life Leech and the rite’s own heal can both apply (different sources; the rite heal has its own cap). Vampiric Wounds is the same Leech category as Life Leech, so only one of those two.
- **FX / art:** a blood pool zone (Grave Pool / Smolder Ring language, red), droplet motes, aggravated-bleed flashes, heal pops, HP-bar notch. Icon key: `bloodrite`.

*Card: “H: A BLOOD CIRCLE WHERE BLEED HITS HARDER AND MELEE HITS HEAL YOU.” R: COOLDOWN. R: LASTS ~ {T.xtRiteDur*dm|s}S. X: COSTS {T.xtRiteCost|p}% OF CURRENT LIFE, NEVER BELOW {T.xtLifeFloor|p}%.*

---

## 7. ULTIMATE (R)

Pressed when armed and off cooldown (`ZhUltCd`). Meters carry over rooms and reset per run. The kit bar follows §3.3 and the existing armed / sweep rules.

### 7.1 Heaven-Cleaver

- **Tags:** `Ultimate | Cooldown | Conditional | Area | Duration | Hit | Physical | Melee`. Innate: Bleed.
- **Arming:** after `xtCleaverNeed` (30) **melee** hits **on bleeding demons** (Ossuary Nova’s 30). Any of your Melee+Hit skills count (the four bleeding basics, Shield Stampede, Earthshaker Leap, Whirling Dance Step). Bleed ticks do not count. The count carries over rooms, resets on press and at run start. Kit bar: orange fill + `n/N` (e.g. `17/30`).
- **Behaviour:** press spends the count to 0. After `xtCleaverFall` (0.6 s, Sun’s Wrath) a huge spectral axe lands at the cursor: radius `xtCleaverR` (4.9 u), `xtCleaverDmg` (×8) kit hit, `xtCleaverBoss` (×10) on bosses (Judgement Warp). It plants one slam-crack field in the shared list (same as Earthshaker Leap, 4 s by slam tuning).
- **Cooldown:** `xtCleaverCd` = 45 s, starts on press.
- **Scaling:** damage × `LevelMul`. Bigger Area scales the impact. Duration stretches the crater life through the skill’s DurMul (the crack’s own life is slam tuning × that).
- **At 480×270:** a 78 px impact, nearly a third of the screen height; a falling-axe shadow grows for 0.6 s as a warning.
- **Tuning:** `xtCleaverCd`, `xtCleaverNeed`, `xtCleaverFall`, `xtCleaverR`, `xtCleaverDmg`, `xtCleaverBoss`. Crack: existing slam crack tuning.
- **Supports:** Added Damage, Bleed, Bigger Area, Duration, Faster Casting, Executioner, Life Leech, Explode on Kill, Soul Harvest, Open Wounds, Vampiric Wounds, Contagion, Armour Break, Heavy Blow, Rage, Bloodletting.
- **FX / art:** a 0.6 s shadow / telegraph, a giant axe impact (Sun’s Wrath scale, blood and cracked earth, not fire), then the slam crack / erupt. Icon key: `heavencleaver`.

*Card: “H: A GIANT AXE FALLS AT YOUR AIM.” R: DAMAGE ~ {kit*T.xtCleaverDmg|i}. R: COOLDOWN ~ {T.xtCleaverCd*cdm|s}S. F: READY AFTER {T.xtCleaverNeed|i} MELEE HITS ON BLEEDING DEMONS. F: IT LEAVES A CRACK THAT SLOWS, THEN ERUPTS.*

### 7.2 Berserker Fury

- **Tags:** `Ultimate | Cooldown | Conditional | Buff | Duration | Melee`. No Hit. Innate: none.
- **Arming:** the Rage meter in §3. Armed at `xtRageNeed` (80). Kit bar: orange fill + `n/N`. Press spends Rage to 0.
- **Behaviour:** for `xtFuryDur` (8 s, Molten Heart): all of your damage × `xtFuryDmg` (1.5, War Cry’s powered ×1.5); basic cooldowns ÷ (1 + `xtFuryAtk`) with `xtFuryAtk` = 0.30; bleed ticks × `xtFuryBleed` (2.0). **You take × `xtFuryTaken` (1.5) damage** (D2 Berserk’s dropped defence). The taken multiplier is enemy damage only, not life costs. Rage does not fill during the fury.
- **Cooldown:** `xtFuryCd` = 60 s (Molten Heart), starts on press (the 8 s plays during the CD).
- **Scaling:** the multipliers are flat tuning. Duration stretches the 8 s. Faster Casting shortens the 60 s.
- **At 480×270:** a red vignette on the screen edges (Blood Reaver’s Wrath node already uses this language); the hero sprite tints red. No extra world-space FX that hides packs.
- **Tuning:** `xtFuryCd`, `xtFuryDur`, `xtFuryDmg`, `xtFuryAtk`, `xtFuryBleed`, `xtFuryTaken`, plus all Rage fields in §3.2.
- **Supports:** Faster Casting, Duration. Rage support: see §8.2 (it feeds this same meter; it does not add a second damage bonus on top of the 8 s fury).
- **FX / art:** red vignette, hero tint, optional sharp “rage break” flash on press. Icon key: `berserkerfury`.

*Card: “H: A FURY THAT HITS HARDER AND LEAVES YOU OPEN.” R: COOLDOWN. R: LASTS ~ {T.xtFuryDur*dm|s}S. F: YOUR DAMAGE IS ×{T.xtFuryDmg|f} AND BLEED TICKS HIT TWICE AS HARD. F: READY WHEN RAGE IS FULL. X: YOU TAKE ×{T.xtFuryTaken|f} DAMAGE.*

### 7.3 Fight On, Headless

- **Tags:** `Ultimate | Cooldown | Conditional | Buff | Duration`. No Hit. Innate: none.
- **Arming:** same latch as Pillars of Ao. Armed while HP is below `xtFightArm` (0.35) of max; disarmed if HP rises above `xtFightDisarm` (0.60). Kit bar progress = `(1 - hp/max) / (1 - xtFightArm)`, glowing when the latch is on (copy `GgUltProg1682` case 4).
- **Behaviour:** press starts a `xtFightDur` (6 s) window. Incoming **enemy** damage (hits and contact, not life costs) is not applied; it is added to a bank, capped at `xtFightBank` (1.0 × max HP). Your melee hits during the window heal `xtFightHeal` (0.02 × max HP) each, clamped to max HP (no overheal unless a later ascendancy says so). When the window ends, incoming damage is normal again, and the bank is paid as a **self-bleed** over `xtFightPay` (4 s). The payout ticks **cannot take you below 1 HP**. That floor applies only to the payout; a new enemy hit during the 4 s can still kill you.
- **Cooldown:** `xtFightCd` = 60 s, starts on press.
- **Scaling:** bank cap, heal and pay time are flat. Duration stretches the 6 s window (not the 4 s payout, unless we hook payout to DurMul too — **lock: Duration stretches only the 6 s window**; the 4 s payout stays fixed so the debt is readable).
- **At 480×270:** the hero goes grey-red with a pale outline; a number over the HP bar counts the bank; when it ends, a red drip along the HP bar for 4 s.
- **Tuning:** `xtFightCd`, `xtFightArm`, `xtFightDisarm`, `xtFightDur`, `xtFightBank`, `xtFightHeal`, `xtFightPay`.
- **Supports:** Faster Casting, Duration.
- **FX / art:** pale headless outline, bank number, payout drip. No screen-wide flash that hides the room. Icon key: `fightonheadless`.
- **Note:** this sits near Blood Reaver’s Last Rites (BR-N8) and Martyr (BR-K1). The skill is locked in the kit. Whether those ascendancy nodes need a later rewrite is an open question (§11).

*Card: “H: BELOW A THIRD OF LIFE, YOU FIGHT ON AND BANK THE HITS.” R: COOLDOWN. R: LASTS ~ {T.xtFightDur*dm|s}S. F: READY BELOW {T.xtFightArm|p}% LIFE, AND IT DISARMS ABOVE {T.xtFightDisarm|p}%. F: WHEN IT ENDS THE BANKED DAMAGE BLEEDS OFF AND CANNOT KILL YOU.*

### 7.4 Mountain-Splitter

- **Tags:** `Ultimate | Cooldown | Area | Zone | Duration | Hit | Physical`. No Conditional (no arming meter). Innate: none. `lifeCost` flag: yes.
- **Arming:** always armed when off cooldown (kit bar: gold pulse, no fill, no `n/N`).
- **Behaviour:** costs `xtSunderCost` (20%) of **current** HP, subject to the §4 floor. A fissure tears along the aim line, reach `xtSunderLen` (12.75 u, `gfReach1682`), width `xtSunderW` (2.0 u), in `xtSunderWaves` (6) waves `xtSunderGap` (0.12 s) apart, each `xtSunderDmg` (×1.5) kit hit (9 total if every wave hits the same demon — they should not re-hit the same demon more than once per wave, one hit per wave per demon). Jagged ground stays `xtSunderGround` (4 s), slows demons `xtSunderSlow` (0.4, Frozen River), then erupts for `xtSunderErupt` (×0.6) kit hit along the strip. Bigger Area widens the strip (and the reach, same as The Great Flood).
- **Cooldown:** `xtSunderCd` = 40 s (Heaven-Splitting Arc).
- **Scaling:** damage × `LevelMul`. Duration stretches the jagged-ground life. Faster Casting shortens the CD.
- **At 480×270:** a 32 px wide dark fissure racing ~200 px in under a second, the longest ultimate in this pact; a slow-cracked strip, then a second erupt pulse.
- **Tuning:** `xtSunderCd`, `xtSunderCost`, `xtSunderLen`, `xtSunderW`, `xtSunderWaves`, `xtSunderGap`, `xtSunderDmg`, `xtSunderGround`, `xtSunderSlow`, `xtSunderErupt`. Floor `xtLifeFloor`. Reach may simply reference `gfReach1682` rather than copy 12.75; if a later Gonggong change should not move this fissure, give it its own field with the same default.
- **Supports:** Added Damage, Bleed, Bigger Area, Duration, Faster Casting, Executioner, Life Leech, Explode on Kill, Soul Harvest, Open Wounds, Vampiric Wounds, Contagion, Armour Break, Rage. **Not Bloodletting.** Not Heavy Blow (no Melee — it is a fissure, not a melee strike).
- **FX / art:** a racing earth-and-blood fissure (Earth-Splitting Slam’s crack language, stretched into a line of 6 waves), a lingering jagged strip, a second erupt. HP-bar notch on press. Icon key: `mountainsplitter`.

*Card: “H: A FISSURE SPLITS THE GROUND ALONG YOUR AIM.” R: DAMAGE ~ {kit*T.xtSunderDmg|i} PER WAVE. R: COOLDOWN ~ {T.xtSunderCd*cdm|s}S. F: THE GROUND SLOWS, THEN ERUPTS. X: COSTS {T.xtSunderCost|p}% OF CURRENT LIFE, NEVER BELOW {T.xtLifeFloor|p}%.*

---

## 8. Supports (re-checked after the cuts)

### 8.1 Existing supports that already fit (no new work)

| Support | Needs | Fits these locked skills |
|---|---|---|
| Added Damage | Hit | Stampede, Leap, Whirl, Guard (bolts), Mark, Roar, Blood Rite, Heaven-Cleaver, Mountain-Splitter |
| Bleed | Hit | the same list |
| Bigger Area | Area | Stampede, Leap, Whirl, Mark (burst), Sundering Curse, Roar, Blood Rite, Heaven-Cleaver, Mountain-Splitter. **Not** Guard, Dance, Fury, Fight On |
| Duration | Duration | Guard, Mark, Sundering Curse, Dance, Blood Rite, Heaven-Cleaver (crater), Fury, Fight On (window only), Mountain-Splitter (ground). **Not** Stampede, Whirl, Roar |
| Faster Casting | Any | all 13 |
| Executioner | Hit | the Hit list |
| Life Leech | Physical | the Physical Hit list (not Dance / Fury / Fight On) |
| Explode on Kill, Soul Harvest | Hit | the Hit list |
| Echo | Area, excludes kit slots and **Totem** (t1868) | basics only, not the two totems |
| Multi, Pierce, Fork | Projectile | Twin Axe only |
| Burn, Chill, Shock | Hit | allowed by tag, off-theme; still offered if the filter says they fit |

U4 Exsanguinate was the big bleed-payout ultimate. It is cut, so Bleed, Open Wounds and Contagion now pay off through **Headsman’s Chop waves, Mark of the Headsman, Blood Rite and Heaven-Cleaver’s arm condition**, not through a screen-wide pop. That is enough to keep them.

### 8.2 New supports (still proposed shape, Lv1–3 arrays in tuning)

| Name | Needs | Category | Effect Lv1 / 2 / 3 | Drawback | Notes after the cuts |
|---|---|---|---|---|---|
| **Open Wounds** | Hit | Wound | +25% / +32% / +40% damage against bleeding demons (Shock’s range) | none (conditional) | kept |
| **Vampiric Wounds** | Hit | Leech | bleed ticks from this skill heal 2% / 3% / 4% of tick damage, cap 1 / 1.5 / 2 HP/s (`supLeechFrac` / `supLeechCapPerSec` shape) | none | exclusive with Life Leech (same category). Kept |
| **Contagion** | Hit | Spread | a bleeding demon this skill kills spreads its bleed to 1 / 2 / 3 demons within 3.8 u | hit dmg ×0.90 / 0.95 / 1.00 (Bleed support’s drawback) | kept; no longer feeds a Crimson Tide ult, still feeds Chop waves and the Mark bank |
| **Armour Break** | Physical | Armour Break | each hit of this skill adds a stack; 3 stacks apply Armour Broken for 4 s at +10% / +15% / +20% Physical hit damage (the §2 status, lower amp than the curse) | hit dmg ×0.90 / 0.95 / 1.00 | kept; stacks with Sundering Curse by the “higher amp, refresh duration” rule |
| **Heavy Blow** | Melee **and** Hit | Stun | every 5th / 4th / 3rd hit on a demon staggers 0.5 s and sends a shockwave (×0.5, r 2 u); bosses interrupt 0.3 s (`ggBossStun1682`) | cooldown ×1.10 (Echo’s drawback shape) | fits Stampede, Leap, Whirl, Heaven-Cleaver. Not Dance (no Hit), not Mountain-Splitter (no Melee) |
| **Rage** | Melee | Rage | hits with this skill grant **+1 extra Rage** per grant (same meter as §3) when U2 is picked. When U2 is **not** picked, the support runs a local Rage cap of 10 / 20 / 30 and grants +1% damage per stack to this skill, with the same 4 s grace and 5 / s decay | none | one meter when U2 is in; a small self-contained buff when it is not. Does **not** also add +1%/stack on top of the 8 s fury (the ult is the payoff) |
| **Bloodletting** | Physical | Life Cost | each cast costs `{0.5, 0.75, 1.0}%` of **max** HP (floor `xtLifeFloor`); damage ×1.20 / ×1.28 / ×1.36 (a premium over Added Damage’s 1.15–1.30) | the HP cost | **cannot socket on Blood Rite or Mountain-Splitter**. M4 is cut, so this is now the only way to spend HP on Movement or on a non-S5/U5 skill |
| **Corrupting Cry** | Warcry | Life Cost | roared demons bleed at the Bleed support’s ×1.3 / ×1.6 / ×2.0; the roar costs 3% of current HP (floor `xtLifeFloor`) | roar area ×0.80 | still has exactly one target: Roar of the Headless. Same category as Bloodletting, so not both on the roar |

### 8.3 Built in t1868: PoE 2 support batch (VH-approved, all numbers in `HellordTuning`, matched by TAG only)

New tags: `Totem`, `Slam`, `LifeCost` (STag is now `long`). Strike on Headsman's Chop, Blood Whip, Frost Cleave, Headless Warrior Totem. Slam on Earth-Splitting Slam, Earthshaker Leap, Heaven-Cleaver, Earthshaker Totem. Duration on both totems. LifeCost on Blood Rite and Mountain-Splitter (no support reads it yet). Full spec: `Docs/Hellord_poe2_support_batch_t1868.md`.

| Support | Needs (tags) | Category | Lv1 / 2 / 3 | Drawback | Xingtian targets |
|---|---|---|---|---|---|
| Twin Idols | Totem + Duration | Limit | shared totem limit +1 (max 2) | totem life x0.50 / 0.55 / 0.60 | both totems |
| War Drum | Totem | Totem Haste | chop / stomp interval x0.85 / 0.80 / 0.75 | totem life x0.85 / 0.88 / 0.90 | both totems |
| Second Chop | Strike + Hit, not Minion | Strike Targets | +1 / +2 / +2 nearby demons (2.5 u) at x0.70 / 0.75 / 0.85 | none; no chaining, 0.25 s dedupe | Chop, Whip, Warrior Totem |
| Aftershock | Slam + Hit, not Ultimate | Repeat (with Echo) | 25 / 30 / 35% chance to repeat 0.3 s later, same spot, x0.65 / 0.70 / 0.75 | none | Earth-Splitting Slam, Leap, Earthshaker Totem (not Heaven-Cleaver) |
| Second Wind | Cooldown, not Ultimate | Cooldown Uses | 2 stored uses; Lv3 heals 0.5% max life per s of cooldown | cooldown x1.80 / 1.70 / 1.60 | all movement / special slots |
| Brutality | Physical + Hit | Physical Focus | damage x1.25 / 1.30 / 1.35 | no Burn / Chill / Shock (supports or innate); not with Elemental Purity | most of the kit |
| Concentrated Wrath | Area + Hit | Area (with Bigger Area) | damage x1.30 / 1.35 / 1.40 | area x0.75 / 0.78 / 0.80 | area hits |
| Swift Affliction | Duration + Hit | Duration (with Duration) | damage x1.25 / 1.30 / 1.35 | duration x0.80 / 0.85 / 0.85 | totems, Mark, Rite, ... |
| Festering Wounds | Hit | Ailment Focus | Burn / Bleed x1.75 / 1.90 / 2.00 | hit damage x0.75 / 0.72 / 0.70 | Bleed skills |
| Heightened Curse | Curse | Curse | curse effect x1.20 / 1.25 / 1.30 | none | Sundering Curse (Armour Broken amp) |

The other four (Elemental Purity, Nova Volley, Feeding Frenzy, Corpse Pyre) do not fit Xingtian skills. Contagion stays pending (Bleed only), not built.

Autotest: each new support gets a `SupMetric1651` and reads every number from tuning arrays, same as the t1651 supports. The offer filter is unchanged: a support is only offered if an owned skill can socket it.

---

## 9. Art and FX needs (not started)

This section is a brief for Hellord Art and Hellord FX. Nothing in it is built.

### 9.1 Shield sprite (VH: HA will make it; M1 and M5 use it)

- A **held-shield overlay** in the same craft as the existing held-axe overlay (`AxeOverlay1567`, `hero_axe_held_overlay_36`, 16 frames). Pixel-perfect, integer scale, no AI art, point-filtered.
- **Shield Stampede** shows it for the length of the rush (shield-first wedge).
- **Gan Shield Guard** shows it for the 3 s guard, facing the cursor (the 120° front arc must match the sprite’s facing).
- Whether Xingtian also holds the shield as a default idle / walk pose (gan-qi: axe and shield together) is **not locked** — see §11. Do not invent a default pose until VH says so.
- Whirling Dance Step and Shield-and-Axe Dance may *use* the overlay if it is already loaded, but they do not depend on it.

### 9.2 Icons

13 icons, `icon_<key>_24.png`, in a new Resources dir (e.g. `xtIconDir`), same hook as Zhong Kui: missing file = a procedural placeholder. Keys: `shieldstampede`, `earthshakerleap`, `whirlingdancestep`, `ganshieldguard`, `markoftheheadsman`, `sunderingcurse`, `roaroftheheadless`, `shieldandaxedance`, `bloodrite`, `heavencleaver`, `berserkerfury`, `fightonheadless`, `mountainsplitter`.

### 9.3 FX per skill (HFX)

| Skill | FX brief |
|---|---|
| Shield Stampede | path dust, shield wedge, stagger pip, bleed flash |
| Earthshaker Leap | hop arc, landing impact (slam language, blood-tinted), shared crack / erupt |
| Whirling Dance Step | two-frame spin blur, two hit flashes |
| Gan Shield Guard | shield arc toward cursor, absorb spark, return bolt |
| Mark of the Headsman | axe glyph + bank ring, blood nova, bleed flashes |
| Sundering Curse | delayed brass cracked-plate zone, pip + brass tint |
| Roar of the Headless | belly-centred roar ring, shake, stun pip, Chop-sized aftershock rings |
| Shield-and-Axe Dance | faster axe loop, 10-pip counter, afterimage from 5 stacks |
| Blood Rite | dark-red pool, droplets, aggravated-bleed flashes, heal pops, HP notch |
| Heaven-Cleaver | 0.6 s falling-axe shadow, huge blood-and-earth impact, shared crack |
| Berserker Fury | red vignette, hero tint, press flash |
| Fight On, Headless | pale outline, bank number over the HP bar, 4 s payout drip |
| Mountain-Splitter | 6-wave earth-and-blood fissure, jagged strip, erupt, HP notch |
| Armour Broken (status) | cracked-plate pip, brief brass tint on apply |
| Rage (kit bar) | no world FX; uses the existing orange fill + `n/N` |

Audio: reuse existing hits / roars / slams / UI (`ui_confirm` on arm, `basic_not_ready` when pressing an unarmed ult). New stingers only if HFX / audio later asks; not required to ship the kit.

---

## 10. Synergy (locked kit only)

| Skill | Whip | Chop | Slam | Twin Axe | Phantom |
|---|---|---|---|---|---|
| Shield Stampede | | shoved packs set up waves | slides into cracks | | |
| Earthshaker Leap | | | shares crack fields | | |
| Whirling Dance Step | | two wave checks | | | cursor line through packs |
| Gan Shield Guard | | | | | (ranged answer; no basic hook) |
| Mark of the Headsman | ticks feed the bank | ticks feed the bank | | pierces feed it | extra chops |
| Sundering Curse | +25% Physical | +25% | +25% | +25% | +25% |
| Roar of the Headless | pulls stunned in | aftershock | aftershock | | |
| Shield-and-Axe Dance | speed | speed | speed | speed | speed |
| Blood Rite | heal helps pay the cost; double-dip heal | constant waves | cracks slow inside | | |
| Heaven-Cleaver | | arm + waves | crater joins cracks | | arm |
| Berserker Fury | all | all | all | all | all |
| Fight On, Headless | melee heal | melee heal | melee heal | | melee heal |
| Mountain-Splitter | heal helps pay the cost | | fissure sits with cracks | | |

Heaven-Cleaver’s meter wants bleeding melee hits: four of five basics already bleed, and Stampede / Leap / Whirl do too.

---

## 11. Remaining open questions

Locked and closed: option counts (4 / 5 / 4); Armour Broken is a new status; Rage is a new meter that arms U2; Gan Shield Guard throws bullets back; HA makes a shield sprite for M1 and M5; S5 and U5 keep their HP costs with the shared floor; buff-only skills take Duration and Faster Casting only; no new tag.

Still open:

1. **Last Rites / Martyr overlap.** Fight On, Headless is locked in the kit and sits close to Blood Reaver’s Last Rites (once per room, lethal damage leaves you at 1 HP) and Martyr (half HP, empowered when low). When the ascendancy is revisited, do those nodes need a rewrite so a run cannot stack two near-identical “do not die” effects?
2. **Default shield pose.** Does Xingtian hold the new shield in idle / walk / every basic, or only during Shield Stampede and Gan Shield Guard? This spec only requires the latter.
3. **Rage on Shield-and-Axe Dance.** The dance is Melee but has no Hit. Default in §6.4: the Rage support can socket on it (melee hits during the dance grant extra Rage). If that feels like a non-damage skill eating a support slot, drop the Melee tag and keep Rage off it.
4. **Armour Broken colour.** Brass `#d4a04a` is the locked proposal. If it is too close to gold card numbers or too faint on cracked ground, HA / VH can pick another brass / rust that still misses burn, bleed and curse.
5. **Mountain-Splitter reach.** Own field `xtSunderLen` defaulting to 12.75, or a live reference to `gfReach1682`? Own field is safer (a later Gonggong change should not silently resize this ult).

Numbers themselves (`xtRageNeed` = 80, 8% / 20% life costs, and so on) are placeholders to be tuned in play; that is expected, not an open design question.

---

## 12. What this document is not

- Not a build brief. Do not start SkillIds, tuning fields, FX or icons until VH says to build it.
- Not a card-copy pass. The headlines above are the locked meaning; final write3 wrapping happens with the card work.
- The options research stays at `/workspace/tmp/xingtian_kit_options.md` for citations and discarded ideas (M4, S6, U4, and the D2 / PoE 2 / Shan Hai Jing URLs).

Sources already cited in the options doc: Shan Hai Jing (ctext / chine-culture), Wikipedia / Wiktionary / Baike for Xingtian; Diablo 2 Barbarian combat, warcries and Whirlwind; PoE 2 Warrior, Rage, Bleeding, Armour Break, Leap Slam, Earthquake, Sunder, Stampede, Shield Wall, Infernal Cry, Blood Mage, Atalui’s Bloodletting, Corrupting Cry, Warbringer. Project files: `HellordKit1651.cs`, `HellordKitCards1639.cs`, `HellordKitBar1641.cs`, `HellordData.cs`, `HellordTuning.cs`, `HellordCardCopyD1831.cs`, the four finished kits, `HellordPactBasics1567.cs`, `Docs/Hellord_ascendancy_nodes_full_v0.6.md`.

## 13. Card copy fit (t1874)

Frame D copy for Berserker Fury, Fight On, Blood Rite, Sundering Curse and Mark of the Headsman was reworded to fit (detail at most 5 lines of about 19 characters; no smaller text, same meaning):
- Fury: "AT FULL RAGE: HIT HARDER, BUT TAKE MORE DAMAGE." / "+X% DAMAGE, +Y% ATTACK SPEED, BLEED +Z%." / "YOU TAKE W% MORE DAMAGE."
- Fight On: new row "READY BELOW ~ X% LIFE", then "STAYS READY UNTIL ABOVE Y% LIFE." / "MELEE HITS HEAL. THE BANK BLEEDS OFF LATER, NEVER LETHAL."
- Blood Rite: "MELEE HITS IN IT HEAL YOU." / "COSTS X% CURRENT LIFE, NEVER BELOW Y%."
- Sundering Curse: "THEY TAKE +X% PHYSICAL HIT DAMAGE AND DEAL Y% LESS." / "THEY DON'T EXPLODE ON DEATH."
- Mark: row "BURST ~ X% OF BANK".
The 13 Xingtian kit skills also have Option A (old-style) copy now, since frame A is still the fallback when frame D is off and its layout test checks every skill.


## 14. Totem bodies: Hellord Art v4 (t1895, VH ok t1895u)

- Bodies are now sprite clips from `Resources/HellordArt/Xingtian1895/` (`xingtian_totem_warrior.png`, `xingtian_totem_earthshaker.png`, `xingtian_totems_layout.json`), drawn by `HellordXingtianTotemArt1895.cs`. Cells, grid, pivot (feet), fps and clip ranges are read from the layout json.
- Warrior: rise, idle loop, chop (only when a target is in reach, faces it), crumble after despawn. Earthshaker: rise, idle, stomp every tick, crumble.
- Hit sync: the attack clip starts impactIndex / fps before the damage tick, so the strike frame is on screen from the tick. Stomp impact = atlas 16 (layout `impact_frame`). The layout has no chop impact field, so the chop strike frame is `xtHwChopImpactIdx1895` = 3 (atlas 17, the lowest axe swing).
- Hellord FX keeps the ground crack (…Base), the chop slash (XTFX5_TotemChop) and the shockwave ring + debris (XTFX5_TotemRing*). The v5f body / End flipbooks are only the fallback (`xtTotemArtV4_1895` off, or the art fails to load); their files are kept.
