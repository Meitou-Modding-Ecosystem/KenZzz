using System.Numerics;
using Meitou.Data.Gameplay;
using Meitou.Simulation;
using Meitou.Simulation.Aggro;
using Meitou.Simulation.Perception;

namespace FleshAndFear.Mind;

/// <summary>
/// What someone senses around it: standing enemies and friends near, whether any enemy is after it, the middle of the enemies, the kinds seen and
/// whether it stands in the dark outside.
/// </summary>
public sealed record Danger(int Enemies, int Friends, bool Hunted, Vector3 Centre, IReadOnlyList<Kind> Kinds, bool Dark)
{
    /// <summary>
    /// How far off an enemy worries anyone.
    /// </summary>
    public const float Near = 800;

    /// <summary>
    /// The light below which it is dark.
    /// </summary>
    const float DarkBelow = 0.45f;

    /// <summary>
    /// Nothing to fear.
    /// </summary>
    public static readonly Danger None = new(0, 0, false, default, [], false);

    /// <summary>
    /// Whether there is anything to run from.
    /// </summary>
    public bool Any => Enemies > 0 || Hunted;

    /// <summary>
    /// What the character in <paramref name="slot"/> senses, from the game's own senses.
    /// </summary>
    public static Danger Look(World world, int slot, FactionRelations? relations)
    {
        if (world.SystemOf<AggroSystem>()?.SensesOf(slot) is not { } senses) return None;

        var table = world.Characters;
        var here = table.Next[slot].Position;
        bool dark = world.Sight.Outdoors(slot) && world.Sight.PeekLight(slot) < DarkBelow;
        var kinds = new List<Kind>();
        var sum = Vector3.Zero;
        int enemies = 0, friends = 0;
        bool hunted = false;
        foreach (var entry in senses.Entries)
        {
            if ((entry.Tags & (SenseTag.Ko | SenseTag.Imprisoned)) != 0 || (uint)entry.Target >= (uint)table.Next.Length) continue;
            ref readonly var other = ref table.Next[entry.Target];
            if (!other.Alive || other.Generation != entry.Generation || Vector3.DistanceSquared(other.Position, here) > Near * Near) continue;
            if (table.Cold(entry.Target) is not { Medical.Incapacitated: false } cold) continue;

            bool after = senses.Threats.Contains(new CharacterId(entry.Target, entry.Generation));
            if (!after && (entry.Tags & SenseTag.Enemy) == 0)
            {
                if ((entry.Tags & SenseTag.Ally) != 0) friends++;
                continue;
            }

            enemies++;
            hunted |= after;
            sum += other.Position;
            if (Kind.Of(cold, relations) is { } kind && !kinds.Contains(kind)) kinds.Add(kind);
        }

        return new Danger(enemies, friends, hunted, enemies > 0 ? sum / enemies : default, kinds, dark);
    }
}
