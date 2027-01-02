// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.DataQuality;
using AnointedAutomation.Logging;
using Xunit;

namespace AnointedAutomation.DataQuality.Tests
{
    /// <summary>
    /// Tests for the built-in normalizers and the per-field normalization plan they run in.
    /// </summary>
    public class NormalizerTests
    {

        /// <summary>
        /// Every constructor rejects its invalid definitions with the documented exception.
        /// </summary>
        [Fact]
        public void Normalizers_InvalidDefinitions_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => new NormalizationPlan(null!));
            Assert.Throws<ArgumentException>(() => new NormalizationPlan(
                new Dictionary<string, IReadOnlyList<INormalizer>>
                {
                    ["name"] = null!,
                }));
            Assert.Throws<ArgumentException>(() => new NormalizationPlan(
                new Dictionary<string, IReadOnlyList<INormalizer>>
                {
                    ["name"] = new INormalizer[] { null! },
                }));
            Assert.Throws<ArgumentException>(() => new NormalizationPlan(
                new Dictionary<string, IReadOnlyList<INormalizer>>
                {
                    [" "] = new INormalizer[] { new TrimNormalizer() },
                }));
            Assert.Throws<ArgumentNullException>(() => new NormalizationPlan(
                new Dictionary<string, IReadOnlyList<INormalizer>>()).Normalize(null!, "value"));
            Assert.Throws<ArgumentException>(() => new CaseNormalizer(CaseMode.Unknown));
        }

        /// <summary>
        /// The normalizer names and case mode names match their documented values.
        /// </summary>
        [Fact]
        public void Normalizers_NamesMatchContract()
        {
            Assert.Equal("trim", new TrimNormalizer().Name);
            Assert.Equal("whitespace-collapse", new WhitespaceCollapseNormalizer().Name);
            Assert.Equal("upper", new CaseNormalizer(CaseMode.Upper).Name);
            Assert.Equal("lower", new CaseNormalizer(CaseMode.Lower).Name);
        }

        /// <summary>
        /// A field with no normalizers keeps its value unchanged.
        /// </summary>
        [Fact]
        public void Normalize_FieldWithoutNormalizers_KeepsValue()
        {
            NormalizationPlan plan = new NormalizationPlan(
                new Dictionary<string, IReadOnlyList<INormalizer>>
                {
                    ["name"] = new INormalizer[] { new TrimNormalizer() },
                });

            Assert.Equal("  untouched  ", plan.Normalize("note", "  untouched  "));
        }
        /// <summary>
        /// A null value stays null through every normalizer and through the plan.
        /// </summary>
        [Fact]
        public void Normalize_NullStaysNull()
        {
            NormalizationPlan plan = new NormalizationPlan(
                new Dictionary<string, IReadOnlyList<INormalizer>>
                {
                    ["name"] = new INormalizer[]
                    {
                        new TrimNormalizer(),
                        new CaseNormalizer(CaseMode.Upper),
                        new WhitespaceCollapseNormalizer(),
                    },
                });

            Assert.Null(plan.Normalize("name", null));
        }

        /// <summary>
        /// Trimming then collapsing whitespace then lower-casing normalizes mixed input to one lowercase word stream.
        /// </summary>
        [Fact]
        public void Normalize_TrimsCollapsesAndLowerCases()
        {
            NormalizationPlan plan = new NormalizationPlan(
                new Dictionary<string, IReadOnlyList<INormalizer>>
                {
                    ["name"] = new INormalizer[]
                    {
                        new TrimNormalizer(),
                        new CaseNormalizer(CaseMode.Lower),
                        new WhitespaceCollapseNormalizer(),
                    },
                });

            string? normalized = plan.Normalize("name", "  Too   Much   Space  ");

            Assert.Equal("too much space", normalized);
        }
    }

    /// <summary>
    /// Tests for the field checks and their stable codes.
    /// </summary>
    public class FieldCheckTests
    {

        private const string AaDuplicateLiteral1 = "email";
        private const string AaDuplicateLiteral2 = "missing";

        /// <summary>
        /// A decimal range check reports out-of-range for values outside its inclusive bounds and not-a-number
        /// for non-decimal text, and passes bounds and null.
        /// </summary>
        [Fact]
        public void DecimalRangeCheck_CodesAndBounds()
        {
            DecimalRangeCheck check = new DecimalRangeCheck("amount", 0m, 100m);

            Assert.Equal("decimal-range", check.RuleId);
            Assert.Equal("out-of-range", check.Check("-0.01"));
            Assert.Equal("out-of-range", check.Check("100.01"));
            Assert.Equal("not-a-number", check.Check("abc"));
            Assert.Null(check.Check("0"));
            Assert.Null(check.Check("100"));
            Assert.Null(check.Check("50.5"));
            Assert.Null(check.Check(null));
        }

        /// <summary>
        /// Checks reject invalid definitions at construction with the documented exceptions.
        /// </summary>
        [Fact]
        public void FieldChecks_InvalidDefinitions_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => new RequiredCheck(null!));
            Assert.Throws<ArgumentNullException>(() => new DecimalRangeCheck(null!, 0m, 1m));
            Assert.Throws<ArgumentException>(() => new DecimalRangeCheck("amount", 2m, 1m));
            Assert.Throws<ArgumentNullException>(() => new RegexCheck(null!, ".*"));
            Assert.Throws<ArgumentNullException>(() => new RegexCheck(AaDuplicateLiteral1, null!));
            Assert.ThrowsAny<ArgumentException>(() => new RegexCheck(AaDuplicateLiteral1, "("));
            Assert.Throws<ArgumentOutOfRangeException>(() => new QualityFinding(-1, "field", "rule", "code"));
        }

        /// <summary>
        /// A regex check reports format-mismatch for non-matching text and passes matching text and null.
        /// </summary>
        [Fact]
        public void RegexCheck_FormatMismatchAndPass()
        {
            RegexCheck check = new RegexCheck(AaDuplicateLiteral1, @"^[^@\s]+@[^@\s]+\.[^@\s]+$");

            Assert.Equal("regex", check.RuleId);
            Assert.Equal(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", check.Pattern);
            Assert.Equal("format-mismatch", check.Check("not-an-email"));
            Assert.Null(check.Check("alice@example.com"));
            Assert.Null(check.Check(null));
        }
        /// <summary>
        /// A required check fails null, empty and whitespace with code missing and passes a present value.
        /// </summary>
        [Fact]
        public void RequiredCheck_NullEmptyWhitespaceFail_PresentPasses()
        {
            RequiredCheck check = new RequiredCheck("name");

            Assert.Equal("required", check.RuleId);
            Assert.Equal("name", check.Field);
            Assert.Equal(AaDuplicateLiteral2, check.Check(null));
            Assert.Equal(AaDuplicateLiteral2, check.Check(string.Empty));
            Assert.Equal(AaDuplicateLiteral2, check.Check("   "));
            Assert.Null(check.Check("Alice"));
        }
    }

    /// <summary>
    /// Tests for the static data quality engine: normalize, check and find duplicates over row lists.
    /// </summary>
    public class DataQualityEngineTests
    {

        private const string AaDuplicateLiteral1 = "amount";
        private const string AaDuplicateLiteral10 = "first_name";
        private const string AaDuplicateLiteral11 = "last_name";
        private const string AaDuplicateLiteral12 = "alice";
        private const string AaDuplicateLiteral13 = "  keep  ";
        private const string AaDuplicateLiteral2 = "other";
        private const string AaDuplicateLiteral3 = "value";
        private const string AaDuplicateLiteral4 = "email";
        private const string AaDuplicateLiteral5 = "Alice";
        private const string AaDuplicateLiteral6 = "alice@example.com";
        private const string AaDuplicateLiteral7 = "phone";
        private const string AaDuplicateLiteral8 = "a@example.com";
        private const string AaDuplicateLiteral9 = "Row 1";

        /// <summary>
        /// A decimal range check reports out-of-range and not-a-number findings and passes in-range and null
        /// values.
        /// </summary>
        [Fact]
        public void Check_DecimalRange_OutOfRangeAndNotANumber()
        {
            List<IReadOnlyDictionary<string, string?>> rows = new List<IReadOnlyDictionary<string, string?>>
            {
                new Dictionary<string, string?> { [AaDuplicateLiteral1] = "150" },
                new Dictionary<string, string?> { [AaDuplicateLiteral1] = "abc" },
                new Dictionary<string, string?> { [AaDuplicateLiteral1] = "50" },
                new Dictionary<string, string?> { [AaDuplicateLiteral1] = null },
                new Dictionary<string, string?> { [AaDuplicateLiteral2] = AaDuplicateLiteral3 },
            };
            IFieldCheck[] checks = new IFieldCheck[] { new DecimalRangeCheck(AaDuplicateLiteral1, 0m, 100m) };

            IReadOnlyList<QualityFinding> findings = DataQualityEngine.Check(rows, checks);

            Assert.Equal(2, findings.Count);
            Assert.Equal(0, findings[0].Row);
            Assert.Equal(AaDuplicateLiteral1, findings[0].Field);
            Assert.Equal("decimal-range", findings[0].RuleId);
            Assert.Equal("out-of-range", findings[0].Code);
            Assert.Equal(1, findings[1].Row);
            Assert.Equal(AaDuplicateLiteral1, findings[1].Field);
            Assert.Equal("decimal-range", findings[1].RuleId);
            Assert.Equal("not-a-number", findings[1].Code);
        }

        /// <summary>
        /// A catastrophic regex pattern times out, logs a Warning with the rule id and field without logging the
        /// value, and reports code check-timeout instead of throwing.
        /// </summary>
        [Fact]
        public void Check_RegexTimeout_ReportsCheckTimeout()
        {
            string input = new string('a', 30) + "!";
            List<IReadOnlyDictionary<string, string?>> rows = new List<IReadOnlyDictionary<string, string?>>
            {
                new Dictionary<string, string?> { [AaDuplicateLiteral3] = input },
            };
            IFieldCheck[] checks = new IFieldCheck[] { new RegexCheck(AaDuplicateLiteral3, @"(a+)+$") };

            using (LogStoreCapture logs = LogStoreCapture.Start())
            {
                IReadOnlyList<QualityFinding> findings = DataQualityEngine.Check(rows, checks);

                Assert.Single(findings);
                Assert.Equal(0, findings[0].Row);
                Assert.Equal(AaDuplicateLiteral3, findings[0].Field);
                Assert.Equal("regex", findings[0].RuleId);
                Assert.Equal("check-timeout", findings[0].Code);

                bool sawTimeoutWarning = false;
                foreach (LogMessage log in logs.OfLevel(MessageType.Warning))
                {
                    if (log.Message != null && log.Message.StartsWith("RegexCheck: the format check timed out.", StringComparison.Ordinal))
                    {
                        sawTimeoutWarning = true;
                        Assert.DoesNotContain(input, log.Message, StringComparison.Ordinal);
                    }
                }

                Assert.True(sawTimeoutWarning);
            }
        }

        /// <summary>
        /// A regex check reports format-mismatch for a bad value and passes matching and missing values.
        /// </summary>
        [Fact]
        public void Check_Regex_FormatMismatch()
        {
            List<IReadOnlyDictionary<string, string?>> rows = new List<IReadOnlyDictionary<string, string?>>
            {
                new Dictionary<string, string?> { [AaDuplicateLiteral4] = "not-an-email" },
                new Dictionary<string, string?> { [AaDuplicateLiteral4] = AaDuplicateLiteral6 },
                new Dictionary<string, string?> { [AaDuplicateLiteral2] = AaDuplicateLiteral3 },
            };
            IFieldCheck[] checks = new IFieldCheck[]
            {
                new RegexCheck(AaDuplicateLiteral4, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"),
            };

            IReadOnlyList<QualityFinding> findings = DataQualityEngine.Check(rows, checks);

            Assert.Single(findings);
            Assert.Equal(0, findings[0].Row);
            Assert.Equal(AaDuplicateLiteral4, findings[0].Field);
            Assert.Equal("regex", findings[0].RuleId);
            Assert.Equal("format-mismatch", findings[0].Code);
        }

        /// <summary>
        /// A required check reports row, field, rule id and code in row order, including a missing field treated
        /// as null.
        /// </summary>
        [Fact]
        public void Check_Required_ReportsRowFieldRule()
        {
            List<IReadOnlyDictionary<string, string?>> rows = new List<IReadOnlyDictionary<string, string?>>
            {
                new Dictionary<string, string?> { ["name"] = AaDuplicateLiteral5 },
                new Dictionary<string, string?> { ["name"] = "   " },
                new Dictionary<string, string?> { [AaDuplicateLiteral2] = AaDuplicateLiteral3 },
            };
            IFieldCheck[] checks = new IFieldCheck[] { new RequiredCheck("name") };

            IReadOnlyList<QualityFinding> findings = DataQualityEngine.Check(rows, checks);

            Assert.Equal(2, findings.Count);
            Assert.Equal(1, findings[0].Row);
            Assert.Equal("name", findings[0].Field);
            Assert.Equal("required", findings[0].RuleId);
            Assert.Equal("missing", findings[0].Code);
            Assert.Equal(2, findings[1].Row);
            Assert.Equal("name", findings[1].Field);
            Assert.Equal("required", findings[1].RuleId);
            Assert.Equal("missing", findings[1].Code);
        }

        /// <summary>
        /// Null rows and null checks throw at the boundary with messages that name the bad row or check index,
        /// and invalid key definitions throw.
        /// </summary>
        [Fact]
        public void DataQualityEngine_InvalidInputs_Throw()
        {
            NormalizationPlan plan = new NormalizationPlan(
                new Dictionary<string, IReadOnlyList<INormalizer>>
                {
                    ["name"] = new INormalizer[] { new TrimNormalizer() },
                });
            List<IReadOnlyDictionary<string, string?>> rowsWithNull = new List<IReadOnlyDictionary<string, string?>>
            {
                new Dictionary<string, string?> { ["name"] = AaDuplicateLiteral5 },
                null!,
            };
            IReadOnlyList<IFieldCheck> checks = new IFieldCheck[] { new RequiredCheck("name") };
            IReadOnlyList<string> keyFields = new string[] { "name" };

            ArgumentNullException nullRows = Assert.Throws<ArgumentNullException>(
                () => DataQualityEngine.Normalize(null!, plan));
            Assert.Equal("rows", nullRows.ParamName);
            Assert.Throws<ArgumentNullException>(
                () => DataQualityEngine.Normalize(new List<IReadOnlyDictionary<string, string?>>(), null!));

            ArgumentException normalizeBadRow = Assert.Throws<ArgumentException>(
                () => DataQualityEngine.Normalize(rowsWithNull, plan));
            Assert.Equal("rows", normalizeBadRow.ParamName);
            Assert.Contains(AaDuplicateLiteral9, normalizeBadRow.Message, StringComparison.Ordinal);

            Assert.Throws<ArgumentNullException>(
                () => DataQualityEngine.Check(null!, checks));
            Assert.Throws<ArgumentNullException>(
                () => DataQualityEngine.Check(rowsWithNull, null!));

            ArgumentException checkBadRow = Assert.Throws<ArgumentException>(
                () => DataQualityEngine.Check(rowsWithNull, checks));
            Assert.Equal("rows", checkBadRow.ParamName);
            Assert.Contains(AaDuplicateLiteral9, checkBadRow.Message, StringComparison.Ordinal);

            IReadOnlyList<IFieldCheck> checksWithNull = new IFieldCheck[]
            {
                new RequiredCheck("name"),
                null!,
            };
            ArgumentException checkBadCheck = Assert.Throws<ArgumentException>(
                () => DataQualityEngine.Check(new List<IReadOnlyDictionary<string, string?>>(), checksWithNull));
            Assert.Equal("checks", checkBadCheck.ParamName);
            Assert.Contains("Check 1", checkBadCheck.Message, StringComparison.Ordinal);

            Assert.Throws<ArgumentNullException>(
                () => DataQualityEngine.FindDuplicates(null!, keyFields));
            Assert.Throws<ArgumentNullException>(
                () => DataQualityEngine.FindDuplicates(rowsWithNull, null!));

            ArgumentException duplicateBadRow = Assert.Throws<ArgumentException>(
                () => DataQualityEngine.FindDuplicates(rowsWithNull, keyFields));
            Assert.Equal("rows", duplicateBadRow.ParamName);
            Assert.Contains(AaDuplicateLiteral9, duplicateBadRow.Message, StringComparison.Ordinal);

            Assert.Throws<ArgumentException>(
                () => DataQualityEngine.FindDuplicates(
                    new List<IReadOnlyDictionary<string, string?>>(),
                    new string[0]));
            Assert.Throws<ArgumentException>(
                () => DataQualityEngine.FindDuplicates(
                    new List<IReadOnlyDictionary<string, string?>>(),
                    new string[] { " " }));
        }

        /// <summary>
        /// Rows with any blank key are listed in BlankKeyRows and are not grouped with each other or with keyed
        /// rows.
        /// </summary>
        [Fact]
        public void FindDuplicates_BlankKey_ListedNotGrouped()
        {
            List<IReadOnlyDictionary<string, string?>> rows = new List<IReadOnlyDictionary<string, string?>>
            {
                new Dictionary<string, string?> { [AaDuplicateLiteral4] = null, [AaDuplicateLiteral7] = "1" },
                new Dictionary<string, string?> { [AaDuplicateLiteral4] = string.Empty, [AaDuplicateLiteral7] = "1" },
                new Dictionary<string, string?> { [AaDuplicateLiteral4] = AaDuplicateLiteral8, [AaDuplicateLiteral7] = null },
                new Dictionary<string, string?> { [AaDuplicateLiteral4] = AaDuplicateLiteral8, [AaDuplicateLiteral7] = "1" },
                new Dictionary<string, string?> { [AaDuplicateLiteral4] = AaDuplicateLiteral8, [AaDuplicateLiteral7] = "1" },
            };

            DuplicateReport report = DataQualityEngine.FindDuplicates(
                rows,
                new string[] { AaDuplicateLiteral4, AaDuplicateLiteral7 });

            Assert.Equal(5, report.TotalRows);
            Assert.Equal(1, report.DistinctKeyCount);
            Assert.Equal(3, report.BlankKeyRows.Count);
            Assert.Equal(0, report.BlankKeyRows[0]);
            Assert.Equal(1, report.BlankKeyRows[1]);
            Assert.Equal(2, report.BlankKeyRows[2]);
            Assert.Single(report.Groups);
            Assert.Equal(2, report.Groups[0].Rows.Count);
            Assert.Equal(3, report.Groups[0].Rows[0]);
            Assert.Equal(4, report.Groups[0].Rows[1]);
        }

        /// <summary>
        /// Duplicate detection groups rows that share a composite key after normalization and keeps the key
        /// values in key order.
        /// </summary>
        [Fact]
        public void FindDuplicates_CompositeKey_GroupsAfterNormalization()
        {
            NormalizationPlan plan = new NormalizationPlan(
                new Dictionary<string, IReadOnlyList<INormalizer>>
                {
                    [AaDuplicateLiteral10] = new INormalizer[] { new TrimNormalizer(), new CaseNormalizer(CaseMode.Lower) },
                    [AaDuplicateLiteral11] = new INormalizer[] { new TrimNormalizer(), new CaseNormalizer(CaseMode.Lower) },
                });
            List<IReadOnlyDictionary<string, string?>> rows = new List<IReadOnlyDictionary<string, string?>>
            {
                new Dictionary<string, string?> { [AaDuplicateLiteral10] = " Alice ", [AaDuplicateLiteral11] = " Smith " },
                new Dictionary<string, string?> { [AaDuplicateLiteral10] = AaDuplicateLiteral12, [AaDuplicateLiteral11] = "SMITH" },
                new Dictionary<string, string?> { [AaDuplicateLiteral10] = AaDuplicateLiteral5, [AaDuplicateLiteral11] = "Jones" },
            };
            IReadOnlyList<IReadOnlyDictionary<string, string?>> normalized = DataQualityEngine.Normalize(rows, plan);

            DuplicateReport report = DataQualityEngine.FindDuplicates(
                normalized,
                new string[] { AaDuplicateLiteral10, AaDuplicateLiteral11 });

            Assert.True(report.HasDuplicates);
            Assert.Equal(1, report.DuplicateGroupCount);
            Assert.Equal(3, report.TotalRows);
            Assert.Equal(2, report.DistinctKeyCount);
            Assert.Empty(report.BlankKeyRows);
            Assert.Single(report.Groups);
            Assert.Equal(2, report.Groups[0].Rows.Count);
            Assert.Equal(0, report.Groups[0].Rows[0]);
            Assert.Equal(1, report.Groups[0].Rows[1]);
            Assert.Equal(2, report.Groups[0].KeyValues.Count);
            Assert.Equal(AaDuplicateLiteral12, report.Groups[0].KeyValues[0]);
            Assert.Equal("smith", report.Groups[0].KeyValues[1]);
        }

        /// <summary>
        /// Distinct records produce no duplicate groups and the report counts match the input rows and distinct
        /// keys.
        /// </summary>
        [Fact]
        public void FindDuplicates_DistinctRecords_NoGroupsAndCountsMatch()
        {
            List<IReadOnlyDictionary<string, string?>> rows = new List<IReadOnlyDictionary<string, string?>>
            {
                new Dictionary<string, string?> { [AaDuplicateLiteral4] = AaDuplicateLiteral6 },
                new Dictionary<string, string?> { [AaDuplicateLiteral4] = "bob@example.com" },
                new Dictionary<string, string?> { [AaDuplicateLiteral4] = "carol@example.com" },
            };

            DuplicateReport report = DataQualityEngine.FindDuplicates(rows, new string[] { AaDuplicateLiteral4 });

            Assert.False(report.HasDuplicates);
            Assert.Empty(report.Groups);
            Assert.Empty(report.BlankKeyRows);
            Assert.Equal(3, report.TotalRows);
            Assert.Equal(3, report.DistinctKeyCount);
        }

        /// <summary>
        /// Applying all built-in normalizers twice gives the same normalized rows as applying them once.
        /// </summary>
        [Fact]
        public void Normalize_BuiltInsTwice_SameAsOnce()
        {
            NormalizationPlan plan = new NormalizationPlan(
                new Dictionary<string, IReadOnlyList<INormalizer>>
                {
                    ["name"] = new INormalizer[]
                    {
                        new TrimNormalizer(),
                        new CaseNormalizer(CaseMode.Lower),
                        new WhitespaceCollapseNormalizer(),
                    },
                    [AaDuplicateLiteral4] = new INormalizer[]
                    {
                        new TrimNormalizer(),
                        new CaseNormalizer(CaseMode.Lower),
                        new WhitespaceCollapseNormalizer(),
                    },
                });
            List<IReadOnlyDictionary<string, string?>> rows = new List<IReadOnlyDictionary<string, string?>>
            {
                new Dictionary<string, string?>
                {
                    ["name"] = "  HeLLo   WoRLd  ",
                    [AaDuplicateLiteral4] = " ALICE@Example.Com ",
                },
            };

            IReadOnlyList<IReadOnlyDictionary<string, string?>> once = DataQualityEngine.Normalize(rows, plan);
            IReadOnlyList<IReadOnlyDictionary<string, string?>> twice = DataQualityEngine.Normalize(once, plan);

            Assert.Equal("hello world", once[0]["name"]);
            Assert.Equal(AaDuplicateLiteral6, once[0][AaDuplicateLiteral4]);
            Assert.Equal(once[0]["name"], twice[0]["name"]);
            Assert.Equal(once[0][AaDuplicateLiteral4], twice[0][AaDuplicateLiteral4]);
        }
        /// <summary>
        /// Trimming then upper-casing one field returns new rows and leaves the input rows untouched.
        /// </summary>
        [Fact]
        public void Normalize_TrimThenUpper_DoesNotMutateInput()
        {
            NormalizationPlan plan = new NormalizationPlan(
                new Dictionary<string, IReadOnlyList<INormalizer>>
                {
                    ["code"] = new INormalizer[]
                    {
                        new TrimNormalizer(),
                        new CaseNormalizer(CaseMode.Upper),
                    },
                });

            Dictionary<string, string?> inputRow = new Dictionary<string, string?>
            {
                ["code"] = "  abc  ",
                ["note"] = AaDuplicateLiteral13,
            };
            List<IReadOnlyDictionary<string, string?>> rows = new List<IReadOnlyDictionary<string, string?>> { inputRow };

            IReadOnlyList<IReadOnlyDictionary<string, string?>> normalized = DataQualityEngine.Normalize(rows, plan);

            Assert.Equal("ABC", normalized[0]["code"]);
            Assert.Equal(AaDuplicateLiteral13, normalized[0]["note"]);
            Assert.Equal("  abc  ", inputRow["code"]);
            Assert.Equal(AaDuplicateLiteral13, inputRow["note"]);
            Assert.NotSame(inputRow, normalized[0]);
        }

        /// <summary>
        /// The README quick-start example compiles as written and runs: normalization, checks and duplicate
        /// detection over a row list.
        /// </summary>
        [Fact]
        public void ReadmeExample_Compiles_AndRuns()
        {
            NormalizationPlan plan = new NormalizationPlan(
                new Dictionary<string, IReadOnlyList<INormalizer>>
                {
                    ["name"] = new INormalizer[]
                    {
                        new TrimNormalizer(),
                        new WhitespaceCollapseNormalizer(),
                        new CaseNormalizer(CaseMode.Lower),
                    },
                    [AaDuplicateLiteral4] = new INormalizer[]
                    {
                        new TrimNormalizer(),
                        new CaseNormalizer(CaseMode.Lower),
                    },
                });

            IReadOnlyList<IReadOnlyDictionary<string, string?>> rows = new List<IReadOnlyDictionary<string, string?>>
            {
                new Dictionary<string, string?>
                {
                    ["name"] = "  Alice  ",
                    [AaDuplicateLiteral4] = " ALICE@Example.Com ",
                },
                new Dictionary<string, string?>
                {
                    ["name"] = "  Bob  ",
                    [AaDuplicateLiteral4] = "bob@example.com",
                },
            };

            IReadOnlyList<IReadOnlyDictionary<string, string?>> normalized = DataQualityEngine.Normalize(rows, plan);
            Assert.Equal(AaDuplicateLiteral12, normalized[0]["name"]);
            Assert.Equal(AaDuplicateLiteral6, normalized[0][AaDuplicateLiteral4]);

            IReadOnlyList<QualityFinding> findings = DataQualityEngine.Check(normalized,
                new IFieldCheck[]
                {
                    new RequiredCheck("name"),
                    new DecimalRangeCheck(AaDuplicateLiteral1, 0m, 100m),
                    new RegexCheck(AaDuplicateLiteral4, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"),
                });
            Assert.Empty(findings);

            DuplicateReport duplicates = DataQualityEngine.FindDuplicates(normalized,
                new string[] { AaDuplicateLiteral4 });
            Assert.False(duplicates.HasDuplicates);
            Assert.Empty(duplicates.Groups);
        }
    }
}
