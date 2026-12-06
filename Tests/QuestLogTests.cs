namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the rules of quests, with a real satchel and the real item book.</summary>
internal sealed class QuestLogTests(Node testScene) : TestClass(testScene)
{
    private readonly DialogueSpeaker speaker = new()
    {
        Name = "Test",
        Start = "hello",
        Again = "again",
        Nodes = new Dictionary<string, DialogueNode>
        {
            ["hello"] = new() { Lines = ["Hello."] },
            ["again"] = new() { Lines = ["You again."] },
        },
    };

    private Satchel satchel = null!;
    private Workshop workshop = null!;
    private QuestLog log = null!;

    /// <summary>Starts with an empty satchel and the sample quests.</summary>
    [Setup]
    public async Task Open()
    {
        satchel = new Satchel();
        workshop = new Workshop(satchel, new Buffs()) { Book = await Books.Load() };
        log = new QuestLog(satchel, workshop) { List = SampleQuests.All };
    }

    /// <summary>A quest is locked until the one before it is done, and is only taken on while on offer.</summary>
    [Test]
    public void OffersInOrder()
    {
        log.State(SampleQuests.Herbs).ShouldBe(QuestState.Offered);
        log.State(SampleQuests.Bones).ShouldBe(QuestState.Locked);
        log.Accept("bones").ShouldBeNull();
        log.Accept("nothing").ShouldBeNull();

        log.Accept("herbs").ShouldBe(SampleQuests.Herbs);
        log.Accept("herbs").ShouldBeNull();

        log.State(SampleQuests.Herbs).ShouldBe(QuestState.Active);
        log.Current().ShouldBe([SampleQuests.Herbs]);
    }

    /// <summary>A quest can give the dog's company, and says so.</summary>
    [Test]
    public void BefriendsTheHound()
    {
        Quest walk = SampleQuests.Herbs with { Reward = new QuestReward { Hound = true } };
        log.List = new QuestList { Quests = [walk] };
        satchel.Add("redleaf", 3);
        log.Accept(walk.Id);
        satchel.Level(Hounds.Befriended).ShouldBe(0);

        log.Greet(walk.Giver, speaker);

        satchel.Level(Hounds.Befriended).ShouldBe(1);
        log.Describe(walk).ShouldBe("Biscuit at your heels");
    }

    /// <summary>Gathering counts what is carried, so spending it again takes the progress back.</summary>
    [Test]
    public void CountsWhatIsCarried()
    {
        satchel.Add("redleaf", 5);
        log.Progress(SampleQuests.Herbs).ShouldBe(0);

        log.Accept("herbs");

        log.Progress(SampleQuests.Herbs).ShouldBe(3);
        log.State(SampleQuests.Herbs).ShouldBe(QuestState.Ready);
        satchel.Add("redleaf", -4);
        log.Progress(SampleQuests.Herbs).ShouldBe(1);
        log.State(SampleQuests.Herbs).ShouldBe(QuestState.Active);
    }

    /// <summary>Only the right enemy fallen after the quest is taken on counts, and no further than asked.</summary>
    [Test]
    public void CountsTheFallen()
    {
        satchel.Complete("herbs");
        log.Record(EnemyKind.Skeleton);
        log.Accept("bones");
        log.Record(EnemyKind.Bandit);
        log.Progress(SampleQuests.Bones).ShouldBe(0);

        for (int i = 0; i < 3; i++)
        {
            log.Record(EnemyKind.Skeleton);
        }

        satchel.Tracked("bones").ShouldBe(2);
        log.State(SampleQuests.Bones).ShouldBe(QuestState.Ready);
    }

    /// <summary>Quests ready to report are listed first, and a message is ready as soon as it is carried.</summary>
    [Test]
    public void ListsReadyQuestsFirst()
    {
        log.Accept("herbs");
        log.Accept("word");

        log.Current().ShouldBe([SampleQuests.Word, SampleQuests.Herbs]);
        log.Progress(SampleQuests.Word).ShouldBe(1);
    }

    /// <summary>The mark over a character tells the most pressing thing they have.</summary>
    [Test]
    public void MarksCharacters()
    {
        log.Marker("smith").ShouldBe(QuestState.Offered);
        log.Marker("farmer").ShouldBe(QuestState.Locked);
        log.Marker("nobody").ShouldBe(QuestState.Locked);

        log.Accept("herbs");
        log.Marker("smith").ShouldBe(QuestState.Active);

        log.Accept("word");
        log.Marker("smith").ShouldBe(QuestState.Ready);
        log.Marker("miner").ShouldBe(QuestState.Active);
        DialogueSpeaker sender = log.Greet("miner", speaker).Speaker;
        sender.Nodes[sender.Start].Lines.ShouldBe(["Still waiting."]);
    }

    /// <summary>Only what a quest under way is after is picked out: whom to visit, and which enemies are still wanted.</summary>
    [Test]
    public void KnowsWhatAQuestIsAfter()
    {
        (log.Sought("smith"), log.Hunted(EnemyKind.Skeleton)).ShouldBe((false, false));

        log.Accept("word");
        (log.Sought("smith"), log.Sought("miner")).ShouldBe((true, false));
        log.Greet("smith", speaker);
        log.Sought("smith").ShouldBeFalse();

        log.Accept("herbs");
        log.Sought("smith").ShouldBeFalse();
        satchel.Add("redleaf", 3);
        log.Greet("smith", speaker);
        log.Hunted(EnemyKind.Skeleton).ShouldBeFalse();
        log.Accept("bones");
        (log.Hunted(EnemyKind.Skeleton), log.Hunted(EnemyKind.Slime)).ShouldBe((true, false));
        log.Record(EnemyKind.Skeleton);
        log.Record(EnemyKind.Skeleton);
        log.Hunted(EnemyKind.Skeleton).ShouldBeFalse();
    }

    /// <summary>Someone with a quest asks it, with a reply that takes it on and ways back to ordinary talk.</summary>
    [Test]
    public void AsksThroughConversation()
    {
        QuestGreeting greeting = log.Greet("smith", speaker);

        greeting.Completed.ShouldBeNull();
        DialogueNode offer = greeting.Speaker.Nodes[greeting.Speaker.Start];
        greeting.Speaker.Again.ShouldBe(greeting.Speaker.Start);
        offer.Lines.ShouldBe(SampleQuests.Herbs.Offer);
        offer.Choices.Select(choice => choice.Accepts).ShouldBe(["herbs", null, null]);
        greeting.Speaker.Nodes[offer.Choices[0].Goto!].Lines.ShouldBe(["Good."]);
        offer.Choices[1].Goto.ShouldBe("again");
        offer.Choices[2].Goto.ShouldBeNull();
        speaker.Nodes.Count.ShouldBe(2);

        log.Accept("herbs");
        DialogueSpeaker waiting = log.Greet("smith", speaker).Speaker;

        waiting.Nodes[waiting.Start].Lines.ShouldBe(["Still waiting."]);
        waiting.Nodes[waiting.Start].Goto.ShouldBe("again");
    }

    /// <summary>A written menu is where ordinary talk resumes.</summary>
    [Test]
    public void ReturnsToAWrittenMenu()
    {
        DialogueSpeaker chatty = speaker with { Nodes = new Dictionary<string, DialogueNode>(speaker.Nodes) { ["menu"] = new() { Lines = ["What else?"] } } };

        DialogueSpeaker asking = log.Greet("smith", chatty).Speaker;

        asking.Nodes[asking.Start].Choices[1].Goto.ShouldBe("menu");
    }

    /// <summary>Someone with no quest says what they always say.</summary>
    [Test]
    public void LeavesOtherTalkAlone()
        => log.Greet("farmer", speaker).Speaker.ShouldBeSameAs(speaker);

    /// <summary>Reporting takes what was gathered, pays the reward and thanks, then offers the next.</summary>
    [Test]
    public void RewardsAReport()
    {
        log.Accept("herbs");
        satchel.Add("redleaf", 4);
        int healing = satchel.Count("healing");

        QuestGreeting greeting = log.Greet("smith", speaker);

        greeting.Completed.ShouldBe(SampleQuests.Herbs);
        satchel.Count("redleaf").ShouldBe(1);
        satchel.Count("healing").ShouldBe(healing + 2);
        log.State(SampleQuests.Herbs).ShouldBe(QuestState.Done);
        log.Progress(SampleQuests.Herbs).ShouldBe(3);
        greeting.Speaker.Nodes[greeting.Speaker.Start].Lines.ShouldBe(["Thank you."]);
        greeting.Speaker.Nodes[greeting.Speaker.Start].Goto.ShouldBeNull();
        log.State(SampleQuests.Bones).ShouldBe(QuestState.Offered);
    }

    /// <summary>A reward of gear and knowledge raises the upgrade and teaches the recipe.</summary>
    [Test]
    public void RaisesGearAndTeaches()
    {
        satchel.Complete("herbs");
        log.Accept("bones");
        log.Record(EnemyKind.Skeleton);
        log.Record(EnemyKind.Skeleton);

        log.Greet("farmer", speaker).Completed.ShouldBe(SampleQuests.Bones);

        satchel.Level("blade").ShouldBe(1);
        satchel.Discovered("veil").ShouldBeTrue();
        log.Describe(SampleQuests.Bones).ShouldContain("recipe: Veil draught");
        log.Describe(SampleQuests.Herbs).ShouldBe("2 x Healing draught");
    }

    /// <summary>Gear already forged as far as it goes is left there.</summary>
    [Test]
    public void NeverRaisesGearPastItsLimit()
    {
        ForgeUpgrade blade = workshop.Book.Upgrades.First(upgrade => upgrade.Id == "blade");
        while (workshop.NextCost(blade) is not null)
        {
            satchel.Raise("blade");
        }

        int best = satchel.Level("blade");
        satchel.Complete("herbs");
        satchel.Track("bones", 2);

        log.Greet("farmer", speaker);

        satchel.Level("blade").ShouldBe(best);
    }

    /// <summary>A finished quest leads straight into the next one the same character has.</summary>
    [Test]
    public void ThanksBeforeOfferingTheNext()
    {
        Quest again = SampleQuests.Herbs with { Id = "more", After = "herbs" };
        log.List = new QuestList { Quests = [SampleQuests.Herbs, again] };
        log.Accept("herbs");
        satchel.Add("redleaf", 3);

        DialogueSpeaker thanks = log.Greet("smith", speaker).Speaker;

        DialogueNode first = thanks.Nodes[thanks.Start];
        first.Lines.ShouldBe(["Thank you."]);
        thanks.Nodes[first.Goto!].Choices[0].Accepts.ShouldBe("more");
    }

    /// <summary>A quest asked for by the story stays locked until the story holds what it wants.</summary>
    [Test]
    public void WaitsOnTheStory()
    {
        Story story = new(satchel);
        QuestLog told = new(satchel, workshop, story) { List = new QuestList { Quests = [SampleQuests.Herbs with { Requires = ["met:league", "!sworn"] }] } };

        told.State(told.List.Quests[0]).ShouldBe(QuestState.Locked);
        story.Set("met:league");
        told.State(told.List.Quests[0]).ShouldBe(QuestState.Offered);
        story.Set("sworn:circle");
        told.State(told.List.Quests[0]).ShouldBe(QuestState.Locked);
    }

    /// <summary>A quest can ask for flags to hold, or for a place to be reached, and is ready once they do.</summary>
    [Test]
    public void FollowsFlagsAndArrivals()
    {
        Story story = new(satchel);
        Quest decide = SampleQuests.Herbs with { Id = "decide", Objective = new QuestObjective { Kind = ObjectiveKind.Flag, Target = "a, b, c", Count = 2 } };
        Quest arrive = SampleQuests.Herbs with { Id = "arrive", Objective = new QuestObjective { Kind = ObjectiveKind.Arrive, Target = "Belfry", Count = 1 } };
        QuestLog told = new(satchel, workshop, story) { List = new QuestList { Quests = [decide, arrive] } };
        told.Accept("decide");
        told.Accept("arrive");

        told.Progress(decide).ShouldBe(0);
        story.Set("a");
        told.Progress(decide).ShouldBe(1);
        told.State(decide).ShouldBe(QuestState.Active);
        story.Set("c");
        told.State(decide).ShouldBe(QuestState.Ready);

        told.State(arrive).ShouldBe(QuestState.Active);
        satchel.Visit("Belfry");
        told.State(arrive).ShouldBe(QuestState.Ready);
    }

    /// <summary>Handing a quest in can set flags, shift standing and give a charm, and thanks may lead on into a scene.</summary>
    [Test]
    public void ChangesTheStoryWhenHandedIn()
    {
        Story story = new(satchel);
        Charms charms = new(satchel, new Progression(satchel));
        Quest swear = SampleQuests.Herbs with
        {
            Id = "swear",
            Objective = new QuestObjective { Kind = ObjectiveKind.Flag, Target = "ready", Count = 1 },
            Scene = "after",
            Reward = new QuestReward { Sets = ["done:thing", "+oaths"], Shift = new Dictionary<string, int> { ["wardens"] = 2 }, Charm = Charm.Seal },
        };
        DialogueSpeaker scened = speaker with { Nodes = new Dictionary<string, DialogueNode>(speaker.Nodes) { ["after"] = new() { Lines = ["And now."] } } };
        QuestLog told = new(satchel, workshop, story, charms) { List = new QuestList { Quests = [swear] } };
        told.Accept("swear");
        story.Set("ready");

        QuestGreeting greeting = told.Greet(swear.Giver, scened);

        greeting.Completed.ShouldBe(swear);
        greeting.Speaker.Nodes["quest_thanks"].Goto.ShouldBe("after");
        (story.Has("done:thing"), satchel.Level("count:oaths"), story.Standing(Faction.Wardens), charms.Owned(Charm.Seal)).ShouldBe((true, 1, 2, true));
        told.Describe(swear).ShouldContain("charm: Warden's Seal");
        told.State(swear).ShouldBe(QuestState.Done);
    }
}

