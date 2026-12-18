using Meitou.Simulation;

namespace KenZzz.Bedtime;

/// <summary>
/// Turns the squad AI tab's Auto-Sleep option on or off for the faction of the seat that sends it (docs/kenzzz.md "Multiplayer").
/// </summary>
public sealed record SleepWhenTiredCommand(bool On) : SimCommand;
