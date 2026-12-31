// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Xunit;

namespace AnointedAutomation.PackageScan.Tests
{
    /// <summary>Unit tests for <see cref="ScanFinding"/> validation and the evidence length boundary.</summary>
    public class ScanFindingTests
    {
        /// <summary>Proves that evidence of exactly 200 characters is accepted and 201 is rejected.</summary>
        [Fact]
        public void Constructor_EvidenceBoundary_Validates()
        {
            string atLimit = new string('a', ScanFinding.MaxEvidenceLength);
            ScanFinding finding = new ScanFinding(
                "npm-env", FindingKind.Threat, FindingPhase.Runtime, "collector", "index.js", "line 1", atLimit, "Reads environment variables.");
            Assert.Equal(ScanFinding.MaxEvidenceLength, finding.Evidence.Length);

            string overLimit = new string('a', ScanFinding.MaxEvidenceLength + 1);
            ArgumentException error = Assert.Throws<ArgumentException>(
                () => new ScanFinding(
                    "npm-env", FindingKind.Threat, FindingPhase.Runtime, "collector", "index.js", "line 1", overLimit, "Reads environment variables."));
            Assert.Equal("evidence", error.ParamName);
        }

        /// <summary>Proves that a finding keeps every value it was given.</summary>
        [Fact]
        public void Constructor_ValidArguments_KeepsValues()
        {
            ScanFinding finding = new ScanFinding(
                "npm-env", FindingKind.Threat, FindingPhase.Runtime, "collector", "index.js", "line 12", "process.env", "Reads environment variables.");

            Assert.Equal("npm-env", finding.RuleId);
            Assert.Equal(FindingKind.Threat, finding.Kind);
            Assert.Equal(FindingPhase.Runtime, finding.Phase);
            Assert.Equal("collector", finding.PackageName);
            Assert.Equal("index.js", finding.FilePath);
            Assert.Equal("line 12", finding.Location);
            Assert.Equal("process.env", finding.Evidence);
            Assert.Equal("Reads environment variables.", finding.Message);
        }

        /// <summary>Proves that the overload without evidence stores an empty snippet.</summary>
        [Fact]
        public void Constructor_WithoutEvidence_StoresEmpty()
        {
            ScanFinding finding = new ScanFinding(
                "npm-env", FindingKind.Capability, FindingPhase.Runtime, "collector", "index.js", "line 1", "Makes a network call.");

            Assert.Equal(string.Empty, finding.Evidence);
        }
    }
}
