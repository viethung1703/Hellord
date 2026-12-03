# WIRE_NOTES t2003: strengthened ground FX (VH review of t2002_all.mp4, 2026-12-03 19:50 UTC+7)

For Hellord FX to fold into GROUND_FX_GUIDE. Nothing here changes a shader or a texture. All values are material floats applied in the game after the synced materials and the floor K, by one table (`Fx2003.Table` in `HellordFxWire2002.cs`, switch `strengthFx2003`, default ON, OFF = the t2002 values).

Tuned with the HFX renderer and measuring pipeline (`kit/_gen`, `read_measure.rd`, `scene98.patch`), driver `Art/fx_ground_audit/checks/t2003_tune/tune03.py` + `final03.py` (the sys.path lines point at the box folder `/workspace/t2002_wire/t03`; adjust). Guide v1.2 bands kept: edge shapes p90 >= 40 and rimY >= 18 (at wind-up), body shapes body >= 13, "too crisp" = dY > 46, dark > 3.4, bright > 4.0, glow gain <= 0.9, cap <= 0.5.

## Final table (floors: Ox = Ox Pit, Bu = Burning, Mo = Mortar, Fr = Frozen)
| Material | Float | Before | After |
|---|---|---|---|
| TP_Ice | MatDark / MatLift / GlowIdle / TintK | 0.7 / 0.3 / 0.24 / 0.6 (HFX json) | **Fr only:** 1.0 / 0.45 / 0.42 / 0.8 |
| TP_LandSnow, TP_LandSack | InSFrac (new: the whole mark shows within this fraction of the flight; before it faded in over the whole flight) | InS = the whole flight (T) | **0.2** |
| TP_LandSnow, TP_LandSack | MatDark | 0.9 | Ox 1.9 (t2003b, was 1.5; ceiling 2.0), Bu 1.8, Mo 1.2, Fr 1.3 |
| ETG_PactMeteor | MatDark | 0.9 (HFX json) | **Ox 1.3, Bu 1.5** (Mo, Fr untouched) |
| ETG_PactMeteor (Ox, Bu) | MatGlowPre / MatGlowC / GlowGain / GlowCap / MatSteady | 0.2 / 0.75 / 0.7 / 0.38 / 0 (HFX json; steady unset) | 0.6 / 0.9 / 0.9 / 0.5 / 0.6 |
| ETG_HeroDash | MatDark | 1.25 (MatLift 0.75 unchanged) | Ox 2.3, Bu 2.6, Mo 1.9, Fr 1.9 |
| ETG_HeroDash (all) | MatGlowPre / MatGlowC / MatSteady / GlowGain / GlowCap | 0 / 0 / 0 / 0.7 / 0.38 | 0.5 / 0.8 / 0.5 / 0.9 / 0.5 |
| ETG_HeroHold | MatDark | 0.62 | Ox 1.1, Bu 1.4, Mo 0.8, Fr 1.0 |
| ETG_HeroHold (all) | MatLift / MatGlowPre / MatGlowC / MatSteady / GlowGain / GlowCap | 0.62 / 0 / 0 / 0 / 0.7 / 0.38 | 0.9 / 0.5 / 0.8 / 0.5 / 0.9 / 0.5 |

The "before" floats are the values in the HFX json (etf_materials.json, patch_materials.json) that the t2002 build used. The per-floor K (Ox 1.1, Bu 1.15, Mo 1.0, Fr 1.3) still multiplies on top of these, unchanged. The measured before / after below is the reliable comparison.

## Measured before -> after (HFX renderer, same scene, per floor)
Test points: ice patch idle (t 1.0, life 4.0); landing mark at 0.1 s and 0.79 s of a 0.8 s flight; meteor at 0.30 and 0.57 s of 0.6 (r 35.2 px); dash r 7.2 px at 0.12 s of 0.25; hold r 9.6 px at 0.7 s of 1.0.

Ice patch (Frozen): dY 23.6 -> 34.0, dark 2.00 -> 2.55, bright 1.64 -> 1.93.

| Case | Floor | Before | After |
|---|---|---|---|
| TP_LandSnow t=0.1 s of 0.8 | oxpit | rimY 0 p90 0 body 0 dY 0.0 dark 1.00 bright 1.00 | rimY 17 p90 26 body 32 dY 24.8 dark 2.05 bright 0.85 |
| TP_LandSnow t=0.1 s of 0.8 | burning | rimY 0 p90 0 body 0 dY 0.0 dark 1.00 bright 1.00 | rimY 17 p90 28 body 35 dY 26.3 dark 2.18 bright 0.87 |
| TP_LandSnow t=0.1 s of 0.8 | mortar | rimY 0 p90 0 body 0 dY 0.0 dark 1.00 bright 1.00 | rimY 18 p90 27 body 32 dY 25.5 dark 1.87 bright 0.88 |
| TP_LandSnow t=0.1 s of 0.8 | frozen | rimY 0 p90 0 body 0 dY 0.0 dark 1.00 bright 1.00 | rimY 18 p90 28 body 34 dY 26.3 dark 2.28 bright 1.15 |
| TP_LandSnow t=0.79 s of 0.8 | oxpit | rimY 5 p90 7 body 15 dY 11.6 dark 1.38 bright 1.00 | rimY 5 p90 8 body 28 dY 21.8 dark 1.84 bright 0.98 |
| TP_LandSnow t=0.79 s of 0.8 | burning | rimY 4 p90 6 body 12 dY 9.5 dark 1.63 bright 1.05 | rimY 5 p90 8 body 27 dY 21.0 dark 1.93 bright 0.98 |
| TP_LandSnow t=0.79 s of 0.8 | mortar | rimY 7 p90 10 body 20 dY 15.9 dark 1.47 bright 1.00 | rimY 5 p90 9 body 27 dY 21.5 dark 1.76 bright 0.98 |
| TP_LandSnow t=0.79 s of 0.8 | frozen | rimY 6 p90 10 body 18 dY 14.7 dark 1.61 bright 1.39 | rimY 5 p90 9 body 30 dY 23.2 dark 2.05 bright 1.30 |
| PactMeteor t=0.30 s of 0.6 | oxpit | rimY 20 p90 27 body 33 dY 26.8 dark 1.75 bright 0.83 | rimY 31 p90 44 body 49 dY 41.3 dark 2.21 bright 0.73 |
| PactMeteor t=0.30 s of 0.6 | burning | rimY 15 p90 22 body 26 dY 21.3 dark 1.89 bright 0.85 | rimY 31 p90 47 body 51 dY 41.9 dark 2.22 bright 0.83 |
| PactMeteor t=0.30 s of 0.6 | mortar | rimY 27 p90 37 body 43 dY 36.5 dark 1.93 bright 0.80 | rimY 27 p90 37 body 43 dY 36.5 dark 1.93 bright 0.80 |
| PactMeteor t=0.30 s of 0.6 | frozen | rimY 26 p90 38 body 43 dY 35.6 dark 2.05 bright 0.98 | rimY 26 p90 38 body 43 dY 35.6 dark 2.05 bright 0.98 |
| PactMeteor t=0.57 s of 0.6 | oxpit | rimY 8 p90 25 body 19 dY 20.0 dark 1.60 bright 1.07 | rimY 13 p90 42 body 32 dY 32.6 dark 2.17 bright 1.10 |
| PactMeteor t=0.57 s of 0.6 | burning | rimY 9 p90 22 body 17 dY 17.8 dark 1.74 bright 1.23 | rimY 16 p90 45 body 34 dY 35.8 dark 2.18 bright 1.51 |
| PactMeteor t=0.57 s of 0.6 | mortar | rimY 14 p90 36 body 27 dY 29.3 dark 1.79 bright 0.85 | rimY 14 p90 36 body 27 dY 29.3 dark 1.79 bright 0.85 |
| PactMeteor t=0.57 s of 0.6 | frozen | rimY 11 p90 31 body 25 dY 26.0 dark 1.87 bright 1.26 | rimY 11 p90 31 body 25 dY 26.0 dark 1.87 bright 1.26 |
| HeroDash r7.2 | oxpit | rimY 15 p90 21 body 0 dY 17.4 dark 1.40 bright 1.30 | rimY 32 p90 48 body 0 dY 36.5 dark 2.07 bright 1.30 |
| HeroDash r7.2 | burning | rimY 12 p90 18 body 0 dY 14.1 dark 1.65 bright 1.27 | rimY 32 p90 53 body 0 dY 36.7 dark 2.19 bright 1.27 |
| HeroDash r7.2 | mortar | rimY 21 p90 29 body 0 dY 24.7 dark 1.49 bright 1.42 | rimY 33 p90 48 body 0 dY 38.6 dark 1.97 bright 1.42 |
| HeroDash r7.2 | frozen | rimY 18 p90 28 body 0 dY 21.1 dark 1.52 bright 1.30 | rimY 31 p90 52 body 0 dY 35.6 dark 2.03 bright 1.27 |
| HeroHold r9.6 | oxpit | rimY 14 p90 27 body 0 dY 18.6 dark 1.54 bright 1.31 | rimY 29 p90 67 body 0 dY 38.6 dark 2.61 bright 1.46 |
| HeroHold r9.6 | burning | rimY 11 p90 23 body 0 dY 14.8 dark 1.64 bright 1.28 | rimY 29 p90 71 body 0 dY 37.7 dark 2.37 bright 1.40 |
| HeroHold r9.6 | mortar | rimY 20 p90 37 body 0 dY 25.6 dark 1.69 bright 1.37 | rimY 27 p90 51 body 0 dY 35.0 dark 2.08 bright 1.53 |
| HeroHold r9.6 | frozen | rimY 17 p90 34 body 0 dY 21.7 dark 1.71 bright 1.49 | rimY 33 p90 81 body 0 dY 44.5 dark 2.99 bright 1.52 |

## Findings Hellord FX should know
1. **Landing mark was invisible at the start of the throw.** With `_InS` = the whole flight the mark was at 0 at t = 0.1 s (rimY 0, body 0 above) and only reached dY 10-16 at the end. `_InSFrac` 0.2 shows the full area after the first 20 % of the flight, so the player sees where it lands while there is still time to move.
2. **The hero dash and hold rings are tiny** (gameplay radius 0.45 and 0.6 u = 7.2 and 9.6 px, 44 and 101 px area). More size is not allowed (they must match the hitbox), so contrast was raised: body darkness per floor + lit steady rim. Hold on Frozen is the closest to the limit (dY 44.5 of 46, dark 2.99 of 3.4); a uniform value was CRISP on Mortar / Frozen, hence per floor.
3. **Meteor at commit (t = 0.57 of 0.6)** rimY is 13-16 on Ox / Bu. This is by design (the ring settles into a steady body at the commit); the readable wind-up is at 0.3 (rimY 31).
4. **Pure black core in the Snowball / Sack landing mark — FIXED t2003b (texture only).** HFX found the cause: the old `TP_Land` has a flat R 0.62 core, and R × t2003 `_MatDark` × `_K` saturates `mDark` at 1, so the floor renders black. `TP_Land.png` is now v2 (max R 0.34, soft bowl). `TP_Shadow.png` is the old texture, and the TP_Shadow material's `mattex` points at it, so the travelling shadow is unchanged. Full write-up: `Art/fx_thrown_t1998/WIRE_NOTES.md` section "Landing-mark black core". Ceilings (mDark ≤ 0.75): Frozen 1.7, Ox 2.0, Burning 1.9, Mortar 2.2. After the swap the Ox Pit mark was a bit faint, so Ox `_MatDark` was raised 1.5 → 1.9. A Frozen / Ox Pit / Mortar frame grab in the Linux player showed no black core.
5. **TP_Shadow** (travelling shadow, r 6-7 px) is unchanged (`_MatDark` 0.9, and it now uses the archived v1 `TP_Land` pixels via `TP_Shadow.png`). A tuning pass showed it only reaches dY 13-16 at 0.9 and the in-game overrides did not make it read better, so it is left as HFX made it.
6. **Frozen ice patch**: only Frozen was changed (the patch is faint on the other floors by the same measure but VH did not flag it). Body dY 34 reads clearly in the clip.

## Not measured in the game
The HFX numbers above come from HFX's own renderer. The game port was checked by eye on the clips (`Docs/previews/t2003_*.mp4`), not by pixel metrics, except the black-pixel count in finding 4.
