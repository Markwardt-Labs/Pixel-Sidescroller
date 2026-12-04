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

    /// <summary>Gets or sets what the recovery of stamina and mana is multiplied by.</summary>
    float Haste { get; set; }

    /// <summary>Gets or sets what the recovery of stamina alone is multiplied by, on top of <see cref="Haste"/>.</summary>
    float StaminaHaste { get; set; }

    /// <summary>Gets or sets what the recovery of mana alone is multiplied by, on top of <see cref="Haste"/>.</summary>
    float ManaHaste { get; set; }

    /// <summary>Gets the resolve gathered by fighting, from 0 to <see cref="Mettle"/>.</summary>
    float Resolve { get; }

    /// <summary>Gets how much resolve it takes to use a style's art, which spends all of it.</summary>
    float Mettle { get; }

    /// <summary>Gets or sets what resolve gathered is multiplied by.</summary>
    float Fervor { get; set; }

    /// <summary>Gathers resolve from something done in a fight. The fallen gather none.</summary>
    /// <param name="amount">How much, before <see cref="Fervor"/>.</param>
    void Rouse(float amount);

    /// <summary>Spends all resolve if enough has been gathered for an art.</summary>
    /// <returns>Whether it was spent.</returns>
    bool Unleash();

    /// <summary>Loses all resolve, as a defeat does.</summary>
    void Calm();

    /// <summary>
    /// Sets what traits add to the most of all three. Each stays as full as it was, so that giving a trait up and
    /// training it again gains nothing. The fallen stay fallen.
    /// </summary>
    /// <param name="bonus">What is added to the most everyone starts with.</param>
    void Strengthen(float bonus);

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
    private readonly float baseMax = 100;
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
    public float Max { get; private set; } = 100;

    /// <inheritdoc />
    public float Haste { get; set; } = 1;

    /// <inheritdoc />
    public float StaminaHaste { get; set; } = 1;

    /// <inheritdoc />
    public float ManaHaste { get; set; } = 1;

    /// <inheritdoc />
    public float Resolve { get; private set; }

    /// <inheritdoc />
    public float Mettle { get; } = 100;

    /// <inheritdoc />
    public float Fervor { get; set; } = 1;

    /// <inheritdoc />
    public void Strengthen(float bonus)
    {
        float max = baseMax + bonus;
        if (max == Max)
        {
            return;
        }

        float share = max / Max;
        Max = max;
        Health = Math.Min(Health * share, max);
        Stamina = Math.Min(Stamina * share, max);
        Mana = Math.Min(Mana * share, max);
    }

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
            Stamina = Math.Min(Stamina + (staminaPerSecond * Haste * StaminaHaste * (float)delta), Max);
        }

        Mana = Math.Min(Mana + (manaPerSecond * Haste * ManaHaste * (float)delta), Max);
    }

    /// <inheritdoc />
    public void Rouse(float amount)
    {
        if (Health > 0 && amount > 0)
        {
            Resolve = Math.Min(Resolve + (amount * Fervor), Mettle);
        }
    }

    /// <inheritdoc />
    public bool Unleash()
    {
        if (Resolve < Mettle)
        {
            return false;
        }

        Resolve = 0;
        return true;
    }

    /// <inheritdoc />
    public void Calm() => Resolve = 0;

    /// <inheritdoc />
    public void Restore()
    {
        Health = Max;
        Stamina = Max;
        Mana = Max;
        sinceSpent = 10;
    }
}
