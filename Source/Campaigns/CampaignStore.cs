namespace Markwardt.PixelSidescroller;

/// <summary>Keeps the saved campaigns.</summary>
internal interface ICampaignStore
{
    /// <summary>Makes a new campaign, which is not kept until it is saved.</summary>
    /// <returns>The campaign.</returns>
    Campaign Begin();

    /// <summary>
    /// Gets the character this machine plays in another player's campaign, a new one the first time. Such a
    /// character is saved like any campaign but is not among those listed.
    /// </summary>
    /// <param name="world">The other campaign's id.</param>
    /// <param name="cancellation">Cancels the read.</param>
    /// <returns>The character.</returns>
    /// <exception cref="ArgumentException">The id is not one a campaign can have.</exception>
    Task<Campaign> Visit(string world, CancellationToken cancellation = default);

    /// <summary>Reads every saved campaign of the player's own that can be read.</summary>
    /// <param name="cancellation">Cancels the read.</param>
    /// <returns>The campaigns, the most recently saved first.</returns>
    Task<IReadOnlyList<Campaign>> List(CancellationToken cancellation = default);

    /// <summary>Saves a campaign over its earlier save; a failure is only warned about.</summary>
    /// <param name="campaign">What to save.</param>
    /// <param name="cancellation">Cancels the write.</param>
    /// <returns>A task that completes once saved.</returns>
    Task Save(Campaign campaign, CancellationToken cancellation = default);

    /// <summary>Removes a saved campaign; a failure is only warned about.</summary>
    /// <param name="id">The campaign's id.</param>
    /// <param name="cancellation">Cancels the removal.</param>
    /// <returns>A task that completes once removed.</returns>
    Task Delete(string id, CancellationToken cancellation = default);
}

/// <inheritdoc cref="ICampaignStore" />
internal sealed class CampaignStore(CampaignFolder folder) : ICampaignStore
{
    private readonly SemaphoreSlim access = new(1, 1);
    private readonly JsonSerializerOptions options = new() { WriteIndented = true, Converters = { new JsonStringEnumConverter(null, false) } };

    /// <inheritdoc />
    public Campaign Begin()
        => new() { Id = Guid.NewGuid().ToString("N"), Started = DateTimeOffset.Now };

    /// <inheritdoc />
    public async Task<Campaign> Visit(string world, CancellationToken cancellation = default)
    {
        if (!world.IsCampaignId)
        {
            throw new ArgumentException("Not an id a campaign can have.", nameof(world));
        }

        await access.WaitAsync(cancellation);
        try
        {
            Campaign saved = await Read<Campaign>(VisitOf(world), cancellation) ?? new Campaign { Id = world, Started = DateTimeOffset.Now };
            return saved with { Id = world, World = world };
        }
        finally
        {
            access.Release();
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Campaign>> List(CancellationToken cancellation = default)
    {
        await access.WaitAsync(cancellation);
        try
        {
            await Import(cancellation);
            if (!Directory.Exists(folder.Path))
            {
                return [];
            }

            List<Campaign> campaigns = [];
            foreach (string file in Directory.GetFiles(folder.Path, "*.json"))
            {
                if (await Read<Campaign>(file, cancellation) is Campaign campaign)
                {
                    // The file's name is what it is saved over and removed by, whatever it says inside.
                    campaigns.Add(campaign with { Id = Path.GetFileNameWithoutExtension(file) });
                }
            }

            return [.. campaigns.OrderByDescending(campaign => campaign.Saved)];
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"Could not look for saved games: {exception.Message}");
            return [];
        }
        finally
        {
            access.Release();
        }
    }

    /// <inheritdoc />
    public async Task Save(Campaign campaign, CancellationToken cancellation = default)
    {
        await access.WaitAsync(cancellation);
        try
        {
            if (campaign.World is null)
            {
                await Import(cancellation);
                await Write(FileOf(campaign.Id), campaign, cancellation);
            }
            else if (campaign.World.IsCampaignId)
            {
                await Write(VisitOf(campaign.World), campaign, cancellation);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"Could not save the game: {exception.Message}");
        }
        finally
        {
            access.Release();
        }
    }

    /// <inheritdoc />
    public async Task Delete(string id, CancellationToken cancellation = default)
    {
        await access.WaitAsync(cancellation);
        try
        {
            File.Delete(FileOf(id));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"Could not delete the saved game: {exception.Message}");
        }
        finally
        {
            access.Release();
        }
    }

    private string FileOf(string id)
        => Path.Combine(folder.Path, $"{id}.json");

    private string VisitOf(string world)
        => Path.Combine(folder.Visits, $"{world}.json");

    // Written aside and moved into place, so that being stopped part way leaves the earlier save whole.
    private async Task Write(string file, Campaign campaign, CancellationToken cancellation = default)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        string draft = $"{file}.tmp";
        await File.WriteAllTextAsync(draft, JsonSerializer.Serialize(campaign, options), cancellation);
        File.Move(draft, file, true);
    }

    // Only while there is no folder yet, so that an imported game stays deleted once deleted.
    private async Task Import(CancellationToken cancellation = default)
    {
        if (Directory.Exists(folder.Path))
        {
            return;
        }

        Appearance? appearance = await Read<Appearance>(folder.EarlierAppearance, cancellation);
        SatchelState? satchel = await Read<SatchelState>(folder.EarlierSatchel, cancellation);
        if (appearance is null && satchel is null)
        {
            return;
        }

        DateTimeOffset written = new[] { folder.EarlierSatchel, folder.EarlierAppearance }.Where(File.Exists).Max(File.GetLastWriteTime);
        Campaign earlier = Begin() with { Started = written, Saved = written, Appearance = appearance ?? new(), Satchel = satchel ?? new() };
        await Write(FileOf(earlier.Id), earlier, cancellation);
    }

    private async Task<T?> Read<T>(string file, CancellationToken cancellation = default)
        where T : class
    {
        try
        {
            if (File.Exists(file))
            {
                return JsonSerializer.Deserialize<T>(await File.ReadAllTextAsync(file, cancellation), options);
            }
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"Could not read {Path.GetFileName(file)}: {exception.Message}");
        }

        return null;
    }
}
