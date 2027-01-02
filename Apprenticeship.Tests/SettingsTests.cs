namespace Apprenticeship.Tests;

/// <summary>
/// The player's settings as the rules see them (docs/apprenticeship.md "Settings").
/// </summary>
public class SettingsTests
{
    [Fact]
    public void The_defaults_are_the_rules_defaults()
    {
        var rules = new ApprenticeshipSettings().Rules();
        var plain = new TeachingSettings();
        Assert.Equal(plain.MinMultiplier, rules.MinMultiplier);
        Assert.Equal(plain.MaxMultiplier, rules.MaxMultiplier);
        Assert.Equal(plain.Range, rules.Range);
        Assert.Equal(plain.MinGap, rules.MinGap);
        Assert.Equal(plain.StopsBelow, rules.StopsBelow);
        Assert.True(rules.Enabled);
    }

    [Fact]
    public void The_sliders_set_the_rules()
    {
        var rules = new ApprenticeshipSettings { LowestBoost = 1.2f, TopBoost = 2.5f, TeacherRange = 30, LevelsAhead = 20 }.Rules();
        Assert.Equal(1.2f, rules.MinMultiplier);
        Assert.Equal(2.5f, rules.MaxMultiplier);
        Assert.Equal(300, rules.Range);
        Assert.Equal(20, rules.MinGap);
        Assert.Equal(20, rules.StopsBelow);
    }

    [Fact]
    public void A_top_boost_below_the_lowest_is_raised_to_it() =>
        Assert.Equal(2f, new ApprenticeshipSettings { LowestBoost = 2f, TopBoost = 1.5f }.Rules().MaxMultiplier);
}
