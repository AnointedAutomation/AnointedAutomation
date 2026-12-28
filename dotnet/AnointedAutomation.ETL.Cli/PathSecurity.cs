// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using AnointedAutomation.Logging;
using System.Linq;

namespace AnointedAutomation.ETL.Cli
{
    /// <summary>
    /// Filesystem path security helpers: reject traversal and restrict access to allowed roots.
    /// </summary>
    public static class PathSecurity
    {
        private const string PathCheckFailedMessage = "PathSecurity: path check failed.";
        /// <summary>
        /// Throws if the path is not allowed.
        /// </summary>
        /// <param name="path">The path to check.</param>
        /// <param name="allowedRoots">The allowed roots.</param>
        public static void EnsureAllowed(string path, IEnumerable<string>? allowedRoots)
        {
            if (!IsAllowed(path, allowedRoots))
            {
                throw new UnauthorizedAccessException("The path is not allowed: " + path);
            }
        }

        /// <summary>
        /// Returns true when the path is safe and, when roots are supplied, inside one of them.
        /// </summary>
        /// <param name="path">The path to check.</param>
        /// <param name="allowedRoots">The allowed roots, or empty for no restriction.</param>
        /// <returns>True if allowed.</returns>
        public static bool IsAllowed(string path, IEnumerable<string>? allowedRoots)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return false;
            }

            string full;
            if (!TryGetFullPath(path, out full))
            {
                return false;
            }

            if (full.Contains("..", StringComparison.Ordinal))
            {
                return false;
            }

            if (allowedRoots == null)
            {
                return true;
            }

            List<string> roots = allowedRoots.ToList();
            if (roots.Count == 0)
            {
                return true;
            }

            for (int i = 0; i < roots.Count; i++)
            {
                if (IsWithinRoot(full, roots[i]))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsWithinRoot(string full, string root)
        {
            if (string.IsNullOrWhiteSpace(root))
            {
                return false;
            }

            root = root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string rootFull;
            if (!TryGetFullPath(root, out rootFull))
            {
                return false;
            }

            full = full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

            return full.StartsWith(rootFull, StringComparison.Ordinal)
                && (full.Length == rootFull.Length
                    || full[rootFull.Length] == Path.DirectorySeparatorChar
                    || full[rootFull.Length] == Path.AltDirectorySeparatorChar);
        }

        private static bool TryGetFullPath(string path, out string fullPath)
        {
            try
            {
                fullPath = Path.GetFullPath(path);
                return true;
            }
            catch (ArgumentException ex)
            {
                LogMessage.Warning(PathCheckFailedMessage, ex);
                fullPath = string.Empty;
                return false;
            }
            catch (NotSupportedException ex)
            {
                LogMessage.Warning(PathCheckFailedMessage, ex);
                fullPath = string.Empty;
                return false;
            }
            catch (PathTooLongException ex)
            {
                LogMessage.Warning(PathCheckFailedMessage, ex);
                fullPath = string.Empty;
                return false;
            }
            catch (System.Security.SecurityException ex)
            {
                LogMessage.Warning(PathCheckFailedMessage, ex);
                fullPath = string.Empty;
                return false;
            }
        }
    }
}