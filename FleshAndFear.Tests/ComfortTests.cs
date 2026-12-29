using System.Numerics;
using FleshAndFear.Effects;
using FleshAndFear.Mind;
using FleshAndFear.Needs;
using FleshAndFear.Weather;
using Meitou.Data.Fcs;
using Meitou.Simulation;
using Meitou.Simulation.Items;

namespace FleshAndFear.Tests;

/// <summary>
/// What calms and warms people, and the dead that do the opposite (<see cref="Liquor"/>, <see cref="Corpses"/>, beds and meals).
/// </summary>
public sealed class ComfortTests
{
    static (World World, NeedsSystem System, CharacterId Who, Person Person) One(FleshAndFearSettings? settings = null)
    {
        var (world, system) = TestWorld.New(settings);
        var who = TestWorld.Put(world);
        return (world, system, who, system.Book.Of(world.LastingIds.GetOrGive(who)));
    }

    [Fact]
    public void A_meal_calms_who_ate_it()
    {
        var (world, system, who, person) = One();
        person.Stress = 50;
        system.ItemUsedUp(world, new ItemUsed(0, ItemUseKind.Eaten, "food", who, null, 100, true));
        Assert.Equal(40, person.Stress, 0.01f);
        system.ItemUsedUp(world, new ItemUsed(0, ItemUseKind.FirstAid, "kit", who, null, 100, true));
        Assert.Equal(40, person.Stress, 0.01f);
    }

    [Fact]
    public void A_bottle_calms_and_is_gone_and_three_are_enough()
    {
        var (world, system, who, person) = One();
        var bag = new Inventory();
        world.Characters.Cold(who.Slot)!.Inventory = bag;
        for (int k = 0; k < 4; k++) bag.Items.Add(new ItemInstance { Record = Liquor.Records[k], Type = FcsRecordType.Item, Width = 1, Height = 2 });
        person.Stress = 90;

        Assert.True(system.UseLiquor(new ItemUse(world, who, bag.Items[0], bag)));
        Assert.Equal(70, person.Stress, 0.01f);
        Assert.Equal(Rates.Full - Liquor.Dries, person.Water, 0.01f);
        Assert.Equal(3, bag.Items.Count);
        for (int k = 0; k < 2; k++) Assert.True(system.UseLiquor(new ItemUse(world, who, bag.Items[0], bag)));
        Assert.False(system.UseLiquor(new ItemUse(world, who, bag.Items[0], bag)));
        Assert.Single(bag.Items);

        TestWorld.Run(world, system, 1);
        Assert.Equal(3, NeedEffects.Drunk.On(world, who)?.Stacks);
        TestWorld.Run(world, system, 12);
        Assert.Null(NeedEffects.Drunk.On(world, who));
    }

    [Fact]
    public void Being_drunk_is_saved()
    {
        var book = new PeopleBook();
        book.Of(new LastingId(7)).DrunkHours = 3;
        var stream = new MemoryStream();
        book.Write(stream);
        stream.Position = 0;
        var read = new PeopleBook();
        read.Read(stream);
        Assert.Equal(3, read.Find(new LastingId(7))!.DrunkHours);
    }

    [Theory]
    [InlineData(3, false)]
    [InlineData(4, true)]
    public void Many_dead_weigh_on_the_living_up_to_a_point(int dead, bool weigh)
    {
        var (world, system, _, person) = One();
        for (int k = 0; k < dead; k++) TestWorld.MedicalOf(world, TestWorld.Put(world, player: false)).Kill();
        TestWorld.MedicalOf(world, TestWorld.Put(world, player: false, animal: true)).Kill();
        TestWorld.Run(world, system, 3);
        Assert.Equal(weigh, person.AmongDead);
        Assert.Equal(weigh, person.Stress > 40);
        Assert.InRange(person.Stress, 0, Nerves.AmongDeadStop);
    }

    [Fact]
    public void The_dead_far_off_do_not_matter()
    {
        var (world, _, _, _) = One();
        for (int k = 0; k < 5; k++) TestWorld.MedicalOf(world, TestWorld.Put(world, player: false)).Kill();
        var corpses = new Corpses();
        corpses.Refresh(world);
        Assert.True(corpses.ManyNear(new Vector3(100, 0, 0)));
        Assert.False(corpses.ManyNear(new Vector3(300, 0, 0)));
    }

    [Fact]
    public void A_bed_halves_the_cold_but_not_the_heat()
    {
        var night = Surroundings.Mild with { Air = -80, Sheltered = true };
        float up = Body.Pull(night, default, 0, Exertion.Light, null), abed = Body.Pull(night with { Bed = true }, default, 0, Exertion.Light, null);
        Assert.Equal(up / 2, abed, 0.01f);
        var day = night with { Air = 80 };
        Assert.Equal(Body.Pull(day, default, 0, Exertion.Light, null), Body.Pull(day with { Bed = true }, default, 0, Exertion.Light, null));
    }
}
