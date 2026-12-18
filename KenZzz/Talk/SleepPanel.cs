using System.Globalization;
using GutenStructure.Localisation;
using KenZzz.Network;
using KenZzz.Stamina;
using Meitou.Game.Ui;
using Meitou.Simulation;

namespace KenZzz.Talk;

/// <summary>
/// What the character panel shows of one character: its stamina, the game hours since it last rested and whether it lies asleep.
/// </summary>
public readonly record struct PanelReading(float Stamina, double HoursAwake, bool Asleep);

/// <summary>
/// The character panel's sleep text (docs/kenzzz.md "Character panel"): an Awake line with the hours since the character last slept, and an
/// Asleep status for one lying in a bed that the game shows no status for, from the shown snapshot's <see cref="KenZzzView"/>.
/// </summary>
public sealed class SleepPanel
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
        if (KenZzzView.In(context.Snapshot).Of(context.Id) is not { Asleep: false } reading) yield break;

        string hours = Hours(reading.HoursAwake);
        string tip = ModText.Format("Game hours since {1} last slept. Stamina {2} of 100.", context.Name, Shown(reading.Stamina));
        yield return new UiCharacterLine(ModText.Get("Awake"), hours, Tooltip: tip);
    }

    /// <summary>
    /// The Asleep status of a tracked character lying in a bed.
    /// </summary>
    public UiCharacterStatus? Status(UiCharacterContext context)
    {
        if (KenZzzView.In(context.Snapshot).Of(context.Id) is not { Asleep: true } reading) return null;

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
