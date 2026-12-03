namespace Markwardt.PixelSidescroller;

/// <summary>Gathers what the character tab says from everything that makes the character what it is.</summary>
internal interface ICharacterSheet
{
    /// <summary>Describes the character as they are now.</summary>
    /// <param name="style">The way of fighting in use.</param>
    /// <param name="appearance">The look chosen, with the warrior's weapon.</param>
    /// <returns>The description.</returns>
    CharacterSummary Describe(PlayStyle style, Appearance appearance);
}

/// <inheritdoc cref="ICharacterSheet" />
internal sealed class CharacterSheet(IVitals vitals, IProgression progression, ITraits traits, ISatchel satchel, IWorkshop workshop, ICharms charms, IBuffs buffs, IMount mount) : ICharacterSheet
{
    /// <inheritdoc />
    public CharacterSummary Describe(PlayStyle style, Appearance appearance)
    {
        // The same sum a fight is fought with.
        Boons boons = charms.Enhance(traits.Enhance(workshop.Boons, style), vitals.Max > 0 ? vitals.Health / vitals.Max : 1);
        return new CharacterSummary
        {
            Title = $"Level {progression.Level} {style.ToString().ToLowerInvariant()}",
            Into = progression.Into,
            Needed = progression.Needed,
            Points = traits.Points,
            Health = vitals.Health,
            Stamina = vitals.Stamina,
            Mana = vitals.Mana,
            Max = vitals.Max,
            Self = [About(style, appearance), Worn(), Effects()],
            Arms = [Fight(boons), Gear()],
        };
    }

    private StatGroup About(PlayStyle style, Appearance appearance)
        => new()
        {
            Heading = "Carried",
            Lines =
            [
                new StatLine { Label = "Weapon", Value = appearance.Holding(style).Weapon.ToString() },
                new StatLine { Label = "Coins", Value = $"{satchel.Coins}" },
                new StatLine { Label = "Mount", Value = mount.Away > 0 ? $"{Called(mount.Kind)}, back in {Math.Ceiling(mount.Away)}s" : Called(mount.Kind) },
            ],
        };

    private StatGroup Worn()
    {
        List<StatLine> worn = [.. Enum.GetValues<Charm>().Where(charms.Worn).Select(charm => new StatLine { Label = charms.Info(charm).Name, Icon = charms.Info(charm).Icon })];
        return new StatGroup { Heading = $"Charms ({worn.Count} of {charms.Slots})", Lines = worn.Count > 0 ? worn : [new StatLine { Label = "None worn" }] };
    }

    private StatGroup Effects()
    {
        List<StatLine> running = [.. Enum.GetValues<Buff>().Where(buff => buffs.Remaining(buff) > 0).Select(buff => new StatLine { Label = buff.ToString(), Value = $"{Math.Ceiling(buffs.Remaining(buff))}s" })];
        return new StatGroup { Heading = "Effects", Lines = running.Count > 0 ? running : [new StatLine { Label = "None" }] };
    }

    private StatGroup Fight(Boons boons)
        => new()
        {
            Heading = "In a fight",
            Lines =
            [
                new StatLine { Label = "Melee damage", Value = Change(boons.Melee) },
                new StatLine { Label = "Arrow damage", Value = Change(boons.Arrows) },
                new StatLine { Label = "Spell damage", Value = Change(boons.Spells) },
                new StatLine { Label = "Damage taken", Value = Change(boons.Taken) },
            ],
        };

    private StatGroup Gear()
        => new()
        {
            Heading = "Forged gear",
            Lines = [.. workshop.Book.Upgrades.Select(upgrade => new StatLine { Label = upgrade.Name, Value = $"{satchel.Level(upgrade.Id)} / {upgrade.Costs.Count}" })],
        };

    private string Change(float multiplier)
    {
        int percent = Mathf.RoundToInt((multiplier - 1) * 100);
        return percent == 0 ? "normal" : percent > 0 ? $"+{percent}%" : $"{percent}%";
    }

    private string Called(MountKind kind)
        => kind switch
        {
            MountKind.Horse => "Horse",
            MountKind.Wolf => "Dire wolf",
            _ => "War boar",
        };
}
