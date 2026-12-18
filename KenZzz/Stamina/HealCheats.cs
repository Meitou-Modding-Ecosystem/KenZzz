using Meitou.Simulation;

namespace KenZzz.Stamina;

/// <summary>
/// The game's debug heals restore stamina too (docs/kenzzz.md "Heal cheats"): "Auto heal" keeps every player character at full stamina, and a
/// one-off heal fills the healed characters'.
/// </summary>
public static class HealCheats
{
    /// <summary>
    /// Whether "Auto heal" (F10, or the console's gigachad mode) holds the character at full stamina: one of a player's, with its own faction's
    /// switch on.
    /// </summary>
    public static bool AutoHeals(World world, CharacterCold cold) => cold.IsPlayer && Network.Played.AutoHeal(world, cold.Faction);

    /// <summary>
    /// Fills the stamina of every tracked character <paramref name="heal"/> heals.
    /// </summary>
    public static void Restore(World world, StaminaBook book, DebugHeal heal)
    {
        foreach (var who in heal.Characters)
        {
            if (!world.Characters.IsAlive(who)) continue;
            if (book.Find(world.LastingIds.GetOrGive(who)) is { } sleeper) sleeper.Stamina = StaminaRates.Full;
        }
    }
}
