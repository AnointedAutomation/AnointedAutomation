// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using AnointedAutomation.DataMapper;
using AnointedAutomation.GraphTheory;

namespace AnointedAutomation.ETL
{

    /// <summary>Validates a versioned migration plan against source and target schema profiles without writing anything.</summary>
    public static class MigrationPlanValidator
    {
        /// <summary>The only plan contract version this validator accepts.</summary>
        public const string SupportedPlanVersion = "1.0";

        /// <summary>Validates the plan and performs no target writes.</summary>
        /// <param name="plan">Plan to validate.</param>
        /// <param name="source">Source profile.</param>
        /// <param name="target">Target profile.</param>
        /// <param name="options">Explicit policy choices.</param>
        /// <returns>The validation result.</returns>
        public static MigrationPlanValidation Validate(MigrationPlan plan, SchemaProfile source, SchemaProfile target, MigrationValidationOptions options)
        {
            if (plan == null) { throw new ArgumentNullException(nameof(plan)); }
            if (source == null) { throw new ArgumentNullException(nameof(source)); }
            if (target == null) { throw new ArgumentNullException(nameof(target)); }
            if (options == null) { throw new ArgumentNullException(nameof(options)); }

            State state = new State(plan, source, target, options);
            ValidateVersion(state);
            if (state.HasBlockingVersion)
            {
                return state.Build();
            }

            ValidateObjectsExist(state);
            if (state.HasBlockingSchema)
            {
                return state.Build();
            }

            ValidateMappings(state);
            ValidateDroppedFields(state);
            ValidateKeys(state);
            ValidateReferences(state);
            ValidateCapabilities(state);
            ValidateOrder(state);
            return state.Build();
        }

        private static void ValidateVersion(State state)
        {
            if (!string.Equals(state.Plan.PlanVersion, SupportedPlanVersion, StringComparison.Ordinal))
            {
                state.AddError(PlanFindingCode.UnsupportedPlanVersion, MigrationDimension.PlanVersion, "PlanVersion", "Plan version '" + state.Plan.PlanVersion + "' is not supported; this validator accepts '" + SupportedPlanVersion + "'.");
                state.HasBlockingVersion = true;
            }
        }

        private static void ValidateObjectsExist(State state)
        {
            state.SourceObject = state.Source.FindObject(state.Plan.SourceSchemaName);
            if (state.SourceObject == null)
            {
                state.AddError(PlanFindingCode.UnknownSourceObject, MigrationDimension.KeyCrosswalk, state.Plan.SourceSchemaName, "The source profile '" + state.Source.Name + "' has no object '" + state.Plan.SourceSchemaName + "'.");
            }

            state.TargetObject = state.Target.FindObject(state.Plan.TargetSchemaName);
            if (state.TargetObject == null)
            {
                state.AddError(PlanFindingCode.UnknownTargetObject, MigrationDimension.KeyCrosswalk, state.Plan.TargetSchemaName, "The target profile '" + state.Target.Name + "' has no object '" + state.Plan.TargetSchemaName + "'.");
            }

            state.HasBlockingSchema = state.SourceObject == null || state.TargetObject == null;
        }

        private static void ValidateMappings(State state)
        {
            SchemaObjectProfile sourceObject = state.SourceObject!;
            SchemaObjectProfile targetObject = state.TargetObject!;
            state.MappedTargetFields = new HashSet<string>(targetObject.FieldComparer);
            HashSet<string> seenTargets = new HashSet<string>(targetObject.FieldComparer);
            for (int i = 0; i < state.Plan.Mappings.Count; i++)
            {
                FieldMapping mapping = state.Plan.Mappings[i];
                if (!seenTargets.Add(mapping.TargetPath))
                {
                    state.AddError(PlanFindingCode.DuplicateTargetPath, MigrationDimension.Mapping, mapping.TargetPath, "More than one mapping writes the target path '" + mapping.TargetPath + "'.");
                }

                string sourceName = TopSegment(mapping.SourcePath);
                string targetName = TopSegment(mapping.TargetPath);
                state.MappedTargetFields.Add(targetName);
                state.MappedTargetPaths.Add(mapping.TargetPath);
                FieldProfile? sourceField = sourceObject.FindField(sourceName);
                FieldProfile? targetField = targetObject.FindField(targetName);
                if (sourceField == null)
                {
                    state.AddError(PlanFindingCode.UnknownSourceField, MigrationDimension.Mapping, mapping.SourcePath, "The mapping source '" + mapping.SourcePath + "' names a field that '" + sourceObject.Name + "' does not declare.");
                }

                if (targetField == null)
                {
                    state.AddError(PlanFindingCode.UnknownTargetField, MigrationDimension.Mapping, mapping.TargetPath, "The mapping target '" + mapping.TargetPath + "' names a field that '" + targetObject.Name + "' does not declare.");
                }

                if (!string.Equals(mapping.SourcePath, mapping.TargetPath, StringComparison.Ordinal))
                {
                    state.RenamedFields.Add(mapping.SourcePath + "->" + mapping.TargetPath);
                }

                if (sourceField == null || targetField == null)
                {
                    continue;
                }

                ValidateType(state, mapping, sourceField, targetField);
                ValidateNullability(state, mapping, sourceField, targetField);
                ValidateShape(state, mapping, sourceField, targetField);
            }
        }

        private static void ValidateType(State state, FieldMapping mapping, FieldProfile sourceField, FieldProfile targetField)
        {
            if (sourceField.Type == targetField.Type)
            {
                ValidateSameType(state, mapping, sourceField, targetField);
                return;
            }

            if (sourceField.Type == FieldType.Integer && targetField.Type == FieldType.Decimal)
            {
                if (targetField.Precision == null)
                {
                    state.AddWarning(PlanFindingCode.DecimalPrecisionUnknown, MigrationDimension.DecimalPrecision, mapping.TargetPath, "The target decimal declares no precision, so it is unknown whether it holds every 64-bit integer from '" + mapping.SourcePath + "'.");
                    return;
                }

                int targetIntegerDigits = IntegerDigits(targetField);
                if (targetIntegerDigits < Int64IntegerDigits)
                {
                    state.AddWarning(PlanFindingCode.DecimalPrecisionLoss, MigrationDimension.DecimalPrecision, mapping.TargetPath, "The target decimal holds " + targetIntegerDigits + " integer digits, fewer than the " + Int64IntegerDigits + " a 64-bit integer from '" + mapping.SourcePath + "' may need.");
                }

                return;
            }

            if (sourceField.Type == FieldType.Decimal && targetField.Type == FieldType.Integer)
            {
                if (mapping.Converter == null)
                {
                    state.AddError(PlanFindingCode.LossyTypeConversion, MigrationDimension.TypeConversion, mapping.TargetPath, "Decimal '" + mapping.SourcePath + "' cannot become integer '" + mapping.TargetPath + "' without an explicit converter.");
                }
                else
                {
                    state.AddWarning(PlanFindingCode.TypeConversionByConverter, MigrationDimension.TypeConversion, mapping.TargetPath, "Decimal '" + mapping.SourcePath + "' becomes integer '" + mapping.TargetPath + "' through an explicit converter.");
                }

                return;
            }

            if (mapping.Converter == null)
            {
                state.AddError(PlanFindingCode.UnsupportedTypeConversion, MigrationDimension.TypeConversion, mapping.TargetPath, "The type change " + sourceField.Type + " to " + targetField.Type + " for '" + mapping.TargetPath + "' needs an explicit converter.");
            }
            else
            {
                state.AddWarning(PlanFindingCode.TypeConversionByConverter, MigrationDimension.TypeConversion, mapping.TargetPath, "The type change " + sourceField.Type + " to " + targetField.Type + " for '" + mapping.TargetPath + "' uses an explicit converter.");
            }
        }

        private static void ValidateSameType(State state, FieldMapping mapping, FieldProfile sourceField, FieldProfile targetField)
        {
            if (sourceField.Type == FieldType.Decimal)
            {
                ValidateDecimalBounds(state, mapping, sourceField, targetField);
            }

            if (sourceField.Type == FieldType.DateTimeUtc)
            {
                ValidateTimeZone(state, mapping, sourceField, targetField);
            }

            ValidateMaxLength(state, mapping, sourceField, targetField);
        }

        private static void ValidateTimeZone(State state, FieldMapping mapping, FieldProfile sourceField, FieldProfile targetField)
        {
            if (string.Equals(sourceField.TimeZone, targetField.TimeZone, StringComparison.Ordinal))
            {
                return;
            }

            if (sourceField.TimeZone == null || targetField.TimeZone == null)
            {
                string declared = sourceField.TimeZone == null ? targetField.TimeZone! : sourceField.TimeZone;
                string side = sourceField.TimeZone == null ? "target" : "source";
                ReportTimeZone(state, mapping, "Only the " + side + " field declares the time zone '" + declared + "'.");
                return;
            }

            ReportTimeZone(state, mapping, "The source time zone '" + sourceField.TimeZone + "' of '" + mapping.SourcePath + "' differs from the target time zone '" + targetField.TimeZone + "' of '" + mapping.TargetPath + "'.");
        }

        private static void ReportTimeZone(State state, FieldMapping mapping, string detail)
        {
            if (mapping.Converter == null)
            {
                state.AddError(PlanFindingCode.TimeZoneConversion, MigrationDimension.TimeZone, mapping.TargetPath, detail + " The mapping has no explicit converter, so the value would shift silently.");
                return;
            }

            state.AddWarning(PlanFindingCode.TimeZoneConversion, MigrationDimension.TimeZone, mapping.TargetPath, detail + " The mapping converts the value explicitly.");
        }

        private static void ValidateDecimalBounds(State state, FieldMapping mapping, FieldProfile sourceField, FieldProfile targetField)
        {
            if (sourceField.Scale != null && targetField.Scale != null && sourceField.Scale.Value > targetField.Scale.Value)
            {
                state.AddError(PlanFindingCode.DecimalScaleLoss, MigrationDimension.DecimalPrecision, mapping.TargetPath, "The source scale " + sourceField.Scale + " of '" + mapping.SourcePath + "' is larger than the target scale " + targetField.Scale + ".");
            }

            if (sourceField.Precision != null && targetField.Precision != null && IntegerDigits(sourceField) > IntegerDigits(targetField))
            {
                state.AddError(PlanFindingCode.DecimalPrecisionLoss, MigrationDimension.DecimalPrecision, mapping.TargetPath, "The source '" + mapping.SourcePath + "' holds " + IntegerDigits(sourceField) + " integer digits, more than the " + IntegerDigits(targetField) + " of the target.");
            }
        }

        /// <summary>A signed 64-bit integer needs 19 decimal digits (9,223,372,036,854,775,807).</summary>
        private const int Int64IntegerDigits = 19;

        /// <summary>Digits left of the decimal point: precision minus scale. A declared precision always has a declared scale.</summary>
        private static int IntegerDigits(FieldProfile field)
        {
            return field.Precision!.Value - field.Scale!.Value;
        }

        private static void ValidateMaxLength(State state, FieldMapping mapping, FieldProfile sourceField, FieldProfile targetField)
        {
            if (targetField.MaxLength == null)
            {
                return;
            }

            if (sourceField.MaxLength == null || sourceField.MaxLength.Value > targetField.MaxLength.Value)
            {
                state.AddWarning(PlanFindingCode.NarrowedMaxLength, MigrationDimension.TypeConversion, mapping.TargetPath, "The target length bound " + targetField.MaxLength + " of '" + mapping.TargetPath + "' may cut values from '" + mapping.SourcePath + "'.");
            }
        }

        private static void ValidateNullability(State state, FieldMapping mapping, FieldProfile sourceField, FieldProfile targetField)
        {
            if (targetField.Nullable)
            {
                return;
            }

            if (sourceField.Nullable && mapping.DefaultValue == null)
            {
                state.AddError(PlanFindingCode.NullIntoRequired, MigrationDimension.Nullability, mapping.TargetPath, "The source field '" + mapping.SourcePath + "' accepts null and the required target field '" + mapping.TargetPath + "' has no declared default.");
                return;
            }

            if (!mapping.IsRequired)
            {
                state.AddError(PlanFindingCode.NullIntoRequired, MigrationDimension.Nullability, mapping.TargetPath, "The mapping into the required target field '" + mapping.TargetPath + "' is not marked required.");
            }
        }

        private static void ValidateShape(State state, FieldMapping mapping, FieldProfile sourceField, FieldProfile targetField)
        {
            if (sourceField.IsArray != targetField.IsArray)
            {
                state.AddError(PlanFindingCode.ArrayShapeMismatch, MigrationDimension.ArrayShape, mapping.TargetPath, "The source '" + mapping.SourcePath + "' and target '" + mapping.TargetPath + "' disagree on whether the field holds a list.");
            }
        }

        private static void ValidateDroppedFields(State state)
        {
            SchemaObjectProfile targetObject = state.TargetObject!;
            for (int i = 0; i < targetObject.Fields.Count; i++)
            {
                FieldProfile field = targetObject.Fields[i];
                if (state.MappedTargetFields.Contains(field.Name))
                {
                    continue;
                }

                if (state.Options.DroppedFields == DroppedFieldPolicy.Allow)
                {
                    state.AddWarning(PlanFindingCode.DroppedTargetField, MigrationDimension.DroppedField, field.Name, "The target field '" + field.Name + "' has no mapping and will not be written (explicitly allowed).");
                }
                else
                {
                    state.AddError(PlanFindingCode.DroppedTargetField, MigrationDimension.DroppedField, field.Name, "The target field '" + field.Name + "' has no mapping and will not be written.");
                }
            }
        }

        private static void ValidateKeys(State state)
        {
            SchemaObjectProfile sourceObject = state.SourceObject!;
            SchemaObjectProfile targetObject = state.TargetObject!;
            if (sourceObject.FindField(state.Plan.SourceKeyField) == null)
            {
                state.AddError(PlanFindingCode.UnknownSourceField, MigrationDimension.KeyCrosswalk, state.Plan.SourceKeyField, "The source key '" + state.Plan.SourceKeyField + "' is not a field of '" + sourceObject.Name + "'.");
            }

            if (targetObject.FindField(state.Plan.TargetKeyField) == null)
            {
                state.AddError(PlanFindingCode.UnknownTargetField, MigrationDimension.KeyCrosswalk, state.Plan.TargetKeyField, "The target key '" + state.Plan.TargetKeyField + "' is not a field of '" + targetObject.Name + "'.");
            }

            if (state.Options.KeyMapping == KeyMappingPolicy.TargetGenerated)
            {
                if (state.MappedTargetFields.Contains(state.Plan.TargetKeyField))
                {
                    state.AddError(PlanFindingCode.UnexpectedKeyMapping, MigrationDimension.KeyCrosswalk, state.Plan.TargetKeyField, "The target generates its key '" + state.Plan.TargetKeyField + "', so no mapping may write it.");
                }

                return;
            }

            if (!IsMappedFrom(state, state.Plan.SourceKeyField, state.Plan.TargetKeyField))
            {
                state.AddError(PlanFindingCode.MissingKeyCrosswalk, MigrationDimension.KeyCrosswalk, state.Plan.TargetKeyField, "The source key '" + state.Plan.SourceKeyField + "' does not map to the target key '" + state.Plan.TargetKeyField + "'.");
            }

            for (int k = 0; k < targetObject.KeyFields.Count; k++)
            {
                if (!state.MappedTargetFields.Contains(targetObject.KeyFields[k]))
                {
                    state.AddError(PlanFindingCode.MissingKeyCrosswalk, MigrationDimension.KeyCrosswalk, targetObject.KeyFields[k], "The target key field '" + targetObject.KeyFields[k] + "' has no mapping.");
                }
            }
        }

        private static bool IsMappedFrom(State state, string sourcePath, string targetPath)
        {
            for (int i = 0; i < state.Plan.Mappings.Count; i++)
            {
                if (string.Equals(state.Plan.Mappings[i].SourcePath, sourcePath, state.SourceObject!.FieldComparison)
                    && string.Equals(state.Plan.Mappings[i].TargetPath, targetPath, state.TargetObject!.FieldComparison))
                {
                    return true;
                }
            }

            return false;
        }

        private static void ValidateReferences(State state)
        {
            SchemaObjectProfile targetObject = state.TargetObject!;
            for (int o = 0; o < state.Target.Objects.Count; o++)
            {
                SchemaObjectProfile obj = state.Target.Objects[o];
                for (int i = 0; i < obj.References.Count; i++)
                {
                    ValidateReference(state, obj, obj.References[i], targetObject);
                }
            }
        }

        private static void ValidateReference(State state, SchemaObjectProfile owner, ReferenceProfile reference, SchemaObjectProfile targetObject)
        {
            SchemaObjectProfile? referenced = state.Target.FindObject(reference.ToObject);
            if (referenced == null)
            {
                state.AddError(PlanFindingCode.UnknownReference, MigrationDimension.ReferenceCycle, reference.Name, "The reference '" + reference.Name + "' points to the target object '" + reference.ToObject + "', which is not in the profile.");
                return;
            }

            for (int f = 0; f < reference.ToFields.Count; f++)
            {
                if (referenced.FindField(reference.ToFields[f]) == null)
                {
                    state.AddError(PlanFindingCode.UnknownReference, MigrationDimension.ReferenceCycle, reference.Name, "The reference '" + reference.Name + "' points to the field '" + reference.ToFields[f] + "', which '" + referenced.Name + "' does not declare.");
                }
            }

            if (!string.Equals(owner.Name, targetObject.Name, StringComparison.Ordinal))
            {
                return;
            }

            for (int f = 0; f < reference.FromFields.Count; f++)
            {
                if (!state.MappedTargetFields.Contains(reference.FromFields[f]))
                {
                    state.AddError(PlanFindingCode.UnmappedReferenceField, MigrationDimension.ReferenceCycle, reference.FromFields[f], "The referencing field '" + reference.FromFields[f] + "' of '" + reference.Name + "' has no mapping.");
                }
            }
        }

        private static void ValidateCapabilities(State state)
        {
            if (!state.Source.Capabilities.CanRead)
            {
                state.AddError(PlanFindingCode.UnsupportedCapability, MigrationDimension.Capabilities, state.Source.Name, "The source provider cannot read.");
            }

            if (!state.Target.Capabilities.CanWrite)
            {
                state.AddError(PlanFindingCode.UnsupportedCapability, MigrationDimension.Capabilities, state.Target.Name, "The target provider cannot write.");
            }

            if (!state.Target.Capabilities.CanReadBack)
            {
                state.AddWarning(PlanFindingCode.UnsupportedCapability, MigrationDimension.Capabilities, state.Target.Name, "The target provider cannot read back rows, so write outcomes cannot be reconciled.");
            }

            ReportCheckConstraints(state, state.Source, "source");
            ReportCheckConstraints(state, state.Target, "target");
        }

        private static void ReportCheckConstraints(State state, SchemaProfile profile, string side)
        {
            for (int o = 0; o < profile.Objects.Count; o++)
            {
                SchemaObjectProfile obj = profile.Objects[o];
                for (int c = 0; c < obj.Constraints.Count; c++)
                {
                    if (obj.Constraints[c].Kind == ConstraintKind.Check)
                    {
                        state.AddWarning(PlanFindingCode.ConstraintNotEvaluated, MigrationDimension.Constraints, side + ":" + obj.Constraints[c].Name, "The " + side + " check constraint '" + obj.Constraints[c].Name + "' is preserved as text and is not evaluated by the validator.");
                    }
                }
            }
        }

        private static void ValidateOrder(State state)
        {
            List<SchemaObjectProfile> objects = new List<SchemaObjectProfile>(state.Target.Objects);
            objects.Sort((left, right) => string.CompareOrdinal(left.Name, right.Name));
            DirectedGraph<string> graph = new DirectedGraph<string>(StringComparer.Ordinal);
            HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < objects.Count; i++)
            {
                graph.AddVertex(objects[i].Name);
                names.Add(objects[i].Name);
            }

            for (int i = 0; i < objects.Count; i++)
            {
                for (int r = 0; r < objects[i].References.Count; r++)
                {
                    string toObject = objects[i].References[r].ToObject;
                    if (names.Contains(toObject) && names.Contains(objects[i].References[r].FromObject) && !HasEdge(graph, toObject, objects[i].Name))
                    {
                        graph.AddEdge(toObject, objects[i].Name, 1);
                    }
                }
            }

            TopologicalSortResult<string> sorted = TopologicalSort.Sort(graph);
            if (sorted.IsAcyclic)
            {
                state.TopologicalOrder.AddRange(sorted.Order);
                return;
            }

            string cycle = string.Join(" -> ", sorted.Cycle);
            state.CyclesList.Add(cycle);
            state.RequiresStaging = true;
            if (state.Options.Cycles == ReferenceCyclePolicy.StageDeferred)
            {
                state.AddWarning(PlanFindingCode.ReferenceCycleRequiresStaging, MigrationDimension.ReferenceCycle, cycle, "The target reference graph has a cycle; apply needs explicit staged loading of '" + cycle + "'.");
            }
            else
            {
                state.AddError(PlanFindingCode.ReferenceCycle, MigrationDimension.ReferenceCycle, cycle, "The target reference graph has a cycle '" + cycle + "' and the cycle policy rejects it.");
            }
        }

        private static bool HasEdge(DirectedGraph<string> graph, string from, string to)
        {
            IReadOnlyList<Edge<string>> edges = graph.OutEdges(from);
            for (int i = 0; i < edges.Count; i++)
            {
                if (string.Equals(edges[i].To, to, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static string TopSegment(string path)
        {
            int end = path.Length;
            int dot = path.IndexOf('.', StringComparison.Ordinal);
            if (dot >= 0 && dot < end) { end = dot; }
            int bracket = path.IndexOf('[', StringComparison.Ordinal);
            if (bracket >= 0 && bracket < end) { end = bracket; }
            return path.Substring(0, end);
        }

        private sealed class State
        {
            internal State(MigrationPlan plan, SchemaProfile source, SchemaProfile target, MigrationValidationOptions options)
            {
                Plan = plan;
                Source = source;
                Target = target;
                Options = options;
            }

            internal IReadOnlyList<string> Cycles { get { return CyclesList; } }
            internal List<string> CyclesList { get; } = new List<string>();
            internal List<PlanFinding> Findings { get; } = new List<PlanFinding>();
            internal bool HasBlockingSchema { get; set; }
            internal bool HasBlockingVersion { get; set; }
            internal HashSet<string> MappedTargetFields { get; set; } = new HashSet<string>(StringComparer.Ordinal);
            internal HashSet<string> MappedTargetPaths { get; } = new HashSet<string>(StringComparer.Ordinal);
            internal MigrationValidationOptions Options { get; }
            internal MigrationPlan Plan { get; }
            internal List<string> RenamedFields { get; } = new List<string>();
            internal bool RequiresStaging { get; set; }
            internal SchemaProfile Source { get; }
            internal SchemaObjectProfile? SourceObject { get; set; }
            internal SchemaProfile Target { get; }
            internal SchemaObjectProfile? TargetObject { get; set; }
            internal List<string> TopologicalOrder { get; } = new List<string>();
            internal List<MigrationDimension> UnsupportedDimensions { get; } = new List<MigrationDimension>();

            internal void AddError(PlanFindingCode code, MigrationDimension dimension, string subject, string message)
            {
                Findings.Add(new PlanFinding(code, PlanFindingSeverity.Error, dimension, subject, message));
            }

            internal void AddWarning(PlanFindingCode code, MigrationDimension dimension, string subject, string message)
            {
                Findings.Add(new PlanFinding(code, PlanFindingSeverity.Warning, dimension, subject, message));
                AddUnsupportedDimension(dimension);
            }

            internal void AddUnsupportedDimension(MigrationDimension dimension)
            {
                if (!UnsupportedDimensions.Contains(dimension))
                {
                    UnsupportedDimensions.Add(dimension);
                }
            }

            internal MigrationPlanValidation Build()
            {
                RenamedFields.Sort(StringComparer.Ordinal);
                UnsupportedDimensions.Sort();
                return new MigrationPlanValidation(
                    Plan.PlanVersion,
                    Source.Fingerprint(),
                    Target.Fingerprint(),
                    new ReadOnlyCollection<PlanFinding>(new List<PlanFinding>(Findings)),
                    new ReadOnlyCollection<string>(new List<string>(TopologicalOrder)),
                    new ReadOnlyCollection<string>(new List<string>(Cycles)),
                    new ReadOnlyCollection<string>(new List<string>(RenamedFields)),
                    new ReadOnlyCollection<MigrationDimension>(new List<MigrationDimension>(UnsupportedDimensions)),
                    RequiresStaging);
            }
        }
    }
}
