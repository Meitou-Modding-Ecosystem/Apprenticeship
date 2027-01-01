using Meitou.Game.Ui;
using Meitou.Simulation;

namespace Apprenticeship;

/// <summary>
/// One line of the character panel about lessons.
/// </summary>
public sealed record LessonLine(string Label, string Value, string Tooltip);

/// <summary>
/// The words of the character panel's lesson lines (docs/apprenticeship.md "Character panel"), free of the world so they can be tested.
/// </summary>
public static class LessonLines
{
    /// <summary>
    /// The longest list of pupils' names shown before the line gives only how many.
    /// </summary>
    public const int NamesFit = 16;

    static string X(float multiplier) => string.Create(System.Globalization.CultureInfo.InvariantCulture, $"x{multiplier:0.##}");

    public static LessonLine Learning(string teacher, string trade, float multiplier, float stop) =>
        new("Learning", $"{teacher} {X(multiplier)}", $"{teacher} is teaching {trade}, up to level {stop:0}.");

    /// <summary>
    /// A teacher's line; <paramref name="most"/> is how many pupils they can take (<see cref="int.MaxValue"/>: no limit).
    /// </summary>
    public static LessonLine Teaching(IReadOnlyList<(string Name, string Trade, float Multiplier)> pupils, int most)
    {
        string names = string.Join(", ", pupils.Select(p => p.Name));
        string count = most == int.MaxValue ? $"{pupils.Count}" : $"{pupils.Count} of {most}";
        string value = names.Length <= NamesFit ? $"{names} ({count})" : $"{count} pupils";
        return new("Teaching", value, string.Join("\n", pupils.Select(p => $"{p.Name}: {p.Trade}, {X(p.Multiplier)}")));
    }

    public static LessonLine Waiting { get; } = new("Teaching", "No pupils yet",
        "Nobody is learning from them at the moment. They teach whoever works nearby at a trade they're well ahead in.");

    /// <summary>
    /// Why someone at work has no lesson, about the squadmate who could otherwise give one.
    /// </summary>
    public static LessonLine Missed(string teacher, string trade, Hindrance why)
    {
        var (value, tip) = why switch
        {
            Hindrance.Far => ("too far", $"{teacher} could teach {trade}, but is standing too far away."),
            Hindrance.Fighting => ("fighting", $"{teacher} could teach {trade}, but is in a fight."),
            Hindrance.NotAwake => ("not awake", $"{teacher} could teach {trade}, but is asleep or down."),
            Hindrance.Full => ("full", $"{teacher} could teach {trade}, but has no room for another pupil."),
            _ => ("busy", $"{teacher} could teach {trade}, but is busy. They need to be idle, or at the same machine."),
        };
        return new("No lesson", $"{teacher}: {value}", tip);
    }
}

/// <summary>
/// The mod's part of the HUD: the lesson lines under a character's stats and the "Teach here" button beside their jobs. Runs on the interface's
/// thread, so it reads only what the systems published and changes the world only by command.
/// </summary>
sealed class LessonPanel(ApprenticeshipSettings settings, Func<TeachingSystem?> teaching, Func<TeachHere?> posts) : IUiExtension
{
    public string Id => ApprenticeshipMod.Id + ".lessons";

    public void Register(UiRegistration registration)
    {
        registration.AddCharacterPanelLines(Lines);
        registration.AddJobPanelButtons(Buttons);
    }

    IEnumerable<UiCharacterLine> Lines(UiCharacterContext c)
    {
        if (!settings.Teaching || !settings.PanelLines || teaching() is not { } t || !t.Panel.TryGetValue(c.Id, out var lines)) return [];
        return lines.Select(l => new UiCharacterLine(l.Label, l.Value, Tooltip: l.Tooltip));
    }

    IEnumerable<UiJobButton> Buttons(UiCharacterContext c)
    {
        if (!settings.Teaching || !settings.TeachHereButton || posts() is not { } p) return [];
        var who = c.Id;
        if (p.Posts.TryGetValue(who, out var post) && TeachHere.Arrived(c.Character.Position, post))
            return [new("Stop teaching", "Give up this teaching spot.", () => c.Enqueue(new TeachHereCommand(who, true) { Tick = c.Tick }))];
        if (teaching()?.CanTeach.Contains(who) != true) return [];
        return [new("Teach here", "Stay on this spot and teach whoever works nearby. They come back here after a fight or an order, "
            + "and jobs higher on the list come first.", () => c.Enqueue(new TeachHereCommand(who, false) { Tick = c.Tick }))];
    }
}
