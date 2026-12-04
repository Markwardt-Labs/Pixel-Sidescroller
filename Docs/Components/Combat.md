# Combat

`PlayerCombat`, `Vitals`, `Battlefield`, `Projectile`, `Effect` and `CombatHud`: what the player can do and
what comes of it.

## Moves

An action has a length and one moment at which its effect happens, and nothing else starts until it ends.
A bow draw and a block last as long as they are held.

A combo is a cut, a rising back cut and a finisher (the rogue stabs with just the first two, quicker). Each
blow is brought up, held wound, lands, holds its follow-through and recovers, in uneven times from
`SwingBeats`: the long holds either side of a very short blow are what give it weight. Pressing attack
during a swing queues the next one, which takes over from the recovery so that blows flow into each other;
the finisher is recovered from in full. The combo is kept for a short while after a swing.

## Aiming

A pointer sets the bow's angle outright and without one (`IPointer` gives none once a gamepad is touched) keys or a
stick swing it, starting level, or a touch low from the saddle so that an unaimed shot still meets a standing foe. The move set only sees where the pointer is from the point the bow turns about (`PlayerCommand.AimAt`)
and answers with an angle in the pose; `Player` does the geometry and turning. On foot the player turns to the
pointer's side while drawing and as the arrow is loosed. A mount keeps its own way instead, so that steering and aiming
stay independent: an angle past upright means the rider is shooting behind. `BowAim` holds the pivot that aiming,
drawing the figure and launching the arrow all share, so the arrow leaves along the line the bow is seen to point.

## Resolve and arts

Resolve is a fourth vital that only fighting fills: `Battlefield` stirs it for what lands and falls, and the move
set for parries, perfect dodges and wounds. It is full or it is nothing: an art spends all of it, so that it comes
as an event in a fight rather than another skill on a wait. Asked for early, the same buttons do their ordinary
moves. An art is the one action that repeats its effect over several beats and ignores blows throughout, which is
what makes it worth saving for a crowd. Resolve earned by another player's move is sent to their machine, as each
keeps their own vitals. Tempest and Starfall are ordinary hits and falling shots, so that guards, coatings and
rewards treat them like any other. The spinning pictures turn the figure about without changing where it faces.

## Weapon put away

The move set owns whether the weapon is in hand. Putting it away and taking it out are short actions that leave
movement free (except sprinting), and it changes places part way through, where the pictures show it do so. A
move that needs the weapon takes it out first and then happens; potions, thrown flasks and dodges leave it where
it is. Pressing the key again, or attacking while it is going away, turns the hand back from where it has got to.
Bare hands have nothing to change over. Talking and fishing put it away through the same action and
take it out afterwards only if it was in hand before.

## Dodging

A dodge springs the way being steered, or back when nothing is, and for most of its length nothing lands on
the player: blows, arrows and a boss's wave pass through. It costs stamina and has a short wait, so it cannot
be chained into lasting safety. It breaks off a guard, a draw, a change of weapon, or a swing that has already landed, but not
a swing still winding up. It is for feet on the ground: the same key is the mount's attack in the saddle.
Afterimages show while it lasts.

## Weight

A landed melee blow freezes the player for an instant, longer for heavy ones and executions, as does a parry;
the heaviest also jolt the camera. While it lasts only effects move, and presses are kept and acted on
afterwards, so a combo is not dropped. Deaths leave a puff, and jumping, landing and sprinting raise dust.

## Boons

Forged upgrades, potions, traits, charms and equipped gear reach the fight as `Boons`: factors on damage dealt by melee, arrows and
spells, on damage taken by player and mount, whether the player is veiled, the oil on their weapons, and the traits
that change how moves work.

## Fire, ice and oils

A blow carries its `Coating`, and the target's brain judges what ice does to it (`Meet` gives the blow a
`Reaction`): fire thaws, and a heavy blow or finisher shatters anything but a boss. The battlefield then leaves behind
flames or chill, so every source of damage gets the same rules. Flames are a timer in the brain whose bites come back
to the battlefield as blows of their own kind, which neither flinch, stagger nor meet armour, so that rewards and
death are handled in one place. Oil goes on melee swings and arrows (volleys too), not on spells, flasks or mounts.
Oil takes even on a glancing blow, which is what makes frost an answer to armour.

## Water

Wetness is one more timer in the brain, and `Meet` reads it like ice: lightning hits harder and marks the blow to
conduct, which the battlefield carries on to the other wet ones, and fire comes out as steam. Frost skips straight to
frozen. Rain and thrown flasks are the two sources, so the weather is part of a fight. A disguised mimic stays dry,
since drips on a chest would give it away.

## Poison

The battlefield only reports that venom got through to the local player; `Game` keeps the effect with the other
timed ones and applies its damage as time passes, stopping short of the last point of health so that it
pressures without ever ending a fight by itself. A mount is not affected.

## Web and snares

Web is reported like venom: `Game` keeps the effect, tells the player it is `Webbed` and ends it on a dodge. The
player then moves and jumps less and cannot sprint, whatever else limits the movement. A thrown snare is a
projectile that sets every enemy it bursts over to `Snared`: held and open like a frozen one, and not shaken loose
by light blows. Sturdy enemies tear free in half the time and the king almost at once. `Webbing` draws the strands
over whoever is caught.

## Defence

A rider takes half damage, with the mount taking the rest. A block counts only against what the player faces. One raised within the parry window turns the blow aside
and staggers a melee attacker. A later one costs stamina and lets a little damage through, and without the
stamina the guard breaks. A shield in hand improves all of that (`ShieldProfile`) and also takes a share off any blow
from the front, which is what makes it worth carrying for the styles that cannot block; it does no more than that for
them, since their second button is already a move. A shield alone counts as something to put away and take out, even
with no weapon. Being hit cancels the action under way and shields the player for a moment.
Neither an execution nor an art can be interrupted.

## Perfect dodges

Shots and waves skip a dodging player altogether, so besides the blows reported as ignored, the battlefield looks
each step for anything in flight overlapping a dodger. The first such thing in a dodge refunds it and makes the
next attack stronger for a short while. It is judged on the dodger's own machine, so it needs nothing sent.

## Several fighters

The battlefield sees everyone as a `Fighter`: the local player, and in a shared game the others in the level.
Enemies sense, hunt and strike any of them, and a blow's weight or damage on another player is passed to their
machine. A mirrored battlefield simulates nothing: it shows what it is told and asks for the local player's
moves to be carried out.

## Order within a step

The player moves first and queues events; the battlefield runs after it. `Game` pauses the battlefield
while a screen is open or a fade runs. The enemy chosen for an execution is held from the first step of
the move.

## Projectiles

A firebolt cast from the saddle leaves the crystal and drops over its first moments to the height it can still
strike someone on foot. Shots are tested at points along each step's travel so that fast ones cannot pass through a body. They
stop at ground but fly through thin plank platforms. A warrior's swing destroys enemy arrows and gobs of gel; a wave
along the ground, a boss's or a golem's, cannot be cut down, only jumped, dodged or blocked, and stops at a step. Arrows are
drawn unit by unit, turned along their flight, so that they stay on the art grid.

## Bosses

A boss counts as fighting once it is hurt or hunting, which brings out its bar and music; both go if it
loses the player while unhurt. An execution takes a share of its health rather than killing it.

## Words over enemies

Numbers and words start above the enemy's own health bar and mark, by the height of its body, so that neither is
covered as it changes.

## Coins

A fallen enemy or an opened chest throws coins, a few pictures standing for the whole sum. Each bounces,
then flies to a player who is near, and after a few seconds to one who is not, so none is lost down a pit.
Any still out when the level is left are credited.

## Leaving and defeat

Entering a level, or reviving after defeat, clears everything in the air and puts every enemy back at its
post. Vitals are refilled on defeat and on entering a level that is not hostile. Cooldowns survive
changing weapon, so they cannot be skipped by switching.
