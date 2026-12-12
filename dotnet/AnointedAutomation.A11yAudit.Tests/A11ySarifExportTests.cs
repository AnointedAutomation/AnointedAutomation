// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json;
using AnointedAutomation.A11yAudit;
using AnointedAutomation.A11yAudit.Report;
using Xunit;

namespace AnointedAutomation.A11yAudit.Tests
{
    /// <summary>Covers #856: the SARIF 2.1.0 document the CI gate writes, which code scanning reads.</summary>
    public class A11ySarifExportTests
    {
        /// <summary>Proves the document is SARIF 2.1.0 with one described rule per rule given, and a result that names the page URL.</summary>
        [Fact]
        public void ToSarif_HasVersionSchemaRulesAndResults()
        {
            List<A11yRule> rules = new List<A11yRule>();
            IReadOnlyList<A11yRule> registry = RuleRegistry.AllRules();
            for (int i = 0; i < registry.Count; i++)
            {
                if (string.Equals(registry[i].Id, "img-alt", StringComparison.Ordinal))
                {
                    rules.Add(registry[i]);
                }
            }

            Assert.Single(rules);
            string sarif = A11ySarifExport.ToSarif(BuildSite(), rules);

            using (JsonDocument document = JsonDocument.Parse(sarif))
            {
                JsonElement root = document.RootElement;
                Assert.Equal("https://json.schemastore.org/sarif-2.1.0.json", root.GetProperty("$schema").GetString());
                Assert.Equal("2.1.0", root.GetProperty("version").GetString());
                JsonElement run = root.GetProperty("runs")[0];
                JsonElement described = run.GetProperty("tool").GetProperty("driver").GetProperty("rules");
                Assert.Equal(rules.Count, described.GetArrayLength());
                Assert.Equal("img-alt", described[0].GetProperty("id").GetString());
                JsonElement result = run.GetProperty("results")[0];
                Assert.Equal(
                    "https://example.com/about",
                    result.GetProperty("locations")[0].GetProperty("physicalLocation").GetProperty("artifactLocation").GetProperty("uri").GetString());
                Assert.Equal("error", result.GetProperty("level").GetString());
            }
        }

        /// <summary>Proves a rule a finding names but the list does not hold is still described, so no result points at nothing.</summary>
        [Fact]
        public void ToSarif_DescribesTheRulesAFindingNamesThatTheListDoesNotHold()
        {
            string sarif = A11ySarifExport.ToSarif(BuildSite(), Array.Empty<A11yRule>());

            using (JsonDocument document = JsonDocument.Parse(sarif))
            {
                JsonElement described = document.RootElement
                    .GetProperty("runs")[0]
                    .GetProperty("tool")
                    .GetProperty("driver")
                    .GetProperty("rules");
                Assert.Equal(1, described.GetArrayLength());
                Assert.Equal("img-alt", described[0].GetProperty("id").GetString());
            }
        }

        /// <summary>Builds a run with one critical image finding on a second page.</summary>
        /// <returns>The site result.</returns>
        private static A11ySiteResult BuildSite()
        {
            A11yFinding finding = new A11yFinding(
                "img-alt",
                A11yStatus.Failed,
                A11yImpact.Critical,
                "https://example.com/about",
                "html > body > img:nth-of-type(1)",
                "<img src=\"a.png\">",
                "This image has no alt text.",
                3,
                1,
                A11ySource.Native);
            List<A11yPageResult> pages = new List<A11yPageResult>
            {
                new A11yPageResult("https://example.com/", "https://example.com/", 200, "text/html", 10, false, null, Array.Empty<A11yFinding>()),
                new A11yPageResult("https://example.com/about", "https://example.com/about", 200, "text/html", 10, false, null, new[] { finding })
            };

            return new A11ySiteResult("https://example.com/", pages, Array.Empty<A11yFinding>(), 0, 0);
        }
    }
}
