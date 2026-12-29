using System.Numerics;
using FleshAndFear.Needs;
using FleshAndFear.Water;
using Meitou.Simulation;
using Meitou.Simulation.Items;
using Meitou.Simulation.Network;

namespace FleshAndFear.Show;

/// <summary>
/// One person's needs as the gauges show them, in whole points; null for a need the settings turn off. <paramref name="Fears"/> names
/// the kinds it fears, <paramref name="Trend"/> tells where its temperature goes,
/// <paramref name="Canteen"/> how much its canteens hold (null: it has none) and <paramref name="Foul"/> whether that is foul;
/// <paramref name="Frozen"/> and <paramref name="Dead"/> are its limbs lost to the cold, a bit each (<see cref="Weather.Frost"/>), and
/// <paramref name="Cover"/> how far that shows on each (<see cref="Weather.Frost.Cover"/>). <paramref name="Moods"/> are
/// its moods in the order of <see cref="Mind.Moods"/>.
/// </summary>
public readonly record struct NeedsReading(int? Water, int? Heat, int? Stress, string Fears = "", Trend Trend = Trend.Steady, bool Wet = false,
    int? Canteen = null, bool Foul = false, byte Frozen = 0, byte Dead = 0, Vector4 Cover = default, Vector3 Moods = default)
{
    /// <summary>
    /// The reading of <paramref name="person"/>. Water is rounded up, so 0 means none is left.
    /// </summary>
    public static NeedsReading Of(Person person, FleshAndFearSettings settings, Inventory? inventory = null) => new(
        settings.Thirst ? (int)MathF.Ceiling(person.Water) : null,
        settings.Temperature ? (int)person.Heat : null,
        settings.Stress ? (int)person.Stress : null,
        settings.Stress ? string.Join(", ", person.Memories.Values.Where(m => m.Feared).OrderByDescending(m => m.Score).Take(MostFears).Select(m => m.Name)) : "",
        person.Around - person.Heat is var gap && gap > Noticeable ? Trend.Warming : gap < -Noticeable ? Trend.Cooling : Trend.Steady,
        person.Wet >= 30,
        settings.Thirst && inventory is not null && WaterItems.Canteens(inventory).Any()
            ? (int)MathF.Ceiling(WaterItems.Canteens(inventory).Sum(WaterItems.Left)) : null,
        settings.Thirst && inventory is not null && WaterItems.Canteens(inventory).Any(WaterItems.Dirty),
        Weather.Frost.Mask(person.Frozen), Weather.Frost.Mask(person.Dead),
        settings.Temperature ? new Vector4(Shown(person, 0), Shown(person, 1), Shown(person, 2), Shown(person, 3)) : default,
        settings.HasMoods ? new Vector3((int)person.Moods[0], (int)person.Moods[1], (int)person.Moods[2]) : default);

    /// <summary>
    /// A limb's cover in hundredths, as it crosses the network.
    /// </summary>
    static float Shown(Person person, int limb) => MathF.Round(100 * Weather.Frost.Cover(person, limb)) / 100;

    /// <summary>
    /// The gap to the surroundings from which a change is worth telling.
    /// </summary>
    const float Noticeable = 10;

    /// <summary>
    /// How many feared kinds are named, the worst first.
    /// </summary>
    const int MostFears = 3;
}

/// <summary>
/// Where someone's temperature goes.
/// </summary>
public enum Trend : byte
{
    /// <summary>
    /// Nowhere much.
    /// </summary>
    Steady,

    /// <summary>
    /// Up.
    /// </summary>
    Warming,

    /// <summary>
    /// Down.
    /// </summary>
    Cooling,
}

/// <summary>
/// What the interface shows of the mod: everyone's needs. The needs system publishes it with each snapshot, and a joined player's game gets it
/// through <see cref="NeedsViewCodec"/>, as it runs no mod systems itself.
/// </summary>
public sealed record NeedsView(IReadOnlyDictionary<CharacterId, NeedsReading> Readings)
{
    /// <summary>
    /// The reading of <paramref name="who"/> in <paramref name="snapshot"/>, or null for someone without needs.
    /// </summary>
    public static NeedsReading? Of(WorldSnapshot? snapshot, CharacterId who) =>
        snapshot?.Extra<NeedsView>() is { } view && view.Readings.TryGetValue(who, out var reading) ? reading : null;
}

/// <summary>
/// Writes <see cref="NeedsView"/> for a joined player's game and reads it back there: each need in one byte, then the fears, the trend, the wetness, the canteen,
/// the limbs and the moods.
/// </summary>
public sealed class NeedsViewCodec : ISnapshotExtraCodec<NeedsView>
{
    /// <summary>
    /// The name the view crosses between machines under (<c>fleshandfear:needs</c>).
    /// </summary>
    public const string Name = "needs";

    /// <summary>
    /// The byte of a need turned off.
    /// </summary>
    const sbyte Off = sbyte.MinValue;

    public void Write(BinaryWriter writer, NeedsView extra)
    {
        writer.Write(extra.Readings.Count);
        foreach (var (who, reading) in extra.Readings)
        {
            writer.Write(who.Slot);
            writer.Write(who.Generation);
            writer.Write((sbyte)(reading.Water ?? Off));
            writer.Write((sbyte)(reading.Heat ?? Off));
            writer.Write((sbyte)(reading.Stress ?? Off));
            writer.Write(reading.Fears);
            writer.Write((byte)reading.Trend);
            writer.Write(reading.Wet);
            writer.Write(reading.Canteen ?? -1);
            writer.Write(reading.Foul);
            writer.Write(reading.Frozen);
            writer.Write(reading.Dead);
            for (int limb = 0; limb < Weather.Frost.Limbs; limb++) writer.Write((sbyte)MathF.Round(100 * reading.Cover[limb]));
            for (int mood = 0; mood < Mind.Moods.Count; mood++) writer.Write((byte)reading.Moods[mood]);
        }
    }

    public NeedsView Read(BinaryReader reader)
    {
        int count = reader.ReadInt32();
        var readings = new Dictionary<CharacterId, NeedsReading>();
        for (int k = 0; k < count; k++)
        {
            var who = new CharacterId(reader.ReadInt32(), reader.ReadInt32());
            readings[who] = new NeedsReading(Need(reader), Need(reader), Need(reader), reader.ReadString(), (Trend)reader.ReadByte(), reader.ReadBoolean(),
                reader.ReadInt32() is var canteen and >= 0 ? canteen : null, reader.ReadBoolean(), reader.ReadByte(), reader.ReadByte(),
                new Vector4(reader.ReadSByte(), reader.ReadSByte(), reader.ReadSByte(), reader.ReadSByte()) / 100,
                new Vector3(reader.ReadByte(), reader.ReadByte(), reader.ReadByte()));
        }

        return new NeedsView(readings);
    }

    /// <summary>
    /// The next need, or null for one turned off.
    /// </summary>
    static int? Need(BinaryReader reader) => reader.ReadSByte() is var value and not Off ? value : null;
}
