using System.Text;
using FleshAndFear.Mind;
using Meitou.Simulation;

namespace FleshAndFear.Needs;

/// <summary>
/// Every tracked <see cref="Person"/> by lasting id, in id order so saves and the state hash come out the same on every machine.
/// </summary>
public sealed class PeopleBook
{
    /// <summary>
    /// The save layout's version: 2 added the mind (memories, the last foe, panic), 3 the wetness, 4 illness and boiling, 5 frozen limbs, 6 drink and moods, 7 tea, cloth and comfort.
    /// </summary>
    public const int SaveVersion = 7;

    /// <summary>
    /// The people by lasting id.
    /// </summary>
    readonly SortedDictionary<ulong, Person> _people = [];

    /// <summary>
    /// How many people are tracked.
    /// </summary>
    public int Count => _people.Count;

    /// <summary>
    /// Everyone tracked.
    /// </summary>
    public IEnumerable<Person> People => _people.Values;

    /// <summary>
    /// The person of <paramref name="id"/>, made well the first time it is asked for.
    /// </summary>
    public Person Of(LastingId id)
    {
        if (!_people.TryGetValue(id.Value, out var person)) _people[id.Value] = person = new Person();
        return person;
    }

    /// <summary>
    /// The person of <paramref name="id"/>, or null when it is not tracked.
    /// </summary>
    public Person? Find(LastingId id) => _people.GetValueOrDefault(id.Value);

    /// <summary>
    /// Stops tracking <paramref name="id"/>.
    /// </summary>
    public void Forget(LastingId id) => _people.Remove(id.Value);

    /// <summary>
    /// Writes the book.
    /// </summary>
    public void Write(Stream stream)
    {
        using var w = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
        w.Write(SaveVersion);
        w.Write(_people.Count);
        foreach (var (id, person) in _people)
        {
            w.Write(id);
            w.Write(person.Water);
            w.Write(person.Heat);
            w.Write(person.Stress);
            w.Write(person.DryHours);
            w.Write(person.ExtremeHours);
            WriteMind(w, person);
            w.Write(person.Wet);
            w.Write(person.SickHours);
            w.Write(person.BoilHours);
            foreach (float limb in person.Frozen.Concat(person.Dead)) w.Write(limb);
            w.Write(person.DrunkHours);
            foreach (float value in person.Moods.Append(person.TeaHours).Append(person.CoolHours).Append(person.ComfortHours)) w.Write(value);
        }
    }

    static void WriteMind(BinaryWriter w, Person person)
    {
        w.Write(person.LastFoe ?? "");
        w.Write(person.BlowHours);
        w.Write(person.WasDown);
        w.Write(person.Panicking);
        w.Write(person.PanicSeconds);
        w.Write(person.SafeSeconds);
        w.Write(person.Blocked);
        w.Write(person.SpeedBefore);
        w.Write(person.Memories.Count);
        foreach (var (key, memory) in person.Memories)
        {
            w.Write(key);
            w.Write(memory.Name);
            w.Write(memory.Defeats);
            w.Write(memory.Lost);
            w.Write(memory.Wins);
        }
    }

    static void ReadMind(BinaryReader r, Person person)
    {
        person.LastFoe = r.ReadString() is { Length: > 0 } foe ? foe : null;
        person.BlowHours = r.ReadSingle();
        person.WasDown = r.ReadBoolean();
        person.Panicking = r.ReadBoolean();
        person.PanicSeconds = r.ReadSingle();
        person.SafeSeconds = r.ReadSingle();
        person.Blocked = r.ReadInt32();
        person.SpeedBefore = r.ReadByte();
        int count = r.ReadInt32();
        for (int k = 0; k < count; k++)
        {
            var memory = person.Remember(new Kind(r.ReadString(), r.ReadString()));
            (memory.Defeats, memory.Lost, memory.Wins) = (r.ReadInt32(), r.ReadInt32(), r.ReadInt32());
        }
    }

    /// <summary>
    /// Replaces the book with a written one; a layout newer than this build knows leaves it empty, so everyone starts well.
    /// </summary>
    public void Read(Stream stream)
    {
        _people.Clear();
        using var r = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);
        int version = r.ReadInt32();
        if (version is < 1 or > SaveVersion) return;

        int count = r.ReadInt32();
        for (int k = 0; k < count; k++)
        {
            ulong id = r.ReadUInt64();
            var person = _people[id] = new Person
            {
                Water = r.ReadSingle(),
                Heat = r.ReadSingle(),
                Stress = r.ReadSingle(),
                DryHours = r.ReadSingle(),
                ExtremeHours = r.ReadSingle(),
            };
            if (version >= 2) ReadMind(r, person);
            if (version >= 3) person.Wet = r.ReadSingle();
            if (version >= 4) (person.SickHours, person.BoilHours) = (r.ReadSingle(), r.ReadSingle());
            if (version < 5) continue;

            for (int limb = 0; limb < person.Frozen.Length; limb++) person.Frozen[limb] = r.ReadSingle();
            for (int limb = 0; limb < person.Dead.Length; limb++) person.Dead[limb] = r.ReadSingle();
            if (version < 6) continue;

            person.DrunkHours = r.ReadSingle();
            for (int mood = 0; mood < person.Moods.Length; mood++) person.Moods[mood] = r.ReadSingle();
            if (version >= 7) (person.TeaHours, person.CoolHours, person.ComfortHours) = (r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        }
    }

    /// <summary>
    /// Adds the book to the world's state hash.
    /// </summary>
    public void Hash(ref StateHasher hasher)
    {
        hasher.Add(_people.Count);
        foreach (var (id, person) in _people)
        {
            hasher.Add(id);
            hasher.Add(person.Water);
            hasher.Add(person.Heat);
            hasher.Add(person.Stress);
            hasher.Add(person.DryHours);
            hasher.Add(person.ExtremeHours);
            HashMind(ref hasher, person);
            hasher.Add(person.Wet);
            hasher.Add(person.SickHours);
            hasher.Add(person.BoilHours);
            foreach (float limb in person.Frozen.Concat(person.Dead)) hasher.Add(limb);
            hasher.Add(person.DrunkHours);
            foreach (float value in person.Moods.Append(person.TeaHours).Append(person.CoolHours).Append(person.ComfortHours)) hasher.Add(value);
        }
    }

    static void HashMind(ref StateHasher hasher, Person person)
    {
        hasher.Add(person.LastFoe is { } foe ? Rng.StableHash(foe) : 0UL);
        hasher.Add(person.BlowHours);
        hasher.Add(person.WasDown ? 1 : 0);
        hasher.Add(person.Panicking ? 1 : 0);
        hasher.Add(person.PanicSeconds);
        hasher.Add(person.SafeSeconds);
        hasher.Add(person.Blocked);
        hasher.Add((int)person.SpeedBefore);
        hasher.Add(person.Memories.Count);
        foreach (var (key, memory) in person.Memories)
        {
            hasher.Add(Rng.StableHash(key));
            hasher.Add(memory.Defeats);
            hasher.Add(memory.Lost);
            hasher.Add(memory.Wins);
        }
    }
}
