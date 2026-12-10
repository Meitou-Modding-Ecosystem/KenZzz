using System.Numerics;
using KenZzz.Stamina;
using Meitou.Simulation.Locks;
using static KenZzz.Tests.TestWorld;

namespace KenZzz.Tests;

/// <summary>
/// Sleeping in shifts (docs/kenzzz.md "Sleeping in shifts"): after midnight, a character at 80 stamina or more that lay in a bed or bedroll
/// within 6 game hours keeps watch: until sunrise it drains at half its rate and never drops below 80.
/// </summary>
public sealed class ShiftSleepTests
{
    [Fact]
    public void A_rested_watch_after_midnight_drains_at_half()
    {
        var (world, system) = NewWorld();
        var watch = Put(world, velocity: new Vector3(10, 0, 0));
        var other = Put(world, velocity: new Vector3(10, 0, 0));
        world.GameHours = 24 + 1;
        system.Book.Of(LastingOf(world, watch)).LastBedded = 24 - 2;

        Run(world, system, hours: 1);

        float spentWatch = 100 - StaminaOf(world, system, watch), spentOther = 100 - StaminaOf(world, system, other);
        Assert.Equal(0.5f, spentWatch / spentOther, 2);
    }

    [Fact]
    public void A_watch_holds_at_80_until_sunrise()
    {
        var (world, system) = NewWorld();
        var watch = Put(world, velocity: new Vector3(10, 0, 0));
        world.GameHours = 24 + 1;
        var sleeper = system.Book.Of(LastingOf(world, watch));
        sleeper.Stamina = 82;
        sleeper.LastBedded = 24 - 2;

        Run(world, system, hours: 8);

        Assert.Equal(ShiftSleep.FromStamina, StaminaOf(world, system, watch));
        Assert.True(sleeper.OnWatch);

        world.Daytime = true;
        Run(world, system, hours: 1);

        Assert.False(sleeper.OnWatch);
        Assert.True(StaminaOf(world, system, watch) < ShiftSleep.FromStamina);
    }

    [Fact]
    public void Each_condition_is_needed_to_start()
    {
        var (world, _) = NewWorld();
        var settings = new KenZzzSettings();

        world.GameHours = 25;
        Assert.True(Watches(world, new Sleeper { Stamina = 85, LastBedded = 22 }, settings));

        Assert.False(Watches(world, new Sleeper { Stamina = 79, LastBedded = 22 }, settings));
        Assert.False(Watches(world, new Sleeper { Stamina = 85, LastBedded = 18.5 }, settings));
        Assert.False(Watches(world, new Sleeper { Stamina = 85 }, settings));
        Assert.False(Watches(world, new Sleeper { Stamina = 85, LastBedded = 22 }, new KenZzzSettings { ShiftSleep = false }));

        world.Daytime = true;
        Assert.False(Watches(world, new Sleeper { Stamina = 85, LastBedded = 22 }, settings));

        world.Daytime = false;
        world.GameHours = 23.5;
        Assert.False(Watches(world, new Sleeper { Stamina = 85, LastBedded = 22 }, settings));
    }

    [Fact]
    public void A_watch_outlasts_the_6_hours_but_not_the_setting()
    {
        var (world, _) = NewWorld();
        var settings = new KenZzzSettings();
        var sleeper = new Sleeper { Stamina = 85, LastBedded = 22 };
        world.GameHours = 25;
        Assert.True(ShiftSleep.Track(world, sleeper, settings));

        world.GameHours = 24 + 10;
        Assert.True(ShiftSleep.Track(world, sleeper, settings));

        settings.ShiftSleep = false;
        Assert.False(ShiftSleep.Track(world, sleeper, settings));
        settings.ShiftSleep = true;
        Assert.False(ShiftSleep.Track(world, sleeper, settings));
    }

    /// <summary>
    /// Whether a fresh sleeper goes on watch now.
    /// </summary>
    static bool Watches(Meitou.Simulation.World world, Sleeper sleeper, KenZzzSettings settings) => ShiftSleep.Track(world, sleeper, settings);

    [Fact]
    public void A_bed_or_bedroll_counts_but_a_cage_does_not()
    {
        var (world, system) = NewWorld(clip: "sleeponfloor");
        var bedroll = Put(world, held: HeldState.Bed, inWhat: "bedroll");
        var caged = Put(world, held: HeldState.Imprisoned);
        world.GameHours = 30;

        system.SlowWorld(world);

        Assert.Equal(30, system.Book.Find(LastingOf(world, bedroll))!.LastBedded);
        Assert.Equal(double.NegativeInfinity, system.Book.Find(LastingOf(world, caged))!.LastBedded);
    }

    [Fact]
    public void Layout_6_keeps_the_last_bed_and_the_watch()
    {
        var book = new StaminaBook();
        book.Of(new Meitou.Simulation.LastingId(3)).LastBedded = 12.25;
        book.Of(new Meitou.Simulation.LastingId(3)).OnWatch = true;

        var loaded = new StaminaBook();
        using (var saved = new MemoryStream())
        {
            book.Write(saved);
            loaded.Read(new MemoryStream(saved.ToArray()));
        }

        Assert.Equal(12.25, loaded.Find(new Meitou.Simulation.LastingId(3))!.LastBedded);
        Assert.True(loaded.Find(new Meitou.Simulation.LastingId(3))!.OnWatch);
    }

    [Fact]
    public void A_watch_changes_the_hash()
    {
        var book = new StaminaBook();
        book.Of(new Meitou.Simulation.LastingId(3));
        var before = new Meitou.Simulation.StateHasher();
        book.Hash(ref before);

        book.Of(new Meitou.Simulation.LastingId(3)).OnWatch = true;
        var after = new Meitou.Simulation.StateHasher();
        book.Hash(ref after);

        Assert.NotEqual(before.Value, after.Value);
    }
}
