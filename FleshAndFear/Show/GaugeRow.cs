using System.Numerics;
using FleshAndFear.Mind;
using FleshAndFear.Needs;
using FleshAndFear.Water;
using FleshAndFear.Weather;
using Meitou.Data.Ui;
using Meitou.Game.Ui;
using Meitou.Game.Ui.Hud;
using Meitou.Modding;

namespace FleshAndFear.Show;

/// <summary>
/// The row of small icons of the selected character (docs/flesh-and-fear.md "Gauges"): on the game's own interface above the squad panel, on the Meitou
/// interface a dock the player can move, scale and hide. <paramref name="folder"/> is the mod's.
/// </summary>
public sealed class GaugeRow(string folder) : IUiExtension
{
    /// <summary>
    /// The dock's id.
    /// </summary>
    public const string DockId = "needs";

    /// <summary>
    /// An icon's side and the space between two on the Meitou interface, in its logical units.
    /// </summary>
    const float DockSide = 26, DockGap = 5;

    /// <summary>
    /// An icon's side on the game's own interface, as a part of the squad panel's height.
    /// </summary>
    const float RowSide = 0.15f;

    /// <summary>
    /// Everyone's needs in the frame shown: a right-click menu is not given the snapshot.
    /// </summary>
    public NeedsView? View { get; set; }

    public string Id => FleshAndFearMod.Id;

    public void Register(UiRegistration registration)
    {
        registration.AddScreenControls(UiScreens.Hud, "SquadPanel", UiAnchorPlacement.Above, Row);
        registration.AddItemTooltipLines(Water);
        registration.AddCharacterMenuVerbs(Amputations);
        registration.AddCharacterMenuVerbs(Cares);
    }

    /// <summary>
    /// A row for each dead limb of the person clicked on: the first selected character cuts it off.
    /// </summary>
    IEnumerable<UiMenuVerb> Amputations(UiMenuContext context)
    {
        if (context.Selected.Count == 0 || !context.Target.IsPlayer || View is not { } view || !view.Readings.TryGetValue(context.Target.Id, out var reading)) yield break;

        for (int k = 0; k < Frost.Limbs; k++)
        {
            int limb = k;
            if ((reading.Dead & 1 << limb) != 0)
                yield return new UiMenuVerb($"Amputate {Frost.Names[limb]}",
                    () => context.Enqueue(new AmputateCommand(context.Selected[0], context.Target.Id, limb) { Tick = context.Tick }));
        }
    }

    /// <summary>
    /// Comfort and water for the person clicked on, from the first other character selected.
    /// </summary>
    IEnumerable<UiMenuVerb> Cares(UiMenuContext context)
    {
        if (!context.Target.IsPlayer || View is not { } view || !view.Readings.TryGetValue(context.Target.Id, out var reading)) yield break;
        if (context.Selected.Where(id => id != context.Target.Id).Take(1).ToArray() is not [var helper]) yield break;

        foreach (var (kind, label) in new[] { (Kindness.Comfort, "Comfort"), (Kindness.Water, "Give water") })
            if (Care.Wants(reading, kind)) yield return new UiMenuVerb(label, () => context.Enqueue(new CareCommand(helper, context.Target.Id, kind) { Tick = context.Tick }));
    }

    /// <summary>
    /// What the tooltip of something with water adds: the barrel's rest, and that a canteen's water is foul. A canteen's level is the game's own bar.
    /// </summary>
    static IEnumerable<UiItemTooltipLine> Water(UiItemTooltipContext context)
    {
        string mark = context.TagOf(FleshAndFearMod.Id);
        if (context.Record == WaterItems.Barrel) yield return new UiItemTooltipLine("Drinks", $"{WaterItems.LeftInBarrel(mark):0} of {WaterItems.BarrelHolds:0}");
        if (context.Record == WaterItems.Jug) yield return new UiItemTooltipLine("Drinks", $"{WaterItems.JugHolds:0}");
        if (context.Record == WaterItems.Canteen && WaterItems.IsDirty(mark)) yield return new UiItemTooltipLine("Foul water", "boil it by a fire");
    }

    /// <summary>
    /// The row above the squad panel, or null when the selected character has no needs.
    /// </summary>
    public UiNode? Row(UiScreenContext context)
    {
        if (context.Character is not { } who || NeedsView.Of(context.Snapshot, who.Id) is not { } reading) return null;

        float side = MathF.Max(context.Anchor.Height * RowSide, 18), step = side * (1 + DockGap / DockSide);
        var row = new UiNode("needs") { Pickable = false };
        foreach (var gauge in Gauge.Of(reading))
        {
            var icon = new UiNode(gauge.Id) { Placement = new UiPlacement(side, side, Left: 6 + row.Children.Count * step, Bottom: 3), Pickable = false };
            icon.Children.Add(Picture("shape", gauge.Picture, Gauge.Empty));
            icon.Children.Add(Picture("fill", gauge.Filled, gauge.Colour, gauge.Tooltip));
            row.Children.Add(icon);
        }

        return row.Children.Count == 0 ? null : row;
    }

    UiNode Picture(string id, string file, Vector4 tint, string tooltip = "") =>
        new(id, UiNodeKind.Image) { Image = Path.Combine(folder, file), Placement = UiPlacement.Fill, Tint = tint, Tooltip = tooltip };

    /// <summary>
    /// Adds the dock of the Meitou interface.
    /// </summary>
    public static void AddDock(MeitouUiApi ui)
    {
        const float full = 6 * DockSide + 5 * DockGap;
        var options = new MeitouDockOptions("Needs", full, DockSide, HudAnchor.BottomLeft, OffsetX: 16, OffsetY: -330)
        {
            Bare = () => true,
            Measure = Measure,
        };
        ui.AddHudDock(DockId, options, Draw);
    }

    /// <summary>
    /// The dock's size for the selected character's gauges, or null when there are none.
    /// </summary>
    public static Vector2? Measure(MeitouHudContext context)
    {
        int count = Gauges(context).Count();
        return count == 0 ? null : new Vector2(count * DockSide + (count - 1) * DockGap, DockSide);
    }

    static void Draw(MeitouHudContext context, IMeitouCanvas canvas, UiRect dock)
    {
        float side = dock.Height, x = dock.X;
        foreach (var gauge in Gauges(context))
        {
            var all = new UiRect(x, dock.Y, side, side);
            canvas.Image(gauge.Picture, all, Gauge.Empty);
            canvas.Image(gauge.Filled, all, gauge.Colour);
            canvas.Tooltip(all, gauge.Tooltip);
            x += side * (1 + DockGap / DockSide);
        }
    }

    static IEnumerable<Gauge> Gauges(MeitouHudContext context) =>
        context.Lead is { } lead && NeedsView.Of(context.Snapshot, lead.Id) is { } reading ? Gauge.Of(reading) : [];
}
