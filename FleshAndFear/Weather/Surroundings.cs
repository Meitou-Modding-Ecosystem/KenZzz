using System.Numerics;
using FleshAndFear.Water;
using Meitou.Data.World;
using Meitou.Simulation;
using Meitou.Simulation.Locks;
using Meitou.Simulation.Population;
using Meitou.Simulation.Weather;

namespace FleshAndFear.Weather;

/// <summary>
/// What is around a body: the region's pull at this hour (<see cref="Climate.At"/>), rain and wind that reach it (0 to 1), how deep it stands in
/// water (0 dry, 1 feet, 2 waist, 3 swimming), whether it is under a roof, the sun (0 to 1) and how close a fire burns (0 none, 1 at it).
/// </summary>
public readonly record struct Surroundings(float Air, float Rain, float Wind, int Water, bool Sheltered, float Sun, float Fire)
{
    /// <summary>
    /// Whether the rain is acid, the water around is, and a well is at hand.
    /// </summary>
    public bool AcidRain { get; init; }

    /// <inheritdoc cref="AcidRain"/>
    public bool AcidWater { get; init; }

    /// <inheritdoc cref="AcidRain"/>
    public bool Well { get; init; }

    /// <summary>
    /// Whether it lies in a bed.
    /// </summary>
    public bool Bed { get; init; }

    /// <summary>
    /// A mild, dry place.
    /// </summary>
    public static readonly Surroundings Mild = new(0, 0, 0, 0, false, 0, 0);

    /// <summary>
    /// The wind speed that counts in full.
    /// </summary>
    const float Gale = 100;

    /// <summary>
    /// What is around the character in <paramref name="slot"/>.
    /// </summary>
    public static Surroundings Look(World world, int slot, PopulationData? data, Fires? fires, Wells? wells = null)
    {
        var table = world.Characters;
        var at = table.Next[slot].Position;
        float hour = (float)(((world.GameHours % 24) + 24) % 24);
        bool roofed = world.Sight.Inside(slot) || Covered(world, at);
        var region = world.Weather?.At(at.X, at.Z);
        var weather = roofed ? null : region;

        return new Surroundings(
            Climate.Of(RegionOf(data, at)).At(hour),
            Math.Clamp(weather?.Wetness ?? 0, 0, 1),
            Math.Clamp((weather?.WindSpeed ?? 0) / Gale, 0, 1),
            WaterOf(table, slot),
            roofed,
            roofed || hour is < 6 or > 20 ? 0 : 1,
            fires?.Near(world, slot) ?? 0)
        {
            AcidRain = weather?.Affect == WeatherAffecting.Acid,
            AcidWater = region?.AcidicWater > 0,
            Well = wells?.Near(world, at) == true,
            Bed = table.Cold(slot)!.InSomething == HeldState.Bed,
        };
    }

    /// <summary>
    /// The name of the region at <paramref name="at"/>.
    /// </summary>
    static string? RegionOf(PopulationData? data, Vector3 at)
    {
        if (data?.Biomes is not { } map) return null;

        var (x, z) = WeatherAreas.CellOf(at.X, at.Z);
        int group = map.GroupOf(x, z);
        return group < 0 ? null : map.Groups[group].Name;
    }

    /// <summary>
    /// Whether another mod shelters the place (a cave, a tent). A source that throws shelters nothing, as for the game's own weather.
    /// </summary>
    static bool Covered(World world, Vector3 at)
    {
        foreach (var source in world.SystemsOf<IShelterSource>())
        {
            try
            {
                if (source.ShelterAt(world, new ShelterAsk(world.Tick, at)) != Shelter.None) return true;
            }
            catch (Exception)
            {
                // The game reports the source's fault when its own weather asks it.
            }
        }

        return false;
    }

    /// <summary>
    /// The water the character is in, its carrier's when it is carried.
    /// </summary>
    static int WaterOf(CharacterTable table, int slot)
    {
        var cold = table.Cold(slot)!;
        return table.TryResolveNext(cold.CarriedBy, out int carrier) && table.Cold(carrier) is { } by ? Math.Min((int)by.WaterState, 2) : cold.WaterState;
    }
}
