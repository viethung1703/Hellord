# Unique Attacks Options (t1995)

2026-12-03, Asia/Saigon (UTC+7). Options only — nothing is built, nothing is pushed. VH leads design; pick per case (or mix inside a case) and we build after that.

Pushed Dec 3 (`e99ebf2`) already gave the nine demons their own bodies and attack rows. The leftover problem is gameplay: a few still share the same move underneath the new art.

## Locked constraints

- **Gungeon-feel** (on by default): bullet budget 32, fire rate ×1.2, bullets slower, tells at least **0.65 s** with the frame before the strike held.
- **Gungeon roll:** 4 u, invulnerable for the first 0.35 s, no cooldown. Every pattern below must be escapable with one roll once the tell or the projectile is readable.
- **Floor tells off.** The attack animation is the tell. The **aim line** and the **spawn marker** stay. Options should not need a new floor lane, disc, cone or ring to read. A small landing glint on a flying lob is a projectile tell, not an enemy warning — still, the move should also read from the body and the projectile if that glint is off.
- Readable, no strobing. One sniper shot at a time already (shared token).

## What's shared today

| Case | Who | What's the same | What's already unique |
|---|---|---|---|
| 1 | Snowball Imp, Sack Lobber, Ember Spitter's 35% grenade | One `Lob49`: 0.8 s arc, lead aim, r 2 u (Ember r 1.8 u × 2), generic disc projectile. Only the leftover patch differs (ice / rice / lava). | Body + throw rows P / R for Snowball and Sack. Ember's **pearls** (the usual 65%) are already unique (row K). Ember grenade has **no row** and no wind-up. Sack was designed to aim at the next pestle, but it aims at the hero like the others. |
| 2 | Ice Sniper, Archer | Aim line, track then lock, one fast pierce shot. | Own bodies and aim/shot rows (H / G). Timing already differs a little: Archer 0.8 s tell, track 0.5 s, 26 u/s (×0.85 → 22.1). Ice Sniper 1.0 s, track 0.6 s, 28 u/s (×0.85 → 23.8), 2 chill. They share the sniper token. |
| 3 | Frost Imp, Bomber | Both still do the **base Imp lunge** (3 u range, 2.5 u travel) as a second move, on walk frames, no row. | Frost Imp inflate/burst (row Q, ~every 4 s). Bomber fuse (row S once as the fuse lights, then a 1.0 s walk-in blast + t1967 blast line). |
| 4 | Frost / Bomber **Ghoul, Brute, Splitter** | Recoloured copies of the same silhouette, same grab / cleave / split. Frost (v37=1) can roll on Imp, Ghoul, Brute and Splitter; they all also puff the Imp mist burst. Bomber (v37=2) rolls on Imp and Ghoul only. | Frost **Imp** and Bomber **Imp** already have their own v2 art. **Frost Brute** (the k49 kit) already has its own body and ice-dash + slam — a frost-recolour regular Brute would sit next to it. |

Hook Thrower / Rope Hauler also use a short aim line, but the hook **pulls**, so that is already a different move. Left out of this pass.

---

## 1. Shared lob (Snowball, Sack, Ember grenade)

The problem is the **same arc, radius, flight and generic disc**, not just the leftover colour. Ember's pearls can stay; this is only about the 35% grenade (and giving Snowball and Sack moves that no longer clone each other).

Mortars today are **fixed pit props** that pound in place. There is no live "next pestle will slam here" point aimed at the hero, so any "aim at the pestle" option has to use the pit itself, or sit on the beat, until pestles become a seeking slam.

### 1A. Snowball owns the lob; Sack sits then bursts; drop the Ember grenade — **recommended**

- **Snowball:** keeps the 0.8 s lead-aimed lob (this is its identity), but the projectile is a real packed snowball that **shatters into 3 short sliding chill shards** on landing. Ice patch stays.
- **Sack:** same throw row, but the sack **lands, sits at least 0.65 s, then bursts a short rice fan** (3–5 grains). On Mortar, sit until the next accent beat if one is running; if a pit is in the room, prefer landing on or next to that pit.
- **Ember:** **drop the 35% grenade.** Pearls (row K) are already unique. The grenade is a leftover with no art row.
- **Reference:** Isaac IPECAC / Gish (land, then something else happens) + Gungeon Grenat (the throw is the event) + Gungeon Nitra (positioning, not another clone lob). Ember follows "don't give a unique shooter a leftover second move."
- **Read / dodge:** Snowball — watch the ball, roll out of the landing, then step off the three sliding shards (they are slow, budget +3). Sack — the bag on the floor is the tell; roll as it bursts or walk out during the sit. Ember — same as today's pearls (orbit, then launch; killing it cancels the orbit).
- **Art:** reuse P `snowball_lob` and R `sack_throw`. Need a snowball projectile, a sack projectile, and small shard / rice grains (tinted bullets can ship first). Ember: no new row.
- **Code:** medium. New on-land shatter and sit-then-fan; delete the Ember grenade roll. Pestle-as-pit aim is a small add if we want it in the same pass.

### 1B. Three different flights: roll, airburst, bounce

- **Snowball:** no high lob. Throws a **rolling snowball** that travels along the floor in a line, shedding 1–2 chill flakes, then pops. Like a curling stone.
- **Sack:** thrown up, **bursts at the peak**, and 4–5 rice grains fall in a small column (an airburst, not a floor disc of the same radius).
- **Ember grenade:** two **bouncing embers** (one bounce, then lava). No identical 0.8 s lead-aimed disc.
- **Reference:** D2 Frozen Orb (travel and shed); mortar airburst; Gungeon King Bullat / bouncing shots.
- **Read / dodge:** Snowball — the rolling ball is the lane; sidestep or roll through after it passes. Sack — look up, then step out of the falling column (flight still ≥ 0.65 s). Ember — track the bounce, roll the last hop. All three read from the projectile. Budget: keep flakes / grains to 5 or fewer.
- **Art:** reuse P and R as the throw. Ember needs a **new grenade/spit row** (K is a gather for pearls, and the grenade currently has no wind-up). New projectile silhouettes matter here.
- **Code:** medium–high (roll, airburst, bounce are three new movers).

### 1C. Sack as the Mortar teacher (v0.2 design, honestly scoped)

- **Snowball:** same as 1A (classic lob + real snowball + shatter). It keeps the grenade identity.
- **Sack:** on Mortar, aims at a **nearby pestle pit** (the fixed pound), or sits on the **next accent beat** at the hero's lead point if no pit is close. The bag sits, then bursts. This is the v0.2 "teaches the beat" idea, without pretending pestles already seek the hero.
- **Ember:** drop the grenade, pearls only (same as 1A).
- **Reference:** Hellord v0.2 Sack write-up; Gungeon rooms that teach a hazard by pointing at it.
- **Read / dodge:** if a pit is the target, the sack flying at the pit is the lesson — don't stand on it. If it's a beat sit, the bag is the metronome; roll on the burst. Snowball still dodged as a lob.
- **Art:** same as 1A. No new rows.
- **Code:** medium, plus a small pit / beat query. A later pass can retarget if pestles become a seeking slam.

### 1D. Biggest split: slide, scatter, geyser

- **Snowball:** lands, then **slides 3 u toward the hero** and pops (landing and a short chase).
- **Sack:** **two smaller sacks** to offset points, shorter flight, each sits briefly then pops (scatter, not one disc).
- **Ember:** no lob. On the 35% roll, it **plants a cinder** at the hero's feet (or just ahead). The cinder visibly heats for ≥ 0.65 s, then a lava bubble pops. Reuse gather row K as the cough, or ask HA for a short plant row.
- **Reference:** Isaac Gish (tar that keeps moving); Wizbang (a delayed projection near you, then a burst); PoE frost bomb / mortar.
- **Read / dodge:** Snowball — roll the landing, then don't stay in the slide path. Sack — two bags, walk the gap. Ember — a glowing cinder is the tell; roll before it pops. The geyser must be a visible object, not a floor disc.
- **Art:** P and R reused; Ember maybe a new plant row. Projectiles for all three.
- **Code:** medium–high. Ember's geyser is new state, not a `Lob49` tweak.

---

## 2. Ice Sniper and Archer (aim-line-then-fast-shot)

They can both keep an **aim line**. The shot after the lock has to play differently. They already share the one-at-a-time sniper token, which protects the bullet budget.

### 2A. Ice Sniper is the Professional (flak shard) — **recommended**

- **Archer:** stays the clean pierce arrow (Gungeon's Sniper Shell). Red / bone aim line, one fast shot, sidestep or roll off the line.
- **Ice Sniper:** same aim-and-lock, ice-blue line, but the shard **bursts into a small ring of 6 slow chill flakes** when it hits a wall or the hero (Gungeon's Professional: green laser, flak that shatnel-bursts on impact).
- **Reference:** [Sniper Shell](https://enterthegungeon.wiki.gg/wiki/Sniper_Shell) vs [Professional](https://enterthegungeon.wiki.gg/wiki/Professional). Players already read "different laser, different payload."
- **Read / dodge:** roll off the line as now. After a near miss, don't stand next to the wall it hits — the flakes are slow and the token means only one burst at a time. Budget +6 only on impact, not on every frame.
- **Art:** reuse H `sniper_aim` and G `shot`. Need a readable shard (already bigger after t1975) and 6 small flake bullets. No new rows. Optional: a slightly colder, thicker line so the two lasers split at a glance.
- **Code:** small–medium (on-hit ring, already have `Ring49`).

### 2B. Trace vs volley

- **Archer:** after the lock, a **2-arrow volley** along the same line (second arrow ~0.2 s later, slightly slower). The v0.2 "3-volley when an Elite is near" can stay as a late-floor extra.
- **Ice Sniper:** one shard, and a short **lingering chill streak** along the path (3 small ice motes, not a floor decal) so walking back onto the line still hurts for about 0.5 s.
- **Reference:** Veteran-style follow-up shot; D2 Bone Spear / firewall, done with motes instead of a floor tell.
- **Read / dodge:** Archer — leave the line and stay off it for the second arrow. Ice Sniper — roll off, and don't step back in until the motes die. Careful: the motes must look like bullets, or this will feel like a banned floor warning.
- **Art:** reuse H and G. Mote sprites (or tinted flakes).
- **Code:** medium.

### 2C. Ice line eruption (biggest identity split)

- **Archer:** keeps the fast pierce arrow.
- **Ice Sniper:** the aim line still tracks and locks, but **no bullet**. Ice spikes pop along the line, front to back, over about 0.4 s (first spike after the lock).
- **Reference:** D2 Glacial Spike / Frozen Orb family; PoE ice cascade; Isaac Brimstone is the "line is the attack," but slower and in spikes so the roll can beat it.
- **Read / dodge:** start the roll as the first spike rises, or step off before the lock. The line is the whole attack, so it must hold a clear locked pose (≥ 0.65 s total, already 1.0 s).
- **Art:** reuse H. Needs a small icicle / spike sprite that rises (vertical, not a floor crack). No new aim row.
- **Code:** medium. New "beads along a segment" spawner.

### 2D. Fast thin vs slow fat

- **Archer:** stays the fast thin arrow.
- **Ice Sniper:** after lock, a **slow, fat frost bolt** (about 8–10 u/s) travels the line and may split into 3 shards at the end or on a wall. Longer to react, heavier punish, more chill.
- **Reference:** contrast of Gungeon sniper vs a heavy mage bolt (D2 Frozen Orb / Bone Spirit, without homing — homing plus an aim line is unfair).
- **Read / dodge:** the bolt is obvious; walk or roll aside. Less "sniper," more "heavy rifle."
- **Art:** reuse H. A large bolt sprite (the t1975 readable-shot path already exists).
- **Code:** small.

---

## 3. Frost Imp and Bomber still lunging

The lunge is the **base Imp's** close move (row B on the Imp sheet). Frost Imp and Bomber have no lunge row, so they slide in on walk frames. Their own attacks (burst, fuse) already say who they are.

### 3A. Remove the borrowed lunge; burst and fuse are enough — **recommended**

- **Frost Imp:** only inflates and bursts (row Q). When close, the burst can simply come up sooner (shorter cooldown), still with the 0.65 s inflate.
- **Bomber:** only walks in, lights the fuse (row S), and blasts (plus the existing blast line). No lunge. This is already how Gungeon Pinhead / Nitra work: the body *is* the bomb.
- **Reference:** Gungeon [Pinhead](https://enterthegungeon.wiki.gg/wiki/Pinhead) and [Nitra](https://enterthegungeon.wiki.gg/wiki/Nitra) — close range starts the fuse / leap-explode, they don't also do a Bullet Kin poke.
- **Read / dodge:** Frost Imp — back up or roll as it swells (the inflate *is* the tell). Bomber — leave the blast radius during the 1.0 s fuse; if you kill it first, the line still runs **away** from you (already wired). Fuse is a little short of the 0.65 s floor if you only count post-row burn; we should hold a beat so the total lit time is at least 0.65 s after the flare (assumed for now if you pick this).
- **Art:** reuse Q and S. No new rows.
- **Code:** small (skip `ThinkLunge49` for v37 1 and 2; optional closer burst cooldown; optional fuse-time floor).

### 3B. Unique close moves: ice slide and plant-and-hop

- **Frost Imp:** a short **ice slide** (about 3 u, no slam) instead of the lunge. Not the Frost Brute's 6 u dash + slam.
- **Bomber:** **plants the bomb and hops back**, leaving a ticking bomb. The body is no longer the bomb (closer to Isaac Wrath).
- **Reference:** a mini Frost Brute caution — keep it clearly shorter; Isaac Wrath / bomb-placers.
- **Read / dodge:** slide has a plant pose ≥ 0.65 s, then a short travel — roll sideways, not back. Bomber — the dropped bomb is the tell; roll out, and you can even kill the Bomber safely once it has hopped.
- **Art:** **new rows** for both (slide, drop, hop). Existing Q / S don't cover this.
- **Code:** medium–high, and it changes what the Bomber *is*.

### 3C. Close-range shard cough; fuse just starts earlier

- **Frost Imp:** at lunge range it **coughs a tight 3-shard spread** (no body travel). Mid-range still uses the inflate burst.
- **Bomber:** no new move — lighting the fuse is the close answer (trigger is already 2.6 u). Just remove the lunge.
- **Reference:** Gungeon Shotgun Kin at very short range; Pinhead's "too close → detonate."
- **Read / dodge:** shards are slow and few; sidestep the cone. Bomber as in 3A.
- **Art:** Frost Imp likely needs a short cough row (Q is a full inflate). Bomber: none.
- **Code:** small–medium.

### 3D. Spike aura and fuse-leap

- **Frost Imp:** the inflate becomes a **1.5 u spike-reach** (contact during the swell, then the mist puff). It never travels. Row Q already inflates — this is a hitbox change plus a clearer spike pose.
- **Bomber:** close range does a **Pinhead leap** into the blast (the missing "lunge" becomes the detonation).
- **Reference:** Gungeon Pinhead leap; the Frost Imp's own spiked silhouette.
- **Read / dodge:** stay outside the swelling spikes, or roll through on the puff. Bomber leap needs a clear crouch ≥ 0.65 s; roll away, not under it.
- **Art:** Q can be reused if the spikes already read; Bomber needs a **leap row**.
- **Code:** medium.

Split children should keep their lunge — that *is* their move.

---

## 4. Frost / Bomber Ghoul, Brute and Splitter (still recolours) — a question

VH's rule was: each demon should have its own art and a unique attack, so the player can tell which is which. These leftover floor variants break that rule. They are not the unique Frost Imp, Bomber Imp, or Frost Brute kit.

**What's actually in the game today (not only the v0.2 table):**

- Frost variant: blue recolour, +25% HP, slightly slower, contact chill. On **Imp, Ghoul, Brute and Splitter**. Every frost variant also puffs the **Imp mist burst**, so a Frost Ghoul grabs *and* inflates like the Frost Imp.
- Bomber variant: fire recolour, fuse + blast line, on **Imp and Ghoul** only. A Bomber Ghoul still grabs and spits.
- The v0.2 "ice slick trail + death ice patch" is **not** what the code does (it's mist + contact slow).
- A frost-recolour **Brute** can spawn in the same Frozen rooms as the unique **Frost Brute** (own art, ice-dash + slam). That is the most confusing pair.

### 4A. Keep as cheap floor spice, but stop frost-recolouring the Brute

- Leave frost / bomber on Ghoul (and frost on Splitter if you still want it). Drop frost-recolour **Brute** so it never stands next to the real Frost Brute.
- Optionally stop running the Imp mist burst on non-Imp frost variants, so a Frost Ghoul only grabs (plus contact chill).
- **Reference:** Gungeon's Bandana / Veteran Bullet Kin — same silhouette, a modifier, not a new species. Weak against your "own art" rule, but cheap.
- **Art:** none. **Code:** small.

### 4B. Drop them. Only the unique Frost Imp and Bomber Imp exist — **recommended**

- No frost or bomber rolls on Ghoul, Brute or Splitter. Frozen still has Frost Imp, Snowball, Ice Sniper, Frost Brute and Frost Caster. Burning still has Bomber Imp, Ember, Flame Wraith, Fire Wheel and Gunner.
- Honours "each demon has their own art and unique attack" with no new HA work.
- **Art:** none. **Code:** small (stop applying v37 to those types; keep test-menu spawns if you want to look at old recolours).

### 4C. Full unique bodies and attacks (HA pass)

- Ask HA for Frost Ghoul, Frost Splitter, and a Bomber Ghoul (skip a frost-recolour Brute; we already have Frost Brute). Each needs walk, death, and at least one attack row, plus a unique move (for example: Frost Ghoul ice-breath instead of bile; Frost Splitter children shatter into a few shards; Bomber Ghoul is a bloated fuse-ghoul that does not grab).
- **Reference:** how Gungeon gives Professionals and Veteran Shotgun Kin their own silhouette beats, not a tint.
- **Art:** a new HA batch (the last nine-demon pass was about 127 credits). **Code:** medium, after the art.
- Only worth it if you want those roles in the roster as real demons.

### 4D. They're modifiers, not new demons: a clear accessory, same body

- Keep the base Ghoul / Brute / Splitter art. Add a readable **ice crust or bomb pack** (a small overlay), not a full recolour pretending to be a new species. Attacks stay as modifiers (chill on hit, fuse on the Ghoul). Still drop frost-recolour Brute, for the same reason as 4A.
- **Reference:** Gungeon Bandana Bullet Kin (one clear accessory on the same body).
- **Read:** "chilly Ghoul" / "Ghoul with a bomb," not "a new demon."
- **Art:** small overlay from HA, or a code-tinted accessory if we can keep it readable on Burning and Frozen. **Code:** small–medium.

---

## Suggested pick

**1A, 2A, 3A, 4B.**

That's the smallest honest pass: Snowball keeps the lob and finally looks like a snowball; Sack's bag sits then bursts (and can favour a Mortar pit); Ember stops cloning the lob; Ice Sniper is the flak Professional; Frost Imp and Bomber stop stealing the Imp lunge; leftover recolours come off Ghoul / Brute / Splitter.

If you still want frost Ghouls in the mix without fake unique demons, swap 4B for **4D**. If you want Sack to be the beat teacher first, swap 1A for **1C**. If you want Ice Sniper to feel like a different *kind* of attack, not a sniper variant, take **2C**.

Reply with a line like `1A, 2A, 3A, 4B`, or mix inside a case (for example Snowball from 1A, Sack from 1C, Ember from 1A).
