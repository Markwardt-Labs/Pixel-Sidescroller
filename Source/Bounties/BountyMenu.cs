namespace Markwardt.PixelSidescroller;

/// <summary>The bounty board's bills: take one, claim it once filled, or give it up.</summary>
internal interface IBountyMenu : IMenu;

/// <inheritdoc cref="IBountyMenu" />
internal sealed class BountyMenu(IBountyBoard board, ICharms charms) : MenuBase, IBountyMenu
{
    /// <inheritdoc />
    public override string Title => "Bounty board";

    /// <inheritdoc />
    public override string Header
    {
        get
        {
            string filled = board.Claimed == 1 ? "1 contract filled." : $"{board.Claimed} contracts filled.";
            return board.Next is (Charm charm, int at) ? $"{filled} The {charms.Info(charm).Name} is yours at {at}." : filled;
        }
    }

    /// <inheritdoc />
    public override IReadOnlyList<MenuRow> Rows => [.. board.Contracts.Select(Bill), new MenuRow { Label = "Close", Action = "Close" }];

    private MenuRow Bill(Contract contract)
    {
        bool active = board.Active?.Id == contract.Id;
        string pay = $"Pays {contract.Coins} coins and {contract.Experience} XP.";
        MenuRow row = new()
        {
            Label = contract.Name,
            Value = $"{contract.Coins} c",
            Detail = $"{contract.Summary}\n\n{contract.Goal}: {contract.Count}. {pay}",
        };
        if (!active)
        {
            bool free = board.Active is null;
            return row with
            {
                Enabled = free,
                Detail = free ? row.Detail : $"{row.Detail}\n\nFinish or give up the one in hand first.",
                Action = "Take",
                Sound = Sound.QuestAccept,
                Choose = () => board.Take(contract) ? $"Took the contract: {contract.Name}." : string.Empty,
            };
        }

        if (board.Filled)
        {
            return row with
            {
                Value = "filled",
                Action = "Claim",
                Sound = Sound.QuestComplete,
                Choose = () => board.Claim() ?? string.Empty,
            };
        }

        return row with
        {
            Value = $"{board.Progress} / {contract.Count}",
            Detail = $"{row.Detail}\n\nIn hand: {board.Progress} of {contract.Count}.",
            Action = "Give up",
            Choose = () =>
            {
                board.GiveUp();
                return $"You gave up {contract.Name}.";
            },
        };
    }
}
