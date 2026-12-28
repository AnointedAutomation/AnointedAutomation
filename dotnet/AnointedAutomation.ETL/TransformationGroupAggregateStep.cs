// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using System.Threading;
using AnointedAutomation.Logging;

namespace AnointedAutomation.ETL
{
    /// <summary>
    /// The GROUP step: groups rows by typed key values and computes count, sum, min, max and average in decimal with
    /// the same first-appearance group order and missing/null distinction as AnointedAutomation.Reporting.
    /// </summary>
    internal static class TransformationGroupAggregateStep
    {
        private const string GroupPrefix = "GroupAggregate step '";
        private const string OutputSuffix = "' aggregate '";

        public static TransformationStepOutcome Execute(
            TransformationStep step,
            int stepIndex,
            TableState input,
            TransformationOptions options,
            SpillDirectory spill,
            CancellationToken cancellationToken)
        {
            List<string> groupFields = ResolveGroupFields(step, input.Schema);
            GroupPlan plan = BuildPlan(step, input, groupFields);
            GroupState state = new GroupState(plan);
            int rowIndex = 0;
            foreach (JsonObject row in input.Rows.ReadRows(cancellationToken))
            {
                cancellationToken.ThrowIfCancellationRequested();
                state.AddRow(row, rowIndex, step);
                rowIndex++;
            }

            RowStore output = new RowStore(spill, options.MaxInMemoryRows);
            state.WriteRows(output, cancellationToken);
            DataSchema outputSchema = TransformationEngine.WithSchemaName(input.Schema, plan.OutputFields);
            TransformationStepCount count = new TransformationStepCount(stepIndex, step.Name, step.Kind, input.Rows.Count, output.Count, 0, 0, 0, 0, 0, 0, 0, 0, 0);
            return new TransformationStepOutcome(new TableState(outputSchema, output, plan.Origins, plan.Producers), count, new List<LookupIssue>());
        }

        private static List<string> ResolveGroupFields(TransformationStep step, DataSchema schema)
        {
            List<string> groupFields = new List<string>();
            if (step.GroupByFields == null)
            {
                return groupFields;
            }

            for (int index = 0; index < step.GroupByFields.Count; index++)
            {
                TransformationValues.RequireField(schema, step.GroupByFields[index], step.Name);
                groupFields.Add(step.GroupByFields[index]);
            }

            return groupFields;
        }

        private static GroupPlan BuildPlan(TransformationStep step, TableState input, List<string> groupFields)
        {
            GroupPlan plan = new GroupPlan();
            plan.SyntheticGroup = groupFields.Count == 0;
            if (!plan.SyntheticGroup)
            {
                plan.GroupFields.AddRange(groupFields);
                AddGroupOutputs(input, plan);
            }

            AddAggregateOutputs(step, input, plan);
            return plan;
        }

        private static void AddGroupOutputs(TableState input, GroupPlan plan)
        {
            for (int index = 0; index < plan.GroupFields.Count; index++)
            {
                FieldSchema field = TransformationValues.RequireField(input.Schema, plan.GroupFields[index], "group");
                plan.GroupSchemas.Add(field);
                plan.OutputFieldNames.Add(field.Name);
                plan.OutputFields.Add(field);
                plan.Origins[field.Name] = new List<string>(input.Origins[field.Name]);
                plan.Producers[field.Name] = input.Producers[field.Name];
            }
        }

        private static void AddAggregateOutputs(TransformationStep step, TableState input, GroupPlan plan)
        {
            for (int index = 0; index < step.Aggregates!.Count; index++)
            {
                AddAggregateOutput(step, input, step.Aggregates[index], plan);
            }
        }

        private static void AddAggregateOutput(TransformationStep step, TableState input, AggregateSpec aggregate, GroupPlan plan)
        {
            FieldSchema? sourceField = ResolveAggregateSource(step, input.Schema, aggregate);
            plan.Aggregates.Add(aggregate);
            plan.AggregateSources.Add(sourceField);
            plan.OutputFieldNames.Add(aggregate.OutputField);
            plan.OutputFields.Add(CreateAggregateField(aggregate, sourceField));
            plan.Origins[aggregate.OutputField] = aggregate.SourceField == null ? new List<string>() : new List<string>(input.Origins[aggregate.SourceField]);
            plan.Producers[aggregate.OutputField] = step.Name;
        }

        private static FieldSchema? ResolveAggregateSource(TransformationStep step, DataSchema schema, AggregateSpec aggregate)
        {
            if (aggregate.SourceField == null)
            {
                if (aggregate.Kind != TransformationAggregateKind.Count)
                {
                    throw new TransformationException(GroupPrefix + step.Name + OutputSuffix + aggregate.OutputField + "' requires a source field.");
                }

                return null;
            }

            FieldSchema sourceField = TransformationValues.RequireField(schema, aggregate.SourceField, step.Name);
            if (aggregate.Kind != TransformationAggregateKind.Count && sourceField.Type != FieldType.Integer && sourceField.Type != FieldType.Decimal)
            {
                throw new TransformationException(GroupPrefix + step.Name + OutputSuffix + aggregate.OutputField + "' requires an Integer or Decimal source field; '" + sourceField.Name + "' is " + sourceField.Type + ".");
            }

            return sourceField;
        }

        private static FieldSchema CreateAggregateField(AggregateSpec aggregate, FieldSchema? sourceField)
        {
            if (aggregate.Kind == TransformationAggregateKind.Count)
            {
                return new FieldSchema(aggregate.OutputField, FieldType.Integer, true, null);
            }

            int scale = sourceField!.Type == FieldType.Decimal && sourceField.Scale.HasValue ? sourceField.Scale.Value : 0;
            if (aggregate.Kind == TransformationAggregateKind.Average)
            {
                scale = scale + 4 > 28 ? 28 : scale + 4;
            }

            return new FieldSchema(aggregate.OutputField, FieldType.Decimal, true, scale);
        }

        private sealed class MissingGroupValue
        {
            public static readonly MissingGroupValue Instance = new MissingGroupValue();
        }

        private sealed class GroupPlan
        {
            public bool SyntheticGroup;

            public readonly List<AggregateSpec> Aggregates = new List<AggregateSpec>();
            public readonly List<FieldSchema?> AggregateSources = new List<FieldSchema?>();
            public readonly List<string> GroupFields = new List<string>();
            public readonly List<FieldSchema> GroupSchemas = new List<FieldSchema>();

            public readonly Dictionary<string, List<string>> Origins = new Dictionary<string, List<string>>(StringComparer.Ordinal);

            public readonly List<string> OutputFieldNames = new List<string>();
            public readonly List<FieldSchema> OutputFields = new List<FieldSchema>();

            public readonly Dictionary<string, string> Producers = new Dictionary<string, string>(StringComparer.Ordinal);
        }

        private sealed class GroupState
        {
            private readonly Dictionary<GroupKey, GroupAccumulator> groups = new Dictionary<GroupKey, GroupAccumulator>();
            private readonly List<GroupKey> order = new List<GroupKey>();
            private readonly GroupPlan plan;

            public GroupState(GroupPlan plan)
            {
                this.plan = plan;
            }

            public void AddRow(JsonObject row, int rowIndex, TransformationStep step)
            {
                GroupKey key = BuildKey(row, rowIndex, step);
                GroupAccumulator? accumulator;
                if (!groups.TryGetValue(key, out accumulator))
                {
                    accumulator = new GroupAccumulator(plan, step.Name);
                    groups[key] = accumulator;
                    order.Add(key);
                }

                accumulator.AddRow(row, rowIndex, step.Name);
            }

            public void WriteRows(RowStore output, CancellationToken cancellationToken)
            {
                for (int index = 0; index < order.Count; index++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    GroupKey key = order[index];
                    GroupAccumulator accumulator = groups[key];
                    output.Add(BuildOutputRow(key, accumulator));
                }
            }

            private GroupKey BuildKey(JsonObject row, int rowIndex, TransformationStep step)
            {
                if (plan.SyntheticGroup)
                {
                    return new GroupKey(new object?[] { 1L });
                }

                object?[] values = new object?[plan.GroupFields.Count];
                for (int index = 0; index < plan.GroupFields.Count; index++)
                {
                    values[index] = ReadGroupValue(row, plan.GroupFields[index], plan.GroupSchemas[index], rowIndex, step.Name);
                }

                return new GroupKey(values);
            }

            private static object? ReadGroupValue(JsonObject row, string fieldName, FieldSchema field, int rowIndex, string stepName)
            {
                JsonNode? node;
                if (!row.TryGetPropertyValue(fieldName, out node))
                {
                    return MissingGroupValue.Instance;
                }

                if (node == null)
                {
                    return null;
                }

                return TransformationValues.ReadTyped(node, field, rowIndex, stepName);
            }

            private JsonObject BuildOutputRow(GroupKey key, GroupAccumulator accumulator)
            {
                JsonObject row = new JsonObject();
                if (!plan.SyntheticGroup)
                {
                    AppendGroupValues(row, key);
                }

                AppendAggregateValues(row, accumulator);
                return row;
            }

            private void AppendGroupValues(JsonObject row, GroupKey key)
            {
                for (int index = 0; index < plan.GroupFields.Count; index++)
                {
                    object? value = key.Values[index];
                    if (ReferenceEquals(value, MissingGroupValue.Instance))
                    {
                        continue;
                    }

                    string fieldName = plan.GroupFields[index];
                    if (value == null)
                    {
                        row[fieldName] = null;
                    }
                    else
                    {
                        row[fieldName] = GroupValueToNode(value, plan.GroupSchemas[index]);
                    }
                }
            }

            private void AppendAggregateValues(JsonObject row, GroupAccumulator accumulator)
            {
                for (int index = 0; index < plan.Aggregates.Count; index++)
                {
                    string fieldName = plan.Aggregates[index].OutputField;
                    object? value = accumulator.GetResult(index);
                    if (value == null)
                    {
                        row[fieldName] = null;
                    }
                    else if (value is long longValue)
                    {
                        row[fieldName] = JsonValue.Create(longValue);
                    }
                    else if (value is decimal decimalValue)
                    {
                        row[fieldName] = JsonValue.Create(decimalValue);
                    }
                    else
                    {
                        throw new TransformationException(GroupPrefix + "group' produced an unsupported aggregate cell for field '" + fieldName + "'.");
                    }
                }
            }

            private static JsonNode GroupValueToNode(object value, FieldSchema field)
            {
                if (value is string stringValue)
                {
                    return JsonValue.Create(stringValue);
                }

                if (value is long longValue)
                {
                    return JsonValue.Create(longValue);
                }

                if (value is decimal decimalValue)
                {
                    return JsonValue.Create(decimalValue);
                }

                if (value is bool boolValue)
                {
                    return JsonValue.Create(boolValue);
                }

                if (value is DateTimeOffset dateValue)
                {
                    return JsonValue.Create(TransformationValues.FormatUtc(dateValue));
                }

                throw new TransformationException("Group aggregate produced an unsupported group value for field '" + field.Name + "'.");
            }
        }

        private sealed class GroupKey : IEquatable<GroupKey>
        {
            private readonly int hashCode;
            private readonly object?[] values;

            public GroupKey(object?[] values)
            {
                this.values = values;
                int hash = 17;
                for (int index = 0; index < values.Length; index++)
                {
                    hash = (hash * 31) + (values[index] == null ? 0 : values[index]!.GetHashCode());
                }

                hashCode = hash;
            }

            public object?[] Values
            {
                get { return values; }
            }

            public bool Equals(GroupKey? other)
            {
                if (other == null || values.Length != other.values.Length)
                {
                    return false;
                }

                for (int index = 0; index < values.Length; index++)
                {
                    if (!object.Equals(values[index], other.values[index]))
                    {
                        return false;
                    }
                }

                return true;
            }

            public override bool Equals(object? obj)
            {
                return Equals(obj as GroupKey);
            }

            public override int GetHashCode()
            {
                return hashCode;
            }
        }

        private sealed class GroupAccumulator
        {
            private readonly decimal?[] maximums;
            private readonly decimal?[] minimums;
            private readonly int[] nonNullCounts;
            private readonly GroupPlan plan;
            private readonly string stepName;
            private readonly decimal?[] sums;

            private int rowCount;

            public GroupAccumulator(GroupPlan plan, string stepName)
            {
                this.plan = plan;
                this.stepName = stepName;
                int count = plan.Aggregates.Count;
                nonNullCounts = new int[count];
                maximums = new decimal?[count];
                minimums = new decimal?[count];
                sums = new decimal?[count];
            }

            public void AddRow(JsonObject row, int rowIndex, string stepName)
            {
                rowCount++;
                for (int index = 0; index < plan.Aggregates.Count; index++)
                {
                    AddAggregate(index, row, rowIndex, stepName);
                }
            }

            public object? GetResult(int index)
            {
                AggregateSpec aggregate = plan.Aggregates[index];
                if (aggregate.Kind == TransformationAggregateKind.Count)
                {
                    return aggregate.SourceField == null ? (long)rowCount : (long)nonNullCounts[index];
                }

                if (aggregate.Kind == TransformationAggregateKind.Sum)
                {
                    return sums[index];
                }

                if (aggregate.Kind == TransformationAggregateKind.Min)
                {
                    return minimums[index];
                }

                if (aggregate.Kind == TransformationAggregateKind.Max)
                {
                    return maximums[index];
                }

                if (aggregate.Kind == TransformationAggregateKind.Average)
                {
                    int count = nonNullCounts[index];
                    if (count == 0 || sums[index] == null)
                    {
                        return null;
                    }

                    return sums[index]!.Value / count;
                }

                throw new TransformationException(GroupPrefix + stepName + OutputSuffix + aggregate.OutputField + "' uses unsupported aggregate kind " + aggregate.Kind + ".");
            }

            private void AddAggregate(int index, JsonObject row, int rowIndex, string stepName)
            {
                AggregateSpec aggregate = plan.Aggregates[index];
                FieldSchema? source = plan.AggregateSources[index];
                if (source == null)
                {
                    return;
                }

                JsonNode? node;
                if (!row.TryGetPropertyValue(source.Name, out node) || node == null)
                {
                    return;
                }

                object typed = TransformationValues.ReadTyped(node, source, rowIndex, stepName);
                nonNullCounts[index]++;
                if (aggregate.Kind == TransformationAggregateKind.Count)
                {
                    return;
                }

                AddNumeric(index, aggregate, ToDecimal(typed));
            }

            private void AddNumeric(int index, AggregateSpec aggregate, decimal value)
            {
                if (aggregate.Kind == TransformationAggregateKind.Sum || aggregate.Kind == TransformationAggregateKind.Average)
                {
                    sums[index] = sums[index] == null ? value : AddDecimal(sums[index]!.Value, value, aggregate);
                }
                else if (aggregate.Kind == TransformationAggregateKind.Min)
                {
                    UpdateMinimum(index, value);
                }
                else if (aggregate.Kind == TransformationAggregateKind.Max)
                {
                    UpdateMaximum(index, value);
                }
            }

            private void UpdateMinimum(int index, decimal value)
            {
                if (minimums[index] == null || value < minimums[index]!.Value)
                {
                    minimums[index] = value;
                }
            }

            private void UpdateMaximum(int index, decimal value)
            {
                if (maximums[index] == null || value > maximums[index]!.Value)
                {
                    maximums[index] = value;
                }
            }

            private decimal AddDecimal(decimal left, decimal right, AggregateSpec aggregate)
            {
                try
                {
                    return left + right;
                }
                catch (OverflowException ex)
                {
                    LogMessage.Warning("ETL.TransformationGroupAggregateStep: aggregate output '" + aggregate.OutputField + "' in step '" + stepName + "' overflowed while summing values.", ex, ("step", stepName), ("outputField", aggregate.OutputField), ("exceptionType", ex.GetType().Name));
                    throw new TransformationException(GroupPrefix + stepName + OutputSuffix + aggregate.OutputField + "' overflowed while summing values.", ex);
                }
            }

            private static decimal ToDecimal(object value)
            {
                if (value is decimal decimalValue)
                {
                    return decimalValue;
                }

                if (value is long longValue)
                {
                    return longValue;
                }

                throw new InvalidOperationException("An aggregate source field did not read as an Integer or Decimal.");
            }
        }
    }
}
