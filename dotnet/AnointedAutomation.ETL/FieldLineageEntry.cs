// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text.Json.Nodes;

namespace AnointedAutomation.ETL
{

    /// <summary>Origin of one output field.</summary>
    public sealed class FieldLineageEntry
    {
        /// <summary>Creates a lineage entry.</summary>
        /// <param name="field">Output field name.</param>
        /// <param name="sourceFields">Source field names, in order of appearance.</param>
        /// <param name="producedByStep">Step name that produced the field.</param>
        public FieldLineageEntry(string field, IReadOnlyList<string> sourceFields, string producedByStep)
        {
            if (string.IsNullOrWhiteSpace(field))
            {
                throw new ArgumentException("The field name must not be empty.", nameof(field));
            }

            if (sourceFields == null)
            {
                throw new ArgumentNullException(nameof(sourceFields));
            }

            if (string.IsNullOrWhiteSpace(producedByStep))
            {
                throw new ArgumentException("The producing step name must not be empty.", nameof(producedByStep));
            }

            List<string> copy = new List<string>(sourceFields.Count);
            for (int index = 0; index < sourceFields.Count; index++)
            {
                if (string.IsNullOrWhiteSpace(sourceFields[index]))
                {
                    throw new ArgumentException("A source field name must not be empty.", nameof(sourceFields));
                }

                copy.Add(sourceFields[index]);
            }

            Field = field;
            ProducedByStep = producedByStep;
            SourceFields = new ReadOnlyCollection<string>(copy);
        }

        /// <summary>Gets the output field name.</summary>
        public string Field { get; }

        /// <summary>Gets the step that produced the field.</summary>
        public string ProducedByStep { get; }

        /// <summary>Gets the source field names.</summary>
        public IReadOnlyList<string> SourceFields { get; }
    }
}
