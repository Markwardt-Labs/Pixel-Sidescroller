# Story

`Story`, `Staged`, the conditions and effects carried by dialogue, quests, doors, characters and enemies, and the story
parts of `Game`, `QuestLog`, `Workshop`, `Trials` and `Charms`. What the story is lives in `Docs/Story.md`.

## State

Everything the story remembers is kept in the satchel's upgrade levels, so it is saved, restored and autosaved with
the campaign and needs no save format of its own:

- a flag is the level of `story:<flag>`: odd means set. Setting raises an even level, and putting away raises an odd
  one, so a flag can be toggled any number of times with levels that only rise;
- standing with a hall is two rising counters, `standing:<hall>:up` and `:down`, whose difference is the standing;
- a counter is the level of `count:<name>`.

## Conditions and effects

A condition is a string and a list of them must all hold. `!` negates one. A flag is tested by name; `done:<quest>`,
`active:<quest>` and `visited:<place>` read the satchel; `sworn` is any oath (or a refusal), `sworn:<hall>` one in
particular; `wardens>=2`, `coins>=20`, `item:iron>=2` and `count:wards>=3` compare a number by `>=`, `<=`, `>`, `<` or `=`;
`slain:<kind>` is set whenever an enemy of that kind falls.

An effect list sets a flag by its name, puts one away with `-name` and adds one to the count of that name with `+name`;
a map beside it shifts standing by hall.

Conditions gate:

- a reply (`If`) and the talk a character opens with (`Openings`, the first whose conditions hold, else the usual
  greeting). A node can also send the talk on by `Branches`, ahead of its `Goto`;
- a quest (`Requires`), as well as the quest it follows;
- a character or a door (`Appears`), a piece of scenery (`Staged`) and an enemy asleep until its `Awakens` hold;
- the pit's fourth trial (`Needs`).

Effects come from a reply or node (`Sets`, replies also `Shift`, `Pays`, `Gives` and `Grants`), a handed-in quest
(`Sets`, `Shift`, `Charm`), a defeated enemy (`Marks`) and a won trial (`Marks`).

A reply that shifts standing offers itself once only: it is guarded by `!flag` on a flag it sets, because a reply can be
chosen again whenever its node comes round. A node's own effects therefore only set flags, never shift standing.

## Staging

`Game` evaluates the story each physics step: characters and doors away or open, scenery shown or hidden and enemies
woken. It also announces a hall's stance word when it changes, and an oath sworn. A level that holds none of these costs
nothing. Without a story service (as in several tests) everything conditional is hidden.

A wake-up enemy keeps the sprite and behaviour of its kind, and its `Called` title replaces the kind's name: the
belfry's Hollow's Echo is a Barrow King that sleeps until the bell is struck, and marks a flag when it falls.

## Allegiance

Halls act through three small systems rather than separate code paths: the League lowers market prices by a twentieth
for each point of standing (clamped between a markup of two points and a discount of three), each hall's pledge gives a
charm, and the Moot's banner and the cairns' fates are flags that scenery and talk read.
