# Garden

`Garden`, `Crop`, `Planting`, `GardenBed`, `GardenMenu` and the bed part of `Game`.

## Whose garden

What grows in a bed is kept in the satchel under the bed's id, not in the scene, so each player has their own
garden and it is saved with the rest. A `GardenBed` only marks a spot and shows a frame that `Game` sets from
the player's satchel each step, so nothing about beds is sent between players.

## Growing

Beds grow with play time, wherever the player is, faster in rain, and a night blooming crop faster in the dark. They hold still while play is paused and
while the game is closed. Growth does not move the satchel's revision, which would save the game every step;
it is written out with the next save for any other reason.

## Using a bed

The use key does whatever the bed is ready for: a bare one opens the planting menu, a ripe one is harvested,
and a growing one only says how far along it is.

## Art

One strip holds the bare, sown and sprouting frames, then a young and a ripe frame for each crop in the order
of `Garden.Crops`. A ripe frame is made from the art of the wild plant, so that both read as the same herb.
