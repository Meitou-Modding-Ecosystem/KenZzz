namespace FleshAndFear.Mind;

/// <summary>
/// What one person remembers of one <see cref="Kind"/>.
/// </summary>
public sealed class Memory
{
    /// <summary>
    /// The score from which a kind is feared, and that down to which it is prey.
    /// </summary>
    public const int FearedFrom = 2, PreyFrom = -10;

    /// <summary>
    /// The kind's name, as last seen.
    /// </summary>
    public string Name { get; set; } = "";

    /// <summary>
    /// Times this kind beat the person down.
    /// </summary>
    public int Defeats { get; set; }

    /// <summary>
    /// Friends the person saw this kind kill.
    /// </summary>
    public int Lost { get; set; }

    /// <summary>
    /// Times the person beat one of this kind down.
    /// </summary>
    public int Wins { get; set; }

    /// <summary>
    /// How bad the memory is: a friend's death weighs three wins, a defeat two.
    /// </summary>
    public int Score => 3 * Lost + 2 * Defeats - Wins;

    /// <summary>
    /// Whether the person fears this kind.
    /// </summary>
    public bool Feared => Score >= FearedFrom;

    /// <summary>
    /// Whether the person has beaten this kind so often that it is prey.
    /// </summary>
    public bool Prey => Score <= PreyFrom;

    /// <summary>
    /// How many times its usual damage the person does to this kind: less to what it fears, up to 1.15 to prey.
    /// </summary>
    public float Damage => Feared ? 0.9f : Prey ? 1 + MathF.Min(0.15f, 0.05f + 0.01f * (PreyFrom - Score)) : 1;

    /// <summary>
    /// How many times the usual stress this kind's blows cause.
    /// </summary>
    public float Dread => Feared ? 1.5f : Prey ? 0.5f : 1;
}
