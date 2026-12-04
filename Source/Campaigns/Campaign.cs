namespace Markwardt.PixelSidescroller;

/// <summary>One playthrough, as saved: where it stands and everything the player has made of it.</summary>
internal sealed record Campaign
{
    /// <summary>Gets what tells this campaign from the others, which also names its file.</summary>
    public required string Id { get; init; }

    /// <summary>
    /// Gets the id of another player's campaign when this is a character played in it, or null for one of the
    /// player's own campaigns.
    /// </summary>
    public string? World { get; init; }

    /// <summary>Gets when the campaign was begun.</summary>
    public DateTimeOffset Started { get; init; }

    /// <summary>Gets when the campaign was last saved.</summary>
    public DateTimeOffset Saved { get; init; }

    /// <summary>Gets the level the player is in.</summary>
    public Location Location { get; init; }

    /// <summary>Gets the area a crossing of the wilderness set out from, if the player is part of the way over.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Location? Origin { get; init; }

    /// <summary>Gets where the player resumes, or null for the level's starting spot.</summary>
    public SavedPoint? Position { get; init; }

    /// <summary>Gets where the player returns to after a fall, or null for the level's starting spot.</summary>
    public SavedPoint? Checkpoint { get; init; }

    /// <summary>
    /// Gets the way of fighting a game saved before weapons were equipped was in, which says what to equip on taking it
    /// up; null otherwise.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public PlayStyle? Style { get; init; }

    /// <summary>Gets the player's health.</summary>
    public float Health { get; init; } = 100;

    /// <summary>Gets the player's stamina.</summary>
    public float Stamina { get; init; } = 100;

    /// <summary>Gets the player's mana.</summary>
    public float Mana { get; init; } = 100;

    /// <summary>Gets the chosen mount.</summary>
    public MountKind Mount { get; init; }

    /// <summary>Gets whether the player is in the saddle.</summary>
    public bool Riding { get; init; }

    /// <summary>Gets whether the weapon is put away rather than in hand.</summary>
    public bool Sheathed { get; init; }

    /// <summary>Gets the level the mount was left standing in, if it was left anywhere.</summary>
    public Location? MountLocation { get; init; }

    /// <summary>Gets where the mount was left standing, if it was left anywhere.</summary>
    public SavedPoint? MountPosition { get; init; }

    /// <summary>Gets the trip down the Old Workings under way, when saved part way down.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DelveRun? Delve { get; init; }

    /// <summary>Gets the characters who have been talked to.</summary>
    public IReadOnlyList<string> Met { get; init; } = [];

    /// <summary>Gets how the player looks.</summary>
    public Appearance Appearance { get; init; } = new();

    /// <summary>Gets what the player carries, has made and has done.</summary>
    public SatchelState Satchel { get; init; } = new();
}

/// <summary>What can name a campaign.</summary>
internal static class CampaignIdExtensions
{
    extension(string id)
    {
        /// <summary>Gets whether the text is safe to name a file with, as an id from another machine must be.</summary>
        public bool IsCampaignId => id.Length is > 0 and <= 64 && id.All(letter => char.IsAsciiLetterOrDigit(letter) || letter is '-' or '_');
    }
}
