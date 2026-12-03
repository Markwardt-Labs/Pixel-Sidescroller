namespace Markwardt.PixelSidescroller;

/// <summary>Plays the piece asked of <see cref="ISoundtrack"/>, fading from one to the next.</summary>
internal sealed partial class MusicPlayer : Node
{
    private readonly Dictionary<MusicTrack, AudioStream> streams = new();
    private readonly List<AudioStreamPlayer> decks = [];
    private readonly float[] shares = new float[2];
    private readonly float fadeSeconds = 1.2f;

    // Leaves the effects room to be heard over it.
    private readonly float gain = 0.6f;
    private int front;

    /// <summary>Gets or sets where the music wanted is asked for.</summary>
    [Inject]
    public ISoundtrack? Soundtrack { get; set; }

    /// <summary>Gets or sets where the music is read from.</summary>
    [Inject]
    public IMusicLibrary? Library { get; set; }

    /// <summary>Gets or sets how loud to play.</summary>
    [Inject]
    public ILoudness? Loudness { get; set; }

    /// <summary>Gets the piece now fading in or playing, or null in silence.</summary>
    public MusicTrack? Playing { get; private set; }

    /// <summary>Gets the two players that hand the music over to each other.</summary>
    public IReadOnlyList<AudioStreamPlayer> Decks => decks;

    /// <inheritdoc />
    public override async void _Ready()
    {
        for (int i = 0; i < shares.Length; i++)
        {
            decks.Add(this.Add(new AudioStreamPlayer { VolumeLinear = 0 }));
        }

        if (Library is null)
        {
            return;
        }

        foreach (MusicTrack track in Enum.GetValues<MusicTrack>())
        {
            AudioStream stream = await Library.Load(track);
            if (!IsInstanceValid(this) || !IsInsideTree())
            {
                return;
            }

            streams[track] = stream;
        }
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        MusicTrack? wanted = Soundtrack?.Track;
        if (wanted != Playing && (wanted is null || streams.ContainsKey(wanted.Value)))
        {
            Playing = wanted;
            front = 1 - front;
            shares[front] = 0;
            decks[front].Stop();
            decks[front].Stream = wanted is MusicTrack next ? streams[next] : null;
        }

        float level = (Loudness?.Music ?? 1) * gain;
        for (int i = 0; i < decks.Count; i++)
        {
            AudioStreamPlayer deck = decks[i];
            shares[i] = Mathf.MoveToward(shares[i], i == front ? 1 : 0, (float)delta / fadeSeconds);
            deck.VolumeLinear = shares[i] * level;
            if (i == front && deck.Stream is not null && !deck.Playing)
            {
                deck.Play();
            }
            else if (i != front && shares[i] <= 0 && deck.Playing)
            {
                deck.Stop();
            }
        }
    }
}
