using Meitou.Content;
using Meitou.Data.Audio;

namespace FleshAndFear.Sound;

/// <summary>
/// One voice's breaths: pieces breathed in and out, its rattle if it has one instead of teeth, how fast its recordings play (lower: a bigger chest)
/// and how fast it breathes.
/// </summary>
public sealed record VoiceClips(float[][] In, float[][] Out, float[] Rattle, float InPitch, float Pace)
{
    /// <summary>
    /// The recordings' rate.
    /// </summary>
    public const int Rate = 44100;

    /// <summary>
    /// The loudness every piece is brought to (root mean square), and the most a sample may reach.
    /// </summary>
    const float Loudness = 0.1f, Peak = 0.6f;

    /// <summary>
    /// The rumble below this is taken out, in hertz.
    /// </summary>
    const float Rumble = 180;

    /// <summary>
    /// A piece of a recording of the game's voice bank, in milliseconds.
    /// </summary>
    readonly record struct Piece(uint Sound, int From, int To);

    // Breaths of the game's own sleepers and grunts, chosen by their spectra: air, no voice.
    static readonly Piece[] ManIn = [new(269470718, 300, 1150), new(747742037, 50, 1100), new(677446861, 50, 850)];
    static readonly Piece[] ManOut = [new(269470718, 1300, 2200), new(747742037, 1300, 2150), new(677446861, 950, 2100)];
    static readonly Piece[] WomanIn = [new(963880766, 50, 900), new(933861054, 550, 1050)];
    static readonly Piece[] WomanOut = [new(177392879, 0, 750), new(963880766, 1800, 2700)];
    static readonly Piece[] ShekManOut = [new(312280294, 0, 600), new(154653322, 0, 550), new(231402241, 0, 850)];
    static readonly Piece[] ShekWomanOut = [new(89021183, 0, 600), new(7159224, 0, 550)];
    static readonly Piece[] HiveIn = [new(983289420, 1200, 1900), new(983289420, 1700, 2450)];
    static readonly Piece[] HiveOut = [new(9129285, 0, 790), new(388360382, 50, 850)];
    static readonly Piece HiveRattle = new(983289420, 0, 2500);

    /// <summary>
    /// The voices by the game's own names for them (<c>VO_Races</c>); a Skeleton has none, as it does not breathe. They are read from the player's
    /// installed game, so the mod ships no recording. Empty when they cannot be read.
    /// </summary>
    public static IReadOnlyDictionary<string, VoiceClips> Load(GameInstall install)
    {
        if (WwiseCodebookLibrary.Load(install.Executable) is not { } library) return new Dictionary<string, VoiceClips>();

        var bank = WwiseBank.ReadFile(Path.Combine(install.DataDirectory, "audio", "VO_Bank.bnk"));
        var decoded = new Dictionary<uint, float[]>();
        float[] Cut(Piece piece)
        {
            if (!decoded.TryGetValue(piece.Sound, out var all))
            {
                var media = bank.FindMedia(piece.Sound) ?? throw new InvalidDataException($"VO_Bank has no sound {piece.Sound}");
                decoded[piece.Sound] = all = WwiseVorbis.Read(bank.MediaBytes(media)).Decode(library);
            }

            return Level(all.AsSpan(Math.Min(piece.From * Rate / 1000, all.Length)..Math.Min(piece.To * Rate / 1000, all.Length)));
        }

        float[][] All(Piece[] pieces) => [.. pieces.Select(Cut)];
        return new Dictionary<string, VoiceClips>
        {
            ["Human_Male"] = new(All(ManIn), All(ManOut), [], 1, 1),
            ["Human_Female"] = new(All(WomanIn), All(WomanOut), [], 1, 1.05f),
            ["Shek_Male"] = new(All(ManIn), All(ShekManOut), [], 0.8f, 0.85f),
            ["Shek_Female"] = new(All(WomanIn), All(ShekWomanOut), [], 0.84f, 0.9f),
            ["Hive"] = new(All(HiveIn), All(HiveOut), Cut(HiveRattle), 1, 1.15f),
        };
    }

    /// <summary>
    /// <paramref name="sound"/> without its rumble, at the common loudness.
    /// </summary>
    public static float[] Level(ReadOnlySpan<float> sound)
    {
        var levelled = sound.ToArray();
        float keep = 1 / (1 + MathF.Tau * Rumble / Rate), last = 0, high = 0;
        double sum = 0;
        for (int pass = 0; pass < 2; pass++, last = high = 0)
            for (int k = 0; k < levelled.Length; k++)
            {
                high = keep * (high + levelled[k] - last);
                last = levelled[k];
                levelled[k] = high;
            }

        foreach (float sample in levelled) sum += sample * sample;
        float gain = sum > 0 ? Loudness / (float)Math.Sqrt(sum / levelled.Length) : 0;
        for (int k = 0; k < levelled.Length; k++) levelled[k] = Peak * MathF.Tanh(levelled[k] * gain / Peak);
        return levelled;
    }
}
