# Combat

`PlayerCombat`, `Vitals`, `Battlefield`, `Projectile`, `Effect` and `CombatHud`: what the player can do and
what comes of it.

## Moves

An action has a length and one moment at which its effect happens, and nothing else starts until it ends.
Pressing attack during a swing queues the next one; the combo is kept for a short while after a swing. A
bow draw and a block last as long as they are held.

## Boons

Forged gear and potions reach the fight as `Boons`: factors on damage dealt by melee, arrows and spells, on
damage taken by player and mount, and whether the player is veiled.

## Defence

A rider takes half damage, with the mount taking the rest. A block counts only against what the player faces. One raised within the parry window turns the blow aside
and staggers a melee attacker. A later one costs stamina and lets a little damage through, and without the
stamina the guard breaks. Being hit cancels the action under way and shields the player for a moment.
An execution cannot be interrupted.

## Order within a step

The player moves first and queues events; the battlefield runs after it. `Game` pauses the battlefield
while a screen is open or a fade runs. The enemy chosen for an execution is held from the first step of
the move.

## Projectiles

Shots are tested at points along each step's travel so that fast ones cannot pass through a body. They
stop at ground but fly through thin plank platforms. A warrior's swing destroys enemy arrows. Arrows are
drawn unit by unit, turned along their flight, so that they stay on the art grid.

## Leaving and defeat

Entering a level, or reviving after defeat, clears everything in the air and puts every enemy back at its
post. Vitals are refilled on defeat and on entering a level that is not hostile. Cooldowns survive
changing style, so they cannot be skipped by switching.
