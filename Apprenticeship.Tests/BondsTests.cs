namespace Apprenticeship.Tests;

public class BondsTests
{
    [Fact]
    public void A_bond_is_the_same_both_ways_and_adds_up()
    {
        var b = new Bonds();
        b.Add(7, 3, 1.5);
        b.Add(3, 7, 0.5);
        Assert.Equal(2, b.Days(7, 3));
        Assert.Equal(2, b.Days(3, 7));
        Assert.Equal(1, b.Count);
    }

    [Theory]
    [InlineData(0ul, 3ul, 1.0)]                               // no lasting id
    [InlineData(3ul, 3ul, 1.0)]                               // no bond with oneself
    [InlineData(3ul, 7ul, 0.0)]                               // no time
    [InlineData(3ul, 7ul, -1.0)]
    [InlineData(3ul, 7ul, double.NaN)]
    public void Nothing_is_added_without_two_people_and_time(ulong a, ulong c, double days)
    {
        var b = new Bonds();
        b.Add(a, c, days);
        Assert.Equal(0, b.Count);
    }

    [Fact]
    public void Bonds_written_read_back_the_same()
    {
        var b = new Bonds();
        b.Add(1, 2, 0.25);
        b.Add(9, 4, 12);
        var stream = new MemoryStream();
        b.Write(stream);

        var read = new Bonds();
        read.Add(5, 6, 1);
        read.Read(new MemoryStream(stream.ToArray()));
        Assert.Equal(2, read.Count);
        Assert.Equal(0.25, read.Days(2, 1));
        Assert.Equal(12, read.Days(4, 9));
        Assert.Equal(0, read.Days(5, 6));
    }

    [Fact]
    public void A_newer_format_or_a_cut_off_save_does_not_throw()
    {
        var newer = new MemoryStream();
        using (var w = new BinaryWriter(newer, System.Text.Encoding.UTF8, leaveOpen: true)) w.Write(99);
        var b = new Bonds();
        b.Read(new MemoryStream(newer.ToArray()));
        Assert.Equal(0, b.Count);

        var full = new MemoryStream();
        var two = new Bonds();
        two.Add(1, 2, 3);
        two.Add(3, 4, 5);
        two.Write(full);
        b.Read(new MemoryStream(full.ToArray()[..^4]));
        Assert.Equal(1, b.Count);
    }
}
