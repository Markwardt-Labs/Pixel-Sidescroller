namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the effects' files and how they are played.</summary>
internal sealed class SoundPlayerTests(Node testScene) : TestClass(testScene)
{
    private readonly List<AudioStreamWav> streams = [];
    private Sounds sounds = null!;
    private SoundPlayer player = null!;
    private float level;

    /// <summary>Adds a player with made-up effects.</summary>
    [Setup]
    public async Task Add()
    {
        level = 0.5f;
        streams.Clear();
        streams.AddRange(Enum.GetValues<Sound>().Select(_ => new AudioStreamWav { Data = new byte[4410], Format = AudioStreamWav.FormatEnum.Format16Bits }));
        sounds = new Sounds();
        Mock<ISoundLibrary> library = new Mock<ISoundLibrary>();
        library.Setup(l => l.Load(The<Sound>.IsAnyValue, The<CancellationToken>.IsAnyValue))
            .Returns<Sound, CancellationToken>((sound, _) => Task.FromResult<AudioStream>(streams[(int)sound]));
        Mock<ILoudness> loudness = new Mock<ILoudness>();
        loudness.Setup(l => l.Level).Returns(() => level);
        player = new SoundPlayer { Sounds = sounds, Library = library.Object, Loudness = loudness.Object };
        TestScene.AddChild(player);
        await TestScene.ToSignal(TestScene.GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    /// <summary>Removes the player.</summary>
    [Cleanup]
    public void Remove() => player.Free();

    /// <summary>An effect asked for is played at the chosen volume.</summary>
    [Test]
    public void PlaysAtTheChosenVolume()
    {
        sounds.Play(Sound.Parry);

        AudioStreamPlayer voice = player.Voices.Single(voice => voice.Stream is not null);
        voice.Stream.ShouldBeSameAs(streams[(int)Sound.Parry]);
        voice.VolumeLinear.ShouldBe(0.5f, 0.001);
        voice.PitchScale.ShouldBe(1);
    }

    /// <summary>The same effect asked for twice at once is heard once, but different ones both are.</summary>
    [Test]
    public void DoesNotStackTheSameEffect()
    {
        sounds.Play(Sound.Hit);
        sounds.Play(Sound.Hit);
        player.Voices.Count(voice => voice.Stream is not null).ShouldBe(1);

        sounds.Play(Sound.Block);

        player.Voices.Count(voice => voice.Stream is not null).ShouldBe(2);
    }

    /// <summary>Many effects at once share the voices there are.</summary>
    [Test]
    public void ReusesVoices()
    {
        foreach (Sound sound in Enum.GetValues<Sound>())
        {
            sounds.Play(sound);
        }

        player.Voices.Count.ShouldBe(10);
        player.Voices.ShouldAllBe(voice => voice.Stream != null);
    }

    /// <summary>With the sound off nothing is played.</summary>
    [Test]
    public void StaysSilentWhenOff()
    {
        level = 0;

        sounds.Play(Sound.Hit);

        player.Voices.ShouldAllBe(voice => voice.Stream == null);
    }

    /// <summary>Every effect has a key and a file, and the library reads it by that key.</summary>
    [Test]
    public async Task HasAFileForEveryEffect()
    {
        Dictionary<string, string> keys = typeof(SoundKeys).GetFields(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
            .ToDictionary(field => field.Name, field => (string)field.GetRawConstantValue()!);
        keys.Keys.Order().ShouldBe(Enum.GetNames<Sound>().Order());
        ServiceCollection services = new();
        foreach (Sound sound in Enum.GetValues<Sound>())
        {
            AudioStream stream = GD.Load<AudioStream>($"res://Assets/Sounds/{sound}.wav");
            stream.GetLength().ShouldBeInRange(0.01, 2, sound.ToString());
            Mock<IAsset<AudioStream>> asset = new Mock<IAsset<AudioStream>>();
            asset.Setup(a => a.Load()).Returns(Task.FromResult(stream));
            services.AddKeyedSingleton(keys[sound.ToString()], asset.Object);
        }

        await using ServiceProvider provider = services.BuildServiceProvider();
        SoundLibrary library = new(provider);

        foreach (Sound sound in Enum.GetValues<Sound>())
        {
            (await library.Load(sound)).ResourcePath.ShouldEndWith($"{sound}.wav");
        }
    }
}
