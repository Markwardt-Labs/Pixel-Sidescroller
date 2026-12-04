namespace Markwardt.PixelSidescroller.Tests;

/// <summary>
/// Champions chosen by the test: always the first that could be one, as a volatile one. Written out because a suite
/// holding a mock of this interface is silently not found.
/// </summary>
internal sealed class Chosen : IChampions
{
    /// <inheritdoc />
    public IReadOnlyList<(int Index, Champion Kind)> Choose(int eligible, bool dark)
        => [(0, Champion.Volatile)];
}
