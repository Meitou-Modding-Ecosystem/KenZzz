using KenZzz.Stamina;
using Meitou.Simulation;

namespace KenZzz.Effects;

/// <summary>
/// Puts the derived effects on from a sleeper's stamina (docs/kenzzz.md "Effects"): Tired by tier and Well rested, again every
/// <see cref="EveryTicks"/> ticks for <see cref="Hours"/>, so they lapse when the mod is gone and a cure that removes them gives relief until then;
/// at once when the tier changes.
/// </summary>
public static class SleeperEffects
{
    /// <summary>
    /// Ticks between two puttings on: 825 ticks, a quarter of a game hour (a multiple of <see cref="StaminaSystem.UpdateTicks"/>).
    /// </summary>
    public const int EveryTicks = 825;

    /// <summary>
    /// The game hours each putting on lasts, a little longer than <see cref="EveryTicks"/>.
    /// </summary>
    public const double Hours = 0.3;

    /// <summary>
    /// The stamina a real bed must bring a sleeper to for Well rested.
    /// </summary>
    public const float RestedFrom = 90;

    /// <summary>
    /// The stamina below which Well rested ends.
    /// </summary>
    public const float RestedUntil = 80;

    /// <summary>
    /// The Tired stacks at <paramref name="stamina"/> (rounded up, as the bar shows it): 1 at 40 or less, 2 at 20, 3 at 5.
    /// </summary>
    public static int TiredStacks(float stamina) => (int)MathF.Ceiling(stamina) switch
    {
        <= 5 => 3,
        <= 20 => 2,
        <= 40 => 1,
        _ => 0,
    };

    /// <summary>
    /// Starts Well rested once a real bed brings the sleeper to <see cref="RestedFrom"/>, and ends it below <see cref="RestedUntil"/>.
    /// </summary>
    public static void Track(Sleeper sleeper)
    {
        if (sleeper.Activity == Activity.Bed && sleeper.Stamina >= RestedFrom) sleeper.SleptWell = true;
        else if (sleeper.Stamina < RestedUntil) sleeper.SleptWell = false;
    }

    /// <summary>
    /// Puts Tired and Well rested on <paramref name="who"/> as its sleeper says, when <paramref name="due"/> or when either changed since last time.
    /// Tired waits while a bath or massage holds it off; Well rested never shows beside Exhausted.
    /// </summary>
    public static void Show(World world, CharacterId who, Sleeper sleeper, bool due)
    {
        int tired = world.GameHours < sleeper.ReliefUntil ? 0 : TiredStacks(sleeper.Stamina);
        if (due || tired != sleeper.TiredShown)
        {
            SleepEffects.Tired.Remove(world, who);
            if (tired > 0) SleepEffects.Tired.Apply(world, who, Hours, tired);
            sleeper.TiredShown = tired;
        }

        bool rested = sleeper.SleptWell && SleepEffects.Exhausted.On(world, who) is null;
        if (!due && rested == sleeper.RestedShown) return;

        if (rested) SleepEffects.Rested.Apply(world, who, Hours);
        else SleepEffects.Rested.Remove(world, who);
        sleeper.RestedShown = rested;
    }
}
