using Meitou.Data.Characters;
using Meitou.Data.Fcs;
using Meitou.Modding;

namespace FleshAndFear.Water;

/// <summary>
/// What the mod's own items share: a record with a model of ItemModels, or one of the game's in its place, and the shops that sell them.
/// </summary>
public static class Goods
{
    /// <summary>
    /// The game's jug, drawn for an item whose own model was not made.
    /// </summary>
    public const string StandIn = "data/items/meshes/Item_Water_Jug.mesh";

    /// <summary>
    /// The vendor lists that get them, with their weight there: bars, farm shops and general trade, and now and then a camp's or house's loot.
    /// </summary>
    static readonly (string List, int Weight)[] Sellers =
    [
        ("1973-gamedata.base", 60), ("1533531-__world reactions Slavers.mod", 60), ("43937-rebirth.mod", 40), ("1386-gamedata.base", 60),
        ("16853-gamedata.base", 20), ("44870-rebirth.mod", 40), ("42076-rebirth.mod", 40),
    ];

    /// <summary>
    /// Adds the item <paramref name="record"/> makes of its material record, whose number is <paramref name="material"/> (given null when the model was not
    /// made), and puts it on sale; answers its mesh.
    /// </summary>
    public static string Add(ModDataContext context, string material, Func<string?, FcsRecord> record)
    {
        string own = $"{material}-FleshAndFear.mod";
        bool made = context.Data.Find(own) is not null;
        var item = record(made ? own : null);
        if (!made && context.Data.Find(WaterItems.Jug)?.GetPath("icon") is { Length: > 0 } icon)
        {
            item.Bools["auto icon image"] = false;
            item.Filenames["icon"] = icon;
        }

        context.Apply(item);
        foreach (var (list, weight) in Sellers)
            if (context.Data.Find(list) is not null) context.Edit(list).References["items"] = [new FcsReference(item.StringId, weight, 0, 0)];
        return item.Filenames["mesh"];
    }

    /// <summary>
    /// An ITEM record of two cells by two that is nothing but its name, drawn with <paramref name="mesh"/> when it has a <paramref name="material"/>.
    /// </summary>
    public static FcsRecord Record(string id, string name, string description, string mesh, string? material)
    {
        var item = new FcsRecord { StringId = id, RecordType = FcsRecordType.Item, Name = name };
        item.Strings["description"] = description;
        item.Filenames["mesh"] = item.Filenames["ground mesh"] = material is null ? StandIn : mesh;
        item.Filenames["physics file"] = "data/items/meshes/Item_Generic.xml";
        if (material is not null) item.References["material"] = [new FcsReference(material, 0, 0, 0)];
        foreach (var (key, value) in new[]
        {
            ("inventory footprint width", 2), ("inventory footprint height", 2), ("inventory sound", 15), ("item function", 0), ("persistent", 0),
            ("production time", 4), ("slot", (int)AttachSlot.None), ("stackable", 1), ("value", 50),
        }) item.Ints[key] = value;
        foreach (var (key, value) in new[] { ("charges", 0f), ("profitability", 0.4f), ("quality", 1f), ("weight kg", 0.5f) }) item.Floats[key] = value;
        foreach (var (key, value) in new[]
        {
            ("artifact", false), ("auto icon image", true), ("food crop", false), ("has collision", true), ("trade item", false),
        }) item.Bools[key] = value;
        return item;
    }

    /// <summary>
    /// Frames the item's own model in its icon: <paramref name="zoom"/> with the model's height, <paramref name="lift"/> down by half of it, and turned.
    /// </summary>
    public static void Frame(FcsRecord item, float zoom, float lift, float pitch, float yaw)
    {
        foreach (var (key, value) in new[] { ("icon zoom", zoom), ("icon offset V", lift), ("icon offset pitch", pitch), ("icon offset yaw", yaw) })
            item.Floats[key] = value;
    }
}
