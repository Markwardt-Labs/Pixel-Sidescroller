# Fishing

`Angler`, `FishingSpot`, `FishingLine`, and the part of `Game` that joins them.

## Reading the float

Waiting for one prompt would be no game, so the float is nibbled before it is bitten. A nibble dips it a unit
and a bite drags it under with a mark over the head; pulling at anything but a bite starts the wait again.

## Standing still

The line lasts only while the player stands where they cast it. Moving, jumping, swinging, being hurt or the
menu key takes it in, so no move set or enemy has to know about fishing. The key that takes in the line does not
also open the menu.

## Out of the way

The water of a bank lies along the bottom of the view, so the heads-up display is hidden while the line is out
and the prompt is raised clear of the water.

## Drawn in code

The rod and line run from the weapon hand of the frame being shown to a spot on the water, which no sprite sheet
could do, so they are drawn unit by unit. The weapon is put away first, as the move set does it, and that one
change of pose is not taken as moving.

## What is kept

Catches are ordinary items. How often each has been caught is a level in the satchel's upgrades under a `catch:`
name, which is what marks a first one.
