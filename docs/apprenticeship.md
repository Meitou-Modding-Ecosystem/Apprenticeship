# Apprenticeship

What the mod does in this version. The plan and the open questions: [design.md](design.md).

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

## Settings

Settings screen, Mods page, Apprenticeship:

- **Log experience gains (test)** (off): the gain log above.

## Code

- `TeachingRules.cs`: the rules, free of the engine. `Skills`: engine skills and sources in the rules' terms.
- `GainLogSystem`: the phase 1 filter and log. `GainTally`: gains counted from any thread, drained by the serial step.
- Tests (`Apprenticeship.Tests`): the rules, the mappings, and the gain log in a synthetic world with the real engine; no game install.
