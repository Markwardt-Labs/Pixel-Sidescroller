# Progression

`Progression`, `Talent`, `TalentMenu` and the experience parts of `Game` and `CombatHud`.

## Nothing new to save

Only total experience and the rank of each talent are kept, both in the satchel, so they are saved with
everything else the moment they change. Level and unspent points are worked out from them, which lets the
curve or the rewards be retuned without touching saved games.

## Curve

Each level takes more than the last, and the highest brings fewer points than there are ranks, so talents are
a choice. Enemies return, so experience can always be earned.

## Applying talents

Talents never change the things they affect in place. `Boons`, coins and items pass through `Progression` on
their way to being used, and the most health, stamina and mana is set from it every step, so a newly learned
rank counts at once and there is nothing to undo.
