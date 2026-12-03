# Architecture

## Rules apart from nodes

Movement, move sets, vitals, enemy senses and wits, animation choice and patrolling are plain classes fed
with values, so they can be tested without a scene. Nodes only read input, call them and apply the result.

## Levels are authored scenes

The level is a `TileMapLayer` and sprites saved as a scene rather than built from data at run time, so it
can be reshaped with Godot's own tile painting tools.

## Locations are swapped, not rebuilt

Every location is its own scene, instantiated once. Going through a door takes one level out of the tree
and puts another in, so only one is simulated and drawn and all share one set of coordinates. A level
keeps its state while out of the tree, though patrols restart because their services are injected anew.

## Rooms are painted backdrops

The cottage and tavern are one picture each with props on top and plain collision boxes for floor and
walls. A room has no terrain to reshape, and a painted wall holds far more detail than tiles. The cave is
terrain to climb, so it is a tile map.

## The picture fits whatever it is shown in

The game is laid out on a 640x360 canvas, one art pixel per canvas unit, with nearest filtering and sprites
snapped to units. It grows or shrinks to the largest 16:9 area of the window, with bars only where the shapes
differ. Away from whole multiples some art pixels come out a screen pixel wider than their neighbours, which
is preferred to the wide borders of whole-number scaling: a maximized window on a 1920x1080 screen is just too
short for three times. It opens fullscreen, where the common 16:9 screens are whole multiples or close.
Physics interpolation is on so that motion stays smooth on displays faster than the physics rate.

## A sharp interface over a pixel world

The canvas is drawn straight at the screen's resolution (`canvas_items` stretch) rather than rendered small
and enlarged, so text and panels are smooth while snapping keeps sprites on the same grid as before. The
alternative, a separate low resolution viewport for the world, would need no care in drawing it but would
put every label over the world on the wrong side of the divide. The price is that nothing in the world may
rely on the screen being coarse: rotated or smoothly drawn things are drawn unit by unit instead.

## The character is composed into one sheet

Outfit, hair, hat and weapon are separate art, stacked and colored into a single texture when a choice
changes. The player stays one sprite with one frame index, so layers cannot fall out of step, facing the other
way is a mirrored sprite and a second set of frames, physics interpolation needs no care, and drawing costs
the same whatever is worn. Composing takes a moment per change, which only happens in the wardrobe, on a change of
style and at startup.

## Colors are markers, not tints

Skin, hair and clothes are stored as pixels naming a color zone and a shade level, and the composer writes
the chosen color at that shade. Tinting a grey layer would need one image per zone per outfit and could
not make both pale and dark colors shade well.

## Dialogue is data

What characters say is one JSON file rather than code or scenes, so writing and rewording need no
rebuild of logic and every conversation can be checked together by a test. The format has only lines,
replies and links, and nothing in it reads or changes the game. What depends on the game is added over it
in code.

## Quests are data

Each quest's task, words and reward are one entry of another JSON file, with only three sorts of task
(gather, defeat, visit). A new errand needs no code, and tests check that everything it names exists.

## Combat resolves in one place

Moves do not touch the world. The move set returns events, and `Battlefield` is the only thing that applies
them, so what a blow does to whom (sneak bonuses, parries, noise) is written once. Hits are rectangle tests
in code rather than physics areas: there are few combatants, the rules need to run in a known order within
a step, and tests can place things exactly.

## Enemies are not physics bodies

An enemy walks a stretch of flat ground worked out from the tile map when it is placed, never jumps and
does not block the player. That avoids pathfinding and bodies pushing each other, at the cost of enemies
that cannot follow the player across ledges.

## A rider is the same character, seated

Mounted, the player is still one body with one move set. The mount is a second sprite behind the rider, and
the rider's sheet is composed like the standing one with the legs below the waist swapped for seated ones.
Every outfit, weapon, hat and attack therefore works in the saddle without art of its own per mount. The
collision shape does not grow, so a rider cannot get wedged where a walker fits.

## Menus are lists of rows

The anvil, cauldron and satchel are plain classes that describe themselves as rows with a value, a detail
text and what choosing does. One pane draws any of them, so their rules are tested without a screen and a
new kind of workbench needs no new interface work.

## Crafting is data

Items, recipes, upgrade costs and loot are one JSON file, checked as a whole by tests: nothing may refer to
an unknown item, and everything asked for must be obtainable. What potions and upgrades do is code, chosen
by an effect or stat named in the file.

## Sounds and music are synthesized

Effects and music are made by scripts rather than recorded or downloaded, so there is nothing to license or
credit and every one can be retuned. The price is a plain, retro voice.

## Generated art reduced to a pixel grid

Images from a generator only imitate pixel art: edges drift off the grid and details change between
frames. Each sheet was keyed, resampled onto a true grid and given a limited palette. Standing loops are
made from a single frame with the upper body dipping a pixel, and the campfire, torch and cat keep one
fixed body, so that nothing shimmers. Walking loops of enemies and mounts are likewise cut from one frame, the
legs swung from the hip under a rigid body, and heads that should not change (the hero's, and walking
villagers') are one drawing stamped on every pose. A script does this, so it can be repeated and tuned. Shapes
simple enough to describe, like the slime, are drawn by the script outright, and the mimic is cut from the
treasure chest it imitates.

## Night is a tint and lights, by the wall clock

Night is one tint over the world with 2D lights punched back into it, rather than second sets of art. A light's
falloff is a few flat rings, so that it is as hard edged as what it falls on. The time of day is read from the
clock, as rain is, so it needs no state, no saving and nothing sent between players.

## Multiplayer gives each machine what it can answer soonest

Every player runs their own character, so controls never wait on the network, and each occupied level has one
simulator among the players in it rather than all being simulated by the host, which only ever has its own
level in the tree. The price is that players are trusted about themselves, which suits a game played between
friends. Delivery is the engine's ENet, which already offers reliable and sequenced channels over UDP, and
messages are Protobuf so that their shape is written once and checked by the compiler.

