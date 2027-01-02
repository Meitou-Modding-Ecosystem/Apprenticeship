using System.Reflection;
using Meitou.Simulation;
using Meitou.Simulation.Movement;

namespace Apprenticeship;

/// <summary>
/// Teaching you can see (docs/apprenticeship.md "Demonstrations"): now and then a teacher turns to their learner and, for a few seconds, plays
/// the clip the learner is working with. Turning works on every Meitou; the clip needs Meitou 0.29 (<c>CharacterCold.ModClip</c>), read by
/// reflection so the mod still loads on older releases, which go without it.
/// </summary>
public static class Demonstrations
{
    /// <summary>
    /// Game seconds between one teacher's demonstrations.
    /// </summary>
    public const int EverySeconds = 30;

    /// <summary>
    /// Game seconds a demonstration lasts.
    /// </summary>
    public const int ForSeconds = 5;

    /// <summary>
    /// The clip the game plays for building, delivering materials, prospecting and first aid kneeling at a patient (Meitou's AnimationSystem:
    /// the "medic" clip).
    /// </summary>
    public const string Kneeling = "medic";

    /// <summary>
    /// The clip the game plays for dismantling, and for running a machine with no clip of its own (Meitou's AnimationSystem: "stonemine").
    /// </summary>
    public const string Swinging = "stonemine";

    /// <summary>
    /// The learner's work clip, as the game would play it (Meitou's AnimationSystem <c>HeldClip</c>); null when the learner's work has none:
    /// the teacher then only turns to them.
    /// </summary>
    public static string? Clip(CharacterTask task, bool operating, string? operateClip, string? actionClip, bool kneels)
    {
        if (operating) return operateClip ?? Swinging;
        if (actionClip is not null) return actionClip;

        return task switch
        {
            CharacterTask.Build or CharacterTask.DeliverMaterials or CharacterTask.Prospect => Kneeling,
            CharacterTask.Treat when kneels => Kneeling,
            CharacterTask.Dismantle => Swinging,
            _ => null,
        };
    }

    /// <summary>
    /// The learner's work clip (<see cref="Clip(CharacterTask, bool, string?, string?, bool)"/>), read from the world.
    /// </summary>
    public static string? Clip(CharacterCold learner, in CharacterHot hot) =>
        Clip((CharacterTask)hot.Task, learner.Operating, learner.OperateClip, learner.ActionClip, learner.TreatKneels);

    /// <summary>
    /// Turns the character at <paramref name="slot"/> to face <paramref name="at"/> (unchanged when they stand on one spot).
    /// </summary>
    public static void Face(World world, int slot, System.Numerics.Vector3 at)
    {
        ref var n = ref world.Characters.Next[slot];
        float dx = at.X - n.Position.X, dz = at.Z - n.Position.Z;
        if (dx * dx + dz * dz > 1e-4f) n.Yaw = MathF.Atan2(dx, dz);
    }

    #region The tool

    const string ToolKey = ApprenticeshipMod.Id + ".tool";

    /// <summary>
    /// Puts <paramref name="mesh"/> in the character's hand, on the bone the game hangs an operator's tool on. Drawn only: nothing of it is in
    /// their inventory or the save.
    /// </summary>
    public static void Hold(CharacterCold cold, string mesh) =>
        cold.SetBoneMesh(new BoneMesh(ToolKey, mesh, "Bip01 Prop2", System.Numerics.Vector3.Zero, System.Numerics.Quaternion.Identity));

    /// <summary>
    /// Takes the tool away again.
    /// </summary>
    public static void PutAway(CharacterCold cold) => cold.RemoveBoneMesh(ToolKey);

    #endregion

    #region The clip (Meitou 0.29)

    /// <summary>
    /// <c>CharacterCold.ModClip</c>, null before Meitou 0.29.
    /// </summary>
    static readonly PropertyInfo? ModClipProperty = typeof(CharacterCold).GetProperty("ModClip");

    /// <summary>
    /// The constructor of <c>Meitou.Simulation.Carriers.ModClip(string Name, long Until)</c>, null before Meitou 0.29.
    /// </summary>
    static readonly ConstructorInfo? NewClip =
        typeof(CharacterCold).Assembly.GetType("Meitou.Simulation.Carriers.ModClip")?.GetConstructor([typeof(string), typeof(long)]);

    /// <summary>
    /// The <c>Name</c> of a <c>ModClip</c>.
    /// </summary>
    static readonly PropertyInfo? ClipName = NewClip?.DeclaringType!.GetProperty("Name");

    /// <summary>
    /// Whether this Meitou can have a character play a clip (0.29 and later).
    /// </summary>
    public static bool CanPlay => ModClipProperty is not null && NewClip is not null && ClipName is not null;

    /// <summary>
    /// Has <paramref name="cold"/> play <paramref name="clip"/> until tick <paramref name="until"/>; nothing before Meitou 0.29.
    /// </summary>
    public static void Play(CharacterCold cold, string clip, long until)
    {
        if (!CanPlay) return;
        ModClipProperty!.SetValue(cold, NewClip!.Invoke([clip, until]));
    }

    /// <summary>
    /// Stops the clip <paramref name="cold"/> plays, if it is <paramref name="clip"/> (another mod's stays).
    /// </summary>
    public static void Stop(CharacterCold cold, string clip)
    {
        if (!CanPlay || ModClipProperty!.GetValue(cold) is not { } playing) return;
        if (ClipName!.GetValue(playing) as string == clip) ModClipProperty.SetValue(cold, null);
    }

    #endregion
}
