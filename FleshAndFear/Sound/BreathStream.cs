using Meitou.Game.Audio;

namespace FleshAndFear.Sound;

/// <summary>
/// One person's breath, made as it plays from its voice's pieces: in, out and a rest, faster and louder with <see cref="Breath.Effort"/>, never twice
/// alike. The cold makes it tremble and the teeth chatter; Hive people rattle instead.
/// </summary>
public sealed class BreathStream(VoiceClips voice, int seed) : ISampleStream
{
    /// <summary>
    /// Breaths a minute, barely heard and at the worst.
    /// </summary>
    public const float Slowest = 17, Fastest = 48;

    /// <summary>
    /// The parts of a breath spent in and out; the rest is silence, and each breath differs from the last by up to <see cref="Uneven"/>.
    /// </summary>
    const float InPart = 0.4f, OutPart = 0.46f, Uneven = 0.13f;

    /// <summary>
    /// The loudness, barely heard and at the worst.
    /// </summary>
    const float Quiet = 0.3f, Loud = 1;

    /// <summary>
    /// The tremble of the breath and the chatter of the teeth, in hertz.
    /// </summary>
    const float Tremble = 8.5f, Chatter = 10.5f;

    /// <summary>
    /// The ring of a tooth on another, in hertz, and how long it lasts, in seconds.
    /// </summary>
    const float ToothLow = 1150, ToothMid = 2650, ToothHigh = 4300, ToothRings = 0.0035f;

    readonly Random _dice = new(seed);

    /// <summary>
    /// What the host asks for, read as each breath begins.
    /// </summary>
    volatile float _effort, _shiver;

    // The breath now: its piece, the place in it, the samples it lasts and has played, its gain; and what short pieces left of its time.
    float[] _piece = [];
    float _pitch = 1, _gain, _at;
    int _part = 2, _length, _played, _waits;

    // The shiver: smoothed, the tremble's phase, the samples of chatter (or, below 0, of quiet) left, those to the next tooth, the tooth ringing.
    float _shivering, _phase, _tooth;
    int _bout, _next, _rung = VoiceClips.Rate, _rattle;

    /// <summary>
    /// How the person sounds from its next breath on; any thread.
    /// </summary>
    public Breath Now
    {
        get => new(_effort, _shiver);
        set => (_effort, _shiver) = (value.Effort, value.Shiver);
    }

    public void Read(Span<float> buffer)
    {
        for (int k = 0; k < buffer.Length; k++)
        {
            _shivering += (_shiver - _shivering) / VoiceClips.Rate;
            buffer[k] = Breathe() + Shake();
        }
    }

    /// <summary>
    /// The breath's next sample.
    /// </summary>
    float Breathe()
    {
        if (_played >= _length) Turn();
        float done = (float)_played++ / _length;
        int at = (int)_at;
        if (at + 1 >= _piece.Length) return 0;

        float sample = _piece[at] + (_piece[at + 1] - _piece[at]) * (_at - at);
        _at += _pitch;
        // In swells to its end; out starts at once and dies away.
        float rise = _part == 0 ? 0.35f : 0.12f, fall = _part == 0 ? 0.2f : 0.55f;
        float shape = MathF.Min(1, MathF.Min(done / rise, (1 - done) / fall));
        _phase = (_phase + Tremble * (1 + 0.25f * MathF.Sin(_at * 0.0003f)) / VoiceClips.Rate) % 1;
        float tremble = 1 - 0.75f * MathF.Min(1, 1.5f * _shivering) * (0.5f + 0.5f * MathF.Sin(MathF.Tau * _phase));
        return sample * _gain * shape * tremble;
    }

    /// <summary>
    /// Goes on to the next part of the breath: in, out, rest.
    /// </summary>
    void Turn()
    {
        _part = (_part + 1) % 3;
        float effort = _effort, cycle = 60 / (float.Lerp(Slowest, Fastest, effort) * voice.Pace) * Vary(Uneven);
        _played = 0;
        _at = 0;
        if (_part == 2)
        {
            (_piece, _length) = ([], (int)(cycle * (1 - InPart - OutPart) * VoiceClips.Rate) + _waits);
            _waits = 0;
            return;
        }

        var pieces = _part == 0 ? voice.In : voice.Out;
        _piece = pieces[_dice.Next(pieces.Length)];
        _pitch = (_part == 0 ? voice.InPitch : 1) * Vary(0.05f) * (1 + 0.08f * effort);
        // A slow breath is as long as its recording, and the rest of its time is quiet; a fast one is cut short, from a chance place near the start.
        int wanted = (int)(cycle * (_part == 0 ? InPart : OutPart) * VoiceClips.Rate), whole = (int)(_piece.Length / _pitch);
        if (whole > wanted && _part == 0) _at = _dice.NextSingle() * 0.5f * (whole - wanted) * _pitch;
        if (whole < wanted) _pitch *= MathF.Max((float)whole / wanted, 0.85f);
        _length = Math.Min(wanted, (int)((_piece.Length - 1 - _at) / _pitch));
        _gain = effort <= 0 ? 0 : float.Lerp(Quiet, Loud, effort) * Vary(0.15f) * (_part == 0 ? 0.75f : 1);
        _waits += wanted - _length;
    }

    /// <summary>
    /// The shiver's next sample: bouts of teeth, or of the Hive's rattle, longer and closer together the colder it is.
    /// </summary>
    float Shake()
    {
        if (_shivering < 0.02f) return 0;

        if (_bout == 0) _bout = (int)(VoiceClips.Rate * float.Lerp(0.35f, 1.6f, _shivering) * Vary(0.4f));
        else if (_bout == 1) _bout = -(int)(VoiceClips.Rate * float.Lerp(2.6f, 0.5f, _shivering) * Vary(0.4f));
        _bout += _bout > 0 ? -1 : 1;
        float loud = 0.25f + 0.55f * _shivering;
        if (voice.Rattle.Length > 0)
        {
            if (_bout <= 0) return 0;

            _rattle = (_rattle + 1) % voice.Rattle.Length;
            return voice.Rattle[_rattle] * loud * MathF.Min(1, _bout / (0.05f * VoiceClips.Rate));
        }

        if (_bout > 0 && --_next <= 0)
        {
            (_rung, _tooth) = (0, loud * (0.55f + 0.45f * _dice.NextSingle()));
            _next = (int)(VoiceClips.Rate / Chatter * Vary(0.22f));
        }

        float time = _rung++ / (float)VoiceClips.Rate;
        if (time > 8 * ToothRings) return 0;

        float ring = MathF.Tau * time * voice.InPitch;
        return 0.3f * _tooth * MathF.Exp(-time / ToothRings) * (1 - MathF.Exp(-time / 0.0002f))
            * (0.5f * MathF.Sin(ring * ToothLow) + MathF.Sin(ring * ToothMid) + 0.6f * MathF.Sin(ring * ToothHigh) + 0.35f * (2 * _dice.NextSingle() - 1));
    }

    /// <summary>
    /// 1, give or take <paramref name="share"/>.
    /// </summary>
    float Vary(float share) => 1 + share * (2 * _dice.NextSingle() - 1);
}
