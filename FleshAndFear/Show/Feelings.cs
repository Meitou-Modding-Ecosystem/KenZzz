namespace FleshAndFear.Show;

/// <summary>
/// The words for how a need feels, shown over its gauge.
/// </summary>
public static class Feelings
{
    /// <summary>
    /// How someone with this much water feels.
    /// </summary>
    public static string Water(float water) => water switch
    {
        <= 0 => "Dried out",
        <= 10 => "Dehydrated",
        <= 25 => "Parched",
        <= 50 => "Thirsty",
        _ => "Not thirsty",
    };

    /// <summary>
    /// How someone this cold or hot feels.
    /// </summary>
    public static string Heat(float heat) => heat switch
    {
        <= -75 => "Freezing",
        <= -40 => "Cold",
        >= 75 => "Heatstroke",
        >= 40 => "Hot",
        _ => "Comfortable",
    };

    /// <summary>
    /// Where the temperature goes, as a sentence of its own.
    /// </summary>
    public static string Trend(Trend trend) => trend switch
    {
        Show.Trend.Warming => ". Getting warmer",
        Show.Trend.Cooling => ". Getting colder",
        _ => "",
    };

    /// <summary>
    /// How someone this stressed feels.
    /// </summary>
    public static string Stress(float stress) => stress switch
    {
        >= 90 => "Panicking",
        >= 70 => "Afraid",
        >= 40 => "Tense",
        _ => "Calm",
    };
}
