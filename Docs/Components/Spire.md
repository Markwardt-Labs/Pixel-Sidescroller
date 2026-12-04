# Spire

`Source/Spire/` (`Lever`, `PressurePlate`, `Chime`, `Gate`, `Block`, `Lift`, `Updraft`), `Plume`, the works in
`Battlefield` and `Level`, and `Scenes/Spire.tscn`: the climbing tower and its contraptions.

## The tower

The Spire is the one level that climbs: floors stacked far more than a jump apart, so that only the works lead up.
Its door is in the village, and a rope at the top slides back down to it.

## Links

What works what is a name. Levers, plates and chimes carry a `Link`, and gates and updrafts ask the level whether
that name is powered: a lever of it thrown, a plate of it borne on or a chime of it sounding. Every lever of a link
moves together, which is how a way is opened or shut from either side. A test checks that no gate can be left shut
on someone with nothing on their side to work it. A gate that seals a chamber of the Old Workings is
worked by that chamber's enemies instead of a link.

## Nothing to save

The works go back to how they were found on entering a level, so no puzzle can be left unsolvable and no save
carries them. For the same reason a gate never comes down on anyone, and keeps its teeth in sight when raised to
show where it will fall.

## Rules and nodes

Each contraption only knows its own state. `Battlefield` applies them in two places:

- On every machine, for its own player: updrafts, gliding, springing up, pushing blocks and moving the gates. Its
  own controls answer at once.
- On the level's simulator: what bears on a plate and what a chime has been struck by, since enemies and blasts
  count too.

Gates and blocks are part of `Level.Solid`, so enemies, projectiles and bombs meet them as they do walls.

A lift keeps time by the clock the floor spikes use, so it needs no state of its own.

## Gliding and updrafts

An updraft carries whoever is in it until they hold down, which lets them sink through. The Skylark Feather slows a
fall while jump is held; `Plume` draws it.

## Bells and brass

Anything that strikes can ring a chime: a swing, an arrow, a spell or a blast. A chime with a `Toll` also dazes
every boss within that distance, for longer than the brief staggers a boss otherwise allows. That is the only
opening in the Brass Warden's guard worth the name, so its bells take a while to settle and cannot hold it forever.

## Bombs

A sapper's bomb is a projectile with a fuse rather than a flight that ends on impact: it rests where it lands,
bursts on its own, hurts enemies as well as the player, goes back the way of a swing and is put out by water or
frost.
