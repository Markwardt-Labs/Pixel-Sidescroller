# Customization

`WardrobePage`, `Customizer`, `Appearance`, `Outfitter`, `HeroComposer`, `Palette`, `BodyAnchors` and
`HipAnchors`: choosing and drawing the player's look.

## Two figures

The choice of body picks which figure's sheet of the outfit is drawn. A feminine sheet is the masculine drawing
reshaped by a script (shoulders and arm, waist, bust, face, and hips under the tunic), pose by pose, so it never has
to be drawn or animated separately. The top of the head and the hands stay exactly where they are: both figures share
one set of anchors, and every hairstyle, hat, weapon and seat fits both. Where an arm or the lean of a pose hides the
chest or waist, that pose is left alone there, as is the face where a hand covers it or the head tips over.

Both figures have one face design. The feminine one keeps the masculine eye, at its size, with a softer brow, a blush,
small lips and a softer jaw: at this scale a pixel or two more eye reads as a different art style, and one more dark
pixel along the brow as a heavy eyebrow. Hair stays off the front of the face below the brow, where it would join the
profile and turn the mouth into a snout.

Outfits are not all for both figures: `Outfit.Fits` says who can wear one, and the dress is feminine only, its
masculine sheet being nothing but the script's source. The wardrobe offers what fits the chosen body. Switching to a
body that cannot wear the outfit puts on the tunic and sets the outfit aside, to return on switching back unless
another was chosen meanwhile. A saved or received appearance that does not fit becomes the tunic too, keeping its
body.

## Color markers

In body and hair art, a pixel with alpha 254 is a marker: red / 40 is the zone (1 skin, 2 outfit color,
3 trim color, 4 weapon hand, 5 hair, 6 flushed skin) and green is the shade, 0 darkest to 4 lightest with 2 the
chosen color. Flushed skin has no shades: there 0 is a blush and 1 the lips, both mixed from the skin color so that
they suit every tone. All other pixels are drawn unchanged. The textures must stay losslessly imported or the markers are lost.
The weapon hand takes the skin color, or gauntlet grey in armor.

Body art also marks its outer arm, the one drawn in front of the torso, where a scabbard at the hip can reach it: a
marker pixel by a blue of 254 instead of 255, any other pixel by an alpha of 253. Nothing in the art itself tells
that arm from the torso (sleeve and shirt are often one color, and the lines between them have gaps), so `Arms` in
`Scripts/MakeSprites.cs` holds an outline of it, drawn by hand from the head anchor, for each outfit and each pose in
which the two cross. The weapon hand is never part of it, being on the far side.

## Layer order

Body, hair, hat, weapon, then the weapon hand again so that it wraps the grip (a weapon put away is covered
under its own heading). The weapon is instead drawn
first, behind everything, in the wound-up frames of a swing, throughout the run and throughout the sprint, as the
far hand holds it and the legs and the free arm pass in front. The bow is a weapon sheet like any other, but belongs to
the ranger and is not offered in the wardrobe. `Game` composes the sheet with whatever the style carries; the
wardrobe's preview shows the chosen melee weapon. A hat hides the rows of hair above its brim. Where that would leave
the rest hanging in the air, as with a ponytail cut off from its tie, the hair image holds a second picture beside the
first, drawn for wearing under such a hat. The crown hides nothing and sits on the first one.

## Weapons put away

Axe, spear, hammer, staff and bow are slung on the back, drawn behind the body; sword and dagger hang in a
scabbard at the hip, and the empty scabbard stays there while they are out. Each has its own art (`Stow*`) of two
pictures, put away and left behind. A weapon on the back is pinned to the spine from the pose's head position. A belt
does not stay put under the head: a body that leans, folds or squats carries it well back and up from where it is
standing. So `HipAnchors` records, for every pose of every outfit, where the mouth of the scabbard sits, and whether
it trails: the art of a hip weapon has a second row, nearly level, for crouched, bent and sprinting poses, where a
scabbard hanging as it does standing would cut through the legs. A figure joined from two poses takes the anchor of
the upper one.

A scabbard hangs at one hip only, between the body and the outer arm. Facing right that is the near side: it is drawn
over the body, and the outer arm is drawn again over it. Facing left it is on the far side, in the background: it is
drawn first so that the body covers it, then once more wherever it crosses the outer arm, which is behind it from
here. A blade just leaving the scabbard is layered the same way.

The composed sheet holds every pose with the weapon in hand, every pose again with it put away, then the three
pictures of changing it over for each way the legs can be (standing, each running, crouching and creeping frame,
airborne). `PlayerSheet.Plan` says what every frame is made of. No poses were drawn for this: the arms and torso of
existing swing and cast poses are laid over the legs of whatever is going on, which is why a weapon can be drawn on
the run. Keeping low, only the weapon changes places. Over standing legs, the tunic and robe keep the upper pose a
couple of rows below the waist, or the hand hanging beside those legs would show as a third one; armor and the dress
would gape if they did.

All of that is in the sheet twice, for facing right and then for facing left, because mirroring a picture would
carry the scabbard to the other hip; with nothing at the hip the second half is a copy. Facing left is still drawn
mirrored, from the second half (`PlayerSheet.Facing`). Everything else, co-op reports included, counts frames
without regard to the way faced.

## Composing off the main thread

Art is read and the texture made on the main thread, but the stacking runs on a worker, since two sheets per
change would otherwise stall the game. Several changes can be in flight; only the latest one is worn.

## Riders

The seated sheet draws the body only above the waist, then a seated-legs image (`Seat*`, in the same color
markers) joined at the middle of the clothing there, and the outer arm is drawn again over those legs, which its hand
hangs in front of. Hair, hat and weapon are drawn as for a standing figure.

Seated boots hang lower than standing feet, so the whole rider is put together `PlayerSheet.RiderRise` rows higher in
its frame and the player draws it that much lower. Without that the soles are cut off at the edge of the cell.

## Anchors

Each body frame records where its head and weapon hand are, because they move with the pose. Hair and hats
attach at one point of their image, and weapon sheets hold one frame per body frame, already turned to that
frame's angle, so nothing is rotated at run time. The bow's frames are drawn bent and strung to match the
archery poses.

The weapon stays in one hand, the far one, on the move, and that hand stays in front of the body. The marker for the
weapon hand and the anchor follow it in every frame, not whichever hand is in front.

A person walking with something in hand does not swing it behind them, so running armed has a row of poses of its own:
the run's legs and free arm, with the weapon arm held low in front, swaying a few pixels against the stride. The
weapon is held as it is standing, one picture all the way through, so it neither turns nor changes grip between
standing and moving. With empty hands, or the weapon put away, the run swings both arms. A script draws the row from
the run (`Carrying` in `Scripts/MakeSprites.cs`): it takes the far arm off each frame, wherever the run threw it, and
puts the forward forearm of one frame in its place.

Walking behind a guard has its own row too, drawn by `Guarding` in the same script. Above the waist it is the standing
guard, sinking a pixel as each foot comes down, so the weapon is the standing guard's picture throughout. Below are six
frames of a short step: the guard's own boot, moved whole, under legs drawn afresh, or under the skirt of a robe or
dress. The far leg is shaded so that the two can be told apart as they pass.

Striking in mid-air has a row too, six frames put together by `Leaping`: each is the upper body of one drawn swing set
belt on belt on the legs of one frame of the jump (the first three) or the sprint (the last three). The weapon, head
and hip anchors follow the upper body, so the weapon art is that pose's own and nothing new is drawn for any weapon.
