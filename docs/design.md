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
5. **The numbers** (boost x1.5 to x2, stops 10 below, 15 m range; master prices and levels): fine to start, or change?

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

## Part 2: masters out in the world (the user's idea, 2026-12-14; inspired by Kingdom Come: Deliverance II's trainers)
Named characters around the world, each known as the best at one trade. People talk about them; you seek them out and pay cats for
a lesson. An instant boost, not training over time.

**Rule** (`MasterRules`, defaults in `MasterSettings`):
- Price: 500 x (1 + level/10)^2 cats, rounded to tens: about 500 at level 0, 2,000 at 10, 8,000 at 30, 18,000 at 50.
- A lesson gives 5 levels to a beginner, falling to 1 by level 80, and never past 5 below the master.
- Refusals, each with its own line: not their trade; too green (each master has a minimum, e.g. 15: "come back when you can hold a
  hammer"); nothing left to teach; too soon (7 game days per skill); can't pay.
- The lesson takes 4 game hours; the student stays with the master. Act at once while they're loaded, announce after.

**Who the masters are** (to decide)
- One per trade to start (about ten), placed in towns that fit the trade (lore checked on kenshi.wiki before writing any).
- Either new named characters (our own records, ids pinned like TWR's) or existing vanilla shopkeepers promoted to masters (no new
  characters, but vanilla traders have no names worth gossiping about). Recommend new characters standing in existing shops/bars.
- Silent vanilla factions stay silent: no masters among them.
- A master can die. Then their trade has no master until another turns up (a later idea: a squadmate who graduates past every
  master could become one).

**How you pay** (to decide; check what Meitou allows)
- A dialogue line with the master ("I'd learn from you"), with the price and the refusal reasons as lines. Needs dialogue records
  and a dialogue code (task/dialogue numbers: claim a block of 100 for the mod per GutenStructure's numbers doc).
- Or a button on the character's panel if Meitou has character actions like `AddBuildingActions`.

**Gossip**
- The mod publishes the masters (name, trade, town, alive) through a small read-only API, as other mods do.
- TWR reads it when loaded: bar talk and the Atlas mention them ("They say the best armour smith this side of the Hub works out of
  Stack. Mara, they call her. Costs a fortune."). That part lives in TWR, not here, so the mod stays standalone.
- Without TWR: the masters' own greeting says what they are, and an optional notice the first time the squad enters a town with a
  master.

## Phases
1. **Spike**: a tiny filter that only logs gains for one play session (skills, sources, how often per second). Confirms work XP
   arrives as expected. Needs one play session from the user.
2. **Squad teaching**: the engine side (teacher lookup once a second into a cache, the filter reads the cache only), world tests in
   synthetic worlds with the real Meitou DLLs.
3. **Notices, graduation, log lines.**
4. **Settings** through Mod Settings: on/off, boost range, teacher range; **bonds**.
5. **Release** (template CI, `meitou.json` floor 0.22.2 or whatever the template's pin needs).
6. **Masters**: records, placement, payment, API; then TWR's gossip on our side.

## Open questions
- How to tell idle (above). How often Work gains arrive (the filter must be cheap).
- Does research XP arrive as Work, or Other?
- Does a teacher need to face or stand by the learner's workstation, or is nearby enough? Start with nearby.
- Should the teacher earn a little XP from teaching (reinforcing what they know)? Probably not: it would make teaching a training
  trick for the teacher.
