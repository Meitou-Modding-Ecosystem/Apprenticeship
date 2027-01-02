// What other mods are told about the masters (design "Part 2: other mods"): town gossip and History lines. Free of the engine.
namespace Apprenticeship;

/// <summary>One piece of news for TWR's towns: where it is talked about, what is said, how much it matters (0 to 100).</summary>
public sealed record MasterNewsItem(string Kind, string Town, string Text, int Weight);

public static class MasterNews
{
    /// <summary>A master has left home for good: talked about where they settled.</summary>
    public static MasterNewsItem Settled(RosterMaster m) => new(TwrLink.SettledKind, m.SettlesAt, m.Id switch
    {
        "machinist" => $"Old {m.Name} has finally left the Deadlands. Mending machines at World's End now, they say.",
        "smith" => $"That Skeleton smith from the Ashlands has turned up in Catun. The Scrapmasters are not pleased.",
        "surgeon" => $"{m.Name} got off the Fog Islands. Alive, which is more than most manage.",
        "farmer" => $"{m.Name}'s given up the fields at Flotsam. Got a house by the wall now, so they say.",
        "fighter" => $"Old {m.Name} went to Last Stand to die and came home to Admag instead.",
        _ => $"{m.Name} has left {Lower(m.Region)} for {m.SettlesAt}.",
    }, m.Id == "farmer" ? 20 : 40);

    /// <summary>A master has died: talked about where they lived.</summary>
    public static MasterNewsItem Died(RosterMaster m, string place) =>
        new(TwrLink.DiedKind, place, $"{m.Name} is dead. Anyone wanting to learn {Join(m.Skills)} will have to work it out alone.", 50);

    /// <summary>The History line for a lesson.</summary>
    public static string Lesson(string student, string skill, RosterMaster m, string place) =>
        string.IsNullOrWhiteSpace(place)
            ? $"{student} took a lesson in {Subject(skill)} from {m.Name}."
            : $"{student} took a lesson in {Subject(skill)} from {m.Name} at {place}.";

    /// <summary>A skill-screen name as a sentence says it: "Weapon Smith" is weapon smithing, "Field Medic" field medicine.</summary>
    public static string Subject(string skill) => skill switch
    {
        "Weapon Smith" => "weapon smithing",
        "Armour Smith" => "armour smithing",
        "Crossbow Smith" => "crossbow smithing",
        "Engineer" => "engineering",
        "Field Medic" => "field medicine",
        "Melee Defence" => "melee defence",
        _ => skill.ToLowerInvariant(),
    };

    static string Join(IReadOnlyList<string> skills) => skills.Count switch
    {
        1 => Subject(skills[0]),
        _ => string.Join(", ", skills.Take(skills.Count - 1).Select(Subject)) + " or " + Subject(skills[^1]),
    };

    static string Lower(string region) => region.StartsWith("The ", StringComparison.Ordinal) ? "the " + region[4..] : region;
}
