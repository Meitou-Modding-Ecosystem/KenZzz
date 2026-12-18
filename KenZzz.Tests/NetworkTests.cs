using KenZzz.Bedtime;
using KenZzz.Network;
using KenZzz.Stamina;
using KenZzz.Talk;
using Meitou.Simulation;
using static KenZzz.Tests.TestWorld;

namespace KenZzz.Tests;

/// <summary>
/// Multiplayer (docs/kenzzz.md "Multiplayer"): the view and the Auto-Sleep press cross between machines unchanged, a server takes a press only
/// from a seat that plays a faction, and money and Auto heal are each faction's own.
/// </summary>
public sealed class NetworkTests
{
    const int Clan = 5;

    [Fact]
    public void The_view_reads_back_as_written()
    {
        var who = new CharacterId(4, 2);
        var view = new KenZzzView
        {
            Readings = new Dictionary<CharacterId, PanelReading> { [who] = new(41.5f, 7.25, true) },
            Options = new Dictionary<int, bool> { [Clan] = false, [Host] = true },
            SleepWhenTired = false,
        };

        var read = RoundTrip(new KenZzzViewCodec(), view);

        Assert.Equal(new PanelReading(41.5f, 7.25, true), read.Of(who));
        Assert.False(read.SleepsWhenTired(Clan));
        Assert.True(read.SleepsWhenTired(Host));
        Assert.False(read.SleepsWhenTired(9));
    }

    [Fact]
    public void The_same_view_is_written_as_the_same_bytes_and_a_new_one_afresh()
    {
        var codec = new KenZzzViewCodec();
        var first = new KenZzzView { SleepWhenTired = false };

        byte[] once = Bytes(codec, first);
        byte[] again = Bytes(codec, first);
        byte[] other = Bytes(codec, new KenZzzView());

        Assert.Equal(once, again);
        Assert.NotEqual(once, other);
    }

    [Fact]
    public void The_press_reads_back_as_written()
    {
        var codec = new AutoSleepCodec();
        using var stream = new MemoryStream();
        var press = new SleepWhenTiredCommand(false) { Tick = 0 };
        using (var w = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true)) codec.Write(w, press);
        stream.Position = 0;

        var read = codec.Read(new BinaryReader(stream), 33);

        Assert.Equal((false, 33L), (read.On, read.Tick));
    }

    [Fact]
    public void A_server_takes_a_press_only_from_a_seat_that_plays_a_faction()
    {
        var world = NewWorld().World;
        int seat = AddClan(world, Clan);

        Assert.True(Commands.Allows(world, new SleepWhenTiredCommand(true) { Tick = 0, Seat = seat }));
        Assert.True(Commands.Allows(world, new SleepWhenTiredCommand(true) { Tick = 0 }));
        Assert.False(Commands.Allows(world, new SleepWhenTiredCommand(true) { Tick = 0, Seat = 9 }));
    }

    [Fact]
    public void Money_is_each_factions_own()
    {
        var world = NewWorld().World;
        AddClan(world, Clan);
        world.Player.Money = 100;
        world.Players.Of(Clan)!.Money = 7;

        Assert.Equal(100, Played.Money(world, Host));
        Assert.Equal(7, Played.Money(world, Clan));
        Assert.Equal(0, Played.Money(world, 9));
    }

    [Fact]
    public void Auto_heal_holds_only_its_own_factions_people()
    {
        var world = NewWorld().World;
        AddClan(world, Clan);
        world.Player.AutoHeal = true;
        var clansman = Cold();
        clansman.Faction = Clan;

        Assert.True(HealCheats.AutoHeals(world, Cold()));
        Assert.False(HealCheats.AutoHeals(world, clansman));

        world.Player.AutoHeal = false;
        world.Players.Of(Clan)!.AutoHeal = true;
        Assert.False(HealCheats.AutoHeals(world, Cold()));
        Assert.True(HealCheats.AutoHeals(world, clansman));
    }

    /// <summary>
    /// The view <paramref name="codec"/> reads back from what it wrote of <paramref name="view"/>.
    /// </summary>
    static KenZzzView RoundTrip(KenZzzViewCodec codec, KenZzzView view)
    {
        using var stream = new MemoryStream(Bytes(codec, view));
        return codec.Read(new BinaryReader(stream));
    }

    /// <summary>
    /// The bytes <paramref name="codec"/> writes for <paramref name="view"/>.
    /// </summary>
    static byte[] Bytes(KenZzzViewCodec codec, KenZzzView view)
    {
        using var stream = new MemoryStream();
        using (var w = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true)) codec.Write(w, view);
        return stream.ToArray();
    }
}
