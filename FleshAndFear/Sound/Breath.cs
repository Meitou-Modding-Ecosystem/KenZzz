using FleshAndFear.Show;

namespace FleshAndFear.Sound;

/// <summary>
/// How someone sounds, 0 to 1 each: <paramref name="Effort"/> makes the breath faster and louder, <paramref name="Shiver"/> makes it tremble and the
/// teeth chatter.
/// </summary>
public readonly record struct Breath(float Effort, float Shiver)
{
    /// <summary>
    /// From where each need is heard: stress, anxiety, heat and cold (<see cref="Feelings"/> has a word for each from about there).
    /// </summary>
    const float StressFrom = 40, AnxietyFrom = 30, HotFrom = 40, ColdFrom = 40;

    /// <summary>
    /// The most anxiety or heat alone does, what a second cause adds, and the breath of someone who only shivers.
    /// </summary>
    const float AnxietyShare = 0.6f, HeatShare = 0.8f, Together = 0.25f, ColdBreath = 0.3f;

    /// <summary>
    /// Whether anything is heard.
    /// </summary>
    public bool Heard => Effort > 0 || Shiver > 0;

    /// <summary>
    /// How the person of <paramref name="reading"/> sounds: calm people are silent.
    /// </summary>
    public static Breath Of(in NeedsReading reading)
    {
        float stress = Past(reading.Stress ?? 0, StressFrom), anxiety = AnxietyShare * Past(reading.Moods[Mind.Moods.Anxiety], AnxietyFrom);
        float hot = HeatShare * Past(reading.Heat ?? 0, HotFrom), shiver = Past(-(reading.Heat ?? 0), ColdFrom);
        float most = MathF.Max(MathF.Max(stress, anxiety), MathF.Max(hot, shiver > 0 ? ColdBreath : 0));
        float rest = stress + anxiety + hot - MathF.Max(MathF.Max(stress, anxiety), hot);
        return new Breath(MathF.Min(most + Together * rest, 1), shiver);
    }

    /// <summary>
    /// How far <paramref name="value"/> is from <paramref name="from"/> to 100; a little from the start, so it is heard at once.
    /// </summary>
    static float Past(float value, float from) => value < from ? 0 : 0.1f + 0.9f * MathF.Min((value - from) / (100 - from), 1);
}
