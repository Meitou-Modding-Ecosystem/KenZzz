using System.Numerics;
using FleshAndFear.Animations;
using FleshAndFear.Mind;
using FleshAndFear.Needs;
using FleshAndFear.Weather;
using Meitou.Simulation;
using Meitou.Simulation.Items;

namespace FleshAndFear.Water;

/// <summary>
/// How people find water by themselves (docs/flesh-and-fear.md "Water"): they drink what they carry when thirsty, drink and fill their canteen at
/// wells and in open water where they stand, boil foul water at a fire, and give to a companion who is drying out.
/// </summary>
public sealed class Thirst(FleshAndFearSettings settings, PeopleBook book, Voice voice)
{
    /// <summary>
    /// The water at which someone drinks from what it carries, from a well or a pool it stands at, and foul water; and what it drinks up to.
    /// </summary>
    public const float DrinksAt = 40, SipsAt = 90, DrinksFoulAt = 25, Enough = 95;

    /// <summary>
    /// The water at which companions help, how much they give and from how far.
    /// </summary>
    public const float NeedsHelpAt = 10, Gift = 25, GiftReach = 100;

    /// <summary>
    /// The canteen's rest at which it is filled with foul water: better than none, but not on top of good water.
    /// </summary>
    const float NearlyEmpty = 25;

    /// <summary>
    /// The least water worth stopping for.
    /// </summary>
    const float Sip = 5;

    /// <summary>
    /// The water a canteen catches in an hour of heavy rain.
    /// </summary>
    const float RainCatch = 20;

    /// <summary>
    /// Game hours beside a fire that make foul water good, and how near the fire has to be.
    /// </summary>
    public const float BoilHours = 0.25f;

    /// <inheritdoc cref="BoilHours"/>
    const float BoilWarmth = 0.5f;

    /// <summary>
    /// The chance that foul water makes ill, and the game hours it lasts.
    /// </summary>
    public const float SickChance = 0.35f, SickHours = 12;

    /// <summary>
    /// The speed above which someone is on the move: nobody drinks from a well or a pool in passing.
    /// </summary>
    const float Still = 2;

    /// <summary>
    /// Lets the person in <paramref name="slot"/> see to its water for <paramref name="hours"/>.
    /// </summary>
    public void Update(World world, int slot, CharacterCold cold, Person person, in Surroundings around, bool danger, float hours)
    {
        person.SickHours = MathF.Max(person.SickHours - hours, 0);
        if (cold.Inventory is not { } inventory) return;

        CatchRain(inventory, around, hours);
        if (cold.Medical is not { Unconscious: false } || cold.InCombat || person.Panicking)
        {
            person.BoilHours = 0;
            if (person.Water <= NeedsHelpAt) AskForHelp(world, slot, person);
            return;
        }

        bool still = world.Characters.Next[slot].Velocity.LengthSquared() < Still * Still;
        if (still && cold.CarriedBy.IsNone) UsePlace(world, slot, cold, person, inventory, around);
        Boil(world, slot, person, inventory, still && !danger && around.Fire >= BoilWarmth, hours);

        if (person.Water <= DrinksAt) DrinkCarried(world, slot, cold, person, inventory);
        if (person.Water <= NeedsHelpAt) AskForHelp(world, slot, person);
    }

    /// <summary>
    /// Rain fills every canteen carried in the open; acid rain is no water.
    /// </summary>
    static void CatchRain(Inventory inventory, in Surroundings around, float hours)
    {
        if (around.Rain <= 0 || around.AcidRain) return;

        foreach (var canteen in WaterItems.Canteens(inventory)) WaterItems.Fill(canteen, RainCatch * around.Rain * hours, dirty: false);
    }

    /// <summary>
    /// Drinks and fills up at the well or in the water the person stands at.
    /// </summary>
    void UsePlace(World world, int slot, CharacterCold cold, Person person, Inventory inventory, in Surroundings around)
    {
        if (around.Well)
        {
            if (person.Water < SipsAt) Drink(world, slot, cold, person, Rates.Full - person.Water, dirty: false, fromGround: true);
            foreach (var canteen in WaterItems.Canteens(inventory))
            {
                // Foul water is poured out first.
                if (WaterItems.Dirty(canteen)) canteen.Charges = 0;
                WaterItems.Mark(canteen, dirty: false);
                WaterItems.Fill(canteen, WaterItems.CanteenHolds, dirty: false);
            }

            return;
        }

        // Out of one's depth there is only swimming.
        if (around.Water is not (1 or 2)) return;

        if (around.AcidWater)
        {
            if (person.Water <= DrinksAt) voice.Say(world, slot, Voice.Topic.AcidWater);
            return;
        }

        foreach (var canteen in WaterItems.Canteens(inventory))
            if (WaterItems.Left(canteen) <= NearlyEmpty) WaterItems.Fill(canteen, WaterItems.CanteenHolds, dirty: true);
        if (person.Water <= DrinksFoulAt && WaterItems.Best(inventory, evenDirty: false) is null)
            Drink(world, slot, cold, person, Enough - person.Water, dirty: true, fromGround: true);
    }

    /// <summary>
    /// Foul water in the canteens turns good after a while beside a fire.
    /// </summary>
    void Boil(World world, int slot, Person person, Inventory inventory, bool atFire, float hours)
    {
        var foul = atFire ? WaterItems.Canteens(inventory).Where(WaterItems.Dirty).ToList() : [];
        person.BoilHours = foul.Count > 0 ? person.BoilHours + hours : 0;
        if (person.BoilHours < BoilHours) return;

        person.BoilHours = 0;
        foreach (var canteen in foul) WaterItems.Mark(canteen, dirty: false);
        voice.Say(world, slot, Voice.Topic.Boiled);
    }

    /// <summary>
    /// Drinks from the best the person carries, then the next best, until it has enough; foul water only when it is that bad. The few drops rain
    /// leaves in a canteen are not worth a stop before it gets desperate.
    /// </summary>
    void DrinkCarried(World world, int slot, CharacterCold cold, Person person, Inventory inventory)
    {
        if (person.Water > NeedsHelpAt && inventory.All().Sum(WaterItems.Left) < Sip) return;

        while (person.Water < Enough - 1 && WaterItems.Best(inventory, person.Water <= DrinksFoulAt) is { } item)
            DrinkFrom(world, slot, cold, person, inventory, item);
    }

    /// <summary>
    /// Drinks from <paramref name="item"/>; what a jug holds too much goes into the canteens.
    /// </summary>
    void DrinkFrom(World world, int slot, CharacterCold cold, Person person, Inventory inventory, ItemInstance item)
    {
        bool dirty = WaterItems.Dirty(item);
        float wanted = MathF.Max(Enough - person.Water, 0), taken = WaterItems.Take(inventory, item, wanted), drunk = MathF.Min(taken, wanted);
        Drink(world, slot, cold, person, drunk, dirty, fromGround: false);
        Pour(inventory, taken - drunk);
    }

    /// <summary>
    /// Pours good water into the clean canteens until it is gone or they are full.
    /// </summary>
    static void Pour(Inventory inventory, float points)
    {
        foreach (var canteen in WaterItems.Canteens(inventory))
        {
            if (points <= 0) return;
            if (WaterItems.Dirty(canteen)) continue;

            float room = MathF.Min(WaterItems.CanteenHolds - WaterItems.Left(canteen), points);
            WaterItems.Fill(canteen, room, dirty: false);
            points -= room;
        }
    }

    void Drink(World world, int slot, CharacterCold cold, Person person, float points, bool dirty, bool fromGround)
    {
        if (points <= 0) return;

        person.Water = MathF.Min(person.Water + points, Rates.Full);
        AnimationPlayer.Play(world, cold, AnimationSlot.Named(fromGround ? "ff_drink_ground" : "ff_drink"));
        if (!dirty) return;

        if (person.SickHours > 0 || !Sickens(world.Seed, cold.LastingId.Value, world.Tick)) return;

        person.SickHours = SickHours;
        voice.Say(world, slot, Voice.Topic.Sick);
    }

    /// <summary>
    /// Whether foul water drunk at <paramref name="tick"/> makes the person with the lasting id <paramref name="who"/> ill.
    /// </summary>
    public static bool Sickens(ulong seed, ulong who, long tick) => Rng.Float(Rng.Hash(seed, who, RngPurpose.Body, (ulong)tick)) < SickChance;

    /// <summary>
    /// The nearest companion with water, awake and not in a fight, gives some.
    /// </summary>
    void AskForHelp(World world, int slot, Person person)
    {
        var table = world.Characters;
        var here = table.Next[slot].Position;
        var mine = table.Cold(slot)!;
        int helper = -1;
        float nearest = GiftReach * GiftReach;
        for (int other = 0; other < table.Next.Length; other++)
        {
            if (other == slot || !table.Next[other].Alive || table.Cold(other) is not { } cold || cold.Faction != mine.Faction || !cold.IsPlayer) continue;
            if (cold is not { InCombat: false, Medical: { Dead: false, Unconscious: false }, Inventory: { } its } || Best(its, person) is null) continue;

            // Nobody gives away what it is dying for itself.
            if (book.Find(cold.LastingId) is { } giver && giver.Water <= NeedsHelpAt) continue;

            float distance = Vector3.DistanceSquared(table.Next[other].Position, here);
            if (distance < nearest) (helper, nearest) = (other, distance);
        }

        if (helper < 0) return;

        var inventory = table.Cold(helper)!.Inventory!;
        var item = Best(inventory, person)!;
        bool dirty = WaterItems.Dirty(item);
        float taken = WaterItems.Take(inventory, item, Gift);
        Drink(world, slot, mine, person, taken, dirty, fromGround: false);
        AnimationPlayer.Play(world, table.Cold(helper)!, AnimationSlot.Named("ff_drink"));
        voice.Say(world, helper, Voice.Topic.Giving);
    }

    /// <summary>
    /// The one in <paramref name="helper"/> gives the thirsty <paramref name="person"/> as much as it can drink, foul water when there is no other.
    /// </summary>
    public void Give(World world, int helper, int slot, Person person)
    {
        var table = world.Characters;
        var inventory = table.Cold(helper)!.Inventory!;
        if (WaterItems.Best(inventory, evenDirty: true) is not { } item) return;

        bool dirty = WaterItems.Dirty(item);
        float wanted = Enough - person.Water, taken = WaterItems.Take(inventory, item, wanted), drunk = MathF.Min(taken, wanted);
        Drink(world, slot, table.Cold(slot)!, person, drunk, dirty, fromGround: false);
        Pour(inventory, taken - drunk);
        AnimationPlayer.Play(world, table.Cold(helper)!, AnimationSlot.Named("ff_drink"));
        voice.Say(world, helper, Voice.Topic.Giving);
    }

    /// <summary>
    /// Takes <paramref name="points"/> of water out of <paramref name="inventory"/> for something else than drinking, foul water before good with
    /// <paramref name="foulFirst"/>; false, and nothing taken, when there is less.
    /// </summary>
    public static bool Spend(Inventory inventory, float points, bool foulFirst)
    {
        if (inventory.All().Sum(WaterItems.Left) < points) return false;

        while (points > 0.01f)
        {
            var item = (foulFirst ? WaterItems.Canteens(inventory).FirstOrDefault(c => WaterItems.Dirty(c) && WaterItems.Left(c) > 0) : null)
                ?? WaterItems.Best(inventory, evenDirty: true);
            if (item is null) return false;

            float taken = WaterItems.Take(inventory, item, points);
            Pour(inventory, taken - points);
            points -= taken;
        }

        return true;
    }

    /// <summary>
    /// What a companion offers <paramref name="person"/>: foul water only to someone with none left.
    /// </summary>
    static ItemInstance? Best(Inventory inventory, Person person) => WaterItems.Best(inventory, evenDirty: person.Water <= 0);

    /// <summary>
    /// A right click on something with water: its owner drinks, or tops up its canteen from a jug or barrel. False leaves the click to the game,
    /// which wears a canteen or takes it off.
    /// </summary>
    public bool Use(World world, int slot, CharacterCold cold, Person person, Inventory inventory, ItemInstance item)
    {
        if (!settings.Thirst || cold.Medical is not { Unconscious: false } || WaterItems.Left(item) <= 0) return false;

        bool canteen = item.Record == WaterItems.Canteen;
        if (canteen && item.Section != WaterItems.Section) return false;

        if (person.Water < SipsAt)
        {
            DrinkFrom(world, slot, cold, person, inventory, item);
            return true;
        }

        float room = canteen ? 0 : WaterItems.Canteens(inventory).Where(c => !WaterItems.Dirty(c)).Sum(c => WaterItems.CanteenHolds - WaterItems.Left(c));
        if (room < 1) return false;

        Pour(inventory, WaterItems.Take(inventory, item, room));
        return true;
    }
}
