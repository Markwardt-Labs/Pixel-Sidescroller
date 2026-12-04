# World map

`IWorldGeography`, `IWorldMapPainter`, `IWorldTravel`, `IIsometricGrid`, `IMapNoise`, the map records, `MapPage`,
`Scripts/ImportMapArt.cs` and the travelling parts of `Game`.

## The map

The map is an isometric picture of 640x360, one art pixel to a canvas unit, filling the Map tab. It is painted
from tiles as the page is first shown rather than stored, so a landmark or a road is moved by changing numbers in
`WorldGeography`. Everything in it is worked out from fixed noise, so it comes out the same every time.

What lies where is not to scale with the levels: only the sites, the bends of each road, the river, the pools and
the patches of ground are written down. Which places a road joins comes from the doors of the levels. The cottage,
tavern and pit are part of the village's landmark.

## Tiles

Ground is looked up by cell of the grid, but near a change of ground each pixel asks at a point nudged by noise,
so that borders wander instead of following the diamonds. The river and pools are asked about pixel by pixel:
in cells, one running down the map would climb it in steps.

A road tile is picked by which of its eight neighbors also carry road, so roads join and turn by themselves. A
road is cobbled in the village and where it crosses water, which makes the bridge. Trees and rocks are scattered
clear of roads, landmarks and names, and drawn with the landmarks from the back to the front.

## Travel

A journey starts only under the open sky and with no enemy close by that has noticed the player for certain, so
the map is no way out of a fight. It ends at the doorway the shortest way on foot would arrive by, through the same
fade and arrival as a door, so mounts, checkpoints, rest and shared games need nothing of their own. The rule is
asked again as the journey starts, since a shared game runs on behind the screen.

Every place can be travelled to, visited or not: each can be walked to from the start.

## Art

`Scripts/ImportMapArt.cs` copies what the map draws from the City-Builder project into `Assets/Map/`: its ground,
road, tree and rock tiles, and a cell per landmark, the village's being several of its houses stood together and
the Mirefen's a hut among reeds and drowned timber. Each
site's `Bounds` is the part its cell's art covers, which a test checks.
