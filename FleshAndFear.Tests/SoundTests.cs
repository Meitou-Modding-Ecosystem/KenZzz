using System.Numerics;
using FleshAndFear.Show;
using FleshAndFear.Sound;

namespace FleshAndFear.Tests;

/// <summary>
/// Who is heard (<see cref="Breath"/>) and what a breath sounds like (<see cref="BreathStream"/>), on a plain noise for a voice.
/// </summary>
public sealed class SoundTests
{
    static float[] Noise(int seed)
    {
        var dice = new Random(seed);
        return VoiceClips.Level(Enumerable.Range(0, VoiceClips.Rate).Select(_ => dice.NextSingle() - 0.5f).ToArray());
    }

    static readonly VoiceClips Voice = new([Noise(1)], [Noise(2)], [], 1, 1);

    static float[] Play(Breath breath, VoiceClips voice, int seconds = 30)
    {
        var sound = new float[seconds * VoiceClips.Rate];
        new BreathStream(voice, 3) { Now = breath }.Read(sound);
        return sound;
    }

    static float Loudness(float[] sound) => MathF.Sqrt(sound.Sum(s => s * s) / sound.Length);

    /// <summary>
    /// How often the sound starts again after a silence of a fiftieth of a second.
    /// </summary>
    static int Starts(float[] sound)
    {
        int starts = 0, quiet = VoiceClips.Rate;
        foreach (float sample in sound)
        {
            if (MathF.Abs(sample) < 0.004f) quiet++;
            else
            {
                if (quiet > VoiceClips.Rate / 50) starts++;
                quiet = 0;
            }
        }

        return starts;
    }

    [Fact]
    public void Calm_people_are_silent_and_each_cause_is_heard()
    {
        Assert.False(Breath.Of(new NeedsReading(100, 0, 20)).Heard);
        Assert.False(Breath.Of(new NeedsReading(null, null, null)).Heard);
        Assert.True(Breath.Of(new NeedsReading(100, 0, 0, Moods: new Vector3(0, 50, 0))).Effort > 0);
        Assert.True(Breath.Of(new NeedsReading(100, 80, 0)) is { Effort: > 0, Shiver: 0 });
        Assert.True(Breath.Of(new NeedsReading(100, -80, 0)) is { Effort: > 0, Shiver: > 0.5f });
        Assert.Equal(1, Breath.Of(new NeedsReading(100, 0, 100, Moods: new Vector3(0, 100, 0))).Effort);
    }

    [Fact]
    public void More_stress_or_anxiety_is_a_harder_breath()
    {
        var stress = Enumerable.Range(0, 7).Select(k => Breath.Of(new NeedsReading(100, 0, 40 + 10 * k)).Effort).ToArray();
        Assert.Equal(stress.Order(), stress);
        Assert.True(Breath.Of(new NeedsReading(100, 0, 60, Moods: new Vector3(0, 60, 0))).Effort > stress[2]);
    }

    [Fact]
    public void A_harder_breath_is_faster_and_louder()
    {
        float[] light = Play(new Breath(0.1f, 0), Voice), hard = Play(new Breath(1, 0), Voice);
        Assert.True(Loudness(hard) > 2 * Loudness(light), $"{Loudness(light)} {Loudness(hard)}");
        // With breathing in silent, each start is one breath.
        var outs = Voice with { In = [new float[VoiceClips.Rate]] };
        Assert.InRange(Starts(Play(new Breath(0.1f, 0), outs)), 8, 12);
        Assert.InRange(Starts(Play(new Breath(1, 0), outs)), 21, 27);
        Assert.InRange(hard.Max(MathF.Abs), 0.1f, 1);
    }

    [Fact]
    public void The_cold_adds_teeth_and_no_effort_adds_nothing()
    {
        Assert.Equal(0, Loudness(Play(new Breath(0, 0), Voice)));
        float[] some = Play(new Breath(0, 0.3f), Voice), much = Play(new Breath(0, 1), Voice);
        Assert.True(Starts(much) > 2 * Starts(some) && Starts(some) > 5, $"{Starts(some)} {Starts(much)}");
        Assert.True(Loudness(Play(new Breath(0, 1), Voice with { Rattle = Noise(4) })) > Loudness(much));
    }

    [Fact]
    public void Every_sample_is_sound()
    {
        foreach (float effort in new[] { 0, 0.5f, 1 })
            foreach (float shiver in new[] { 0, 0.5f, 1 })
                Assert.All(Play(new Breath(effort, shiver), Voice, 6).Chunk(4096), c => Assert.True(c.All(float.IsFinite) && c.Max(MathF.Abs) <= 1));
    }
}
