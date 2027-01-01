// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using System.Threading;
using AnointedAutomation.DataMapper;
using AnointedAutomation.Logging;

namespace AnointedAutomation.ETL
{
    /// <summary>One DataMapper field mapping declaration used by a transformation step.</summary>
    internal sealed class FieldMapSpec
    {
        public FieldMapSpec(string source, string target, IValueConverter? converter, JsonNode? defaultValue)
        {
            Source = source;
            Target = target;
            Converter = converter;
            DefaultValue = defaultValue;
        }

        public IValueConverter? Converter { get; }

        public JsonNode? DefaultValue { get; }

        public string Source { get; }

        public string Target { get; }
    }

    /// <summary>Maps rows with AnointedAutomation.DataMapper, preserving missing values, explicit nulls and defaults.</summary>
    internal static class TransformationDataMapper
    {
        private const string MappingStepPrefix = "Step '";

        public static RowStore Map(
            TableState input,
            List<FieldMapSpec> specs,
            string stepName,
            SpillDirectory spill,
            TransformationOptions options,
            CancellationToken cancellationToken,
            bool countChanges,
            out int changedRows)
        {
            DataMap map = CreateDataMap(specs, stepName);
            RowStore output = new RowStore(spill, options.MaxInMemoryRows);
            int changed = 0;
            int rowIndex = 0;
            foreach (JsonObject row in input.Rows.ReadRows(cancellationToken))
            {
                cancellationToken.ThrowIfCancellationRequested();
                MapResult result = RecordMapper.Map(map, row);
                if (!result.Success || result.Target == null)
                {
                    MapError error = result.Errors[0];
                    throw new TransformationException(MappingStepPrefix + stepName + "' failed on row " + rowIndex + " mapping '" + error.SourcePath + "' to '" + error.TargetPath + "': " + error.Code + ": " + error.Message);
                }

                if (countChanges && !JsonNode.DeepEquals(row, result.Target))
                {
                    changed++;
                }

                output.Add(result.Target);
                rowIndex++;
            }

            changedRows = changed;
            return output;
        }

        /// <summary>Maps rows and counts every changed row.</summary>
        /// <param name="input">Input rows.</param>
        /// <param name="specs">Field mappings.</param>
        /// <param name="stepName">Step name used in error messages.</param>
        /// <param name="spill">Spill directory for the output store.</param>
        /// <param name="options">Memory limits.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <param name="changedRows">Rows whose mapped value differs from the source row.</param>
        public static RowStore Map(
            TableState input,
            List<FieldMapSpec> specs,
            string stepName,
            SpillDirectory spill,
            TransformationOptions options,
            CancellationToken cancellationToken,
            out int changedRows)
        {
            return Map(input, specs, stepName, spill, options, cancellationToken, true, out changedRows);
        }

        private static DataMap CreateDataMap(List<FieldMapSpec> specs, string stepName)
        {
            List<FieldMapping> mappings = new List<FieldMapping>(specs.Count);
            for (int index = 0; index < specs.Count; index++)
            {
                FieldMapSpec spec = specs[index];
                FieldMapping mapping = FieldMapping.Create(spec.Source, spec.Target);
                if (spec.Converter != null)
                {
                    mapping = mapping.WithConverter(spec.Converter);
                }

                if (spec.DefaultValue != null)
                {
                    mapping = mapping.WithDefault(spec.DefaultValue);
                }

                mappings.Add(mapping);
            }

            try
            {
                return DataMap.Create(mappings);
            }
            catch (DataMapDefinitionException ex)
            {
                LogMessage.Warning("ETL.TransformationDataMapper.CreateDataMap: step '" + stepName + "' has an invalid field mapping.", ex, ("step", stepName), ("exceptionType", ex.GetType().Name));
                throw new TransformationException(MappingStepPrefix + stepName + "' has an invalid field mapping: " + ex.Message, ex);
            }
        }
    }
}
