using System.Collections.Immutable;
using GutenStructure.Localisation;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Simulation.Bodies;

namespace KenZzz.Effects;

/// <summary>
/// The mod's status effects (docs/kenzzz.md "Effects"), following the shared convention (MeitouClient docs/modding-status-effects.md): ids
/// <c>kenzzz.&lt;effect&gt;</c>, amounts in <see cref="StatusEffect.Terms"/> only, penalties as <see cref="ModifierOp.Scale"/> so they add up with
/// other mods', tiers as stacks. Tags and priority are set only on a game that has them (found by reflection).
/// </summary>
public static class SleepEffects
{
    /// <summary>
    /// The skill and speed share Tired takes per stack.
    /// </summary>
    public const float TiredShare = -0.1f;

    /// <summary>
    /// The skill share Well rested adds.
    /// </summary>
    public const float RestedShare = 0.05f;

    /// <summary>
    /// Tired, derived from stamina: 1 stack Drowsy (21 to 40), 2 Weary (6 to 20), 3 Spent (5 or less). Each stack takes
    /// <see cref="TiredShare"/> off every skill and attribute but Strength and Toughness, and off walking, running and swimming speed.
    /// </summary>
    public static readonly StatusEffect Tired = Tagged(new StatusEffect("kenzzz.tired", ModText.Get("Tired"))
    {
        Description = ModText.Get("Short on sleep. Slower and clumsier with every stack: drowsy, then weary, then spent and close to collapse."),
        Tone = StatusEffectTone.Bad,
        Stacking = StatusEffectStacking.Stack,
        MaxStacks = 3,
        Terms = [.. SkillTerms(TiredShare), .. SpeedTerms(TiredShare)],
    }, ["derived", "fatigue"], priority: 1);

    /// <summary>
    /// Exhausted, after a second collapse within three days: stamina drains a quarter faster for a day. Not derived: its own timer ends it.
    /// </summary>
    public static readonly StatusEffect Exhausted = Tagged(new StatusEffect("kenzzz.exhausted", ModText.Get("Exhausted"))
    {
        Description = ModText.Get("Collapsed again before the body could catch up. Stamina runs out faster for a day."),
        Tone = StatusEffectTone.Bad,
        Stacking = StatusEffectStacking.Refresh,
    }, ["fatigue"], priority: 0);

    /// <summary>
    /// Well rested, derived: after a full night in a real bed, until stamina drops below 80. Never on together with Exhausted.
    /// </summary>
    public static readonly StatusEffect Rested = Tagged(new StatusEffect("kenzzz.rested", ModText.Get("Well rested"))
    {
        Description = ModText.Get("A proper night in a real bed. A little sharper at everything."),
        Tone = StatusEffectTone.Good,
        Stacking = StatusEffectStacking.Refresh,
        Terms = [.. SkillTerms(RestedShare)],
    }, ["derived", "rest"], priority: 0);

    /// <summary>
    /// Every effect the mod registers.
    /// </summary>
    public static IReadOnlyList<StatusEffect> All { get; } = [Tired, Exhausted, Rested];

    /// <summary>
    /// The stats tiredness touches: every stat with a value of its own but Strength and Toughness.
    /// </summary>
    public static IEnumerable<StatsEnumerated> TouchedStats() =>
        Enumerable.Range(1, StatsInfo.Count - 1)
            .Select(n => (StatsEnumerated)n)
            .Where(s => StatsInfo.StorageOf(s) == s && s is not (StatsEnumerated.Strength or StatsEnumerated.Toughness));

    /// <summary>
    /// A <see cref="ModifierOp.Scale"/> term of <paramref name="share"/> on each touched stat.
    /// </summary>
    static IEnumerable<StatusEffectTerm> SkillTerms(float share) =>
        TouchedStats().Select(s => new StatusEffectTerm(ModifierTarget.Of(s), ModifierOp.Scale, share));

    /// <summary>
    /// A <see cref="ModifierOp.Scale"/> term of <paramref name="share"/> on walking, running and swimming speed.
    /// </summary>
    static IEnumerable<StatusEffectTerm> SpeedTerms(float share) =>
        new[] { BodyNumber.RunSpeed, BodyNumber.WalkSpeed, BodyNumber.SwimSpeed }
            .Select(n => new StatusEffectTerm(ModifierTarget.Of(n), ModifierOp.Scale, share));

    /// <summary>
    /// <paramref name="effect"/> with <c>Tags</c> and <c>Priority</c> set where the game's <see cref="StatusEffect"/> has them; as it is otherwise.
    /// </summary>
    static StatusEffect Tagged(StatusEffect effect, string[] tags, int priority)
    {
        var type = typeof(StatusEffect);
        if (type.GetProperty("Tags") is { CanWrite: true } tagsProperty && tagsProperty.PropertyType == typeof(ImmutableArray<string>))
            tagsProperty.SetValue(effect, ImmutableArray.Create(tags));
        if (priority != 0 && type.GetProperty("Priority") is { CanWrite: true } priorityProperty && priorityProperty.PropertyType == typeof(int))
            priorityProperty.SetValue(effect, priority);
        return effect;
    }
}
