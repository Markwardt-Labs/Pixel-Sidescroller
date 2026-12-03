# Usage

## Reshaping the level

Open `Scenes/Level.tscn`, select `Terrain` and paint with the tiles of `Assets/Terrain/Terrain.tres`.
The atlas holds grass surface tiles (top row), soil edges and fill, and one-way planks (bottom row).
A pit also needs a sprite under `Water` in each empty column. Change the level's `Size` if it grows.

## Adding a villager

Add a `Node2D` under `Npcs` with the `Npc.cs` script, placed where the feet go, and give it a child
`Sprite2D` named `Sprite` with a sheet of one row, its `Hframes`, `Centered` off and an offset of
`(-cell width / 2, -cell height)`. Set `PatrolDistance` to make it walk; the sheet must face right.

## Tuning movement

```csharp
services.AddSingleton(new PlayerSettings { RunSpeed = 170, JumpSpeed = 420 });
```

Registered in `GameServices.Configure`. Platforms in the level are spaced for the default values.
