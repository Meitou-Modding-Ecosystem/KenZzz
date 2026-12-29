using FleshAndFear.Show;
using Meitou.Simulation;

namespace FleshAndFear.Tests;

/// <summary>
/// The gauges: what is published, how it crosses to a joined player, and where the levels stand.
/// </summary>
public class ShowTests
{
    [Fact]
    public void Publishes_the_needs_of_the_players_people_only()
    {
        var (world, system) = TestWorld.New();
        var mine = TestWorld.Put(world);
        var other = TestWorld.Put(world, player: false);
        var robot = TestWorld.Put(world, robot: true);
        system.SlowWorld(world);
        var person = system.Book.Of(world.LastingIds.GetOrGive(mine));
        (person.Water, person.Heat, person.Stress) = (21.2f, -55, 74);

        var snapshot = Snapshot(system.Publish(world));

        Assert.Equal(new NeedsReading(22, -55, 74, Trend: Trend.Warming), NeedsView.Of(snapshot, mine));
        Assert.Null(NeedsView.Of(snapshot, other));
        Assert.Null(NeedsView.Of(snapshot, robot));
        Assert.Null(NeedsView.Of(null, mine));
    }

    [Fact]
    public void Publishes_the_same_view_until_the_next_update_and_drops_the_dead()
    {
        var (world, system) = TestWorld.New();
        var mine = TestWorld.Put(world);
        system.SlowWorld(world);
        var first = system.Publish(world);
        Assert.Same(first, system.Publish(world));

        TestWorld.MedicalOf(world, mine).Kill();
        system.SlowWorld(world);

        Assert.Null(NeedsView.Of(Snapshot(system.Publish(world)), mine));
    }

    [Fact]
    public void Shows_a_loaded_game_before_its_first_update()
    {
        var (world, system) = TestWorld.New();
        var mine = TestWorld.Put(world);
        system.SlowWorld(world);
        using var save = new MemoryStream();
        system.Write(save);
        save.Position = 0;
        var loaded = new Needs.NeedsSystem(TestWorld.AllOn());

        loaded.Read(save);

        Assert.NotNull(NeedsView.Of(Snapshot(loaded.Publish(world)), mine));
    }

    [Fact]
    public void A_need_turned_off_has_no_gauge()
    {
        var (world, system) = TestWorld.New(new FleshAndFearSettings { Thirst = false, Temperature = true, Stress = false });
        var mine = TestWorld.Put(world);
        system.SlowWorld(world);

        var reading = NeedsView.Of(Snapshot(system.Publish(world)), mine);

        Assert.Equal(["heat"], Gauge.Of(reading!.Value).Select(g => g.Id));
    }

    [Fact]
    public void A_joined_player_reads_what_was_written()
    {
        var a = new NeedsReading(22, -100, 74, "Beak Thing", Trend.Cooling, true, Moods: new(12, 0, 100));
        var b = new NeedsReading(null, 100, null);
        var view = new NeedsView(new Dictionary<CharacterId, NeedsReading> { [new(4, 2)] = a, [new(7, 1)] = b });
        using var stream = new MemoryStream();
        var codec = new NeedsViewCodec();
        codec.Write(new BinaryWriter(stream), view);
        stream.Position = 0;

        var read = codec.Read(new BinaryReader(stream));

        Assert.Equal(view.Readings, read.Readings);
        Assert.Equal(stream.Length, stream.Position);
    }

    [Fact]
    public void Levels_move_with_the_needs()
    {
        static float[] Levels(int water, int heat, int stress) => [.. Gauge.Of(new NeedsReading(water, heat, stress)).Select(g => g.Level)];

        var low = Levels(0, -100, 0);
        var middle = Levels(50, 0, 50);
        var high = Levels(100, 100, 100);

        for (int k = 0; k < 3; k++) Assert.True(low[k] < middle[k] && middle[k] < high[k] && high[k] <= 1);
    }

    [Fact]
    public void Every_picture_is_in_the_mod()
    {
        string? root = AppContext.BaseDirectory;
        while (root is not null && !File.Exists(Path.Combine(root, "KenZzz.slnx"))) root = Path.GetDirectoryName(root);
        var files = Gauge.Of(new NeedsReading(1, 1, 1, Moods: new(50))).SelectMany(g =>
            Enumerable.Range(0, Gauge.Steps + 1).Select(n => (g with { Level = n / (float)Gauge.Steps }).Filled).Append(g.Picture));

        Assert.All(files, f => Assert.True(File.Exists(Path.Combine(root!, "FleshAndFear", f)), f));
    }

    static WorldSnapshot Snapshot(object? view) => new(0, []) { Extras = view is null ? [] : [view] };
}
