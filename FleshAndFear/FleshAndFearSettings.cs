using Meitou.Modding;

namespace FleshAndFear;

/// <summary>
/// How fast the needs press. Normal and Brutal have the same consequences, death included; only the pace differs. Light never kills.
/// </summary>
public enum Pace
{
    /// <summary>
    /// Slow, and nobody dies of a need.
    /// </summary>
    Light,

    /// <summary>
    /// The pace the numbers are written for.
    /// </summary>
    Normal,

    /// <summary>
    /// Half as fast again.
    /// </summary>
    Brutal,
}

/// <summary>
/// The mod's settings on the Settings screen's Mods page; the page sets them on the interface's thread and the system reads them at each update.
/// </summary>
public sealed class FleshAndFearSettings
{
    /// <summary>
    /// The pace of every need.
    /// </summary>
    [Setting("Difficulty", Hint = "How fast needs press. Normal and Brutal have the same dangers, Brutal is faster. On Light nobody dies of a need.")]
    public Pace Pace { get; set; } = Pace.Normal;

    /// <summary>
    /// Whether people get thirsty. They drink by themselves from what they carry.
    /// </summary>
    [Setting("Thirst", Hint = "People need water. They drink from a canteen, jugs, wells, and open water, which should be boiled.")]
    public bool Thirst { get; set; } = true;

    /// <summary>
    /// Whether people feel cold and heat.
    /// </summary>
    [Setting("Temperature", Hint = "People feel cold and heat.")]
    public bool Temperature { get; set; } = true;

    /// <summary>
    /// Whether people feel stress.
    /// </summary>
    [Setting("Stress", Hint = "People feel tension, fear and panic.")]
    public bool Stress { get; set; } = true;

    /// <summary>
    /// Whether people grow confident, anxious or gloomy over days.
    /// </summary>
    [Setting("Moods", Hint = "Days of victories, strain or loss make people confident, anxious or gloomy. Needs Stress.")]
    public bool Moods { get; set; } = true;

    /// <summary>
    /// How loud breathing and shivering are, in percent.
    /// </summary>
    [Setting("Breathing volume", Hint = "How loud afraid, overheated and freezing people breathe and shiver. 0 turns it off.", Min = 0, Max = 100, Step = 10)]
    public int BodySounds { get; set; } = 100;

    /// <summary>
    /// Whether moods are on: they live on stress.
    /// </summary>
    public bool HasMoods => Moods && Stress;

    /// <summary>
    /// How much faster than Normal the needs change.
    /// </summary>
    public float Speed => Pace switch { Pace.Light => 0.6f, Pace.Brutal => 1.5f, _ => 1 };

    /// <summary>
    /// Whether a need left at its worst kills.
    /// </summary>
    public bool Deadly => Pace != Pace.Light;
}
