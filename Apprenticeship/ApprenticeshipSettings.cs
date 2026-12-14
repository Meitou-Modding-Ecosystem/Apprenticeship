using Meitou.Modding;

namespace Apprenticeship;

/// <summary>
/// The mod's settings, shown under its row on the Settings screen's Mods page (docs/apprenticeship.md "Settings"), and the hidden
/// <see cref="SeenVersion"/> of the What's new window (GutenStructure docs/whats-new.md).
/// </summary>
public sealed class ApprenticeshipSettings
{
    /// <summary>
    /// Phase 1: write every experience gain, counted once a minute, and the player's people's state to the game log. Changes no gain.
    /// </summary>
    [Setting("Log experience gains (test)", Hint = "Writes a summary of every skill gain to the game log once a minute, for the mod's maker.")]
    public bool LogGains { get; set; }

    /// <summary>
    /// The mod version whose What's new window the player closed ("" for none). Never shown in the menu.
    /// </summary>
    [Setting("What's new seen at", VisibleWhen = nameof(HideSeenVersion))]
    public string SeenVersion { get; set; } = "";

    /// <summary>
    /// Always false: hides <see cref="SeenVersion"/> from the settings page.
    /// </summary>
    public bool HideSeenVersion => false;
}
