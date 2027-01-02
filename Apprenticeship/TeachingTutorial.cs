using Meitou.Modding;

namespace Apprenticeship;

/// <summary>
/// The mod's pages in the Tutorials window (F1). <c>ModContext.AddTutorial</c> is new in Meitou 0.61, so it is called by reflection: older
/// releases go without the pages.
/// </summary>
public static class TeachingTutorial
{
    public const string Title = "Apprenticeship: teaching";

    public static readonly string[] Pages =
    [
        "Your people can teach each other their trades. Put someone to work, have a squadmate who's well ahead of them in that trade stand close by "
        + "with nothing else to do, and the one working learns faster.\n\nA teacher needs to be more than 10 levels ahead and within 15 metres. Any of "
        + "your squads will do. Fighting skills can't be taught this way.",

        "A teacher standing idle gives the full bonus. One working the same machine as their pupil gives half of it. One busy with anything else gives "
        + "none.\n\nA teacher takes one pupil to begin with, two at level 40 and three at level 60. Lessons stop once the pupil is within 10 levels of "
        + "their teacher.",

        "Select someone and look under their stats to see who they're teaching, or who's teaching them. If there's no lesson, it says what's in the "
        + "way.\n\nTo keep a teacher in one place, stand them where you want them and press Teach here by their jobs. They'll come back to that spot "
        + "after a fight. Jobs higher on their list come first.",

        "The more time two people spend at lessons together, the better the lessons get, and it counts both ways.\n\nDistances, bonuses, class sizes "
        + "and the rest can be changed under Settings, Mods, Apprenticeship. The numbers here are the ones you start with.",
    ];

    /// <summary>
    /// Adds the pages; false on a Meitou without mod tutorials.
    /// </summary>
    public static bool Add(ModContext context)
    {
        if (typeof(ModContext).GetMethod("AddTutorial", [typeof(string), typeof(string[])]) is not { } add) return false;
        add.Invoke(context, [Title, Pages]);
        return true;
    }
}
