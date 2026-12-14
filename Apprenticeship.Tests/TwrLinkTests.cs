namespace Apprenticeship.Tests;

// Stand-ins with the shape of TWR's WastelandApi (plain types, static): version 8, version 7 (before teaching and MasterLesson), and 1.
public static class FakeTwr
{
    public const int Version = 8;
    public static readonly List<string> Calls = [];
    public static bool Note(string text) { Calls.Add($"note {text}"); return true; }
    public static bool LeaveAloneId(ulong id, string source) { Calls.Add($"leave {id} {source}"); return true; }
    public static bool Report(string kind, string place, string faction, string text, int weight, string source)
    {
        Calls.Add($"report {kind} {place} {weight} {source}");
        return place != "Nowhere";
    }
    public static bool Teaching(ulong teacher, ulong learner, string skill, double seconds, string source)
    {
        Calls.Add(FormattableString.Invariant($"teaching {teacher} {learner} {skill} {seconds} {source}"));
        return true;
    }
    public static bool Graduated(ulong teacher, ulong learner, string skill, string source)
    {
        Calls.Add($"graduated {teacher} {learner} {skill} {source}");
        return true;
    }
    public static bool MasterLesson(ulong student, string master, string skill, string town, string source)
    {
        Calls.Add($"lesson {student} {master} {skill} {town} {source}");
        return true;
    }
}

public static class Twr7
{
    public const int Version = 7;
    public static readonly List<string> Calls = [];
    public static bool Note(string text) { Calls.Add($"note {text}"); return true; }
    public static bool Teaching(ulong teacher, ulong learner, string skill, double seconds, string source) { Calls.Add("teaching"); return true; }
    public static bool Graduated(ulong teacher, ulong learner, string skill, string source) { Calls.Add("graduated"); return true; }
    public static bool MasterLesson(ulong student, string master, string skill, string town, string source) { Calls.Add("lesson"); return true; }
}

public static class OldTwr
{
    public const int Version = 1;
    public static bool Note(string text) => true;
}

[Collection(nameof(TwrLinkTests))]
public class TwrLinkTests
{
    public TwrLinkTests()
    {
        FakeTwr.Calls.Clear();
        Twr7.Calls.Clear();
    }

    static RosterMaster Murrow => Masters.Find("surgeon")!;

    [Fact]
    public void From_version_8_a_master_lesson_goes_to_MasterLesson_and_teaching_is_reported()
    {
        var link = new TwrLink(() => typeof(FakeTwr));
        Assert.True(link.MasterLesson(7, "Kite", Murrow, "Field Medic", "Mongrel"));
        Assert.True(link.Teaching(1, 2, "Cooking", 1.5));
        Assert.True(link.Graduated(1, 2, "Cooking"));
        Assert.Equal([
            "lesson 7 Doc Murrow Field Medic Mongrel apprenticeship.mod",
            "teaching 1 2 Cooking 1.5 apprenticeship.mod",
            "graduated 1 2 Cooking apprenticeship.mod"], FakeTwr.Calls);
    }

    [Fact]
    public void Below_version_8_a_master_lesson_falls_back_to_Note_and_the_new_calls_are_not_made()
    {
        var link = new TwrLink(() => typeof(Twr7));
        Assert.True(link.MasterLesson(7, "Kite", Murrow, "Field Medic", "Mongrel"));
        Assert.False(link.Teaching(1, 2, "Cooking", 1.5));
        Assert.False(link.Graduated(1, 2, "Cooking"));
        Assert.Equal(["note Kite took a lesson in field medicine from Doc Murrow at Mongrel."], Twr7.Calls);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(3600.5)]
    public void Teaching_time_TWR_would_drop_is_not_sent(double seconds)
    {
        Assert.False(new TwrLink(() => typeof(FakeTwr)).Teaching(1, 2, "Cooking", seconds));
        Assert.Empty(FakeTwr.Calls);
    }

    [Fact]
    public void A_lesson_with_no_town_still_reads_as_a_sentence()
    {
        Assert.True(new TwrLink(() => typeof(FakeTwr)).MasterLesson(7, "Kite", Murrow, "Cooking", ""));
        Assert.True(new TwrLink(() => typeof(Twr7)).MasterLesson(7, "Kite", Murrow, "Cooking", ""));
        Assert.Equal("lesson 7 Doc Murrow Cooking  apprenticeship.mod", FakeTwr.Calls[0]);
        Assert.Equal("note Kite took a lesson in cooking from Doc Murrow.", Twr7.Calls[0]);
    }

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
