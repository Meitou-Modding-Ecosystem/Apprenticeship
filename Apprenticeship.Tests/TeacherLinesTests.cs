using Xunit;

namespace Apprenticeship.Tests;

public sealed class TeacherLinesTests
{
    [Fact]
    public void Every_taught_skill_has_a_line_of_its_own()
    {
        foreach (var stat in Skills.Taught) Assert.NotEmpty(TeacherLines.For(Skills.Teachable(stat)!));
    }

    [Fact]
    public void A_teacher_goes_through_the_trades_lines_then_the_general_ones_and_round_again()
    {
        var all = TeacherLines.For("Robotics").Concat(TeacherLines.General).ToArray();
        for (int n = 0; n < all.Length * 2; n++) Assert.Equal(all[n % all.Length], TeacherLines.Line("Robotics", n));
        Assert.Equal(TeacherLines.General[0], TeacherLines.Line("Unknown", 0));
    }

    [Fact]
    public void Lines_are_rarer_with_TWR()
    {
        Assert.Equal(TeacherLines.Hours, TeacherLines.Every(false));
        Assert.Equal(TeacherLines.Hours * TeacherLines.TwrRarer, TeacherLines.Every(true));
    }
}
