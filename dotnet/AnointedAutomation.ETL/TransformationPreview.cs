// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text.Json.Nodes;

namespace AnointedAutomation.ETL
{

    /// <summary>A bounded preview of the result: the first declared rows plus full counts and lineage.</summary>
    public sealed class TransformationPreview
    {
        /// <summary>Creates a preview.</summary>
        /// <param name="result">Full result.</param>
        /// <param name="rows">First rows of the result.</param>
        public TransformationPreview(TransformationResult result, IReadOnlyList<JsonObject> rows)
        {
            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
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
                    throw new ArgumentException("The preview rows contain a null entry at index " + index + ".", nameof(rows));
                }

                copy.Add((JsonObject)rows[index].DeepClone());
            }

            PreviewRows = new ReadOnlyCollection<JsonObject>(copy);
            Result = result;
        }

        /// <summary>Gets the preview rows.</summary>
        public IReadOnlyList<JsonObject> PreviewRows { get; }

        /// <summary>Gets the full result with counts and lineage.</summary>
        public TransformationResult Result { get; }
    }
}
