# Player

`Player`, `PlayerMotor`, `PlayerAnimator` and `PlayerSheet`: turning input into movement and frames.

## Jump forgiveness

A jump is honoured for a short time after walking off a ledge, and a press made just before landing is
remembered. Releasing the button while rising cuts the remaining upward speed once.

## Leaping from a sprint

A jump taken once a sprint has outpaced a run starts 8% faster upward and holds the sprint's speed until it
lands, since sprinting itself only happens on the ground and the speed would otherwise fade at once. Letting
go of the direction, turning back or an action that slows or pushes gives the speed up. The extra height
stays just under three tiles, so it opens no ledge to a sprinter alone. A gallop is not affected: the mount
keeps its speed and sets its own jump.

## Limits from actions

The motor knows nothing of moves. The move set hands it a `Movement` each step saying how fast, whether
rooted, jumping or turning is allowed, and any forward push, as for a lunge.

## Poses

The animator is given the move set's pose and how far through it is, so frames cannot drift out of step
with the move. A combo blow picks its frame by the same `SwingBeats` that time the hit.

A raised guard that moves along the ground has a walk of its own. Its frames follow the ground covered, not the clock:
the feet stay planted whatever slows or hurries the player, and the stride runs backwards when backing away, since a
guard cannot turn. A rider's mount does the walking, so the rider keeps the standing guard.

A warrior's or rogue's blow struck off the ground has pictures of its own, since the standing swing's feet are planted:
an overhead chop over tucked legs, or out of a sprinting leap a flying lunge with the legs split. Which of the two is
settled by the speed as the blow begins, so letting go partway does not swap them, and a blow still under way on landing
finishes as the standing swing. Only the picture differs; the hit is the move set's.

## Changing the weapon over

While the weapon is coming out or going away, the legs pick the frame (standing, running, creeping or airborne)
and the move's progress picks which of the three pictures, played backwards to put it away. At any other time a
put away weapon only shifts the usual frame on to its twin in the sheet.

Equipping another weapon keeps the old sheet until the move set has the weapon away, then wears the new one and the
weapon is taken out of its own place.

## Sprinting

A sprint has its own row of frames rather than a faster run. The animator chooses it by speed, not by the
key held, so it drops back to the run by itself when stamina runs out or a wall stops the player. A rider's
frames are picked as if standing still, so a gallop never shows it.

## Camera

Drawing the bow or calling a volley slides the view toward where it is shot, because both reach past half a screen.
The cursor stays put on screen, so the bow follows it through the slide.

## Sheet anchor

Frames are 128x96 with the feet at the middle of the bottom edge, which is the body's origin. The sprite is
mirrored around that point to face left.
