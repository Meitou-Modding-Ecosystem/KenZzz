using System.Globalization;
using GutenStructure.Localisation;
using Meitou.Simulation.Bodies;

namespace KenZzz.Stamina;

/// <summary>
/// The Stamina bar on the medical panel: filled by stamina, with how the character feels in its tooltip.
/// </summary>
public static class StaminaMeter
{
    /// <summary>
    /// The reading for <paramref name="sleeper"/>.
    /// </summary>
    public static MeterReading Reading(Sleeper sleeper)
    {
        int shown = (int)MathF.Ceiling(sleeper.Stamina);
        string value = shown.ToString(CultureInfo.InvariantCulture);
        return new MeterReading(sleeper.Stamina / StaminaRates.Full, value) { Tooltip = Tooltip(sleeper, shown) };
    }

    /// <summary>
    /// How the character feels at <paramref name="stamina"/> (rounded up, as the bar shows it).
    /// </summary>
    public static string Feeling(int stamina) => stamina switch
    {
        >= 80 => ModText.Mark("Rested"),
        > 40 => ModText.Mark("Awake"),
        > 20 => ModText.Mark("Drowsy"),
        > 5 => ModText.Mark("Weary"),
        _ => ModText.Mark("Spent"),
    };

    /// <summary>
    /// The bar's tooltip: the feeling, the number and whether the character is resting.
    /// </summary>
    static string Tooltip(Sleeper sleeper, int shown)
    {
        string state = sleeper.Activity.Rests() ? ModText.Get("Resting.") : ModText.Get("Sleep in a bed to recover.");
        return ModText.Format("{1}: stamina {2} of 100. {3}", ModText.Get(Feeling(shown)), shown.ToString(CultureInfo.InvariantCulture), state);
    }
}
