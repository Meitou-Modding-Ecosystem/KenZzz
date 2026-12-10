using KenZzz.Bedtime;
using KenZzz.Effects;
using KenZzz.Stamina;
using Meitou.Modding;
using Meitou.Simulation;

namespace KenZzz;

/// <summary>
/// The mod's entry, named by "entry" in meitou.json: the settings, the Stamina meter, the sleep effects and the system that keeps them
/// (docs/kenzzz.md).
/// </summary>
public sealed class KenZzzMod : IMod
{
    /// <summary>
    /// The mod's manifest id, also the prefix of its status effect ids (<c>kenzzz.&lt;effect&gt;</c>).
    /// </summary>
    public const string Id = "kenzzz";

    /// <summary>
    /// The stamina system's name, which keys its save data.
    /// </summary>
    public const string SystemName = "kenzzz-stamina";

    /// <summary>
    /// The medical panel bar's label.
    /// </summary>
    public const string MeterLabel = "Stamina";

    /// <summary>
    /// Registers the settings, the meter, the effects, the Sleep when tired button, then the system at the end of the tick, after the other
    /// systems have moved, fought and put people to bed.
    /// </summary>
    public void Initialize(ModContext context)
    {
        var settings = new KenZzzSettings();
        context.AddSettings(settings);
        var meter = context.AddMedicalMeter(MeterLabel);
        foreach (var effect in SleepEffects.All) context.AddStatusEffect(effect);

        var view = new SleepWhenTiredView();
        context.AddUi(new SleepOptionUi(view));
        context.AddSystem(SystemName, build => new StaminaSystem(settings, meter, context.RngPurpose, relations: build.Data.Relations, view: view),
            SystemAnchor.End);
    }
}
