// KenZzz (sleep and stamina) as squad teaching sees it: a teacher's Tired stacks, read by the effect's id through the engine's status
// effects (MeitouClient docs/modding-status-effects.md). Without KenZzz the effect is not registered and every teacher reads 0.
using Meitou.Simulation.Bodies;

namespace Apprenticeship;

/// <summary>Reads KenZzz's Tired stacks. The id is a parameter only so tests can stand in for KenZzz.</summary>
public sealed class KenZzzLink(string tiredId = KenZzzLink.TiredId)
{
    /// <summary>KenZzz's Tired effect: 1 stack Drowsy, 2 Weary, 3 Spent.</summary>
    public const string TiredId = "kenzzz.tired";

    /// <summary>The character's Tired stacks; 0 when not tired or KenZzz is not loaded. Serial step only.</summary>
    public int Tired(CharacterStats stats) => StatusEffects.Find(tiredId)?.On(stats) is { } on ? on.Stacks : 0;
}
