namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks what the bestiary records, what is learned from it and what that is worth.</summary>
internal sealed class BestiaryTests(Node testScene) : TestClass(testScene)
{
    private Satchel satchel = null!;
    private Bestiary bestiary = null!;

    /// <summary>Starts with nothing felled.</summary>
    [Setup]
    public void Open()
    {
        satchel = new Satchel();
        bestiary = new Bestiary(satchel);
    }

    /// <summary>A rank is reached at its count, and said once.</summary>
    [Test]
    public void RisesAsEnemiesFall()
    {
        List<int?> said = [.. Enumerable.Range(0, 21).Select(_ => bestiary.Record(EnemyKind.Skeleton))];

        said.Select((rank, i) => (Count: i + 1, rank)).Where(one => one.rank is not null)
            .ShouldBe([(5, 1), (20, 2)]);
        bestiary.Slain(EnemyKind.Skeleton).ShouldBe(21);
        bestiary.Mastery.Rank(EnemyKind.Skeleton).ShouldBe(2);
        bestiary.Mastery.Share(EnemyKind.Skeleton).ShouldBe(1.16f, 0.001f);
        bestiary.Mastery.Share(EnemyKind.Bat).ShouldBe(1);
    }

    /// <summary>Bosses are learned from far fewer, and tough enemies from fewer.</summary>
    [Test]
    public void LearnsRarerEnemiesFaster()
    {
        bestiary.Record(EnemyKind.Troll).ShouldBe(1);
        bestiary.Record(EnemyKind.Troll).ShouldBeNull();
        bestiary.Record(EnemyKind.Troll).ShouldBe(2);

        for (int i = 0; i < 3; i++)
        {
            bestiary.Record(EnemyKind.Brute);
        }

        bestiary.Mastery.Rank(EnemyKind.Brute).ShouldBe(1);
    }

    /// <summary>Every enemy that can fall has an entry; the practice dummy has none.</summary>
    [Test]
    public void ListsEveryEnemyButTheDummy()
    {
        bestiary.Entries.Select(entry => entry.Kind).ShouldBe(Enum.GetValues<EnemyKind>().Where(kind => kind != EnemyKind.Dummy), true);
        bestiary.Entries.ShouldAllBe(entry => entry.Studied < entry.Mastered && entry.Lore.Length > 0 && entry.Weakness.Length > 0);
        bestiary.Record(EnemyKind.Dummy).ShouldBeNull();
        satchel.Level("slain:Dummy").ShouldBe(0);
    }

    /// <summary>Each kind's rank is kept apart from the others in the packed set.</summary>
    [Test]
    public void PacksRanksApart()
    {
        MasterySet set = default;
        foreach (EnemyKind kind in Enum.GetValues<EnemyKind>())
        {
            set = set.With(kind, (int)kind % 3);
        }

        foreach (EnemyKind kind in Enum.GetValues<EnemyKind>())
        {
            set.Rank(kind).ShouldBe((int)kind % 3, kind.ToString());
        }

        set.With(EnemyKind.Bat, 9).Rank(EnemyKind.Bat).ShouldBe(MasterySet.Highest);
        new MasterySet(ulong.MaxValue).Rank(EnemyKind.Bat).ShouldBe(MasterySet.Highest);
        set.With((EnemyKind)99, 2).ShouldBe(set);
    }

    /// <summary>The page hides what has not been met and gives the advice only once it is studied.</summary>
    [Test]
    public void ShowsWhatHasBeenLearned()
    {
        BestiaryMenu menu = new(bestiary);
        BestiaryEntry bat = bestiary.Entries.Single(entry => entry.Kind == EnemyKind.Bat);
        int row = bestiary.Entries.ToList().IndexOf(bat);

        menu.Header.ShouldBe("0 of 18 known, 0 mastered.");
        menu.Rows[row].Label.ShouldBe("???");

        bestiary.Record(EnemyKind.Bat);
        menu.Rows[row].Label.ShouldBe("Great bat");
        menu.Rows[row].Detail.ShouldNotContain(bat.Weakness);
        menu.Rows[row].Detail.ShouldContain("1 of 5 felled");

        for (int i = 1; i < 5; i++)
        {
            bestiary.Record(EnemyKind.Bat);
        }

        menu.Rows[row].Value.ShouldBe("5 studied");
        menu.Rows[row].Detail.ShouldContain(bat.Weakness);
        menu.Rows[row].Detail.ShouldContain("8% more");

        for (int i = 5; i < 20; i++)
        {
            bestiary.Record(EnemyKind.Bat);
        }

        menu.Rows[row].Value.ShouldBe("20 mastered");
        menu.Rows[row].Detail.ShouldContain("Mastered: you hurt it 16% more.");
        menu.Header.ShouldBe("1 of 18 known, 1 mastered.");
    }
}
