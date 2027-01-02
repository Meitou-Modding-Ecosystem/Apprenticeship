// Apprenticeship's rules, free of the engine so they can be unit-tested. The mod's engine side (an IExperienceFilter, Meitou 0.22.2+)
// gathers the facts each slow tick (who is near whom, idle, awake, which skill levels) and asks these functions; nothing here reads
// the world. Skills are passed as names (the engine side maps StatsEnumerated to them) so this file needs no Meitou reference.
namespace Apprenticeship;

/// <summary>Where a skill gain came from, as far as teaching cares (mirrors the ExperienceSource values that matter).</summary>
public enum GainSource { Work, Building, FirstAid, Other }

/// <summary>One squadmate as the teacher lookup sees them: an id the engine side understands, their level in the skill being
/// gained, how far they stand from the learner (world units), whether they are free to teach, and how tired (KenZzz's Tired stacks, 0 to 3;
/// 0 without KenZzz).</summary>
public readonly record struct Candidate(int Id, float Level, float Distance, bool Idle, bool Awake, bool InCombat, int Tired = 0, bool SameMachine = false, int Pupils = 0);

/// <summary>What a lesson does to one gain: the multiplier, and the level at which the teacher has nothing more to teach.</summary>
public readonly record struct Lesson(int Teacher, float Multiplier, float StopLevel);

/// <summary>What keeps a squadmate who knows enough from teaching someone.</summary>
public enum Hindrance { Far, Fighting, NotAwake, Busy, Full }

public sealed record TeachingSettings
{
    public int MaxPupils { get; init; } = 3;
    public int LevelsPerPupil { get; init; } = 20;
    public bool ShareBonus { get; init; }
    public bool Enabled { get; init; } = true;
    /// <summary>The teacher must be at least this many levels above the learner for a lesson to start.</summary>
    public float MinGap { get; init; } = 10;
    /// <summary>Teaching stops this many levels below the teacher: from there the learner trains at the normal rate.</summary>
    public float StopsBelow { get; init; } = 10;
    public float MinMultiplier { get; init; } = 1.5f;
    public float MaxMultiplier { get; init; } = 1.75f;
    /// <summary>The gap (levels) at which the multiplier reaches its maximum.</summary>
    public float FullGap { get; init; } = 40;
    /// <summary>How near the teacher must stand (world units; about decimetres).</summary>
    public float Range { get; init; } = 150;
    /// <summary>Most extra multiplier a long apprenticeship adds (bonds, phase 4).</summary>
    public float MaxBondBonus { get; init; } = 0.25f;
    /// <summary>Game days of lessons between the same pair for the bond bonus to reach its maximum.</summary>
    public float FullBondDays { get; init; } = 10;
    /// <summary>
    /// How much of a lesson's boost a tired teacher loses, by KenZzz's Tired stacks: none (fresh), 1 (Drowsy), 2 (Weary), 3 (Spent). Past the
    /// list, its last. The owner's numbers: Weary -50%, Spent -75%.
    /// </summary>
    public IReadOnlyList<float> TiredCuts { get; init; } = [0, 0, 0.5f, 0.75f];
}

public static class TeachingRules
{
    /// <summary>The skills a squadmate can be taught by another (Kenshi's skill screen names). Combat is left to sparring mods.</summary>
    public static readonly IReadOnlySet<string> Teachable = new HashSet<string>(StringComparer.Ordinal)
    {
        "Weapon Smith", "Armour Smith", "Crossbow Smith", "Engineer", "Science", "Robotics", "Cooking", "Farming", "Labouring", "Field Medic",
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

    /// <summary>A multiplier with a tired teacher's cut taken off its boost (the part above 1): x1.75 with a Weary teacher is x1.375.</summary>
    public static float Tired(float multiplier, int stacks, TeachingSettings s)
    {
        if (stacks <= 0 || s.TiredCuts.Count == 0) return multiplier;
        float cut = Math.Clamp(s.TiredCuts[Math.Min(stacks, s.TiredCuts.Count - 1)], 0, 1);
        return 1 + (multiplier - 1) * (1 - cut);
    }

    public static int Capacity(float level, TeachingSettings s) =>
        s.MaxPupils <= 0 ? int.MaxValue : s.LevelsPerPupil <= 0 ? s.MaxPupils :
        Math.Clamp((int)(level / s.LevelsPerPupil), 1, s.MaxPupils);

    // Only the extra experience is shared or reduced. Base experience always counts in full.
    public static float LessonRate(float gap, float bond, int tired, bool sameMachine, int pupils, TeachingSettings s)
    {
        float extra = Tired(Multiplier(gap, bond, s), tired, s) - 1;
        return 1 + extra * (sameMachine ? 0.5f : 1) / (s.ShareBonus ? Math.Max(1, pupils) : 1);
    }

    /// <summary>The level teaching stops at for a teacher of this level.</summary>
    public static float StopLevel(float teacherLevel, TeachingSettings s) => teacherLevel - s.StopsBelow;

    /// <summary>Who teaches this gain, if anyone: of the candidates in range who are idle or working together, awake, out of a fight and far enough ahead, the
    /// one giving the most (a tired teacher gives less, <see cref="Tired"/>), then the most skilled, the nearer, the lower id (so the choice
    /// never depends on list order).</summary>
    public static Lesson? Find(string skill, GainSource source, float learnerLevel, IEnumerable<Candidate> candidates,
        Func<int, float> bondDays, TeachingSettings s)
    {
        if (!s.Enabled || !Teachable.Contains(skill) || !Taught(source)) return null;
        Candidate? best = null;
        float bestGives = 0;
        foreach (var c in candidates)
        {
            if (!c.Idle && !(source == GainSource.Work && c.SameMachine)) continue;
            if (c.Pupils >= Capacity(c.Level, s)) continue;
            if (!c.Awake || c.InCombat || c.Distance > s.Range) continue;
            if (c.Level - learnerLevel < s.MinGap || learnerLevel >= StopLevel(c.Level, s)) continue;
            float gives = LessonRate(c.Level - learnerLevel, bondDays(c.Id), c.Tired, c.SameMachine, c.Pupils + 1, s);
            if (best is not { } b || gives > bestGives || (gives == bestGives && (c.Level > b.Level || (c.Level == b.Level &&
                (c.Distance < b.Distance || (c.Distance == b.Distance && c.Id < b.Id))))))
                (best, bestGives) = (c, gives);
        }
        if (best is not { } t) return null;
        return new Lesson(t.Id, bestGives, StopLevel(t.Level, s));
    }

    /// <summary>How many times the teaching range away someone is still worth naming as too far.</summary>
    public const float FarRanges = 4;

    /// <summary>For a worker nobody teaches: who could if one thing were different, and what is in the way. Someone in range comes first, then the
    /// nearer, the lower id. Null when nobody near is far enough ahead.</summary>
    public static (int Id, Hindrance Why)? Missed(float learnerLevel, IEnumerable<Candidate> candidates, TeachingSettings s)
    {
        Candidate? best = null;
        foreach (var c in candidates)
        {
            if (c.Level - learnerLevel < s.MinGap || learnerLevel >= StopLevel(c.Level, s) || c.Distance > s.Range * FarRanges) continue;
            if (best is not { } b || c.Distance < b.Distance || (c.Distance == b.Distance && c.Id < b.Id)) best = c;
        }
        if (best is not { } t) return null;
        return (t.Id, t.Distance > s.Range ? Hindrance.Far : t.InCombat ? Hindrance.Fighting : !t.Awake ? Hindrance.NotAwake :
            !t.Idle && !t.SameMachine ? Hindrance.Busy : Hindrance.Full);
    }

    /// <summary>The gain's amount after a lesson. The cap is left as it came: it shapes the game's curve (each gain adds amount x
    /// ((cap - level) / cap)^2), so lowering it to the stop level would shrink every gain. Teaching stops at the stop level because
    /// <see cref="Find"/> finds no teacher past it.</summary>
    public static float Apply(float amount, Lesson lesson) => amount * lesson.Multiplier;

    /// <summary>True when the learner has reached all this teacher can give: the moment for "has learned all X can teach".</summary>
    public static bool Graduated(float learnerLevel, float teacherLevel, TeachingSettings s) =>
        learnerLevel >= StopLevel(teacherLevel, s);
}
