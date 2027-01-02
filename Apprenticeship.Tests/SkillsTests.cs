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

    /// <summary>
    /// The skills screen's names, as The Wasteland Remembers reads them in its teaching calls and the masters API (the game's own labels;
    /// "Crossbow Smith" and "Engineer", not "Bow Smith" and "Engineering").
    /// </summary>
    static readonly HashSet<string> ScreenNames =
    [
        "Strength", "Dexterity", "Toughness", "Perception", "Melee Attack", "Melee Defence", "Dodge", "Martial Arts", "Katanas", "Sabres",
        "Hackers", "Heavy Weapons", "Blunt", "Polearms", "Crossbows", "Precision Shooting", "Turrets", "Athletics", "Swimming", "Stealth",
        "Assassination", "Lockpicking", "Thievery", "Field Medic", "Engineer", "Robotics", "Science", "Weapon Smith", "Armour Smith",
        "Crossbow Smith", "Labouring", "Farming", "Cooking",
    ];

    [Fact]
    public void Every_skill_name_sent_to_other_mods_is_the_skills_screens()
    {
        foreach (var name in Enum.GetValues<StatsEnumerated>().Select(Skills.Teachable).OfType<string>()) Assert.Contains(name, ScreenNames);
        foreach (var name in Masters.Roster.SelectMany(m => m.Skills)) Assert.Contains(name, ScreenNames);
    }
}
