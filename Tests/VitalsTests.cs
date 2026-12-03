namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks health, stamina and mana.</summary>
internal sealed class VitalsTests(Node testScene) : TestClass(testScene)
{
    /// <summary>Stamina and mana are only spent when there is enough, and draining stops at nothing.</summary>
    [Test]
    public void SpendsOnlyWhatThereIs()
    {
        Vitals vitals = new();

        vitals.SpendStamina(60).ShouldBeTrue();
        vitals.SpendStamina(60).ShouldBeFalse();
        vitals.Stamina.ShouldBe(40);
        vitals.DrainStamina(90);
        vitals.Stamina.ShouldBe(0);
        vitals.SpendMana(101).ShouldBeFalse();
        vitals.SpendMana(100).ShouldBeTrue();
        vitals.Mana.ShouldBe(0);
    }

    /// <summary>A tonic refills stamina and mana, but not past full.</summary>
    [Test]
    public void Refills()
    {
        Vitals vitals = new();
        vitals.SpendStamina(50);
        vitals.SpendMana(80);

        vitals.Refill(100, 60);

        vitals.Stamina.ShouldBe(100);
        vitals.Mana.ShouldBe(80);
    }

    /// <summary>Stamina waits a moment before returning, mana returns steadily and health only by healing.</summary>
    [Test]
    public void RecoversOverTime()
    {
        Vitals vitals = new();
        vitals.SpendStamina(50);
        vitals.SpendMana(50);
        vitals.Damage(150);

        vitals.Recover(0.5);
        vitals.Stamina.ShouldBe(50);
        vitals.Mana.ShouldBeGreaterThan(50);
        vitals.Recover(10);

        vitals.Stamina.ShouldBe(vitals.Max);
        vitals.Health.ShouldBe(0);
        vitals.Heal(500);
        vitals.Health.ShouldBe(vitals.Max);
        vitals.SpendMana(30);
        vitals.Restore();
        vitals.Mana.ShouldBe(vitals.Max);
    }
}
