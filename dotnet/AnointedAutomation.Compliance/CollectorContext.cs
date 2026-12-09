// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Enumeration;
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
        /// The directory names of the compliance tool itself: the auditor package, its command-line front end and its
        /// tests. A walk never reports a file under one of them, so the tool does not flag its own detector pattern
        /// strings or the fixtures it uses to test those detectors. Matching a whole path segment means the exclusion
        /// still holds when the audit is pointed at a subdirectory of the repository.
        /// </summary>
        private static readonly string[] OwnProjectDirectoryNames =
        {
            "AnointedAutomation.Compliance", "AnointedAutomation.Compliance.Cli", "AnointedAutomation.Compliance.Tests"
        };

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
        /// The walk never descends into <c>.git</c>, <c>node_modules</c>, <c>bin</c> or <c>obj</c>, and never reports a
        /// file of the compliance tool itself.
        /// </remarks>
        public IReadOnlyList<string> FindFiles(params string[] fileNames)
        {
            return FindFilesCore(fileNames, null);
        }

        /// <summary>
        /// Finds every file at or under the root whose extension matches any of the given extensions, ignoring case.
        /// </summary>
        /// <param name="extensions">
        /// The extensions to look for, with or without a leading dot, for example <c>.swift</c> or <c>kt</c>.
        /// </param>
        /// <returns>
        /// The repository relative paths with forward slashes, sorted, or an empty list when nothing matches, no
        /// extension was given or the root does not exist.
        /// </returns>
        /// <remarks>
        /// The walk uses the same skipped directories and failure handling as <see cref="FindFiles(string[])"/>.
        /// </remarks>
        internal IReadOnlyList<string> FindFilesWithExtensions(params string[] extensions)
        {
            return FindFilesCore(null, extensions);
        }

        /// <summary>
        /// Reads a text file under the root.
        /// </summary>
        /// <param name="relativePath">The path of the file relative to <see cref="RootPath"/>.</param>
        /// <param name="text">
        /// The contents of the file, or an empty string when the file was not found or could not be read.
        /// </param>
        /// <returns>
        /// True when the file was found, sits under the root, is a regular file no larger than
        /// <see cref="MaxTextFileBytes"/>, and was read; otherwise false.
        /// </returns>
        internal bool TryReadTextFile(string relativePath, out string text)
        {
            text = string.Empty;
            string actualPath;
            if (!TryFindFile(relativePath, out actualPath))
            {
                return false;
            }

            try
            {
                FileInfo info = new FileInfo(Path.Combine(Path.GetFullPath(RootPath), actualPath));
                if (!info.Exists || info.Length > MaxTextFileBytes)
                {
                    return false;
                }

                text = File.ReadAllText(info.FullName);
                return true;
            }
            catch (IOException ex)
            {
                LogMessage.Warning("CollectorContext.TryReadTextFile: the file '" + relativePath + "' could not be read.", ex);
                return false;
            }
            catch (UnauthorizedAccessException ex)
            {
                LogMessage.Warning("CollectorContext.TryReadTextFile: the file '" + relativePath + "' could not be read.", ex);
                return false;
            }
            catch (ArgumentException ex)
            {
                LogMessage.Warning("CollectorContext.TryReadTextFile: the path '" + relativePath + "' is not valid.", ex);
                return false;
            }
        }

        /// <summary>
        /// The largest file the text reader will load, in bytes. Larger files are reported as unreadable rather than
        /// pulled into memory, so an audit of a checkout holding a generated bundle does not exhaust the machine.
        /// </summary>
        internal const long MaxTextFileBytes = 4L * 1024L * 1024L;

        /// <summary>
        /// Finds files at or under the root by exact name, by extension, or both.
        /// </summary>
        /// <param name="fileNames">The exact names to match, or null to match none by name.</param>
        /// <param name="extensions">The extensions to match, or null to match none by extension.</param>
        /// <returns>The sorted repository relative paths, or an empty list when nothing matches.</returns>
        private IReadOnlyList<string> FindFilesCore(string[]? fileNames, string[]? extensions)
        {
            List<string> matches = new List<string>();
            if (!Directory.Exists(RootPath))
            {
                return matches;
            }

            List<string> wanted = new List<string>();
            if (fileNames != null)
            {
                foreach (string fileName in fileNames)
                {
                    if (!string.IsNullOrWhiteSpace(fileName))
                    {
                        wanted.Add(fileName);
                    }
                }
            }

            List<string> wantedExtensions = new List<string>();
            if (extensions != null)
            {
                foreach (string extension in extensions)
                {
                    if (string.IsNullOrWhiteSpace(extension))
                    {
                        continue;
                    }

                    string normalized = extension.StartsWith(".", StringComparison.Ordinal) ? extension : "." + extension;
                    wantedExtensions.Add(normalized);
                }
            }

            if (wanted.Count == 0 && wantedExtensions.Count == 0)
            {
                return matches;
            }

            EnumerationOptions options = new EnumerationOptions
            {
                RecurseSubdirectories = true,
                IgnoreInaccessible = true,
                AttributesToSkip = FileAttributes.None
            };

            FileSystemEnumerable<string> enumerable = new FileSystemEnumerable<string>(
                RootPath,
                (ref FileSystemEntry entry) => entry.ToFullPath(),
                options)
            {
                ShouldRecursePredicate = (ref FileSystemEntry entry) =>
                {
                    foreach (string skipped in SkippedDirectoryNames)
                    {
                        if (entry.FileName.Equals(skipped, StringComparison.OrdinalIgnoreCase))
                        {
                            return false;
                        }
                    }

                    return true;
                },
                ShouldIncludePredicate = (ref FileSystemEntry entry) =>
                {
                    if (entry.IsDirectory)
                    {
                        return false;
                    }

                    foreach (string candidate in wanted)
                    {
                        if (entry.FileName.Equals(candidate, StringComparison.OrdinalIgnoreCase))
                        {
                            return true;
                        }
                    }

                    if (wantedExtensions.Count > 0)
                    {
                        ReadOnlySpan<char> extension = Path.GetExtension(entry.FileName);
                        foreach (string candidate in wantedExtensions)
                        {
                            if (extension.Equals(candidate.AsSpan(), StringComparison.OrdinalIgnoreCase))
                            {
                                return true;
                            }
                        }
                    }

                    return false;
                }
            };

            try
            {
                foreach (string fullPath in enumerable)
                {
                    string relativePath = RelativeTo(fullPath);
                    if (IsOwnProjectFile(relativePath))
                    {
                        continue;
                    }

                    matches.Add(relativePath);
                }
            }
            catch (IOException ex)
            {
                // A directory that disappears mid-walk must not fail the whole audit; keep what was gathered.
                LogMessage.Warning("CollectorContext.FindFiles: the checkout under '" + RootPath + "' could not be walked to the end.", ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                // An unreadable directory must not fail the whole audit; keep what was gathered.
                LogMessage.Warning("CollectorContext.FindFiles: part of the checkout under '" + RootPath + "' could not be read.", ex);
            }

            matches.Sort(StringComparer.Ordinal);
            return matches;
        }

        /// <summary>
        /// Tells whether a file exists under the root, matching the file name ignoring case; a path outside the root is
        /// never found.
        /// </summary>
        /// <param name="relativePath">The path of the file relative to <see cref="RootPath"/>.</param>
        /// <returns>
        /// True when the file exists under the root; false for a null or blank path, a missing file, or a path that
        /// resolves outside the root.
        /// </returns>
        public bool FileExists(string? relativePath)
        {
            return TryFindFile(relativePath, out _);
        }

        /// <summary>
        /// Tells whether a file exists under the root, matching the file name ignoring case; a path outside the root is
        /// never found.
        /// </summary>
        /// <param name="relativePath">The path of the file relative to <see cref="RootPath"/>.</param>
        /// <param name="actualPath">
        /// The repository relative path of the file as it is on disk, with forward slashes, or an empty string when the
        /// file was not found.
        /// </param>
        /// <returns>
        /// True when the file exists under the root; false for a null or blank path, a missing file, or a path that
        /// resolves outside the root.
        /// </returns>
        public bool TryFindFile(string? relativePath, out string actualPath)
        {
            actualPath = string.Empty;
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
                LogMessage.Warning("CollectorContext.FileExists: the path '" + relativePath + "' is not valid.", ex);
                return false;
            }
            catch (IOException ex)
            {
                LogMessage.Warning("CollectorContext.FileExists: the path '" + relativePath + "' could not be resolved.", ex);
                return false;
            }
            catch (NotSupportedException ex)
            {
                LogMessage.Warning("CollectorContext.FileExists: the path '" + relativePath + "' is not supported.", ex);
                return false;
            }

            string actualFullPath;
            if (TryMatchFileName(fullPath, out actualFullPath))
            {
                actualPath = RelativeTo(actualFullPath);
                return true;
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
        /// <param name="actualFullPath">
        /// The full path of the matching entry as it is on disk, or an empty string when nothing matches.
        /// </param>
        /// <param name="enumerateFiles">
        /// The listing of one directory the match is drawn from. The real caller passes the file system, and a test
        /// passes a crafted listing or a failure, so the catches below are reached on every OS and under every user.
        /// </param>
        /// <returns>
        /// True when a file with the same name, whatever its case, exists in the directory.
        /// </returns>
        internal static bool TryMatchFileName(
            string fullPath,
            out string actualFullPath,
            Func<string, IEnumerable<string>> enumerateFiles)
        {
            actualFullPath = string.Empty;
            string? directory = Path.GetDirectoryName(fullPath);
            string name = Path.GetFileName(fullPath);
            if (string.IsNullOrEmpty(directory) || name.Length == 0)
            {
                return false;
            }

            // A missing parent folder is an ordinary "not found", not a directory that could not be read: the guard
            // keeps Directory.EnumerateFiles from throwing DirectoryNotFoundException, which would log noise.
            if (!Directory.Exists(directory))
            {
                return false;
            }

            bool haveIgnoreCaseMatch = false;
            string ignoreCaseMatch = string.Empty;
            try
            {
                foreach (string candidate in enumerateFiles(directory))
                {
                    string candidateName = Path.GetFileName(candidate);
                    if (string.Equals(candidateName, name, StringComparison.Ordinal))
                    {
                        actualFullPath = candidate;
                        return true;
                    }

                    if (!haveIgnoreCaseMatch && string.Equals(candidateName, name, StringComparison.OrdinalIgnoreCase))
                    {
                        ignoreCaseMatch = candidate;
                        haveIgnoreCaseMatch = true;
                    }
                }
            }
            catch (IOException ex)
            {
                LogMessage.Warning("CollectorContext.FileExists: the directory of '" + fullPath + "' could not be read.", ex);
                return false;
            }
            catch (UnauthorizedAccessException ex)
            {
                LogMessage.Warning("CollectorContext.FileExists: the directory of '" + fullPath + "' could not be read.", ex);
                return false;
            }

            if (haveIgnoreCaseMatch)
            {
                actualFullPath = ignoreCaseMatch;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Looks for a file name in its directory ignoring case, for file systems that compare names exactly.
        /// </summary>
        /// <param name="fullPath">The full path of the file whose name to match.</param>
        /// <param name="actualFullPath">
        /// The full path of the matching entry as it is on disk, or an empty string when nothing matches.
        /// </param>
        /// <returns>
        /// True when a file with the same name, whatever its case, exists in the directory.
        /// </returns>
        private static bool TryMatchFileName(string fullPath, out string actualFullPath)
        {
            return TryMatchFileName(
                fullPath,
                out actualFullPath,
                directory => Directory.EnumerateFiles(directory, "*", SearchOption.TopDirectoryOnly));
        }

        /// <summary>
        /// Tells whether a repository relative path belongs to the compliance tool itself, whose own detector strings and
        /// test fixtures must never become findings of its audit.
        /// </summary>
        /// <param name="relativePath">The repository relative path with forward slashes.</param>
        /// <returns>True when any path segment is a directory of the compliance tool.</returns>
        private static bool IsOwnProjectFile(string relativePath)
        {
            foreach (string segment in relativePath.Split('/'))
            {
                foreach (string own in OwnProjectDirectoryNames)
                {
                    if (string.Equals(segment, own, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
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
