namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Finds nodes by name among a node's descendants.</summary>
internal static class NodeSearch
{
    extension(Node parent)
    {
        /// <summary>Gets the first descendant of a name.</summary>
        /// <typeparam name="T">Its type.</typeparam>
        /// <param name="name">Its name.</param>
        /// <returns>The node.</returns>
        public T Find<T>(string name)
            where T : Node
            => (T)parent.FindChild(name, true, false);
    }
}
