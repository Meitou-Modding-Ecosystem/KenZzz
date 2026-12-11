using KenZzz.Bedtime;
using KenZzz.Effects;
using KenZzz.Talk;
using Meitou.Data.Gameplay;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Factions;
using Meitou.Simulation.Locks;

namespace KenZzz.Stamina;

/// <summary>
/// Keeps every tracked character's stamina (docs/kenzzz.md "Stamina"): every <see cref="UpdateTicks"/> ticks, after every other system, each
/// character in the world that tires takes any rest from the Bathhouse, spends or regains stamina for what it is doing, collapses at 0, and gets
/// its effects and Stamina bar; with Auto-Sleep a weary member is sent to bed and gets up rested. Saved and hashed by lasting id;
/// <paramref name="purpose"/> keys its collapse rolls, <paramref name="relations"/> are the bed search's, <paramref name="view"/> shows the AI tab
/// the option, <paramref name="panel"/> the character panel the readings.
/// </summary>
public sealed class StaminaSystem(KenZzzSettings settings, ModMeter? meter, RngPurpose purpose = default,
    Func<World, string, string?>? bedClip = null, FactionRelations? relations = null, SleepWhenTiredView? view = null,
    SleepPanelView? panel = null)
    : ITickSystem, IStateHashed, IModSaveData, IBedFilter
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
    /// Sends weary members to bed and gets rested ones up.
    /// </summary>
    readonly Beds _beds = new(settings, relations);

    /// <summary>
    /// The panel readings gathered during an update.
    /// </summary>
    Dictionary<CharacterId, PanelReading> _readings = [];

    /// <summary>
    /// Applies the Auto-Sleep presses, and fills the stamina of everyone the debug menu's Heal or Heal fully (and the console's <c>heal</c>)
    /// heals.
    /// </summary>
    public void Inputs(World world, IReadOnlyList<SimCommand> commands)
    {
        foreach (var command in commands)
        {
            switch (command)
            {
                case SleepWhenTiredCommand option:
                    Book.SleepWhenTired = option.On;
                    view?.Publish(option.On);
                    break;
                case DebugHeal heal:
                    Rest(world, heal.Characters);
                    break;
            }
        }
    }

    /// <summary>
    /// Fills the stamina of the tracked <paramref name="characters"/>; one not tracked yet is already rested.
    /// </summary>
    void Rest(World world, IReadOnlyList<CharacterId> characters)
    {
        var table = world.Characters;
        foreach (var id in characters)
        {
            if (table.TryResolveNext(id, out int slot) && table.Cold(slot) is { LastingId.IsNone: false } cold &&
                Book.Find(cold.LastingId) is { } sleeper)
                sleeper.Stamina = StaminaRates.Full;
        }
    }

    public bool Allows(World world, in BedAsk ask) => _beds.Allows(world, ask);

    /// <summary>
    /// Updates everyone at every <see cref="UpdateTicks"/>-th tick.
    /// </summary>
    public void SlowWorld(World world)
    {
        if (world.Tick % UpdateTicks != 0) return;

        float hours = (float)(UpdateTicks * world.TickSeconds / World.SecondsPerGameHour);
        var table = world.Characters;
        _beds.StartUpdate();
        _readings = [];
        for (int slot = 0; slot < table.Next.Length; slot++) Update(world, slot, hours);
        panel?.Publish(_readings);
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
        GoToBedOrGetUp(world, slot, cold, sleeper);
        Say(world, who, cold, lasting, sleeper);
        Show(who, cold, sleeper, world.GameHours);
    }

    /// <summary>
    /// Barks a line when the character turns Drowsy or Spent or wakes from a coma.
    /// </summary>
    void Say(World world, CharacterId who, CharacterCold cold, LastingId lasting, Sleeper sleeper)
    {
        ulong roll = Rng.Hash(world.Seed, lasting.Value, purpose, ((ulong)world.Tick << 1) | 1);
        if (SleepBarks.Next(world, cold, sleeper, roll) is { } line) world.Bark(who, line);
    }

    /// <summary>
    /// Sets the Stamina bar and gathers the panel reading.
    /// </summary>
    void Show(CharacterId who, CharacterCold cold, Sleeper sleeper, double now)
    {
        if (sleeper.Activity.Rests()) sleeper.LastRested = now;
        if (sleeper.Activity is Activity.Bed or Activity.CampBed) sleeper.LastBedded = now;
        meter?.Set(cold, StaminaMeter.Reading(sleeper));
        bool asleep = cold.InSomething == HeldState.Bed;
        _readings[who] = new PanelReading(sleeper.Stamina, now - sleeper.LastRested, asleep);
    }

    /// <summary>
    /// With Auto-Sleep on, gets a rested member it put to bed up, or sends a weary one to bed.
    /// </summary>
    void GoToBedOrGetUp(World world, int slot, CharacterCold cold, Sleeper sleeper)
    {
        Beds.Track(cold, sleeper);
        if (Beds.WakesOnItsOwn(cold, sleeper, Book.SleepWhenTired)) Beds.GetUp(world, slot);
        else if (Beds.Due(world, cold, sleeper, Book.SleepWhenTired)) _beds.Send(world, slot, sleeper);
    }

    /// <summary>
    /// Spends or restores <paramref name="hours"/> of the sleeper's activity; Exhausted drains a quarter faster; a watch while sleeping in shifts
    /// drains half as fast and holds at 80.
    /// </summary>
    void Spend(World world, CharacterId who, CharacterCold cold, Sleeper sleeper, float hours)
    {
        bool overloaded = cold.Fighter?.EncumbranceFactor < 1;
        float rate = StaminaRates.PerHour(settings, sleeper.Activity, overloaded);
        if (rate < 0 && SleepEffects.Exhausted.On(world, who) is not null) rate *= Collapse.ExhaustedDrain;
        bool watching = ShiftSleep.Track(world, sleeper, settings);
        if (rate < 0 && watching) rate *= ShiftSleep.DrainShare;

        sleeper.Stamina = Math.Clamp(sleeper.Stamina + rate * hours, 0, StaminaRates.Full);
        if (watching) sleeper.Stamina = ShiftSleep.Hold(sleeper.Stamina);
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

    public void Read(Stream stream)
    {
        Book.Read(stream);
        view?.Publish(Book.SleepWhenTired);
    }

    public void Hash(ref StateHasher hasher) => Book.Hash(ref hasher);
}
