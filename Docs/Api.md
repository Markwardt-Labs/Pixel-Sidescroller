# API

This is a game, not a library: everything is internal to the one `PixelSidescroller` assembly. This
document covers the design and flow of its shape.

## Shape

`GameServices` is the composition root, an autoload that registers the player's tuning (`PlayerSettings`)
and save files, the menu, game and location scenes, the character art, the dialogue and quest files, the sound
effects, the music and the inputs; classes named `Thing` implementing `IThing` are registered by
convention. Nodes are the glue between the engine and plain classes that hold the rules: `Player` moves
a body using `IPlayerMotor` and picks its frame with `IPlayerAnimator`, `Npc` walks with `IPatrol`, and
`Game` joins the current `Level` and the `Player`. A `Level` is any location, outdoors or in, and its
`Door` markers lead to doors of other locations.

The player's look is an `Appearance`. `WardrobePage` shows the choices held by `ICustomizer`; the weapon, shield,
outfit and hat come from `IEquipment`, which `IGearMenu` equips. `IOutfitter` turns an appearance into an animation sheet
using `IHeroComposer`.

A `Campaign` is everything saved of one playthrough. `ICampaignStore` keeps them, `MainMenu` puts the chosen
one in `ICampaignSession`, and `Game` takes it up and saves it as play goes on.

How the player fights is `IPlayerCombat`: given a command and the `PlayStyle` (which the equipped weapon decides), it returns a pose, limits on
movement and the `CombatEvent`s that happen; `IVitals` holds the resolve its arts spend. `Battlefield` turns those events into hits, projectiles and
effects, lets each `Enemy` sense (`IPerception`), act (`IEnemyBrain`) and meet blows, and `CombatHud` shows `IVitals`.

`IMount` holds the chosen animal, whether it is ridden, and its health, wind and attack. While ridden it
yields the movement and its own `CombatEvent`s, which `Player` merges with the rider's. A `Steed` in a
level's `Mounts` node is one waiting to be chosen.

`IRecipeLibrary` reads items, recipes, upgrades, loot and prices as a `CraftingBook`. `IWorkshop` holds the
rules of forging, brewing, using, looting and trading over what `ISatchel` holds, and sums gear and `IBuffs` into the
`Boons` the battlefield applies. An `IMenu` is a list of rows that `MenuPane` draws, either in `MenuScreen` for a
station (the anvil's, the cauldron's, the stall's among others) or on a tab of `TabScreen` (the satchel's, the
recipe book's).

`TabScreen` holds the screens about the character; `Game` fills it with the menus, an `ICharacterSheet` summary
and a `MapState` of what has been discovered. Its map page draws what `IWorldGeography` lays out, painted by
`IWorldMapPainter`.

`IAreaNetwork` says which areas are connected, each by a `Road`. `IWildernessBuilder` makes a road's `Level` from
those of its two areas, on ground laid out by `IWildernessPlanner` in tiles from `IBlendedTiles`, and the level's
`Transition` says how its country changes along it.

`IAngler` holds the rules of fishing from a `FishingSpot`, and the game scene's `FishingLine` draws it.
`IWeather` says how hard it is raining and `IDaylight` how far night has come on; `Game` tints the world by it
and lights each level's `Glow`s.

`ICharms` says what the worn relics add, and `IBountyBoard` holds the repeatable hunting contracts, which
`BountyMenu` shows at a `Board` station.

`IGauntlet` runs a trial's waves inside `Battlefield`, `ITrials` keeps the records and pays for wins, and
`TrialMenu` shows them at a `Gong` station. `IBestiary` records what falls and sums it as a `MasterySet`, which
`BestiaryMenu` lists on its tab.

`IDelve` holds a trip down the Old Workings: its depth, haul and boons. `DelveMenu` offers them at an `Altar` station,
and `Game` begins, banks or loses the trip as the player comes and goes.

A level's `Lever`s, `PressurePlate`s and `Chime`s power its `Gate`s and `Updraft`s by name; `Battlefield` works them,
along with its `Block`s and `Lift`s.

`IGarden` holds what the satchel's garden beds grow, `GardenBed` marks one in a level and `GardenMenu` plants it.

`IExposure` holds how far the cold has got into the player, fed each step with the `Climate` round them. `IcePatch` and
`Crumble` are the ice and rotten ledges of a level, `BogPatch` and `GasVent` the bog and marsh gas, `FlameVent` the
burnt country's fire and `Shrine` a wayside blessing.

`IProgression` turns experience into levels and trait points. `ITraits` records which `Trait`s have been discovered, trains and untrains
them and says what those held do: to `Boons`, to vitals, to coins found and to items used. A `TraitSet` carries the ones that count to
wherever a move is resolved. `IChampions` picks which of a level's enemies are champions, and
`IEnemyBrain.Crown` makes one.

A `Hound` follows by its `ITrail`, and a level's `Cache`s are what it can smell out. A level's `Tome`s teach
traits.

An `Npc` names its `Character`. `IDialogueLibrary` reads what each one says as a `DialogueScript`,
`IConversation` follows one speaker's part of it, and `DialogueBox` shows it.

`IQuestLibrary` reads the quests and `IQuestLog` holds their rules over what `ISatchel` records: what each
character has for the player, what counts and what a report gives. `JournalMenu` is the journal and
`QuestBadge` the mark over a head.

In a shared game `ICoopSession` holds the connection over `ITransport`, and the game's `CoopSync` node keeps
the others in step: it draws them as `Companion`s, tells `Battlefield` whether to simulate the level or mirror
it and who else is in the fight, and passes on what each side does.

Sound effects are asked of `ISounds` and the music wanted is set on `ISoundtrack`; the `SoundPlayer` and
`MusicPlayer` nodes play them at the `ILoudness` volumes.

`PromptBanner` shows what is on offer, `PauseScreen` pauses and `DefeatScreen` covers a revival.
`FullscreenToggle`, the pause menu and the main menu switch `IGameWindow` between fullscreen and a window, and
`IDisplayChoice` remembers which.

## Flow

1. `Boot` restores the display choice and opens the main menu, which opens the game scene with a campaign: one
   of the player's own, or their character in the game they have just been let into.
2. `Game` loads the dialogue, recipes, quests and locations behind a black screen, then puts the player, the
   level and everything carried as the campaign has them.
3. Each physics step `Game` first lets `CoopSync` take in and send what the others need. `Player` then reads the inputs into a `PlayerCommand`, asks the move set what it does, asks
   the motor for a velocity, moves, and asks the animator for a frame.
4. `Battlefield` then resolves what the move did, advances enemies and projectiles, and reports a defeated
   player to `Game`, which fades out and brings them back.
5. `Game` remembers the last checkpoint passed, and returns the player to it after a fall below the level.
6. A player standing in a doorway is shown its prompt. Using it fades to black, swaps the level, places
   the player in the destination door and fades back.
7. Otherwise a player standing by a character is offered a talk. Both stop and face each other, the
   character's quests are worked into what they say, and play resumes when the conversation ends.
8. A player on the floor can open the tabbed screens, and holds still while they are up. On their own feet they can
   change their look in the wardrobe there: each change is worn at once, and closing the screens saves.
9. Pausing holds everything where it is until the menu closes, unless others are in the game. From it the player can leave for the main menu
   or quit, either of which saves first, as closing the window does.

## Level contract

A level is a scene whose root is a `Level` with its pixel size, whether it is outdoors, hostile, cold, marsh or ash, and a
`Doors` node of `Door` markers. A level that climbs is also `Storeyed`. It may have an `Enemies` node of `Enemy` nodes and a `Cover` node of
sprites to hide in, a `Mounts` node of `Steed`s, a `Gather` node of `Gatherable`s and a `Stations` node
of `Station`s, a `Garden` node of `GardenBed`s, a `Chests` node of `TreasureChest`s, a `Caches` node of `Cache`s, a
`Fishing` node of `FishingSpot`s and an `Ambience`. A `Shelters` node of `ReferenceRect`s keeps rain from under roofs.
It may also have `Urns`, `Dripstones`, `Springs`, `Kegs` and `Traps` nodes of the scenery that answers back, an `Ice`
node of `IcePatch`es, a `Hearths` node of markers to warm by and a `Crumbles` node of `Crumble`s, and a `Bog` node of
`BogPatch`es and a `Gas` node of `GasVent`s, a `Flames` node of `FlameVent`s, a `Shrines` node of `Shrine`s, and `Levers`, `Plates`, `Chimes`, `Gates`, `Blocks`, `Lifts` and `Updrafts`
nodes of contraptions. Enemies with a
`Trial` and `Wave` set are a trial's challengers, ones with a `Chamber` and `Pack` set are a company holding a
chamber, which a `Gate` with that number in `Seals` waits on, and `Ambush` ones that are also `Dormant` spring on whoever walks in
among them. Mounts can be ridden only in outdoor levels. It may have a `Checkpoints` node of markers; the starting level also needs a `Spawn`
marker. Doors and markers sit on the ground, because they are where the player's feet are placed. A level
must cover the 640x360 view. `Glow` nodes anywhere in it light up after dark, and a `CanvasModulate` named
`Dusk` is a tint of its own, which night takes over from.
