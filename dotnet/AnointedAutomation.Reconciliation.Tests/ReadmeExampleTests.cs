// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using AnointedAutomation.Reconciliation;
using Xunit;

namespace AnointedAutomation.Reconciliation.Tests
{
    /// <summary>
    /// Proves the README quick start runs as written and the README carries the faith line as its second line, so
    /// a reader who pastes the block gets the output the comments promise.
    /// </summary>
    public sealed class ReadmeExampleTests
    {
        private const string FaithLine = "Jesus is King ✝️";

        /// <summary>
        /// Runs the README quick start as written and checks the four lines its comments promise: one match, the
        /// left id, the difference of 0.01 and the matched left total of 120.50.
        /// </summary>
        [Fact]
        public void ReadmeExample_Compiles_AndRuns()
        {
            // Keep in step with README.md "Quick start".
            Dictionary<string, string> invoice = new Dictionary<string, string>(StringComparer.Ordinal);
            invoice.Add("invoice", "INV-1001");

            ReconRecord left = new ReconRecord("L1", invoice, "USD", 120.50m);
            ReconRecord right = new ReconRecord("R1", invoice, "USD", 120.51m);

            ReconciliationOptions options = new ReconciliationOptions(new string[] { "invoice" }, 0.01m);
            ReconciliationResult result = Reconciler.Reconcile(
                new ReconRecord[] { left },
                new ReconRecord[] { right },
                options);

            MatchedPair matched = Assert.Single(result.Matched);
            Assert.Equal("L1", matched.LeftId);
            Assert.Equal(0.01m, matched.Difference);
            Assert.Single(result.Totals);
            Assert.Equal(120.50m, result.Totals[0].MatchedLeft);
        }

        /// <summary>
        /// Proves the statements the test runs are the statements the README prints, so the quick start cannot
        /// drift away from the code that proves it works.
        /// </summary>
        [Fact]
        public void Readme_QuickStartIsTheTestedExample()
        {
            string readme = File.ReadAllText(Path.Combine(RepositoryRoot(), "dotnet", "AnointedAutomation.Reconciliation", "README.md"));

            Assert.Contains("ReconRecord left = new ReconRecord(\"L1\", invoice, \"USD\", 120.50m);", readme, StringComparison.Ordinal);
            Assert.Contains("ReconRecord right = new ReconRecord(\"R1\", invoice, \"USD\", 120.51m);", readme, StringComparison.Ordinal);
            Assert.Contains("ReconciliationOptions options = new ReconciliationOptions(new string[] { \"invoice\" }, 0.01m);", readme, StringComparison.Ordinal);
            Assert.Contains("Console.WriteLine(result.Matched.Count);         // 1", readme, StringComparison.Ordinal);
            Assert.Contains("Console.WriteLine(result.Matched[0].LeftId);      // L1", readme, StringComparison.Ordinal);
            Assert.Contains("Console.WriteLine(result.Matched[0].Difference);  // 0.01", readme, StringComparison.Ordinal);
            Assert.Contains("Console.WriteLine(result.Totals[0].MatchedLeft);  // 120.50", readme, StringComparison.Ordinal);
            Assert.Contains("dotnet add package AnointedAutomation.Reconciliation", readme, StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves the README carries the faith line right under its title, as every README in the repository does.
        /// </summary>
        [Fact]
        public void Readme_SecondLineIsJesusIsKing()
        {
            string readme = File.ReadAllText(Path.Combine(RepositoryRoot(), "dotnet", "AnointedAutomation.Reconciliation", "README.md"));
            string[] lines = readme.Split('\n');

            Assert.StartsWith("# ", lines[0]);
            Assert.True(lines.Length > 2);
            Assert.Equal(FaithLine, lines[2].TrimEnd('\r'));
        }

        /// <summary>
        /// Walks up from the test binary until the repository root, recognised by its llms.json, is found.
        /// </summary>
        /// <returns>The full path of the repository root.</returns>
        private static string RepositoryRoot()
        {
            string path = AppContext.BaseDirectory;
            while (!File.Exists(Path.Combine(path, "llms.json")))
            {
                DirectoryInfo? parent = Directory.GetParent(path);
                if (parent == null)
                {
                    throw new InvalidOperationException(
                        "No llms.json above " + AppContext.BaseDirectory + ", so the repository root was not found.");
                }

                path = parent.FullName;
            }

            return path;
        }
    }
}
