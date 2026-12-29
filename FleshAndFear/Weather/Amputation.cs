using System.Numerics;
using FleshAndFear.Needs;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Items;
using Meitou.Simulation.Network;
using Meitou.Simulation.Population;

namespace FleshAndFear.Weather;

/// <summary>
/// The player has <paramref name="Surgeon"/> cut the dead limb <paramref name="Limb"/> off <paramref name="Patient"/>, who may be the same person.
/// </summary>
public sealed record AmputateCommand(CharacterId Surgeon, CharacterId Patient, int Limb) : SimCommand;

/// <summary>
/// Writes and reads an <see cref="AmputateCommand"/>.
/// </summary>
public sealed class AmputateCodec : ICommandCodec<AmputateCommand>
{
    /// <summary>
    /// The name the command crosses between machines under.
    /// </summary>
    public const string Name = "amputate";

    public void Write(BinaryWriter writer, AmputateCommand command)
    {
        foreach (var who in new[] { command.Surgeon, command.Patient })
        {
            writer.Write(who.Slot);
            writer.Write(who.Generation);
        }

        writer.Write((byte)command.Limb);
    }

    public AmputateCommand Read(BinaryReader reader, long tick) =>
        new(new CharacterId(reader.ReadInt32(), reader.ReadInt32()), new CharacterId(reader.ReadInt32(), reader.ReadInt32()), reader.ReadByte()) { Tick = tick };
}

/// <summary>
/// Cutting a dead limb off: a good medic spills less blood, and a first aid kit closes the wound.
/// </summary>
public static class Amputation
{
    /// <summary>
    /// How near the surgeon has to stand.
    /// </summary>
    public const float Reach = 40;

    /// <summary>
    /// The blood lost under a hand that never learned, and under the best; and how much worse it is on oneself.
    /// </summary>
    public const float WorstBlood = 30, BestBlood = 8, OnOneself = 1.3f;

    /// <summary>
    /// The first aid a cut takes, and the share of the bleeding left with it.
    /// </summary>
    public const float KitUse = 20, KitBleeding = 0.2f;

    /// <summary>
    /// The stress of losing a limb.
    /// </summary>
    public const float Shock = 30;

    /// <summary>
    /// The blood lost under a surgeon with this <paramref name="medic"/> skill.
    /// </summary>
    public static float Blood(float medic, bool oneself) =>
        float.Lerp(WorstBlood, BestBlood, Math.Clamp(medic / 100, 0, 1)) * (oneself ? OnOneself : 1);

    /// <summary>
    /// Carries the command out; null when done, else why not.
    /// </summary>
    public static string? Do(World world, PopulationData data, PeopleBook book, FleshAndFearSettings settings, AmputateCommand command)
    {
        var table = world.Characters;
        if (!table.TryResolveNext(command.Surgeon, out int s) || !table.TryResolveNext(command.Patient, out int p)) return "They are gone.";
        if (table.Cold(s) is not { Medical: { } hands } surgeon || table.Cold(p) is not { } patient) return "They are gone.";
        if (command.Limb is < 0 or >= Frost.Limbs || book.Find(patient.LastingId) is not { } person || person.Dead[command.Limb] <= 0) return "That limb is not dead.";
        if (hands.Incapacitated || surgeon.InCombat) return "Nobody can cut a limb off now.";
        var surgeonNeeds = book.Find(surgeon.LastingId);
        if (!Enumerable.Range(0, 2).Any(arm => ArmWorks(hands.LimbPart(arm), surgeonNeeds, arm))) return "It takes a working arm to cut a limb off.";
        if (Vector3.Distance(table.Next[s].Position, table.Next[p].Position) > Reach) return "Too far away to cut a limb off.";

        var kit = Kit(surgeon.Inventory);
        var how = new LimbAmputation
        {
            By = command.Surgeon,
            BloodLoss = Blood(surgeon.Stats?[StatsEnumerated.Medic] ?? 0, s == p),
            Bleeding = kit is null ? 1 : KitBleeding,
            TreatedStump = kit is not null,
        };
        if (!LimbSurgery.Amputate(world, data, command.Patient, command.Limb, how)) return "That limb cannot be cut off.";

        if (kit is not null) Use(surgeon.Inventory!, kit);
        person.Dead[command.Limb] = 0;
        if (settings.Stress) person.Stress = MathF.Min(person.Stress + Shock, Rates.Full);
        return null;
    }

    /// <summary>
    /// Whether an arm can hold the blade. A frozen or dead one cannot, though it heals a little between two updates.
    /// </summary>
    public static bool ArmWorks(HealthPart? part, Person? needs, int arm) =>
        part is { IsDown: false, Fraction: > 0 } && !(needs is { } person && (person.Frozen[arm] > 0 || person.Dead[arm] > 0));

    /// <summary>
    /// The first aid kit the surgeon would use, the emptiest first.
    /// </summary>
    static ItemInstance? Kit(Inventory? inventory) =>
        inventory?.Items.Concat(inventory.Backpack?.Contents?.Items ?? []).Where(i => i.ItemFunction == ItemInfo.FirstAidKitFunction && i.Charges > 0).MinBy(i => i.Charges);

    static void Use(Inventory inventory, ItemInstance kit)
    {
        kit.Charges -= KitUse;
        if (kit.Charges > 0) return;

        bool more = kit.Quantity > 1;
        inventory.RemoveOne(kit);
        if (more) kit.Charges = kit.MaxCharges;
    }
}
