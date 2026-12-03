namespace Markwardt.PixelSidescroller;

/// <summary>The player's health, stamina and mana.</summary>
internal interface IVitals
{
    /// <summary>Gets the health left.</summary>
    float Health { get; }

    /// <summary>Gets the stamina left, spent on sprinting, blocking and physical skills.</summary>
    float Stamina { get; }

    /// <summary>Gets the mana left, spent on spells.</summary>
    float Mana { get; }

    /// <summary>Gets the most health, stamina and mana, which all share one scale.</summary>
    float Max { get; }

    /// <summary>Spends stamina if there is enough.</summary>
    /// <param name="amount">How much.</param>
    /// <returns>Whether it was spent.</returns>
    bool SpendStamina(float amount);

    /// <summary>Takes stamina, down to nothing, however little there is.</summary>
    /// <param name="amount">How much.</param>
    void DrainStamina(float amount);

    /// <summary>Spends mana if there is enough.</summary>
    /// <param name="amount">How much.</param>
    /// <returns>Whether it was spent.</returns>
    bool SpendMana(float amount);

    /// <summary>Loses health.</summary>
    /// <param name="amount">How much.</param>
    void Damage(float amount);

    /// <summary>Regains health.</summary>
    /// <param name="amount">How much.</param>
    void Heal(float amount);

    /// <summary>Regains stamina and mana at once.</summary>
    /// <param name="stamina">Stamina regained.</param>
    /// <param name="mana">Mana regained.</param>
    void Refill(float stamina, float mana);

    /// <summary>Recovers stamina and mana over time.</summary>
    /// <param name="delta">Seconds since the previous update.</param>
    void Recover(double delta);

    /// <summary>Fills everything.</summary>
    void Restore();
}

/// <inheritdoc cref="IVitals" />
internal sealed class Vitals : IVitals
{
    private readonly float staminaPerSecond = 28;
    private readonly float manaPerSecond = 7;
    private readonly double staminaDelay = 0.6;
    private double sinceSpent = 10;

    /// <inheritdoc />
    public float Health { get; private set; } = 100;

    /// <inheritdoc />
    public float Stamina { get; private set; } = 100;

    /// <inheritdoc />
    public float Mana { get; private set; } = 100;

    /// <inheritdoc />
    public float Max { get; } = 100;

    /// <inheritdoc />
    public bool SpendStamina(float amount)
    {
        if (Stamina < amount)
        {
            return false;
        }

        DrainStamina(amount);
        return true;
    }

    /// <inheritdoc />
    public void DrainStamina(float amount)
    {
        Stamina = Math.Max(Stamina - amount, 0);
        sinceSpent = 0;
    }

    /// <inheritdoc />
    public bool SpendMana(float amount)
    {
        if (Mana < amount)
        {
            return false;
        }

        Mana -= amount;
        return true;
    }

    /// <inheritdoc />
    public void Damage(float amount) => Health = Math.Max(Health - amount, 0);

    /// <inheritdoc />
    public void Heal(float amount) => Health = Math.Min(Health + amount, Max);

    /// <inheritdoc />
    public void Refill(float stamina, float mana)
    {
        Stamina = Math.Min(Stamina + stamina, Max);
        Mana = Math.Min(Mana + mana, Max);
    }

    /// <inheritdoc />
    public void Recover(double delta)
    {
        sinceSpent += delta;
        if (sinceSpent >= staminaDelay)
        {
            Stamina = Math.Min(Stamina + (staminaPerSecond * (float)delta), Max);
        }

        Mana = Math.Min(Mana + (manaPerSecond * (float)delta), Max);
    }

    /// <inheritdoc />
    public void Restore()
    {
        Health = Max;
        Stamina = Max;
        Mana = Max;
        sinceSpent = 10;
    }
}
