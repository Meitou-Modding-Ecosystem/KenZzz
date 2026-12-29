using FleshAndFear.Animations;
using FleshAndFear.Effects;
using FleshAndFear.Mind;
using FleshAndFear.Needs;
using FleshAndFear.Show;
using FleshAndFear.Sound;
using FleshAndFear.Water;
using FleshAndFear.Weather;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Items;

namespace FleshAndFear;

/// <summary>
/// The mod's entry, named by "entry" in meitou.json (docs/flesh-and-fear.md): in the data phase the canteen and the animations found in the mod's
/// folder, then the settings, the gauges, the effects and the system that keeps them.
/// </summary>
public sealed class FleshAndFearMod : IMod, IModDataPhase
{
    /// <summary>
    /// The mod's manifest id, also the prefix of its status effect ids.
    /// </summary>
    public const string Id = "fleshandfear";

    /// <summary>
    /// The system's name, which keys its save data.
    /// </summary>
    public const string SystemName = "fleshandfear-needs";

    /// <summary>
    /// Adds the canteen, the tea and the cloth, and puts them in the shops.
    /// </summary>
    public void EditData(ModDataContext context)
    {
        WaterItems.AddCanteen(context);
        Remedies.AddItems(context);
    }

    /// <summary>
    /// Links the animations in the late pass, so races other mods make in theirs get them too.
    /// </summary>
    public void EditLateData(ModDataContext context) => AnimationData.Link(context);

    public void Initialize(ModContext context)
    {
        var settings = new FleshAndFearSettings();
        context.AddSettings(settings);
        foreach (var effect in NeedEffects.All) context.AddStatusEffect(effect);
        context.AddEquipmentSlot(new ModSlot(WaterItems.Section, WaterItems.Slot, 2, 2, 345, 235) { Label = "CANTEEN" });
        foreach (string record in new[] { WaterItems.Canteen, WaterItems.Jug, WaterItems.Barrel })
            context.AddItemUse(record, use => use.World.SystemOf<NeedsSystem>()?.UseWater(use) == true);
        foreach (string record in Liquor.Records)
            context.AddItemUse(record, use => use.World.SystemOf<NeedsSystem>()?.UseLiquor(use) == true);
        foreach (string record in new[] { Remedies.Tea, Remedies.Cloth })
            context.AddItemUse(record, use => use.World.SystemOf<NeedsSystem>()?.UseRemedy(use) == true);
        context.RegisterSnapshotExtra(NeedsViewCodec.Name, new NeedsViewCodec());
        context.RegisterCommand(AmputateCodec.Name, new AmputateCodec(), NeedsSystem.Allows);
        context.RegisterCommand(CareCodec.Name, new CareCodec(), NeedsSystem.Allows);
        var gauges = new GaugeRow(context.Folder);
        context.AddUi(gauges);
        context.AddFrame(frame => gauges.View = frame.Snapshot.Extra<NeedsView>());
        GaugeRow.AddDock(context.MeitouUi);
        FrostLook.Add(context);
        context.AddFrame(new BodySounds(context, settings).Frame);
        context.AddSystem(SystemName, build => new NeedsSystem(settings, build.Data), SystemAnchor.End);
        context.AddSystem("fleshandfear-stock", build => new CanteenStock(build.Data), SystemAnchor.End);
    }
}
