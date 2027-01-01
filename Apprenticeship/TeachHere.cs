using System.Numerics;
using Meitou.Data.Gameplay.Ai;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Ai;
using Meitou.Simulation.FirstAid;
using Meitou.Simulation.Locks;
using Meitou.Simulation.Movement;
using Meitou.Simulation.Production;
using Meitou.Simulation.Player;

namespace Apprenticeship;

/// <summary>
/// The player's press of "Teach here" (<see cref="Stop"/> false: the character's post is where they stand now) or "Stop teaching".
/// </summary>
public sealed record TeachHereCommand(CharacterId Who, bool Stop) : SimCommand;

/// <summary>
/// The "Teach here" job (docs/apprenticeship.md "Teach here"): its holder stands at their post, free to teach, and walks back to it after
/// anything that took them away (a fight, an order that is over, a job above it in the list). The engine saves the job; the posts are saved
/// here by lasting id, because a mod job's site must be a building to survive a load.
/// </summary>
public sealed class TeachHere : ITickSystem, IJobSource, IChooserOwner, IModSaveData
{
    /// <summary>
    /// The job's task type, in the mod's block (README "Numbers").
    /// </summary>
    public const TaskType Type = (TaskType)5400;

    /// <summary>
    /// The job's name in the jobs panel and on the Goal line.
    /// </summary>
    public const string Name = "Teaching here";

    /// <summary>
    /// How far from the post counts as being there without a walk, in world units (2 m).
    /// </summary>
    public const float Reach = 20;

    /// <summary>
    /// How far from the post along the ground a finished walk may end and still have got there, in world units (5 m): a slope or someone standing
    /// on the spot stops a walker short.
    /// </summary>
    public const float Near = 50;

    /// <summary>
    /// Whether <paramref name="at"/> is at the post, as far as a finished walk or the button goes: along the ground, whatever the slope.
    /// </summary>
    public static bool Arrived(Vector3 at, Vector3 post) => Vector2.Distance(new(at.X, at.Z), new(post.X, post.Z)) <= Near;

    /// <summary>
    /// Ticks before someone who could not get back to their post tries again (10 seconds).
    /// </summary>
    public const int RetryTicks = 300;

    /// <summary>
    /// Ticks someone hurt is given to set off for bed (5 seconds). The game has reasons of its own not to send them (selected, standing outside
    /// any place of the player's), and then they teach on.
    /// </summary>
    public const int BedTicks = 150;

    /// <summary>
    /// Game hours before someone hurt who did not go to bed is given the chance again.
    /// </summary>
    public const double BedAgainHours = 1;

    const int FormatVersion = 1;

    readonly Dictionary<ulong, Vector3> _posts = [];
    readonly Dictionary<ulong, long> _retry = [];
    readonly Dictionary<ulong, (long Until, double Again)> _bed = [];     // hurt and let go for bed: until which tick, and when to ask again
    long _next = long.MinValue;

    /// <summary>
    /// Where each holder's post is, replaced whole by the serial step: the interface reads it from its own thread.
    /// </summary>
    public IReadOnlyDictionary<CharacterId, Vector3> Posts => _shown;

    volatile Dictionary<CharacterId, Vector3> _shown = [];

    public void Register(ChooserRegistry chooser) => chooser.Jobs(Type, this);

    #region The player's press

    public void Inputs(World world, IReadOnlyList<SimCommand> commands)
    {
        foreach (var command in commands)
            if (command is TeachHereCommand press) Press(world, press);
    }

    void Press(World world, TeachHereCommand press)
    {
        if (!world.Characters.TryResolveNext(press.Who, out int slot) || world.Characters.Cold(slot) is not { } cold) return;
        ulong id = TeachingSystem.Lasting(world, press.Who);
        _retry.Remove(id);
        _bed.Remove(id);
        Drop(world, slot);                                    // a walk to the old post, or the wait at it
        if (press.Stop)
        {
            _posts.Remove(id);
            cold.Jobs.RemoveAll(j => j.Type == Type);
        }
        else if (id != 0 && Availability.Squadmate(world, cold))
        {
            _posts[id] = world.Characters.Next[slot].Position;
            if (!cold.Jobs.Any(j => j.Type == Type)) cold.Jobs.Add(PermaJob.Untargeted(Type));   // a moved post keeps the job's place in the list
            cold.Orders = (cold.Orders | CharacterOrders.Jobs) & ~AllJobsOff;
        }
        _next = long.MinValue;
    }

    #endregion

    #region Job

    /// <summary>
    /// The engine's "every job off" (CharacterOrders.AllJobsOff, newer than the oldest supported Meitou, where the bit is unused): left set, a
    /// load would turn the jobs switch off again.
    /// </summary>
    const CharacterOrders AllJobsOff = (CharacterOrders)256;

    static bool OnJob(CharacterCold? cold) => cold?.Running is { Source: TaskSource.Job, Row: Type };

    Vector3? PostOf(World world, int slot) =>
        _posts.TryGetValue(TeachingSystem.Lasting(world, world.Characters.IdOf(slot)), out var post) ? post : null;

    static bool At(World world, int slot, Vector3 post) => Vector3.Distance(world.Characters.Next[slot].Position, post) <= Reach;

    /// <summary>
    /// Ends the job's walk or wait, so that the Goal line doesn't go on naming it.
    /// </summary>
    static void Drop(World world, int slot)
    {
        if (OnJob(world.Characters.Cold(slot))) TaskStart.End(world, slot, TaskEnd.Stopped);
    }

    /// <summary>
    /// Whether the character can go to their post or stand at it: up and about, and not wanted in bed. Someone hurt goes to bed first where the
    /// game would send them ("Sleep when injured"), which every listed job comes before, and stays there until healed.
    /// </summary>
    bool Able(World world, int slot)
    {
        if (world.Characters.Cold(slot) is not { Medical.Incapacitated: false } cold || !cold.CarriedBy.IsNone) return false;
        if (cold.InSomething == HeldState.Bed) return !Hurt(cold);
        if (cold.InSomething != HeldState.None) return false;

        return !WantedInBed(world, slot, cold)
            || _bed.TryGetValue(TeachingSystem.Lasting(world, world.Characters.IdOf(slot)), out var wait) && world.Tick >= wait.Until;
    }

    static bool Hurt(CharacterCold cold) =>
        cold is { Medical: { } medical, Race: { } race } && medical.RestedLevel(race, 0.5f) <= RowStates.RestedPast;

    /// <summary>
    /// Whether "Sleep when injured" has a bed of the squad's for them. Nobody on hold, sneaking or carrying someone is sent.
    /// </summary>
    static bool WantedInBed(World world, int slot, CharacterCold cold) =>
        Hurt(cold) && !Orders.Holding(cold) && (cold.Orders & CharacterOrders.Sneak) == 0 && cold.Carrying.IsNone
        && (SquadAiRules.For(world, cold) & SquadAi.Sleep) != 0 && FirstAidSystem.OrganicAidNeed(world, cold) <= 0
        && world.Systems.OfType<BedSystem>().FirstOrDefault()?.FindFor(world, slot) is { } bed && bed.Owner == cold.Faction;

    /// <summary>
    /// Once a second: starts, renews or clears the time a hurt holder is let go for bed.
    /// </summary>
    void GiveBedTime(World world, int slot, CharacterCold cold, ulong id)
    {
        bool going = cold.InSomething == HeldState.Bed || cold.Running is { Implicit: true, Row: TaskType.GoHomeAndGoToBed };
        if (going || !WantedInBed(world, slot, cold)) _bed.Remove(id);
        else if (!_bed.TryGetValue(id, out var wait) || world.GameHours >= wait.Again)
            _bed[id] = (world.Tick + BedTicks, world.GameHours + BedAgainHours);
    }

    /// <summary>
    /// Whether the post is out of the game's own reach for jobs (650 m): a teacher taken on a trip does not walk home alone.
    /// </summary>
    static bool TooFar(World world, int slot, Vector3 post) =>
        Vector3.DistanceSquared(world.Characters.Next[slot].Position, post) >= ProductionSystem.JobRangeSq;

    public DecisionCheck CanRun(World world, int slot, int k) =>
        PostOf(world, slot) is not { } post || !Able(world, slot) ? DecisionCheck.No(null)
        : OnJob(world.Characters.Cold(slot)) ? DecisionCheck.Runs
        : TooFar(world, slot, post) ? DecisionCheck.No(null) : DecisionCheck.Run;

    public void Start(World world, int slot, int k)
    {
        if (PostOf(world, slot) is not { } post) return;
        if (At(world, slot, post)) Wait(world, slot, k);
        else TaskStart.Start(world, slot, new TaskRequest(CharacterTask.GoTo, Type, TaskSource.Job) { Point = post, Job = k });
    }

    static void Wait(World world, int slot, int k) =>
        TaskStart.Start(world, slot, new TaskRequest(CharacterTask.Idle, Type, TaskSource.Job) { Job = k });

    public void Stop(World world, int slot, int k) => Drop(world, slot);

    /// <summary>
    /// Once a second: a holder whose walk ended waits at the post; one moved off it walks back; one whose walk ended short waits where they got to
    /// and tries again later; one whose job the player took off the list,
    /// or whose jobs switch is off, is let go. A job loaded without its post takes the spot they stand on.
    /// </summary>
    public void SlowWorld(World world)
    {
        if (world.Tick < _next) return;
        _next = world.Tick + TeachingSystem.Refresh;

        var table = world.Characters;
        var shown = new Dictionary<CharacterId, Vector3>();
        var held = new HashSet<ulong>();
        for (int slot = 0; slot < table.Next.Length; slot++)
        {
            if (!table.Next[slot].Alive || table.Cold(slot) is not { } cold) continue;
            int k = cold.Jobs.Count == 0 ? -1 : cold.Jobs.FindIndex(j => j.Type == Type);
            if (k < 0)
            {
                Drop(world, slot);
                continue;
            }

            var who = table.IdOf(slot);
            ulong id = TeachingSystem.Lasting(world, who);
            if (id == 0) continue;
            held.Add(id);
            if (!_posts.TryGetValue(id, out var post)) _posts[id] = post = table.Next[slot].Position;
            shown[who] = post;
            GiveBedTime(world, slot, cold, id);
            if (!OnJob(cold)) continue;
            if (!Orders.Has(cold, CharacterOrders.Jobs) || !Able(world, slot))
            {
                Drop(world, slot);
                continue;
            }
            if ((CharacterTask)table.Next[slot].Task != CharacterTask.Idle) continue;
            if (TooFar(world, slot, post))
            {
                Drop(world, slot);
                continue;
            }

            if (Arrived(table.Next[slot].Position, post))
            {
                _retry.Remove(id);
                if (cold.Running!.Task != CharacterTask.Idle) Wait(world, slot, k);
            }
            else if (!_retry.TryGetValue(id, out long again)) _retry[id] = world.Tick + (cold.Running!.Task == CharacterTask.GoTo ? RetryTicks : 0);
            else if (world.Tick >= again)
            {
                _retry.Remove(id);
                Start(world, slot, k);
            }
        }

        foreach (ulong id in _posts.Keys.Where(id => !held.Contains(id)).ToList())
        {
            _posts.Remove(id);
            _retry.Remove(id);
            _bed.Remove(id);
        }
        _shown = shown;
    }

    #endregion

    #region Save

    /// <summary>
    /// Writes the posts: a format version, the count, then each holder's lasting id and spot.
    /// </summary>
    public void Write(Stream stream)
    {
        using var w = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true);
        w.Write(FormatVersion);
        w.Write(_posts.Count);
        foreach (var (id, at) in _posts.OrderBy(p => p.Key))
        {
            w.Write(id);
            w.Write(at.X);
            w.Write(at.Y);
            w.Write(at.Z);
        }
    }

    /// <summary>
    /// Replaces the posts with those written by <see cref="Write"/>. A newer format or a cut-off stream keeps what was read before it.
    /// </summary>
    public void Read(Stream stream)
    {
        _posts.Clear();
        _retry.Clear();
        _bed.Clear();
        using var r = new BinaryReader(stream, System.Text.Encoding.UTF8, leaveOpen: true);
        try
        {
            if (r.ReadInt32() != FormatVersion) return;
            int count = r.ReadInt32();
            for (int i = 0; i < count; i++) _posts[r.ReadUInt64()] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        }
        catch (EndOfStreamException)
        {
        }
    }

    #endregion
}
