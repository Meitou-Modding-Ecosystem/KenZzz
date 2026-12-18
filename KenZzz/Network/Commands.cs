using KenZzz.Bedtime;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Network;

namespace KenZzz.Network;

/// <summary>
/// KenZzz's commands across machines (docs/kenzzz.md "Multiplayer"): the Auto-Sleep press, which a joined player's game sends to the server.
/// It sets the sender's own faction's option, so a server takes it from any seat with a faction.
/// </summary>
public static class Commands
{
    /// <summary>
    /// The name the Auto-Sleep press crosses between machines under (<c>kenzzz:auto-sleep</c>).
    /// </summary>
    public const string AutoSleep = "auto-sleep";

    /// <summary>
    /// Registers the mod's command types.
    /// </summary>
    public static void Register(ModContext context) => context.RegisterCommand(AutoSleep, new AutoSleepCodec(), Allows);

    /// <summary>
    /// Whether a world takes an Auto-Sleep press: from a seat that plays a faction.
    /// </summary>
    public static bool Allows(World world, SleepWhenTiredCommand command) => Played.SeatFaction(world, command) >= 0;
}

/// <summary>
/// Writes and reads an Auto-Sleep press.
/// </summary>
public sealed class AutoSleepCodec : ICommandCodec<SleepWhenTiredCommand>
{
    public void Write(BinaryWriter writer, SleepWhenTiredCommand command) => writer.Write(command.On);

    public SleepWhenTiredCommand Read(BinaryReader reader, long tick) => new(reader.ReadBoolean()) { Tick = tick };
}
