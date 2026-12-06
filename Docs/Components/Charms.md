# Charms

`Charms`, `Charm`, `CharmInfo` and the charm rows of the inventory and stall menus.

## Nothing new to simulate

A charm never acts by itself. What worn ones do passes through `Boons` (damage, how far coins are drawn from,
whether poison takes hold or feet slide), `IVitals.Haste` or what `Game` does as time passes and when an enemy falls, so putting one on or taking
it off counts at once and there is nothing to undo. In a shared game each player's own charms therefore reach
the fight the same way their gear does, with nothing more to send.

## Halls' charms

Each hall's oath hands over its own charm (Seal, Coin, Brand, Lens) through the same `Grant` that rewards use, so they
are worn, saved and swapped like any other. The League's also lifts the coins fallen enemies leave (`Fortune`), applied
where `Game` scatters them.

## Saving

Ownership is a level in the satchel's upgrades and what is worn a list in its saved state, longest worn first.
Reading that list drops anything unknown, not owned or beyond the slots, so a changed or damaged save cannot wear
more than the rules allow.

## Slots

There is one, and a second from level 5. Putting a charm on with none free takes off the one longest worn rather
than refusing, so swapping is a single choice.
