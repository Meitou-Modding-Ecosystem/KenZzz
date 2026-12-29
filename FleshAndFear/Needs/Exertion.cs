using System.Numerics;
using Meitou.Simulation;

namespace FleshAndFear.Needs;

/// <summary>
/// How hard a body works.
/// </summary>
public enum Exertion : byte
{
    /// <summary>
    /// Resting, standing or walking.
    /// </summary>
    Light,

    /// <summary>
    /// Moving well over the race's walk speed.
    /// </summary>
    Running,

    /// <summary>
    /// In combat.
    /// </summary>
    Fighting,
}

/// <summary>
/// Works out a character's <see cref="Exertion"/> from its tick data.
/// </summary>
public static class Exertions
{
    /// <summary>
    /// The share of the walk speed above which a character runs.
    /// </summary>
    const float RunningShare = 1.3f;

    /// <summary>
    /// The walk speed of a race that names none.
    /// </summary>
    const float DefaultWalkSpeed = 15;

    /// <summary>
    /// The exertion of the character with <paramref name="cold"/> data moving at <paramref name="velocity"/>.
    /// </summary>
    public static Exertion Of(CharacterCold cold, Vector3 velocity)
    {
        if (cold.Medical is { Unconscious: true } || !cold.CarriedBy.IsNone) return Exertion.Light;
        if (cold.InCombat) return Exertion.Fighting;

        float walk = cold.Race?.WalkSpeed is > 0 and var w ? w : DefaultWalkSpeed;
        return new Vector2(velocity.X, velocity.Z).Length() > walk * RunningShare ? Exertion.Running : Exertion.Light;
    }
}
