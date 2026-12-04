# Bounties

`BountyBoard`, `Contract`, `BountyMenu`, the `Board` station and the contract line of the quest tracker.

## Apart from quests

A quest is told by a character and done once. A contract is a bill with a count, taken again and again, so it
lives in code beside its rules rather than in the quest and dialogue files. It asks only for enemies, which come
back with every visit. A contract for the enemies of a far country is posted only once that country has been visited,
so that the board names nothing not yet come across.

## One in hand

Only one contract is carried, which makes choosing it a decision and keeps the tracker short. Giving it up
forgets its count. Kills by anyone in the same place count, as for quests.

## Saving

The count in hand is kept with the quest counts under a `bounty:` name, and the number ever claimed as a level in
the satchel's upgrades. Charms are given at set numbers of claims; one already owned is passed over.
