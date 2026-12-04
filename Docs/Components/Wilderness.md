# Wilderness

`IAreaNetwork`, `Road`, `IWildernessPlanner`, `IWildernessBuilder`, `IBlendedTiles`, `Transition` and the wilderness
parts of `Game`: the areas as a network, and the country that lies between two connected ones.

## The network

Areas are nodes and each connection is a `Road`, whose wilderness is a `Location` of its own. An area's door leads
into the wilderness and the wilderness's two doors lead back out, so a crossing is made of ordinary doors, and fades,
saving and shared games need nothing of their own. There is no other way between areas. The village is connected to
Frostfell, the Mirefen and the Wilds, and they to nothing else.

## Discovery

Setting foot in an area, or a zone of it, discovers that area and every area connected to it. All others are hidden.
The satchel keeps what has been discovered, and `ISatchel.Reveal` discovers an area by any other means.

## Generation

Each wilderness is built as the game starts, out of the scenes of its two areas: scenery, clutter, enemies, plants,
urns, kegs and hazards are copied from them, so what is added to an area turns up on its roads. Only pictures named
as wild in `WildernessBuilder` are taken, which keeps houses and fences out, and bosses, practice dummies, dormant
enemies and trial enemies are left behind. So the village's end of a road has no enemies.

The shape is seeded from the world and the road, with a hash of its own because a string's differs between runs. A
saved game therefore always has the same wilderness, and everyone in a shared game stands on the same ground.

The ground can always be crossed both ways: it steps a tile at a time and has water only as two-tile gaps in low
ground. The ends are left level and open, and enemies stand well back from them, so that nobody arrives into trouble.
Each road has one chest, kept by id like any other.

## The change of country

The western fifth is wholly the western area's, the eastern fifth the eastern's, and between them one gives way to
the other. Each thing placed is picked from either area, more likely the nearer one. The ground's two tile sets are
blended in steps by clumped speckles, with several speckings to a step that share their edges: any joins any, where a
single one would repeat in every tile and show as stripes. This needs the areas' terrain atlases to share a layout,
and collision is the western one's.

Light, snow, marsh, cold, the far landscape and the season follow where the player stands, and the music is the
nearer area's.

## Crossing and retreating

The wilderness is left only at its far end or the end set out from, and its doors say which is which. A defeat
returns the player to the door they set out from, in that area, while a fall into water returns to a checkpoint as
anywhere. The area set out from is saved, so a game left part way across resumes there. Someone joining a host part way
across has set out from nowhere, and the nearer end counts.
