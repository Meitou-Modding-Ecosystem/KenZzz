using FleshAndFear.Needs;

namespace FleshAndFear.Mind;

/// <summary>
/// What days of living leave in people, each 0 to 100 and any of them at once: confidence from fights won, anxiety from long stress, gloom from
/// losses and suffering. They are slow where stress is quick, small in effect, and all fade (docs/flesh-and-fear.md "Moods").
/// </summary>
public static class Moods
{
    /// <summary>
    /// The places in <see cref="Person.Moods"/>, and how many there are.
    /// </summary>
    public const int Confidence = 0, Anxiety = 1, Gloom = 2, Count = 3;

    /// <summary>
    /// From where a mood has its effect, and twice of it; and from where its icon shows.
    /// </summary>
    public const float Felt = 40, Strong = 75, Shown = 20;

    /// <summary>
    /// Confidence from a win and from a fear beaten, and what a defeat and a friend's death take of it.
    /// </summary>
    const float Win = 14, Overcame = 25, Defeat = 25, LostFaith = 15;

    /// <summary>
    /// Gloom from a friend's death and from a limb lost, and what a win, a fear beaten and a unit of food take of it.
    /// </summary>
    const float Grief = 55, Maimed = 55, WinCheers = 5, OvercameCheers = 15, MealCheers = 0.02f;

    /// <summary>
    /// Anxiety from a defeat, and from a panic.
    /// </summary>
    const float Shaken = 30;

    /// <summary>
    /// A day's anxiety at full stress, from the stress where it starts; a day's gloom of hunger, thirst, cold or heat.
    /// </summary>
    const float Worry = 60, WorryFrom = 40, Misery = 40;

    /// <summary>
    /// What each loses in a day: confidence always, anxiety in calm and more at rest, gloom out of misery and more in company.
    /// </summary>
    const float ConfidenceFades = 3, AnxietyFades = 4, AnxietyRests = 8, GloomFades = 4, GloomInCompany = 7;

    /// <summary>
    /// The hunger, of 3, below which it makes gloomy.
    /// </summary>
    const float Starving = 1;

    /// <summary>
    /// How much a stack changes stress gained and stress worn off.
    /// </summary>
    const float GainShare = 0.1f, CalmShare = 0.15f;

    /// <summary>
    /// Lets the moods move for <paramref name="hours"/>.
    /// </summary>
    public static void Pass(Person person, FleshAndFearSettings settings, float hours, float hunger, bool resting, bool company)
    {
        if (!settings.HasMoods)
        {
            Array.Clear(person.Moods);
            return;
        }

        float days = hours / 24;
        Fade(person, Confidence, ConfidenceFades * days);
        if (person.Stress >= WorryFrom) Add(person, Anxiety, Worry * person.Stress / Rates.Full * days * settings.Speed);
        else Fade(person, Anxiety, (resting ? AnxietyRests : AnxietyFades) * days);
        if (person.Water <= 10 || MathF.Abs(person.Heat) >= 75 || hunger < Starving) Add(person, Gloom, Misery * days * settings.Speed);
        else Fade(person, Gloom, (company ? GloomInCompany : GloomFades) * days);
    }

    /// <summary>
    /// A fight won, which may have ended a fear.
    /// </summary>
    public static void Won(Person person, bool overcame)
    {
        Add(person, Confidence, overcame ? Overcame : Win);
        Fade(person, Gloom, overcame ? OvercameCheers : WinCheers);
    }

    /// <summary>
    /// Beaten down in a fight.
    /// </summary>
    public static void Beaten(Person person)
    {
        Fade(person, Confidence, Defeat);
        Add(person, Anxiety, Shaken);
    }

    /// <summary>
    /// Broke and ran.
    /// </summary>
    public static void Panicked(Person person) => Add(person, Anxiety, Shaken);

    /// <summary>
    /// A friend died in sight.
    /// </summary>
    public static void Grieve(Person person)
    {
        Add(person, Gloom, Grief);
        Fade(person, Confidence, LostFaith);
    }

    /// <summary>
    /// A limb is lost for good.
    /// </summary>
    public static void Maim(Person person) => Add(person, Gloom, Maimed);

    /// <summary>
    /// Ate <paramref name="amount"/> units of food.
    /// </summary>
    public static void Ate(Person person, float amount) => Fade(person, Gloom, MealCheers * amount);

    /// <summary>
    /// Someone was kind: anxiety and gloom go down by <paramref name="amount"/>.
    /// </summary>
    public static void Comfort(Person person, float amount)
    {
        Fade(person, Anxiety, amount);
        Fade(person, Gloom, amount);
    }

    /// <summary>
    /// How strongly a mood is felt: 0, 1 or 2.
    /// </summary>
    public static int Tier(Person person, int mood) => person.Moods[mood] >= Strong ? 2 : person.Moods[mood] >= Felt ? 1 : 0;

    /// <summary>
    /// How many times the usual stress the person gains: more when anxious, less when confident.
    /// </summary>
    public static float StressGain(Person person) => 1 + GainShare * (Tier(person, Anxiety) - Tier(person, Confidence));

    /// <summary>
    /// The share of the usual calm the person finds: less when anxious or gloomy, but always some, so nobody is stuck.
    /// </summary>
    public static float Calm(Person person) => 1 - CalmShare * (Tier(person, Anxiety) + Tier(person, Gloom));

    /// <summary>
    /// Adds to a mood, less the fuller it is, so it takes a lot to reach the top.
    /// </summary>
    static void Add(Person person, int mood, float amount) =>
        person.Moods[mood] = MathF.Min(person.Moods[mood] + amount * (1 - person.Moods[mood] / Rates.Full), Rates.Full);

    static void Fade(Person person, int mood, float amount) => person.Moods[mood] = MathF.Max(person.Moods[mood] - amount, 0);
}
