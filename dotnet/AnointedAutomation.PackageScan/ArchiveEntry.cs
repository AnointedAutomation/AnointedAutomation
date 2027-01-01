// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.PackageScan
{
    /// <summary>One file read out of an archive: its path inside the archive and its bytes.</summary>
    internal sealed class ArchiveEntry
    {
        /// <summary>Creates one entry.</summary>
        /// <param name="path">The path the entry has inside the archive, as it was written.</param>
        /// <param name="data">The expanded bytes of the entry.</param>
        public ArchiveEntry(string path, byte[] data)
        {
            Path = path;
            Data = data;
        }

        /// <summary>The expanded bytes of the entry.</summary>
        public byte[] Data { get; }

        /// <summary>The path the entry has inside the archive.</summary>
        public string Path { get; }
    }
}
