// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.ETL;
using Xunit;

namespace AnointedAutomation.ETL.Tests
{
    /// <summary>Acceptance tests for the read-only data health report recipe.</summary>
    public sealed class DataHealthTests
    {
        /// <summary>Proves planted synthetic problems produce exact finding counts for every check category.</summary>
        [Fact]
        public async Task HealthReport_PlantedProblems_ProducesExactCounts()
        {
            FakeHealthSource source = new FakeHealthSource("donors", DonorRows(), canWrite: true);
            Dictionary<string, ISourceAdapter> related = new Dictionary<string, ISourceAdapter>(StringComparer.Ordinal)
            {
                { "parents", new FakeHealthSource("parents", ParentRows(), canWrite: false) }
            };

            DataHealthReport report = await DataHealthReportEngine.RunAsync(source, BuildRecipe(), related, new DataHealthOptions(), CancellationToken.None);

            Assert.Equal(5, report.TotalRecords);
            Assert.Equal(1, Find(report, DataHealthFindingKind.MissingRequired, "name", "required").Count);
            Assert.Equal(1, Find(report, DataHealthFindingKind.FormatMismatch, "email", "email-format").Count);
            Assert.Equal(2, Find(report, DataHealthFindingKind.ExactDuplicate, "id", "duplicate-key").Count);
            Assert.Equal(3, Find(report, DataHealthFindingKind.ProbableDuplicate, "match-fields", "probable-duplicate").Count);
            Assert.Equal(1, Find(report, DataHealthFindingKind.OrphanReference, "parent_id", "orphan-reference").Count);
            Assert.Equal(1, Find(report, DataHealthFindingKind.DateOutlier, "signup_date", "date-outlier").Count);
            Assert.Equal(1, Find(report, DataHealthFindingKind.FormatMismatch, "signup_date", "date-parse").Count);
            Assert.Equal(1, Find(report, DataHealthFindingKind.AmountOutlier, "amount", "amount-outlier").Count);
            Assert.Equal(1, Find(report, DataHealthFindingKind.FormatMismatch, "amount", "amount-parse").Count);
        }

        /// <summary>Proves no raw personal value appears in the report JSON or its samples by default.</summary>
        [Fact]
        public async Task HealthReport_DefaultSamples_AreMasked()
        {
            FakeHealthSource source = new FakeHealthSource("donors", DonorRows(), canWrite: false);
            Dictionary<string, ISourceAdapter> related = new Dictionary<string, ISourceAdapter>(StringComparer.Ordinal)
            {
                { "parents", new FakeHealthSource("parents", ParentRows(), canWrite: false) }
            };

            DataHealthReport report = await DataHealthReportEngine.RunAsync(source, BuildRecipe(), related, new DataHealthOptions(), CancellationToken.None);
            string json = report.ToJson();

            Assert.DoesNotContain("alice@example.com", json, StringComparison.Ordinal);
            Assert.DoesNotContain("Alice", json, StringComparison.Ordinal);
            Assert.DoesNotContain("carol@example.com", json, StringComparison.Ordinal);
            Assert.DoesNotContain("bad-email", json, StringComparison.Ordinal);
            Assert.DoesNotContain("NOPE", json, StringComparison.Ordinal);
            Assert.DoesNotContain("2035-01-01", json, StringComparison.Ordinal);
            Assert.DoesNotContain("5000.00", json, StringComparison.Ordinal);
            DataHealthFinding email = Find(report, DataHealthFindingKind.FormatMismatch, "email", "email-format");
            Assert.NotEmpty(email.Samples);
            Assert.All(email.Samples, sample => Assert.Equal('*', sample[0]));
        }

        /// <summary>Proves explicit opt-in unmasks sample values while the default keeps them masked.</summary>
        [Fact]
        public async Task HealthReport_ExplicitUnmaskedOption_IncludesSampleValue()
        {
            FakeHealthSource source = new FakeHealthSource("donors", DonorRows(), canWrite: false);
            Dictionary<string, ISourceAdapter> related = new Dictionary<string, ISourceAdapter>(StringComparer.Ordinal)
            {
                { "parents", new FakeHealthSource("parents", ParentRows(), canWrite: false) }
            };
            DataHealthReport report = await DataHealthReportEngine.RunAsync(
                source,
                BuildRecipe(),
                related,
                new DataHealthOptions(100, true, 2),
                CancellationToken.None);

            DataHealthFinding email = Find(report, DataHealthFindingKind.FormatMismatch, "email", "email-format");
            Assert.Contains("bad-email", email.Samples);
        }

        /// <summary>Proves a source that grants write permission is still only read and no write occurs.</summary>
        [Fact]
        public async Task HealthReport_WriteEnabledSource_IsOnlyRead()
        {
            FakeHealthSource source = new FakeHealthSource("donors", DonorRows(), canWrite: true);

            DataHealthReport report = await DataHealthReportEngine.RunAsync(source, BuildRecipe(), RelatedSources(), CancellationToken.None);

            Assert.True(report.SourceAllowsWrite);
            Assert.True(report.ReadOnly);
            Assert.True(source.ReadCount > 0);
        }

        /// <summary>Proves a repeat run produces identical report JSON and summary JSON.</summary>
        [Fact]
        public async Task HealthReport_RepeatRun_IsIdentical()
        {
            DataHealthReport first = await DataHealthReportEngine.RunAsync(new FakeHealthSource("donors", DonorRows(), canWrite: false), BuildRecipe(), RelatedSources(), CancellationToken.None);
            DataHealthReport second = await DataHealthReportEngine.RunAsync(new FakeHealthSource("donors", DonorRows(), canWrite: false), BuildRecipe(), RelatedSources(), CancellationToken.None);

            Assert.Equal(first.ToJson(), second.ToJson());
            Assert.Equal(first.Summary.ToJson(), second.Summary.ToJson());
            using (JsonDocument summary = JsonDocument.Parse(first.Summary.ToJson()))
            {
                Assert.Equal(5, summary.RootElement.GetProperty("TotalRecords").GetInt32());
                Assert.Equal(9, summary.RootElement.GetProperty("FindingCounts").GetArrayLength());
            }
        }

        /// <summary>Proves the recipe serializes and restores with the same JSON and rejects an unknown version.</summary>
        [Fact]
        public void HealthRecipe_RoundTrip_PreservesPlanAndRejectsUnknownVersion()
        {
            DataHealthRecipe recipe = BuildRecipe();
            string json = recipe.ToJson();
            DataHealthRecipe restored = DataHealthRecipe.FromJson(json);

            Assert.Equal(json, restored.ToJson());
            Assert.Equal(DataHealthRecipe.SupportedDataHealthPlanVersion, restored.PlanVersion);

            DataHealthRecipe unknown = BuildRecipe();
            unknown.PlanVersion = "2.0";
            DataHealthException error = Assert.Throws<DataHealthException>(() => unknown.Validate());
            Assert.Contains("2.0", error.Message, StringComparison.Ordinal);
        }

        /// <summary>Proves a missing related source fails with a clear error instead of silently passing references.</summary>
        [Fact]
        public async Task HealthReport_MissingRelatedSource_ThrowsClearError()
        {
            FakeHealthSource source = new FakeHealthSource("donors", DonorRows(), canWrite: false);

            DataHealthException error = await Assert.ThrowsAsync<DataHealthException>(() =>
                DataHealthReportEngine.RunAsync(source, BuildRecipe(), CancellationToken.None));

            Assert.Contains("parents", error.Message, StringComparison.Ordinal);
        }

        /// <summary>Proves probable duplicate scoring is blocked by the first match field, so a high-scoring pair that differs in the first field is not compared.</summary>
        [Fact]
        public async Task HealthReport_ProbableDuplicates_BlockedByFirstMatchField()
        {
            DataHealthReport report = await DataHealthReportEngine.RunAsync(
                new FakeHealthSource("donors", BlockedDuplicateRows(), canWrite: false),
                BlockedDuplicateRecipe(new List<DataHealthMatchField>
                {
                    new DataHealthMatchField { Field = "name", Weight = 1.0 },
                    new DataHealthMatchField { Field = "email", Weight = 1.0 }
                }),
                CancellationToken.None);

            DataHealthFinding finding = Find(report, DataHealthFindingKind.ProbableDuplicate, "match-fields", "probable-duplicate");
            Assert.Equal(1, finding.Count);
            Assert.Contains("row 0 ~ row 1", finding.Samples, StringComparer.Ordinal);
        }

        /// <summary>Proves the blocked near-duplicate pair is reported when it shares the first match field, so the blocking test is not hiding a low score.</summary>
        [Fact]
        public async Task HealthReport_ProbableDuplicates_SameFirstField_IsReported()
        {
            DataHealthReport report = await DataHealthReportEngine.RunAsync(
                new FakeHealthSource("donors", BlockedDuplicateRows(), canWrite: false),
                BlockedDuplicateRecipe(new List<DataHealthMatchField>
                {
                    new DataHealthMatchField { Field = "email", Weight = 1.0 },
                    new DataHealthMatchField { Field = "name", Weight = 1.0 }
                }),
                CancellationToken.None);

            DataHealthFinding finding = Find(report, DataHealthFindingKind.ProbableDuplicate, "match-fields", "probable-duplicate");
            Assert.Equal(3, finding.Count);
            Assert.Contains("row 0 ~ row 2", finding.Samples, StringComparer.Ordinal);
        }

        /// <summary>Proves the probable duplicate loop throws when the caller's token is canceled before scoring.</summary>
        [Fact]
        public void ProbableDuplicates_HonorsCancellation()
        {
            using var source = new CancellationTokenSource();
            source.Cancel();
            List<DataHealthFinding> findings = new List<DataHealthFinding>();
            DataHealthRecipe recipe = new DataHealthRecipe
            {
                PlanVersion = DataHealthRecipe.SupportedDataHealthPlanVersion,
                Name = "cancel-duplicates",
                ObjectName = "donors",
                MatchFields = new List<DataHealthMatchField>
                {
                    new DataHealthMatchField { Field = "name", Weight = 1.0 }
                },
                MatchThreshold = 0.9,
                MatchAmbiguityMargin = 0.05
            };
            IReadOnlyList<IReadOnlyDictionary<string, string?>> rows = new IReadOnlyDictionary<string, string?>[]
            {
                new Dictionary<string, string?>(StringComparer.Ordinal) { { "name", "Alice" } },
                new Dictionary<string, string?>(StringComparer.Ordinal) { { "name", "Alicia" } }
            };

            Assert.Throws<OperationCanceledException>(() =>
                DataHealthReportEngine.CollectProbableDuplicates(rows, recipe, new DataHealthOptions(), findings, source.Token));
        }

        /// <summary>Proves a block over MaxCandidatesPerBlock is routed to the blocked finding instead of being compared all-pairs.</summary>
        [Fact]
        public async Task ProbableDuplicates_OversizedBlock_IsReportedBlocked()
        {
            DataHealthReport report = await DataHealthReportEngine.RunAsync(
                new FakeHealthSource("donors", DuplicateRows(), canWrite: false),
                DuplicateRecipe(),
                new Dictionary<string, ISourceAdapter>(StringComparer.Ordinal),
                new DataHealthOptions(100, false, 3, 2, 1000),
                CancellationToken.None);

            DataHealthFinding blocked = Find(report, DataHealthFindingKind.ProbableDuplicate, "match-fields", "probable-duplicate-blocked");
            Assert.Equal(1, blocked.Count);
            Assert.Null(TryFind(report, DataHealthFindingKind.ProbableDuplicate, "match-fields", "probable-duplicate"));
        }

        /// <summary>Proves a block over MaxComparisonsPerBlock stops scoring and is reported instead of being compared all-pairs.</summary>
        [Fact]
        public async Task ProbableDuplicates_ComparisonCappedBlock_IsReportedBlocked()
        {
            DataHealthReport report = await DataHealthReportEngine.RunAsync(
                new FakeHealthSource("donors", DuplicateRows(), canWrite: false),
                DuplicateRecipe(),
                new Dictionary<string, ISourceAdapter>(StringComparer.Ordinal), new DataHealthOptions(100, false, 3, 1000, 2),
                CancellationToken.None);

            DataHealthFinding blocked = Find(report, DataHealthFindingKind.ProbableDuplicate, "match-fields", "probable-duplicate-blocked");
            Assert.Equal(1, blocked.Count);
            Assert.Null(TryFind(report, DataHealthFindingKind.ProbableDuplicate, "match-fields", "probable-duplicate"));
        }

        /// <summary>Proves the per-block bounds apply separately to each block, so two blocks at the comparison limit both score fully.</summary>
        [Fact]
        public async Task ProbableDuplicates_CapIsPerBlock()
        {
            DataHealthReport report = await DataHealthReportEngine.RunAsync(
                new FakeHealthSource("donors", TwoDuplicateGroupsRows(), canWrite: false),
                DuplicateRecipe(),
                new Dictionary<string, ISourceAdapter>(StringComparer.Ordinal), new DataHealthOptions(100, false, 3, 1000, 3),
                CancellationToken.None);

            DataHealthFinding finding = Find(report, DataHealthFindingKind.ProbableDuplicate, "match-fields", "probable-duplicate");
            Assert.Equal(6, finding.Count);
            Assert.Null(TryFind(report, DataHealthFindingKind.ProbableDuplicate, "match-fields", "probable-duplicate-blocked"));
        }

        private static IReadOnlyList<SourceRecord> DuplicateRows()
        {
            return new[]
            {
                Row(0, "1", "Alice", "alice@example.com", "2024-01-01", "10.00", "P1"),
                Row(1, "2", "Alice", "alice@example.com", "2024-01-02", "11.00", "P1"),
                Row(2, "3", "Alice", "alice@example.com", "2024-01-03", "12.00", "P1"),
                Row(3, "4", "Alice", "alice@example.com", "2024-01-04", "13.00", "P1"),
                Row(4, "5", "Alice", "alice@example.com", "2024-01-05", "14.00", "P1")
            };
        }

        private static IReadOnlyList<SourceRecord> TwoDuplicateGroupsRows()
        {
            return new[]
            {
                Row(0, "1", "Alice", "alice@example.com", "2024-01-01", "10.00", "P1"),
                Row(1, "2", "Alice", "alice@example.com", "2024-01-02", "11.00", "P1"),
                Row(2, "3", "Alice", "alice@example.com", "2024-01-03", "12.00", "P1"),
                Row(3, "4", "Bob", "bob@example.com", "2024-01-04", "13.00", "P1"),
                Row(4, "5", "Bob", "bob@example.com", "2024-01-05", "14.00", "P1"),
                Row(5, "6", "Bob", "bob@example.com", "2024-01-06", "15.00", "P1")
            };
        }

        private static DataHealthRecipe DuplicateRecipe()
        {
            return new DataHealthRecipe
            {
                PlanVersion = DataHealthRecipe.SupportedDataHealthPlanVersion,
                Name = "duplicate-cap",
                ObjectName = "donors",
                MatchFields = new List<DataHealthMatchField>
                {
                    new DataHealthMatchField { Field = "name", Weight = 1.0 },
                    new DataHealthMatchField { Field = "email", Weight = 1.0 }
                },
                MatchThreshold = 0.9,
                MatchAmbiguityMargin = 0.05,
                MatchIgnoreCase = true
            };
        }

        private static DataHealthFinding? TryFind(DataHealthReport report, DataHealthFindingKind kind, string field, string ruleId)
        {
            for (int i = 0; i < report.Findings.Count; i++)
            {
                DataHealthFinding finding = report.Findings[i];
                if (finding.Kind == kind && string.Equals(finding.Field, field, StringComparison.Ordinal) && string.Equals(finding.RuleId, ruleId, StringComparison.Ordinal))
                {
                    return finding;
                }
            }

            return null;
        }

        private static IReadOnlyList<SourceRecord> BlockedDuplicateRows()
        {
            return new[]
            {
                Row(0, "1", "Alice Smith", "alice@example.com", "2024-01-01", "10.00", "P1"),
                Row(1, "2", "Alice Smith", "alice@example.com", "2024-01-02", "11.00", "P1"),
                Row(2, "3", "Alice Smyth", "alice@example.com", "2024-01-03", "12.00", "P1")
            };
        }

        private static DataHealthRecipe BlockedDuplicateRecipe(IReadOnlyList<DataHealthMatchField> matchFields)
        {
            return new DataHealthRecipe
            {
                PlanVersion = DataHealthRecipe.SupportedDataHealthPlanVersion,
                Name = "blocked-duplicates",
                ObjectName = "donors",
                MatchFields = new List<DataHealthMatchField>(matchFields),
                MatchThreshold = 0.9,
                MatchAmbiguityMargin = 0.05,
                MatchIgnoreCase = true
            };
        }

        private static Dictionary<string, ISourceAdapter> RelatedSources()
        {
            return new Dictionary<string, ISourceAdapter>(StringComparer.Ordinal)
            {
                { "parents", new FakeHealthSource("parents", ParentRows(), canWrite: false) }
            };
        }

        private static DataHealthFinding Find(DataHealthReport report, DataHealthFindingKind kind, string field, string ruleId)
        {
            for (int i = 0; i < report.Findings.Count; i++)
            {
                DataHealthFinding finding = report.Findings[i];
                if (finding.Kind == kind && string.Equals(finding.Field, field, StringComparison.Ordinal) && string.Equals(finding.RuleId, ruleId, StringComparison.Ordinal))
                {
                    return finding;
                }
            }

            throw new InvalidOperationException("No finding for " + kind + " " + field + " " + ruleId + ".");
        }

        private static DataHealthRecipe BuildRecipe()
        {
            return new DataHealthRecipe
            {
                PlanVersion = DataHealthRecipe.SupportedDataHealthPlanVersion,
                Name = "donor-health",
                ObjectName = "donors",
                KeyFields = new List<string> { "id" },
                RequiredFields = new List<string> { "name" },
                FormatChecks = new List<DataHealthFormatRule>
                {
                    new DataHealthFormatRule { Field = "email", RuleId = "email-format", Pattern = "^[^@]+@[^@]+$" }
                },
                MatchFields = new List<DataHealthMatchField>
                {
                    new DataHealthMatchField { Field = "name", Weight = 1.0 },
                    new DataHealthMatchField { Field = "email", Weight = 1.0 }
                },
                MatchThreshold = 0.9,
                MatchAmbiguityMargin = 0.05,
                MatchIgnoreCase = true,
                References = new List<DataHealthReferenceRule>
                {
                    new DataHealthReferenceRule { FromField = "parent_id", ToObject = "parents", ToField = "id" }
                },
                DateRanges = new List<DataHealthDateRangeRule>
                {
                    new DataHealthDateRangeRule
                    {
                        Field = "signup_date",
                        Min = new DateTimeOffset(2024, 1, 1, 0, 0, 0, TimeSpan.Zero),
                        Max = new DateTimeOffset(2024, 12, 31, 0, 0, 0, TimeSpan.Zero)
                    }
                },
                AmountRanges = new List<DataHealthAmountRangeRule>
                {
                    new DataHealthAmountRangeRule { Field = "amount", Min = 0m, Max = 1000m }
                }
            };
        }

        private static IReadOnlyList<SourceRecord> DonorRows()
        {
            return new[]
            {
                Row(0, "1", "Alice", "alice@example.com", "2024-01-01", "10.00", "P1"),
                Row(1, "2", "Bob", "bad-email", "2024-02-01", "20.00", "P1"),
                Row(2, "3", "", "carol@example.com", "2035-01-01", "5000.00", "NOPE"),
                Row(3, "4", "Alice", "alice@example.com", "not-a-date", "abc", ""),
                Row(4, "4", "Alice", "alice@example.com", "2024-03-01", "5.00", "P1")
            };
        }

        private static IReadOnlyList<SourceRecord> ParentRows()
        {
            JsonObject data = new JsonObject
            {
                ["id"] = "P1",
                ["label"] = "Parent"
            };
            return new[] { new SourceRecord("p1", data) };
        }

        private static SourceRecord Row(int index, string id, string name, string email, string signupDate, string amount, string parentId)
        {
            JsonObject data = new JsonObject
            {
                ["id"] = id,
                ["name"] = name,
                ["email"] = email,
                ["signup_date"] = signupDate,
                ["amount"] = amount,
                ["parent_id"] = parentId
            };
            return new SourceRecord("row-" + index.ToString(System.Globalization.CultureInfo.InvariantCulture), data);
        }

        private sealed class FakeHealthSource : ISourceAdapter
        {
            private readonly ProviderCapabilities capabilities;
            private readonly string objectName;
            private readonly IReadOnlyList<SourceRecord> rows;

            internal FakeHealthSource(string objectName, IReadOnlyList<SourceRecord> rows, bool canWrite)
            {
                this.objectName = objectName;
                this.rows = rows;
                capabilities = new ProviderCapabilities(true, canWrite, canWrite, false, false);
            }

            public ProviderCapabilities Capabilities { get { return capabilities; } }

            public string Name { get { return "fake-health-source"; } }

            internal int ReadCount { get; private set; }

            public Task<DataSchema> DiscoverSchemaAsync(CancellationToken cancellationToken)
            {
                FieldSchema[] fields =
                {
                    new FieldSchema("id", FieldType.String, true, null),
                    new FieldSchema("name", FieldType.String, false, null),
                    new FieldSchema("email", FieldType.String, false, null),
                    new FieldSchema("signup_date", FieldType.String, false, null),
                    new FieldSchema("amount", FieldType.String, false, null),
                    new FieldSchema("parent_id", FieldType.String, false, null)
                };
                return Task.FromResult(new DataSchema(objectName, fields));
            }

            public Task<string> GetFingerprintAsync(CancellationToken cancellationToken)
            {
                return Task.FromResult("fingerprint");
            }

            public async IAsyncEnumerable<SourceRecord> ReadAsync([EnumeratorCancellation] CancellationToken cancellationToken)
            {
                ReadCount++;
                for (int i = 0; i < rows.Count; i++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    await Task.Yield();
                    yield return rows[i];
                }
            }
        }
    }
}
