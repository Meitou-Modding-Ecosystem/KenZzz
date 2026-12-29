using Meitou.Data.Gameplay.Combat;
using Meitou.Data.World;
using Meitou.Simulation;
using Meitou.Simulation.Weather;

namespace FleshAndFear.Weather;

/// <summary>
/// What a body wears against the weather, each 0 to 1: how much of it is covered, how much of it by metal, how much rain is kept out (what the
/// game's clothes stop of acid rain), and whether it has a hat.
/// </summary>
public readonly record struct Clothing(float Covered, float Metal, float RainProof, bool Hat)
{
    /// <summary>
    /// The coverage of a whole body: seven parts, 100 % each.
    /// </summary>
    const float WholeBody = 700;

    /// <summary>
    /// <see cref="ArmourData.Slot"/> of a hat.
    /// </summary>
    const int HatSlot = 3;

    /// <summary>
    /// What the character wears.
    /// </summary>
    public static Clothing Of(CharacterCold cold)
    {
        if (cold.Fighter is not { } fighter) return default;

        float covered = 0, metal = 0;
        bool hat = false;
        foreach (var piece in fighter.Armour)
        {
            float share = piece.Data.Coverage.Sum(c => c.Percent) / WholeBody;
            covered += share;
            if (piece.Data.Material is ArmourType.Chain or ArmourType.MetalPlate) metal += share;
            hat |= piece.Data.Slot == HatSlot;
        }

        float rain = WeatherSystem.Protection(cold, WeatherAffecting.Acid);
        return new Clothing(MathF.Min(covered, 1), MathF.Min(metal, 1), Math.Clamp(rain, 0, 1), hat);
    }
}
