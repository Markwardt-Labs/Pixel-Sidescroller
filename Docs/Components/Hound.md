# Hound

`Hound`, `Trail`, `Cache` and the hound's parts of `Game`: the village dog once befriended, and what it smells out.

## Joining

The dog is a quest reward kept in the satchel like a forged upgrade, so it is saved with everything else and needs
no state of its own. The villager it was is put away (`Npc.Away`) and one `Hound` in the game scene takes its place,
moving between levels with the player.

## Following

A hound has no physics. `Trail` keeps where its owner has recently stood and moves it along those spots, a little
behind, so that it climbs, drops and crosses gaps by the way they did and can never be left stuck. It never comes to
rest in mid-air, and one left far behind is simply put beside its owner.

## Smelling out

Seeking is the one time it leaves the trail, and it goes straight, so it only picks up a cache that level ground
leads to: no step, gap or other height between. A cache is marked when the hound reaches it, and only then can it be
dug. What has been dug is remembered with the opened chests; a mark not yet dug is not saved.

## The rest of what it does

Coins near it fly to the player, and it growls while a disguised mimic is close.

## Others

Players are told only whether each has a hound at heel. Every machine leads its own copy behind the companion, so
nothing about its position is sent.
