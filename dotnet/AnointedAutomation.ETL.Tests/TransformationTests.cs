// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.ETL;
using Xunit;

namespace AnointedAutomation.ETL.Tests
{
    /// <summary>Acceptance tests for typed business transformations and lookup joins.</summary>
    public sealed class TransformationTests
    {
        /// <summary>Proves a full recipe serializes and restores with the same hash, and that an unsupported version is rejected.</summary>
        [Fact]
        public void Recipe_SerializationRoundTrip_PreservesHashAndRejectsUnknownVersion()
        {
            TransformationRecipe recipe = BuildOrderRecipe();
            string json = recipe.ToJson();
            TransformationRecipe restored = TransformationRecipe.FromJson(json);

            Assert.Equal(recipe.ComputeHash(), restored.ComputeHash());
            Assert.Equal(TransformationRecipe.SupportedRecipeVersion, restored.PlanVersion);
            Assert.Equal(recipe.Steps!.Count, restored.Steps!.Count);
            Assert.Equal(json, restored.ToJson());

            TransformationRecipe unknownVersion = BuildOrderRecipe();
            unknownVersion.PlanVersion = "2.0";
            TransformationException error = Assert.Throws<TransformationException>(() => unknownVersion.Validate());
            Assert.Contains("2.0", error.Message, StringComparison.Ordinal);
        }

        /// <summary>Proves the synthetic supplier/customer/order tables are shaped with exact counts, Unicode, null/missing preservation and exact decimal values.</summary>
        [Fact]
        public async Task Orders_JoinCustomersAndSuppliers_ShapesDetailsAndReconcilesCounts()
        {
            List<JsonObject> orders = OrderRows();
            Dictionary<string, TransformationTable> tables = JoinedTables();
            TransformationRecipe recipe = BuildOrderRecipe();

            TransformationResult result = await TransformationEngine.RunAsync(recipe, orders, tables, new TransformationOptions(), CancellationToken.None);

            Assert.Equal(6, result.InputRows);
            Assert.Equal(5, result.OutputRows);
            Assert.Equal(5, result.Rows.Count);
            Assert.False(result.Spilled);

            TransformationStepCount filter = FindStep(result, "filter valid orders");
            Assert.Equal(6, filter.InputRows);
            Assert.Equal(4, filter.OutputRows);
            Assert.Equal(2, filter.FilteredRows);
            Assert.Equal(1, filter.IndeterminateRows);
            Assert.Equal(filter.InputRows, filter.OutputRows + filter.FilteredRows);

            TransformationStepCount customers = FindStep(result, "customers");
            Assert.Equal(4, customers.InputRows);
            Assert.Equal(4, customers.OutputRows);
            Assert.Equal(1, customers.UnmatchedLeftRows);

            TransformationStepCount suppliers = FindStep(result, "suppliers");
            Assert.Equal(4, suppliers.InputRows);
            Assert.Equal(5, suppliers.OutputRows);
            Assert.Equal(1, suppliers.UnmatchedLeftRows);
            Assert.Equal(1, suppliers.ExpandedRows);

            JsonObject first = result.Rows[0];
            Assert.Equal("0001", first["order_id"]!.GetValue<string>());
            Assert.Equal("C-01|SKU-001", first["order_ref"]!.GetValue<string>());
            Assert.Equal("Süd", first["region"]!.GetValue<string>());
            Assert.Equal("Zoë", first["customer_name"]!.GetValue<string>());
            Assert.Equal("Acme", first["supplier"]!.GetValue<string>());
            decimal firstPrice = decimal.Parse(first["unit_price"]!.ToJsonString(), CultureInfo.InvariantCulture);
            Assert.Equal(12.50m, firstPrice);
            Assert.Equal(2, firstPrice.Scale);

            JsonObject second = result.Rows[1];
            Assert.Equal("0001", second["order_id"]!.GetValue<string>());
            Assert.Equal("Beta", second["supplier"]!.GetValue<string>());

            JsonObject defaulted = result.Rows[4];
            Assert.Equal("0006", defaulted["order_id"]!.GetValue<string>());
            Assert.Equal("UNKNOWN", defaulted["region"]!.GetValue<string>());
            Assert.Equal("Müller", defaulted["customer_name"]!.GetValue<string>());
            Assert.Equal("Acme", defaulted["supplier"]!.GetValue<string>());

            JsonObject unmatched = result.Rows[3];
            Assert.Equal("0003", unmatched["order_id"]!.GetValue<string>());
            JsonNode? unmatchedCustomer;
            Assert.False(unmatched.TryGetPropertyValue("customer_name", out unmatchedCustomer));
            JsonNode? unmatchedSupplier;
            Assert.False(unmatched.TryGetPropertyValue("supplier", out unmatchedSupplier));

            FieldLineageEntry customerLineage = FindLineage(result, "customer_name");
            Assert.Contains("customers.name", customerLineage.SourceFields);
            Assert.Equal("rename customer fields", customerLineage.ProducedByStep);

            FieldLineageEntry supplierLineage = FindLineage(result, "sup_list_price");
            Assert.Contains("suppliers.list_price", supplierLineage.SourceFields);
        }

        /// <summary>Proves explicit casts preserve UTC instants, reject missing offsets and preserve explicit decimal scale.</summary>
        [Fact]
        public async Task Cast_PreservesUtcAndDecimalScale_AndRejectsLossOrMissingOffset()
        {
            DataSchema schema = new DataSchema("input", new FieldSchema[]
            {
                new FieldSchema("when", FieldType.String, true, null),
                new FieldSchema("price", FieldType.String, true, null)
            });
            TransformationRecipe recipe = new TransformationRecipe
            {
                PlanVersion = TransformationRecipe.SupportedRecipeVersion,
                Name = "cast-plan",
                SourceSchema = schema,
                Steps = new List<TransformationStep>
                {
                    CastStep("cast when", "when", FieldType.DateTimeUtc, null),
                    CastStep("cast price", "price", FieldType.Decimal, 2)
                }
            };
            List<JsonObject> rows = new List<JsonObject>
            {
                JsonNode.Parse("{\"when\":\"2026-01-02T03:04:05+02:00\",\"price\":\"12.5\"}")!.AsObject()
            };

            TransformationResult result = await TransformationEngine.RunAsync(recipe, rows, new TransformationOptions(), CancellationToken.None);

            Assert.Equal("2026-01-02T01:04:05.0000000Z", result.Rows[0]["when"]!.GetValue<string>());
            decimal price = decimal.Parse(result.Rows[0]["price"]!.ToJsonString(), CultureInfo.InvariantCulture);
            Assert.Equal(12.50m, price);
            Assert.Equal(2, price.Scale);

            List<JsonObject> noOffset = new List<JsonObject> { JsonNode.Parse("{\"when\":\"2026-01-02T03:04:05\",\"price\":\"12.50\"}")!.AsObject() };
            await Assert.ThrowsAsync<TransformationException>(() => TransformationEngine.RunAsync(recipe, noOffset, new TransformationOptions(), CancellationToken.None));

            TransformationRecipe lossy = new TransformationRecipe
            {
                PlanVersion = TransformationRecipe.SupportedRecipeVersion,
                Name = "lossy",
                SourceSchema = schema,
                Steps = new List<TransformationStep> { CastStep("cast lossy", "price", FieldType.Decimal, 1) }
            };
            List<JsonObject> precise = new List<JsonObject> { JsonNode.Parse("{\"when\":\"2026-01-02T03:04:05Z\",\"price\":\"12.55\"}")!.AsObject() };
            await Assert.ThrowsAsync<TransformationException>(() => TransformationEngine.RunAsync(lossy, precise, new TransformationOptions(), CancellationToken.None));
        }

        /// <summary>Proves Distinct removes duplicate rows, reports the removed count and keeps missing distinct from null.</summary>
        [Fact]
        public async Task Distinct_RemovesDuplicates_AndKeepsMissingApartFromNull()
        {
            DataSchema schema = new DataSchema("items", new FieldSchema[]
            {
                new FieldSchema("id", FieldType.String, true, null),
                new FieldSchema("code", FieldType.String, false, null)
            });
            TransformationRecipe recipe = new TransformationRecipe
            {
                PlanVersion = TransformationRecipe.SupportedRecipeVersion,
                Name = "distinct-plan",
                SourceSchema = schema,
                Steps = new List<TransformationStep>
                {
                    new TransformationStep { Name = "distinct", Kind = TransformationStepKind.Distinct, DistinctFields = new List<string> { "id", "code" } }
                }
            };
            List<JsonObject> rows = new List<JsonObject>
            {
                JsonNode.Parse("{\"id\":\"1\",\"code\":null}")!.AsObject(),
                JsonNode.Parse("{\"id\":\"1\",\"code\":null}")!.AsObject(),
                JsonNode.Parse("{\"id\":\"1\"}")!.AsObject(),
                JsonNode.Parse("{\"id\":\"1\",\"code\":\"A\"}")!.AsObject()
            };

            TransformationResult result = await TransformationEngine.RunAsync(recipe, rows, new TransformationOptions(), CancellationToken.None);

            Assert.Equal(3, result.OutputRows);
            TransformationStepCount distinct = result.StepCounts[0];
            Assert.Equal(4, distinct.InputRows);
            Assert.Equal(3, distinct.OutputRows);
            Assert.Equal(1, distinct.DistinctRemovedRows);
        }

        /// <summary>Proves GroupAggregate reuses Reporting semantics: count, count(field), sum and average, with missing and null group keys kept apart.</summary>
        [Fact]
        public async Task GroupAggregate_UsesReportingSemantics_WithMissingAndNullGroups()
        {
            DataSchema schema = new DataSchema("sales", new FieldSchema[]
            {
                new FieldSchema("region", FieldType.String, false, null),
                new FieldSchema("amount", FieldType.Decimal, false, 2)
            });
            TransformationRecipe recipe = new TransformationRecipe
            {
                PlanVersion = TransformationRecipe.SupportedRecipeVersion,
                Name = "group-plan",
                SourceSchema = schema,
                Steps = new List<TransformationStep>
                {
                    new TransformationStep
                    {
                        Name = "group",
                        Kind = TransformationStepKind.GroupAggregate,
                        GroupByFields = new List<string> { "region" },
                        Aggregates = new List<AggregateSpec>
                        {
                            new AggregateSpec { OutputField = "row_count", Kind = TransformationAggregateKind.Count, SourceField = null },
                            new AggregateSpec { OutputField = "amount_count", Kind = TransformationAggregateKind.Count, SourceField = "amount" },
                            new AggregateSpec { OutputField = "amount_sum", Kind = TransformationAggregateKind.Sum, SourceField = "amount" },
                            new AggregateSpec { OutputField = "amount_avg", Kind = TransformationAggregateKind.Average, SourceField = "amount" }
                        }
                    }
                }
            };
            List<JsonObject> rows = new List<JsonObject>
            {
                JsonNode.Parse("{\"region\":\"A\",\"amount\":10.00}")!.AsObject(),
                JsonNode.Parse("{\"region\":\"A\",\"amount\":5.50}")!.AsObject(),
                JsonNode.Parse("{\"region\":\"Süd\",\"amount\":2.25}")!.AsObject(),
                JsonNode.Parse("{\"region\":null,\"amount\":1.00}")!.AsObject(),
                JsonNode.Parse("{\"amount\":3.00}")!.AsObject(),
                JsonNode.Parse("{\"region\":\"A\",\"amount\":null}")!.AsObject()
            };

            TransformationResult result = await TransformationEngine.RunAsync(recipe, rows, new TransformationOptions(), CancellationToken.None);

            Assert.Equal(4, result.OutputRows);
            JsonObject groupA = result.Rows[0];
            Assert.Equal("A", groupA["region"]!.GetValue<string>());
            Assert.Equal(3L, groupA["row_count"]!.GetValue<long>());
            Assert.Equal(2L, groupA["amount_count"]!.GetValue<long>());
            Assert.Equal(15.50m, decimal.Parse(groupA["amount_sum"]!.ToJsonString(), CultureInfo.InvariantCulture));
            Assert.Equal(7.75m, decimal.Parse(groupA["amount_avg"]!.ToJsonString(), CultureInfo.InvariantCulture));

            JsonObject groupUnicode = result.Rows[1];
            Assert.Equal("Süd", groupUnicode["region"]!.GetValue<string>());
            Assert.Equal(2.25m, decimal.Parse(groupUnicode["amount_sum"]!.ToJsonString(), CultureInfo.InvariantCulture));

            JsonObject groupNull = result.Rows[2];
            JsonNode? nullRegion = null;
            Assert.True(groupNull.TryGetPropertyValue("region", out nullRegion));
            Assert.Null(nullRegion);
            Assert.Equal(1L, groupNull["row_count"]!.GetValue<long>());

            JsonObject groupMissing = result.Rows[3];
            JsonNode? missingRegion;
            Assert.False(groupMissing.TryGetPropertyValue("region", out missingRegion));
            Assert.Equal(3.00m, decimal.Parse(groupMissing["amount_sum"]!.ToJsonString(), CultureInfo.InvariantCulture));
        }

        /// <summary>Proves Pivot then Unpivot round-trips declared pivot cells and keeps absent cells missing rather than null.</summary>
        [Fact]
        public async Task PivotAndUnpivot_RoundTripValues_PreservesMissing()
        {
            DataSchema schema = new DataSchema("monthly", new FieldSchema[]
            {
                new FieldSchema("product", FieldType.String, true, null),
                new FieldSchema("month", FieldType.String, true, null),
                new FieldSchema("amount", FieldType.Decimal, false, 2)
            });
            TransformationRecipe recipe = new TransformationRecipe
            {
                PlanVersion = TransformationRecipe.SupportedRecipeVersion,
                Name = "pivot-plan",
                SourceSchema = schema,
                Steps = new List<TransformationStep>
                {
                    new TransformationStep
                    {
                        Name = "pivot",
                        Kind = TransformationStepKind.Pivot,
                        KeyFields = new List<string> { "product" },
                        PivotField = "month",
                        ValueField = "amount",
                        PivotColumns = new List<PivotColumnSpec>
                        {
                            new PivotColumnSpec { Value = "jan", TargetField = "jan" },
                            new PivotColumnSpec { Value = "feb", TargetField = "feb" },
                            new PivotColumnSpec { Value = "mar", TargetField = "mar" }
                        }
                    },
                    new TransformationStep
                    {
                        Name = "unpivot",
                        Kind = TransformationStepKind.Unpivot,
                        KeyFields = new List<string> { "product" },
                        ValueFields = new List<string> { "jan", "feb", "mar" },
                        TargetField = "month",
                        ValueField = "amount"
                    }
                }
            };
            List<JsonObject> rows = new List<JsonObject>
            {
                JsonNode.Parse("{\"product\":\"P1\",\"month\":\"jan\",\"amount\":10.00}")!.AsObject(),
                JsonNode.Parse("{\"product\":\"P1\",\"month\":\"mar\",\"amount\":30.00}")!.AsObject(),
                JsonNode.Parse("{\"product\":\"P2\",\"month\":\"feb\",\"amount\":20.00}")!.AsObject()
            };

            TransformationResult result = await TransformationEngine.RunAsync(recipe, rows, new TransformationOptions(), CancellationToken.None);

            Assert.Equal(6, result.OutputRows);
            JsonObject p1Jan = result.Rows[0];
            Assert.Equal("P1", p1Jan["product"]!.GetValue<string>());
            Assert.Equal("jan", p1Jan["month"]!.GetValue<string>());
            Assert.Equal(10.00m, decimal.Parse(p1Jan["amount"]!.ToJsonString(), CultureInfo.InvariantCulture));

            JsonObject p1Feb = result.Rows[1];
            Assert.Equal("feb", p1Feb["month"]!.GetValue<string>());
            JsonNode? febAmount;
            Assert.False(p1Feb.TryGetPropertyValue("amount", out febAmount));

            JsonObject p2Jan = result.Rows[3];
            Assert.Equal("P2", p2Jan["product"]!.GetValue<string>());
            Assert.Equal("jan", p2Jan["month"]!.GetValue<string>());
            JsonNode? p2JanAmount;
            Assert.False(p2Jan.TryGetPropertyValue("amount", out p2JanAmount));
        }

        /// <summary>Proves Union appends rows, adds extra fields as missing in the primary rows and reconciles counts.</summary>
        [Fact]
        public async Task Union_AppendsRows_AndKeepsMissingFields()
        {
            DataSchema primarySchema = new DataSchema("primary", new FieldSchema[]
            {
                new FieldSchema("id", FieldType.String, true, null),
                new FieldSchema("a", FieldType.String, false, null)
            });
            DataSchema otherSchema = new DataSchema("other", new FieldSchema[]
            {
                new FieldSchema("id", FieldType.String, true, null),
                new FieldSchema("a", FieldType.String, false, null),
                new FieldSchema("b", FieldType.Decimal, false, 2)
            });
            TransformationRecipe recipe = new TransformationRecipe
            {
                PlanVersion = TransformationRecipe.SupportedRecipeVersion,
                Name = "union-plan",
                SourceSchema = primarySchema,
                Steps = new List<TransformationStep>
                {
                    new TransformationStep { Name = "union", Kind = TransformationStepKind.Union, TableName = "other" }
                }
            };
            List<JsonObject> primary = new List<JsonObject>
            {
                JsonNode.Parse("{\"id\":\"1\",\"a\":\"x\"}")!.AsObject(),
                JsonNode.Parse("{\"id\":\"2\"}")!.AsObject()
            };
            List<JsonObject> other = new List<JsonObject>
            {
                JsonNode.Parse("{\"id\":\"3\",\"b\":4.50}")!.AsObject(),
                JsonNode.Parse("{\"id\":\"4\",\"a\":\"y\",\"b\":null}")!.AsObject()
            };
            Dictionary<string, TransformationTable> tables = new Dictionary<string, TransformationTable>
            {
                ["other"] = new TransformationTable(otherSchema, other)
            };

            TransformationResult result = await TransformationEngine.RunAsync(recipe, primary, tables, new TransformationOptions(), CancellationToken.None);

            Assert.Equal(4, result.OutputRows);
            TransformationStepCount union = result.StepCounts[0];
            Assert.Equal(4, union.InputRows);
            Assert.Equal(4, union.OutputRows);
            JsonNode? primaryB;
            Assert.False(result.Rows[0].TryGetPropertyValue("b", out primaryB));
            Assert.Equal(4.50m, decimal.Parse(result.Rows[2]["b"]!.ToJsonString(), CultureInfo.InvariantCulture));
            JsonNode? missingA;
            Assert.False(result.Rows[1].TryGetPropertyValue("a", out missingA));
            Assert.Equal("y", result.Rows[3]["a"]!.GetValue<string>());
            JsonNode? nullB = null;
            Assert.True(result.Rows[3].TryGetPropertyValue("b", out nullB));
            Assert.Null(nullB);
        }

        /// <summary>Proves a one-to-one lookup reports duplicate right keys as ambiguous and missing keys by hash only, without dropping or multiplying left rows.</summary>
        [Fact]
        public async Task Lookup_OneToOne_ReportsAmbiguousAndMissing_WithoutDroppingOrMultiplying()
        {
            DataSchema leftSchema = new DataSchema("left", new FieldSchema[]
            {
                new FieldSchema("k", FieldType.String, false, null),
                new FieldSchema("v", FieldType.String, false, null)
            });
            DataSchema rightSchema = new DataSchema("right", new FieldSchema[]
            {
                new FieldSchema("k", FieldType.String, false, null),
                new FieldSchema("r", FieldType.String, false, null)
            });
            TransformationRecipe recipe = new TransformationRecipe
            {
                PlanVersion = TransformationRecipe.SupportedRecipeVersion,
                Name = "lookup-plan",
                SourceSchema = leftSchema,
                Steps = new List<TransformationStep>
                {
                    new TransformationStep
                    {
                        Name = "lookup",
                        Kind = TransformationStepKind.Lookup,
                        TableName = "right",
                        LeftKeyFields = new List<string> { "k" },
                        RightKeyFields = new List<string> { "k" },
                        JoinKind = LookupJoinKind.Left,
                        Cardinality = LookupCardinality.OneToOne,
                        RightPrefix = "r_",
                        RightFields = new List<string> { "r" }
                    }
                }
            };
            List<JsonObject> left = new List<JsonObject>
            {
                JsonNode.Parse("{\"k\":\"001\",\"v\":\"a\"}")!.AsObject(),
                JsonNode.Parse("{\"k\":\"002\",\"v\":\"b\"}")!.AsObject(),
                JsonNode.Parse("{\"k\":\"003\",\"v\":\"c\"}")!.AsObject(),
                JsonNode.Parse("{\"v\":\"d\"}")!.AsObject(),
                JsonNode.Parse("{\"k\":null,\"v\":\"e\"}")!.AsObject()
            };
            List<JsonObject> right = new List<JsonObject>
            {
                JsonNode.Parse("{\"k\":\"001\",\"r\":\"r1\"}")!.AsObject(),
                JsonNode.Parse("{\"k\":\"001\",\"r\":\"r2\"}")!.AsObject(),
                JsonNode.Parse("{\"k\":\"002\",\"r\":\"r3\"}")!.AsObject(),
                JsonNode.Parse("{\"k\":\"004\",\"r\":\"r4\"}")!.AsObject(),
                JsonNode.Parse("{\"r\":\"r5\"}")!.AsObject()
            };
            Dictionary<string, TransformationTable> tables = new Dictionary<string, TransformationTable>
            {
                ["right"] = new TransformationTable(rightSchema, right)
            };

            TransformationResult result = await TransformationEngine.RunAsync(recipe, left, tables, new TransformationOptions(), CancellationToken.None);

            Assert.Equal(5, result.OutputRows);
            TransformationStepCount lookup = result.StepCounts[0];
            Assert.Equal(5, lookup.InputRows);
            Assert.Equal(5, lookup.OutputRows);
            Assert.Equal(3, lookup.UnmatchedLeftRows);
            Assert.Equal(1, lookup.AmbiguousLookups);
            Assert.Equal(0, lookup.ExpandedRows);
            Assert.Equal(0, lookup.RightOnlyRows);

            JsonNode? ambiguousRight;
            Assert.False(result.Rows[0].TryGetPropertyValue("r_r", out ambiguousRight));
            Assert.Equal("a", result.Rows[0]["v"]!.GetValue<string>());
            Assert.Equal("r3", result.Rows[1]["r_r"]!.GetValue<string>());

            LookupIssue ambiguous = Assert.Single(result.LookupIssues, issue => string.Equals(issue.ReasonCode, "ambiguous-right-key", StringComparison.Ordinal));
            Assert.Equal(1, ambiguous.AffectedLeftRows);
            Assert.Equal(2, ambiguous.AffectedRightRows);
            string expectedHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("5:\"001\";")));
            Assert.Equal(expectedHash, ambiguous.KeyHash);

            LookupIssue missing = Assert.Single(result.LookupIssues, issue => string.Equals(issue.ReasonCode, "missing-key", StringComparison.Ordinal));
            Assert.Equal(2, missing.AffectedLeftRows);
            Assert.Equal(1, missing.AffectedRightRows);
        }

        /// <summary>Proves a full one-to-many lookup expands matched keys, emits unmatched right rows and reports exact counts.</summary>
        [Fact]
        public async Task Lookup_FullOneToMany_ExpandsAndEmitsUnmatchedRight()
        {
            DataSchema leftSchema = new DataSchema("left", new FieldSchema[]
            {
                new FieldSchema("k", FieldType.String, false, null),
                new FieldSchema("v", FieldType.String, false, null)
            });
            DataSchema rightSchema = new DataSchema("right", new FieldSchema[]
            {
                new FieldSchema("k", FieldType.String, false, null),
                new FieldSchema("r", FieldType.String, false, null)
            });
            TransformationRecipe recipe = new TransformationRecipe
            {
                PlanVersion = TransformationRecipe.SupportedRecipeVersion,
                Name = "full-plan",
                SourceSchema = leftSchema,
                Steps = new List<TransformationStep>
                {
                    new TransformationStep
                    {
                        Name = "lookup",
                        Kind = TransformationStepKind.Lookup,
                        TableName = "right",
                        LeftKeyFields = new List<string> { "k" },
                        RightKeyFields = new List<string> { "k" },
                        JoinKind = LookupJoinKind.Full,
                        Cardinality = LookupCardinality.OneToMany,
                        RightPrefix = "r_",
                        RightFields = new List<string> { "r" }
                    }
                }
            };
            List<JsonObject> left = new List<JsonObject>
            {
                JsonNode.Parse("{\"k\":\"001\",\"v\":\"a\"}")!.AsObject(),
                JsonNode.Parse("{\"k\":\"002\",\"v\":\"b\"}")!.AsObject(),
                JsonNode.Parse("{\"k\":null,\"v\":\"c\"}")!.AsObject()
            };
            List<JsonObject> right = new List<JsonObject>
            {
                JsonNode.Parse("{\"k\":\"001\",\"r\":\"r1\"}")!.AsObject(),
                JsonNode.Parse("{\"k\":\"001\",\"r\":\"r2\"}")!.AsObject(),
                JsonNode.Parse("{\"k\":\"004\",\"r\":\"r3\"}")!.AsObject(),
                JsonNode.Parse("{\"k\":null,\"r\":\"r4\"}")!.AsObject()
            };
            Dictionary<string, TransformationTable> tables = new Dictionary<string, TransformationTable>
            {
                ["right"] = new TransformationTable(rightSchema, right)
            };

            TransformationResult result = await TransformationEngine.RunAsync(recipe, left, tables, new TransformationOptions(), CancellationToken.None);

            Assert.Equal(6, result.OutputRows);
            TransformationStepCount lookup = result.StepCounts[0];
            Assert.Equal(3, lookup.InputRows);
            Assert.Equal(6, lookup.OutputRows);
            Assert.Equal(2, lookup.UnmatchedLeftRows);
            Assert.Equal(2, lookup.UnmatchedRightRows);
            Assert.Equal(2, lookup.RightOnlyRows);
            Assert.Equal(1, lookup.ExpandedRows);

            Assert.Equal("r1", result.Rows[0]["r_r"]!.GetValue<string>());
            Assert.Equal("r2", result.Rows[1]["r_r"]!.GetValue<string>());
            Assert.Equal("r3", result.Rows[4]["r_r"]!.GetValue<string>());
            Assert.Equal("r4", result.Rows[5]["r_r"]!.GetValue<string>());
            JsonNode? rightOnlyLeftKey;
            Assert.False(result.Rows[4].TryGetPropertyValue("k", out rightOnlyLeftKey));
        }

        /// <summary>Proves lookup expansion limits stop the run bounded and incompatible key types fail closed.</summary>
        [Fact]
        public async Task Lookup_EnforcesExpansionLimits_AndRejectsKeyTypeMismatch()
        {
            DataSchema leftSchema = new DataSchema("left", new FieldSchema[]
            {
                new FieldSchema("k", FieldType.String, true, null)
            });
            DataSchema rightSchema = new DataSchema("right", new FieldSchema[]
            {
                new FieldSchema("k", FieldType.String, true, null),
                new FieldSchema("r", FieldType.String, true, null)
            });
            TransformationRecipe recipe = new TransformationRecipe
            {
                PlanVersion = TransformationRecipe.SupportedRecipeVersion,
                Name = "limit-plan",
                SourceSchema = leftSchema,
                Steps = new List<TransformationStep>
                {
                    new TransformationStep
                    {
                        Name = "lookup",
                        Kind = TransformationStepKind.Lookup,
                        TableName = "right",
                        LeftKeyFields = new List<string> { "k" },
                        RightKeyFields = new List<string> { "k" },
                        JoinKind = LookupJoinKind.Left,
                        Cardinality = LookupCardinality.OneToMany,
                        RightPrefix = "r_",
                        RightFields = new List<string> { "r" }
                    }
                }
            };
            List<JsonObject> left = new List<JsonObject> { JsonNode.Parse("{\"k\":\"001\"}")!.AsObject() };
            List<JsonObject> right = new List<JsonObject>
            {
                JsonNode.Parse("{\"k\":\"001\",\"r\":\"r1\"}")!.AsObject(),
                JsonNode.Parse("{\"k\":\"001\",\"r\":\"r2\"}")!.AsObject(),
                JsonNode.Parse("{\"k\":\"001\",\"r\":\"r3\"}")!.AsObject()
            };
            Dictionary<string, TransformationTable> tables = new Dictionary<string, TransformationTable>
            {
                ["right"] = new TransformationTable(rightSchema, right)
            };

            TransformationOptions perKey = new TransformationOptions { MaxExpansionPerKey = 2 };
            TransformationLimitExceededException perKeyError = await Assert.ThrowsAsync<TransformationLimitExceededException>(() => TransformationEngine.RunAsync(recipe, left, tables, perKey, CancellationToken.None));
            Assert.Contains("MaxExpansionPerKey", perKeyError.Message, StringComparison.Ordinal);

            TransformationOptions total = new TransformationOptions { MaxExpansionPerKey = 10, MaxExpansionRows = 2 };
            TransformationLimitExceededException totalError = await Assert.ThrowsAsync<TransformationLimitExceededException>(() => TransformationEngine.RunAsync(recipe, left, tables, total, CancellationToken.None));
            Assert.Contains("MaxExpansionRows", totalError.Message, StringComparison.Ordinal);

            DataSchema integerLeft = new DataSchema("left", new FieldSchema[] { new FieldSchema("k", FieldType.Integer, true, null) });
            TransformationRecipe mismatch = new TransformationRecipe
            {
                PlanVersion = TransformationRecipe.SupportedRecipeVersion,
                Name = "mismatch",
                SourceSchema = integerLeft,
                Steps = recipe.Steps
            };
            List<JsonObject> integerRows = new List<JsonObject> { JsonNode.Parse("{\"k\":1}")!.AsObject() };
            TransformationException keyError = await Assert.ThrowsAsync<TransformationException>(() => TransformationEngine.RunAsync(mismatch, integerRows, tables, new TransformationOptions(), CancellationToken.None));
            Assert.Contains("Lookup key", keyError.Message, StringComparison.Ordinal);
        }

        /// <summary>Proves incompatible casts, strict filter failures and undeclared fields fail closed without exposing raw business values.</summary>
        [Fact]
        public async Task Errors_FailClosed_WithoutLeakingRawValues()
        {
            DataSchema schema = new DataSchema("input", new FieldSchema[]
            {
                new FieldSchema("f", FieldType.String, false, null)
            });
            TransformationRecipe castRecipe = new TransformationRecipe
            {
                PlanVersion = TransformationRecipe.SupportedRecipeVersion,
                Name = "bad-cast",
                SourceSchema = schema,
                Steps = new List<TransformationStep> { CastStep("cast", "f", FieldType.Integer, null) }
            };
            List<JsonObject> rows = new List<JsonObject> { JsonNode.Parse("{\"f\":\"secret-text\"}")!.AsObject() };
            TransformationException castError = await Assert.ThrowsAsync<TransformationException>(() => TransformationEngine.RunAsync(castRecipe, rows, new TransformationOptions(), CancellationToken.None));
            Assert.Contains("'f'", castError.Message, StringComparison.Ordinal);
            Assert.DoesNotContain("secret-text", castError.Message, StringComparison.Ordinal);

            DataSchema nullableSchema = new DataSchema("input", new FieldSchema[]
            {
                new FieldSchema("amount", FieldType.Integer, false, null)
            });
            TransformationRecipe filterRecipe = new TransformationRecipe
            {
                PlanVersion = TransformationRecipe.SupportedRecipeVersion,
                Name = "strict-filter",
                SourceSchema = nullableSchema,
                Steps = new List<TransformationStep>
                {
                    new TransformationStep
                    {
                        Name = "filter",
                        Kind = TransformationStepKind.Filter,
                        IndeterminatePolicy = FilterIndeterminatePolicy.Error,
                        Condition = new ConditionSpec
                        {
                            Kind = ConditionNodeKind.Comparison,
                            FactField = "amount",
                            Operator = AnointedAutomation.RulesEngine.ComparisonOperator.GreaterThan,
                            Value = JsonValue.Create(0)
                        }
                    }
                }
            };
            List<JsonObject> missing = new List<JsonObject> { JsonNode.Parse("{}")!.AsObject() };
            TransformationException filterError = await Assert.ThrowsAsync<TransformationException>(() => TransformationEngine.RunAsync(filterRecipe, missing, new TransformationOptions(), CancellationToken.None));
            Assert.Contains("missing-fact", filterError.Message, StringComparison.Ordinal);
            Assert.Contains("'amount'", filterError.Message, StringComparison.Ordinal);

            List<JsonObject> extra = new List<JsonObject> { JsonNode.Parse("{\"f\":\"ok\",\"extra\":1}")!.AsObject() };
            await Assert.ThrowsAsync<TransformationException>(() => TransformationEngine.RunAsync(castRecipe, extra, new TransformationOptions(), CancellationToken.None));

            TransformationRecipe unknownKind = new TransformationRecipe
            {
                PlanVersion = TransformationRecipe.SupportedRecipeVersion,
                Name = "unknown-kind",
                SourceSchema = schema,
                Steps = new List<TransformationStep> { new TransformationStep { Name = "bad", Kind = TransformationStepKind.Unknown } }
            };
            Assert.Throws<TransformationException>(() => unknownKind.Validate());
        }

        /// <summary>Proves PreviewAsync returns the declared leading rows while exposing full counts and field lineage.</summary>
        [Fact]
        public async Task Preview_ReturnsLeadingRows_WithFullCountsAndLineage()
        {
            DataSchema schema = new DataSchema("input", new FieldSchema[]
            {
                new FieldSchema("id", FieldType.String, true, null),
                new FieldSchema("price", FieldType.String, true, null)
            });
            TransformationRecipe recipe = new TransformationRecipe
            {
                PlanVersion = TransformationRecipe.SupportedRecipeVersion,
                Name = "preview-plan",
                SourceSchema = schema,
                Steps = new List<TransformationStep>
                {
                    CastStep("cast price", "price", FieldType.Decimal, 2),
                    new TransformationStep
                    {
                        Name = "sort",
                        Kind = TransformationStepKind.Sort,
                        SortKeys = new List<SortKeySpec> { new SortKeySpec { Field = "id", Ascending = true } }
                    }
                }
            };
            List<JsonObject> rows = new List<JsonObject>
            {
                JsonNode.Parse("{\"id\":\"0003\",\"price\":\"3.00\"}")!.AsObject(),
                JsonNode.Parse("{\"id\":\"0001\",\"price\":\"1.00\"}")!.AsObject(),
                JsonNode.Parse("{\"id\":\"0002\",\"price\":\"2.00\"}")!.AsObject()
            };

            TransformationPreview preview = await TransformationEngine.PreviewAsync(recipe, rows, new TransformationOptions(), 2, CancellationToken.None);

            Assert.Equal(2, preview.PreviewRows.Count);
            Assert.Equal("0001", preview.PreviewRows[0]["id"]!.GetValue<string>());
            Assert.Equal(3, preview.Result.OutputRows);
            Assert.Equal(recipe.ComputeHash(), preview.Result.RecipeHash);
            Assert.Equal(3, preview.Result.StepCounts[0].DefaultAppliedRows);
            FieldLineageEntry priceLineage = FindLineage(preview.Result, "price");
            Assert.Equal(new string[] { "price" }, priceLineage.SourceFields);
            Assert.Equal("cast price", priceLineage.ProducedByStep);
            FieldLineageEntry idLineage = FindLineage(preview.Result, "id");
            Assert.Equal("source", idLineage.ProducedByStep);
        }

        /// <summary>Proves 30k+ rows spill to protected local storage, produce deterministic merged/sorted output, reconcile counts and leave no spill files.</summary>
        [Fact]
        public async Task LargeRun_SpillsToLocalStorage_IsDeterministicAndCleansUp()
        {
            const int leftCount = 30000;
            List<JsonObject> orders = BuildLargeOrders(leftCount);
            List<JsonObject> suppliers = BuildLargeSuppliers(900);
            Dictionary<string, TransformationTable> tables = BuildLargeTables(suppliers);
            string root = Path.Combine(Path.GetTempPath(), "anointed-etl-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            TransformationOptions options = new TransformationOptions { MaxInMemoryRows = 1000, MaxExpansionRows = 100000, MaxExpansionPerKey = 10, SpillDirectory = root };

            TransformationResult first = await TransformationEngine.RunAsync(BuildLargeRecipe(), orders, tables, options, CancellationToken.None);
            Assert.Empty(Directory.GetDirectories(root));
            TransformationResult second = await TransformationEngine.RunAsync(BuildLargeRecipe(), orders, tables, options, CancellationToken.None);
            Assert.Empty(Directory.GetDirectories(root));
            AssertLargeResult(first, second, leftCount);
            Directory.Delete(root, true);
        }

        /// <summary>Proves cancellation stops a spilling run and removes its protected spill directory.</summary>
        [Fact]
        public async Task CancelledRun_CleansUpSpillDirectory()
        {
            List<JsonObject> rows = new List<JsonObject>(40000);
            for (int index = 0; index < 40000; index++)
            {
                string id = index.ToString("D6", CultureInfo.InvariantCulture);
                rows.Add(JsonNode.Parse("{\"order_id\":\"" + id + "\",\"qty\":1}")!.AsObject());
            }

            DataSchema schema = new DataSchema("orders", new FieldSchema[]
            {
                new FieldSchema("order_id", FieldType.String, true, null),
                new FieldSchema("qty", FieldType.Integer, true, null)
            });
            TransformationRecipe recipe = new TransformationRecipe
            {
                PlanVersion = TransformationRecipe.SupportedRecipeVersion,
                Name = "cancel-plan",
                SourceSchema = schema,
                Steps = new List<TransformationStep>
                {
                    new TransformationStep
                    {
                        Name = "sort",
                        Kind = TransformationStepKind.Sort,
                        SortKeys = new List<SortKeySpec> { new SortKeySpec { Field = "order_id", Ascending = false } }
                    }
                }
            };
            string root = Path.Combine(Path.GetTempPath(), "anointed-etl-cancel-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            TransformationOptions options = new TransformationOptions { MaxInMemoryRows = 50, SpillDirectory = root };
            using (CancellationTokenSource cts = new CancellationTokenSource())
            {
                Task watcher = Task.Run(async () =>
                {
                    for (int attempt = 0; attempt < 5000; attempt++)
                    {
                        if (Directory.Exists(root) && Directory.GetDirectories(root).Length > 0)
                        {
                            await cts.CancelAsync();
                            return;
                        }

                        await Task.Delay(1);
                    }
                });
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => TransformationEngine.RunAsync(recipe, rows, options, cts.Token));
                await watcher;
            }

            Assert.Empty(Directory.GetDirectories(root));
            Directory.Delete(root, true);
        }

        private static TransformationRecipe BuildLargeRecipe()
        {
            DataSchema orderSchema = new DataSchema("orders", new FieldSchema[]
            {
                new FieldSchema("order_id", FieldType.String, true, null),
                new FieldSchema("sku", FieldType.String, true, null),
                new FieldSchema("region", FieldType.String, true, null),
                new FieldSchema("qty", FieldType.Integer, true, null)
            });
            return new TransformationRecipe
            {
                PlanVersion = TransformationRecipe.SupportedRecipeVersion,
                Name = "large-plan",
                SourceSchema = orderSchema,
                Steps = new List<TransformationStep>
                {
                    new TransformationStep
                    {
                        Name = "filter positive",
                        Kind = TransformationStepKind.Filter,
                        IndeterminatePolicy = FilterIndeterminatePolicy.Error,
                        Condition = new ConditionSpec
                        {
                            Kind = ConditionNodeKind.Comparison,
                            FactField = "qty",
                            Operator = AnointedAutomation.RulesEngine.ComparisonOperator.GreaterThan,
                            Value = JsonValue.Create(0)
                        }
                    },
                    new TransformationStep
                    {
                        Name = "supplier lookup",
                        Kind = TransformationStepKind.Lookup,
                        TableName = "suppliers",
                        LeftKeyFields = new List<string> { "sku" },
                        RightKeyFields = new List<string> { "sku" },
                        JoinKind = LookupJoinKind.Left,
                        Cardinality = LookupCardinality.OneToOne,
                        RightPrefix = "sup_",
                        RightFields = new List<string> { "supplier" }
                    },
                    new TransformationStep
                    {
                        Name = "sort orders",
                        Kind = TransformationStepKind.Sort,
                        SortKeys = new List<SortKeySpec>
                        {
                            new SortKeySpec { Field = "region", Ascending = true },
                            new SortKeySpec { Field = "order_id", Ascending = true }
                        }
                    }
                }
            };
        }

        private static List<JsonObject> BuildLargeOrders(int count)
        {
            List<JsonObject> orders = new List<JsonObject>(count);
            for (int index = 0; index < count; index++)
            {
                string id = index.ToString("D6", CultureInfo.InvariantCulture);
                string sku = "SKU-" + (index % 1000).ToString("D4", CultureInfo.InvariantCulture);
                string region = "R" + (index % 7).ToString(CultureInfo.InvariantCulture);
                orders.Add(JsonNode.Parse("{\"order_id\":\"" + id + "\",\"sku\":\"" + sku + "\",\"region\":\"" + region + "\",\"qty\":1}")!.AsObject());
            }

            return orders;
        }

        private static List<JsonObject> BuildLargeSuppliers(int count)
        {
            List<JsonObject> suppliers = new List<JsonObject>(count);
            for (int index = 0; index < count; index++)
            {
                string sku = "SKU-" + index.ToString("D4", CultureInfo.InvariantCulture);
                suppliers.Add(JsonNode.Parse("{\"sku\":\"" + sku + "\",\"supplier\":\"Supplier" + (index % 13).ToString(CultureInfo.InvariantCulture) + "\"}")!.AsObject());
            }

            return suppliers;
        }

        private static Dictionary<string, TransformationTable> BuildLargeTables(List<JsonObject> suppliers)
        {
            DataSchema supplierSchema = new DataSchema("suppliers", new FieldSchema[]
            {
                new FieldSchema("sku", FieldType.String, true, null),
                new FieldSchema("supplier", FieldType.String, true, null)
            });
            return new Dictionary<string, TransformationTable>
            {
                ["suppliers"] = new TransformationTable(supplierSchema, suppliers)
            };
        }

        private static void AssertLargeResult(TransformationResult first, TransformationResult second, int leftCount)
        {
            Assert.True(first.Spilled);
            Assert.True(first.SpillFilesCreated > 0);
            Assert.Equal(leftCount, first.InputRows);
            Assert.Equal(leftCount, first.OutputRows);
            Assert.Equal(leftCount, first.Rows.Count);
            Assert.Equal(first.OutputRows, second.OutputRows);
            Assert.Equal(first.SpillFilesCreated, second.SpillFilesCreated);
            TransformationStepCount filter = FindStep(first, "filter positive");
            Assert.Equal(leftCount, filter.InputRows);
            Assert.Equal(leftCount, filter.OutputRows);
            Assert.Equal(0, filter.FilteredRows);
            Assert.Equal(filter.InputRows, filter.OutputRows + filter.FilteredRows);
            TransformationStepCount lookup = FindStep(first, "supplier lookup");
            Assert.Equal(leftCount, lookup.InputRows);
            Assert.Equal(leftCount, lookup.OutputRows);
            Assert.Equal(3000, lookup.UnmatchedLeftRows);
            Assert.Equal(0, lookup.ExpandedRows);
            Assert.Equal(lookup.OutputRows, lookup.InputRows + lookup.ExpandedRows + lookup.RightOnlyRows);
            for (int index = 0; index < first.Rows.Count; index++)
            {
                Assert.Equal(first.Rows[index].ToJsonString(), second.Rows[index].ToJsonString());
            }

            AssertSortedRows(first.Rows);
        }

        private static void AssertSortedRows(IReadOnlyList<JsonObject> rows)
        {
            string previousRegion = string.Empty;
            string previousOrderId = string.Empty;
            for (int index = 0; index < rows.Count; index++)
            {
                string region = rows[index]["region"]!.GetValue<string>();
                string orderId = rows[index]["order_id"]!.GetValue<string>();
                int regionCompare = string.CompareOrdinal(previousRegion, region);
                Assert.True(regionCompare <= 0);
                if (regionCompare == 0)
                {
                    Assert.True(string.CompareOrdinal(previousOrderId, orderId) < 0);
                }

                previousRegion = region;
                previousOrderId = orderId;
            }
        }

        /// <summary>Proves a failed bounded expansion cleans up spill files and that an already cancelled token stops before work.</summary>
        [Fact]
        public async Task FailureAndPreCancelledToken_LeaveNoSpillDirectory()
        {
            DataSchema leftSchema = new DataSchema("left", new FieldSchema[]
            {
                new FieldSchema("k", FieldType.String, true, null)
            });
            DataSchema rightSchema = new DataSchema("right", new FieldSchema[]
            {
                new FieldSchema("k", FieldType.String, true, null),
                new FieldSchema("r", FieldType.String, true, null)
            });
            TransformationRecipe recipe = new TransformationRecipe
            {
                PlanVersion = TransformationRecipe.SupportedRecipeVersion,
                Name = "cleanup-plan",
                SourceSchema = leftSchema,
                Steps = new List<TransformationStep>
                {
                    new TransformationStep
                    {
                        Name = "lookup",
                        Kind = TransformationStepKind.Lookup,
                        TableName = "right",
                        LeftKeyFields = new List<string> { "k" },
                        RightKeyFields = new List<string> { "k" },
                        JoinKind = LookupJoinKind.Left,
                        Cardinality = LookupCardinality.OneToMany,
                        RightPrefix = "r_",
                        RightFields = new List<string> { "r" }
                    }
                }
            };
            List<JsonObject> left = new List<JsonObject>
            {
                JsonNode.Parse("{\"k\":\"1\"}")!.AsObject(),
                JsonNode.Parse("{\"k\":\"2\"}")!.AsObject()
            };
            List<JsonObject> right = new List<JsonObject>
            {
                JsonNode.Parse("{\"k\":\"1\",\"r\":\"a\"}")!.AsObject(),
                JsonNode.Parse("{\"k\":\"1\",\"r\":\"b\"}")!.AsObject()
            };
            Dictionary<string, TransformationTable> tables = new Dictionary<string, TransformationTable>
            {
                ["right"] = new TransformationTable(rightSchema, right)
            };
            string root = Path.Combine(Path.GetTempPath(), "anointed-etl-fail-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            TransformationOptions options = new TransformationOptions { MaxInMemoryRows = 1, MaxExpansionRows = 1, SpillDirectory = root };

            await Assert.ThrowsAsync<TransformationLimitExceededException>(() => TransformationEngine.RunAsync(recipe, left, tables, options, CancellationToken.None));
            Assert.Empty(Directory.GetDirectories(root));

            using (CancellationTokenSource cts = new CancellationTokenSource())
            {
                await cts.CancelAsync();
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => TransformationEngine.RunAsync(recipe, left, tables, options, cts.Token));
            }

            Assert.Empty(Directory.GetDirectories(root));
            Directory.Delete(root, true);
        }

        private static TransformationStep CastStep(string name, string field, FieldType targetType, int? scale)
        {
            return new TransformationStep
            {
                Name = name,
                Kind = TransformationStepKind.Cast,
                SourceField = field,
                TargetType = targetType,
                TargetScale = scale
            };
        }

        private static TransformationRecipe BuildOrderRecipe()
        {
            return new TransformationRecipe
            {
                PlanVersion = TransformationRecipe.SupportedRecipeVersion,
                Name = "orders-shaping",
                SourceSchema = OrderSchema(),
                Steps = new List<TransformationStep>
                {
                    new TransformationStep
                    {
                        Name = "normalize customer ref",
                        Kind = TransformationStepKind.Normalize,
                        SourceField = "customer_ref",
                        Normalizers = new List<NormalizerKind> { NormalizerKind.Trim }
                    },
                    new TransformationStep
                    {
                        Name = "default region",
                        Kind = TransformationStepKind.Default,
                        SourceField = "region",
                        DefaultValue = JsonValue.Create("UNKNOWN"),
                        ApplyToMissing = false,
                        ApplyToNull = true
                    },
                    new TransformationStep
                    {
                        Name = "filter valid orders",
                        Kind = TransformationStepKind.Filter,
                        IndeterminatePolicy = FilterIndeterminatePolicy.Exclude,
                        Condition = new ConditionSpec
                        {
                            Kind = ConditionNodeKind.All,
                            Children = new List<ConditionSpec>
                            {
                                new ConditionSpec
                                {
                                    Kind = ConditionNodeKind.Comparison,
                                    FactField = "qty",
                                    Operator = AnointedAutomation.RulesEngine.ComparisonOperator.GreaterThan,
                                    Value = JsonValue.Create(0)
                                },
                                new ConditionSpec
                                {
                                    Kind = ConditionNodeKind.Not,
                                    Children = new List<ConditionSpec>
                                    {
                                        new ConditionSpec { Kind = ConditionNodeKind.NullCheck, FactField = "region" }
                                    }
                                }
                            }
                        }
                    },
                    CastStep("cast price", "unit_price", FieldType.Decimal, 2),
                    CastStep("cast ordered at", "ordered_at", FieldType.DateTimeUtc, null),
                    new TransformationStep
                    {
                        Name = "split tags",
                        Kind = TransformationStepKind.Split,
                        SourceField = "tags",
                        Delimiter = ";",
                        TargetFields = new List<string> { "tag1", "tag2" }
                    },
                    new TransformationStep
                    {
                        Name = "concat order ref",
                        Kind = TransformationStepKind.Concatenate,
                        SourceFields = new List<string> { "customer_ref", "sku" },
                        Separator = "|",
                        TargetField = "order_ref",
                        NullHandling = ConcatenateNullHandling.Fail
                    },
                    new TransformationStep
                    {
                        Name = "customers",
                        Kind = TransformationStepKind.Lookup,
                        TableName = "customers",
                        LeftKeyFields = new List<string> { "customer_ref" },
                        RightKeyFields = new List<string> { "customer_ref" },
                        JoinKind = LookupJoinKind.Left,
                        Cardinality = LookupCardinality.OneToOne,
                        RightPrefix = "cust_",
                        RightFields = new List<string> { "name", "segment" }
                    },
                    new TransformationStep
                    {
                        Name = "suppliers",
                        Kind = TransformationStepKind.Lookup,
                        TableName = "suppliers",
                        LeftKeyFields = new List<string> { "sku" },
                        RightKeyFields = new List<string> { "sku" },
                        JoinKind = LookupJoinKind.Left,
                        Cardinality = LookupCardinality.OneToMany,
                        RightPrefix = "sup_",
                        RightFields = new List<string> { "supplier", "list_price" }
                    },
                    new TransformationStep
                    {
                        Name = "rename customer fields",
                        Kind = TransformationStepKind.Rename,
                        RenameFields = new List<FieldRename>
                        {
                            new FieldRename { From = "cust_name", To = "customer_name" },
                            new FieldRename { From = "sup_supplier", To = "supplier" }
                        }
                    },
                    new TransformationStep
                    {
                        Name = "select output",
                        Kind = TransformationStepKind.Select,
                        SelectFields = new List<string> { "order_id", "order_ref", "region", "unit_price", "ordered_at", "customer_name", "supplier", "sup_list_price" }
                    },
                    new TransformationStep
                    {
                        Name = "drop ordered at",
                        Kind = TransformationStepKind.Drop,
                        DropFields = new List<string> { "ordered_at" }
                    },
                    new TransformationStep
                    {
                        Name = "sort orders",
                        Kind = TransformationStepKind.Sort,
                        SortKeys = new List<SortKeySpec>
                        {
                            new SortKeySpec { Field = "order_id", Ascending = true },
                            new SortKeySpec { Field = "supplier", Ascending = true }
                        }
                    }
                }
            };
        }

        private static DataSchema OrderSchema()
        {
            return new DataSchema("orders", new FieldSchema[]
            {
                new FieldSchema("order_id", FieldType.String, true, null),
                new FieldSchema("customer_ref", FieldType.String, true, null),
                new FieldSchema("sku", FieldType.String, true, null),
                new FieldSchema("qty", FieldType.Integer, true, null),
                new FieldSchema("unit_price", FieldType.String, true, null),
                new FieldSchema("ordered_at", FieldType.String, true, null),
                new FieldSchema("tags", FieldType.String, false, null),
                new FieldSchema("region", FieldType.String, false, null),
                new FieldSchema("note", FieldType.String, false, null)
            });
        }

        private static List<JsonObject> OrderRows()
        {
            return new List<JsonObject>
            {
                JsonNode.Parse("{\"order_id\":\"0001\",\"customer_ref\":\" C-01 \",\"sku\":\"SKU-001\",\"qty\":2,\"unit_price\":\"12.50\",\"ordered_at\":\"2026-01-02T03:04:05+02:00\",\"tags\":\"priority;gift\",\"region\":\"Süd\",\"note\":\"Zoë’s order\"}")!.AsObject(),
                JsonNode.Parse("{\"order_id\":\"0002\",\"customer_ref\":\"C-02\",\"sku\":\"SKU-002\",\"qty\":1,\"unit_price\":\"0.99\",\"ordered_at\":\"2026-01-03T00:00:00Z\",\"tags\":\"priority\",\"region\":\"North\",\"note\":null}")!.AsObject(),
                JsonNode.Parse("{\"order_id\":\"0003\",\"customer_ref\":\"C-99\",\"sku\":\"SKU-XXX\",\"qty\":3,\"unit_price\":\"5.00\",\"ordered_at\":\"2026-01-04T00:00:00Z\",\"tags\":\"gift;vip\",\"region\":\"North\",\"note\":\"missing customer\"}")!.AsObject(),
                JsonNode.Parse("{\"order_id\":\"0004\",\"customer_ref\":\"C-01\",\"sku\":\"SKU-001\",\"qty\":0,\"unit_price\":\"1.00\",\"ordered_at\":\"2026-01-05T00:00:00Z\",\"tags\":\"\",\"region\":\"North\",\"note\":\"zero qty filtered\"}")!.AsObject(),
                JsonNode.Parse("{\"order_id\":\"0005\",\"customer_ref\":\"C-01\",\"sku\":\"SKU-001\",\"qty\":1,\"unit_price\":\"1.00\",\"ordered_at\":\"2026-01-06T00:00:00Z\",\"tags\":\"priority\",\"note\":\"missing region\"}")!.AsObject(),
                JsonNode.Parse("{\"order_id\":\"0006\",\"customer_ref\":\"C-02\",\"sku\":\"SKU-002\",\"qty\":1,\"unit_price\":\"2.00\",\"ordered_at\":\"2026-01-07T00:00:00Z\",\"tags\":null,\"region\":null}")!.AsObject()
            };
        }

        private static Dictionary<string, TransformationTable> JoinedTables()
        {
            DataSchema customerSchema = new DataSchema("customers", new FieldSchema[]
            {
                new FieldSchema("customer_ref", FieldType.String, true, null),
                new FieldSchema("name", FieldType.String, true, null),
                new FieldSchema("segment", FieldType.String, true, null)
            });
            List<JsonObject> customers = new List<JsonObject>
            {
                JsonNode.Parse("{\"customer_ref\":\"C-01\",\"name\":\"Zoë\",\"segment\":\"VIP\"}")!.AsObject(),
                JsonNode.Parse("{\"customer_ref\":\"C-02\",\"name\":\"Müller\",\"segment\":\"Standard\"}")!.AsObject(),
                JsonNode.Parse("{\"customer_ref\":\"C-77\",\"name\":\"Unused\",\"segment\":\"None\"}")!.AsObject()
            };
            DataSchema supplierSchema = new DataSchema("suppliers", new FieldSchema[]
            {
                new FieldSchema("sku", FieldType.String, true, null),
                new FieldSchema("supplier", FieldType.String, true, null),
                new FieldSchema("list_price", FieldType.Decimal, true, 2),
                new FieldSchema("active", FieldType.Boolean, true, null)
            });
            List<JsonObject> suppliers = new List<JsonObject>
            {
                JsonNode.Parse("{\"sku\":\"SKU-001\",\"supplier\":\"Acme\",\"list_price\":11.00,\"active\":true}")!.AsObject(),
                JsonNode.Parse("{\"sku\":\"SKU-001\",\"supplier\":\"Beta\",\"list_price\":12.00,\"active\":false}")!.AsObject(),
                JsonNode.Parse("{\"sku\":\"SKU-002\",\"supplier\":\"Acme\",\"list_price\":0.80,\"active\":true}")!.AsObject(),
                JsonNode.Parse("{\"sku\":\"SKU-004\",\"supplier\":\"Delta\",\"list_price\":9.00,\"active\":true}")!.AsObject()
            };
            Dictionary<string, TransformationTable> tables = new Dictionary<string, TransformationTable>
            {
                ["customers"] = new TransformationTable(customerSchema, customers),
                ["suppliers"] = new TransformationTable(supplierSchema, suppliers)
            };
            return tables;
        }

        private static TransformationStepCount FindStep(TransformationResult result, string name)
        {
            for (int index = 0; index < result.StepCounts.Count; index++)
            {
                if (string.Equals(result.StepCounts[index].StepName, name, StringComparison.Ordinal))
                {
                    return result.StepCounts[index];
                }
            }

            throw new InvalidOperationException("Step '" + name + "' was not found in the result.");
        }

        private static FieldLineageEntry FindLineage(TransformationResult result, string field)
        {
            for (int index = 0; index < result.Lineage.Count; index++)
            {
                if (string.Equals(result.Lineage[index].Field, field, StringComparison.Ordinal))
                {
                    return result.Lineage[index];
                }
            }

            throw new InvalidOperationException("Field '" + field + "' was not found in the lineage.");
        }
    }
}
