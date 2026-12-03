# Night

`Daylight`, `Glow`, the night part of `Game` and `Battlefield.Brighten`: how the outdoor places go dark.

## The cycle

`Daylight` turns the wall clock into one number, from 0 by day to 1 at night, easing between over dusk and dawn.
Everything about night is drawn or decided from that number, so there is nothing to start, save or share. Indoors
and underground take it as 0.

## Darkening

A canvas honours only one `CanvasModulate`, so `Game` blends its own from the level's `Dusk` tint toward the
colour of night and hides the level's while it does. What gives its own light or has to be read (enemy bars and
marks, floating words, quest marks, stars, fireflies) is multiplied by what night took, which leaves it as it
looks by day.

## The sky

Stars and moon lie between the sky and a layer holding a copy of its clouds alone, which drifts at the same rate,
so that clouds pass in front of the stars. The moon sits above the highest cloud, since one half hidden left
scraps that read as stray pixels.

## Lights

A `Glow` is a 2D light with a texture built from flat rings. It is off by day, and its range stops short of the
background so that it does not paint bubbles on the sky. Flames, windows and waystones have one in the level
scenes; the player, wisps and glowing projectiles carry theirs with them.
