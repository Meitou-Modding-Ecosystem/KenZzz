using System.Globalization;
using System.Numerics;

namespace FleshAndFear.Show;

/// <summary>
/// One small icon: <paramref name="Picture"/> (in items/ui) is a white shape that fills with <paramref name="Colour"/> up to <paramref name="Level"/>
/// of its height; the rest of it stays dark.
/// The filled part is a picture of its own for each of <see cref="Steps"/> heights, as the Meitou interface cannot show a part of one. <paramref name="Tooltip"/> says all the rest.
/// </summary>
public sealed record Gauge(string Id, string Picture, float Level, Vector4 Colour, string Tooltip)
{
    /// <summary>
    /// The folder of the pictures, below the mod's. The group's packager ships items/ whole.
    /// </summary>
    public const string Folder = "items/ui";

    /// <summary>
    /// How many heights an icon fills to.
    /// </summary>
    public const int Steps = 20;

    /// <summary>
    /// The picture of the filled part.
    /// </summary>
    public string Filled => Picture.Replace(".png", $"_{Math.Clamp((int)MathF.Round(Level * Steps), 1, Steps)}.png", StringComparison.Ordinal);

    /// <summary>
    /// The colour of the part not filled.
    /// </summary>
    public static readonly Vector4 Empty = new(0.2f, 0.19f, 0.18f, 0.8f);

    static readonly Vector4 Water = new(0.36f, 0.68f, 0.88f, 1), Foul = new(0.72f, 0.42f, 0.2f, 1);

    static readonly Vector4 Cold = new(0.42f, 0.68f, 1, 1), Mild = new(0.86f, 0.83f, 0.7f, 1), Hot = new(0.95f, 0.36f, 0.18f, 1);

    static readonly Vector4 Calm = new(0.85f, 0.76f, 0.5f, 1), Panic = new(0.9f, 0.2f, 0.14f, 1);

    static readonly (string Name, Vector4 Colour, string Mild, string Strong, string Help)[] MoodIcons =
    [
        ("confident", new(0.95f, 0.78f, 0.3f, 1), "Confident", "Very confident", "Fights better, scares less, watches less. Fades without victories"),
        ("anxious", new(0.72f, 0.55f, 0.9f, 1), "Anxious", "Very anxious", "Sees farther, stresses faster. Quiet days, a fire and a bed ease it"),
        ("gloomy", new(0.55f, 0.66f, 0.78f, 1), "Gloomy", "Very gloomy", "Works worse, calms slowly. Friends, food and victories ease it"),
    ];

    /// <summary>
    /// The icons of <paramref name="reading"/>, left to right: none for a need turned off, and a mood only once there is something to tell.
    /// </summary>
    public static IEnumerable<Gauge> Of(NeedsReading reading)
    {
        if (reading.Water is { } water)
        {
            yield return new Gauge("water", Folder + "/ff_icon_water.png", Between(0.08f, 0.9f, water / 100f),
                Vector4.Lerp(Foul, Water, Math.Clamp(water / 25f, 0, 1)), $"Water {Number(water)} of 100: {Feelings.Water(water)}"
                + (reading.Canteen is { } canteen ? $". Canteen: {canteen}{(reading.Foul ? ", foul" : "")}" : ""));
        }

        if (reading.Heat is { } heat)
        {
            yield return new Gauge("heat", Folder + "/ff_icon_heat.png", Between(0.2f, 0.93f, (heat + 100) / 200f),
                Vector4.Lerp(Mild, heat < 0 ? Cold : Hot, Math.Clamp(MathF.Abs(heat) / 60f, 0, 1)),
                $"Temperature: {Feelings.Heat(heat)}" + (reading.Wet ? ", wet" : "") + Feelings.Trend(reading.Trend)
                + Limbs("Frozen", reading.Frozen) + Limbs("Dead", reading.Dead));
        }

        if (reading.Stress is { } stress)
        {
            yield return new Gauge("stress", Folder + "/ff_icon_stress.png", Between(0.07f, 0.94f, stress / 100f), Vector4.Lerp(Calm, Panic, stress / 100f),
                $"Stress {Number(stress)} of 100: {Feelings.Stress(stress)}" + (reading.Fears.Length > 0 ? $". Fears: {reading.Fears}" : ""));
        }

        for (int mood = 0; mood < Mind.Moods.Count; mood++)
        {
            float much = reading.Moods[mood];
            if (much < Mind.Moods.Shown) continue;

            var icon = MoodIcons[mood];
            string how = much >= Mind.Moods.Strong ? icon.Strong : much >= Mind.Moods.Felt ? icon.Mild : $"Getting {icon.Name}";
            yield return new Gauge(icon.Name, $"{Folder}/ff_icon_{icon.Name}.png", Between(0.07f, 0.93f, much / 100f), icon.Colour, $"{how}, {Number((int)much)} of 100. {icon.Help}");
        }
    }

    static string Limbs(string what, byte limbs) => limbs == 0 ? "" : $". {what}: {string.Join(", ", Weather.Frost.Named(limbs))}";

    static float Between(float low, float high, float part) => low + (high - low) * Math.Clamp(part, 0, 1);

    static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
}
