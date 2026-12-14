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
    public float AwakeHours { get; set; } = 35;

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
    /// Whether a character that slept in the last hours keeps watch for the rest of the night at half the drain, held at 80 stamina, so a squad
    /// can share bedrolls in shifts.
    /// </summary>
    [Setting("Sleep in shifts",
        Hint = "After midnight, someone who slept in the last 6 hours and has 80 stamina or more tires half as fast and stays at 80 until sunrise.")]
    public bool ShiftSleep { get; set; } = true;

    /// <summary>
    /// Stamina a Bathhouse soak gives back.
    /// </summary>
    [Setting("Stamina from a bath", Hint = "Stamina a soak in the Bathhouse gives back.", Min = 0, Max = 100, Step = 5, SubGroup = "Bathhouse")]
    public float BathStamina { get; set; } = 15;

    /// <summary>
    /// Stamina a Bathhouse massage gives back.
    /// </summary>
    [Setting("Stamina from a massage", Hint = "Stamina a full massage in the Bathhouse gives back.", Min = 0, Max = 100, Step = 5,
        SubGroup = "Bathhouse")]
    public float MassageStamina { get; set; } = 80;

    /// <summary>
    /// Game hours a bath or massage holds off Tired.
    /// </summary>
    [Setting("Relief after a bath or massage", Hint = "Game hours a soak or massage keeps off feeling tired, however low stamina gets.", Min = 0,
        Max = 24, Step = 1, SubGroup = "Bathhouse")]
    public float ReliefHours { get; set; } = 6;

    /// <summary>
    /// The stamina at or below which Auto-Sleep sends people to bed in daytime; 0 keeps them up until dark (docs/kenzzz.md "Auto-Sleep").
    /// </summary>
    [Setting("Sleep by Day",
        Hint = "With Auto-Sleep on, anyone at or below this much stamina in daytime looks for a bed. At 0 they stay up until dark.", Min = 0,
        Max = 100, Step = 5)]
    public float SleepByDay { get; set; } = Bedtime.Beds.SendAt;

    /// <summary>
    /// The stamina below which Auto-Sleep also sends people to bed after dark; 0 adds nothing (docs/kenzzz.md "Auto-Sleep").
    /// </summary>
    [Setting("Sleep at Night", Hint = "With Auto-Sleep on, anyone below this much stamina after dark looks for a bed. At 0 it does nothing.", Min = 0,
        Max = 100, Step = 5)]
    public float SleepAtNight { get; set; }

    /// <summary>
    /// Whether Auto-Sleep may send people to beds they pay rent for (inn beds).
    /// </summary>
    [Setting("Pay for beds", Hint = "Auto-Sleep may also rent an inn bed when no free bed is near. Rent is paid as for your own Sleep order.")]
    public bool PayForBeds { get; set; }

    /// <summary>
    /// Whether the player's animals tire too.
    /// </summary>
    [Setting("Animals tire", Hint = "Your animals need sleep as well.")]
    public bool Animals { get; set; }

    /// <summary>
    /// Whether characters outside the player's faction tire. Not on the Settings screen yet: off for everyone until it is shown.
    /// </summary>
    public bool Npcs { get; set; }

    /// <summary>
    /// The mod version whose What's new window the player closed ("" for none; GutenStructure docs/whats-new.md). Never shown in the menu.
    /// </summary>
    [Setting("What's new seen at", VisibleWhen = nameof(HideSeenVersion))]
    public string SeenVersion { get; set; } = "";

    /// <summary>
    /// Always false: hides <see cref="SeenVersion"/> from the settings page.
    /// </summary>
    public bool HideSeenVersion => false;
}
