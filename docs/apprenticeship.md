# Apprenticeship

What the mod does in this version. The plan and the open questions: [design.md](design.md).

## Squad teaching

One of the player's people at work in a trade learns faster while another of them stands near and is far enough ahead in it.

- **Trades:** weapon, armour and crossbow smithing, engineering, science, robotics, cooking, farming, labouring, field medicine. Fighting skills are
  left to sparring and the arena.
- **Gains taught:** `Work`, `Building` and `FirstAid`. [Work For Cats](https://steamcommunity.com/sharedfiles/filedetails/?id=3844431159)
  sends `Other`. Count that only for the active paid job (row 4290, standing at a site with a work clip), its recently used skill and
  its ten-tick pay schedule. An unrelated unsourced gain for that same skill on the same tick is indistinguishable.
- **Who:** the player's people in squads the player leads (`Availability.Squadmate`). Squad animals (as identified by
  `CharacterFacts.Animal`) neither teach nor learn. Also excluded are people in an independent squad another
  mod runs as people of its own (Fiefdom's townsfolk, guards and lent squads) and slaves owned by their own faction
  (SlaverMod Port). A squadmate enslaved by another faction still counts. Excluded characters get no loss notices. A squad switched to autonomy but not independent (TWR's squad roles)
  still counts: the player still leads it.
- **Teacher:** any of them (any squad) within 15 m (150 world units) who is awake and not fighting, and more than 10
  levels ahead. Levels are the trained ones (`CharacterStats.Stored`): injuries, drugs and other mods' effects don't move them. Each worker gets the best available offer when assigned. Ties go by higher skill, then shorter distance, then lower slot.
- **Activity:** standing idle or wandering gives the full bonus. Working the same skill at the same machine gives half the extra
  (x1.75 becomes x1.375), without turning or demonstrating. Other work gives nothing. Matching machine types or clips do not count.
- **Groups:** once a second, assign places. Pupils who had a place keep it while they work, and move only to a teacher who gives more and has
  room; then the other workers get the places left, in character slot order. Each teacher has one group across trades. The incoming pupil’s
  trade determines how many places the teacher can offer. At capacity, try the next teacher. With sharing on, divide each bonus by
  the final group size. Only boosted gains count toward bonds, notices and captions.
- **Boost:** each gain is multiplied by about x1.5 just above a 10-level gap, rising to x1.75 at 40 or more. The gain's cap is left alone: it shapes the
  game's curve (amount x ((cap - level) / cap)^2), so lowering it would shrink the gain. Teaching stops 10 levels below the teacher; from
  there the learner trains at the normal rate. If the gap widens again, lessons resume without repeating the notices.
- **Bonds:** game time two of the player's people spend at lessons together (either one teaching, any trade) adds to the boost: up to
  +0.25 after 10 game days, rising evenly from none, so a full bond makes x1.75 into x2.0. Counted once per pair per snapshot while a
  boosted gain arrived, at most an hour a snapshot (a jump in the clock is not a lesson); kept by lasting id (`Bonds`) and saved with the
  game (`IModSaveData`, under `apprenticeship-teaching`). A bond with someone gone for good stays in the save; it is a few bytes.
- **Tired teachers (KenZzz):** with KenZzz loaded, a teacher who is Weary (Tired, 2 stacks) gives half the boost and one who is Spent
  (3 stacks) a quarter: x1.75 becomes x1.375 or x1.19. Drowsy (1 stack) changes nothing. The teacher giving the most is chosen, so a fresh
  squadmate a little less skilled may teach in place of a spent one. Read by the effect's id (`kenzzz.tired`, `KenZzzLink`); without
  KenZzz no one is tired.
- **Timing:** the serial step checks the active skill every 30 ticks. For mods that only send work XP, it uses the most recent
  trade from the last interval. Work that ends before the first matching snapshot can miss the bonus. The filter never assigns
  places in gain order.
- **Notices** (the interface's notice line, and the game log): "Hollin is teaching Kite cooking, up to level 40." once per teacher, learner
  and trade each session; "Kite has learned all the cooking Hollin can teach." when the learner reaches the stop level.
- **A loss:** when one of the player's people dies, each living one with at least a day at lessons together (a bond of a day or more,
  either one the teacher) gets the notice "Kite has lost Hollin, after 3 days at lessons together." Once, at the snapshot that sees the death.
- **Daily log line** (the game log only): at the first snapshot of a new game day, "Lessons on day 12: Hollin taught Kite cooking for 2.4
  hours; ..." for the day before, the time each pair and trade spent at lessons (counted as bonds count it); omits entries under three game minutes and skips empty days.

## Gain log (phase 1, a test build)

Changes nothing in play. With **Log experience gains (test)** on, an experience filter (`IExperienceFilter`) sees every skill gain the
game makes, passes it on unchanged and counts it. Once a minute of game time at normal speed (1,800 ticks) it writes a block to the game's
log (`log.txt` next to the game's executable), each line starting `mod       apprenticeship.mod:`:

| Line | What |
| --- | --- |
| `gains: tick T, day D, over S s of game time (K keys)` | the block's header |
| `gain  <name> \| <skill> \| <source> \| n= xp= avg= lvl=` | one of the player's people: gains of one skill from one source, their count, total and mean amount, and the level now; ` teachable` marks the skills squad teaching will boost |
| `other <skill> \| <source> \| n= xp=` | everyone else's gains of one skill from one source, summed |
| `state <name> \| ...` | each of the player's people: squad, movement task, AI task, operating a machine and which, job count, orders, asleep, down, in combat, held (bed, cage), position |

Amounts are those the game's curve takes, after the XP settings. The `state` lines are for working out who counts as idle (design, "What
Meitou already gives us").

## Masters API

For other mods: read-only facts about the five masters (design, "Part 2: the masters"), so a mod can gossip about them or mark them on
a map. Apprenticeship needs no other mod; a reader should need no Apprenticeship either, so find it by reflection and carry on when it is
missing:

```csharp
static readonly Type? Masters = AppDomain.CurrentDomain.GetAssemblies()
    .FirstOrDefault(a => a.GetName().Name == "Apprenticeship")?.GetType("Apprenticeship.MastersApi");

var rows = Masters?.GetMethod("Rows")?.Invoke(null, null) as IEnumerable<IReadOnlyDictionary<string, object>>;
```

Look it up on first use, not in your mod's `Initialize` (mods load in any order). Safe from any thread; nothing throws. `Version` goes up
when something is added; nothing is removed or changes meaning.

| Member | What |
| --- | --- |
| `int Version` (const) | 1 |
| `IReadOnlyList<MasterView> All` | The five masters, in a fixed order, in the game or not |
| `IReadOnlyList<IReadOnlyDictionary<string, object>> Rows()` | `All` as plain rows: `Id`, `Name`, `Skills` (comma-separated), `Region`, `Place`, `InGame`, `Alive`, `Settled` |
| `MasterView? Find(string id)` | One master by id; null for an unknown id |
| `IReadOnlyList<MasterView> Teaching(string skill)` | The living masters in the game who teach a skill (skill-screen name, any case) |
| `int Revision` | Goes up on every change, for caching |

A master: `Id` (stable: `machinist`, `smith`, `surgeon`, `farmer`, `fighter`; names may change), `Name`, `Skills` (skill-screen names, e.g.
`Weapon Smith`, `Field Medic`, `Melee Defence`), `Region`, `Place` (their home town, or where they settled), `InGame`, `Alive`, `Settled`.

**In this version the masters are not placed in the world yet**, so every master reads `InGame` false and `Teaching` is empty: talk about
a master only once `InGame` is true.

## Work Bars

[Work Bars 0.2.0](https://github.com/Meitou-Modding-Ecosystem/WorkBars/blob/work-bars-v0.2.0/WorkBars/WorkBarsApi.cs)
exposes `WorkBars.WorkBarsApi` in assembly `WorkBars`. The link checks the public static integer field `Version` (at least 1)
and calls `AddCaption(Func<World, CharacterId, string?>)`. Return null to leave a bar alone. Work Bars adds the parentheses
and only calls the provider for characters who already have a bar.

When that API is available, `WorkBarsLink` finds its `WorkBarsApi` by reflection at the first snapshot and adds one caption: a
learner whose gain was boosted in the last second has "Hollin x1.75" after the bar's caption ("Dried meat (Hollin x1.75)"; the bar
cuts off both ends of a longer text); everyone else has none. The link registers once for the mod and forwards to the running world's teaching system, so a load adds
no second caption. Without Work Bars, or with an older one, nothing changes.

## The Wasteland Remembers

Apprenticeship needs no other mod. When The Wasteland Remembers (TWR) is loaded, `TwrLink` finds its `WastelandApi` by reflection on first
use and calls it from the serial step; each call checks TWR's `Version` and does nothing on a TWR too old for it.

| When | Call (TWR version) |
| --- | --- |
| Each snapshot, for each pair taught since the last | `Teaching(teacher, learner, skill, seconds)` (8): lasting ids, the skill-screen name, game seconds since the last snapshot (a pair with a boosted gain in that time counts for all of it) |
| A learner graduates (once per pair and trade per session) | `Graduated(teacher, learner, skill)` (8): TWR writes the History line |
| A master's lesson | `MasterLesson(student, master, skill, town)` (8), else `Note` with the same line (1). Not called until the masters are in the world |
| A master settles or dies | `Report` (2), lines in `MasterNews`. Not called yet |
| A master is placed | `LeaveAloneId` (6). Not called yet |

TWR reads `MastersApi.Rows()` back and talks only about masters with `InGame` and `Alive`.

## Teacher lines and demonstrations

- **Teacher lines:** after every 3 game hours a teacher has spent teaching (every 12 with The Wasteland Remembers loaded, which has its
  own talk), they say a line over their head (`World.Bark`): their first pair's trade lines, then the general ones, in turn
  (`TeacherLines`). Counted as bonds count time. Each line is checked against kenshi.wiki; the pages are next to the lines in
  `TeacherLines.cs` and in docs/design.md under "Feedback". The teacher turns to face the learner first.
- **Demonstrations:** every 30 game seconds of a lesson the teacher turns to face the learner of their first pair and, for 5 seconds,
  plays the clip the learner's work plays (`Demonstrations`): the machine's own clip (stove, forge, bench, drill), else the learner's
  standing work clip; `medic` (kneeling) for building, delivering materials, prospecting and first aid; `stonemine` for dismantling and a
  machine without a clip. Work without a clip only turns the teacher. The clip is `CharacterCold.ModClip`, new in Meitou 0.29 and set
  by reflection: on older releases the teacher only turns. It stops as soon as the lesson does.

- **Tool:** at a machine or rock where the learner holds a tool (a pickaxe, a hoe), the teacher holds the same one while demonstrating:
  the item's mesh on the hand bone (`CharacterCold.SetBoneMesh`), drawn only. It is put away when the clip ends or anything else starts.

## Character panel

Lines under a character's stats (`LessonPanel`, words in `LessonLines`), details in their tooltips. The game puts mods' lines below its own, so a small
panel needs a scroll to see them.

- `Learning: Hollin x1.75` for a learner; `Teaching: Kite, Rook (2 of 3)` for a teacher (only the count when the names don't fit).
- `No lesson: Hollin: too far` (or fighting, not awake, busy, full) for someone at work whom a squadmate within four times the range could
  teach if that one thing were different (`TeachingRules.Missed`: someone in range first, then the nearest).
- `Teaching: No pupils yet` for someone on the Teach here job with nobody to teach.

## Teach here

A button beside the jobs list for anyone more than the "Levels ahead" setting above another of the player's people in some trade. It adds the
job "Teaching here" (task type 5400) at the spot they stand on and turns the jobs switch on. They wait there, free to teach, and walk back
after a fight or an order; jobs above it in the list come first. At the spot the button reads "Stop teaching"; elsewhere it moves the spot
and the job keeps its place in the list. Someone hurt goes to bed first where the game would send them ("Sleep when injured" on, bandaged, a free
bed of the squad's near, not on hold, sneaking or carrying someone) and comes back once healed; if the game hasn't sent them within 5 seconds they
teach on, and get the chance again each game hour. More than 650 m from the spot (the game's own reach for jobs) nobody walks back alone.
`TeachHere` keeps the spots by lasting id, saved under `apprenticeship-posts`. A walk that ends within 5 m has arrived; one that ends
farther off is tried again after 10 seconds. A save loads without the mod.

## Tutorial

Four pages, "Apprenticeship: teaching", at the end of the Tutorials window (F1). `ModContext.AddTutorial` is new in Meitou 0.61 and called by
reflection (`TeachingTutorial`); older releases go without. The pages give the default numbers.

## Settings

Settings screen, Mods page, Apprenticeship:

- **Squad teaching** (on): off stops every lesson at the next gain.
- **Lowest boost** (x1.5, 1.1 to 2.5) and **Top boost** (x1.75, 1.1 to 3): the boost at the smallest gap that teaches and at 40 levels
  ahead, before bonds. A top boost below the lowest counts as the lowest.
- **Teacher range (m)** (15, 5 to 50): how near a teacher must stand.
- **Levels ahead** (10, 5 to 30): how far ahead a teacher must be, and how close to the teacher lessons stop.
- **Pupils per teacher** (3, 0 to 20): 0 removes both limits and hides the tier slider.
- **Levels per pupil** (20, 0 to 100): divide trained level by this value and round down, with at least one place.
  By default, a teacher takes one pupil below 40, two from 40 and three from 60. Set 0 for a fixed class size.
- **Share the bonus** (off): divide the extra XP after bonds, fatigue and machine work. Two pupils splitting x1.75 each get x1.375.
- **Lesson notices** (on, shown while teaching is on): the notices above; they still go to the game log when off.
- **Teachers speak** (on, shown while teaching is on): the teacher lines above.
- **Teachers demonstrate** (on, shown while teaching is on): the demonstrations above.
- **Lessons on the character panel** and **Teach here button** (on, shown while teaching is on). Hiding the button leaves jobs already given.
- **Log experience gains (test)** (off): the gain log above. It sees gains after teaching has multiplied them.

## Code

- `TeachingRules.cs`, `MasterRules.cs`: the rules, free of the engine (the masters' not used yet). `Masters`: the roster. `MastersApi`: the API above. `TwrLink`, `MasterNews`: the soft link to The Wasteland Remembers and what it is told (below). `KenZzzLink`: KenZzz's Tired stacks. `WorkBarsLink`: the caption on Work Bars' bars. `Skills`: engine skills and sources in the rules' terms, and the trades' names. `TeacherLines`: what teachers say. `Demonstrations`: the clip a teacher shows and turning to the learner.
- `TeachingSystem`: the snapshot, the filter, the notices and saving bonds. `Bonds`: days at lessons per pair. `Availability`: idle, awake, in a fight.
- `TeachHere`: the job, its spots and their save. `LessonPanel`: the panel lines and the button. `TeachingTutorial`: the F1 pages.
- `GainLogSystem`: the phase 1 filter and log. `GainTally`: gains counted from any thread, drained by the serial step.
- Tests (`Apprenticeship.Tests`): the rules, the mappings, and teaching and the gain log in synthetic worlds with the real engine; no game install.
