namespace Apprenticeship;

/// <summary>
/// Game days each two of the player's people have spent at lessons together, either one teaching, in any trade (docs/apprenticeship.md
/// "Bonds"). Keyed by lasting ids, so a bond lasts across saves, loads and squad moves; saved by <see cref="TeachingSystem"/>.
/// </summary>
public sealed class Bonds
{
    const int FormatVersion = 1;

    readonly Dictionary<(ulong, ulong), double> _days = [];

    /// <summary>
    /// The pairs with a bond.
    /// </summary>
    public int Count => _days.Count;

    static (ulong, ulong) Key(ulong a, ulong b) => a < b ? (a, b) : (b, a);

    /// <summary>
    /// The game days <paramref name="a"/> and <paramref name="b"/> have spent at lessons together; 0 for none.
    /// </summary>
    public double Days(ulong a, ulong b) => a == 0 || b == 0 ? 0 : _days.GetValueOrDefault(Key(a, b));

    /// <summary>
    /// Adds <paramref name="days"/> of lessons to the pair. Nothing for a missing id or no time.
    /// </summary>
    public void Add(ulong a, ulong b, double days)
    {
        if (a == 0 || b == 0 || a == b || !(days > 0)) return;
        var key = Key(a, b);
        _days[key] = _days.GetValueOrDefault(key) + days;
    }

    /// <summary>
    /// Writes the bonds: a format version, the count, then each pair's two ids and days.
    /// </summary>
    public void Write(Stream stream)
    {
        using var w = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true);
        w.Write(FormatVersion);
        w.Write(_days.Count);
        foreach (var ((a, b), days) in _days.OrderBy(p => p.Key))
        {
            w.Write(a);
            w.Write(b);
            w.Write(days);
        }
    }

    /// <summary>
    /// Replaces the bonds with those written by <see cref="Write"/>. A newer format or a cut-off stream keeps what was read before it.
    /// </summary>
    public void Read(Stream stream)
    {
        _days.Clear();
        using var r = new BinaryReader(stream, System.Text.Encoding.UTF8, leaveOpen: true);
        try
        {
            if (r.ReadInt32() != FormatVersion) return;
            int count = r.ReadInt32();
            for (int i = 0; i < count; i++) Add(r.ReadUInt64(), r.ReadUInt64(), r.ReadDouble());
        }
        catch (EndOfStreamException)
        {
        }
    }
}
