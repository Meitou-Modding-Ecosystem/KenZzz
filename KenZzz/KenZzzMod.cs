using GutenStructure.Localisation;
using GutenStructure.WhatsNew;
using KenZzz.Bedtime;
using KenZzz.Effects;
using KenZzz.Network;
using KenZzz.Stamina;
using KenZzz.Talk;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;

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
    public static readonly string MeterLabel = ModText.Mark("Stamina");

    /// <summary>
    /// Registers the settings, the meter, the effects, the Auto-Sleep command and view for joined players, the Auto-Sleep button and the panel
    /// text, then the system at the end of the tick, after the other systems have moved, fought and put people to bed.
    /// </summary>
    public void Initialize(ModContext context)
    {
        var settings = new KenZzzSettings();
        ModText.Register(context);
        WhatsNewWindow.Add(context, context.AddSettings(settings));
        var meter = context.AddMedicalMeter(ModText.Get(MeterLabel));
        foreach (var effect in SleepEffects.All) context.AddStatusEffect(effect);

        Commands.Register(context);
        context.RegisterSnapshotExtra(KenZzzViewCodec.Name, new KenZzzViewCodec());
        context.AddUi(new KenZzzUi(new SleepOptionUi(), new SleepPanel()));
        context.AddSystem(SystemName, build => Build(settings, meter, context.RngPurpose, build), SystemAnchor.End);
    }

    /// <summary>
    /// The stamina system of a new world.
    /// </summary>
    static StaminaSystem Build(KenZzzSettings settings, ModMeter meter, RngPurpose purpose, SystemBuildContext build) =>
        new(settings, meter, purpose, relations: build.Data.Relations);
}
