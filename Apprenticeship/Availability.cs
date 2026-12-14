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
    /// Idle: not working a machine, not in a bed or cage, not carried, and standing or wandering (no walk, attack, treatment or haul under way).
    /// Read in the serial step only.
    /// </summary>
    public static bool Idle(CharacterCold cold, in CharacterHot hot) =>
        !cold.Operating && cold.InSomething == HeldState.None && cold.CarriedBy.IsNone
        && (CharacterTask)hot.Task is CharacterTask.Idle or CharacterTask.Wander;

    /// <summary>
    /// Awake: neither asleep nor down (knocked out, playing dead, ragdolled, carried). Read in the serial step only.
    /// </summary>
    public static bool Awake(World world, int slot, CharacterCold cold) =>
        !CarrySystem.Asleep(world.Characters, slot) && !CharacterFacts.Down(cold);

    /// <summary>
    /// In a fight.
    /// </summary>
    public static bool InCombat(CharacterCold cold) => cold.CombatRunning;
}
