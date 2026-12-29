using FleshAndFear.Needs;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;

namespace FleshAndFear.Effects;

/// <summary>
/// The needs' status effects, by the shared convention (MeitouClient docs/modding-status-effects.md): amounts in <see cref="StatusEffect.Terms"/>
/// only, penalties as <see cref="ModifierOp.Scale"/>, tiers as stacks. All are derived: put on again at each update, so they lapse with the mod.
/// </summary>
public static class NeedEffects
{
    /// <summary>
    /// Game hours each is put on for: a few updates, so none flickers and all lapse soon after the mod is off.
    /// </summary>
    const double Hours = 0.05;

    /// <summary>
    /// Short of water: 1 stack at 25, 2 at 10.
    /// </summary>
    public static readonly StatusEffect Thirsty = Bad("thirsty", "Thirsty", "Needs water. Slower and weaker, and close to collapse if it goes on.", 2,
        [.. Skills(-0.1f), .. Speed(-0.1f), Body(BodyNumber.VisionRange, -0.1f)]);

    /// <summary>
    /// Cold: 1 stack at -40, 2 at -75.
    /// </summary>
    public static readonly StatusEffect Cold = Bad("cold", "Cold", "Shivering. Clumsier and hungrier the colder it gets.", 2,
        [.. Skills(-0.1f), .. Speed(-0.05f), Body(BodyNumber.HungerRate, 0.25f)]);

    /// <summary>
    /// Hot: 1 stack at 40, 2 at 75.
    /// </summary>
    public static readonly StatusEffect Hot = Bad("hot", "Overheated", "Too hot. Slower, dizzy and quick to thirst.", 2,
        [.. Skills(-0.1f), .. Speed(-0.05f), Body(BodyNumber.VisionRange, -0.1f)]);

    /// <summary>
    /// Wet, from 30: it does nothing by itself but let the cold in (<see cref="Weather.Body"/>).
    /// </summary>
    public static readonly StatusEffect Wet = Bad("wet", "Wet", "Loses heat fast. Dries by a fire, in the sun or under a roof.", 1, []);

    /// <summary>
    /// Ill from foul water (<see cref="Water.Thirst"/>).
    /// </summary>
    public static readonly StatusEffect Sick = Bad("sick", "Sick", "Foul water. Weak, slow and thirstier until it passes.", 1,
        [.. Skills(-0.1f), .. Speed(-0.1f)]);

    /// <summary>
    /// Drunk (<see cref="Mind.Liquor"/>), a stack a bottle.
    /// </summary>
    public static readonly StatusEffect Drunk = Bad("drunk", "Drunk", "Calmer, and clumsier with every bottle.", 3,
        [.. Skills(-0.08f), Body(BodyNumber.VisionRange, -0.1f)]);

    /// <summary>
    /// Limbs frozen through, a stack each (<see cref="Weather.Frost"/>).
    /// </summary>
    public static readonly StatusEffect FrozenLimb = Bad("frozen-limb", "Frozen limb", "Numb and useless. Warm up soon and it may be saved.", 4, []);

    /// <summary>
    /// The dead limbs, an effect each, so the player reads which.
    /// </summary>
    public static readonly StatusEffect[] DeadLimbs = [.. Weather.Frost.Names.Select((name, k) => Bad($"dead-limb-{k}", $"Dead {name}",
        "Killed by the cold. It will never heal: have someone cut it off (right-click) before it poisons the blood.", 1, []))];

    /// <summary>
    /// The blood poisoned by a dead limb: 1 stack at first, 2 when death is near.
    /// </summary>
    public static readonly StatusEffect Poisoned = Bad("blood-poisoning", "Blood poisoning", "A dead limb is rotting. It kills if nobody cuts it off.", 2,
        [.. Skills(-0.15f), .. Speed(-0.1f)]);

    /// <summary>
    /// On edge, from 40 stress: sees a little farther, and nothing worse yet.
    /// </summary>
    public static readonly StatusEffect Tense = new(Id("tense"), "Tense")
    {
        Description = "On edge, and watching everything.",
        Stacking = StatusEffectStacking.Refresh,
        Tags = ["derived"],
        Terms = [Body(BodyNumber.VisionRange, 0.1f)],
    };

    /// <summary>
    /// Afraid: 1 stack at 70 stress, 2 (panic) at 90.
    /// </summary>
    public static readonly StatusEffect Afraid = Bad("afraid", "Afraid", "Fear makes for poor fighting. Any worse and it is panic.", 2,
    [
        Stat(StatsEnumerated.MeleeAttack, -0.15f), Stat(StatsEnumerated.MeleeDefence, -0.15f), Stat(StatsEnumerated.Dexterity, -0.1f),
    ]);

    /// <summary>
    /// Tea inside, and a wet cloth around the neck.
    /// </summary>
    public static readonly StatusEffect Warmed = Good("warmed", "Hot tea", "Warm inside: the cold bites less."),
        Cooled = Good("cooled", "Wet cloth", "Cool around the neck: the heat weighs less.");

    /// <summary>
    /// The moods in the order of <see cref="Mind.Moods"/>, 1 stack from 40, 2 from 75. Each gives with one hand, but gloom.
    /// </summary>
    public static readonly StatusEffect[] Moods =
    [
        Bad("confident", "Confident", "Won enough to trust itself: fights better and scares less, but watches less.", 2,
            [Stat(StatsEnumerated.MeleeAttack, 0.05f), Stat(StatsEnumerated.MeleeDefence, 0.05f), Body(BodyNumber.VisionRange, -0.05f)]) with { Tone = StatusEffectTone.Good },
        Bad("anxious", "Anxious", "Strained for days: watchful, but quick to stress and slow to calm.", 2, [Body(BodyNumber.VisionRange, 0.05f)]),
        Bad("gloomy", "Gloomy", "Lost or suffered too much: works worse and calms slowly. Friends, food and time help.", 2, [.. Work(-0.06f)]),
    ];

    /// <summary>
    /// Every effect the mod registers.
    /// </summary>
    public static IReadOnlyList<StatusEffect> All { get; } = [Thirsty, Cold, Hot, Wet, Sick, Drunk, FrozenLimb, .. DeadLimbs, Poisoned, Tense, Afraid, Warmed, Cooled, .. Moods];

    /// <summary>
    /// Puts on the effects the person's needs call for and takes off the others.
    /// </summary>
    public static void Show(World world, CharacterId who, Person person)
    {
        Tier(world, who, Thirsty, person.Water <= 10 ? 2 : person.Water <= 25 ? 1 : 0);
        Tier(world, who, Cold, person.Heat <= -75 ? 2 : person.Heat <= -40 ? 1 : 0);
        Tier(world, who, Hot, person.Heat >= 75 ? 2 : person.Heat >= 40 ? 1 : 0);
        Tier(world, who, Wet, person.Wet >= 30 ? 1 : 0);
        Tier(world, who, Sick, person.SickHours > 0 ? 1 : 0);
        Tier(world, who, Drunk, Mind.Liquor.Stage(person));
        Tier(world, who, Warmed, person.TeaHours > 0 ? 1 : 0);
        Tier(world, who, Cooled, person.CoolHours > 0 ? 1 : 0);
        Tier(world, who, FrozenLimb, person.Frozen.Count(h => h > 0));
        for (int limb = 0; limb < DeadLimbs.Length; limb++) Tier(world, who, DeadLimbs[limb], person.Dead[limb] > 0 ? 1 : 0);
        Tier(world, who, Poisoned, Weather.Frost.Rot(person) is var rot && rot >= Weather.Frost.KillsAfter * 2 / 3 ? 2 : rot >= Weather.Frost.PoisonsAfter ? 1 : 0);
        for (int mood = 0; mood < Moods.Length; mood++) Tier(world, who, Moods[mood], Mind.Moods.Tier(person, mood));
        Tier(world, who, Tense, person.Stress is >= 40 and < 70 ? 1 : 0);
        Tier(world, who, Afraid, person.Stress >= 90 ? 2 : person.Stress >= 70 ? 1 : 0);
    }

    /// <summary>
    /// Sets one effect to <paramref name="stacks"/>, touching it only when the stacks change or it is about to run out.
    /// </summary>
    static void Tier(World world, CharacterId who, StatusEffect effect, int stacks)
    {
        var on = effect.On(world, who);
        if (on is null && stacks == 0) return;
        if (on is { } now && now.Stacks == stacks && now.TicksLeft > 2 * NeedsSystem.UpdateTicks) return;

        if (on is not null) effect.Remove(world, who);
        if (stacks > 0) effect.Apply(world, who, Hours, stacks);
    }

    /// <summary>
    /// The id of an effect of the mod.
    /// </summary>
    static string Id(string name) => $"{FleshAndFearMod.Id}.{name}";

    /// <summary>
    /// A pleasant effect that is only shown: what it does is in the needs.
    /// </summary>
    static StatusEffect Good(string id, string name, string description) => Bad(id, name, description, 1, []) with { Tone = StatusEffectTone.Good };

    /// <summary>
    /// A harmful effect whose terms count once per stack.
    /// </summary>
    static StatusEffect Bad(string id, string name, string description, int stacks, StatusEffectTerm[] terms) => new(Id(id), name)
    {
        Description = description,
        Tone = StatusEffectTone.Bad,
        Stacking = StatusEffectStacking.Stack,
        MaxStacks = stacks,
        Tags = ["derived"],
        Priority = 1,
        Terms = terms,
    };

    /// <summary>
    /// A share off (or on) every stat with a value of its own but Strength and Toughness.
    /// </summary>
    static IEnumerable<StatusEffectTerm> Skills(float share) => Enumerable.Range(1, StatsInfo.Count - 1).Select(n => (StatsEnumerated)n)
        .Where(s => StatsInfo.StorageOf(s) == s && s is not (StatsEnumerated.Strength or StatsEnumerated.Toughness))
        .Select(s => Stat(s, share));

    /// <summary>
    /// A share off (or on) the skills of work.
    /// </summary>
    static IEnumerable<StatusEffectTerm> Work(float share) => new[]
    {
        StatsEnumerated.Labouring, StatsEnumerated.Science, StatsEnumerated.Engineering, StatsEnumerated.Robotics, StatsEnumerated.SmithingWeapon,
        StatsEnumerated.SmithingArmour, StatsEnumerated.SmithingBow, StatsEnumerated.Farming, StatsEnumerated.Cooking,
    }.Select(s => Stat(s, share));

    /// <summary>
    /// A share off (or on) walking, running and swimming speed.
    /// </summary>
    static IEnumerable<StatusEffectTerm> Speed(float share) =>
        new[] { BodyNumber.WalkSpeed, BodyNumber.RunSpeed, BodyNumber.SwimSpeed }.Select(n => Body(n, share));

    /// <summary>
    /// A share off (or on) a stat.
    /// </summary>
    static StatusEffectTerm Stat(StatsEnumerated stat, float share) => new(ModifierTarget.Of(stat), ModifierOp.Scale, share);

    /// <summary>
    /// A share off (or on) a body number.
    /// </summary>
    static StatusEffectTerm Body(BodyNumber number, float share) => new(ModifierTarget.Of(number), ModifierOp.Scale, share);
}
