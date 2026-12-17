using System.Globalization;
using GutenStructure.Localisation;
using KenZzz.Stamina;
using Meitou.Game.Ui;
using Meitou.Simulation;

namespace KenZzz.Talk;

/// <summary>
/// What the character panel shows of one character: its stamina, the game hours since it last rested and whether it lies asleep.
/// </summary>
public readonly record struct PanelReading(float Stamina, double HoursAwake, bool Asleep);

/// <summary>
/// The panel readings the system publishes after each update, for the interface's thread to read while a tick may be in flight.
/// </summary>
public sealed class SleepPanelView
{
    /// <summary>
    /// The published readings; replaced whole, never changed.
    /// </summary>
    volatile IReadOnlyDictionary<CharacterId, PanelReading> _readings = new Dictionary<CharacterId, PanelReading>();

    /// <summary>
    /// The reading of <paramref name="who"/>, or null when it is not tracked.
    /// </summary>
    public PanelReading? Of(CharacterId who) => _readings.TryGetValue(who, out var reading) ? reading : null;

    /// <summary>
    /// Publishes a new set of readings.
    /// </summary>
    public void Publish(IReadOnlyDictionary<CharacterId, PanelReading> readings) => _readings = readings;
}

/// <summary>
/// The character panel's sleep text (docs/kenzzz.md "Character panel"): an Awake line with the hours since the character last slept, and an
/// Asleep status for one lying in a bed that the game shows no status for.
/// </summary>
public sealed class SleepPanel(SleepPanelView view)
{
    /// <summary>
    /// Adds the line and the status to the character panel.
    /// </summary>
    public void Register(UiRegistration registration)
    {
        registration.AddCharacterPanelLines(Lines);
        registration.AddCharacterStatus(Status);
    }

    /// <summary>
    /// The Awake line of a tracked character that is not asleep.
    /// </summary>
    public IEnumerable<UiCharacterLine> Lines(UiCharacterContext context)
    {
        if (view.Of(context.Id) is not { Asleep: false } reading) yield break;

        string hours = Hours(reading.HoursAwake);
        string tip = ModText.Format("Game hours since {1} last slept. Stamina {2} of 100.", context.Name, Shown(reading.Stamina));
        yield return new UiCharacterLine(ModText.Get("Awake"), hours, Tooltip: tip);
    }

    /// <summary>
    /// The Asleep status of a tracked character lying in a bed.
    /// </summary>
    public UiCharacterStatus? Status(UiCharacterContext context)
    {
        if (view.Of(context.Id) is not { Asleep: true } reading) return null;

        string value = ModText.Format("Stamina {1}", Shown(reading.Stamina));
        return new UiCharacterStatus(ModText.Get("Asleep"), value, ModText.Format("{1} gets up once fully rested.", context.Name));
    }

    /// <summary>
    /// Hours as the panel shows them: whole hours, "under 1 h" below one.
    /// </summary>
    public static string Hours(double hours) =>
        hours < 1 ? ModText.Get("under 1 h") : ModText.Format("{1} h", ((int)hours).ToString(CultureInfo.InvariantCulture));

    /// <summary>
    /// Stamina rounded up, as the bar shows it.
    /// </summary>
    static string Shown(float stamina) => ((int)MathF.Ceiling(stamina)).ToString(CultureInfo.InvariantCulture);
}
