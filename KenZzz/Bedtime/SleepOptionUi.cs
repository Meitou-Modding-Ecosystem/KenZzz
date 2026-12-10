using Meitou.Game.Ui;

namespace KenZzz.Bedtime;

/// <summary>
/// The Sleep when tired tick button on the squad overview's AI tab (docs/kenzzz.md "Sleep when tired"), for the player's whole faction as the
/// game's own options are. A press queues <see cref="SleepWhenTiredCommand"/>; the system applies and saves it.
/// </summary>
public sealed class SleepOptionUi(SleepWhenTiredView view)
{
    /// <summary>
    /// The button's caption.
    /// </summary>
    public const string Caption = "Sleep when tired";

    /// <summary>
    /// The button's tooltip.
    /// </summary>
    public const string Tooltip = "Weary squad members with no orders go to the best free bed, and get up once fully rested.";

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
