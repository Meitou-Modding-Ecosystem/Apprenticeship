using Meitou.Data.Gameplay.Bodies;
using Meitou.Simulation.Bodies;

namespace Apprenticeship;

/// <summary>
/// The engine's skills and gain sources in the rules' terms (<see cref="TeachingRules"/>).
/// </summary>
public static class Skills
{
    /// <summary>
    /// The engine stats a squadmate can teach, in a fixed order (<see cref="Index"/>).
    /// </summary>
    public static readonly StatsEnumerated[] Taught =
    [
        StatsEnumerated.SmithingWeapon, StatsEnumerated.SmithingArmour, StatsEnumerated.SmithingBow, StatsEnumerated.Engineering,
        StatsEnumerated.Science, StatsEnumerated.Robotics, StatsEnumerated.Cooking, StatsEnumerated.Farming, StatsEnumerated.Labouring,
        StatsEnumerated.Medic,
    ];

    /// <summary>
    /// The place of <paramref name="stat"/> in <see cref="Taught"/>; -1 when it is not taught.
    /// </summary>
    public static int Index(StatsEnumerated stat) => Array.IndexOf(Taught, stat);

    /// <summary>
    /// The trade as a notice names it ("weapon smithing"); the stat's name for one that is not taught.
    /// </summary>
    public static string Trade(StatsEnumerated stat) => stat switch
    {
        StatsEnumerated.SmithingWeapon => "weapon smithing",
        StatsEnumerated.SmithingArmour => "armour smithing",
        StatsEnumerated.SmithingBow => "crossbow smithing",
        StatsEnumerated.Engineering => "engineering",
        StatsEnumerated.Science => "science",
        StatsEnumerated.Robotics => "robotics",
        StatsEnumerated.Cooking => "cooking",
        StatsEnumerated.Farming => "farming",
        StatsEnumerated.Labouring => "labouring",
        StatsEnumerated.Medic => "field medicine",
        _ => stat.ToString(),
    };

    /// <summary>
    /// The skill-screen name of <paramref name="stat"/> when it is one a squadmate can teach; null otherwise.
    /// </summary>
    public static string? Teachable(StatsEnumerated stat) => stat switch
    {
        StatsEnumerated.SmithingWeapon => "Weapon Smith",
        StatsEnumerated.SmithingArmour => "Armour Smith",
        StatsEnumerated.SmithingBow => "Crossbow Smith",
        StatsEnumerated.Engineering => "Engineer",
        StatsEnumerated.Science => "Science",
        StatsEnumerated.Robotics => "Robotics",
        StatsEnumerated.Cooking => "Cooking",
        StatsEnumerated.Farming => "Farming",
        StatsEnumerated.Labouring => "Labouring",
        StatsEnumerated.Medic => "Field Medic",
        _ => null,
    };

    /// <summary>
    /// The rules' source of an engine gain.
    /// </summary>
    public static GainSource Source(ExperienceSource source) => source switch
    {
        ExperienceSource.Work => GainSource.Work,
        ExperienceSource.Building => GainSource.Building,
        ExperienceSource.FirstAid => GainSource.FirstAid,
        _ => GainSource.Other,
    };
}
