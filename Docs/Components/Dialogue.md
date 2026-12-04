# Dialogue

`DialogueBox`, `Conversation`, `DialogueLibrary`, `DialogueScript` and the talking parts of `Game`, `Npc`
and `Player`.

## Who can be talked to

An `Npc` with a `Character` found in the script, within arm's reach of a player standing on the floor. The
nearest wins. A usable doorway wins over any character, so someone walking past cannot take over a door.

## Holding still

The player ignores the controls but keeps animating, rather than freezing mid-stride, and is stopped and
turned when the talk begins. A walking character pauses its patrol and carries on from the same place. The
weapon is put away for the length of the conversation, and stays away afterwards if it already was.

## One press, one action

The panel ignores input in the step it opens, and the game releases the player a step after it closes. The
mouse acts on release, because its press is also the attack input.

## Replies that do something

A reply may name a quest to take on or traits to teach. The panel only reports the reply given and `Game` acts on
it, so the panel knows nothing of quests or traits. What was taught is announced as the talk closes.

## Lessons

A trainer's entry has a `lesson`: the reply that asks for it, the lines it is given in and the traits it teaches.
While any of them is undiscovered, `DialogueSpeaker.Teaching` adds that reply wherever talk opens or comes back to,
so the written nodes stay free of it and need no rule for hiding it.

## Memory

`Conversation` remembers who has been met, which is saved with the campaign.
