# Quests

`QuestLog`, `QuestLibrary`, `JournalMenu`, `QuestBadge`, the quest file and the quest parts of `Game`,
`Npc` and `CombatHud`.

## States

A quest is locked until the one it follows is done, then offered, under way, ready to report and done.
Only two things are saved, in the satchel: a count for each quest under way and the list of those finished.
The state is worked out from them, so a reworded or newly added quest needs no change to saved games.

## Story quests

A quest can wait on the story (`Requires`) as well as the quest it follows, and be completed by it: a `Flag` objective
is met when the named flags hold (as many as its count), and an `Arrive` objective once the named place has been
visited. Handing a quest in can set flags, shift a hall's standing and give a charm (`Sets`, `Shift`, `Charm`), and
its thanks can lead into a node of the reporter's script (`Scene`), which is where a choice follows the telling.

A quest for a choice the player makes in talk (a guard reported or let go, a deed sold or kept) is a `Flag` objective on
the flags either choice sets, with the choice itself written as openings in the speaker's own script.

## Progress

Gathering is judged by what is carried, so brewing or forging with the materials takes progress away again,
and reporting takes them. Defeats count only while the quest is under way, so one taken on after its enemy
fell waits for the next visit, which brings every enemy back. A quest for depth counts the most chambers of the Old
Workings cleared in a single trip while it is under way. A visit is ready as soon as it is taken on.

## Conversation

Quests are worked into a copy of the speaker's script each time a talk starts, so the dialogue file knows
nothing about them. A report is thanked for first and leads into the speaker's next offer, if there is one.
An offer can be put off, and always leaves a way back to ordinary talk (the `menu` node where one is
written). The reward, and the experience every finished quest is worth, is given as the talk starts, so walking
away cannot lose it.

## Showing them

The journal lists quests under way and finished, and tells a reward only once paid.

An exclamation mark over a head is reserved for quests, so nothing else may use one there: a quest to give, or one
under way that is after its wearer (`Sought` for a visit, `Hunted` for the enemies of a defeat still short of its
count). Over a character, a gold `?` is a quest to report to them and a grey `?` one of theirs still under way.
Someone standing behind another keeps their mark out of sight, as it would otherwise sit over the face in front and
read as that one's. Marks lie under the player, so that jumping past one does not put the player behind it.

The first three quests under way are tracked on the heads-up display, ready ones first. `Game` announces the moment
one becomes ready, though not for visits, nor for ones already ready when the game starts.
