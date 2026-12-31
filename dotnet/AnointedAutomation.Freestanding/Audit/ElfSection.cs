// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Freestanding.Audit
{
    /// <summary>
    /// One ELF section relevant to the audit.
    /// </summary>
    public sealed class ElfSection
    {
        /// <summary>
        /// Creates a section record.
        /// </summary>
        /// <param name="name">The section name.</param>
        /// <param name="type">The ELF section type.</param>
        /// <param name="address">The virtual address.</param>
        /// <param name="offset">The file offset.</param>
        /// <param name="size">The section size in bytes.</param>
        /// <param name="flags">The section flags.</param>
        /// <exception cref="ArgumentNullException">Thrown when name is null.</exception>
        public ElfSection(string name, uint type, ulong address, ulong offset, ulong size, ulong flags)
        {
            if (name == null)
            {
                throw new ArgumentNullException(nameof(name));
            }

            Name = name;
            Type = type;
            Address = address;
            Offset = offset;
            Size = size;
            Flags = flags;
        }

        /// <summary>The virtual address.</summary>
        public ulong Address { get; }

        /// <summary>The section flags.</summary>
        public ulong Flags { get; }

        /// <summary>The section name.</summary>
        public string Name { get; }

        /// <summary>The file offset.</summary>
        public ulong Offset { get; }

        /// <summary>The section size in bytes.</summary>
        public ulong Size { get; }

        /// <summary>The ELF section type.</summary>
        public uint Type { get; }
    }
}
