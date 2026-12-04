# Campaigns

`Campaign`, `CampaignStore`, `CampaignSession` and the saving and resuming parts of `Game`.

## One file each

A campaign is a whole playthrough in one JSON file under `user://saves/`, named by its id, so starting a new
one never overwrites another and everything in it is saved together. A file is written aside and then moved
into place, so being stopped part way leaves the earlier save whole. A file that cannot be read is left out
of the list and not touched.

Where there is no `saves` folder yet, the `satchel.json` and `appearance.json` of earlier versions become the
first campaign. They are left where they are, and are not read again once the folder exists.

A campaign saved with a style has not had its gear set up yet: the style says which weapon to equip on taking it
up, and is not written again.

## Visits

A character played in another player's game is a campaign with `World` set to that game's id. It is saved under
`user://joined/`, so it is never offered by Continue or Load, and is found again by the same id. The id comes
from another machine and names a file, so only letters, digits, `-` and `_` are taken.

## Handing over

The main menu puts the chosen campaign in `ICampaignSession` and opens the game scene, which takes it up.
Without one, as when the game scene is run by itself, a new campaign is begun.

Services outlive the scene, so `Game` sets every one holding progress from the campaign (satchel, vitals,
buffs, mount, who has been met), including to empty. Traits raise the most health can be, so that is set
before the saved health is. A service that comes to hold progress must be set there
too, or it carries from one campaign into the next.

## When it saves

At once when a campaign is taken up, whenever the satchel changes, at a new checkpoint, through a door, after
a defeat, on closing the tabbed screens after a change of look, on pausing and every 15 seconds. Leaving for the main menu, quitting and
closing the window wait for the save to finish, so `Game` turns off the engine's own accepting of a close
request while it is up. Nothing is saved until the campaign has been taken up, as what is on screen before
then would overwrite it.

## Where play resumes

Where there are no enemies, at the last spot the player stood on. In hostile levels, at the checkpoint,
because every enemy is back on resuming and the saved spot could be among them; health is kept, so leaving is
not a way to heal. A defeated player is saved as already returned and restored. A spot or level that no
longer exists gives way to the starting one.

Coins still lying about are counted into the save. Not saved: what has been picked, potion and poison effects, cooldowns,
the mount's health and wind, and the enemies, apart from which chambers of a trip below have been cleared.
