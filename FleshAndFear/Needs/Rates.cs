using FleshAndFear.Mind;

namespace FleshAndFear.Needs;

/// <summary>
/// The needs' numbers and how they change over time, all per game hour (docs/flesh-and-fear.md).
/// </summary>
public static class Rates
{
    /// <summary>
    /// The far end of every need.
    /// </summary>
    public const float Full = 100;

    /// <summary>
    /// Game hours from full to dried out, standing or walking.
    /// </summary>
    public const float WaterHours = 60;

    /// <summary>
    /// The share of the way to the temperature around it a body goes in an hour.
    /// </summary>
    public const float HeatShare = 0.5f;

    /// <summary>
    /// Game hours at the worst of a need before it kills.
    /// </summary>
    public const float DeadlyHours = 12;

    /// <summary>
    /// The heat or cold from which the body fails, the hours of cold (the coldest night has about seven) and of heat that kill, and
    /// how many times faster those hours are forgotten.
    /// </summary>
    public const float Extreme = 95, ColdKills = 6, HeatKills = 3, ExtremeFades = 2;

    /// <summary>
    /// How many times faster water goes in someone ill from foul water.
    /// </summary>
    const float SickThirst = 1.5f;

    /// <summary>
    /// How many times faster water goes at this exertion, heat and bleeding.
    /// </summary>
    public static float WaterUse(Exertion exertion, float heat, bool bleeding)
    {
        float use = exertion switch { Exertion.Fighting => 2, Exertion.Running => 1.5f, _ => 1 };
        if (heat > 0) use *= 1 + heat / Full;
        return bleeding ? use * 1.3f : use;
    }

    /// <summary>
    /// Changes the person's needs over <paramref name="hours"/>, in surroundings that pull its heat to <paramref name="around"/>. A need that is off
    /// goes back to well at once; <paramref name="calming"/> is the stress wearing off in an hour.
    /// </summary>
    public static void Pass(Person person, FleshAndFearSettings settings, float hours, Exertion exertion, bool bleeding, float around,
        float calming = Nerves.Calming)
    {
        float paced = hours * settings.Speed;

        person.Heat = settings.Temperature
            ? Math.Clamp(person.Heat + (around - person.Heat) * (1 - MathF.Exp(-HeatShare * paced)), -Full, Full)
            : 0;
        person.Water = settings.Thirst
            ? Math.Clamp(person.Water - Full / WaterHours * WaterUse(exertion, person.Heat, bleeding) * (person.SickHours > 0 ? SickThirst : 1) * paced, 0, Full)
            : Full;
        // Calming is help, so a harder pace never speeds it up.
        person.Stress = settings.Stress ? Math.Clamp(person.Stress - calming * hours, 0, Full) : 0;

        person.DryHours = person.Water <= 0 ? person.DryHours + paced : 0;
        person.ExtremeHours = !settings.Temperature ? 0 : AtExtreme(person) ? person.ExtremeHours + paced : MathF.Max(person.ExtremeHours - ExtremeFades * paced, 0);
    }

    /// <summary>
    /// Whether the person is freezing or in heatstroke.
    /// </summary>
    public static bool AtExtreme(Person person) => MathF.Abs(person.Heat) >= Extreme;

    /// <summary>
    /// The part of each hour without water in which someone collapses: between two falls it can still drag itself on.
    /// </summary>
    const float CollapseShare = 0.05f;

    /// <summary>
    /// Whether a need brings the person down now.
    /// </summary>
    public static bool Down(Person person) => person.Water <= 0 && person.DryHours % 1 < CollapseShare || AtExtreme(person);

    /// <summary>
    /// Whether a need has lasted long enough to kill.
    /// </summary>
    public static bool Fatal(Person person) => person.DryHours >= DeadlyHours || person.ExtremeHours >= (person.Heat > 0 ? HeatKills : ColdKills);
}
