// Apprenticeship's rules, free of the engine so they can be unit-tested. The mod's engine side (an IExperienceFilter, Meitou 0.22.2+)
// gathers the facts each slow tick (who is near whom, idle, awake, which skill levels) and asks these functions; nothing here reads
// the world. Skills are passed as names (the engine side maps StatsEnumerated to them) so this file needs no Meitou reference.
namespace Apprenticeship;

/// <summary>Where a skill gain came from, as far as teaching cares (mirrors the ExperienceSource values that matter).</summary>
public enum GainSource { Work, Building, FirstAid, Other }

/// <summary>One squadmate as the teacher lookup sees them: an id the engine side understands, their level in the skill being
/// gained, how far they stand from the learner (world units), whether they are free to teach.</summary>
public readonly record struct Candidate(int Id, float Level, float Distance, bool Idle, bool Awake, bool InCombat);

/// <summary>What a lesson does to one gain: the multiplier, and the level at which the teacher has nothing more to teach.</summary>
public readonly record struct Lesson(int Teacher, float Multiplier, float StopLevel);

public sealed record TeachingSettings
{
    public bool Enabled { get; init; } = true;
    /// <summary>The teacher must be at least this many levels above the learner for a lesson to start.</summary>
    public float MinGap { get; init; } = 10;
    /// <summary>Teaching stops this many levels below the teacher: from there the learner trains at the normal rate.</summary>
    public float StopsBelow { get; init; } = 10;
    public float MinMultiplier { get; init; } = 1.5f;
    public float MaxMultiplier { get; init; } = 2.0f;
    /// <summary>The gap (levels) at which the multiplier reaches its maximum.</summary>
    public float FullGap { get; init; } = 40;
    /// <summary>How near the teacher must stand (world units; about decimetres).</summary>
    public float Range { get; init; } = 150;
    /// <summary>Most extra multiplier a long apprenticeship adds (bonds, phase 4).</summary>
    public float MaxBondBonus { get; init; } = 0.25f;
    /// <summary>Game days of lessons between the same pair for the bond bonus to reach its maximum.</summary>
    public float FullBondDays { get; init; } = 10;
}

public static class TeachingRules
{
    /// <summary>The skills a squadmate can be taught by another (Kenshi's skill screen names). Combat is left to sparring mods.</summary>
    public static readonly IReadOnlySet<string> Teachable = new HashSet<string>(StringComparer.Ordinal)
    {
        "Weapon Smith", "Armour Smith", "Bow Smith", "Engineering", "Science", "Robotics", "Cooking", "Farming", "Labouring", "Field Medic",
    };

    /// <summary>Gains that come from doing the work; a lesson only boosts these.</summary>
    public static bool Taught(GainSource source) => source is GainSource.Work or GainSource.Building or GainSource.FirstAid;

    /// <summary>The multiplier for a gap between teacher and learner: from MinMultiplier at MinGap up to MaxMultiplier at FullGap,
    /// plus the bond bonus for days the pair have spent at lessons.</summary>
    public static float Multiplier(float gap, float bondDays, TeachingSettings s)
    {
        float span = Math.Max(1, s.FullGap - s.MinGap);
        float t = Math.Clamp((gap - s.MinGap) / span, 0, 1);
        float bond = s.FullBondDays <= 0 ? 0 : s.MaxBondBonus * Math.Clamp(bondDays / s.FullBondDays, 0, 1);
        return s.MinMultiplier + (s.MaxMultiplier - s.MinMultiplier) * t + bond;
    }

    /// <summary>The level teaching stops at for a teacher of this level.</summary>
    public static float StopLevel(float teacherLevel, TeachingSettings s) => teacherLevel - s.StopsBelow;

    /// <summary>Who teaches this gain, if anyone: the most skilled candidate in range who is idle, awake, out of a fight, and far enough
    /// ahead. Ties go to the nearer, then the lower id (so the choice never depends on list order).</summary>
    public static Lesson? Find(string skill, GainSource source, float learnerLevel, IEnumerable<Candidate> candidates,
        Func<int, float> bondDays, TeachingSettings s)
    {
        if (!s.Enabled || !Teachable.Contains(skill) || !Taught(source)) return null;
        Candidate? best = null;
        foreach (var c in candidates)
        {
            if (!c.Idle || !c.Awake || c.InCombat || c.Distance > s.Range) continue;
            if (c.Level - learnerLevel < s.MinGap || learnerLevel >= StopLevel(c.Level, s)) continue;
            if (best is not { } b || c.Level > b.Level || (c.Level == b.Level && (c.Distance < b.Distance ||
                (c.Distance == b.Distance && c.Id < b.Id))))
                best = c;
        }
        if (best is not { } t) return null;
        return new Lesson(t.Id, Multiplier(t.Level - learnerLevel, bondDays(t.Id), s), StopLevel(t.Level, s));
    }

    /// <summary>The gain's amount after a lesson. The cap is left as it came: it shapes the game's curve (each gain adds amount x
    /// ((cap - level) / cap)^2), so lowering it to the stop level would shrink every gain. Teaching stops at the stop level because
    /// <see cref="Find"/> finds no teacher past it.</summary>
    public static float Apply(float amount, Lesson lesson) => amount * lesson.Multiplier;

    /// <summary>True when the learner has reached all this teacher can give: the moment for "has learned all X can teach".</summary>
    public static bool Graduated(float learnerLevel, float teacherLevel, TeachingSettings s) =>
        learnerLevel >= StopLevel(teacherLevel, s);
}

/// <summary>A master: a named character somewhere in the world, known for one skill, who sells lessons (phase 6).</summary>
public sealed record Master(string Name, string Skill, float Level, string Town, float MinStudentLevel);

public sealed record MasterSettings
{
    /// <summary>Cats for a lesson at level 0; the price grows with the student's level (see <see cref="MasterRules.Price"/>).</summary>
    public int BasePrice { get; init; } = 500;
    /// <summary>Levels one lesson gives a beginner; fewer as the student improves, never under MinLevels.</summary>
    public float StartLevels { get; init; } = 5;
    public float MinLevels { get; init; } = 1;
    /// <summary>A master teaches up to this many levels below their own.</summary>
    public float StopsBelow { get; init; } = 5;
    /// <summary>Game days before the same student can take another lesson in the same skill.</summary>
    public float CooldownDays { get; init; } = 7;
    /// <summary>Game hours the lesson takes (the student is busy with the master).</summary>
    public float Hours { get; init; } = 4;
}

public enum LessonRefusal { None, NotTheirSkill, TooGreen, NothingLeftToTeach, TooSoon, CannotPay }

public static class MasterRules
{
    /// <summary>A lesson's price for a student at this level: BasePrice × (1 + level/10)², rounded to tens.
    /// About 500 at 0, 2,000 at 10, 8,000 at 30, 18,000 at 50, 32,000 at 70.</summary>
    public static int Price(float studentLevel, MasterSettings s)
    {
        double f = 1 + Math.Max(0, studentLevel) / 10.0;
        return (int)(Math.Round(s.BasePrice * f * f / 10.0) * 10);
    }

    /// <summary>Levels a lesson gives: StartLevels at level 0, falling to MinLevels by level 80, and never past the master's limit.</summary>
    public static float Levels(float studentLevel, Master m, MasterSettings s)
    {
        float t = Math.Clamp(studentLevel / 80f, 0, 1);
        float give = s.StartLevels + (s.MinLevels - s.StartLevels) * t;
        float room = m.Level - s.StopsBelow - studentLevel;
        return Math.Max(0, Math.Min(give, room));
    }

    /// <summary>Why the master won't teach, or None. <paramref name="daysSinceLast"/> is null when this student never took this skill
    /// from anyone.</summary>
    public static LessonRefusal Check(Master m, string skill, float studentLevel, float? daysSinceLast, int cats, MasterSettings s)
    {
        if (!string.Equals(m.Skill, skill, StringComparison.Ordinal)) return LessonRefusal.NotTheirSkill;
        if (studentLevel < m.MinStudentLevel) return LessonRefusal.TooGreen;
        if (Levels(studentLevel, m, s) <= 0) return LessonRefusal.NothingLeftToTeach;
        if (daysSinceLast is { } d && d < s.CooldownDays) return LessonRefusal.TooSoon;
        if (cats < Price(studentLevel, s)) return LessonRefusal.CannotPay;
        return LessonRefusal.None;
    }
}
