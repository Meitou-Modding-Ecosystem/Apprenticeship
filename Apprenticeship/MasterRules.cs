// The masters' rules (design "Part 2"), free of the engine so they can be unit-tested. Numbers are the owner's answers of 2026-12-14.
namespace Apprenticeship;

/// <summary>A master: a named character in a remote place, the best there is at a few skills (2 or 3), who sells lessons in them.</summary>
public sealed record Master(string Name, IReadOnlyList<string> Skills, float Level, string Place);

/// <summary>What one student has had from masters: the skills each master taught them.</summary>
public sealed record StudentHistory(IReadOnlyDictionary<string, IReadOnlySet<string>> TaughtBy)
{
    public static readonly StudentHistory None = new(new Dictionary<string, IReadOnlySet<string>>());

    /// <summary>Lessons this student has had from <paramref name="m"/>.</summary>
    public int From(Master m) => TaughtBy.TryGetValue(m.Name, out var s) ? s.Count : 0;

    public bool Had(Master m, string skill) => TaughtBy.TryGetValue(m.Name, out var s) && s.Contains(skill);
}

public sealed record MasterSettings
{
    /// <summary>Levels one lesson gives: a flat +10.</summary>
    public float LessonLevels { get; init; } = 10;
    /// <summary>The lowest level a master accepts.</summary>
    public float MinStudentLevel { get; init; } = 40;
    /// <summary>No lesson takes a student past this.</summary>
    public float TopLevel { get; init; } = 100;
    /// <summary>A lesson stops this many levels below the master (0: up to the master's own level).</summary>
    public float StopsBelowMaster { get; init; } = 0;
    /// <summary>Lessons one student may take from one master, each in a different skill.</summary>
    public int LessonsPerMaster { get; init; } = 2;
    /// <summary>Cats for the first lesson from a master, the second, ...; past the list, its last.</summary>
    public IReadOnlyList<int> Prices { get; init; } = [25000, 35000];
    /// <summary>Game hours the lesson takes (the student stays with the master).</summary>
    public float Hours { get; init; } = 4;
}

public enum LessonRefusal { None, NotTheirSkill, TooGreen, NothingLeftToTeach, AlreadyTaught, TaughtEnough, CannotPay }

public static class MasterRules
{
    /// <summary>The cats the student's next lesson from <paramref name="m"/> costs: dearer the second time.</summary>
    public static int Price(Master m, StudentHistory history, MasterSettings s) =>
        s.Prices[Math.Min(history.From(m), s.Prices.Count - 1)];

    /// <summary>The highest level a lesson from this master can reach.</summary>
    public static float Top(Master m, MasterSettings s) => Math.Min(s.TopLevel, m.Level - s.StopsBelowMaster);

    /// <summary>Levels a lesson gives: the flat <see cref="MasterSettings.LessonLevels"/>, less when the top is nearer (never below 0).</summary>
    public static float Levels(Master m, float studentLevel, MasterSettings s) =>
        Math.Max(0, Math.Min(s.LessonLevels, Top(m, s) - studentLevel));

    /// <summary>Why the master won't teach this student this skill, or None. Checked in the order a master would say it.</summary>
    public static LessonRefusal Check(Master m, string skill, float studentLevel, StudentHistory history, int cats, MasterSettings s)
    {
        if (!m.Skills.Contains(skill, StringComparer.Ordinal)) return LessonRefusal.NotTheirSkill;
        if (history.From(m) >= s.LessonsPerMaster) return LessonRefusal.TaughtEnough;
        if (history.Had(m, skill)) return LessonRefusal.AlreadyTaught;
        if (studentLevel < s.MinStudentLevel) return LessonRefusal.TooGreen;
        if (Levels(m, studentLevel, s) <= 0) return LessonRefusal.NothingLeftToTeach;
        if (cats < Price(m, history, s)) return LessonRefusal.CannotPay;
        return LessonRefusal.None;
    }

    /// <summary>True when the lesson about to be given is the student's last from this master: the moment for the master's parting remark.</summary>
    public static bool Last(Master m, StudentHistory history, MasterSettings s) => history.From(m) + 1 >= s.LessonsPerMaster;
}
