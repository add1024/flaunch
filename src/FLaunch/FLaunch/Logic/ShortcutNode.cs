using System.Collections.Generic;

namespace FLaunch.Logic
{
    /// <summary>
    /// Shortcut tree node (UI-independent)
    /// </summary>
    internal class ShortcutNode
    {
        /// <summary>
        /// Display name
        /// </summary>
        internal string Name { get; }

        /// <summary>
        /// Is directory
        /// </summary>
        internal bool IsDirectory { get; }

        /// <summary>
        /// Shortcut fullpath (null if directory)
        /// </summary>
        internal string ShortcutPath { get; }

        /// <summary>
        /// Children (empty if shortcut)
        /// </summary>
        internal IReadOnlyList<ShortcutNode> Children { get; }

        /// <summary>
        /// Empty children
        /// </summary>
        private static readonly IReadOnlyList<ShortcutNode> EmptyChildren = new List<ShortcutNode>();

        /// <summary>
        /// Constructor
        /// </summary>
        private ShortcutNode(string name, bool isDirectory, string shortcutPath, IReadOnlyList<ShortcutNode> children)
        {
            Name = name;
            IsDirectory = isDirectory;
            ShortcutPath = shortcutPath;
            Children = children ?? EmptyChildren;
        }

        /// <summary>
        /// Create directory node
        /// </summary>
        /// <param name="name">Directory name</param>
        /// <param name="children">Children</param>
        /// <returns>node</returns>
        internal static ShortcutNode CreateDirectory(string name, IReadOnlyList<ShortcutNode> children)
        {
            return new ShortcutNode(name, true, null, children);
        }

        /// <summary>
        /// Create shortcut node
        /// </summary>
        /// <param name="name">Display name</param>
        /// <param name="shortcutPath">Fullpath</param>
        /// <returns>node</returns>
        internal static ShortcutNode CreateShortcut(string name, string shortcutPath)
        {
            return new ShortcutNode(name, false, shortcutPath, null);
        }
    }
}
