using System.Text;
using KenZzz.Talk;
using Meitou.Simulation;
using Meitou.Simulation.Network;

namespace KenZzz.Network;

/// <summary>
/// What the interface shows of the mod (docs/kenzzz.md "Multiplayer"): the character panel's readings and each faction's Auto-Sleep option. The
/// stamina system publishes it with each snapshot (<see cref="WorldSnapshot.Extra{T}"/>), and a joined player's game gets it through
/// <see cref="KenZzzViewCodec"/>, as it runs no mod systems itself.
/// </summary>
public sealed record KenZzzView
{
    /// <summary>
    /// The view before a world runs: nobody tracked, Auto-Sleep on.
    /// </summary>
    public static readonly KenZzzView Empty = new();

    /// <summary>
    /// The panel readings of every tracked character.
    /// </summary>
    public IReadOnlyDictionary<CharacterId, PanelReading> Readings { get; init; } = new Dictionary<CharacterId, PanelReading>();

    /// <summary>
    /// The Auto-Sleep option of each faction that set it, by faction index.
    /// </summary>
    public IReadOnlyDictionary<int, bool> Options { get; init; } = new Dictionary<int, bool>();

    /// <summary>
    /// The Auto-Sleep option of a faction that has not set its own.
    /// </summary>
    public bool SleepWhenTired { get; init; } = Stamina.StaminaBook.SleepWhenTiredByDefault;

    /// <summary>
    /// Whether Auto-Sleep is on for <paramref name="faction"/>.
    /// </summary>
    public bool SleepsWhenTired(int faction) => Options.TryGetValue(faction, out bool on) ? on : SleepWhenTired;

    /// <summary>
    /// The reading of <paramref name="who"/>, or null when it is not tracked.
    /// </summary>
    public PanelReading? Of(CharacterId who) => Readings.TryGetValue(who, out var reading) ? reading : null;

    /// <summary>
    /// The view in <paramref name="snapshot"/>, or <see cref="Empty"/> before a world runs.
    /// </summary>
    public static KenZzzView In(WorldSnapshot? snapshot) => snapshot?.Extra<KenZzzView>() ?? Empty;
}

/// <summary>
/// Writes <see cref="KenZzzView"/> for a joined player's game and reads it back there. The readings change at each stamina update only, so the
/// bytes of the last view written are written again while it is the same object.
/// </summary>
public sealed class KenZzzViewCodec : ISnapshotExtraCodec<KenZzzView>
{
    /// <summary>
    /// The name the view crosses between machines under (<c>kenzzz:view</c>).
    /// </summary>
    public const string Name = "view";

    /// <summary>
    /// The last view written and its bytes.
    /// </summary>
    (KenZzzView? View, byte[] Bytes) _last = (null, []);

    public void Write(BinaryWriter writer, KenZzzView extra)
    {
        if (!ReferenceEquals(_last.View, extra)) _last = (extra, Bytes(extra));
        writer.Write(_last.Bytes);
    }

    public KenZzzView Read(BinaryReader reader)
    {
        bool sleepWhenTired = reader.ReadBoolean();
        int options = reader.ReadInt32();
        var byFaction = new Dictionary<int, bool>(options);
        for (int k = 0; k < options; k++) byFaction[reader.ReadInt32()] = reader.ReadBoolean();

        int count = reader.ReadInt32();
        var readings = new Dictionary<CharacterId, PanelReading>(count);
        for (int k = 0; k < count; k++)
        {
            var who = new CharacterId(reader.ReadInt32(), reader.ReadInt32());
            readings[who] = new PanelReading(reader.ReadSingle(), reader.ReadDouble(), reader.ReadBoolean());
        }

        return new KenZzzView { SleepWhenTired = sleepWhenTired, Options = byFaction, Readings = readings };
    }

    /// <summary>
    /// The bytes of <paramref name="view"/>.
    /// </summary>
    static byte[] Bytes(KenZzzView view)
    {
        using var stream = new MemoryStream();
        using (var w = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true)) WriteView(w, view);
        return stream.ToArray();
    }

    /// <summary>
    /// Writes the default, the options, then the readings.
    /// </summary>
    static void WriteView(BinaryWriter w, KenZzzView view)
    {
        w.Write(view.SleepWhenTired);
        w.Write(view.Options.Count);
        foreach (var (faction, on) in view.Options)
        {
            w.Write(faction);
            w.Write(on);
        }

        w.Write(view.Readings.Count);
        foreach (var (who, reading) in view.Readings)
        {
            w.Write(who.Slot);
            w.Write(who.Generation);
            w.Write(reading.Stamina);
            w.Write(reading.HoursAwake);
            w.Write(reading.Asleep);
        }
    }
}
