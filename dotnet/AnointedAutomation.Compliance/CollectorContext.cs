// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Enumeration;
using AnointedAutomation.Logging;
using System.Linq;
using System.Threading;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// The checkout a collector inspects: a root and the reads a collector may make under it.
    /// </summary>
    public sealed class CollectorContext
    {

        private const string AaDuplicateLiteral1 = "CollectorContext.FileExists: the path '";
        private const string AaDuplicateLiteral2 = "' is not valid.";
        /// <summary>
        /// The largest file the text reader will load, in bytes. Larger files are reported as unreadable rather than
        /// pulled into memory, so an audit of a checkout holding a generated bundle does not exhaust the machine.
        /// </summary>
        internal const long MaxTextFileBytes = 4L * 1024L * 1024L;
        private const string ReadFailureSuffix = "' could not be read.";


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
        /// The paths a walk skipped because a glob matched, folders ending in a slash.
        /// </summary>
        private readonly SortedSet<string> excludedPaths = new SortedSet<string>(StringComparer.Ordinal);

        /// <summary>
        /// The files found too large to read as text.
        /// </summary>
        private readonly SortedSet<string> oversizedFiles = new SortedSet<string>(StringComparer.Ordinal);

        /// <summary>
        /// Guards the two path sets.
        /// </summary>
        private readonly object scopeGate = new object();

        /// <summary>
        /// The bounded cache scanned file text is read through.
        /// </summary>
        private readonly ScannedTextCache textCache;

        /// <summary>
        /// The admitted files whose text could not be read.
        /// </summary>
        private readonly SortedSet<string> unreadableFiles = new SortedSet<string>(StringComparer.Ordinal);

        /// <summary>
        /// Creates a context over one checkout with the default <see cref="ScanOptions"/>.
        /// </summary>
        /// <param name="rootPath">The repository root to inspect.</param>
        /// <exception cref="ArgumentException"><paramref name="rootPath"/> is null, empty or whitespace.</exception>
        public CollectorContext(string rootPath)
            : this(rootPath, ScanOptions.Default)
        {
        }

        /// <summary>
        /// Creates a context over one checkout.
        /// </summary>
        /// <param name="rootPath">The repository root to inspect.</param>
        /// <param name="options">The excludes and limits of every walk and scan of this checkout.</param>
        /// <exception cref="ArgumentException"><paramref name="rootPath"/> is null, empty or whitespace.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="options"/> is null.</exception>
        public CollectorContext(string rootPath, ScanOptions options)
            : this(rootPath, options, CancellationToken.None)
        {
        }

        /// <summary>
        /// Creates a context over one checkout whose walks and reads stop when the token is canceled.
        /// </summary>
        /// <param name="rootPath">The repository root to inspect.</param>
        /// <param name="options">The excludes and limits of every walk and scan of this checkout.</param>
        /// <param name="cancellationToken">
        /// Stops the audit: every walk and file read throws <see cref="OperationCanceledException"/> once it is canceled.
        /// </param>
        /// <exception cref="ArgumentException"><paramref name="rootPath"/> is null, empty or whitespace.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="options"/> is null.</exception>
        public CollectorContext(string rootPath, ScanOptions options, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(rootPath))
            {
                throw new ArgumentException("A collector context needs a repository root.", nameof(rootPath));
            }

            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            Options = options;
            CancellationToken = cancellationToken;
            RootPath = Normalize(rootPath);
            textCache = new ScannedTextCache(ReadForCache, options.TextCacheBytes);
        }

        /// <summary>
        /// The token that stops every walk and file read of this checkout.
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public CancellationToken CancellationToken { get; }

        /// <summary>
        /// The paths skipped so far because an exclude glob matched, sorted; a folder ends in a slash.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IReadOnlyList<string> ExcludedPaths
        {
            get
            {
                lock (scopeGate)
                {
                    return CopyExcludedPaths();
                }
            }
        }

        /// <summary>
        /// The excludes and limits of every walk and scan of this checkout.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public ScanOptions Options { get; }

        /// <summary>
        /// The repository root, with forward slashes and no trailing slash.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string RootPath { get; }

        /// <summary>
        /// The bounded text cache. For tests.
        /// </summary>
        internal ScannedTextCache TextCache => textCache;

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
        /// Finds every file at or under the root whose name matches any of the given names, ignoring case.
        /// </summary>
        /// <param name="fileNames">The file names to look for, for example <c>LICENSE</c>.</param>
        /// <returns>
        /// The repository relative paths with forward slashes, sorted, or an empty list when nothing matches, no name was
        /// given or the root does not exist. A missing directory never throws, and a directory the walk cannot read is
        /// skipped instead of ending the walk, except for an IO error, which stops the walk and returns what was found.
        /// </returns>
        /// <remarks>
        /// The walk skips every path an exclude glob of <see cref="Options"/> matches and records it in
        /// <see cref="ExcludedPaths"/>, and never reports a file of the
        /// compliance tool itself.
        /// </remarks>
        public IReadOnlyList<string> FindFiles(params string[] fileNames)
        {
            return FindFilesCore(fileNames, null);
        }

        /// <summary>
        /// Captures what the walks so far skipped, for a run report.
        /// </summary>
        /// <returns>A new scope.</returns>
        public ScanScope SnapshotScope()
        {
            lock (scopeGate)
            {
                return new ScanScope
                {
                    ExcludePatterns = new List<string>(Options.ExcludePatterns),
                    ExcludedPaths = CopyExcludedPaths(),
                    OversizedFiles = new List<string>(oversizedFiles),
                    UnreadableFiles = new List<string>(unreadableFiles),
                    maxScannedFiles = Options.MaxScannedFiles
                };
            }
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
                LogMessage.Warning(AaDuplicateLiteral1 + relativePath + AaDuplicateLiteral2, ex);
                return false;
            }
            catch (IOException ex)
            {
                LogMessage.Warning(AaDuplicateLiteral1 + relativePath + "' could not be resolved.", ex);
                return false;
            }
            catch (NotSupportedException ex)
            {
                LogMessage.Warning(AaDuplicateLiteral1 + relativePath + "' is not supported.", ex);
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
        /// Tells whether a scan may read a file as text, recording it as oversized when it is too large.
        /// </summary>
        /// <param name="relativePath">The path of the file relative to <see cref="RootPath"/>.</param>
        /// <returns>True when the file exists and is no larger than <see cref="MaxTextFileBytes"/>.</returns>
        internal bool IsScannable(string relativePath)
        {
            try
            {
                FileInfo info = new FileInfo(Path.Combine(Path.GetFullPath(RootPath), relativePath));
                if (!info.Exists)
                {
                    return false;
                }

                if (info.Length > MaxTextFileBytes)
                {
                    lock (scopeGate)
                    {
                        oversizedFiles.Add(relativePath);
                    }

                    return false;
                }

                // Opening the file here keeps one that exists but cannot be read out of the scan and in the scope.
                using (FileStream probe = new FileStream(info.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    probe.ReadByte();
                }

                return true;
            }
            catch (IOException ex)
            {
                LogMessage.Warning("CollectorContext.IsScannable: the file '" + relativePath + "' could not be read and is listed as unreadable.", ex);
                RecordUnreadable(relativePath);
                return false;
            }
            catch (UnauthorizedAccessException ex)
            {
                LogMessage.Warning("CollectorContext.IsScannable: the file '" + relativePath + "' could not be read and is listed as unreadable.", ex);
                RecordUnreadable(relativePath);
                return false;
            }
            catch (ArgumentException ex)
            {
                LogMessage.Warning("CollectorContext.IsScannable: the path '" + relativePath + AaDuplicateLiteral2, ex);
                return false;
            }
        }

        /// <summary>
        /// Reads the text of a scanned file through the bounded cache, so at most
        /// <see cref="ScanOptions.TextCacheBytes"/> of text is held at once.
        /// </summary>
        /// <param name="relativePath">The path of the file relative to <see cref="RootPath"/>.</param>
        /// <returns>The text, or an empty string when the file could not be read (the reader logs why).</returns>
        internal string ReadScannedText(string relativePath)
        {
            return textCache.Get(relativePath);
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
                LogMessage.Warning("CollectorContext.FileExists: the directory of '" + fullPath + ReadFailureSuffix, ex);
                return false;
            }
            catch (UnauthorizedAccessException ex)
            {
                LogMessage.Warning("CollectorContext.FileExists: the directory of '" + fullPath + ReadFailureSuffix, ex);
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
                LogMessage.Warning("CollectorContext.TryReadTextFile: the file '" + relativePath + ReadFailureSuffix, ex);
                return false;
            }
            catch (UnauthorizedAccessException ex)
            {
                LogMessage.Warning("CollectorContext.TryReadTextFile: the file '" + relativePath + ReadFailureSuffix, ex);
                return false;
            }
            catch (ArgumentException ex)
            {
                LogMessage.Warning("CollectorContext.TryReadTextFile: the path '" + relativePath + AaDuplicateLiteral2, ex);
                return false;
            }
        }

        private List<string> CopyExcludedPaths()
        {
            return new List<string>(excludedPaths);
        }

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
                foreach (string fileName in fileNames.Where(fileName => !string.IsNullOrWhiteSpace(fileName)))
                {
                    wanted.Add(fileName);
                }
            }

            List<string> wantedExtensions = NormalizeExtensions(extensions);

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
                    CancellationToken.ThrowIfCancellationRequested();
                    string relative = RelativeTo(entry.ToFullPath());
                    if (Options.IsExcluded(relative, true))
                    {
                        RecordExcluded(relative, true);
                        return false;
                    }

                    return true;
                },
                ShouldIncludePredicate = (ref FileSystemEntry entry) => MatchesFile(ref entry, wanted, wantedExtensions)
            };

            try
            {
                foreach (string fullPath in enumerable)
                {
                    CancellationToken.ThrowIfCancellationRequested();
                    string relativePath = RelativeTo(fullPath);
                    string ownDirectory;
                    if (TryGetOwnProjectDirectory(relativePath, out ownDirectory))
                    {
                        // Listed like a glob exclusion, so a report never hides that the tool's own folders were skipped.
                        RecordExcluded(ownDirectory, true);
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
                LogMessage.Warning("CollectorContext.FindFiles: part of the checkout under '" + RootPath + ReadFailureSuffix, ex);
            }

            matches.Sort(StringComparer.Ordinal);
            return matches;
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

        private bool MatchesFile(ref FileSystemEntry entry, List<string> wanted, List<string> wantedExtensions)
        {
            if (entry.IsDirectory)
            {
                return false;
            }

            string relative = RelativeTo(entry.ToFullPath());
            if (Options.IsExcluded(relative, false))
            {
                RecordExcluded(relative, false);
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

        private static List<string> NormalizeExtensions(string[]? extensions)
        {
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
            return wantedExtensions;
        }

        /// <summary>
        /// Reads one file for the text cache, listing it as unreadable and throwing when the read fails, so a file is
        /// never scanned as empty text and the collector that needed it fails instead of passing.
        /// </summary>
        /// <param name="relativePath">The path of the file relative to <see cref="RootPath"/>.</param>
        /// <returns>The text.</returns>
        /// <exception cref="UnreadableFileException">The file could not be read (TryReadTextFile logs why).</exception>
        private string ReadForCache(string relativePath)
        {
            CancellationToken.ThrowIfCancellationRequested();
            string text;
            if (TryReadTextFile(relativePath, out text))
            {
                return text;
            }

            RecordUnreadable(relativePath);
            throw new UnreadableFileException(relativePath);
        }

        /// <summary>
        /// Records a path skipped by an exclude glob.
        /// </summary>
        /// <param name="relativePath">The repository relative path.</param>
        /// <param name="isDirectory">Whether it is a folder.</param>
        private void RecordExcluded(string relativePath, bool isDirectory)
        {
            lock (scopeGate)
            {
                excludedPaths.Add(isDirectory ? relativePath + "/" : relativePath);
            }
        }

        /// <summary>
        /// Records an admitted file that could not be read.
        /// </summary>
        /// <param name="relativePath">The repository relative path.</param>
        private void RecordUnreadable(string relativePath)
        {
            lock (scopeGate)
            {
                unreadableFiles.Add(relativePath);
            }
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
        /// Tells whether a repository relative path belongs to the compliance tool itself, whose own detector strings and
        /// test fixtures must never become findings of its audit.
        /// </summary>
        /// <param name="relativePath">The repository relative path with forward slashes.</param>
        /// <param name="ownDirectory">
        /// The repository relative path of the first tool directory on the path, or an empty string when there is none.
        /// </param>
        /// <returns>True when any path segment is a directory of the compliance tool.</returns>
        private static bool TryGetOwnProjectDirectory(string relativePath, out string ownDirectory)
        {
            ownDirectory = string.Empty;
            string[] segments = relativePath.Split('/');
            for (int i = 0; i < segments.Length - 1; i++)
            {
                if (OwnProjectDirectoryNames.Contains(segments[i], StringComparer.OrdinalIgnoreCase))
                {
                    ownDirectory = string.Join("/", segments, 0, i + 1);
                    return true;
                }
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
    }
}
