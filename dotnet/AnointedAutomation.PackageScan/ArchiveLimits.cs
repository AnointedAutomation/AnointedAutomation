// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.PackageScan
{
    /// <summary>
    /// The four bounds an archive is read under. Every value is required and must be positive: there is no default,
    /// so a caller states the budget it is willing to spend on one package.
    /// </summary>
    public sealed class ArchiveLimits
    {
        /// <summary>Sets the limits.</summary>
        /// <param name="maxEntries">The most file entries one archive may hold.</param>
        /// <param name="maxEntryBytes">The most bytes one entry may expand to.</param>
        /// <param name="maxTotalBytes">The most bytes all entries of one archive may expand to.</param>
        /// <exception cref="ArgumentOutOfRangeException">A limit is zero or negative.</exception>
        public ArchiveLimits(int maxEntries, int maxEntryBytes, long maxTotalBytes)
        {
            if (maxEntries < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxEntries), "The entry count limit must be at least 1.");
            }

            if (maxEntryBytes < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxEntryBytes), "The per-entry byte limit must be at least 1.");
            }

            if (maxTotalBytes < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxTotalBytes), "The total byte limit must be at least 1.");
            }

            MaxEntries = maxEntries;
            MaxEntryBytes = maxEntryBytes;
            MaxTotalBytes = maxTotalBytes;
        }

        /// <summary>The most file entries one archive may hold. Exceeding it makes the package unscanned.</summary>
        public int MaxEntries { get; }

        /// <summary>The most bytes one entry may expand to. Exceeding it makes the package unscanned.</summary>
        public int MaxEntryBytes { get; }

        /// <summary>The most bytes all entries of one archive may expand to. Exceeding it makes the package unscanned.</summary>
        public long MaxTotalBytes { get; }
    }
}
