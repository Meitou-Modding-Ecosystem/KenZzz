namespace KenZzz.Stamina;

/// <summary>
/// What the mod keeps of one character, by its lasting id: its stamina.
/// </summary>
public sealed class Sleeper
{
    /// <summary>
    /// Stamina, 0 (collapse) to <see cref="StaminaRates.Full"/> (fully rested).
    /// </summary>
    public float Stamina { get; set; } = StaminaRates.Full;

    /// <summary>
    /// What the character was doing at the last update (not saved: the first update after a load works it out again).
    /// </summary>
    public Activity Activity { get; set; }
}
