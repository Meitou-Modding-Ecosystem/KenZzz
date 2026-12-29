using FleshAndFear.Animations;
using FleshAndFear.Effects;
using FleshAndFear.Mind;
using FleshAndFear.Show;
using FleshAndFear.Water;
using FleshAndFear.Weather;
using Meitou.Data.Gameplay;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Ai;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Combat;
using Meitou.Simulation.Factions;
using Meitou.Simulation.Items;
using Meitou.Simulation.Locks;
using Meitou.Simulation.Player;
using Meitou.Simulation.Population;

namespace FleshAndFear.Needs;

/// <summary>
/// Keeps the needs of the players' people: every <see cref="UpdateTicks"/> ticks, after every other system, each one's needs change, a need at its
/// worst knocks it down and in time kills it, and it gets its effects. Saved and hashed by lasting id; published as <see cref="NeedsView"/>.
/// Between updates it hears of every blow (stress and memory) and keeps the player's orders from those in panic. <paramref name="look"/>
/// and <paramref name="feel"/> stand in for the game's senses and weather in tests.
/// </summary>
public sealed class NeedsSystem : ISnapshotSource, IStateHashed, IModSaveData, ICombatHitObserver, ICombatHitFilter, IOrderTaker, IItemUseObserver
{
    readonly FleshAndFearSettings _settings;

    readonly Func<World, int, Danger> _look;

    readonly Func<World, int, Surroundings> _feel;

    readonly Nerves _nerves;

    readonly Panic _panic;

    readonly Voice _voice = new();

    readonly Thirst _thirst;

    readonly Care _care;

    readonly PopulationData? _data;

    readonly Corpses _corpses = new();

    public NeedsSystem(FleshAndFearSettings settings, PopulationData? data = null, Func<World, int, Danger>? look = null,
        Func<World, int, Surroundings>? feel = null)
    {
        _settings = settings;
        _data = data;
        var relations = data?.Relations;
        var fires = data is null ? null : new Fires(data);
        var wells = data is null ? null : new Wells(data);
        _feel = feel ?? ((world, slot) => Surroundings.Look(world, slot, data, fires, wells));
        _look = look ?? ((world, slot) => Danger.Look(world, slot, relations));
        _nerves = new Nerves(settings, Book, relations);
        _panic = new Panic(Book);
        _thirst = new Thirst(settings, Book, _voice);
        _care = new Care(settings, Book, _voice, _thirst, _panic);
    }

    /// <summary>
    /// Ticks between updates: half a second at 30 ticks a second.
    /// </summary>
    public const int UpdateTicks = 15;

    /// <summary>
    /// Seconds a need at its worst knocks someone out for; it happens again while the need lasts.
    /// </summary>
    public const float FaintSeconds = 30;

    /// <summary>
    /// Everyone's needs.
    /// </summary>
    public PeopleBook Book { get; } = new();

    /// <summary>
    /// The last view published; null once an update changed the needs.
    /// </summary>
    NeedsView? _view;

    public void SlowWorld(World world)
    {
        _panic.Tick();
        if (world.Tick % UpdateTicks != 0) return;

        float hours = (float)(UpdateTicks * world.TickSeconds / World.SecondsPerGameHour);
        if (_settings.Stress) _corpses.Refresh(world);
        for (int slot = 0; slot < world.Characters.Next.Length; slot++) Update(world, slot, hours);
        _care.Update(world, (float)(UpdateTicks * world.TickSeconds));
        _view = null;
    }

    /// <summary>
    /// The needs for the interface: the last view until the next update, made again while it is empty, as a paused world just loaded gets its people.
    /// </summary>
    public object? Publish(World world)
    {
        if (_view is not { Readings.Count: > 0 }) _view = Look(world);
        return _view;
    }

    /// <summary>
    /// Everyone's needs as they are now; someone not updated yet is left out.
    /// </summary>
    NeedsView Look(World world)
    {
        var readings = new Dictionary<CharacterId, NeedsReading>();
        var table = world.Characters;
        for (int slot = 0; slot < table.Next.Length; slot++)
        {
            if (!table.Next[slot].Alive || table.Cold(slot) is not { Medical.Dead: false } cold || !HasNeeds(cold)) continue;
            if (Book.Find(cold.LastingId) is { } person) readings[table.IdOf(slot)] = NeedsReading.Of(person, _settings, cold.Inventory);
        }

        return new NeedsView(readings);
    }

    /// <summary>
    /// Updates the character in <paramref name="slot"/>, if it has needs.
    /// </summary>
    void Update(World world, int slot, float hours)
    {
        var table = world.Characters;
        ref readonly var hot = ref table.Next[slot];
        if (!hot.Alive || hot.Dormant || table.Cold(slot) is not { Medical: { } medical } cold) return;

        if (medical.Dead)
        {
            if (Book.Find(cold.LastingId) is not { } dead) return;
            if (HasNeeds(cold)) _nerves.Fell(world, slot, dead, died: true);
            Book.Forget(cold.LastingId);
            return;
        }

        // A Skeleton is never thirsty, but may carry one for the others.
        if (cold.IsPlayer) WornCanteen.Show(cold);
        if (!HasNeeds(cold)) return;

        var who = table.IdOf(slot);
        var person = Book.Of(world.LastingIds.GetOrGive(who));
        var danger = _look(world, slot);
        var around = _feel(world, slot);
        var exertion = Exertions.Of(cold, hot.Velocity);
        float heat = person.Heat, wet = person.Wet;
        if (_settings.Temperature) Expose(person, cold, around, exertion, hours);
        else (person.Around, person.Wet) = (0, 0);
        Rates.Pass(person, _settings, hours, exertion, medical.Bleeding > 0, person.Around,
            Nerves.CalmingOf(danger, cold.InCombat, cold.InSomething == HeldState.Bed, around.Fire > 0) * Moods.Calm(person));
        Feel(world, slot, person, hours, medical, around, danger);
        if (person.Heat <= -Rates.Extreme) Body.Frostbite(medical, hours * _settings.Speed);
        // Losing limbs is for the paces that kill.
        var limbs = _settings is { Temperature: true, Deadly: true }
            ? Frost.Update(world, cold.LastingId.Value, person, medical, Clothing.Of(cold).Covered, hours * _settings.Speed) : null;
        if (!_settings.Temperature || !_settings.Deadly) Frost.Clear(person);
        if (limbs == Voice.Topic.LimbDead) Moods.Maim(person);
        if (limbs is { } news && !medical.Unconscious) _voice.Say(world, slot, news);

        if (_settings.Thirst) _thirst.Update(world, slot, cold, person, around, danger.Any, hours);

        person.DrunkHours = MathF.Max(person.DrunkHours - hours, 0);
        person.ComfortHours = MathF.Max(person.ComfortHours - hours, 0);
        Remedies.Pass(person, hours);
        bool amongDead = _settings.Stress && _corpses.ManyNear(hot.Position);
        if (amongDead && !person.AmongDead && !medical.Unconscious && !danger.Any) _voice.Say(world, slot, Voice.Topic.ManyDead);
        person.AmongDead = amongDead;

        bool down = medical.Unconscious;
        if (down && !person.WasDown) _nerves.Fell(world, slot, person, died: false);
        person.WasDown = down;
        float seconds = (float)(UpdateTicks * world.TickSeconds);
        if (!down && _nerves.Feel(person, danger, seconds, hours, cold.InCombat) is { } feared) _voice.Dread(world, who, feared.Name);
        if (_panic.Update(world, slot, cold, person, danger, seconds))
        {
            Moods.Panicked(person);
            _voice.Panic(world, who);
        }


        if (!down && !danger.Any) _voice.Weather(world, who, heat, person.Heat, wet, person.Wet);

        if (_settings.Deadly && (Rates.Fatal(person) || Frost.Rot(person) >= Frost.KillsAfter)) medical.Kill();
        else if (Rates.Down(person) && !medical.Incapacitated) Faint(table, slot, medical);
        Crust.Show(cold, person);
        NeedEffects.Show(world, who, person);
    }

    /// <summary>
    /// Moves the person's moods; it says so when one takes hold.
    /// </summary>
    void Feel(World world, int slot, Person person, float hours, MedicalState medical, in Surroundings around, Danger danger)
    {
        Span<int> before = [Moods.Tier(person, Moods.Confidence), Moods.Tier(person, Moods.Anxiety), Moods.Tier(person, Moods.Gloom)];
        Moods.Pass(person, _settings, hours, medical.Hunger, around.Bed || around.Fire > 0, danger.Friends > 0);
        if (medical.Unconscious || danger.Any) return;

        for (int mood = 0; mood < Moods.Count; mood++)
            if (before[mood] == 0 && Moods.Tier(person, mood) > 0) _voice.Say(world, slot, Voice.Topic.Confident + mood);
    }

    /// <summary>
    /// Wets or dries the person and finds the temperature its surroundings pull it to.
    /// </summary>
    static void Expose(Person person, CharacterCold cold, in Surroundings around, Exertion exertion, float hours)
    {
        var worn = Clothing.Of(cold);
        person.Wet = Body.Wet(person.Wet, around, worn, hours);
        person.Around = Remedies.Ease(person, Body.Pull(around, worn, person.Wet, exertion, cold.Race));
    }

    /// <summary>
    /// A blow landed: it frightens whoever has needs, and one that beats an enemy down is remembered.
    /// </summary>
    public void HitResolved(World world, in CombatHit hit)
    {
        if (!hit.VictimWasAlive || hit.Attacker == hit.Victim) return;

        if (PersonOf(world, hit.Victim) is { } struck && _nerves.KindOf(world, hit.Attacker) is { } foe)
            _nerves.Struck(struck, foe, (hit.Damage.Cut + hit.Damage.Blunt + hit.Damage.Pierce) * hit.Damage.Scale);

        if (hit.VictimWasIncapacitated || PersonOf(world, hit.Attacker) is not { } winner) return;
        if (!world.Characters.TryResolveNext(hit.Victim, out int slot) || world.Characters.Cold(slot) is not { Medical.Incapacitated: true }) return;
        if (_nerves.KindOf(world, hit.Victim) is { } beaten && Nerves.Won(winner, beaten)) _voice.Overcome(world, hit.Attacker, beaten.Name);
    }

    /// <summary>
    /// A blow about to land: weaker on a feared kind, harder on prey.
    /// </summary>
    public void HitLanding(World world, ref PendingHit hit)
    {
        if (!_settings.Stress || PersonOf(world, hit.Attacker) is not { } person || _nerves.KindOf(world, hit.Victim) is not { } foe) return;
        if (!person.Memories.TryGetValue(foe.Key, out var memory) || memory.Damage == 1) return;

        var packet = hit.Packet;
        hit.Packet = packet with { Cut = packet.Cut * memory.Damage, Blunt = packet.Blunt * memory.Damage, Pierce = packet.Pierce * memory.Damage };
    }

    public void Inputs(World world, IReadOnlyList<SimCommand> commands)
    {
        foreach (var command in commands.OfType<AmputateCommand>())
        {
            if (_data is null || !Allows(world, command)) continue;
            if (Amputation.Do(world, _data, Book, _settings, command) is { } refused) world.Post(command, refused);
            _view = null;
        }

        foreach (var command in commands.OfType<CareCommand>())
            if (Allows(world, command) && _care.Start(world, command) is { } refused) world.Post(command, refused);
    }

    /// <summary>
    /// Whether the seat that gave the command plays both people.
    /// </summary>
    public static bool Allows(World world, AmputateCommand command) => Plays(world, command, command.Surgeon, command.Patient);

    /// <inheritdoc cref="Allows(World, AmputateCommand)"/>
    public static bool Allows(World world, CareCommand command) => Plays(world, command, command.Helper, command.Patient);

    static bool Plays(World world, SimCommand command, params CharacterId[] people) => world.Players.SeatOf(command) is { } seat
        && people.All(who =>
            world.Characters.TryResolveNext(who, out int slot) && world.Characters.Cold(slot) is { } cold && cold.Faction == seat.Faction.Index);

    public IReadOnlyList<SimCommand> Take(World world, IReadOnlyList<SimCommand> commands)
    {
        _care.Heard(world, commands);
        return _panic.Take(world, commands);
    }

    /// <summary>
    /// A right click on something with water in someone's inventory; false when it does nothing here (<see cref="Thirst.Use"/>).
    /// </summary>
    public bool UseWater(ItemUse use)
    {
        if (!use.World.Characters.TryResolveNext(use.User, out int slot) || PersonOf(use.World, use.User) is not { } person) return false;
        if (!_thirst.Use(use.World, slot, use.World.Characters.Cold(slot)!, person, use.Inventory, use.Item)) return false;

        _view = null;
        return true;
    }

    /// <summary>
    /// A right click on a bottle in someone's inventory; false when it does nothing here (<see cref="Liquor.Drink"/>).
    /// </summary>
    public bool UseLiquor(ItemUse use)
    {
        if (!use.World.Characters.TryResolveNext(use.User, out int slot) || PersonOf(use.World, use.User) is not { } person) return false;
        if (use.World.Characters.Cold(slot) is not { InCombat: false, Medical.Incapacitated: false } cold || !Liquor.Drink(person, _settings)) return false;

        use.Inventory.RemoveOne(use.Item);
        AnimationPlayer.Play(use.World, cold, AnimationSlot.Named("ff_drink"));
        _voice.Say(use.World, slot, Voice.Topic.Drunk);
        _view = null;
        return true;
    }

    /// <summary>
    /// A right click on tea or a cloth in someone's inventory (<see cref="Remedies"/>); false when it does nothing here.
    /// </summary>
    public bool UseRemedy(ItemUse use)
    {
        if (!_settings.Temperature || !use.World.Characters.TryResolveNext(use.User, out int slot) || PersonOf(use.World, use.User) is not { } person) return false;
        if (use.World.Characters.Cold(slot) is not { InCombat: false, Medical.Incapacitated: false } cold) return false;

        var around = _feel(use.World, slot);
        var said = use.Item.Record == Remedies.Tea
            ? Remedies.Brew(person, _settings, use.Inventory, around) : Remedies.Wet(person, _settings, use.Inventory, around);
        if (said == Voice.Topic.Tea)
        {
            use.Inventory.RemoveOne(use.Item);
            AnimationPlayer.Play(use.World, cold, AnimationSlot.Named("ff_drink"));
        }

        _voice.Say(use.World, slot, said);
        _view = null;
        return true;
    }

    /// <summary>
    /// A meal calms whoever ate it.
    /// </summary>
    public void ItemUsedUp(World world, in ItemUsed use)
    {
        if (use.Kind == ItemUseKind.Eaten && PersonOf(world, use.User) is { } person) Nerves.Ate(person, use.Amount);
    }

    /// <summary>
    /// The needs of <paramref name="id"/>, or null when it has none or left the world.
    /// </summary>
    Person? PersonOf(World world, CharacterId id) =>
        world.Characters.TryResolveNext(id, out int slot) && world.Characters.Cold(slot) is { } cold && HasNeeds(cold) ? Book.Find(cold.LastingId) : null;

    /// <summary>
    /// Knocks the character out where it stands.
    /// </summary>
    static void Faint(CharacterTable table, int slot, MedicalState medical)
    {
        var knocks = new List<MedicalEvent>();
        medical.KnockOut(FaintSeconds, knocks);
        if (knocks.Count == 0) return;

        TaskStart.Stand(table, slot);
        table.Next[slot].Velocity = default;
    }

    /// <summary>
    /// Whether the character has needs: the players' people, for now neither animals nor robots.
    /// </summary>
    public static bool HasNeeds(CharacterCold cold) => cold is { IsPlayer: true, Race: not { IsRobot: true } } && !SquadRegistry.IsAnimal(cold);

    public void Write(Stream stream) => Book.Write(stream);

    public void Read(Stream stream)
    {
        Book.Read(stream);
        _view = null;
    }

    public void Hash(ref StateHasher hasher)
    {
        Book.Hash(ref hasher);
        _care.Hash(ref hasher);
    }
}
