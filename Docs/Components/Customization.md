# Customization

`CustomizeScreen`, `Customizer`, `Appearance`, `Outfitter`, `HeroComposer`, `Palette` and `BodyAnchors`:
choosing and drawing the player's look.

## Two figures

Each outfit has a masculine and a feminine body sheet, and the choice of body only picks between them. The feminine
sheet is the masculine one reshaped by a script (shoulders and arm, waist, bust, face, and hips under the tunic),
pose by pose, so it never has to be drawn or animated separately. The head's crown and the hands stay exactly where
they are: both figures share one set of anchors, and every hairstyle, hat, weapon and seat fits both. Where an arm
or the lean of a pose hides the chest or waist, that pose is left alone there.

## Color markers

In body and hair art, a pixel with alpha 254 is a marker: red / 40 is the zone (1 skin, 2 outfit color,
3 trim color, 4 weapon hand, 5 hair) and green is the shade, 0 darkest to 4 lightest with 2 the chosen color.
All other pixels are drawn unchanged. The textures must stay losslessly imported or the markers are lost.
The weapon hand takes the skin color, or gauntlet grey in armor.

## Layer order

Body, hair, hat, weapon, then the weapon hand again so that it wraps the grip (a weapon put away is covered
under its own heading). The weapon is instead drawn
first, behind everything, in the wound-up frames of a swing, throughout the run and throughout the sprint. On the run
the dagger is the exception, drawn in front as it would vanish behind the body, and the bow goes behind only as its
hand swings back. The bow is a weapon sheet like any other, but belongs to
the ranger and is not offered on the screen. `Game` composes the sheet with whatever the style carries; the
screen's preview shows the chosen melee weapon. A hat hides the rows of hair above its brim.

## Weapons put away

Axe, spear, hammer, staff and bow are slung on the back, drawn behind the body; sword and dagger hang in a
scabbard at the hip, drawn over it, and the empty scabbard stays there while they are out. Each has its own art
(`Stow*`) of two pictures, put away and left behind, pinned to the torso from the pose's head position.

The composed sheet holds every pose with the weapon in hand, every pose again with it put away, then the three
pictures of changing it over for each way the legs can be (standing, each running, crouching and creeping frame,
airborne). `PlayerSheet.Plan` says what every frame is made of. No poses were drawn for this: the arms and torso
of existing swing and cast poses are laid over the legs of whatever is going on, which is why a weapon can be
drawn on the run. Keeping low, only the weapon changes places.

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
back in the second half, and pumps in front of the body in the sprint. The marker for the weapon hand and the anchor
follow that hand in every one of those frames, not whichever hand is in front.

Only the hand travels on the run: the weapon faces one way all through the stride, as a held weapon does. So every run
frame borrows one picture from another pose (staff and spear upright, blades pointed ahead) rather than the one drawn
for it; the bow's run pictures already agree.

## Screen input

The screen ignores input in the physics step it opens, and the game resumes the player one step after it
closes, so that one key press is never read as both a menu action and a game action.
