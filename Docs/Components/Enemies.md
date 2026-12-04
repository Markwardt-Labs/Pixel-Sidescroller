# Enemies

`Enemy`, `EnemyBrain` and `Perception`: noticing, hunting and being hurt.

## Noticing

Ahead, an enemy sees to its sight range, further for a sprinter and much less for someone crouched.
Behind, it only hears: running near, walking very near, never a crouched or still player. Awareness fills
while the player is noticed and drains otherwise; part way it investigates, full it hunts. A closing ring over its
head shows the filling and an eye the hunt, as exclamation marks belong to quests. Concealment (cover while
crouched, or smoke) stops noticing altogether, even by a hunter.

## States

A hunter that loses the player for a few seconds searches the last place and then returns to its rounds.
Light blows flinch, a finisher, heavy blow or lightning staggers, frost freezes. A brute does not flinch.
Staggered and frozen enemies are open to execution. Burning and chill are kept beside the state rather than as
states, so that they never interrupt what an enemy is doing; `Blaze` and `Casing` draw the flames and ice over it.

## Flyers

A bat is anchored on the ground like any enemy and hangs above it. It holds a little way off, then dives
through where the player was, biting once if it comes low enough. Frozen, staggered or dead, it drops to the
ground, which is when a melee fighter has it.

## Wisps

A wisp is a flyer that throws: it keeps between a short and a long distance, never swoops, and sees as far by
night as by day. Its mote is a projectile like an arrow, so the same guard, dodge and blade answer it.

## Spiders

A spider is posted on the floor and hangs above its post, as high as the rock overhead allows, so its ground
rules are everyone else's. Hanging, it only senses what passes close beneath, and not what creeps or hides.
Anything that stirs or strikes it brings it down, and it climbs again only once it is home with nothing to hunt.
Its sheet has a fifth row for hanging head down, and its thread is drawn up to the rock. Its speed and the rate of
its walk are matched so that planted feet do not slide.

## Shields

A shieldbearer's guard is a rule of how it meets a hit, not a state of its own: it holds whenever the blow comes
from the side it faces and it is neither helpless nor recovering from its own attack. Its sheet shows the same:
the shield is drawn in front while it guards and behind it as it follows through.

## Champions

A champion is an ordinary enemy with its stats raised and one extra rule, so that any kind can be one. Once a
level's enemies have started, `Battlefield` asks `IChampions` who is crowned this visit, only for a seasoned player
(`Game` judges by level) in a hostile place, and never a boss, a dummy, anything hidden or asleep, or a trial's
challenger. Frenzy speeds up the brain's whole clock, not just its walk, so that feet and ground still agree.
Leech and burst are applied by the battlefield, where blows and deaths already are; the burst waits a moment after
the fall, which is the chance to step back. A rogue's execution takes a share of a champion's health instead of
felling it.

## Nocturnal enemies

A `Nocturnal` enemy sleeps by day. The level's simulator brings it out when night is half come on and sends it
off when it is half gone; one that was felled stays felled. Others are told it sleeps as part of its state.

## Footing

An enemy's post and rounds are kept far enough from drops and walls for its whole width (`Footing`), so a wide
one is never drawn standing on air. A test checks that every post leaves that room.

## Slimes

A slime moves only during the airborne frames of its walk, at twice its average speed, so what is seen and
where it is agree; for the same reason its walk has one frame rate whatever it is doing. Its blow is venom:
guarded like a light one, it poisons only if it gets through. Its hit box is taller than its art, because
arrows and bolts leave the hand above where a low creature would otherwise be.

## Ember slimes

A slime that is alight of its own accord: while lit, fire does nothing to it, and its pounce carries no venom.
Water or frost cools it for a while, which is when it takes extra harm, and fire kindles it again, so the order
elements are used in matters. Its sheet is the slime's with the colours heated, so the two hop alike.

## Briars

A briar never leaves its root, not even when struck. It lobs a seed slow enough to be met, and snaps at whoever
stands within a blade's length. A seed struck by any swing flies back along its arc as the striker's own, hitting
as a heavy blow, so a melee fighter has an answer from range and an opening to execute. Fire does it double.

## Shellbacks

A shellback's shell turns light blows, finishers and arrows that come from the side it faces: they do a little
harm and are not felt. The brain decides this (`Meet`) before the blow is taken, so that what is shown over it is
what it lost. It turns about slowly while hunting, which with its recovery after a lunge is the chance to get
behind it. A heavy blow, lightning or a parry throws it on its back for a fixed few seconds, however it got there,
with no armour and open to execution. Fire and frost ignore the shell. So a warrior has the heavy blow, a mage
frost and lightning, a rogue the way round behind, and a ranger the same or a fire flask. Its walk quickens with its legs so that the feet do not slide.

## Golems

A golem is armoured all round: light blows, finishers and arrows glance off unless it is already helpless, so it asks
for a heavy blow, lightning, a parry or frost. Stone does not catch fire. Its one attack drives both fists into the
ground: its wave covers the distance, and the fists themselves strike only whoever is too close for the wave. Its
patrol steps are slowed with its pace so that planted feet do not slide.

## Mimics

A mimic is a disguise on top of the ordinary states: it is disguised exactly while on its rounds (`Disguised`),
so nothing extra has to be saved or sent to other players, and losing its quarry turns it back into a chest
where it stands. Disguised, it neither senses nor hears, shows no marks or execution prompt, and wakes only
when someone stands by it or a blow lands. Its first standing frame is the treasure chest to the pixel, which
is why its art is generated from the chest's; awake, it stands with other frames so that it never passes for
one mid-fight. It hops as a slime does.

## The Barrow King

The boss cleaves up close and, from further off, strikes the floor to send a wave along it that a jump
clears. At half health it is enraged: quicker, with a wave to either side, and it calls once for help. Frost
holds it only a moment, and only lightning or a parry staggers it, briefly, so that it cannot be held helpless
by repeating one move.

An enemy never leaves its stretch of ground, so a spot beyond it could be used to pelt it in safety. The
king is warded against blows struck while the player stands west of the hall's sill.

## The Slime Queen

The cave's boss is optional: she and her brood are `Dormant` and only `QueensFont` brings her out, for a price in
gel, so nothing about her needs saving and she can be fought again after leaving. A joiner pays and asks; the
level's simulator raises her. She hops as a slime does, only slower, bites and slams as a venomous version of the
king, and lobs gel at whoever keeps far off or climbs above her, so that the ledges beside her arena are no safe
spot. The font stands full exactly while she is about, which is read from her state rather than stored.

What makes a boss (enrage at half health, one call, brief freezes and staggers, the bar and music) is
`EnemyStats.Boss`, not a particular kind.

## Dormant enemies

A `Dormant` enemy is hidden and takes no part until a call wakes it, or, if it lies in ambush, until someone stands
in the middle of its band, which no call does. Entering the level puts it back to sleep. One with a `Chamber` belongs to
a company of the Old Workings, which `Battlefield` wakes instead; no call does.

## Born in the cold

Frost wolves, snow imps and the Rime Troll (`EnemyStats.ColdBorn`) take extra harm from fire and little from frost,
and frost never chills or freezes them: it only puts out their flames. Frost would otherwise be the obvious answer
to a snowy place and would do nothing interesting there.

A frost wolf is a flyer's dive on the ground: it crouches, then leaps through where the player stood, biting once
(`Pounces`). Its sheet has a fifth row for running, so that its third can be the leap. The first of them to start
hunting howls up the unaware ones near it, once per visit, which makes picking one off worth the care.

The troll's armour is the golem's idea with a key: blades and arrows glance off unless it is helpless, cinder coated
or recently set alight, and while its coat is melted everything bites hard. Whether it is bared is part of what a
mirrored enemy is told. Its wave is the king's as spikes of ice, and its call wakes dormant wolves.

## Born of fire

Cinder hounds, pyre imps and the Slag Colossus (`EnemyStats.FireBorn`) mirror the born of the cold: little harm from
fire, extra from frost. A cinder hound hunts as the frost wolf does and a pyre imp keeps its distance, lobbing coals
that a blade can cut. The Colossus is a boss with the golem's armour, which frost and water take off.

## Of the mire

A toad's blow is its tongue: long, and instead of knocking the player away it drags one standing off in toward it
(`HitKind.Tongue`), which turns its reach into a reason to close first. One already close is left where they stand,
so that it cannot be dragged through the toad and back.

The drowned are the mimic's disguise in water: disguised exactly while at their post, so they sleep through noise
and take a rogue's sneak attack. Unlike a mimic they take a moment to rise before they can do anything, which is
the player's warning. Their sheet has a fifth row for lying under and standing up.

Old Gulper is a boss with the toad's tongue and a belly flop of its own row. The flop is its slam: crowding is what
brings it on, it crushes whoever is beneath and its wave starts beyond, as a golem's does. Its call wakes dormant
toads and a drowned one.

## Of the tower

A sapper keeps its distance as an archer does and lobs bombs.

The Brass Warden is the golem's armour taken further: every blow, lightning too, glances off unless it is helpless, and its
own bells are what make it so (`Daze`). Stone's rules cover the rest: its fists, its wave and no catching fire. It is
warded from the side of the shaft it is reached by, like the king from his sill.

## Noise

Thrown stones and fighting send unaware enemies to look. A rogue's knife carries a much shorter way.

## Injection

A node is injected again each time its level re-enters the tree, which gives it a new brain, so the
battlefield puts any enemy with unstarted wits back at its post.

## Practice dummy

A dummy is an enemy that never moves, dies or counts as unaware, so only plain hits apply to it.
