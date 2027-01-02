// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;
using AnointedAutomation.Analyzers;

namespace AnointedAutomation.Analyzers.Cli.Tests
{
    /// <summary>
    /// Covers the exemption integration: the diff set feeds the shared exemption predicate, so generated
    /// files and data-only files are not measured.
    /// </summary>
    public class GateExemptionTests
    {
        /// <summary>
        /// Parses a source with the latest language version, so record and newer syntax are visible.
        /// </summary>
        /// <param name="source">The source text.</param>
        /// <param name="path">The file path to parse.</param>
        /// <returns>The tree.</returns>
        private static SyntaxTree Parse(string source, string path)
        {
            CSharpParseOptions options = new CSharpParseOptions { LanguageVersion = LanguageVersion.Latest };
            return CSharpSyntaxTree.ParseText(source, options, path);
        }

        /// <summary>
        /// Proves only the logic-bearing file of the diff is measured, because the data-only record and the
        /// generated file are exempt.
        /// </summary>
        [Fact]
        public void DiffSet_Exemption_MeasuresOnlyLogicBearingFiles()
        {
            string gitOutput = "src/Data.cs\nsrc/Widget.g.cs\nsrc/Logic.cs";
            IReadOnlyList<string> changed = DiffSet.Compute("base", _ => gitOutput);
            Assert.Equal(3, changed.Count);
            Assert.Equal("src/Data.cs", changed[0]);
            Assert.Equal("src/Logic.cs", changed[1]);
            Assert.Equal("src/Widget.g.cs", changed[2]);

            Dictionary<string, string> sources = new Dictionary<string, string>
            {
                ["src/Data.cs"] = "namespace N;\npublic record Data(int X);\n",
                ["src/Widget.g.cs"] = "namespace N;\npublic class Widget { }\n",
                ["src/Logic.cs"] = "namespace N;\npublic class Logic { public void Go() { } }\n"
            };

            List<string> measured = new List<string>();
            foreach (string file in changed)
            {
                SyntaxTree tree = Parse(sources[file], file);
                if (!CodeExemptions.IsExempt(tree))
                {
                    measured.Add(file);
                }
            }

            Assert.Equal(1, measured.Count);
            Assert.Equal("src/Logic.cs", measured[0]);
        }
    }
}
