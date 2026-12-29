using System.Numerics;
using FleshAndFear.Mind;
using FleshAndFear.Needs;
using FleshAndFear.Show;
using FleshAndFear.Water;
using FleshAndFear.Weather;
using Meitou.Data.Fcs;
using Meitou.Simulation;
using Meitou.Simulation.Items;

namespace FleshAndFear.Tests;

/// <summary>
/// Tea and the wet cloth (<see cref="Remedies"/>), and people comforting and watering each other (<see cref="Care"/>).
/// </summary>
public sealed class CareTests
{
    static readonly Surroundings Fire = Surroundings.Mild with { Fire = 1 };

    static ItemInstance Canteen(float water, bool dirty = false)
    {
        var item = new ItemInstance { Record = WaterItems.Canteen, Type = FcsRecordType.Item, Width = 2, Height = 2, MaxCharges = WaterItems.CanteenHolds, Charges = 0 };
        WaterItems.Fill(item, water, dirty);
        return item;
    }

    static Inventory Bag(params ItemInstance[] items)
    {
        var bag = new Inventory();
        bag.Items.AddRange(items);
        return bag;
    }

    [Fact]
    public void Tea_takes_a_fire_and_water_and_warms_and_calms()
    {
        var person = new Person { Heat = -50, Stress = 50, Water = 50 };
        var bag = Bag(Canteen(30, dirty: true));
        Assert.Equal(Voice.Topic.TeaNeedsFire, Remedies.Brew(person, TestWorld.AllOn(), bag, Surroundings.Mild));
        Assert.Equal(Voice.Topic.NeedsWater, Remedies.Brew(person, TestWorld.AllOn(), Bag(Canteen(10)), Fire));
        Assert.Equal(-50, person.Heat);

        Assert.Equal(Voice.Topic.Tea, Remedies.Brew(person, TestWorld.AllOn(), bag, Fire));
        Assert.Equal((-35f, 40f, 65f), (person.Heat, person.Stress, person.Water));
        Assert.Equal(10, WaterItems.Left(bag.Items[0]), 0.1f);
        Assert.Equal(Voice.Topic.TeaEnough, Remedies.Brew(person, TestWorld.AllOn(), bag, Fire));
    }

    [Fact]
    public void A_cloth_takes_foul_water_first_and_only_in_the_heat()
    {
        var person = new Person { Heat = 5, Around = 5 };
        var bag = Bag(Canteen(50), Canteen(50, dirty: true));
        Assert.Equal(Voice.Topic.NotHot, Remedies.Wet(person, TestWorld.AllOn(), bag, Surroundings.Mild));

        (person.Heat, person.Around) = (-20, 40);
        Assert.Equal(Voice.Topic.NotHot, Remedies.Wet(person, TestWorld.AllOn(), bag, Surroundings.Mild));

        person.Heat = 60;
        Assert.Equal(Voice.Topic.Cooled, Remedies.Wet(person, TestWorld.AllOn(), bag, Surroundings.Mild));
        Assert.Equal(45, person.Heat);
        Assert.Equal((50f, 35f), (WaterItems.Left(bag.Items[0]), WaterItems.Left(bag.Items[1])));

        var wading = new Person { Heat = 60 };
        Assert.Equal(Voice.Topic.Cooled, Remedies.Wet(wading, TestWorld.AllOn(), Bag(), Surroundings.Mild with { Water = 1 }));
        Assert.Equal(Voice.Topic.NeedsWater, Remedies.Wet(new Person { Heat = 60 }, TestWorld.AllOn(), Bag(), Surroundings.Mild with { Water = 1, AcidWater = true }));
    }

    [Fact]
    public void Goods_go_in_the_bag_and_not_where_weapons_hang() =>
        Assert.Equal((int)Meitou.Data.Characters.AttachSlot.None, Goods.Record("x", "X", "", "x.mesh", null).Ints["slot"]);

    [Theory]
    [InlineData(-60, 4, 0, -35)]
    [InlineData(-10, 4, 0, 0)]
    [InlineData(60, 4, 0, 60)]
    [InlineData(60, 0, 3, 35)]
    [InlineData(10, 0, 3, 0)]
    [InlineData(-60, 0, 3, -60)]
    public void Each_eases_only_its_own_side(float pull, float tea, float cool, float eased) =>
        Assert.Equal(eased, Remedies.Ease(new Person { TeaHours = tea, CoolHours = cool }, pull));

    [Fact]
    public void They_make_a_cold_night_and_a_hot_day_milder_and_wear_off()
    {
        foreach (float air in new[] { -70f, 70f })
        {
            var (world, system) = TestWorld.New(feel: (_, _) => Surroundings.Mild with { Air = air });
            var plain = system.Book.Of(world.LastingIds.GetOrGive(TestWorld.Put(world)));
            var eased = system.Book.Of(world.LastingIds.GetOrGive(TestWorld.Put(world)));
            (eased.TeaHours, eased.CoolHours) = (Remedies.TeaHours, Remedies.ClothHours);
            TestWorld.Run(world, system, 2.5f);
            Assert.True(MathF.Abs(eased.Heat) < MathF.Abs(plain.Heat) - 10, $"{eased.Heat} {plain.Heat}");
            TestWorld.Run(world, system, 2);
            Assert.Equal((0f, 0f), (eased.TeaHours, eased.CoolHours));
        }
    }

    [Fact]
    public void Water_spent_comes_from_everything_and_a_jugs_rest_is_kept()
    {
        var jug = new ItemInstance { Record = WaterItems.Jug, Type = FcsRecordType.Item, Width = 2, Height = 3 };
        var bag = Bag(Canteen(10), jug);
        Assert.True(Thirst.Spend(bag, 20, foulFirst: true));
        Assert.Equal(40, WaterItems.Left(Assert.Single(bag.Items)), 0.1f);
        Assert.False(Thirst.Spend(bag, 41, foulFirst: true));
        Assert.Equal(40, WaterItems.Left(bag.Items[0]), 0.1f);
    }

    static (World World, NeedsSystem System, Care Care, CharacterId Helper, Person His, CharacterId Patient, Person Hers) Two(float apart)
    {
        var (world, system) = TestWorld.New();
        var settings = TestWorld.AllOn();
        var (voice, book) = (new Voice(), system.Book);
        var care = new Care(settings, book, voice, new Thirst(settings, book, voice), new Panic(book));
        CharacterId helper = TestWorld.Put(world), patient = TestWorld.Put(world);
        world.Characters.Next[patient.Slot].Position = new Vector3(apart, 0, 0);
        return (world, system, care, helper, book.Of(world.LastingIds.GetOrGive(helper)), patient, book.Of(world.LastingIds.GetOrGive(patient)));
    }

    [Fact]
    public void Comfort_calms_and_ends_a_panic_once_in_hours()
    {
        var (world, _, care, helper, _, patient, hers) = Two(20);
        (hers.Stress, hers.Panicking, hers.Moods[Moods.Gloom], hers.Moods[Moods.Anxiety]) = (95, true, 50, 50);
        var command = new CareCommand(helper, patient, Kindness.Comfort) { Tick = 0 };
        Assert.Null(care.Start(world, command));
        care.Update(world, 0.5f);

        Assert.False(hers.Panicking);
        Assert.Equal(70, hers.Stress);
        Assert.Equal((38f, 38f), (hers.Moods[Moods.Gloom], hers.Moods[Moods.Anxiety]));
        Assert.NotNull(care.Start(world, command));
    }

    [Fact]
    public void A_confident_friend_calms_more_and_a_frightened_one_cannot()
    {
        Person first = new() { Stress = 80 }, second = new() { Stress = 80 }, sure = new();
        sure.Moods[Moods.Confidence] = 60;
        Care.Comfort(first, null);
        Care.Comfort(second, sure);
        Assert.True(second.Stress < first.Stress);

        var (world, _, care, helper, his, patient, hers) = Two(20);
        (his.Stress, hers.Stress) = (75, 75);
        Assert.NotNull(care.Start(world, new CareCommand(helper, patient, Kindness.Comfort) { Tick = 0 }));
        Assert.NotNull(care.Start(world, new CareCommand(helper, helper, Kindness.Comfort) { Tick = 0 }));
    }

    [Fact]
    public void The_helper_walks_there_first_and_another_order_ends_it()
    {
        var (world, _, care, helper, _, patient, hers) = Two(300);
        hers.Stress = 60;
        var command = new CareCommand(helper, patient, Kindness.Comfort) { Tick = 0 };
        Assert.Null(care.Start(world, command));
        for (int k = 0; k < 10; k++) care.Update(world, 0.5f);
        Assert.Equal(60, hers.Stress);

        world.Characters.Next[helper.Slot].Position = new Vector3(290, 0, 0);
        care.Update(world, 0.5f);
        Assert.Equal(35, hers.Stress);

        (hers.Stress, hers.ComfortHours) = (60, 0);
        world.Characters.Next[helper.Slot].Position = default;
        Assert.Null(care.Start(world, command));
        care.Heard(world, [new MoveOrder([helper], new Vector3(-50, 0, 0)) { Tick = 0 }]);
        world.Characters.Next[helper.Slot].Position = new Vector3(290, 0, 0);
        care.Update(world, 0.5f);
        Assert.Equal(60, hers.Stress);
    }

    [Fact]
    public void Someone_out_cold_is_given_water()
    {
        var (world, _, care, helper, _, patient, hers) = Two(20);
        hers.Water = 0;
        var command = new CareCommand(helper, patient, Kindness.Water) { Tick = 0 };
        Assert.NotNull(care.Start(world, command));

        var bag = world.Characters.Cold(helper.Slot)!.Inventory = Bag(Canteen(60));
        TestWorld.MedicalOf(world, patient).KnockOut(60, []);
        Assert.NotNull(care.Start(world, command with { Kind = Kindness.Comfort }));
        Assert.Null(care.Start(world, command));
        care.Update(world, 0.5f);
        Assert.Equal((60f, 0f), (hers.Water, WaterItems.Left(bag.Items[0])));
    }

    [Fact]
    public void The_menu_offers_what_helps()
    {
        Assert.False(Care.Wants(new NeedsReading(100, 0, 10), Kindness.Comfort) || Care.Wants(new NeedsReading(100, 0, 10), Kindness.Water));
        Assert.True(Care.Wants(new NeedsReading(100, 0, 50), Kindness.Comfort) && Care.Wants(new NeedsReading(50, 0, 0), Kindness.Water));
        Assert.True(Care.Wants(new NeedsReading(100, 0, 0, Moods: new Vector3(0, 0, 45)), Kindness.Comfort));
        Assert.False(Care.Wants(new NeedsReading(null, null, null), Kindness.Water));
    }

    [Fact]
    public void The_order_crosses_the_network_and_the_hours_are_saved()
    {
        var order = new CareCommand(new CharacterId(3, 1), new CharacterId(9, 4), Kindness.Water) { Tick = 77 };
        using var stream = new MemoryStream();
        new CareCodec().Write(new BinaryWriter(stream), order);
        stream.Position = 0;
        Assert.Equal(order, new CareCodec().Read(new BinaryReader(stream), 77));

        var book = new PeopleBook();
        var person = book.Of(new LastingId(5));
        (person.TeaHours, person.CoolHours, person.ComfortHours) = (1, 2, 3);
        using var save = new MemoryStream();
        book.Write(save);
        save.Position = 0;
        var read = new PeopleBook();
        read.Read(save);
        var again = read.People.Single();
        Assert.Equal((1f, 2f, 3f), (again.TeaHours, again.CoolHours, again.ComfortHours));
    }
}
