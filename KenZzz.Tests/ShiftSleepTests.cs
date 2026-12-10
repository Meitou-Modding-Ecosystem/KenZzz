using System.Numerics;
using KenZzz.Stamina;
using Meitou.Simulation.Locks;
using static KenZzz.Tests.TestWorld;

namespace KenZzz.Tests;

/// <summary>
/// Sleeping in shifts (docs/kenzzz.md "Sleeping in shifts"): after midnight and before sunrise, a character at 80 stamina or more that lay in a
/// bed or bedroll within 6 game hours drains at half its rate.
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
    public void Each_condition_is_needed()
    {
        var (world, _) = NewWorld();
        var settings = new KenZzzSettings();
        var sleeper = new Sleeper { Stamina = 85, LastBedded = 22 };

        world.GameHours = 25;
        Assert.True(ShiftSleep.Holds(world, sleeper, settings));

        Assert.False(ShiftSleep.Holds(world, new Sleeper { Stamina = 79, LastBedded = 22 }, settings));
        Assert.False(ShiftSleep.Holds(world, new Sleeper { Stamina = 85, LastBedded = 18.5 }, settings));
        Assert.False(ShiftSleep.Holds(world, new Sleeper { Stamina = 85 }, settings));
        Assert.False(ShiftSleep.Holds(world, sleeper, new KenZzzSettings { ShiftSleep = false }));

        world.Daytime = true;
        Assert.False(ShiftSleep.Holds(world, sleeper, settings));

        world.Daytime = false;
        world.GameHours = 23.5;
        Assert.False(ShiftSleep.Holds(world, new Sleeper { Stamina = 85, LastBedded = 22 }, settings));
    }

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
    public void Layout_5_keeps_the_last_bed()
    {
        var book = new StaminaBook();
        book.Of(new Meitou.Simulation.LastingId(3)).LastBedded = 12.25;

        var loaded = new StaminaBook();
        using (var saved = new MemoryStream())
        {
            book.Write(saved);
            loaded.Read(new MemoryStream(saved.ToArray()));
        }

        Assert.Equal(12.25, loaded.Find(new Meitou.Simulation.LastingId(3))!.LastBedded);
    }
}
