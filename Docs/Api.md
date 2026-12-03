# API

This is a game, not a library: everything is internal to the one `PixelSidescroller` assembly. This
document covers the design and flow of its shape.

## Shape

`GameServices` is the composition root, an autoload that registers the player's tuning (`PlayerSettings`),
the playable scene and the three inputs; classes named `Thing` implementing `IThing` are registered by
convention. Nodes are the glue between the engine and plain classes that hold the rules: `Player` moves
a body using `IPlayerMotor` and picks its frame with `IPlayerAnimator`, `Npc` walks with `IPatrol`, and
`Game` joins the `Level` and the `Player`.

## Flow

1. `Boot` opens the game scene.
2. `Game` limits the camera to the level and puts the player on the spawn point.
3. Each physics step `Player` reads the inputs into a `PlayerCommand`, asks the motor for a velocity,
   moves, and asks the animator for a frame.
4. `Game` moves the respawn point forward as checkpoints are passed, and returns the player to it after a
   fall below the level.

## Level contract

A level is a scene whose root is a `Level` with its pixel size, a `Spawn` marker and a `Checkpoints` node
of markers. Markers sit on the ground, because they are where the player's feet are placed.
