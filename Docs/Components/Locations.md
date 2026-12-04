# Locations

`Game`, `Level`, `Door`, `Waystone`, `Location` and `Fade`: moving between places and coming back after a fall.

## Doors

A door is used only while the player stands on the floor within its reach. Its destination is a location
and the name of a door there, so a two-way passage is a pair of doors naming each other. Until a
destination has finished loading, its doors offer nothing.

## Transitions

The player is frozen for the whole fade, and the swap happens on the one step where the screen is fully
black. The arrival door becomes the point the player returns to after a fall.

## Checkpoints

A checkpoint counts when the player moves past it in either direction, because a level can be entered from
either end. When several are passed at once, the nearest to the player wins. In a `Storeyed` level only those on the
player's own floor count, or walking above or below one would claim it.

## Waystones

A `Waystone` is a marker in a level's `Waystones` node with an id and a title; which are attuned is kept in the
satchel under that id, so each player has their own and it is saved with the rest. The menu is built from the
stones of the loaded levels, so adding one to a scene is all it takes. Travelling arrives the same way a door
does, with the stone's spot in place of a doorway. Stones stand clear of enemies' sight and of anything else the
use key works, which a test checks.

## Off-tree levels

Levels not in the tree are not freed with the game's children, so `Game` frees them as it leaves the tree.

## The barrow

The crypt is entered from the east end of the Wilds. Its floor is flat so that the boss's wave and walking
enemies have room, and a one-tile sill closes off the hall at the end: enemies never leave their stretch of
ground, so the sill is what keeps the king in its hall and the rest out. A checkpoint just before it spares
the walk back after a defeat.

## The air

`Ambience` draws leaves, drips or motes behind the ground. Rain, fireflies and snow are more of the same, belonging
to the game rather than a level. They are fixed in the world, not on the screen,
and wrap from one side of the view to the other, so a few fill a level of any size. Their paths come from
their number and the time alone, with no state to keep.

## Seasons

A cold or marsh level shows its own copies of the far landscape, snowbound or drowned, which `Background` keeps
hidden beside the green ones, so that no level needs a background of its own.

## Rain

`Weather` brings showers round by the wall clock rather than by chance, so players in a shared game stand in the
same one with nothing sent between them (as far as their clocks agree). The rain itself is one more `Ambience`,
belonging to the game rather than a level, drawn over everything outdoors. A drop is not drawn once it reaches
the ground or the water, or under a building's roof: those are only pictures, so a level marks the space beneath each
with a `ReferenceRect` in its `Shelters` node.
