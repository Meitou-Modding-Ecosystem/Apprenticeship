using Meitou.Data.Gameplay.Ai;
using Meitou.Simulation.Ai;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Carrying;
using Meitou.Simulation.Locks;
using Meitou.Simulation.Movement;

namespace Apprenticeship;

/// <summary>
/// Whether one of the player's people is free to teach (design "Part 1"). Provisional until the phase 1 gain log shows what a standing-about
/// squadmate looks like in play: every reading of the world's state for it is here.
/// </summary>
public static class Availability
{
    /// <summary>
    /// Idle: not working a machine (waiting at a <see cref="TeachHere"/> post is idle), not in a bed or cage, not carried, and standing or wandering (no walk, attack, treatment or haul under way).
    /// Read in the serial step only.
    /// </summary>
    public static bool Idle(CharacterCold cold, in CharacterHot hot) =>
        !cold.Operating && cold.ActionClip is null && (cold.Running is not { Source: TaskSource.Job, Task: CharacterTask.Idle } run || run.Row == TeachHere.Type)
        && cold.InSomething == HeldState.None && cold.CarriedBy.IsNone
        && (CharacterTask)hot.Task is CharacterTask.Idle or CharacterTask.Wander;

    // Work For Cats (Workshop 3844431159) runs an idle job at a site and calls UseSkill
    // followed by unsourced continuous XP every ten ticks. A queued job alone is not work.
    public const int PaidInterval = 10;

    public static string? PaidSite(CharacterCold cold, in CharacterHot hot, long tick) =>
        (CharacterTask)hot.Task == CharacterTask.Idle && cold.ActionClip != null &&
        cold.Running is { Row: (TaskType)4290, Source: TaskSource.Job, Task: CharacterTask.Idle } job &&
        cold.SkillInUseTick >= tick - PaidInterval ? job.Site : null;

    public static string? Machine(CharacterCold cold, string? paidSite) =>
        cold.InSomething != HeldState.None || !cold.CarriedBy.IsNone ? null :
        cold.Operating ? cold.OperateSite : paidSite;

    /// <summary>
    /// Awake: neither asleep nor down (knocked out, playing dead, ragdolled, carried). Read in the serial step only.
    /// </summary>
    public static bool Awake(World world, int slot, CharacterCold cold) =>
        !CarrySystem.Asleep(world.Characters, slot) && !CharacterFacts.Down(cold);

    /// <summary>
    /// One of the squad: a non-animal player character in a squad the player leads. Not someone in an independent squad another mod runs as people of its
    /// own (Fiefdom's townsfolk, guards and lent squads), nor a slave the character's own faction owns (SlaverMod's port). A squadmate who is
    /// another faction's slave still counts. Read in the serial step only.
    /// </summary>
    public static bool Squadmate(World world, CharacterCold cold) =>
        cold.IsPlayer && !CharacterFacts.Animal(cold) && world.Squads.Find(cold.SquadId) is not { Independent: true }
        && !(cold.SlaveState is 1 or 2 && cold.SlaveOwner >= 0 && cold.SlaveOwner == cold.Faction);

    /// <summary>
    /// In a fight.
    /// </summary>
    public static bool InCombat(CharacterCold cold) => cold.CombatRunning;
}
