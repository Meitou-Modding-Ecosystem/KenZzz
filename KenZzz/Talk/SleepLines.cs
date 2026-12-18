using GutenStructure.Localisation;

namespace KenZzz.Talk;

/// <summary>
/// What a tired character says over its head (docs/kenzzz.md "Barks"). Written for this mod: plain speech, no dashes or semicolons, about one
/// line in five about the speaker itself.
/// </summary>
public static class SleepLines
{
    /// <summary>
    /// When stamina first drops to Drowsy.
    /// </summary>
    public static readonly string[] Drowsy =
    [
        ModText.Mark("My eyes won't stay open."),
        ModText.Mark("Is there a bed anywhere in this wasteland?"),
        ModText.Mark("Even the beak things sleep at night."),
        ModText.Mark("Not another night on the road."),
        ModText.Mark("Just a short rest. Nobody will notice."),
        ModText.Mark("I could sleep standing up."),
    ];

    /// <summary>
    /// When stamina first drops to Spent, close to collapse.
    /// </summary>
    public static readonly string[] Spent =
    [
        ModText.Mark("The ground is starting to look comfortable."),
        ModText.Mark("Somebody keep watch. My legs are done."),
        ModText.Mark("One more step and I'm done for."),
        ModText.Mark("Wake me if the bandits come."),
    ];

    /// <summary>
    /// On waking from the recovery coma.
    /// </summary>
    public static readonly string[] Waking =
    [
        ModText.Mark("How long was I out?"),
        ModText.Mark("Did anybody steal my boots?"),
        ModText.Mark("Whose idea was it to keep walking?"),
    ];

    /// <summary>
    /// Every line.
    /// </summary>
    public static IEnumerable<string> All => Drowsy.Concat(Spent).Concat(Waking);
}
