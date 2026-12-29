using Meitou.Data.Gameplay;
using Meitou.Simulation;
using Meitou.Simulation.Factions;

namespace FleshAndFear.Mind;

/// <summary>
/// What someone remembers an enemy as: an animal by its race, a person by its faction. <paramref name="Key"/> is saved, <paramref name="Name"/> shown.
/// </summary>
public readonly record struct Kind(string Key, string Name)
{
    /// <summary>
    /// The kind of the character with <paramref name="cold"/> data, or null for one that is nothing to remember (no race or no known faction).
    /// </summary>
    public static Kind? Of(CharacterCold cold, FactionRelations? relations)
    {
        if (SquadRegistry.IsAnimal(cold))
            return cold.Race is { StringId.Length: > 0 } race ? new Kind("race:" + race.StringId, race.Name) : null;

        return relations is not null && relations.Contains(cold.Faction) && relations.Factions[cold.Faction] is { Id.Length: > 0 } faction
            ? new Kind("faction:" + faction.Id, faction.Name)
            : null;
    }
}
