using System.Numerics;
using FleshAndFear.Effects;
using FleshAndFear.Mind;
using FleshAndFear.Needs;
using FleshAndFear.Show;
using Meitou.Data.Gameplay;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Combat;
using Meitou.Simulation.Movement;
using Meitou.Simulation.Player;

namespace FleshAndFear.Tests;

/// <summary>
/// Stress, what people remember, and panic.
/// </summary>
public sealed class MindTests
{
    static readonly Kind Beak = new("race:beak", "Beak Thing");

    static readonly Vector3 East = new(300, 0, 0);

    static Danger Facing(int enemies = 1, bool hunted = true, int friends = 0, bool dark = false) => new(enemies, friends, hunted, East, [Beak], dark);

    static (World, NeedsSystem) New(Danger danger, Pace pace = Pace.Normal)
    {
        TestWorld.New();
        var world = new World(new WorldSettings(), new OpenGroundWalkability((_, _) => 0));
        return (world, new NeedsSystem(TestWorld.AllOn(pace), null, (_, _) => danger));
    }

    static Person PersonOf(World world, NeedsSystem system, CharacterId id) => system.Book.Of(world.LastingIds.GetOrGive(id));

    static CharacterId PutBeak(World world)
    {
        var id = TestWorld.Put(world, player: false, animal: true);
        var cold = world.Characters.Cold(id.Slot)!;
        cold.Race = new RaceData { StringId = "beak", Name = "Beak Thing" };
        return id;
    }

    static CombatHit Hit(CharacterId from, CharacterId to, float cut = 40, bool wasDown = false) => new(0, CombatHitSource.Melee, from, to, 0, 0, 0,
        new HitDamage(cut, 0, 0), default, default, default, 0, 0, false, true, true, wasDown);

    [Fact]
    public void Defeats_and_lost_friends_make_a_fear_and_wins_end_it()
    {
        var person = new Person();
        var memory = person.Remember(Beak);
        Assert.False(memory.Feared);

        memory.Defeats = 1;
        Assert.True(memory.Feared);
        Assert.Equal(0.9f, memory.Damage);

        person.Stress = 50;
        Assert.True(Nerves.Won(person, Beak));
        Assert.Equal(50 - Nerves.Overcoming, person.Stress);
        Assert.False(Nerves.Won(person, Beak));
    }

    [Fact]
    public void Prey_takes_more_damage_up_to_a_limit()
    {
        Assert.Equal(1, new Memory { Wins = 9 }.Damage);
        Assert.Equal(1.05f, new Memory { Wins = 10 }.Damage, 3);
        Assert.Equal(1.15f, new Memory { Wins = 500 }.Damage, 3);
    }

    [Fact]
    public void A_blow_frightens_and_names_the_foe()
    {
        var (world, system) = New(Danger.None);
        var mine = TestWorld.Put(world);
        var beak = PutBeak(world);
        system.SlowWorld(world);

        system.HitResolved(world, Hit(beak, mine));

        var person = PersonOf(world, system, mine);
        Assert.Equal(6, person.Stress, 3);
        Assert.Equal("race:beak", person.LastFoe);
    }

    [Fact]
    public void Being_beaten_down_is_remembered_once_and_friends_who_see_it_are_shaken()
    {
        var (world, system) = New(Danger.None);
        var mine = TestWorld.Put(world);
        var friend = TestWorld.Put(world);
        var beak = PutBeak(world);
        system.SlowWorld(world);
        system.HitResolved(world, Hit(beak, mine));

        TestWorld.MedicalOf(world, mine).KnockOut(60, []);
        system.SlowWorld(world);
        system.SlowWorld(world);

        Assert.Equal(1, PersonOf(world, system, mine).Memories["race:beak"].Defeats);
        Assert.InRange(PersonOf(world, system, friend).Stress, Nerves.FriendDown - 1, Nerves.FriendDown);
        Assert.Empty(PersonOf(world, system, friend).Memories);
    }

    [Fact]
    public void A_friend_killed_makes_the_killer_feared()
    {
        var (world, system) = New(Danger.None);
        var mine = TestWorld.Put(world);
        var friend = TestWorld.Put(world);
        var beak = PutBeak(world);
        system.SlowWorld(world);
        system.HitResolved(world, Hit(beak, mine));

        TestWorld.MedicalOf(world, mine).Kill();
        system.SlowWorld(world);

        var left = PersonOf(world, system, friend);
        Assert.True(left.Memories["race:beak"].Feared);
        Assert.InRange(left.Stress, Nerves.FriendDead - 1, Nerves.FriendDead);
    }

    [Fact]
    public void Fainting_of_a_need_blames_nobody()
    {
        var (world, system) = New(Danger.None);
        var mine = TestWorld.Put(world);
        PersonOf(world, system, mine).Water = 0;

        system.SlowWorld(world);
        system.SlowWorld(world);

        Assert.True(TestWorld.MedicalOf(world, mine).Unconscious);
        Assert.Empty(PersonOf(world, system, mine).Memories);
    }

    [Fact]
    public void Beating_one_down_counts_a_win()
    {
        var (world, system) = New(Danger.None);
        var mine = TestWorld.Put(world);
        var beak = PutBeak(world);
        system.SlowWorld(world);
        system.HitResolved(world, Hit(mine, beak));
        Assert.Empty(PersonOf(world, system, mine).Memories);

        TestWorld.MedicalOf(world, beak).KnockOut(60, []);
        system.HitResolved(world, Hit(mine, beak));
        system.HitResolved(world, Hit(mine, beak, wasDown: true));

        Assert.Equal(1, PersonOf(world, system, mine).Memories["race:beak"].Wins);
    }

    [Fact]
    public void Fear_weakens_a_blow()
    {
        var (world, system) = New(Danger.None);
        var mine = TestWorld.Put(world);
        var beak = PutBeak(world);
        system.SlowWorld(world);
        PersonOf(world, system, mine).Remember(Beak).Defeats = 1;
        var hit = new PendingHit { Attacker = mine, Victim = beak, Packet = new DamagePacket(50, 10, 0, 5, 1, 0) };

        system.HitLanding(world, ref hit);

        Assert.Equal(new DamagePacket(45, 9, 0, 5, 1, 0), hit.Packet);
    }

    [Fact]
    public void Being_hunted_or_outnumbered_alone_never_reaches_panic()
    {
        var (world, system) = New(Facing(enemies: 9, dark: true), Pace.Brutal);
        var mine = TestWorld.Put(world);
        PersonOf(world, system, mine).Remember(Beak).Defeats = 3;

        for (int k = 0; k < 2000; k++) system.SlowWorld(world);

        Assert.InRange(PersonOf(world, system, mine).Stress, 70, Panic.From - 1);
        Assert.False(PersonOf(world, system, mine).Panicking);
    }

    [Fact]
    public void Stress_off_feels_nothing()
    {
        var settings = TestWorld.AllOn();
        settings.Stress = false;
        TestWorld.New();
        var world = new World(new WorldSettings(), new OpenGroundWalkability((_, _) => 0));
        var system = new NeedsSystem(settings, null, (_, _) => Facing(enemies: 9));
        var mine = TestWorld.Put(world);

        for (int k = 0; k < 100; k++) system.SlowWorld(world);

        Assert.Equal(0, PersonOf(world, system, mine).Stress);
    }

    /// <summary>
    /// One of the player's people with a whole body, able to walk, in a squad.
    /// </summary>
    static CharacterId PutWalker(World world, float x = 2000)
    {
        var at = new Vector3(x, 300, 2000);
        var race = new RaceData { WalkSpeed = 15 };
        var cold = new CharacterCold
        {
            IsPlayer = true, Race = race, SquadId = 0, Medical = MedicalState.Create(race, 50), Stats = new CharacterStats(),
            Inventory = new Meitou.Simulation.Items.Inventory(),
        };
        var id = world.Characters.Spawn(new CharacterHot { Health = 100, Alive = true, Position = at, MaxSpeed = 60, WalkSpeed = 15 }, cold, 0);
        if (world.Squads.Find(0) is not { } squad) world.Squads.Add(squad = new Meitou.Simulation.Factions.Squad { Id = 0, TemplateId = "t", Leader = id });
        squad.Members.Add(id);
        return id;
    }

    /// <summary>
    /// A world with the game's movement and orders, sea west of 1900, which <paramref name="danger"/> is asked for.
    /// </summary>
    static (World, NeedsSystem) Playable(Func<Danger> danger)
    {
        TestWorld.New();
        var ground = new OpenGroundWalkability((x, _) => x > 1900 ? 300 : 0);
        var system = new NeedsSystem(TestWorld.AllOn(), null, (_, _) => danger());
        return (new World(new WorldSettings(), ground, [new PlayerSystem(), new MovementSystem(new PathService(ground, true)), system]), system);
    }

    [Fact]
    public void Panic_runs_from_the_enemies_deaf_to_orders_until_out_of_breath()
    {
        var (world, system) = Playable(() => (Facing() with { Centre = new Vector3(1950, 300, 2000) }));
        var mine = PutWalker(world);
        var calm = PutWalker(world);
        world.RunTicks(20);
        PersonOf(world, system, mine).Stress = 95;
        world.Characters.Cold(mine.Slot)!.RunSpeed = SpeedMode.Walk;

        world.RunTicks(60);
        Assert.True(PersonOf(world, system, mine).Panicking);
        float ran = world.Characters.Next[mine.Slot].Position.X;
        Assert.True(ran > 2010, $"ran to {ran}");

        var left = system.Take(world, [new MoveOrder([mine, calm], default) { Tick = 1 }, new StopCommand([mine]) { Tick = 1 }]);
        Assert.Equal([calm], Assert.IsType<MoveOrder>(Assert.Single(left)).Characters);

        world.RunTicks((int)(30 * Panic.Breath));
        Assert.False(PersonOf(world, system, mine).Panicking);
        Assert.True(PersonOf(world, system, mine).Stress < Panic.From);
        Assert.Equal(SpeedMode.Walk, world.Characters.Cold(mine.Slot)!.RunSpeed);
        Assert.Equal((byte)CharacterTask.Idle, world.Characters.Next[mine.Slot].Task);
        Assert.Single(system.Take(world, [new MoveOrder([mine], default) { Tick = 1 }]));
    }

    [Fact]
    public void A_blocked_runner_finds_another_way()
    {
        var (world, system) = Playable(() => Facing() with { Centre = new Vector3(2300, 300, 2000) });
        var mine = PutWalker(world);
        PersonOf(world, system, mine).Stress = 95;

        world.RunTicks(300);

        var at = world.Characters.Next[mine.Slot].Position;
        Assert.True(MathF.Abs(at.Z - 2000) > 50, $"at {at}, blocked {PersonOf(world, system, mine).Blocked}");
    }

    [Fact]
    public void Panic_ends_once_nothing_threatens()
    {
        var danger = (Facing() with { Centre = new Vector3(2300, 300, 2000) });
        var (world, system) = Playable(() => danger);
        var mine = PutWalker(world);
        PersonOf(world, system, mine).Stress = 95;
        world.RunTicks(60);
        Assert.True(PersonOf(world, system, mine).Panicking);

        danger = Danger.None;
        world.RunTicks(60);
        Assert.True(PersonOf(world, system, mine).Panicking);
        world.RunTicks((int)(30 * Panic.Trust));

        Assert.False(PersonOf(world, system, mine).Panicking);
    }

    [Fact]
    public void Nobody_panics_without_danger_or_when_not_free_to_run()
    {
        var (world, system) = New(Danger.None);
        var safe = TestWorld.Put(world);
        PersonOf(world, system, safe).Stress = 100;
        system.SlowWorld(world);
        Assert.False(PersonOf(world, system, safe).Panicking);

        var (other, hunted) = New(Facing());
        var carried = TestWorld.Put(other);
        other.Characters.Cold(carried.Slot)!.CarriedBy = TestWorld.Put(other);
        PersonOf(other, hunted, carried).Stress = 100;
        hunted.SlowWorld(other);
        Assert.False(PersonOf(other, hunted, carried).Panicking);
    }

    [Fact]
    public void The_mind_is_saved_and_hashed()
    {
        var (world, system) = New(Danger.None);
        var mine = TestWorld.Put(world);
        system.SlowWorld(world);
        var person = PersonOf(world, system, mine);
        ulong before = TestWorld.HashOf(system);
        var memory = person.Remember(Beak);
        (memory.Defeats, memory.Lost, memory.Wins) = (1, 2, 3);
        (person.LastFoe, person.BlowHours, person.WasDown, person.Panicking, person.PanicSeconds) = (Beak.Key, 0.5f, true, true, 7);
        Assert.NotEqual(before, TestWorld.HashOf(system));

        using var save = new MemoryStream();
        system.Write(save);
        save.Position = 0;
        var loaded = new NeedsSystem(TestWorld.AllOn());
        loaded.Read(save);

        Assert.Equal(TestWorld.HashOf(system), TestWorld.HashOf(loaded));
        Assert.Equal("Beak Thing", PersonOf(world, loaded, mine).Memories[Beak.Key].Name);
    }

    [Fact]
    public void A_save_of_the_first_layout_still_loads()
    {
        using var save = new MemoryStream();
        var w = new BinaryWriter(save);
        w.Write(1);
        w.Write(1);
        w.Write(5UL);
        foreach (float value in new[] { 40f, -10f, 30f, 0f, 0f }) w.Write(value);
        save.Position = 0;
        var book = new PeopleBook();

        book.Read(save);

        var person = book.Find(new LastingId(5))!;
        Assert.Equal((40, 30), (person.Water, person.Stress));
        Assert.Empty(person.Memories);
    }

    [Fact]
    public void The_gauge_names_the_worst_fears()
    {
        var person = new Person();
        person.Remember(Beak).Defeats = 1;
        person.Remember(new Kind("faction:x", "Dust Bandits")).Lost = 2;
        person.Remember(new Kind("race:goat", "Goat"));

        var reading = NeedsReading.Of(person, TestWorld.AllOn());

        Assert.Equal("Dust Bandits, Beak Thing", reading.Fears);
        Assert.Contains("Fears: Dust Bandits, Beak Thing", Gauge.Of(reading).Last().Tooltip);
    }
}
