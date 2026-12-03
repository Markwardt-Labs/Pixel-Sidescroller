# Customization

`CustomizeScreen`, `Customizer`, `Appearance`, `Outfitter`, `HeroComposer`, `Palette`, `BodyAnchors` and
`AppearanceStore`: choosing, drawing and keeping the player's look.

## Color markers

In body and hair art, a pixel with alpha 254 is a marker: red / 40 is the zone (1 skin, 2 outfit color,
3 trim color, 4 weapon hand, 5 hair) and green is the shade, 0 darkest to 4 lightest with 2 the chosen color.
All other pixels are drawn unchanged. The textures must stay losslessly imported or the markers are lost.
The weapon hand takes the skin color, or gauntlet grey in armor.

## Layer order

Body, hair, hat, weapon, then the weapon hand again so that it wraps the grip. In the wound-up frame of a
swing the weapon is drawn first, behind everything. A hat hides the rows of hair above its brim.

## Anchors

Each body frame records where its head and weapon hand are, because they move with the pose. Hair and hats
attach at one point of their image, and weapon sheets hold one frame per body frame, already turned to that
frame's angle, so nothing is rotated at run time.

## Screen input

The screen ignores input in the physics step it opens, and the game resumes the player one step after it
closes, so that one key press is never read as both a menu action and a game action.

## Saving

The appearance is written as JSON under `user://` when the screen closes, with choices stored by name. A
missing, damaged or unrecognised file gives the starting appearance.
