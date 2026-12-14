// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Optimization.Logging;
using AnointedAutomation.SEO.Audit;
using Xunit;

namespace AnointedAutomation.SEO.Tests
{
    /// <summary>
    /// Proves that a malformed file the audit reads is logged at Warning with the exception, as well as reported as a
    /// finding, so the failure is recorded where it happened.
    /// </summary>
    public class FailureLoggingTests
    {
        [Fact]
        public void InvalidLlmsJson_IsLoggedAtWarning_AndReportedAsAFinding()
        {
            SeoReport report = new SeoReport();
            using LogStoreCapture capture = LogStoreCapture.Start();

            AgentFileChecks.CheckLlmsJson("{ not json", "/llms.json", report);

            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "llms.json.invalid", StringComparison.Ordinal));
            Assert.True(capture.Contains(MessageType.Warning, "The llms.json at /llms.json is not valid JSON"));
            Assert.Contains("Json", capture.OfLevel(MessageType.Warning)[0].ExceptionType, StringComparison.Ordinal);
        }
    }
}
