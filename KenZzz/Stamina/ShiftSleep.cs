using Meitou.Simulation;

namespace KenZzz.Stamina;

/// <summary>
/// Sleeping in shifts (docs/kenzzz.md "Sleeping in shifts"): a squad sharing bedrolls takes turns, so one that has slept keeps watch for the
/// rest of the night without losing its rest. After midnight, a character at <see cref="FromStamina"/> or more that lay in a bed or bedroll
/// within the last <see cref="WithinHours"/> game hours goes on watch: until sunrise it loses stamina at <see cref="DrainShare"/> of its rate
/// and never drops below <see cref="FromStamina"/>.
/// </summary>
public static class ShiftSleep
{
    /// <summary>
    /// The least stamina that starts a watch, and the stamina a watch holds until sunrise.
    /// </summary>
    public const float FromStamina = 80;

    /// <summary>
    /// Game hours since the character last lay in a bed or bedroll within which a watch can start.
    /// </summary>
    public const double WithinHours = 6;

    /// <summary>
    /// The share of the drain left.
    /// </summary>
    public const float DrainShare = 0.5f;

    /// <summary>
    /// The hour of day by which every sunrise has come: the window runs from midnight to the first daytime before it.
    /// </summary>
    public const double MorningHour = 12;

    /// <summary>
    /// Starts the sleeper's watch when it may, ends it at sunrise or with the setting off, and says whether it is on watch now.
    /// </summary>
    public static bool Track(World world, Sleeper sleeper, KenZzzSettings settings)
    {
        if (!settings.ShiftSleep || !BeforeSunrise(world)) sleeper.OnWatch = false;
        else if (Starts(world, sleeper)) sleeper.OnWatch = true;
        return sleeper.OnWatch;
    }

    /// <summary>
    /// Whether a watch starts now: rested enough and lately in a bed or bedroll (the caller checks the hour and the setting).
    /// </summary>
    public static bool Starts(World world, Sleeper sleeper)
    {
        if (sleeper.Stamina < FromStamina) return false;
        return world.GameHours - sleeper.LastBedded <= WithinHours;
    }

    /// <summary>
    /// The stamina left after a watch's spending: never below <see cref="FromStamina"/>.
    /// </summary>
    public static float Hold(float stamina) => Math.Max(stamina, FromStamina);

    /// <summary>
    /// Whether it is after midnight and still night.
    /// </summary>
    public static bool BeforeSunrise(World world)
    {
        double hour = world.GameHours % 24;
        if (hour < 0) hour += 24;
        return hour < MorningHour && !world.Daytime;
    }
}
