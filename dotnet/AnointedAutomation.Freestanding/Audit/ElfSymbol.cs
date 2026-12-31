// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Freestanding.Audit
{
    /// <summary>
    /// One ELF symbol table entry.
    /// </summary>
    public sealed class ElfSymbol
    {
        /// <summary>
        /// Creates a symbol record.
        /// </summary>
        /// <param name="name">The symbol name.</param>
        /// <param name="value">The symbol value.</param>
        /// <param name="size">The symbol size in bytes.</param>
        /// <param name="sectionIndex">The section index.</param>
        /// <param name="binding">The symbol binding.</param>
        /// <param name="type">The symbol type.</param>
        /// <exception cref="ArgumentNullException">Thrown when name is null.</exception>
        public ElfSymbol(string name, ulong value, ulong size, ushort sectionIndex, byte binding, byte type)
        {
            if (name == null)
            {
                throw new ArgumentNullException(nameof(name));
            }

            Name = name;
            Value = value;
            Size = size;
            SectionIndex = sectionIndex;
            Binding = binding;
            Type = type;
        }

        /// <summary>The symbol binding.</summary>
        public byte Binding { get; }

        /// <summary>The symbol name.</summary>
        public string Name { get; }

        /// <summary>The section index.</summary>
        public ushort SectionIndex { get; }

        /// <summary>The symbol size in bytes.</summary>
        public ulong Size { get; }

        /// <summary>The symbol type.</summary>
        public byte Type { get; }

        /// <summary>The symbol value.</summary>
        public ulong Value { get; }
    }
}
