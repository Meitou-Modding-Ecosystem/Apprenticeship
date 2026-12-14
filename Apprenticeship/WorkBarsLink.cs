// The soft link to Work Bars (design "Part 2: other mods"): its caption API, found by reflection once the world runs. Without Work Bars, or with
// one too old, nothing is shown. Apprenticeship never needs it.
using System.Reflection;
using Meitou.Simulation;

namespace Apprenticeship;

/// <summary>
/// Adds a caption to Work Bars' bars through <c>WorkBars.WorkBarsApi.AddCaption</c> (Work Bars docs/work-bars.md "Captions from other mods").
/// One link for the mod: it registers once and forwards to the latest world's caption (<see cref="Show"/>), so a load adds no second caption.
/// </summary>
public sealed class WorkBarsLink(Func<Type?> find)
{
    /// <summary>The link to the Work Bars this game loaded.</summary>
    public static WorkBarsLink Live() => new(() => AppDomain.CurrentDomain.GetAssemblies()
        .FirstOrDefault(a => a.GetName().Name == "WorkBars")?.GetType("WorkBars.WorkBarsApi"));

    volatile Func<World, CharacterId, string?>? _caption;
    bool _tried;

    /// <summary>True once Work Bars took the caption.</summary>
    public bool Linked { get; private set; }

    /// <summary>
    /// Shows <paramref name="caption"/> on Work Bars' bars from now on, in place of any earlier one. Looks for Work Bars on the first call (mods
    /// load in any order, so not in Initialize); call from the thread that ticks the world.
    /// </summary>
    public void Show(Func<World, CharacterId, string?> caption)
    {
        _caption = caption;
        if (_tried) return;
        _tried = true;
        try
        {
            if (find() is not { } api || api.GetField("Version", BindingFlags.Public | BindingFlags.Static)?.GetValue(null) is not int version || version < 1)
                return;
            var add = api.GetMethod("AddCaption", BindingFlags.Public | BindingFlags.Static, [typeof(Func<World, CharacterId, string?>)]);
            if (add is null) return;
            add.Invoke(null, [new Func<World, CharacterId, string?>(Forward)]);
            Linked = true;
        }
        catch (Exception)
        {
            // An incompatible Work Bars: no captions.
        }
    }

    string? Forward(World world, CharacterId who) => _caption?.Invoke(world, who);
}
