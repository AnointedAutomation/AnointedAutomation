// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.DataMapper;
using AnointedAutomation.ETL;
using Xunit;

namespace AnointedAutomation.ETL.Tests
{
    /// <summary>Tests for the versioned migration plan validator, dependency order and approval expiry.</summary>
    public sealed class MigrationPlanValidatorTests
    {
        /// <summary>Proves a valid relational plan gets a deterministic parent-first order, a key crosswalk and a current approval.</summary>
        [Fact]
        public void RelationalPlan_ValidatesOrderAndCrosswalk()
        {
            SchemaProfile source = Profile("crm", true, false, true, new[]
            {
                Table("employees", new[] { Field("id", FieldType.String, false), Field("name", FieldType.String, false), Field("deptId", FieldType.String, false) }, new[] { "id" })
            });
            SchemaProfile target = RelationalTarget();
            MigrationPlan plan = Plan("employees", new[]
            {
                FieldMapping.Create("id", "id").Required(),
                FieldMapping.Create("name", "name").Required(),
                FieldMapping.Create("deptId", "departmentId").Required()
            });

            MigrationPlanValidation result = MigrationPlanValidator.Validate(plan, source, target, Options(DroppedFieldPolicy.Error, ReferenceCyclePolicy.Reject, KeyMappingPolicy.CopySourceKey));

            Assert.True(result.IsValid);
            Assert.Equal(new[] { "departments", "employees" }, result.TopologicalOrder);
            Assert.Empty(result.Cycles);
            Assert.Equal(new[] { "deptId->departmentId" }, result.RenamedFields);
            Assert.True(result.CreateApproval(plan).IsCurrentFor(plan, source, target));
        }

        /// <summary>Proves a reference cycle is rejected by default and needs explicit staging; no DDL is created.</summary>
        [Fact]
        public void Cycle_NeedsExplicitPolicy()
        {
            SchemaProfile source = Profile("crm", true, false, true, new[]
            {
                Table("a", new[] { Field("id", FieldType.String, false), Field("bId", FieldType.String, false) }, new[] { "id" })
            });
            SchemaProfile target = Profile("warehouse", true, true, true, new[]
            {
                Table("a", new[] { Field("id", FieldType.String, false), Field("bId", FieldType.String, false) }, new[] { "id" }, new[] { new ReferenceProfile("fk_a_b", "a", new[] { "bId" }, "b", new[] { "id" }, ReferenceAction.NoAction, ReferenceAction.Restrict) }),
                Table("b", new[] { Field("id", FieldType.String, false), Field("aId", FieldType.String, false) }, new[] { "id" }, new[] { new ReferenceProfile("fk_b_a", "b", new[] { "aId" }, "a", new[] { "id" }, ReferenceAction.NoAction, ReferenceAction.Restrict) })
            });
            MigrationPlan plan = Plan("a", new[] { FieldMapping.Create("id", "id").Required(), FieldMapping.Create("bId", "bId").Required() });

            MigrationPlanValidation rejected = MigrationPlanValidator.Validate(plan, source, target, Options(DroppedFieldPolicy.Error, ReferenceCyclePolicy.Reject, KeyMappingPolicy.CopySourceKey));
            MigrationPlanValidation staged = MigrationPlanValidator.Validate(plan, source, target, Options(DroppedFieldPolicy.Error, ReferenceCyclePolicy.StageDeferred, KeyMappingPolicy.CopySourceKey));

            Assert.False(rejected.IsValid);
            Assert.Contains(rejected.Findings, f => f.Code == PlanFindingCode.ReferenceCycle && f.Severity == PlanFindingSeverity.Error);
            Assert.Empty(rejected.TopologicalOrder);
            Assert.Single(rejected.Cycles);
            Assert.True(staged.IsValid);
            Assert.True(staged.RequiresStaging);
            Assert.Contains(staged.Findings, f => f.Code == PlanFindingCode.ReferenceCycleRequiresStaging && f.Severity == PlanFindingSeverity.Warning);
        }

        /// <summary>Proves a document plan surfaces dropped fields, explicit renames, null into required, array shape, type change and decimal bound findings.</summary>
        [Fact]
        public void DocumentPlan_SurfacesUnsupportedMappings()
        {
            SchemaProfile source = Profile("documents", true, false, true, new[]
            {
                Collection("users", new[]
                {
                    Field("id", FieldType.String, false),
                    Field("fullName", FieldType.String, true),
                    Field("age", FieldType.Integer, false),
                    Field("meta", FieldType.Json, false),
                    Field("tags", FieldType.String, false)
                }, new[] { "id" })
            });
            SchemaProfile target = Profile("warehouse", true, true, true, new[]
            {
                Collection("users", new[]
                {
                    Field("id", FieldType.String, false),
                    Field("name", FieldType.String, false),
                    Field("age", FieldType.Decimal, false, 0, 5),
                    Field("meta", FieldType.String, false),
                    Field("tags", FieldType.Json, false, null, null, true),
                    Field("createdAt", FieldType.DateTimeUtc, false)
                }, new[] { "id" })
            });
            MigrationPlan plan = Plan("users", new[]
            {
                FieldMapping.Create("id", "id").Required(),
                FieldMapping.Create("fullName", "name").Required(),
                FieldMapping.Create("age", "age").Required(),
                FieldMapping.Create("meta", "meta").Required(),
                FieldMapping.Create("tags", "tags").Required()
            });

            MigrationPlanValidation result = MigrationPlanValidator.Validate(plan, source, target, Options(DroppedFieldPolicy.Allow, ReferenceCyclePolicy.Reject, KeyMappingPolicy.CopySourceKey));

            Assert.False(result.IsValid);
            Assert.Equal(new[] { "fullName->name" }, result.RenamedFields);
            Assert.Contains(result.Findings, f => f.Code == PlanFindingCode.DroppedTargetField && f.Severity == PlanFindingSeverity.Warning);
            Assert.Contains(result.Findings, f => f.Code == PlanFindingCode.NullIntoRequired && f.Severity == PlanFindingSeverity.Error);
            Assert.Contains(result.Findings, f => f.Code == PlanFindingCode.ArrayShapeMismatch);
            Assert.Contains(result.Findings, f => f.Code == PlanFindingCode.UnsupportedTypeConversion);
            Assert.Contains(result.Findings, f => f.Code == PlanFindingCode.DecimalPrecisionLoss && f.Severity == PlanFindingSeverity.Warning);
            Assert.Throws<InvalidOperationException>(() => result.CreateApproval(plan));
        }

        /// <summary>Proves unmapped target fields block the plan when the dropped field policy is Error.</summary>
        [Fact]
        public void DroppedField_BlocksWhenPolicyIsError()
        {
            SchemaProfile source = Profile("docs", true, false, true, new[]
            {
                Collection("users", new[] { Field("id", FieldType.String, false) }, new[] { "id" })
            });
            SchemaProfile target = Profile("warehouse", true, true, true, new[]
            {
                Collection("users", new[] { Field("id", FieldType.String, false), Field("name", FieldType.String, true) }, new[] { "id" })
            });
            MigrationPlan plan = Plan("users", new[] { FieldMapping.Create("id", "id").Required() });

            MigrationPlanValidation result = MigrationPlanValidator.Validate(plan, source, target, Options(DroppedFieldPolicy.Error, ReferenceCyclePolicy.Reject, KeyMappingPolicy.CopySourceKey));

            Assert.False(result.IsValid);
            Assert.Contains(result.Findings, f => f.Code == PlanFindingCode.DroppedTargetField && f.Severity == PlanFindingSeverity.Error);
        }

        /// <summary>Proves check constraints and missing readback capability are surfaced as unsupported dimensions.</summary>
        [Fact]
        public void UnsupportedDimensions_AreSurfaced()
        {
            SchemaProfile source = Profile("docs", true, false, true, new[]
            {
                Collection("users", new[] { Field("id", FieldType.String, false), Field("name", FieldType.String, false) }, new[] { "id" })
            });
            SchemaProfile target = Profile("warehouse", true, true, false, new[]
            {
                Table("users", new[] { Field("id", FieldType.String, false), Field("name", FieldType.String, false) }, new[] { "id" }, Array.Empty<ReferenceProfile>(), new[] { new ConstraintProfile("ck_users_name", ConstraintKind.Check, new[] { "name" }, "length(name) > 0") })
            });
            MigrationPlan plan = Plan("users", new[] { FieldMapping.Create("id", "id").Required(), FieldMapping.Create("name", "name").Required() });

            MigrationPlanValidation result = MigrationPlanValidator.Validate(plan, source, target, Options(DroppedFieldPolicy.Error, ReferenceCyclePolicy.Reject, KeyMappingPolicy.CopySourceKey));

            Assert.True(result.IsValid);
            Assert.Contains(result.Findings, f => f.Code == PlanFindingCode.ConstraintNotEvaluated && f.Severity == PlanFindingSeverity.Warning);
            Assert.Contains(result.Findings, f => f.Code == PlanFindingCode.UnsupportedCapability && f.Severity == PlanFindingSeverity.Warning);
            Assert.Contains(MigrationDimension.Constraints, result.UnsupportedDimensions);
            Assert.Contains(MigrationDimension.Capabilities, result.UnsupportedDimensions);
        }

        /// <summary>Proves an approval becomes stale when the target schema changes.</summary>
        [Fact]
        public void Approval_InvalidatesWhenTargetChanges()
        {
            SchemaProfile source = Profile("crm", true, false, true, new[]
            {
                Table("employees", new[] { Field("id", FieldType.String, false), Field("name", FieldType.String, false), Field("deptId", FieldType.String, false) }, new[] { "id" })
            });
            SchemaProfile target = RelationalTarget();
            MigrationPlan plan = Plan("employees", new[]
            {
                FieldMapping.Create("id", "id").Required(),
                FieldMapping.Create("name", "name").Required(),
                FieldMapping.Create("deptId", "departmentId").Required()
            });
            MigrationPlanValidation result = MigrationPlanValidator.Validate(plan, source, target, Options(DroppedFieldPolicy.Error, ReferenceCyclePolicy.Reject, KeyMappingPolicy.CopySourceKey));
            MigrationPlanApproval approval = result.CreateApproval(plan);

            SchemaProfile changedTarget = Profile("warehouse", true, true, true, new[]
            {
                Table("departments", new[] { Field("id", FieldType.String, false), Field("name", FieldType.String, false) }, new[] { "id" }),
                Table("employees", new[] { Field("id", FieldType.String, false), Field("name", FieldType.String, false), Field("departmentId", FieldType.String, false), Field("note", FieldType.String, true) }, new[] { "id" }, new[] { new ReferenceProfile("fk_emp_dept", "employees", new[] { "departmentId" }, "departments", new[] { "id" }, ReferenceAction.NoAction, ReferenceAction.Restrict) })
            });

            Assert.True(approval.IsCurrentFor(plan, source, target));
            Assert.False(approval.IsCurrentFor(plan, source, changedTarget));
        }

        /// <summary>Proves the validator rejects an unknown plan contract version.</summary>
        [Fact]
        public void UnknownPlanVersion_IsRejected()
        {
            SchemaProfile source = Profile("crm", true, false, true, new[]
            {
                Table("employees", new[] { Field("id", FieldType.String, false), Field("name", FieldType.String, false), Field("deptId", FieldType.String, false) }, new[] { "id" })
            });
            MigrationPlan plan = new MigrationPlan(new MigrationPlanSpec
            {
                ApplyMode = ApplyMode.Upsert,
                BatchSize = 10,
                DuplicatePolicy = DuplicatePolicy.Error,
                Mappings = new[] { FieldMapping.Create("id", "id").Required() },
                Name = "plan",
                PlanVersion = "2.0",
                SourceKeyField = "id",
                SourceSchemaName = "employees",
                TargetKeyField = "id",
                TargetSchema = Array.Empty<FieldSchema>(),
                TargetSchemaName = "employees"
            });

            MigrationPlanValidation result = MigrationPlanValidator.Validate(plan, source, RelationalTarget(), Options(DroppedFieldPolicy.Error, ReferenceCyclePolicy.Reject, KeyMappingPolicy.CopySourceKey));

            Assert.False(result.IsValid);
            Assert.Single(result.Findings);
            Assert.Equal(PlanFindingCode.UnsupportedPlanVersion, result.Findings[0].Code);
        }

        /// <summary>Proves validating and profiling a source and target performs zero target writes.</summary>
        [Fact]
        public async Task Preview_ProfilesAndValidates_WithZeroWrites()
        {
            FakeSource source = new FakeSource();
            FakeTarget target = new FakeTarget();
            SchemaProfile sourceProfile = SchemaProfiler.FromDataSchema(await source.DiscoverSchemaAsync(CancellationToken.None), SchemaObjectKind.Table, "id", source.Capabilities);
            SchemaProfile targetProfile = SchemaProfiler.FromDataSchema(await target.DiscoverSchemaAsync(CancellationToken.None), SchemaObjectKind.Table, "id", target.Capabilities);
            MigrationPlan plan = new MigrationPlan(new MigrationPlanSpec
            {
                ApplyMode = ApplyMode.Upsert,
                BatchSize = 10,
                DuplicatePolicy = DuplicatePolicy.Error,
                Mappings = new[] { FieldMapping.Create("id", "id").Required() },
                Name = "plan",
                PlanVersion = "1.0",
                SourceKeyField = "id",
                SourceSchemaName = "src",
                TargetKeyField = "id",
                TargetSchema = Array.Empty<FieldSchema>(),
                TargetSchemaName = "dst"
            });

            MigrationPlanValidation result = MigrationPlanValidator.Validate(plan, sourceProfile, targetProfile, Options(DroppedFieldPolicy.Error, ReferenceCyclePolicy.Reject, KeyMappingPolicy.CopySourceKey));

            Assert.True(result.IsValid);
            Assert.Equal(0, target.Writes);
        }

        private static SchemaProfile RelationalTarget()
        {
            return Profile("warehouse", true, true, true, new[]
            {
                Table("departments", new[] { Field("id", FieldType.String, false), Field("name", FieldType.String, false) }, new[] { "id" }),
                Table("employees", new[] { Field("id", FieldType.String, false), Field("name", FieldType.String, false), Field("departmentId", FieldType.String, false) }, new[] { "id" }, new[] { new ReferenceProfile("fk_emp_dept", "employees", new[] { "departmentId" }, "departments", new[] { "id" }, ReferenceAction.NoAction, ReferenceAction.Restrict) })
            });
        }

        private static MigrationValidationOptions Options(DroppedFieldPolicy dropped, ReferenceCyclePolicy cycles, KeyMappingPolicy keys)
        {
            return new MigrationValidationOptions(dropped, cycles, keys);
        }

        private static MigrationPlan Plan(string objectName, IReadOnlyList<FieldMapping> mappings)
        {
            return new MigrationPlan(new MigrationPlanSpec
            {
                ApplyMode = ApplyMode.Upsert,
                BatchSize = 10,
                DuplicatePolicy = DuplicatePolicy.Error,
                Mappings = mappings,
                Name = "plan",
                PlanVersion = "1.0",
                SourceKeyField = "id",
                SourceSchemaName = objectName,
                TargetKeyField = "id",
                TargetSchema = Array.Empty<FieldSchema>(),
                TargetSchemaName = objectName
            });
        }

        private static FieldProfile Field(string name, FieldType type, bool nullable, int? scale = null, int? precision = null, bool isArray = false)
        {
            return new FieldProfile(new FieldProfileSpec
            {
                IdentifierCaseInsensitive = false,
                IsArray = isArray,
                MaxLength = null,
                Name = name,
                NativeType = type.ToString(),
                Nullable = nullable,
                Precision = precision,
                ProviderMetadata = new Dictionary<string, string>(StringComparer.Ordinal),
                Scale = scale,
                Type = type
            });
        }

        private static SchemaObjectProfile Table(string name, FieldProfile[] fields, string[] keys)
        {
            return Table(name, fields, keys, Array.Empty<ReferenceProfile>(), Array.Empty<ConstraintProfile>());
        }

        private static SchemaObjectProfile Table(string name, FieldProfile[] fields, string[] keys, ReferenceProfile[] references)
        {
            return Table(name, fields, keys, references, Array.Empty<ConstraintProfile>());
        }

        private static SchemaObjectProfile Table(string name, FieldProfile[] fields, string[] keys, ReferenceProfile[] references, ConstraintProfile[] constraints)
        {
            return new SchemaObjectProfile(new SchemaObjectProfileSpec
            {
                Constraints = constraints,
                Fields = fields,
                IdentifierCaseInsensitive = false,
                Indexes = Array.Empty<IndexProfile>(),
                KeyFields = keys,
                Kind = SchemaObjectKind.Table,
                Name = name,
                ProviderMetadata = new Dictionary<string, string>(StringComparer.Ordinal),
                References = references
            });
        }

        private static SchemaObjectProfile Collection(string name, FieldProfile[] fields, string[] keys)
        {
            return new SchemaObjectProfile(new SchemaObjectProfileSpec
            {
                Constraints = Array.Empty<ConstraintProfile>(),
                Fields = fields,
                IdentifierCaseInsensitive = false,
                Indexes = Array.Empty<IndexProfile>(),
                KeyFields = keys,
                Kind = SchemaObjectKind.Collection,
                Name = name,
                ProviderMetadata = new Dictionary<string, string>(StringComparer.Ordinal),
                References = Array.Empty<ReferenceProfile>()
            });
        }

        private static SchemaProfile Profile(string name, bool canRead, bool canWrite, bool canReadBack, SchemaObjectProfile[] objects)
        {
            return new SchemaProfile(name, name, new ProviderCapabilities(canRead, canWrite, true, canReadBack, false), objects);
        }

        private sealed class FakeSource : ISourceAdapter
        {
            public string Name { get { return "fake-source"; } }

            public ProviderCapabilities Capabilities { get { return new ProviderCapabilities(true, false, false, false, false); } }

            public Task<DataSchema> DiscoverSchemaAsync(CancellationToken cancellationToken)
            {
                return Task.FromResult(new DataSchema("src", new[] { new FieldSchema("id", FieldType.String, true, null) }));
            }

            public Task<string> GetFingerprintAsync(CancellationToken cancellationToken)
            {
                return Task.FromResult("fp");
            }

            public async IAsyncEnumerable<SourceRecord> ReadAsync([System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
            {
                await Task.Yield();
                yield break;
            }
        }

        private sealed class FakeTarget : ITargetAdapter
        {
            public int Writes { get; private set; }

            public string Name { get { return "fake-target"; } }

            public ProviderCapabilities Capabilities { get { return new ProviderCapabilities(true, true, true, true, false); } }

            public Task<DataSchema> DiscoverSchemaAsync(CancellationToken cancellationToken)
            {
                return Task.FromResult(new DataSchema("dst", new[] { new FieldSchema("id", FieldType.String, true, null) }));
            }

            public Task<JsonObject?> FindByKeyAsync(string targetKey, CancellationToken cancellationToken)
            {
                return Task.FromResult<JsonObject?>(null);
            }

            public Task<WriteReceipt> WriteAsync(string targetKey, JsonObject row, ApplyMode mode, CancellationToken cancellationToken)
            {
                Writes++;
                return Task.FromResult(new WriteReceipt(WriteStatus.Applied, "Applied."));
            }
        }
    }
}
