# World map

`IWorldGeography`, `IWorldMapPainter`, `IWorldTravel`, `IIsometricGrid`, `IMapNoise`, the map records, `MapPage`,
`Scripts/ImportMapArt.cs` and the travelling parts of `Game`.

## Areas and zones

Only the major areas, cut off from each other, are places on the map: the village, the Wilds, Frostfell and the
Mirefen. A building, cave or the like within one is a zone of it, listed under the area's name rather than being a
destination: the cottage, tavern, pit, cave and Windspire of the village, and the Barrow of the Wilds. A zone with a
landmark stands near its area's own, joined by a path, and is picked, outlined and clicked as part of the area. The
level a journey ends in is always the area's own, and the waystones of its zones are counted with it.

## The map

The map is an isometric picture of 1280x720, one art pixel to a canvas unit, so four screens large with its areas
far apart. The view glides to the area picked with the keys, opens on the one the player is in and can be dragged
with the mouse; a sign at its edge points to each area whose name is out of sight, and turns the view there. The
mouse picks what it moves over without turning the view, which would carry the map out from under it.

The picture is painted from tiles as the page is first shown (or just before) rather than stored, so a landmark or a
road is moved by changing numbers in `WorldGeography`. Everything in it is worked out from fixed noise, so it comes
out the same every time.

What lies where is not to scale with the levels: only the areas and their zones, the bends of each road, the river,
the pools, the rocks and the patches of ground are written down. Which areas a road joins comes from the doors of the
levels.

## Tiles

Ground is looked up by cell of the grid, but near a change of ground each pixel asks at a point nudged by noise,
so that borders wander instead of following the diamonds. The river and pools are asked about pixel by pixel:
in cells, one running down the map would climb it in steps.

A road tile is picked by which of its eight neighbors also carry road, so roads join and turn by themselves. A
road is cobbled in the village and where it crosses water, which makes the bridge. Trees are scattered clear of
roads, water, landmarks and names, rocks and peaks are set by hand, and both are drawn with the landmarks from the
back to the front.

## Travel

A journey starts only under the open sky and with no enemy close by that has noticed the player for certain, so
the map is no way out of a fight. It ends at the doorway the shortest way on foot would arrive by, through the same
fade and arrival as a door, so mounts, checkpoints, rest and shared games need nothing of their own. The rule is
asked again as the journey starts, since a shared game runs on behind the screen.

Every area can be travelled to, visited or not: each can be walked to from the start.

## Art

`Scripts/ImportMapArt.cs` copies what the map draws from the City-Builder project into `Assets/Map/`: its ground,
road, tree and rock tiles, and a cell per landmark, the village's being several of its houses stood together and
the Mirefen's a hut among reeds and drowned timber. Each landmark's bounds in `WorldGeography` are the part its
cell's art covers, which a test checks.
