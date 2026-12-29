using System.Numerics;
using FleshAndFear.Needs;
using FleshAndFear.Weather;
using Meitou.Simulation;

namespace FleshAndFear.Show;

/// <summary>
/// The ice on a frozen forearm or shin and the black flesh of a dead one, hung on the bone: a game's shader hook gives no number to bare skin, so
/// <see cref="FrostLook"/> covers only the clothing. Joined players get them with the character.
/// </summary>
public static class Crust
{
    const string Key = FleshAndFearMod.Id + ".limb-";

    /// <summary>
    /// The bone of each limb by slot.
    /// </summary>
    static readonly string[] Bones = ["Bip01 L Forearm", "Bip01 R Forearm", "Bip01 L Calf", "Bip01 R Calf"];

    /// <summary>
    /// Where a model sits on its bone, whose X runs down the limb: half the bone down, and back by half the box every model fills, as an imported
    /// one stands on its base.
    /// </summary>
    static readonly Vector3 Arm = new(1.25f, -0.9f, 0), Leg = new(2.1f, -0.9f, 0);

    /// <summary>
    /// The models of a limb's ice, each covering more of it, from the wrist or ankle up.
    /// </summary>
    const int Stages = 3;

    /// <summary>
    /// The least cover there is a model for: less is only frost on the clothing.
    /// </summary>
    const float Least = 0.25f;

    /// <summary>
    /// The model for a limb covered this far (<see cref="Frost.Cover"/>), or null. It names its texture as the game's loose meshes take one that no
    /// record names.
    /// </summary>
    public static string? Model(bool arm, float cover)
    {
        if (MathF.Abs(cover) < Least) return null;

        int stage = Math.Clamp((int)MathF.Ceiling((MathF.Abs(cover) - Least) / (1 - Least) * Stages), 1, Stages);
        string name = $"fleshandfear_{(cover < 0 ? "dead" : "ice")}_{(arm ? "arm" : "leg")}_{stage}";
        return $"{name}.mesh?{name}_d.dds";
    }

    /// <summary>
    /// Puts on what the person's limbs call for and takes off the rest.
    /// </summary>
    public static void Show(CharacterCold cold, Person person)
    {
        for (int limb = 0; limb < Frost.Limbs; limb++)
        {
            string key = Key + limb;
            bool arm = limb < 2;
            string? wanted = Model(arm, Frost.Cover(person, limb));
            string? now = cold.BoneMeshes.Where(m => m.Key == key).Select(m => m.Mesh).FirstOrDefault();
            if (now == wanted) continue;

            if (wanted is null) cold.RemoveBoneMesh(key);
            else cold.SetBoneMesh(new BoneMesh(key, wanted, Bones[limb], arm ? Arm : Leg, Quaternion.Identity));
        }
    }
}
