// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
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
            EmployeesMigration migration = ValidEmployeesMigration(RelationalTarget());

            Assert.True(migration.Validation.IsValid);
            Assert.Equal(new[] { "departments", "employees" }, migration.Validation.TopologicalOrder);
            Assert.Empty(migration.Validation.Cycles);
            Assert.Equal(new[] { "deptId->departmentId" }, migration.Validation.RenamedFields);
            Assert.True(migration.Validation.CreateApproval(migration.PlanDefinition).IsCurrentFor(migration.PlanDefinition, migration.Source, migration.Target));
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
            EmployeesMigration migration = ValidEmployeesMigration(RelationalTarget());
            MigrationPlanApproval approval = migration.Validation.CreateApproval(migration.PlanDefinition);

            SchemaProfile changedTarget = Profile("warehouse", true, true, true, new[]
            {
                Table("departments", new[] { Field("id", FieldType.String, false), Field("name", FieldType.String, false) }, new[] { "id" }),
                Table("employees", new[] { Field("id", FieldType.String, false), Field("name", FieldType.String, false), Field("departmentId", FieldType.String, false), Field("note", FieldType.String, true) }, new[] { "id" }, new[] { new ReferenceProfile("fk_emp_dept", "employees", new[] { "departmentId" }, "departments", new[] { "id" }, ReferenceAction.NoAction, ReferenceAction.Restrict) })
            });

            Assert.True(approval.IsCurrentFor(migration.PlanDefinition, migration.Source, migration.Target));
            Assert.False(approval.IsCurrentFor(migration.PlanDefinition, migration.Source, changedTarget));
        }

        /// <summary>Proves a declared time zone difference is an error without an explicit converter and a warning with one.</summary>
        [Fact]
        public void TimeZoneMismatch_NeedsExplicitConverter()
        {
            SchemaProfile source = Profile("crm", true, false, true, new[]
            {
                Table("employees", new[] { Field("id", FieldType.String, false), Field("createdAt", FieldType.DateTimeUtc, false, null, null, false, "UTC") }, new[] { "id" })
            });
            SchemaProfile target = Profile("warehouse", true, true, true, new[]
            {
                Table("employees", new[] { Field("id", FieldType.String, false), Field("createdAt", FieldType.DateTimeUtc, false, null, null, false, "America/Chicago") }, new[] { "id" })
            });
            MigrationPlan withoutConverter = Plan("employees", new[] { FieldMapping.Create("id", "id").Required(), FieldMapping.Create("createdAt", "createdAt").Required() });
            MigrationPlan withConverter = Plan("employees", new[] { FieldMapping.Create("id", "id").Required(), FieldMapping.Create("createdAt", "createdAt").Required().WithConverter(new PassThroughConverter()) });

            MigrationPlanValidation rejected = MigrationPlanValidator.Validate(withoutConverter, source, target, Options(DroppedFieldPolicy.Error, ReferenceCyclePolicy.Reject, KeyMappingPolicy.CopySourceKey));
            MigrationPlanValidation converted = MigrationPlanValidator.Validate(withConverter, source, target, Options(DroppedFieldPolicy.Error, ReferenceCyclePolicy.Reject, KeyMappingPolicy.CopySourceKey));

            Assert.False(rejected.IsValid);
            Assert.Contains(rejected.Findings, f => f.Code == PlanFindingCode.TimeZoneConversion && f.Severity == PlanFindingSeverity.Error && f.Dimension == MigrationDimension.TimeZone);
            Assert.True(converted.IsValid);
            Assert.Contains(converted.Findings, f => f.Code == PlanFindingCode.TimeZoneConversion && f.Severity == PlanFindingSeverity.Warning);
            Assert.Contains(MigrationDimension.TimeZone, converted.UnsupportedDimensions);
        }

        /// <summary>Proves a case-insensitive target counts a mapping by its own identifier rule, so a differently cased mapping is not reported as dropped or unmapped.</summary>
        [Fact]
        public void CaseInsensitiveTarget_CountsMappedFields()
        {
            SchemaProfile source = Profile("docs", true, false, true, new[]
            {
                Collection("users", new[] { Field("id", FieldType.String, false), Field("email", FieldType.String, false) }, new[] { "id" })
            });
            SchemaProfile target = Profile("warehouse", true, true, true, new[]
            {
                CaseInsensitiveTable("users", new[] { Field("id", FieldType.String, false), Field("email", FieldType.String, false) }, new[] { "id" })
            });
            MigrationPlan plan = Plan("users", new[] { FieldMapping.Create("id", "ID").Required(), FieldMapping.Create("email", "Email").Required() });

            MigrationPlanValidation result = MigrationPlanValidator.Validate(plan, source, target, Options(DroppedFieldPolicy.Error, ReferenceCyclePolicy.Reject, KeyMappingPolicy.CopySourceKey));

            Assert.True(result.IsValid);
            Assert.DoesNotContain(result.Findings, f => f.Code == PlanFindingCode.DroppedTargetField);
            Assert.DoesNotContain(result.Findings, f => f.Code == PlanFindingCode.MissingKeyCrosswalk);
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

        /// <summary>Proves decimal into decimal compares integer digits (precision minus scale): DECIMAL(10,2) holds 8, so a target with 7 or 6 loses range and one with 8 does not.</summary>
        [Theory]
        [InlineData(10, 4, true)]
        [InlineData(11, 4, true)]
        [InlineData(12, 4, false)]
        [InlineData(10, 2, false)]
        public void DecimalIntoDecimal_ComparesIntegerDigits(int targetPrecision, int targetScale, bool expectLoss)
        {
            MigrationPlanValidation result = ValidateAmount(Field("amount", FieldType.Decimal, false, 2, 10), Field("amount", FieldType.Decimal, false, targetScale, targetPrecision));

            Assert.Equal(expectLoss, result.Findings.Any(f => f.Code == PlanFindingCode.DecimalPrecisionLoss && f.Severity == PlanFindingSeverity.Error));
            Assert.DoesNotContain(result.Findings, f => f.Code == PlanFindingCode.DecimalScaleLoss);
        }

        /// <summary>Proves integer into decimal warns unless the target holds 19 integer digits: DECIMAL(19,4) holds 15, DECIMAL(22,4) 18, DECIMAL(23,4) 19.</summary>
        [Theory]
        [InlineData(19, 4, true)]
        [InlineData(22, 4, true)]
        [InlineData(23, 4, false)]
        [InlineData(19, 0, false)]
        [InlineData(18, 0, true)]
        public void IntegerIntoDecimal_NeedsNineteenIntegerDigits(int targetPrecision, int targetScale, bool expectWarning)
        {
            MigrationPlanValidation result = ValidateAmount(Field("amount", FieldType.Integer, false), Field("amount", FieldType.Decimal, false, targetScale, targetPrecision));

            Assert.Equal(expectWarning, result.Findings.Any(f => f.Code == PlanFindingCode.DecimalPrecisionLoss && f.Severity == PlanFindingSeverity.Warning));
            Assert.DoesNotContain(result.Findings, f => f.Code == PlanFindingCode.DecimalPrecisionUnknown);
        }

        /// <summary>Proves integer into a decimal with no declared precision is reported as unknown, not as safe.</summary>
        [Fact]
        public void IntegerIntoDecimal_UndeclaredPrecisionIsUnknown()
        {
            MigrationPlanValidation result = ValidateAmount(Field("amount", FieldType.Integer, false), Field("amount", FieldType.Decimal, false, 2));

            Assert.Contains(result.Findings, f => f.Code == PlanFindingCode.DecimalPrecisionUnknown && f.Severity == PlanFindingSeverity.Warning);
            Assert.DoesNotContain(result.Findings, f => f.Code == PlanFindingCode.DecimalPrecisionLoss);
        }

        /// <summary>Proves the key crosswalk matches the source key under the source object's case rule, so 'Id' maps the key 'id' on a case-insensitive source.</summary>
        [Fact]
        public void KeyCrosswalk_FollowsSourceCaseRule()
        {
            SchemaProfile caseInsensitive = Profile("crm", true, false, true, new[] { CaseInsensitiveTable("users", new[] { Field("Id", FieldType.String, false) }, new[] { "Id" }) });
            SchemaProfile caseSensitive = Profile("crm", true, false, true, new[] { Table("users", new[] { Field("Id", FieldType.String, false) }, new[] { "Id" }) });
            SchemaProfile target = Profile("warehouse", true, true, true, new[] { Table("users", new[] { Field("id", FieldType.String, false) }, new[] { "id" }) });
            MigrationPlan plan = Plan("users", new[] { FieldMapping.Create("Id", "id").Required() });
            MigrationValidationOptions options = Options(DroppedFieldPolicy.Error, ReferenceCyclePolicy.Reject, KeyMappingPolicy.CopySourceKey);

            MigrationPlanValidation insensitive = MigrationPlanValidator.Validate(plan, caseInsensitive, target, options);
            MigrationPlanValidation sensitive = MigrationPlanValidator.Validate(plan, caseSensitive, target, options);

            Assert.DoesNotContain(insensitive.Findings, f => f.Code == PlanFindingCode.MissingKeyCrosswalk);
            Assert.Contains(sensitive.Findings, f => f.Code == PlanFindingCode.MissingKeyCrosswalk);
        }

        private static MigrationPlanValidation ValidateAmount(FieldProfile sourceAmount, FieldProfile targetAmount)
        {
            SchemaProfile source = Profile("crm", true, false, true, new[] { Table("orders", new[] { Field("id", FieldType.String, false), sourceAmount }, new[] { "id" }) });
            SchemaProfile target = Profile("warehouse", true, true, true, new[] { Table("orders", new[] { Field("id", FieldType.String, false), targetAmount }, new[] { "id" }) });
            MigrationPlan plan = Plan("orders", new[] { FieldMapping.Create("id", "id").Required(), FieldMapping.Create("amount", "amount").Required() });
            return MigrationPlanValidator.Validate(plan, source, target, Options(DroppedFieldPolicy.Error, ReferenceCyclePolicy.Reject, KeyMappingPolicy.CopySourceKey));
        }

        private static SchemaProfile EmployeesSource()
        {
            return Profile("crm", true, false, true, new[]
            {
                Table("employees", new[] { Field("id", FieldType.String, false), Field("name", FieldType.String, false), Field("deptId", FieldType.String, false) }, new[] { "id" })
            });
        }

        private static MigrationPlan EmployeesPlan()
        {
            return Plan("employees", new[]
            {
                FieldMapping.Create("id", "id").Required(),
                FieldMapping.Create("name", "name").Required(),
                FieldMapping.Create("deptId", "departmentId").Required()
            });
        }

        private static EmployeesMigration ValidEmployeesMigration(SchemaProfile target)
        {
            SchemaProfile source = EmployeesSource();
            MigrationPlan plan = EmployeesPlan();
            MigrationPlanValidation validation = MigrationPlanValidator.Validate(plan, source, target, Options(DroppedFieldPolicy.Error, ReferenceCyclePolicy.Reject, KeyMappingPolicy.CopySourceKey));
            return new EmployeesMigration(source, target, plan, validation);
        }

        private static SchemaObjectProfile CaseInsensitiveTable(string name, FieldProfile[] fields, string[] keys)
        {
            return new SchemaObjectProfile(new SchemaObjectProfileSpec
            {
                Constraints = Array.Empty<ConstraintProfile>(),
                Fields = fields,
                IdentifierCaseInsensitive = true,
                Indexes = Array.Empty<IndexProfile>(),
                KeyFields = keys,
                Kind = SchemaObjectKind.Table,
                Name = name,
                ProviderMetadata = new Dictionary<string, string>(StringComparer.Ordinal),
                References = Array.Empty<ReferenceProfile>()
            });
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

        private static FieldProfile Field(string name, FieldType type, bool nullable, int? scale = null, int? precision = null, bool isArray = false, string? timeZone = null)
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
                TimeZone = timeZone,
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

        private sealed class EmployeesMigration
        {
            internal EmployeesMigration(SchemaProfile source, SchemaProfile target, MigrationPlan plan, MigrationPlanValidation validation)
            {
                Source = source;
                Target = target;
                PlanDefinition = plan;
                Validation = validation;
            }

            internal MigrationPlan PlanDefinition { get; }
            internal SchemaProfile Source { get; }
            internal SchemaProfile Target { get; }
            internal MigrationPlanValidation Validation { get; }
        }

        private sealed class PassThroughConverter : IValueConverter
        {
            public string Name { get { return "PassThroughConverter"; } }

            public ConversionResult Convert(JsonNode? value)
            {
                return ConversionResult.Success(value);
            }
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

            public Task AbortAsync(CancellationToken cancellationToken)
            {
                return Task.CompletedTask;
            }
        }
    }
}
