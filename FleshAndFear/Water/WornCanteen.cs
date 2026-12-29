using System.Numerics;
using Meitou.Simulation;

namespace FleshAndFear.Water;

/// <summary>
/// Hangs the canteen on the hip of whoever wears one.
/// </summary>
public static class WornCanteen
{
    /// <summary>
    /// The bone mesh's key.
    /// </summary>
    const string Key = FleshAndFearMod.Id + ".canteen";

    /// <summary>
    /// The bone it hangs on, and its place and turn there: the right hip, a little behind, clear of the arm and of a weapon on the left. In the bone's
    /// frame X is up, Y the character's left and Z its back.
    /// </summary>
    const string Bone = "Bip01 Pelvis";

    static readonly Vector3 Place = new(-1.2f, -2.1f, 1);

    static readonly Quaternion Turn = Quaternion.CreateFromYawPitchRoll(0, MathF.PI / 2, -MathF.PI / 2);

    /// <summary>
    /// Puts it on or takes it off, as the character wears one or not; the inventory window's own button hides it.
    /// </summary>
    public static void Show(CharacterCold cold)
    {
        bool worn = cold.Inventory?.Items.Exists(i => i.Section == WaterItems.Section && i.Record == WaterItems.Canteen) == true
            && cold.HiddenSlots?.Contains(WaterItems.Section) != true;
        if (worn == cold.BoneMeshes.Any(m => m.Key == Key)) return;

        if (worn) cold.SetBoneMesh(new BoneMesh(Key, WaterItems.WornMesh, Bone, Place, Turn));
        else cold.RemoveBoneMesh(Key);
    }
}
