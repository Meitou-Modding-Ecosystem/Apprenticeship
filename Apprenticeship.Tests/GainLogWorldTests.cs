using Meitou.Data.Gameplay.Bodies;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Navigation;

namespace Apprenticeship.Tests;

/// <summary>
/// The phase 1 gain log in a synthetic world with the real engine: it never changes a gain, and logs only while its setting is on.
/// </summary>
public class GainLogWorldTests
{
    [Fact]
    public void Gains_pass_unchanged_and_are_logged_once_a_minute()
    {
        var log = new List<string>();
        var (world, stats) = World(new ApprenticeshipSettings { LogGains = true }, log);
        var plain = new CharacterStats();
        float before = stats[StatsEnumerated.Cooking];

        world.RunTick();
        float after = stats.Gain(StatsEnumerated.Cooking, 2);
        Assert.Equal(plain.Gain(StatsEnumerated.Cooking, 2), after);   // the same as an unfiltered character
        Assert.True(after > before);

        world.RunTicks(GainLogSystem.Every);
        Assert.Contains(log, l => l.StartsWith("gains: ", StringComparison.Ordinal));
        Assert.Contains(log, l => l.StartsWith("gain  Kite | Cooking | Other | n=1", StringComparison.Ordinal) && l.EndsWith(" teachable", StringComparison.Ordinal));
        Assert.Contains(log, l => l.StartsWith("state Kite | ", StringComparison.Ordinal));
    }

    [Fact]
    public void Nothing_is_logged_while_the_setting_is_off()
    {
        var log = new List<string>();
        var (world, stats) = World(new ApprenticeshipSettings(), log);
        world.RunTick();
        stats.Gain(StatsEnumerated.Cooking, 2);
        world.RunTicks(GainLogSystem.Every * 2);
        Assert.Empty(log);
    }

    static (World, CharacterStats) World(ApprenticeshipSettings settings, List<string> log)
    {
        var world = new World(new WorldSettings(), new OpenGroundWalkability((_, _) => 0));
        world.AddSystem(new GainLogSystem(settings, log.Add));
        var stats = new CharacterStats();
        world.Characters.Spawn(new CharacterHot { Health = 100 },
            new CharacterCold { Name = "Kite", IsPlayer = true, Stats = stats, Medical = new MedicalState([]) }, 0);
        return (world, stats);
    }
}
