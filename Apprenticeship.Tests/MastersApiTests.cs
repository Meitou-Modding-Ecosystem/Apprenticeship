namespace Apprenticeship.Tests;

// MastersApi is static: every test here starts from Reset, and only this class touches it.
public class MastersApiTests
{
    public MastersApiTests() => MastersApi.Reset();

    [Fact]
    public void The_roster_is_the_five_masters_with_unique_ids()
    {
        Assert.Equal(["machinist", "smith", "surgeon", "farmer", "fighter"], Masters.Roster.Select(m => m.Id));
        Assert.All(Masters.Roster, m => Assert.InRange(m.Skills.Count, 2, 3));
    }

    [Fact]
    public void Between_them_the_trade_masters_teach_every_trade_squadmates_teach()
    {
        var taught = Masters.Roster.SelectMany(m => m.Skills).ToHashSet();
        Assert.All(Skills.Taught, s => Assert.Contains(Skills.Teachable(s)!, taught));
    }

    [Fact]
    public void Before_the_masters_are_placed_none_is_in_the_game_and_none_teaches()
    {
        Assert.Equal(5, MastersApi.All.Count);
        Assert.All(MastersApi.All, m => Assert.False(m.InGame));
        Assert.Empty(MastersApi.Teaching("Robotics"));
        Assert.Equal("Black Desert City", MastersApi.Find("machinist")!.Place);
    }

    [Fact]
    public void A_master_in_the_game_teaches_their_skills_in_any_case()
    {
        MastersApi.Publish([new MasterState("fighter", true, true, false)]);
        Assert.Equal("fighter", Assert.Single(MastersApi.Teaching("melee defence")).Id);
        Assert.Empty(MastersApi.Teaching("Robotics"));
    }

    [Fact]
    public void A_dead_master_teaches_nobody()
    {
        MastersApi.Publish([new MasterState("surgeon", true, false, false)]);
        Assert.False(MastersApi.Find("surgeon")!.Alive);
        Assert.Empty(MastersApi.Teaching("Field Medic"));
    }

    [Fact]
    public void A_settled_master_is_at_the_place_they_settle()
    {
        MastersApi.Publish([new MasterState("fighter", true, true, true)]);
        Assert.Equal("Admag", MastersApi.Find("fighter")!.Place);
        MastersApi.Publish([new MasterState("farmer", true, true, true)]);
        Assert.Equal("Flotsam Village", MastersApi.Find("farmer")!.Place);
    }

    [Fact]
    public void The_revision_moves_only_on_a_change()
    {
        var r = MastersApi.Revision;
        MastersApi.Publish([new MasterState("smith", true, true, false)]);
        Assert.Equal(r + 1, MastersApi.Revision);
        MastersApi.Publish([new MasterState("smith", true, true, false), new MasterState("nobody", true, true, false)]);
        Assert.Equal(r + 1, MastersApi.Revision);
    }

    [Fact]
    public void A_snapshot_already_read_does_not_change_under_the_reader()
    {
        var before = MastersApi.All;
        MastersApi.Publish([new MasterState("machinist", true, true, false)]);
        Assert.False(before[0].InGame);
        Assert.True(MastersApi.All[0].InGame);
    }

    [Fact]
    public void Rows_carry_the_same_facts_as_plain_values()
    {
        MastersApi.Publish([new MasterState("smith", true, true, true)]);
        var row = MastersApi.Rows()[1];
        Assert.Equal("smith", row["Id"]);
        Assert.Equal("Weapon Smith,Armour Smith,Crossbow Smith", row["Skills"]);
        Assert.Equal("Catun", row["Place"]);
        Assert.Equal(true, row["Settled"]);
    }

    [Fact]
    public void Unknown_ids_find_nothing() => Assert.Null(MastersApi.Find("tollan"));

    [Fact]
    public void A_reader_by_reflection_needs_only_framework_types()
    {
        var api = typeof(MastersApi);
        Assert.Equal("Apprenticeship.MastersApi", api.FullName);
        Assert.Equal("Apprenticeship", api.Assembly.GetName().Name);
        Assert.Equal(1, (int)api.GetField("Version")!.GetValue(null)!);
        var all = (System.Collections.IEnumerable)api.GetProperty("All")!.GetValue(null)!;
        var first = all.Cast<object>().First();
        var t = first.GetType();
        Assert.Equal("machinist", t.GetProperty("Id")!.GetValue(first));
        foreach (var p in t.GetProperties().Where(p => p.Name != "EqualityContract"))
            Assert.Contains(p.PropertyType, new[] { typeof(string), typeof(bool), typeof(IReadOnlyList<string>) });
    }
}
