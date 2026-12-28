// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using AnointedAutomation.Logging;

namespace AnointedAutomation.ETL
{
    /// <summary>Typed lookup joins with explicit cardinality, expansion budgets, ambiguous/missing reporting and spill partitioning.</summary>
    internal static class TransformationJoiner
    {
        private const string LookupPrefix = "Lookup step '";
        private const int MaxPartitions = 128;
        private const string OutputRangeSuffix = "' output order exceeds the supported row range.";

        public static TransformationStepOutcome Execute(
            TransformationStep step,
            int stepIndex,
            TableState input,
            Dictionary<string, TransformationTable> tables,
            TransformationOptions options,
            SpillDirectory spill,
            CancellationToken cancellationToken)
        {
            TransformationTable? rightTable;
            if (!tables.TryGetValue(step.TableName!, out rightTable))
            {
                throw new TransformationException(LookupPrefix + step.Name + "' names table '" + step.TableName + "', which was not supplied.");
            }

            JoinPlan plan = BuildJoinPlan(step, input, rightTable);
            JoinCounters counters = new JoinCounters();
            List<LookupIssue> issues = new List<LookupIssue>();
            RowStore output = new RowStore(spill, options.MaxInMemoryRows);
            int leftCount = input.Rows.Count;
            int rightCount = rightTable.Rows.Count;
            bool inMemory = leftCount <= options.MaxInMemoryRows && rightCount <= options.MaxInMemoryRows;
            if (inMemory)
            {
                ExecuteInMemory(step, input, rightTable, plan, options, output, counters, issues, cancellationToken);
            }
            else
            {
                ExecutePartitioned(step, input, rightTable, plan, options, spill, output, counters, issues, cancellationToken);
            }

            AddMissingKeyIssue(step, counters, issues);
            TransformationStepCount count = BuildStepCount(stepIndex, step, leftCount, output.Count, counters);
            return new TransformationStepOutcome(new TableState(plan.OutputSchema, output, plan.Origins, plan.Producers), count, issues);
        }

        private static void AddMissingKeyIssue(TransformationStep step, JoinCounters counters, List<LookupIssue> issues)
        {
            if (counters.MissingKeyLeft > 0 || counters.MissingKeyRight > 0)
            {
                issues.Add(new LookupIssue(step.Name, TransformationValues.KeyHash("<missing>"), "missing-key", counters.MissingKeyLeft, counters.MissingKeyRight));
            }
        }

        private static TransformationStepCount BuildStepCount(int stepIndex, TransformationStep step, int leftCount, int outputCount, JoinCounters counters)
        {
            return new TransformationStepCount(
                stepIndex,
                step.Name,
                step.Kind,
                leftCount,
                outputCount,
                0,
                0,
                0,
                counters.UnmatchedLeft,
                counters.UnmatchedRight,
                counters.AmbiguousLookups,
                counters.ExpandedRows,
                counters.RightOnly,
                0);
        }

        private sealed class JoinPlan
        {
            public JoinPlan(
                List<FieldSchema> rightFields,
                DataSchema outputSchema,
                Dictionary<string, List<string>> origins,
                Dictionary<string, string> producers)
            {
                RightFields = rightFields;
                OutputSchema = outputSchema;
                Origins = origins;
                Producers = producers;
            }

            public DataSchema OutputSchema { get; }

            public Dictionary<string, List<string>> Origins { get; }

            public Dictionary<string, string> Producers { get; }

            public List<FieldSchema> RightFields { get; }
        }

        private static JoinPlan BuildJoinPlan(TransformationStep step, TableState input, TransformationTable rightTable)
        {
            ValidateLookupKeys(step, input.Schema, rightTable.Schema);
            List<FieldSchema> rightFields = ResolveRightFields(step, rightTable.Schema);
            List<FieldSchema> outputFields = new List<FieldSchema>(input.Schema.Fields.Count + rightFields.Count);
            for (int index = 0; index < input.Schema.Fields.Count; index++)
            {
                outputFields.Add(input.Schema.Fields[index]);
            }

            Dictionary<string, List<string>> origins = TransformationEngine.CloneOrigins(input.Origins);
            Dictionary<string, string> producers = TransformationEngine.CloneProducers(input.Producers);
            HashSet<string> outputNames = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < input.Schema.Fields.Count; index++)
            {
                outputNames.Add(input.Schema.Fields[index].Name);
            }

            for (int index = 0; index < rightFields.Count; index++)
            {
                AddRightOutputField(step, rightFields[index], outputFields, origins, producers, outputNames);
            }

            return new JoinPlan(rightFields, new DataSchema(input.Schema.Name, outputFields), origins, producers);
        }

        private static void AddRightOutputField(
            TransformationStep step,
            FieldSchema rightField,
            List<FieldSchema> outputFields,
            Dictionary<string, List<string>> origins,
            Dictionary<string, string> producers,
            HashSet<string> outputNames)
        {
            string outputName = step.RightPrefix! + rightField.Name;
            if (!outputNames.Add(outputName))
            {
                throw new TransformationException(LookupPrefix + step.Name + "' right field '" + rightField.Name + "' with prefix '" + step.RightPrefix + "' collides with output field '" + outputName + "'.");
            }

            bool required = step.JoinKind == LookupJoinKind.Inner && rightField.Required;
            outputFields.Add(new FieldSchema(outputName, rightField.Type, required, rightField.Scale));
            origins[outputName] = new List<string> { step.TableName + "." + rightField.Name };
            producers[outputName] = step.Name;
        }

        private static void ValidateLookupKeys(TransformationStep step, DataSchema leftSchema, DataSchema rightSchema)
        {
            for (int index = 0; index < step.LeftKeyFields!.Count; index++)
            {
                FieldSchema leftField = TransformationValues.RequireField(leftSchema, step.LeftKeyFields[index], step.Name);
                FieldSchema rightField = TransformationValues.RequireField(rightSchema, step.RightKeyFields![index], step.Name);
                TransformationEngine.RequireSameFieldType(leftField, rightField, step.Name, "Lookup key");
            }
        }

        private static List<FieldSchema> ResolveRightFields(TransformationStep step, DataSchema rightSchema)
        {
            List<FieldSchema> fields = new List<FieldSchema>();
            if (step.RightFields == null)
            {
                fields.AddRange(rightSchema.Fields);
                return fields;
            }

            for (int index = 0; index < step.RightFields.Count; index++)
            {
                fields.Add(TransformationValues.RequireField(rightSchema, step.RightFields[index], step.Name));
            }

            return fields;
        }

        private static void ExecuteInMemory(
            TransformationStep step,
            TableState input,
            TransformationTable rightTable,
            JoinPlan plan,
            TransformationOptions options,
            RowStore output,
            JoinCounters counters,
            List<LookupIssue> issues,
            CancellationToken cancellationToken)
        {
            InMemoryJoin join = new InMemoryJoin(step, input, rightTable, plan, options, output, counters, issues, cancellationToken);
            join.BuildIndex();
            foreach (JsonObject leftRow in input.Rows.ReadRows(cancellationToken))
            {
                cancellationToken.ThrowIfCancellationRequested();
                join.ProcessLeftRow(leftRow);
            }

            join.AddDuplicateRightIssues();
            join.EmitFullUnmatchedRight();
        }

        private sealed class InMemoryJoin
        {
            private readonly CancellationToken cancellationToken;
            private readonly Dictionary<string, int> ambiguousHits = new Dictionary<string, int>(StringComparer.Ordinal);
            private readonly JoinCounters counters;
            private readonly TableState input;
            private readonly List<LookupIssue> issues;
            private readonly List<string> keyOrder = new List<string>();
            private readonly HashSet<string> matchedRightKeys = new HashSet<string>(StringComparer.Ordinal);
            private readonly TransformationOptions options;
            private readonly RowStore output;
            private readonly JoinPlan plan;
            private readonly Dictionary<string, List<JsonObject>> rightIndex = new Dictionary<string, List<JsonObject>>(StringComparer.Ordinal);
            private readonly TransformationTable rightTable;
            private readonly TransformationStep step;

            public InMemoryJoin(
                TransformationStep step,
                TableState input,
                TransformationTable rightTable,
                JoinPlan plan,
                TransformationOptions options,
                RowStore output,
                JoinCounters counters,
                List<LookupIssue> issues,
                CancellationToken cancellationToken)
            {
                this.step = step;
                this.input = input;
                this.rightTable = rightTable;
                this.plan = plan;
                this.options = options;
                this.output = output;
                this.counters = counters;
                this.issues = issues;
                this.cancellationToken = cancellationToken;
            }

            public void BuildIndex()
            {
                for (int rowIndex = 0; rowIndex < rightTable.Rows.Count; rowIndex++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    JsonObject rightRow = rightTable.Rows[rowIndex];
                    string? key = TransformationValues.BuildLookupKey(rightRow, step.RightKeyFields!);
                    if (key == null)
                    {
                        counters.MissingKeyRight++;
                        continue;
                    }

                    List<JsonObject>? matches;
                    if (!rightIndex.TryGetValue(key, out matches))
                    {
                        matches = new List<JsonObject>();
                        rightIndex[key] = matches;
                        keyOrder.Add(key);
                    }

                    matches.Add(rightRow);
                }
            }

            public void ProcessLeftRow(JsonObject leftRow)
            {
                string? key = TransformationValues.BuildLookupKey(leftRow, step.LeftKeyFields!);
                if (key == null)
                {
                    counters.MissingKeyLeft++;
                    counters.UnmatchedLeft++;
                    EmitLeftOnly(leftRow);
                    return;
                }

                List<JsonObject>? matches;
                if (!rightIndex.TryGetValue(key, out matches))
                {
                    counters.UnmatchedLeft++;
                    EmitLeftOnly(leftRow);
                    return;
                }

                if (IsAmbiguous(matches))
                {
                    RecordAmbiguousHit(key, leftRow);
                    return;
                }

                EmitMatchSet(leftRow, key, matches);
            }

            private bool IsAmbiguous(List<JsonObject> matches)
            {
                return step.Cardinality == LookupCardinality.OneToOne && matches.Count > 1;
            }

            private void RecordAmbiguousHit(string key, JsonObject leftRow)
            {
                counters.AmbiguousLookups++;
                int hits;
                ambiguousHits.TryGetValue(key, out hits);
                ambiguousHits[key] = hits + 1;
                EmitLeftOnly(leftRow);
            }

            private void EmitLeftOnly(JsonObject leftRow)
            {
                if (step.JoinKind == LookupJoinKind.Inner)
                {
                    return;
                }

                EnsureBudget(step, counters, 1, options.MaxExpansionRows);
                output.Add(Compose(input.Schema, plan.RightFields, step.RightPrefix!, leftRow, null));
                counters.Emitted++;
            }

            private void EmitMatchSet(JsonObject leftRow, string key, List<JsonObject> matches)
            {
                EnsurePerKey(step, matches.Count, options);
                EnsureBudget(step, counters, matches.Count, options.MaxExpansionRows);
                matchedRightKeys.Add(key);
                for (int matchIndex = 0; matchIndex < matches.Count; matchIndex++)
                {
                    output.Add(Compose(input.Schema, plan.RightFields, step.RightPrefix!, leftRow, matches[matchIndex]));
                }

                counters.Emitted += matches.Count;
                counters.ExpandedRows += matches.Count - 1;
            }

            public void AddDuplicateRightIssues()
            {
                if (step.Cardinality != LookupCardinality.OneToOne)
                {
                    return;
                }

                for (int index = 0; index < keyOrder.Count; index++)
                {
                    string key = keyOrder[index];
                    List<JsonObject> matches = rightIndex[key];
                    if (matches.Count > 1)
                    {
                        int hits;
                        ambiguousHits.TryGetValue(key, out hits);
                        issues.Add(new LookupIssue(step.Name, TransformationValues.KeyHash(key), "ambiguous-right-key", hits, matches.Count));
                    }
                }
            }

            public void EmitFullUnmatchedRight()
            {
                if (step.JoinKind != LookupJoinKind.Full)
                {
                    return;
                }

                for (int rowIndex = 0; rowIndex < rightTable.Rows.Count; rowIndex++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    JsonObject rightRow = rightTable.Rows[rowIndex];
                    string? key = TransformationValues.BuildLookupKey(rightRow, step.RightKeyFields!);
                    if (key != null && matchedRightKeys.Contains(key))
                    {
                        continue;
                    }

                    EnsureBudget(step, counters, 1, options.MaxExpansionRows);
                    output.Add(Compose(input.Schema, plan.RightFields, step.RightPrefix!, null, rightRow));
                    counters.Emitted++;
                    counters.UnmatchedRight++;
                    counters.RightOnly++;
                }
            }
        }

        private static void ExecutePartitioned(
            TransformationStep step,
            TableState input,
            TransformationTable rightTable,
            JoinPlan plan,
            TransformationOptions options,
            SpillDirectory spill,
            RowStore output,
            JoinCounters counters,
            List<LookupIssue> issues,
            CancellationToken cancellationToken)
        {
            using (SequenceStore sequences = new SequenceStore(spill, options.MaxInMemoryRows))
            {
                PartitionJoin join = new PartitionJoin(step, input, rightTable, plan, options, spill, sequences, counters, issues, cancellationToken);
                join.PartitionRows();
                for (int bucket = 0; bucket < join.Partitions; bucket++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    join.ProcessBucket(bucket);
                }

                ExternalRowSorter.SortInto(sequences.ReadAll(cancellationToken), RowSequenceOrderComparer.Instance, spill, options.MaxInMemoryRows, output, cancellationToken);
            }
        }

        private sealed class RightBucket
        {
            public readonly Dictionary<string, int> AmbiguousHits = new Dictionary<string, int>(StringComparer.Ordinal);
            public readonly List<IndexedRow> Entries = new List<IndexedRow>();
            public readonly Dictionary<string, List<JsonObject>> Index = new Dictionary<string, List<JsonObject>>(StringComparer.Ordinal);
            public readonly List<string> KeyOrder = new List<string>();
            public readonly HashSet<string> MatchedKeys = new HashSet<string>(StringComparer.Ordinal);
        }

        private sealed class PartitionJoin
        {
            private readonly long baseSequence;
            private readonly CancellationToken cancellationToken;
            private readonly long multiplier;
            private readonly JoinCounters counters;
            private readonly TableState input;
            private readonly List<LookupIssue> issues;
            private readonly List<string> leftPaths = new List<string>();
            private readonly TransformationOptions options;
            private readonly JoinPlan plan;
            private readonly List<string> rightPaths = new List<string>();
            private readonly TransformationTable rightTable;
            private readonly SequenceStore sequences;
            private readonly SpillDirectory spill;
            private readonly TransformationStep step;

            public PartitionJoin(
                TransformationStep step,
                TableState input,
                TransformationTable rightTable,
                JoinPlan plan,
                TransformationOptions options,
                SpillDirectory spill,
                SequenceStore sequences,
                JoinCounters counters,
                List<LookupIssue> issues,
                CancellationToken cancellationToken)
            {
                this.step = step;
                this.input = input;
                this.rightTable = rightTable;
                this.plan = plan;
                this.options = options;
                this.spill = spill;
                this.sequences = sequences;
                this.counters = counters;
                this.issues = issues;
                this.cancellationToken = cancellationToken;
                int maxCount = input.Rows.Count > rightTable.Rows.Count ? input.Rows.Count : rightTable.Rows.Count;
                int partitionCount = (maxCount + options.MaxInMemoryRows - 1) / options.MaxInMemoryRows;
                if (partitionCount < 2)
                {
                    partitionCount = 2;
                }

                if (partitionCount > MaxPartitions)
                {
                    partitionCount = MaxPartitions;
                }

                Partitions = partitionCount;
                multiplier = (long)options.MaxExpansionPerKey + 1;
                baseSequence = checked((long)input.Rows.Count * multiplier);
            }

            public int Partitions { get; }

            public void PartitionRows()
            {
                for (int index = 0; index < Partitions; index++)
                {
                    leftPaths.Add(spill.NewFilePath("left-part"));
                    rightPaths.Add(spill.NewFilePath("right-part"));
                }

                StreamWriter?[] leftWriters = new StreamWriter?[Partitions];
                StreamWriter?[] rightWriters = new StreamWriter?[Partitions];
                try
                {
                    OpenWriters(leftPaths, leftWriters);
                    OpenWriters(rightPaths, rightWriters);
                    PartitionLeftRows(leftWriters);
                    PartitionRightRows(rightWriters);
                }
                finally
                {
                    CloseWriters(leftWriters);
                    CloseWriters(rightWriters);
                }
            }

            public void ProcessBucket(int bucket)
            {
                RightBucket right = LoadRightBucket(rightPaths[bucket]);
                ProcessBucketLeft(leftPaths[bucket], right);
                AddDuplicateRightIssues(right);
                EmitBucketUnmatchedRight(right);
            }

            private void PartitionLeftRows(StreamWriter?[] writers)
            {
                int leftIndex = 0;
                foreach (JsonObject leftRow in input.Rows.ReadRows(cancellationToken))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    string? key = TransformationValues.BuildLookupKey(leftRow, step.LeftKeyFields!);
                    if (key == null)
                    {
                        HandlePartitionMissingLeft(leftIndex, leftRow);
                    }
                    else
                    {
                        int bucket = StableHash.Bucket(key, Partitions);
                        WriteIndexed(writers[bucket]!, leftIndex, leftRow);
                    }

                    leftIndex++;
                }
            }

            private void HandlePartitionMissingLeft(int leftIndex, JsonObject leftRow)
            {
                counters.MissingKeyLeft++;
                counters.UnmatchedLeft++;
                if (step.JoinKind == LookupJoinKind.Inner)
                {
                    return;
                }

                EnsureBudget(step, counters, 1, options.MaxExpansionRows);
                sequences.Add(new RowSequence(CheckedAdd(step, CheckedMultiply(step, leftIndex, multiplier), 0), Compose(input.Schema, plan.RightFields, step.RightPrefix!, leftRow, null)));
                counters.Emitted++;
            }

            private void PartitionRightRows(StreamWriter?[] writers)
            {
                for (int rightIndex = 0; rightIndex < rightTable.Rows.Count; rightIndex++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    JsonObject rightRow = rightTable.Rows[rightIndex];
                    string? key = TransformationValues.BuildLookupKey(rightRow, step.RightKeyFields!);
                    if (key == null)
                    {
                        HandlePartitionMissingRight(rightIndex, rightRow);
                    }
                    else
                    {
                        int bucket = StableHash.Bucket(key, Partitions);
                        WriteIndexed(writers[bucket]!, rightIndex, rightRow);
                    }
                }
            }

            private void HandlePartitionMissingRight(int rightIndex, JsonObject rightRow)
            {
                counters.MissingKeyRight++;
                if (step.JoinKind != LookupJoinKind.Full)
                {
                    return;
                }

                EnsureBudget(step, counters, 1, options.MaxExpansionRows);
                sequences.Add(new RowSequence(CheckedAdd(step, baseSequence, rightIndex), Compose(input.Schema, plan.RightFields, step.RightPrefix!, null, rightRow)));
                counters.Emitted++;
                counters.UnmatchedRight++;
                counters.RightOnly++;
            }

            private RightBucket LoadRightBucket(string path)
            {
                RightBucket bucket = new RightBucket();
                using (StreamReader reader = new StreamReader(path, Encoding.UTF8))
                {
                    string? line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        IndexedRow entry = ReadIndexed(line);
                        bucket.Entries.Add(entry);
                        AddRightEntry(bucket, entry.Row);
                    }
                }

                return bucket;
            }

            private void AddRightEntry(RightBucket bucket, JsonObject rightRow)
            {
                string? key = TransformationValues.BuildLookupKey(rightRow, step.RightKeyFields!);
                if (key == null)
                {
                    return;
                }

                List<JsonObject>? matches;
                if (!bucket.Index.TryGetValue(key, out matches))
                {
                    matches = new List<JsonObject>();
                    bucket.Index[key] = matches;
                    bucket.KeyOrder.Add(key);
                }

                matches.Add(rightRow);
            }

            private void ProcessBucketLeft(string path, RightBucket right)
            {
                using (StreamReader reader = new StreamReader(path, Encoding.UTF8))
                {
                    string? line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        IndexedRow entry = ReadIndexed(line);
                        ProcessBucketLeftRow(entry, right);
                    }
                }
            }

            private void ProcessBucketLeftRow(IndexedRow entry, RightBucket right)
            {
                string key = TransformationValues.BuildLookupKey(entry.Row, step.LeftKeyFields!)!;
                List<JsonObject>? matches;
                if (!right.Index.TryGetValue(key, out matches))
                {
                    HandleBucketUnmatchedLeft(entry);
                    return;
                }

                if (step.Cardinality == LookupCardinality.OneToOne && matches.Count > 1)
                {
                    HandleBucketAmbiguousLeft(entry, key, right);
                    return;
                }

                EmitBucketMatches(entry, key, matches, right);
            }

            private void HandleBucketUnmatchedLeft(IndexedRow entry)
            {
                counters.UnmatchedLeft++;
                if (step.JoinKind == LookupJoinKind.Inner)
                {
                    return;
                }

                EnsureBudget(step, counters, 1, options.MaxExpansionRows);
                sequences.Add(new RowSequence(CheckedMultiply(step, entry.Index, multiplier), Compose(input.Schema, plan.RightFields, step.RightPrefix!, entry.Row, null)));
                counters.Emitted++;
            }

            private void HandleBucketAmbiguousLeft(IndexedRow entry, string key, RightBucket right)
            {
                counters.AmbiguousLookups++;
                int hits;
                right.AmbiguousHits.TryGetValue(key, out hits);
                right.AmbiguousHits[key] = hits + 1;
                if (step.JoinKind == LookupJoinKind.Inner)
                {
                    return;
                }

                EnsureBudget(step, counters, 1, options.MaxExpansionRows);
                sequences.Add(new RowSequence(CheckedMultiply(step, entry.Index, multiplier), Compose(input.Schema, plan.RightFields, step.RightPrefix!, entry.Row, null)));
                counters.Emitted++;
            }

            private void EmitBucketMatches(IndexedRow entry, string key, List<JsonObject> matches, RightBucket right)
            {
                EnsurePerKey(step, matches.Count, options);
                EnsureBudget(step, counters, matches.Count, options.MaxExpansionRows);
                right.MatchedKeys.Add(key);
                for (int matchIndex = 0; matchIndex < matches.Count; matchIndex++)
                {
                    long sequence = CheckedAdd(step, CheckedMultiply(step, entry.Index, multiplier), matchIndex);
                    sequences.Add(new RowSequence(sequence, Compose(input.Schema, plan.RightFields, step.RightPrefix!, entry.Row, matches[matchIndex])));
                }

                counters.Emitted += matches.Count;
                counters.ExpandedRows += matches.Count - 1;
            }

            private void AddDuplicateRightIssues(RightBucket right)
            {
                if (step.Cardinality != LookupCardinality.OneToOne)
                {
                    return;
                }

                for (int index = 0; index < right.KeyOrder.Count; index++)
                {
                    string key = right.KeyOrder[index];
                    List<JsonObject> matches = right.Index[key];
                    if (matches.Count > 1)
                    {
                        int hits;
                        right.AmbiguousHits.TryGetValue(key, out hits);
                        issues.Add(new LookupIssue(step.Name, TransformationValues.KeyHash(key), "ambiguous-right-key", hits, matches.Count));
                    }
                }
            }

            private void EmitBucketUnmatchedRight(RightBucket right)
            {
                if (step.JoinKind != LookupJoinKind.Full)
                {
                    return;
                }

                for (int index = 0; index < right.Entries.Count; index++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    IndexedRow entry = right.Entries[index];
                    string? key = TransformationValues.BuildLookupKey(entry.Row, step.RightKeyFields!);
                    if (key != null && right.MatchedKeys.Contains(key))
                    {
                        continue;
                    }

                    EnsureBudget(step, counters, 1, options.MaxExpansionRows);
                    sequences.Add(new RowSequence(CheckedAdd(step, baseSequence, entry.Index), Compose(input.Schema, plan.RightFields, step.RightPrefix!, null, entry.Row)));
                    counters.Emitted++;
                    counters.UnmatchedRight++;
                    counters.RightOnly++;
                }
            }

            private static void OpenWriters(List<string> paths, StreamWriter?[] writers)
            {
                for (int index = 0; index < paths.Count; index++)
                {
                    writers[index] = new StreamWriter(paths[index], false, new UTF8Encoding(false));
                }
            }

            private static void CloseWriters(StreamWriter?[] writers)
            {
                for (int index = 0; index < writers.Length; index++)
                {
                    if (writers[index] != null)
                    {
                        writers[index]!.Dispose();
                    }
                }
            }

            private static void WriteIndexed(StreamWriter writer, int index, JsonObject row)
            {
                writer.Write(index.ToString(CultureInfo.InvariantCulture));
                writer.Write('\t');
                writer.WriteLine(row.ToJsonString());
            }

            private static IndexedRow ReadIndexed(string line)
            {
                int tabIndex = line.IndexOf('\t', StringComparison.Ordinal);
                if (tabIndex <= 0)
                {
                    throw new InvalidOperationException("A lookup partition line does not have an index separator.");
                }

                int index = int.Parse(line.Substring(0, tabIndex), NumberStyles.Integer, CultureInfo.InvariantCulture);
                JsonNode? node = JsonNode.Parse(line.Substring(tabIndex + 1));
                JsonObject? row = node as JsonObject;
                if (row == null)
                {
                    throw new InvalidOperationException("A lookup partition line is not a JSON object.");
                }

                return new IndexedRow(index, row);
            }

            private static long CheckedMultiply(TransformationStep step, long value, long factor)
            {
                try
                {
                    return checked(value * factor);
                }
                catch (OverflowException ex)
                {
                    LogMessage.Warning("ETL.TransformationJoiner.CheckedMultiply: lookup step '" + step.Name + "' output order exceeds the supported row range.", ex, ("step", step.Name), ("exceptionType", ex.GetType().Name));
                    throw new TransformationException(LookupPrefix + step.Name + OutputRangeSuffix, ex);
                }
            }

            private static long CheckedAdd(TransformationStep step, long left, long right)
            {
                try
                {
                    return checked(left + right);
                }
                catch (OverflowException ex)
                {
                    LogMessage.Warning("ETL.TransformationJoiner.CheckedAdd: lookup step '" + step.Name + "' output order exceeds the supported row range.", ex, ("step", step.Name), ("exceptionType", ex.GetType().Name));
                    throw new TransformationException(LookupPrefix + step.Name + OutputRangeSuffix, ex);
                }
            }
        }

        private static void EnsurePerKey(TransformationStep step, int matchCount, TransformationOptions options)
        {
            if (matchCount > options.MaxExpansionPerKey)
            {
                throw new TransformationLimitExceededException(LookupPrefix + step.Name + "' key expansion matches " + matchCount + " right rows, which exceeds MaxExpansionPerKey " + options.MaxExpansionPerKey + ".");
            }
        }

        private static void EnsureBudget(TransformationStep step, JoinCounters counters, long adding, int maxExpansionRows)
        {
            if (counters.Emitted + adding > maxExpansionRows)
            {
                throw new TransformationLimitExceededException(LookupPrefix + step.Name + "' expansion exceeds MaxExpansionRows " + maxExpansionRows + ".");
            }
        }

        private static JsonObject Compose(DataSchema leftSchema, List<FieldSchema> rightFields, string prefix, JsonObject? leftRow, JsonObject? rightRow)
        {
            JsonObject composed = new JsonObject();
            if (leftRow != null)
            {
                AppendFields(composed, leftSchema, leftRow, string.Empty);
            }

            if (rightRow != null)
            {
                AppendRightFields(composed, rightFields, rightRow, prefix);
            }

            return composed;
        }

        private static void AppendFields(JsonObject composed, DataSchema schema, JsonObject row, string prefix)
        {
            for (int index = 0; index < schema.Fields.Count; index++)
            {
                AppendField(composed, row, schema.Fields[index].Name, prefix + schema.Fields[index].Name);
            }
        }

        private static void AppendRightFields(JsonObject composed, List<FieldSchema> rightFields, JsonObject row, string prefix)
        {
            for (int index = 0; index < rightFields.Count; index++)
            {
                AppendField(composed, row, rightFields[index].Name, prefix + rightFields[index].Name);
            }
        }

        private static void AppendField(JsonObject composed, JsonObject row, string sourceName, string outputName)
        {
            JsonNode? node;
            if (row.TryGetPropertyValue(sourceName, out node))
            {
                composed[outputName] = node == null ? null : node.DeepClone();
            }
        }

        private sealed class IndexedRow
        {
            public IndexedRow(int index, JsonObject row)
            {
                Index = index;
                Row = row;
            }

            public int Index { get; }

            public JsonObject Row { get; }
        }

        private sealed class JoinCounters
        {
            public int AmbiguousLookups;

            public long Emitted;

            public int ExpandedRows;

            public int MissingKeyLeft;

            public int MissingKeyRight;

            public int RightOnly;

            public int UnmatchedLeft;

            public int UnmatchedRight;
        }
    }
}
