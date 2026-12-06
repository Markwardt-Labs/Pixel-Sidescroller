# Pixel Sidescroller

[![Release](https://img.shields.io/github/v/release/Markwardt-Labs/Pixel-Sidescroller.svg?label=Release)](https://github.com/Markwardt-Labs/Pixel-Sidescroller/releases)
[![License: MIT](https://img.shields.io/github/license/Markwardt-Labs/Pixel-Sidescroller.svg)](LICENSE)
[![Build](https://github.com/Markwardt-Labs/Pixel-Sidescroller/actions/workflows/build.yml/badge.svg)](https://github.com/Markwardt-Labs/Pixel-Sidescroller/actions/workflows/build.yml)
[![Coverage](https://raw.githubusercontent.com/Markwardt-Labs/Pixel-Sidescroller/main/.github/badges/badge_linecoverage.svg)](https://github.com/Markwardt-Labs/Pixel-Sidescroller/actions/workflows/build.yml)

A pixel art side-scrolling game: guide an adventurer through a village, a forest and a river crossing,
past villagers and animals (one of which will join you), into the cottage and the tavern, and through a slime-ridden cave that runs under the river, where something larger waits to be called, and down a winch into the Old Workings below it.
Choose the adventurer's body (masculine or feminine), colors, skin and hair at any time, collect and equip weapons,
outfits and hats, talk with the people and animals you meet, ride a horse, dire wolf or war boar, and take the road
east to the Wilds to fight as a warrior, mage, ranger or rogue (whichever your weapon makes you), on foot or from the
saddle. Beyond the ruins lies a barrow, with great bats
and a dead king to unseat. Further east are the Ashlands, a burnt country of lava and spouting fire under a smoking
mountain. West of the village a snowbound pass, Frostfell, where the cold is as much an enemy
as the troll at its head. Southwest lies the Mirefen, a marsh of black water and burning gas ruled by a toad as
big as a hut. On the eastern heights stands the Windspire, a bell tower of levers, bells and rising winds, with a
brass guardian at the top. Past the Wilds lies the Icefall, a glacier country of wolves and an old ice troll, past the Mirefen the Coast, where the drowned walk the strand, and past the Ashlands the Glasslands, a plain of black glass with a giant on it. Under the tavern is a fighting pit, where trials come in waves. Gain levels, discover and train traits, gather materials, forge better gear and brew
potions, grow herbs, wear charms, fish the streams and the cave lake, trade at the village stall, hunt for treasure, take
bounties and take the side of one of four halls in the story of a silent bell, by day or night, in sun or rain, alone or with up to three
friends joining over the network. Built with Godot 4.7 and C#; dependency licenses are in
[THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt). Most of the art was made with an AI image generator and then
reduced to a true pixel grid, Frostfell's, the Mirefen's, the Windspire's, the Ashlands', the Icefall's, the Coast's, the Glasslands' and the pit's were drawn or recolored from it by script, the world map's tiles and landmarks are from
the City-Builder project, and the sound effects and music are synthesized by scripts. The interface is drawn at the screen's own resolution, in the Cinzel and
Alegreya Sans fonts.

## Main menu and saving

The game opens on a menu:

| Choice | Does |
|--------|------|
| Continue | Takes up the game saved last (shown only when there is one) |
| Start | Begins a new game, leaving earlier ones as they are |
| Load | Lists every saved game; choosing its cross twice deletes one |
| Join | Connects to another player's game by its address and UDP port |
| Settings | Fullscreen or window, sound and music volumes, and the list of controls |
| Quit | Closes the game |

The game saves by itself as you play (when you gain or spend anything, reach a checkpoint, go through a door
or pause, and every few seconds besides) and again when you leave for the menu, quit or close the window.
It keeps where you are, your health, stamina and mana, whether your weapon is away, mount, look, satchel, gear
owned and equipped, coins, opened chests, upgrades, recipes, quests, bounties, charms, experience, traits, places discovered, garden beds, dug caches, who you
have met and a trip under way in the Old Workings. Where there are enemies you resume at your last checkpoint,
with the enemies restored. Plants and ore regrow and potion effects end when a game is taken up.

A game played before saved games had a menu appears as the first one.

## Multiplayer

Up to four players share one player's game.

- **Host**: start or continue a game, press Esc, choose Multiplayer, pick a UDP port (24565 unless you change
  it) and choose Open to players. The page shows how many have joined and your addresses on the local network.
  Choose Close to players, or leave the game, to end it.
- **Join**: choose Join on the main menu, enter the host's address and port, and Connect.

On the same network, use the address the host's page shows. Across the internet the host has to forward the UDP
port on their router to their machine and allow it through any firewall. There is no password and the traffic
is not encrypted: anyone who can reach an open port can join, so open it for people you trust.

You can go your separate ways or fight side by side. Everyone in a place where an enemy falls gets their own
coins, loot, experience, quest credit and bounty credit. A plant or ore picked by one is picked for all, and a pot broken by one is broken for all (its contents going to
whoever broke it); chests, satchels,
gear, upgrades, traits, charms, bounties, quests, places discovered, garden beds, hounds and buried caches are each player's own. While others are in the game, menus and conversations do not stop the world,
though you cannot be hurt while in one. As a joiner you arrive beside the host, and your character for that
host's game is saved on your own machine, to be taken up when you join it again. Everyone needs the same
version of the game.

## Controls

| Action | Keyboard / mouse | Gamepad |
|--------|------------------|---------|
| Move | A / D or Left / Right | Left stick or D-pad |
| Jump (hold for higher, or to glide with the Skylark Feather) | Space, W or Up | A |
| Talk, or go through a door, cave mouth or road | E | Y |
| Call your mount and get on, or get off | R | Right stick click |
| Dodge on foot, or the mount's own attack | F | Left trigger |
| Put the weapon away, or take it out | G | Right stick left |
| Use your style's art, once the Art meter is full | 5, the mouse's back button, or hold right click and press Q | Hold LB and press RB |
| Gather, tend a garden bed, fish, open a chest, pull a lever, fill the queen's bowl, or use an anvil, cauldron, stall or bounty board | E | Y |
| Use the item at hand / put the next one at hand | X / Z | Right stick up / right |
| Open or close the character screens | Tab | Back |
| Open the inventory | B | Right stick down |
| Open the traits, journal or map | T / J / M | Through the character screens |
| Open the wardrobe (while standing) | C | Through the character screens |
| Pause | Esc | Start |
| Switch between fullscreen and a window | F11 | - |

## Interface

Health, stamina, mana and the resolve for your style's art are at the top left, with your level and the way to the
next under them, then the mount's health and wind while you ride, and then your coins. The edges of the view pulse red when your health is low.
The way you fight is named at the top right, with your bounty and quests
listed beneath. The item at hand is
at the bottom left, and what you can do where you stand is offered at the bottom of the view. The keys are not
kept on screen: the pause menu lists them all.

Tab opens the character screens, one tab each:

| Tab | Shows |
|-----|-------|
| Character | Level, experience, health, stamina and mana, what you carry and wear, your fighting numbers and forged gear |
| Wardrobe | Your looks: body, clothing colors, skin and hair, on foot only |
| Inventory | Items, materials, charms and forged upgrades; choose one to keep at hand, or a charm to wear |
| Gear | The weapons, outfits and hats you own; choose one to equip it or take it off |
| Traits | The traits you have discovered, where points are spent and taken back |
| Journal | The quests you have taken on, and the halls you have met |
| Recipes | The potions you know and what the forging you know of costs |
| Map | The world map: the areas you have discovered, the roads between them and where you are |
| Bestiary | What you have felled, what you know of it and what that is worth |

A / D or Left / Right (or a click) change tab, W / S or Up / Down choose a line, E or Enter select, and Tab or Esc
close. C, B, T, J and M go straight to the wardrobe, inventory, traits, journal and map. The screens open while
you stand or run on the ground, and the game remembers the tab you left.

Esc pauses, and offers only what concerns the game: a list of every control, fullscreen or window, the sound and
music volumes (full, 70%, 40% or off, remembered), multiplayer, the main menu and quitting. Every screen works
with the keys or the mouse. The key caps shown are the keyboard's.

## Playstyles

The weapon you equip (under Gear) decides how you fight:

| Weapon | Style |
|--------|-------|
| Longsword, battle axe, spear, war hammer, greatsword, great axe, halberd, or bare hands | Warrior |
| Crystal staff | Mage |
| Hunting bow | Ranger |
| Dagger | Rogue |

Fighting is played with the right hand on the mouse and the left around W, A, S and D. Attacks go the way you
face, not toward the pointer.

These controls act according to the style:

| Input | Keyboard / mouse | Gamepad |
|-------|------------------|---------|
| Attack | Left click | X |
| Secondary | Right click | LB |
| Special | Q | RB |
| Extra | V | B |
| Sprint (drains stamina); jump from it to leap higher and farther | Shift | Right trigger |
| Crouch | S, Down or Ctrl | Down |
| Aim a drawn bow | Mouse | Up / Down |

| Style | Attack | Secondary | Special | Extra |
|-------|--------|-----------|---------|-------|
| Warrior | Three-hit combo; lunge while sprinting; air strike, a flying one out of a sprinting leap | Hold to block, walking slowly behind it; raise it just in time to parry | Heavy, guard-breaking blow | - |
| Mage | Firebolt | Frost nova (freezes) | Lightning | Heal |
| Ranger | Hold to draw, aim, release | Three-arrow fan | Arrow volley | - |
| Rogue | Quick stab | Throw a stone to lure enemies | Execute | Smoke bomb |

**Aiming the bow.** With the mouse, a drawn bow points at the cursor, at any angle: you turn to face whichever side
it is on, and from the saddle you twist round to shoot behind while your mount carries on. The three-arrow fan spreads
about the cursor too. Arrows still drop in flight, so aim a little high at distant targets. On a gamepad, up and down
swing the bow within a narrower arc.

**Arts.** Fighting fills the **Art** meter: landing blows, shots and spells, felling enemies, parrying, perfect
dodges and, a little, being hurt. Once it is full, your style's art spends all of it. It needs both feet on the
ground, out of the saddle, and nothing breaks it off once begun. Defeat empties the meter.

| Style | Art |
|-------|-----|
| Warrior | **Tempest**: three spinning cuts that strike both sides, the last throwing foes back |
| Mage | **Starfall**: six burning stones come down about the nearest foe ahead |
| Ranger | **Hawk Shot**: one great arrow that passes through everything short of stone |
| Rogue | **Knife Dance**: eight knives in every direction, and you slip from sight behind them |

A ring closing over an enemy means it is noticing you, and an eye that it is after you (red as it strikes).

The rogue crouches to sneak, and is hidden while crouching in bushes or tall grass. Striking an enemy that
has not found you is a sneak attack (four times the damage), and striking an aware one from behind is a
backstab. "Execute", with its key Q, appears over an enemy you can finish off: one that is staggered or frozen, or one
that has not found you while you are behind it or hidden. A brute survives its first execution.

Every style can dodge: F springs the way you are steering, or back if you are not, and nothing touches you
for a moment. It costs stamina and needs a moment before the next. Slip through a blow or a shot for a **perfect
dodge**: the stamina comes straight back, and an attack made within two seconds hits half as hard again.

Your weapon is in your right hand whichever way you face, and a shield on your left arm. **G** puts them away and takes
them out again. Large weapons (axe, spear, hammer, staff, bow and the two-handed ones) and shields ride on your back,
slanting with it as you walk and sprint, the sword and dagger in a scabbard on one hip, which is the far one when you
face left. You can do it
standing, running, creeping, jumping or in the saddle, though not while sprinting. Attacking with the weapon
away takes it out first and then strikes, and changing weapon puts one away before drawing the next. It
is put away by itself while you talk or fish.

A warrior's axes and hammers hit harder and slower than the sword, and spears reach further.

**Two-handed weapons** are held in both hands and leave none for a shield. For their weight they outdo the one-handed
ones: the greatsword cuts long and heavy, the great axe lands the most crushing blows of all, and the halberd reaches
furthest. The hunting bow takes both hands too.

**Shields** go beside any one-handed weapon, or an empty hand. While one is in hand, blows from the front hurt less
without doing anything, and a warrior blocks better with it. Put away on your back, it does nothing.

| Shield | Blocking (stamina cost, share of the blow that still hurts) | Parry window | Blows from the front |
|--------|-----------------------------------------------------------|--------------|----------------------|
| None | Full cost, 15% | 0.2s | Unchanged |
| Buckler | 20% less, 10% | 0.3s | 5% less |
| Kite shield | 35% less, 5% | 0.23s | 10% less |
| Tower shield | 55% less, nothing | 0.2s | 15% less |

Practise on the dummy by the smithy; it never hits back. Slimes, ember slimes, shellbacks and cave spiders haunt the cave, and the Wilds hold
skeletons, bandit archers, spitting briars, a brute and a stone golem (another stands in the Barrow), and wisps at night. Frost
wolves, snow imps and the Rime Troll hold Frostfell, and mire toads, the drowned and Old Gulper the Mirefen, with
wisps there too at night. Cinder hounds, pyre imps, ember slimes and the Slag Colossus hold the Ashlands. The enemies of two areas also prowl the wilderness between them. Goblin sappers and the Brass Warden hold the Windspire. A shieldbearer stands guard in the Wilds and another in the Barrow. A boss's health shows across the top while you fight it. If you are defeated you return to the last checkpoint with the enemies restored (from the
wilderness, to the area you set out from), and any place without enemies restores your health, stamina and mana.

In a conversation, E, Enter or Space finish the line and then continue, W / S or Up / Down pick a reply, and
Esc or C walk away (gamepad: Y or A, D-pad or left stick, B). The mouse can click through lines and pick
replies. Who you have already met, and the choices you have made, are remembered in your saved game.

In the wardrobe, S or Down (or E) steps into the choices, W / S or Up / Down pick a line, A / D or Left / Right
change it, and E or Enter select. W or Up past the first line steps back out, where A / D turn tabs again. C opens
the wardrobe with the choices already stepped into (gamepad: D-pad or left stick, A, and B to close). The arrows
and color swatches can also be clicked. Your choices change looks only, and are saved when you close the screens.

## Gear

Weapons, shields, outfits and hats are things you own and equip. Press Tab (or B and then change tab) and take the Gear tab:
choose a piece to equip it, or choose an equipped one to take it off (the tunic stays on until another outfit
replaces it). You can change wherever the screens open, in the saddle too. Equipping a two-handed weapon sets your
shield aside, and it comes back with the next one-handed weapon. Every character starts with the longsword, crystal
staff, hunting bow, dagger, buckler and tunic. A game saved before gear was owned keeps whatever it wore and held.

| Gear | Effect | Where from |
|------|--------|------------|
| Battle axe, spear | Slower and harder, or a longer reach (and a lance from a galloping mount) | The stall, 35 coins |
| War hammer | The hardest, slowest one-handed blows | The stall, 70 coins |
| Halberd | Two-handed: the longest reach, and a lance from a galloping mount | The stall, 80 coins |
| Greatsword | Two-handed: long, heavy cuts | The stall, 90 coins |
| Great axe | Two-handed: the most crushing, slowest blows | The stall, 100 coins |
| Kite shield | See the shields under Playstyles | The stall, 75 coins |
| Tower shield | See the shields under Playstyles | The stall, 130 coins |
| Plate armor | You are hurt 20% less | The stall, 110 coins |
| Mage's robe | Spells hurt 15% more, mana returns 35% faster | The stall, 110 coins |
| Dress (feminine figure) | None | The stall, 30 coins |
| Helmet | You are hurt 10% less | The stall, 60 coins |
| Wizard hat | Spells hurt 10% more and cost 20% less mana | The stall, 65 coins |
| Feather cap | Arrows hurt 15% more | The stall, 50 coins |
| Bandana | Melee blows hurt 10% more | The stall, 50 coins |
| Straw hat | Stamina returns 25% faster | The stall, 25 coins |
| Crown | The Art meter fills 25% faster | Take it from the Barrow King |

What gear does adds to forged upgrades, potions, charms and traits, and the Character tab shows the sum. Every
hairstyle, hat, weapon and shield goes with either body, as does every outfit but the dress: with the masculine one the
tunic is worn instead, and the dress goes back on with the feminine one.

## Fire and ice

- Fire that lands sets an enemy **alight**: the flames wear at it for 3 seconds. Frost puts them out.
- Fire **thaws** a frozen enemy, hitting half as hard again.
- A heavy blow or the finisher of a combo **shatters** the ice on a frozen enemy: it hits 40% harder and the
  splinters cut whoever stands near. Bosses are too big to shatter.
- **Cinder oil** and **rime oil** put fire and frost on your blades and arrows for 30 seconds. Cinder sets alight;
  rime chills, and a third chill in quick succession freezes. One oil wipes off the other.

## Water and lightning

- A **water flask** (thrown like a fire flask) or standing out in **rain** leaves an enemy wet for 8 seconds,
  dripping. Water also puts out flames and a powder keg's fuse.
- **Lightning** hits the wet half as hard again and runs on to every other wet enemy close by, at half strength.
- **Frost** freezes the wet at once.
- **Fire** on the wet only boils off as steam: it dries them and does not set them alight.

## Frostfell

The road at the far west end of the village crosses the frost pass into Frostfell, where Torvald the Guide
camps. It is a hard country:

- **Cold.** A meter under your mana fills away from a fire, twice as fast in a blizzard and faster at night. Full,
  you are **frostbitten**: slower, quick to tire, and losing health, though never the last of it, until you have
  warmed well through. Stand by any campfire, drink hearth cider (the cold cannot gain on you for two minutes), line
  your coat at the anvil, or win the Winter Heart.
- **Ice.** On sheets of ice you are slow to start, stop and turn.
- **Rotten ledges** span the chasm. Each holds a moment after you step on it, falls, and later forms again. Keep
  moving.
- **Snow** always falls, and what would be a rain shower elsewhere is a blizzard here.

**Frost wolves** run you down and leap from a way off, and the first to see you howls up any near it. Block the
leap or step out from under it. **Snow imps** keep their distance and lob snowballs, which chill you: dodge them,
block them or cut them down. Fire does half as much again to everything born here, frost very little, and none of
them can be frozen.

At the head of the pass sits **the Rime Troll**:

- Its coat of ice turns blades and arrows, unless it is reeling or your weapon is oiled with cinder. Fire melts the
  coat for a few seconds, and then everything bites hard. Frost puts the coat back.
- Up close it clubs. From further off it drives spikes of ice along the ground: jump them, dodge through or block.
- At half health it quickens, sends spikes both ways and calls two wolves.
- It cannot be harmed from outside its ground.

Its fall leaves the Winter Heart behind.

## The Mirefen

A boardwalk at the west side of the village leads through the wetlands into the Mirefen, where Sedge the Eel-catcher
keeps a landing.

- **Bog.** Black water lies in long stretches. Wading it, on foot or in the saddle, you cannot sprint, are slow and
  jump low. Take the ledges over it, drink a wader's draught, or win the Heron Plume.
- **Marsh gas.** Vents gather a green cloud by turns, with a thin wisp first. Linger in one and you are poisoned.
  Any flame sets it off (a firebolt, a fire flask, a cinder-oiled weapon, a powder keg), and the blast hurts
  whoever is near, enemies far more than you. A spent vent is quiet for a while.

**Mire toads** hop after you and lash with their tongues from well beyond a blade's reach, dragging in whoever
stands off. Block it, dodge it or close in first. **The drowned** lie under the water with only the crown of a skull
showing, and stand up when you come close. A rogue can strike one before it wakes.

At the far west end squats **Old Gulper**:

- Its tongue reaches further than any toad's.
- Crowd it and it comes down on its belly, crushing whoever is under it and throwing a wash of mud along the
  ground: jump the wash, dodge through or block.
- From further off it flops too, to send the wash after you.
- At half health it quickens, sends mud both ways and croaks up more toads and a drowned one.
- It cannot be harmed from outside its ground.

Beating it gives the Heron Plume.

## The Windspire

The bell tower on the eastern heights of the village is climbed floor by floor, past Ansel the Watchwarden at the
door. Its old works still turn, and go back to how they were found whenever you come in.

- **Levers** (E) stay where you put them, and levers that work the same thing move together.
- **Gates** rise for whatever works them, and never come down on anyone.
- **Blocks** slide when you walk into them. They weigh down **pressure plates** and make a step up to what you
  cannot jump to.
- **Bells** ring when struck by a blade, arrow, spell or blast, and some hold a gate open while they sound.
- **Lifts** go up and down by turns.
- **Updrafts** carry you up a floor. Keep low (S) to sink through one.

**Goblin sappers** keep their distance and lob lit bombs, which lie where they land until the fuse runs out. Strike
one to bat it back, or snuff it with a frost nova or a water flask. At the top waits **the Brass Warden**:

- Its brass turns every blow, arrow and spell aside unless it is reeling.
- Ring a bell beside it to set it reeling. Each bell takes a few seconds to settle before it will do so again.
- Frost and a parry also check it, but only for a moment.
- It beats the floor to send a ridge of rubble along it: jump it, dodge through or block.
- At half health it quickens, sends rubble both ways and winds up two more sappers.
- It cannot be harmed from the shaft you rose by.

Beating it gives the Skylark Feather, and a rope at the top takes you back down to the door.

## Stone golems

A golem is a walking heap of boulders. Blades and arrows glance off it from any side, and it does not burn. Its
answers are a heavy blow, lightning, a parry or frost: while it is staggered or frozen everything bites. It raises both
fists and brings them down, sending a ridge of broken rock along the ground: jump it, dodge through it or block it.
It survives its first execution, as a brute does. It leaves iron ore and a heartstone.

## Slimes and poison

A slime only gets anywhere by hopping, and pounces once close. A pounce that gets through your guard poisons
you: poison wears at your health for a few seconds but never takes the last of it. An antidote ends it, as does
resting somewhere without enemies. Block the pounce, or get out of its way.

**Ember slimes** smoulder in the cave and the Barrow. While one burns, fire does nothing to it. Drench or chill it
and it goes dull for 8 seconds, taking half as much damage again from everything but fire; fire kindles it again.
Its pounce does not poison. It leaves ember jelly.

## The Slime Queen

By the cave's village mouth stands a stone bowl with a crown carved over it. Fill it with 3 slime gel and the
queen answers. She is optional, and can be called again whenever you come back with more gel.

- She hops after you, and her bite poisons.
- She slams to send waves along the floor: jump them or dodge through.
- Keep away or climb out of reach and she lobs gel, which poisons too. Dodge it, block it or cut it down.
- At half health she quickens, sends waves both ways and calls two slimes.

Beating her the first time gives the Royal Jelly charm. Old Garrick has an errand about her once you have dealt
with the spiders.

## The Old Workings

West of Old Garrick, a winch leads down from the cave into the Old Workings, a mine of sealed chambers kept by Wenna
the Winchwright. It can be gone down as often as you like.

- **Chambers.** A gate shuts each one until nothing in it is left standing. Which enemies hold a chamber differs from
  trip to trip, and they cannot be harmed from its landing.
- **The haul.** Each chamber cleared adds coins and materials, more the deeper it is. It is not yours until you bring
  it up: ride a winch from any landing. A defeat loses the whole haul and leaves you at the head of the winch.
- **Boons.** Each chamber cleared lets you take one of three boons at a boon stone. A boon lasts until the trip ends.
- **Leaving and returning.** Every trip starts again at the top with every gate shut. A saved game keeps a trip under
  way, with its cleared chambers, haul and boons.

| Boon | While the trip lasts |
|------|----------------------|
| Whetted | Blows, arrows and spells hurt 15% more (stacks) |
| Hardened | You are hurt 12% less (stacks) |
| Tireless | Stamina and mana come back 40% faster |
| Fervent | The Art meter fills 50% faster |
| Thirsting | Each enemy that falls gives back 6 health (stacks) |
| Springheeled | You jump higher |
| Kindled | Blades and arrows set alight, unless an oil is already on them |
| Greedy | Later chambers add half as many coins again, but you are hurt 15% more |
| Mended | All your health comes back at once (stacks) |

## Briars

A briar is rooted where it grows. From a few paces it spits a seed in an arc, and up close it snaps. Block the
seed, or swing as it arrives to bat it back: it returns with three times the force and leaves the briar reeling.
Fire hurts a briar twice as much.

## Shellbacks

A shellback's shell turns blades and arrows that strike it from in front. Get behind it (it is slow to turn,
and slower still just after it lunges), burn or freeze it, or hit it hard: a heavy blow, lightning or a parry
throws it on its back, soft side up, until it can right itself.

## Shieldbearers

A shieldbearer's shield turns blades and arrows from the side it faces. Get behind it (it is slow to bring the
shield round), break the guard with a heavy blow, use fire, frost or lightning, or strike while it follows its own
swing through.

## Pots, loose rock, springcaps and traps

- **Urns** stand in the Wilds, the cave and the Barrow. Break one with a blade, an arrow, a burst or your mount for
  coins and sometimes more; the barrow's hold grave relics. The crash is heard. They are back a few minutes later.
- **Dripstones** hang cracked from the roofs of the cave and the Barrow. Walk beneath and they tremble, then fall:
  keep moving, or creep under as a rogue. No guard stops one. Shoot one down onto an enemy and it hits hard.
- **Springcaps** throw you higher than you can jump when you come down on them, higher still with jump held.
- **Powder kegs** stand about the camps and ruins of the Wilds. A blade, an arrow or a gallop lights the fuse and
  fire sets one off almost at once; get clear, or dodge as it goes up. The blast hurts everything near, you
  included, breaks pots and sets off the keg beside it. A frost nova puts a fuse out.
- **Floor spikes** in the Barrow sink, show their points and drive up in a steady rhythm. Time your crossing, jump
  or dodge them. No guard stops them. The dead on their rounds step round them, but one chasing you does not.

## Cave spiders

Cave spiders hang on threads in the cave and the Barrow, and drop on whoever passes beneath. Creep (crouch) or be
hidden to slip under one, or strike it down: anything that hits it brings it to the ground. It bites up close and
spits web from a distance. Block the web, cut it down, or step aside. Webbed, you are slow, cannot sprint and
jump low for a few seconds; a dodge tears you free at once.

## Mimics

Not every chest is a chest. A mimic sits exactly as one does, but for a rare glint under its lid, and springs on
whoever stands by it or strikes it. It hops after you and bites hard. Struck before it wakes, it takes a rogue's
sneak attack. It carries a crystal shard, iron and a good many coins.

## Champions

From level 3, a visit to a hostile place often turns up a **champion** among its enemies: one in a crown and a
colored glow, named when it spots you. After dark they come more often, sometimes two together. A champion is
tougher, hits harder, pays double the experience and three times the coins, and always drops a Champion's crest.

| Champion | |
|----------|---|
| Hulking | Far more health, and light blows do not make it flinch |
| Frenzied | Does everything faster |
| Leeching | Heals with every blow it lands |
| Volatile | Bursts a moment after it falls: step away, or let others stand close |

Bosses, the pit's challengers and anything that hides are never champions.

## The Ashlands

A road from the far end of the Wilds leads into the Ashlands, where Orla the Charburner keeps a camp.

- **Lava** fills the gaps in the ground. Falling in sends you back to your checkpoint.
- **Flame vents** spit, then throw up a column of fire that burns whoever stands in it, your enemies too. It cannot
  be blocked.
- **Ash** always falls, and no rain comes.

**Cinder hounds** run you down and leap as frost wolves do, and the first to see you howls up any near it. **Pyre
imps** keep their distance and lob coals: dodge them, block them or cut them down. Frost does half as much again to
everything born of fire, fire very little, and none of them can be set alight. Water on them hurts too.

At the far end waits **the Slag Colossus**:

- While its crust is hot, blades and arrows glance off unless it is reeling. Frost (rime oil too) or water cools it for a
  few seconds, and then everything bites hard. Fire heats it again.
- Up close it brings its fists down. From further off it sends a wave of molten rock along the ground: jump it,
  dodge through or block.
- At half health it quickens, sends waves both ways and calls two ember slimes.
- It cannot be harmed from outside its ground.

Its fall leaves the Salamander Scale behind.

## The Icefall, the Coast and the Glasslands

Each lies at the far end of a road: the Icefall past the Wilds, the Coast past the Mirefen and the Glasslands past the
Ashlands. Each has a building with a keeper, a ridge chest and another at the far end, and a boss.

| Country | Building and keeper | Others | Boss |
|---------|-----------------|--------|------|
| The Icefall | The longhouse, Sigrun | Ulf the Ridge Guard | Hrimgar the Elder, a troll of old ice, with frost wolves and snow imps about |
| The Coast | The lighthouse, Maren | Pell the Wreck-picker | The Brine Mother, with the toads, the drowned and wisps |
| The Glasslands | The glassworks, Orsolya | Kest the Shard-gatherer | The Obsidian Colossus, with cinder hounds, pyre imps and ember slimes |

Their keepers and guides have errands, and a word of what you have done once the boss falls.

## Charms

A charm is a relic that does one thing while you wear it. Put one on or take it off in the inventory (B). You can
wear one at first and two from level 5.

| Charm | While worn | Got from |
|-------|------------|----------|
| Toadstone | Poison cannot take hold | The market stall, 45 coins |
| Lodestone | Coins fly to you from three times as far | The market stall, 60 coins |
| Wellspring Pearl | Stamina and mana come back a third sooner | Your first bounty |
| Leech Fang | Each enemy that falls gives back 8 health | Your third bounty |
| Last Ember | Below half health you hit 25% harder | Your fifth bounty |
| Royal Jelly | You heal 1 health every second | The Slime Queen |
| Winter Heart | The cold cannot take you, and you keep your feet on ice | The Rime Troll |
| Victor's Laurel | Whatever strikes you does a sixth less harm | Your first win of the champion's trial |
| Heron Plume | Bog water does not slow you, and no tongue drags you | Old Gulper |
| Skylark Feather | Hold jump in the air to glide down | The Brass Warden |
| Salamander Scale | Flame vents and thrown coals cannot burn you | The Slag Colossus |
| Foreman's Lamp | Hauls from the Old Workings hold a quarter more coins, and each trip down opens with a boon | Clearing the deepest chamber of the Old Workings |
| Warden's Seal | Whatever strikes you does a tenth less harm | Swearing to the Bellwardens |
| League Lantern | Fallen enemies leave a fifth more coins, and coins fly to you from twice as far | Swearing to the Lantern League |
| Covenant Brand | Blades and arrows are set alight, unless something else already coats them | Swearing to the Ember Covenant |
| Circle's Lens | The Art meter fills a third faster, and spells cost a tenth less mana | Swearing to the Pale Circle |

## Bounties

The board between the cottage and the smithy posts hunting contracts that can be taken again and again. Take one
at a time, fell what it asks for, and return to claim its coins and experience. Giving one up loses its count.
Contracts for the Ashlands, the Icefall, the Coast and the Glasslands are posted once you have been there.

| Contract | Asks for |
|----------|----------|
| Rattling bones | 4 skeletons |
| Highwaymen | 3 bandits |
| Weeding | 3 briars |
| Slime clearing | 5 slimes |
| Hard shells | 2 shellbacks |
| Cobwebs | 3 cave spiders |
| Night wings | 4 great bats |
| Walking stones | 2 stone golems |
| Live coals | 2 ember slimes |
| Wolf pack | 4 frost wolves |
| Snowball fight | 3 snow imps |
| Shield wall | 2 shieldbearers |
| Too many toads | 4 mire toads |
| Restless water | 3 of the drowned |
| Powder monkeys | 3 goblin sappers |
| Coal pack | 4 cinder hounds |
| Put out the pyres | 3 pyre imps |
| Ice runners | 5 frost wolves |
| Ebb tide | 4 of the drowned |
| Molten pools | 3 ember slimes |
| Big game | The brute |

## The fighting pit

Steps beside the tavern door lead down to the pit, kept by Brannoch. Press E at the gong and choose a trial. Its
challengers come in waves with a short breath between, and the wave and time are shown at the top of the view. The
powder kegs on the sand are as dangerous to them as to you. Alone, falling or leaving loses the trial; in a shared
game it goes on while anyone is still in the pit.

| Trial | Waves | First win |
|-------|-------|-----------|
| Initiate's | 3 | 60 coins, 120 XP, 3 healing draughts |
| Veteran's | 4 | 130 coins, 260 XP, 4 iron ore, 2 crystal shards |
| Champion's | 4 | 220 coins, 450 XP, 2 heartstones, Victor's Laurel |
| The Moot's | 4 | 150 coins, 400 XP |

Each is opened by winning the one before, and the gong offers only those opened. The Moot's is opened by naming a banner to Brannoch for the Moot instead. Winning again pays a quarter of the coins and experience, and your
quickest time is kept. What falls in the pit counts like anything felled elsewhere. In a shared game, everyone in
the pit fights the same trial and each is paid for their own record.

## Bestiary

The Bestiary tab lists each enemy once you have felled one. Fell enough and you **study** it, which tells you where it
is weak and has your blows, arrows and spells hurt it 8% more; fell more and you **master** it, for 16% more.

| Enemy | Studied | Mastered |
|-------|---------|----------|
| Most | 5 | 20 |
| Shieldbearer, brute, stone golem, mimic | 3 | 10 |
| Bosses | 1 | 3 |

## Fishing

Stand on a bank at the first stream, the pool by the cave mouth, the near side of the cave lake, the hole in the
ice at Frostfell or the channel by Sedge's landing, and press E to cast. The float dips when something only nibbles: wait. When it goes under and a `!` shows over it, press E again.
Pulling early scares the fish and waiting too long loses it. Moving, or Esc, puts the rod away.

| Catch | Where | Sells for |
|-------|-------|-----------|
| Silver minnow | Anywhere | 3 |
| Mud eel | The Mirefen | 11 |
| Frost char | Frostfell | 12 |
| Brook trout | Village waters | 7 |
| Storm eel | Village waters, only in rain | 14 |
| Glowfin | The cave lake | 9 |
| Goldscale | Village waters, rarely | 40 |
| Old boot | Anywhere | 1 |

## Rain

A shower passes over the outdoor places every few minutes (in Frostfell, a blizzard). While it lasts, enemies out in it are wet, fish bite twice as soon, eels rise,
plants, ore and log piles outdoors come back twice as fast, and the garden grows twice as fast.

## Day and night

The outdoor places go round a ten minute day: six minutes of daylight, half a minute of dusk, three minutes of
dark and half a minute of dawn. Lamps, torches, campfires and windows light up, you carry a small light of your own, stars come out
and, outside Frostfell, fireflies drift when it is not raining. In the dark enemies see a quarter less far, and moonflower beds grow
twice as fast.

Wisps walk the Wilds after nightfall. They hang in the air at a distance and throw cold light, which can be
dodged, blocked or struck down, and they are gone again by day. A felled one leaves a wisp ember: sell it, or
brew it with a moonflower into a Nightfall draught.

## Levels and traits

Felled enemies and finished quests give experience, and each level (up to 12) takes more than the last and
brings two trait points. A trait must be discovered before it can be trained, and the Traits tab (T) shows only
those you have. Traits can be trained and given up at
any time, at no cost: giving one up also gives up those that stand on it, and every point comes back.

There are six paths, each a tree: a root (1 point), two branches that each rise through two traits (1 point,
then 2) and a crown (3 points) that needs both branches. A whole path costs 10 points and the highest level
brings 22, so you cannot have everything. Warrior, Mage, Ranger and Rogue traits count only while you fight
that way; Rider and Wayfarer traits always count.

| Path | Root | One branch | Other branch | Crown |
|------|------|------------|--------------|-------|
| Warrior | Heavy Hands: melee +10% | Shield Arm: cheaper blocking; Keen Guard: easier parry, then a stronger attack | Sunder: cheaper, harder heavy blow; Whirlwind: finishers strike behind too | Last Stand: survive a defeating blow, once in 90s |
| Mage | Arcane Study: spells +10% | Wildfire: wider firebolt burst; Chain Lightning: leaps to a second foe | Clear Mind: spells cost less; Deep Winter: wider, quicker frost nova | Mana Ward: mana takes part of each blow |
| Ranger | Steady Aim: arrows +10% | Quick Draw: faster draw; Piercing Arrows: full draws pass through foes | Fletcher: bow costs half the stamina; Wide Fan: five arrows | Arrow Storm: thicker, more frequent volley |
| Rogue | Light Feet: faster creeping | Ambusher: stronger sneak attack; Assassin: executions fell brutes, hurt bosses more | Cutthroat: stronger backstab; Smoke Master: longer, more frequent smoke | Shadowstep: a dodge slips out of sight |
| Rider | Horsemanship: mount takes less harm | Long Wind: mount tires less; Thunder Charge: charges and trampling +50% | Sure Seat: not thrown by heavy blows; Loyal Beast: a bolted mount returns sooner | War Beast: mount hits harder and is tougher |
| Wayfarer | Vigor: +20 health, stamina and mana | Warding: take 10% less; Renewal: stamina and mana return faster | Fortune: coins +50%; Alchemy: potions and flasks +40% | Paragon: +20 more of each and all harm +10% |

Traits are discovered by being taught, by reading a book left in the world (press E) or by beating a boss. A
trainer teaches all they know at once, for nothing, when asked.

| Source | Traits |
|--------|--------|
| Brannoch the Pitmaster | Heavy Hands, Shield Arm, Sunder |
| The wizard | Arcane Study, Wildfire, Clear Mind |
| The hill guard | Steady Aim, Quick Draw, Fletcher |
| Lark the bard | Light Feet, Ambusher, Cutthroat |
| The forest guard | Horsemanship, Long Wind, Sure Seat |
| Gran Elsbeth | Vigor, Warding, Fortune |
| Books in the village | Loyal Beast, Whirlwind |
| Books in the cave | Chain Lightning, Smoke Master |
| Books in the Wilds | Thunder Charge, Keen Guard |
| A book in the Barrow | Assassin |
| Books in Frostfell | Deep Winter, Wide Fan |
| Books in the Mirefen | Alchemy, Piercing Arrows |
| A book in the Windspire | Renewal |
| The Slime Queen, Barrow King and Rime Troll | Mana Ward, Last Stand, Arrow Storm |
| Old Gulper and the Brass Warden | Shadowstep, War Beast |
| Your first win of the champion's trial, or any after | Paragon |

The game shows each trait's exact numbers. On the Traits tab, S steps onto the row of paths, where A / D choose
one, and S again into its tree: W climbs from the root, A / D change branch, and E trains or untrains. S from the
root, or W from the crown, goes back to the paths. T goes straight to them, and a click does any of it.

## The Barrow

The crypt door at the east end of the Wilds' ruins leads down to the Barrow. Great bats hang just out of easy
reach and dive at you: strike as they come down, or shoot them out of the air. In the hall beyond sits the
Barrow King.

- Up close the king cleaves. Block it, parry it, or stay out of reach.
- From further off the king strikes the floor and sends green fire along it. Jump over it, or dodge through.
- At half health the king quickens, sends fire both ways and calls bats.
- Only lightning or a parry staggers the king, and only briefly; frost holds just as short a time.
- The king cannot be harmed from outside the hall.

Like other enemies, the king is back each time you return. The first fall leaves you the crown.

## Quests

A gold `!` over a head always means a quest: either that one has an errand for you (talk to them and take it on, or
not yet), or one of your quests is after them, as the person to carry word to or an enemy still to be brought down.
Errands are mostly the story's and the errands of people you have come to know: hearing the halls out, settling the
cairns, choosing a champion, climbing the tower. A few ask you to defeat an enemy or carry word. A gold `?` marks who
to report to once it is done, and a grey one an errand of theirs still under way. Rewards are coins, potions,
materials, free upgrades, recipes and charms. Your bounty and the first quests are tracked at the top right, three
lines in all, and the Journal tab (J) lists those you have taken on, telling what a finished one paid. Quests are saved
with your game.

A hall that trusts you has one more errand of its own. A quest may also wait on what you have done: it is offered only once a hall has been met or sworn to, a cairn settled
or the Moot won, and a choice made in talk can end one (such as what is done with a guard who missed his watch).

The people with errands of their own, outside the story's halls:

| Quest giver | Where |
|-------------|-------|
| Gran Elsbeth | The cottage |
| Farmer, smith, hill and forest guards | Outdoors |
| Innkeeper, miner, wizard | Tavern, cave and the wizard's camp |
| Wenna the Winchwright | The Old Workings (the miner sends you) |
| Torvald the Guide | The camp in Frostfell (the hill guard sends you) |
| Brannoch the Pitmaster | The pit under the tavern |
| Sedge the Eel-catcher | The landing in the Mirefen (the innkeeper sends you) |
| Baker | Outdoors: wants to know why the great bell is silent |
| Ansel the Watchwarden | The foot of the Windspire (the baker sends you) |
| Orla the Charburner | The camp in the Ashlands (the forest guard sends you) |
| Sigrun, Ulf | The longhouse and the ridge of the Icefall |
| Maren, Pell | The lighthouse and the strand of the Coast |
| Orsolya, Kest | The glassworks and the plain of the Glasslands |

## The story and the four halls

The great bell of the Windspire, the Vesper, has hung silent since spring, and the cold is rising from the Old
Workings. Four halls disagree about why and what to do, and you are asked by each:

| Hall | Where | Aim | Sworn to, you get |
|------|-------|-----|-------------------|
| The Bellwardens | The garrison in the village | Keep the bell tolling, whatever it costs | Warden's Seal |
| The Lantern League | The exchange in the village | Let the valley stand on its own feet | League Lantern, and kinder prices at the stall |
| The Ember Covenant | The kiln in the Ashlands | Burn away what is rotten and begin again | Covenant Brand |
| The Pale Circle | The orrery in the Wilds | Learn what lies beneath before deciding | Circle's Lens |

Talk to a hall's head to meet it. Each has a first errand; once it is done an oath is offered, which gives its charm
and counts for the hall and against its rival (the Wardens against the Covenant, the League against the Circle). The
Journal tab lists the halls you have met, how they regard you and who you are sworn to.

The story runs from Gran's request to hear two halls out, through the four cairns (each mended by hand or handed to a
hall), a Moot fought in the pit under a hall's banner, and the climb to the belfry, to the bell itself, where
what you have done decides which ways of ending the story the Hollow offers. Along the way smaller choices (what to
do with a guard who missed his watch, a tavern's debt, a stranger in the Old Workings) change what people say and who
likes you.

## Biscuit and buried caches

Take the farmer three bones and the village dog, Biscuit, comes everywhere with you:

- coins that fall near the dog fly to you;
- it growls when a chest nearby is not a chest;
- it smells out caches buried in the village, the Wilds, the cave, the Barrow, Frostfell, the Mirefen, the Windspire
  and the Ashlands. Pass one by, on
  level ground, and Biscuit runs to it and barks, leaving a mound. Press E there to dig it up.

Ten caches are buried, each dug once.

## World map

Press M (or take the Map tab) for the land around. The land has areas, far apart and joined by roads, and only what
you have discovered is drawn: coming to an area for the first time reveals every area its roads lead to. What you
have visited within an area is listed under its name.

The map is larger than the screen. It opens on where you are; W / S turn it to the next area west or east, signs at
its edges point to those out of sight (click one to look there), and you can drag it with the mouse.

## Wilderness

Taking a road puts you in the wilderness between two areas, whose country shifts from the one into the other as you
go. Cross to its far end to reach the next area, or turn back to where you set out. Enemies, hazards, things to
gather and a chest lie along the way. A defeat there sends you back to the area you set out from.

Along each road are also:

- **A shrine.** Press E to pray (not from the saddle) for a blessing of 150 seconds, once each time you take the
  road: Strength on the road to the Wilds, Warmth to Frostfell, Wading to the Mirefen, Fireward to the Ashlands, Warmth to the Icefall, Wading to the Coast, Fireward to the Glasslands.
- **An ambush.** Enemies lie hidden past half way and spring from both sides.

## Mounts

The paddock east of the first stream holds three animals; press E by one to ride it. From then on R calls
your chosen mount anywhere outdoors (it is the horse until you pick another) and R again gets off, leaving it
standing there. At an indoor or underground doorway it waits outside; it comes with you along the roads to the
Wilds, Frostfell, the Mirefen, the Ashlands and the countries beyond them.

| Mount | Character | Own attack (F) |
|-------|-----------|----------------|
| Horse | Fastest | Rears and kicks |
| Dire wolf | Leaps highest | Pounces and bites |
| War boar | Slow and tough; heavy blows do not throw you | Gores, breaking guards |

Hold Shift to gallop (it uses the mount's wind, not your stamina) and ride through enemies to trample them.
In the saddle:

- Warriors keep their combo, block and heavy strike with longer reach. A blow struck at the gallop is a
  charge for 1.6 times the damage, or 2.2 times with a spear or halberd couched as a lance.
- Mages and rangers cast and shoot without slowing down.
- Rogues can slash, throw and use smoke, but cannot sneak or execute.
- The mount takes half of every blow. A brute's heavy blow throws you (except from the boar), and a mount
  that is worn down bolts and returns after 20 seconds.

You cannot talk or customize from the saddle. Resting anywhere without enemies restores your mount.

## Crafting and alchemy

Press E beside a plant, ore vein, log pile or crystal to gather it; it grows back after two minutes.
Enemies leave materials behind when they fall: bones from skeletons, leather and timber from bandits, a
tusk and iron from the brute, leather from great bats, gel from slimes, ember jelly from ember slimes, chitin from shellbacks, silk from cave spiders, redleaf and timber from briars, a crystal
shard and iron from mimics, embers from wisps, iron and a heartstone from golems, a frost pelt from frost wolves,
frostbloom from snow imps, pelts, crystal and a rime heart from the Rime Troll, toad hide from mire toads, bone
and iron from the drowned, hide, mirebloom and crystal from Old Gulper, brass cogs from goblin sappers, cogs, iron
and crystal from the Brass Warden, ash pelts from cinder hounds, emberbloom from pyre imps, a slag heart, obsidian and
crystal from the Slag Colossus, and a hoard from the Barrow King. Every champion also drops its crest.

| Material | Where |
|----------|-------|
| Redleaf, timber, iron ore, moonflower | Village fields and the Wilds |
| Frostbloom, timber, iron ore, crystal shard | Frostfell |
| Glowcap, crystal shard, iron ore | The cave (crystal also grows in the Wilds) |
| Crystal shard, iron ore | The Barrow |
| Mirebloom, toad hide, glowcap, timber, iron ore | The Mirefen |
| Emberbloom, obsidian, iron ore | The Ashlands |
| Star iron (for the temper, or sell it) | Hauls from the Old Workings |
| Ash pelt (sell it) | Cinder hounds |
| Slag heart (sell it) | The Slag Colossus |
| Brass cog (for sprung boots, or sell it) | The Windspire, in heaps and urns and on its goblins |
| Bone, leather, orc tusk, slime gel, ember jelly, chitin, spider silk | Fallen enemies |
| Heartstone (sell it, or take it to the smith) | Stone golems |
| Frost pelt (for the lining) | Frost wolves and the Rime Troll |
| Rime heart (for the lining, or sell it) | The Rime Troll |
| Champion's crest (for the war banner, or sell it) | Champions |
| Wisp ember | Wisps, in the Wilds at night |
| Redleaf, timber | Also fallen briars |
| Grave relic (sell it, or take it to the wizard) | Urns in the Barrow |

**Grow** herbs in the three garden beds in the village. Press E at a bare bed and plant one redleaf,
moonflower or glowcap that you carry; once it is ripe, press E again to harvest three. Redleaf ripens in two and
a half minutes, moonflower and glowcap in four (moonflower twice as fast at night). Beds grow while you play, wherever you are, and keep their
plants in your saved game.

**Forge** at the anvil in Bram's smithy. Upgrades are permanent: weapon edge, bodkin arrows, crystal focus
(spells), reinforced armor, mount barding, a fur lining that slows the cold, sprung boots that jump higher, a war
banner that gathers resolve faster and a star-iron temper (blows, arrows and spells alike). Most have three levels, and
the last of those needs a tusk (the lining's, a rime heart; the temper's, a heartstone).

**Brew** at the cauldron in Gran's cottage or at the wizard's camp. Put up to three ingredients in the pot
and boil them. Ten everyday recipes are written in your book once you have come by all they take; the others you
discover by trying mixtures. A mixture that makes nothing is lost. The anvil, cauldron, garden and Recipes tab
likewise list only what you have had the makings of.

| Potion | Effect |
|--------|--------|
| Healing, mana, stamina | Restore health, mana or stamina |
| Strength, stoneskin | Hit harder, or be hurt less, for 20 seconds |
| Veil | Enemies lose sight of you for 7 seconds |
| Nightfall draught (wisp ember) | Enemies lose sight of you for 16 seconds |
| Antidote | Ends poison and restores a little health |
| Fire flask | Thrown; bursts into flame |
| Water flask (leather) | Thrown; drenches whoever it bursts over |
| Cinder oil (timber and redleaf) | Blades and arrows set alight for 30 seconds |
| Rime oil | Blades and arrows chill for 30 seconds, and the third chill freezes |
| Snare (spider silk) | Thrown; holds enemies fast for 4 seconds, open to execution |
| Fisher's chowder (trout) | Restores more health than a healing draught |
| Deepwater tonic (glowfin) | Restores all your mana |
| Eel broth (eel) | Hit harder for 45 seconds |
| Ironhide draught (chitin) | Be hurt less for 45 seconds |
| Hearth cider (frostbloom and redleaf) | The cold cannot gain on you for 120 seconds |
| Wader's draught (mirebloom and toad hide) | Bog water cannot slow you for 90 seconds |
| Ashward draught (emberbloom and obsidian) | Flame vents and thrown coals cannot burn you for 60 seconds |

Using a potion takes a moment and then a second before the next. You start with two healing draughts. The
satchel, gear, coins, opened chests, upgrades, discovered recipes, quests, bounties, charms, experience, traits, the
bestiary and trial records are kept through defeat.

## Coins, trade and treasure

Fallen enemies scatter coins, which fly to you when you are close, and quests pay them. At the market stall
in the village you can buy potions, antidotes, hearth cider, wader's draught, fire and water flasks, cinder oil, timber, iron, leather, two charms and most gear, and sell the
materials and fish you carry.

Eighteen treasure chests, each with coins and something more, are hidden about: up in the village's heights, on a
high ledge in the cave, at the far end of the Wilds, in the Barrow King's hall, beyond the Rime Troll, beyond
Old Gulper, three on the way up the Windspire, two in the Ashlands, two each in the Icefall, the Coast and the Glasslands and one past the last gate of the Old Workings. Each opens once.

## Display

The game opens fullscreen the first time, and afterwards as you last had it. Its 640x360 world is enlarged to fit the screen or window while keeping its 16:9
shape, with black bars only where the shapes differ. Pixels are sharpest at whole multiples, such as three
times on 1920x1080 and four on 2560x1440. Text and panels are drawn at the screen's full resolution. F11, or
the pause menu, switches to a 1280x720 window, which can be resized, maximized or closed, and back again.

## Requirements

- Windows 10/11, 64-bit, or Linux x86-64 (glibc-based distro), with OpenGL 3.3.
- Multiplayer needs UDP between the players (port 24565 by default).
- Running from source needs the .NET build of Godot 4.7.2 and the .NET 10 SDK.

## Installing

Download the `.zip` for your platform from the latest
[Release](https://github.com/Markwardt-Labs/Pixel-Sidescroller/releases), extract it and run the executable
inside. To run from source, run `dotnet run --file Scripts/Run.cs` and press F5 in the editor.

## Documentation

| File | Covers |
|------|--------|
| [Docs/Api.md](Docs/Api.md) | The design and flow of the game's code |
| [Docs/Usage.md](Docs/Usage.md) | How to extend the game: levels, characters, tuning |
| [Docs/Architecture.md](Docs/Architecture.md) | The high-level design decisions |
| [Docs/Story.md](Docs/Story.md) | The story: the halls, the acts, the choices and the endings |
| [Docs/Components/](Docs/Components/) | Detail for individual components, one file each |
| [Docs/Project.md](Docs/Project.md) | This repository's tooling and workflow: `Scripts/`, publishing, CI |
