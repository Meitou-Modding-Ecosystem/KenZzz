namespace KenZzz.Stamina;

/// <summary>
/// Stamina gained or lost per game hour for each <see cref="Activity"/> under the settings (docs/kenzzz.md "Stamina").
/// </summary>
public static class StaminaRates
{
    /// <summary>
    /// Full stamina: fully rested.
    /// </summary>
    public const float Full = 100;

    /// <summary>
    /// The extra drain share while carrying more than the character can (encumbrance factor below 1).
    /// </summary>
    public const float OverloadedShare = 0.3f;

    /// <summary>
    /// The change per game hour (negative: spent) for <paramref name="activity"/>, <paramref name="overloaded"/> when the character carries too much.
    /// </summary>
    public static float PerHour(KenZzzSettings settings, Activity activity, bool overloaded)
    {
        if (activity.Rests()) return Full / Hours(RestHours(settings, activity));

        float walking = Full / Hours(settings.AwakeHours);
        return -walking * (DrainShare(activity) + (overloaded ? OverloadedShare : 0));
    }

    /// <summary>
    /// The drain of an awake activity as a share of walking's.
    /// </summary>
    public static float DrainShare(Activity activity) => activity switch
    {
        Activity.Idle => 0.6f,
        Activity.Walking => 1,
        Activity.Labour => 1.3f,
        Activity.Running => 1.5f,
        Activity.Fighting => 2,
        _ => 0,
    };

    /// <summary>
    /// The setting's hours from collapse to full for a resting activity.
    /// </summary>
    static float RestHours(KenZzzSettings settings, Activity activity) => activity switch
    {
        Activity.Bed => settings.BedHours,
        Activity.CampBed => settings.CampBedHours,
        _ => settings.CaptiveHours,
    };

    /// <summary>
    /// A setting's hours kept at a quarter hour or more, so a hand-edited zero cannot divide by zero.
    /// </summary>
    static float Hours(float hours) => float.IsFinite(hours) ? MathF.Max(hours, 0.25f) : 1;
}
