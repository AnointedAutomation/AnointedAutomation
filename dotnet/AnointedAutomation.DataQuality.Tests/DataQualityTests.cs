// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
using AnointedAutomation.DataQuality;
using AnointedAutomation.Optimization.Logging;
using Xunit;

namespace AnointedAutomation.DataQuality.Tests
{
    /// <summary>
    /// Tests for the built-in normalizers and the normalization plan they run in.
    /// </summary>
    public class NormalizerTests
    {
        /// <summary>
        /// Applying the built-in normalizers twice gives the same result as applying them once (idempotent).
        /// </summary>
        [Fact]
        public void Normalize_BuiltInsTwice_SameAsOnce()
        {
            NormalizationPlan plan = new NormalizationPlan(
                new TrimNormalizer(),
                new CaseNormalizer(CaseMode.Lower),
                new WhitespaceCollapseNormalizer());

            string? once = plan.Normalize("  HeLLo   WoRLd  ");
            string? twice = plan.Normalize(plan.Normalize("  HeLLo   WoRLd  "));

            Assert.Equal("hello world", once);
            Assert.Equal(once, twice);
        }

        /// <summary>
        /// A null value stays null through every normalizer and through the plan.
        /// </summary>
        [Fact]
        public void Normalize_NullStaysNull()
        {
            NormalizationPlan plan = new NormalizationPlan(
                new TrimNormalizer(),
                new CaseNormalizer(CaseMode.Upper),
                new WhitespaceCollapseNormalizer());

            Assert.Null(plan.Normalize(null));
        }

        /// <summary>
        /// Trimming then collapsing whitespace then lower-casing normalizes mixed input to one lowercase word stream.
        /// </summary>
        [Fact]
        public void Normalize_TrimsCollapsesAndLowerCases()
        {
            NormalizationPlan plan = new NormalizationPlan(
                new TrimNormalizer(),
                new CaseNormalizer(CaseMode.Lower),
                new WhitespaceCollapseNormalizer());

            string? normalized = plan.Normalize("  Too   Much   Space  ");

            Assert.Equal("too much space", normalized);
        }
    }

    /// <summary>
    /// Tests for the field checks.
    /// </summary>
    public class FieldCheckTests
    {
        /// <summary>
        /// A required check reports an error finding for a null value.
        /// </summary>
        [Fact]
        public void Check_Required_FindsMissing()
        {
            RequiredCheck check = new RequiredCheck("name");

            QualityFinding? finding = check.Check(null);

            Assert.NotNull(finding);
            Assert.Equal("required", finding.Check);
            Assert.Equal("name", finding.Field);
            Assert.Equal("required", finding.Code);
            Assert.Equal(QualitySeverity.Error, finding.Severity);
        }

        /// <summary>
        /// A required check reports an error finding for an empty value.
        /// </summary>
        [Fact]
        public void Check_Required_FindsEmpty()
        {
            RequiredCheck check = new RequiredCheck("name");

            QualityFinding? finding = check.Check(string.Empty);

            Assert.NotNull(finding);
            Assert.Equal(QualitySeverity.Error, finding.Severity);
        }

        /// <summary>
        /// A required check passes when a value is present.
        /// </summary>
        [Fact]
        public void Check_Required_PassesWhenPresent()
        {
            RequiredCheck check = new RequiredCheck("name");

            QualityFinding? finding = check.Check("Alice");

            Assert.Null(finding);
        }

        /// <summary>
        /// A decimal range check reports an error finding for a value outside the inclusive range.
        /// </summary>
        [Fact]
        public void Check_DecimalRange_OutOfRange()
        {
            DecimalRangeCheck check = new DecimalRangeCheck("amount", 0, 100);

            QualityFinding? finding = check.Check("150");

            Assert.NotNull(finding);
            Assert.Equal("decimal-range", finding.Check);
            Assert.Equal("amount", finding.Field);
            Assert.Equal("out-of-range", finding.Code);
            Assert.Equal(QualitySeverity.Error, finding.Severity);
        }

        /// <summary>
        /// A decimal range check reports an error finding for a value that does not parse as a decimal.
        /// </summary>
        [Fact]
        public void Check_DecimalRange_NotADecimal()
        {
            DecimalRangeCheck check = new DecimalRangeCheck("amount", 0, 100);

            QualityFinding? finding = check.Check("not-a-number");

            Assert.NotNull(finding);
            Assert.Equal("not-a-decimal", finding.Code);
        }

        /// <summary>
        /// A decimal range check passes when the value is inside the inclusive range, and passes null.
        /// </summary>
        [Fact]
        public void Check_DecimalRange_PassesInRange()
        {
            DecimalRangeCheck check = new DecimalRangeCheck("amount", 0, 100);

            Assert.Null(check.Check("50"));
            Assert.Null(check.Check("0"));
            Assert.Null(check.Check("100"));
            Assert.Null(check.Check(null));
        }

        /// <summary>
        /// A regex check reports an error finding for a value that does not match the pattern.
        /// </summary>
        [Fact]
        public void Check_Regex_RejectsBadFormat()
        {
            RegexCheck check = new RegexCheck("email", @"^[^@\s]+@[^@\s]+\.[^@\s]+$");

            QualityFinding? finding = check.Check("not-an-email");

            Assert.NotNull(finding);
            Assert.Equal("regex", finding.Check);
            Assert.Equal("email", finding.Field);
            Assert.Equal("pattern-mismatch", finding.Code);
            Assert.Equal(QualitySeverity.Error, finding.Severity);
        }

        /// <summary>
        /// A regex check passes when the value matches the pattern, and passes null.
        /// </summary>
        [Fact]
        public void Check_Regex_PassesGoodFormat()
        {
            RegexCheck check = new RegexCheck("email", @"^[^@\s]+@[^@\s]+\.[^@\s]+$");

            Assert.Null(check.Check("alice@example.com"));
            Assert.Null(check.Check(null));
        }

        /// <summary>
        /// A regex check whose match times out logs a Warning and reports a check-timeout finding instead of
        /// throwing or falling back to a match.
        /// </summary>
        [Fact]
        public void Check_RegexTimeout_ReportsCheckTimeout()
        {
            string input = new string('a', 1000) + "z";
            RegexCheck check = new RegexCheck("value", @"(a+)+$", TimeSpan.FromMilliseconds(100));

            using LogStoreCapture logs = LogStoreCapture.Start();
            QualityFinding? finding = check.Check(input);

            Assert.NotNull(finding);
            Assert.Equal("check-timeout", finding.Code);
            Assert.Equal(QualitySeverity.CheckTimeout, finding.Severity);

            Assert.Contains(logs.OfLevel(MessageType.Warning),
                log => log.Message != null && log.Message.StartsWith($"Regex check on field 'value' with pattern '(a+)+$' timed out after 100 ms.", StringComparison.Ordinal));
        }
    }

    /// <summary>
    /// Tests for the data quality engine itself.
    /// </summary>
    public class DataQualityEngineTests
    {
        /// <summary>
        /// FindDuplicates groups records that share the same composite key after normalization and reports them.
        /// </summary>
        [Fact]
        public void FindDuplicates_GroupsRepeatedKeys()
        {
            DataQualityEngine engine = new DataQualityEngine(
                new NormalizationPlan(new TrimNormalizer(), new CaseNormalizer(CaseMode.Lower)),
                Array.Empty<IFieldCheck>());

            IReadOnlyDictionary<string, string?> first = new Dictionary<string, string?>
            {
                ["email"] = " Alice@Example.Com ",
                ["name"] = "Alice",
            };
            IReadOnlyDictionary<string, string?> second = new Dictionary<string, string?>
            {
                ["email"] = "alice@example.com",
                ["name"] = "Alice",
            };
            IReadOnlyDictionary<string, string?> third = new Dictionary<string, string?>
            {
                ["email"] = "bob@example.com",
                ["name"] = "Bob",
            };

            DuplicateReport report = engine.FindDuplicates(
                new List<IReadOnlyDictionary<string, string?>> { first, second, third },
                "email");

            Assert.True(report.HasDuplicates);
            Assert.Equal(1, report.DuplicateGroupCount);
            Assert.Equal(3, report.TotalRecords);
            Assert.Equal(2, report.DuplicateRecords);
            Assert.Single(report.Groups);
            Assert.Equal(2, report.Groups[0].Count);
            Assert.Equal("alice@example.com", report.Groups[0].Key["email"]);
        }

        /// <summary>
        /// The README quick-start example compiles and runs: normalization, checks and duplicate detection.
        /// </summary>
        [Fact]
        public void ReadmeExample_Compiles_AndRuns()
        {
            NormalizationPlan plan = new NormalizationPlan(
                new TrimNormalizer(),
                new CaseNormalizer(CaseMode.Lower),
                new WhitespaceCollapseNormalizer());

            DataQualityEngine engine = new DataQualityEngine(plan,
                new IFieldCheck[]
                {
                    new RequiredCheck("name"),
                    new RegexCheck("email", @"^[^@\s]+@[^@\s]+\.[^@\s]+$")
                });

            IReadOnlyDictionary<string, string?> record = new Dictionary<string, string?>
            {
                ["name"] = "  Alice  ",
                ["email"] = " ALICE@Example.Com ",
            };

            IReadOnlyDictionary<string, string?> normalized = engine.Normalize(record);
            Assert.Equal("alice", normalized["name"]);
            Assert.Equal("alice@example.com", normalized["email"]);

            IReadOnlyList<QualityFinding> findings = engine.Check(normalized);
            Assert.Empty(findings);

            DuplicateReport duplicates = engine.FindDuplicates(
                new List<IReadOnlyDictionary<string, string?>> { normalized, normalized },
                "email");
            Assert.True(duplicates.HasDuplicates);
            Assert.Equal(2, duplicates.Groups[0].Count);
        }
    }
}
