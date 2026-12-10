using Meitou.Simulation;
using Meitou.Simulation.Ai;
using KenZzz.Effects;

namespace KenZzz.Stamina;

/// <summary>
/// The recovery coma (docs/kenzzz.md "Collapse"): a character awake at 0 stamina drops where it stands for <see cref="ComaSeconds"/> and wakes
/// with just enough stamina for a random 1 to 4 game hours of walking. A second collapse within three days makes it Exhausted for a day.
/// </summary>
public static class Collapse
{
    /// <summary>
    /// Seconds of the coma.
    /// </summary>
    public const float ComaSeconds = 30;

    /// <summary>
    /// The fewest game hours of walking the stamina left after a coma lasts.
    /// </summary>
    public const float FewestHours = 1;

    /// <summary>
    /// The most game hours of walking the stamina left after a coma lasts.
    /// </summary>
    public const float MostHours = 4;

    /// <summary>
    /// The game hours within which a second collapse exhausts.
    /// </summary>
    public const double ExhaustionWindowHours = 72;

    /// <summary>
    /// The game hours Exhausted lasts.
    /// </summary>
    public const double ExhaustedHours = 24;

    /// <summary>
    /// How much faster stamina drains while Exhausted.
    /// </summary>
    public const float ExhaustedDrain = 1.25f;

    /// <summary>
    /// Whether the character with <paramref name="sleeper"/> collapses now: at 0 stamina, awake and not resting.
    /// </summary>
    public static bool Due(Sleeper sleeper, CharacterCold cold) =>
        sleeper.Stamina <= 0 && !sleeper.Activity.Rests() && cold.Medical is { Incapacitated: false };

    /// <summary>
    /// Knocks the character in <paramref name="slot"/> out, gives it its waking stamina from <paramref name="roll"/> (a hash roll) and counts the
    /// collapse; a second within the window makes it Exhausted.
    /// </summary>
    public static void Fall(World world, int slot, Sleeper sleeper, ulong roll, KenZzzSettings settings)
    {
        var table = world.Characters;
        var medical = table.Cold(slot)!.Medical!;
        var knocks = new List<Meitou.Simulation.Bodies.MedicalEvent>();
        medical.KnockOut(ComaSeconds, knocks);
        if (knocks.Count > 0)
        {
            TaskStart.Stand(table, slot);
            table.Next[slot].Velocity = default;
        }

        sleeper.Stamina = WakingStamina(roll, settings);
        sleeper.InComa = true;
        Count(world, table.IdOf(slot), sleeper);
    }

    /// <summary>
    /// The stamina a coma leaves: enough for <see cref="FewestHours"/> to <see cref="MostHours"/> game hours of walking, by <paramref name="roll"/>.
    /// </summary>
    public static float WakingStamina(ulong roll, KenZzzSettings settings)
    {
        float hours = FewestHours + (MostHours - FewestHours) * Meitou.Simulation.Rng.Float(roll);
        return Math.Min(StaminaRates.Full, hours * -StaminaRates.PerHour(settings, Activity.Walking, overloaded: false));
    }

    /// <summary>
    /// Counts a collapse now, forgetting those older than the window; a second within it puts Exhausted on.
    /// </summary>
    static void Count(World world, CharacterId who, Sleeper sleeper)
    {
        double now = world.GameHours;
        sleeper.Collapses.RemoveAll(hour => now - hour > ExhaustionWindowHours);
        sleeper.Collapses.Add(now);
        if (sleeper.Collapses.Count < 2) return;

        SleepEffects.Rested.Remove(world, who);
        SleepEffects.Exhausted.Apply(world, who, ExhaustedHours);
        sleeper.SleptWell = false;
        sleeper.RestedShown = false;
    }
}
