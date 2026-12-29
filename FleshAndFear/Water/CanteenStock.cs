using FleshAndFear.Weather;
using Meitou.Simulation;
using Meitou.Simulation.Items;
using Meitou.Simulation.Population;
using Meitou.Simulation.Trading;

namespace FleshAndFear.Water;

/// <summary>
/// Whoever sells water sells what goes with it: on top of what the vendor lists roll, a shop with water on its counter has a canteen, tea and a
/// cooling cloth, so nobody searches town after town.
/// </summary>
public sealed class CanteenStock(PopulationData? data) : IStockFillFilter
{
    /// <summary>
    /// What such a shop has at least, and how many.
    /// </summary>
    static readonly (string Record, int Count)[] Goods = [(WaterItems.Canteen, 1), (Remedies.Tea, 3), (Remedies.Cloth, 1)];

    public void Filter(World world, in StockFill fill, List<ItemInstance> units)
    {
        if (fill.Home) return;

        foreach (var (record, count) in Goods.Where(g => Wants(units, g.Record)).ToArray())
            for (int k = 0; k < count; k++)
                if (data?.Items.Create(record, 1) is { } unit) units.Add(unit);
    }

    /// <summary>
    /// Whether <paramref name="units"/> have water but no <paramref name="record"/>.
    /// </summary>
    public static bool Wants(IReadOnlyList<ItemInstance> units, string record) =>
        units.Any(u => u.Record is WaterItems.Jug or WaterItems.Barrel) && units.All(u => u.Record != record);
}
