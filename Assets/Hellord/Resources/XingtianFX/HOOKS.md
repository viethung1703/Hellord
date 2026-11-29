# Xingtian kit FX — hook specs

The kit is **not wired**. Nothing in the game repo was edited. Names below are the proposed hook scripts (`XtFx*`) and events to attach when the skills are built. Radii and ranges are always live MPB floats, `px = skill field × 16` (`_PPU` locked at 16). `_Fade` is a noise dither, never an alpha fade. Ground and warnings sort **under** sprites.

Shared shaders: `Hellord/Xingtian/{Weapon,Ground,Mark,Aura}`. Named materials pick a `_Mode` (and a `_Form` on Weapon). Each non-vignette material has a `_Glow` twin (`_Layer=1`, additive). Place the glow quad on the same rect, sorting order +1.

Proposed sorting (same convention as the Zhong Kui / Leizu hooks):

| Order | Layer | Typical materials |
|---|---|---|
| ground | FbGround + YSort + 40, glow +41 | Impact, Crack, BrassZone, BloodPool, Fissure, PathDust, Telegraph, BloodWave |
| ysort | with the hero / demon sprite | Axe, Shield, FightOn, Afterimage |
| over | above sprites | Smear, Bolt, Headsman, ArmourBroken, Stun/Stagger/Dance pips, Roar, Fury, Hop, Absorb, Payout |
| screen | full-view quad, origin at the view centre | Vignette (no useful glow) |

Pivot is feet unless noted. `_Head` is px from feet to the top of the head (imp default 36, hero ~32).

---

## SPACE

### Shield Stampede
- **Script / event (proposed):** `XtFxStampede` on the skill start (dash begins). Destroy / dither out when the dash ends.
- **Rect:** Shield rush-wedge `(-40,-16,90,48)` at the hero; PathDust along the dash `(-8,-24, dashPx+16, 48)` at the dash start.
- **Sorting:** Shield ysort; PathDust ground.
- **MPB:**
  - `_Length` ← `dashDistU49 × 16` (default 3.2 u = 51 px) — path length
  - `_Width` ← `xtRushW × 16` (default 1.6 u = 26 px) — rush wedge and path width
  - `_Form` 0 appear (0–0.12 s), 6 rush-wedge (dash), 5 dissolve
  - `_Progress` 0..1 along the dash; `_Angle` aim; `_Fade` after the dash
- **Curve:** appear 0.12 s → rush ~0.30 s → dissolve 0.22 s. Stagger pip on shoved demons (`XTFX_StaggerPip`, `_Head` from the demon) for ~0.4 s.
- **Materials:** `XTFX_Shield`, `XTFX_PathDust`, `XTFX_StaggerPip`.

### Earthshaker Leap
- **Script / event:** `XtFxLeap` on leap start; land event swaps hop for impact.
- **Rect:** Hop along the travel `(-16,-8, distPx+24, 48)` at takeoff feet. Impact + Crack `rect = ±(xtLeapR×16 + 10)` at the landing feet.
- **Sorting:** Hop over; Impact + Crack ground.
- **MPB:**
  - `_Length` ← `dashDistU49 × xtLeapDistMul × 16` (default 3.2×1.25 = 64 px)
  - `_Radius` (Impact) ← `xtLeapR × 16` (default 3.2 u = 51 px)
  - `_Radius` (Crack) ← same field × ~0.8, `_Progress` 0.3 then 0.85 for the second erupt (shared slam-crack language)
  - `_Angle` aim; `_Progress` (Hop) 0..1 along the bow
- **Curve:** hop 0.35–0.40 s, land flash + crack, dither from ~0.9 s after land. Shared crack field / cap / life belong to existing Earth-Splitting Slam tuning — this hook only paints, it does not change that list.
- **Materials:** `XTFX_Hop`, `XTFX_Impact`, `XTFX_Crack`, plus a landing `XTFX_Axe` (form 4, `_Size` 2.5, blade-down landed pose, `_FxTime = 0.6`, dissolve with `_Fade` — same tell as Heaven-Cleaver). **This is the locked look** (v4): the in-game hook already does `XtHSlam1838(..., 2.5f, ...)` form 4. Do not use form 2/5 (swing then held-dissolve) — that was a stale mockup and reads weaker. The axe is a paint-only tell; it does not change radius or damage.

### Whirling Dance Step
- **Script / event:** `XtFxWhirl` on step start. Two melee checks (start and end of the dash).
- **Rect:** Axe + Shield `(-32,-16,64,56)` on the hero; Smear `±(xtWhirlR×16 + 12)` centred near the chest (`feet + (0,10)`).
- **Sorting:** Axe / Shield ysort; Smear over.
- **MPB:**
  - `_ROut` / `_Reach` ← `xtWhirlR × 16` (default 2.2 u = 35 px)
  - `_Thick` 18 then 20 (Frost Cleave-style stages); `_Sq` 0.72; `_ATail`/`_ALead` span the spin (±2.4 rad in the mockup)
  - Axe `_Form` 3 (spin) then 5 (dissolve); Shield `_Form` 1 (hold) during the spin
- **Curve:** first smear 0–0.18 s, second 0.28–0.50 s, weapons dissolve after 0.45 s.
- **Materials:** `XTFX_Axe`, `XTFX_Shield`, `XTFX_Smear`.

### Gan Shield Guard
- **Script / event:** `XtFxGuard` after the short dash, on raise. Absorb spark on the first blocked hit; bolt on the return.
- **Rect:** Shield `(-40,-18,80,64)` on the hero, facing `_Angle`. Absorb `(-16,-16,32,32)` at the shield face. Bolt `(-20,-12,40,24)` travelling along aim.
- **Sorting:** Shield ysort; Absorb + Bolt over.
- **MPB:**
  - `_Arc` ← `xtGuardArc` degrees (default 120). Drawn as broken ticks, not a closed disc.
  - `_Reach` (Bolt) ← `xtGuardBoltR × 16` (default 8 u = 128 px)
  - Shield `_Form` 7 (raise-guard), `_Size` 1.25 (the wired hook already passes this; do not omit it). Front-arc ticks are ink-outlined solid brass plates, readable at this size without extra glow.
- **Curve:** short dash 0.2 s, raise holds for the skill life (~3 s in the spec; the mockup shows 1.4 s of it). Absorb 0.2 s. Bolt flight ~0.5 s then dither.
- **Materials:** `XTFX_Shield`, `XTFX_Absorb`, `XTFX_Bolt`.

---

## RMB

### Mark of the Headsman
- **Script / event:** `XtFxHeadsman` on apply, parented to the marked demon (feet pivot). Burst on detonate.
- **Rect:** Glyph + bank `(-32,-8,64,108)` on the demon (or `(-32,-8,64, max(108, _Head+72))`). The v3 rect `(-26,-8,52,84)` clips the raised glyph. Burst wave `±(xtMarkR×16 + 8)` at the demon.
- **Sorting:** Headsman **over**, and ideally in the same layer as (or above) floating damage numbers. The glyph is now centred at `_Head + 22` px and scaled ~1.5× so it sits above the usual number-spawn at head height; if the combat-text layer still covers it, raise Headsman into that layer or spawn numbers beside a marked demon rather than on its head.
- **MPB:**
  - `_Head` ← demon head height in px (imp 36)
  - `_Bank` ← `banked / softCap` in 0..1 (10 horseshoe pips, not a ring)
  - `_Radius` (burst) ← `xtMarkR × 16` (default 3.8 u = 61 px)
  - `_Progress` 0..1 of the burst expand
- **Curve:** glyph + filling pips while marked; on burst, glyph dithers in 0.2 s and the blood wave expands in ~0.28 s.
- **Materials:** `XTFX_Headsman`, `XTFX_BloodWave`.
- **Not this package:** the bank number on the HUD is code, not a shader.

### Sundering Curse
- **Script / event:** `XtFxSunderCurse` at cursor / targeted point on cast. After `_Delay`, the zone appears and Armour Broken is applied (status hook below).
- **Rect:** BrassZone `±(xtBreakR×16 + 10)` at the zone centre.
- **Sorting:** ground.
- **MPB:**
  - `_Radius` ← `xtBreakR × 16` (default 3.8 u = 61 px)
  - `_Delay` ← `xtBreakDelay` (default 1.5 s). The shader stays hidden until `t ≥ _Delay`.
  - `_Fade` at zone end (`xt` life 6 s in the spec; hook fades the last 0.3 s)
- **Curve:** 1.5 s pre-roll (no disc warning — the delay is silent in this package, changeable), then cracked plates + brass veins, Armour Broken pips on affected demons.
- **Materials:** `XTFX_BrassZone`, plus `XTFX_ArmourBroken` on each victim.

### Roar of the Headless
- **Script / event:** `XtFxRoar` on shout, origin at the hero (belly is +12 px inside the shader).
- **Rect:** `±(xtRoarR×16 + 12)` at the hero. Stun pips on each stunned demon. Aftershock wave at the first follow-up chop, radius `chopWaveRU1567 × AreaMul`.
- **Sorting:** Roar over; BloodWave ground; StunPip over, on the demon.
- **MPB:**
  - `_Radius` ← `xtRoarR × 16` (default 4.8 u = 77 px)
  - `_Progress` 0..1 of the expand (~0.28 s)
  - Aftershock `_Radius` ← `chopWaveRU1567 × 16` (default 2.4 u = 38 px)
- **Curve:** shock 0–0.45 s then dither; stun pips last ~0.6 s; aftershock at 0.7 s in the mockup (hook should fire from the actual follow-up hit).
- **Materials:** `XTFX_Roar`, `XTFX_RoarRipple` (Ground mode 7, same `_Radius` / `_Progress`, under sprites), `XTFX_StunPip`, `XTFX_BloodWave`.

### Shield-and-Axe Dance
- **Script / event:** `XtFxDance` while the buff is up. Refresh pips on stack change.
- **Rect:** Axe + Shield `(-40,-28,80,84)` (required). The v3 hook used `(-28,-12,56,56)`, which **clips** the shield (heater tip and left ink sit at the rect edge at `_Size` 1.5) and the spinning axe (spin radius ~33 px, rect only goes to y=-12). That is why the in-game Dance shield looked smaller than the hold.
- **Sorting:** weapons + afterimage ysort; pips over.
- **MPB:**
  - `_Size` 1.55 on both Axe and Shield (pass it explicitly; do not rely on the material default alone)
  - `_Stacks` ← current stacks 0..`xtDanceCap` (10)
  - `_Form` axe 3 (spin), shield 1 (hold)
  - Afterimage `_Reach` 24 px, `_Angle` opposite the move, `_Fade` ~0.15
- **Curve:** lasts the buff window (6–8 s). Weapons dissolve when the buff ends. Default in this package: Melee on, Rage allowed (spec default).
- **Materials:** `XTFX_Axe`, `XTFX_Shield`, `XTFX_DancePips`, `XTFX_Afterimage`.

### Blood Rite
- **Script / event:** `XtFxBloodRite` at the rite centre (cast point / hero+aim).
- **Rect:** `±(xtRiteR×16 + 10)`.
- **Sorting:** ground.
- **MPB:**
  - `_Radius` ← `xtRiteR × 16` (default 3.8 u = 61 px)
  - `_Fade` at the end of the rite
- **Curve:** pool forms immediately, textured blotches (no disc rim), dither on expiry.
- **Materials:** `XTFX_BloodPool`.
- **Not this package:** the HP-bar notch and heal digits are code HUD.

---

## R

### Heaven-Cleaver
- **Script / event:** `XtFxCleaver` on ult start. Telegraph + falling axe during the fall; impact + crack on land.
- **Rect:** Telegraph `±(xtCleaverR×16 + 12)` at the impact point (ground, warning). Falling axe `(-80,-80,160,160)` at the same point (`_Form` 4, large `_Size`). Impact + Crack same rect as the telegraph.
- **Sorting:** Telegraph + Impact + Crack ground; Axe over (ysort is also fine).
- **MPB:**
  - `_Radius` ← `xtCleaverR × 16` (default 4.9 u = 78 px) — telegraph, impact, and the axe `_Reach` / scale reference
  - `_Delay` / fall time ← `xtCleaverFall` (default 0.6 s). Mode 6 (telegraph) *is* the delay: `_Progress` = t / fall.
  - `_Form` 4 fall, then 5 dissolve; `_Size` ~2.4; `_Angle` aim
  - Crack `_Progress` 0.3 then 0.9 for the second erupt (shared slam crack)
- **Curve:** 0.6 s telegraph + fall, land flash, axe dithers in 0.3 s, ground fades from ~0.9 s.
- **Materials:** `XTFX_Telegraph`, `XTFX_Axe`, `XTFX_Impact`, `XTFX_Crack`.

### Berserker Fury
- **Script / event:** `XtFxFury` on press, until the buff ends. Hero tint is a `SpriteRenderer.color` multiply (proposed `(1.15, 0.55, 0.55)`), not a shader. Rage meter has no world FX.
- **Rect:** Fury outline `(-28,-12,56,56)` on the hero. Vignette full-view `(-320,-180,640,360)` with origin at the **view centre** (640×360), not the hero.
- **Sorting:** Fury over; Vignette screen overlay (draw last among world FX).
- **MPB:**
  - `_Size` 1 on the outline; `_Intensity` ~0.7 on the vignette
  - `_FxTime` 0 at press (the first 0.16 s draws 5 irregular press ticks)
- **Curve:** press ticks 0–0.16 s, broken body strokes + edge vignette for the buff life (6–8 s), then dither. No room wash.
- **Materials:** `XTFX_Fury`, `XTFX_Vignette`.

### Fight On, Headless
- **Script / event:** `XtFxFightOn` while armed (HP below 35% / above 60% to disarm, existing Pillars thresholds). On disarm / payout start, swap to `XTFX_Payout`.
- **Rect:** Outline `(-28,-12,56,56)` on the hero. Payout `(-20,-10,40,56)`.
- **Sorting:** FightOn ysort; Payout over.
- **MPB:**
  - `_Size` 1 for the pale broken outline
  - Payout `_Bank` ← remaining bank 0..1 (drip density); `_Progress` 0..1 over `xtFightPay` (default 4 s)
- **Curve:** pale outline + grey-red hero tint (`(0.75, 0.55, 0.58)`) while armed; then 4 s of blood drips. The bank number is code HUD, not this shader.
- **Materials:** `XTFX_FightOn`, `XTFX_Payout`.

### Mountain-Splitter
- **Script / event:** `XtFxMountainSplitter` on ult start, origin at the hero feet, aimed.
- **Rect:** `(-16,-40, xtSunderLen×16 + 24, 80)` along `_Angle`.
- **Sorting:** ground.
- **MPB:**
  - `_Length` ← `xtSunderLen × 16`. **Own field**, default 12.75 u = 204 px (safer than live-referencing `gfReach1682`).
  - `_Width` ← `xtSunderW × 16` (default 2.0 u = 32 px) — lip span, not a filled band
  - `_Progress` follows the live wave reach, **capped at 0.85** so spurts wait for the erupt (as the hook already does). After erupt, 0.86..1 over ~0.3 s.
  - `_Delay` ← time of the last wave = `xtSunderGap × (xtSunderWaves - 1)` (default 0.12×5 = 0.6 s)
  - `_GroundDur` ← `xtSunderGround` (default 4 s; Duration support already applies to this skill)
  - `_Angle` aim
- **Curve:** 6 waves 0.12 s apart (last wave at 0.6 s), then a 4 s ground hold that builds (inner glow, small tremors, restrained crumbs), erupt at `_Delay + _GroundDur` ≈ 4.6 s, fade after. Total clip ~5.2 s. Do not erupt at 0.7–1.5 s.
- **Materials:** `XTFX_Fissure`.

---

## Status: Armour Broken

- **Script / event:** `XtFxArmourBroken` / a new path next to `StatusFX.SetFrozen`. Apply with Sundering Curse (and any later source). Frozen wins, then broken, then cursed.
- **Rect:** pip `(-16,-4,32,64)` on the demon, feet pivot.
- **Sorting:** over.
- **MPB:** `_Head` from the demon; `_Fade` when the status ends.
- **Tint:** `SpriteRenderer.color` multiply, brass `(0.83, 0.63, 0.29)` from locked `#d4a04a`. This is the only Endesga-32 exception.
- **Materials:** `XTFX_ArmourBroken`.

Rage meter: no world FX.


## Preview / flash cap (quality pass)

The mockup CRT used to add a full-sprite cream hitflash at 0.8 for 0.3–1.1 s. That is what produced the blown-out white washes on Stampede, Leap, Roar and Blood Rite. Game flashes should stay blood-tinted, intensity ≤ 0.35, duration ≈ 0.08 s, and never a white fill of the whole sprite. `_Glow` twins are rim-only with capped gain (k ≤ 0.38, gain ≤ 0.7); they must not wash the mid body.


## Spectral weapon colour (v3)

Axe and shield fills are pale bone / ash-pink / dusty rose (`#e8b796`, `#c28569`) with a bone rim (`#ead4aa`) and deep crimson (`#a22633`) only in the inner flow. Ink outline stays `#181425`. Fills must stay clear of hero and enemy reds (`#e43b44`, `#f6757a`) so the weapons do not merge with imps. Glow on weapons uses the pale style, not blood. Smear and bolt stay on the blood ramp.

Heaven-Cleaver keeps form 4 through impact: after land, hook sets `_FxTime = 0.6` and dissolves with `_Fade`. Do not switch to form 5 (that is the held-axe dissolve pose).


## v4 — in-game squash, sizes, and Mountain-Splitter timing

- `_GroundSq` is on the Ground and Mark shaders (default 1). The game hook sets it to `HellFX.GroundYSquash` (0.6) so round FX rims match `InGroundOval`. Strip modes (fissure, path dust) and the axe telegraph ignore it. **Noise is sampled in unsquashed world space** so a 0.6 squash cannot turn a pool or shock into horizontal stripes.
- Mockups in this package pass `_GroundSq = 0.6` and use a brighter floor taken from the in-game captures.
- Fury / Fight On: `_Size` 1 (as the hook already passes). Readability is from ink outlines, thicker strokes and base-value contrast, not from raising the glow cap (k ≤ 0.38, gain ≤ 0.7).
- Any new textures belong under `Resources/XingtianFX/` so they skip the importer that forced `XTF_Noise128` to Point+Clamp. This pass adds no new textures (the floor is preview-only).
