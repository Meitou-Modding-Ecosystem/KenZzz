using System.Numerics;
using FleshAndFear.Needs;
using Meitou.Simulation;
using Meitou.Simulation.Locks;
using Meitou.Simulation.Movement;
using Meitou.Simulation.Player;

namespace FleshAndFear.Mind;

/// <summary>
/// Panic: at <see cref="From"/> stress with danger near, a person drops its orders and its fight and runs from the enemies, deaf to the player,
/// until nothing threatens it or it runs out of breath. It runs on move orders this gives, as a player's order is what ends a fight and holds its
/// people's own minds; the game's flee system (<see cref="Meitou.Simulation.Aggro.FleeSystem"/>) is for NPCs, and their minds stop its runs.
/// </summary>
public sealed class Panic(PeopleBook book)
{
    /// <summary>
    /// The stress panic starts at, and what is left once the run is over.
    /// </summary>
    public const float From = 90, After = 80;

    /// <summary>
    /// Seconds of running before a person has to stop, enemies or not.
    /// </summary>
    public const float Breath = 40;

    /// <summary>
    /// Seconds without sensing an enemy before a runner believes it got away: one behind its back is out of its sight at once.
    /// </summary>
    public const float Trust = 6;

    /// <summary>
    /// How far each run goes, and the seconds until the way is chosen again.
    /// </summary>
    const float Run = 800, Turn = 4;

    /// <summary>
    /// The orders this gave for the next tick, let through while the player's are not.
    /// </summary>
    readonly HashSet<SimCommand> _own = new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// Forgets the orders given before this tick: they have been carried out.
    /// </summary>
    public void Tick() => _own.Clear();

    /// <summary>
    /// Starts, steers or ends the panic of the character in <paramref name="slot"/>; true when it starts.
    /// </summary>
    public bool Update(World world, int slot, CharacterCold cold, Person person, Danger danger, float seconds)
    {
        if (!person.Panicking)
        {
            if (person.Stress < From || !danger.Any || !CanRun(cold)) return false;

            (person.Panicking, person.PanicSeconds, person.SafeSeconds, person.Blocked, person.SpeedBefore) = (true, 0, 0, 0, cold.RunSpeed);
            cold.RunSpeed = SpeedMode.Free;
            Send(world, slot, cold, person, danger);
            return true;
        }

        float before = person.PanicSeconds;
        person.PanicSeconds += seconds;
        person.SafeSeconds = danger.Any ? 0 : person.SafeSeconds + seconds;
        if (person.SafeSeconds >= Trust || person.PanicSeconds >= Breath || !CanRun(cold)) End(world, slot, cold, person);
        else if (world.Characters.Next[slot].Task != (byte)CharacterTask.GoTo)
        {
            person.Blocked++;
            Send(world, slot, cold, person, danger);
        }
        else if (MathF.Floor(before / Turn) != MathF.Floor(person.PanicSeconds / Turn))
        {
            person.Blocked = 0;
            Send(world, slot, cold, person, danger);
        }

        return false;
    }

    /// <summary>
    /// Orders the character to run from the middle of its enemies; on the way it goes when it senses
    /// none. Each way that proved blocked turns it an eighth farther, right and left in turn.
    /// </summary>
    void Send(World world, int slot, CharacterCold cold, Person person, Danger danger)
    {
        var here = world.Characters.Next[slot].Position;
        var way = danger.Enemies > 0 ? here - danger.Centre : world.Characters.Next[slot].Velocity;
        way.Y = 0;
        way = way.LengthSquared() > 1e-4f ? Vector3.Normalize(way) : Vector3.UnitX;
        float turn = (person.Blocked + 1) / 2 * (person.Blocked % 2 == 0 ? -1 : 1) * MathF.PI / 4;
        way = Vector3.Transform(way, Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn));
        Give(world, new MoveOrder([world.Characters.IdOf(slot)], here + way * Run) { Tick = world.Tick + 1, Seat = SeatOf(world, cold) });
    }

    void Give(World world, SimCommand order)
    {
        _own.Add(order);
        world.Defer(order);
    }

    /// <summary>
    /// The seat of the character's player: seat 0 may not order another player's people.
    /// </summary>
    public static int SeatOf(World world, CharacterCold cold)
    {
        foreach (var seat in world.Players.Seats)
            if (seat.Faction.Index == cold.Faction) return seat.Id;
        return 0;
    }

    /// <summary>
    /// The commands left when nobody in panic takes any.
    /// </summary>
    public IReadOnlyList<SimCommand> Take(World world, IReadOnlyList<SimCommand> commands)
    {
        if (commands.Count == 0 || !AnyInPanic) return commands;

        var left = new List<SimCommand>(commands.Count);
        foreach (var command in commands)
        {
            var named = command is StopCommand stop ? stop.Characters : OrderGiver.Ordered(command);
            if (named is null || _own.Contains(command))
            {
                left.Add(command);
                continue;
            }

            var who = world.Ordered(command, named);
            var keep = who.Where(id => !InPanic(world, id)).ToArray();
            if (keep.Length == who.Count) left.Add(command);
            else if (keep.Length > 0 && (command is StopCommand s ? s with { Characters = keep } : OrderGiver.With(command, keep)) is { } rest)
                left.Add(rest);
        }

        return left;
    }

    /// <summary>
    /// Whether anyone is in panic.
    /// </summary>
    bool AnyInPanic => book.People.Any(p => p.Panicking);

    bool InPanic(World world, CharacterId id) =>
        world.Characters.TryResolveNext(id, out int slot) && world.Characters.Cold(slot) is { } cold
        && book.Find(cold.LastingId) is { Panicking: true };

    /// <summary>
    /// Whether the character is free to run: up, and not carried, locked up, enslaved, in bed or at a turret.
    /// </summary>
    static bool CanRun(CharacterCold cold) =>
        cold is { Medical.Incapacitated: false, InSomething: HeldState.None, SlaveState: not 1, Gunning: null }
        && cold.CarriedBy.IsNone;

    /// <summary>
    /// Ends the panic: the person stops and is the player's again.
    /// </summary>
    public void End(World world, int slot, CharacterCold cold, Person person)
    {
        (person.Panicking, person.PanicSeconds, person.SafeSeconds) = (false, 0, 0);
        cold.RunSpeed = person.SpeedBefore;
        person.Stress = MathF.Min(person.Stress, After);
        if (CanRun(cold)) Give(world, new StopCommand([world.Characters.IdOf(slot)]) { Tick = world.Tick + 1, Seat = SeatOf(world, cold) });
    }
}
