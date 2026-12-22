using KenZzz.Bedtime;
using KenZzz.Effects;
using KenZzz.Network;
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
/// its effects and Stamina bar; with its faction's Auto-Sleep a weary member is sent to bed and gets up rested. Saved and hashed by lasting id;
/// <paramref name="purpose"/> keys its collapse rolls, <paramref name="relations"/> are the bed search's. It publishes <see cref="KenZzzView"/>
/// with each snapshot for the AI tab and the character panel (docs/kenzzz.md "Multiplayer").
/// </summary>
public sealed class StaminaSystem(KenZzzSettings settings, ModMeter? meter, RngPurpose purpose = default,
    Func<World, string, string?>? bedClip = null, FactionRelations? relations = null)
    : ISnapshotSource, IStateHashed, IModSaveData, IBedFilter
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
    /// The view published last; made again only when the readings or the options changed.
    /// </summary>
    KenZzzView _view = KenZzzView.Empty;

    /// <summary>
    /// Applies the Auto-Sleep presses, each to its sender's faction, and fills the stamina of characters the game's debug heal heals.
    /// </summary>
    public void Inputs(World world, IReadOnlyList<SimCommand> commands)
    {
        foreach (var command in commands)
        {
            if (command is DebugHeal heal) HealCheats.Restore(world, Book, heal);
            if (command is SleepWhenTiredCommand option && Played.SeatFaction(world, option) is >= 0 and var faction)
                Book.SetSleepWhenTired(faction, option.On);
        }
    }

    /// <summary>
    /// The view for the interface: the last one while neither the readings nor the options changed.
    /// </summary>
    public object? Publish(World world)
    {
        bool same = ReferenceEquals(_view.Readings, _readings) && ReferenceEquals(_view.Options, Book.Options)
            && _view.SleepWhenTired == Book.SleepWhenTired;
        if (!same) _view = new KenZzzView { Readings = _readings, Options = Book.Options, SleepWhenTired = Book.SleepWhenTired };
        return _view;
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
    /// With its faction's Auto-Sleep on, gets a rested member it put to bed up, or sends one at or below Sleep by Day in daytime (after dark
    /// Weary or Sleep by Day, or below Sleep at Night) to bed.
    /// </summary>
    void GoToBedOrGetUp(World world, int slot, CharacterCold cold, Sleeper sleeper)
    {
        Beds.Track(cold, sleeper);
        if (Beds.WakesOnItsOwn(cold, sleeper, Book.SleepsWhenTired(cold.Faction))) Beds.GetUp(world, slot);
        else if (Due(world, cold, sleeper)) _beds.Send(world, slot, sleeper);
    }

    /// <summary>
    /// Whether Auto-Sleep sends the member to bed now, by the option and the Sleep by Day and Sleep at Night settings.
    /// </summary>
    bool Due(World world, CharacterCold cold, Sleeper sleeper) =>
        Beds.Due(world, cold, sleeper, Book.SleepsWhenTired(cold.Faction), settings.SleepAtNight, settings.SleepByDay);

    /// <summary>
    /// Spends or restores <paramref name="hours"/> of the sleeper's activity; Exhausted drains a quarter faster; a watch while sleeping in shifts
    /// drains half as fast and holds at 80; the debug "Auto heal" keeps it full.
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
        if (HealCheats.AutoHeals(world, cold)) sleeper.Stamina = StaminaRates.Full;
    }

    #region Readings for other mods

    /// <summary>
    /// The stamina of the character <paramref name="who"/> (0 to 100), or null when it is gone or not tracked (it does not tire, or was not looked at
    /// yet).
    /// </summary>
    public float? StaminaOf(World world, CharacterId who) => SleeperOf(world, who)?.Stamina;

    /// <summary>
    /// Whether Auto-Sleep wants <paramref name="who"/> in bed now: its faction's option on and its stamina at or under the Sleep by Day line in
    /// daytime, or under the night line after dark (<see cref="Beds.Sleepy"/>). Whether it can get there (a free bed, no order queued) is left out.
    /// </summary>
    public bool WantsInBed(World world, CharacterId who) =>
        world.Characters.TryResolveNext(who, out int slot) && world.Characters.Cold(slot) is { } cold
        && Book.SleepsWhenTired(cold.Faction) && SleeperOf(world, who) is { } sleeper
        && Beds.Sleepy(world, sleeper, settings.SleepAtNight, settings.SleepByDay);

    /// <summary>
    /// Whether Auto-Sleep sent <paramref name="who"/> to bed and it is on its way there or lying in it.
    /// </summary>
    public bool SentToBed(World world, CharacterId who) => SleeperOf(world, who)?.AutoBed is not null;

    /// <summary>
    /// The record of <paramref name="who"/>, or null when it has no lasting id or none is kept.
    /// </summary>
    Sleeper? SleeperOf(World world, CharacterId who) =>
        world.Characters.TryResolveNext(who, out int slot) && world.Characters.Cold(slot) is { LastingId.IsNone: false } cold
            ? Book.Find(cold.LastingId)
            : null;

    #endregion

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
