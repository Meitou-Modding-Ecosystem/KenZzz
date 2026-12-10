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
        "My eyes won't stay open.",
        "Is there a bed anywhere in this wasteland?",
        "Even the beak things sleep at night.",
        "Not another night on the road.",
        "Just a short rest. Nobody will notice.",
        "I could sleep standing up.",
    ];

    /// <summary>
    /// When stamina first drops to Spent, close to collapse.
    /// </summary>
    public static readonly string[] Spent =
    [
        "The ground is starting to look comfortable.",
        "Somebody keep watch. My legs are done.",
        "One more step and I'm done for.",
        "Wake me if the bandits come.",
    ];

    /// <summary>
    /// On waking from the recovery coma.
    /// </summary>
    public static readonly string[] Waking =
    [
        "How long was I out?",
        "Did anybody steal my boots?",
        "Whose idea was it to keep walking?",
    ];

    /// <summary>
    /// Every line.
    /// </summary>
    public static IEnumerable<string> All => Drowsy.Concat(Spent).Concat(Waking);
}
