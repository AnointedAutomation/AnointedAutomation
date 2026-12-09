// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Repository.Mongo
{
    /// <summary>The WiredTiger block compressor a collection is created with.</summary>
    public enum MongoBlockCompressor
    {
        /// <summary>No choice was made (the uninitialized value); <c>CreateCollectionAsync</c> rejects it. Ask for <see cref="ServerDefault"/> to get the server default.</summary>
        None = 0,
        /// <summary>No storage engine option is passed: the server default applies.</summary>
        ServerDefault = 1,
        /// <summary>The <c>snappy</c> block compressor.</summary>
        Snappy = 2,
        /// <summary>The <c>zlib</c> block compressor.</summary>
        Zlib = 3,
        /// <summary>The <c>zstd</c> block compressor (better ratio than snappy, lossless).</summary>
        Zstd = 4
    }
}
