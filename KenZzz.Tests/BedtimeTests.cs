using KenZzz.Bedtime;
using KenZzz.Stamina;
using Meitou.Game.Ui;
using Meitou.Simulation;
using Meitou.Simulation.Locks;
using static KenZzz.Tests.TestWorld;

namespace KenZzz.Tests;

/// <summary>
/// Sleep when tired and getting up (docs/kenzzz.md "Sleep when tired", "Getting up"): who is sent to bed, who gets up, the bed filter that lets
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

    #endregion

    #region Getting up

    [Fact]
    public void A_healed_player_at_full_stamina_in_bed_gets_up()
    {
        var full = new Sleeper { Stamina = StaminaRates.Full };

        Assert.True(Beds.Rested(Cold(held: HeldState.Bed, inWhat: "bed"), full));
        Assert.False(Beds.Rested(Cold(held: HeldState.Bed, inWhat: "bed"), new Sleeper { Stamina = 99.5f }));
        Assert.False(Beds.Rested(Cold(), full));
        Assert.False(Beds.Rested(Cold(player: false, held: HeldState.Bed, inWhat: "bed"), full));
    }

    #endregion

    #region The option

    [Fact]
    public void The_option_is_on_in_a_game_that_saved_none()
    {
        Assert.True(new StaminaSystem(new KenZzzSettings(), meter: null).Book.SleepWhenTired);
        Assert.True(new SleepWhenTiredView().On);

        var book = new StaminaBook();
        using var layout2 = new MemoryStream();
        using (var w = new BinaryWriter(layout2, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            w.Write(2);
            w.Write(0);
        }

        book.SleepWhenTired = false;
        book.Read(new MemoryStream(layout2.ToArray()));

        Assert.True(book.SleepWhenTired);
    }

    [Fact]
    public void A_saved_off_stays_off()
    {
        var saved = new StaminaBook { SleepWhenTired = false };
        var loaded = new StaminaBook();
        using (var stream = new MemoryStream())
        {
            saved.Write(stream);
            loaded.Read(new MemoryStream(stream.ToArray()));
        }

        Assert.False(loaded.SleepWhenTired);
    }

    [Fact]
    public void The_command_turns_the_option_on_and_publishes_it()
    {
        var view = new SleepWhenTiredView();
        var system = new StaminaSystem(new KenZzzSettings(), meter: null, view: view);
        var world = NewWorld().World;

        system.Inputs(world, [new SleepWhenTiredCommand(false) { Tick = 0 }]);
        Assert.False(system.Book.SleepWhenTired);
        Assert.False(view.On);

        system.Inputs(world, [new SleepWhenTiredCommand(true) { Tick = 1 }]);

        Assert.True(system.Book.SleepWhenTired);
        Assert.True(view.On);
    }

    [Fact]
    public void The_option_is_saved_and_published_after_a_load()
    {
        var saved = new StaminaSystem(new KenZzzSettings(), meter: null);
        saved.Book.SleepWhenTired = true;
        var view = new SleepWhenTiredView();
        var loaded = new StaminaSystem(new KenZzzSettings(), meter: null, view: view);

        using (var stream = new MemoryStream())
        {
            saved.Write(stream);
            loaded.Read(new MemoryStream(stream.ToArray()));
        }

        Assert.True(loaded.Book.SleepWhenTired);
        Assert.True(view.On);
        Assert.Equal(HashOf(saved), HashOf(loaded));
    }

    [Fact]
    public void The_button_shows_the_published_value_and_asks_for_the_other()
    {
        var view = new SleepWhenTiredView();
        view.Publish(true);
        var queued = new List<SimCommand>();
        var context = new UiSquadAiContext(new WorldSnapshot(0, []), () => 12, queued.Add);

        var option = Assert.Single(new SleepOptionUi(view).Options(context));
        option.Press();

        Assert.Equal((SleepOptionUi.Caption, true), (option.Caption, option.Ticked));
        var command = Assert.IsType<SleepWhenTiredCommand>(Assert.Single(queued));
        Assert.Equal((false, 12L), (command.On, command.Tick));
    }

    #endregion
}
