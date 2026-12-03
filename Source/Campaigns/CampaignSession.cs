namespace Markwardt.PixelSidescroller;

/// <summary>Carries the campaign being played from the main menu to the game.</summary>
internal interface ICampaignSession
{
    /// <summary>Gets or sets the campaign being played, if one has been chosen.</summary>
    Campaign? Current { get; set; }
}

/// <inheritdoc cref="ICampaignSession" />
internal sealed class CampaignSession : ICampaignSession
{
    /// <inheritdoc />
    public Campaign? Current { get; set; }
}
