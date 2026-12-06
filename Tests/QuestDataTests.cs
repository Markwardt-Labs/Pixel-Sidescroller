namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the game's real quest file against the rest of the game.</summary>
internal sealed class QuestDataTests(Node testScene) : TestClass(testScene)
{
    private readonly string[] scenes = ["Level", "Cottage", "Tavern", "Cave", "Wilds", "Barrow", "Frostfell", "Mirefen", "Pit", "Spire", "Ashlands", "Workings", "Garrison", "Exchange", "Kiln", "Orrery", "Belfry", "Icefall", "Coast", "Glasslands", "Longhouse", "Lighthouse", "Glassworks"];
    private readonly List<string> characters = [];
    private readonly HashSet<string> gatherable = [];
    private int chambers;
    private QuestList list = null!;
    private CraftingBook book = null!;

    /// <summary>Loads the quests, and notes who and what the scenes hold.</summary>
    [Setup]
    public async Task Load()
    {
        Mock<IAsset<Json>> asset = new Mock<IAsset<Json>>();
        asset.Setup(a => a.Load()).Returns(Task.FromResult(GD.Load<Json>("res://Assets/Quests/Quests.json")));
        list = await new QuestLibrary(asset.Object).Load();
        book = await Books.Load();
        characters.Clear();
        gatherable.Clear();
        foreach (string name in scenes)
        {
            Level level = GD.Load<PackedScene>($"res://Scenes/{name}.tscn").Instantiate<Level>();
            characters.AddRange(level.Npcs.Select(npc => npc.Character));
            chambers = Math.Max(chambers, level.Chambers);
            gatherable.UnionWith(level.Gatherables.Select(plant => plant.Item));
            gatherable.UnionWith(level.Urns.Where(urn => urn.Amount > 0).Select(urn => urn.Item));
            level.Free();
        }
    }

    /// <summary>Quests are told apart, asked by people who exist and can all be unlocked.</summary>
    [Test]
    public void CanAllBeReached()
    {
        list.Quests.ShouldNotBeEmpty();
        list.Quests.Select(quest => quest.Id).ShouldBeUnique();
        foreach (Quest quest in list.Quests)
        {
            characters.ShouldContain(quest.Giver, quest.Id);
            characters.ShouldContain(quest.ReportsTo, quest.Id);
        }

        HashSet<string> open = [];
        while (list.Quests.Where(quest => !open.Contains(quest.Id) && (quest.After is null || open.Contains(quest.After))).ToList() is { Count: > 0 } found)
        {
            open.UnionWith(found.Select(quest => quest.Id));
        }

        open.Count.ShouldBe(list.Quests.Count);
    }

    /// <summary>Everything asked for can be had in the world.</summary>
    [Test]
    public void AsksOnlyForWhatCanBeHad()
    {
        HashSet<string> had = [.. gatherable, .. book.Drops.Values.SelectMany(drops => drops.Keys), .. Catches.All(), .. Hauls.All(), Champions.Trophy];
        foreach (Quest quest in list.Quests)
        {
            quest.Objective.Count.ShouldBeGreaterThan(0, quest.Id);
            switch (quest.Objective.Kind)
            {
                case ObjectiveKind.Collect:
                    had.ShouldContain(quest.Objective.Target, quest.Id);
                    break;
                case ObjectiveKind.Defeat:
                    Enum.TryParse(quest.Objective.Target, out EnemyKind _).ShouldBeTrue(quest.Id);
                    break;
                case ObjectiveKind.Delve:
                    quest.Objective.Count.ShouldBeLessThanOrEqualTo(chambers, quest.Id);
                    break;
                case ObjectiveKind.Flag:
                    quest.Objective.Target.Split(',').Length.ShouldBeGreaterThanOrEqualTo(quest.Objective.Count, quest.Id);
                    break;
                case ObjectiveKind.Arrive:
                    Enum.TryParse(quest.Objective.Target, out Location _).ShouldBeTrue(quest.Id);
                    break;
                default:
                    quest.Receiver.ShouldNotBeNull(quest.Id);
                    break;
            }
        }
    }

    /// <summary>Every reward is something in the item book.</summary>
    [Test]
    public void RewardsOnlyWhatExists()
    {
        QuestLog log = new(new Satchel(), new Workshop(new Satchel(), new Buffs()) { Book = book });
        foreach (Quest quest in list.Quests)
        {
            quest.Reward.Items.Keys.ShouldAllBe(item => book.Items.ContainsKey(item), quest.Id);
            quest.Reward.Upgrades.ShouldAllBe(id => book.Upgrades.Any(upgrade => upgrade.Id == id), quest.Id);
            if (quest.Reward.Recipe is string recipe)
            {
                book.Brews.ShouldContain(brew => brew.Result == recipe, quest.Id);
            }

            log.Describe(quest).ShouldNotBeEmpty(quest.Id);
        }
    }

    /// <summary>What is said fits the conversation panel.</summary>
    [Test]
    public void FitsThePanel()
    {
        Font font = ThemeDB.FallbackFont;
        float twoLines = font.GetHeight(10) * 2;
        foreach (Quest quest in list.Quests)
        {
            foreach (IReadOnlyList<string> lines in new[] { quest.Offer, quest.Accepted, quest.Waiting, quest.Thanks })
            {
                lines.ShouldNotBeEmpty(quest.Id);
                lines.ShouldAllBe(line => font.GetMultilineStringSize(line, HorizontalAlignment.Left, 600, 10, -1, TextServer.LineBreakFlag.Mandatory | TextServer.LineBreakFlag.WordBound).Y <= twoLines, quest.Id);
            }

            font.GetStringSize($"> {quest.Accept}", HorizontalAlignment.Left, -1, 10).X.ShouldBeLessThan(592, quest.Id);
        }
    }

    /// <summary>A file missing something required is refused.</summary>
    [Test]
    public async Task RefusesAnIncompleteFile()
    {
        Mock<IAsset<Json>> asset = new Mock<IAsset<Json>>();
        Json broken = new() { Data = Json.ParseString("{\"quests\":[{\"id\":\"a\"}]}") };
        asset.Setup(a => a.Load()).Returns(Task.FromResult(broken));

        await Should.ThrowAsync<System.Text.Json.JsonException>(() => new QuestLibrary(asset.Object).Load());
    }
}
