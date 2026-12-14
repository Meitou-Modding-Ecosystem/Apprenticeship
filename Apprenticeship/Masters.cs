// The five masters of design "Part 2: the masters": who they are, what they teach, where they live and where they settle. Names are working
// names; the ids stay when a name changes.
namespace Apprenticeship;

/// <summary>One master on the roster: fixed facts, not their state in a game (<see cref="MastersApi"/>).</summary>
/// <param name="Id">Stable id, never shown: other mods key on it.</param>
/// <param name="Name">The name players see.</param>
/// <param name="Skills">Skill-screen names, as <see cref="MasterRules"/> takes them.</param>
/// <param name="Region">The region of the master's home.</param>
/// <param name="Home">The town or spot the master lives in until they settle.</param>
/// <param name="SettlesAt">Where the master goes after their last lesson to a student; the same as <paramref name="Home"/> for one who stays.</param>
public sealed record RosterMaster(string Id, string Name, IReadOnlyList<string> Skills, string Region, string Home, string SettlesAt);

/// <summary>The roster, in the design's order A to E.</summary>
public static class Masters
{
    public static readonly IReadOnlyList<RosterMaster> Roster =
    [
        new("machinist", "Tollan", ["Robotics", "Engineer", "Science"], "The Deadlands", "Black Desert City", "World's End"),
        new("smith", "Old Ashwright", ["Weapon Smith", "Armour Smith", "Crossbow Smith"], "The Ashlands", "Cat-Lon's Exile", "Catun"),
        new("surgeon", "Doc Murrow", ["Field Medic", "Cooking"], "The Fog Islands", "Mongrel", "Black Scratch"),
        new("farmer", "Rennet", ["Farming", "Labouring"], "The Hidden Forest", "Flotsam Village", "Flotsam Village"),
        new("fighter", "Gorran", ["Heavy Weapons", "Blunt", "Melee Defence"], "The Spider Plains", "Last Stand", "Admag"),
    ];

    /// <summary>The roster entry with this id; null when there is none.</summary>
    public static RosterMaster? Find(string id) => Roster.FirstOrDefault(m => m.Id == id);
}
