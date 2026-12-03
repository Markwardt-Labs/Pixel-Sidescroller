# API

This is a game, not a library: everything is internal to the one `PixelSidescroller` assembly. This
document covers the design and flow of its shape.

## Shape

`GameServices` is the composition root, an autoload that registers the player's tuning (`PlayerSettings`)
and save files, the game and location scenes, the character art, the dialogue and quest files, the sound
effects, the music and the inputs; classes named `Thing` implementing `IThing` are registered by
convention. Nodes are the glue between the engine and plain classes that hold the rules: `Player` moves
a body using `IPlayerMotor` and picks its frame with `IPlayerAnimator`, `Npc` walks with `IPatrol`, and
`Game` joins the current `Level` and the `Player`. A `Level` is any location, outdoors or in, and its
`Door` markers lead to doors of other locations.

The player's look is an `Appearance`. `CustomizeScreen` shows the choices held by `ICustomizer`,
`IOutfitter` turns an appearance into an animation sheet using `IHeroComposer`, and `IAppearanceStore`
keeps it between runs.

How the player fights is `IPlayerCombat`: given a command and the `PlayStyle`, it returns a pose, limits on
movement and the `CombatEvent`s that happen. `Battlefield` turns those events into hits, projectiles and
effects, lets each `Enemy` sense (`IPerception`) and act (`IEnemyBrain`), and `CombatHud` shows `IVitals`.

`IMount` holds the chosen animal, whether it is ridden, and its health, wind and attack. While ridden it
yields the movement and its own `CombatEvent`s, which `Player` merges with the rider's. A `Steed` in a
level's `Mounts` node is one waiting to be chosen.

`IRecipeLibrary` reads items, recipes, upgrades, loot and prices as a `CraftingBook`. `IWorkshop` holds the
rules of forging, brewing, using, looting and trading over what `ISatchel` holds, and sums gear and `IBuffs` into the
`Boons` the battlefield applies. `MenuScreen` shows an `IMenu`: the anvil's, the cauldron's, the stall's or
the satchel's. `ISatchelStore` keeps the satchel between runs.

An `Npc` names its `Character`. `IDialogueLibrary` reads what each one says as a `DialogueScript`,
`IConversation` follows one speaker's part of it, and `DialogueBox` shows it.

`IQuestLibrary` reads the quests and `IQuestLog` holds their rules over what `ISatchel` records: what each
character has for the player, what counts and what a report gives. `JournalMenu` is the journal and
`QuestBadge` the mark over a head.

Sound effects are asked of `ISounds` and the music wanted is set on `ISoundtrack`; the `SoundPlayer` and
`MusicPlayer` nodes play them at the `ILoudness` volumes.

`PromptBanner` shows what is on offer, `PauseScreen` pauses and `DefeatScreen` covers a revival.
`FullscreenToggle` and the pause menu switch `IGameWindow` between fullscreen and a window.

## Flow

1. `Boot` opens the game scene, which starts in the village, loads the dialogue, quests, saved volumes and
   satchel, dresses the player as last saved and loads the other locations.
2. `Game` limits the camera to the level and puts the player on the spawn point.
3. Each physics step `Player` reads the inputs into a `PlayerCommand`, asks the move set what it does, asks
   the motor for a velocity, moves, and asks the animator for a frame.
4. `Battlefield` then resolves what the move did, advances enemies and projectiles, and reports a defeated
   player to `Game`, which fades out and brings them back.
5. `Game` remembers the last checkpoint passed, and returns the player to it after a fall below the level.
6. A player standing in a doorway is shown its prompt. Using it fades to black, swaps the level, places
   the player in the destination door and fades back.
7. Otherwise a player standing by a character is offered a talk. Both stop and face each other, the
   character's quests are worked into what they say, and play resumes when the conversation ends.
8. A player standing on their own feet can open the customization screen. The player holds still while it is open, each
   change is worn at once, and closing it saves.
9. Pausing holds everything where it is until the menu closes.

## Level contract

A level is a scene whose root is a `Level` with its pixel size, whether it is outdoors or hostile, and a
`Doors` node of `Door` markers. It may have an `Enemies` node of `Enemy` nodes and a `Cover` node of
sprites to hide in, a `Mounts` node of `Steed`s, a `Gather` node of `Gatherable`s and a `Stations` node
of `Station`s, a `Chests` node of `TreasureChest`s and an `Ambience`. Mounts can be ridden only in outdoor levels. It may have a `Checkpoints` node of markers; the starting level also needs a `Spawn`
marker. Doors and markers sit on the ground, because they are where the player's feet are placed. A level
must cover the 640x360 view.
