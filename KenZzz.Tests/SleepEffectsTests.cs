using System.Numerics;
using KenZzz.Effects;
using KenZzz.Stamina;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Locks;
using static KenZzz.Tests.TestWorld;

namespace KenZzz.Tests;

/// <summary>
/// The effects, the collapse and the Bathhouse rest (docs/kenzzz.md "Effects", "Collapse", "Baths and massages"): Tired by tier, Well rested
/// after a real bed, Exhausted after a second collapse, and stamina and relief from a soak or massage found by effect id.
/// </summary>
public sealed class SleepEffectsTests
{
    #region Effects

    [Fact]
    public void Effect_ids_carry_the_mod_id()
    {
        Assert.All(SleepEffects.All, e => Assert.StartsWith(KenZzzMod.Id + ".", e.Id));
    }

    [Fact]
    public void Tired_scales_every_skill_but_strength_and_toughness_and_the_speeds()
    {
        var terms = SleepEffects.Tired.Terms;

        Assert.All(terms, t => Assert.Equal((ModifierOp.Scale, SleepEffects.TiredShare), (t.Op, t.Amount)));
        Assert.DoesNotContain(terms, t => t.Target == ModifierTarget.Of(StatsEnumerated.Strength));
        Assert.DoesNotContain(terms, t => t.Target == ModifierTarget.Of(StatsEnumerated.Toughness));
        Assert.Contains(terms, t => t.Target == ModifierTarget.Of(StatsEnumerated.Athletics));
        Assert.Contains(terms, t => t.Target == ModifierTarget.Of(StatsEnumerated.Medic));
        Assert.Contains(terms, t => t.Target == ModifierTarget.Of(BodyNumber.RunSpeed));
        Assert.Equal(3, SleepEffects.Tired.MaxStacks);
        Assert.Empty(SleepEffects.Exhausted.Terms);
        Assert.All(SleepEffects.Rested.Terms, t => Assert.Equal((ModifierOp.Scale, SleepEffects.RestedShare), (t.Op, t.Amount)));
    }

    [Theory]
    [InlineData(100, 0)]
    [InlineData(40.5f, 0)]
    [InlineData(40, 1)]
    [InlineData(21, 1)]
    [InlineData(20, 2)]
    [InlineData(5.5f, 2)]
    [InlineData(5, 3)]
    [InlineData(0, 3)]
    public void Tired_stacks_follow_stamina(float stamina, int stacks)
    {
        Assert.Equal(stacks, SleeperEffects.TiredStacks(stamina));
    }

    [Fact]
    public void A_tired_character_gets_tired_stacks_and_loses_them_when_rested()
    {
        var (world, system) = NewWorld(clip: Activities.RealBedClip);
        var who = Put(world);
        var sleeper = system.Book.Of(LastingOf(world, who));

        sleeper.Stamina = 10;
        Run(world, system, hours: 0.01f);
        Assert.Equal(2, SleepEffects.Tired.On(world, who)?.Stacks);

        sleeper.Stamina = 60;
        Run(world, system, hours: 0.01f);
        Assert.Null(SleepEffects.Tired.On(world, who));
    }

    [Fact]
    public void A_cure_that_removes_tired_holds_until_the_next_putting_on()
    {
        var (world, _) = NewWorld();
        var who = Put(world);
        var sleeper = new Sleeper { Stamina = 30 };

        SleeperEffects.Show(world, who, sleeper, due: true);
        SleepEffects.Tired.Remove(world, who);

        SleeperEffects.Show(world, who, sleeper, due: false);
        Assert.Null(SleepEffects.Tired.On(world, who));

        SleeperEffects.Show(world, who, sleeper, due: true);
        Assert.Equal(1, SleepEffects.Tired.On(world, who)?.Stacks);
    }

    [Fact]
    public void A_real_bed_leaves_the_sleeper_well_rested_until_stamina_drops_below_80()
    {
        var (world, system) = NewWorld(clip: Activities.RealBedClip);
        var who = Put(world, held: HeldState.Bed, inWhat: "bed");
        system.Book.Of(LastingOf(world, who)).Stamina = 85;

        Run(world, system, hours: 1);
        Assert.NotNull(SleepEffects.Rested.On(world, who));

        var cold = world.Characters.Cold(who.Slot)!;
        cold.InSomething = HeldState.None;
        system.Book.Of(LastingOf(world, who)).Stamina = 85;
        Run(world, system, hours: 0.01f);
        Assert.NotNull(SleepEffects.Rested.On(world, who));

        system.Book.Of(LastingOf(world, who)).Stamina = 79;
        Run(world, system, hours: 0.01f);
        Assert.Null(SleepEffects.Rested.On(world, who));
    }

    [Fact]
    public void A_camp_bed_never_leaves_the_sleeper_well_rested()
    {
        var (world, system) = NewWorld(clip: "sleeponfloor");
        var who = Put(world, held: HeldState.Bed, inWhat: "bedroll");

        Run(world, system, hours: 1);

        Assert.Null(SleepEffects.Rested.On(world, who));
    }

    #endregion

    #region Collapse

    [Fact]
    public void At_zero_stamina_a_character_collapses_and_wakes_with_one_to_four_hours_left()
    {
        var (world, system) = NewWorld();
        var who = Put(world, velocity: new Vector3(10, 0, 0));
        var sleeper = system.Book.Of(LastingOf(world, who));
        sleeper.Stamina = 0.001f;

        Run(world, system, hours: 0.01f);

        Assert.True(world.Characters.Cold(who.Slot)!.Medical!.Unconscious);
        Assert.InRange(sleeper.Stamina, 100f / 18 - 0.1f, 4 * 100f / 18);
        Assert.Single(sleeper.Collapses);
        Assert.Null(SleepEffects.Exhausted.On(world, who));
    }

    [Fact]
    public void The_waking_stamina_spans_one_to_four_hours_of_walking()
    {
        var settings = new KenZzzSettings();

        Assert.Equal(100f / 18, Collapse.WakingStamina(0, settings), 3);
        Assert.Equal(4 * 100f / 18, Collapse.WakingStamina(ulong.MaxValue, settings), 1);
    }

    [Fact]
    public void A_second_collapse_within_three_days_exhausts_and_ends_well_rested()
    {
        var (world, _) = NewWorld();
        var who = Put(world);
        var sleeper = new Sleeper { Stamina = 0, SleptWell = true };
        SleepEffects.Rested.Apply(world, who, 1);

        world.GameHours = 10;
        Fall(world, who, sleeper);
        Assert.Null(SleepEffects.Exhausted.On(world, who));

        world.GameHours = 70;
        Fall(world, who, sleeper);
        Assert.NotNull(SleepEffects.Exhausted.On(world, who));
        Assert.Null(SleepEffects.Rested.On(world, who));
        Assert.False(sleeper.SleptWell);
    }

    [Fact]
    public void Collapses_older_than_three_days_are_forgotten()
    {
        var (world, _) = NewWorld();
        var who = Put(world);
        var sleeper = new Sleeper();

        world.GameHours = 10;
        Fall(world, who, sleeper);
        world.GameHours = 83;
        Fall(world, who, sleeper);

        Assert.Equal([83.0], sleeper.Collapses);
        Assert.Null(SleepEffects.Exhausted.On(world, who));
    }

    [Fact]
    public void Exhausted_drains_a_quarter_faster()
    {
        var (world, system) = NewWorld();
        var tired = Put(world, velocity: new Vector3(10, 0, 0));
        var fresh = Put(world, velocity: new Vector3(10, 0, 0));
        SleepEffects.Exhausted.Apply(world, tired, 24);

        Run(world, system, hours: 4);

        float spentTired = 100 - StaminaOf(world, system, tired), spentFresh = 100 - StaminaOf(world, system, fresh);
        Assert.Equal(1.25f, spentTired / spentFresh, 2);
    }

    /// <summary>
    /// Collapses the character with <paramref name="sleeper"/> now.
    /// </summary>
    static void Fall(World world, CharacterId who, Sleeper sleeper)
    {
        world.Characters.Cold(who.Slot)!.Medical = new MedicalState([]);
        Collapse.Fall(world, who.Slot, sleeper, roll: 0, new KenZzzSettings());
    }

    #endregion

    #region Baths and massages

    [Fact]
    public void A_soak_gives_back_stamina_once_and_holds_off_tired()
    {
        var (world, system) = NewWorld();
        var who = Put(world);
        var sleeper = system.Book.Of(LastingOf(world, who));
        sleeper.Stamina = 10;
        Run(world, system, hours: 0.01f);
        Assert.NotNull(SleepEffects.Tired.On(world, who));

        Soothed.Apply(world, who, 24);
        Run(world, system, hours: 0.01f);
        Assert.Equal(25, sleeper.Stamina, 0.5f);
        Assert.Null(SleepEffects.Tired.On(world, who));

        Run(world, system, hours: 0.01f);
        Assert.Equal(25, sleeper.Stamina, 0.5f);

        Soothed.Apply(world, who, 48);
        Run(world, system, hours: 0.01f);
        Assert.Equal(40, sleeper.Stamina, 0.5f);
    }

    [Fact]
    public void A_massage_gives_back_80_stamina()
    {
        var (world, system) = NewWorld();
        var who = Put(world);
        var sleeper = system.Book.Of(LastingOf(world, who));
        sleeper.Stamina = 10;

        Massaged.Apply(world, who, 6);
        Run(world, system, hours: 0.01f);

        Assert.Equal(90, sleeper.Stamina, 0.5f);
    }

    [Fact]
    public void Tired_comes_back_when_the_relief_ends()
    {
        var (world, system) = NewWorld();
        var who = Put(world);
        var sleeper = system.Book.Of(LastingOf(world, who));
        sleeper.Stamina = 0.5f;
        sleeper.ReliefUntil = 6;

        world.GameHours = 5;
        SleeperEffects.Show(world, who, sleeper, due: true);
        Assert.Null(SleepEffects.Tired.On(world, who));

        world.GameHours = 6.5;
        SleeperEffects.Show(world, who, sleeper, due: false);
        Assert.Equal(3, SleepEffects.Tired.On(world, who)?.Stacks);
    }

    [Fact]
    public void A_timer_counting_down_is_not_fresh()
    {
        long seen = BathRest.Absent;

        Assert.True(BathRest.Fresh(new ActiveStatusEffect(BathRest.SoothedId, 1000, 1), ref seen));
        Assert.False(BathRest.Fresh(new ActiveStatusEffect(BathRest.SoothedId, 985, 1), ref seen));
        Assert.False(BathRest.Fresh(null, ref seen));
        Assert.Equal(BathRest.Absent, seen);
        Assert.True(BathRest.Fresh(new ActiveStatusEffect(BathRest.SoothedId, 2000, 1), ref seen));
    }

    #endregion

    #region Saving

    [Fact]
    public void Layout_2_keeps_collapses_relief_bath_timers_and_good_sleep()
    {
        var book = new StaminaBook();
        var sleeper = book.Of(new LastingId(42));
        sleeper.Stamina = 33;
        sleeper.Collapses.AddRange([10, 20]);
        sleeper.ReliefUntil = 26;
        sleeper.SoothedTicks = 900;
        sleeper.MassagedTicks = BathRest.Absent;
        sleeper.SleptWell = true;

        var loaded = new StaminaBook();
        using (var saved = new MemoryStream())
        {
            book.Write(saved);
            loaded.Read(new MemoryStream(saved.ToArray()));
        }

        var back = loaded.Find(new LastingId(42))!;
        Assert.Equal((33f, 26.0, 900L, BathRest.Absent, true), (back.Stamina, back.ReliefUntil, back.SoothedTicks, back.MassagedTicks, back.SleptWell));
        Assert.Equal([10.0, 20.0], back.Collapses);
    }

    [Fact]
    public void A_layout_1_save_keeps_its_stamina()
    {
        using var v1 = new MemoryStream();
        using (var w = new BinaryWriter(v1, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            w.Write(1);
            w.Write(1);
            w.Write(7UL);
            w.Write(55f);
        }

        var book = new StaminaBook();
        book.Read(new MemoryStream(v1.ToArray()));

        Assert.Equal(55, book.Find(new LastingId(7))!.Stamina);
        Assert.Empty(book.Find(new LastingId(7))!.Collapses);
    }

    #endregion
}
