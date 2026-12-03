namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Small made-up quests for exercising the rules without depending on the game's own.</summary>
internal static class SampleQuests
{
    /// <summary>Gets three redleaf asked by the smith, and reported back to them.</summary>
    public static Quest Herbs { get; } = Make("herbs", "smith", new QuestObjective { Kind = ObjectiveKind.Collect, Target = "redleaf", Count = 3 }) with
    {
        Reward = new QuestReward { Items = new Dictionary<string, int> { ["healing"] = 2 } },
    };

    /// <summary>Gets two skeletons for the farmer, offered once the herbs are in.</summary>
    public static Quest Bones { get; } = Make("bones", "farmer", new QuestObjective { Kind = ObjectiveKind.Defeat, Target = "Skeleton", Count = 2 }) with
    {
        After = "herbs",
        Reward = new QuestReward { Upgrades = ["blade"], Recipe = "veil" },
    };

    /// <summary>Gets a message from the miner to the smith.</summary>
    public static Quest Word { get; } = Make("word", "miner", new QuestObjective { Kind = ObjectiveKind.Visit }) with { Receiver = "smith" };

    /// <summary>Gets all three.</summary>
    public static QuestList All { get; } = new() { Quests = [Herbs, Bones, Word] };

    private static Quest Make(string id, string giver, QuestObjective objective)
        => new()
        {
            Id = id,
            Name = $"The {id}",
            Giver = giver,
            Objective = objective,
            Summary = $"About the {id}.",
            Goal = $"Count {id}",
            Report = $"Return the {id}",
            Offer = [$"Will you see to the {id}?"],
            Accept = "I will.",
            Accepted = ["Good."],
            Waiting = ["Still waiting."],
            Thanks = ["Thank you."],
            Reward = new QuestReward(),
        };
}
