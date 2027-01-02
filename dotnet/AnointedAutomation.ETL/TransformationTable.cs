// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text.Json.Nodes;

namespace AnointedAutomation.ETL
{

    /// <summary>A named input table the recipe can join or union with.</summary>
    public sealed class TransformationTable
    {
        /// <summary>Creates an input table.</summary>
        /// <param name="schema">Declared schema name and fields.</param>
        /// <param name="rows">Input rows; missing fields stay absent and explicit nulls stay null.</param>
        public TransformationTable(DataSchema schema, IReadOnlyList<JsonObject> rows)
        {
            if (schema == null)
            {
                throw new ArgumentNullException(nameof(schema));
            }

            if (rows == null)
            {
                throw new ArgumentNullException(nameof(rows));
            }

            List<JsonObject> copy = new List<JsonObject>(rows.Count);
            for (int index = 0; index < rows.Count; index++)
            {
                if (rows[index] == null)
                {
                    throw new ArgumentException("The table rows contain a null entry at index " + index + ".", nameof(rows));
                }

                copy.Add((JsonObject)rows[index].DeepClone());
            }

            Schema = schema;
            Rows = new ReadOnlyCollection<JsonObject>(copy);
        }

        /// <summary>Gets the declared schema.</summary>
        public DataSchema Schema { get; }

        /// <summary>Gets the rows.</summary>
        public IReadOnlyList<JsonObject> Rows { get; }
    }
}
