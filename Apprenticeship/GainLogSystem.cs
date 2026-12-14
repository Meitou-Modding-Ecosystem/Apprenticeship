using System.Globalization;
using System.Text;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Movement;
using GainKey = (Meitou.Simulation.CharacterId Who, Meitou.Data.Gameplay.Bodies.StatsEnumerated Skill, Meitou.Simulation.Bodies.ExperienceSource Source);

namespace Apprenticeship;

/// <summary>
/// Phase 1 (docs/apprenticeship.md "Gain log"): an experience filter that changes nothing and, while <see cref="ApprenticeshipSettings.LogGains"/>
/// is on, counts every gain and once a minute of game time writes the counts and the player's people's state to the game log.
/// </summary>
public sealed class GainLogSystem(ApprenticeshipSettings settings, Action<string> log) : IExperienceFilter
{
    /// <summary>
    /// Ticks between log blocks: a minute at normal speed (30 ticks a second).
    /// </summary>
    public const int Every = 1800;

    readonly GainTally<GainKey> _tally = new();
    long _since = -1;

    /// <summary>
    /// The gain unchanged; counted while the log is on. Any thread: only the tally is touched.
    /// </summary>
    public float Gain(World world, in ExperienceGain gain)
    {
        if (settings.LogGains) _tally.Add((gain.Character, gain.Skill, gain.Source), gain.Amount);
        return gain.Amount;
    }

    /// <summary>
    /// Once every <see cref="Every"/> ticks while the log is on, writes the block.
    /// </summary>
    public void SlowWorld(World world)
    {
        if (!settings.LogGains)
        {
            if (_since >= 0) _tally.Drain();
            _since = -1;
            return;
        }

        if (_since < 0) _since = world.Tick;
        if (world.Tick - _since < Every) return;

        foreach (var line in Block(world, _tally.Drain(), world.Tick - _since)) log(line);
        _since = world.Tick;
    }

    /// <summary>
    /// The log block: a header, one line per player character and skill and source with its count and total, one line per skill and
    /// source summed over everyone else, and one state line per player character.
    /// </summary>
    static IEnumerable<string> Block(World world, Dictionary<GainKey, GainTally<GainKey>.Total> totals, long ticks)
    {
        var chars = world.Characters;
        var inv = CultureInfo.InvariantCulture;
        yield return string.Format(inv, "gains: tick {0}, day {1:0.00}, over {2:0}s of game time ({3} keys)", world.Tick, world.GameHours / 24,
            ticks * world.TickSeconds, totals.Count);

        var others = new Dictionary<(StatsEnumerated, ExperienceSource), (int Count, double Amount)>();
        foreach (var ((who, skill, source), t) in totals.OrderBy(k => k.Key.Who.Slot).ThenBy(k => k.Key.Skill).ThenBy(k => k.Key.Source))
        {
            var cold = chars.TryResolveNext(who, out int slot) ? chars.Cold(slot) : null;
            if (cold is { IsPlayer: true })
            {
                float level = cold.Stats?[skill] ?? float.NaN;
                yield return string.Format(inv, "gain  {0} | {1} | {2} | n={3} xp={4:0.####} avg={5:0.######} lvl={6:0.00}{7}", cold.Name, skill,
                    source, t.Count, t.Amount, t.Amount / t.Count, level, Skills.Teachable(skill) is null ? "" : " teachable");
            }
            else
            {
                others.TryGetValue((skill, source), out var o);
                others[(skill, source)] = (o.Count + t.Count, o.Amount + t.Amount);
            }
        }

        foreach (var ((skill, source), o) in others.OrderBy(k => k.Key.Item1).ThenBy(k => k.Key.Item2))
            yield return string.Format(inv, "other {0} | {1} | n={2} xp={3:0.####}", skill, source, o.Count, o.Amount);

        for (int slot = 0; slot < chars.Previous.Length; slot++)
        {
            if (chars.Cold(slot) is not { IsPlayer: true } cold || !chars.Previous[slot].Alive) continue;
            yield return State(world, slot, cold);
        }
    }

    /// <summary>
    /// What a player character is doing, for working out who counts as idle (phase 2).
    /// </summary>
    static string State(World world, int slot, CharacterCold cold)
    {
        var hot = world.Characters.Previous[slot];
        var sb = new StringBuilder();
        sb.Append(CultureInfo.InvariantCulture, $"state {cold.Name} | squad={cold.SquadId} task={(CharacterTask)hot.Task} ai={cold.Running?.Row.ToString() ?? "-"}");
        sb.Append(CultureInfo.InvariantCulture, $" operating={cold.Operating} site={cold.OperateSite ?? "-"} jobs={cold.Jobs.Count} orders={cold.Orders}");
        sb.Append(CultureInfo.InvariantCulture, $" asleep={Meitou.Simulation.Carrying.CarrySystem.Asleep(world.Characters, slot)} down={CharacterFacts.Down(cold)}");
        sb.Append(CultureInfo.InvariantCulture, $" combat={cold.CombatRunning} held={cold.InSomething}");
        sb.Append(CultureInfo.InvariantCulture, $" pos=({hot.Position.X:0},{hot.Position.Z:0})");
        return sb.ToString();
    }
}
