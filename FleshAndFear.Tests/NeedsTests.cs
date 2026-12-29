using FleshAndFear.Effects;
using FleshAndFear.Needs;
using Meitou.Simulation;

namespace FleshAndFear.Tests;

public sealed class NeedsTests
{
    static Person PersonOf(World world, NeedsSystem system, CharacterId id) => system.Book.Of(world.LastingIds.GetOrGive(id));

    [Fact]
    public void Water_lasts_sixty_hours_at_the_normal_pace()
    {
        var (world, system) = TestWorld.New();
        var id = TestWorld.Put(world);

        TestWorld.Run(world, system, 30);

        Assert.Equal(50, PersonOf(world, system, id).Water, 0.5f);
    }

    [Theory]
    [InlineData(Exertion.Light, 0, false, 1)]
    [InlineData(Exertion.Running, 0, false, 1.5)]
    [InlineData(Exertion.Fighting, 0, false, 2)]
    [InlineData(Exertion.Light, 100, false, 2)]
    [InlineData(Exertion.Light, -100, false, 1)]
    [InlineData(Exertion.Light, 0, true, 1.3)]
    public void Effort_heat_and_bleeding_cost_water(Exertion exertion, float heat, bool bleeding, float times) =>
        Assert.Equal(times, Rates.WaterUse(exertion, heat, bleeding), 3);

    [Theory]
    [InlineData(Pace.Light, false)]
    [InlineData(Pace.Normal, true)]
    [InlineData(Pace.Brutal, true)]
    public void Thirst_knocks_down_at_every_pace_and_kills_on_Normal_and_Brutal(Pace pace, bool dies)
    {
        var (world, system) = TestWorld.New(TestWorld.AllOn(pace));
        var id = TestWorld.Put(world);
        PersonOf(world, system, id).Water = 0;

        TestWorld.Run(world, system, 1);
        Assert.True(TestWorld.MedicalOf(world, id).Unconscious);
        Assert.False(TestWorld.MedicalOf(world, id).Dead);

        TestWorld.Run(world, system, 30);
        Assert.Equal(dies, TestWorld.MedicalOf(world, id).Dead);
    }

    [Fact]
    public void Water_in_time_saves_a_life()
    {
        var (world, system) = TestWorld.New();
        var id = TestWorld.Put(world);
        var person = PersonOf(world, system, id);
        person.Water = 0;
        TestWorld.Run(world, system, 11);

        person.Water = 50;
        TestWorld.Run(world, system, 11);

        Assert.False(TestWorld.MedicalOf(world, id).Dead);
        Assert.Equal(0, person.DryHours);
    }

    [Theory]
    [InlineData(-100)]
    [InlineData(100)]
    public void A_body_kept_at_an_extreme_dies(float around)
    {
        var person = new Person();
        for (int hour = 0; hour < 40; hour++) Rates.Pass(person, TestWorld.AllOn(), 1, Exertion.Light, false, around);

        Assert.True(Rates.Down(person));
        Assert.True(Rates.Fatal(person));
    }

    [Fact]
    public void Heat_and_stress_go_back_to_well()
    {
        var (world, system) = TestWorld.New();
        var id = TestWorld.Put(world);
        var person = PersonOf(world, system, id);
        (person.Heat, person.Stress) = (-80, 80);

        TestWorld.Run(world, system, 17);

        Assert.Equal(0, person.Heat, 0.1f);
        Assert.Equal(0, person.Stress);
    }

    [Fact]
    public void Effects_follow_the_needs_and_come_off()
    {
        var (world, system) = TestWorld.New();
        var id = TestWorld.Put(world);
        var person = PersonOf(world, system, id);

        (person.Water, person.Heat, person.Stress) = (20, -80, 95);
        system.SlowWorld(world);
        Assert.Equal(1, NeedEffects.Thirsty.On(world, id)?.Stacks);
        Assert.Equal(2, NeedEffects.Cold.On(world, id)?.Stacks);
        Assert.Equal(2, NeedEffects.Afraid.On(world, id)?.Stacks);
        Assert.Null(NeedEffects.Tense.On(world, id));

        (person.Water, person.Heat, person.Stress) = (100, 80, 50);
        system.SlowWorld(world);
        Assert.Null(NeedEffects.Thirsty.On(world, id));
        Assert.Null(NeedEffects.Cold.On(world, id));
        Assert.Null(NeedEffects.Afraid.On(world, id));
        Assert.Equal(2, NeedEffects.Hot.On(world, id)?.Stacks);
        Assert.Equal(1, NeedEffects.Tense.On(world, id)?.Stacks);
    }

    [Fact]
    public void A_need_that_is_off_is_always_well()
    {
        var person = new Person { Water = 0, Heat = 100, Stress = 100, DryHours = 50, ExtremeHours = 50 };

        Rates.Pass(person, new FleshAndFearSettings { Thirst = false, Temperature = false, Stress = false }, 1, Exertion.Fighting, true, 100);

        Assert.Equal((100, 0, 0, 0, 0), (person.Water, person.Heat, person.Stress, person.DryHours, person.ExtremeHours));
    }

    [Fact]
    public void Every_need_is_on_from_the_start() => Assert.True(new FleshAndFearSettings().Thirst);

    [Fact]
    public void Only_the_players_people_have_needs()
    {
        var (world, system) = TestWorld.New();
        TestWorld.Put(world, player: false);
        TestWorld.Put(world, robot: true);
        TestWorld.Put(world, animal: true);
        system.SlowWorld(world);
        Assert.Equal(0, system.Book.Count);

        TestWorld.Put(world);
        system.SlowWorld(world);
        Assert.Equal(1, system.Book.Count);
    }

    [Fact]
    public void A_save_brings_everything_back()
    {
        var (world, system) = TestWorld.New();
        var person = PersonOf(world, system, TestWorld.Put(world));
        (person.Water, person.Heat, person.Stress, person.DryHours, person.ExtremeHours) = (12, -34, 56, 7, 8);
        using var saved = new MemoryStream();
        system.Write(saved);
        saved.Position = 0;

        var (_, loaded) = TestWorld.New();
        loaded.Read(saved);

        Assert.Equal(TestWorld.HashOf(system), TestWorld.HashOf(loaded));
        Assert.NotEqual(TestWorld.HashOf(TestWorld.New().System), TestWorld.HashOf(loaded));
        Assert.Equal(saved.Length, saved.Position);
    }

    [Fact]
    public void A_newer_save_layout_loads_as_empty()
    {
        var (_, system) = TestWorld.New();
        system.Read(new MemoryStream(BitConverter.GetBytes(PeopleBook.SaveVersion + 1)));
        Assert.Equal(0, system.Book.Count);
    }
}
