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
        Assert.Equal(45, lesson?.StopLevel);                 // 55 - 10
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
    [InlineData(25, 0, 1.625)]
    [InlineData(40, 0, 1.75)]
    [InlineData(90, 0, 1.75)]                          // never past the maximum
    [InlineData(40, 5, 1.875)]                         // half a full bond
    [InlineData(40, 50, 2.0)]                          // the bond's bonus is capped
    public void The_multiplier_grows_with_the_gap_and_the_bond(float gap, float bondDays, float expected) =>
        Assert.Equal(expected, TeachingRules.Multiplier(gap, bondDays, S), 3);

    [Fact]
    public void A_lesson_multiplies_the_amount() => Assert.Equal(3f, TeachingRules.Apply(1.5f, new Lesson(1, 2f, 45)));

    [Fact]
    public void Graduation_is_the_stop_level()
    {
        Assert.False(TeachingRules.Graduated(44.9f, 55, S));
        Assert.True(TeachingRules.Graduated(45, 55, S));
    }

    [Fact]
    public void Turned_off_means_no_lessons() =>
        Assert.Null(TeachingRules.Find("Cooking", GainSource.Work, 10, [Free(1, 80)], NoBond, S with { Enabled = false }));

    [Theory]
    [InlineData(0, 2f)]
    [InlineData(1, 2f)]                                       // Drowsy
    [InlineData(2, 1.5f)]                                     // Weary: -50% of the boost
    [InlineData(3, 1.25f)]                                    // Spent: -75%
    [InlineData(9, 1.25f)]                                    // past the list: its last
    public void A_tired_teacher_loses_part_of_the_boost(int stacks, float times) =>
        Assert.Equal(times, TeachingRules.Tired(2f, stacks, new TeachingSettings()), 4);

    [Fact]
    public void Tiredness_never_slows_a_learner_below_the_normal_rate() =>
        Assert.True(TeachingRules.Tired(1.5f, 3, new TeachingSettings { TiredCuts = [0, 1, 1, 2] }) >= 1);
}
