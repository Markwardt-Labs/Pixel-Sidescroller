# Bestiary

`Bestiary`, `MasterySet`, `BestiaryEntry` and `BestiaryMenu`: what falling enemies teach.

## Counts, not ranks, are saved

Only how many of each kind have fallen is kept, as satchel levels. Ranks are worked out from the counts, so changing
a threshold applies to saved games at once.

## The bonus travels with the fighter

Ranks are packed two bits to a kind into a `MasterySet`, which rides in `Boons` and so reaches whoever resolves a
blow, as traits do. It multiplies a hit just before the enemy meets it. What strikes on its own account (kegs,
spikes, falling rock, flames and ice splinters) belongs to nobody and gets no bonus, and neither does an execution,
which is already a share of health.
