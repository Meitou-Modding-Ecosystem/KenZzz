using Meitou.Simulation;

namespace KenZzz.Stamina;

/// <summary>
/// Sleeping in shifts (docs/kenzzz.md "Sleeping in shifts"): a squad sharing bedrolls takes turns, so one that has slept keeps watch at half the
/// drain for the rest of the night. After midnight and before sunrise, a character at <see cref="FromStamina"/> or more that lay in a bed or
/// bedroll within the last <see cref="WithinHours"/> game hours loses stamina at <see cref="DrainShare"/> of its rate.
/// </summary>
public static class ShiftSleep
{
    /// <summary>
    /// The least stamina that keeps the slower drain.
    /// </summary>
    public const float FromStamina = 80;

    /// <summary>
    /// Game hours since the character last lay in a bed or bedroll within which the slower drain holds.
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
    /// Whether the sleeper drains slower now.
    /// </summary>
    public static bool Holds(World world, Sleeper sleeper, KenZzzSettings settings)
    {
        if (!settings.ShiftSleep || sleeper.Stamina < FromStamina) return false;
        if (world.GameHours - sleeper.LastBedded > WithinHours) return false;
        return BeforeSunrise(world);
    }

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
