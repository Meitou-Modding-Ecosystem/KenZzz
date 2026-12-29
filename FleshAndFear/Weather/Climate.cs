namespace FleshAndFear.Weather;

/// <summary>
/// How hot a region pulls a bare, dry body at the warmest hour of the day and at the coldest of the night, on the scale of
/// <see cref="Needs.Person.Heat"/>. The game's data has no temperatures, so these are the mod's (docs/flesh-and-fear.md).
/// </summary>
public readonly record struct Climate(float Day, float Night)
{
    /// <summary>
    /// A region the table does not name: the sea's edge, or one another mod adds.
    /// </summary>
    public static readonly Climate Mild = new(20, -25);

    /// <summary>
    /// The coldest and the warmest hour of the day.
    /// </summary>
    const float Coldest = 2, Warmest = 14;

    /// <summary>
    /// The regions by the name of their BIOME_GROUP record.
    /// </summary>
    static readonly Dictionary<string, Climate> Regions = new(StringComparer.OrdinalIgnoreCase)
    {
        // Open desert: hot days, cold nights.
        ["The Great Desert"] = new(75, -45), ["Skimsands"] = new(75, -40), ["Heng"] = new(65, -40), ["Sinkuun"] = new(60, -45),
        ["Spine Canyon"] = new(65, -35), ["Stenn Desert"] = new(60, -35), ["Shem"] = new(50, -30), ["The Eye"] = new(55, -35),
        ["Grey Desert"] = new(45, -40), ["Purple Sands"] = new(45, -45), ["Bast"] = new(50, -35), ["Desert"] = new(60, -40),
        ["Arm of Okran"] = new(50, -40), ["Okran's Valley"] = new(45, -30), ["Okran's Gulf"] = new(40, -25), ["Stobe's Garden"] = new(50, -25),
        ["Skinner's Roam"] = new(45, -30), ["Border Zone"] = new(40, -30), ["The Outlands"] = new(55, -40), ["Bonefields"] = new(50, -35),
        ["High Bonefields"] = new(40, -45), ["Spider Plains"] = new(40, -30), ["Shun"] = new(45, -30), ["The Hook"] = new(40, -30),
        ["The Crags"] = new(40, -35), ["The Pits"] = new(45, -35), ["The Pits East"] = new(45, -35), ["Watcher's Rim"] = new(35, -40),
        ["Rebirth"] = new(45, -35),

        // Burnt and burning ground: hot by night too.
        ["Venge"] = new(90, 5), ["Ashlands"] = new(85, 30), ["Sniper Valley"] = new(70, 20), ["Stobe's Gamble"] = new(65, 15),
        ["Burning Forest"] = new(65, 25), ["Sonorous Dark"] = new(45, 10), ["The Black Desert"] = new(55, -20), ["Deadlands"] = new(45, -10),
        ["Iron Valleys"] = new(45, -10),

        // Close, wet heat.
        ["The Swamp"] = new(40, 5), ["The Grid"] = new(40, 5), ["South Wetlands"] = new(35, 0), ["The Crater"] = new(35, 0),
        ["Vain"] = new(35, -10), ["Arach"] = new(30, -10), ["The Unwanted Zone"] = new(35, 0), ["Royal Valley"] = new(25, -15),
        ["Greyshelf"] = new(25, -15), ["Howler Maze"] = new(30, -15),

        // Mild land and warm coasts.
        ["Okran's Pride"] = new(25, -20), ["Hidden Forest"] = new(20, -20), ["The Shrieking Forest"] = new(20, -25), ["Wend"] = new(25, -20),
        ["Flats Lagoon"] = new(35, -20), ["Gut"] = new(30, -20), ["Greenbeach"] = new(30, -15), ["Forbidden Isle"] = new(30, -15),
        ["Stormgap Coast"] = new(20, -25), ["Cheaters Run"] = new(25, -20), ["Fishman Island"] = new(25, -20), ["Dreg"] = new(15, -30),
        ["Raptor Island"] = new(15, -30), ["Fog Islands"] = new(5, -35),

        // The cold north.
        ["Floodlands"] = new(0, -45), ["Obedience"] = new(5, -40), ["Cannibal Plains"] = new(5, -50), ["Berserker Country"] = new(5, -45),
        ["Darkfinger"] = new(0, -50), ["Northern Coast"] = new(-10, -60), ["Leviathan Coast"] = new(-10, -60), ["The Iron Trail"] = new(-5, -55),
    };

    /// <summary>
    /// The climate of the region called <paramref name="region"/>.
    /// </summary>
    public static Climate Of(string? region) => region is not null && Regions.TryGetValue(region, out var climate) ? climate : Mild;

    /// <summary>
    /// The regions named here, for the tests.
    /// </summary>
    public static IReadOnlyCollection<string> Named => Regions.Keys;

    /// <summary>
    /// The pull at <paramref name="hour"/> of the day (0 to 24), smoothly between night and day.
    /// </summary>
    public float At(float hour) => Night + (Day - Night) * (0.5f - 0.5f * MathF.Cos((hour - Coldest) / (Warmest - Coldest) * MathF.PI));
}
