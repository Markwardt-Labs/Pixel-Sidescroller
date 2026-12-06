# The fighting pit

`Gauntlet`, `Trials`, `TrialMenu` and the part of `Battlefield` that referees: wave trials under the tavern.

## Challengers are placed, not spawned

Every enemy of every trial stands in the pit's scene, dormant and marked with its trial and wave, as the Slime
Queen's brood stands in the cave. Letting a wave out is waking it, and starting over is reviving them all. Enemies
therefore keep their usual places in the level's order, which is how machines in a shared game name them, and
nothing about spawning needs to be sent. A boss's call leaves them be.

## Rules and refereeing

The `Gauntlet` only knows stages and time: a breath, a wave, and so on until the last falls. `Battlefield` tells it
whether the wave out has fallen and wakes the next, since it alone moves enemies. Re-entering a level calls the
trial off.

## The Moot

The fourth trial is not opened by the one before: it asks for the story (`TrialInfo.Needs`) instead, and sets a flag
once won (`Marks`). Brannoch registers a banner first, which is what makes the cellar's gong offer it.

## Paying

`Game` watches the trial's state each frame, whether this machine runs it or is told of it, and pays when one it saw
running is won. Arriving after it was won therefore pays nothing. Records are levels and counts in the satchel, so
each player has their own and may be paid a first win while another is not.
