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
        /// The directory names a walk never descends into, matched on a path segment ignoring case.
        /// </summary>
        private static readonly string[] SkippedDirectoryNames = { ".git", "node_modules", "bin", "obj" };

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
        /// given or the root does not exist. A missing directory never throws, and a directory the walk cannot read is
        /// skipped instead of ending the walk, except for an IO error, which stops the walk and returns what was found.
        /// </returns>
        /// <remarks>
        /// The walk never descends into <c>.git</c>, <c>node_modules</c>, <c>bin</c> or <c>obj</c>.
        /// </remarks>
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

            EnumerationOptions options = new EnumerationOptions
            {
                RecurseSubdirectories = true,
                IgnoreInaccessible = true,
                AttributesToSkip = FileAttributes.None
            };

            try
            {
                foreach (string fullPath in Directory.EnumerateFiles(RootPath, "*", options))
                {
                    string relative = RelativeTo(fullPath);
                    if (IsInSkippedDirectory(relative))
                    {
                        continue;
                    }

                    string name = Path.GetFileName(fullPath);
                    foreach (string candidate in wanted)
                    {
                        if (string.Equals(name, candidate, StringComparison.OrdinalIgnoreCase))
                        {
                            matches.Add(relative);
                            break;
                        }
                    }
                }
            }
            catch (IOException ex)
            {
                // A directory that disappears mid-walk must not fail the whole audit; keep what was gathered.
                LogMessage.Warning("CollectorContext.FindFiles: the checkout could not be walked to the end.", ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                // An unreadable directory must not fail the whole audit; keep what was gathered.
                LogMessage.Warning("CollectorContext.FindFiles: part of the checkout could not be read.", ex);
            }

            matches.Sort(StringComparer.Ordinal);
            return matches;
        }

        /// <summary>
        /// Tells whether a file exists under the root, ignoring case, or anywhere else.
        /// </summary>
        /// <param name="relativePath">The path of the file relative to <see cref="RootPath"/>.</param>
        /// <returns>
        /// True when the file exists under the root; false for a null or blank path, a missing file, or a path that
        /// resolves outside the root.
        /// </returns>
        public bool FileExists(string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
            {
                return false;
            }

            string fullPath;
            try
            {
                string rootFullPath = Path.GetFullPath(RootPath);
                fullPath = Path.GetFullPath(Path.Combine(rootFullPath, relativePath.Replace('\\', '/')));
                if (!IsUnderRoot(rootFullPath, fullPath))
                {
                    return false;
                }
            }
            catch (ArgumentException ex)
            {
                LogMessage.Warning("CollectorContext.FileExists: the path is not valid.", ex);
                return false;
            }
            catch (IOException ex)
            {
                LogMessage.Warning("CollectorContext.FileExists: the path could not be resolved.", ex);
                return false;
            }
            catch (NotSupportedException ex)
            {
                LogMessage.Warning("CollectorContext.FileExists: the path is not supported.", ex);
                return false;
            }

            if (File.Exists(fullPath))
            {
                return true;
            }

            return FileNameMatches(fullPath);
        }

        /// <summary>
        /// Tells whether a directory segment of a repository relative path is one the walk skips.
        /// </summary>
        /// <param name="relativePath">The repository relative path of a file.</param>
        /// <returns>True when any directory above the file is on the skip list.</returns>
        private static bool IsInSkippedDirectory(string relativePath)
        {
            string[] segments = relativePath.Split('/');
            for (int i = 0; i < segments.Length - 1; i++)
            {
                foreach (string skipped in SkippedDirectoryNames)
                {
                    if (string.Equals(segments[i], skipped, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Tells whether two full paths put the second under the first, comparing whole segments only.
        /// </summary>
        /// <param name="rootFullPath">The full path of the root.</param>
        /// <param name="fullPath">The full path to check.</param>
        /// <returns>True when <paramref name="fullPath"/> is strictly under <paramref name="rootFullPath"/>.</returns>
        private static bool IsUnderRoot(string rootFullPath, string fullPath)
        {
            string rootPrefix = Path.EndsInDirectorySeparator(rootFullPath)
                ? rootFullPath
                : rootFullPath + Path.DirectorySeparatorChar;

            return fullPath.Length > rootPrefix.Length
                && fullPath.StartsWith(rootPrefix, StringComparison.Ordinal);
        }

        /// <summary>
        /// Looks for a file name in its directory ignoring case, for file systems that compare names exactly.
        /// </summary>
        /// <param name="fullPath">The full path of the file whose name to match.</param>
        /// <returns>True when a file with the same name, whatever its case, exists in the directory.</returns>
        private static bool FileNameMatches(string fullPath)
        {
            string? directory = Path.GetDirectoryName(fullPath);
            string name = Path.GetFileName(fullPath);
            if (string.IsNullOrEmpty(directory) || name.Length == 0)
            {
                return false;
            }

            try
            {
                foreach (string candidate in Directory.EnumerateFiles(directory, "*", SearchOption.TopDirectoryOnly))
                {
                    if (string.Equals(Path.GetFileName(candidate), name, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }
            catch (IOException ex)
            {
                LogMessage.Warning("CollectorContext.FileExists: the directory could not be read.", ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                LogMessage.Warning("CollectorContext.FileExists: the directory could not be read.", ex);
            }

            return false;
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
