using FleshAndFear.Needs;
using FleshAndFear.Water;
using FleshAndFear.Weather;
using Meitou.Data.Fcs;
using Meitou.Simulation;
using Meitou.Simulation.Items;

namespace FleshAndFear.Tests;

public sealed class WaterTests
{
    static ItemInstance Canteen(float water, bool dirty = false, bool worn = false)
    {
        var item = new ItemInstance
        {
            Record = WaterItems.Canteen, Type = FcsRecordType.Item, Width = 2, Height = 3, MaxCharges = WaterItems.CanteenHolds, Charges = 0,
            Section = worn ? WaterItems.Section : "main",
        };
        WaterItems.Fill(item, water, dirty);
        return item;
    }

    static ItemInstance Jug() => new() { Record = WaterItems.Jug, Type = FcsRecordType.Item, Width = 2, Height = 3 };

    static ItemInstance Barrel() => new() { Record = WaterItems.Barrel, Type = FcsRecordType.Item, Width = 5, Height = 5 };

    static (World World, NeedsSystem System, CharacterId Who, Person Person, Inventory Bag) One(Surroundings? around = null, params ItemInstance[] items)
    {
        var (world, system) = TestWorld.New(feel: (_, _) => around ?? Surroundings.Mild);
        var (who, person, bag) = Add(world, system, items);
        return (world, system, who, person, bag);
    }

    static (CharacterId Who, Person Person, Inventory Bag) Add(World world, NeedsSystem system, params ItemInstance[] items)
    {
        var who = TestWorld.Put(world);
        var bag = new Inventory();
        bag.Items.AddRange(items);
        world.Characters.Cold(who.Slot)!.Inventory = bag;
        return (who, system.Book.Of(world.LastingIds.GetOrGive(who)), bag);
    }

    static void Tick(World world, NeedsSystem system) => TestWorld.Run(world, system, 0.005f);

    [Fact]
    public void Someone_drinks_what_it_carries_when_thirsty_and_not_before()
    {
        var (world, system, _, person, bag) = One(null, Canteen(100, worn: true));

        person.Water = 60;
        Tick(world, system);
        Assert.Equal(100, WaterItems.Left(bag.Items[0]), 0.1f);

        person.Water = 39;
        Tick(world, system);
        Assert.Equal(Thirst.Enough, person.Water, 1f);
        Assert.Equal(44, WaterItems.Left(bag.Items[0]), 1f);
    }

    [Fact]
    public void A_jug_is_drunk_whole_and_its_rest_goes_into_the_canteen()
    {
        var (world, system, _, person, bag) = One(null, Jug());
        person.Water = 40;
        Tick(world, system);
        Assert.Empty(bag.Items);
        Assert.Equal(90, person.Water, 1f);

        bag.Items.AddRange([Canteen(0), Jug()]);
        var use = new ItemUse(world, new CharacterId(0, 0), bag.Items[1], bag);
        person.Water = 100;
        Assert.True(system.UseWater(use with { User = world.Characters.IdOf(0) }));
        Assert.Equal(WaterItems.JugHolds, WaterItems.Left(Assert.Single(bag.Items)), 0.1f);
    }

    [Fact]
    public void A_barrel_keeps_its_rest_and_goes_with_the_last_drop()
    {
        var bag = new Inventory();
        var barrel = Barrel();
        bag.Items.Add(barrel);

        Assert.Equal(55, WaterItems.Take(bag, barrel, 54.3f));
        Assert.Equal(245, WaterItems.Left(barrel));
        Assert.Equal(245, WaterItems.Take(bag, barrel, 999));
        Assert.Empty(bag.Items);
    }

    [Fact]
    public void Foul_water_spoils_good_water_until_the_canteen_is_empty()
    {
        var canteen = Canteen(50);
        WaterItems.Fill(canteen, 10, dirty: true);
        Assert.True(WaterItems.Dirty(canteen));
        WaterItems.Fill(canteen, 10, dirty: false);
        Assert.True(WaterItems.Dirty(canteen));

        var bag = new Inventory();
        bag.Items.Add(canteen);
        WaterItems.Take(bag, canteen, 100);
        Assert.False(WaterItems.Dirty(canteen));
        Assert.Single(bag.Items);
    }

    [Fact]
    public void Good_water_goes_first_and_foul_water_only_when_it_is_bad()
    {
        var (world, system, _, person, bag) = One(null, Canteen(100, dirty: true));
        person.Water = 35;
        Tick(world, system);
        Assert.Equal(100, WaterItems.Left(bag.Items[0]), 0.1f);
        Assert.True(person.Water < 36);

        person.Water = 24;
        Tick(world, system);
        Assert.True(person.Water > 90);

        bag.Items.Add(Jug());
        Assert.Equal(WaterItems.Jug, WaterItems.Best(bag, evenDirty: true)!.Record);
    }

    [Fact]
    public void Foul_water_makes_some_ill_and_clean_water_nobody()
    {
        int Ill(bool dirty)
        {
            var (world, system) = TestWorld.New();
            var people = Enumerable.Range(0, 200).Select(_ => Add(world, system, Canteen(100, dirty)).Person).ToList();
            foreach (var person in people) person.Water = 20;
            Tick(world, system);
            Assert.All(people, p => Assert.True(p.Water > 90));
            return people.Count(p => p.SickHours > 0);
        }

        Assert.InRange(Ill(dirty: true), 40, 100);
        Assert.Equal(0, Ill(dirty: false));
    }

    [Fact]
    public void Illness_passes_and_dries_out_meanwhile()
    {
        var (world, system, _, ill, _) = One();
        var well = Add(world, system).Person;
        ill.SickHours = 5;
        TestWorld.Run(world, system, 4);
        Assert.True(ill.Water < well.Water);
        TestWorld.Run(world, system, 1.2f);
        Assert.Equal(0, ill.SickHours);
    }

    [Fact]
    public void A_fire_makes_foul_water_good()
    {
        var (world, system, _, _, bag) = One(Surroundings.Mild with { Fire = 1 }, Canteen(80, dirty: true));
        TestWorld.Run(world, system, Thirst.BoilHours * 0.6f);
        Assert.True(WaterItems.Dirty(bag.Items[0]));
        TestWorld.Run(world, system, Thirst.BoilHours * 0.6f);
        Assert.False(WaterItems.Dirty(bag.Items[0]));
        Assert.Equal(80, WaterItems.Left(bag.Items[0]), 0.1f);
    }

    [Fact]
    public void A_well_quenches_and_fills_with_clean_water()
    {
        var (world, system, _, person, bag) = One(Surroundings.Mild with { Well = true }, Canteen(30, dirty: true));
        person.Water = 70;
        Tick(world, system);
        Assert.Equal(100, person.Water, 0.5f);
        Assert.Equal((100f, false), (WaterItems.Left(bag.Items[0]), WaterItems.Dirty(bag.Items[0])));
    }

    [Theory]
    [InlineData(1, false, true)]
    [InlineData(2, false, true)]
    [InlineData(3, false, false)]
    [InlineData(1, true, false)]
    public void Open_water_is_foul_and_acid_or_deep_water_gives_none(int depth, bool acid, bool gives)
    {
        var (world, system, _, person, bag) = One(Surroundings.Mild with { Water = depth, AcidWater = acid }, Canteen(0));
        person.Water = 80;
        Tick(world, system);
        Assert.Equal(gives, WaterItems.Left(bag.Items[0]) > 99);
        Assert.Equal(gives, WaterItems.Dirty(bag.Items[0]));

        bag.Items.Clear();
        person.Water = 20;
        Tick(world, system);
        Assert.Equal(gives, person.Water > 90);
    }

    [Fact]
    public void Open_water_never_spoils_a_canteen_with_good_water()
    {
        var (world, system, _, _, bag) = One(Surroundings.Mild with { Water = 1 }, Canteen(60));
        Tick(world, system);
        Assert.Equal((60f, false), (WaterItems.Left(bag.Items[0]), WaterItems.Dirty(bag.Items[0])));
    }

    [Fact]
    public void Rain_fills_a_canteen_and_acid_rain_does_not()
    {
        var (world, system, _, _, bag) = One(Surroundings.Mild with { Rain = 1 }, Canteen(0));
        TestWorld.Run(world, system, 2);
        Assert.Equal(40, WaterItems.Left(bag.Items[0]), 2f);

        (world, system, _, _, bag) = One(Surroundings.Mild with { Rain = 1, AcidRain = true }, Canteen(0));
        TestWorld.Run(world, system, 2);
        Assert.Equal(0, WaterItems.Left(bag.Items[0]));
    }

    [Fact]
    public void Raindrops_in_a_canteen_do_not_keep_anyone_from_its_barrel()
    {
        var (world, system, _, person, bag) = One(Surroundings.Mild with { Rain = 1 }, Canteen(0, worn: true), Barrel());
        person.Water = 30;
        Tick(world, system);
        Assert.True(person.Water > 90);
        Assert.InRange(WaterItems.Left(bag.Items[1]), 230, 240);

        bag.Items.RemoveAt(1);
        person.Water = 30;
        Tick(world, system);
        Assert.True(person.Water < 30);
        TestWorld.Run(world, system, 0.5f);
        Assert.True(person.Water > 32);
    }

    [Fact]
    public void A_companion_gives_water_but_not_its_last_when_dying_itself()
    {
        var (world, system, _, dry, _) = One();
        var (_, giver, bag) = Add(world, system, Canteen(100));
        dry.Water = 5;
        Tick(world, system);
        Assert.Equal(30, dry.Water, 1f);
        Assert.Equal(75, WaterItems.Left(bag.Items[0]), 0.1f);

        dry.Water = 5;
        giver.Water = 5;
        bag.Items[0] = Canteen(10);
        Tick(world, system);
        Assert.True(giver.Water > dry.Water);
    }

    [Fact]
    public void Someone_who_collapsed_is_given_water_and_wakes()
    {
        var (world, system, who, dry, _) = One();
        dry.Water = 0;
        Tick(world, system);
        Assert.True(TestWorld.MedicalOf(world, who).Unconscious);

        Add(world, system, Canteen(100));
        Tick(world, system);
        Assert.True(dry.Water > 20);
        Tick(world, system);
        Assert.Equal(0, dry.DryHours);
    }

    [Fact]
    public void A_right_click_drinks_from_a_worn_canteen_and_otherwise_wears_it()
    {
        var (world, system, who, person, bag) = One(null, Canteen(100, worn: true), Canteen(100));
        person.Water = 70;

        Assert.False(system.UseWater(new ItemUse(world, who, bag.Items[1], bag)));
        Assert.True(system.UseWater(new ItemUse(world, who, bag.Items[0], bag)));
        Assert.Equal(Thirst.Enough, person.Water, 0.5f);
        Assert.False(system.UseWater(new ItemUse(world, who, bag.Items[0], bag)));
    }

    [Fact]
    public void With_thirst_off_nothing_is_drunk()
    {
        var (world, system) = TestWorld.New(new FleshAndFearSettings { Thirst = false });
        var (who, person, bag) = Add(world, system, Canteen(100, worn: true));
        person.Water = 10;
        Tick(world, system);
        Assert.Equal(100, WaterItems.Left(bag.Items[0]));
        Assert.False(system.UseWater(new ItemUse(world, who, bag.Items[0], bag)));
    }

    [Fact]
    public void A_worn_canteen_hangs_on_the_character_and_comes_off_with_it()
    {
        var (world, system, who, _, bag) = One(null, Canteen(100));
        var cold = world.Characters.Cold(who.Slot)!;
        Tick(world, system);
        Assert.Empty(cold.BoneMeshes);

        bag.Items[0].Section = WaterItems.Section;
        Tick(world, system);
        Assert.Single(cold.BoneMeshes);

        cold.HiddenSlots = [WaterItems.Section];
        Tick(world, system);
        Assert.Empty(cold.BoneMeshes);
        cold.HiddenSlots = null;
        Tick(world, system);
        Assert.Single(cold.BoneMeshes);

        bag.Items.Clear();
        Tick(world, system);
        Assert.Empty(cold.BoneMeshes);
    }

    [Fact]
    public void A_robot_shows_its_canteen_and_never_drinks()
    {
        var (world, system) = TestWorld.New();
        var who = TestWorld.Put(world, robot: true);
        var cold = world.Characters.Cold(who.Slot)!;
        cold.Inventory = new Inventory();
        cold.Inventory.Items.Add(Canteen(100, worn: true));
        Tick(world, system);
        Assert.Single(cold.BoneMeshes);
        Assert.Equal(0, system.Book.Count);
        Assert.False(system.UseWater(new ItemUse(world, who, cold.Inventory.Items[0], cold.Inventory)));
    }

    [Fact]
    public void Only_a_shop_with_water_and_no_canteen_gets_one()
    {
        Assert.True(CanteenStock.Wants([Jug()], WaterItems.Canteen));
        Assert.True(CanteenStock.Wants([Barrel()], WaterItems.Canteen));
        Assert.False(CanteenStock.Wants([Jug(), Canteen(100)], WaterItems.Canteen));
        Assert.False(CanteenStock.Wants([], WaterItems.Canteen));
    }

    [Theory]
    [InlineData(1UL)]
    [InlineData(2UL)]
    [InlineData(77UL)]
    public void One_drink_of_foul_water_in_three_makes_the_same_person_ill(ulong who)
    {
        int ill = Enumerable.Range(1, 3000).Count(n => Thirst.Sickens(12345, who, n * NeedsSystem.UpdateTicks));
        Assert.InRange(ill / 3000f, Thirst.SickChance - 0.04f, Thirst.SickChance + 0.04f);
    }
}
