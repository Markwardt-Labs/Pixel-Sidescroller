# Screens

`TabScreen`, `ScreenTab`, `TabContent`, `CharacterPage`, `CharacterSheet`, `WardrobePage`, `MapPage`, `MapState`,
`TraitsPage` (described with progression), `RecipesMenu`, `BestiaryMenu` (described with the bestiary), `MenuPane` and the screen parts of `Game`.

## Two kinds of menu

The tabbed screens are about the character: Character, Wardrobe, Inventory, Gear, Traits, Journal, Recipes, Map and
Bestiary. The pause
menu is about the game (controls, display, volumes, multiplayer, leaving), so neither lists the other's choices.
A station keeps its own window, as what it offers depends on where the player stands.

## Opening and leaving

Tab opens the tab last shown. The wardrobe, inventory, traits, journal and map also have keys of their own, which
open their tab, switch to it, or close the screen when it is already showing. Tab, Esc and the cross close it. The
wardrobe's key is C, which also closes menus, so the screen reads a tab's own key first. It
opens only for a player on the floor who is not mid-move, talking, at a station or passing a door, and holds
the player without stopping them dead.

Left and right turn tabs, up and down choose a line. A tab with no content is greyed and skipped.

The wardrobe needs left and right for itself, to change a choice. So turning to it only shows it, and left and
right still turn tabs until down (or select) steps into its choices; up past the first line steps back out. Its own
key goes straight in, as someone pressing it is there to change something, and so does a click on any choice. The
hints along the foot of the window follow which of the two it is. Selecting is offered only where the highlighted
line has something to do.

The traits tab does the same one level deeper: down steps from the tabs onto its row of paths, and down again into
the tree, whose root is at the bottom, so there up climbs. Its own key goes straight to the paths. The mouse takes
the keys into the tree only when it moves over a trait, so one left resting there does not stop left and right
turning tabs.

## Only what is discovered

A screen or station lists only what the player has come across: no unknown entries, clues or "of how many" totals,
so nothing tells how much is left. The satchel remembers every item ever held, which is what makes a recipe,
upgrade or crop known, along with the places visited and the areas discovered.

## What a tab shows

`Game` hands the screen a `TabContent` on opening, so the screen holds no game rules and a test can give it
only what it needs.

- Inventory, Gear, Journal and Recipes are lists of rows (`IMenu`) drawn by `MenuPane`, which the station
  window uses too. Recipes is read only: brewing and forging stay at their stations.
- Character is a summary that `CharacterSheet` works out from vitals, gear, charms and effects, in the same
  terms the fight uses. It is asked again every step, since the world runs on in a shared game.
- Wardrobe changes the looks, never the gear, on foot only; in the saddle it only says so. Each change is raised to `Game`, which
  wears it and hands back the sheets for the character's picture and the preview, and saves when the screen closes.
- Traits is a page of its own over `ITraits`, which it trains and untrains directly.
- Map is the world map, which takes the whole view in place of the window, leaving strips for the tabs and the
  keys. Up and down turn the view from area to area; there is nothing to select.
