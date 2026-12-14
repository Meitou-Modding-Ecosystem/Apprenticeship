namespace Apprenticeship.Tests;

public class MasterRulesTests
{
    static readonly MasterSettings S = new();
    static readonly Master Smith = new("Old Ashwright", ["Weapon Smith", "Armour Smith", "Crossbow Smith"], 100, "Ashlands");

    static StudentHistory Had(string master, params string[] skills) =>
        new(new Dictionary<string, IReadOnlySet<string>> { [master] = new HashSet<string>(skills) });

    [Theory]
    [InlineData(40, 10)]
    [InlineData(85, 10)]
    [InlineData(95, 5)]                                    // only 5 left to 100
    [InlineData(100, 0)]
    public void A_lesson_is_a_flat_ten_levels_up_to_the_top(float level, float levels) =>
        Assert.Equal(levels, MasterRules.Levels(Smith, level, S), 3);

    [Fact]
    public void The_top_is_the_lower_of_100_and_the_masters_own_level() =>
        Assert.Equal(4, MasterRules.Levels(Smith with { Level = 94 }, 90, S), 3);

    [Fact]
    public void The_second_lesson_costs_more_than_the_first()
    {
        Assert.Equal(25000, MasterRules.Price(Smith, StudentHistory.None, S));
        Assert.Equal(35000, MasterRules.Price(Smith, Had(Smith.Name, "Crossbow Smith"), S));
        Assert.Equal(25000, MasterRules.Price(Smith, Had("Someone Else", "Cooking"), S));   // each master counts their own
    }

    [Theory]
    [InlineData("Cooking", 70, 100000, LessonRefusal.NotTheirSkill)]
    [InlineData("Armour Smith", 35, 100000, LessonRefusal.TooGreen)]
    [InlineData("Armour Smith", 100, 100000, LessonRefusal.NothingLeftToTeach)]
    [InlineData("Armour Smith", 70, 24999, LessonRefusal.CannotPay)]
    [InlineData("Armour Smith", 40, 25000, LessonRefusal.None)]
    public void A_master_turns_students_away_for_a_reason(string skill, float level, int cats, LessonRefusal expected) =>
        Assert.Equal(expected, MasterRules.Check(Smith, skill, level, StudentHistory.None, cats, S));

    [Fact]
    public void Two_lessons_per_master_each_in_a_different_skill()
    {
        var once = Had(Smith.Name, "Armour Smith");
        Assert.Equal(LessonRefusal.AlreadyTaught, MasterRules.Check(Smith, "Armour Smith", 70, once, 100000, S));
        Assert.Equal(LessonRefusal.None, MasterRules.Check(Smith, "Weapon Smith", 70, once, 100000, S));
        Assert.Equal(LessonRefusal.CannotPay, MasterRules.Check(Smith, "Weapon Smith", 70, once, 30000, S));

        var twice = Had(Smith.Name, "Armour Smith", "Weapon Smith");
        Assert.Equal(LessonRefusal.TaughtEnough, MasterRules.Check(Smith, "Crossbow Smith", 70, twice, 100000, S));
    }

    [Fact]
    public void The_second_lesson_is_the_last_and_earns_the_parting_remark()
    {
        Assert.False(MasterRules.Last(Smith, StudentHistory.None, S));
        Assert.True(MasterRules.Last(Smith, Had(Smith.Name, "Crossbow Smith"), S));
    }
}
