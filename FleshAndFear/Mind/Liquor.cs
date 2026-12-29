using FleshAndFear.Needs;

namespace FleshAndFear.Mind;

/// <summary>
/// The game's own drinks, which it only trades: a right click drinks one. It calms at once, and leaves the drinker clumsy and a little drier.
/// </summary>
public static class Liquor
{
    /// <summary>
    /// The records: Cactus Rum, Bloodrum, Grog and Sake.
    /// </summary>
    public static readonly string[] Records = ["1015-gamedata.base", "43316-rebirth.mod", "42311-changes_otto.mod", "42310-changes_otto.mod"];

    /// <summary>
    /// What a bottle takes off the stress, the water it costs, the game hours it is felt, and the most hours any number of them is.
    /// </summary>
    public const float Calms = 20, Dries = 5, Hours = 4, MostHours = 12;

    /// <summary>
    /// The person empties a bottle; false when it is too drunk for another.
    /// </summary>
    public static bool Drink(Person person, FleshAndFearSettings settings)
    {
        if (!settings.Stress || person.DrunkHours + Hours > MostHours) return false;

        person.Stress = MathF.Max(person.Stress - Calms, 0);
        if (settings.Thirst) person.Water = MathF.Max(person.Water - Dries, 0);
        person.DrunkHours += Hours;
        return true;
    }

    /// <summary>
    /// How drunk the person is: 0 sober to 3.
    /// </summary>
    public static int Stage(Person person) => (int)MathF.Ceiling(person.DrunkHours / Hours);
}
