using KenZzz.Stamina;
using Meitou.Simulation;

namespace KenZzz;

/// <summary>
/// What other mods may read of KenZzz (docs/kenzzz.md "For other mods"). Read it by reflection (type <c>KenZzz.KenZzzApi</c>, static methods),
/// never through an assembly reference, so a mod works with or without KenZzz and in either load order. Each answer is the running world's:
/// null or false when the world runs no KenZzz system. Read it on the simulation's thread (a system's update).
/// </summary>
public static class KenZzzApi
{
    /// <summary>
    /// The API's version: raised when a member is added; a member is never removed or changed.
    /// </summary>
    public const int Version = 1;

    /// <summary>
    /// The stamina of <paramref name="who"/>, 0 (collapse) to 100 (rested), or null when KenZzz does not track it (it does not tire, it is gone, or
    /// the world runs no KenZzz).
    /// </summary>
    public static float? Stamina(World world, CharacterId who) => world.SystemOf<StaminaSystem>()?.StaminaOf(world, who);

    /// <summary>
    /// Whether Auto-Sleep wants <paramref name="who"/> in bed now: its faction's Auto-Sleep on and its stamina at or under Sleep by Day in daytime,
    /// or under the night line after dark. A mod that gives the character orders should give none while this holds, so Auto-Sleep can send it.
    /// </summary>
    public static bool WantsInBed(World world, CharacterId who) => world.SystemOf<StaminaSystem>()?.WantsInBed(world, who) == true;

    /// <summary>
    /// Whether Auto-Sleep sent <paramref name="who"/> to bed and it is on its way or lying there; it gets up on its own once rested. A mod should
    /// leave it be meanwhile: an order of its own would replace the trip or get it up.
    /// </summary>
    public static bool SentToBed(World world, CharacterId who) => world.SystemOf<StaminaSystem>()?.SentToBed(world, who) == true;
}
