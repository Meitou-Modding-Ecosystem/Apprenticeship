namespace Apprenticeship;

/// <summary>
/// What a teacher says over their head now and then while teaching (docs/apprenticeship.md "Teacher lines"): free of the engine. Every line is
/// checked against the game (kenshi.wiki pages next to each trade); see docs/design.md "Teacher lines".
/// </summary>
public static class TeacherLines
{
    /// <summary>
    /// Game hours of teaching between one teacher's lines.
    /// </summary>
    public const double Hours = 3;

    /// <summary>
    /// How much rarer the lines are with The Wasteland Remembers loaded, which has its own talk.
    /// </summary>
    public const double TwrRarer = 4;

    /// <summary>
    /// Lines for any trade.
    /// </summary>
    public static readonly string[] General =
    [
        "Slower. Get it right first; fast comes later.",
        "Eyes on the work, not on me.",
        "Not bad. Not good either. Again.",
    ];

    /// <summary>
    /// Lines for one trade, by its skill-screen name (<see cref="Skills.Teachable"/>); empty for one with none.
    /// </summary>
    public static string[] For(string skill) => skill switch
    {
        // kenshi.wiki/weapon-smith: quality grades run from "Rusted Junk" up.
        "Weapon Smith" => ["Mind the edge. Nobody pays good cats for rusted junk."],
        // kenshi.wiki/armour-smith: plating, chain and leather armour.
        "Armour Smith" => ["Leave a gap in that plating and someone'll find it with a blade."],
        // kenshi.wiki/crossbow-crafting-bench, /crossbows: a Junkbow is 4 Steel Bars and a Hinge; steel bars are dear.
        "Crossbow Smith" => ["Steel bars cost a fortune. Don't waste them on a bad Junkbow."],
        // kenshi.wiki/building-materials, /engineer: construction uses them up; "heavy and difficult to transport".
        "Engineer" => ["Building materials are heavy to haul. Don't waste a single one."],
        // kenshi.wiki/science: research at a research bench from books.
        "Science" => ["Read it again, properly this time."],
        // kenshi.wiki/robotics, /medical-items: more skill uses a repair kit up more slowly; wear is mended only in a Skeleton Repair Bed.
        "Robotics" => ["Go easy on the kit. A clumsy hand wastes half of it.", "Patch the limb now. The wear and tear's a job for the repair bed."],
        // kenshi.wiki/cooking: the skill is how quickly a character cooks.
        "Cooking" => ["Faster. They'll be hungry long before you're done."],
        // kenshi.wiki/farming: farms take water; an unskilled farmer messes up some of the crop when harvesting.
        "Farming" => ["Pick it clean. Leave half the crop and you've wasted the water."],
        // kenshi.wiki/labouring: mining and using machinery.
        "Labouring" => ["Keep a steady pace. The ore's not going anywhere."],
        // kenshi.wiki/field-medic: stops bleeding wounds.
        "Field Medic" => ["Stop the bleeding first. Then you can panic."],
        _ => [],
    };

    /// <summary>
    /// The <paramref name="n"/>th line a teacher says in <paramref name="skill"/>: the trade's lines and the general ones in turn.
    /// </summary>
    public static string Line(string skill, int n)
    {
        var all = For(skill).Concat(General).ToArray();
        return all[(n % all.Length + all.Length) % all.Length];
    }

    /// <summary>
    /// Game hours of teaching between lines, rarer with TWR loaded.
    /// </summary>
    public static double Every(bool twr) => twr ? Hours * TwrRarer : Hours;
}
