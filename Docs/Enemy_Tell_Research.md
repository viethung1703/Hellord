# Enemy attack tells: research and options (t1970)

> **Status (t1971, 2026-12-02 UTC+7): the code tells below are REJECTED and REMOVED.** VH called options A-D fake. `HellordEnemyTell1970.cs` and `enemyTell1970` are gone; the game is back to the t1967 stop timing. The tell is now the Hellord Art PixelLab attack rows (batch 1: Imp shoot, Imp lunge, Ghoul grab, Ghoul spit, Brute plant+slam), wired data-driven in t1971. See `Docs/Enemy_Attack_Rows_t1971.md`. Sections 3-5 are kept as history only.

VH (pt1970u): "when enemies approach and try to attack they stop a bit, is that suppose to tell player it will attack, make them look clearer, please research for it".

Yes. That stop is the wind-up (tell) before a lunge, cleave, fan or arrow (0.4-0.8 s, at least `minTellS1967` 0.5 s while the redo is on). Until now the tell was the stop, a slow body tint toward orange and a faint floor decal for some attacks. On busy floors that is easy to miss. This doc covers how other games make the same moment readable, and four code-only options now in the game behind `HellordTuning.enemyTell1970`.

## 1. Research

### Enter the Gungeon
- Bullet Kin swell their gun just before a shot, which is a body/weapon tell with no UI ([Bullet Kin gallery](https://enterthegungeon.wiki.gg/wiki/Bullet_Kin/Gallery); [Bullet Kin](https://enterthegungeon.wiki.gg/wiki/Bullet_Kin)). Veterans fire a committed four-shot volley with 62 % lead ([Veteran Bullet Kin](https://enterthegungeon.wiki.gg/wiki/Veteran_Bullet_Kin); [Leading Shots](https://enterthegungeon.wiki.gg/wiki/Leading_Shots)).
- Sniper Shells track you with a red laser sight, then lock and fire along it ([Sniper Shell](https://enterthegungeon.wiki.gg/wiki/Sniper_Shell)). Hellord's Archer / Ice Sniper already work this way.
- Gun Nuts pause before their burst, with eyes and sword glowing red: a pause plus a contrast glow ([Gun Nut](https://enterthegungeon.fandom.com/wiki/Gun_Nut)). AK Bullet Kin fire 8-shot bursts, then reload, which is a readable safe window.
- Lesson: the tell lives on the body (swell, glow, pause). Lasers are kept for long-range snipes.

### Hades
- Players and a 2025 thesis both describe the same language: enemies stop in a wind-up pose and ramp toward white or pink just before the hit. "More white means more imminent", so a player who notices late still sees the brightest part ([r/HadesTheGame](https://www.reddit.com/r/HadesTheGame/comments/1h4266e/to_me_in_hades_1_it_is_quite_difficult_to_read/); [Theseus thesis, Readability... Case Study of Hades](http://theseus.fi/handle/10024/900621)).
- The thesis measured telegraph windows at a median of 800 ms (IQR 525-900). It notes players often register a cue only in its last 200-300 ms, which is why the brightness peak matters.
- Ground indicators are used for lobbed or area attacks, such as the Bother's red landing marker shown from the moment it fires ([teemo.dev Hades enemy reference](https://teemo.dev/game-design/hades/systems/enemies-and-bosses-reference/)).

### Nuclear Throne
- Snipers show a laser sight and play a loud sound before firing. Laser Crystals glow red, play a sound and show particles where they aim ([r/NuclearThrone guide](https://www.reddit.com/r/NuclearThrone/comments/3wfh2t/a_textheavy_contribution_to_helping_new_players/); [IDNTG areas](https://idntg.com/areas/main)).
- Players report that laser tells stop working in crowds or when there are many lasers ([r/NuclearThrone deaths](https://www.reddit.com/r/NuclearThrone/comments/37u8ui/protocol_of_my_last_30_deaths/)).
- Vlambeer's feel notes: sound first, big readable projectiles, a white first frame on hit ([RPS interview with J. W. Nijman](https://web.archive.org/web/20151210182646/http:/www.rockpapershotgun.com/2013/10/21/interview-jan-willem-nijman-on-nuclear-thrones-feel/)).

### Survivors-likes (Brotato, Halls of Torment, Death Must Die)
- Brotato: a Charger stops for a 0.4 s wind-up, and the dash direction is locked at its start, so sidestepping works. Spitters fire 0.8 s into a 1 s attack animation. Slashes and pillars only hurt from 0.48 s, and "the half-second before each window is the telegraph" ([teemo.dev Brotato enemy behaviour](https://teemo.dev/game-design/brotato/systems/enemy-behaviour-and-attacks/); [Charger](https://brotato.unpacked.wiki/enemies/charger/)).
- Halls of Torment uses warning circles on the ground for big attacks, and players complain when newer attacks lack them ([GameQ Steam review digest](https://gameq.co/game/halls-of-torment)).
- Death Must Die uses animated wind-ups, for example the Wraith dash (style notes: [Glimmerfall visual study](https://github.com/ArtemChikolaev/Glimmerfall/blob/main/docs/research/notes/visual_style_study.md)).
- Lesson: in horde games, the stop plus a short, fixed wind-up is the main tell. The body has to change enough to be seen among 30 other bodies.

### Diablo IV / Path of Exile 2
- Blizzard tunes attack tells, payload and timing through playtests. VFX must read in every zone and lighting condition, with loud effects kept for high-threat attacks ([PlayStation Blog, D4 world bosses](https://blog.playstation.com/2023/03/15/how-blizzard-crafts-diablo-ivs-menacing-world-bosses-beta-details); [D4 quarterly update Dec 2021](https://news.blizzard.com/en-us/article/23746639/diablo-iv-quarterly-updatedecember-2021); [IGN interview summary](https://www.wowhead.com/diablo-4/news/diablo-iv-ign-interview-combat-design-and-visuals-information-versus-immersion-329803)).
- GGG: monsters "need to pose a threat and you need to be able to see what they're doing and react". GGG improved unclear telegraphs and disabled modifiers whose telegraphs were not clear enough ([PoE2 dev insights](https://www.youtube.com/watch?v=YiFLwjFI4S4); [PoE2 EA patch notes](https://www.pathofexile.com/forum/view-thread/3642235/filter-account-type/staff)). Big unblockable moves get an "ominous red glow" ([PC Gamer](https://www.pcgamer.com/games/rpg/path-of-exile-2s-developers-ended-up-reworking-the-entire-games-combat-around-a-new-control-scheme-because-of-a-single-class/)).

### General principles
- **Anticipation.** Anticipation time = reaction time (~0.25 s) + time for the player's response + a difficulty buffer. A 0.5 s dash wind-up is "just enough" ([GDKeys, Anatomy of an Attack](https://gdkeys.com/keys-to-combat-design-1-anatomy-of-an-attack/)). Light attacks need 0.3-0.6 s and heavy ones 1-1.5 s; never go past ~2 s ([AI Game Dev, telegraphed attacks](https://aigamedev.ai/tutorials/telegraphed-attacks-in-games/); [Game Developer, Enemy Attacks and Telegraphing](https://www.gamedeveloper.com/design/enemy-attacks-and-telegraphing)). Hellord's 0.4-0.8 s sits in that range.
- **Contrast flash.** Flash the body, or an icon above it, in one colour kept only for danger. Peak brightness, white, belongs at the strike frame (Hades ramp; [AI Game Dev](https://aigamedev.ai/tutorials/telegraphed-attacks-in-games/)). A short 0.25-0.33 s sparkle gives exact timing ([r/gamedesign](https://www.reddit.com/r/gamedesign/comments/1cgrzpa/how_can_i_avoid_overtelegraphing_attacks/)).
- **Shape and scale.** Draw the ground warning from the same numbers as the hitbox, and fill it like a clock. Give it a dark edge so it reads on red clay or snow, and keep the fill a thin wash ([cobomakesgames, Telegraphed attacks](https://cobomakesgames.com/blog/telegraphing-attacks/)).
- **Colour coding.** Red = will hurt, dodge. Don't rely on colour alone; add a shape or a sparkle ([cobomakesgames](https://cobomakesgames.com/blog/telegraphing-attacks/)).
- **Sound.** Snipers and crystals in Nuclear Throne are heard before they are seen. A cue at tell start covers off-screen and crowd cases.
- **Overlap.** When several tells overlap, readability drops sharply. Stagger them by 150-250 ms (Hades thesis). Hellord already caps this with tokens (one sniper per room) and the bullet budget.

## 2. Hellord constraints → what a tell can be made of
Most enemy sheets are walk + death only, so every tell is code:
- **Body:** a stepped red flash and a white snap at the strike. These are 4 + 2 shared Horde Uber materials (`_FlashAmount` / `_FlashColor`), so sprites still batch and the existing hit flash still overrides. Also a crouch (squash) then stretch, and a 1 px tremble.
- **Ground:** a lane, cone or wedge drawn with the existing Z37 decals (low-res world, point-filtered, so pixel-perfect). Sizes come from the live tuning numbers: lunge `impLungeDistU49` + radius by the body width; Imp shot / Ghoul spit range and bullet size; Brute step to `b49`, cleave `bruteCleaveHalfDeg49`/`bruteCleaveU49` × `enemyAreaMul49b`, and the arc `bruteArcDeg1967`/`bruteArcDecalU1967`; Gunner fan `gunFanN1967`×`gunFanDeg1967`, reach `gunFanConeU1967`; the Archer / Ice Sniper locked laser. Each shape has a 1 px red edge (e43b44) and a thin fill (a22633, or f77622 for fans).
- **Marks:** a 1 px red outline (4 offset solid copies), a 4×10 px '!' (white core, 181425 outline) above the head, and a 5×5 white/yellow muzzle glint in the last 0.12 s. All Endesga 32 colours, all snapped to the 16 PPU grid.
- **Audio (not made yet, for Hellord Sound later):** `enemy_tell_melee` (short throat growl, 0.3 s), `enemy_tell_gun` (dry click / cock, 0.15 s), `enemy_tell_heavy` (Brute ground-scrape and inhale, 0.5 s), `enemy_tell_snipe` (rising whine, as long as the laser). Today the tells reuse `curse_rune_arm` / `oxhead_horn_windup` in a few places only.

## 3. Options (live now)
`HellordTuning.enemyTell1970` (enum `EnemyTell1970`). Test menu > ENEMIES > "Attack tell: …" cycles it for the session.

| Value | What you see |
|---|---|
| `Current` | Old look: stop + slow orange tint (+ the existing faint decals). |
| `A_FlashCrouch` | Body tell: red flash steps up over the tell, crouches ~22 %, trembles 1 px in the last 40 %, white snap in the last 0.08 s, stretch on release. |
| `B_FlashLane` | A + the attack's real area on the floor, filling from the enemy to the far end like a clock (lane / cone / wedge, red edge). |
| `C_OutlineMark` | No body change: 1 px red outline pulsing at 8 Hz (solid in the last quarter) + '!' over the head (2 px pop) + muzzle glint at the strike. |
| `D_Combo` (default) | A + B + '!' + glint: body flash and crouch, filling lane, '!' and glint. |

Tunables: `tellRedMax1970` 0.6, `tellWhiteS1970` 0.08, `tellCrouch1970` 0.22, `tellStretch1970` 0.2 / `tellStretchS1970` 0.12, `tellShakeFrom1970` 0.6, `tellLaneFill1970` 0.45 / `tellLaneEdge1970` 0.85, `tellOutlineHz1970` 8, `tellBangPopS1970` 0.1, `tellGlintS1970` 0.12.

Timing is unchanged: every option rides the existing tell timers, so no attack got faster or slower.

## 4. Captures (real game, 60 fps, 1920x1080)
Captured with the Nov 25 Linux player + fresh code (the Editor licence is still expired). Setup: floor 2, Imp (lunge), Brute (step + cleave / arc), Imp Gunner (fan) and Archer spawned around the hero, same seed for each option.
- `Docs/previews/t1970_tells_side_by_side_1080p.mp4`: all 5 side by side, 640x540 tiles at native pixels.
- `Docs/previews/t1970_tell_0_Current.mp4`, `t1970_tell_1_A_FlashCrouch.mp4`, `t1970_tell_2_B_FlashLane.mp4`, `t1970_tell_3_C_OutlineMark.mp4`, `t1970_tell_4_D_Combo.mp4`: full 1080p frames.

## 5. Recommendation and notes
- **Default D.** The body flash/crouch catches the eye in a crowd (Gungeon, Hades, Brotato all tell on the body). The filling lane answers "where and when" (Hades / Mytheria). The '!' and glint give the exact moment even on red floors. If D feels busy in big rooms, fall back to A (body only), then B.
- **Red floors.** On the red Burning / Ox Pit floors the red flash and fill blend in more. The white snap, '!' and 1 px edges still read. A later pass could use the white ramp (Hades style) on red themes.
- **Stacking.** B and D draw on top of the existing faint decals, so the Brute cleave wedge looks doubled. If VH picks B or D, the old decals could be turned down in a follow-up.
- **Not verified in the Editor** (licence). No audio yet (see the list above).
