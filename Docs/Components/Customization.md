# Customization

`CustomizeScreen`, `Customizer`, `Appearance`, `Outfitter`, `HeroComposer`, `Palette`, `BodyAnchors` and
`AppearanceStore`: choosing, drawing and keeping the player's look.

## Color markers

In body and hair art, a pixel with alpha 254 is a marker: red / 40 is the zone (1 skin, 2 outfit color,
3 trim color, 4 weapon hand, 5 hair) and green is the shade, 0 darkest to 4 lightest with 2 the chosen color.
All other pixels are drawn unchanged. The textures must stay losslessly imported or the markers are lost.
The weapon hand takes the skin color, or gauntlet grey in armor.

## Layer order

Body, hair, hat, weapon, then the weapon hand again so that it wraps the grip. The weapon is instead drawn
first, behind everything, in the wound-up frames of a swing, when its hand swings back in the second half of the
run, and throughout the sprint. The bow is a weapon sheet like any other, but belongs to
the ranger and is not offered on the screen. `Game` composes the sheet with whatever the style carries; the
screen's preview shows the chosen melee weapon. A hat hides the rows of hair above its brim.

## Composing off the main thread

Art is read and the texture made on the main thread, but the stacking runs on a worker, since two sheets per
change would otherwise stall the game. Several changes can be in flight; only the latest one is worn.

## Riders

The seated sheet draws the body only above the waist, then a seated-legs image (`Seat*`, in the same color
markers) joined at the middle of the clothing there. Hair, hat and weapon are drawn as for a standing figure.

## Anchors

Each body frame records where its head and weapon hand are, because they move with the pose. Hair and hats
attach at one point of their image, and weapon sheets hold one frame per body frame, already turned to that
frame's angle, so nothing is rotated at run time. The bow's frames are drawn bent and strung to match the
archery poses.

The weapon stays in one hand, the far one, on the move: it is carried forward in the first half of the run, swings
back with the weapon trailing in the second half, and pumps in front of the body in the sprint. The marker for
the weapon hand and the anchor follow that hand in every one of those frames, not whichever hand is in front.

## Screen input

The screen ignores input in the physics step it opens, and the game resumes the player one step after it
closes, so that one key press is never read as both a menu action and a game action.

## Saving

The appearance is written as JSON under `user://` when the screen closes, with choices stored by name. A
missing, damaged or unrecognised file gives the starting appearance.
