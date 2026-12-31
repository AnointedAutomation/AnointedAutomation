// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Immutable;
using AnointedAutomation.Freestanding.Linking;

namespace AnointedAutomation.Freestanding
{
    /// <summary>
    /// Input for a freestanding build.
    /// </summary>
    public sealed class FreestandingBuildRequest
    {
        /// <summary>
        /// Creates a build request.
        /// </summary>
        public FreestandingBuildRequest(ImmutableArray<string> sourceFiles, ImmutableArray<string> references, ImmutableArray<FreestandingObject> objects, ImmutableArray<string> allowedExterns, ulong imageBase, string entrySymbol, string outputDirectory, string outputName, string defineConstants)
        {
            this.SourceFiles = sourceFiles.IsDefault ? ImmutableArray<string>.Empty : sourceFiles;
            this.References = references.IsDefault ? ImmutableArray<string>.Empty : references;
            this.Objects = objects.IsDefault ? ImmutableArray<FreestandingObject>.Empty : objects;
            this.AllowedExterns = allowedExterns.IsDefault ? ImmutableArray<string>.Empty : allowedExterns;
            this.ImageBase = imageBase;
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

            if (outputName == null)
            {
                throw new ArgumentNullException("outputName");
            }

            this.EntrySymbol = entrySymbol;
            this.OutputDirectory = outputDirectory;
            this.OutputName = outputName;
            if (defineConstants == null)
            {
                throw new ArgumentNullException("defineConstants");
            }

            this.DefineConstants = defineConstants;
        }

        /// <summary>The source files to compile.</summary>
        public ImmutableArray<string> SourceFiles { get; }
        /// <summary>Metadata references.</summary>
        public ImmutableArray<string> References { get; }
        /// <summary>External objects.</summary>
        public ImmutableArray<FreestandingObject> Objects { get; }
        /// <summary>Allowed extern symbols.</summary>
        public ImmutableArray<string> AllowedExterns { get; }
        /// <summary>The image base address.</summary>
        public ulong ImageBase { get; }
        /// <summary>The entry symbol.</summary>
        public string EntrySymbol { get; }
        /// <summary>The output directory.</summary>
        public string OutputDirectory { get; }
        /// <summary>The output name.</summary>
        public string OutputName { get; }
        /// <summary>Define constants.</summary>
        public string DefineConstants { get; }
    }
}
