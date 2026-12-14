namespace Apprenticeship.Tests;

// Stand-ins with the shape of TWR's WastelandApi (plain types, static), one current and one too old for most calls.
public static class FakeTwr
{
    public const int Version = 7;
    public static readonly List<string> Calls = [];
    public static bool Note(string text) { Calls.Add($"note {text}"); return true; }
    public static bool LeaveAloneId(ulong id, string source) { Calls.Add($"leave {id} {source}"); return true; }
    public static bool Report(string kind, string place, string faction, string text, int weight, string source)
    {
        Calls.Add($"report {kind} {place} {weight} {source}");
        return place != "Nowhere";
    }
}

public static class OldTwr
{
    public const int Version = 1;
    public static bool Note(string text) => true;
}

[Collection(nameof(TwrLinkTests))]
public class TwrLinkTests
{
    public TwrLinkTests() => FakeTwr.Calls.Clear();

    [Fact]
    public void Without_TWR_everything_is_false_and_nothing_throws()
    {
        var link = new TwrLink(() => null);
        Assert.Equal(0, link.Version);
        Assert.False(link.Note("x"));
        Assert.False(link.LeaveAlone(5));
        Assert.False(link.Report(TwrLink.DiedKind, "Admag", "x", 50));
    }

    [Fact]
    public void A_lookup_that_throws_counts_as_no_TWR() =>
        Assert.Equal(0, new TwrLink(() => throw new InvalidOperationException()).Version);

    [Fact]
    public void With_TWR_the_calls_go_through_with_our_id_as_the_source()
    {
        var link = new TwrLink(() => typeof(FakeTwr));
        Assert.True(link.LeaveAlone(42));
        Assert.True(link.Note("Kite took a lesson."));
        Assert.True(link.Report(TwrLink.SettledKind, "Admag", "x", 40));
        Assert.Equal(["leave 42 apprenticeship.mod", "note Kite took a lesson.", "report master-settled Admag 40 apprenticeship.mod"], FakeTwr.Calls);
    }

    [Fact]
    public void TWRs_answer_comes_back() =>
        Assert.False(new TwrLink(() => typeof(FakeTwr)).Report(TwrLink.DiedKind, "Nowhere", "x", 50));

    [Fact]
    public void A_TWR_too_old_for_a_call_is_not_called()
    {
        var link = new TwrLink(() => typeof(OldTwr));
        Assert.True(link.Note("x"));
        Assert.False(link.LeaveAlone(1));
        Assert.False(link.Report(TwrLink.DiedKind, "Admag", "x", 50));
    }

    [Fact]
    public void The_lookup_runs_once()
    {
        var n = 0;
        var link = new TwrLink(() => { n++; return null; });
        link.Note("a");
        link.Note("b");
        Assert.Equal(1, n);
    }
}

public class MasterNewsTests
{
    static RosterMaster M(string id) => Masters.Find(id)!;

    [Fact]
    public void Settling_is_news_where_the_master_settles()
    {
        foreach (var m in Masters.Roster)
        {
            var n = MasterNews.Settled(m);
            Assert.Equal(m.SettlesAt, n.Town);
            Assert.InRange(n.Weight, 0, 100);
            Assert.InRange(n.Text.Length, 1, 120);
        }
    }

    [Fact]
    public void Death_names_what_is_lost() =>
        Assert.Equal("Tollan is dead. Anyone wanting to learn robotics, engineering or science will have to work it out alone.",
            MasterNews.Died(M("machinist"), "Black Desert City").Text);

    [Fact]
    public void A_lesson_reads_as_a_sentence() =>
        Assert.Equal("Kite took a lesson in field medicine from Doc Murrow at Mongrel.",
            MasterNews.Lesson("Kite", "Field Medic", M("surgeon"), "Mongrel"));

    [Fact]
    public void Every_masters_skill_has_a_subject() =>
        Assert.All(Masters.Roster.SelectMany(m => m.Skills), s => Assert.DoesNotContain(" Smith", MasterNews.Subject(s)));
}
