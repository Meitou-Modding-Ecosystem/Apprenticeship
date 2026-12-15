using Meitou.Modding;

namespace Apprenticeship;

/// <summary>
/// The mod's settings, shown under its row on the Settings screen's Mods page (docs/apprenticeship.md "Settings"), and the hidden
/// <see cref="SeenVersion"/> of the What's new window (GutenStructure docs/whats-new.md).
/// </summary>
public sealed class ApprenticeshipSettings
{
    /// <summary>
    /// Squad teaching: a free squadmate well ahead in a trade, standing near, speeds up the gains of someone doing that work.
    /// </summary>
    [Setting("Squad teaching", Hint = "Someone standing about near a squadmate at work, well ahead of them in that trade, teaches them: they learn faster.")]
    public bool Teaching { get; set; } = true;

    /// <summary>
    /// The boost at the smallest gap that teaches (<see cref="TeachingSettings.MinMultiplier"/>).
    /// </summary>
    [Setting("Lowest boost", Hint = "How much faster a learner learns from a teacher only just far enough ahead.", Min = 1.1, Max = 2.5, Step = 0.05,
        VisibleWhen = nameof(Teaching))]
    public float LowestBoost { get; set; } = 1.5f;

    /// <summary>
    /// The boost at a gap of 40 levels or more, before bonds (<see cref="TeachingSettings.MaxMultiplier"/>). Never below <see cref="LowestBoost"/>.
    /// </summary>
    [Setting("Top boost", Hint = "How much faster a learner learns from a teacher 40 or more levels ahead, before time together adds to it.", Min = 1.1,
        Max = 3, Step = 0.05, VisibleWhen = nameof(Teaching))]
    public float TopBoost { get; set; } = 1.75f;

    /// <summary>
    /// How far a teacher may stand from the learner, in metres (<see cref="TeachingSettings.Range"/>, in world units of a tenth of a metre).
    /// </summary>
    [Setting("Teacher range (m)", Hint = "How near a teacher must stand to the learner.", Min = 5, Max = 50, Step = 1, VisibleWhen = nameof(Teaching))]
    public int TeacherRange { get; set; } = 15;

    /// <summary>
    /// How far ahead a teacher must be, and how close to the teacher lessons stop (<see cref="TeachingSettings.MinGap"/> and
    /// <see cref="TeachingSettings.StopsBelow"/>).
    /// </summary>
    [Setting("Levels ahead", Hint = "A teacher must be more than this many levels ahead. Lessons stop once the gap closes to this many levels.", Min = 5, Max = 30,
        Step = 1, VisibleWhen = nameof(Teaching))]
    public int LevelsAhead { get; set; } = 10;

    /// <summary>
    /// The rules' settings from these.
    /// </summary>
    public TeachingSettings Rules() => new()
    {
        Enabled = Teaching,
        MinMultiplier = LowestBoost,
        MaxMultiplier = Math.Max(LowestBoost, TopBoost),
        Range = TeacherRange * 10f,
        MinGap = LevelsAhead,
        StopsBelow = LevelsAhead,
    };

    /// <summary>
    /// A notice when a lesson starts and when the learner has learned all the teacher can give.
    /// </summary>
    [Setting("Lesson notices", Hint = "A message when a lesson starts and when someone has learned all their teacher can give.", VisibleWhen = nameof(Teaching))]
    public bool Notices { get; set; } = true;

    /// <summary>
    /// A teacher says a short line about the work now and then (<see cref="Apprenticeship.TeacherLines"/>).
    /// </summary>
    [Setting("Teachers speak", Hint = "Now and then a teacher says something about the work over their head.", VisibleWhen = nameof(Teaching))]
    public bool TeachersSpeak { get; set; } = true;

    /// <summary>
    /// A teacher turns to their learner now and then and plays the learner's work clip (<see cref="Demonstrations"/>; the clip needs Meitou 0.29).
    /// </summary>
    [Setting("Teachers demonstrate", Hint = "Now and then a teacher turns to their learner and shows them how the work is done. Showing needs Meitou 0.29.",
        VisibleWhen = nameof(Teaching))]
    public bool TeachersDemonstrate { get; set; } = true;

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
