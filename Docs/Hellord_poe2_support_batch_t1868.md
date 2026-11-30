# Hellord — PoE 2 support batch (t1868)

Status: **built** (VH approved t1868). 14 supports, matched by **tag only** (no skill ids in any SupportDef).
Research and reasoning: `/workspace/tmp/hellord_supports/poe2_supports_for_hellord.md` (section 3 batch table).
Every number is a `HellordTuning` field (`sup*1868` arrays, index = support level 1..3). Card copy: `HellordCardCopyA1825` / `HellordCardCopyD1831`.
Icons: code-drawn placeholders (`SupPhSheet1868`: dark plate, 2-letter code, magenta corner + "PH"). Final art still needed (list at the end).

## Tags (t1868)

`STag` is now `long`. New bits: `Totem` (1<<31), `Slam` (1<<32), `LifeCost` (1<<33).

| Tag | Skills |
|---|---|
| Strike | Headsman's Chop, Blood Whip, Frost Cleave, Headless Warrior Totem |
| Slam | Earth-Splitting Slam, Earthshaker Leap, Heaven-Cleaver, Earthshaker Totem |
| Duration | + both totems |
| LifeCost | Blood Rite, Mountain-Splitter (no support reads it yet) |

Echo now also excludes `Totem`. Bigger Area card text fixed (+20% at Lv1, up to +40%).

## Totems (corrected design)

One limit shared by both totem skills: `xtTotemLimit1868 = 1`; Twin Idols adds +1, hard max `xtTotemMax1868 = 2`. Planting past the limit removes the oldest totem of either kind. The limit is checked per cast with the planting skill's supports (PoE-like). Old per-level caps (2/3 and 1/2) removed.
Headless Warrior: life 8 s, chop every 0.7 s, 8 dmg. Earthshaker: life 10 s, stomp every 1.5 s, 14 dmg. Both untargetable.

## The 14 supports

| Support | Needs / requires all / excludes | Category | Lv1 / Lv2 / Lv3 | Drawback | Tuning fields |
|---|---|---|---|---|---|
| Twin Idols | Totem; Totem+Duration | Limit | shared totem limit +1 (max 2) | totem life x0.50 / 0.55 / 0.60 | supTwinLimit1868, supTwinDur1868 |
| War Drum | Totem | Totem Haste | action interval x0.85 / 0.80 / 0.75 (first action too) | totem life x0.85 / 0.88 / 0.90 | supDrumRate1868, supDrumDur1868 |
| Second Chop | Strike; Strike+Hit; not Minion | Strike Targets | +1 / +2 / +2 more demons within 2.5 u at x0.70 / 0.75 / 0.85 of the hit | none; extra strikes never chain; a demon hit by this skill in the last 0.25 s is skipped | supChopExtra1868, supChopDmg1868, supChopRadiusU1868, supChopDedupeS1868 |
| Concentrated Wrath | Area; Area+Hit | Area (shared with Bigger Area) | damage x1.30 / 1.35 / 1.40 | area x0.75 / 0.78 / 0.80 | supConcDmg1868, supConcArea1868 |
| Swift Affliction | Duration; Duration+Hit | Duration (shared with Duration) | damage x1.25 / 1.30 / 1.35 | duration x0.80 / 0.85 / 0.85 | supSwiftDmg1868, supSwiftDur1868 |
| Second Wind | Cooldown; not Ultimate | Cooldown Uses | 2 stored uses, refilled one per cooldown, 0.25 s gap between uses; Lv3 heals 0.5% max life per second of cooldown started | cooldown x1.80 / 1.70 / 1.60 | supWindCharges1868, supWindCd1868, supWindHeal1868, supWindGapS1868 |
| Elemental Purity | Fire / Cold / Lightning; Hit | Elemental Focus | damage x1.25 / 1.30 / 1.35 | the skill cannot Burn / Chill / Shock (innate too); not with Brutality or Burn / Chill / Shock supports | supPurityDmg1868 |
| Brutality | Physical; Physical+Hit | Physical Focus | damage x1.25 / 1.30 / 1.35 | same as Purity (Bleed still allowed); not with Elemental Purity | supBrutalDmg1868 |
| Nova Volley | Projectile; not Minion | Projectile Pattern | +2 / +3 / +4 projectiles, fired in an even 360 deg ring | damage x0.60 / 0.65 / 0.70 | supNovaExtra1868, supNovaDmg1868 |
| Aftershock | Slam; Slam+Hit; not Ultimate | Repeat (shared with Echo) | 25 / 30 / 35% chance the slam repeats 0.3 s later, same spot and size, x0.65 / 0.70 / 0.75 | none; aftershocks never re-roll | supShockChance1868, supShockDmg1868, supShockDelayS1868 |
| Feeding Frenzy | Minion | Minion Stance | minion damage x1.25 / 1.30 / 1.35 | minions take x1.20 / 1.15 / 1.10 damage | supFrenzyDmg1868, supFrenzyTaken1868 |
| Corpse Pyre | Minion | Minion Death | a dead or expired minion blasts 25 / 30 / 35% of its max life as Fire, r 1.5 / 1.75 / 2.0 u, and burns | none | supPyreFrac1868, supPyreR1868 |
| Heightened Curse | Curse | Curse | curse effect x1.20 / 1.25 / 1.30 | none | supCurseMul1868 |
| Festering Wounds | Hit | Ailment Focus | Burn and Bleed from this skill x1.75 / 1.90 / 2.00 (from the full hit) | hit damage x0.75 / 0.72 / 0.70 | supFesterAil1868, supFesterHit1868 |

Not built: **Contagion** (Bleed only) — pending VH.

### Where each effect is wired

- Second Chop: `Hit` (non-tick, Strike tag) -> `SecondChop1868` (full enemy scan, not the grid).
- Aftershock: Earth-Splitting Slam (line for v1/v2, circle for the round path), Earthshaker Leap landing, Earthshaker Totem stomp.
- Second Wind: kit movement / special slots (`ZhMoveCd` / `ZhSpecCd`), detected from the slot cooldown jump.
- Nova Volley: Fireball, Spark Spray, Twin Axe Throw, Javelin, Boulder, Molten Spit, Hydra bolts, Soul Spears, Zhong Kui Teeth. Eye of the Black Waters already fires a ring (unchanged).
- Heightened Curse: Curse Rune cursed-death blast, Flammability burn bonus, Conductivity amp and cap, Hypothermia freeze bonus, Decrepify vulnerability, Sundering Curse Armour Broken amp.
- Feeding Frenzy / Corpse Pyre: minions from Skeleton Warriors, Skeleton Archers, Skeletal Mage, Jiangshi (necro minion system).
- Elemental Purity / Brutality: block Burn / Chill / Shock in `Hit` (support and innate); socket conflicts in `HData.Conflict1868`.

### Card tag lines

The new tags can push a card's tag line past its budget (A: 2 lines, D: 3, kit cards 2 + the kit-type line). The printed line then drops flavour tags in this order until it fits: Blood, Zone, Mark, Melee, Hit (`TrimTags1868`). Only the printed line changes; the skill keeps every tag for support matching.

### Second Wind HUD counter (t1874)

`KbWind1874` (called from the kit bar for the movement and special slots): one pip per stored use, 4x4 px with a black outline and a 2x2 core, 6 px pitch, centred on the 24 px icon at row 19 (clear of the countdown digits). Gold `#fee761` = stored, slate `#5a6988` = spent. While a use is refilling, a bar centred under the icon frame fills left to right: 22x4 HUD px, 1 px black outline, 20x2 slate `#3a4466` track, gold fill (`#fee761` top row, `#feae34` bottom row) (t1886; was a 2 px strip that read as a blip). Nothing is drawn without Second Wind.

### Enemy grid hang: root cause and fix (t1874)

`_head` / `_next` were plain `new int[]`, so they were all 0 until the first `RebuildGrid`. In that window enemy slot 0 looked like the head of every bucket and `_next[0] == 0` made it its own successor, so `Query` walked 0 -> 0 -> 0 forever (100% CPU hang). Any `Query` before the first rebuild after the pools are built (a test, Aftershock or Corpse Pyre firing on the first frame) could hit it.
Fix: both arrays start at -1 (`NewGrid1874`), and `Query` now refuses a bad window (NaN, or more than 65536 cells) and stops a chain walk after `maxEnemies*4+64` steps, logging `GridDiag1874` (at most 3 times) instead of hanging. Second Chop is back on the grid. The support playtest rebuilds the old zero-filled state and checks the guard catches it.

### Known limits

- Ultimate-summoned minions are not affected by Feeding Frenzy / Corpse Pyre.
- Brutality does not remove pact element bonuses; it only blocks elemental ailments.
- Molten Spit gets Nova only; Echo / Aftershock do not apply to its ground pools.

## Icons (t1886, final art wired)

Hellord Art's 13 final 20 px icons (VH ok t1886u / t1887u) replace the code-drawn PH cells: runtime sheet `Resources/HellordArt/ui_t1886_supports_new13_20.png` (10 per row, order TI WD SC CW SA SW EP BR NV AS FF CP FW), loaded by `SupNewSheet1886`, indexed by `SupIx1886` (2000 + cell). Sources and the order file: `Assets/Hellord/Art/Supports_t1886/`. Heightened Curse keeps its existing step13 eye (cell 44 of `ui_v44_supports_20`). The PH sheet stays only as the fallback if the new sheet fails to load.

## Tests

`HellordMenu.RunSupportPlaytest1868 -supportPlaytest1868` (Play mode, 1920x1080): copy, numbers, tag gating, exclusions, every effect, test-menu tab, card and icon screenshots.
t1874 adds: Heightened Curse on Flammability / Conductivity / Hypothermia / Decrepify and the Curse Rune blast, Nova Volley on all 10 projectile skills through their real cast paths, Aftershock on Earthshaker Leap through a real dash, the Second Wind HUD counter, the grid root-cause checks, the 5 fixed Xingtian kit cards, and a 60 s Play-mode run with supports on basics and the kit.

## t1910: 32 px support icons (VH ok t1909)
- Runtime sheets: `Resources/HellordArt/ui_v44_supports_32.png` (56 cells, same order as `ui_v44_supports_20`; cell 44 = Heightened Curse voodoo doll, 53-55 = Executioner / Soul Harvest / Explode on Kill) and `Resources/HellordArt/ui_t1910_supports_new13_32.png` (13 cells, `SupNewOrder1886` order). Sources + order files: `Assets/Hellord/Art/Supports_t1910_32`. The 20 px files stay.
- Code: `HellordSupportIcons1910.cs`. One size constant `SupIconPx1910 = 32`; every blit reads the cell size from the sheet (width / 10).
- Frame D cards: icon at 2x (64 px) in a 72 px well (4 px each side), ring 76 px; cards are 24 px taller. A one-row offer that would leave the 360 px canvas moves to the t1837 centred layout.
- Belt tooltip: 32 px icon rows 1:1, 6 px padding on all sides, text centred on the icon row.
- Fallback: `HellordTuning.supportIcons32_1910 = false` = the 20 px sheets and the 48 px well.

## t1917: skill belt option A (VH ok t1917u)

- Same 48 px bar height; the LV text is removed from the belt (the level is in the hover tooltip, and still on SkillLevel cards and open sockets).
- Cell 67x48 (inner 65x46, odd width so the 5x7 key labels centre exactly), gap 2, bar 276x50 including the outline. Layout: pad 2 | label 7 + shadow | gap 2 | content 32 | pad 2; content = 26 px icon frame, 3 px gap, 2x2 of 16 px support icons with no gap. Measured from `mockup_t1913` option A.
- Locked kit slots use the same group (padlock in the icon frame + 4 locked sockets) so the bar stays symmetric.
- Hover tooltip on every filled slot: 6 px padding on all sides, 24 px skill icon at 2x (48), name + LV (right-aligned), tags, description; then each support at 32 px 1:1 with name, LV and effect. Line step 10, support row at least 32 (grows if the effect wraps), row gap 4, 6 px above the bar. Widens to fit; wraps only when a line would leave the 640 canvas.
- 16 px icons (VH ok, Art's padded set): runtime sheets `Resources/HellordArt/ui_v44_supports_16.png` (56 cells, 160x96) and `ui_t1910_supports_new13_16.png` (13 cells, 160x32), same cell order as the 32 px sheets. Sources + ORDER: `Assets/Hellord/Art/Supports_t1917_16`. Drawn 1:1 at 16x16 HUD canvas px (GUI blit; sprite PPU is unused on this path). Importer: 16 PPU, point filter, no mipmaps, no compression. If a sheet is missing, a 2:1 point decimation (every 2nd texel, phase 0 from the top, no blending) of the 32 px sheet is the fallback.
- Fallback: `HellordTuning.kitBarA1917 = false` = the old 57x48 bar, 10 px gems, LV tag, and the previous tooltip.
- Code: `HellordKitBar1917.cs`. Unity Play mode was not re-run (licence expired).
