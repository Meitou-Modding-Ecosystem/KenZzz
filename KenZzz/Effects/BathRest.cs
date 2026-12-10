using KenZzz.Stamina;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;

namespace KenZzz.Effects;

/// <summary>
/// Rest from the Bathhouse mod (docs/kenzzz.md "Baths and massages"), found by effect id with no reference to it: a fresh <c>bathhouse.soothed</c>
/// (a soak) or <c>bathhouse.massaged</c> (a massage) is seen when its time left jumps up since the last update.
/// </summary>
public static class BathRest
{
    /// <summary>
    /// The Bathhouse soak's effect id.
    /// </summary>
    public const string SoothedId = "bathhouse.soothed";

    /// <summary>
    /// The Bathhouse massage's effect id.
    /// </summary>
    public const string MassagedId = "bathhouse.massaged";

    /// <summary>
    /// The time left kept for an effect the character does not have.
    /// </summary>
    public const long Absent = -2;

    /// <summary>
    /// How many ticks the time left must grow by to count as fresh: more than the ticks between two updates, so a timer that only counts down
    /// never does.
    /// </summary>
    public const long FreshMargin = StaminaSystem.UpdateTicks * 2;

    /// <summary>
    /// Restores stamina and starts the relief from Tired for each soak or massage that is fresh since the last update.
    /// </summary>
    public static void Take(World world, CharacterId who, Sleeper sleeper, KenZzzSettings settings)
    {
        long soothed = sleeper.SoothedTicks, massaged = sleeper.MassagedTicks;
        bool soak = Fresh(StatusEffects.Find(SoothedId)?.On(world, who), ref soothed);
        bool massage = Fresh(StatusEffects.Find(MassagedId)?.On(world, who), ref massaged);
        sleeper.SoothedTicks = soothed;
        sleeper.MassagedTicks = massaged;

        if (soak) Restore(world, sleeper, settings.BathStamina, settings);
        if (massage) Restore(world, sleeper, settings.MassageStamina, settings);
    }

    /// <summary>
    /// Whether <paramref name="active"/> is fresh against the time left seen at the last update; keeps its time left in <paramref name="seen"/>.
    /// </summary>
    public static bool Fresh(ActiveStatusEffect? active, ref long seen)
    {
        long now = active is { } a ? Math.Max(a.TicksLeft, Absent) : Absent;
        bool fresh = now >= 0 && now > seen + FreshMargin;
        seen = now;
        return fresh;
    }

    /// <summary>
    /// Adds <paramref name="stamina"/> and holds off Tired for the relief hours from now.
    /// </summary>
    static void Restore(World world, Sleeper sleeper, float stamina, KenZzzSettings settings)
    {
        sleeper.Stamina = Math.Clamp(sleeper.Stamina + stamina, 0, StaminaRates.Full);
        sleeper.ReliefUntil = Math.Max(sleeper.ReliefUntil, world.GameHours + settings.ReliefHours);
    }
}
