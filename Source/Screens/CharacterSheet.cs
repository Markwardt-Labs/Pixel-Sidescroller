namespace Markwardt.PixelSidescroller;

/// <summary>Gathers what the character tab says from everything that makes the character what it is.</summary>
internal interface ICharacterSheet
{
    /// <summary>Describes the character as they are now.</summary>
    /// <param name="appearance">How they look, with the gear equipped.</param>
    /// <returns>The description.</returns>
    CharacterSummary Describe(Appearance appearance);
}

/// <inheritdoc cref="ICharacterSheet" />
internal sealed class CharacterSheet(IVitals vitals, IProgression progression, ITraits traits, ISatchel satchel, IWorkshop workshop, ICharms charms, IBuffs buffs, IMount mount, IEquipment equipment) : ICharacterSheet
{
    /// <inheritdoc />
    public CharacterSummary Describe(Appearance appearance)
    {
        PlayStyle style = appearance.Weapon.Style;
        // The same sum a fight is fought with.
        Boons boons = equipment.Enhance(charms.Enhance(traits.Enhance(workshop.Boons, style), vitals.Max > 0 ? vitals.Health / vitals.Max : 1));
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
            Self = [About(appearance), Worn(), Effects()],
            Arms = [Fight(boons), Gear()],
        };
    }

    private StatGroup About(Appearance appearance)
        => new()
        {
            Heading = "Carried",
            Lines =
            [
                new StatLine { Label = "Weapon", Value = appearance.Weapon == Weapon.None ? "None" : Called(GearPiece.Of(appearance.Weapon)) },
                new StatLine { Label = "Shield", Value = appearance.Shield == Shield.None ? "None" : Called(GearPiece.Of(appearance.Shield)) },
                new StatLine { Label = "Outfit", Value = Called(GearPiece.Of(appearance.Outfit)) },
                new StatLine { Label = "Hat", Value = appearance.Hat == Hat.None ? "None" : Called(GearPiece.Of(appearance.Hat)) },
                new StatLine { Label = "Coins", Value = $"{satchel.Coins}" },
                new StatLine { Label = "Mount", Value = mount.Away > 0 ? $"{Called(mount.Kind)}, back in {Math.Ceiling(mount.Away)}s" : Called(mount.Kind) },
            ],
        };

    private StatGroup Worn()
    {
        List<StatLine> worn = [.. Enum.GetValues<Charm>().Where(charms.Worn).Select(charm => new StatLine { Label = charms.Info(charm).Name, Icon = charms.Info(charm).Icon })];
        return new StatGroup { Heading = "Charms", Lines = worn.Count > 0 ? worn : [new StatLine { Label = "None worn" }] };
    }

    private StatGroup Effects()
    {
        List<StatLine> running = [.. Enum.GetValues<Buff>().Where(buff => buffs.Remaining(buff) > 0).Select(buff => new StatLine { Label = buff.ToString(), Value = $"{Math.Ceiling(buffs.Remaining(buff))}s" })];
        return new StatGroup { Heading = "Effects", Lines = running.Count > 0 ? running : [new StatLine { Label = "None" }] };
    }

    // What only gear changes is listed only while something does.
    private StatGroup Fight(Boons boons)
    {
        List<StatLine> lines =
        [
            new() { Label = "Melee damage", Value = Change(boons.Melee) },
            new() { Label = "Arrow damage", Value = Change(boons.Arrows) },
            new() { Label = "Spell damage", Value = Change(boons.Spells) },
            new() { Label = "Damage taken", Value = Change(boons.Taken) },
        ];
        foreach ((string label, float multiplier) in new[] { ("Spell cost", boons.SpellCost), ("Mana return", boons.ManaHaste), ("Stamina return", boons.StaminaHaste) })
        {
            if (multiplier != 1)
            {
                lines.Add(new StatLine { Label = label, Value = Change(multiplier) });
            }
        }

        return new StatGroup { Heading = "In a fight", Lines = lines };
    }

    private StatGroup Gear()
    {
        List<StatLine> forged = [.. workshop.Book.Upgrades.Where(upgrade => satchel.Level(upgrade.Id) > 0).Select(upgrade => new StatLine { Label = upgrade.Name, Value = $"level {satchel.Level(upgrade.Id)}" })];
        return new StatGroup { Heading = "Forged gear", Lines = forged.Count > 0 ? forged : [new StatLine { Label = "None" }] };
    }

    private string Change(float multiplier)
    {
        int percent = Mathf.RoundToInt((multiplier - 1) * 100);
        return percent == 0 ? "normal" : percent > 0 ? $"+{percent}%" : $"{percent}%";
    }

    private string Called(GearPiece piece) => equipment.Info(piece).Name;

    private string Called(MountKind kind)
        => kind switch
        {
            MountKind.Horse => "Horse",
            MountKind.Wolf => "Dire wolf",
            _ => "War boar",
        };
}
