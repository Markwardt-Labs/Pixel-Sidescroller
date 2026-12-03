# Mounts

`Mount`, `MountAnimator`, `MountAnchors`, `Steed` and the riding parts of `Player`, `Game`, `Battlefield`
and `HeroComposer`.

## Merging movement

The mount sets speed, jump height, acceleration and any push from its attack; the rider's action can only
slow it or stop it turning. A rider's attack and the mount's run independently.

## Seating

Each mount frame records its saddle point, and the rider's sprite is shifted so that the waist sits there,
mirrored when facing left. The seat replaces whatever is below the waist, which is found from the height of the
head, so the rider only uses upright poses: a running, jumping or lunging one would leave standing legs showing.

## Taking blows

The rider's defences are applied to half of the blow and, if any of it gets through, the mount takes the
other half. A parry or block therefore protects both. The rider is thrown by a broken guard, by defeat, by
a heavy blow unless the mount is steadfast, and when the mount's health runs out, which makes it bolt. A trait
can spare the rider the first and third.

## Charging

Trampling needs a gallop at near full speed and hits each enemy at most once a second. The saddle charge
bonus is for warriors only and uses the same speed.

## Where the mount is

`Game` tracks the one left standing where the rider got off, shown only in that level. The paddock shows
every animal except the one that has been taken out. Choosing from the paddock always gives a fresh one.
Which mount is chosen lasts until the game is closed.
