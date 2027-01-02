using System.Numerics;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using PairKey = (Meitou.Simulation.CharacterId Teacher, Meitou.Simulation.CharacterId Learner, Meitou.Data.Gameplay.Bodies.StatsEnumerated Skill);

namespace Apprenticeship;

/// <summary>
/// Squad teaching (docs/apprenticeship.md "Squad teaching"): once a second the serial step works out, for each of the player's people, who
/// teaches them (<see cref="TeachingRules.Find"/>). The experience filter applies the resulting class size and bonus to each gain. Lessons start and end with a notice. With The Wasteland Remembers 8+ loaded, each
/// snapshot also reports the time each pair taught, and each graduation (<see cref="TwrLink"/>). Game time at lessons builds each pair's
/// bond (<see cref="Bonds"/>), saved with the game.
/// </summary>
public sealed class TeachingSystem(ApprenticeshipSettings settings, Action<string> notice, TwrLink? twr = null, KenZzzLink? kenzzz = null,
    WorkBarsLink? workBars = null, Action<string>? log = null, Action<World, CharacterId, string>? say = null,
    Func<string, string?>? toolMesh = null) : IExperienceFilter, IModSaveData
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

    sealed record Person(CharacterId Id, Vector3 At, bool Idle, bool Awake, bool InCombat, int Tired,
        CharacterStats Stats, ulong Lasting, StatsEnumerated Skill, string? Site, bool Paid);

    sealed record Learner(CharacterId Teacher, StatsEnumerated Skill, bool Paid, float Level, float Bond,
        int Tired, bool SameMachine, int Pupils);

    readonly KenZzzLink _kenzzz = kenzzz ?? new KenZzzLink();

    /// <summary>
    /// The last snapshot, replaced whole by the serial step and never changed: the filter reads it from any thread.
    /// </summary>
    volatile Dictionary<CharacterId, Learner> _learners = [];

    /// <summary>
    /// The character panel's lines for each of the player's people with something to show, and who is far enough ahead of another of
    /// them in some trade to teach it. Replaced whole by the serial step: the interface reads them from its own thread.
    /// </summary>
    internal IReadOnlyDictionary<CharacterId, IReadOnlyList<LessonLine>> Panel => _panel;
    internal IReadOnlySet<CharacterId> CanTeach => _canTeach;
    volatile Dictionary<CharacterId, IReadOnlyList<LessonLine>> _panel = [];
    volatile HashSet<CharacterId> _canTeach = [];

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

    // Work gains from mods that do not call UseSkill also establish demand for the next snapshot.
    Dictionary<CharacterId, (long Tick, StatsEnumerated Skill)> _work = [];

    public float Gain(World world, in ExperienceGain gain)
    {
        if (!settings.Teaching || gain.Amount <= 0 || Skills.Index(gain.Skill) < 0) return gain.Amount;
        var source = Skills.Source(gain.Source);
        if (TeachingRules.Taught(source))
        {
            lock (_lock)
            {
                if (!_work.TryGetValue(gain.Character, out var last) || gain.Tick > last.Tick ||
                    (gain.Tick == last.Tick && gain.Skill < last.Skill))
                    _work[gain.Character] = (gain.Tick, gain.Skill);
            }
        }
        if (!_learners.TryGetValue(gain.Character, out var l) || gain.Skill != l.Skill) return gain.Amount;
        if (gain.Source == ExperienceSource.Other && l.Paid && gain.Tick % Availability.PaidInterval == 0)
            source = GainSource.Work;
        if (!TeachingRules.Taught(source) || (l.SameMachine && source != GainSource.Work)) return gain.Amount;

        var rules = Rules;
        float gap = l.Level - gain.Level;
        if (gap < rules.MinGap || TeachingRules.Graduated(gain.Level, l.Level, rules)) return gain.Amount;
        float multiplier = TeachingRules.LessonRate(gap, l.Bond, l.Tired, l.SameMachine, l.Pupils, rules);
        lock (_lock)
        {
            var key = (l.Teacher, gain.Character, gain.Skill);
            _hits[key] = Math.Max(_hits.GetValueOrDefault(key), multiplier);
        }
        return gain.Amount * multiplier;
    }

    /// <summary>
    /// Once every <see cref="Refresh"/> ticks: the notices for lessons since the last, graduations, and a new snapshot.
    /// </summary>
    public void SlowWorld(World world)
    {
        PutAway(world);
        if (world.Tick < _next) return;
        _next = world.Tick + Refresh;
        // Game seconds since the last snapshot: a pair with a boosted gain in that time counts as teaching for all of it.
        var seconds = Math.Min((_last == long.MinValue ? Refresh : world.Tick - _last) * (double)world.TickSeconds, TwrLink.MaxTeachingSeconds);
        _last = world.Tick;
        // Game days since the last snapshot, for bonds; none for the first one after a load.
        var days = double.IsNaN(_lastHours) ? 0 : Math.Clamp(world.GameHours - _lastHours, 0, MaxBondHours) / 24;
        _lastHours = world.GameHours;

        Dictionary<PairKey, float> all;
        Dictionary<CharacterId, (long Tick, StatsEnumerated Skill)> work;
        lock (_lock)
        {
            (all, _hits) = (_hits, []);
            (work, _work) = (_work, []);
        }
        var hits = all.Keys.ToHashSet();
        _lessons = all.GroupBy(h => h.Key.Learner)
            .ToDictionary(g => g.Key, g => g.MaxBy(h => h.Value) is var best ? (best.Key.Teacher, best.Value) : default);

        var rules = Rules;
        Summarise(world, log);
        Losses(world);
        foreach (var pair in hits)
        {
            var (teacherName, learnerName, hours) = _today.GetValueOrDefault(pair, (Name(world, pair.Teacher), Name(world, pair.Learner), 0));
            _today[pair] = (teacherName, learnerName, hours + days * 24);
        }

        foreach (var (teacher, learner) in hits.Select(p => (p.Teacher, p.Learner)).Distinct())
            Bonds.Add(Lasting(world, teacher), Lasting(world, learner), days);

        Talk(world, hits, days * 24);
        Show(world, hits);

        foreach (var pair in hits.OrderBy(p => p.Learner.Slot).ThenBy(p => p.Skill))
        {
            // A wider gap can restart lessons. Keep notices and graduation reports once per session.
            if (!_graduated.Contains(pair)) _taught.Add(pair);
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
        if (settings.Teaching)
        {
            var (learners, missed, able) = Snapshot(world, rules, _kenzzz, Bonds, work, _learners);
            _learners = learners;
            _canTeach = able;
            _panel = Describe(world, learners, missed, rules);
        }
        else (_learners, _panel, _canTeach) = ([], [], []);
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
                if (Free(world, first.Teacher)) FaceLearner(world, first);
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
        var firsts = settings.TeachersDemonstrate ? Firsts(pairs).Where(p => Free(world, p.Teacher)).ToDictionary(p => p.Teacher) : [];
        foreach (var teacher in _shown.Keys.Where(t => !firsts.ContainsKey(t)).ToList())
        {
            if (_shown[teacher].Clip is { } clip && Cold(world, teacher) is { } cold) Demonstrations.Stop(cold, clip);
            if (_tools.ContainsKey(teacher)) _tools[teacher] = world.Tick;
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
    string? Demonstrate(World world, PairKey pair)
    {
        FaceLearner(world, pair);
        var chars = world.Characters;
        if (!chars.TryResolveNext(pair.Learner, out int l) || chars.Cold(l) is not { } learner) return null;
        if (Cold(world, pair.Teacher) is not { } teacher || Demonstrations.Clip(learner, chars.Previous[l]) is not { } clip) return null;

        long until = world.Tick + Ticks(world, Demonstrations.ForSeconds);
        Demonstrations.Play(teacher, clip, until);
        if (Demonstrations.CanPlay && learner is { Operating: true, OperateToolHeld: true, OperateTool: { } tool } && toolMesh?.Invoke(tool) is { Length: > 0 } mesh)
        {
            Demonstrations.Hold(teacher, mesh);
            _tools[pair.Teacher] = until;
        }
        return clip;
    }

    /// <summary>
    /// The teachers holding their pupil's tool, and until which tick.
    /// </summary>
    readonly Dictionary<CharacterId, long> _tools = [];

    /// <summary>
    /// Every tick: a demonstration that is over, or broken off by something else to do, puts the tool away.
    /// </summary>
    void PutAway(World world)
    {
        if (_tools.Count == 0) return;
        foreach (var (teacher, until) in _tools.ToList())
        {
            if (world.Tick <= until && Free(world, teacher)) continue;
            if (Cold(world, teacher) is { } cold) Demonstrations.PutAway(cold);
            _tools.Remove(teacher);
        }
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

    static bool Free(World world, CharacterId who) =>
        world.Characters.TryResolveNext(who, out int slot) && world.Characters.Cold(slot) is { } cold &&
        Availability.Idle(cold, world.Characters.Next[slot]);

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
    /// The note on a learner's Work Bars bar while a gain of theirs was boosted in the last second: "Hollin x1.75"; null otherwise.
    /// Short, because the bar cuts off both ends of a text wider than itself.
    /// </summary>
    public string? Caption(World world, CharacterId who) =>
        settings.Teaching && _lessons.TryGetValue(who, out var l)
            ? string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{Name(world, l.Teacher)} x{l.Multiplier:0.##}")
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
    /// The panel's lines: a learner's teacher, a teacher's pupils, a post nobody learns at, and what keeps a worker from a lesson.
    /// </summary>
    static Dictionary<CharacterId, IReadOnlyList<LessonLine>> Describe(World world, Dictionary<CharacterId, Learner> learners,
        Dictionary<CharacterId, (CharacterId Teacher, StatsEnumerated Skill, Hindrance Why)> missed, TeachingSettings rules)
    {
        var lines = new Dictionary<CharacterId, IReadOnlyList<LessonLine>>();
        void Add(CharacterId who, LessonLine line) => lines[who] = [.. lines.GetValueOrDefault(who) ?? [], line];

        float Rate(CharacterId who, Learner l) => TeachingRules.LessonRate(l.Level - (Level(world, who, l.Skill) ?? l.Level), l.Bond, l.Tired,
            l.SameMachine, l.Pupils, rules);

        foreach (var (who, l) in learners)
            Add(who, LessonLines.Learning(Name(world, l.Teacher), Skills.Trade(l.Skill), Rate(who, l), TeachingRules.StopLevel(l.Level, rules)));
        foreach (var (who, m) in missed) Add(who, LessonLines.Missed(Name(world, m.Teacher), Skills.Trade(m.Skill), m.Why));
        foreach (var pupils in learners.OrderBy(p => p.Key.Slot).GroupBy(p => p.Value.Teacher))
            Add(pupils.Key, LessonLines.Teaching([.. pupils.Select(p => (Name(world, p.Key), Skills.Trade(p.Value.Skill), Rate(p.Key, p.Value)))],
                TeachingRules.Capacity(pupils.Max(p => p.Value.Level), rules)));

        var chars = world.Characters;
        for (int slot = 0; slot < chars.Next.Length; slot++)
            if (chars.Next[slot].Alive && chars.Cold(slot) is { Jobs.Count: > 0 } cold && cold.Jobs.Any(j => j.Type == TeachHere.Type)
                && chars.IdOf(slot) is var who && !lines.ContainsKey(who)) Add(who, LessonLines.Waiting);
        return lines;
    }

    // Reserve places in the serial step: pupils of the last snapshot first, then the others in slot order. Parallel gain
    // order must never decide who gets a place or make the first pupil receive a larger share than the last.
    static (Dictionary<CharacterId, Learner> Learners, Dictionary<CharacterId, (CharacterId Teacher, StatsEnumerated Skill, Hindrance Why)> Missed,
        HashSet<CharacterId> CanTeach) Snapshot(World world, TeachingSettings rules, KenZzzLink kenzzz, Bonds bonds,
        Dictionary<CharacterId, (long Tick, StatsEnumerated Skill)> work, Dictionary<CharacterId, Learner> before)
    {
        var chars = world.Characters;
        var people = new List<Person>();
        for (int slot = 0; slot < chars.Previous.Length; slot++)
        {
            ref readonly var hot = ref chars.Previous[slot];
            if (!hot.Alive || chars.Cold(slot) is not { Stats: { } stats, Medical: not { Dead: true } } cold || !Availability.Squadmate(world, cold)) continue;   // a body still lies there
            var id = chars.IdOf(slot);
            var paid = Availability.PaidSite(cold, hot, world.Tick);
            bool active = cold.SkillInUseTick >= world.Tick - 1 || paid != null;
            var skill = active ? cold.SkillInUse :
                work.TryGetValue(id, out var last) && last.Tick > cold.SkillInUseTick ? last.Skill : StatsEnumerated.None;
            bool idle = skill == StatsEnumerated.None && Availability.Idle(cold, hot);
            people.Add(new(id, hot.Position, idle, Availability.Awake(world, slot, cold),
                Availability.InCombat(cold), kenzzz.Tired(stats), stats, bonds.Count == 0 ? 0 : Lasting(world, id),
                skill, Availability.Machine(cold, paid), paid is { Length: > 0 }));
        }

        var learners = new Dictionary<CharacterId, Learner>();
        var counts = new Dictionary<CharacterId, int>();
        var candidates = new List<Candidate>();

        // The best lesson open to someone, of every teacher or of one; the place they hold already counts as free to them.
        Lesson? Best(Person me, CharacterId? only)
        {
            if (Skills.Teachable(me.Skill) is not { } trade) return null;
            Look(me, only, false);
            return TeachingRules.Find(trade, GainSource.Work, me.Stats.Stored(me.Skill), candidates, k => Bond(k, me), rules);
        }

        // The others as someone at work sees them; those busy elsewhere only when asked for.
        void Look(Person me, CharacterId? only, bool busy)
        {
            CharacterId? held = learners.TryGetValue(me.Id, out var mine) ? mine.Teacher : null;
            candidates.Clear();
            for (int k = 0; k < people.Count; k++)
            {
                var p = people[k];
                if (p.Id == me.Id || (only is { } one && p.Id != one)) continue;
                bool same = me.Site is { Length: > 0 } && me.Site == p.Site && p.Skill == me.Skill;
                if (!busy && !p.Idle && !same) continue;
                candidates.Add(new(k, p.Stats.Stored(me.Skill), Vector3.Distance(p.At, me.At), p.Idle,
                    p.Awake, p.InCombat, p.Tired, same, counts.GetValueOrDefault(p.Id) - (held == p.Id ? 1 : 0)));
            }
        }

        float Bond(int teacher, Person me) => (float)bonds.Days(people[teacher].Lasting, me.Lasting);

        void Take(Person me, Lesson lesson)
        {
            if (learners.TryGetValue(me.Id, out var old)) counts[old.Teacher]--;
            var teacher = people[lesson.Teacher];
            counts[teacher.Id] = counts.GetValueOrDefault(teacher.Id) + 1;
            learners[me.Id] = new(teacher.Id, me.Skill, me.Paid, teacher.Stats.Stored(me.Skill),
                Bond(lesson.Teacher, me), teacher.Tired, !teacher.Idle, counts[teacher.Id]);
        }

        // Everyone who had a place keeps it before anyone moves or joins, so nobody is put out mid-lesson.
        var kept = new List<Person>();
        foreach (var me in people)
        {
            if (!before.TryGetValue(me.Id, out var last) || Best(me, last.Teacher) is not { } lesson) continue;
            Take(me, lesson);
            kept.Add(me);
        }

        // A pupil moves only to a teacher who gives more and has room.
        foreach (var me in kept)
        {
            if (Best(me, learners[me.Id].Teacher) is { } now && Best(me, null) is { } better && better.Multiplier > now.Multiplier)
                Take(me, better);
        }

        foreach (var me in people)
            if (!learners.ContainsKey(me.Id) && Best(me, null) is { } lesson) Take(me, lesson);

        if (rules.ShareBonus)
            foreach (var (id, l) in learners)
                learners[id] = l with { Pupils = counts[l.Teacher] };

        var missed = new Dictionary<CharacterId, (CharacterId, StatsEnumerated, Hindrance)>();
        foreach (var me in people)
        {
            if (learners.ContainsKey(me.Id) || Skills.Teachable(me.Skill) is null) continue;
            Look(me, null, true);
            if (TeachingRules.Missed(me.Stats.Stored(me.Skill), candidates, rules) is { } miss)
                missed[me.Id] = (people[miss.Id].Id, me.Skill, miss.Why);
        }

        // Someone can teach when they are far enough ahead of another of the player's people in any trade, near or not.
        var lowest = Skills.Taught.Select(s => (Skill: s, Level: people.Count == 0 ? 0 : people.Min(p => p.Stats.Stored(s)))).ToList();
        return (learners, missed, people.Where(p => lowest.Any(l => p.Stats.Stored(l.Skill) - l.Level > rules.MinGap)).Select(p => p.Id).ToHashSet());
    }

    /// <summary>
    /// The trained level, without status effects' modifiers (injuries, drugs, other mods' effects): <see cref="CharacterStats.Stored"/>.
    /// </summary>
    static float? Level(World world, CharacterId who, StatsEnumerated skill) =>
        world.Characters.TryResolveNext(who, out int slot) && world.Characters.Cold(slot)?.Stats is { } stats ? stats.Stored(skill) : null;

    static string Name(World world, CharacterId who) => world.Characters.NameOf(who);

    internal static ulong Lasting(World world, CharacterId who) => world.LastingIds.GetOrGive(who).Value;
}
