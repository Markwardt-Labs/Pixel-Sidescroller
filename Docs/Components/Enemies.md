# Enemies

`Enemy`, `EnemyBrain` and `Perception`: noticing, hunting and being hurt.

## Noticing

Ahead, an enemy sees to its sight range, further for a sprinter and much less for someone crouched.
Behind, it only hears: running near, walking very near, never a crouched or still player. Awareness fills
while the player is noticed and drains otherwise; part way it investigates, full it hunts. Concealment (cover
while crouched, or smoke) stops noticing altogether, even by a hunter.

## States

A hunter that loses the player for a few seconds searches the last place and then returns to its rounds.
Light blows flinch, a finisher, heavy blow or lightning staggers, frost freezes. A brute does not flinch.
Staggered and frozen enemies are open to execution.

## Noise

Thrown stones and fighting send unaware enemies to look. A rogue's knife carries a much shorter way.

## Injection

A node is injected again each time its level re-enters the tree, which gives it a new brain, so the
battlefield puts any enemy with unstarted wits back at its post.

## Practice dummy

A dummy is an enemy that never moves, dies or counts as unaware, so only plain hits apply to it.
