using FleshAndFear.Effects;
using FleshAndFear.Mind;
using FleshAndFear.Needs;
using FleshAndFear.Show;
using FleshAndFear.Weather;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;

namespace FleshAndFear.Tests;

/// <summary>
/// Limbs frozen through, saved, dead and cut off (<see cref="Frost"/>, <see cref="Amputation"/>).
/// </summary>
public sealed class FrostTests
{
    const int LeftLeg = 2;

    /// <summary>
    /// The game's marks of a left arm, a right arm, a left leg and a right leg.
    /// </summary>
    static readonly int[] CollapseParts = [4, 2, 0x20, 0x10];

    static MedicalState Limbed() => new([.. Enumerable.Range(0, Frost.Limbs).Select(k => new HealthPart(
        new BodyPartTemplate { StringId = $"{k}", Type = k < 2 ? BodyPartType.Arm : BodyPartType.Leg, CollapsePart = CollapseParts[k] }, 1, 100) { Flesh = 100 })]);

    /// <summary>
    /// Runs many people through the same hours and counts how many <paramref name="ends"/> is true for.
    /// </summary>
    static float Share(Action<Person> start, float covered, int updates, Func<Person, bool> ends)
    {
        var (world, _) = TestWorld.New();
        int hit = 0;
        for (ulong who = 1; who <= 4000; who++)
        {
            var person = new Person();
            start(person);
            var medical = Limbed();
            for (int k = 0; k < updates; k++) Frost.Update(world, who * 1000 + (ulong)k, person, medical, covered, 1);
            if (ends(person)) hit++;
        }

        return hit / 4000f;
    }

    static void Freezing(Person p) => (p.Heat, p.ExtremeHours) = (-100, 2);

    [Fact]
    public void An_hour_of_freezing_costs_a_bare_limb_one_time_in_twelve_and_clothes_halve_it()
    {
        Assert.InRange(Share(Freezing, 0, 1, p => p.Frozen[LeftLeg] > 0), 0.06f, 0.1f);
        Assert.InRange(Share(Freezing, 1, 1, p => p.Frozen[LeftLeg] > 0), 0.025f, 0.055f);
        Assert.Equal(0, Share(p => (p.Heat, p.ExtremeHours) = (-100, 0.5f), 0, 1, p => p.Frozen.Any(h => h > 0)));
        Assert.Equal(0, Share(p => (p.Heat, p.ExtremeHours) = (100, 5), 0, 5, p => p.Frozen.Any(h => h > 0)));
    }

    [Theory]
    [InlineData(0.5f)]
    [InlineData(3f)]
    [InlineData(50f)]
    public void The_longer_a_limb_was_frozen_the_likelier_it_is_dead(float hours)
    {
        float dead = Share(p => p.Frozen[LeftLeg] = hours, 0, 1, p => p.Dead[LeftLeg] > 0);
        Assert.InRange(dead, Frost.DeathChance(hours) - 0.03f, Frost.DeathChance(hours) + 0.03f);
    }

    [Fact]
    public void A_dead_limb_never_heals_and_the_others_are_left_alone()
    {
        var (world, _) = TestWorld.New();
        var person = new Person();
        person.Dead[LeftLeg] = 1;
        var medical = Limbed();
        for (int k = 0; k < 5; k++)
        {
            medical.LimbPart(LeftLeg)!.Flesh += 10;
            Frost.Update(world, 1, person, medical, 0, 1);
            Assert.Equal(0, medical.LimbPart(LeftLeg)!.Flesh);
        }

        Assert.Equal(6, person.Dead[LeftLeg]);
        Assert.Equal(100, medical.LimbPart(3)!.Flesh);
    }

    [Fact]
    public void Losing_the_limb_ends_the_rot()
    {
        var (world, _) = TestWorld.New();
        var person = new Person();
        person.Dead[LeftLeg] = 20;
        var medical = Limbed();
        medical.LimbPart(LeftLeg)!.Limb = LimbState.Stump;
        Frost.Update(world, 1, person, medical, 0, 1);
        Assert.Equal(0, Frost.Rot(person));
    }

    [Theory]
    [InlineData(Pace.Normal, true)]
    [InlineData(Pace.Brutal, true)]
    [InlineData(Pace.Light, false)]
    public void Rot_poisons_and_then_kills_but_not_at_the_light_pace(Pace pace, bool kills)
    {
        var (world, system) = TestWorld.New(TestWorld.AllOn(pace));
        var id = TestWorld.Put(world);
        world.Characters.Cold(id.Slot)!.Medical = Limbed();
        system.SlowWorld(world);
        var person = system.Book.People.Single();
        person.Dead[LeftLeg] = kills ? Frost.PoisonsAfter + 1 : 0;
        system.SlowWorld(world);
        Assert.Equal(kills, NeedEffects.Poisoned.On(world, id) is not null);
        Assert.Equal(kills, NeedEffects.DeadLimbs[LeftLeg].On(world, id) is not null);
        Assert.Null(NeedEffects.DeadLimbs[0].On(world, id));

        person.Dead[LeftLeg] = kills ? Frost.KillsAfter : 0;
        system.SlowWorld(world);
        Assert.Equal(kills, TestWorld.MedicalOf(world, id).Dead);
    }

    [Fact]
    public void Frozen_and_dead_limbs_are_saved_and_shown()
    {
        var book = new PeopleBook();
        var person = book.Of(new LastingId(7));
        (person.Frozen[1], person.Dead[LeftLeg]) = (2.5f, 9);
        using var stream = new MemoryStream();
        book.Write(stream);
        stream.Position = 0;
        var again = new PeopleBook();
        again.Read(stream);
        var read = again.Find(new LastingId(7))!;
        Assert.Equal(person.Frozen, read.Frozen);
        Assert.Equal(person.Dead, read.Dead);

        var reading = NeedsReading.Of(read, TestWorld.AllOn());
        string tip = Gauge.Of(reading).Single(g => g.Id == "heat").Tooltip;
        Assert.Contains("Frozen: right arm", tip, StringComparison.Ordinal);
        Assert.Contains("Dead: left leg", tip, StringComparison.Ordinal);
    }

    [Fact]
    public void A_better_medic_spills_less_and_oneself_is_worst()
    {
        Assert.Equal(Amputation.WorstBlood, Amputation.Blood(0, false));
        Assert.Equal(Amputation.BestBlood, Amputation.Blood(100, false), 0.01f);
        Assert.True(Amputation.Blood(50, true) > Amputation.Blood(50, false));
    }

    [Fact]
    public void The_amputation_order_crosses_the_network()
    {
        var order = new AmputateCommand(new CharacterId(3, 1), new CharacterId(9, 4), 2) { Tick = 77 };
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true)) new AmputateCodec().Write(writer, order);
        stream.Position = 0;
        Assert.Equal(order, new AmputateCodec().Read(new BinaryReader(stream), 77));
    }

    [Fact]
    public void A_night_at_the_extreme_kills_and_a_short_break_does_not_start_it_over()
    {
        var settings = TestWorld.AllOn();
        var person = new Person { Heat = -100 };
        for (int k = 0; k < 50; k++) Rates.Pass(person, settings, 0.1f, default, false, -120);
        Assert.False(Rates.Fatal(person));
        person.Heat = -90;
        Rates.Pass(person, settings, 0.1f, default, false, -90);
        Assert.InRange(person.ExtremeHours, 4.5f, 5);
        person.Heat = -100;
        for (int k = 0; k < 15; k++) Rates.Pass(person, settings, 0.1f, default, false, -120);
        Assert.True(Rates.Fatal(person));
    }

    [Fact]
    public void Turning_the_weather_off_gives_the_limbs_back()
    {
        var settings = TestWorld.AllOn();
        var (world, system) = TestWorld.New(settings);
        TestWorld.Put(world);
        system.SlowWorld(world);
        var person = system.Book.People.Single();
        person.Dead[LeftLeg] = 5;
        settings.Temperature = false;
        system.SlowWorld(world);
        Assert.Equal(0, Frost.Rot(person));
    }

    [Fact]
    public void Ice_climbs_the_limb_by_the_hour_melts_by_a_fire_and_rot_climbs_too()
    {
        var person = new Person { Heat = -50 };
        Assert.Equal(0, Frost.Cover(person, LeftLeg));
        person.Heat = -95;
        float frost = Frost.Cover(person, LeftLeg);
        person.Frozen[LeftLeg] = 1;
        float ice = Frost.Cover(person, LeftLeg);
        person.Frozen[LeftLeg] = 3;
        float full = Frost.Cover(person, LeftLeg);
        Assert.True(0 < frost && frost < ice && ice < full && full == 1);
        person.Heat = -50;
        Assert.InRange(Frost.Cover(person, LeftLeg), 0.1f, 0.5f);

        person.Frozen[LeftLeg] = 0;
        person.Dead[LeftLeg] = 1;
        float early = Frost.Cover(person, LeftLeg);
        person.Dead[LeftLeg] = 20;
        Assert.True(early is < 0 and > -0.5f);
        Assert.Equal(-1, Frost.Cover(person, LeftLeg));
    }

    [Fact]
    public void Each_step_of_the_cover_has_its_model()
    {
        Assert.Null(Crust.Model(true, 0.2f));
        Assert.Contains("ice_arm_1", Crust.Model(true, 0.3f), StringComparison.Ordinal);
        Assert.Contains("ice_leg_2", Crust.Model(false, 0.6f), StringComparison.Ordinal);
        Assert.Contains("dead_leg_3", Crust.Model(false, -1), StringComparison.Ordinal);
    }

    [Fact]
    public void Ice_and_dead_flesh_hang_on_the_limb_and_go_with_it()
    {
        var cold = new CharacterCold();
        var person = new Person { Heat = -95 };
        person.Frozen[1] = person.Dead[LeftLeg] = 1;
        Crust.Show(cold, person);
        Assert.Equal(["Bip01 R Forearm", "Bip01 L Calf"], cold.BoneMeshes.Select(m => m.Bone));
        Assert.Contains("ice_arm", cold.BoneMeshes[0].Mesh, StringComparison.Ordinal);
        Frost.Clear(person);
        person.Heat = 0;
        Crust.Show(cold, person);
        Assert.Empty(cold.BoneMeshes);
    }

    [Fact]
    public void A_frozen_leg_limps_and_a_frozen_arm_hangs()
    {
        var (world, _) = TestWorld.New();
        var medical = Limbed();
        var person = new Person { Heat = -95 };
        person.Frozen[0] = person.Frozen[LeftLeg] = 1;
        Frost.Update(world, 1, person, medical, 0, 0.01f);
        Assert.Equal(0, medical.LimbPart(LeftLeg)!.Fraction);
        Assert.True(medical.LimbPart(0)!.IsDown);
        Assert.False(medical.LimbPart(1)!.IsDown);
    }

    [Fact]
    public void Only_a_sound_arm_can_cut()
    {
        var arm = Limbed().LimbPart(0);
        var person = new Person();
        Assert.True(Amputation.ArmWorks(arm, person, 0));
        person.Frozen[0] = 1;
        Assert.False(Amputation.ArmWorks(arm, person, 0));
        (person.Frozen[0], person.Dead[0]) = (0, 1);
        Assert.False(Amputation.ArmWorks(arm, person, 0));
        Assert.False(Amputation.ArmWorks(null, new Person(), 0));
    }
}
