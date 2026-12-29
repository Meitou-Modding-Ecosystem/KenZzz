using FleshAndFear.Needs;
using Meitou.Data.Gameplay;
using Meitou.Simulation;

namespace FleshAndFear.Mind;

/// <summary>
/// What raises and calms stress, and what people remember of those they fight (docs/flesh-and-fear.md "Stress" and "Memory").
/// </summary>
public sealed class Nerves(FleshAndFearSettings settings, PeopleBook book, FactionRelations? relations)
{
    /// <summary>
    /// Stress at once: the least and the most of a blow, a kind never met, being beaten down, a friend beaten down and a friend killed.
    /// </summary>
    public const float LeastBlow = 1, MostBlow = 8, Stranger = 5, BeatenDown = 15, FriendDown = 12, FriendDead = 25;

    /// <summary>
    /// Stress a second: a feared kind near, more than two enemies to each friend, being chased. Each stops at its own level, so none of them alone
    /// makes anyone panic.
    /// </summary>
    public const float FearedNear = 1, Outnumbered = 1, Chased = 0.7f, FearedStop = 75, OutnumberedStop = 85, ChasedStop = 80;

    /// <summary>
    /// Stress an hour from dying of thirst, cold or heat, and the level it stops at.
    /// </summary>
    public const float Suffering = 11, SufferingStop = 70;

    /// <summary>
    /// Stress a second among many dead (<see cref="Corpses"/>), and the level it stops at.
    /// </summary>
    public const float AmongDead = 0.3f, AmongDeadStop = 50;

    /// <summary>
    /// What each unit of food eaten takes off the stress.
    /// </summary>
    public const float MealCalms = 0.1f;

    /// <summary>
    /// Relief of beating an enemy down, and of beating a fear.
    /// </summary>
    public const float Win = 8, Overcoming = 20;

    /// <summary>
    /// Stress that wears off in an hour with enemies about, without, and in bed.
    /// </summary>
    public const float Calming = 5, CalmingSafe = 10, CalmingByFire = 15, CalmingInBed = 20;

    /// <summary>
    /// Stress in the dark, times that by day.
    /// </summary>
    public const float InTheDark = 1.25f;

    /// <summary>
    /// The share of a blow's damage that is stress.
    /// </summary>
    const float BlowShare = 0.15f;

    /// <summary>
    /// Game hours after the last blow that whoever dealt it is still blamed for a fall.
    /// </summary>
    const float BlameHours = 1;

    /// <summary>
    /// How far off someone sees a friend fall.
    /// </summary>
    const float WitnessRange = 600;

    /// <summary>
    /// Raises stress over an update of <paramref name="seconds"/>, and remembers kinds never met; the kind it now fears near it, or null.
    /// </summary>
    public Memory? Feel(Person person, Danger danger, float seconds, float hours, bool fighting)
    {
        person.BlowHours += hours;
        if (person.BlowHours > BlameHours) person.LastFoe = null;

        float dark = danger.Dark ? InTheDark : 1;
        Memory? feared = null;
        foreach (var kind in danger.Kinds)
        {
            if (!person.Memories.TryGetValue(kind.Key, out var memory))
            {
                memory = person.Remember(kind);
                Raise(person, Stranger * dark);
            }

            if (memory.Feared) feared ??= memory;
        }

        if (feared is not null) Raise(person, FearedNear * seconds * dark, FearedStop);
        if (danger.Enemies > 2 * (danger.Friends + 1)) Raise(person, Outnumbered * seconds * dark, OutnumberedStop);
        if (danger.Hunted && !fighting) Raise(person, Chased * seconds * dark, ChasedStop);
        if (person.Water <= 10 || MathF.Abs(person.Heat) >= 75) Raise(person, Suffering * hours, SufferingStop);
        if (person.AmongDead) Raise(person, AmongDead * seconds * dark, AmongDeadStop);
        return feared;
    }

    /// <summary>
    /// The person ate <paramref name="amount"/> units of food.
    /// </summary>
    public static void Ate(Person person, float amount)
    {
        person.Stress = MathF.Max(person.Stress - MealCalms * amount, 0);
        Moods.Ate(person, amount);
    }

    /// <summary>
    /// The stress wearing off in an hour for someone in <paramref name="danger"/> or safe, in bed, by a fire or neither.
    /// </summary>
    public static float CalmingOf(Danger danger, bool fighting, bool inBed, bool byFire = false) =>
        danger.Any || fighting ? Calming : inBed ? CalmingInBed : byFire ? CalmingByFire : CalmingSafe;

    /// <summary>
    /// A blow of <paramref name="damage"/> by one of <paramref name="foe"/> lands on the person.
    /// </summary>
    public void Struck(Person person, Kind foe, float damage)
    {
        var memory = person.Remember(foe);
        person.LastFoe = foe.Key;
        person.BlowHours = 0;
        Raise(person, Math.Clamp(damage * BlowShare, LeastBlow, MostBlow) * memory.Dread);
    }

    /// <summary>
    /// The person beat one of <paramref name="foe"/> down; true when that ended its fear of the kind.
    /// </summary>
    public static bool Won(Person person, Kind foe)
    {
        var memory = person.Remember(foe);
        bool feared = memory.Feared;
        memory.Wins++;
        bool overcame = feared && !memory.Feared;
        Moods.Won(person, overcame);
        person.Stress = MathF.Max(0, person.Stress - (overcame ? Overcoming : Win));
        return overcame;
    }

    /// <summary>
    /// The person was beaten down or died, by whoever struck it last; fainting of a need is nothing, dying of one grieves its friends.
    /// </summary>
    public void Fell(World world, int slot, Person person, bool died)
    {
        if (person.LastFoe is not { } key || !person.Memories.TryGetValue(key, out var memory))
        {
            if (died) Witnessed(world, slot, null, died);
            return;
        }

        if (!died)
        {
            memory.Defeats++;
            Raise(person, BeatenDown);
            Moods.Beaten(person);
        }

        Witnessed(world, slot, new Kind(key, memory.Name), died);
    }

    /// <summary>
    /// The person's friends near it saw it fall to <paramref name="foe"/>, or die of a need (null).
    /// </summary>
    void Witnessed(World world, int fallen, Kind? foe, bool died)
    {
        var table = world.Characters;
        var at = table.Next[fallen].Position;
        int faction = table.Cold(fallen)!.Faction;
        for (int slot = 0; slot < table.Next.Length; slot++)
        {
            ref readonly var hot = ref table.Next[slot];
            if (slot == fallen || !hot.Alive || hot.Dormant || System.Numerics.Vector3.Distance(hot.Position, at) > WitnessRange) continue;
            if (table.Cold(slot) is not { Medical.Incapacitated: false } cold || cold.Faction != faction || !NeedsSystem.HasNeeds(cold)) continue;
            if (book.Find(cold.LastingId) is not { } friend) continue;

            if (died && foe is { } by) friend.Remember(by).Lost++;
            if (died) Moods.Grieve(friend);
            Raise(friend, died ? FriendDead : FriendDown);
        }
    }

    /// <summary>
    /// The kind of the character <paramref name="id"/>, or null when it left the world or is nothing to remember.
    /// </summary>
    public Kind? KindOf(World world, CharacterId id) =>
        world.Characters.TryResolveNext(id, out int slot) && world.Characters.Cold(slot) is { } cold ? Kind.Of(cold, relations) : null;

    /// <summary>
    /// Adds stress at the pace set, up to <paramref name="stop"/>; nothing with Stress off.
    /// </summary>
    void Raise(Person person, float amount, float stop = Rates.Full)
    {
        if (!settings.Stress || person.Stress >= stop) return;
        person.Stress = MathF.Min(stop, person.Stress + amount * settings.Speed * Moods.StressGain(person));
    }
}
