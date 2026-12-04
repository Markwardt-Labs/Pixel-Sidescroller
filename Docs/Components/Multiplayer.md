# Multiplayer

`Source/Network/` (`Transport`, `CoopSession`, `LevelRoster`, `CoopSync`, `Companion`, `Protocol.proto`), the
fight's side of it in `Battlefield`, and the `JoinPage` and `HostingPage` screens.

## Layers

`ITransport` is UDP through the engine's ENet: a message goes on any of channels 0 to 254, either reliably or
sequenced (unreliable, and dropped if a later one on its channel got there first). Nothing happens except while
it is polled. `ICoopSession` adds the handshake, player numbers and message passing on top, and outlives scenes,
so the connection made on the main menu is the one the game uses. `CoopSync`, a node of the game scene, turns
messages into what is seen and done.

## Messages

Every message is one Protobuf `Packet` holding one body. The C# is generated from `Protocol.proto` at build
time. A change that an older build would misread needs the session's version raised, which turns mismatched
players away with a reason.

The body decides how a message travels:

- Player states and world states are replaced many times a second, so they are sequenced, on channels of their
  own: a lost one is never worth waiting for.
- Things that happen once (a move, a blow, a kill, a picked plant) are reliable, so none is lost.
- Effects and sounds are reliable on a further channel, so that a resend there never holds up play.
- The handshake, looks, who is where and who simulates what are reliable.

Players send their state 30 times a second, and a level's simulator sends its world 20 times a second, only
while someone is there to see it.

A player's state carries the frame they are showing and, apart from the weapon they have equipped, the weapon they
show: the two differ while one is being put away for another, and others dress them by the second. It also
carries the oil on their weapons, since the simulator resolves their blows, and whether a hound is at their
heels, and how well they know each enemy, which the simulator needs for the same reason. While they aim a bow it
carries the angle and how far it is drawn, as no frame shows every angle. A thrown water flask is carried out by the simulator like any other move.
So are throwing a lever and pushing a block. Which enemies are champions is the simulator's choice and travels
with their state, and resolve a joiner earns comes back to them with a blow's weight.

## Who decides what

Joiners talk only to the host, which passes messages on. Each player runs their own character: movement, move
set, vitals, guard and mount, so their own controls answer at once. A blow on a player is therefore decided on
their machine: the simulator says that it landed, and they block, parry, dodge or take it.

Enemies, projectiles and characters of a level are simulated by one player, the one who has been there
longest, and mirrored by the rest, who send their moves for the simulator to carry out. The host keeps the
list in `ILevelRoster`. Players can therefore be in different places without the host simulating levels it is
not in. When the simulator leaves, the next carries on from what it was last shown, as mirrored enemies take
up each report in their own wits. Enemies and characters are matched across machines by their order in the
level (as are loose rocks, powder kegs, gas vents and the tower's contraptions), plants and pots by name, so players need the same version of the game.

## What is shared

The fight, where everyone is, what has been picked, which pots are broken, the powder kegs, the gas vents, levers, plates, chimes,
blocks and the floor spikes' time (which lifts keep too) are shared; rain and night fall for all by the clock, and a
companion's fishing line is not shown. A trial in the pit is run by its simulator: its stage travels with
the world, so whoever takes over carries it on, and striking the gong while mirroring asks the simulator to. Coins, loot, experience and quest and bounty
credit for a kill go to every player in the level, so nobody competes for them; what a pot held goes to whoever
broke it. Chests, satchel, coins, upgrades,
traits, charms, quests, bounties, talks, shops, garden beds, buried caches and trips down the Old Workings are each
player's own.

## No pausing

While others are in the game, a menu, a conversation or a door's fade does not stop the world. It only takes
that player out of the fight: they cannot be hurt or noticed until they return.

## Saving

The host's game is saved as ever. A joiner's character is kept on the joiner's machine, under `user://joined/`
named by the host's campaign, and is not among their own saved games. They arrive new the first time and as
they left afterwards, always next to the host (at the host's checkpoint where there are enemies).

## Trust

Whatever arrives is checked before use: size, finite numbers, known values, and a world id that is safe to name
a file with. The host stamps each message with its true sender, and takes a level's state only from its
simulator. This keeps a bad message from breaking a game, not a player from cheating: players run their own
characters. There is no password and nothing is encrypted, so hosting is for people you trust.
