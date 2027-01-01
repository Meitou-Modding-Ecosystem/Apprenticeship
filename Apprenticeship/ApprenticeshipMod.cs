using System.Collections.Concurrent;
using GutenStructure.WhatsNew;
using Meitou.Modding;
using Meitou.Simulation;

namespace Apprenticeship;

/// <summary>
/// The mod's entry, named by "entry" in meitou.json: the settings and the experience filter (docs/apprenticeship.md).
/// </summary>
public sealed class ApprenticeshipMod : IMod
{
    /// <summary>
    /// The mod's manifest id.
    /// </summary>
    public const string Id = "apprenticeship.mod";

    /// <summary>
    /// The registered system's name.
    /// </summary>
    public const string SystemName = "apprenticeship-gains";

    /// <summary>
    /// The teaching system's name.
    /// </summary>
    public const string TeachingName = "apprenticeship-teaching";

    /// <summary>
    /// The "Teach here" job's system, whose saved posts go under this name.
    /// </summary>
    public const string PostsName = "apprenticeship-posts";

    /// <summary>
    /// Registers the settings, squad teaching (its notices shown on the interface's notice line), then the gain log, which sees the gains as
    /// teaching left them.
    /// </summary>
    public void Initialize(ModContext context)
    {
        var settings = new ApprenticeshipSettings();
        WhatsNewWindow.Add(context, context.AddSettings(settings));

        context.AddJobType(TeachHere.Type, TeachHere.Name);
        TeachingTutorial.Add(context);

        // The running world's systems, for the interface: a load or a new game makes new ones.
        TeachingSystem? teaching = null;
        TeachHere? posts = null;
        context.AddUi(new LessonPanel(settings, () => Volatile.Read(ref teaching), () => Volatile.Read(ref posts)));

        var notices = new ConcurrentQueue<string>();
        var workBars = WorkBarsLink.Live();
        context.AddSystem(TeachingName, _ => teaching = new TeachingSystem(settings, text =>
        {
            context.Log(text);
            if (settings.Notices) notices.Enqueue(text);
        }, TwrLink.Live(), workBars: workBars, log: context.Log, toolMesh: item => context.Data.Find(item)?.GetPath("mesh")), SystemAnchor.End);
        context.AddSystem(PostsName, _ => posts = new TeachHere(), SystemAnchor.End);
        context.AddSystem(SystemName, _ => new GainLogSystem(settings, context.Log), SystemAnchor.End);
        context.AddFrame(frame =>
        {
            while (notices.TryDequeue(out var text)) frame.Notify(text);
        });
    }
}
