using System.Numerics;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using PairKey = (Meitou.Simulation.CharacterId Teacher, Meitou.Simulation.CharacterId Learner, Meitou.Data.Gameplay.Bodies.StatsEnumerated Skill);

namespace Apprenticeship;

/// <summary>
/// Squad teaching (docs/apprenticeship.md "Squad teaching"): once a second the serial step works out, for each of the player's people, who
/// could teach them (<see cref="Availability"/>, distance, levels); the experience filter then asks <see cref="TeachingRules.Find"/> for each
/// gain from that snapshot only, and multiplies the gain. Lessons start and end with a notice. With The Wasteland Remembers 8+ loaded, each
/// snapshot also reports the time each pair taught, and each graduation (<see cref="TwrLink"/>). Game time at lessons builds each pair's
/// bond (<see cref="Bonds"/>), saved with the game.
/// </summary>
public sealed class TeachingSystem(ApprenticeshipSettings settings, Action<string> notice, TwrLink? twr = null, KenZzzLink? kenzzz = null,
    WorkBarsLink? workBars = null, Action<string>? log = null, Action<World, CharacterId, string>? say = null) : IExperienceFilter, IModSaveData
{
    readonly Action<World, CharacterId, string> _say = say ?? ((world, who, text) => world.Bark(who, text));

    /// <summary>
    /// Each teacher's game hours of teaching since their last line, and how many lines they have said this session (<see cref="TeacherLines"/>).
    /// </summary>
    readonly Dictionary<CharacterId, (double Hours, int Said)> _talk = [];

    /// <summary>
    /// The most game hours one snapshot adds to a bond: a jump in the clock (a load, a long sleep skipped) is not a lesson.
    /// </summary>
    public const double MaxBondHours = 1;

    /// <summary>
    /// Ticks between snapshots: a second at normal speed.
    /// </summary>
    public const int Refresh = 30;

    /// <summary>
    /// The people who might teach one learner (in slot order) and, for each taught skill (<see cref="Skills.Taught"/>), them as the rules
    /// see them. <see cref="Candidate.Id"/> is the place in <see cref="Teachers"/>.
    /// </summary>
    sealed record Learner(CharacterId[] Teachers, Candidate[][] BySkill, float[] BondDays);

    readonly KenZzzLink _kenzzz = kenzzz ?? new KenZzzLink();

    /// <summary>
    /// The last snapshot, replaced whole by the serial step and never changed: the filter reads it from any thread.
    /// </summary>
    volatile Dictionary<CharacterId, Learner> _learners = [];

    readonly Lock _lock = new();
    Dictionary<PairKey, float> _hits = [];

    /// <summary>
    /// Each learner's lesson in the last snapshot: the teacher and the highest multiplier given. Replaced whole by the serial step.
    /// </summary>
    volatile Dictionary<CharacterId, (CharacterId Teacher, float Multiplier)> _lessons = [];

    /// <summary>
    /// Pairs whose lesson was announced this session; pairs taught and not yet graduated; pairs graduated this session.
    /// </summary>
    readonly HashSet<PairKey> _announced = [], _taught = [], _graduated = [];

    long _next = long.MinValue, _last = long.MinValue;
    double _lastHours = double.NaN;

    /// <summary>
    /// The game day being summed for the log, and each pair's hours at lessons in it with their names at the time.
    /// </summary>
    long _day = long.MinValue;
    readonly Dictionary<PairKey, (string Teacher, string Learner, double Hours)> _today = [];

    /// <summary>
    /// The least time at lessons together, in game days, for a death to be told as losing a teacher or a pupil.
    /// </summary>
    public const double LossDays = 1;

    /// <summary>
    /// The player's people alive at the last snapshot, by lasting id, with their names; empty until a bond exists.
    /// </summary>
    Dictionary<ulong, string> _living = [];

    /// <summary>
    /// Days at lessons for each pair, changed only by the serial step and by <see cref="Read"/>.
    /// </summary>
    internal Bonds Bonds { get; } = new();

    /// <summary>
    /// The rules' settings from the player's.
    /// </summary>
    TeachingSettings Rules => settings.Rules();

    /// <summary>
    /// The gain, multiplied when a free teacher stands near. Any thread: reads only the snapshot.
    /// </summary>
    public float Gain(World world, in ExperienceGain gain)
    {
        if (!settings.Teaching || Skills.Index(gain.Skill) is var i && i < 0) return gain.Amount;
        if (!_learners.TryGetValue(gain.Character, out var learner)) return gain.Amount;

        var lesson = TeachingRules.Find(Skills.Teachable(gain.Skill)!, Skills.Source(gain.Source), gain.Level, learner.BySkill[i], k => learner.BondDays[k], Rules);
        if (lesson is not { } l) return gain.Amount;

        lock (_lock)
        {
            var key = (learner.Teachers[l.Teacher], gain.Character, gain.Skill);
            _hits[key] = Math.Max(_hits.GetValueOrDefault(key), l.Multiplier);
        }
        return TeachingRules.Apply(gain.Amount, l);
    }

    /// <summary>
    /// Once every <see cref="Refresh"/> ticks: the notices for lessons since the last, graduations, and a new snapshot.
    /// </summary>
    public void SlowWorld(World world)
    {
        if (world.Tick < _next) return;
        _next = world.Tick + Refresh;
        // Game seconds since the last snapshot: a pair with a boosted gain in that time counts as teaching for all of it.
        var seconds = Math.Min((_last == long.MinValue ? Refresh : world.Tick - _last) * (double)world.TickSeconds, TwrLink.MaxTeachingSeconds);
        _last = world.Tick;
        // Game days since the last snapshot, for bonds; none for the first one after a load.
        var days = double.IsNaN(_lastHours) ? 0 : Math.Clamp(world.GameHours - _lastHours, 0, MaxBondHours) / 24;
        _lastHours = world.GameHours;

        Dictionary<PairKey, float> all;
        lock (_lock) (all, _hits) = (_hits, []);
        var hits = all.Keys.ToHashSet();
        _lessons = all.Where(h => !_graduated.Contains(h.Key)).GroupBy(h => h.Key.Learner)
            .ToDictionary(g => g.Key, g => g.MaxBy(h => h.Value) is var best ? (best.Key.Teacher, best.Value) : default);

        var rules = Rules;
        Summarise(world, log);
        Losses(world);
        foreach (var pair in hits.Where(p => !_graduated.Contains(p)))
        {
            var (teacherName, learnerName, hours) = _today.GetValueOrDefault(pair, (Name(world, pair.Teacher), Name(world, pair.Learner), 0));
            _today[pair] = (teacherName, learnerName, hours + days * 24);
        }

        foreach (var (teacher, learner) in hits.Where(p => !_graduated.Contains(p)).Select(p => (p.Teacher, p.Learner)).Distinct())
            Bonds.Add(Lasting(world, teacher), Lasting(world, learner), days);

        Talk(world, hits.Where(p => !_graduated.Contains(p)), days * 24);
        Show(world, hits.Where(p => !_graduated.Contains(p)));

        foreach (var pair in hits.OrderBy(p => p.Learner.Slot).ThenBy(p => p.Skill))
        {
            if (_graduated.Contains(pair)) continue;
            _taught.Add(pair);
            twr?.Teaching(Lasting(world, pair.Teacher), Lasting(world, pair.Learner), Skills.Teachable(pair.Skill)!, seconds);
            if (_announced.Add(pair) && Level(world, pair.Teacher, pair.Skill) is { } t)
                notice($"{Name(world, pair.Teacher)} is teaching {Name(world, pair.Learner)} {Skills.Trade(pair.Skill)}, up to level {TeachingRules.StopLevel(t, rules):0}.");
        }

        foreach (var pair in _taught.OrderBy(p => p.Learner.Slot).ThenBy(p => p.Skill).ToList())
        {
            if (Level(world, pair.Teacher, pair.Skill) is not { } t || Level(world, pair.Learner, pair.Skill) is not { } l)
            {
                _taught.Remove(pair);
                continue;
            }

            if (!TeachingRules.Graduated(l, t, rules)) continue;
            _taught.Remove(pair);
            _graduated.Add(pair);
            notice($"{Name(world, pair.Learner)} has learned all the {Skills.Trade(pair.Skill)} {Name(world, pair.Teacher)} can teach.");
            twr?.Graduated(Lasting(world, pair.Teacher), Lasting(world, pair.Learner), Skills.Teachable(pair.Skill)!);
        }

        workBars?.Show(Caption);
        _learners = settings.Teaching ? Snapshot(world, rules.Range, _kenzzz, Bonds) : [];
    }

    /// <summary>
    /// Adds <paramref name="hours"/> to each teacher in <paramref name="pairs"/>; one with <see cref="TeacherLines.Every"/> hours since their
    /// last line says the next, about the trade of their first pair.
    /// </summary>
    void Talk(World world, IEnumerable<PairKey> pairs, double hours)
    {
        if (!settings.TeachersSpeak || hours <= 0) return;
        double every = TeacherLines.Every(twr?.Version > 0);
        foreach (var first in Firsts(pairs))
        {
            var (since, said) = _talk.GetValueOrDefault(first.Teacher);
            since += hours;
            if (since >= every)
            {
                FaceLearner(world, first);
                _say(world, first.Teacher, TeacherLines.Line(Skills.Teachable(first.Skill)!, said));
                (since, said) = (0, said + 1);
            }
            _talk[first.Teacher] = (since, said);
        }
    }

    /// <summary>
    /// Each teacher's next demonstration tick and the clip they are playing (<see cref="Demonstrations"/>).
    /// </summary>
    readonly Dictionary<CharacterId, (long Next, string? Clip)> _shown = [];

    /// <summary>
    /// Each teacher in <paramref name="pairs"/> due a demonstration turns to the learner of their first pair and plays that learner's work clip
    /// for <see cref="Demonstrations.ForSeconds"/>; one no longer teaching stops theirs.
    /// </summary>
    void Show(World world, IEnumerable<PairKey> pairs)
    {
        var firsts = settings.TeachersDemonstrate ? Firsts(pairs).ToDictionary(p => p.Teacher) : [];
        foreach (var teacher in _shown.Keys.Where(t => !firsts.ContainsKey(t)).ToList())
        {
            if (_shown[teacher].Clip is { } clip && Cold(world, teacher) is { } cold) Demonstrations.Stop(cold, clip);
            _shown.Remove(teacher);
        }

        foreach (var (teacher, first) in firsts)
        {
            if (_shown.TryGetValue(teacher, out var shown) && world.Tick < shown.Next) continue;
            _shown[teacher] = (world.Tick + Ticks(world, Demonstrations.EverySeconds), Demonstrate(world, first));
        }
    }

    /// <summary>
    /// The teacher turns to the learner and plays the learner's work clip, if it has one; returns the clip.
    /// </summary>
    static string? Demonstrate(World world, PairKey pair)
    {
        FaceLearner(world, pair);
        var chars = world.Characters;
        if (!chars.TryResolveNext(pair.Learner, out int l) || chars.Cold(l) is not { } learner) return null;
        if (Cold(world, pair.Teacher) is not { } teacher || Demonstrations.Clip(learner, chars.Previous[l]) is not { } clip) return null;

        Demonstrations.Play(teacher, clip, world.Tick + Ticks(world, Demonstrations.ForSeconds));
        return clip;
    }

    /// <summary>
    /// Turns the pair's teacher to face their learner.
    /// </summary>
    static void FaceLearner(World world, PairKey pair)
    {
        var chars = world.Characters;
        if (chars.TryResolveNext(pair.Teacher, out int t) && chars.TryResolveNext(pair.Learner, out int l))
            Demonstrations.Face(world, t, chars.Next[l].Position);
    }

    /// <summary>
    /// Each teacher's first pair, by teacher, learner and skill order.
    /// </summary>
    static IEnumerable<PairKey> Firsts(IEnumerable<PairKey> pairs) =>
        pairs.OrderBy(p => p.Teacher.Slot)
            .ThenBy(p => p.Learner.Slot)
            .ThenBy(p => p.Skill)
            .GroupBy(p => p.Teacher)
            .Select(g => g.First());

    static long Ticks(World world, int seconds) => (long)Math.Ceiling(seconds / (double)world.TickSeconds);

    static CharacterCold? Cold(World world, CharacterId who) =>
        world.Characters.TryResolveNext(who, out int slot) ? world.Characters.Cold(slot) : null;

    /// <summary>
    /// For each of the player's people who died since the last snapshot, a notice for each living one of the player's people with a bond of at
    /// least <see cref="LossDays"/>: "Kite has lost Hollin, after 3 days at lessons together." Either may have been the teacher.
    /// </summary>
    void Losses(World world)
    {
        if (Bonds.Count == 0) return;
        var chars = world.Characters;
        var living = new Dictionary<ulong, string>();
        var died = new List<(ulong Id, string Name)>();
        for (int slot = 0; slot < chars.Previous.Length; slot++)
        {
            if (!chars.Previous[slot].Alive || chars.Cold(slot) is not { } cold || !Availability.Squadmate(world, cold)) continue;
            ulong id = Lasting(world, chars.IdOf(slot));
            if (cold.Medical?.Dead == true)
            {
                if (_living.ContainsKey(id)) died.Add((id, cold.Name));
            }
            else living[id] = cold.Name;
        }

        foreach (var (dead, deadName) in died)
        {
            foreach (var (id, name) in living)
            {
                double days = Bonds.Days(id, dead);
                if (days < LossDays) continue;
                int whole = (int)Math.Floor(days);
                notice($"{name} has lost {deadName}, after {whole} {(whole == 1 ? "day" : "days")} at lessons together.");
            }
        }

        _living = living;
    }

    /// <summary>
    /// When the game day has changed since the last snapshot: one line in the log for the day before, the time each pair spent at lessons
    /// ("Lessons on day 12: Hollin taught Kite cooking for 2.4 hours."), if any.
    /// </summary>
    void Summarise(World world, Action<string>? write)
    {
        long day = (long)Math.Floor(world.GameHours / 24);
        if (_day == long.MinValue) _day = day;
        if (day == _day) return;

        var taught = _today.Where(p => p.Value.Hours >= 0.05).OrderBy(p => p.Key.Learner.Slot).ThenBy(p => p.Key.Skill)
            .Select(p => string.Create(System.Globalization.CultureInfo.InvariantCulture,
                $"{p.Value.Teacher} taught {p.Value.Learner} {Skills.Trade(p.Key.Skill)} for {p.Value.Hours:0.0} hours"))
            .ToList();
        if (taught.Count > 0) write?.Invoke($"Lessons on day {_day}: {string.Join("; ", taught)}.");
        _today.Clear();
        _day = day;
    }

    /// <summary>
    /// The note on a learner's Work Bars bar while a gain of theirs was boosted in the last second: "taught by Hollin, x1.75"; null otherwise.
    /// </summary>
    public string? Caption(World world, CharacterId who) =>
        settings.Teaching && _lessons.TryGetValue(who, out var l)
            ? string.Create(System.Globalization.CultureInfo.InvariantCulture, $"taught by {Name(world, l.Teacher)}, x{l.Multiplier:0.##}")
            : null;

    /// <summary>
    /// Saves the bonds (<see cref="Bonds.Write"/>).
    /// </summary>
    public void Write(Stream stream) => Bonds.Write(stream);

    /// <summary>
    /// Loads the bonds (<see cref="Bonds.Read"/>).
    /// </summary>
    public void Read(Stream stream) => Bonds.Read(stream);

    /// <summary>
    /// For each of the player's people alive, the others within <paramref name="range"/> as candidates, with their bonds.
    /// </summary>
    static Dictionary<CharacterId, Learner> Snapshot(World world, float range, KenZzzLink kenzzz, Bonds bonds)
    {
        var chars = world.Characters;
        var people = new List<(CharacterId Id, Vector3 At, bool Idle, bool Awake, bool InCombat, int Tired, float[] Levels, ulong Lasting)>();
        for (int slot = 0; slot < chars.Previous.Length; slot++)
        {
            ref readonly var hot = ref chars.Previous[slot];
            if (!hot.Alive || chars.Cold(slot) is not { Stats: { } stats } cold || !Availability.Squadmate(world, cold)) continue;

            var levels = new float[Skills.Taught.Length];
            for (int i = 0; i < levels.Length; i++) levels[i] = stats.Stored(Skills.Taught[i]);
            people.Add((chars.IdOf(slot), hot.Position, Availability.Idle(cold, hot), Availability.Awake(world, slot, cold),
                Availability.InCombat(cold), kenzzz.Tired(stats), levels,
                bonds.Count == 0 ? 0 : Lasting(world, chars.IdOf(slot))));
        }

        var learners = new Dictionary<CharacterId, Learner>();
        foreach (var me in people)
        {
            var near = people.Where(p => p.Id != me.Id && Vector3.Distance(p.At, me.At) <= range).ToArray();
            if (near.Length == 0) continue;

            var bySkill = new Candidate[Skills.Taught.Length][];
            for (int i = 0; i < bySkill.Length; i++)
            {
                bySkill[i] = new Candidate[near.Length];
                for (int k = 0; k < near.Length; k++)
                    bySkill[i][k] = new Candidate(k, near[k].Levels[i], Vector3.Distance(near[k].At, me.At), near[k].Idle, near[k].Awake, near[k].InCombat,
                        near[k].Tired);
            }

            learners[me.Id] = new Learner(near.Select(p => p.Id).ToArray(), bySkill, near.Select(p => (float)bonds.Days(p.Lasting, me.Lasting)).ToArray());
        }

        return learners;
    }

    /// <summary>
    /// The trained level, without status effects' modifiers (injuries, drugs, other mods' effects): <see cref="CharacterStats.Stored"/>.
    /// </summary>
    static float? Level(World world, CharacterId who, StatsEnumerated skill) =>
        world.Characters.TryResolveNext(who, out int slot) && world.Characters.Cold(slot)?.Stats is { } stats ? stats.Stored(skill) : null;

    static string Name(World world, CharacterId who) => world.Characters.NameOf(who);

    static ulong Lasting(World world, CharacterId who) => world.LastingIds.GetOrGive(who).Value;
}
