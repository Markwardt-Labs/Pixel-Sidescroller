# World map

`IWorldGeography`, `IWorldMapPainter`, `IIsometricGrid`, `IMapNoise`, the map records, `MapPage`,
`Scripts/ImportMapArt.cs` and the map parts of `Game`.

## Areas and zones

Only the major areas, cut off from each other, are places on the map: the village, the Wilds, Frostfell, the Ashlands, the
Mirefen, the Icefall, the Coast and the Glasslands. A building, cave or the like within one is a zone of it, listed under the area's name rather than being a
destination: the cottage, tavern, garrison, exchange, pit, cave, Old Workings, Windspire and belfry of the village, the Barrow and orrery of the Wilds, the kiln of the Ashlands, the longhouse of the Icefall, the lighthouse of the Coast and the glassworks of the Glasslands. A zone with a
landmark stands near its area's own, joined by a path, and is picked, outlined and clicked as part of the area. The
map only shows: every place is reached on foot.

## The map

The map is an isometric picture of 1700x900, one art pixel to a canvas unit, so about three screens wide with its areas far
apart. The view glides to the area picked with the keys, opens on where the player is (part way along the road while
crossing a wilderness) and can be dragged with the mouse; a sign at its edge points to each area whose name is out of
sight, and turns the view there. The mouse picks what it moves over without turning the view, which would carry the
map out from under it.

The picture is painted from tiles as the page is first shown (or just before), and again when there is more to
show, rather than stored, so a landmark or a
road is moved by changing numbers in `WorldGeography`. Everything in it is worked out from fixed noise, so it comes
out the same every time.

What lies where is not to scale with the levels: only the areas and their zones, the bends of each road, the river,
the pools, the rocks and the patches of ground are written down. Which areas are joined comes from the area
network.

## What is drawn

Only what has been discovered is on the map: the landmark of an area stood in or connected to one that has been, a
zone's, with the path to it, once the zone has been visited, and a road once both its areas are on the map and
either has been visited. The land itself is always whole. A game saved before visits were kept is given the village
and wherever its acquaintances show it has been.

## Tiles

Ground is looked up by cell of the grid, but near a change of ground each pixel asks at a point nudged by noise,
so that borders wander instead of following the diamonds. The river and pools are asked about pixel by pixel:
in cells, one running down the map would climb it in steps.

A road tile is picked by which of its eight neighbors also carry road, so roads join and turn by themselves. A
road is cobbled in the village and where it crosses water, which makes the bridge. Trees are scattered clear of
roads, water, landmarks and names, rocks and peaks are set by hand, and both are drawn with the landmarks from the
back to the front.

## Art

`Scripts/ImportMapArt.cs` copies what the map draws from the City-Builder project into `Assets/Map/`: its ground,
road, tree and rock tiles, and a cell per landmark, the village's being several of its houses stood together and
the Mirefen's a hut among reeds and drowned timber. Each landmark's bounds in `WorldGeography` are the part its
cell's art covers, which a test checks.
