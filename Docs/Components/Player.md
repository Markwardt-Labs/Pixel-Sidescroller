# Player

`Player`, `PlayerMotor`, `PlayerAnimator` and `PlayerSheet`: turning input into movement and frames.

## Jump forgiveness

A jump is honoured for a short time after walking off a ledge, and a press made just before landing is
remembered. Releasing the button while rising cuts the remaining upward speed once.

## Swings

A swing on the ground stops the player and blocks jumping; in the air it leaves movement alone. The
facing direction is locked until the swing ends. The animator takes the swing's progress from the motor,
so frames cannot drift out of step with it.

## Sheet anchor

Frames are 128x96 with the feet at the middle of the bottom edge, which is the body's origin. The sprite is
mirrored around that point to face left.
