using Meitou.Data;
using Meitou.Data.Fcs;
using Meitou.Modding;
using Meitou.Simulation.Items;

namespace FleshAndFear.Water;

/// <summary>
/// The things that hold water: the mod's canteen, and the Water Jug and the barrel of Water the game already sells and loots. Water is counted in
/// points of <see cref="Needs.Person.Water"/>.
/// </summary>
public static class WaterItems
{
    /// <summary>
    /// The records: the canteen's own, and the game's jug and barrel.
    /// </summary>
    public const string Canteen = "canteen-FleshAndFear.mod", Jug = "12617-nodes_otto.mod", Barrel = "1914-gamedata.base";

    /// <summary>
    /// The points each holds when full.
    /// </summary>
    public const float CanteenHolds = 100, JugHolds = 50, BarrelHolds = 300;

    /// <summary>
    /// The inventory section a canteen is worn in, and its FCS <c>slot</c>.
    /// </summary>
    public const string Section = "canteen";

    /// <inheritdoc cref="Section"/>
    public const int Slot = 15;

    /// <summary>
    /// The mark of a canteen of foul water, and what starts the mark of a barrel's rest.
    /// </summary>
    const string DirtyMark = "dirty", LeftMark = "left:";

    /// <summary>
    /// The canteen's own mesh, made from ItemModels/canteen.glb when the mod is deployed.
    /// </summary>
    const string Mesh = "fleshandfear_canteen.mesh";

    /// <summary>
    /// The mesh a worn canteen is drawn with, found by <see cref="AddCanteen"/>.
    /// </summary>
    public static string WornMesh { get; private set; } = Path.GetFileName(Goods.StandIn);

    /// <summary>
    /// Adds the canteen's record and puts it on sale.
    /// </summary>
    public static void AddCanteen(ModDataContext context) => WornMesh = Path.GetFileName(Goods.Add(context, "950000", Record));

    /// <summary>
    /// The canteen's ITEM record, with its own model (<paramref name="material"/> is its record) or without (null).
    /// </summary>
    public static FcsRecord Record(string? material)
    {
        var item = Goods.Record(Canteen, "Canteen", "Holds water for two days and a half of walking. Worn, it is drunk from when its owner gets thirsty. "
            + "Fill it at a well, from a jug, in the rain, or in open water, which should be boiled by a fire first.", Mesh, material);
        // Frames the model, 2.4 units tall and standing on its lowest point, in its icon, turned a little to the side.
        if (material is not null)
            Goods.Frame(item, 0.66f, -1.2f, 0, 115);
        (item.Ints["slot"], item.Ints["value"]) = (Slot, 250);
        (item.Floats["charges"], item.Floats["weight kg"]) = (CanteenHolds, 1.5f);
        return item;
    }

    /// <summary>
    /// The points of water left in <paramref name="item"/>; 0 for anything else.
    /// </summary>
    public static float Left(ItemInstance item) => item.Record switch
    {
        Canteen => Math.Clamp(item.Charges, 0, CanteenHolds),
        Jug => JugHolds,
        Barrel => LeftInBarrel(item.TagOf(FleshAndFearMod.Id)),
        _ => 0,
    };

    /// <summary>
    /// The points left in a barrel with <paramref name="mark"/>, the mod's on it.
    /// </summary>
    public static float LeftInBarrel(string mark) =>
        mark.StartsWith(LeftMark, StringComparison.Ordinal) && int.TryParse(mark.AsSpan(LeftMark.Length), out int left) ? left : BarrelHolds;

    /// <summary>
    /// Whether <paramref name="item"/> holds foul water.
    /// </summary>
    public static bool Dirty(ItemInstance item) => IsDirty(item.TagOf(FleshAndFearMod.Id));

    /// <summary>
    /// Whether the mod's mark on an item says its water is foul.
    /// </summary>
    public static bool IsDirty(string mark) => mark == DirtyMark;

    /// <summary>
    /// Pours <paramref name="points"/> of water into the canteen; foul water makes all of it foul, and an empty one is as clean as what comes in.
    /// </summary>
    public static void Fill(ItemInstance canteen, float points, bool dirty)
    {
        dirty |= Dirty(canteen) && Left(canteen) > 0;
        canteen.Charges = MathF.Min(Left(canteen) + points, CanteenHolds);
        Mark(canteen, dirty);
    }

    /// <summary>
    /// Marks the canteen's water as foul or clean.
    /// </summary>
    public static void Mark(ItemInstance canteen, bool dirty)
    {
        if (Dirty(canteen) != dirty) canteen.SetTag(FleshAndFearMod.Id, dirty ? DirtyMark : "");
    }

    /// <summary>
    /// Takes up to <paramref name="points"/> out of <paramref name="item"/> in <paramref name="inventory"/> and answers how much came. A jug is
    /// emptied whole and gone, whatever was asked; a barrel is gone with its last drop; a canteen stays.
    /// </summary>
    public static float Take(Inventory inventory, ItemInstance item, float points)
    {
        if (item.Record == Jug) return inventory.RemoveOne(item) ? JugHolds : 0;

        float left = Left(item), taken = MathF.Min(left, points);
        if (item.Record == Canteen)
        {
            item.Charges = left - taken;
            if (item.Charges <= 0) Mark(item, dirty: false);
        }
        else if (item.Record == Barrel)
        {
            // Whole points, so the mark reads the same on every machine.
            taken = MathF.Min(MathF.Ceiling(taken), left);
            if (taken >= left) inventory.RemoveOne(item);
            else item.SetTag(FleshAndFearMod.Id, $"{LeftMark}{(int)(left - taken)}");
        }

        return taken;
    }

    /// <summary>
    /// The canteens in <paramref name="inventory"/>, the worn one first.
    /// </summary>
    public static IEnumerable<ItemInstance> Canteens(Inventory inventory) =>
        inventory.All().Where(i => i.Record == Canteen).OrderBy(i => i.Section == Section ? 0 : 1);

    /// <summary>
    /// What there is to drink in <paramref name="inventory"/>, best first: clean canteens, jugs, barrels, then foul canteens.
    /// </summary>
    public static ItemInstance? Best(Inventory inventory, bool evenDirty)
    {
        ItemInstance? best = null;
        int rank = int.MaxValue;
        foreach (var item in inventory.All())
        {
            if (Left(item) <= 0) continue;

            int its = item.Record switch { Jug => 2, Barrel => 3, _ => Dirty(item) ? 4 : item.Section == Section ? 0 : 1 };
            if (its < rank && (its < 4 || evenDirty)) (best, rank) = (item, its);
        }

        return best;
    }
}
