using System.Numerics;
using Meitou.Simulation;

namespace FleshAndFear.Mind;

/// <summary>
/// Where people lie dead, found once per update for everyone. Animals and robots do not count: nobody mourns a goat.
/// </summary>
public sealed class Corpses
{
    /// <summary>
    /// How near a body has to lie to weigh on someone, and how many it takes.
    /// </summary>
    public const float Reach = 200;

    /// <inheritdoc cref="Reach"/>
    public const int Many = 4;

    readonly List<Vector3> _bodies = [];

    /// <summary>
    /// Looks for the dead anew.
    /// </summary>
    public void Refresh(World world)
    {
        _bodies.Clear();
        var table = world.Characters;
        for (int slot = 0; slot < table.Next.Length; slot++)
        {
            if (table.Next[slot].Alive && table.Cold(slot) is { Medical.Dead: true, Fighter: not { IsAnimal: true }, Race: not { IsRobot: true } })
                _bodies.Add(table.Next[slot].Position);
        }
    }

    /// <summary>
    /// Whether many dead lie around <paramref name="at"/>.
    /// </summary>
    public bool ManyNear(Vector3 at)
    {
        int near = 0;
        foreach (var body in _bodies)
            if (Vector3.DistanceSquared(body, at) <= Reach * Reach && ++near >= Many) return true;
        return false;
    }
}
