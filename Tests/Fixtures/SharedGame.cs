namespace Markwardt.PixelSidescroller.Tests;

/// <summary>
/// A stand-in for the connection of a shared game, whose part and arrivals the test decides. Written out by hand,
/// since the mocking library cannot give back this project's internal types from properties.
/// </summary>
internal sealed class SharedGame : ICoopSession
{
    private readonly List<CoopEvent> waiting = [];
    private readonly List<int> guests = [];

    /// <inheritdoc />
    public CoopRole Role { get; set; }

    /// <inheritdoc />
    public int Self { get; set; } = 1;

    /// <inheritdoc />
    public int Port { get; set; }

    /// <inheritdoc />
    public string Address => string.Empty;

    /// <inheritdoc />
    public int Capacity => 4;

    /// <inheritdoc />
    public IReadOnlyCollection<int> Guests => guests;

    /// <inheritdoc />
    public Welcome? Welcome { get; set; }

    /// <inheritdoc />
    public string Farewell { get; set; } = string.Empty;

    /// <summary>Gets or sets whether ports cannot be opened.</summary>
    public bool Refuses { get; set; }

    /// <summary>Gets what each joiner was welcomed with.</summary>
    public List<Welcome> Admitted { get; } = [];

    /// <summary>Gets what was joined.</summary>
    public List<(string Address, int Port)> Joined { get; } = [];

    /// <summary>Gets everything sent, as it was when sent.</summary>
    public List<Packet> Sent { get; } = [];

    /// <summary>Gets how many times the shared game was left.</summary>
    public int Leaves { get; private set; }

    /// <inheritdoc />
    public bool Listen(int port)
    {
        if (Refuses)
        {
            return false;
        }

        Role = CoopRole.Host;
        Port = port;
        return true;
    }

    /// <inheritdoc />
    public bool Join(string address, int port)
    {
        if (Refuses)
        {
            return false;
        }

        Role = CoopRole.Joining;
        Joined.Add((address, port));
        return true;
    }

    /// <inheritdoc />
    public void Admit(int player, Welcome welcome)
    {
        guests.Add(player);
        Admitted.Add(welcome);
    }

    /// <inheritdoc />
    public void Send(Packet packet) => Sent.Add(packet.Clone());

    /// <inheritdoc />
    public IReadOnlyList<CoopEvent> Poll(double delta)
    {
        IReadOnlyList<CoopEvent> happened = [.. waiting];
        waiting.Clear();
        return happened;
    }

    /// <inheritdoc />
    public void Leave()
    {
        Leaves++;
        Role = CoopRole.Alone;
        Port = 0;
        guests.Clear();
    }

    /// <summary>Counts a player as already admitted.</summary>
    /// <param name="player">The player.</param>
    public void Include(int player) => guests.Add(player);

    /// <summary>Queues something for the next poll.</summary>
    /// <param name="happened">What happened.</param>
    public void Happen(CoopEvent happened) => waiting.Add(happened);

    /// <summary>Queues a message for the next poll.</summary>
    /// <param name="from">Who it is from.</param>
    /// <param name="packet">The message.</param>
    public void Receive(int from, Packet packet)
    {
        packet.From = from;
        Happen(new CoopEvent { Kind = CoopEventKind.Message, Player = from, Packet = packet });
    }

    /// <summary>Gets the messages sent that hold a certain thing.</summary>
    /// <param name="body">What they hold.</param>
    /// <returns>The messages, oldest first.</returns>
    public List<Packet> Of(Packet.BodyOneofCase body) => Sent.Where(packet => packet.BodyCase == body).ToList();
}
