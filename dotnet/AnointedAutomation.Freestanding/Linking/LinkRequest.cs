// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Immutable;
using AnointedAutomation.Freestanding.CodeGen;

namespace AnointedAutomation.Freestanding.Linking
{
    /// <summary>
    /// Input for the freestanding linker.
    /// </summary>
    public sealed class LinkRequest
    {
        /// <summary>
        /// Creates a link request.
        /// </summary>
        /// <param name="codeGenResult">The generated functions and data.</param>
        /// <param name="startupStub">The optional startup stub.</param>
        /// <param name="objects">The optional external object files.</param>
        /// <param name="imageBase">The image base address.</param>
        /// <param name="entrySymbol">The required entry symbol name.</param>
        /// <param name="outputDirectory">The output directory.</param>
        /// <param name="outputName">The output file name without extension.</param>
        public LinkRequest(CodeGenResult codeGenResult, StartupStub startupStub, ImmutableArray<FreestandingObject> objects, ulong imageBase, string entrySymbol, string outputDirectory, string outputName)
        {
            if (codeGenResult == null)
            {
                throw new ArgumentNullException("codeGenResult");
            }

            if (entrySymbol == null)
            {
                throw new ArgumentNullException("entrySymbol");
            }

            if (string.Equals(entrySymbol, string.Empty, StringComparison.Ordinal))
            {
                throw new ArgumentException("Entry symbol must not be empty.", "entrySymbol");
            }

            if (outputDirectory == null)
            {
                throw new ArgumentNullException("outputDirectory");
            }

            if (string.Equals(outputDirectory, string.Empty, StringComparison.Ordinal))
            {
                throw new ArgumentException("Output directory must not be empty.", "outputDirectory");
            }

            if (outputName == null)
            {
                throw new ArgumentNullException("outputName");
            }

            if (string.Equals(outputName, string.Empty, StringComparison.Ordinal))
            {
                throw new ArgumentException("Output name must not be empty.", "outputName");
            }

            this.CodeGenResult = codeGenResult;
            this.StartupStub = startupStub;
            this.Objects = objects.IsDefault ? ImmutableArray<FreestandingObject>.Empty : objects;
            this.ImageBase = imageBase;
            this.EntrySymbol = entrySymbol;
            this.OutputDirectory = outputDirectory;
            this.OutputName = outputName;
        }

        /// <summary>The generated functions and data.</summary>
        public CodeGenResult CodeGenResult { get; }

        /// <summary>The optional startup stub.</summary>
        public StartupStub StartupStub { get; }

        /// <summary>The optional external object files.</summary>
        public ImmutableArray<FreestandingObject> Objects { get; }

        /// <summary>The image base address.</summary>
        public ulong ImageBase { get; }

        /// <summary>The required entry symbol name.</summary>
        public string EntrySymbol { get; }

        /// <summary>The output directory.</summary>
        public string OutputDirectory { get; }

        /// <summary>The output file name without extension.</summary>
        public string OutputName { get; }
    }

    /// <summary>
    /// An external ELF object approved for linking.
    /// </summary>
    public sealed class FreestandingObject
    {
        /// <summary>
        /// Creates an external object input.
        /// </summary>
        /// <param name="path">The source path.</param>
        /// <param name="bytes">The object bytes.</param>
        /// <param name="allowedSymbols">The global symbols this object is allowed to define.</param>
        public FreestandingObject(string path, byte[] bytes, ImmutableArray<string> allowedSymbols)
        {
            if (path == null)
            {
                throw new ArgumentNullException("path");
            }

            if (string.Equals(path, string.Empty, StringComparison.Ordinal))
            {
                throw new ArgumentException("Path must not be empty.", "path");
            }

            if (bytes == null)
            {
                throw new ArgumentNullException("bytes");
            }

            this.Path = path;
            this.Bytes = bytes;
            this.AllowedSymbols = allowedSymbols.IsDefault ? ImmutableArray<string>.Empty : allowedSymbols;
        }

        /// <summary>The source path.</summary>
        public string Path { get; }

        /// <summary>The object bytes.</summary>
        public byte[] Bytes { get; }

        /// <summary>The global symbols this object is allowed to define.</summary>
        public ImmutableArray<string> AllowedSymbols { get; }
    }
}
