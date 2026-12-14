namespace Apprenticeship.Tests;

public class TeachingRulesTests
{
    static readonly TeachingSettings S = new();
    static float NoBond(int _) => 0;
    static Candidate Free(int id, float level, float distance = 50) => new(id, level, distance, Idle: true, Awake: true, InCombat: false);

    [Fact]
    public void The_most_skilled_free_teacher_in_range_teaches()
    {
        var lesson = TeachingRules.Find("Weapon Smith", GainSource.Work, 20,
            [Free(1, 45), Free(2, 60, distance: 400), Free(3, 55), Free(4, 70) with { Idle = false }], NoBond, S);
        Assert.Equal(3, lesson?.Teacher);              // 2 is out of range, 4 is busy
        Assert.Equal(45, lesson?.Cap);                 // 55 - 10
    }

    [Theory]
    [InlineData("Katanas", GainSource.Work)]           // combat skills are left to sparring mods
    [InlineData("Weapon Smith", GainSource.Other)]     // only gains from doing the work
    public void No_lesson_for_combat_or_other_gains(string skill, GainSource source) =>
        Assert.Null(TeachingRules.Find(skill, source, 10, [Free(1, 80)], NoBond, S));

    [Theory]
    [InlineData(45, 40)]                               // only 5 ahead: under the minimum gap
    [InlineData(55, 45)]                               // learner already at the stop level
    public void No_lesson_without_enough_gap(float teacher, float learner) =>
        Assert.Null(TeachingRules.Find("Cooking", GainSource.Work, learner, [Free(1, teacher)], NoBond, S));

    [Fact]
    public void Asleep_or_fighting_teachers_do_not_teach()
    {
        Assert.Null(TeachingRules.Find("Cooking", GainSource.Work, 10, [Free(1, 60) with { Awake = false }], NoBond, S));
        Assert.Null(TeachingRules.Find("Cooking", GainSource.Work, 10, [Free(1, 60) with { InCombat = true }], NoBond, S));
    }

    [Fact]
    public void Ties_never_depend_on_list_order()
    {
        var a = TeachingRules.Find("Farming", GainSource.Work, 10, [Free(7, 50), Free(3, 50)], NoBond, S);
        var b = TeachingRules.Find("Farming", GainSource.Work, 10, [Free(3, 50), Free(7, 50)], NoBond, S);
        Assert.Equal(3, a?.Teacher);
        Assert.Equal(a, b);
    }

    [Theory]
    [InlineData(10, 0, 1.5)]
    [InlineData(25, 0, 1.75)]
    [InlineData(40, 0, 2.0)]
    [InlineData(90, 0, 2.0)]                           // never past the maximum
    [InlineData(40, 5, 2.125)]                         // half a full bond
    [InlineData(40, 50, 2.25)]                         // the bond's bonus is capped
    public void The_multiplier_grows_with_the_gap_and_the_bond(float gap, float bondDays, float expected) =>
        Assert.Equal(expected, TeachingRules.Multiplier(gap, bondDays, S), 3);

    [Fact]
    public void A_lesson_multiplies_the_gain_and_only_ever_lowers_the_cap()
    {
        var lesson = new Lesson(1, 2f, 45);
        Assert.Equal((2f, 45f), TeachingRules.Apply(1f, 101f, lesson));
        Assert.Equal((2f, 30f), TeachingRules.Apply(1f, 30f, lesson));   // another mod's lower cap stands
    }

    [Fact]
    public void Graduation_is_the_stop_level()
    {
        Assert.False(TeachingRules.Graduated(44.9f, 55, S));
        Assert.True(TeachingRules.Graduated(45, 55, S));
    }

    [Fact]
    public void Turned_off_means_no_lessons() =>
        Assert.Null(TeachingRules.Find("Cooking", GainSource.Work, 10, [Free(1, 80)], NoBond, S with { Enabled = false }));
}

public class MasterRulesTests
{
    static readonly MasterSettings S = new();
    static readonly Master Smith = new("Old Mara", "Armour Smith", 85, "Stack", MinStudentLevel: 15);

    [Theory]
    [InlineData(0, 500)]
    [InlineData(10, 2000)]
    [InlineData(30, 8000)]
    [InlineData(50, 18000)]
    public void The_price_rises_with_the_student(float level, int cats) => Assert.Equal(cats, MasterRules.Price(level, S));

    [Fact]
    public void Lessons_give_fewer_levels_as_the_student_improves_and_stop_short_of_the_master()
    {
        Assert.Equal(5, MasterRules.Levels(0, Smith, S), 3);
        Assert.Equal(3, MasterRules.Levels(40, Smith, S), 3);
        Assert.Equal(1.1, MasterRules.Levels(78, Smith, S), 3);  // 5 falling to 1 by level 80
        Assert.Equal(2, MasterRules.Levels(43, Smith with { Level = 50 }, S), 3);   // room is only 50 - 5 - 43
        Assert.Equal(0, MasterRules.Levels(80, Smith, S), 3);
    }

    [Theory]
    [InlineData("Weapon Smith", 30, null, 100000, LessonRefusal.NotTheirSkill)]
    [InlineData("Armour Smith", 10, null, 100000, LessonRefusal.TooGreen)]
    [InlineData("Armour Smith", 80, null, 100000, LessonRefusal.NothingLeftToTeach)]
    [InlineData("Armour Smith", 30, 3f, 100000, LessonRefusal.TooSoon)]
    [InlineData("Armour Smith", 30, null, 100, LessonRefusal.CannotPay)]
    [InlineData("Armour Smith", 30, 8f, 100000, LessonRefusal.None)]
    public void A_master_turns_students_away_for_a_reason(string skill, float level, float? days, int cats, LessonRefusal expected) =>
        Assert.Equal(expected, MasterRules.Check(Smith, skill, level, days, cats, S));
}
