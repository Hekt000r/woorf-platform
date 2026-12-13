using Woorf.Engine.DataModel;
using Woorf.Engine.Events;
using GameDataModel = Woorf.Engine.DataModel.DataModel;

namespace Woorf.Engine.Audio;

internal sealed class SoundPlayback : IDisposable
{
    private readonly GameDataModel game;
    private readonly bool hasOutput;
    private readonly ScriptConnection added;
    private readonly ScriptConnection removing;
    private readonly Dictionary<Sound, Voice> sounds = [];

    internal SoundPlayback(GameDataModel game, bool hasOutput)
    {
        this.game = game;
        this.hasOutput = hasOutput && OperatingSystem.IsWindows();
        foreach (var sound in game.GetDescendants().OfType<Sound>()) sounds.Add(sound, new Voice());
        added = game.GetSignal("DescendantAdded").Connect(args =>
        {
            if (args[0] is Sound sound) sounds.TryAdd(sound, new Voice());
        });
        removing = game.GetSignal("DescendantRemoving").Connect(args =>
        {
            if (args[0] is Sound sound && sounds.Remove(sound, out var voice)) voice.StopOutput();
        });
    }

    internal double Advance(double now)
    {
        var deadline = double.PositiveInfinity;
        foreach (var (sound, voice) in sounds.ToArray())
        {
            if (sounds.ContainsKey(sound))
                deadline = Math.Min(deadline, Advance(sound, voice, now));
        }
        return double.IsFinite(deadline) ? deadline : -1;
    }

    private double Advance(Sound sound, Voice voice, double now)
    {
        if (!sound.Playing)
        {
            voice.StopOutput();
            voice.WasPlaying = false;
            return double.PositiveInfinity;
        }
        var shouldRestart = !voice.WasPlaying || voice.Revision != sound.PlaybackRevision;
        if (voice.Clip is null || voice.SoundId != sound.SoundId)
        {
            voice.SoundId = sound.SoundId;
            var root = Path.GetFullPath(Path.Combine(game.DataDirectory, "..", ".."));
            voice.Clip = WaveClip.Load(root, sound.SoundId);
            if (voice.Clip is null)
            {
                voice.StopOutput();
                sound.Stop();
                return double.PositiveInfinity;
            }
            sound.TimeLength = voice.Clip.Duration;
        }
        var clip = voice.Clip;
        if (!shouldRestart)
            sound.TimePosition += Math.Max(0, now - voice.LastTime) * voice.Speed;
        voice.LastTime = now;
        voice.WasPlaying = true;
        voice.Revision = sound.PlaybackRevision;
        if (sound.TimePosition >= clip.Duration)
        {
            if (!sound.Looped)
            {
                voice.StopOutput();
                sound.CompletePlayback();
                return sound.Playing ? now : double.PositiveInfinity;
            }
            sound.TimePosition %= clip.Duration;
            shouldRestart = true;
        }
        if (shouldRestart || voice.Speed != sound.PlaybackSpeed || voice.Volume != sound.Volume)
        {
            voice.StopOutput();
            if (hasOutput && sound.Volume > 0 && sound.PlaybackSpeed > 0)
                voice.Output = WindowsWave.Start(clip, sound.TimePosition, sound.PlaybackSpeed, sound.Volume);
        }
        voice.Speed = sound.PlaybackSpeed;
        voice.Volume = sound.Volume;
        return voice.Speed > 0 ? now + Math.Max(0.000001, (clip.Duration - sound.TimePosition) / voice.Speed)
            : double.PositiveInfinity;
    }

    public void Dispose()
    {
        added.Disconnect();
        removing.Disconnect();
        foreach (var voice in sounds.Values) voice.StopOutput();
        sounds.Clear();
    }

    private sealed class Voice
    {
        internal WaveClip? Clip;
        internal string? SoundId;
        internal int Revision;
        internal bool WasPlaying;
        internal double LastTime;
        internal double Speed;
        internal double Volume;
        internal WindowsWave? Output;

        internal void StopOutput()
        {
            Output?.Dispose();
            Output = null;
        }
    }
}
