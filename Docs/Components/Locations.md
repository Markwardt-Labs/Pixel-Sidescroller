# Locations

`Game`, `Level`, `Door`, `Location` and `Fade`: moving between places and coming back after a fall.

## Doors

A door is used only while the player stands on the floor within its reach. Its destination is a location
and the name of a door there, so a two-way passage is a pair of doors naming each other. Until a
destination has finished loading, its doors offer nothing.

## Transitions

The player is frozen for the whole fade, and the swap happens on the one step where the screen is fully
black. The arrival door becomes the point the player returns to after a fall.

## Checkpoints

A checkpoint counts when the player moves past it in either direction, because a level can be entered from
either end. When several are passed at once, the nearest to the player wins.

## Off-tree levels

Levels not in the tree are not freed with the game's children, so `Game` frees them as it leaves the tree.
