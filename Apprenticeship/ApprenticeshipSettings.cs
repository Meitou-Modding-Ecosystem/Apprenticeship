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
    [Setting("Squad teaching", Hint = "A teacher nearby gives the full bonus whilst idle, or half whilst working the same machine.")]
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

    [Setting("Pupils per teacher", Hint = "The most a teacher can take at once. Set to 0 for no limit.",
        Min = 0, Max = 20, Step = 1, VisibleWhen = nameof(Teaching))]
    public int MaxPupils { get; set; } = 3;

    public bool Limited => Teaching && MaxPupils > 0;

    [Setting("Levels per pupil", Hint = "At 20, a teacher takes one pupil at first, two at level 40 and three at 60. Set to 0 for a fixed limit.",
        Min = 0, Max = 100, Step = 1, VisibleWhen = nameof(Limited))]
    public int LevelsPerPupil { get; set; } = 20;

    [Setting("Share the bonus", Hint = "Divide the extra experience between the teacher’s pupils. Their usual experience stays the same.",
        VisibleWhen = nameof(Teaching))]
    public bool ShareBonus { get; set; }

    /// <summary>
    /// The rules' settings from these.
    /// </summary>
    public TeachingSettings Rules() => new()
    {
        Enabled = Teaching,
        MaxPupils = MaxPupils,
        LevelsPerPupil = LevelsPerPupil,
        ShareBonus = ShareBonus,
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
    /// The lesson lines on the character panel (<see cref="LessonPanel"/>).
    /// </summary>
    [Setting("Lessons on the character panel", Hint = "Under someone's stats: who they teach, who teaches them, or what's in the way of a lesson.",
        VisibleWhen = nameof(Teaching))]
    public bool PanelLines { get; set; } = true;

    /// <summary>
    /// The "Teach here" button beside the jobs list (<see cref="TeachHere"/>). Off hides only the button: jobs already given go on.
    /// </summary>
    [Setting("Teach here button", Hint = "A button by the jobs list that keeps a teacher on one spot.", VisibleWhen = nameof(Teaching))]
    public bool TeachHereButton { get; set; } = true;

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
