namespace Markwardt.PixelSidescroller;

/// <summary>Shorthands for building the interface in code.</summary>
internal static class NodeExtensions
{
    extension(Node parent)
    {
        /// <summary>Adds a child and hands it back.</summary>
        /// <typeparam name="T">The child's type.</typeparam>
        /// <param name="child">The child.</param>
        /// <returns>The same child.</returns>
        public T Add<T>(T child)
            where T : Node
        {
            parent.AddChild(child);
            return child;
        }
    }
}
