// The read-only masters API for other mods (design "Part 2", "Still standing"). Other mods read it; Apprenticeship needs none of them.
// Contract: docs/apprenticeship.md, "Masters API". Change only by adding: a reader written against Version 1 must keep working.
namespace Apprenticeship;

/// <summary>A master as other mods see them: the roster's facts and their state in the game now.</summary>
/// <param name="Id">Stable id (<see cref="RosterMaster.Id"/>).</param>
/// <param name="Name">The name players see.</param>
/// <param name="Skills">Skill-screen names ("Weapon Smith", "Field Medic", "Melee Defence").</param>
/// <param name="Region">The region of their home ("The Deadlands").</param>
/// <param name="Place">The town they are in now: their home, or where they settled.</param>
/// <param name="InGame">True once the master is in the loaded game. While false the rest is the roster's plan, not news.</param>
/// <param name="Alive">False once the master has died: their skills then have no master.</param>
/// <param name="Settled">True once the master has left their home for <paramref name="Place"/> after a student's last lesson.</param>
public sealed record MasterView(
    string Id, string Name, IReadOnlyList<string> Skills, string Region, string Place, bool InGame, bool Alive, bool Settled);

/// <summary>
/// Read-only facts about the masters, for other mods (gossip, maps). Safe from any thread; every call returns a settled snapshot. Find it by
/// reflection (type <c>Apprenticeship.MastersApi</c> in assembly <c>Apprenticeship</c>) so a reader works with or without Apprenticeship.
/// </summary>
public static class MastersApi
{
    /// <summary>The API's version: 1. A higher one only adds members.</summary>
    public const int Version = 1;

    static volatile Snapshot s_current = Snapshot.Fresh();

    /// <summary>Every master on the roster, in a fixed order, in game or not.</summary>
    public static IReadOnlyList<MasterView> All => s_current.Views;

    /// <summary>Goes up by one each time anything in <see cref="All"/> changes, so a reader can cache.</summary>
    public static int Revision => s_current.Revision;

    /// <summary>The master with this id; null when there is none.</summary>
    public static MasterView? Find(string id) => s_current.Views.FirstOrDefault(m => m.Id == id);

    /// <summary>
    /// <see cref="All"/> as plain rows, for a reader by reflection that wants no types of ours: <c>Id</c>, <c>Name</c>, <c>Skills</c>
    /// (comma-separated), <c>Region</c>, <c>Place</c> (strings), <c>InGame</c>, <c>Alive</c>, <c>Settled</c> (bools).
    /// </summary>
    public static IReadOnlyList<IReadOnlyDictionary<string, object>> Rows() =>
        s_current.Views.Select(m => (IReadOnlyDictionary<string, object>)new Dictionary<string, object>
        {
            ["Id"] = m.Id, ["Name"] = m.Name, ["Skills"] = string.Join(",", m.Skills), ["Region"] = m.Region, ["Place"] = m.Place,
            ["InGame"] = m.InGame, ["Alive"] = m.Alive, ["Settled"] = m.Settled,
        }).ToArray();

    /// <summary>The living masters in the game who teach <paramref name="skill"/> (a skill-screen name, any case); empty when none does.</summary>
    public static IReadOnlyList<MasterView> Teaching(string skill) =>
        s_current.Views.Where(m => m.InGame && m.Alive && m.Skills.Contains(skill, StringComparer.OrdinalIgnoreCase)).ToArray();

    /// <summary>Sets the state of the masters in <paramref name="states"/> (by id); those left out keep theirs. Unknown ids are ignored.</summary>
    internal static void Publish(IEnumerable<MasterState> states)
    {
        lock (Gate)
        {
            var views = s_current.Views.ToArray();
            var changed = false;
            foreach (var s in states)
            {
                var i = Array.FindIndex(views, v => v.Id == s.Id);
                if (i < 0) continue;
                var next = Make(Masters.Roster[i], s);
                if (next == views[i]) continue;
                views[i] = next;
                changed = true;
            }
            if (changed) s_current = new Snapshot(views, s_current.Revision + 1);
        }
    }

    /// <summary>Back to no master in the game: a new game, or one loaded before the masters were placed.</summary>
    internal static void Reset()
    {
        lock (Gate) s_current = Snapshot.Fresh() with { Revision = s_current.Revision + 1 };
    }

    static readonly object Gate = new();

    static MasterView Make(RosterMaster m, MasterState s) =>
        new(m.Id, m.Name, m.Skills, m.Region, s.Settled ? m.SettlesAt : m.Home, s.InGame, s.Alive, s.Settled);

    sealed record Snapshot(IReadOnlyList<MasterView> Views, int Revision)
    {
        public static Snapshot Fresh() => new(Masters.Roster.Select(m => Make(m, new MasterState(m.Id, false, true, false))).ToArray(), 0);
    }
}

/// <summary>A master's state in the game, as the engine side finds it.</summary>
internal readonly record struct MasterState(string Id, bool InGame, bool Alive, bool Settled);
