// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Freestanding.Audit
{
    /// <summary>
    /// The parts of an ELF image needed by the auditor.
    /// </summary>
    public sealed class ElfImage
    {
        /// <summary>
        /// Creates an ELF image view.
        /// </summary>
        /// <param name="bytes">The full ELF file bytes.</param>
        /// <param name="entryPoint">The entry point virtual address.</param>
        /// <param name="programHeaders">The program headers.</param>
        /// <param name="sections">The sections.</param>
        /// <param name="symbols">The symbols.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ElfImage(byte[] bytes, ulong entryPoint, IReadOnlyList<ElfProgramHeader> programHeaders, IReadOnlyList<ElfSection> sections, IReadOnlyList<ElfSymbol> symbols)
        {
            if (bytes == null)
            {
                throw new ArgumentNullException(nameof(bytes));
            }

            if (programHeaders == null)
            {
                throw new ArgumentNullException(nameof(programHeaders));
            }

            if (sections == null)
            {
                throw new ArgumentNullException(nameof(sections));
            }

            if (symbols == null)
            {
                throw new ArgumentNullException(nameof(symbols));
            }

            Bytes = bytes;
            EntryPoint = entryPoint;
            ProgramHeaders = programHeaders;
            Sections = sections;
            Symbols = symbols;
        }

        /// <summary>The full ELF file bytes.</summary>
        public byte[] Bytes { get; }

        /// <summary>The entry point virtual address.</summary>
        public ulong EntryPoint { get; }

        /// <summary>The program headers.</summary>
        public IReadOnlyList<ElfProgramHeader> ProgramHeaders { get; }

        /// <summary>The sections.</summary>
        public IReadOnlyList<ElfSection> Sections { get; }

        /// <summary>The symbols.</summary>
        public IReadOnlyList<ElfSymbol> Symbols { get; }
    }
}
