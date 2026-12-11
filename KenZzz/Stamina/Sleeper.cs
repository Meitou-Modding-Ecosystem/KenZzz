namespace KenZzz.Stamina;

/// <summary>
/// What the mod keeps of one character, by its lasting id: its stamina, its recent collapses, its relief from a bath or massage and whether it
/// slept well.
/// </summary>
public sealed class Sleeper
{
    /// <summary>
    /// Stamina, 0 (collapse) to <see cref="StaminaRates.Full"/> (fully rested).
    /// </summary>
    public float Stamina { get; set; } = StaminaRates.Full;

    /// <summary>
    /// The game hours of its collapses within the last <see cref="Collapse.ExhaustionWindowHours"/>, oldest first.
    /// </summary>
    public List<double> Collapses { get; } = [];

    /// <summary>
    /// The game hour until which a bath or massage holds off Tired.
    /// </summary>
    public double ReliefUntil { get; set; }

    /// <summary>
    /// The time left of its <c>bathhouse.soothed</c> at the last update (<see cref="Effects.BathRest.Absent"/>: none).
    /// </summary>
    public long SoothedTicks { get; set; } = Effects.BathRest.Absent;

    /// <summary>
    /// The time left of its <c>bathhouse.massaged</c> at the last update (<see cref="Effects.BathRest.Absent"/>: none).
    /// </summary>
    public long MassagedTicks { get; set; } = Effects.BathRest.Absent;

    /// <summary>
    /// Whether it reached <see cref="Effects.SleeperEffects.RestedFrom"/> in a real bed and has not dropped below
    /// <see cref="Effects.SleeperEffects.RestedUntil"/> since: Well rested.
    /// </summary>
    public bool SleptWell { get; set; }

    /// <summary>
    /// What the character was doing at the last update (not saved: the first update after a load works it out again).
    /// </summary>
    public Activity Activity { get; set; }

    /// <summary>
    /// The game hour it last rested (in a bed or cage); hours awake count from it.
    /// </summary>
    public double LastRested { get; set; }

    /// <summary>
    /// The game hour it last lay in a bed or bedroll (not a cage); sleeping in shifts counts from it.
    /// </summary>
    public double LastBedded { get; set; } = double.NegativeInfinity;

    /// <summary>
    /// Whether it is keeping watch while the squad sleeps in shifts: half drain, held at 80 stamina until sunrise (<see cref="ShiftSleep"/>).
    /// </summary>
    public bool OnWatch { get; set; }

    /// <summary>
    /// The bed Auto-Sleep sent it to, while it walks there or lies in a bed; none once it is up, or when a player's order replaced the trip. Only
    /// a sleeper Auto-Sleep put to bed gets up on its own (<see cref="KenZzz.Bedtime.Beds.WakesOnItsOwn"/>).
    /// </summary>
    public string? AutoBed { get; set; }

    /// <summary>
    /// The game hour of its last bark (not saved).
    /// </summary>
    public double LastBark { get; set; } = double.NegativeInfinity;

    /// <summary>
    /// The Tired tier the barks last saw (-1: none yet, so the first update says nothing). Not saved.
    /// </summary>
    public int BarkTier { get; set; } = -1;

    /// <summary>
    /// Whether it went down in a recovery coma and has not woken yet (not saved).
    /// </summary>
    public bool InComa { get; set; }

    /// <summary>
    /// The game hour Auto-Sleep last sent it to bed (not saved).
    /// </summary>
    public double SentAt { get; set; } = double.NegativeInfinity;

    /// <summary>
    /// The Tired stacks last put on (0: none; -1: unknown, as after a load, so the first update puts them on). Not saved.
    /// </summary>
    public int TiredShown { get; set; } = -1;

    /// <summary>
    /// Whether Well rested was last put on (null: unknown). Not saved.
    /// </summary>
    public bool? RestedShown { get; set; }
}
