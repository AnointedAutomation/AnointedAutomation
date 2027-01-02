// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Ownership.Analyzers
{
    /// <summary>
    /// The analyzer options provider used by <see cref="OwnershipValidation"/>: global options always set the strict
    /// build property to true, and every syntax tree and additional file has no options.
    /// </summary>
    internal sealed class StrictGlobalOptionsProvider : AnalyzerConfigOptionsProvider
    {
        private static readonly EmptyOptions Empty = new EmptyOptions();
        private static readonly StrictGlobalOptions Global = new StrictGlobalOptions();

        /// <summary>
        /// The global options with strict mode set to true.
        /// </summary>
        public override AnalyzerConfigOptions GlobalOptions => Global;

        /// <summary>
        /// Returns empty options for an additional text file.
        /// </summary>
        /// <param name="textFile">The additional text file.</param>
        /// <returns>Empty options.</returns>
        public override AnalyzerConfigOptions GetOptions(AdditionalText textFile)
        {
            return Empty;
        }

        /// <summary>
        /// Returns empty options for a syntax tree.
        /// </summary>
        /// <param name="tree">The syntax tree.</param>
        /// <returns>Empty options.</returns>
        public override AnalyzerConfigOptions GetOptions(SyntaxTree tree)
        {
            return Empty;
        }

        private sealed class EmptyOptions : AnalyzerConfigOptions
        {
            public override bool TryGetValue(string key, out string value)
            {
                value = null!;
                return false;
            }
        }

        private sealed class StrictGlobalOptions : AnalyzerConfigOptions
        {
            public override bool TryGetValue(string key, out string value)
            {
                if (string.Equals(key, OwnershipAnalyzer.StrictPropertyKey, StringComparison.Ordinal))
                {
                    value = "true";
                    return true;
                }

                value = null!;
                return false;
            }
        }
    }
}
