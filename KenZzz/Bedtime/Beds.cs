using KenZzz.Effects;
using KenZzz.Stamina;
using Meitou.Data.Gameplay.Ai;
using Meitou.Simulation;
using Meitou.Data.Gameplay;
using Meitou.Simulation.Locks;
using Meitou.Simulation.Player;
using Meitou.Simulation.Bodies;
using Meitou.Data.Gameplay.Bodies;

namespace KenZzz.Bedtime;

/// <summary>
/// Auto-Sleep: sending the player's tired people to bed and getting them up (docs/kenzzz.md "Auto-Sleep"). Both go through the player's own
/// orders (<see cref="World.GiveOrder(CharacterId, TaskType, CharacterId?, string?, System.Numerics.Vector3, bool)"/>), so walking, rent, power
/// and lying in are the game's, and job lists are never touched.
/// </summary>
public sealed class Beds(KenZzzSettings settings, FactionRelations? relations)
{
    /// <summary>
    /// The stamina at or below which Auto-Sleep sends a member to bed after dark, and in daytime by default (Sleep by Day): Weary.
    /// </summary>
    public const float SendAt = 20;

    /// <summary>
    /// Game hours before a member sent to bed that did not get there is sent again.
    /// </summary>
    public const double RetryHours = 1;

    /// <summary>
    /// The game's own "fully rested" line for injuries (RowStates.RestedPast): a member still healing stays in bed.
    /// </summary>
    public const float HealedPast = 0.9f;

    /// <summary>
    /// How far below its maximum a part may stay and count as healed, as the game's own bed rules allow.
    /// </summary>
    public const float HealedSlack = 0.5f;

    /// <summary>
    /// The sleeper the bed search is run for now (none outside <see cref="Send"/>): only its search may take a rented bed.
    /// </summary>
    CharacterId _asking = CharacterId.None;

    /// <summary>
    /// Beds a member was sent to this update, which the next search leaves out.
    /// </summary>
    readonly HashSet<string> _taken = new(StringComparer.Ordinal);

    /// <summary>
    /// Forgets the beds taken at the last update.
    /// </summary>
    public void StartUpdate() => _taken.Clear();

    /// <summary>
    /// Whether the member with <paramref name="sleeper"/> should be sent to bed now: the option on, a player character <see cref="Sleepy"/>, awake,
    /// on its feet and free, with no order of the player's queued, not in a bed or cage, able to leave a bed again (<see cref="MissingLeg"/>), and
    /// not sent within <see cref="RetryHours"/>.
    /// </summary>
    public static bool Due(World world, CharacterCold cold, Sleeper sleeper, bool option, float atNight = 0, float byDay = SendAt)
    {
        if (!option || !cold.IsPlayer || !Sleepy(world, sleeper, atNight, byDay) || cold.OrderQueue.Count > 0) return false;
        if (cold.InCombat || cold.InSomething != HeldState.None || !cold.Carrying.IsNone || !cold.CarriedBy.IsNone) return false;
        if (cold.Medical is not { Incapacitated: false } medical || MissingLeg(medical)) return false;
        return world.GameHours - sleeper.SentAt >= RetryHours;
    }

    /// <summary>
    /// Whether the sleeper's stamina calls for bed: in daytime at or below <paramref name="byDay"/> (Sleep by Day; 0 never, so people stay up
    /// until dark); after dark at or below the higher of Weary and <paramref name="byDay"/>, or below <paramref name="atNight"/> (Sleep at Night).
    /// </summary>
    public static bool Sleepy(World world, Sleeper sleeper, float atNight, float byDay = SendAt)
    {
        if (world.Daytime) return byDay > 0 && sleeper.Stamina <= byDay;
        return sleeper.Stamina <= Math.Max(SendAt, byDay) || sleeper.Stamina < atNight;
    }

    /// <summary>
    /// Sends the member in <paramref name="slot"/> to the best bed the game's search finds for it (a rented one only with Pay for beds); true when
    /// the order was given.
    /// </summary>
    public bool Send(World world, int slot, Sleeper sleeper)
    {
        var who = world.Characters.IdOf(slot);
        sleeper.SentAt = world.GameHours;

        Fixture? bed;
        _asking = who;
        try
        {
            bed = world.Fixtures.FindBed(world, slot, relations, f => _taken.Contains(f.Id));
        }
        finally
        {
            _asking = CharacterId.None;
        }

        if (bed is null) return false;
        _taken.Add(bed.Id);
        if (world.GiveOrder(who, TaskType.UseBed, site: bed.Id).Verdict != OrderVerdict.Run) return false;

        sleeper.AutoBed = bed.Id;
        return true;
    }

    /// <summary>
    /// Forgets the bed Auto-Sleep sent the member to once it is neither lying in a bed nor on its way there (it got up, or a player's order
    /// replaced the trip), so a bed the player orders it into later is the player's.
    /// </summary>
    public static void Track(CharacterCold cold, Sleeper sleeper)
    {
        if (sleeper.AutoBed is not { } bed || cold.InSomething == HeldState.Bed) return;
        if (cold.OrderQueue.Front is { Row: TaskType.UseBed } front && front.Site == bed) return;

        sleeper.AutoBed = null;
    }

    /// <summary>
    /// Whether the member gets up on its own now: Auto-Sleep on, put to bed by Auto-Sleep (never by the player's own Sleep order) and
    /// <see cref="Rested"/>.
    /// </summary>
    public static bool WakesOnItsOwn(CharacterCold cold, Sleeper sleeper, bool option) =>
        option && sleeper.AutoBed is not null && Rested(cold, sleeper);

    /// <summary>
    /// The bed filter's answer: the game's, except that the search <see cref="Send"/> runs with Pay for beds on also takes a bed the sleeper's
    /// faction can rent now (rent already paid, or money enough).
    /// </summary>
    public bool Allows(World world, in BedAsk ask)
    {
        if (ask.Allowed || !settings.PayForBeds || ask.Sleeper != _asking || _asking.IsNone) return ask.Allowed;
        return FactionOf(world, ask.Sleeper) is >= 0 and var faction && Rentable(world, ask.Bed, faction);
    }

    /// <summary>
    /// The faction of the character <paramref name="who"/>, or -1 when it is gone.
    /// </summary>
    static int FactionOf(World world, CharacterId who) =>
        world.Characters.TryResolveNext(who, out int slot) && world.Characters.Cold(slot) is { } cold ? cold.Faction : -1;

    /// <summary>
    /// Whether <paramref name="faction"/> can sleep in <paramref name="bedId"/> for rent now: priced for that faction, paid from its own money.
    /// </summary>
    public static bool Rentable(World world, string bedId, int faction)
    {
        if (world.SystemOf<BedSystem>() is not { } beds || world.Fixtures.Find(bedId) is not { } bed) return false;

        int cost = beds.Cost(world, bed, faction);
        return cost > 0 && Affords(world, beds, bedId, faction, cost);
    }

    /// <summary>
    /// Whether <paramref name="faction"/> can pay <paramref name="cost"/> for <paramref name="bedId"/> now: its own rent for the bed still runs (the
    /// bed system keeps each faction's payments apart), or its own money covers it.
    /// </summary>
    public static bool Affords(World world, BedSystem beds, string bedId, int faction, int cost)
    {
        bool paid = beds.RentPaidByFaction.Any(p => p.Key.Bed == bedId && p.Key.Faction == faction
            && world.GameHours - p.Value < beds.Settings.RentHours);
        return paid || Network.Played.Money(world, faction) >= cost;
    }

    /// <summary>
    /// Whether the member with <paramref name="sleeper"/> should get up now: a player character lying in a bed, awake, at full stamina and
    /// <see cref="Healed"/>.
    /// </summary>
    public static bool Rested(CharacterCold cold, Sleeper sleeper)
    {
        if (!cold.IsPlayer || cold.InSomething != HeldState.Bed || sleeper.Stamina < StaminaRates.Full) return false;
        if (cold is not { Medical: { Incapacitated: false } medical, Race: { } race }) return false;
        return race.IsRobot || Healed(medical, race);
    }

    /// <summary>
    /// Whether every part the bed can still heal is healed as far as the game's own bed rules ask (its rested level, medical <c>+0xb0</c>, above
    /// <see cref="HealedPast"/>, a part within <see cref="HealedSlack"/> of its maximum counting as full). A crushed limb never heals and a part
    /// without a maximum has nothing to heal: counted, as the game's rested level does, they kept a crippled member in bed for good (#95).
    /// </summary>
    public static bool Healed(MedicalState medical, RaceData race)
    {
        float level = 100;
        foreach (var p in medical.Parts)
        {
            if (p.IsRobotic(race) || p.Limb == LimbState.Crushed || p.MaxHp <= 0) continue;

            float rest = p.Flesh - p.Stun;
            if (rest > p.MaxHp - HealedSlack) continue;

            if (100f / p.MaxHp * rest < level) level = rest;
        }

        return level * 0.01f > HealedPast;
    }

    /// <summary>
    /// Whether a leg is cut off or crushed with no prosthetic fitted. The game never lets such a character leave a bed on its own, not even on an
    /// order, until someone lifts it out (as the original, MeitouClient docs/game/ai-tasks.md), so Auto-Sleep does not put it in one (#95).
    /// </summary>
    public static bool MissingLeg(MedicalState medical) =>
        medical.Parts.Any(p => p.IsLeg && p.Limb is LimbState.Stump or LimbState.Crushed);

    /// <summary>
    /// Gets the member in <paramref name="slot"/> up where it lies (the player's move order to its own spot; a sleeper given one gets up).
    /// </summary>
    public static void GetUp(World world, int slot) =>
        world.GiveOrder(world.Characters.IdOf(slot), TaskType.MoveCusOrdered, point: world.Characters.Next[slot].Position);
}
