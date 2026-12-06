# Usage

## Reshaping the level

Open `Scenes/Level.tscn`, select `Terrain` and paint with the tiles of `Assets/Terrain/Terrain.tres`.
The atlas holds grass surface tiles (top row), soil edges and fill, and one-way planks (bottom row).
A pit also needs a sprite under `Water` in each empty column. Change the level's `Size` if it grows.

## Adding a location

Add a value to `Location`, a scene whose root has `Level.cs`, a key in `SceneKeys` registered in
`GameServices.Configure`, and a property for it on `Game` that is loaded in `_Ready`. Then add a `Door` in
each of the two scenes, each naming the other as its destination. In `WorldGeography`, make a building, cave or the
like a zone of the area it is in (with a landmark and a path to it if it stands apart), and only a major area cut off
from the rest a site of its own. Rooms are 360 pixels tall with their floor
collision at `y = 316`.

## Connecting areas

Add a `Location` for the wilderness at the end of the enum and a `Road` to `AreaNetwork`, naming the two areas, west
and east, and the door in each that leads into it. Give those doors the wilderness as their destination, arriving
at its door `West` from the western area and `East` from the eastern one. A new area also goes in the network's
`Areas` and `Name`, among the scenes `Game.Generate` builds from, and in `WorldGeography`, with the bends of its
road.

## Changing the world map

Areas, their zones, the bends of each road and path, the river, the pools, the rocks and the patches of ground are
numbers in `WorldGeography`, in art pixels of the 1360x720 map. Keep areas well apart, and each small enough, with its
zones and name, to be seen whole between the strips for the tabs and keys (640x256).

The art in `Assets/Map/` comes from the City-Builder project. To take other tiles or figures from it, change
`Scripts/ImportMapArt.cs`, run `dotnet run --file Scripts/ImportMapArt.cs -- ../City-Builder` and reimport. A
changed landmark needs its bounds to match.

## Reshaping the cave

Paint `Terrain` in `Scenes/Cave.tscn` with `Assets/Terrain/CaveRock.tres`. In the rock atlas, each 4x4
block repeats the same stone with a different set of exposed edges: the block at column `c`, row `r` has
edges `m = c + 4r`, adding 1 for open above, 2 below, 4 left and 8 right.

## Changing what players tell each other

Add the message to `Source/Network/Protocol.proto` and a case for it in `Packet`'s `oneof`; the build
generates the code. Choose its channel and delivery in `CoopSession`, handle it in `CoopSync` (both for the
host passing it on and for whoever receives it), and raise the session's version.

## Adding a buried cache

Add a `Node2D` with `Cache.cs` under a level's `Caches` node, on flat ground, with a unique `Id`, the `Coins` and an
`Item` with its `Amount`, and a child `Sprite2D` named `Sprite` using `Assets/Props/Cache.png` (2 `Hframes`,
`Centered` off, offset `(-12, -11)`, hidden). The hound only smells one it can walk straight to, so leave level
ground around it.

## Adding a roof

A building that people stand inside is only scenery to the rain. Add a `ReferenceRect` under the level's `Shelters`
node over the space beneath its roof, and no drops are drawn there.

## Adding a garden bed

Add a `Marker2D` with `GardenBed.cs` under a level's `Garden` node, at the height of the props there, with its own
`Id` and a child `Sprite2D` named `Sprite` using `Assets/Props/GardenBed.png` (9 `Hframes`, `Centered` off, offset
`(-16, -44)`). Keep it out of enemies' sight and clear of anything else the use key works. A new crop is an entry
in `Garden.Crops`, with its young frame and its wild plant's art added in `Scripts/MakeSprites.cs` and the new
frame count set on every bed.

## Adding a villager

Add a `Node2D` under `Npcs` with the `Npc.cs` script, placed where the feet go, and give it a child
`Sprite2D` named `Sprite` with a sheet of one row, its `Hframes`, `Centered` off and an offset of
`(-cell width / 2, -cell height)`. Set `PatrolDistance` to make it walk; the sheet must face right.
Set `AnimatesWhileResting` for one that never holds still, like a bat.
Set `Character` to a key of the dialogue file to let the player talk to it.

## Placing books

Add a `Node2D` with `Tome.cs` under a level's `Tomes` node, where the feet go, set its `Trait` and give it a
`Sprite2D` child named `Sprite` with `Assets/Props/Tome.png`, `Centered` off and an offset of `(-11, -21)`. Keep it
40 units or more from anything else the use key works. Each trait has one source, so move it from its old one.

## Placing enemies

Add a `Node2D` with `Enemy.cs` under a level's `Enemies` node, where its feet go, with a child `Sprite2D`
named `Sprite` using a sheet of `Assets/Enemies/` (6 columns, 4 rows, 5 for a frost wolf, a spider, the drowned or Old
Gulper, `Centered` off, offset
`(-cell width / 2, -cell height)`). Set `Kind`, `PatrolRange` and `FacesLeft`, and set the level's `Hostile`.
Bushes or tall grass under a `Cover` node become hiding places. A bat is placed on the ground like the rest
and hangs above it by itself. A spider is placed the same way, under rock high enough
to hang from. Set `Dormant` to keep one out of sight until a boss calls, or `Nocturnal` to
keep it away until night. Enemies walk only
flat ground, so a one-tile step is enough to keep one to its own stretch; `WardedWestOf` or `WardedEastOf` stops
one being attacked from beyond such a step. A kind with `Boss` in its stats gets the boss
bar, music, enrage and call; give it a `Title` in `Enemy`. A new kind also needs its worth in `Progression` and an
entry in `Bestiary`. Champions are picked from whatever is placed; their odds are in `Champions`, what each sort
changes in `EnemyBrain.Crown`.

## Changing a trial

A challenger is an enemy of the pit with `Dormant` set and a `Trial` and `Wave`, both from 1; number a trial's waves
without gaps. Keep bosses that call out of trials. Names, pay and prizes are in `Trials.All`. A new trial needs
only its entry there and challengers numbered with its tier.

## Adding chambers

In `Scenes/Workings.tscn` a chamber is a stretch between a one-tile sill and a gate. Its enemies have `Dormant` set, a
`Chamber` numbered from 1 without gaps in the order they are reached, a `Pack` numbered from 1 for each company that
may hold it, and `WardedWestOf` at the sill. Give its gate that number in `Seals` instead of a `Link`, and a landing
beyond it a door back to the cave, a checkpoint and a boon stone (a `Station` of kind `Altar`). Keep bosses out. What
a chamber adds to the haul is in `Delve`; chambers deeper than its list pay as its last.

## Placing urns, loose rock, springcaps and traps

Each is a `Node2D` with its script and a `Sprite` child, not centred. A pot goes under `Urns` where its base
stands, with `Coins`, perhaps `Item` and `Amount`, and `Look` 1 for the squat jar (offset -10, -24, 4 frames); its
name must differ from the level's plants. A dripstone goes under `Dripstones` exactly at the underside of the rock
(offset -8, -3), with open air below. A springcap goes under `Springs` on the ground (offset -16, -24, 3 frames).
A powder keg goes under `Kegs` on the ground (offset -16, -36, 3 frames). Floor spikes go under `Traps` on level
floor (offset -16, -16, 3 frames), 32 pixels apart for a wider field, with `Delay` set to stagger neighbours.

## Adding a light

Add a `PointLight2D` with `Glow.cs` anywhere in an outdoor level, at the flame or window, and set its `Radius`,
and `Cold` for a pale light. Under an enemy, a child named `Glow` goes out when it falls.

## Redrawing generated frames

`Scripts/MakeSprites.cs` writes some of the art: the stand and walk rows of enemy and mount sheets (from each
sheet's first frame), the skeleton's flinch and fall, the shieldbearer (from the skeleton), the pit's backdrop,
gong, cellar door and keeper (from the blacksmith), the head on every hero body pose (with `BodyAnchors`), the row
of each hero body for running armed, walking behind a guard and striking in mid-air, the feminine hero bodies, the near and far arm marks on every hero body, every hero
body pose again with the weapon in the near hand, every
pose again with the other arm holding a shield and gripping a two-handed weapon (the `Body*Shield` and `Body*Grip`
sheets), the armless stance a bow is aimed from (`Body*Aim`), the greatsword, great axe and halberd (along the
longsword's angles, with its smears) and the shields, the
head of the walking farmer and dog (and the dog's coat), the sitting cat (all but its tail from one frame), the
slime and the ember slime (from the slime), the Slime Queen and her font, the Barrow King's planted boot, the briar, the shellback, the wisp, the spider, the stone golem, the flames and ice laid over enemies, the cobweb, the urns, the powder keg (from the barrel), the floor spikes, the dripstone, the springcap, the mimic (from the treasure chest), the bounty
board, the garden bed, the stars and moon of the night sky, its clouds (cut from `Sky.png`), the
item icons from slime gel on (gear included), everything of Frostfell (the snowbound landscape, ground and growth, the frost wolf
from the dire wolf, the Rime Troll from the brute, Torvald from the miner, and the snow imp, ice and rotten ledge),
everything of the Mirefen (its landscape, ground and growth, bog water, gas and vents, the mire toad, Old Gulper, the
drowned, and Sedge from Gran), everything of the Windspire (its brickwork, wall and contraptions, the tower seen from
the village, its door and rope, the goblin sapper from the snow imp, the Brass Warden from the stone golem and Ansel
from the miner), everything of the Ashlands (its sky, clouds and landscape, ground and growth, lava, flame vents, the
wayside shrine, the cinder hound, pyre imp, Slag Colossus, Orla and their materials), the Icefall, Coast and Glasslands'
people (Sigrun, Ulf, Maren, Pell, Orsolya and Kest, each recolored from a villager), the lighthouse (from the Windspire's tower) and the longhouse and glassworks (re-roofed from the cottage), the Old Workings' winch, boon
stone, timbering, lamp and rail, Wenna and the icons of star iron and the Foreman's Lamp,
the halls' people (Marr, Dobb, Pip, Thatch, Vael, Ash, Neris, Osk, Tamsin and the Hollow, each recolored from a villager), their banners, the cairn, the silent Vesper bell and the four halls' charm icons, the hound that follows (from the village dog), the mound and hole of a buried cache, the book on its stand and the art of each weapon put away (from its weapon sheet, with the slants of one on the back, or drawn as a
scabbard).
It also tidies enemy, mount and villager sheets (stray tints, bumps on outlines, the flying bat's eye, the guard's
spear and the wizard's staff held still, loose hairs and a stray bead cleared), the firebolt and the top of the hero staff's smear. It also keeps the
Brute's and the Barrow King's feet on the ground, takes loose rein ends off the horse, repairs the bookshelf and the
cottage bat's wing tip, clears loose
scraps from the near forest, clouds, crystals and dead tree, breaks up the straight sides of the cave exit, closes breaks in the bandit's bowstring, moves the weapon
fist of the lunge in a dress off its face, shuts the eyes of the slumped hero and lowers the flinching hero's eye from under
the hair, covers the ankles a sprint in a robe showed, takes the purple fringe off the birch, closes the foot of the
cave exit, and repairs
the corners of the grass ledges, the wall left round the interior door and the tavern's bay behind it. Edits to
pixels it draws are lost when it next runs, so change the source frame or the script instead, run
`dotnet run --file Scripts/MakeSprites.cs` and reimport. A mount's saddle points for the two loops are printed,
to be copied into `MountAnchors`.

## Adding a mount

Draw a sheet of 6 columns by 4 rows (stand, walk, gallop, attack), 128x96 per frame, facing right with
the feet on the bottom edge, and record the saddle point of every frame in `MountAnchors`. Add the
`MountKind`, its stats in `Mount`, a key in `MountKeys` registered in `GameServices.Configure`, an art
property on `Player`, its names in `CombatHud` and `Steed`, and a `Steed` in a paddock.

## Items, recipes and loot

Edit `Assets/Crafting/Recipes.json`. An item has a name, description and `icon` (its frame in
`Assets/Items/Icons.png`, 18 pixels each); give it an `effect` to make it usable, with `amount` or
`seconds`. A brew lists up to three ingredients, and is `known` if it needs no finding out. An upgrade names its `stat`,
the share each level gives and the cost of each level. `drops` maps enemy kinds to what they leave.

To place something to gather, add a `Node2D` with `Gatherable.cs` under a level's `Gather` node, where its
base goes, with a sprite child, and set `Item` and `Amount`. A station is a `Marker2D` with `Station.cs`
under `Stations`; no character may stand within 40 pixels of one.

`bounties` maps enemy kinds to the coins they scatter. `market` holds the stall's prices: `stock` for what
it sells and `wanted` for what it buys, which must be less than its price in `stock`.

## Fishing

Add a `Marker2D` with `FishingSpot.cs` under a level's `Fishing` node, on the bank where the player stands, clear
of anything else that can be used. `Throw` is how far along the float lands (negative to the left), `Depth` how
far below the bank the water's surface is, and `Waters` what lives there. What each water holds is in
`Angler`; a catch is an item in `Recipes.json` with a price under `wanted`.

## Placing treasure

Add a `Node2D` with `TreasureChest.cs` under a level's `Chests` node, where its base goes, with a child
`Sprite2D` named `Sprite` using `Assets/Props/TreasureChest.png` (`Hframes` 2, `Centered` off, offset
`(-20, -44)`). Set a unique `Id`, the `Coins`, and an `Item` with its `Amount`. The top of a plank platform
is 3 pixels higher than turf in the same row.

## Placing contraptions

Each is a node with its script under the level's node of the same kind, as in `Scenes/Spire.tscn`, which is the
place to copy offsets from. `Levers`, `Plates` and `Chimes` and the `Gates` and `Updrafts` they work share a `Link`
name; an updraft with none always blows.

- A lever, plate or gate goes at floor height. Give a gate its `Height` up to the stone above, and make sure whoever
  it can shut in has something of its link on their side.
- A block goes at floor height with the `Minimum` and `Maximum` it can be pushed to, over level floor.
- A chime goes where a blade or arrow reaches. `Rings` is how long it holds its link; give it a `Toll` to daze bosses
  that near, and `Settles` so that it cannot do so endlessly.
- A lift goes at the bottom of its way with its `Rise`.
- An updraft goes at the foot of its column, with `Width` and `Height` reaching a little above the floor it serves.

In a level with floors over floors, set `Storeyed`, and paint with `Assets/Terrain/Brick.tres`: its floor tops are in
the second row because the top row of any atlas counts as turf, which things sink a few pixels into.

## Making a place cold

Set the level's `Cold`: snow replaces rain, the far landscape turns white and the cold meter works. Paint with
`Assets/Terrain/Snow.tres`, which is laid out as the grass atlas is. Then:

- Fires: a `Marker2D` under `Hearths` at the feet of each warms whoever stands near. Have one before and after any
  hard stretch.
- Ice: a `Node2D` with `IcePatch.cs` under `Ice`, at the left end of the sheet at foot height, with its `Width`, and
  a child sprite repeating `Assets/Terrain/Ice.png` over that width (4 pixels above).
- Rotten ledges: a `Node2D` with `Crumble.cs` under `Crumbles`, at the middle of its top, with a `Sprite` child
  using `Assets/Props/Ledge.png` (2 `Hframes`, `Centered` off, offset `(-32, -2)`) and a `StaticBody2D` named `Body`
  holding a one-way `CollisionShape2D` named `Shape`, 64x8, 4 pixels down. One walked at a run holds long enough
  to cross.

## Making a place a marsh

Set the level's `Marsh`: the far landscape drowns and the sky takes a haze. Paint with `Assets/Terrain/Mire.tres`,
which is laid out as the grass atlas is. Then:

- Bog: a `Node2D` with `BogPatch.cs` under `Bog`, at the left end of the water at foot height, with its `Width`, and
  a child `Sprite2D` named `Sprite` repeating `Assets/Terrain/Bog.png` over that width.
- Gas: a `Node2D` with `GasVent.cs` under `Gas`, on level ground, with a `Delay` to stagger neighbours, a child
  `Sprite` of `Assets/Props/GasVent.png` and a child `Cloud` of `Assets/Effects/Gas.png` (4 `Hframes`).

Copy an existing vent or patch for the offsets and draw order. Keep both away from checkpoints and doorways.

## Making a place burnt

Set the level's `Ash`: the sky and far landscape turn to their burnt pictures, ash replaces rain and the fireflies
stay away. Paint with `Assets/Terrain/Ash.tres`, which is laid out as the grass atlas is, and lay
`Assets/Terrain/Lava.png` under `Water` in each gap. A flame vent is a `Node2D` with `FlameVent.cs` under `Flames`,
at floor height, with a `Flame` sprite as in `Scenes/Ashlands.tscn`. Give neighbouring vents different `Delay`s.

## Filling the air

Add a `Node2D` with `Ambience.cs` before a level's `Terrain` and choose its `Kind`.

## Changing a trait

Rename or add the value in `Trait`, keeping six to a path in tree order, give it its words in `Traits` and put what
it does there (a plain factor) or where the move is resolved (asking `TraitSet.Has`). Saved games remember traits
by name, and a renamed one is undiscovered again and returns its points. A new one needs a single source: a
lesson, a book, a boss in `Traits` or a trial in `Trials`. A new path also needs a value in `TraitPath`, its text and
room in `TraitsPage`, and `TraitSet` holds 64 traits at most.

## Adding a tab

Add a value to `ScreenTab` and what it shows to `TabContent`, filled in `Game`. A list of rows needs only an
`IMenu`; anything else needs a page of its own that `TabScreen` shows. Narrow the tab buttons to fit.

## Adding a charm

Add a value to `Charm`, its entry in `Charms` (with a `Price` to have the stall sell it) and what it does in
`Charms.Enhance` or a property read by `Game`. Draw its icon in `Scripts/MakeSprites.cs` in the enum's order and
widen the icon sheet there. Saved games remember charms by name.

## Adding a bounty

Add a `Contract` to `BountyBoard.Contracts` with an enemy that is placed somewhere. Saved games remember it by
its `Id`. The charms given for claims are listed beside it.

## Tuning combat

Moves, costs, damage and cooldowns are in `PlayerCombat`, as are the arts and the resolve defence earns (what
landing blows earns is in `Battlefield`); weapon differences in its weapon profiles; each
enemy's health, damage, speed, reach, timing and sight in `EnemyBrain.Begin`; each mount's in `Mount`; what
enemies and quests are worth and the levels in `Progression`; trait costs and plain factors in `Traits`.

## Adding a color

Add a value to `SkinTone`, `HairColor` or `ClothColor` and its color to `Palette`. Saved files hold the
names, so renaming a value resets saved appearances.

## Adding gear

A hat, weapon, shield or outfit also needs its `GearInfo` in `Equipment`: a name, what it does, a price if the stall sells
it, and an icon, drawn into `Assets/Items/Icons.png` by `Armory` in `Scripts/MakeSprites.cs`. An effect is a factor
added in `Equipment.Enhance`; one that no `Boons` property covers needs a new one, applied where `Game` hands the
boons on. A weapon's style is `Weapon.Style`, and its damage, pace and reach a profile in `PlayerCombat`, which also
holds each shield's. Gear given for something done is granted by `Game`, as the crown is.

## Adding a hairstyle, hat, weapon or shield

Draw it in `Assets/Hero/`, add its enum value (`HairStyle`, `Hat`, `Weapon` or `Shield`), a key in `TextureKeys`
registered in `GameServices.Configure`, and its case in `Outfitter`. A hat that covers the head also needs
a case in `HeroComposer.HairCut`. Hair and hats are 48x48, anchored at `PlayerSheet.PartAnchor`; try new hair under
every hat, and if the cut leaves part of it floating, widen the image to 96x48 with the version worn under a hat on
the right. Keep hair off the two columns in front of the eye from the eye down. A weapon also needs its put-away art made in `Scripts/MakeSprites.cs` (with a
key and case like the weapon's own), slanted for walking and sprinting if it rides on the back, and its place, back or
hip, in `Weapon.StowsOnBack`. A two-handed one goes in `Weapon.Gripped`; drawn by `Greatweapons` in the script, it
swings in step with the longsword and the gripping poses already fit it. A shield is a row of five 32x32 pictures (face,
back, then slung for each lean), made by `Shields`.

## Adding an outfit

An outfit is a body sheet of the masculine figure, drawn with color markers and bald (10 rows of 6 frames), plus the
head and hand position of each frame in `BodyAnchors`, followed by eighteen more entries of any value for the rows
the script writes (armed run, guard walk, mid-air strikes), and where its belt holds a scabbard in each of the 78
frames in `HipAnchors` (the armed run's are those of the run, the guard walk's that of the standing guard, and the
script writes the last six). `ShieldAnchors` serves every outfit, so a new one's arms have to suit it. In `Scripts/MakeSprites.cs`, add its name to the bodies where heads are put on and where the
feminine sheet is made, and describe its run to `Carrying` (where the body ends in each frame without the weapon arm,
and which forearm to carry), and to `Arms` an outline of its near arm for each pose where something could cross it,
with outlines of the far arm wherever filling from its hand misses it, and to `RightHand` its name and sleeve (for
`Make`, `Brace` and `Unarm`), then
run it and check the figure facing both ways, with a shield, with a two-handed weapon and aiming a bow. Then add the
`Outfit` value, a texture key for each sheet (plain, shield, grip and aim, of each figure), and their cases in
`Outfitter`, `HeroComposer` and `BowSketch` (its sleeve). An outfit for one figure only
says so in `Outfit.Fits`, and needs a texture key for that figure's sheet alone; the script still draws a feminine
sheet from the masculine drawing.

## Writing dialogue

`Assets/Dialogue/Dialogue.json` holds one entry per character:

```json
{
  "characters": {
    "ferryman": {
      "name": "The Ferryman",
      "start": "hello",
      "again": "back",
      "nodes": {
        "hello": {
          "lines": ["No boat today.", "Ask me why."],
          "choices": [{ "text": "Why?", "goto": "why" }, { "text": "Goodbye." }]
        },
        "why": { "lines": ["No boat."], "goto": "back" },
        "back": { "lines": ["Still no boat."] }
      }
    }
  }
}
```

A node's lines are shown one at a time. Under the last one come its `choices`; without any, the
conversation moves to `goto`, or ends when there is none. A choice without `goto` ends it too. `again`
is optional and starts every conversation after the first. Keep a line within two rows of the panel and a
node within four choices. Give an `Npc` the entry's key as its `Character`: every entry must be used.

A trainer also has a `lesson`, whose reply is added to the opening, `again` and `menu` nodes before their last
choice:

```json
"lesson": { "ask": "Teach me to row.", "lines": ["Watch the blade."], "traits": ["LongWind"] }
```

## Writing story

Flags and standing are set and read as plain strings in the dialogue, quest, scene and trial data, and nothing needs
registering: any name works, so a flag read must be set somewhere, which `StoryDataTests` checks. A choice may carry:

```json
{ "text": "I swear it.", "goto": "sworn", "if": ["!sworn", "met:wardens"], "sets": ["sworn:wardens", "+oaths"],
  "shift": { "wardens": 2, "covenant": -1 }, "grants": "Seal" }
```

`if` lists conditions that must all hold (`flag`, `!flag`, `done:quest`, `active:quest`, `visited:Place`, `sworn`,
`wardens>=2`, `coins>=20`, `item:iron>=2`, `count:name>=3`); `sets` sets a flag, `-flag` puts one away and `+name` adds
to a count; `shift` moves a hall's standing (keys `wardens`, `league`, `covenant`, `circle`); `pays`, `gives` and
`grants` (a charm) are acted on by `Game`. A reply that shifts standing must set a flag and carry the matching `!flag`
in its `if`, so that it cannot be chosen twice.

A character's `openings` is a list of `{ "if": [...], "goto": "node" }`: the first that holds starts the talk instead of
`start` and `again`, and its node should carry on into the usual hub. A node may have `sets` and `branches` (the same
shape, chosen ahead of its `goto`).

On scenes, a character or door has `Appears`, a node under a level's `Staged` group (a `Staged` script) is shown while
its `Appears` holds, and an enemy has `Awakens`, `Marks` (set when it falls) and `Called` (its boss title); each takes
conditions separated by `;`.

## Writing quests

Add an entry to `Assets/Quests/Quests.json`:

```json
{
  "id": "nets",
  "name": "Mending nets",
  "giver": "ferryman",
  "after": "pot",
  "objective": { "kind": "Collect", "target": "timber", "count": 2 },
  "summary": "The ferryman wants timber for the net frames.",
  "goal": "Timber",
  "report": "Take it to the ferryman",
  "offer": ["The frames have rotted."],
  "accept": "I'll find timber.",
  "accepted": ["Two loads will do."],
  "waiting": ["Two loads."],
  "thanks": ["Good wood."],
  "reward": { "coins": 15, "items": { "healing": 1 } }
}
```

`kind` is `Collect` (an item), `Defeat` (an enemy kind's name), `Visit` (no target; set `receiver` to who
is to be found), `Delve` (target `Workings`; `count` chambers cleared in one trip), `Flag` (target a comma list of story flags, `count` of which must hold) or `Arrive` (target a location's name, once visited). `after`, `receiver`, `requires` (story conditions), `scene` (a node of the reporter's script the thanks lead into) are optional, and a reward may also have `sets`, `shift` (standing by hall key) and a `charm`. `goal` is what the tracker counts under and `report`
what it says when done. A reward may give `coins`, `items`, `upgrades` (raised one level) and a `recipe`. `giver`
and `receiver` are dialogue keys. The `id` is what saved games remember.

## Adding a sound

Add a recipe to `Scripts/MakeSounds.cs` and run it with `dotnet run --file Scripts/MakeSounds.cs`. Add the
`Sound` value of the same name, a key in `SoundKeys` and its registration in `GameServices.Configure`, then
call `ISounds.Play` where it happens.

## Changing the music

Pieces are written as notes in `Scripts/MakeMusic.cs`; run it with `dotnet run --file Scripts/MakeMusic.cs`
and reimport. For a new piece add the `MusicTrack` value of the same name, a key in `MusicKeys` (the name
followed by `Music`) with its registration in `GameServices.Configure`, and choose it in `Game`.

## Tuning movement

```csharp
services.AddSingleton(new PlayerSettings { RunSpeed = 170, JumpSpeed = 420 });
```

Registered in `GameServices.Configure`. Platforms in the level are spaced for the default values.
