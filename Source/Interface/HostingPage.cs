namespace Markwardt.PixelSidescroller;

/// <summary>The pause menu's page for letting other players into the game.</summary>
internal sealed partial class HostingPage : FormPage
{
    private LineEdit port = null!;
    private Button open = null!;
    private Label status = null!;
    private string addresses = string.Empty;
    private string failure = string.Empty;

    /// <summary>Gets or sets the connection.</summary>
    [Inject]
    public ICoopSession? Coop { get; set; }

    /// <summary>Gets or sets where the last used port is remembered.</summary>
    [Inject]
    public IJoinMemory? Memory { get; set; }

    /// <inheritdoc />
    public override void _Ready()
    {
        Name = "HostingPage";
        Frame("Multiplayer", new Rect2(200, 56, 240, 248));
        Words("PortTitle", "Muted", new Rect2(200, 86, 240, 11)).Text = "UDP port";
        port = Field("Port", new Rect2(220, 99, 200, 19), 5);
        port.Text = $"{new JoinTarget().Hosting}";
        open = Option("Open", "Open to players", new Rect2(220, 126, 200, 20), Toggle);
        status = Words("Status", "Small", new Rect2(210, 154, 220, 84));
        Option("HostingBack", "Back", new Rect2(270, 248, 100, 18), Close);
        HBoxContainer keys = this.Add(new HBoxContainer { Position = new Vector2(200, 282), Size = new Vector2(240, 12), Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore });
        keys.AddThemeConstantOverride("separation", 9);
        keys.AddChild(new KeyHint { Cap = "W/S", Text = "Choose" });
        keys.AddChild(new KeyHint { Cap = "Enter", Text = "Select" });
        keys.AddChild(new KeyHint { Cap = "Esc", Text = "Back" });
    }

    /// <inheritdoc />
    public override async void Open()
    {
        failure = string.Empty;

        // The addresses others on the same network can reach this machine by.
        addresses = string.Join(", ", IP.GetLocalAddresses().Where(local => local.Contains('.') && !local.Contains(':') && !local.StartsWith("127.") && !local.StartsWith("169.254.")).Take(3));
        Refresh();
        base.Open();
        if (Memory is null || Coop?.Role == CoopRole.Host)
        {
            return;
        }

        JoinTarget last = await Memory.Load();
        if (IsInstanceValid(this))
        {
            port.Text = $"{last.Hosting}";
        }
    }

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        // Players come and go while the page is up.
        if (Visible)
        {
            Refresh();
        }
    }

    private void Refresh()
    {
        CoopRole role = Coop?.Role ?? CoopRole.Alone;
        bool hosting = role == CoopRole.Host;
        bool visiting = role is CoopRole.Guest or CoopRole.Joining;
        port.Editable = !hosting && !visiting;
        open.Disabled = visiting;
        open.Text = hosting ? "Close to players" : "Open to players";
        if (hosting)
        {
            port.Text = $"{Coop!.Port}";
            string where = addresses.Length > 0 ? $"\nOn your network: {addresses}" : string.Empty;
            status.Text = $"Open on UDP port {Coop.Port}\nPlayers: {Coop.Guests.Count + 1} of {Coop.Capacity}{where}\nAcross the internet, forward the port to this machine";
        }
        else if (visiting)
        {
            status.Text = "You are playing in another player's game";
        }
        else
        {
            status.Text = failure.Length > 0 ? failure : "Others cannot join until you open the game to them. Anyone who can reach the port may then join.";
        }

        Highlight();
    }

    private async void Toggle()
    {
        if (Coop is null)
        {
            return;
        }

        failure = string.Empty;
        if (Coop.Role == CoopRole.Host)
        {
            Coop.Leave();
        }
        else if (!int.TryParse(port.Text, out int number) || number is < 1 or > 65535)
        {
            failure = "The port is a number from 1 to 65535";
        }
        else if (!Coop.Listen(number))
        {
            failure = $"Could not open UDP port {number}; something else may be using it";
        }
        else if (Memory is not null)
        {
            Refresh();
            await Memory.Save((await Memory.Load()) with { Hosting = number });
            return;
        }

        Refresh();
    }
}
