namespace Markwardt.PixelSidescroller;

/// <summary>The things that fly.</summary>
internal enum ProjectileKind
{
    /// <summary>The player's arrow.</summary>
    Arrow,

    /// <summary>An enemy's arrow.</summary>
    EnemyArrow,

    /// <summary>A bolt of fire, which bursts.</summary>
    Firebolt,

    /// <summary>A thrown stone, which makes a noise where it lands.</summary>
    Stone,

    /// <summary>A thrown flask of fire.</summary>
    Flask,

    /// <summary>A wave of ghost fire running along the ground, which has to be jumped.</summary>
    Shockwave,

    /// <summary>A briar's spat seed.</summary>
    Seed,

    /// <summary>A seed batted back the way it came, which hits like a heavy blow.</summary>
    ReturnedSeed,

    /// <summary>A wisp's bolt of cold light, slow and straight.</summary>
    Mote,

    /// <summary>A cave spider's spat web, which clings to whoever it catches.</summary>
    Web,

    /// <summary>A thrown snare, which bursts into web.</summary>
    Snare,

    /// <summary>A gob of the Slime Queen's gel, lobbed high, which poisons and can be cut down.</summary>
    Glob,

    /// <summary>A ridge of broken rock running along the ground from a golem's fists, which has to be jumped.</summary>
    Quake,

    /// <summary>A thrown flask of water, which drenches what it bursts over.</summary>
    Water,

    /// <summary>A snow imp's snowball, which chills whoever it hits and can be cut down.</summary>
    Snowball,

    /// <summary>A line of ice spikes driven along the ground by the Rime Troll, which has to be jumped.</summary>
    Rime,

    /// <summary>A wash of mud thrown along the ground by Old Gulper's belly, which has to be jumped.</summary>
    Wash,

    /// <summary>A goblin sapper's lit bomb, which rests where it lands until its fuse is out, and can be batted back.</summary>
    Bomb,

    /// <summary>The great arrow of a ranger's art, which passes through whatever lives.</summary>
    GreatArrow,

    /// <summary>A burning stone called down by a mage's art.</summary>
    Meteor,

    /// <summary>A small knife thrown in a rogue's art.</summary>
    Knife,

    /// <summary>A pyre imp's coal, which burns whoever it hits and can be cut down.</summary>
    Cinder,

    /// <summary>A ridge of molten slag running along the ground from the colossus, which has to be jumped.</summary>
    Magma,
}
