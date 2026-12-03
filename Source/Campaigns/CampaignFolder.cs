namespace Markwardt.PixelSidescroller;

/// <summary>Where campaigns are saved, and where the single saved game of earlier versions was.</summary>
internal sealed record CampaignFolder
{
    /// <summary>Gets the folder holding one file for each campaign.</summary>
    public required string Path { get; init; }

    /// <summary>Gets the folder holding the characters played in other players' campaigns.</summary>
    public required string Visits { get; init; }

    /// <summary>Gets the satchel file of earlier versions.</summary>
    public required string EarlierSatchel { get; init; }

    /// <summary>Gets the appearance file of earlier versions.</summary>
    public required string EarlierAppearance { get; init; }
}
