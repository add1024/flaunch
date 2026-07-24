using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace FLaunch.Logic
{
    /// <summary>
    /// Scan shortcut directory (UI-independent)
    /// </summary>
    internal static class ShortcutScanner
    {
        /// <summary>
        /// Shortcut extension pattern (.lnk)
        /// </summary>
        private const string ShortcutExtensionPattern = "*.lnk";

        /// <summary>
        /// Shortcut extension pattern (.url)
        /// </summary>
        private const string ShortcutExtensionPatternUrl = "*.url";

        /// <summary>
        /// Scan directory tree
        /// </summary>
        /// <param name="rootDirPath">Root directory fullpath</param>
        /// <returns>Node tree (directories first, each sorted by name)</returns>
        internal static IReadOnlyList<ShortcutNode> Scan(string rootDirPath)
        {
            EnsureDirectory(rootDirPath);
            return ScanDirectory(new DirectoryInfo(rootDirPath));
        }

        /// <summary>
        /// Check &amp; Create directory
        /// </summary>
        /// <param name="dirPath">Directory fullpath</param>
        internal static void EnsureDirectory(string dirPath)
        {
            if (!Directory.Exists(dirPath))
            {
                Directory.CreateDirectory(dirPath);
            }
        }

        /// <summary>
        /// Scan one directory recursively
        /// </summary>
        /// <param name="dir">Directory</param>
        /// <returns>Nodes</returns>
        private static IReadOnlyList<ShortcutNode> ScanDirectory(DirectoryInfo dir)
        {
            var result = new List<ShortcutNode>();

            //dir
            foreach (var subDir in dir.GetDirectories().OrderBy(v => v.Name))
            {
                result.Add(ShortcutNode.CreateDirectory(subDir.Name, ScanDirectory(subDir)));
            }

            //shortcut
            var files = dir.GetFiles(ShortcutExtensionPattern)
                           .Union(dir.GetFiles(ShortcutExtensionPatternUrl))
                           .OrderBy(v => v.Name);
            foreach (var file in files)
            {
                result.Add(ShortcutNode.CreateShortcut(Path.GetFileNameWithoutExtension(file.FullName), file.FullName));
            }
            return result;
        }
    }
}
