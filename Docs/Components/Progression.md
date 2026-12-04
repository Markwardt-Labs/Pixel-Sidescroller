# Progression

`Progression`, `Traits`, `Trait`, `TraitPath`, `TraitInfo`, `TraitSet`, `TraitsPage`, `TraitFocus` and the experience
and trait parts of `Game`, `Boons`, `PlayerCombat`, `Mount` and `Battlefield`.

## Nothing new to save

Only total experience and the names of the traits trained, in the order they were, are kept, both in the satchel, so
they are saved with everything else the moment they change. Level and unspent points are worked out from them, which
lets the curve, rewards and costs be retuned without touching saved games. Reading the list drops anything unknown,
repeated, standing on nothing or beyond the points, so a changed save or a dearer trait just returns points.

## Curve

Each level takes more than the last and brings two points, and the highest brings too few for even three paths,
so traits are a choice. Enemies return, so experience can always be earned.

## Trees

Every path has the same shape: a root, two branches of two and a crown that needs both. A trait's place follows
from its position in `Trait`, so `Traits` holds only the shape once, plus each trait's words. Giving one up takes
whatever stands on it along, so what is held is always a legal tree.

## Applying traits

Traits never change the things they affect in place, so training and untraining count at once with nothing to undo:

- Plain factors pass through `ITraits.Enhance` into `Boons`, and coins, items, recovery and the most vitals are
  asked of `ITraits` as they are used. The most health, stamina and mana is set every step; each stays as full as
  it was, or untraining and training again would heal.
- Anything that changes how a move works is checked where the move is resolved, against a `TraitSet` of the traits
  that count just now: a fighting path's only in its style, the rider's and wayfarer's always. It travels in
  `Boons` to `Player` (and so to `PlayerCombat` and `Mount`), and in `Fighter` to `Battlefield`. A projectile
  keeps its shooter's, so changing weapon while it flies changes nothing.

In a shared game the set is one number in each player's report, so whoever simulates a level resolves another's
moves with that player's traits.
