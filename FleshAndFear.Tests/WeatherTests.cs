using FleshAndFear.Effects;
using FleshAndFear.Needs;
using FleshAndFear.Weather;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Data.Gameplay.Combat;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;

namespace FleshAndFear.Tests;

public sealed class WeatherTests
{
    static readonly Clothing Bare = default, Dressed = new(1, 0, 0, false);

    static Surroundings Air(float air, float rain = 0, float wind = 0, int water = 0, bool roof = false, float sun = 0, float fire = 0) =>
        new(air, rain, wind, water, roof, sun, fire);

    static float Pull(Surroundings around, Clothing worn = default, float wet = 0, Exertion exertion = Exertion.Light, string race = "Greenlander") =>
        Body.Pull(around, worn, wet, exertion, new RaceData { Name = race });

    static Person PersonOf(World world, NeedsSystem system, CharacterId id) => system.Book.Of(world.LastingIds.GetOrGive(id));

    [Fact]
    public void A_day_goes_from_the_night_to_the_warmest_hour_and_back()
    {
        var desert = Climate.Of("The Great Desert");

        Assert.Equal(desert.Night, desert.At(2), 0.01f);
        Assert.Equal(desert.Day, desert.At(14), 0.01f);
        Assert.Equal((desert.Day + desert.Night) / 2, desert.At(8), 0.01f);
        Assert.Equal(desert.At(0), desert.At(24), 0.01f);
        Assert.Equal(Climate.Mild, Climate.Of("A region of another mod"));
        Assert.Equal(Climate.Mild, Climate.Of(null));
    }

    [Fact]
    public void Clothes_a_roof_and_a_fire_keep_the_cold_out()
    {
        float bare = Pull(Air(-60));

        Assert.Equal(-60, bare, 0.01f);
        Assert.Equal(-30, Pull(Air(-60), Dressed), 0.01f);
        Assert.Equal(-24, Pull(Air(-60, roof: true)), 0.01f);
        Assert.True(Pull(Air(-60, fire: 1)) >= Body.Cosy - 0.01f);
        Assert.True(Pull(Air(-60, fire: 0.3f)) is > -60 and < 0);
    }

    [Fact]
    public void Rain_wind_and_wet_clothes_let_it_in()
    {
        Assert.True(Pull(Air(-20, rain: 1)) < Pull(Air(-20)));
        Assert.True(Pull(Air(-20, wind: 1)) < Pull(Air(-20)));
        Assert.True(Pull(Air(-20, wind: 1), wet: 100) + 10 < Pull(Air(-20), wet: 100));
        Assert.True(Pull(Air(-50, rain: 1, wind: 0.5f), wet: 100) <= -100, "a naked, soaked body in a northern night freezes");
        Assert.True(Pull(Air(-50, rain: 1, wind: 0.5f), Dressed, wet: 100) > -75, "clothes save it");
    }

    [Fact]
    public void Heat_presses_on_metal_and_effort_and_yields_to_shade_hat_and_water()
    {
        float plain = Pull(Air(70, sun: 1));

        Assert.True(Pull(Air(70, sun: 1), new Clothing(1, 1, 0, false)) > plain);
        Assert.True(Pull(Air(70, sun: 1), exertion: Exertion.Fighting) > plain);
        Assert.True(Pull(Air(70, sun: 1), new Clothing(0.1f, 0, 0, true)) < plain);
        Assert.True(Pull(Air(70, roof: true)) < 40);
        Assert.True(Pull(Air(70, sun: 1), wet: 100) < 40);
        Assert.Equal(plain, Pull(Air(70, sun: 1, fire: 1)), 0.01f);
    }

    [Fact]
    public void Races_differ()
    {
        Assert.True(Pull(Air(70), race: "Scorchlander") < Pull(Air(70)));
        Assert.True(Pull(Air(70), race: "Hive Worker Drone") < Pull(Air(70)));
        Assert.True(Pull(Air(-70), race: "Hive Prince") < Pull(Air(-70)));
        Assert.True(Pull(Air(-70), race: "Shek") > Pull(Air(-70)));
    }

    [Fact]
    public void Water_soaks_at_once_rain_slowly_and_a_fire_dries()
    {
        Assert.Equal(100, Body.Wet(0, Air(0, water: 3), Bare, 0.01f));
        Assert.Equal(60, Body.Wet(0, Air(0, water: 2), Bare, 0.01f));
        Assert.Equal(60, Body.Wet(0, Air(0, rain: 1), Bare, 1), 0.01f);
        Assert.Equal(0, Body.Wet(0, Air(0, rain: 1), new Clothing(1, 0, 1, true), 1), 0.01f);
        Assert.Equal(80, Body.Wet(100, Air(0), Bare, 1), 0.01f);
        Assert.True(Body.Wet(100, Air(70), Bare, 1) < 80);
        Assert.Equal(0, Body.Wet(100, Air(0, fire: 1), Bare, 1), 0.01f);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(40, 1)]
    [InlineData(70, 0.5)]
    [InlineData(100, 0)]
    [InlineData(500, 0)]
    public void A_fire_warms_those_near_it(float distance, float warmth) => Assert.Equal(warmth, Fires.Warmth(distance), 3);

    [Fact]
    public void Clothing_is_read_from_what_is_worn()
    {
        var (world, _) = TestWorld.New();
        var cold = world.Characters.Cold(TestWorld.Put(world).Slot)!;
        Assert.Equal(default, Clothing.Of(cold));
    }

    [Fact]
    public void Someone_left_in_the_cold_freezes_faints_and_loses_hands_and_feet_and_a_fire_saves_it()
    {
        var around = Air(-120);
        var (world, system) = TestWorld.New(feel: (_, _) => around);
        var id = TestWorld.Put(world);
        var medical = TestWorld.MedicalOf(world, id);

        TestWorld.Run(world, system, 2);
        Assert.True(PersonOf(world, system, id).Heat is < -40 and > -99);
        Assert.NotNull(NeedEffects.Cold.On(world, id));

        TestWorld.Run(world, system, 4);
        Assert.True(medical.Unconscious);
        Assert.False(medical.Dead);

        around = Air(-120, fire: 1);
        TestWorld.Run(world, system, 6);
        Assert.False(medical.Dead);
        Assert.True(PersonOf(world, system, id).Heat > -40);

        around = Air(-120);
        TestWorld.Run(world, system, 20);
        Assert.True(medical.Dead);
    }

    [Fact]
    public void Frostbite_takes_limbs_only_and_never_all_of_them()
    {
        var medical = new MedicalState([.. new[] { BodyPartType.Torso, BodyPartType.Arm, BodyPartType.Leg }.Select(
            t => new HealthPart(new BodyPartTemplate { StringId = t.ToString(), Type = t }, 1, 100) { Flesh = 100 })]);
        var before = medical.Parts.Select(p => p.Flesh).ToArray();
        Assert.Contains(medical.Parts, p => p.Template.Type == BodyPartType.Arm);

        Body.Frostbite(medical, 1);
        for (int k = 0; k < before.Length; k++)
        {
            bool limb = medical.Parts[k].Template.Type is BodyPartType.Arm or BodyPartType.Leg;
            Assert.Equal(limb ? before[k] - 4 : before[k], medical.Parts[k].Flesh, 0.01f);
        }

        Body.Frostbite(medical, 1000);
        Assert.All(medical.Parts, p => Assert.True(p.Flesh > 0));
    }

    [Fact]
    public void Getting_wet_shows_and_a_fire_calms()
    {
        var around = Air(0, water: 3);
        var (world, system) = TestWorld.New(feel: (_, _) => around);
        var id = TestWorld.Put(world);
        system.SlowWorld(world);
        Assert.NotNull(NeedEffects.Wet.On(world, id));

        var person = PersonOf(world, system, id);
        around = Air(0, fire: 1);
        person.Stress = 50;
        TestWorld.Run(world, system, 1);

        Assert.Null(NeedEffects.Wet.On(world, id));
        Assert.Equal(35, person.Stress, 0.5f);
    }

    [Fact]
    public void Temperature_turned_off_leaves_everyone_dry_and_well()
    {
        var settings = TestWorld.AllOn();
        settings.Temperature = false;
        var (world, system) = TestWorld.New(settings, (_, _) => Air(-150, rain: 1, water: 3));
        var id = TestWorld.Put(world);

        TestWorld.Run(world, system, 10);

        Assert.Equal((0, 0), (PersonOf(world, system, id).Heat, PersonOf(world, system, id).Wet));
    }

    [Fact]
    public void Wetness_is_saved_and_hashed()
    {
        var (world, system) = TestWorld.New();
        var id = TestWorld.Put(world);
        ulong dry = TestWorld.HashOf(system);
        PersonOf(world, system, id).Wet = 42;
        Assert.NotEqual(dry, TestWorld.HashOf(system));

        var saved = new MemoryStream();
        system.Write(saved);
        saved.Position = 0;
        var (_, loaded) = TestWorld.New();
        loaded.Read(saved);

        Assert.Equal(42, loaded.Book.People.Single().Wet);
        Assert.Equal(TestWorld.HashOf(system), TestWorld.HashOf(loaded));
    }
}
