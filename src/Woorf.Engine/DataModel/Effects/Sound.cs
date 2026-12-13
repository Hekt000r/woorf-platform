using Woorf.Engine.Events;

namespace Woorf.Engine.DataModel;

/// <summary>Playback state observed by the session's audio service.</summary>
public sealed class Sound : Instance
{
    private string soundId = "";
    private double volume = 0.5, playbackSpeed = 1;
    private bool isLooped, isPlaying, isPaused, shouldPlayOnRemove;

    internal Sound() : base("Sound") => GetSignal("Destroying").Connect(_ => Ended.Close());

    /// <summary>Fires after natural completion resets playback.</summary>
    public ScriptSignal Ended { get; } = new();

    /// <summary>Clip identifier. Changing it invalidates duration and playback position.</summary>
    public string SoundId
    {
        get => soundId;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (soundId == value) return;
            soundId = value;
            TimeLength = TimePosition = 0;
            PlaybackRevision++;
            FirePropertyChanged(nameof(SoundId));
        }
    }

    /// <summary>Playback gain in the supported zero to ten range.</summary>
    public double Volume
    {
        get => volume;
        set => SetNumber(ref volume, value, 0, 10, nameof(Volume));
    }

    /// <summary>Rate multiplier relative to the original clip.</summary>
    public double PlaybackSpeed
    {
        get => playbackSpeed;
        set => SetNumber(ref playbackSpeed, value, 0, 100, nameof(PlaybackSpeed));
    }

    /// <summary>Whether playback repeats at the end of the clip.</summary>
    public bool Looped { get => isLooped; set => SetFlag(ref isLooped, value, nameof(Looped)); }
    /// <summary>Requests playback when removed from the hierarchy.</summary>
    public bool PlayOnRemove { get => shouldPlayOnRemove; set => SetFlag(ref shouldPlayOnRemove, value, nameof(PlayOnRemove)); }
    /// <summary>Whether playback is currently requested.</summary>
    public bool Playing { get => isPlaying; private set => SetFlag(ref isPlaying, value, nameof(Playing)); }

    /// <summary>Loaded clip duration in seconds, initially zero.</summary>
    public double TimeLength { get; internal set; }
    /// <summary>Current offset into the clip in seconds.</summary>
    public double TimePosition { get; internal set; }
    internal int PlaybackRevision { get; private set; }

    /// <summary>Restarts playback at the beginning, even when already playing.</summary>
    public void Play()
    {
        TimePosition = 0;
        PlaybackRevision++;
        isPaused = false;
        Playing = true;
    }

    /// <summary>Clears playback and resets position without firing Ended.</summary>
    public void Stop()
    {
        TimePosition = 0;
        PlaybackRevision++;
        isPaused = false;
        Playing = false;
    }

    /// <summary>Suspends active playback while retaining the current position.</summary>
    public void Pause()
    {
        if (!Playing) return;
        isPaused = true;
        Playing = false;
    }

    /// <summary>Continues a paused clip and ignores stopped clips.</summary>
    public void Resume()
    {
        if (!isPaused) return;
        isPaused = false;
        Playing = true;
    }

    internal void CompletePlayback()
    {
        Stop();
        Ended.Fire();
    }

    /// <inheritdoc/>
    protected override bool HasProperty(string property) => property is nameof(SoundId) or nameof(Volume) or nameof(PlaybackSpeed)
        or nameof(Looped) or nameof(PlayOnRemove) or nameof(Playing) or nameof(Ended)
        or nameof(TimeLength) or nameof(TimePosition) || base.HasProperty(property);

    /// <inheritdoc/>
    protected override void CopyPropertiesTo(Instance clone)
    {
        var sound = (Sound)clone;
        sound.soundId = soundId;
        sound.volume = volume;
        sound.playbackSpeed = playbackSpeed;
        sound.isLooped = isLooped;
        sound.shouldPlayOnRemove = shouldPlayOnRemove;
    }

    private void SetNumber(ref double field, double value, double minimum, double maximum, string property)
    {
        if (!double.IsFinite(value)) throw new ArgumentException("Expected finite sound value.");
        var next = Math.Clamp(value, minimum, maximum);
        if (field == next) return;
        field = next;
        FirePropertyChanged(property);
    }

    private void SetFlag(ref bool field, bool value, string property)
    {
        if (field == value) return;
        field = value;
        FirePropertyChanged(property);
    }
}
