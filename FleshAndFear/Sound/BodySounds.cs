using System.Numerics;
using FleshAndFear.Show;
using Meitou.Content;
using Meitou.Data.Characters;
using Meitou.Game.Audio;
using Meitou.Modding;
using Meitou.Simulation;

namespace FleshAndFear.Sound;

/// <summary>
/// Lets the people nearest to the camera be heard breathing and shivering, each in the voice the game gives its race and sex. It reads the view the
/// icons read, so a joined player hears it too. Display only.
/// </summary>
public sealed class BodySounds(ModContext context, FleshAndFearSettings settings)
{
    /// <summary>
    /// How many are heard at once, how far, in units, and the height of a mouth.
    /// </summary>
    const int Most = 4;

    /// <inheritdoc cref="Most"/>
    const float Reach = 300, Mouth = 16;

    /// <summary>
    /// How much nearer someone else must be to take a voice, so two at the same distance do not swap it.
    /// </summary>
    const float Keeps = 0.7f;

    /// <summary>
    /// Everyone heard now.
    /// </summary>
    readonly Dictionary<CharacterId, (ModStream Playing, BreathStream Breath)> _heard = [];

    /// <summary>
    /// The voices, read beside the game; and the name of each look's.
    /// </summary>
    readonly Task<IReadOnlyDictionary<string, VoiceClips>> _voices = Task.Run(() => Voices(context));

    readonly System.Runtime.CompilerServices.ConditionalWeakTable<CharacterAppearance, string> _names = [];

    int _world = -1;

    static IReadOnlyDictionary<string, VoiceClips> Voices(ModContext context)
    {
        try
        {
            return GameInstall.Locate() is { } install ? VoiceClips.Load(install) : new Dictionary<string, VoiceClips>();
        }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            context.LogError($"no breathing sounds: {e.Message}");
            return new Dictionary<string, VoiceClips>();
        }
    }

    /// <summary>
    /// Once a frame.
    /// </summary>
    public void Frame(ModFrame frame)
    {
        if (!_voices.IsCompletedSuccessfully || _voices.Result.Count == 0) return;

        if (_world != frame.WorldNumber) Hush();
        _world = frame.WorldNumber;
        if (settings.BodySounds <= 0 || frame.Paused || frame.TitleOpen || frame.Snapshot.Extra<NeedsView>() is not { } view)
        {
            Hush();
            return;
        }

        var near = new List<(float Distance, CharacterSnapshot Who, Breath Breath)>();
        foreach (var who in frame.Snapshot.Characters)
        {
            if (who.Dormant || who.Down || !view.Readings.TryGetValue(who.Id, out var reading) || Breath.Of(reading) is not { Heard: true } breath) continue;

            float distance = context.Streams.HeardDistanceSquared(who.Position);
            if (distance < Reach * Reach) near.Add((_heard.ContainsKey(who.Id) ? distance * Keeps : distance, who, breath));
        }

        var chosen = near.OrderBy(n => n.Distance).Take(Most).ToList();
        foreach (var id in _heard.Keys.Where(id => chosen.All(c => c.Who.Id != id)).ToArray()) Hush(id);
        foreach (var (_, who, breath) in chosen) Hear(who, breath);
    }

    /// <summary>
    /// Lets <paramref name="who"/> be heard, where it is now.
    /// </summary>
    void Hear(CharacterSnapshot who, Breath breath)
    {
        var mouth = who.Position + Vector3.UnitY * Mouth * who.Scale;
        if (_heard.TryGetValue(who.Id, out var heard) && heard.Playing.Alive)
        {
            heard.Breath.Now = breath;
            context.Streams.Move(heard.Playing, mouth);
            return;
        }

        if (who.Appearance is not { } look || !_voices.Result.TryGetValue(_names.GetValue(look, l => CharacterSoundProfile.From(l).Voice), out var voice)) return;

        var stream = new BreathStream(voice, who.Id.GetHashCode()) { Now = breath };
        float volume = 20 * MathF.Log10(settings.BodySounds / 100f);
        if (context.Streams.Play(stream, VoiceClips.Rate, mouth, volume, Reach) is { } playing) _heard[who.Id] = (playing, stream);
    }

    void Hush()
    {
        foreach (var id in _heard.Keys.ToArray()) Hush(id);
    }

    void Hush(CharacterId id)
    {
        if (_heard.Remove(id, out var heard)) context.Streams.Stop(heard.Playing);
    }
}
