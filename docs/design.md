# Apprenticeship (working title): design

A standalone Meitou code mod: squadmates teach each other the trades, and named masters out in the world sell lessons. Needs no other
mod. Drafted 2026-12-14 in the TWR repo, moved here with the rules (`Apprenticeship/TeachingRules.cs`) and their tests
(`Apprenticeship.Tests/TeachingRulesTests.cs`). What is built is in [apprenticeship.md](apprenticeship.md).

## Work Bars (read 2026-12-14: v0.1.1, commit 7f5aca7)
- **No API for other mods.** Every type is public, but there is no registration hook, event or published state: `WorkBarsSystem` is
  built inside its entry and keeps its bars private (`ShownBars`).
- **Who is working comes from the engine, not Work Bars**: `CharacterCold.Operating` (did machine work this tick) and `OperateSite`
  (the building's id), both public engine state. Apprenticeship reads them directly, so it needs no link to Work Bars at all for that.
- **Its bar is the engine's single `CharacterCold.ModTaskBar` slot**, set for every worker each tick at `SystemAnchor.End`. A mark of ours on
  that bar would be overwritten next tick, and our own bar would fight its bar. To show lessons there we'd need from Work Bars (the user
  approves any PR or note to Beep first):
  1. a caption hook other mods can register, e.g. a static `WorkBarsApi.AddCaption(Func<World, CharacterId, string?>)` whose text it appends
     to the bar (our "taught by Hollin, x1.7"); or
  2. at least a public static "which characters have a Work Bars bar this tick" so we can leave them alone and show our own mark elsewhere.
- Until then: lessons show as notices and log lines (phase 3), not on the bar.

## NEEDS THE USER'S ANSWER (asked 2026-12-14; don't decide these without them)
1. **Masters: new named characters, or vanilla shopkeepers promoted?** Recommended: new named characters standing in existing shops
   and bars.
2. **Paying a master: dialogue, or a button on the character?** Dialogue is vanilla's way; a button needs Meitou character actions
   (not confirmed to exist).
3. **Which town for each trade's master** (lore checked on kenshi.wiki before proposing).
4. **The mod's name** ("Apprenticeship" is a working title).
5. **The numbers** (boost x1.5 to x2, stops 10 below, 15 m range): fine to start, or change?
6. ~~Part 2 overlaps Mentors Port: drop the masters, make them different, or Part 1 only?~~ **Answered 2026-12-14: (b)**, a few
   named masters for the top levels, above Mentors Port, in remote places. Part 2 below is rewritten to the owner's shape.
7. ~~Part 2's open questions~~ **Answered 2026-12-14** (below, "Part 2: answers").
8. ~~Which masters~~ **Answered 2026-12-14:** all five, A to E as drafted; E at Last Stand in the Spider Plains (not the Stobe's
   Gamble alternative).
9. ~~"Settle down" after the last lesson~~ **Answered 2026-12-14:** the master settles in the student's base if possible (Fiefdom),
   otherwise somewhere that makes sense for them. Below, "Part 2: settling down".
10. ~~A settled master joins the player's faction?~~ **Answered 2026-12-14: no** (an instant level-100 character on your side is
   overpowered). So no `FiefdomApi.Lend`. Open instead (question 12): a master as a **neighbour** in a Fiefdom town, keeping their own
   faction?
11. ~~Where each master settles~~ **Answered 2026-12-14:** the places in the drafts, as proposed.
12. **A master as a neighbour in your Fiefdom town** (below, "Part 2: settling down"): wanted, or only their own places?

The owner's Part 2 shape settles 1 (new named characters) and 3 (remote places, not towns' trades); 2 (how a student pays) is still
open.

## What Meitou already gives us (read from the 0.27.0 DLLs, 2026-12-14)
- `Meitou.Simulation.Bodies.IExperienceFilter : ITickSystem` (Meitou **0.22.2**+): `float Gain(World, in ExperienceGain)`, or
  override `Adjust` to change the cap too. Every skill gain passes through it before it lands.
- `ExperienceGain(Tick, Character, Skill, Amount, Source) { Level, Cap = 101 }`. A filter may change `Amount` (finite, >= 0) and
  `Cap` (> 0); anything else is logged as a fault and the gain passes unchanged.
- `ExperienceSource`: Other, Combat, Injury, Ranged, Turret, Movement, Stealth, Assassination, Thievery, Lockpicking, Building,
  Work, Training, FirstAid.
- `CharacterStats.Gain(stat, amount, cap)` is public: the masters' instant boost can go through the game's own gain path (so XP
  rates and other mods' filters still apply) rather than writing the level.
- Idle (checked against the pinned engine, 2026-12-14): no single flag. Candidates, all public and logged by the phase 1 gain log so one
  play session shows which matter: `CharacterHot.Task` (`CharacterTask.Idle`...), `CharacterCold.Running?.Row` (the AI task), `Operating`,
  `CarrySystem.Asleep(table, slot)`, `CharacterFacts.Down(cold)`, `CombatRunning`, `InSomething` (bed, cage).
- The filter runs on any thread in the parallel phases: it may only read settled state, so phase 2 works out teachers in the serial step
  (`SlowWorld`) into a cache the filter reads.

## Part 1: squadmates teach each other
**Rule** (`TeachingRules.Find`, defaults in `TeachingSettings`):
- Skills: Weapon / Armour / Bow Smith, Engineering, Science, Robotics, Cooking, Farming, Labouring, Field Medic. Combat skills are
  left to Sparring and the Arena.
- Sources: Work, Building, FirstAid. Gains from anything else pass untouched.
- Teacher: any of the player's people (any squad, not only the learner's) within 15 m (150 units), idle, awake, not in a fight, at
  least 10 levels ahead. The most skilled one teaches; ties go to the nearer, then the lower id (deterministic).
- Boost: x1.5 at a 10-level gap rising to x2.0 at 40. Teaching stops 10 levels below the teacher (no teacher is found past
  it). The gain's cap is not lowered: it shapes the game's curve (amount x ((cap - level) / cap)^2), so lowering it would shrink every
  gain (found 2026-12-14 in the engine's `CharacterStats.CoreGain`). Past the stop the learner trains normally.
- Cost: the teacher's time. An idle teacher isn't working.

**Feedback**
- Notice when a lesson starts: "Hollin is teaching Kite Weapon Smith (to level 52)". Once per pair and skill per session.
- Graduation (`TeachingRules.Graduated`): "Kite has learned all Hollin can teach." The payoff moment.
- Rare overhead lines from the teacher while teaching (`World.Bark`, Meitou 0.17+). Squadmates only; British voice like TWR.
- A daily summary line in the log (who taught whom, levels gained by teaching).

**Bonds** (phase 4): days a pair spend at lessons are saved; up to +0.25 on the multiplier after 10 days (`MaxBondBonus`,
`FullBondDays`). Losing a teacher could be marked, and TWR could read it if loaded.

**Dropped** (the user, 2026-12-14): written lessons for now; the teacher's Science scaling the boost (most squads have only one to
three researchers, so it would rarely matter).

## Other mods doing this (Workshop searched 2026-12-14)
- **Part 1 (squadmates teaching each other): nothing found.**
- **Part 2 overlaps "[Meitou Client] Mentors Port"** (Workshop 3844431079, dxseba, GPL-3.0; a port of KENSHI: MENTORS, 3834394158). From
  its Workshop page (read 2026-12-14; no source is published, so its rules are from the description): talk to a non-hostile NPC whose
  trade fits and pick "Can you teach me something?" (or Ctrl+Shift+T); a window offers +1 or +5 levels in skills the NPC knows at 20 or
  more, for cats; training stops 5 below the teacher and **at 60**; prices rise with the level and the teacher's skill, attributes 1.5x.
  The page also showed "removed from the community" and "incompatible with Kenshi" to a logged-out reader: check before relying on it.
- Our masters are what Mentors isn't: few, far away, named, a big flat step (+10), up to 100. Their minimum (40) overlaps Mentors'
  20 to 60 on purpose (the owner: slow skills like bow smithing take forever to reach 60).

## Part 2: masters out in the world (the owner's shape, 2026-12-14)
A handful of masters in the whole world (four for the trades, one for combat), each living somewhere genuinely hard to reach (remote,
dangerous, worth the trip), not in ordinary towns. Each offers 2 or 3 skills; the student picks one. A lesson raises it by **10 levels
in one go**.

**Rule** (`MasterRules`, defaults in `MasterSettings`):
- A lesson: +10 in the chosen skill, less if the top is nearer (`Levels`): never past 100 or the master's own level. It takes 4 game
  hours; the student stays with the master.
- Up to **2 lessons per student per master**, each in a different skill. The second is the last: the master makes a parting remark
  (`Last`), then "settles down" (question 9).
- Price in cats (`Price`): **25,000** for a student's first lesson from a master, **35,000** for the second.
- Refusals, in this order, each with its own line: not their skill; taught enough (2 already); already taught that skill; too green
  (under **40**); nothing left to teach (at the top); can't pay.
- The old curve (5 levels falling to 1) and the 7-day wait are dropped.
- **Applying it:** a flat +10 can't go through `CharacterStats.Gain` (the game's curve shrinks a gain as the level rises), so the lesson
  sets the level (`stats[skill] += levels`). Other mods' experience filters don't see it; say so in the docs when built.

**Still standing from the first draft:** named characters people gossip about; refusals with reasons; the lesson takes time; paid in
cats; a read-only API (name, skills, place, alive) that TWR's bar talk and Atlas read when both are loaded, the mod working alone without
it; silent vanilla factions stay silent (no master among them); a master can die, and their skills then have no master. Without TWR the
master's greeting says what they are.

**How a student pays:** dialogue (vanilla's way: a line "I'd learn from you", then one line per skill with the price, and the refusals
as replies) needs dialogue records and a dialogue code, so a block of 100 numbers. Still open (question 2 above).

## Part 2: answers (the owner, 2026-12-14)
1. **Repeat lessons:** yes, once per skill, at most 2 per master; the second dearer than the first. After the last, the master makes a
   remark and then settles down (below).
2. **Minimum level: 40** (overlaps Mentors on purpose: slow skills take forever to reach 60).
3. **Top limit:** never past 100, nor past the master's own level.
4. **Price:** 25,000 cats the first time, 35,000 the second.
5. **Combat skills:** yes; one more master, for fighting (E below).

## Part 2: settling down (the owner, 2026-12-14)
After a student's second lesson the master makes a parting remark (they have taught what they will, and they are tired of the wilds),
then leaves the remote spot for good:
- **Not into the player's faction** (the owner: an instant level-100 character on your side is overpowered). Fiefdom (teppuM/meitou-fiefdom,
  read 2026-12-14: v0.9.0, commit df30422) can only take a squad into a town as residents through `FiefdomApi.Lend`, which takes
  player-faction squads, so that way is out.
- **Option, not decided (question 12): a neighbour in your Fiefdom town.** The master keeps their own faction and squad and moves into
  a spare spot just inside or beside the town (`FiefdomApi.GetTowns`: centre and radius), not a resident: Fiefdom doesn't feed, pay or
  command them, and they still teach for cats there. Soft link (found by reflection at run time, never a hard dependency). Needs
  checking before building: that Fiefdom's guards and stewards leave a non-player squad living in the town alone.
- **Otherwise** the master moves to a place that suits them (one per master in the drafts below, question 11), and stays
  reachable there. Gossip follows them ("old Tollan finally left the Deadlands").
- The move happens while the master is out of sight (on the next load of their place), not as a long walk across the map.
- If a neighbour's town is turned off or destroyed, the master goes to their own place.

## Part 2: the masters (lore from kenshi.wiki, read 2026-12-14; names and people are ours, places are vanilla)
Chosen by the owner 2026-12-14: all five, with the places they settle. Together A to D cover every trade Part 1 teaches; E is the
combat master. Names are working names. B keeps the Ashlands (Catun was the fallback, not chosen); E keeps Last Stand.

- **A. The Deadlands, Black Desert City. Robotics, Engineering, Science.** A Skeleton town in the middle of the Deadlands: constant acid
  rain and acidic ground, Iron Spiders about, "not a place for humans" (kenshi.wiki *Deadlands*, *Black Desert City*). Run by Skeletons
  who talk; it has a robotics shop, and the Scraphouse next door sells AI cores and engineering research. Master: a Skeleton who kept
  the Second Empire's machines running, now repairing the town's own (working name **Tollan**). Getting there needs acid protection, or
  Hivers and Skeletons. *Settles at* World's End (Arm of Okran), home of the Machinists' University (kenshi.wiki
  *World's End*).
- **B. The Ashlands, near Cat-Lon's Exile. Weapon Smith, Armour Smith, Bow Smith.** "Officially un-survivable" (Tech Hunter notes):
  Skeleton Legion patrols, Iron Spiders, Cleanser units, poison gas clouds; the Second Empire's old domain and a source of Meitou-grade
  blades (kenshi.wiki *Ashlands*, *Cat-Lon's Exile*). Master: a lone Skeleton smith working a ruin's forge, the last who knows the
  Empire's methods (working name **Old Ashwright**). Needs a small new place of our own (a hermit's forge), since the Ashlands' factions
  are hostile. *Alternative if that's too far:* Catun in the Bonefields, whose Catun Scrapmasters call themselves the world's most
  sophisticated smiths (kenshi.wiki *Catun*); but it is a United Cities major town, so less remote. *Settles
  at* Catun, among the Scrapmasters, to see whether their boast holds.
- **C. The Fog Islands, Mongrel. Field Medic, Cooking.** An outlaw town reached through hordes of Fogmen; "if you're lucky enough to
  make it to Mongrel, you're stuck in Mongrel"; the gate guards fight Fogmen raids constantly and the town runs low on food (kenshi.wiki
  *Mongrel*, *Fog Islands*). Master: an outlaw surgeon who has patched up the gate guards after every raid for years and feeds the
  wounded on whatever the island gives (working name **Doc Murrow**). Mongrel's people talk (the Shinobi Guard has lines). *Settles
  at* Black Scratch, the Tech Hunters' town with the Great Library and a medic recruit pool (kenshi.wiki *Black Scratch*):
  getting off the island at last.
- **D. The Hidden Forest, Flotsam Village. Farming, Labouring, Cooking.** Beyond the Holy Nation's lands, among Cannibal camps and river
  raptors; the Flotsam Ninjas' hidden base, home to refugees and deserters (kenshi.wiki *Hidden Forest*, *Flotsam Village*). Master: a
  Holy Nation deserter who built the village's farms and storm houses with her own hands (working name **Rennet**). The townsfolk still
  worship Okran and react to Skeletons, which fits a master who won't teach one (a refusal line). Less deadly than A to C; Cooking
  overlaps C, so with C chosen D teaches Farming and Labouring only.
  *Stays* in Flotsam Village, moving from the fields to a house of her own (it is already home).
- **E. The Spider Plains, Last Stand. Heavy Weapons, Blunt, Melee Defence.** A Shek fortress on plains "filled mostly with nothing but
  Skin Spiders", with Berserkers, Band of Bones and Kral's Chosen about; it is "a place where older Shek go to prepare themselves for an
  honorable death against the Bugmaster" in neighbouring Arach, and the bar has its own lines about it (kenshi.wiki *Spider Plains*,
  *Last Stand*). Master: an old Shek who came to die against the Bugmaster decades ago, and teaches while waiting for a worthy day
  (working name **Gorran**). The Shek Kingdom talks. *Settles
  at* Admag, the Shek Kingdom's capital in the Stenn Desert (kenshi.wiki *Admag*): the old warrior goes home. *Alternative:* Stobe's Gamble in the far south, where the Karate Drifters
  ("skilled martial artists") and landbat swarms roam (kenshi.wiki *Stobe's Gamble*): a Martial Arts and Dodge master.

## Phases
1. **Spike**: a tiny filter that only logs gains for one play session (skills, sources, how often per second). Confirms work XP
   arrives as expected. Needs one play session from the user.
2. **Squad teaching**: the engine side (teacher lookup once a second into a cache, the filter reads the cache only), world tests in
   synthetic worlds with the real Meitou DLLs.
3. **Notices, graduation, log lines.**
4. **Settings** through Mod Settings: on/off, boost range, teacher range; **bonds**.
5. **Release** (template CI, `meitou.json` floor 0.22.2 or whatever the template's pin needs).
6. **Masters**: once the Part 2 questions are answered: records, placement, payment, API; then TWR's gossip on our side.

## Open questions
- How to tell idle (above). How often Work gains arrive (the filter must be cheap).
- Does research XP arrive as Work, or Other?
- Does a teacher need to face or stand by the learner's workstation, or is nearby enough? Start with nearby.
- Should the teacher earn a little XP from teaching (reinforcing what they know)? Probably not: it would make teaching a training
  trick for the teacher.
