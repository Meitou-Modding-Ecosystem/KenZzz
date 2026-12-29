using System.Numerics;
using FleshAndFear.Animations;
using FleshAndFear.Needs;
using FleshAndFear.Show;
using FleshAndFear.Water;
using Meitou.Simulation;
using Meitou.Simulation.Network;
using Meitou.Simulation.Player;

namespace FleshAndFear.Mind;

/// <summary>
/// What one person can do for another.
/// </summary>
public enum Kindness : byte
{
    /// <summary>
    /// Talk it down and stand by it.
    /// </summary>
    Comfort,

    /// <summary>
    /// Give it water, held to its mouth if need be.
    /// </summary>
    Water,
}

/// <summary>
/// The player has <paramref name="Helper"/> walk to <paramref name="Patient"/> and care for it.
/// </summary>
public sealed record CareCommand(CharacterId Helper, CharacterId Patient, Kindness Kind) : SimCommand;

/// <summary>
/// Writes and reads a <see cref="CareCommand"/>.
/// </summary>
public sealed class CareCodec : ICommandCodec<CareCommand>
{
    /// <summary>
    /// The name the command crosses between machines under.
    /// </summary>
    public const string Name = "care";

    public void Write(BinaryWriter writer, CareCommand command)
    {
        foreach (var who in new[] { command.Helper, command.Patient })
        {
            writer.Write(who.Slot);
            writer.Write(who.Generation);
        }

        writer.Write((byte)command.Kind);
    }

    public CareCommand Read(BinaryReader reader, long tick) => new(new CharacterId(reader.ReadInt32(), reader.ReadInt32()),
        new CharacterId(reader.ReadInt32(), reader.ReadInt32()), (Kindness)reader.ReadByte()) { Tick = tick };
}

/// <summary>
/// People caring for each other: the helper walks over, however the other moves, and then comforts it or gives it water. Any other order to the
/// helper ends it. Under way it is not saved.
/// </summary>
public sealed class Care(FleshAndFearSettings settings, PeopleBook book, Voice voice, Thirst thirst, Panic panic)
{
    /// <summary>
    /// How near the helper has to come, and the seconds it tries for.
    /// </summary>
    public const float Reach = 30, Patience = 60;

    /// <summary>
    /// How far from the other it walks to, and the seconds between two looks at where that is now.
    /// </summary>
    const float Beside = 12, Again = 2;

    /// <summary>
    /// What comfort takes off the stress, by a confident helper too, and off anxiety and gloom; and the game hours until it helps again.
    /// </summary>
    public const float Calms = 25, ConfidentCalms = 35, Eases = 12, Hours = 4;

    /// <summary>
    /// The stress from which someone wants comfort, and from which nobody can give any.
    /// </summary>
    public const float WantsFrom = 40, TooAfraid = 70;

    sealed class Errand(CareCommand command)
    {
        public CareCommand Command { get; } = command;

        public float Seconds { get; set; }
    }

    readonly List<Errand> _errands = [];

    /// <summary>
    /// The walks given here, so that they do not end the errand they are for.
    /// </summary>
    readonly HashSet<SimCommand> _walks = new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// Whether someone with this <paramref name="reading"/> would be better for comfort, or for water.
    /// </summary>
    public static bool Wants(in NeedsReading reading, Kindness kind) => kind == Kindness.Water
        ? reading.Water < Thirst.SipsAt
        : reading.Stress >= WantsFrom || reading.Moods[Moods.Anxiety] >= Moods.Felt || reading.Moods[Moods.Gloom] >= Moods.Felt;

    /// <summary>
    /// Sends the helper off, or answers why not.
    /// </summary>
    public string? Start(World world, CareCommand command)
    {
        if (Refuses(world, command, out _, out _) is { } refused) return refused;

        _errands.RemoveAll(e => e.Command.Helper == command.Helper);
        _errands.Add(new Errand(command));
        return null;
    }

    /// <summary>
    /// Forgets the errand of everyone the player gives another order.
    /// </summary>
    public void Heard(World world, IReadOnlyList<SimCommand> commands)
    {
        if (_errands.Count == 0) return;

        foreach (var command in commands)
        {
            if (_walks.Contains(command)) continue;
            if ((command is StopCommand stop ? stop.Characters : OrderGiver.Ordered(command)) is not { } named) continue;

            var who = world.Ordered(command, named);
            _errands.RemoveAll(e => who.Contains(e.Command.Helper));
        }
    }

    /// <summary>
    /// Moves every errand on by <paramref name="seconds"/>.
    /// </summary>
    public void Update(World world, float seconds)
    {
        _walks.Clear();
        foreach (var errand in _errands.ToArray())
        {
            string? refused = Refuses(world, errand.Command, out int helper, out int patient);
            if (refused is null && errand.Seconds > Patience) refused = "Could not get to them.";
            if (refused is null)
            {
                var (from, to) = (world.Characters.Next[helper].Position, world.Characters.Next[patient].Position);
                if (Vector3.Distance(from, to) > Reach)
                {
                    if (errand.Seconds % Again < seconds) Walk(world, helper, from, to);
                    errand.Seconds += seconds;
                    continue;
                }

                refused = Do(world, helper, patient, errand.Command.Kind);
                if (errand.Seconds > 0) Stop(world, helper);
            }

            _errands.Remove(errand);
            if (refused is not null) world.Post(errand.Command, refused);
        }
    }

    /// <summary>
    /// Why the helper cannot do it now, or null.
    /// </summary>
    string? Refuses(World world, CareCommand command, out int helper, out int patient)
    {
        var table = world.Characters;
        patient = -1;
        if (!table.TryResolveNext(command.Helper, out helper) || !table.TryResolveNext(command.Patient, out patient) || helper == patient) return "They are gone.";
        if (table.Cold(helper) is not { Medical: { } its } cold || table.Cold(patient) is not { Medical.Dead: false } other) return "They are gone.";
        if (its.Incapacitated || cold.InCombat || !cold.CarriedBy.IsNone) return "They cannot help anyone now.";
        if (book.Find(other.LastingId) is not { } person) return "They need no help.";

        var own = book.Find(cold.LastingId);
        if (own is { Panicking: true }) return "They cannot help anyone now.";
        if (command.Kind == Kindness.Water)
        {
            if (!settings.Thirst || person.Water >= Thirst.SipsAt) return "They are not thirsty.";
            return cold.Inventory is { } inventory && WaterItems.Best(inventory, evenDirty: true) is not null ? null : "There is no water to give.";
        }

        if (other.Medical.Unconscious) return "They cannot hear it.";
        if (person.ComfortHours > 0) return "They were comforted not long ago.";
        return own is { Stress: >= TooAfraid } ? "Too afraid to comfort anyone." : null;
    }

    /// <summary>
    /// The helper, there at last, helps.
    /// </summary>
    string? Do(World world, int helper, int patient, Kindness kind)
    {
        var (cold, other) = (world.Characters.Cold(helper)!, world.Characters.Cold(patient)!);
        var person = book.Find(other.LastingId)!;
        if (kind == Kindness.Water)
        {
            thirst.Give(world, helper, patient, person);
            return null;
        }

        Comfort(person, book.Find(cold.LastingId));
        if (person.Panicking) panic.End(world, patient, other, person);
        AnimationPlayer.Play(world, cold, AnimationSlot.Named("ff_comfort"));
        AnimationPlayer.Play(world, other, AnimationSlot.Named("ff_comforted"));
        voice.Say(world, helper, Voice.Topic.Comforting);
        return null;
    }

    /// <summary>
    /// What kind words do for <paramref name="person"/>; more from a confident helper (null: one without feelings).
    /// </summary>
    public static void Comfort(Person person, Person? helper)
    {
        person.Stress = MathF.Max(person.Stress - (helper is not null && Moods.Tier(helper, Moods.Confidence) > 0 ? ConfidentCalms : Calms), 0);
        Moods.Comfort(person, Eases);
        person.ComfortHours = Hours;
    }

    void Walk(World world, int helper, Vector3 from, Vector3 to)
    {
        var back = from - to;
        back.Y = 0;
        Give(world, new MoveOrder([world.Characters.IdOf(helper)], to + Vector3.Normalize(back) * Beside)
            { Tick = world.Tick + 1, Seat = Panic.SeatOf(world, world.Characters.Cold(helper)!) });
    }

    void Stop(World world, int helper) =>
        Give(world, new StopCommand([world.Characters.IdOf(helper)]) { Tick = world.Tick + 1, Seat = Panic.SeatOf(world, world.Characters.Cold(helper)!) });

    void Give(World world, SimCommand order)
    {
        _walks.Add(order);
        world.Defer(order);
    }

    public void Hash(ref StateHasher hasher)
    {
        hasher.Add(_errands.Count);
        foreach (var errand in _errands)
        {
            hasher.Add(errand.Command.Helper.Slot);
            hasher.Add(errand.Command.Patient.Slot);
            hasher.Add(errand.Seconds);
        }
    }
}
