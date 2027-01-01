using System.Numerics;
using Meitou.Data;
using Meitou.Data.Fcs;
using Meitou.Data.Gameplay.Ai;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Data.World;
using Meitou.Simulation;
using Meitou.Simulation.Ai;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Construction;
using Meitou.Simulation.Locks;
using Meitou.Simulation.Movement;
using Meitou.Simulation.Player;
using Meitou.Simulation.Population;
using Meitou.Simulation.Production;

namespace Apprenticeship.Tests;

/// <summary>
/// Someone hurt with a "Teach here" job goes to bed where the game would send them: every listed job comes before "Sleep when injured", so the
/// job itself has to let go, and only then (a real bed registered with the world).
/// </summary>
public class TeachHereBedTests
{
    static readonly Vector3 BedAt = new(500, 0, 500);

    static readonly BodyPartTemplate Chest = new() { StringId = "1-t", Name = "Chest", Type = BodyPartType.Torso };
    static readonly RaceData Race = new() { StringId = "2-t", Name = "Greenlander", Anatomy = [new AnatomyEntry(Chest, 100, 100)] };

    static FcsRecord Rec(string id, FcsRecordType type, string name) => new() { StringId = id, RecordType = type, Name = name };

    /// <summary>Whether the job would run for a holder with <paramref name="health"/> left in the chest.</summary>
    static DecisionCheck Check(float health, bool bed = true, int owner = 0, CharacterOrders orders = CharacterOrders.Jobs, bool sleep = true,
        int wait = 0, Vector3 moved = default)
    {
        var function = Rec("71-b", FcsRecordType.BuildingFunctionality, "Bed");
        function.Ints["function"] = TownBuildings.BedFunction;
        var record = Rec("72-b", FcsRecordType.Building, "Camp Bed");
        record.Ints["max operators"] = 1;
        record.References["functionality"] = [new FcsReference("71-b", 0, 0, 0)];
        var file = new FcsFile();
        file.Records.AddRange([Rec("204-gamedata.base", FcsRecordType.Faction, "Nameless"), Rec("50-a", FcsRecordType.Faction, "city"), function, record]);
        var db = new GameDatabase();
        db.Apply(file, "test.mod");
        var data = PopulationData.Create(db, []);
        int mine = data.PlayerFaction;

        var job = new TeachHere();
        using var world = new World(new WorldSettings(), new OpenGroundWalkability((_, _) => 0), [new BedSystem(data)]);
        world.AddSystem(job);
        world.Player.Faction = mine;
        world.Player.SquadAi = sleep ? SquadAi.Defaults : SquadAi.None;
        if (bed)
        {
            var site = new BuildSite
            {
                Id = world.Buildings.NewId(WorldLayout.ZoneOf(BedAt.X, BedAt.Z)), Record = "72-b", Position = BedAt,
                Owner = mine + owner, Materials = [], Complete = true,
            };
            world.Buildings.Add(site);
            world.Fixtures.RegisterPlayerBuilding(world, data, site);
        }

        var cold = new CharacterCold
        {
            Name = "Hollin", Race = Race, Stats = new CharacterStats(), Medical = MedicalState.Create(Race, 50), Faction = mine, IsPlayer = true,
            Orders = orders,
        };
        var who = world.Characters.Spawn(new CharacterHot { Position = BedAt + new Vector3(40, 0, 0), Task = (byte)CharacterTask.Idle }, cold, 0);
        cold.Jobs.Add(PermaJob.Untargeted(TeachHere.Type));
        world.RunTicks(TeachingSystem.Refresh + 1);
        Assert.True(world.Characters.TryResolveNext(who, out int slot));
        (cold.Medical.Parts[0].Flesh, cold.Medical.Parts[0].Bandage) = (health, 100 - health);
        world.Characters.Next[slot].Position += moved;
        if (wait > 0) world.RunTicks(wait);
        return job.CanRun(world, slot, 0);
    }

    static bool Teaches(DecisionCheck check) => check.Equals(DecisionCheck.Run) || check.Equals(DecisionCheck.Runs);

    [Fact]
    public void A_hurt_teacher_lets_go_for_the_squads_own_bed()
    {
        Assert.True(Teaches(Check(health: 100)));
        Assert.False(Teaches(Check(health: 50)));
    }

    [Fact]
    public void A_hurt_teacher_the_game_would_not_send_to_bed_keeps_teaching()
    {
        Assert.True(Teaches(Check(health: 50, bed: false)));
        Assert.True(Teaches(Check(health: 50, owner: 1)));
        Assert.True(Teaches(Check(health: 50, sleep: false)));
        Assert.True(Teaches(Check(health: 50, orders: CharacterOrders.Jobs | CharacterOrders.Hold)));
        Assert.True(Teaches(Check(health: 50, orders: CharacterOrders.Jobs | CharacterOrders.Sneak)));
    }

    /// <summary>
    /// Nothing in this world sends anyone to bed, as the game doesn't for someone selected or outside any place of the player's.
    /// </summary>
    [Fact]
    public void A_hurt_teacher_who_is_not_sent_to_bed_after_all_goes_back_to_teaching()
    {
        Assert.False(Teaches(Check(health: 50, wait: TeachingSystem.Refresh + 1)));
        Assert.True(Teaches(Check(health: 50, wait: TeachHere.BedTicks + 2 * TeachingSystem.Refresh)));
    }

    [Fact]
    public void A_teacher_taken_far_away_does_not_walk_home_alone()
    {
        Assert.True(Teaches(Check(health: 100, moved: new Vector3(6000, 0, 0))));
        Assert.False(Teaches(Check(health: 100, moved: new Vector3(7000, 0, 0))));
    }

    [Fact]
    public void The_button_clears_every_job_off()
    {
        var job = new TeachHere();
        using var world = new World(new WorldSettings(), new OpenGroundWalkability((_, _) => 0), []);
        world.AddSystem(job);
        var cold = new CharacterCold { Name = "Hollin", IsPlayer = true, Stats = new CharacterStats(), Medical = new MedicalState([]), Orders = CharacterOrders.AllJobsOff };
        var who = world.Characters.Spawn(new CharacterHot { Task = (byte)CharacterTask.Idle }, cold, 0);
        world.RunTicks(1);
        world.Commands.Enqueue(new TeachHereCommand(who, Stop: false) { Tick = world.Tick });
        world.RunTicks(2);
        Assert.Equal(CharacterOrders.Jobs, cold.Orders);
    }
}
