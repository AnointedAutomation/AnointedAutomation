// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// The checkout a collector inspects: a root and the reads a collector may make under it.
    /// </summary>
    public sealed class CollectorContext
    {
        /// <summary>
        /// Creates a context over one checkout.
        /// </summary>
        /// <param name="rootPath">The repository root to inspect.</param>
        /// <exception cref="ArgumentException"><paramref name="rootPath"/> is null, empty or whitespace.</exception>
        public CollectorContext(string rootPath)
        {
            if (string.IsNullOrWhiteSpace(rootPath))
            {
                throw new ArgumentException("A collector context needs a repository root.", nameof(rootPath));
            }

            RootPath = Normalize(rootPath);
        }

        /// <summary>
        /// The repository root, with forward slashes and no trailing slash.
        /// </summary>
        public string RootPath { get; }

        /// <summary>
        /// Finds every file at or under the root whose name matches any of the given names, ignoring case.
        /// </summary>
        /// <param name="fileNames">The file names to look for, for example <c>LICENSE</c>.</param>
        /// <returns>
        /// The repository relative paths with forward slashes, sorted, or an empty list when nothing matches, no name was
        /// given or the root does not exist. A missing directory never throws.
        /// </returns>
        public IReadOnlyList<string> FindFiles(params string[] fileNames)
        {
            List<string> matches = new List<string>();
            if (fileNames == null || fileNames.Length == 0 || !Directory.Exists(RootPath))
            {
                return matches;
            }

            List<string> wanted = new List<string>();
            foreach (string fileName in fileNames)
            {
                if (!string.IsNullOrWhiteSpace(fileName))
                {
                    wanted.Add(fileName);
                }
            }

            if (wanted.Count == 0)
            {
                return matches;
            }

            try
            {
                foreach (string fullPath in Directory.EnumerateFiles(RootPath, "*", SearchOption.AllDirectories))
                {
                    string name = Path.GetFileName(fullPath);
                    foreach (string candidate in wanted)
                    {
                        if (string.Equals(name, candidate, StringComparison.OrdinalIgnoreCase))
                        {
                            matches.Add(RelativeTo(fullPath));
                            break;
                        }
                    }
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                // A directory that disappears or is unreadable mid-walk must not fail the whole audit.
                LogMessage.Warning("CollectorContext.FindFiles: part of the checkout could not be read.", ex);
            }

            matches.Sort(StringComparer.Ordinal);
            return matches;
        }

        /// <summary>
        /// Tells whether a file exists under the root.
        /// </summary>
        /// <param name="relativePath">The path of the file relative to <see cref="RootPath"/>.</param>
        /// <returns>True when the file exists; false for a null or empty path, or a missing file.</returns>
        public bool FileExists(string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
            {
                return false;
            }

            return File.Exists(Path.Combine(RootPath, relativePath.Replace('\\', '/')));
        }

        /// <summary>
        /// Turns a full path into a repository relative path with forward slashes.
        /// </summary>
        /// <param name="fullPath">The full path of a file under the root.</param>
        /// <returns>The relative path with forward slashes.</returns>
        private string RelativeTo(string fullPath)
        {
            string relative = Path.GetRelativePath(RootPath, fullPath);
            return relative.Replace('\\', '/');
        }

        /// <summary>
        /// Converts backslashes to forward slashes and drops a trailing slash.
        /// </summary>
        /// <param name="path">The path to normalise.</param>
        /// <returns>The normalised path.</returns>
        private static string Normalize(string path)
        {
            string normalized = path.Replace('\\', '/');
            while (normalized.Length > 1 && normalized.EndsWith("/", StringComparison.Ordinal))
            {
                normalized = normalized.Substring(0, normalized.Length - 1);
            }

            return normalized;
        }
    }
}
