using GutenStructure.Localisation;
using KenZzz.Network;
using Meitou.Game.Ui;

namespace KenZzz.Bedtime;

/// <summary>
/// The Auto-Sleep tick button on the squad overview's AI tab (docs/kenzzz.md "Auto-Sleep"), for the viewer's whole faction as the game's own
/// options are. It shows the option the shown snapshot's <see cref="KenZzzView"/> holds for the viewer's faction; a press queues
/// <see cref="SleepWhenTiredCommand"/>, which the server's system applies and saves.
/// </summary>
public sealed class SleepOptionUi
{
    /// <summary>
    /// The button's caption.
    /// </summary>
    public static readonly string Caption = ModText.Mark("Auto-Sleep");

    /// <summary>
    /// The button's tooltip.
    /// </summary>
    public static readonly string Tooltip =
        ModText.Mark("Weary squad members with no orders go to the best free bed, and get up once fully rested.");

    /// <summary>
    /// Adds the button to the AI tab.
    /// </summary>
    public void Register(UiRegistration registration) => registration.AddSquadAiOptions(Options);

    /// <summary>
    /// The tab's option: ticked as published for the viewer's faction, its press asking for the other value.
    /// </summary>
    public IEnumerable<UiSquadAiOption> Options(UiSquadAiContext context)
    {
        bool on = KenZzzView.In(context.Snapshot).SleepsWhenTired(context.Snapshot.Viewer.Faction);
        yield return new UiSquadAiOption(Caption, Tooltip, on, () => context.Enqueue(new SleepWhenTiredCommand(!on) { Tick = context.Tick }));
    }
}
