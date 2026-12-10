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
    /// The save layout's version: 1 holds each character's lasting id and stamina.
    /// </summary>
    public const int SaveVersion = 1;

    /// <summary>
    /// The sleepers by lasting id.
    /// </summary>
    readonly SortedDictionary<ulong, Sleeper> _sleepers = [];

    /// <summary>
    /// How many characters are tracked.
    /// </summary>
    public int Count => _sleepers.Count;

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
        }
    }

    /// <summary>
    /// Replaces the book with a written one; a layout newer than this build knows leaves it empty, so everyone starts rested.
    /// </summary>
    public void Read(Stream stream)
    {
        _sleepers.Clear();
        using var r = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);
        int version = r.ReadInt32();
        if (version is < 1 or > SaveVersion) return;

        int count = r.ReadInt32();
        for (int k = 0; k < count; k++)
        {
            ulong id = r.ReadUInt64();
            _sleepers[id] = new Sleeper { Stamina = Math.Clamp(r.ReadSingle(), 0, StaminaRates.Full) };
        }
    }

    #endregion

    /// <summary>
    /// Adds the book to the world's state hash.
    /// </summary>
    public void Hash(ref StateHasher hasher)
    {
        hasher.Add(_sleepers.Count);
        foreach (var (id, sleeper) in _sleepers)
        {
            hasher.Add(id);
            hasher.Add(sleeper.Stamina);
        }
    }
}
