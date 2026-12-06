using System.Text.RegularExpressions;

namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the story the dialogue, quests and scenes tell between them: what they ask of it and what they can set.</summary>
internal sealed partial class StoryDataTests(Node testScene) : TestClass(testScene)
{
    private readonly string[] scenes = ["Level", "Cottage", "Tavern", "Cave", "Wilds", "Barrow", "Frostfell", "Mirefen", "Pit", "Spire", "Ashlands", "Workings", "Garrison", "Exchange", "Kiln", "Orrery", "Belfry", "Icefall", "Coast", "Glasslands", "Longhouse", "Lighthouse", "Glassworks"];
    private readonly HashSet<string> set = [];
    private readonly HashSet<string> counted = [];
    private readonly List<(string Where, string Condition)> read = [];
    private DialogueScript script = null!;
    private QuestList quests = null!;

    /// <summary>Loads everything the story is written in.</summary>
    [Setup]
    public async Task Load()
    {
        Mock<IAsset<Json>> dialogue = new Mock<IAsset<Json>>();
        dialogue.Setup(a => a.Load()).Returns(Task.FromResult(GD.Load<Json>("res://Assets/Dialogue/Dialogue.json")));
        script = await new DialogueLibrary(dialogue.Object).Load();
        Mock<IAsset<Json>> list = new Mock<IAsset<Json>>();
        list.Setup(a => a.Load()).Returns(Task.FromResult(GD.Load<Json>("res://Assets/Quests/Quests.json")));
        quests = await new QuestLibrary(list.Object).Load();

        set.Clear();
        counted.Clear();
        read.Clear();
        foreach ((string id, DialogueSpeaker speaker) in script.Characters)
        {
            foreach (DialogueBranch opening in speaker.Openings)
            {
                Read($"{id} opening", opening.If);
            }

            foreach ((string name, DialogueNode node) in speaker.Nodes)
            {
                Mark(node.Sets);
                node.Branches.ToList().ForEach(branch => Read($"{id}.{name} branch", branch.If));
                foreach (DialogueChoice choice in node.Choices)
                {
                    Mark(choice.Sets);
                    Read($"{id}.{name} choice", choice.If);
                }
            }
        }

        foreach (Quest quest in quests.Quests)
        {
            Mark(quest.Reward.Sets);
            Read($"{quest.Id} requires", quest.Requires);
            if (quest.Objective.Kind == ObjectiveKind.Flag)
            {
                Read($"{quest.Id} objective", quest.Objective.Target.Split(','));
            }
        }

        foreach (string name in scenes)
        {
            Level level = GD.Load<PackedScene>($"res://Scenes/{name}.tscn").Instantiate<Level>();
            level.Npcs.ToList().ForEach(npc => Read($"{name} {npc.Name}", npc.Conditions));
            level.Doors.ToList().ForEach(door => Read($"{name} {door.Name}", door.Conditions));
            level.Staged.ToList().ForEach(staged => Read($"{name} {staged.Name}", staged.Conditions));
            foreach (Enemy enemy in level.Enemies)
            {
                Read($"{name} {enemy.Name}", enemy.Conditions);
                if (enemy.Marks.Length > 0)
                {
                    set.Add(enemy.Marks);
                }
            }

            level.Free();
        }

        foreach (TrialInfo trial in new Trials(new Satchel(), new Charms(new Satchel(), new Progression(new Satchel()))).All)
        {
            Read($"trial {trial.Tier}", trial.Needs);
            if (trial.Marks is string mark)
            {
                set.Add(mark);
            }
        }
    }

    /// <summary>Everything asked of the story can be set by something in the game.</summary>
    [Test]
    public void AsksOnlyForWhatCanBeSet()
    {
        read.Count.ShouldBeGreaterThan(100);
        HashSet<string> ids = [.. quests.Quests.Select(quest => quest.Id)];
        foreach ((string where, string condition) in read)
        {
            string text = condition.TrimStart('!');
            if (text.StartsWith("done:", StringComparison.Ordinal) || text.StartsWith("active:", StringComparison.Ordinal))
            {
                ids.ShouldContain(text[(text.IndexOf(':') + 1)..], $"{where}: {condition}");
            }
            else if (text.StartsWith("visited:", StringComparison.Ordinal))
            {
                Enum.TryParse(text[8..], out Location _).ShouldBeTrue($"{where}: {condition}");
            }
            else if (text.StartsWith("slain:", StringComparison.Ordinal))
            {
                Enum.TryParse(text[6..], out EnemyKind _).ShouldBeTrue($"{where}: {condition}");
            }
            else if (text.StartsWith("count:", StringComparison.Ordinal))
            {
                counted.ShouldContain(Regex.Match(text, @"^count:([^<>=]+)").Groups[1].Value, $"{where}: {condition}");
            }
            else if (Comparison().IsMatch(text) || text.StartsWith("item:", StringComparison.Ordinal) || text == "sworn")
            {
                continue;
            }
            else
            {
                set.ShouldContain(text, $"{where}: {condition}");
            }
        }
    }

    /// <summary>A reply that shifts a faction's standing can be chosen only once, so that talking again does not shift it again.</summary>
    [Test]
    public void ShiftsStandingOnlyOnce()
    {
        string[] keys = ["wardens", "league", "covenant", "circle"];
        foreach ((string id, DialogueSpeaker speaker) in script.Characters)
        {
            foreach (DialogueChoice choice in speaker.Nodes.Values.SelectMany(node => node.Choices).Where(choice => choice.Shift.Count > 0))
            {
                choice.Shift.Keys.ShouldAllBe(key => keys.Contains(key), $"{id}: {choice.Text}");
                choice.If.Any(condition => condition.StartsWith('!') && choice.Sets.Any(flag => flag == condition[1..] || flag.StartsWith($"{condition[1..]}:", StringComparison.Ordinal))).ShouldBeTrue($"{id}: {choice.Text}");
            }
        }

        foreach (Quest quest in quests.Quests)
        {
            quest.Reward.Shift.Keys.ShouldAllBe(key => keys.Contains(key), quest.Id);
        }
    }

    /// <summary>Whoever is sworn to is one of the four, and every pledge hands over its faction's charm.</summary>
    [Test]
    public void PledgesHandOverACharm()
    {
        Dictionary<string, Charm> charms = new() { ["wardens"] = Charm.Seal, ["league"] = Charm.Coin, ["covenant"] = Charm.Brand, ["circle"] = Charm.Lens };
        foreach (DialogueChoice choice in script.Characters.Values.SelectMany(speaker => speaker.Nodes.Values).SelectMany(node => node.Choices).Where(choice => choice.Sets.Any(flag => flag.StartsWith("sworn:", StringComparison.Ordinal))))
        {
            string key = choice.Sets.First(flag => flag.StartsWith("sworn:", StringComparison.Ordinal))[6..];
            charms.ShouldContainKey(key);
            choice.Grants.ShouldBe(charms[key]);
        }
    }

    /// <summary>The ending the bell can end with are all ones some reply sets, and the finale waits on them.</summary>
    [Test]
    public void CanEndInEveryWay()
    {
        foreach (string ending in new[] { "wardens", "league", "covenant", "circle", "hush" })
        {
            set.ShouldContain($"ending:{ending}");
        }

        quests.Quests.Single(quest => quest.Id == "finale").Objective.Target.ShouldBe("ending:done");
        set.ShouldContain("ending:done");
    }

    private void Mark(IEnumerable<string> flags)
    {
        foreach (string flag in flags)
        {
            if (flag.StartsWith('+'))
            {
                counted.Add(flag[1..]);
            }
            else if (!flag.StartsWith('-'))
            {
                set.Add(flag);
            }
        }
    }

    private void Read(string where, IEnumerable<string> conditions)
    {
        foreach (string condition in conditions)
        {
            read.Add((where, condition.Trim()));
        }
    }

    [GeneratedRegex(@"^(wardens|league|covenant|circle|coins)\s*(>=|<=|>|<|=)\s*-?\d+$")]
    private static partial Regex Comparison();
}
