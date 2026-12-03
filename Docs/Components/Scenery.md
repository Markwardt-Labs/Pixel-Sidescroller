# Scenery that answers back

`Urn`, `Dripstone` and `Springcap` are nodes a level places. Each knows only its own state and shape; `Battlefield`
decides what touches them, so that one place judges every blow and shot.

## Urns

Anything of a player's that hurts breaks a pot: a swing, a mount's attack or gallop, a shot, a frost nova or a
burst. Shots are tested against a taller space (`Mark`) than the pot fills, for the same reason a slime's hit box
is taller than its art. Breaking one is a noise enemies hear.

The pot is broken for everyone, like a picked plant, but only whoever broke it gets what was in it. The simulator
of the level judges the blow and says who struck, so a joiner's loot is handed out on the joiner's machine.
Coins are thrown as real coins and items go straight to the satchel. A pot stands again after a while; none of
this is saved.

## Dripstones

A dripstone is placed at the underside of the rock. Walking or running beneath shakes it loose; creeping or
standing still does not, and after a short tremble it falls, which is long enough to walk clear. A shot or a swing
brings it down at once. It hurts players and enemies alike and breaks on whatever it meets, thin platforms
included. No guard stops it and it does not shove, as that would tip people off ledges. To enemies it is a heavy
blow, so it flips a shellback. Its simulator reports it to those mirroring the level, and entering a level afresh
hangs every one again.

## Springcaps

A springcap has no collision: feet coming down across the top of its cap are thrown back up, higher with jump
held. Each machine throws only its own player, and squashes the cap for others it sees being thrown.
