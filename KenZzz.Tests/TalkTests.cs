using System.Numerics;
using KenZzz.Network;
using KenZzz.Stamina;
using KenZzz.Talk;
using Meitou.Game.Ui;
using Meitou.Simulation;
using Meitou.Simulation.Locks;
using static KenZzz.Tests.TestWorld;

namespace KenZzz.Tests;

/// <summary>
/// The barks and the character panel text (docs/kenzzz.md "Barks", "Character panel"): when a line is said, the lines' style, and what the panel
/// shows for an awake and a sleeping character.
/// </summary>
public sealed class TalkTests
{
    #region Lines

    [Fact]
    public void No_line_has_a_dash_or_a_semicolon()
    {
        Assert.All(SleepLines.All, line => Assert.DoesNotContain(line, c => c is '-' or '–' or '—' or ';'));
    }

    [Fact]
    public void About_one_line_in_five_is_about_the_speaker()
    {
        var lines = SleepLines.All.ToList();
        int mine = lines.Count(l => System.Text.RegularExpressions.Regex.IsMatch(l, @"\bI\b"));

        Assert.InRange(mine / (double)lines.Count, 0.15, 0.3);
    }

    #endregion

    #region Barks

    [Fact]
    public void Turning_drowsy_then_spent_barks_once_each_out_of_the_quiet_hours()
    {
        var world = NewWorld().World;
        var cold = Cold();
        var sleeper = new Sleeper { Stamina = 50 };
        world.GameHours = 100;

        Assert.Null(SleepBarks.Next(world, cold, sleeper, 0));

        sleeper.Stamina = 30;
        Assert.Contains(SleepBarks.Next(world, cold, sleeper, 0), SleepLines.Drowsy);

        sleeper.Stamina = 3;
        world.GameHours = 102;
        Assert.Null(SleepBarks.Next(world, cold, sleeper, 0));

        sleeper.BarkTier = 2;
        world.GameHours = 107;
        Assert.Contains(SleepBarks.Next(world, cold, sleeper, 0), SleepLines.Spent);
    }

    [Fact]
    public void Turning_weary_says_nothing_and_neither_does_the_first_look()
    {
        var world = NewWorld().World;
        var sleeper = new Sleeper { Stamina = 10 };

        Assert.Null(SleepBarks.Next(world, Cold(), sleeper, 0));

        sleeper.BarkTier = 1;
        Assert.Null(SleepBarks.Next(world, Cold(), sleeper, 0));
    }

    [Fact]
    public void Waking_from_the_coma_barks()
    {
        var world = NewWorld().World;
        var sleeper = new Sleeper { Stamina = 12, BarkTier = 2, InComa = true };

        Assert.Contains(SleepBarks.Next(world, Cold(), sleeper, 5), SleepLines.Waking);
        Assert.False(sleeper.InComa);
    }

    [Fact]
    public void Npcs_do_not_bark()
    {
        var world = NewWorld().World;
        var sleeper = new Sleeper { Stamina = 30, BarkTier = 0 };

        Assert.Null(SleepBarks.Next(world, Cold(player: false), sleeper, 0));
    }

    #endregion

    #region Character panel

    [Fact]
    public void The_system_publishes_hours_awake_and_who_is_asleep()
    {
        var world = NewWorld(clip: Activities.RealBedClip).World;
        var system = new StaminaSystem(new KenZzzSettings(), meter: null, bedClip: (_, _) => Activities.RealBedClip);
        var walker = Put(world, velocity: new Vector3(10, 0, 0));
        var sleeper = Put(world, held: HeldState.Bed, inWhat: "bed");

        world.GameHours = 5;
        system.SlowWorld(world);
        var view = Assert.IsType<KenZzzView>(system.Publish(world));

        Assert.Equal(new PanelReading(StaminaOf(world, system, walker), 5, false), view.Of(walker));
        Assert.Equal(true, view.Of(sleeper)?.Asleep);
        Assert.Equal(0, view.Of(sleeper)?.HoursAwake);
        Assert.Same(view, system.Publish(world));
    }

    [Fact]
    public void An_awake_character_shows_an_awake_line_and_a_sleeper_a_status()
    {
        var awake = new CharacterId(1, 1);
        var asleep = new CharacterId(2, 1);
        var view = new KenZzzView
        {
            Readings = new Dictionary<CharacterId, PanelReading>
            {
                [awake] = new(62.3f, 9.7, false),
                [asleep] = new(40, 0, true),
            },
        };
        var panel = new SleepPanel();

        var line = Assert.Single(panel.Lines(Context(awake, view)));
        Assert.Equal(("Awake", "9 h"), (line.Label, line.Value));
        Assert.Contains("Stamina 63 of 100", line.Tooltip);
        Assert.Null(panel.Status(Context(awake, view)));

        Assert.Empty(panel.Lines(Context(asleep, view)));
        Assert.Equal(("Asleep", "Stamina 40"), (panel.Status(Context(asleep, view))?.Label, panel.Status(Context(asleep, view))?.Value));
        Assert.Empty(panel.Lines(Context(new CharacterId(3, 1), view)));
        Assert.Empty(panel.Lines(Context(awake, null)));
    }

    [Theory]
    [InlineData(0.4, "under 1 h")]
    [InlineData(1, "1 h")]
    [InlineData(17.9, "17 h")]
    public void Hours_show_whole(double hours, string shown)
    {
        Assert.Equal(shown, SleepPanel.Hours(hours));
    }

    [Fact]
    public void Layout_4_keeps_the_last_rest()
    {
        var book = new StaminaBook();
        book.Of(new LastingId(9)).LastRested = 31.5;

        var loaded = new StaminaBook();
        using (var saved = new MemoryStream())
        {
            book.Write(saved);
            loaded.Read(new MemoryStream(saved.ToArray()));
        }

        Assert.Equal(31.5, loaded.Find(new LastingId(9))!.LastRested);
    }

    /// <summary>
    /// A panel context for <paramref name="id"/>.
    /// </summary>
    static UiCharacterContext Context(CharacterId id, KenZzzView? view)
    {
        var snapshot = new WorldSnapshot(0, []) { Extras = view is null ? [] : [view] };
        return new UiCharacterContext(new CharacterSnapshot(id, null, default, 0, []), snapshot, () => 0, _ => { });
    }

    #endregion
}
