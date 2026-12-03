namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the music's files and how one piece gives way to another.</summary>
internal sealed class MusicPlayerTests(Node testScene) : TestClass(testScene)
{
    private readonly List<AudioStreamWav> streams = [];
    private Soundtrack soundtrack = null!;
    private MusicPlayer player = null!;
    private float level;

    /// <summary>Adds a player with made-up music.</summary>
    [Setup]
    public async Task Add()
    {
        level = 0.5f;
        streams.Clear();
        streams.AddRange(Enum.GetValues<MusicTrack>().Select(_ => new AudioStreamWav { Data = new byte[44100], Format = AudioStreamWav.FormatEnum.Format16Bits }));
        soundtrack = new Soundtrack();
        Mock<IMusicLibrary> library = new Mock<IMusicLibrary>();
        library.Setup(l => l.Load(The<MusicTrack>.IsAnyValue, The<CancellationToken>.IsAnyValue))
            .Returns<MusicTrack, CancellationToken>((track, _) => Task.FromResult<AudioStream>(streams[(int)track]));
        Mock<ILoudness> loudness = new Mock<ILoudness>();
        loudness.Setup(l => l.Music).Returns(() => level);
        player = new MusicPlayer { Soundtrack = soundtrack, Library = library.Object, Loudness = loudness.Object };
        TestScene.AddChild(player);
        player.SetProcess(false);
        await TestScene.ToSignal(TestScene.GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    /// <summary>Removes the player.</summary>
    [Cleanup]
    public void Remove() => player.Free();

    /// <summary>A piece asked for fades in to the chosen volume.</summary>
    [Test]
    public void FadesIn()
    {
        player._Process(0.1);
        player.Playing.ShouldBeNull();
        soundtrack.Track = MusicTrack.Village;

        player._Process(0.6);
        AudioStreamPlayer deck = player.Decks.Single(deck => deck.Stream is not null);
        deck.Stream.ShouldBeSameAs(streams[(int)MusicTrack.Village]);
        deck.Playing.ShouldBeTrue();
        deck.VolumeLinear.ShouldBe(0.15f, 0.001);

        player._Process(5);

        deck.VolumeLinear.ShouldBe(0.3f, 0.001);
    }

    /// <summary>One piece gives way to the next over a moment, and silence stops both.</summary>
    [Test]
    public void CrossesFromOnePieceToTheNext()
    {
        soundtrack.Track = MusicTrack.Wilds;
        player._Process(5);
        AudioStreamPlayer first = player.Decks.Single(deck => deck.Playing);

        soundtrack.Track = MusicTrack.Boss;
        player._Process(0.3);
        player.Decks.ShouldAllBe(deck => deck.Playing);
        first.VolumeLinear.ShouldBe(0.225f, 0.001);
        player._Process(5);

        first.Playing.ShouldBeFalse();
        player.Decks.Single(deck => deck.Playing).Stream.ShouldBeSameAs(streams[(int)MusicTrack.Boss]);
        soundtrack.Track = null;
        player._Process(5);
        player.Decks.ShouldAllBe(deck => !deck.Playing);
    }

    /// <summary>The volume follows the setting at once.</summary>
    [Test]
    public void FollowsTheVolume()
    {
        soundtrack.Track = MusicTrack.Cave;
        player._Process(5);
        level = 0;

        player._Process(0.1);

        player.Decks.ShouldAllBe(deck => deck.VolumeLinear == 0);
    }

    /// <summary>Every piece has a key and a looping file, and the library reads it by that key.</summary>
    [Test]
    public async Task HasALoopForEveryPiece()
    {
        Dictionary<string, string> keys = typeof(MusicKeys).GetFields(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
            .ToDictionary(field => field.Name, field => (string)field.GetRawConstantValue()!);
        keys.Keys.Order().ShouldBe(Enum.GetNames<MusicTrack>().Select(name => $"{name}Music").Order());
        ServiceCollection services = new();
        foreach (MusicTrack track in Enum.GetValues<MusicTrack>())
        {
            AudioStreamWav stream = GD.Load<AudioStreamWav>($"res://Assets/Music/{track}.wav");
            stream.LoopMode.ShouldBe(AudioStreamWav.LoopModeEnum.Forward, track.ToString());
            stream.GetLength().ShouldBeInRange(10, 40, track.ToString());
            Mock<IAsset<AudioStream>> asset = new Mock<IAsset<AudioStream>>();
            asset.Setup(a => a.Load()).Returns(Task.FromResult<AudioStream>(stream));
            services.AddKeyedSingleton(keys[$"{track}Music"], asset.Object);
        }

        await using ServiceProvider provider = services.BuildServiceProvider();
        MusicLibrary library = new(provider);

        foreach (MusicTrack track in Enum.GetValues<MusicTrack>())
        {
            (await library.Load(track)).ResourcePath.ShouldEndWith($"{track}.wav");
        }
    }
}
