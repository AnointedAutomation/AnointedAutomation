// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;

namespace AnointedAutomation.DocumentProcessing
{
    /// <summary>
    /// The result of field extraction: every field that converted and every problem found, in definition order.
    /// </summary>
    public sealed class ExtractionResult
    {
        /// <summary>
        /// Creates an extraction result.
        /// </summary>
        /// <param name="fields">The extracted fields.</param>
        /// <param name="problems">The problems found.</param>
        internal ExtractionResult(IReadOnlyList<ExtractedField> fields, IReadOnlyList<ExtractionProblem> problems)
        {
            Fields = fields;
            Problems = problems;
        }

        /// <summary>
        /// The extracted fields in definition order. A field with a problem is not in this list.
        /// </summary>
        public IReadOnlyList<ExtractedField> Fields { get; }

        /// <summary>
        /// The problems found in definition order.
        /// </summary>
        public IReadOnlyList<ExtractionProblem> Problems { get; }
    }
}
