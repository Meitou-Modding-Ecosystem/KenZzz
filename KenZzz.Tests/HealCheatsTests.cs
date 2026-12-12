using System.Numerics;
using KenZzz.Stamina;
using Meitou.Simulation;
using static KenZzz.Tests.TestWorld;

namespace KenZzz.Tests;

/// <summary>
/// The debug heals restore stamina (docs/kenzzz.md "Heal cheats").
/// </summary>
public sealed class HealCheatsTests
{
    [Fact]
    public void Auto_heal_keeps_player_characters_full()
    {
        var (world, system) = NewWorld();
        var walker = Put(world, velocity: new Vector3(10, 0, 0));
        world.Player.AutoHeal = true;

        Run(world, system, hours: 5);

        Assert.Equal(StaminaRates.Full, StaminaOf(world, system, walker));

        world.Player.AutoHeal = false;
        Run(world, system, hours: 1);

        Assert.True(StaminaOf(world, system, walker) < StaminaRates.Full);
    }

    [Fact]
    public void A_one_off_heal_fills_the_healed_only()
    {
        var (world, system) = NewWorld();
        var healed = Put(world);
        var other = Put(world);
        system.SlowWorld(world);
        system.Book.Of(LastingOf(world, healed)).Stamina = 10;
        system.Book.Of(LastingOf(world, other)).Stamina = 10;

        system.Inputs(world, [new DebugHeal([healed]) { Tick = world.Tick }]);

        Assert.Equal(StaminaRates.Full, system.Book.Find(LastingOf(world, healed))!.Stamina);
        Assert.Equal(10, system.Book.Find(LastingOf(world, other))!.Stamina);
    }
}
