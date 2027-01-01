// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Immutable;

namespace AnointedAutomation.Freestanding.Linking
{
    /// <summary>
    /// Output of the freestanding linker.
    /// </summary>
    public sealed class LinkResult
    {
        /// <summary>
        /// Creates a link result.
        /// </summary>
        /// <param name="diagnostics">Diagnostics produced by the linker.</param>
        /// <param name="symbols">Resolved symbols.</param>
        /// <param name="elfPath">The output ELF path.</param>
        /// <param name="binPath">The output flat image path.</param>
        /// <param name="mapPath">The output map path.</param>
        /// <param name="symbolsJsonPath">The output symbols JSON path.</param>
        public LinkResult(ImmutableArray<LinkDiagnostic> diagnostics, ImmutableArray<LinkSymbol> symbols, string elfPath, string binPath, string mapPath, string symbolsJsonPath)
        {
            if (elfPath == null)
            {
                throw new ArgumentNullException("elfPath");
            }

            if (binPath == null)
            {
                throw new ArgumentNullException("binPath");
            }

            if (mapPath == null)
            {
                throw new ArgumentNullException("mapPath");
            }

            if (symbolsJsonPath == null)
            {
                throw new ArgumentNullException("symbolsJsonPath");
            }

            this.Diagnostics = diagnostics.IsDefault ? ImmutableArray<LinkDiagnostic>.Empty : diagnostics;
            this.Symbols = symbols.IsDefault ? ImmutableArray<LinkSymbol>.Empty : symbols;
            this.ElfPath = elfPath;
            this.BinPath = binPath;
            this.MapPath = mapPath;
            this.SymbolsJsonPath = symbolsJsonPath;
        }

        /// <summary>Diagnostics produced by the linker.</summary>
        public ImmutableArray<LinkDiagnostic> Diagnostics { get; }

        /// <summary>Resolved symbols.</summary>
        public ImmutableArray<LinkSymbol> Symbols { get; }

        /// <summary>The output ELF path.</summary>
        public string ElfPath { get; }

        /// <summary>The output flat image path.</summary>
        public string BinPath { get; }

        /// <summary>The output map path.</summary>
        public string MapPath { get; }

        /// <summary>The output symbols JSON path.</summary>
        public string SymbolsJsonPath { get; }

        /// <summary>True when linking succeeded without errors.</summary>
        public bool Succeeded
        {
            get
            {
                for (int i = 0; i < this.Diagnostics.Length; i++)
                {
                    if (string.Equals(this.Diagnostics[i].Severity, "error", StringComparison.Ordinal))
                    {
                        return false;
                    }
                }

                return true;
            }
        }
    }

    /// <summary>
    /// A linker diagnostic.
    /// </summary>
    public sealed class LinkDiagnostic
    {
        /// <summary>
        /// Creates a linker diagnostic.
        /// </summary>
        /// <param name="file">The source file, or null.</param>
        /// <param name="line">The 1-based line number.</param>
        /// <param name="column">The 1-based column number.</param>
        /// <param name="id">The diagnostic id.</param>
        /// <param name="message">The diagnostic message.</param>
        public LinkDiagnostic(string file, int line, int column, string id, string message)
        {
            this.File = file;
            this.Line = line;
            this.Column = column;
            this.Id = id ?? throw new ArgumentNullException("id");
            this.Message = message ?? throw new ArgumentNullException("message");
            this.Severity = "error";
        }

        /// <summary>The source file, or null.</summary>
        public string File { get; }

        /// <summary>The 1-based line number.</summary>
        public int Line { get; }

        /// <summary>The 1-based column number.</summary>
        public int Column { get; }

        /// <summary>The diagnostic id.</summary>
        public string Id { get; }

        /// <summary>The diagnostic message.</summary>
        public string Message { get; }

        /// <summary>The diagnostic severity.</summary>
        public string Severity { get; }

        /// <summary>
        /// Formats the diagnostic in MSBuild canonical form.
        /// </summary>
        /// <returns>The formatted diagnostic line.</returns>
        public string ToCanonical()
        {
            if (this.File == null || string.Equals(this.File, string.Empty, StringComparison.Ordinal))
            {
                return "error " + this.Id + ": " + this.Message;
            }

            return this.File + "(" + this.Line.ToString() + "," + this.Column.ToString() + "): error " + this.Id + ": " + this.Message;
        }
    }

    /// <summary>
    /// A resolved symbol in the linked image.
    /// </summary>
    public sealed class LinkSymbol
    {
        /// <summary>
        /// Creates a resolved symbol.
        /// </summary>
        /// <param name="name">The symbol name.</param>
        /// <param name="address">The final virtual address.</param>
        /// <param name="size">The symbol size in bytes.</param>
        /// <param name="section">The section name.</param>
        /// <param name="provenance">The symbol provenance.</param>
        public LinkSymbol(string name, ulong address, ulong size, string section, string provenance)
        {
            this.Name = name ?? throw new ArgumentNullException("name");
            this.Address = address;
            this.Size = size;
            this.Section = section ?? throw new ArgumentNullException("section");
            this.Provenance = provenance ?? throw new ArgumentNullException("provenance");
        }

        /// <summary>The symbol name.</summary>
        public string Name { get; }

        /// <summary>The final virtual address.</summary>
        public ulong Address { get; }

        /// <summary>The symbol size in bytes.</summary>
        public ulong Size { get; }

        /// <summary>The section name.</summary>
        public string Section { get; }

        /// <summary>The symbol provenance.</summary>
        public string Provenance { get; }
    }
}
