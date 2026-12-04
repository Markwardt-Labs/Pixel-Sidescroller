# Equipment

`Equipment`, `GearPiece`, `GearInfo`, `Loadout`, `GearMenu` and the gear parts of `Game` and the stall: the weapons,
outfits and hats a character owns and wears.

## The weapon is the style

There is nothing to switch styles with: the weapon in hand says how the player fights (`Weapon.Style`), with bare
hands counting as the warrior's. Everything that depends on the style, from moves to traits to what others see in a
shared game, follows from it. Every character owns a weapon of each style from the start, so none is locked behind
money or progress; what is bought or won is variety and effects.

## Looks and gear

The wardrobe chooses what a character is (body, colors, skin, hair), and gear is what they have. Both end up in one
`Appearance`, which is what is drawn, saved and sent to others: `IEquipment.Dress` puts the equipped pieces on the
looks. `Game` compares that with what it is showing every step, so whatever equips something (the gear tab, or
anything added later) needs to tell no one, and a change of weapon is animated like putting one away and taking out
another.

## Owning and equipping

Ownership is a level in the satchel's upgrades, as with charms, except for the starting pieces, which everyone has
without it. What is equipped is the satchel's `Loadout`. Reading it ignores what is not owned, so a changed or
damaged save cannot wear more than the rules allow.

A dress stays in the loadout while the figure cannot wear it, and the tunic is worn in its place, so switching body
in the wardrobe and back loses nothing.

A satchel with no loadout belongs to a new character or to a game saved before gear was owned. `Adopt` gives such a
character what their saved look wore and the weapon of the style they were in, so nobody loses anything they had.

## Effects

Equipped outfits and hats add to `Boons` after traits and charms, so they count at once and there is nothing to
undo: armor and helmets lower damage taken, robes and wizard hats raise spell damage and ease mana, and the other
hats each favor one way of playing. Weapons have no boons; their differences are the move set's.
