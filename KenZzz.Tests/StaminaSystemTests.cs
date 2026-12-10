using System.Numerics;
using KenZzz.Stamina;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Combat;
using Meitou.Simulation.Locks;

namespace KenZzz.Tests;

/// <summary>
/// The stamina clock (docs/kenzzz.md "Stamina"): who tires, how fast each activity spends stamina, how fast each bed restores it, and that the
/// book saves, loads and hashes the same.
/// </summary>
public sealed class StaminaSystemTests
{
    #region Pace

    [Fact]
    public void A_walking_player_spends_a_full_day_of_stamina_in_the_awake_hours()
    {
        var (world, system) = NewWorld();
        var walker = Put(world, velocity: new Vector3(10, 0, 0));

        Run(world, system, hours: 9);

        Assert.Equal(50, StaminaOf(world, system, walker), 0.5f);
        Assert.Equal(Activity.Walking, system.Book.Find(LastingOf(world, walker))!.Activity);
    }

    [Theory]
    [InlineData(Activity.Idle, 0.6f)]
    [InlineData(Activity.Walking, 1f)]
    [InlineData(Activity.Labour, 1.3f)]
    [InlineData(Activity.Running, 1.5f)]
    [InlineData(Activity.Fighting, 2f)]
    public void Each_activity_spends_its_share_of_walking(Activity activity, float share)
    {
        var settings = new KenZzzSettings();

        Assert.Equal(-100f / 18 * share, StaminaRates.PerHour(settings, activity, overloaded: false), 3);
        Assert.Equal(-100f / 18 * (share + 0.3f), StaminaRates.PerHour(settings, activity, overloaded: true), 3);
    }

    [Theory]
    [InlineData(Activity.Bed, 6)]
    [InlineData(Activity.CampBed, 8)]
    [InlineData(Activity.Captive, 14)]
    public void Each_rest_fills_stamina_in_its_hours(Activity activity, float hours)
    {
        Assert.Equal(100 / hours, StaminaRates.PerHour(new KenZzzSettings(), activity, overloaded: false), 3);
    }

    [Fact]
    public void A_sleeper_in_a_real_bed_is_rested_after_six_hours_and_stops_at_full()
    {
        var (world, system) = NewWorld(clip: Activities.RealBedClip);
        var sleeper = Put(world, held: HeldState.Bed, inWhat: "bed");
        system.Book.Of(LastingOf(world, sleeper)).Stamina = 0;

        Run(world, system, hours: 3);
        Assert.Equal(50, StaminaOf(world, system, sleeper), 0.5f);

        Run(world, system, hours: 4);
        Assert.Equal(100, StaminaOf(world, system, sleeper));
    }

    [Fact]
    public void A_bed_lain_on_the_floor_rests_as_a_camp_bed()
    {
        var (world, system) = NewWorld(clip: "sleeponfloor");
        var sleeper = Put(world, held: HeldState.Bed, inWhat: "bedroll");
        system.Book.Of(LastingOf(world, sleeper)).Stamina = 0;

        Run(world, system, hours: 4);

        Assert.Equal(50, StaminaOf(world, system, sleeper), 0.5f);
        Assert.Equal(Activity.CampBed, system.Book.Find(LastingOf(world, sleeper))!.Activity);
    }

    [Fact]
    public void Stamina_never_drops_below_zero()
    {
        var (world, system) = NewWorld();
        var runner = Put(world, velocity: new Vector3(40, 0, 0));

        Run(world, system, hours: 20);

        Assert.Equal(0, StaminaOf(world, system, runner));
    }

    #endregion

    #region Activities

    [Fact]
    public void Activities_come_from_the_tick_data()
    {
        static string? NoBed(string _) => null;

        Assert.Equal(Activity.Idle, Activities.Of(Cold(), Vector3.Zero, NoBed));
        Assert.Equal(Activity.Walking, Activities.Of(Cold(), new Vector3(0, 0, 15), NoBed));
        Assert.Equal(Activity.Running, Activities.Of(Cold(), new Vector3(0, 0, 25), NoBed));
        Assert.Equal(Activity.Running, Activities.Of(Cold(walkSpeed: 10), new Vector3(0, 0, 15), NoBed));
        Assert.Equal(Activity.Idle, Activities.Of(Cold(), new Vector3(0, -30, 0), NoBed));
        Assert.Equal(Activity.Fighting, Activities.Of(Cold(combat: true), Vector3.Zero, NoBed));
        Assert.Equal(Activity.Labour, Activities.Of(Cold(operating: true), Vector3.Zero, NoBed));
        Assert.Equal(Activity.Captive, Activities.Of(Cold(held: HeldState.Imprisoned), Vector3.Zero, NoBed));
        Assert.Equal(Activity.CampBed, Activities.Of(Cold(held: HeldState.Bed, inWhat: "bed"), Vector3.Zero, NoBed));
    }

    [Fact]
    public void Being_carried_is_idle()
    {
        var carried = Cold();
        carried.CarriedBy = new CharacterId(3, 1);

        Assert.Equal(Activity.Idle, Activities.Of(carried, new Vector3(0, 0, 30), _ => null));
    }

    #endregion

    #region Who tires

    [Fact]
    public void Only_the_players_living_people_tire_by_default()
    {
        var settings = new KenZzzSettings();

        Assert.True(StaminaSystem.Tires(Cold(), settings));
        Assert.False(StaminaSystem.Tires(Cold(player: false), settings));
        Assert.False(StaminaSystem.Tires(Cold(robot: true), settings));
        Assert.False(StaminaSystem.Tires(Cold(animal: true), settings));
    }

    [Fact]
    public void Animals_and_npcs_tire_with_their_settings()
    {
        var settings = new KenZzzSettings { Animals = true, Npcs = true };

        Assert.True(StaminaSystem.Tires(Cold(animal: true), settings));
        Assert.True(StaminaSystem.Tires(Cold(player: false), settings));
        Assert.False(StaminaSystem.Tires(Cold(player: false, robot: true), settings));
    }

    [Fact]
    public void The_npc_opt_in_is_not_on_the_settings_screen()
    {
        var npcs = typeof(KenZzzSettings).GetProperty(nameof(KenZzzSettings.Npcs))!;

        Assert.Null(npcs.GetCustomAttributes(typeof(Meitou.Modding.SettingAttribute), false).FirstOrDefault());
    }

    [Fact]
    public void Npcs_are_not_tracked_and_the_dead_are_forgotten()
    {
        var (world, system) = NewWorld();
        Put(world, player: false);
        var player = Put(world);

        Run(world, system, hours: 1);
        Assert.Equal(1, system.Book.Count);

        world.Characters.Cold(player.Slot)!.Medical!.Kill();
        Run(world, system, hours: 0.01f);
        Assert.Equal(0, system.Book.Count);
    }

    #endregion

    #region Saving

    [Fact]
    public void The_book_saves_loads_and_hashes_the_same()
    {
        var (world, system) = NewWorld();
        Put(world, velocity: new Vector3(10, 0, 0));
        Put(world);
        Run(world, system, hours: 2);

        var loaded = new StaminaSystem(new KenZzzSettings(), meter: null);
        using (var saved = new MemoryStream())
        {
            system.Write(saved);
            loaded.Read(new MemoryStream(saved.ToArray()));
        }

        Assert.Equal(2, loaded.Book.Count);
        Assert.Equal(HashOf(system), HashOf(loaded));
    }

    [Fact]
    public void A_newer_save_layout_starts_everyone_rested()
    {
        var system = new StaminaSystem(new KenZzzSettings(), meter: null);
        system.Book.Of(new LastingId(7)).Stamina = 10;

        using var newer = new MemoryStream();
        using (var w = new BinaryWriter(newer, System.Text.Encoding.UTF8, leaveOpen: true)) w.Write(StaminaBook.SaveVersion + 1);
        system.Read(new MemoryStream(newer.ToArray()));

        Assert.Equal(0, system.Book.Count);
    }

    #endregion

    #region Meter

    [Theory]
    [InlineData(100, "Rested")]
    [InlineData(80, "Rested")]
    [InlineData(41, "Awake")]
    [InlineData(40, "Drowsy")]
    [InlineData(20, "Weary")]
    [InlineData(5, "Spent")]
    [InlineData(0, "Spent")]
    public void The_bar_names_how_the_character_feels(int stamina, string feeling)
    {
        Assert.Equal(feeling, StaminaMeter.Feeling(stamina));
    }

    [Fact]
    public void The_bar_shows_stamina_rounded_up()
    {
        var reading = StaminaMeter.Reading(new Sleeper { Stamina = 72.2f });

        Assert.Equal("73", reading.Value);
        Assert.Equal(0.722f, reading.Green, 3);
        Assert.StartsWith("Awake: stamina 73 of 100.", reading.Tooltip);
    }

    #endregion

    #region Helpers

    /// <summary>
    /// A world and a stamina system whose every bed is lain in with <paramref name="clip"/>.
    /// </summary>
    static (World World, StaminaSystem System) NewWorld(string? clip = null)
    {
        var world = new World(new WorldSettings(), new OpenGroundWalkability((_, _) => 0));
        return (world, new StaminaSystem(new KenZzzSettings(), meter: null, (_, _) => clip));
    }

    /// <summary>
    /// Runs the system's updates for <paramref name="hours"/> game hours (the test world's tick stays at 0, so each call is an update).
    /// </summary>
    static void Run(World world, StaminaSystem system, float hours)
    {
        double perUpdate = StaminaSystem.UpdateTicks * world.TickSeconds / World.SecondsPerGameHour;
        int updates = Math.Max(1, (int)Math.Round(hours / perUpdate));
        for (int k = 0; k < updates; k++) system.SlowWorld(world);
    }

    /// <summary>
    /// A living character in <paramref name="world"/>.
    /// </summary>
    static CharacterId Put(World world, bool player = true, Vector3 velocity = default, HeldState held = HeldState.None, string? inWhat = null)
    {
        var hot = new CharacterHot { Health = 100, Alive = true, Velocity = velocity };
        return world.Characters.Spawn(hot, Cold(player, held: held, inWhat: inWhat), 0);
    }

    /// <summary>
    /// Cold data of a human, the player's unless <paramref name="player"/> is false.
    /// </summary>
    static CharacterCold Cold(bool player = true, bool robot = false, bool animal = false, bool combat = false, bool operating = false,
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
    };

    /// <summary>
    /// The character's lasting id.
    /// </summary>
    static LastingId LastingOf(World world, CharacterId id) => world.LastingIds.GetOrGive(id);

    /// <summary>
    /// The character's stamina.
    /// </summary>
    static float StaminaOf(World world, StaminaSystem system, CharacterId id) => system.Book.Find(LastingOf(world, id))!.Stamina;

    /// <summary>
    /// The system's contribution to a state hash.
    /// </summary>
    static ulong HashOf(StaminaSystem system)
    {
        var hasher = new StateHasher();
        system.Hash(ref hasher);
        return hasher.Value;
    }

    #endregion
}
