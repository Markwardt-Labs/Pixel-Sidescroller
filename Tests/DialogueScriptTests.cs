namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the game's real dialogue file.</summary>
internal sealed class DialogueScriptTests(Node testScene) : TestClass(testScene)
{
    private DialogueScript script = null!;

    /// <summary>Loads the file through the library.</summary>
    [Setup]
    public async Task Load()
    {
        Mock<IAsset<Json>> asset = new Mock<IAsset<Json>>();
        asset.Setup(a => a.Load()).Returns(Task.FromResult(GD.Load<Json>("res://Assets/Dialogue/Dialogue.json")));
        script = await new DialogueLibrary(asset.Object).Load();
    }

    /// <summary>Every link leads somewhere, every part can be reached and every part can lead to the end.</summary>
    [Test]
    public void HasNoBrokenOrEndlessPaths()
    {
        foreach ((string id, DialogueSpeaker speaker) in script.Characters)
        {
            IEnumerable<string?> links = speaker.Nodes.Values.SelectMany(Next).Append(speaker.Start).Append(speaker.Again);
            links.Where(link => link is not null).ShouldAllBe(link => speaker.Nodes.ContainsKey(link!), id);

            HashSet<string> reached = [speaker.Start];
            if (speaker.Again is not null)
            {
                reached.Add(speaker.Again);
            }

            Queue<string> open = new(reached);
            while (open.TryDequeue(out string? name))
            {
                foreach (string? link in Next(speaker.Nodes[name]))
                {
                    if (link is not null && reached.Add(link))
                    {
                        open.Enqueue(link);
                    }
                }
            }

            reached.Count.ShouldBe(speaker.Nodes.Count, $"{id} has parts that are never reached");

            HashSet<string> ending = [];
            while (speaker.Nodes.Where(pair => !ending.Contains(pair.Key) && Next(pair.Value).Any(link => link is null || ending.Contains(link))).Select(pair => pair.Key).ToList() is { Count: > 0 } found)
            {
                ending.UnionWith(found);
            }

            ending.Count.ShouldBe(speaker.Nodes.Count, $"{id} has parts that cannot end");
        }
    }

    /// <summary>Lines and replies fit the conversation panel.</summary>
    [Test]
    public void FitsThePanel()
    {
        Font font = ThemeDB.FallbackFont;
        float twoLines = font.GetHeight(10) * 2;
        foreach ((string id, DialogueSpeaker speaker) in script.Characters)
        {
            foreach (DialogueNode node in speaker.Nodes.Values)
            {
                node.Lines.ShouldNotBeEmpty(id);
                node.Choices.Count.ShouldBeLessThanOrEqualTo(4, id);
                foreach (string line in node.Lines)
                {
                    font.GetMultilineStringSize(line, HorizontalAlignment.Left, 600, 10).Y.ShouldBeLessThanOrEqualTo(twoLines, line);
                }

                foreach (DialogueChoice choice in node.Choices)
                {
                    font.GetStringSize($"> {choice.Text}", HorizontalAlignment.Left, -1, 10).X.ShouldBeLessThan(592, choice.Text);
                }
            }
        }
    }

    /// <summary>Everyone placed in a scene with a name has something to say, and nothing written goes unused.</summary>
    [Test]
    public void MatchesTheCharactersInTheScenes()
    {
        List<string> placed = [];
        foreach (string name in new[] { "Level", "Cottage", "Tavern", "Cave", "Wilds", "Barrow", "Frostfell", "Mirefen", "Pit", "Spire" })
        {
            Level level = GD.Load<PackedScene>($"res://Scenes/{name}.tscn").Instantiate<Level>();
            placed.AddRange((level.GetNodeOrNull("Npcs")?.GetChildren() ?? []).Cast<Npc>().Select(npc => npc.Character).Where(character => character.Length > 0));
            level.Free();
        }

        placed.Order().ShouldBe(script.Characters.Keys.Order());
    }

    /// <summary>A file missing something required is refused.</summary>
    [Test]
    public async Task RefusesAnIncompleteFile()
    {
        Mock<IAsset<Json>> asset = new Mock<IAsset<Json>>();
        Json broken = new() { Data = Json.ParseString("{\"characters\":{\"a\":{\"name\":\"A\"}}}") };
        asset.Setup(a => a.Load()).Returns(Task.FromResult(broken));

        await Should.ThrowAsync<System.Text.Json.JsonException>(() => new DialogueLibrary(asset.Object).Load());
    }

    private IEnumerable<string?> Next(DialogueNode node)
        => node.Choices.Count > 0 ? node.Choices.Select(choice => choice.Goto) : [node.Goto];
}
