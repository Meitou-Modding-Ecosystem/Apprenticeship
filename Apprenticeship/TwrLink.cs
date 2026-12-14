// The soft link to The Wasteland Remembers (design "Part 2: other mods"): its public API, found by reflection on first use. Without TWR,
// or with one too old for a call, every call does nothing and returns false. Apprenticeship never needs it.
using System.Reflection;

namespace Apprenticeship;

/// <summary>Calls into TWR's <c>WastelandApi</c>, if it is loaded. Call from the game thread (TWR asks for it).</summary>
internal sealed class TwrLink(Func<Type?> find)
{
    /// <summary>The link to the TWR this game loaded.</summary>
    public static TwrLink Live() => new(() => AppDomain.CurrentDomain.GetAssemblies()
        .FirstOrDefault(a => a.GetName().Name == "LivingWastelandMeitou")?.GetType("LivingWasteland.MeitouMod.WastelandApi"));

    /// <summary>The news kinds Apprenticeship reports (TWR takes any kind that comes with a text).</summary>
    public const string SettledKind = "master-settled", DiedKind = "master-died";

    Type? _api;
    bool _looked;
    int _version;

    /// <summary>TWR's API version; 0 when TWR is not loaded. Looks it up on first use (mods load in any order, so not in Initialize).</summary>
    public int Version
    {
        get
        {
            if (_looked) return _version;
            _looked = true;
            try
            {
                _api = find();
                _version = _api?.GetField("Version")?.GetValue(null) is int v ? v : 0;
            }
            catch (Exception)
            {
                _api = null;
                _version = 0;
            }
            return _version;
        }
    }

    /// <summary>TWR never makes this character a rival nor renames them (TWR 6+). By Meitou lasting id.</summary>
    public bool LeaveAlone(ulong lastingId) => Call(6, "LeaveAloneId", lastingId, ApprenticeshipMod.Id);

    /// <summary>A line in the squad's History (TWR 1+).</summary>
    public bool Note(string text) => Call(1, "Note", text);

    /// <summary>News the towns near <paramref name="town"/> talk about (TWR 2+); weight 0 to 100.</summary>
    public bool Report(string kind, string town, string text, int weight) =>
        Call(2, "Report", kind, town, "", text, weight, ApprenticeshipMod.Id);

    bool Call(int version, string name, params object[] args)
    {
        if (Version < version || _api is null) return false;
        try
        {
            var method = _api.GetMethod(name, BindingFlags.Public | BindingFlags.Static, args.Select(a => a.GetType()).ToArray());
            return method?.Invoke(null, args) is true;
        }
        catch (Exception)
        {
            return false;
        }
    }
}
