// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// What a checkout walk reads: the globs it skips and the most files it will read before it refuses the audit.
    /// </summary>
    public sealed class ScanOptions
    {
        /// <summary>
        /// The default limit on files read from one checkout. Text is loaded on demand into a bounded cache, so the
        /// limit guards walk time and the path list, not memory.
        /// </summary>
        public const int DefaultMaxScannedFiles = 100000;

        /// <summary>
        /// The default limit, in bytes, on file text held in memory at once during one audit.
        /// </summary>
        public const long DefaultTextCacheBytes = 256L * 1024L * 1024L;

        /// <summary>
        /// The globs skipped by default: generated and vendored content only. A bare name with a trailing slash
        /// matches a folder of that name at any depth.
        /// </summary>
        public static readonly IReadOnlyList<string> DefaultExcludePatterns = new[]
        {
            ".git/", "node_modules/", "bin/", "obj/", "vendor/", "bower_components/", "Pods/", "Carthage/", ".gradle/",
            ".venv/", "venv/", "__pycache__/", ".next/", ".nuxt/", ".svelte-kit/", "**/*.min.js", "**/*.min.css",
            "**/*.g.cs", "**/*.generated.cs", "**/*.Designer.cs"
        };

        /// <summary>
        /// Creates options from the default excludes plus extra globs.
        /// </summary>
        /// <param name="extraExcludePatterns">Globs to skip on top of <see cref="DefaultExcludePatterns"/>.</param>
        /// <param name="maxScannedFiles">The most files one scan reads before it refuses the audit.</param>
        /// <param name="textCacheBytes">The most bytes of file text held in memory at once.</param>
        /// <exception cref="ArgumentNullException"><paramref name="extraExcludePatterns"/> is null.</exception>
        /// <exception cref="ArgumentException">A glob is blank or not valid.</exception>
        /// <exception cref="ArgumentOutOfRangeException">A limit is not positive.</exception>
        public ScanOptions(IEnumerable<string> extraExcludePatterns, int maxScannedFiles, long textCacheBytes)
        {
            if (extraExcludePatterns == null)
            {
                throw new ArgumentNullException(nameof(extraExcludePatterns));
            }

            if (maxScannedFiles < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxScannedFiles), "The file limit must be at least 1, got " + maxScannedFiles + ".");
            }

            if (textCacheBytes < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(textCacheBytes), "The text cache limit must be at least 1 byte, got " + textCacheBytes + ".");
            }

            List<string> patterns = new List<string>(DefaultExcludePatterns);
            List<PathGlob> globs = new List<PathGlob>();
            foreach (string pattern in DefaultExcludePatterns)
            {
                globs.Add(new PathGlob(pattern));
            }

            foreach (string pattern in extraExcludePatterns)
            {
                PathGlob glob = new PathGlob(pattern);
                if (!patterns.Contains(glob.Pattern))
                {
                    patterns.Add(glob.Pattern);
                    globs.Add(glob);
                }
            }

            ExcludePatterns = patterns;
            Globs = globs;
            MaxScannedFiles = maxScannedFiles;
            TextCacheBytes = textCacheBytes;
        }

        /// <summary>
        /// The default options: default excludes, <see cref="DefaultMaxScannedFiles"/> and
        /// <see cref="DefaultTextCacheBytes"/>.
        /// </summary>
        public static ScanOptions Default => new ScanOptions(Array.Empty<string>(), DefaultMaxScannedFiles, DefaultTextCacheBytes);

        /// <summary>
        /// Every glob skipped, defaults first, without duplicates.
        /// </summary>
        public IReadOnlyList<string> ExcludePatterns { get; }

        /// <summary>
        /// The most files one scan reads before it refuses the audit.
        /// </summary>
        public int MaxScannedFiles { get; }

        /// <summary>
        /// The most bytes of file text held in memory at once.
        /// </summary>
        public long TextCacheBytes { get; }

        /// <summary>
        /// The compiled globs, in the order of <see cref="ExcludePatterns"/>.
        /// </summary>
        internal IReadOnlyList<PathGlob> Globs { get; }

        /// <summary>
        /// Tells whether a repository relative path is excluded.
        /// </summary>
        /// <param name="relativePath">The path with forward slashes.</param>
        /// <param name="isDirectory">Whether the path is a directory.</param>
        /// <returns>True when a glob matches.</returns>
        internal bool IsExcluded(string relativePath, bool isDirectory)
        {
            foreach (PathGlob glob in Globs)
            {
                if (glob.IsMatch(relativePath, isDirectory))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
