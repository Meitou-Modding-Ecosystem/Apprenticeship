using Meitou.Simulation;

namespace Apprenticeship.Tests;

/// <summary>
/// The soft link to Work Bars against stand-ins for its <c>WorkBarsApi</c>.
/// </summary>
public class WorkBarsLinkTests
{
    static class FakeWorkBars
    {
        public const int Version = 1;
        public static readonly List<Func<World, CharacterId, string?>> Added = [];
        public static void AddCaption(Func<World, CharacterId, string?> caption) => Added.Add(caption);
    }

    static class OldWorkBars
    {
        public const int Version = 0;
        public static void AddCaption(Func<World, CharacterId, string?> caption) => throw new InvalidOperationException("not this one");
    }

    [Fact]
    public void One_caption_is_added_and_it_forwards_to_the_latest_world()
    {
        var link = new WorkBarsLink(() => typeof(FakeWorkBars));
        link.Show((_, _) => "first");
        link.Show((_, _) => "second");

        Assert.True(link.Linked);
        var added = Assert.Single(FakeWorkBars.Added);
        Assert.Equal("second", added(null!, default));
    }

    [Fact]
    public void Without_work_bars_or_with_one_too_old_nothing_is_added()
    {
        var missing = new WorkBarsLink(() => null);
        missing.Show((_, _) => "x");
        Assert.False(missing.Linked);

        var old = new WorkBarsLink(() => typeof(OldWorkBars));
        old.Show((_, _) => "x");
        Assert.False(old.Linked);

        var broken = new WorkBarsLink(() => throw new InvalidOperationException("no"));
        broken.Show((_, _) => "x");
        Assert.False(broken.Linked);
    }
}
