# Architecture

## Rules apart from nodes

Movement, animation choice and patrolling are plain classes fed with values, so they can be tested
without a scene. Nodes only read input, call them and apply the result.

## Levels are authored scenes

The level is a `TileMapLayer` and sprites saved as a scene rather than built from data at run time, so it
can be reshaped with Godot's own tile painting tools.

## One art pixel per screen pixel

The game renders at 640x360 and is scaled up by whole numbers, with nearest filtering and sprites snapped
to pixels. Larger windows letterbox rather than stretch pixels unevenly. Physics interpolation is on so
that motion stays smooth on displays faster than the physics rate.

## Generated art reduced to a pixel grid

Images from a generator only imitate pixel art: edges drift off the grid and details change between
frames. Each sheet was keyed, resampled onto a true grid and given a limited palette. Standing loops are
made from a single frame with the upper body dipping a pixel, and the campfire, torch and cat keep one
fixed body, so that nothing shimmers.
