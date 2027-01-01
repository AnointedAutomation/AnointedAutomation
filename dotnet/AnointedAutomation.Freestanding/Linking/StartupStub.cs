// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Immutable;
using AnointedAutomation.Freestanding.CodeGen;

namespace AnointedAutomation.Freestanding.Linking
{
    /// <summary>
    /// A startup blob placed in the .boot section before the generated code.
    /// </summary>
    public sealed class StartupStub
    {
        /// <summary>
        /// Creates a startup stub.
        /// </summary>
        /// <param name="name">The stub name used for provenance.</param>
        /// <param name="bytes">The raw bytes of the stub.</param>
        /// <param name="symbols">Symbols defined by the stub.</param>
        /// <param name="callFixups">Call fixups inside the stub bytes.</param>
        public StartupStub(string name, byte[] bytes, ImmutableArray<StartupSymbol> symbols, ImmutableArray<CallFixup> callFixups)
        {
            if (name == null)
            {
                throw new ArgumentNullException("name");
            }

            if (bytes == null)
            {
                throw new ArgumentNullException("bytes");
            }

            this.Name = name;
            this.Bytes = bytes;
            this.Symbols = symbols.IsDefault ? ImmutableArray<StartupSymbol>.Empty : symbols;
            this.CallFixups = callFixups.IsDefault ? ImmutableArray<CallFixup>.Empty : callFixups;
        }

        /// <summary>The stub name used for provenance.</summary>
        public string Name { get; }

        /// <summary>The raw bytes of the stub.</summary>
        public byte[] Bytes { get; }

        /// <summary>Symbols defined by the stub.</summary>
        public ImmutableArray<StartupSymbol> Symbols { get; }

        /// <summary>Call fixups inside the stub bytes.</summary>
        public ImmutableArray<CallFixup> CallFixups { get; }
    }

    /// <summary>
    /// A symbol defined by a startup stub.
    /// </summary>
    public sealed class StartupSymbol
    {
        /// <summary>
        /// Creates a startup symbol.
        /// </summary>
        /// <param name="name">The symbol name.</param>
        /// <param name="offset">The byte offset within the stub.</param>
        public StartupSymbol(string name, int offset)
        {
            if (name == null)
            {
                throw new ArgumentNullException("name");
            }

            if (offset < 0)
            {
                throw new ArgumentOutOfRangeException("offset", offset, "Offset must not be negative.");
            }

            this.Name = name;
            this.Offset = offset;
        }

        /// <summary>The symbol name.</summary>
        public string Name { get; }

        /// <summary>The byte offset within the stub.</summary>
        public int Offset { get; }
    }
}
