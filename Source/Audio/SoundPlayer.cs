namespace Markwardt.PixelSidescroller;

/// <summary>Plays the effects asked of <see cref="ISounds"/> on a handful of voices.</summary>
internal sealed partial class SoundPlayer : Node
{
    private readonly Dictionary<Sound, AudioStream> streams = new();
    private readonly Dictionary<Sound, ulong> heard = new();
    private readonly List<AudioStreamPlayer> voices = [];
    private readonly int voiceCount = 10;
    private readonly float spread = 0.07f;
    private int next;

    /// <summary>Gets or sets where effects are asked for.</summary>
    [Inject]
    public ISounds? Sounds { get; set; }

    /// <summary>Gets or sets where the effects are read from.</summary>
    [Inject]
    public ISoundLibrary? Library { get; set; }

    /// <summary>Gets or sets how loud to play.</summary>
    [Inject]
    public ILoudness? Loudness { get; set; }

    /// <summary>Gets the players the effects sound on.</summary>
    public IReadOnlyList<AudioStreamPlayer> Voices => voices;

    /// <inheritdoc />
    public override async void _Ready()
    {
        for (int i = 0; i < voiceCount; i++)
        {
            voices.Add(this.Add(new AudioStreamPlayer()));
        }

        if (Sounds is not null)
        {
            Sounds.Played += OnPlayed;
        }

        if (Library is null)
        {
            return;
        }

        foreach (Sound sound in Enum.GetValues<Sound>())
        {
            AudioStream stream = await Library.Load(sound);
            if (!IsInstanceValid(this) || !IsInsideTree())
            {
                return;
            }

            streams[sound] = stream;
        }
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        if (Sounds is not null)
        {
            Sounds.Played -= OnPlayed;
        }
    }

    private void OnPlayed(Sound sound)
    {
        float level = Loudness?.Level ?? 1;
        ulong now = Engine.GetPhysicsFrames();

        // Several blows landing together are one noise, not a louder one.
        if (level <= 0 || !streams.TryGetValue(sound, out AudioStream? stream) || (heard.TryGetValue(sound, out ulong last) && now - last < 3))
        {
            return;
        }

        heard[sound] = now;

        // The next voice in turn, unless a quiet one is free, so that a long effect is the last to be cut off.
        AudioStreamPlayer voice = voices.FirstOrDefault(voice => !voice.Playing) ?? voices[next++ % voices.Count];
        voice.Stream = stream;
        voice.VolumeLinear = level;

        // Effects heard over and over are never quite the same twice.
        voice.PitchScale = sound is Sound.Swing or Sound.Hit or Sound.ArrowHit or Sound.Jump or Sound.Land or Sound.Talk or Sound.Dodge or Sound.Coin
            ? 1 + (float)GD.RandRange(-spread, spread)
            : 1;
        voice.Play();
    }
}
