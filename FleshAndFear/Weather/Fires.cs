using System.Numerics;
using Meitou.Data.World;
using Meitou.Simulation;
using Meitou.Simulation.Construction;
using Meitou.Simulation.Perception;
using Meitou.Simulation.Population;

namespace FleshAndFear.Weather;

/// <summary>
/// The fires people can warm themselves at: every open fire the game lights (campfires, cooking pits), of towns, camps and the players' own bases,
/// but not lamps and torches. A building's fires are worked out the first time someone comes near it.
/// </summary>
public sealed class Fires(PopulationData data)
{
    /// <summary>
    /// How far a fire warms, and from where on it warms in full.
    /// </summary>
    public const float Reach = 100, Full = 40;

    /// <summary>
    /// How far a town's buildings lie from its middle, and a building's own fires from its place.
    /// </summary>
    const float TownReach = 6000, BuildingReach = 400;

    /// <summary>
    /// The records of camps' fires: a camp's pieces have no lights of their own to ask for.
    /// </summary>
    static readonly HashSet<string> CampFires = ["16848-nodes_otto1.mod", "2673-gamedata.base", "97847-__March 18.mod"];

    readonly Dictionary<string, (TownBuilding Of, Vector3[] Fires)> _towns = [];

    readonly Dictionary<string, (Vector3 At, Vector3[] Fires)> _sites = [];

    /// <summary>
    /// How warm the nearest fire is to the character in <paramref name="slot"/>: 1 at it, 0 beyond <see cref="Reach"/>. A wall between them stops it.
    /// </summary>
    public float Near(World world, int slot)
    {
        var at = world.Characters.Next[slot].Position;
        float nearest = Reach;
        foreach (var fire in Around(world, at))
        {
            float distance = Vector3.Distance(fire, at);
            if (distance < nearest && world.Sight.PlaceAt(fire + Vector3.UnitY) == world.Sight.PlaceAt(at + Vector3.UnitY)) nearest = distance;
        }

        return Warmth(nearest);
    }

    /// <summary>
    /// The warmth of a fire <paramref name="distance"/> away.
    /// </summary>
    public static float Warmth(float distance) => Math.Clamp((Reach - distance) / (Reach - Full), 0, 1);

    /// <summary>
    /// The fires of the buildings near <paramref name="at"/>.
    /// </summary>
    IEnumerable<Vector3> Around(World world, Vector3 at)
    {
        foreach (var site in world.Buildings.All)
            if (site is { Complete: true, Destroyed: false, Ruined: false } && Within(site.Position, at, BuildingReach))
                foreach (var fire in Of(site)) yield return fire;

        foreach (var (camp, centre) in world.NestBuildings.Standing)
        {
            if (!Within(new Vector3(centre.X, 0, centre.Y), at, TownReach)) continue;
            foreach (var piece in world.NestBuildings.Of(camp))
                if (CampFires.Contains(piece.Record)) yield return piece.Position;
        }

        if (data.Sight is not { } sight) yield break;

        foreach (var town in data.Sites)
        {
            if (!Within(town.Position, at, TownReach)) continue;
            foreach (var building in town.Buildings)
                if (Within(building.Position, at, BuildingReach))
                    foreach (var fire in Of(sight, building)) yield return fire;
        }
    }

    Vector3[] Of(ISightSource sight, TownBuilding building)
    {
        if (_towns.TryGetValue(building.InstanceId, out var known) && ReferenceEquals(known.Of, building)) return known.Fires;

        var fires = Open(sight, sight.Lights(building));
        _towns[building.InstanceId] = (building, fires);
        return fires;
    }

    Vector3[] Of(BuildSite site)
    {
        if (data.Sight is not { } sight) return [];
        if (_sites.TryGetValue(site.Id, out var known) && known.At == site.Position) return known.Fires;

        var fires = Open(sight, sight.SiteLights(site));
        _sites[site.Id] = (site.Position, fires);
        return fires;
    }

    static Vector3[] Open(ISightSource sight, IReadOnlyList<WorldLight> lights) =>
        [.. lights.Where(l => l.OpenFire && !sight.IsLightBuilding(l.BuildingId)).Select(l => l.Position)];

    static bool Within(Vector3 a, Vector3 b, float reach) => Vector2.DistanceSquared(new Vector2(a.X, a.Z), new Vector2(b.X, b.Z)) <= reach * reach;
}
