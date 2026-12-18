using System.Numerics;
using KenZzz.Effects;
using System.Reflection;
using KenZzz.Stamina;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Combat;
using Meitou.Simulation.Locks;
using Meitou.Simulation.Player;

namespace KenZzz.Tests;

/// <summary>
/// Synthetic worlds for the tests: characters, the stamina system, and the effects registered as the game would.
/// </summary>
public static class TestWorld
{
    /// <summary>
    /// Guards the one-time registration of the effects (the registry is global and tests run in parallel).
    /// </summary>
    static readonly Lock Register = new();

    /// <summary>
    /// The Bathhouse soak's effect as the tests register it: only its id matters to KenZzz.
    /// </summary>
    public static readonly StatusEffect Soothed = new(BathRest.SoothedId, "Soothed") { Tone = StatusEffectTone.Good };

    /// <summary>
    /// The Bathhouse massage's effect as the tests register it.
    /// </summary>
    public static readonly StatusEffect Massaged = new(BathRest.MassagedId, "Massaged") { Tone = StatusEffectTone.Good };

    /// <summary>
    /// Registers KenZzz's effects and the two Bathhouse ones once.
    /// </summary>
    public static void RegisterEffects()
    {
        lock (Register)
        {
            foreach (var effect in SleepEffects.All.Append(Soothed).Append(Massaged))
                if (StatusEffects.Find(effect.Id) is null) StatusEffects.Add(effect);
        }
    }


    /// <summary>
    /// A world (the effects registered) and a stamina system whose every bed is lain in with <paramref name="clip"/>.
    /// </summary>
    public static (World World, StaminaSystem System) NewWorld(string? clip = null, KenZzzSettings? settings = null)
    {
        RegisterEffects();
        var world = new World(new WorldSettings(), new OpenGroundWalkability((_, _) => 0));
        world.Player.Faction = Host;
        return (world, new StaminaSystem(settings ?? new KenZzzSettings(), meter: null, bedClip: (_, _) => clip));
    }

    /// <summary>
    /// The host's faction in a test world; <see cref="Cold"/>'s characters are of it.
    /// </summary>
    public const int Host = 0;

    /// <summary>
    /// Adds a clan playing faction <paramref name="faction"/> with a seat of its own (the engine's internal roster calls, as a joined player's
    /// founding does); returns the seat's number.
    /// </summary>
    public static int AddClan(World world, int faction)
    {
        var roster = typeof(PlayerRoster);
        var add = roster.GetMethod("AddFaction", BindingFlags.Instance | BindingFlags.NonPublic, [typeof(int)])
            ?? throw new InvalidOperationException("PlayerRoster.AddFaction(int) is gone: update the test's clan setup.");
        var clan = (PlayerFaction)add.Invoke(world.Players, [faction])!;
        var addSeat = roster.GetMethod("AddSeat", BindingFlags.Instance | BindingFlags.NonPublic, [typeof(PlayerFaction)])
            ?? throw new InvalidOperationException("PlayerRoster.AddSeat(PlayerFaction) is gone: update the test's seat setup.");
        return ((PlayerSeat)addSeat.Invoke(world.Players, [clan])!).Id;
    }

    /// <summary>
    /// Runs the system's updates for <paramref name="hours"/> game hours (the test world's tick stays at 0, so each call is an update).
    /// </summary>
    public static void Run(World world, StaminaSystem system, float hours)
    {
        double perUpdate = StaminaSystem.UpdateTicks * world.TickSeconds / World.SecondsPerGameHour;
        int updates = Math.Max(1, (int)Math.Round(hours / perUpdate));
        for (int k = 0; k < updates; k++) system.SlowWorld(world);
    }

    /// <summary>
    /// A living character in <paramref name="world"/>.
    /// </summary>
    public static CharacterId Put(World world, bool player = true, Vector3 velocity = default, HeldState held = HeldState.None, string? inWhat = null)
    {
        var hot = new CharacterHot { Health = 100, Alive = true, Velocity = velocity };
        return world.Characters.Spawn(hot, Cold(player, held: held, inWhat: inWhat), 0);
    }

    /// <summary>
    /// Cold data of a human, the player's unless <paramref name="player"/> is false.
    /// </summary>
    public static CharacterCold Cold(bool player = true, bool robot = false, bool animal = false, bool combat = false, bool operating = false,
        HeldState held = HeldState.None, string? inWhat = null, float walkSpeed = 15) => new()
    {
        IsPlayer = player,
        Race = new RaceData { IsRobot = robot, WalkSpeed = walkSpeed },
        Fighter = animal ? new Fighter(null) { IsAnimal = true } : null,
        InCombat = combat,
        Operating = operating,
        InSomething = held,
        InWhat = inWhat,
        Medical = new MedicalState([]),
        Stats = new CharacterStats(),
    };

    /// <summary>
    /// The character's lasting id.
    /// </summary>
    public static LastingId LastingOf(World world, CharacterId id) => world.LastingIds.GetOrGive(id);

    /// <summary>
    /// The character's stamina.
    /// </summary>
    public static float StaminaOf(World world, StaminaSystem system, CharacterId id) => system.Book.Find(LastingOf(world, id))!.Stamina;

    /// <summary>
    /// The system's contribution to a state hash.
    /// </summary>
    public static ulong HashOf(StaminaSystem system)
    {
        var hasher = new StateHasher();
        system.Hash(ref hasher);
        return hasher.Value;
    }
}
