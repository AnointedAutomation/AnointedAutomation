// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AnointedAutomation.Logging;

namespace AnointedAutomation.ETL.Cli
{
    /// <summary>
    /// Filesystem path security helpers: reject traversal, resolve symbolic links and restrict access to allowed roots.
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

            string resolved;
            if (!TryResolveLinks(full, out resolved))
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
                if (IsWithinRoot(resolved, roots[i]))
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

            string rootFull;
            if (!TryGetFullPath(root, out rootFull))
            {
                return false;
            }

            string rootResolved;
            if (!TryResolveLinks(rootFull, out rootResolved))
            {
                return false;
            }

            string trimmedRoot = Path.TrimEndingDirectorySeparator(rootResolved);
            if (string.Equals(full, trimmedRoot, StringComparison.Ordinal))
            {
                return true;
            }

            string prefix = trimmedRoot.EndsWith(Path.DirectorySeparatorChar)
                ? trimmedRoot
                : trimmedRoot + Path.DirectorySeparatorChar;
            return full.StartsWith(prefix, StringComparison.Ordinal);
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

        private static bool TryResolveLinks(string fullPath, out string resolved)
        {
            resolved = fullPath;
            string? root = Path.GetPathRoot(fullPath);
            if (string.IsNullOrEmpty(root))
            {
                return true;
            }

            string remainder = fullPath.Substring(root.Length);
            string[] parts = remainder.Split(
                new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
                StringSplitOptions.RemoveEmptyEntries);
            string current = root;
            for (int i = 0; i < parts.Length; i++)
            {
                string next;
                if (!TryResolveSegment(current, parts[i], out next))
                {
                    resolved = string.Empty;
                    return false;
                }

                current = next;
            }

            resolved = current;
            return true;
        }

        private static bool TryResolveSegment(string parent, string segment, out string resolved)
        {
            resolved = Path.Combine(parent, segment);
            try
            {
                FileSystemInfo info = Directory.Exists(resolved)
                    ? new DirectoryInfo(resolved)
                    : new FileInfo(resolved);
                string? linkTarget = info.LinkTarget;
                if (linkTarget == null)
                {
                    return true;
                }

                FileSystemInfo? target = info.ResolveLinkTarget(true);
                if (target == null)
                {
                    return false;
                }

                resolved = Path.GetFullPath(target.FullName);
                return true;
            }
            catch (IOException ex)
            {
                LogMessage.Warning(PathCheckFailedMessage, ex);
                return false;
            }
            catch (UnauthorizedAccessException ex)
            {
                LogMessage.Warning(PathCheckFailedMessage, ex);
                return false;
            }
            catch (ArgumentException ex)
            {
                LogMessage.Warning(PathCheckFailedMessage, ex);
                return false;
            }
            catch (NotSupportedException ex)
            {
                LogMessage.Warning(PathCheckFailedMessage, ex);
                return false;
            }
        }
    }
}
