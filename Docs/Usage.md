# Usage

## Reshaping the level

Open `Scenes/Level.tscn`, select `Terrain` and paint with the tiles of `Assets/Terrain/Terrain.tres`.
The atlas holds grass surface tiles (top row), soil edges and fill, and one-way planks (bottom row).
A pit also needs a sprite under `Water` in each empty column. Change the level's `Size` if it grows.

## Adding a location

Add a value to `Location`, a scene whose root has `Level.cs`, a key in `SceneKeys` registered in
`GameServices.Configure`, and a property for it on `Game` that is loaded in `_Ready`. Then add a `Door` in
each of the two scenes, each naming the other as its destination. Rooms are 360 pixels tall with their
floor collision at `y = 316`.

## Reshaping the cave

Paint `Terrain` in `Scenes/Cave.tscn` with `Assets/Terrain/CaveRock.tres`. In the rock atlas, each 4x4
block repeats the same stone with a different set of exposed edges: the block at column `c`, row `r` has
edges `m = c + 4r`, adding 1 for open above, 2 below, 4 left and 8 right.

## Adding a villager

Add a `Node2D` under `Npcs` with the `Npc.cs` script, placed where the feet go, and give it a child
`Sprite2D` named `Sprite` with a sheet of one row, its `Hframes`, `Centered` off and an offset of
`(-cell width / 2, -cell height)`. Set `PatrolDistance` to make it walk; the sheet must face right.
Set `AnimatesWhileResting` for one that never holds still, like a bat.

## Adding a color

Add a value to `SkinTone`, `HairColor` or `ClothColor` and its color to `Palette`. Saved files hold the
names, so renaming a value resets saved appearances.

## Adding a hairstyle, hat or weapon

Draw it in `Assets/Hero/`, add its enum value (`HairStyle`, `Hat` or `Weapon`), a key in `TextureKeys`
registered in `GameServices.Configure`, and its case in `Outfitter`. A hat that covers the head also needs
a case in `HeroComposer.HairCut`.

## Adding an outfit

An outfit is a body sheet drawn with color markers and bald, plus the head and hand position of each of its
24 frames in `BodyAnchors`. Add the `Outfit` value, the texture key, and its cases in `Outfitter` and
`HeroComposer`.

## Tuning movement

```csharp
services.AddSingleton(new PlayerSettings { RunSpeed = 170, JumpSpeed = 420 });
```

Registered in `GameServices.Configure`. Platforms in the level are spaced for the default values.
