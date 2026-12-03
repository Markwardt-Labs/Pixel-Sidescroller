namespace Markwardt.PixelSidescroller;

/// <summary>The main menu's page for joining another player's game.</summary>
internal sealed partial class JoinPage : FormPage
{
    private LineEdit address = null!;
    private LineEdit port = null!;
    private Button connect = null!;
    private Label note = null!;
    private bool connecting;

    /// <summary>Raised once let in, with the character to play there.</summary>
    public event Action<Campaign>? Joined;

    /// <summary>Gets or sets the connection.</summary>
    [Inject]
    public ICoopSession? Coop { get; set; }

    /// <summary>Gets or sets where the last used address is remembered.</summary>
    [Inject]
    public IJoinMemory? Memory { get; set; }

    /// <summary>Gets or sets where the characters played elsewhere are kept.</summary>
    [Inject]
    public ICampaignStore? Campaigns { get; set; }

    /// <inheritdoc />
    public override void _Ready()
    {
        Name = "JoinPage";
        Frame("Join a game", new Rect2(200, 96, 240, 196));
        Words("AddressTitle", "Muted", new Rect2(200, 124, 240, 11)).Text = "Host's address";
        address = Field("Address", new Rect2(220, 137, 200, 19), 253);
        Words("PortTitle", "Muted", new Rect2(200, 162, 240, 11)).Text = "UDP port";
        port = Field("Port", new Rect2(220, 175, 200, 19), 5);
        connect = Option("Connect", "Connect", new Rect2(220, 204, 200, 20), Connect);
        note = Words("Note", "Small", new Rect2(210, 230, 220, 28));
        Option("JoinBack", "Back", new Rect2(270, 264, 100, 18), Close);
    }

    /// <inheritdoc />
    public override async void Open()
    {
        base.Open();
        note.Text = Coop?.Farewell ?? string.Empty;
        if (Coop is not null)
        {
            Coop.Farewell = string.Empty;
        }

        Settle();
        if (Memory is null)
        {
            return;
        }

        JoinTarget last = await Memory.Load();
        if (IsInstanceValid(this))
        {
            address.Text = last.Address;
            port.Text = $"{last.Port}";
        }
    }

    /// <inheritdoc />
    public override void Close()
    {
        if (connecting)
        {
            Coop?.Leave();
            Settle();
        }

        base.Close();
    }

    /// <summary>Does the connection's work while an attempt is under way.</summary>
    /// <param name="delta">Seconds since the previous call.</param>
    public async void Advance(double delta)
    {
        if (!connecting || Coop is null)
        {
            return;
        }

        foreach (CoopEvent happened in Coop.Poll(delta))
        {
            if (happened.Kind == CoopEventKind.Ended)
            {
                Settle();
                note.Text = happened.Reason;
            }
            else if (happened.Kind == CoopEventKind.Joined && Campaigns is not null && Coop.Welcome is Welcome welcome)
            {
                // Nothing more is read here: the rest is for the game.
                connecting = false;
                connect.Disabled = true;
                note.Text = "Joining...";
                Campaign character = await Campaigns.Visit(welcome.World);
                if (IsInstanceValid(this))
                {
                    Joined?.Invoke(character);
                }

                return;
            }
        }
    }

    private async void Connect()
    {
        if (connecting)
        {
            Coop?.Leave();
            Settle();
            note.Text = string.Empty;
            return;
        }

        string host = address.Text.Trim();
        if (host.Length == 0)
        {
            note.Text = "Enter the host's address";
        }
        else if (!int.TryParse(port.Text, out int number) || number is < 1 or > 65535)
        {
            note.Text = "The port is a number from 1 to 65535";
        }
        else if (Coop?.Join(host, number) != true)
        {
            note.Text = $"Could not connect to {host} on port {number}";
        }
        else
        {
            connecting = true;
            connect.Text = "Cancel";
            note.Text = "Connecting...";
            if (Memory is not null)
            {
                await Memory.Save((await Memory.Load()) with { Address = host, Port = number });
            }
        }
    }

    private void Settle()
    {
        connecting = false;
        connect.Text = "Connect";
        connect.Disabled = false;
    }
}
