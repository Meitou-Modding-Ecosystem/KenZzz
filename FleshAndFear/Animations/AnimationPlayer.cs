using Meitou.Simulation;
using Meitou.Simulation.Carriers;

namespace FleshAndFear.Animations;

/// <summary>
/// Plays the slots on characters.
/// </summary>
public static class AnimationPlayer
{
    /// <summary>
    /// Plays <paramref name="slot"/> on the character for <paramref name="seconds"/> (the slot's own length by default). False when its file is not
    /// made yet or another mod's clip is playing; the caller's rules must go on the same without it.
    /// </summary>
    public static bool Play(World world, CharacterCold cold, AnimationSlot slot, float? seconds = null)
    {
        if (!AnimationData.Has(slot.Name)) return false;
        if (cold.ModClip is { } playing && playing.IsCurrent(world.Tick) && playing.Name != slot.Name) return false;

        long ticks = (long)MathF.Ceiling((seconds ?? slot.Seconds) / (float)world.TickSeconds);
        cold.ModClip = new ModClip(slot.Name, world.Tick + ticks) { Start = world.Tick, Rate = 1 };
        return true;
    }
}
