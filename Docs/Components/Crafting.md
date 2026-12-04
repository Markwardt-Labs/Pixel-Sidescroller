# Crafting

`Workshop`, `Satchel`, `Buffs`, `Boons`, the station and satchel menus, `MenuScreen`, `Gatherable`, `Station`,
`TreasureChest` and the crafting and trading parts of `Game`.

## Using an item

The move set knows only whether the item at hand is drunk or thrown. It raises an event part way through the
move, and only then is the item taken from the satchel, so an interrupted drink costs nothing. `Game` applies
the effect, as strengthened by traits.

Oils are drunk as far as the move set knows; the timed effect they leave reaches the fight as the player's coating.

## Brewing

A mixture matches a recipe only with exactly its ingredients and counts. The ingredients are spent either
way. Making a potion records its recipe as discovered.

## Trading

The stall is a station like the anvil. What it sells and what it pays for are separate price lists, and
anything on both pays less than it costs. The charms and gear it sells are listed by `Charms` and `Equipment`, not by
the book. Rows stay enabled when the purse falls short, so that choosing one
says why nothing happened.

## Treasure

A chest gives coins and an item once. Saved games remember it by its `Id`, so renaming one fills it again.

## What is known

A brew is known once made, or, if `known`, once everything in it has been held. An upgrade is known once forged or
once all its first level takes has been held, and a later level's cost shows once its materials have.

## Menus

A menu rebuilds its rows from the satchel every time, so counts and what is affordable are always current.
The cauldron's pot reserves ingredients without spending them, and is emptied on opening. A row also says what
materials it calls for and what its button on the item card does.

## Saving

The satchel counts a revision on every change and `Game` saves when it moves on. It holds coins, emptied
chests and quest progress too, so a reward and the quest it finishes are saved together. A new satchel has two
healing draughts.

## Regrowth

`Game` grows the gatherables of every loaded level, including those not in the tree, while play is not
paused. What has been picked is not saved: everything is ripe when a campaign is taken up.

## Reading the book

Godot writes JSON numbers back as fractions and sorts keys unless told not to, so the book is stringified
unsorted and read with a converter that accepts whole fractions.
