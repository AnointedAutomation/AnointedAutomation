// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Freestanding.Audit
{
    /// <summary>
    /// One ELF program header.
    /// </summary>
    public sealed class ElfProgramHeader
    {
        /// <summary>
        /// Creates a program header record.
        /// </summary>
        /// <param name="type">The segment type.</param>
        /// <param name="flags">The segment flags.</param>
        /// <param name="offset">The file offset.</param>
        /// <param name="virtualAddress">The virtual address.</param>
        /// <param name="fileSize">The file size in bytes.</param>
        /// <param name="memorySize">The memory size in bytes.</param>
        public ElfProgramHeader(uint type, uint flags, ulong offset, ulong virtualAddress, ulong fileSize, ulong memorySize)
        {
            Type = type;
            Flags = flags;
            Offset = offset;
            VirtualAddress = virtualAddress;
            FileSize = fileSize;
            MemorySize = memorySize;
        }

        /// <summary>The file size in bytes.</summary>
        public ulong FileSize { get; }

        /// <summary>The segment flags.</summary>
        public uint Flags { get; }

        /// <summary>The memory size in bytes.</summary>
        public ulong MemorySize { get; }

        /// <summary>The file offset.</summary>
        public ulong Offset { get; }

        /// <summary>The segment type.</summary>
        public uint Type { get; }

        /// <summary>The virtual address.</summary>
        public ulong VirtualAddress { get; }
    }
}
