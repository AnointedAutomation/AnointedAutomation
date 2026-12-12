// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit;
using AnointedAutomation.A11yAudit.Axe;
using AnointedAutomation.Optimization.Logging;
using Xunit;

namespace AnointedAutomation.A11yAudit.Tests
{
    /// <summary>
    /// Covers #854: the axe-core JSON import. The kit reads axe's JSON and never ships axe-core, so a pipeline can merge
    /// the rendered-only checks from the user's own browser run into the same report.
    /// </summary>
    public class AxeImportTests
    {
        /// <summary>The smallest axe report the importer understands: one violation with one node.</summary>
        private const string Report =
            "{\"violations\":[{\"id\":\"color-contrast\",\"impact\":\"serious\",\"help\":\"Elements must meet minimum color contrast ratio thresholds\","
            + "\"helpUrl\":\"https://dequeuniversity.com/rules/axe/4.10/color-contrast\","
            + "\"nodes\":[{\"html\":\"<p class=\\\"muted\\\">Grey text</p>\",\"target\":[\"p.muted\"],\"failureSummary\":\"Fix any of the following:\\n  Contrast 2.1\",\"line\":12,\"column\":3}]}]}";

        /// <summary>Proves a violation node becomes a finding with the axe id, impact, element and source.</summary>
        [Fact]
        public void Import_ReadsOneViolationNode()
        {
            IReadOnlyList<A11yFinding> findings = AxeReportImporter.Import(Report, "https://example.com/");

            A11yFinding finding = Assert.Single(findings);
            Assert.Equal("color-contrast", finding.RuleId);
            Assert.Equal(A11yImpact.Serious, finding.impact);
            Assert.Equal(A11yStatus.Failed, finding.status);
            Assert.Equal(A11ySource.Axe, finding.source);
            Assert.Equal("https://example.com/", finding.PageUrl);
            Assert.Equal("p.muted", finding.Path);
            Assert.Equal(12, finding.line);
            Assert.Equal(3, finding.column);
            Assert.Contains("Fix any of the following", finding.Message);
        }

        /// <summary>Proves a rule both stacks report on the same element becomes one finding with source Both, so a report lists it once.</summary>
        [Fact]
        public void Merge_OneProblemFromBothStacks_BecomesBoth()
        {
            A11yFinding native = new A11yFinding(
                "img-alt", A11yStatus.Failed, A11yImpact.Critical, "https://example.com/", "img", "<img src=\"x.png\">", "No alt text.", 4, 1, A11ySource.Native);
            A11yFinding axe = new A11yFinding(
                "img-alt", A11yStatus.Failed, A11yImpact.Critical, "https://example.com/", "img", "<img src=\"x.png\">", "No alt text.", 4, 1, A11ySource.Axe);

            IReadOnlyList<A11yFinding> merged = AxeReportImporter.Merge(new[] { native }, new[] { axe });

            A11yFinding finding = Assert.Single(merged);
            Assert.Equal(A11ySource.Both, finding.source);
        }

        /// <summary>Proves an axe finding on an element no native rule reported is kept, so the import adds coverage.</summary>
        [Fact]
        public void Merge_KeepsTheAxeOnlyFinding()
        {
            IReadOnlyList<A11yFinding> merged = AxeReportImporter.Merge(
                Array.Empty<A11yFinding>(),
                AxeReportImporter.Import(Report, "https://example.com/"));

            Assert.Single(merged);
            Assert.Equal(A11ySource.Axe, merged[0].source);
        }

        /// <summary>Proves JSON that is not an axe report is refused with a clear message, instead of reading as a clean audit.</summary>
        [Fact]
        public void Import_JsonWithoutViolations_Throws()
        {
            ArgumentException exception = Assert.Throws<ArgumentException>(() => AxeReportImporter.Import("{\"passes\":[]}", "https://example.com/"));

            Assert.Contains("violations", exception.Message);
        }

        /// <summary>Proves blank text is refused before any parse, so a missing file cannot look like a passing import.</summary>
        [Fact]
        public void Import_BlankText_Throws()
        {
            Assert.Throws<ArgumentException>(() => AxeReportImporter.Import("   ", "https://example.com/"));
        }

        /// <summary>Proves invalid JSON reaches the log at Warning before the import rethrows, so no catch hides the failure.</summary>
        [Fact]
        public void Import_InvalidJson_LogsAWarningBeforeItThrows()
        {
            List<LogMessage> seen = new List<LogMessage>();
            LogMessage.LogAddedEventHandler handler = (sender, e) =>
            {
                lock (seen)
                {
                    seen.Add(e.Log);
                }
            };
            LogMessage.LogAdded += handler;
            try
            {
                Assert.Throws<ArgumentException>(() => AxeReportImporter.Import("{ not json", "https://example.com/"));
            }
            finally
            {
                LogMessage.LogAdded -= handler;
            }

            LogMessage warning = Assert.Single(seen, log => log.messageType == MessageType.Warning
                && log.Message != null
                && log.Message.Contains("AxeReportImporter.Import", StringComparison.Ordinal));
            Assert.NotNull(warning.Message);
        }
    }
}
