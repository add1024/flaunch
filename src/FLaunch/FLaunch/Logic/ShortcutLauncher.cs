using System.Diagnostics;
using System.IO;
using static FLaunch.Logic.CommonConst;

namespace FLaunch.Logic
{
    /// <summary>
    /// Launch shortcuts (UI-independent)
    /// </summary>
    internal static class ShortcutLauncher
    {
        /// <summary>
        /// Open shortcut
        /// </summary>
        /// <param name="fullPath">Fullpath</param>
        /// <returns>true if launched</returns>
        internal static bool Open(string fullPath)
        {
            if (!File.Exists(fullPath)) { return false; }
            Process.Start(fullPath);
            return true;
        }

        /// <summary>
        /// Open all child shortcuts (1 layer only)
        /// </summary>
        /// <param name="directoryNode">Directory node</param>
        /// <returns>true if any launched</returns>
        internal static bool OpenChildren(ShortcutNode directoryNode)
        {
            var ret = false;
            if (directoryNode == null || !directoryNode.IsDirectory) { return false; }
            foreach (var child in directoryNode.Children)
            {
                if (child.IsDirectory) { continue; }
                if (Open(child.ShortcutPath)) { ret = true; }
            }
            return ret;
        }

        /// <summary>
        /// Open shortcut dir
        /// </summary>
        internal static void OpenShortcutDirFromExplorer()
        {
            ShortcutScanner.EnsureDirectory(ShortcutDirFullPath);
            Process.Start(ShortcutDirFullPath);
        }
    }
}
