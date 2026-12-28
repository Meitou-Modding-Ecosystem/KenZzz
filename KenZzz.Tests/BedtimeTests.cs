using System.Reflection;
using KenZzz.Bedtime;
using KenZzz.Network;
using KenZzz.Stamina;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Game.Ui;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Data.Gameplay.Ai;
using Meitou.Simulation.Locks;
using Meitou.Simulation.Player;
using Meitou.Simulation.Population;
using static KenZzz.Tests.TestWorld;

namespace KenZzz.Tests;

/// <summary>
/// Auto-Sleep (docs/kenzzz.md "Auto-Sleep"): who is sent to bed, who gets up, the bed filter that lets
/// only the mod's own search rent an inn bed, and the option's button, command, publishing and save.
/// </summary>
public sealed class BedtimeTests
{
    #region Sending to bed

    [Fact]
    public void A_weary_idle_player_is_due_for_bed_only_with_the_option()
    {
        var world = NewWorld().World;
        var sleeper = new Sleeper { Stamina = 20 };

        Assert.True(Beds.Due(world, Cold(), sleeper, option: true));
        Assert.False(Beds.Due(world, Cold(), sleeper, option: false));
        Assert.False(Beds.Due(world, Cold(), new Sleeper { Stamina = 21 }, option: true));
        Assert.False(Beds.Due(world, Cold(player: false), sleeper, option: true));
    }

    [Fact]
    public void Sleep_at_night_sends_a_member_below_it_to_bed_only_after_dark()
    {
        var world = NewWorld().World;
        var sleeper = new Sleeper { Stamina = 30 };

        world.Daytime = false;
        Assert.True(Beds.Due(world, Cold(), sleeper, option: true, atNight: 40));
        Assert.False(Beds.Due(world, Cold(), sleeper, option: true, atNight: 30));
        Assert.False(Beds.Due(world, Cold(), sleeper, option: true));
        Assert.False(Beds.Due(world, Cold(), sleeper, option: false, atNight: 40));

        world.Daytime = true;
        Assert.False(Beds.Due(world, Cold(), sleeper, option: true, atNight: 40));
        Assert.True(Beds.Due(world, Cold(), new Sleeper { Stamina = 20 }, option: true, atNight: 40));
    }

    [Fact]
    public void Sleep_by_day_sends_a_member_at_or_below_it_to_bed_in_daytime()
    {
        var world = NewWorld().World;
        world.Daytime = true;

        Assert.True(Beds.Due(world, Cold(), new Sleeper { Stamina = 40 }, option: true, byDay: 40));
        Assert.False(Beds.Due(world, Cold(), new Sleeper { Stamina = 41 }, option: true, byDay: 40));
        Assert.False(Beds.Due(world, Cold(), new Sleeper { Stamina = 20 }, option: true, byDay: 10));
        Assert.False(Beds.Due(world, Cold(), new Sleeper { Stamina = 40 }, option: false, byDay: 40));
    }

    [Fact]
    public void At_sleep_by_day_zero_people_stay_up_until_dark()
    {
        var world = NewWorld().World;
        var sleeper = new Sleeper { Stamina = 5 };

        world.Daytime = true;
        Assert.False(Beds.Due(world, Cold(), sleeper, option: true, byDay: 0));
        Assert.False(Beds.Due(world, Cold(), new Sleeper { Stamina = 0 }, option: true, byDay: 0));

        world.Daytime = false;
        Assert.True(Beds.Due(world, Cold(), sleeper, option: true, byDay: 0));
    }

    [Fact]
    public void After_dark_the_line_is_never_below_weary_or_sleep_by_day()
    {
        var world = NewWorld().World;
        world.Daytime = false;

        Assert.True(Beds.Due(world, Cold(), new Sleeper { Stamina = 20 }, option: true, byDay: 10));
        Assert.True(Beds.Due(world, Cold(), new Sleeper { Stamina = 50 }, option: true, byDay: 50));
        Assert.False(Beds.Due(world, Cold(), new Sleeper { Stamina = 51 }, option: true, atNight: 51, byDay: 50));
        Assert.True(Beds.Due(world, Cold(), new Sleeper { Stamina = 51 }, option: true, atNight: 60, byDay: 50));
    }

    [Fact]
    public void Sleep_by_day_defaults_to_weary()
    {
        Assert.Equal(Beds.SendAt, new KenZzzSettings().SleepByDay);
        Assert.Equal(20, Beds.SendAt);
    }

    [Fact]
    public void Sleep_at_night_is_off_by_default()
    {
        Assert.Equal(0, new KenZzzSettings().SleepAtNight);
    }

    [Fact]
    public void A_busy_or_held_member_is_left_alone()
    {
        var world = NewWorld().World;
        var sleeper = new Sleeper { Stamina = 10 };

        Assert.False(Beds.Due(world, Cold(combat: true), sleeper, option: true));
        Assert.False(Beds.Due(world, Cold(held: HeldState.Bed, inWhat: "bed"), sleeper, option: true));
        Assert.False(Beds.Due(world, Cold(held: HeldState.Imprisoned), sleeper, option: true));

        var carried = Cold();
        carried.CarriedBy = new CharacterId(4, 1);
        Assert.False(Beds.Due(world, carried, sleeper, option: true));
    }

    [Fact]
    public void A_member_sent_to_bed_is_not_sent_again_within_an_hour()
    {
        var world = NewWorld().World;
        var sleeper = new Sleeper { Stamina = 10, SentAt = 5 };

        world.GameHours = 5.5;
        Assert.False(Beds.Due(world, Cold(), sleeper, option: true));

        world.GameHours = 6;
        Assert.True(Beds.Due(world, Cold(), sleeper, option: true));
    }

    [Fact]
    public void With_no_bed_nobody_is_ordered_and_the_try_is_remembered()
    {
        var (world, _) = NewWorld();
        var who = Put(world);
        var sleeper = new Sleeper { Stamina = 10 };
        world.GameHours = 3;

        Assert.False(new Beds(new KenZzzSettings(), relations: null).Send(world, who.Slot, sleeper));
        Assert.Equal(3, sleeper.SentAt);
        Assert.Empty(world.Characters.Cold(who.Slot)!.OrderQueue);
    }

    #endregion

    #region Bed filter

    [Fact]
    public void The_filter_keeps_the_games_answer_outside_the_mods_own_search()
    {
        var (world, system) = NewWorld(settings: new KenZzzSettings { PayForBeds = true });
        var sleeper = new CharacterId(1, 1);

        Assert.True(system.Allows(world, new BedAsk(0, sleeper, "bed", "house", 2, Allowed: true)));
        Assert.False(system.Allows(world, new BedAsk(0, sleeper, "bed", "house", 2, Allowed: false)));
    }

    [Fact]
    public void A_clans_own_paid_rent_lets_it_take_the_bed_without_money()
    {
        var world = NewWorld().World;
        AddClan(world, RentingClan);
        var beds = new BedSystem(PopulationData.Create(new Meitou.Data.GameDatabase(), []));
        beds.SetRentPaid("inn-bed", RentingClan, world.GameHours);

        Assert.True(Beds.Affords(world, beds, "inn-bed", RentingClan, cost: 10));
        Assert.False(Beds.Affords(world, beds, "other-bed", RentingClan, cost: 10));
    }

    [Fact]
    public void Rent_another_faction_paid_does_not_let_a_broke_clan_take_the_bed()
    {
        var world = NewWorld().World;
        AddClan(world, RentingClan);
        world.Player.Money = 1000;
        var beds = new BedSystem(PopulationData.Create(new Meitou.Data.GameDatabase(), []));
        beds.SetRentPaid("inn-bed", Host, world.GameHours);

        Assert.True(Beds.Affords(world, beds, "inn-bed", Host, cost: 10));
        Assert.False(Beds.Affords(world, beds, "inn-bed", RentingClan, cost: 10));
    }

    /// <summary>
    /// A clan's faction in the rent tests.
    /// </summary>
    const int RentingClan = 5;

    #endregion

    #region Getting up

    [Fact]
    public void A_healed_player_at_full_stamina_in_bed_is_rested()
    {
        var full = new Sleeper { Stamina = StaminaRates.Full };

        Assert.True(Beds.Rested(Cold(held: HeldState.Bed, inWhat: "bed"), full));
        Assert.False(Beds.Rested(Cold(held: HeldState.Bed, inWhat: "bed"), new Sleeper { Stamina = 99.5f }));
        Assert.False(Beds.Rested(Cold(), full));
        Assert.False(Beds.Rested(Cold(player: false, held: HeldState.Bed, inWhat: "bed"), full));
    }

    [Fact]
    public void A_crushed_limb_does_not_keep_a_rested_member_in_bed()
    {
        var full = new Sleeper { Stamina = StaminaRates.Full };
        var crippled = Cold(held: HeldState.Bed, inWhat: "bed");
        crippled.Medical = Body(arm: LimbState.Crushed, armFlesh: -80);

        Assert.True(Beds.Rested(crippled, full));
    }

    [Fact]
    public void A_limb_still_healing_keeps_a_member_in_bed()
    {
        var full = new Sleeper { Stamina = StaminaRates.Full };
        var hurt = Cold(held: HeldState.Bed, inWhat: "bed");
        hurt.Medical = Body(arm: LimbState.Original, armFlesh: 40);

        Assert.False(Beds.Rested(hurt, full));
    }

    [Fact]
    public void A_member_missing_a_leg_is_not_sent_to_bed()
    {
        var world = NewWorld().World;
        world.Daytime = false;
        var sleeper = new Sleeper { Stamina = 10 };
        var crushed = Cold();
        crushed.Medical = Body(leg: LimbState.Crushed);
        var cut = Cold();
        cut.Medical = Body(leg: LimbState.Stump);
        var lostArm = Cold();
        lostArm.Medical = Body(arm: LimbState.Crushed, armFlesh: -80);

        Assert.False(Beds.Due(world, crushed, sleeper, option: true));
        Assert.False(Beds.Due(world, cut, sleeper, option: true));
        Assert.True(Beds.Due(world, lostArm, sleeper, option: true));
    }

    /// <summary>
    /// A body of one arm and one leg at full health but for the limb states and the arm's flesh given.
    /// </summary>
    static MedicalState Body(LimbState arm = LimbState.Original, float armFlesh = 100, LimbState leg = LimbState.Original)
    {
        var armPart = new HealthPart(new BodyPartTemplate { StringId = "arm", Type = BodyPartType.Arm, CollapsePart = 4 }, 10, 100)
        {
            Flesh = armFlesh,
            Limb = arm,
        };
        var legPart = new HealthPart(new BodyPartTemplate { StringId = "leg", Type = BodyPartType.Leg, CollapsePart = 0x10 }, 10, 100)
        {
            Limb = leg,
        };
        legPart.Flesh = legPart.MaxHp;
        return new MedicalState([armPart, legPart]);
    }

    [Fact]
    public void Only_a_member_Auto_Sleep_put_to_bed_gets_up_and_only_with_it_on()
    {
        var inBed = Cold(held: HeldState.Bed, inWhat: "bed");
        var auto = new Sleeper { Stamina = StaminaRates.Full, AutoBed = "bed" };
        var ordered = new Sleeper { Stamina = StaminaRates.Full };

        Assert.True(Beds.WakesOnItsOwn(inBed, auto, option: true));
        Assert.False(Beds.WakesOnItsOwn(inBed, auto, option: false));
        Assert.False(Beds.WakesOnItsOwn(inBed, ordered, option: true));
    }

    [Fact]
    public void The_bed_is_kept_on_the_way_and_in_bed_and_forgotten_after()
    {
        var sleeper = new Sleeper { AutoBed = "bed" };

        var walking = Cold();
        Queue(walking, TaskType.UseBed, "bed");
        Beds.Track(walking, sleeper);
        Assert.Equal("bed", sleeper.AutoBed);

        Beds.Track(Cold(held: HeldState.Bed, inWhat: "bed"), sleeper);
        Assert.Equal("bed", sleeper.AutoBed);

        Beds.Track(Cold(), sleeper);
        Assert.Null(sleeper.AutoBed);
    }

    [Fact]
    public void A_players_order_replacing_the_trip_makes_the_bed_the_players()
    {
        var sleeper = new Sleeper { AutoBed = "bed" };
        var redirected = Cold();
        Queue(redirected, TaskType.UseBed, "other bed");

        Beds.Track(redirected, sleeper);

        Assert.Null(sleeper.AutoBed);
    }

    [Fact]
    public void The_system_forgets_the_bed_of_a_member_that_got_up()
    {
        var (world, system) = NewWorld();
        var up = Put(world);
        var lying = Put(world, held: HeldState.Bed, inWhat: "bed");
        system.Book.Of(LastingOf(world, up)).AutoBed = "bed";
        system.Book.Of(LastingOf(world, lying)).AutoBed = "bed";

        system.SlowWorld(world);

        Assert.Null(system.Book.Find(LastingOf(world, up))!.AutoBed);
        Assert.Equal("bed", system.Book.Find(LastingOf(world, lying))!.AutoBed);
    }

    [Fact]
    public void Layout_7_keeps_the_Auto_Sleep_bed()
    {
        var book = new StaminaBook();
        book.Of(new LastingId(5)).AutoBed = "inn bed";
        book.Of(new LastingId(6));

        var loaded = new StaminaBook();
        using (var saved = new MemoryStream())
        {
            book.Write(saved);
            loaded.Read(new MemoryStream(saved.ToArray()));
        }

        Assert.Equal("inn bed", loaded.Find(new LastingId(5))!.AutoBed);
        Assert.Null(loaded.Find(new LastingId(6))!.AutoBed);
    }

    /// <summary>
    /// Puts a player's order to <paramref name="site"/> at the front of the character's queue (the queue's adder is the engine's own).
    /// </summary>
    static void Queue(CharacterCold cold, TaskType row, string site)
    {
        var add = typeof(OrderQueue).GetMethod("Add", BindingFlags.NonPublic | BindingFlags.Instance)!;
        add.Invoke(cold.OrderQueue, [new OrderEntry(row, new NoOwner()) { Site = site }]);
    }

    /// <summary>
    /// An order owner that runs nothing: the tests only read the queue.
    /// </summary>
    sealed class NoOwner : IOrderOwner
    {
        /// <summary>
        /// Never runs.
        /// </summary>
        public OrderCheck CanRun(World world, int slot, OrderEntry order) => OrderCheck.Gone;

        /// <summary>
        /// Starts nothing.
        /// </summary>
        public void Start(World world, int slot, OrderEntry order)
        {
        }
    }

    #endregion

    #region The option

    [Fact]
    public void The_option_is_on_in_a_game_that_saved_none()
    {
        Assert.True(new StaminaSystem(new KenZzzSettings(), meter: null).Book.SleepsWhenTired(Host));
        Assert.True(KenZzzView.Empty.SleepsWhenTired(Host));

        var book = new StaminaBook();
        using var layout2 = new MemoryStream();
        using (var w = new BinaryWriter(layout2, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            w.Write(2);
            w.Write(0);
        }

        book.SetSleepWhenTired(Host, false);
        book.Read(new MemoryStream(layout2.ToArray()));

        Assert.True(book.SleepsWhenTired(Host));
    }

    [Fact]
    public void A_layout_7_option_holds_for_every_faction()
    {
        using var layout7 = new MemoryStream();
        using (var w = new BinaryWriter(layout7, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            w.Write(7);
            w.Write(0);
            w.Write(false);
        }

        var book = new StaminaBook();
        book.Read(new MemoryStream(layout7.ToArray()));

        Assert.False(book.SleepsWhenTired(Host));
        Assert.False(book.SleepsWhenTired(5));
    }

    [Fact]
    public void Each_factions_option_is_saved()
    {
        var saved = new StaminaBook();
        saved.SetSleepWhenTired(Host, false);
        saved.SetSleepWhenTired(5, true);
        var loaded = new StaminaBook();
        using (var stream = new MemoryStream())
        {
            saved.Write(stream);
            loaded.Read(new MemoryStream(stream.ToArray()));
        }

        Assert.False(loaded.SleepsWhenTired(Host));
        Assert.True(loaded.SleepsWhenTired(5));
        Assert.True(loaded.SleepsWhenTired(7));
    }

    [Fact]
    public void The_command_sets_the_senders_factions_option_and_publishes_it()
    {
        var (world, system) = NewWorld();

        system.Inputs(world, [new SleepWhenTiredCommand(false) { Tick = 0 }]);
        Assert.False(system.Book.SleepsWhenTired(Host));
        Assert.False(View(world, system).SleepsWhenTired(Host));

        system.Inputs(world, [new SleepWhenTiredCommand(true) { Tick = 1 }]);

        Assert.True(system.Book.SleepsWhenTired(Host));
        Assert.True(View(world, system).SleepsWhenTired(Host));
    }

    [Fact]
    public void A_clans_press_leaves_the_hosts_option_alone()
    {
        var (world, system) = NewWorld();
        int seat = AddClan(world, 5);

        system.Inputs(world, [new SleepWhenTiredCommand(false) { Tick = 0, Seat = seat }]);

        Assert.False(system.Book.SleepsWhenTired(5));
        Assert.True(system.Book.SleepsWhenTired(Host));
    }

    [Fact]
    public void A_press_from_a_seat_not_at_the_world_changes_nothing()
    {
        var (world, system) = NewWorld();

        system.Inputs(world, [new SleepWhenTiredCommand(false) { Tick = 0, Seat = 9 }]);

        Assert.True(system.Book.SleepsWhenTired(Host));
        Assert.Empty(system.Book.Options);
    }

    [Fact]
    public void A_clan_with_auto_sleep_off_is_not_sent_to_bed_while_the_hosts_people_are()
    {
        var (world, system) = NewWorld();
        int seat = AddClan(world, 5);
        system.Inputs(world, [new SleepWhenTiredCommand(false) { Tick = 0, Seat = seat }]);
        var clansman = Cold();
        clansman.Faction = 5;
        var sleeper = new Sleeper { Stamina = 10 };

        Assert.False(Beds.Due(world, clansman, sleeper, system.Book.SleepsWhenTired(clansman.Faction)));
        Assert.True(Beds.Due(world, Cold(), sleeper, system.Book.SleepsWhenTired(Host)));
    }

    [Fact]
    public void The_option_is_saved_and_published_after_a_load()
    {
        var saved = new StaminaSystem(new KenZzzSettings(), meter: null);
        saved.Book.SetSleepWhenTired(Host, false);
        var (world, loaded) = NewWorld();

        using (var stream = new MemoryStream())
        {
            saved.Write(stream);
            loaded.Read(new MemoryStream(stream.ToArray()));
        }

        Assert.False(loaded.Book.SleepsWhenTired(Host));
        Assert.False(View(world, loaded).SleepsWhenTired(Host));
        Assert.Equal(HashOf(saved), HashOf(loaded));
    }

    [Fact]
    public void The_button_shows_the_viewers_factions_option_and_asks_for_the_other()
    {
        var view = new KenZzzView { Options = new Dictionary<int, bool> { [5] = false } };
        var queued = new List<SimCommand>();
        var snapshot = new WorldSnapshot(0, []) { Extras = [view], Viewer = new SeatView { SeatId = 1, Faction = 5 } };
        var context = new UiSquadAiContext(snapshot, () => 12, queued.Add);

        var option = Assert.Single(new SleepOptionUi().Options(context));
        option.Press();

        Assert.Equal((SleepOptionUi.Caption, false), (option.Caption, option.Ticked));
        var command = Assert.IsType<SleepWhenTiredCommand>(Assert.Single(queued));
        Assert.Equal((true, 12L), (command.On, command.Tick));
    }

    [Fact]
    public void Without_a_view_the_button_shows_the_default()
    {
        var context = new UiSquadAiContext(new WorldSnapshot(0, []), () => 0, _ => { });

        Assert.True(Assert.Single(new SleepOptionUi().Options(context)).Ticked);
    }

    /// <summary>
    /// The view the system publishes now.
    /// </summary>
    static KenZzzView View(World world, StaminaSystem system) => Assert.IsType<KenZzzView>(system.Publish(world));

    #endregion
}
