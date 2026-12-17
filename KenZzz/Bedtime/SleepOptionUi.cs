using GutenStructure.Localisation;
using Meitou.Game.Ui;

namespace KenZzz.Bedtime;

/// <summary>
/// The Auto-Sleep tick button on the squad overview's AI tab (docs/kenzzz.md "Auto-Sleep"), for the player's whole faction as the
/// game's own options are. A press queues <see cref="SleepWhenTiredCommand"/>; the system applies and saves it.
/// </summary>
public sealed class SleepOptionUi(SleepWhenTiredView view)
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
    /// The tab's option: ticked as published, its press asking for the other value.
    /// </summary>
    public IEnumerable<UiSquadAiOption> Options(UiSquadAiContext context)
    {
        bool on = view.On;
        yield return new UiSquadAiOption(Caption, Tooltip, on, () => context.Enqueue(new SleepWhenTiredCommand(!on) { Tick = context.Tick }));
    }
}
