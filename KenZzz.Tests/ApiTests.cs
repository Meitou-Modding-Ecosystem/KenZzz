using System.Numerics;
using System.Reflection;
using KenZzz.Stamina;
using Meitou.Simulation;
using static KenZzz.Tests.TestWorld;

namespace KenZzz.Tests;

/// <summary>
/// The readings other mods take by reflection (docs/kenzzz.md "For other mods"): stamina, whether Auto-Sleep wants a member in bed, whether it
/// sent one there, and the static API's shape they look up.
/// </summary>
public sealed class ApiTests
{
    [Fact]
    public void Stamina_reads_a_tracked_character_and_nothing_for_one_not_tracked()
    {
        var (world, system) = NewWorld();
        var walker = Put(world, velocity: new Vector3(10, 0, 0));
        var stranger = Put(world, player: false);

        Run(world, system, hours: 17.5f);

        Assert.Equal(50, system.StaminaOf(world, walker)!.Value, 0.5f);
        Assert.Null(system.StaminaOf(world, stranger));
        Assert.Null(system.StaminaOf(world, CharacterId.None));
    }

    [Fact]
    public void Wants_in_bed_follows_sleep_by_day_sleep_at_night_and_the_option()
    {
        var (world, system) = NewWorld(settings: new KenZzzSettings { SleepByDay = 30, SleepAtNight = 60 });
        var member = Put(world);
        Run(world, system, hours: 0);
        system.Book.Find(LastingOf(world, member))!.Stamina = 50;

        world.Daytime = true;
        Assert.False(system.WantsInBed(world, member));

        world.Daytime = false;
        Assert.True(system.WantsInBed(world, member));

        system.Book.SetSleepWhenTired(Host, false);
        Assert.False(system.WantsInBed(world, member));

        system.Book.SetSleepWhenTired(Host, true);
        world.Daytime = true;
        system.Book.Find(LastingOf(world, member))!.Stamina = 30;
        Assert.True(system.WantsInBed(world, member));
    }

    [Fact]
    public void Sent_to_bed_is_the_bed_auto_sleep_sent_the_member_to()
    {
        var (world, system) = NewWorld();
        var member = Put(world);
        Run(world, system, hours: 0);
        var sleeper = system.Book.Find(LastingOf(world, member))!;

        Assert.False(system.SentToBed(world, member));

        sleeper.AutoBed = "bed-1";
        Assert.True(system.SentToBed(world, member));
    }

    [Fact]
    public void The_static_api_answers_nothing_in_a_world_without_kenzzz()
    {
        var (world, _) = NewWorld();
        var member = Put(world);

        Assert.Null(KenZzzApi.Stamina(world, member));
        Assert.False(KenZzzApi.WantsInBed(world, member));
        Assert.False(KenZzzApi.SentToBed(world, member));
    }

    [Theory]
    [InlineData(nameof(KenZzzApi.Stamina), typeof(float?))]
    [InlineData(nameof(KenZzzApi.WantsInBed), typeof(bool))]
    [InlineData(nameof(KenZzzApi.SentToBed), typeof(bool))]
    public void Other_mods_find_each_reading_by_name_and_shape(string name, Type returns)
    {
        var type = typeof(KenZzzApi).Assembly.GetType("KenZzz.KenZzzApi");
        var method = type?.GetMethod(name, BindingFlags.Public | BindingFlags.Static, [typeof(World), typeof(CharacterId)]);

        Assert.NotNull(method);
        Assert.Equal(returns, method.ReturnType);
    }
}
