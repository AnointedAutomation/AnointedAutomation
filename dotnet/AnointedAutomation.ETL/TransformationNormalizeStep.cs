// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using AnointedAutomation.DataMapper;
using AnointedAutomation.DataQuality;

namespace AnointedAutomation.ETL
{
    /// <summary>The Normalize step: runs DataQuality normalizers over one String field through a DataMapper converter.</summary>
    internal static class TransformationNormalizeStep
    {
        public static TransformationStepOutcome Execute(
            TransformationStep step,
            int stepIndex,
            TableState input,
            TransformationOptions options,
            SpillDirectory spill,
            CancellationToken cancellationToken)
        {
            string fieldName = step.SourceField!;
            FieldSchema field = TransformationValues.RequireField(input.Schema, fieldName, step.Name);
            if (field.Type != FieldType.String)
            {
                throw new TransformationException("Normalize step '" + step.Name + "' requires a String field; '" + fieldName + "' is " + field.Type + ".");
            }

            NormalizationPlan plan = BuildPlan(step, fieldName);
            List<FieldMapSpec> specs = new List<FieldMapSpec>(input.Schema.Fields.Count);
            for (int index = 0; index < input.Schema.Fields.Count; index++)
            {
                FieldSchema schemaField = input.Schema.Fields[index];
                if (string.Equals(schemaField.Name, fieldName, StringComparison.Ordinal))
                {
                    specs.Add(new FieldMapSpec(schemaField.Name, schemaField.Name, new NormalizationConverter(plan, fieldName), null));
                }
                else
                {
                    specs.Add(new FieldMapSpec(schemaField.Name, schemaField.Name, null, null));
                }
            }

            int changed;
            RowStore output = TransformationDataMapper.Map(input, specs, step.Name, spill, options, cancellationToken, true, out changed);
            Dictionary<string, List<string>> origins = TransformationEngine.CloneOrigins(input.Origins);
            Dictionary<string, string> producers = TransformationEngine.CloneProducers(input.Producers);
            producers[fieldName] = step.Name;
            TransformationStepCount count = new TransformationStepCount(stepIndex, step.Name, step.Kind, input.Rows.Count, output.Count, 0, 0, 0, 0, 0, 0, 0, 0, changed);
            return new TransformationStepOutcome(new TableState(input.Schema, output, origins, producers), count, new List<LookupIssue>());
        }

        private static NormalizationPlan BuildPlan(TransformationStep step, string fieldName)
        {
            List<INormalizer> normalizers = new List<INormalizer>(step.Normalizers!.Count);
            for (int index = 0; index < step.Normalizers.Count; index++)
            {
                normalizers.Add(CreateNormalizer(step.Normalizers[index], step.Name));
            }

            Dictionary<string, IReadOnlyList<INormalizer>> planByField = new Dictionary<string, IReadOnlyList<INormalizer>>(StringComparer.Ordinal);
            planByField[fieldName] = normalizers;
            return new NormalizationPlan(planByField);
        }

        private static INormalizer CreateNormalizer(NormalizerKind kind, string stepName)
        {
            switch (kind)
            {
                case NormalizerKind.Trim:
                    return new TrimNormalizer();
                case NormalizerKind.Upper:
                    return new CaseNormalizer(CaseMode.Upper);
                case NormalizerKind.Lower:
                    return new CaseNormalizer(CaseMode.Lower);
                case NormalizerKind.WhitespaceCollapse:
                    return new WhitespaceCollapseNormalizer();
                default:
                    throw new TransformationException("Step '" + stepName + "' has unsupported normalizer " + kind + ".");
            }
        }

        private sealed class NormalizationConverter : IValueConverter
        {
            private readonly string fieldName;
            private readonly NormalizationPlan plan;

            public NormalizationConverter(NormalizationPlan plan, string fieldName)
            {
                this.plan = plan;
                this.fieldName = fieldName;
            }

            public string Name
            {
                get { return "normalize"; }
            }

            public ConversionResult Convert(JsonNode? value)
            {
                if (value == null)
                {
                    return ConversionResult.Success(null);
                }

                if (value.GetValueKind() != JsonValueKind.String)
                {
                    return ConversionResult.Failure("Normalize requires a string value for field '" + fieldName + "'.");
                }

                string? normalized = plan.Normalize(fieldName, value.GetValue<string>());
                return ConversionResult.Success(JsonValue.Create(normalized!));
            }
        }
    }
}
