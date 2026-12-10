using KenZzz.Effects;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Factions;
using Meitou.Simulation.Locks;

namespace KenZzz.Stamina;

/// <summary>
/// Keeps every tracked character's stamina (docs/kenzzz.md "Stamina"): every <see cref="UpdateTicks"/> ticks, after every other system, each
/// character in the world that tires takes any rest from the Bathhouse, spends or regains stamina for what it is doing, collapses at 0, and gets
/// its effects and Stamina bar. Saved and hashed by lasting id; <paramref name="purpose"/> keys its collapse rolls.
/// </summary>
public sealed class StaminaSystem(KenZzzSettings settings, ModMeter? meter, RngPurpose purpose = default,
    Func<World, string, string?>? bedClip = null)
    : ITickSystem, IStateHashed, IModSaveData
{
    /// <summary>
    /// Ticks between updates: half a second of game time at 30 ticks a second.
    /// </summary>
    public const int UpdateTicks = 15;

    /// <summary>
    /// The clip of the bed fixture with an id: the world's fixture registry unless the caller gave another lookup (tests).
    /// </summary>
    readonly Func<World, string, string?> _bedClip = bedClip ?? BedClipOf;

    /// <summary>
    /// Every tracked character's stamina.
    /// </summary>
    public StaminaBook Book { get; } = new();

    /// <summary>
    /// Updates everyone at every <see cref="UpdateTicks"/>-th tick.
    /// </summary>
    public void SlowWorld(World world)
    {
        if (world.Tick % UpdateTicks != 0) return;

        float hours = (float)(UpdateTicks * world.TickSeconds / World.SecondsPerGameHour);
        var table = world.Characters;
        for (int slot = 0; slot < table.Next.Length; slot++) Update(world, slot, hours);
    }

    /// <summary>
    /// Spends or restores the stamina of the character in <paramref name="slot"/> for <paramref name="hours"/> game hours, and sets its bar.
    /// </summary>
    void Update(World world, int slot, float hours)
    {
        var table = world.Characters;
        ref readonly var hot = ref table.Next[slot];
        if (!hot.Alive || hot.Dormant || table.Cold(slot) is not { Medical: { } medical } cold) return;

        if (medical.Dead)
        {
            if (!cold.LastingId.IsNone) Book.Forget(cold.LastingId);
            return;
        }

        if (!Tires(cold, settings))
        {
            meter?.Clear(cold);
            return;
        }

        var who = table.IdOf(slot);
        var lasting = world.LastingIds.GetOrGive(who);
        var sleeper = Book.Of(lasting);
        sleeper.Activity = Activities.Of(cold, hot.Velocity, bed => _bedClip(world, bed));
        BathRest.Take(world, who, sleeper, settings);
        Spend(world, who, cold, sleeper, hours);

        if (Collapse.Due(sleeper, cold))
        {
            ulong roll = Rng.Hash(world.Seed, lasting.Value, purpose, (ulong)world.Tick);
            Collapse.Fall(world, slot, sleeper, roll, settings);
        }

        SleeperEffects.Track(sleeper);
        SleeperEffects.Show(world, who, sleeper, world.Tick % SleeperEffects.EveryTicks == 0);
        meter?.Set(cold, StaminaMeter.Reading(sleeper));
    }

    /// <summary>
    /// Spends or restores <paramref name="hours"/> of the sleeper's activity; Exhausted drains a quarter faster.
    /// </summary>
    void Spend(World world, CharacterId who, CharacterCold cold, Sleeper sleeper, float hours)
    {
        bool overloaded = cold.Fighter?.EncumbranceFactor < 1;
        float rate = StaminaRates.PerHour(settings, sleeper.Activity, overloaded);
        if (rate < 0 && SleepEffects.Exhausted.On(world, who) is not null) rate *= Collapse.ExhaustedDrain;

        sleeper.Stamina = Math.Clamp(sleeper.Stamina + rate * hours, 0, StaminaRates.Full);
    }

    /// <summary>
    /// Whether the character with <paramref name="cold"/> data tires: never a robot; an animal only with <see cref="KenZzzSettings.Animals"/>;
    /// anyone outside the player's faction only with <see cref="KenZzzSettings.Npcs"/>.
    /// </summary>
    public static bool Tires(CharacterCold cold, KenZzzSettings settings)
    {
        if (cold.Race is { IsRobot: true }) return false;
        if (SquadRegistry.IsAnimal(cold) && !settings.Animals) return false;
        return cold.IsPlayer || settings.Npcs;
    }

    /// <summary>
    /// The clip a bed fixture is lain in with; null for a fixture that is not a bed.
    /// </summary>
    static string? BedClipOf(World world, string fixture) =>
        world.Fixtures.Find(fixture) is { Kind: FixtureKind.Bed } bed ? bed.Bed.Clip : null;

    public void Write(Stream stream) => Book.Write(stream);

    public void Read(Stream stream) => Book.Read(stream);

    public void Hash(ref StateHasher hasher) => Book.Hash(ref hasher);
}
