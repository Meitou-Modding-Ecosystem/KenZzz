using System.Numerics;
using FleshAndFear.Effects;
using FleshAndFear.Needs;
using FleshAndFear.Weather;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Combat;

namespace FleshAndFear.Tests;

/// <summary>
/// Synthetic worlds for the tests.
/// </summary>
public static class TestWorld
{
    static readonly Lock Register = new();

    public static (World World, NeedsSystem System) New(FleshAndFearSettings? settings = null, Func<World, int, Surroundings>? feel = null)
    {
        lock (Register)
        {
            foreach (var effect in NeedEffects.All)
                if (StatusEffects.Find(effect.Id) is null) StatusEffects.Add(effect);
        }

        var world = new World(new WorldSettings(), new OpenGroundWalkability((_, _) => 0));
        return (world, new NeedsSystem(settings ?? AllOn(), null, null, feel ?? ((_, _) => Surroundings.Mild)));
    }

    public static FleshAndFearSettings AllOn(Pace pace = Pace.Normal) => new() { Thirst = true, Pace = pace };

    public static CharacterId Put(World world, bool player = true, bool robot = false, bool animal = false)
    {
        var cold = new CharacterCold
        {
            IsPlayer = player,
            Race = new RaceData { IsRobot = robot, WalkSpeed = 15 },
            Fighter = animal ? new Fighter(null) { IsAnimal = true } : null,
            Medical = new MedicalState([]),
            Stats = new CharacterStats(),
        };
        return world.Characters.Spawn(new CharacterHot { Health = 100, Alive = true, Velocity = Vector3.Zero, MaxSpeed = 60, WalkSpeed = 15 }, cold, 0);
    }

    public static MedicalState MedicalOf(World world, CharacterId id) => world.Characters.Cold(id.Slot)!.Medical!;

    /// <summary>
    /// Runs the updates of <paramref name="hours"/> game hours (the tick stays 0, so each call is an update).
    /// </summary>
    public static void Run(World world, NeedsSystem system, float hours)
    {
        double each = NeedsSystem.UpdateTicks * world.TickSeconds / World.SecondsPerGameHour;
        for (int k = (int)Math.Round(hours / each); k > 0; k--) system.SlowWorld(world);
    }

    public static ulong HashOf(NeedsSystem system)
    {
        var hasher = new StateHasher();
        system.Hash(ref hasher);
        return hasher.Value;
    }
}
