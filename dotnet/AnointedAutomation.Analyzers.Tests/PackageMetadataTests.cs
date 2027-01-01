// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>
    /// Proves the package text stays true to the code: the csproj Description and the README rule table must name
    /// exactly the rule ids the analyzers in the assembly report, so adding a rule without updating them fails here.
    /// </summary>
    public class PackageMetadataTests
    {
        private static readonly Regex RuleIdPattern = new Regex("^AA\\d{4}$", RegexOptions.CultureInvariant);

        /// <summary>
        /// Proves the csproj Description names the first and the last rule id the assembly defines.
        /// </summary>
        [Fact]
        public void CsprojDescription_RuleRangeMatchesTheDefinedRules()
        {
            List<string> ids = DefinedRuleIds();
            string csproj = ReadPackageFile("AnointedAutomation.Analyzers.csproj.txt");

            Match description = Regex.Match(csproj, "<Description>([^<]*)</Description>", RegexOptions.CultureInvariant);
            Assert.True(description.Success, "The csproj has no <Description>.");
            Match range = Regex.Match(description.Groups[1].Value, "\\((AA\\d{4}) to (AA\\d{4})\\)", RegexOptions.CultureInvariant);
            Assert.True(range.Success, "The csproj Description has no rule range such as (AA0001 to AA0007).");
            Assert.Equal(ids[0], range.Groups[1].Value);
            Assert.Equal(ids[ids.Count - 1], range.Groups[2].Value);
        }

        /// <summary>
        /// Proves every defined rule id is well formed, none is the reserved documentation range AA0008 through
        /// AA0010 (#1212), and the ids are sorted without duplicates: they need no longer be one contiguous run,
        /// because later batches add ids that earlier batches reserve for other tools (AA0020, for example, is the
        /// SolutionChecks duplicate-declaration check in another assembly).
        /// </summary>
        [Fact]
        public void DefinedRuleIds_OnlySkipReservedDocumentationIds()
        {
            List<string> ids = DefinedRuleIds();

            Assert.NotEmpty(ids);
            Assert.All(ids, id => Assert.Matches(RuleIdPattern, id));
            Assert.DoesNotContain("AA0008", ids);
            Assert.DoesNotContain("AA0009", ids);
            Assert.DoesNotContain("AA0010", ids);

            for (int i = 1; i < ids.Count; i++)
            {
                Assert.True(string.Compare(ids[i - 1], ids[i], StringComparison.Ordinal) < 0, "Rule ids must be sorted and unique.");
            }
        }

        /// <summary>
        /// Proves the README rule table lists exactly the rule ids the assembly defines.
        /// </summary>
        [Fact]
        public void ReadmeRuleTable_ListsExactlyTheDefinedRules()
        {
            List<string> ids = DefinedRuleIds();
            string readme = ReadPackageFile("README.md");

            List<string> listed = Regex.Matches(readme, "^\\| (AA\\d{4}) \\|", RegexOptions.Multiline | RegexOptions.CultureInvariant)
                .Cast<Match>()
                .Select(m => m.Groups[1].Value)
                .ToList();
            listed.Sort(StringComparer.Ordinal);

            Assert.Equal(ids, listed);
        }

        /// <summary>
        /// Proves the README severity setting range ends at the last rule id the assembly defines.
        /// </summary>
        [Fact]
        public void ReadmeSeverityRow_RangeEndsAtTheLastDefinedRule()
        {
            List<string> ids = DefinedRuleIds();
            string readme = ReadPackageFile("README.md");

            Match row = Regex.Match(readme, "dotnet_diagnostic\\.(AA\\d{4})\\.severity` … `(AA\\d{4})\\.severity", RegexOptions.CultureInvariant);
            Assert.True(row.Success, "The README has no dotnet_diagnostic severity range row.");
            Assert.Equal(ids[0], row.Groups[1].Value);
            Assert.Equal(ids[ids.Count - 1], row.Groups[2].Value);
        }

        /// <summary>
        /// Gets the sorted rule ids the analyzers in the assembly define (the shared AA9000 option error is not a
        /// rule and is left out).
        /// </summary>
        /// <returns>The sorted rule ids.</returns>
        private static List<string> DefinedRuleIds()
        {
            List<string> ids = new List<string>();
            IEnumerable<Type> analyzerTypes = typeof(DiagnosticIds).Assembly.GetTypes()
                .Where(t => !t.IsAbstract && typeof(DiagnosticAnalyzer).IsAssignableFrom(t));
            foreach (Type analyzerType in analyzerTypes)
            {
                object? instance = Activator.CreateInstance(analyzerType);
                Assert.NotNull(instance);
                DiagnosticAnalyzer analyzer = (DiagnosticAnalyzer)instance;
                foreach (DiagnosticDescriptor descriptor in analyzer.SupportedDiagnostics)
                {
                    if (!string.Equals(descriptor.Id, DiagnosticIds.InvalidOption, StringComparison.Ordinal) && !ids.Contains(descriptor.Id))
                    {
                        ids.Add(descriptor.Id);
                    }
                }
            }

            ids.Sort(StringComparer.Ordinal);
            return ids;
        }

        /// <summary>
        /// Reads a package file that the test project copies next to the test assembly.
        /// </summary>
        /// <param name="name">The file name.</param>
        /// <returns>The file text.</returns>
        private static string ReadPackageFile(string name)
        {
            return File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "package-metadata", name));
        }
    }
}
