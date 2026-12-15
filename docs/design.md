# Apprenticeship: design

A standalone Meitou code mod: squadmates teach each other the trades, and named masters out in the world sell lessons. Needs no other
mod. The rules live free of the engine in `Apprenticeship/TeachingRules.cs` and `MasterRules.cs`, with their tests. What is built is
in [apprenticeship.md](apprenticeship.md).

## Work Bars
- **Who is working comes from the engine, not Work Bars**: `CharacterCold.Operating` and `OperateSite`, public engine state, read directly.
- **Its bar is the engine's single `CharacterCold.ModTaskBar` slot**, so a mark of ours there would fight its bar. Its owner agreed to a
  caption hook (Discord, 2026-12-14): `WorkBarsApi.AddCaption` (Work Bars 0.2.0, its PR #31), which Apprenticeship uses (docs/apprenticeship.md,
  "Work Bars").

## Decisions (the owner, 2026-12-14)
- Masters are new named characters living in remote, dangerous places (Part 2), not vanilla shopkeepers and not in ordinary towns.
- A student pays through **dialogue**: dry, Kenshi-style, British voice, lore-accurate.
- Part 2 sits above Mentors Port rather than competing with it (below, "Other mods doing this").
- Squad teaching's numbers (x1.5 to x1.75, stops 10 below the teacher, 15 m) are fine to start; tuned after a play test.
- All five masters A to E, and the places they settle (below, "Part 2: the masters").
- A settled master never joins the player's faction.
- Fiefdom's townsfolk (player characters in squads Fiefdom runs) and slaves the player owns (SlaverMod's port) neither teach nor learn.
  Built: `Availability.Squadmate`; independent squads and slaves of the character's own faction are left out, as TWR leaves them out.

## Open questions (the owner's to answer; don't decide them)
1. **The mod's name:** answered, Apprenticeship (the owner, 2026-12-14).
2. **A master as a neighbour in the player's Fiefdom town:** answered, later, behind a setting (the owner, 2026-12-14). Their own
   places first.
3. **A block of numbers for the dialogue:** answered, claim 5400-5499 (the owner, 2026-12-14). Not claimed yet: the PR to
   GutenStructure needs someone with push access there.
**Focus (the owner, 2026-12-14):** squad teaching first, polished as a single-player mod. The masters are a side part. No multiplayer
work for now.

4. **The masters' own level** in their skills: 100, or lower for some? It sets the top a lesson can reach (`MasterRules.Top`).
5. **Rennet and Skeletons:** answered, no rule; she remarks on it in her dialogue and teaches anyway (the owner, 2026-12-14).
6. **Other mods:** answered (the owner, 2026-12-14): KenZzz's Weary teacher gives -50% of the boost, Spent -75% (built); Dustlife and
   Composer not planned. Husbandry and House of Pancakes wait on an engine change ("An engine change for mods' experience").
7. **Multiplayer:** answered, not now (the owner, 2026-12-14).
8. **A master's faction:** answered (the owner, 2026-12-14): their own, neutral to friendly with everyone and allied with no one, so a
   town changing hands doesn't touch them; and very strong, to live where they live. Open: one faction for all five, or one each
   ("Part 2: the masters' records").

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
- Skills (as the skills screen names them): Weapon / Armour / Crossbow Smith, Engineer, Science, Robotics, Cooking, Farming, Labouring, Field Medic. Combat skills are
  left to Sparring and the Arena.
- Sources: Work, Building, FirstAid. Gains from anything else pass untouched.
- Teacher: any of the player's people (any squad, not only the learner's) within 15 m (150 units), idle, awake, not in a fight, at
  least 10 levels ahead. The most skilled one teaches; ties go to the nearer, then the lower id (deterministic).
- Boost: x1.5 at a 10-level gap rising to x1.75 at 40 (the owner, 2026-12-14: was x2.0; with a full bond the top is x2.0). Teaching stops 10 levels below the teacher (no teacher is found past
  it). The gain's cap is not lowered: it shapes the game's curve (amount x ((cap - level) / cap)^2), so lowering it would shrink every
  gain (found 2026-12-14 in the engine's `CharacterStats.CoreGain`). Past the stop the learner trains normally.
- Cost: the teacher's time. An idle teacher isn't working.

**Feedback**
- Notice when a lesson starts: "Hollin is teaching Kite Weapon Smith (to level 52)". Once per pair and skill per session.
- Graduation (`TeachingRules.Graduated`): "Kite has learned all Hollin can teach." The payoff moment.
- Rare overhead lines from the teacher while teaching (`World.Bark`, Meitou 0.17+; built: every 3 game hours of teaching, 12 with TWR).
  Squadmates only; British voice. The lines, and the kenshi.wiki pages each was checked against (2026-12-14):
  - Any trade: "Slower. Get it right first; fast comes later." / "Eyes on the work, not on me." / "Not bad. Not good either. Again."
  - Weapon smith (/weapon-smith, quality grades from "Rusted Junk"): "Mind the edge. Nobody pays good cats for rusted junk."
  - Armour smith (/armour-smith): "Leave a gap in that plating and someone'll find it with a blade."
  - Crossbow smith (/crossbow-crafting-bench, /crossbows: a Junkbow is 4 Steel Bars and a Hinge, no wood): "Steel bars cost a fortune. Don't
    waste them on a bad Junkbow."
  - Engineer (/building-materials, /engineer: construction uses them up, "heavy and difficult to transport"; the wiki doesn't say repairs use
    them, so no line says so): "Building materials are heavy to haul. Don't waste a single one."
  - Science (/science): "Read it again, properly this time."
  - Robotics (/robotics, /medical-items: more skill uses a repair kit up more slowly; skeletons' and robot limbs' wear is mended only in a
    Skeleton Repair Bed): "Go easy on the kit. A clumsy hand wastes half of it." / "Patch the limb now. The wear and tear's a job for the
    repair bed."
  - Cooking (/cooking: the skill is only how fast; food doesn't burn): "Faster. They'll be hungry long before you're done."
  - Farming (/farming: farms take water; an unskilled farmer messes up some of the crop): "Pick it clean. Leave half the crop and you've
    wasted the water."
  - Labouring (/labouring: mining and machinery): "Keep a steady pace. The ore's not going anywhere."
  - Field medic (/field-medic: stops bleeding wounds): "Stop the bleeding first. Then you can panic."
  - Dropped: a crossbow line on ruining parts (crafting can't fail) and a splint line (redoing a splint isn't in the game as far as checked).
- A daily summary line in the log (built: who taught whom, and for how long).

**Bonds** (phase 4, built): days a pair spend at lessons are saved; up to +0.25 on the multiplier after 10 days (`MaxBondBonus`,
`FullBondDays`). Losing a teacher (or a pupil) after a day or more together is a notice (built); TWR has no call for it yet.

**Dropped** (the owner, 2026-12-14): written lessons for now; the teacher's Science scaling the boost (most squads have only one to
three researchers, so it would rarely matter).

## Other mods doing this (Workshop searched 2026-12-14)
- **Part 1 (squadmates teaching each other): nothing found.**
- **Part 2 overlaps "[Meitou Client] Mentors Port"** (Workshop 3844431079, dxseba, GPL-3.0; a port of KENSHI: MENTORS, 3834394158). From
  its Workshop page (read 2026-12-14; rebuilt for Meitou 0.28.1 that day, with its C# source in a zip; the rules here are from the description): talk to a non-hostile NPC whose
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
  (`Last`), then settles down (below).
- Price in cats (`Price`): **25,000** for a student's first lesson from a master, **35,000** for the second.
- Refusals, in this order, each with its own line: not their skill; taught enough (2 already); already taught that skill; too green
  (under **40**); nothing left to teach (at the top); can't pay.
- The old curve (5 levels falling to 1) and the 7-day wait are dropped.
- **Applying it:** a flat +10 can't go through `CharacterStats.Gain` (the game's curve shrinks a gain as the level rises), so the lesson
  sets the level (`stats[skill] += levels`). Other mods' experience filters don't see it; say so in the docs when built.

**Still standing from the first draft:** named characters people gossip about; refusals with reasons; the lesson takes time; paid in
cats; a read-only API (name, skills, place, alive) for other mods (The Wasteland Remembers' bar talk and Atlas will gossip about
them when both are loaded), the mod working alone without them; silent vanilla factions stay silent (no master among them); a master
can die, and their skills then have no master. Alone, the master's greeting says what they are.

**How a student pays:** dialogue (vanilla's way: a line "I'd learn from you", then one line per skill with the price, and the refusals
as replies) needs dialogue records and a dialogue code, so a block of 100 numbers (open question 3). Dialogue is decided.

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
- **Later, behind a setting (open question 2): a neighbour in your Fiefdom town.** The master keeps their own faction and squad and moves into
  a spare spot just inside or beside the town (`FiefdomApi.GetTowns`: centre and radius), not a resident: Fiefdom doesn't feed, pay or
  command them, and they still teach for cats there. Soft link (found by reflection at run time, never a hard dependency). Read in
  Fiefdom's source (to learn, not copy): its guards go after someone in town only if they are of a race or faction the player marked
  "attack on sight", of a faction at war with the player, or fighting inside the town; its visitors already walk its towns. So a
  peaceful neighbour is left alone. Catches: a town that marks Skeletons or Shek would attack A, B or E (skip such towns); the master
  needs a place to stand and sleep that is not the player's building (a bedroll at the town's edge); keeping a non-player squad in
  one spot needs checking in the engine. The owner: their own places first, the neighbour later behind a setting.
- **Otherwise** the master moves to a place that suits them (one per master, below), and stays
  reachable there. Gossip follows them ("old Tollan finally left the Deadlands").
- The move happens while the master is out of sight (on the next load of their place), not as a long walk across the map.
- If a neighbour's town is turned off or destroyed, the master goes to their own place.

## Part 2: the masters (lore from kenshi.wiki, read 2026-12-14; names and people are ours, places are vanilla)
Chosen by the owner 2026-12-14: all five, with the places they settle. Together A to D cover every trade Part 1 teaches; E is the
combat master. Names are working names. B keeps the Ashlands (Catun was the fallback, not chosen); E keeps Last Stand.

- **A. The Deadlands, Black Desert City. Robotics, Engineer, Science.** A Skeleton town in the middle of the Deadlands: constant acid
  rain and acidic ground, Iron Spiders about, "not a place for humans" (kenshi.wiki *Deadlands*, *Black Desert City*). Run by Skeletons
  who talk; it has a robotics shop, and the Scraphouse next door sells AI cores and engineering research. Master: a Skeleton who served the
  Second Empire (which Skeletons formed, kenshi.wiki *Second Empire*) and now repairs the city's Skeletons (working name **Tollan**).
  Getting there needs acid protection, or Skeletons, who are immune to all weather (kenshi.wiki *Skeleton*). *Settles at* World's End (Arm of Okran), home of the Machinists' University (kenshi.wiki
  *World's End*).
- **B. The Ashlands, near Cat-Lon's Exile. Weapon Smith, Armour Smith, Crossbow Smith.** "Officially un-survivable" (Tech Hunter notes):
  Skeleton Legion patrols, Iron Spiders, Cleanser units, poison gas clouds; the Second Empire's old domain and a source of Meitou-grade
  blades (kenshi.wiki *Ashlands*, *Cat-Lon's Exile*). Master: a lone Skeleton smith working a ruin's forge (working name
  **Old Ashwright**). Needs a small new place of our own (a hermit's forge), since the Ashlands' factions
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
  Holy Nation deserter who built the village's storm houses with her own hands (working name **Rennet**). The townsfolk still
  worship Okran and react to Skeletons, which fits a master who won't teach one (a refusal line). Less deadly than A to C; Cooking
  overlaps C, so with C chosen D teaches Farming and Labouring only.
  *Stays* in Flotsam Village, moving to a storm house of her own (it is already home).
- **E. The Spider Plains, Last Stand. Heavy Weapons, Blunt, Melee Defence.** A Shek fortress on plains "filled mostly with nothing but
  Skin Spiders", with Berserkers, Band of Bones and Kral's Chosen about; it is "a place where older Shek go to prepare themselves for an
  honorable death against the Bugmaster" in neighbouring Arach, and the bar has its own lines about it (kenshi.wiki *Spider Plains*,
  *Last Stand*). Master: an old Shek who came to die against the Bugmaster decades ago, and teaches while waiting for a worthy day
  (working name **Gorran**). The Shek Kingdom talks. *Settles
  at* Admag, the Shek Kingdom's capital in the Stenn Desert (kenshi.wiki *Admag*): the old warrior goes home. *Alternative:* Stobe's Gamble in the far south, where the Karate Drifters
  ("skilled martial artists") and landbat swarms roam (kenshi.wiki *Stobe's Gamble*): a Martial Arts and Dodge master.

## Part 2: the masters' dialogue (draft for the owner's review, 2026-12-14)
Lines only: no records yet (they need the number block, open question 3). Lore checked on kenshi.wiki 2026-12-14, and every line rechecked under the lore rule the same day (*Second Empire*, *Scraphouse*,
*Fog Islands*, *Storm House*, *Blunt*, *Heavy Weapons*, *Weather Effects*, *Black Desert City*,
*Deadlands*, *Ashlands*, *Catun*, *Mongrel*, *Black Scratch*, *Flotsam Village*, *Last Stand*, *Admag*, *World's End*, *Skeleton*).
Left out on purpose: Kral (no wiki page to check), "flatskin" (one guard line only, not general Shek talk). The student is addressed by
nothing, or as traveller. Prices are fixed, so the lines carry them.

Every master has the same shape. The student's lines: **"What do you do out here?"** (when the greeting hasn't said it), **"I'd learn
from you."**, then one line per skill, e.g. **"Teach me robotics."** (the game shows the price on the button: 25,000, 35,000 for the second), and **"Not today."** The
master's lines, by when they are said:

| When | Says |
| --- | --- |
| Greeting | who they are and that they teach, alone with no other mod |
| Offer, first / second lesson | the skills and the price |
| Refusals | in `MasterRules.Check`'s order: taught enough, already taught that, too green, nothing left, can't pay (not their skill is never offered as a choice, so it has no line) |
| Start / done | the 4 hours begin; the lesson lands |
| Last | after the second lesson: the parting remark, then they settle (below) |
| Settled | the greeting where they settled; they still teach there |

**A. Tollan (Skeleton, Black Desert City).** Flat and literal.
- Greeting: I mend what breaks in this city. Skeletons, mostly. I have done it for a very long time. I also teach, for cats.
- Offer: Robotics, engineering or science. 25,000 cats. I do not haggle. I have never seen the point.
- Offer, second: Again? 35,000 this time. You are a larger drain on my attention now.
- Taught enough: I have taught you twice. A third time would be repetition, and I dislike repetition.
- Already taught: I taught you that. I remember. I remember everything; it is not always a blessing.
- Too green: You do not know enough to learn from me. Go and mend some cheaper things first.
- Nothing left: You know what I know. There is nothing left in here to give you.
- Can't pay: You are short. I counted. Come back when you are not.
- Start: Sit there. Do not touch anything that hums. Four hours.
- Done: That will do. You are less wrong than you were.
- Last: That is the last of it. I am going to World's End, where the Machinists keep their University. I would like to see what they have learned.
- Settled (World's End): The Machinists ask good questions. I still teach, if you still pay.

**B. Old Ashwright (Skeleton, a hermit's forge by Cat-Lon's Exile).** Few words, all of them about metal.
- Greeting: Nobody comes here on purpose. I make blades. I can show you some of how, if you pay.
- Offer: Weapons, armour or crossbows. 25,000 cats. The forge does not run on goodwill.
- Offer, second: 35,000. The second lesson is the one that sticks, so it costs more.
- Taught enough: Two lessons is all you get from me. The rest you learn at the anvil, by getting it wrong.
- Already taught: We did that one. Make more of them and it will come.
- Too green: You would waste the lesson. Make a hundred bad blades first.
- Nothing left: Your hands know what mine know. Nothing more to show.
- Can't pay: Not enough. My time is not cheap.
- Start: Watch the work. Not me. The work.
- Done: Better. Not good. Better.
- Last: That is all of it. The Legion patrols too close to this forge. I am going to Catun. They say their Scrapmasters are the finest smiths alive. I will see.
- Settled (Catun): The Scrapmasters are competent. I told them so. They did not take it well.

**C. Doc Murrow (outlaw surgeon, Mongrel).** Gallows humour, tired.
- Greeting: Made it through the fog in one piece? Shame, I could use the practice. I'm the doctor. I teach as well, for a price.
- Offer: Patching people up, or cooking. 25,000 cats.
- Offer, second: 35,000 this time. The second one's worth more, and so am I.
- Taught enough: Twice is plenty. I'm a surgeon, not a school.
- Already taught: Taught you that already. If it didn't stick, that's on you.
- Too green: You'd faint. Come back when you've patched up a few friends.
- Nothing left: Nothing I know that you don't. Go on, out of my light.
- Can't pay: Can't do it for that. Food's dear here and I've got mouths to feed.
- Start: Stop the bleeding first. Everything else can wait. Watch.
- Done: Right. You'll lose fewer of them now.
- Last: That's your lot. Years of Fogmen at the gate and patching up whoever's left. I'm off to Black Scratch while I've still got the legs for it.
- Settled (Black Scratch): Off the island at last. Turns out I don't miss a thing about it.

**D. Rennet (Holy Nation deserter, Flotsam Village).** Practical, quiet, a little sharp.
- Greeting: Keep your voice down, we're hidden for a reason. I built most of what you see here. If you want to learn how, it costs.
- Offer: Farming or labouring. 25,000 cats. The village needs it more than I do.
- Offer, second: 35,000 now. Roofs don't mend themselves.
- Taught enough: You've had two lessons. The rest is just work, and you can do that without me.
- Already taught: I showed you that. Go and work at it.
- Too green: You've not done enough of it yet. Come back with blisters.
- Nothing left: You know it as well as I do now. Better, maybe.
- Can't pay: That's not enough. I've a village to keep.
- To a Skeleton student (a remark, then the offer as usual): Folk here still worship Okran. Keep your head down and they'll pretend not to see you.
- Start: Watch how I pick. Not like that. Like this.
- Done: There. You won't starve, at least.
- Last: That's the last I'll teach you. I'm done with the fields. There's a storm house going spare; I reckon I've earned it.
- Settled (her house): Still here. Just off my feet for once.

**E. Gorran (old Shek, Last Stand).** Proud, blunt, dry about dying.
- Greeting: I came here to die against the Bugmaster. That was a long time ago. While I wait, I teach the ones worth teaching.
- Offer: Heavy weapons, the club, or how to block a blow. 25,000 cats. Honour is free. My time is not.
- Offer, second: 35,000. You came back, so the first lesson hurt enough.
- Taught enough: Twice I have taught you. A third lesson would make you lazy.
- Already taught: You have had that lesson. Earn the rest with your own blood.
- Too green: You would die in the first hour. Come back when you have been beaten more often.
- Nothing left: There is nothing more I can show you. That is a compliment. Take it.
- Can't pay: You lack the cats. Lacking is no dishonour. Begging is.
- Start: Pick it up. Swing. Again. We go until the light changes.
- Done: You are harder to kill than you were. Good.
- Last: That is the last lesson. The Bugmaster will not come to me and I am too old to go to him. I will go home to Admag and die in bed. Tell no one.
- Settled (Admag): Admag is the same. Loud, proud, full of young fools. I like it.

Questions this raises: open questions 4 and 5 (top).

## Part 2: the masters' records (read from the game data, 2026-12-14)
How vanilla does what the masters need, read with the engine's loader from the four core files (no data copied):
- **A named NPC in a town** is a squad template among the town's `residents` (count 1), as Black Desert City's robotics shop is: the
  template names a `building` (its house), a `leader` (the character), a `dialog leader` (dialogue package), `AI packages` (e.g.
  Shop-24hr) and `faction`. The town lists it with the others it spawns.
- **A unique character** is a Character record with `unique` set, a `race`, a `dialogue package` (inheriting a race's base package keeps
  the ordinary small talk), `dialogue package player`, gear lists and broad stat ints (`combat stats`, `ranged stats`, `strength`).
- **Exact skill levels** come from a `Stats` record in the character's `stats` list: one float per skill (`robotics`, `weapon smith`,
  `armour smith`, `bow smith`, `engineer`, `science`, `medic`, `cooking`, `farming`, `labouring`, `heavy weapons`, `blunt`, `defence`, ...).
  This is where the masters' own level goes (open question 4).
- **Dialogue**: a DialoguePackage lists `dialogs` (and `inheritsFrom`); a Dialogue has `conditions` (DialogAction records), `lines`
  (DialogueLine records, the speaker's and the player's choices) and chances.
- **Paying is vanilla's**: a line gated by `DC_PLAYERMONEY` with a `DA_TAKE_MONEY` effect, as surgeons do; the game adds the price to the
  choice button itself (" [c.25,000]", engine `DialogueSystem`), so the student's lines carry no price text.
- **Ours, from the number block** (engine docs/modding.md "Dialogue codes"; a condition only reads, an effect runs in a serial step): one
  condition, the student's `MasterRules.Check` answer for a master and skill (the DIALOG_ACTION's `tag` names them), compared as a number,
  so each refusal line tests its own reason; effects for the lesson (raise the skill, remember it per student) and for settling after the
  last. Planned: condition 5400, effects 5400 and 5401, once the block is claimed.
- **The masters' faction** (open question 8): a Faction record with a `default relation` and a `relations` list. Between two factions
  that don't list each other the engine takes the lower of their default relations, so factions hostile by default (bandits, cannibals,
  Fogmen) still attack a master unless the master's faction lists them, and wildlife attacks regardless: hence very strong. One shared
  faction would turn all five hostile when the player fights one; one faction each keeps that to the one. Strong means the character's
  `combat stats`, `strength` and gear (as Cat-Lon's record has), apart from the taught skills' levels (open question 4); a master's gear is
  dropped on death, so it should not be worth killing them for.
- **Made in the data phase** (`IModDataPhase.EditData`, engine docs/modding.md "Data phase"): add the records, then add the masters'
  squads to the towns' `residents` (`Edit`). B's hermit forge in the Ashlands needs a new place of its own (a town record), the one
  master not in an existing town.

## Part 2: other mods (2026-12-14)
The masters API (docs/apprenticeship.md, "Masters API") is for others to read. The other way, Apprenticeship looks for other mods by
reflection at run time, does nothing when they are missing, and needs none of them.
- **The Wasteland Remembers** (Meitou-Modding-Ecosystem/TheWastelandRemembers; approved by the owner 2026-12-14): `TwrLink` calls its
  `WastelandApi` by reflection (docs/apprenticeship.md, "The Wasteland Remembers"): squad teaching time and graduations (TWR 8: its
  teaching titles), master lessons, settling and deaths, and `LeaveAloneId` for each master. TWR reads the masters API back for its
  rumours and Atlas pages.
- **Ecosystem mods** (read from their source, default branches, 2026-12-14). Each link is optional: found by reflection, nothing when the
  mod is missing; each gets a world test with it absent and with a stand-in. The owner's answers are on each:
  - **KenZzz** (sleep and stamina; status effects `kenzzz.tired` with 3 stacks, `kenzzz.exhausted`, `kenzzz.rested`). Teaching already
    reads trained levels, so Tired's -10% a stack and Well rested's +5% don't move who can teach. Already right: KenZzz's sleepers are in
    a bed (not idle), its collapse is a knock-out (not awake), and its night watch is people standing awake (free to teach). **The
    owner:** a Weary teacher (2 stacks) gives -50% of the boost, Spent (3) -75%; built (`KenZzzLink`, docs/apprenticeship.md). Read by id
    (`StatusEffects.Find("kenzzz.tired")?.On(world, character)`, MeitouClient docs/modding-status-effects.md), never by name.
  - **Husbandry** (animals): its Animal Handling is a code mod's skill (`ModSkill` `husbandry.handling`). Its gains skip the experience
    filters (Meitou 0.28.2: `CharacterStats.Gain` returns `ModSkills.Of(stat)?.Gain(...)` before `Filtered()` runs), so squad teaching
    can't boost it: **needs the engine change below**, not built. If it comes, the owner decides on teaching it in squads and on Rennet
    offering it.
  - **Tin-Fist's House of Pancakes** (restaurant): its cook (job 5301) walks to the Restaurant Stove and waits 10 game minutes under its
    own bar; nothing in it gives Cooking experience, so there is no gain for teaching to boost. Works alone as it is. Giving its cooks
    Cooking experience today would not be enough: the only public gain, `CharacterStats.Gain(stat, amount, cap)`, always passes
    `ExperienceSource.Other`, and `TeachingRules.Taught` ignores Other, so a mod's Cooking gain is never boosted. **Needs the engine
    change below.** It also sets the engine's single task bar slot for its cooks, as Work Bars does.
  - **Dustlife** (off-screen war): **not planned** (the owner, 2026-12-14). Masters live apart in their own faction and are not touched
    when a town changes hands; Dustlife's war is fought by factions that hold towns, and theirs holds none.
  - **PZA's Composer** (story pacing): **not planned** (the owner, 2026-12-14): it adds nothing to squad teaching.
  - **Way of the Fist** (fist weapons using Martial Arts; items, not training): if Gorran ever teaches Martial Arts, a line of his could
    point at fist weapons when assembly `WayOfTheFist` is loaded. Flavour only; Gorran's skills are the owner's.
  - **Kenshi Races**: find Skeletons for Rennet's remark by Kenshi Races' race flags, not vanilla race ids (its
    docs/depending-on-kenshi-races.md).
- Work Bars: the caption hook (above), built.

## An engine change for mods' experience (opened upstream)
Two PRs on VlcekM/MeitouClient, approved in advance by its maintainer (2026-12-15), fix both Husbandry and House of Pancakes: branches
`claude/public-gain-source` and `claude/filter-mod-skill-gains` of Meitou-Modding-Ecosystem/MeitouClientSandbox. The sandbox is a test copy
for the ecosystem's mod makers; it gets upstream changes through its sync PRs. Apprenticeship can use them once an upstream nightly has them
and engine-update moves `engine`. Read from
Meitou 0.28.2 (`engine/src/Meitou.Simulation/Bodies/CharacterStats.cs`):
- today `Gain(stat, amount, cap)` is public and calls the internal `Gain(stat, amount, cap, ExperienceSource.Other)`; a mod skill's
  number returns `ModSkills.Of(stat)?.Gain(this, amount, cap)` before `Filtered()` runs.

The change:
1. **A public `CharacterStats.Gain(stat, amount, cap, ExperienceSource source)`**, so a mod can say its gain is Work (a cook at a stove,
   a trainer at a post). The old overload stays and keeps meaning Other.
2. **Mod skill gains run through the experience filters** like core stats: the `ExperienceGain`'s `Skill` is the `ModSkill`'s `Stat`
   number, with its `Level` and `Cap`, and the filtered amount is what the mod skill trains.

With both, Pancakes' cooks and Husbandry's Animal Handling become teachable. On our side the only change is adding the mod skill to the
taught skills by id (`Skills.Taught`, its name in `Skills.Teachable` and `TeachingRules.Teachable`), plus tests; Cooking is taught already.

What each mod would change to use it:
- **House of Pancakes**: one new line where a cook finishes at the stove (`Cooking/Cooks.cs`): `stats.Gain(StatsEnumerated.Cooking,
  amount, cap, ExperienceSource.Work)`. It gives no Cooking experience today, so the amount is Tin-Fist's call.
- **Husbandry**: one line, the trainer's Animal Handling gain at the training post (`Training/TrainingPost.cs:134`, through
  `AnimalSkills.Gain` to `skill.Gain(stats, amount)` at `Training/AnimalSkills.cs:129`) passes `ExperienceSource.Work`. The animals' own
  skills (pack, scout, guard, hunt) stay as they are; animals are not taught.
- Any other mod: nothing; its gains stay Other and behave as today.

## Multiplayer (Meitou 0.28+: co-op and clans; read 2026-12-14 from v0.28.2)
**Not now** (the owner, 2026-12-14): single player first. For when it comes back, what Apprenticeship does today:
- The simulation runs on the server (a replica gets snapshots), so the experience filter, the snapshot and the TWR calls run there only.
  Nothing to change for that.
- `CharacterCold.IsPlayer` is true for every human faction. Squad teaching pairs any two `IsPlayer` people, so on a clans server one
  clan's member could teach another's. A fix then: pair only within one faction (or one squad).
- Notices go to the host's screen (the mod's frame callback); a client sees none. Sending them needs a snapshot extra
  (`RegisterSnapshotExtra`, code-mod API 9) and a higher floor.
- Masters (not built): one master per world, shared by every faction; a student's history is per character, so it already works per
  player. To check once built: the dialogue's payment and effects run on the server.

## Phases
1. **Spike**: a tiny filter that only logs gains for one play session (skills, sources, how often per second). Confirms work XP
   arrives as expected. Needs one play session from the owner.
2. **Squad teaching**: the engine side (teacher lookup once a second into a cache, the filter reads the cache only), world tests in
   synthetic worlds with the real Meitou DLLs.
3. **Notices, graduation, log lines.**
4. **Settings** through Mod Settings: on/off, boost range, teacher range, levels ahead; **bonds** (built).
5. **Release** (template CI, `meitou.json` floor 0.22.2 or whatever the template's pin needs).
6. **Masters**: once the Part 2 questions are answered: records, placement, payment, API; then the API other mods read.

## Open questions
- How to tell idle (above). How often Work gains arrive (the filter must be cheap).
- Does research XP arrive as Work, or Other?
- Does a teacher need to face or stand by the learner's workstation, or is nearby enough? Start with nearby.
- Should the teacher earn a little XP from teaching (reinforcing what they know)? Probably not: it would make teaching a training
  trick for the teacher.
