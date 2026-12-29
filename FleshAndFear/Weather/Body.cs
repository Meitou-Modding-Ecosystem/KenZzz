using FleshAndFear.Needs;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Simulation.Bodies;

namespace FleshAndFear.Weather;

/// <summary>
/// What the surroundings do to a body: the temperature they pull it to, how wet it gets, and frostbite (docs/flesh-and-fear.md "Temperature").
/// </summary>
public static class Body
{
    /// <summary>
    /// The pull of rain, of a gale on a dry body (twice that when soaked) and of being soaked.
    /// </summary>
    const float RainPull = -15, WindPull = -10, SoakedPull = -40;

    /// <summary>
    /// The pull of effort, of a body all in metal in the heat, and of a fire at one's feet.
    /// </summary>
    const float RunningPull = 8, FightingPull = 12, MetalPull = 25, FirePull = 90;

    /// <summary>
    /// The most a fire warms to: it never overheats anyone.
    /// </summary>
    public const float Cosy = 20;

    /// <summary>
    /// What is left of heat and cold under a roof, of cold in full clothes, of the sun's heat under a hat, and of cold in a bed.
    /// </summary>
    const float RoofShare = 0.4f, ClothedShare = 0.5f, HatShare = 0.85f, BedShare = 0.5f;

    /// <summary>
    /// The wetness heavy rain gives in an hour, and what dries in an hour: always, more by the air's heat, and at a fire.
    /// </summary>
    const float RainSoak = 60, Drying = 20, FireDrying = 150;

    /// <summary>
    /// The flesh each hand and foot loses in an hour of freezing, and what frostbite leaves it at.
    /// </summary>
    const float FrostbiteAnHour = 4, FrostbiteLeaves = 5;

    /// <summary>
    /// How heat and cold weigh on a race: Scorchlanders and Hivers stand heat better and cold worse, Shek stand cold a little better.
    /// </summary>
    static (float Heat, float Cold) HardinessOf(RaceData? race) => race?.Name switch
    {
        "Scorchlander" => (0.75f, 1.15f),
        { } name when name.Contains("Hive", StringComparison.OrdinalIgnoreCase) => (0.75f, 1.15f),
        "Shek" => (1, 0.85f),
        _ => (1, 1),
    };

    /// <summary>
    /// The temperature <paramref name="around"/> pulls a body to, beyond -100 and 100 where it is worst.
    /// </summary>
    public static float Pull(in Surroundings around, in Clothing worn, float wet, Exertion exertion, RaceData? race)
    {
        float soaked = wet / Rates.Full;
        float pull = around.Air;
        if (around.Sheltered) pull *= RoofShare;
        else if (pull > 0 && worn.Hat && around.Sun > 0) pull *= HatShare;

        pull += RainPull * around.Rain + WindPull * around.Wind * (1 + soaked) + SoakedPull * soaked;
        pull += exertion switch { Exertion.Fighting => FightingPull, Exertion.Running => RunningPull, _ => 0 };
        if (pull > 0) pull += MetalPull * worn.Metal * MathF.Min(pull / 50, 1);

        var (heat, cold) = HardinessOf(race);
        pull *= pull > 0 ? heat : cold * (1 - (1 - ClothedShare) * worn.Covered);
        if (around.Bed && pull < 0) pull *= BedShare;
        return pull < Cosy ? MathF.Min(pull + FirePull * around.Fire, Cosy) : pull;
    }

    /// <summary>
    /// How wet someone <paramref name="wet"/> is after <paramref name="hours"/>: water soaks at once, rain by and by, and anything else dries.
    /// </summary>
    public static float Wet(float wet, in Surroundings around, in Clothing worn, float hours)
    {
        float water = around.Water switch { 0 => 0, 1 => 25, 2 => 60, _ => Rates.Full };
        float rain = around.Rain * (1 - worn.RainProof);
        wet += rain > 0
            ? RainSoak * rain * hours
            : -(Drying * (1 + MathF.Max(around.Air, 0) / 50) + FireDrying * around.Fire) * hours;
        return Math.Clamp(MathF.Max(wet, water), 0, Rates.Full);
    }

    /// <summary>
    /// Frostbite in the hands and feet of someone freezing, for <paramref name="hours"/>.
    /// </summary>
    public static void Frostbite(MedicalState medical, float hours)
    {
        foreach (var part in medical.Parts)
        {
            if (part.Template.Type is not (BodyPartType.Arm or BodyPartType.Leg) || part.Limb != LimbState.Original) continue;
            if (part.Flesh > FrostbiteLeaves) part.Flesh = MathF.Max(part.Flesh - FrostbiteAnHour * hours, FrostbiteLeaves);
        }
    }
}
