namespace Apprenticeship;

/// <summary>
/// Experience gains counted by key, from any thread (the experience filter runs in the tick's parallel phases), drained by the serial step.
/// </summary>
public sealed class GainTally<TKey> where TKey : notnull
{
    /// <summary>
    /// How many gains and how much experience under one key.
    /// </summary>
    public readonly record struct Total(int Count, double Amount);

    readonly Lock _lock = new();
    Dictionary<TKey, Total> _totals = [];

    /// <summary>
    /// Counts one gain of <paramref name="amount"/> under <paramref name="key"/>. Any thread.
    /// </summary>
    public void Add(TKey key, float amount)
    {
        lock (_lock)
        {
            _totals.TryGetValue(key, out var t);
            _totals[key] = new Total(t.Count + 1, t.Amount + amount);
        }
    }

    /// <summary>
    /// The totals since the last drain, and a fresh start.
    /// </summary>
    public Dictionary<TKey, Total> Drain()
    {
        lock (_lock)
        {
            var totals = _totals;
            _totals = [];
            return totals;
        }
    }
}
