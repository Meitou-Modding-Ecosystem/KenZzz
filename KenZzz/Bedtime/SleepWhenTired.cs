using Meitou.Simulation;

namespace KenZzz.Bedtime;

/// <summary>
/// Turns the squad AI tab's Sleep when tired option on or off for the player's faction.
/// </summary>
public sealed record SleepWhenTiredCommand(bool On) : SimCommand;

/// <summary>
/// The Sleep when tired option as the AI tab reads it: the system publishes its saved value here after every change and load, and the tab only
/// reads it (it runs on the interface's thread while a tick may be in flight).
/// </summary>
public sealed class SleepWhenTiredView
{
    /// <summary>
    /// The published value; before the first, the option's default.
    /// </summary>
    volatile bool _on = Stamina.StaminaBook.SleepWhenTiredByDefault;

    /// <summary>
    /// Whether the option is on, as last published.
    /// </summary>
    public bool On => _on;

    /// <summary>
    /// Publishes the system's value.
    /// </summary>
    public void Publish(bool on) => _on = on;
}
