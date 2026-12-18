using System.Text;
using Meitou.Simulation;

namespace KenZzz.Stamina;

/// <summary>
/// Every tracked character's <see cref="Sleeper"/> by lasting id, in lasting id order so saves and the state hash come out the same on every
/// machine.
/// </summary>
public sealed class StaminaBook
{
    /// <summary>
    /// The save layout's version: 1 holds each character's lasting id and stamina; 2 adds its collapses, relief, Bathhouse timers and good sleep;
    /// 3 adds the Auto-Sleep option after the sleepers; 4 adds each sleeper's last rest; 5 its last time
    /// in a bed or bedroll; 6 whether it is keeping watch; 7 the bed Auto-Sleep sent it to; 8 the option per faction after the default.
    /// </summary>
    public const int SaveVersion = 8;

    /// <summary>
    /// The sleepers by lasting id.
    /// </summary>
    readonly SortedDictionary<ulong, Sleeper> _sleepers = [];

    /// <summary>
    /// How many characters are tracked.
    /// </summary>
    public int Count => _sleepers.Count;

    /// <summary>
    /// The Auto-Sleep option's value in a game that has not saved one: on.
    /// </summary>
    public const bool SleepWhenTiredByDefault = true;

    /// <summary>
    /// The Auto-Sleep option of a played faction that has not set its own: on, or the one option an older save kept.
    /// </summary>
    public bool SleepWhenTired { get; set; } = SleepWhenTiredByDefault;

    /// <summary>
    /// The squad AI tab's Auto-Sleep option of each played faction that set it, by faction index, in index order.
    /// </summary>
    readonly SortedDictionary<int, bool> _options = [];

    /// <summary>
    /// The options set per faction; replaced whole on every change, so a reader can keep it.
    /// </summary>
    public IReadOnlyDictionary<int, bool> Options { get; private set; } = new Dictionary<int, bool>();

    /// <summary>
    /// Whether Auto-Sleep is on for <paramref name="faction"/>.
    /// </summary>
    public bool SleepsWhenTired(int faction) => _options.TryGetValue(faction, out bool on) ? on : SleepWhenTired;

    /// <summary>
    /// Sets the Auto-Sleep option of <paramref name="faction"/>.
    /// </summary>
    public void SetSleepWhenTired(int faction, bool on)
    {
        _options[faction] = on;
        Options = new Dictionary<int, bool>(_options);
    }

    /// <summary>
    /// The sleeper of <paramref name="id"/>, made fully rested the first time it is asked for.
    /// </summary>
    public Sleeper Of(LastingId id)
    {
        if (!_sleepers.TryGetValue(id.Value, out var sleeper)) _sleepers[id.Value] = sleeper = new Sleeper();
        return sleeper;
    }

    /// <summary>
    /// The sleeper of <paramref name="id"/>, or null when it is not tracked.
    /// </summary>
    public Sleeper? Find(LastingId id) => _sleepers.GetValueOrDefault(id.Value);

    /// <summary>
    /// Stops tracking <paramref name="id"/> (a character that died).
    /// </summary>
    public void Forget(LastingId id) => _sleepers.Remove(id.Value);

    #region Saving

    /// <summary>
    /// Writes the book.
    /// </summary>
    public void Write(Stream stream)
    {
        using var w = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
        w.Write(SaveVersion);
        w.Write(_sleepers.Count);
        foreach (var (id, sleeper) in _sleepers)
        {
            w.Write(id);
            w.Write(sleeper.Stamina);
            WriteRest(w, sleeper);
            w.Write(sleeper.LastRested);
            w.Write(sleeper.LastBedded);
            w.Write(sleeper.OnWatch);
            w.Write(sleeper.AutoBed is not null);
            if (sleeper.AutoBed is { } bed) w.Write(bed);
        }

        w.Write(SleepWhenTired);
        w.Write(_options.Count);
        foreach (var (faction, on) in _options)
        {
            w.Write(faction);
            w.Write(on);
        }
    }

    /// <summary>
    /// Writes what layout 2 adds to a sleeper.
    /// </summary>
    static void WriteRest(BinaryWriter w, Sleeper sleeper)
    {
        w.Write(sleeper.Collapses.Count);
        foreach (double hour in sleeper.Collapses) w.Write(hour);
        w.Write(sleeper.ReliefUntil);
        w.Write(sleeper.SoothedTicks);
        w.Write(sleeper.MassagedTicks);
        w.Write(sleeper.SleptWell);
    }

    /// <summary>
    /// Replaces the book with a written one; a layout newer than this build knows leaves it empty, so everyone starts rested.
    /// </summary>
    public void Read(Stream stream)
    {
        _sleepers.Clear();
        _options.Clear();
        Options = new Dictionary<int, bool>();
        SleepWhenTired = SleepWhenTiredByDefault;
        using var r = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);
        int version = r.ReadInt32();
        if (version is < 1 or > SaveVersion) return;

        int count = r.ReadInt32();
        for (int k = 0; k < count; k++)
        {
            ulong id = r.ReadUInt64();
            var sleeper = new Sleeper { Stamina = Math.Clamp(r.ReadSingle(), 0, StaminaRates.Full) };
            if (version >= 2) ReadRest(r, sleeper);
            if (version >= 4) sleeper.LastRested = r.ReadDouble();
            if (version >= 5) sleeper.LastBedded = r.ReadDouble();
            if (version >= 6) sleeper.OnWatch = r.ReadBoolean();
            if (version >= 7 && r.ReadBoolean()) sleeper.AutoBed = r.ReadString();
            _sleepers[id] = sleeper;
        }

        if (version >= 3) SleepWhenTired = r.ReadBoolean();
        if (version >= 8) ReadOptions(r);
    }

    /// <summary>
    /// Reads what layout 8 adds: the option per faction.
    /// </summary>
    void ReadOptions(BinaryReader r)
    {
        int count = r.ReadInt32();
        for (int k = 0; k < count; k++) _options[r.ReadInt32()] = r.ReadBoolean();
        Options = new Dictionary<int, bool>(_options);
    }

    /// <summary>
    /// Reads what layout 2 adds to a sleeper.
    /// </summary>
    static void ReadRest(BinaryReader r, Sleeper sleeper)
    {
        int collapses = r.ReadInt32();
        for (int k = 0; k < collapses; k++) sleeper.Collapses.Add(r.ReadDouble());
        sleeper.ReliefUntil = r.ReadDouble();
        sleeper.SoothedTicks = r.ReadInt64();
        sleeper.MassagedTicks = r.ReadInt64();
        sleeper.SleptWell = r.ReadBoolean();
    }

    #endregion

    /// <summary>
    /// Adds the book to the world's state hash.
    /// </summary>
    public void Hash(ref StateHasher hasher)
    {
        hasher.Add(SleepWhenTired);
        hasher.Add(_options.Count);
        foreach (var (faction, on) in _options)
        {
            hasher.Add(faction);
            hasher.Add(on);
        }

        hasher.Add(_sleepers.Count);
        foreach (var (id, sleeper) in _sleepers)
        {
            hasher.Add(id);
            hasher.Add(sleeper.Stamina);
            hasher.Add(sleeper.Collapses.Count);
            foreach (double hour in sleeper.Collapses) hasher.Add(hour);
            hasher.Add(sleeper.ReliefUntil);
            hasher.Add(sleeper.SoothedTicks);
            hasher.Add(sleeper.MassagedTicks);
            hasher.Add(sleeper.SleptWell);
            hasher.Add(sleeper.LastRested);
            hasher.Add(sleeper.LastBedded);
            hasher.Add(sleeper.OnWatch);
            hasher.Add(sleeper.AutoBed is { } bed ? Rng.StableHash(bed) : 0UL);
        }
    }
}
