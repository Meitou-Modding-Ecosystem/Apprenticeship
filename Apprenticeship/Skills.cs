using Meitou.Data.Gameplay.Bodies;
using Meitou.Simulation.Bodies;

namespace Apprenticeship;

/// <summary>
/// The engine's skills and gain sources in the rules' terms (<see cref="TeachingRules"/>).
/// </summary>
public static class Skills
{
    /// <summary>
    /// The skill-screen name of <paramref name="stat"/> when it is one a squadmate can teach; null otherwise.
    /// </summary>
    public static string? Teachable(StatsEnumerated stat) => stat switch
    {
        StatsEnumerated.SmithingWeapon => "Weapon Smith",
        StatsEnumerated.SmithingArmour => "Armour Smith",
        StatsEnumerated.SmithingBow => "Bow Smith",
        StatsEnumerated.Engineering => "Engineering",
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
