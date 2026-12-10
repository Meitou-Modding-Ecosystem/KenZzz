using Meitou.Modding;

namespace KenZzz;

/// <summary>
/// The mod's settings on the Settings screen's Mods page (docs/kenzzz.md "Settings"); the page sets them on the interface's thread and the
/// system reads them at each update.
/// </summary>
public sealed class KenZzzSettings
{
    /// <summary>
    /// Game hours of walking from full stamina to collapse; idling, work, running and fighting scale it (docs/kenzzz.md "Stamina").
    /// </summary>
    [Setting("Hours awake", Hint = "Game hours a rested person can walk before collapsing. Idling lasts longer, running and fighting less.",
        Min = 8, Max = 48, Step = 1, SubGroup = "Pace")]
    public float AwakeHours { get; set; } = 18;

    /// <summary>
    /// Game hours in a real bed from collapse to full stamina.
    /// </summary>
    [Setting("Hours in a bed", Hint = "Game hours of sleep in a real bed to go from collapse to fully rested.", Min = 2, Max = 16, Step = 1,
        SubGroup = "Pace")]
    public float BedHours { get; set; } = 6;

    /// <summary>
    /// Game hours in a camp bed (a bedroll or any bed lain on the floor) from collapse to full stamina.
    /// </summary>
    [Setting("Hours in a camp bed", Hint = "Game hours on a bedroll or other floor bed to go from collapse to fully rested.", Min = 2, Max = 24,
        Step = 1, SubGroup = "Pace")]
    public float CampBedHours { get; set; } = 8;

    /// <summary>
    /// Game hours held in a cage or on a pole from collapse to full stamina.
    /// </summary>
    [Setting("Hours as a captive", Hint = "Game hours locked in a cage or on a pole to go from collapse to fully rested.", Min = 2, Max = 48,
        Step = 1, SubGroup = "Pace")]
    public float CaptiveHours { get; set; } = 14;

    /// <summary>
    /// Whether the player's animals tire too.
    /// </summary>
    [Setting("Animals tire", Hint = "Your animals need sleep as well.")]
    public bool Animals { get; set; }

    /// <summary>
    /// Whether characters outside the player's faction tire. Not on the Settings screen yet: off for everyone until it is shown.
    /// </summary>
    public bool Npcs { get; set; }
}
