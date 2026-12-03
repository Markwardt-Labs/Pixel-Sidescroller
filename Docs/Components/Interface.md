# Interface

`Assets/Interface/`, `CombatHud`, `PromptBanner`, `QuickKeys`, `PauseScreen`, `DefeatScreen`, the shared
pieces `KeyHint`, `Meter`, `AbilitySlot` and `IconButton`, and the look of `MenuScreen`, `CustomizeScreen` and `DialogueBox`.

## One theme

`Theme.tres` is the project theme, so every control picks it up without being told. A kind of text, panel or
button is a type variation there, and colors that code needs are its `Palette` type. Layout is in canvas
units, three screen pixels each at 1080p, so borders are one unit and corner smoothing is far below one.

## Fonts

Alegreya Sans is imported as a distance field, because glyphs hinted at the small canvas size are spaced
unevenly once enlarged. Cinzel, for headings, is not: it is a variable font whose overlapping outlines leave
stray marks in a distance field. An outline wider than the field's range is cut off.

## Marks on buttons

A button that shows a mark rather than words is an `IconButton`, which draws the mark about its own middle. A
text glyph is placed by its font's line height and side spacing, so it sits visibly off centre in a small
button.

## What shows when

The heads-up display and the quick keys are hidden while any screen is open. It never takes the mouse, so
clicking on it still attacks. Only what changes with the moment is on the display (the moves of the style, a
tip after switching, the quests under way, a fighting boss's health, what is on offer where the player
stands); the full list of keys is on the pause menu. The purse appears with the first coin. Below a quarter
health the edges of the view pulse red, behind the rest of the display, so that danger is seen without
looking away from the fight.

## Pausing

`Game` pauses as it does for any screen, without stopping the player dead, so a jump carries on afterwards.
The wardrobe, satchel and journal lines are only enabled for a player standing still on the floor, and the
wardrobe only on foot. The sound and music lines change their volumes without leaving the menu. Quitting takes two choices.
Closing a screen with Esc does not also pause: `Game` skips the step in which a screen closes.

## Pixel art inside the interface

Item icons, portraits and the wardrobe preview are shown only at whole multiples of their art, with nearest
filtering.
