namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the taking, filling and paying of bounties.</summary>
internal sealed class BountyTests(Node testScene) : TestClass(testScene)
{
    private Satchel satchel = null!;
    private Charms charms = null!;
    private BountyBoard board = null!;

    /// <summary>Starts with an empty record.</summary>
    [Setup]
    public void Start()
    {
        satchel = new Satchel();
        charms = new Charms(satchel, new Progression(satchel));
        board = new BountyBoard(satchel, charms);
    }

    /// <summary>One contract is in hand at a time; only its target counts, and only up to the number asked.</summary>
    [Test]
    public void CountsTowardsTheOneInHand()
    {
        Contract bones = board.Contracts.Single(contract => contract.Id == "bones");
        board.Record(EnemyKind.Skeleton).ShouldBeFalse();

        board.Take(bones).ShouldBeTrue();
        board.Take(board.Contracts[1]).ShouldBeFalse();
        board.Record(EnemyKind.Bandit).ShouldBeFalse();
        for (int i = 1; i < bones.Count; i++)
        {
            board.Record(EnemyKind.Skeleton).ShouldBeFalse();
        }

        board.Claim().ShouldBeNull();
        board.Record(EnemyKind.Skeleton).ShouldBeTrue();
        board.Record(EnemyKind.Skeleton).ShouldBeFalse();
        (board.Active?.Id, board.Progress, board.Filled).ShouldBe(("bones", bones.Count, true));
    }

    /// <summary>Claiming pays, frees the hand for the next, and earns a charm at the first, third and fifth.</summary>
    [Test]
    public void PaysAndRewards()
    {
        Contract game = board.Contracts.Single(contract => contract.Id == "biggame");
        List<string> paid = [];
        for (int i = 0; i < 6; i++)
        {
            board.Take(game).ShouldBeTrue();
            board.Record(EnemyKind.Brute);
            paid.Add(board.Claim()!);
        }

        (board.Claimed, board.Active, satchel.Coins, satchel.Experience).ShouldBe((6, null, 330, 420));
        paid[0].ShouldContain("Wellspring Pearl");
        paid[1].ShouldBe("Paid 55 coins and 70 XP.");
        paid[2].ShouldContain("Leech Fang");
        paid[4].ShouldContain("Last Ember");
        board.Next.ShouldBeNull();
    }

    /// <summary>A contract given up forgets its count.</summary>
    [Test]
    public void CanBeGivenUp()
    {
        Contract ooze = board.Contracts.Single(contract => contract.Id == "ooze");
        board.Take(ooze);
        board.Record(EnemyKind.Slime);

        board.GiveUp();
        board.Active.ShouldBeNull();
        board.Take(ooze);

        board.Progress.ShouldBe(0);
    }

    /// <summary>The menu takes, shows, gives up and claims.</summary>
    [Test]
    public void IsWorkedFromItsMenu()
    {
        BountyMenu menu = new(board, charms);
        menu.Header.ShouldBe("0 contracts filled. The Wellspring Pearl is yours at 1.");
        MenuRow Row(string name) => menu.Rows.Single(row => row.Label == name);

        Row("Big game").Choose!().ShouldBe("Took the contract: Big game.");
        (Row("Big game").Action, Row("Big game").Value).ShouldBe(("Give up", "0 / 1"));
        Row("Weeding").Enabled.ShouldBeFalse();
        Row("Big game").Choose!().ShouldBe("You gave up Big game.");
        Row("Weeding").Enabled.ShouldBeTrue();

        Row("Big game").Choose!();
        board.Record(EnemyKind.Brute);
        Row("Big game").Action.ShouldBe("Claim");
        Row("Big game").Choose!().ShouldStartWith("Paid 55 coins");
        menu.Header.ShouldBe("1 contract filled. The Leech Fang is yours at 3.");
    }

    /// <summary>Every contract can be filled: its target is placed somewhere, in numbers worth the trip.</summary>
    [Test]
    public void AsksForWhatCanBeFound()
    {
        List<Enemy> placed = [];
        List<Level> levels = [.. new[] { "Cave", "Wilds", "Barrow", "Frostfell", "Mirefen", "Spire" }.Select(name => GD.Load<PackedScene>($"res://Scenes/{name}.tscn").Instantiate<Level>())];
        placed.AddRange(levels.SelectMany(place => place.Enemies));

        foreach (Contract contract in board.Contracts)
        {
            placed.Count(enemy => enemy.Kind == contract.Target).ShouldBeGreaterThanOrEqualTo(Math.Min(contract.Count, 3), contract.Name);
        }

        levels.ForEach(place => place.Free());
    }
}
