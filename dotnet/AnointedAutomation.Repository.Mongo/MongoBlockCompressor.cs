// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Repository.Mongo
{
    /// <summary>The WiredTiger block compressor a collection is created with.</summary>
    public enum MongoBlockCompressor
    {
        /// <summary>No storage engine option: the server default applies.</summary>
        ServerDefault = 0,
        /// <summary>The <c>snappy</c> block compressor.</summary>
        Snappy = 1,
        /// <summary>The <c>zlib</c> block compressor.</summary>
        Zlib = 2,
        /// <summary>The <c>zstd</c> block compressor (better ratio than snappy, lossless).</summary>
        Zstd = 3
    }
}
