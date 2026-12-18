using Meitou.Simulation;

namespace KenZzz.Network;

/// <summary>
/// Who plays (docs/kenzzz.md "Multiplayer"): in a shared game every clan is a faction of its own (the engine's <c>PlayerRoster</c>), so the
/// Auto-Sleep option, rent and the debug heal are each faction's own, never only the host's.
/// </summary>
public static class Played
{
    /// <summary>
    /// The faction of the seat that sent <paramref name="command"/> (seat 0: the host's), or -1 for a seat not at the world or with no faction yet.
    /// </summary>
    public static int SeatFaction(World world, SimCommand command) =>
        world.Players.SeatOf(command) is { Faction.Index: >= 0 and var faction } ? faction : -1;

    /// <summary>
    /// The money of <paramref name="faction"/>: a clan's own, the host's for the host's faction, none for a faction no human plays.
    /// </summary>
    public static long Money(World world, int faction)
    {
        if (world.Players.Of(faction) is { } played) return played.Money;
        return faction >= 0 && faction == world.Player.Faction ? world.Player.Money : 0;
    }

    /// <summary>
    /// Whether the debug "Auto heal" is on for <paramref name="faction"/>: a clan's own switch, the host's for the host's faction.
    /// </summary>
    public static bool AutoHeal(World world, int faction)
    {
        if (world.Players.Of(faction) is { } played) return played.AutoHeal;
        return faction >= 0 && faction == world.Player.Faction && world.Player.AutoHeal;
    }
}
