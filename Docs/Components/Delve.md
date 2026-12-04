# The Old Workings

`Delve`, `DelveRun`, `DelveHaul`, `DelveMenu`, the chamber parts of `Enemy`, `Level`, `Gate` and `Battlefield`, the
trip's parts of `Game`, and `Scenes/Workings.tscn`: a mine of sealed chambers that can be gone down again and again.

## A trip

A trip begins on arriving in the Workings and ends on leaving. `Game` decides this from the change of location alone,
so every way up banks the haul and only a defeat loses it. Until then `IDelve` holds the haul apart from the
satchel: nothing in it can be spent, and going one chamber further stakes all of it.

## Chambers are placed, companies drawn

The level is authored like any other. Each chamber holds two companies of dormant enemies, marked with a `Chamber`
and a `Pack`, and the level's simulator wakes one company of each, picked at random, whenever it finds a chamber
wholly asleep. As with the pit's challengers nothing is spawned, so enemies keep their places in the level's order,
and others in a shared game learn which company is out from the enemies' own state.

## Gates follow the enemies

A gate with `Seals` is open exactly while its chamber has enemies out and all of them have fallen, so nothing about
it needs saving or sending. A sill and the gate keep a company on its own stretch of ground, and `WardedWestOf`
stops it being pelted from the landing.

## Paying

`Game` counts a chamber that it saw held and then saw cleared, once a trip. Arriving after one has fallen pays
nothing. In a shared game each player has their own trip, haul and boons.

## Boons

Each chamber cleared earns one choice. The offer is settled when the choice comes up and kept until taken, so that
neither reopening the stone nor reloading the game draws another. Boons reach the fight through `Boons`, the vitals
and what `Game` does when an enemy falls, and only while the player is below.

## Saving

A campaign saved below carries the trip: its depth, haul, boons and waiting offer. On taking it up the chambers
already cleared are laid out with their companies fallen, the one exception to enemies coming back, or quitting
would either cost the haul or let a cleared chamber pay twice. Which company each of those held is drawn afresh.
