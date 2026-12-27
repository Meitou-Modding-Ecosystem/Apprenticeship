# Play test

A checklist for testing a beta build of squad teaching in the game. It takes about an hour; the F10 menu does the slow parts. Tick each
check and note anything that looks wrong.

## Install

1. Download the newest `Apprenticeship-<version>-beta.<commit>.zip` from the `apprenticeship-beta` release, and optionally Work Bars'
   `WorkBars-beta.zip` from its `work-bars-beta` release.
2. Close the game. Extract each zip into Kenshi's `mods` folder, so that you get `mods\Apprenticeship\Apprenticeship.dll` (and
   `mods\WorkBars\WorkBars.dll`).
3. Open the Meitou launcher, tick Apprenticeship (and Work Bars) in the mod list, and play. Meitou 0.23.0 or newer.
4. Settings screen, Mods page, Apprenticeship: turn on **Log experience gains (test)**. It writes a summary of every skill gain to `log.txt` (next
   to `MeitouClient.exe`) once a minute; that file is what to send back.

## Set up (F10)

Start a new game and get **four** people into your squad (F10 > Squad / Faction > Recruit, or the Spawn window with the player faction). Call
them Teacher, Near, Far and Patient below. Then in F10 > Characters (Edit characters), set:

| Who | Field Medic | Engineer |
| --- | --- | --- |
| Teacher | 50 | 50 |
| Near | 10 | 10 |
| Far | 10 | 10 |

- F10 > Squad / Faction: add money and unlock all research. F10 > Items: give Near and Far First Aid Kits, and the squad Building
  Materials.
- **Don't** use Gigachad mode or Max skills: they set every skill, and the test needs these exact levels.
- Move instantly (F10 > Cheats) is fine for getting people into place.
- For the full bonus, keep the teacher **idle**: standing or wandering, not working a machine, not in a bed, not carried, not fighting. Within 15 m
  of the learner. Leave Teacher standing with no job.

## Checks

1. **Lesson starts.** F10 > Combat: damage Patient. Near treats Patient with Teacher standing next to them.
   - [ ] Notice: "Teacher is teaching Near field medicine, up to level 40."
2. **Faster learning.** Damage Patient again. Near treats one wound with Teacher close; then Far treats the same kind of wound with Teacher
   far away (over 15 m away, even in another building).
   - [ ] In `log.txt`, the `gain` lines' `avg` for Near's Medic is about 1.75 times Far's (a 40-level gap gives the top boost).
3. **Work Bars** (if installed). While Near is learning:
   - [ ] Near's work bar says "(Teacher x1.75)" or similar. It goes away when the lesson stops.
4. **Building.** Place any building that takes Building Materials. Near builds it with Teacher standing nearby.
   - [ ] Notice: "Teacher is teaching Near engineering, up to level 40."
5. **Unrelated work.** Have Teacher build or run another machine while Far works.
   - [ ] No lesson notice for Far, and no Work Bars caption.
6. **Teacher lines.** Keep a lesson going for 3 game hours without TWR (watch the clock; play at top speed).
   - [ ] Teacher says a line over their head about the trade, roughly every 3 game hours of teaching.
   - [ ] Settings > Teachers speak off: no more lines.
7. **Demonstrations** (Meitou 0.29). While a lesson runs, watch the teacher for 30 seconds at normal speed.
   - [ ] Every 30 seconds or so the teacher turns to face the learner and, for about 5 seconds, plays the learner's work animation:
     kneeling for building and first aid, the machine's own animation for cooking, smithing, research and the ore drill.
   - [ ] Try a few trades. Note any that look wrong (wrong clip, a T-pose, floating) and which trade it was.
   - [ ] Give the teacher an order mid-demonstration: they stop within a second and obey.
   - [ ] Settings > Teachers demonstrate off: no more demonstrations.
8. **Graduation.** Edit characters: Near's Field Medic to 39. Teach until it passes 40.
   - [ ] Notice: "Near has learned all the field medicine Teacher can teach." After that, Near learns at the normal speed from Teacher.
9. **Daily log line.** Let a game midnight pass after some lessons.
   - [ ] `log.txt` has "Lessons on day N: Teacher taught Near field medicine for X hours; ...".
   - Skipping time (F10 time of day) counts as at most an hour of lessons. That is on purpose.
10. **Save and load.** Save, quit to the menu, load the save, and teach again.
   - [ ] No errors; the lesson notice appears once again; the Work Bars number is the same as before (bonds are saved).
11. **Settings.** Settings, Mods page, Apprenticeship.
    - [ ] Squad teaching off: no lessons, no captions. On again: lessons come back.
    - [ ] Top boost 2.0: the caption shows a bigger number. Teacher range 5 m: Teacher has to stand close.

## Longer checks (optional)

- **Group size.** Put four level 10 workers in range of one idle teacher. At 35, 40 and 60, check one, two and three
  workers get bonuses. Start another worker and check no pupil
  loses their place. Stop a pupil and check the next worker takes it. Try 0 for unlimited and a fixed limit of two.
- **Sharing.** With two pupils and a fresh level 50 teacher, turn sharing on. Each level 10 pupil should get x1.375.
- **Same machine.** Turn sharing off. Work one machine together, then separate machines of the same kind. Expect x1.375,
  then normal XP. The teacher should keep working without turning.
- **Work For Cats.** Compare a paid worker alone and with an idle teacher. Check the skill gains and unchanged pay.
  Give the teacher a different paid station and check the bonus stops. Repeat with the mod removed using normal work.
- **Squad animals.** Give an idle squad animal higher Cooking than the cook and the teacher. With only the animal nearby,
  check that the cook gets no lesson. Bring the eligible teacher back and check that the notice names the teacher.

- **Bonds.** After a game day or more of lessons between the same two people, the caption's number is a little higher than at the start
  (about +0.025 a day, up to +0.25 after ten).
- **A loss.** After a day or more of lessons together, kill Teacher (dev console, Insert: select Teacher, type `kill`).
  - [ ] Notice: "Near has lost Teacher, after 1 day at lessons together."
- **KenZzz** loaded: a Weary teacher gives half the boost, a Spent one a quarter (the Work Bars number shows it).
- **Fiefdom** loaded: a squadmate settled in a Fiefdom town gets no lessons and teaches no one; rejoined, they teach again.
- **The Wasteland Remembers** loaded: teacher lines are a quarter as frequent; lessons and graduations require WastelandApi 8 or newer to show up in TWR's records.

## Send back

- `log.txt` from the session (next to `MeitouClient.exe`).
- Anything that looked wrong or felt off, with the check's number. A screenshot helps.
- Whether the lessons feel right: too slow, too fast, the teacher lines too frequent or too rare.
