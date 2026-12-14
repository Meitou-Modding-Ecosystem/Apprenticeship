using GutenStructure.WhatsNew;
using Meitou.Modding;
using Meitou.Simulation;

namespace Apprenticeship;

/// <summary>
/// The mod's entry, named by "entry" in meitou.json: the settings and the experience filter (docs/apprenticeship.md).
/// </summary>
public sealed class ApprenticeshipMod : IMod
{
    /// <summary>
    /// The mod's manifest id.
    /// </summary>
    public const string Id = "apprenticeship.mod";

    /// <summary>
    /// The registered system's name.
    /// </summary>
    public const string SystemName = "apprenticeship-gains";

    /// <summary>
    /// Registers the settings, then the gain log (phase 1).
    /// </summary>
    public void Initialize(ModContext context)
    {
        var settings = new ApprenticeshipSettings();
        WhatsNewWindow.Add(context, context.AddSettings(settings));
        context.AddSystem(SystemName, _ => new GainLogSystem(settings, context.Log), SystemAnchor.End);
    }
}
