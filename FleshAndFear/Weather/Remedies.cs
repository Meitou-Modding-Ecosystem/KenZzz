using FleshAndFear.Mind;
using FleshAndFear.Needs;
using FleshAndFear.Water;
using Meitou.Data.Fcs;
using Meitou.Modding;
using Meitou.Simulation.Items;

namespace FleshAndFear.Weather;

/// <summary>
/// What water does against the weather: tea brewed at a fire keeps the cold off for hours and calms, and a wet cloth keeps the heat off. A right click
/// uses one.
/// </summary>
public static class Remedies
{
    /// <summary>
    /// The records: a pouch of tea, used up, and a cloth, wetted again and again.
    /// </summary>
    public const string Tea = "tea-FleshAndFear.mod", Cloth = "cloth-FleshAndFear.mod";

    /// <summary>
    /// The water each takes, and what of the tea's quenches.
    /// </summary>
    public const float TeaWater = 20, ClothWater = 15, TeaQuenches = 15;

    /// <summary>
    /// The game hours each lasts, and the hours left under which another may follow.
    /// </summary>
    public const float TeaHours = 4, ClothHours = 3, Again = 1;

    /// <summary>
    /// How much cold or heat of the surroundings each keeps off, what it changes at once, and what tea takes off the stress.
    /// </summary>
    public const float KeepsOff = 25, AtOnce = 15, TeaCalms = 10;

    /// <summary>
    /// How near the fire has to be to brew, and how hot someone or its surroundings has to be to want a wet cloth.
    /// </summary>
    const float Brews = 0.5f, Hot = 15;

    /// <summary>
    /// Adds both records and puts them on sale.
    /// </summary>
    public static void AddItems(ModDataContext context)
    {
        Goods.Add(context, "951300", material =>
        {
            var tea = Goods.Record(Tea, "Tea", "Dried leaves for one hot cup. Right-click by a fire with water at hand: it warms for hours and calms. Foul water will do.",
                "fleshandfear_tea.mesh", material);
            if (material is not null) Goods.Frame(tea, 0.45f, -0.75f, 15, 90);
            (tea.Ints["stackable"], tea.Ints["value"], tea.Floats["weight kg"]) = (5, 60, 0.2f);
            return tea;
        });
        Goods.Add(context, "951400", material =>
        {
            var cloth = Goods.Record(Cloth, "Cooling Cloth",
                "Worn wet around the neck, it keeps the heat off for hours. Right-click to wet it from what you carry, foul water first, or for free at a well or in water.",
                "fleshandfear_cloth.mesh", material);
            if (material is not null) Goods.Frame(cloth, 0.55f, -0.3f, 35, 65);
            return cloth;
        });
    }

    /// <summary>
    /// The person brews and drinks a cup; what it says of it, <see cref="Voice.Topic.Tea"/> when it did.
    /// </summary>
    public static Voice.Topic Brew(Person person, FleshAndFearSettings settings, Inventory inventory, in Surroundings around)
    {
        if (person.TeaHours > Again) return Voice.Topic.TeaEnough;
        if (around.Fire < Brews) return Voice.Topic.TeaNeedsFire;
        if (settings.Thirst && !around.Well && !Thirst.Spend(inventory, TeaWater, foulFirst: true)) return Voice.Topic.NeedsWater;

        person.TeaHours = TeaHours;
        person.Heat = person.Heat < 0 ? MathF.Min(person.Heat + AtOnce, 0) : person.Heat;
        person.Stress = MathF.Max(person.Stress - TeaCalms, 0);
        if (settings.Thirst) person.Water = MathF.Min(person.Water + TeaQuenches, Rates.Full);
        return Voice.Topic.Tea;
    }

    /// <summary>
    /// The person wets its cloth and puts it on; what it says of it, <see cref="Voice.Topic.Cooled"/> when it did.
    /// </summary>
    public static Voice.Topic Wet(Person person, FleshAndFearSettings settings, Inventory inventory, in Surroundings around)
    {
        if (person.CoolHours > Again || person.Heat < 0 || person.Heat < Hot && person.Around < Hot) return Voice.Topic.NotHot;
        bool free = around.Well || around.Water > 0 && !around.AcidWater;
        if (settings.Thirst && !free && !Thirst.Spend(inventory, ClothWater, foulFirst: true)) return Voice.Topic.NeedsWater;

        person.CoolHours = ClothHours;
        person.Heat = person.Heat > 0 ? MathF.Max(person.Heat - AtOnce, 0) : person.Heat;
        return Voice.Topic.Cooled;
    }

    /// <summary>
    /// The surroundings' <paramref name="pull"/> on the person with what the tea and the cloth keep off; neither turns cold into heat or heat into cold.
    /// </summary>
    public static float Ease(Person person, float pull) =>
        pull < 0 && person.TeaHours > 0 ? MathF.Min(pull + KeepsOff, 0) : pull > 0 && person.CoolHours > 0 ? MathF.Max(pull - KeepsOff, 0) : pull;

    /// <summary>
    /// Lets both wear off.
    /// </summary>
    public static void Pass(Person person, float hours) =>
        (person.TeaHours, person.CoolHours) = (MathF.Max(person.TeaHours - hours, 0), MathF.Max(person.CoolHours - hours, 0));
}
