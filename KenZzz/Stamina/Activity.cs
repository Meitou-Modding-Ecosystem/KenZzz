using System.Numerics;
using Meitou.Simulation;
using Meitou.Simulation.Locks;

namespace KenZzz.Stamina;

/// <summary>
/// What a character is doing at an update, which sets how fast it tires or rests (docs/kenzzz.md "Stamina").
/// </summary>
public enum Activity : byte
{
    /// <summary>
    /// Standing, sitting, knocked out by a blow or carried.
    /// </summary>
    Idle,

    /// <summary>
    /// Moving at up to a little over the race's walk speed.
    /// </summary>
    Walking,

    /// <summary>
    /// Working a machine (mining, crafting, farming, research).
    /// </summary>
    Labour,

    /// <summary>
    /// Moving faster than walking.
    /// </summary>
    Running,

    /// <summary>
    /// In combat.
    /// </summary>
    Fighting,

    /// <summary>
    /// Lying in a real bed (one lain in with <c>sleepinbed</c>).
    /// </summary>
    Bed,

    /// <summary>
    /// Lying in any other bed: a bedroll or another bed lain on the floor.
    /// </summary>
    CampBed,

    /// <summary>
    /// Locked in a cage or on a pole.
    /// </summary>
    Captive,
}

/// <summary>
/// Works out a character's <see cref="Activity"/> from its tick data.
/// </summary>
public static class Activities
{
    /// <summary>
    /// The clip a real bed is lain in with (BedData.Clip); every other bed counts as a camp bed.
    /// </summary>
    public const string RealBedClip = "sleepinbed";

    /// <summary>
    /// The flat speed above which a character counts as moving.
    /// </summary>
    public const float MovingSpeed = 2;

    /// <summary>
    /// The share of the race's walk speed above which a moving character counts as running.
    /// </summary>
    public const float RunningShare = 1.3f;

    /// <summary>
    /// The walk speed of a race that names none (RaceData's default).
    /// </summary>
    public const float DefaultWalkSpeed = 15;

    /// <summary>
    /// The activity of the character with <paramref name="cold"/> data moving at <paramref name="velocity"/>; <paramref name="bedClip"/> gives the
    /// clip of the bed fixture it lies in (null: not a bed).
    /// </summary>
    public static Activity Of(CharacterCold cold, Vector3 velocity, Func<string, string?> bedClip)
    {
        if (Resting(cold, bedClip) is { } rest) return rest;
        if (cold.InCombat) return Activity.Fighting;
        if (cold.Medical is { Unconscious: true } || !cold.CarriedBy.IsNone) return Activity.Idle;
        if (cold.Operating) return Activity.Labour;

        float speed = new Vector2(velocity.X, velocity.Z).Length();
        if (speed <= MovingSpeed) return Activity.Idle;

        float walk = cold.Race?.WalkSpeed is > 0 and var w ? w : DefaultWalkSpeed;
        return speed > walk * RunningShare ? Activity.Running : Activity.Walking;
    }

    /// <summary>
    /// The resting activity of a character in a bed, cage or on a pole; null when it is in none.
    /// </summary>
    static Activity? Resting(CharacterCold cold, Func<string, string?> bedClip) => cold.InSomething switch
    {
        HeldState.Imprisoned => Activity.Captive,
        HeldState.Bed when cold.InWhat is { } bed => bedClip(bed) == RealBedClip ? Activity.Bed : Activity.CampBed,
        _ => null,
    };

    /// <summary>
    /// Whether the activity restores stamina rather than spending it.
    /// </summary>
    public static bool Rests(this Activity activity) => activity is Activity.Bed or Activity.CampBed or Activity.Captive;
}
