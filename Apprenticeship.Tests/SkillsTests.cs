using Meitou.Data.Gameplay.Bodies;
using Meitou.Simulation.Bodies;

namespace Apprenticeship.Tests;

public class SkillsTests
{
    [Fact]
    public void Every_teachable_skill_has_exactly_one_engine_stat()
    {
        var mapped = Enum.GetValues<StatsEnumerated>().Select(Skills.Teachable).OfType<string>().ToList();
        Assert.Equal(TeachingRules.Teachable.Order(StringComparer.Ordinal), mapped.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Combat_skills_are_not_teachable()
    {
        Assert.Null(Skills.Teachable(StatsEnumerated.Katanas));
        Assert.Null(Skills.Teachable(StatsEnumerated.Dodge));
    }

    [Theory]
    [InlineData(ExperienceSource.Work, GainSource.Work)]
    [InlineData(ExperienceSource.Building, GainSource.Building)]
    [InlineData(ExperienceSource.FirstAid, GainSource.FirstAid)]
    [InlineData(ExperienceSource.Training, GainSource.Other)]
    [InlineData(ExperienceSource.Combat, GainSource.Other)]
    public void Sources_map_to_the_rules(ExperienceSource source, GainSource expected) => Assert.Equal(expected, Skills.Source(source));

    [Fact]
    public void The_tally_counts_every_gain_from_many_threads()
    {
        var tally = new GainTally<int>();
        Parallel.For(0, 10_000, i => tally.Add(i % 3, 0.5f));
        var totals = tally.Drain();
        Assert.Equal(10_000, totals.Values.Sum(t => t.Count));
        Assert.Equal(5_000, totals.Values.Sum(t => t.Amount), 3);
        Assert.Empty(tally.Drain());
    }
}
