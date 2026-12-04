# Customization

`WardrobePage`, `Customizer`, `Appearance`, `Outfitter`, `HeroComposer`, `HeroDepth`, `Palette`, `BodyAnchors`,
`HipAnchors`, `ShieldAnchors`, `Archer` and `BowSketch`: choosing and drawing the player's look. The wardrobe chooses body, colors, skin and
hair only; the weapon, shield, outfit and hat of an `Appearance` are whatever is equipped.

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
masculine sheet being nothing but the script's source. An appearance whose outfit does not fit, whether equipped,
saved or received, is drawn in the tunic, keeping its body.

## Color markers

In body and hair art, a pixel with alpha 254 is a marker: red / 40 is the zone (1 skin, 2 outfit color,
3 trim color, 4 weapon hand, 5 hair, 6 flushed skin) and green is the shade, 0 darkest to 4 lightest with 2 the
chosen color. Flushed skin has no shades: there 0 is a blush and 1 the lips, both mixed from the skin color so that
they suit every tone. All other pixels are drawn unchanged. The textures must stay losslessly imported or the markers are lost.
The weapon hand takes the skin color, or gauntlet grey in armor.

## Arm marks

Body art is a flat picture per pose, so it also marks which pixels are the near arm and which the far one, for other
things to be layered between them and the rest of the body: a marker pixel by a blue of 254 (near) or 253 (far)
instead of 255, any other pixel by an alpha of 253 (near) or 252 (far). Nothing in the art itself tells an arm from the
torso (sleeve and shirt are often one color, and the lines between them have gaps), so `Arms` in
`Scripts/MakeSprites.cs` works it out:

- The near arm is outlined by hand, from the head anchor, in each outfit and pose where something could cross it. In
  the swings made with that arm, the weapon hand is marked near too.
- The far arm only shows where nothing is in front of it. It is whatever joins its hand within a band beside the torso
  without crossing a line, with outlines by hand where that cannot find it (a sleeve swung back, a gauntlet).

## The right hand

The weapon stays in the right hand, which is the near one facing right and the far one facing left. Poses are drawn,
all but a few strikes, with it in the far hand, so:

- Facing right, every pose has to be made again. `RightHand` in `Scripts/MakeSprites.cs` does it, into the rows under
  the drawn ones: the arm that was near goes behind the body, shaded, the body is filled in where it was, and an arm in
  the outfit's sleeve is drawn from the near shoulder to where the weapon already is. Anchors and weapon art therefore
  serve both hands. A pose showing one arm only just has it marked near.
- Facing left, the drawn poses are used, except that `PlayerSheet.Plan` puts another cut of much the same shape in
  place of each strike drawn with the near arm.

With empty hands and no shield, or the weapon put away, the drawn poses serve both ways.

## The other hand

A shield or a two-handed weapon needs the left arm somewhere else than where the drawn poses have it. `RightHand.Brace`
in `Scripts/MakeSprites.cs` makes every pose again for each, in sheets of their own (`Body*Shield`, `Body*Grip`) laid
out as the plain ones: the arm is taken off, the body filled in, and a new one drawn from the shoulder, in front of the
body facing left and behind it facing right. Head and weapon hand stay as they were, so hair, hats, weapons and anchors
serve all three.

- The shield arm reaches to the point `ShieldAnchors` gives for the pose, which the script reads from the C# source, so
  that arm and shield cannot disagree.
- A gripping hand takes the haft behind the weapon hand, or ahead of it where that is out of reach. The great weapons
  all take the longsword's angle in every frame, so one set of poses holds any of them.
- Running, jumping, creeping, sprinting and lunging low, the drawn arm is thrown out or back and runs into the
  shoulders where it cannot be taken off cleanly. It is left as drawn, with the shield on its hand, so a great weapon
  is then held in one hand.

`HeroComposer` draws from the posed sheet only while the weapon is out (`FramePlan.Braced`), and still measures the
body from the plain one.

## Layer order

Every part is drawn at a `HeroDepth`, and covers only what is farther than it, so the order parts are put on the canvas
in makes no difference. The rule is where the part would be in space, seen from the viewer's side: a new part of a
figure is given its place in that enum, never layered by drawing it at the right moment. From the farthest: a weapon
passing behind the figure; a shield on the far arm; the far arm; what is worn between that arm and the body; the body;
what is worn on the near hip; hair and hat; the weapon held out by the far hand, and that hand wrapped round the grip;
the near arm; a shield on it; the weapon in the near hand, and that hand wrapped round the grip.

A shield on the arm therefore shows its back from behind the figure facing right, and its face in front of the figure
facing left. Its art (`Shield*`) holds both pictures, and three of it slung, one for each lean of the back.

Facing left, a weapon passes behind in the wound-up frames of a swing, throughout the run and throughout the sprint, as
the far hand holds it and the legs and the near arm pass in front (a great weapon stays in front on the move, where the
other hand is on it); otherwise it is drawn over the body it reaches past,
but still under the near arm. Facing right, it and its hand are in front of the near arm: a weapon is never behind the
arm that holds it. A hat hides the rows of hair above its brim. Where that would leave
the rest hanging in the air, as with a ponytail cut off from its tie, the hair image holds a second picture beside the
first, drawn for wearing under such a hat. The crown hides nothing and sits on the first one.

## Weapons put away

Axe, spear, hammer, staff, bow and the great weapons are slung on the back; sword and dagger hang in a scabbard at the
hip, and the empty scabbard stays there while they are out. A shield put away rides on the back too, over any weapon
there. Each has its own art (`Stow*`) of two pictures side by side, put away and left
behind. A weapon on the back is pinned to the spine from the pose's head position, and slants as the back bends
(`PlayerSheet.Lean`): its art has a row upright, one tipped for walking and creeping, and one tipped much further for
sprinting, which also sits higher and farther back to stay on the back and out of the legs. The script turns the upright
picture for these, except for the spear and staff, whose thin shafts break up when turned: they take angles drawn in
their weapon sheets, and for the great weapons, which are drawn afresh at each angle. A belt does not stay put under the head: a
body that leans, folds or squats carries it well back and up from where it is standing. So `HipAnchors` records, for
every pose of every outfit, where the mouth of the scabbard sits, and whether it trails: the art of a hip weapon has a
second row, nearly level, for crouched, bent and sprinting poses, where a scabbard hanging as it does standing would
cut through the legs. A figure joined from two poses takes the anchor of the upper one.

A weapon on the back lies between the far arm and the body, whichever way the figure faces. A scabbard hangs at one hip
only. Facing right that is the near side, in front of the body and behind the near arm. Facing left it is the far side,
behind the body and in front of the far arm; a blade just leaving it is at the same depth. A hand taking hold of a
weapon put away is wrapped round it on either side.

The composed sheet holds every pose with the weapon in hand, every pose again with it put away, then the three
pictures of changing it over for each way the legs can be (standing, each running, crouching and creeping frame,
airborne). `PlayerSheet.Plan` says what every frame is made of. No poses were drawn for this: the arms and torso of
existing swing and cast poses are laid over the legs of whatever is going on, which is why a weapon can be drawn on
the run. Keeping low, only the weapon changes places. Over standing legs, the tunic and robe keep the upper pose a
couple of rows below the waist, or the hand hanging beside those legs would show as a third one; armor and the dress
would gape if they did. For a few rows under the waist neither pose may spread much wider than the waist itself, and
the cut edge is outlined, so that no stub of one sticks out past the other; a hand hanging below the join is kept
whole.

Two pictures are borrowed where a pose's own would not show. A dagger comes out point up, since trailing from its
sheath it is wholly hidden. Where the hand ends up almost on the floor (slumping, finishing and one follow-through),
axes, hammers, staffs, spears and the great weapons are held out level, or their heads would fall outside the frame.

All of that is in the sheet twice, for facing right and then for facing left, because mirroring a picture would
carry the weapon to the other hand and the scabbard to the other hip; with empty hands, no shield and nothing at a hip
the second half is a copy. Facing left is still drawn
mirrored, from the second half (`PlayerSheet.Facing`). Everything else, co-op reports included, counts frames
without regard to the way faced.

## Composing off the main thread

Art is read and the texture made on the main thread, but the stacking runs on a worker, since two sheets per
change would otherwise stall the game. Several changes can be in flight; only the latest one is worn.

## Riders

The seated sheet draws the body only above the waist, then a seated-legs image (`Seat*`, in the same color
markers) joined at the middle of the clothing there, and the near arm is drawn over those legs, which its hand hangs in
front of. Hair, hat and weapon are drawn as for a standing figure.

Seated boots hang lower than standing feet, so the whole rider is put together `PlayerSheet.RiderRise` rows higher in
its frame and the player draws it that much lower. Without that the soles are cut off at the edge of the cell.

## Anchors

Each body frame records where its head and weapon hand are, because they move with the pose. Hair and hats
attach at one point of their image, and weapon sheets hold one frame per body frame, already turned to that
frame's angle, so nothing is rotated at run time. The bow's frames are drawn bent and strung to match the
archery poses.

## Aiming a bow

No set of frames covers every angle, so a bow aimed freely is put together as it is asked for: the archer's stance
without arms (`Body*Aim`, made by `RightHand.Unarm` in the script), then hair and hat, then arms, bow and arrow drawn
unit by unit by `BowSketch` along the aim, in the outfit's sleeves and at the usual depths. A near arm raised past the
face passes behind it. A rider turned to shoot behind has everything above the saddle mirrored over unmirrored legs.
`ArcherSprite` shows the result in place of the sheet's sprite, for the player and for other players alike. The sheet's
own bow frames still serve the Hawk Shot, a volley, and any figure whose pictures are not yet loaded.

The weapon stays in one hand on the move, and that hand stays in front of the body. The marker for the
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
