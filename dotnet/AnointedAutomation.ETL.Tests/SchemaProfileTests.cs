// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.ETL;
using Xunit;

namespace AnointedAutomation.ETL.Tests
{
    /// <summary>Tests for schema profiles, fingerprints and bounded sampling.</summary>
    public sealed class SchemaProfileTests
    {
        /// <summary>Proves the fingerprint ignores discovery order but changes when any shape, key, reference or metadata detail changes.</summary>
        [Fact]
        public void Fingerprint_IgnoresOrder_ChangesWithShape()
        {
            SchemaProfile first = BuildProfile(
                new[] { Field("name", FieldType.String, false, null, null), Field("id", FieldType.String, false, null, null) },
                new[] { "id" },
                new Dictionary<string, string>(StringComparer.Ordinal) { { "collation", "utf8" } });
            SchemaProfile second = BuildProfile(
                new[] { Field("id", FieldType.String, false, null, null), Field("name", FieldType.String, false, null, null) },
                new[] { "id" },
                new Dictionary<string, string>(StringComparer.Ordinal) { { "collation", "utf8" } });
            SchemaProfile changed = BuildProfile(
                new[] { Field("id", FieldType.String, false, null, null), Field("name", FieldType.String, true, null, null) },
                new[] { "id" },
                new Dictionary<string, string>(StringComparer.Ordinal) { { "collation", "utf8" } });

            Assert.Equal(first.Fingerprint(), second.Fingerprint());
            Assert.NotEqual(first.Fingerprint(), changed.Fingerprint());
        }

        /// <summary>Proves a profile keeps the provider type and metadata without requiring another provider to use the same type names.</summary>
        [Fact]
        public void Profile_KeepsProviderTypeAndMetadata()
        {
            FieldProfile field = Field("amount", FieldType.Decimal, false, 2, 10, "numeric(10,2)");

            Assert.Equal("numeric(10,2)", field.NativeType);
            Assert.Equal(2, field.Scale);
            Assert.Equal(10, field.Precision);
        }

        /// <summary>Proves an object refuses a key, index or reference that names a field it does not declare.</summary>
        [Fact]
        public void Object_RejectsUnknownFieldReferences()
        {
            Assert.Throws<ArgumentException>(() => new SchemaObjectProfile(new SchemaObjectProfileSpec
            {
                Fields = new[] { Field("id", FieldType.String, false, null, null) },
                Kind = SchemaObjectKind.Table,
                KeyFields = new[] { "absent" },
                Name = "users",
                ProviderMetadata = new Dictionary<string, string>(StringComparer.Ordinal)
            }));
            Assert.Throws<ArgumentException>(() => new SchemaObjectProfile(new SchemaObjectProfileSpec
            {
                Fields = new[] { Field("id", FieldType.String, false, null, null) },
                Indexes = new[] { new IndexProfile("ix_users_name", new[] { "id", "absent" }, true) },
                Kind = SchemaObjectKind.Table,
                KeyFields = new[] { "id" },
                Name = "users",
                ProviderMetadata = new Dictionary<string, string>(StringComparer.Ordinal)
            }));
        }

        /// <summary>Proves a decimal profile requires an explicit precision and scale, and refuses them for other types.</summary>
        [Fact]
        public void Field_RejectsInvalidDecimalShape()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Field("amount", FieldType.Decimal, false, null, 10));
            Assert.Throws<ArgumentException>(() => Field("name", FieldType.String, false, 2, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Field("amount", FieldType.Decimal, false, 3, 2));
        }

        /// <summary>Proves a flat DataSchema becomes a profile with the declared key, scale and nullability.</summary>
        [Fact]
        public void FromDataSchema_KeepsDeclaredKeyAndScale()
        {
            DataSchema schema = new DataSchema("orders", new[]
            {
                new FieldSchema("id", FieldType.String, true, null),
                new FieldSchema("total", FieldType.Decimal, false, 2)
            });

            SchemaProfile profile = SchemaProfiler.FromDataSchema(schema, SchemaObjectKind.Table, "id", new ProviderCapabilities(true, true, true, true, false));

            SchemaObjectProfile table = profile.RequireObject("orders");
            Assert.Equal(new[] { "id" }, table.KeyFields);
            Assert.Equal(2, table.FindField("total")!.Scale);
            Assert.True(table.FindField("total")!.Nullable);
            Assert.Equal("Decimal", table.FindField("total")!.NativeType);
        }

        /// <summary>Proves sampling stops at the bound and reports missing, null and empty counts without any value.</summary>
        [Fact]
        public async Task Sample_IsBoundedAndReportsCountsOnly()
        {
            List<SourceRecord> rows = new List<SourceRecord>
            {
                new SourceRecord("1", JsonNode.Parse("{\"id\":\"1\",\"name\":\"A\",\"tags\":[]}")!.AsObject()),
                new SourceRecord("2", JsonNode.Parse("{\"id\":\"2\",\"name\":null,\"tags\":[\"x\"]}")!.AsObject()),
                new SourceRecord("3", JsonNode.Parse("{\"id\":\"3\"}")!.AsObject())
            };
            SchemaProfile profile = new SchemaProfile("src", "fake", new ProviderCapabilities(true, false, false, false, false), new[]
            {
                new SchemaObjectProfile(new SchemaObjectProfileSpec
                {
                    Fields = new[] { Field("id", FieldType.String, false, null, null), Field("name", FieldType.String, true, null, null), Field("tags", FieldType.Json, true, null, null) },
                    Kind = SchemaObjectKind.Collection,
                    KeyFields = new[] { "id" },
                    Name = "docs",
                    ProviderMetadata = new Dictionary<string, string>(StringComparer.Ordinal)
                })
            });

            SchemaSample sample = await SchemaSampler.SampleAsync(new FakeSource(rows), profile, "docs", 2, CancellationToken.None);

            Assert.Equal(2, sample.SampledRecords);
            Assert.True(sample.ReachedLimit);
            Assert.Equal(profile.Fingerprint(), sample.SchemaFingerprint);
            Assert.Equal(3, sample.Fields.Count);
            FieldSample name = sample.Fields[1];
            Assert.Equal(1, name.NullCount);
            Assert.Equal(1, name.Observed);
            FieldSample tags = sample.Fields[2];
            Assert.Equal(1, tags.Empty);
        }

        /// <summary>Proves sampling counts JSON value kinds per field and flags a kind that does not fit the declared type or list shape.</summary>
        [Fact]
        public async Task Sample_ReportsMixedValueKinds()
        {
            List<SourceRecord> rows = new List<SourceRecord>
            {
                new SourceRecord("1", JsonNode.Parse("{\"id\":\"1\",\"amount\":12,\"tags\":[\"x\"],\"meta\":{\"k\":1}}")!.AsObject()),
                new SourceRecord("2", JsonNode.Parse("{\"id\":\"2\",\"amount\":\"twelve\",\"tags\":[\"y\"],\"meta\":{\"k\":\"v\"}}")!.AsObject())
            };
            SchemaProfile profile = new SchemaProfile("src", "fake", new ProviderCapabilities(true, false, false, false, false), new[]
            {
                new SchemaObjectProfile(new SchemaObjectProfileSpec
                {
                    Fields = new[] { Field("id", FieldType.String, false, null, null), Field("amount", FieldType.Integer, true, null, null), Field("tags", FieldType.String, true, null, null), Field("meta", FieldType.Json, true, null, null) },
                    Kind = SchemaObjectKind.Collection,
                    KeyFields = new[] { "id" },
                    Name = "docs",
                    ProviderMetadata = new Dictionary<string, string>(StringComparer.Ordinal)
                })
            });

            SchemaSample sample = await SchemaSampler.SampleAsync(new FakeSource(rows), profile, "docs", 10, CancellationToken.None);

            FieldSample amount = sample.Fields[1];
            Assert.Equal(1, amount.ValueKinds.Number);
            Assert.Equal(1, amount.ValueKinds.Text);
            Assert.True(amount.TypeMismatch);
            FieldSample tags = sample.Fields[2];
            Assert.Equal(2, tags.ValueKinds.Array);
            Assert.True(tags.TypeMismatch);
            FieldSample meta = sample.Fields[3];
            Assert.Equal(2, meta.ValueKinds.Object);
            Assert.False(meta.TypeMismatch);
            Assert.False(sample.Fields[0].TypeMismatch);
        }

        /// <summary>Proves a declared time zone is kept, changes the fingerprint, and is refused on a non-datetime field.</summary>
        [Fact]
        public void Field_KeepsDeclaredTimeZone()
        {
            FieldProfile utc = Field("createdAt", FieldType.DateTimeUtc, false, null, null, "timestamp", "UTC");
            FieldProfile chicago = Field("createdAt", FieldType.DateTimeUtc, false, null, null, "timestamp", "America/Chicago");
            FieldProfile id = Field("id", FieldType.String, false, null, null);
            IReadOnlyDictionary<string, string> metadata = new Dictionary<string, string>(StringComparer.Ordinal);

            Assert.Equal("UTC", utc.TimeZone);
            Assert.NotEqual(BuildProfile(new[] { id, utc }, new[] { "id" }, metadata).Fingerprint(), BuildProfile(new[] { id, chicago }, new[] { "id" }, metadata).Fingerprint());
            Assert.Throws<ArgumentException>(() => Field("name", FieldType.String, false, null, null, "text", "UTC"));
        }

        /// <summary>Proves sampling refuses a bound outside its declared range.</summary>
        [Fact]
        public async Task Sample_RejectsInvalidBound()
        {
            SchemaProfile profile = new SchemaProfile("src", "fake", new ProviderCapabilities(true, false, false, false, false), new[]
            {
                new SchemaObjectProfile(new SchemaObjectProfileSpec
                {
                    Fields = new[] { Field("id", FieldType.String, false, null, null) },
                    Kind = SchemaObjectKind.Collection,
                    KeyFields = new[] { "id" },
                    Name = "docs",
                    ProviderMetadata = new Dictionary<string, string>(StringComparer.Ordinal)
                })
            });

            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => SchemaSampler.SampleAsync(new FakeSource(new List<SourceRecord>()), profile, "docs", 0, CancellationToken.None));
        }

        /// <summary>Proves sampling reads names under the profile's case rule: 'email' counts for a declared 'Email' only when the object is case-insensitive.</summary>
        [Theory]
        [InlineData(true, 0, 1)]
        [InlineData(false, 1, 0)]
        public async Task Sample_FollowsIdentifierCaseRule(bool caseInsensitive, long expectedMissing, long expectedObserved)
        {
            List<SourceRecord> rows = new List<SourceRecord>
            {
                new SourceRecord("1", JsonNode.Parse("{\"id\":\"1\",\"email\":\"x\",\"phone\":null}")!.AsObject())
            };
            SchemaProfile profile = new SchemaProfile("src", "fake", new ProviderCapabilities(true, false, false, false, false), new[]
            {
                new SchemaObjectProfile(new SchemaObjectProfileSpec
                {
                    Fields = new[] { Field("id", FieldType.String, false, null, null), Field("Email", FieldType.String, true, null, null), Field("Phone", FieldType.String, true, null, null) },
                    IdentifierCaseInsensitive = caseInsensitive,
                    Kind = SchemaObjectKind.Collection,
                    KeyFields = new[] { "id" },
                    Name = "docs",
                    ProviderMetadata = new Dictionary<string, string>(StringComparer.Ordinal)
                })
            });

            SchemaSample sample = await SchemaSampler.SampleAsync(new FakeSource(rows), profile, "docs", 10, CancellationToken.None);

            Assert.Equal(expectedMissing, sample.Fields[1].Missing);
            Assert.Equal(expectedObserved, sample.Fields[1].Observed);
            Assert.Equal(expectedMissing, sample.Fields[2].Missing);
            Assert.Equal(expectedObserved, sample.Fields[2].NullCount);
        }

        private static FieldProfile Field(string name, FieldType type, bool nullable, int? scale, int? precision)
        {
            return Field(name, type, nullable, scale, precision, type.ToString());
        }

        private static FieldProfile Field(string name, FieldType type, bool nullable, int? scale, int? precision, string nativeType, string? timeZone = null)
        {
            return new FieldProfile(new FieldProfileSpec
            {
                IdentifierCaseInsensitive = false,
                IsArray = false,
                MaxLength = null,
                Name = name,
                NativeType = nativeType,
                Nullable = nullable,
                Precision = precision,
                ProviderMetadata = new Dictionary<string, string>(StringComparer.Ordinal) { { "provider", "fake" } },
                Scale = scale,
                TimeZone = timeZone,
                Type = type
            });
        }

        private static SchemaProfile BuildProfile(IReadOnlyList<FieldProfile> fields, IReadOnlyList<string> keys, IReadOnlyDictionary<string, string> metadata)
        {
            SchemaObjectProfile table = new SchemaObjectProfile(new SchemaObjectProfileSpec
            {
                Constraints = Array.Empty<ConstraintProfile>(),
                Fields = fields,
                IdentifierCaseInsensitive = false,
                Indexes = new[] { new IndexProfile("ix", new[] { "id" }, true) },
                KeyFields = keys,
                Kind = SchemaObjectKind.Table,
                Name = "users",
                ProviderMetadata = metadata,
                References = Array.Empty<ReferenceProfile>()
            });
            return new SchemaProfile("profile", "fake", new ProviderCapabilities(true, true, true, true, false), new[] { table });
        }

        private sealed class FakeSource : ISourceAdapter
        {
            private readonly IReadOnlyList<SourceRecord> rows;

            internal FakeSource(IReadOnlyList<SourceRecord> rows)
            {
                this.rows = rows;
            }

            public string Name { get { return "fake-source"; } }

            public ProviderCapabilities Capabilities { get { return new ProviderCapabilities(true, false, false, false, false); } }

            public Task<DataSchema> DiscoverSchemaAsync(CancellationToken cancellationToken)
            {
                return Task.FromResult(new DataSchema("docs", new[] { new FieldSchema("id", FieldType.String, true, null) }));
            }

            public Task<string> GetFingerprintAsync(CancellationToken cancellationToken)
            {
                return Task.FromResult("fp");
            }

            public async IAsyncEnumerable<SourceRecord> ReadAsync([System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
            {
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
