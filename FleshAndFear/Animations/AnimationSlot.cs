namespace FleshAndFear.Animations;

/// <summary>
/// An animation the mod can play once its file is made (docs/flesh-and-fear-animations.md).
/// </summary>
/// <param name="Name">The folder under items/animations, the start of its files' names, and the clip's name inside them.</param>
/// <param name="Loop">Whether it repeats for as long as it is played.</param>
/// <param name="Seconds">How long it is meant to take, one round for a loop.</param>
/// <param name="Brief">What the animator should make.</param>
public sealed record AnimationSlot(string Name, bool Loop, float Seconds, string Brief)
{
    /// <summary>
    /// The file for one sex: <c>&lt;name&gt;_male.skeleton</c> or <c>&lt;name&gt;_female.skeleton</c>.
    /// </summary>
    public string FileName(bool female) => $"{Name}_{(female ? "female" : "male")}.skeleton";

    /// <summary>
    /// Every animation the plan needs.
    /// </summary>
    public static IReadOnlyList<AnimationSlot> All { get; } =
    [
        new("ff_shiver", true, 2, "Standing, arms wrapped round the body, shaking from cold."),
        new("ff_warm_hands", true, 4, "Standing at a fire, holding out and rubbing both hands."),
        new("ff_overheated", true, 4, "Standing bent a little, wiping the brow, breathing hard."),
        new("ff_drink", false, 3, "Standing, lifts a flask in the right hand to the mouth, drinks, lowers it."),
        new("ff_drink_ground", false, 5, "Kneels at water, scoops with both hands, drinks, stands up."),
        new("ff_vomit", false, 4, "Doubles over, hands on knees, retches twice, wipes the mouth."),
        new("ff_cough", false, 2, "Standing, coughs into a fist."),
        new("ff_stumble", false, 2, "Running, trips, catches the fall on both hands, gets up again."),
        new("ff_freeze", true, 3, "Standing locked in fear, shoulders up, small shaking."),
        new("ff_cower", true, 3, "Crouched, arms over the head, rocking a little."),
        new("ff_comfort", false, 4, "Standing, lays a hand on the shoulder of someone in front."),
        new("ff_comforted", false, 4, "Standing, head low, being comforted; same length as ff_comfort."),
        new("ff_bury", true, 4, "Digging and filling a grave with a shovel, working downward."),
        new("ff_mourn", true, 5, "Standing at a grave, head bowed, hands folded."),
    ];

    /// <summary>
    /// The slot called <paramref name="name"/>.
    /// </summary>
    public static AnimationSlot Named(string name) => All.First(slot => slot.Name == name);
}
