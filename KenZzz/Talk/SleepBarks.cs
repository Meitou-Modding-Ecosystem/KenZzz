using GutenStructure.Localisation;
using KenZzz.Effects;
using KenZzz.Stamina;
using Meitou.Simulation;

namespace KenZzz.Talk;

/// <summary>
/// Picks a bark when a player character turns Drowsy, turns Spent or wakes from the recovery coma (docs/kenzzz.md "Barks"), at most one per
/// character every <see cref="QuietHours"/> game hours. Display only: nothing here is saved or hashed.
/// </summary>
public static class SleepBarks
{
    /// <summary>
    /// Game hours a character stays quiet after a bark.
    /// </summary>
    public const double QuietHours = 6;

    /// <summary>
    /// The line the character says now, or null; <paramref name="roll"/> (a hash roll) picks among the lines. Keeps the tier and the coma it saw.
    /// </summary>
    public static string? Next(World world, CharacterCold cold, Sleeper sleeper, ulong roll)
    {
        int tier = SleeperEffects.TiredStacks(sleeper.Stamina);
        int before = sleeper.BarkTier;
        sleeper.BarkTier = tier;

        bool woke = sleeper.InComa && cold.Medical is { Unconscious: false };
        if (cold.Medical is { Unconscious: false }) sleeper.InComa = false;

        var lines = Lines(before, tier, woke);
        if (lines is null || !cold.IsPlayer || world.GameHours - sleeper.LastBark < QuietHours) return null;

        sleeper.LastBark = world.GameHours;
        return ModText.Get(lines[(int)(roll % (ulong)lines.Length)]);
    }

    /// <summary>
    /// The lines for a change from tier <paramref name="before"/> (-1: not seen yet, so no change) to <paramref name="tier"/>, or for waking.
    /// </summary>
    static string[]? Lines(int before, int tier, bool woke)
    {
        if (woke) return SleepLines.Waking;
        if (before < 0 || tier <= before) return null;
        if (tier == 3) return SleepLines.Spent;
        return before == 0 ? SleepLines.Drowsy : null;
    }
}
