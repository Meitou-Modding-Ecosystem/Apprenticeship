using System.Numerics;
using Meitou.Data.Gameplay.Ai;
using Meitou.Simulation.Ai;
using Meitou.Simulation.Movement;
using Meitou.Data.Gameplay;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Combat;
using Meitou.Simulation.Factions;

namespace Apprenticeship.Tests;

/// <summary>
/// Squad teaching in synthetic worlds with the real engine: gains made through the game's experience service, as machine work makes them.
/// </summary>
public class TeachingWorldTests
{
    static readonly XpService Xp = new(new GameConstants { ExpGainMultiplier = 1 }, new BodyOptions());
    static readonly RaceData Race = new();

    /// <summary>
    /// What one second of cooking adds to a level-10 cook with no one about.
    /// </summary>
    static float Alone()
    {
        var stats = Stats(10);
        Xp.Continuous(stats, Race, StatsEnumerated.Cooking, 1, 1, ExperienceSource.Work);
        return stats[StatsEnumerated.Cooking] - 10;
    }

    [Fact]
    public void A_free_master_nearby_gives_a_beginner_the_full_boost()
    {
        var t = new Town();
        var cook = t.Cook("Kite", 10, at: Vector3.Zero);
        t.Put("Hollin", 50, at: new Vector3(50, 0, 0));      // 40 ahead: the full x1.75
        t.Settle();

        Assert.True(Alone() > 0.001f, $"alone: {Alone()}");
        Assert.Equal(1.75f * Alone(), t.Work(cook), 4);
    }

    [Theory]
    [InlineData("Teacher")]
    [InlineData("Learner")]
    public void A_squad_animal_cannot_take_part_in_a_lesson(string animal)
    {
        var t = new Town();
        var learner = t.Cook("Learner", 10, at: Vector3.Zero);
        t.Put("Teacher", 50, at: Vector3.UnitX);
        t.MakeAnimal(animal);
        t.Settle();

        Assert.Equal(Alone(), t.Work(learner), 4);
        t.Settle();
        Assert.Empty(t.Notices);
        Assert.Null(t.Caption("Learner"));
        Assert.Equal(0, t.Bond("Teacher", "Learner"));
    }

    [Fact]
    public void A_more_skilled_animal_does_not_displace_a_squad_teacher()
    {
        var t = new Town();
        var learner = t.Cook("Learner", 10, at: Vector3.Zero);
        t.Put("Animal", 80, at: Vector3.UnitX);
        t.MakeAnimal("Animal");
        t.Put("Teacher", 30, at: new Vector3(50, 0, 0));
        t.Settle();

        t.Work(learner);
        t.Settle();
        Assert.Contains("Teacher", Assert.Single(t.Notices));
        Assert.DoesNotContain("Animal", t.Notices[0]);
    }

    [Theory]
    [InlineData(400f, false, true, true)]                     // too far
    [InlineData(50f, true, true, true)]                       // busy at a machine
    [InlineData(50f, false, false, true)]                     // not one of the player's people
    [InlineData(50f, false, true, false)]                     // teaching turned off
    public void No_lesson_unless_a_free_teacher_of_ours_stands_near(float distance, bool operating, bool player, bool teaching)
    {
        var t = new Town(new ApprenticeshipSettings { Teaching = teaching });
        var cook = t.Cook("Kite", 10, at: Vector3.Zero);
        t.Put("Hollin", 50, at: new Vector3(distance, 0, 0), operating: operating, player: player);
        t.Settle();

        Assert.Equal(Alone(), t.Work(cook), 4);
    }

    [Fact]
    public void Gains_that_do_not_come_from_the_work_are_not_taught()
    {
        var t = new Town();
        var cook = t.Cook("Kite", 10, at: Vector3.Zero);
        t.Put("Hollin", 50, at: new Vector3(50, 0, 0));
        t.Settle();

        var plain = Stats(10);
        Assert.Equal(plain.Gain(StatsEnumerated.Cooking, 1), cook.Gain(StatsEnumerated.Cooking, 1));
    }

    [Fact]
    public void A_lesson_is_announced_once_and_graduation_when_the_learner_reaches_the_stop()
    {
        var t = new Town();
        var cook = t.Cook("Kite", 30, at: Vector3.Zero);
        t.Put("Hollin", 50, at: new Vector3(50, 0, 0));      // stops at 40
        t.Settle();

        t.Work(cook);
        t.Work(cook);
        t.Settle();
        Assert.Equal(["Hollin is teaching Kite cooking, up to level 40."], t.Notices);

        cook[StatsEnumerated.Cooking] = 40;
        t.Settle();
        Assert.Equal("Kite has learned all the cooking Hollin can teach.", t.Notices[^1]);
        Assert.Equal(2, t.Notices.Count);

        Assert.Equal(Alone40(), t.Work(cook), 4);             // past the stop: the normal rate
        t.Settle();
        Assert.Equal(2, t.Notices.Count);
    }

    /// <summary>A stand-in for KenZzz's Tired: stacking, 3 stacks, under an id of this test's own (the engine's effect list is shared).</summary>
    static StatusEffect StandInTired(string id)
    {
        var tired = new StatusEffect(id, "Tired") { Stacking = StatusEffectStacking.Stack, MaxStacks = 3 };
        StatusEffects.Add(tired);
        return tired;
    }

    [Theory]
    [InlineData(1, 1.75f)]                                    // Drowsy: no cut
    [InlineData(2, 1.375f)]                                    // Weary: half the boost
    [InlineData(3, 1.1875f)]                                   // Spent: a quarter of it
    public void A_tired_teacher_gives_less(int stacks, float times)
    {
        var id = $"test.tired.{stacks}";
        var tired = StandInTired(id);
        var t = new Town(kenzzz: new KenZzzLink(id));
        var cook = t.Cook("Kite", 10, at: Vector3.Zero);
        t.Put("Hollin", 50, at: new Vector3(50, 0, 0));      // x1.75 when fresh
        t.Apply(tired, "Hollin", stacks);
        t.Settle();

        Assert.Equal(times * Alone(), t.Work(cook), 4);
    }

    [Fact]
    public void Without_KenZzz_no_teacher_is_tired()
    {
        var t = new Town(kenzzz: new KenZzzLink("test.tired.never-registered"));
        var cook = t.Cook("Kite", 10, at: Vector3.Zero);
        t.Put("Hollin", 50, at: new Vector3(50, 0, 0));
        t.Settle();

        Assert.Equal(1.75f * Alone(), t.Work(cook), 4);
    }

    [Fact]
    public void A_fresh_teacher_is_preferred_to_a_spent_one_who_gives_less()
    {
        var tired = StandInTired("test.tired.prefer");
        var t = new Town(kenzzz: new KenZzzLink("test.tired.prefer"));
        var cook = t.Cook("Kite", 10, at: Vector3.Zero);
        t.Put("Hollin", 50, at: new Vector3(50, 0, 0));      // x1.75, but Spent: x1.19
        t.Put("Arla", 30, at: new Vector3(60, 0, 0));        // 20 ahead, fresh: x1.58
        t.Apply(tired, "Hollin", 3);
        t.Settle();

        t.Work(cook);
        t.Settle();
        Assert.Equal(["Arla is teaching Kite cooking, up to level 20."], t.Notices);
    }

    [Fact]
    public void A_modifier_on_the_teacher_does_not_move_what_they_can_teach()
    {
        var t = new Town();
        var cook = t.Cook("Kite", 45, at: Vector3.Zero);
        var hollin = t.Put("Hollin", 60, at: new Vector3(50, 0, 0));   // trained 60: teaches up to 50
        hollin.Modifiers.Set("test.tired", StatsEnumerated.Cooking, -18);  // reads 42: below the learner
        t.Settle();

        Assert.True(t.Work(cook) > Alone(45) * 1.2f);
        t.Settle();
        Assert.Equal(["Hollin is teaching Kite cooking, up to level 50."], t.Notices);
    }

    [Fact]
    public void A_modifier_on_the_learner_does_not_graduate_them_early()
    {
        var t = new Town();
        var cook = t.Cook("Kite", 30, at: Vector3.Zero);
        t.Put("Hollin", 50, at: new Vector3(50, 0, 0));      // stops at 40
        t.Settle();
        t.Work(cook);
        t.Settle();

        cook.Modifiers.Set("test.rested", StatsEnumerated.Cooking, 15);   // reads 45, trained 30
        t.Settle();
        Assert.Single(t.Notices);                             // still learning
    }

    [Fact]
    public void A_wider_gap_restarts_lesson_tracking_without_repeating_notices()
    {
        WorldTwr.Calls.Clear();
        var t = new Town(twr: new TwrLink(() => typeof(WorldTwr)));
        var pupil = t.Cook("Pupil", 30, at: Vector3.Zero);
        var teacher = t.Put("Teacher", 50, at: new Vector3(50, 0, 0));
        t.Settle();
        t.Work(pupil);
        t.Settle();
        pupil[StatsEnumerated.Cooking] = 40;
        t.Settle();
        Assert.Equal(2, t.Notices.Count);
        var before = t.Bond("Pupil", "Teacher");

        teacher[StatsEnumerated.Cooking] = 60;
        t.Settle();
        t.Work(pupil);
        t.PassHours(0.5);
        t.Settle();
        Assert.NotNull(t.Caption("Pupil"));
        Assert.True(t.Bond("Pupil", "Teacher") > before);
        Assert.StartsWith("teaching ", WorldTwr.Calls[^1]);

        pupil[StatsEnumerated.Cooking] = 50;
        t.Settle();
        Assert.Equal(2, t.Notices.Count);
        Assert.Single(WorldTwr.Calls, c => c.StartsWith("graduated", StringComparison.Ordinal));
    }

    [Fact]
    public void With_TWR_8_each_snapshot_reports_the_time_taught_and_graduation_once()
    {
        WorldTwr.Calls.Clear();
        var t = new Town(twr: new TwrLink(() => typeof(WorldTwr)));
        var cook = t.Cook("Kite", 30, at: Vector3.Zero);
        t.Put("Hollin", 50, at: new Vector3(50, 0, 0));
        t.Settle();
        Assert.Empty(WorldTwr.Calls);                         // no work yet, no teaching

        t.Work(cook);
        t.Settle();
        var teaching = Assert.Single(WorldTwr.Calls);
        Assert.Matches(@"^teaching (\d+) (\d+) Cooking ([\d.]+) apprenticeship\.mod$", teaching);
        var parts = teaching.Split(' ');
        Assert.NotEqual("0", parts[1]);
        Assert.NotEqual(parts[1], parts[2]);                  // teacher and learner: two lasting ids
        Assert.InRange(double.Parse(parts[4], System.Globalization.CultureInfo.InvariantCulture), 0.5, 2);

        cook[StatsEnumerated.Cooking] = 40;
        t.Settle();
        t.Settle();
        Assert.Equal($"graduated {parts[1]} {parts[2]} Cooking apprenticeship.mod", WorldTwr.Calls[^1]);
        Assert.Single(WorldTwr.Calls, c => c.StartsWith("graduated", StringComparison.Ordinal));
    }

    /// <summary>A TWR 8 stand-in for this class alone (tests in other classes run at the same time).</summary>
    public static class WorldTwr
    {
        public const int Version = 8;
        public static readonly List<string> Calls = [];
        public static bool Teaching(ulong teacher, ulong learner, string skill, double seconds, string source)
        {
            Calls.Add(FormattableString.Invariant($"teaching {teacher} {learner} {skill} {seconds} {source}"));
            return true;
        }
        public static bool Graduated(ulong teacher, ulong learner, string skill, string source)
        {
            Calls.Add($"graduated {teacher} {learner} {skill} {source}");
            return true;
        }
    }

    static float Alone(float level)
    {
        var stats = Stats(level);
        Xp.Continuous(stats, Race, StatsEnumerated.Cooking, 1, 1, ExperienceSource.Work);
        return stats[StatsEnumerated.Cooking] - level;
    }

    static float Alone40()
    {
        var stats = Stats(40);
        Xp.Continuous(stats, Race, StatsEnumerated.Cooking, 1, 1, ExperienceSource.Work);
        return stats[StatsEnumerated.Cooking] - 40;
    }

    static CharacterStats Stats(float cooking)
    {
        var stats = new CharacterStats();
        stats[StatsEnumerated.Cooking] = cooking;
        return stats;
    }

    /// <summary>
    /// A world with the teaching system and the player's people on flat ground.
    /// </summary>
    [Fact]
    public void Time_at_lessons_builds_a_bond_between_the_two()
    {
        var t = new Town();
        var cook = t.Cook("Kite", 10, at: Vector3.Zero);
        t.Put("Hollin", 50, at: new Vector3(50, 0, 0));
        t.Settle();

        t.Work(cook);
        t.PassHours(0.5);
        t.Settle();

        Assert.Equal(0.5 / 24, t.Bond("Kite", "Hollin"), 3);
        Assert.Equal(t.Bond("Kite", "Hollin"), t.Bond("Hollin", "Kite"));
    }

    [Fact]
    public void No_lesson_no_bond_and_a_jump_in_the_clock_counts_an_hour_at_most()
    {
        var t = new Town();
        var cook = t.Cook("Kite", 10, at: Vector3.Zero);
        t.Put("Hollin", 50, at: new Vector3(50, 0, 0));
        t.Settle();

        t.PassHours(5);
        t.Settle();
        Assert.Equal(0, t.Bond("Kite", "Hollin"));

        t.Work(cook);
        t.PassHours(30);
        t.Settle();
        Assert.Equal(TeachingSystem.MaxBondHours / 24, t.Bond("Kite", "Hollin"), 3);
    }

    [Theory]
    [InlineData(0, 1.75f)]
    [InlineData(5, 1.875f)]                                   // half a full bond: +0.125
    [InlineData(10, 2.0f)]                                    // a full bond: +0.25
    [InlineData(40, 2.0f)]                                    // never more
    public void A_saved_bond_adds_to_the_boost(double days, float times)
    {
        var t = new Town();
        var cook = t.Cook("Kite", 10, at: Vector3.Zero);
        t.Put("Hollin", 50, at: new Vector3(50, 0, 0));
        t.Load(("Kite", "Hollin", days));
        t.Settle();

        Assert.Equal(times * Alone(), t.Work(cook), 4);
    }

    [Fact]
    public void A_bond_survives_a_save_and_a_load()
    {
        var t = new Town();
        var cook = t.Cook("Kite", 10, at: Vector3.Zero);
        t.Put("Hollin", 50, at: new Vector3(50, 0, 0));
        t.Load(("Kite", "Hollin", 3));
        t.Settle();

        var saved = new MemoryStream();
        t.System.Write(saved);
        var again = new TeachingSystem(new ApprenticeshipSettings(), _ => { });
        again.Read(new MemoryStream(saved.ToArray()));

        Assert.Equal(3, again.Bonds.Days(t.Lasting("Kite"), t.Lasting("Hollin")), 6);
    }

    [Fact]
    public void A_taught_learner_has_a_work_bars_caption_and_no_one_else_does()
    {
        var t = new Town();
        var cook = t.Cook("Kite", 10, at: Vector3.Zero);
        t.Put("Hollin", 50, at: new Vector3(50, 0, 0));
        t.Settle();
        Assert.Null(t.Caption("Kite"));

        t.Work(cook);
        t.Settle();
        Assert.Equal("Hollin x1.75", t.Caption("Kite"));
        Assert.Null(t.Caption("Hollin"));

        t.Settle();                                           // a second with no boosted gain
        Assert.Null(t.Caption("Kite"));
    }

    [Theory]
    [InlineData(4, 10, 1.0f)]                                 // Hollin stands 5 m off: out of a 4 m range
    [InlineData(5, 10, 1.75f)]
    [InlineData(15, 30, 1.75f)]                               // 40 ahead, 30 needed: the full boost
    public void The_sliders_change_who_teaches_and_how_much(int range, int levelsAhead, float times)
    {
        var t = new Town(new ApprenticeshipSettings { TeacherRange = range, LevelsAhead = levelsAhead });
        var cook = t.Cook("Kite", 10, at: Vector3.Zero);
        t.Put("Hollin", 50, at: new Vector3(50, 0, 0));
        t.Settle();

        Assert.Equal(times * Alone(), t.Work(cook), 4);
    }

    [Fact]
    public void Lessons_stop_as_close_to_the_teacher_as_the_levels_ahead_setting()
    {
        var t = new Town(new ApprenticeshipSettings { LevelsAhead = 30 });
        var cook = t.Cook("Kite", 25, at: Vector3.Zero);       // 25 behind: not far enough for 30
        t.Put("Hollin", 50, at: new Vector3(50, 0, 0));
        t.Settle();

        Assert.Equal(Alone(25), t.Work(cook), 4);
    }

    [Fact]
    public void A_new_game_day_logs_the_hours_each_pair_spent_at_lessons()
    {
        var t = new Town();
        var cook = t.Cook("Kite", 10, at: Vector3.Zero);
        t.Put("Hollin", 50, at: new Vector3(50, 0, 0));
        t.Settle();
        t.PassHours(24 - t.Hour - 4);                         // 20:00 or so
        t.Settle();

        for (int i = 0; i < 3; i++)
        {
            t.Work(cook);
            t.PassHours(0.5);
            t.Settle();
        }

        Assert.Empty(t.Log);
        t.PassHours(5);                                       // past midnight
        t.Settle();

        var line = Assert.Single(t.Log);
        Assert.StartsWith("Lessons on day ", line);
        Assert.EndsWith(": Hollin taught Kite cooking for 1.5 hours.", line);

        t.PassHours(24);
        t.Settle();
        Assert.Single(t.Log);                                 // a day with no lessons writes nothing
    }

    [Theory]
    [InlineData(3.4, "Kite has lost Hollin, after 3 days at lessons together.")]
    [InlineData(1.0, "Kite has lost Hollin, after 1 day at lessons together.")]
    [InlineData(0.5, null)]                                   // not long enough to tell
    public void A_death_after_time_at_lessons_together_is_told(double days, string? expected)
    {
        var t = new Town();
        t.Cook("Kite", 10, at: Vector3.Zero);
        t.Put("Hollin", 50, at: new Vector3(50, 0, 0));
        t.Load(("Kite", "Hollin", days));
        t.Settle();
        t.Notices.Clear();

        t.Kill("Hollin");
        t.Settle();
        t.Settle();                                           // told once

        Assert.Equal(expected is null ? [] : [expected], t.Notices);
    }

    /// <summary>Teaches cooking for <paramref name="hours"/> game hours, an hour a snapshot.</summary>
    static void Teach(Town t, CharacterStats cook, int hours)
    {
        for (int h = 0; h < hours; h++)
        {
            t.Work(cook);
            t.PassHours(1);
            t.Settle();
        }
    }

    [Fact]
    public void A_teacher_says_a_line_every_three_hours_of_teaching()
    {
        var t = new Town();
        var cook = t.Cook("Kite", 10, at: Vector3.Zero);
        t.Put("Hollin", 50, at: new Vector3(50, 0, 0));
        t.Settle();

        Teach(t, cook, 2);
        Assert.Empty(t.Said);
        Teach(t, cook, 1);
        Assert.Equal(["Hollin: " + TeacherLines.Line("Cooking", 0)], t.Said);
        Teach(t, cook, 3);
        Assert.Equal("Hollin: " + TeacherLines.Line("Cooking", 1), t.Said[^1]);
        Assert.Equal(2, t.Said.Count);
    }

    [Fact]
    public void No_lesson_no_line_and_the_setting_silences_them()
    {
        var t = new Town();
        t.Cook("Kite", 10, at: Vector3.Zero);
        t.Put("Hollin", 50, at: new Vector3(50, 0, 0));
        t.Settle();
        for (int h = 0; h < 6; h++)
        {
            t.PassHours(1);
            t.Settle();
        }
        Assert.Empty(t.Said);

        var quiet = new Town(new ApprenticeshipSettings { TeachersSpeak = false });
        var cook = quiet.Cook("Kite", 10, at: Vector3.Zero);
        quiet.Put("Hollin", 50, at: new Vector3(50, 0, 0));
        quiet.Settle();
        Teach(quiet, cook, 6);
        Assert.Empty(quiet.Said);
    }

    [Fact]
    public void With_TWR_loaded_lines_come_four_times_as_rarely()
    {
        var t = new Town(twr: new TwrLink(() => typeof(WorldTwr)));
        var cook = t.Cook("Kite", 10, at: Vector3.Zero);
        t.Put("Hollin", 50, at: new Vector3(50, 0, 0));
        t.Settle();

        Teach(t, cook, 11);
        Assert.Empty(t.Said);
        Teach(t, cook, 1);
        Assert.Single(t.Said);
    }

    [Theory]
    [InlineData("Kite")]
    [InlineData("Hollin")]
    public void Someone_in_an_independent_squad_neither_teaches_nor_learns(string townsfolk)
    {
        var t = new Town();
        var cook = t.Cook("Kite", 10, at: Vector3.Zero);
        t.Put("Hollin", 50, at: new Vector3(50, 0, 0));
        t.Independent(townsfolk);
        t.Settle();

        Assert.Equal(Alone(), t.Work(cook), 4);
        t.Settle();
        Assert.Empty(t.Notices);
    }

    [Fact]
    public void A_squad_on_autonomy_still_teaches_as_with_TWRs_squad_roles()
    {
        var t = new Town();
        var cook = t.Cook("Kite", 10, at: Vector3.Zero);
        t.Put("Hollin", 50, at: new Vector3(50, 0, 0));
        t.Autonomous("Kite", "Hollin");
        t.Settle();

        Assert.True(t.Work(cook) > Alone() * 1.5f);
        t.Settle();
        Assert.Single(t.Notices);
    }

    [Fact]
    public void A_slave_the_squad_owns_neither_teaches_nor_learns_but_another_factions_slave_does()
    {
        var t = new Town();
        var cook = t.Cook("Kite", 10, at: Vector3.Zero);
        t.Put("Hollin", 50, at: new Vector3(50, 0, 0));
        t.Enslave("Kite");
        t.Settle();
        Assert.Equal(Alone(), t.Work(cook), 4);

        t.Enslave("Kite", owner: 7);                          // a Rebirth start: still one of the squad
        t.Settle();
        Assert.True(t.Work(cook) > Alone() * 1.4f);
    }

    [Fact]
    public void A_teacher_turns_to_the_learner_and_shows_them_the_work()
    {
        var t = new Town();
        var cook = t.Cook("Kite", 10, at: Vector3.Zero);
        t.Put("Hollin", 50, at: new Vector3(50, 0, 0));
        t.Operate("Kite", "cooking stove");
        t.Settle();

        t.Work(cook);
        t.Settle();
        Assert.Equal("cooking stove", t.Clip("Hollin")?.Name);
        Assert.InRange(t.Clip("Hollin")!.Value.Until - t.Tick, 0, Demonstrations.ForSeconds * 30);
        Assert.Equal(-MathF.PI / 2, t.Yaw("Hollin"), 3);
        Assert.Null(t.Clip("Kite"));

        // Still teaching a second later: the demonstration plays on.
        t.Work(cook);
        t.Settle();
        Assert.Equal("cooking stove", t.Clip("Hollin")?.Name);

        // The lesson over: the clip stops at once.
        t.Settle();
        Assert.Null(t.Clip("Hollin"));
    }

    [Fact]
    public void The_setting_stops_demonstrations_and_work_without_a_clip_only_turns_the_teacher()
    {
        var quiet = new Town(new ApprenticeshipSettings { TeachersDemonstrate = false });
        var cook = quiet.Cook("Kite", 10, at: Vector3.Zero);
        quiet.Put("Hollin", 50, at: new Vector3(50, 0, 0));
        quiet.Operate("Kite", "cooking stove");
        quiet.Settle();
        quiet.Work(cook);
        quiet.Settle();
        Assert.Null(quiet.Clip("Hollin"));
        Assert.Equal(0, quiet.Yaw("Hollin"));

        var t = new Town();
        cook = t.Cook("Kite", 10, at: Vector3.Zero);
        t.Put("Hollin", 50, at: new Vector3(50, 0, 0));
        t.Settle();
        t.Work(cook);
        t.Settle();
        Assert.Null(t.Clip("Hollin"));
        Assert.Equal(-MathF.PI / 2, t.Yaw("Hollin"), 3);
    }

    [Theory]
    [InlineData(35, 1)]
    [InlineData(39.99f, 1)]
    [InlineData(40, 2)]
    [InlineData(60, 3)]
    [InlineData(100, 3)]
    public void Class_size_uses_whole_tiers(float level, int expected) =>
        Assert.Equal(expected, TeachingRules.Capacity(level, new ApprenticeshipSettings().Rules()));

    [Fact]
    public void A_full_class_leaves_the_next_pupil_to_another_teacher_regardless_of_gain_order()
    {
        var t = new Town();
        t.Put("First", 50, Vector3.Zero);
        t.Put("Second", 35, Vector3.One);
        t.Put("Bystander", 10, Vector3.Zero);
        var a = t.Cook("A", 10, Vector3.Zero);
        var b = t.Cook("B", 10, Vector3.Zero);
        var c = t.Cook("C", 10, Vector3.Zero);
        t.Settle();
        t.Work(c);
        t.Work(b);
        t.Work(a);
        t.Settle();
        Assert.Contains("First", t.Caption("A"));
        Assert.Contains("First", t.Caption("B"));
        Assert.Contains("Second", t.Caption("C"));
    }

    [Fact]
    public void A_pupil_keeps_their_place_when_someone_ahead_of_them_starts_work()
    {
        var t = new Town();
        t.Put("Teacher", 50, Vector3.One);                    // two places
        var a = t.Put("A", 10, Vector3.Zero);
        var b = t.Cook("B", 10, Vector3.Zero);
        var c = t.Cook("C", 10, Vector3.Zero);
        t.Settle();
        t.Start("A");
        t.Settle();
        Assert.Equal(Alone(), t.Work(a), 4);
        Assert.Equal(1.75f * Alone(), t.Work(b), 4);
        Assert.Equal(1.75f * Alone(), t.Work(c), 4);

        t.Stop("B");                                          // a place opens, and the one waiting takes it
        t.Settle();
        Assert.Equal(1.75f * Alone(), t.Work(a), 4);
        t.Start("B");
        t.Settle();
        Assert.Equal(Alone(), t.Work(b), 4);
    }

    [Fact]
    public void A_pupil_moves_to_a_better_teacher_with_room_but_never_puts_another_out()
    {
        var t = new Town(new() { MaxPupils = 1, LevelsPerPupil = 0 });
        t.Put("Fair", 30, Vector3.One);
        var a = t.Cook("A", 10, Vector3.Zero);
        var b = t.Put("B", 10, Vector3.Zero);
        t.Settle();
        Assert.True(t.Work(a) < 1.7f * Alone());

        t.Put("Best", 50, Vector3.One);
        t.Settle();
        Assert.Equal(1.75f * Alone(), t.Work(a), 4);          // moved up, which leaves Fair free

        t.Start("B");
        t.Settle();
        Assert.True(t.Work(b) < 1.7f * Alone());
        t.Settle();
        t.Work(a);
        t.Work(b);
        t.Settle();
        Assert.Contains("Best", t.Caption("A"));              // B would do better with Best, who is taken
        Assert.Contains("Fair", t.Caption("B"));
    }

    [Fact]
    public void A_class_shrinks_when_the_limit_drops()
    {
        var settings = new ApprenticeshipSettings();
        var t = new Town(settings);
        t.Put("Teacher", 50, Vector3.One);
        var a = t.Cook("A", 10, Vector3.Zero);
        var b = t.Cook("B", 10, Vector3.Zero);
        t.Settle();
        settings.MaxPupils = 1;
        t.Settle();
        Assert.Equal(1.75f * Alone(), t.Work(a), 4);
        Assert.Equal(Alone(), t.Work(b), 4);
    }

    [Theory]
    [InlineData(1, 0, false, 1.75f, 1f)]
    [InlineData(2, 0, true, 1.375f, 1.375f)]
    [InlineData(0, 100, false, 1.75f, 1.75f)]
    public void Fixed_unlimited_and_shared_classes(int max, int tier, bool share, float first, float second)
    {
        var t = new Town(new() { MaxPupils = max, LevelsPerPupil = tier, ShareBonus = share });
        t.Put("Teacher", 50, Vector3.One);
        var a = t.Cook("A", 10, Vector3.Zero);
        var b = t.Cook("B", 10, Vector3.Zero);
        t.Settle();
        Assert.Equal(second * Alone(), t.Work(b), 4);
        Assert.Equal(first * Alone(), t.Work(a), 4);
        t.Stop("A");
        t.Settle();
        Assert.Equal(1.75f * Alone(), t.Work(b), 4);
    }

    [Theory]
    [InlineData("stove1", 1.375f)]
    [InlineData("stove2", 1f)]
    [InlineData("", 1f)]
    public void Only_sharing_the_actual_machine_gives_half_the_bonus(string site, float expected)
    {
        var t = new Town();
        t.Cook("Teacher", 50, Vector3.One);
        var a = t.Cook("A", 10, Vector3.Zero);
        t.Machine("Teacher", site);
        t.Machine("A", "stove1");
        t.Settle();
        Assert.Equal(expected * Alone(), t.Work(a), 4);
        t.Settle();
        Assert.Null(t.Clip("Teacher"));
        Assert.Equal(0, t.Yaw("Teacher"));
    }

    [Theory]
    [InlineData(null, 1.75f)]
    [InlineData("site", 1.375f)]
    [InlineData("other", 1f)]
    public void Paid_work_matches_the_job_site_skill_and_pay_tick(string? teacherSite, float expected)
    {
        var t = new Town();
        if (teacherSite == null) t.Put("Teacher", 50, Vector3.One);
        else
        {
            t.Cook("Teacher", 50, Vector3.One);
            t.Paid("Teacher", teacherSite);
        }
        var paid = t.Cook("A", 10, Vector3.Zero);
        t.Paid("A", "site");
        t.Settle();
        Assert.Equal(1, t.Other("A", StatsEnumerated.Cooking, 31));
        Assert.Equal(1, t.Other("A", StatsEnumerated.Labouring, 40));
        Assert.Equal(expected * Alone(), t.Pay(paid), 4);
    }

    [Fact]
    public void A_mod_sending_only_work_experience_gets_a_place_on_the_next_snapshot()
    {
        var t = new Town();
        t.Put("Teacher", 50, Vector3.One);
        var a = t.Put("A", 10, Vector3.Zero);
        t.Settle();
        Assert.Equal(Alone(), t.Work(a), 4);
        t.Settle();
        Assert.Equal(1.75f * Alone(), t.Work(a), 4);
    }

    [Fact]
    public void A_worker_with_no_shared_site_cannot_teach_and_settings_apply_live()
    {
        var settings = new ApprenticeshipSettings { MaxPupils = 1 };
        var t = new Town(settings);
        var a = t.Cook("A", 10, Vector3.Zero);
        t.Cook("Worker", 60, Vector3.One);
        t.Settle();
        Assert.Equal(Alone(), t.Work(a), 4);
        t.Put("Teacher", 50, Vector3.UnitY);
        var b = t.Cook("B", 10, Vector3.One);
        t.Settle();
        Assert.Equal(Alone(), t.Work(b), 4);
        settings.MaxPupils = 0;
        settings.ShareBonus = true;
        t.Settle();
        Assert.Equal(1.375f * Alone(), t.Work(b), 4);
    }

    [Fact]
    public void Sharing_and_working_together_cut_only_the_extra_after_bonds_and_fatigue()
    {
        var s = new TeachingSettings { ShareBonus = true };
        Assert.Equal(1.125f, TeachingRules.LessonRate(40, 10, 2, true, 2, s));
    }

    [Fact]
    public void The_panel_shows_the_pair_and_says_what_keeps_a_third_from_a_lesson()
    {
        var t = new Town();
        t.Put("Hollin", 30, Vector3.One);                     // one place
        t.Cook("Kite", 10, Vector3.Zero);
        t.Cook("Rook", 10, Vector3.Zero);
        t.Settle();
        Assert.Equal(new LessonLine("Learning", "Hollin x1.58", "Hollin is teaching cooking, up to level 20."), Assert.Single(t.Panel("Kite")));
        Assert.Equal(("Teaching", "Kite (1 of 1)"), (t.Panel("Hollin")[0].Label, t.Panel("Hollin")[0].Value));
        Assert.Equal("Hollin: full", Assert.Single(t.Panel("Rook")).Value);

        t.Move("Hollin", new Vector3(200, 0, 0));
        t.Settle();
        Assert.Equal("Hollin: too far", Assert.Single(t.Panel("Kite")).Value);
        Assert.Empty(t.Panel("Hollin"));
    }

    [Fact]
    public void A_teacher_busy_at_something_else_is_named_and_squad_teaching_off_clears_the_panel()
    {
        var settings = new ApprenticeshipSettings();
        var t = new Town(settings);
        t.Put("Hollin", 50, Vector3.One, operating: true);
        t.Cook("Kite", 10, Vector3.Zero);
        t.Settle();
        Assert.Equal("Hollin: busy", Assert.Single(t.Panel("Kite")).Value);
        Assert.True(t.CanTeach("Hollin"));
        Assert.False(t.CanTeach("Kite"));

        settings.Teaching = false;
        t.Settle();
        Assert.Empty(t.Panel("Kite"));
        Assert.False(t.CanTeach("Hollin"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_demonstration_at_a_machine_with_a_tool_puts_it_in_the_teachers_hand_and_away_again(bool interrupted)
    {
        var t = new Town(toolMesh: item => item == "pick" ? "pickaxe.mesh" : null);
        var cook = t.Cook("Kite", 10, Vector3.Zero);
        t.Machine("Kite", "rock");
        t.Tool("Kite", "pick");
        t.Put("Hollin", 50, new Vector3(50, 0, 0));
        t.Settle();
        t.Work(cook);
        t.Settle();
        Assert.Equal("pickaxe.mesh", t.Held("Hollin"));

        if (interrupted) t.Operate("Hollin", "stove");
        for (int i = 0; i < (interrupted ? 2 : Demonstrations.ForSeconds * 30 + 2); i++) t.Step();
        Assert.Null(t.Held("Hollin"));
    }

    [Fact]
    public void Someone_waiting_at_a_teaching_post_is_free_to_teach()
    {
        var t = new Town();
        var cook = t.Cook("Kite", 10, Vector3.Zero);
        t.Put("Hollin", 50, Vector3.One);
        t.Post("Hollin");
        t.Settle();
        Assert.Equal(1.75f * Alone(), t.Work(cook), 4);
        t.Stop("Kite");
        t.Settle();
        Assert.Equal(LessonLines.Waiting, Assert.Single(t.Panel("Hollin")));
    }

    [Fact]
    public void Teach_here_gives_one_job_a_post_that_a_save_keeps_and_a_second_press_moves()
    {
        var t = new Town();
        var posts = t.WithPosts();
        t.Put("Hollin", 50, new Vector3(10, 0, 20));
        t.Press("Hollin");
        Assert.Equal(new Vector3(10, 0, 20), t.PostOf(posts, "Hollin"));
        Assert.Equal([TeachHere.Type], t.Jobs("Hollin"));

        t.Move("Hollin", new Vector3(300, 0, 0));
        t.Press("Hollin");
        Assert.Equal(new Vector3(300, 0, 0), t.PostOf(posts, "Hollin"));
        Assert.Equal([TeachHere.Type], t.Jobs("Hollin"));

        var saved = new MemoryStream();
        posts.Write(saved);
        posts.Read(new MemoryStream(saved.ToArray()));
        t.Move("Hollin", Vector3.Zero);
        t.Settle();
        Assert.Equal(new Vector3(300, 0, 0), t.PostOf(posts, "Hollin"));

        t.Press("Hollin", stop: true);
        Assert.Null(t.PostOf(posts, "Hollin"));
        Assert.Empty(t.Jobs("Hollin"));
    }

    [Theory]
    [InlineData(-20, 48, -25, true)]                          // stopped short on a slope (seen on the bench)
    [InlineData(0, 0, 51, false)]
    public void A_walk_that_ends_a_little_short_has_arrived(float x, float y, float z, bool arrived) =>
        Assert.Equal(arrived, TeachHere.Arrived(new Vector3(x, y, z), Vector3.Zero));

    [Fact]
    public void Stop_teaching_lets_go_of_the_job_and_moving_the_post_keeps_its_place_in_the_list()
    {
        var t = new Town();
        t.WithPosts();
        t.Put("Hollin", 50, Vector3.One);
        t.Press("Hollin");
        t.AddJob("Hollin");
        t.Press("Hollin");
        Assert.Equal([TeachHere.Type, TaskType.OperateMachinery], t.Jobs("Hollin"));

        t.AtPost("Hollin");
        t.Press("Hollin", stop: true);
        Assert.False(t.Running("Hollin"));
        Assert.Equal([TaskType.OperateMachinery], t.Jobs("Hollin"));
    }

    [Theory]
    [InlineData("out")]
    [InlineData("caged")]
    public void Nobody_is_sent_to_their_post_while_they_cannot_go(string why)
    {
        var t = new Town();
        var posts = t.WithPosts();
        t.Put("Hollin", 50, Vector3.One);
        t.Press("Hollin");
        Assert.True(t.CanRun(posts, "Hollin"));
        t.AtPost("Hollin");
        t.Hinder("Hollin", why);
        t.Settle();
        Assert.False(t.CanRun(posts, "Hollin"));
        Assert.False(t.Running("Hollin"));
    }

    [Fact]
    public void A_dead_teacher_is_not_named_as_the_one_who_could_teach()
    {
        var t = new Town();
        t.Put("Hollin", 50, Vector3.One);
        t.Cook("Kite", 10, Vector3.Zero);
        t.Settle();
        t.Kill("Hollin");
        t.Settle();
        Assert.Empty(t.Panel("Kite"));
    }

    [Fact]
    public void Taking_the_job_off_the_list_gives_up_the_post()
    {
        var t = new Town();
        var posts = t.WithPosts();
        t.Put("Hollin", 50, Vector3.One);
        t.Press("Hollin");
        t.ClearJobs("Hollin");
        t.Settle();
        Assert.Null(t.PostOf(posts, "Hollin"));
        Assert.Contains((int)TeachHere.Type, NumbersTests.Listed());
    }

    sealed class Town
    {
        readonly World _world = new(new WorldSettings(), new OpenGroundWalkability((_, _) => 0));
        public List<string> Notices { get; } = [];

        public Town(ApprenticeshipSettings? settings = null, TwrLink? twr = null, KenZzzLink? kenzzz = null,
            Func<string, string?>? toolMesh = null)
        {
            _world.AddSystem(_mover);
            _world.AddSystem(System = new TeachingSystem(settings ?? new ApprenticeshipSettings(), Notices.Add, twr, kenzzz, log: Log.Add,
                say: (world, who, text) => Said.Add($"{world.Characters.NameOf(who)}: {text}"), toolMesh: toolMesh));
        }

        readonly Mover _mover = new();

        public IReadOnlyList<LessonLine> Panel(string name) => System.Panel.GetValueOrDefault(_ids[name]) ?? [];

        public bool CanTeach(string name) => System.CanTeach.Contains(_ids[name]);

        public void Step() => _world.RunTicks(1);

        public void Move(string name, Vector3 to)
        {
            (_mover.Who, _mover.To) = (_ids[name], to);
            _world.RunTicks(2);
        }

        /// <summary>Puts someone elsewhere at the end of the next tick.</summary>
        sealed class Mover : ITickSystem
        {
            public CharacterId Who = CharacterId.None;
            public Vector3 To;

            public void SlowWorld(World world)
            {
                if (Who.IsNone || !world.Characters.TryResolveNext(Who, out int slot)) return;
                world.Characters.Next[slot].Position = To;
                Who = CharacterId.None;
            }
        }

        public void Tool(string name, string item) => (Cold(name).OperateTool, Cold(name).OperateToolHeld) = (item, true);

        public string? Held(string name) =>
            Cold(name).BoneMeshes is { } held && held.Any() ? held.First().Mesh : null;

        /// <summary>The state the "Teach here" job leaves its holder in at the post.</summary>
        public void Post(string name)
        {
            Cold(name).Jobs.Add(Meitou.Simulation.Production.PermaJob.Untargeted(TeachHere.Type));
            Cold(name).Running = new RunningTask(CharacterTask.Idle, TeachHere.Type, TaskSource.Job, 0, default, null, Tick);
        }

        public void AtPost(string name) =>
            Cold(name).Running = new RunningTask(CharacterTask.Idle, TeachHere.Type, TaskSource.Job, 0, default, null, Tick);

        public bool Running(string name) => Cold(name).Running is { Row: TeachHere.Type };

        public void AddJob(string name) => Cold(name).Jobs.Add(Meitou.Simulation.Production.PermaJob.Untargeted(TaskType.OperateMachinery));

        public bool CanRun(TeachHere posts, string name)
        {
            Assert.True(_world.Characters.TryResolveNext(_ids[name], out int slot));
            return posts.CanRun(_world, slot, 0).Can;
        }

        public void Hinder(string name, string why)
        {
            if (why == "out") Cold(name).Medical!.Kill();
            else Cold(name).InSomething = Meitou.Simulation.Locks.HeldState.Imprisoned;
        }

        public TeachHere WithPosts()
        {
            var posts = new TeachHere();
            _world.AddSystem(posts);
            return posts;
        }

        public void Press(string name, bool stop = false)
        {
            _world.Commands.Enqueue(new TeachHereCommand(_ids[name], stop) { Tick = Tick });
            _world.RunTicks(2);
        }

        public Vector3? PostOf(TeachHere posts, string name) => posts.Posts.TryGetValue(_ids[name], out var at) ? at : null;

        public IEnumerable<TaskType> Jobs(string name) => Cold(name).Jobs.Select(j => j.Type);

        public void ClearJobs(string name) => Cold(name).Jobs.Clear();

        /// <summary>The teachers' lines, "Hollin: ...".</summary>
        public List<string> Said { get; } = [];

        public List<string> Log { get; } = [];

        public TeachingSystem System { get; }

        public ulong Lasting(string name) => _world.LastingIds.GetOrGive(_ids[name]).Value;

        public double Bond(string a, string b) => System.Bonds.Days(Lasting(a), Lasting(b));

        public string? Caption(string name) => System.Caption(_world, _ids[name]);

        public void Kill(string name)
        {
            Assert.True(_world.Characters.TryResolveNext(_ids[name], out int slot));
            _world.Characters.Cold(slot)!.Medical!.Kill();
        }

        public double Hour => _world.GameHours % 24;

        /// <summary>Puts the named character in a squad of their own that another mod runs (Fiefdom's townsfolk).</summary>
        public void Independent(string name)
        {
            var squad = new Squad { Id = 900 + _ids.Count + _squads++, TemplateId = "townsfolk", Independent = true };
            squad.Members.Add(_ids[name]);
            _world.Squads.Add(squad);
            Cold(name).SquadId = squad.Id;
        }

        int _squads;

        /// <summary>
        /// Puts the named characters in one squad the player still leads, switched to autonomy as TWR's squad roles do (not independent).
        /// </summary>
        public void Autonomous(params string[] names)
        {
            var squad = new Squad { Id = 950 + _squads++, TemplateId = "player", Autonomous = true };
            foreach (var name in names)
            {
                squad.Members.Add(_ids[name]);
                Cold(name).SquadId = squad.Id;
            }
            _world.Squads.Add(squad);
        }

        /// <summary>Makes the named character a slave of <paramref name="owner"/> (their own faction, 0, as SlaverMod's port does).</summary>
        public void Enslave(string name, int owner = 0) => (Cold(name).SlaveState, Cold(name).SlaveOwner) = (1, owner);

        /// <summary>Has the named character work a machine that plays <paramref name="clip"/>.</summary>
        public void Operate(string name, string clip) => (Cold(name).Operating, Cold(name).OperateClip) = (true, clip);

        /// <summary>The clip a mod has the named character play, and until which tick.</summary>
        public (string Name, long Until)? Clip(string name) => Cold(name).ModClip is { } c ? (c.Name, c.Until) : null;

        public long Tick => _world.Tick;

        public float Yaw(string name)
        {
            Assert.True(_world.Characters.TryResolveNext(_ids[name], out int slot));
            return _world.Characters.Next[slot].Yaw;
        }

        public void MakeAnimal(string name) => Cold(name).Fighter = new Fighter(null) { IsAnimal = true };

        CharacterCold Cold(string name)
        {
            Assert.True(_world.Characters.TryResolveNext(_ids[name], out int slot));
            return _world.Characters.Cold(slot)!;
        }

        public void PassHours(double hours) => _world.GameHours += hours;

        /// <summary>Loads bonds as a save would, before the first tick.</summary>
        public void Load(params (string A, string B, double Days)[] bonds)
        {
            var saved = new Bonds();
            foreach (var (a, b, days) in bonds) saved.Add(Lasting(a), Lasting(b), days);
            var stream = new MemoryStream();
            saved.Write(stream);
            System.Read(new MemoryStream(stream.ToArray()));
        }

        readonly Dictionary<string, CharacterId> _ids = [];

        /// <summary>Puts <paramref name="stacks"/> of <paramref name="effect"/> on the named character for a game day.</summary>
        public void Apply(StatusEffect effect, string name, int stacks) => Assert.True(effect.Apply(_world, _ids[name], 24, stacks));

        public CharacterStats Put(string name, float cooking, Vector3 at, bool operating = false, bool player = true)
        {
            var stats = Stats(cooking);
            _ids[name] = _world.Characters.Spawn(new CharacterHot { Health = 100, Position = at },
                new CharacterCold { Name = name, IsPlayer = player, Operating = operating, Stats = stats, Medical = new MedicalState([]) }, 0);
            return stats;
        }

        /// <summary>
        /// Runs past the next snapshot.
        /// </summary>
        public void Settle()
        {
            for (int i = 0; i <= TeachingSystem.Refresh; i++)
            {
                foreach (string name in _cooks) Cold(name).UseSkill(StatsEnumerated.Cooking, Tick);
                _world.RunTicks(1);
            }
        }

        readonly HashSet<string> _cooks = [];

        public CharacterStats Cook(string name, float cooking, Vector3 at)
        {
            _cooks.Add(name);
            return Put(name, cooking, at);
        }

        public void Stop(string name) => _cooks.Remove(name);

        /// <summary>Has someone put down with <see cref="Put"/> or stopped cook (again).</summary>
        public void Start(string name) => _cooks.Add(name);

        public void Machine(string name, string site)
        {
            Operate(name, "stove");
            Cold(name).OperateSite = site;
        }

        public void Paid(string name, string site)
        {
            Cold(name).Running = new RunningTask(CharacterTask.Idle, (TaskType)4290, TaskSource.Job, 0, default, site, Tick);
            Cold(name).ActionClip = "work";
        }

        public float Pay(CharacterStats stats)
        {
            while (Tick % 10 != 0) _world.RunTicks(1);
            Cold("A").UseSkill(StatsEnumerated.Cooking, Tick);
            float before = stats[StatsEnumerated.Cooking];
            Xp.Continuous(stats, Race, StatsEnumerated.Cooking, 1, 1);
            return stats[StatsEnumerated.Cooking] - before;
        }

        public float Other(string name, StatsEnumerated skill, long tick) =>
            System.Gain(_world, new ExperienceGain(tick, _ids[name], skill, 1, ExperienceSource.Other) { Level = 10 });

        /// <summary>
        /// One second of cooking at the stove: the level it adds.
        /// </summary>
        public float Work(CharacterStats stats)
        {
            foreach (string name in _cooks)
                if (Cold(name).Stats == stats) Cold(name).UseSkill(StatsEnumerated.Cooking, Tick);
            float before = stats[StatsEnumerated.Cooking];
            Xp.Continuous(stats, Race, StatsEnumerated.Cooking, 1, 1, ExperienceSource.Work);
            return stats[StatsEnumerated.Cooking] - before;
        }
    }
}
