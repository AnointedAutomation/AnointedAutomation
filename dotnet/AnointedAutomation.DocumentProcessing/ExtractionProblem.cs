// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;

namespace AnointedAutomation.DocumentProcessing
{
    /// <summary>
    /// One problem found in the document data: the field name, a code and the original line numbers it concerns.
    /// </summary>
    public sealed class ExtractionProblem
    {
        /// <summary>
        /// Creates an extraction problem.
        /// </summary>
        /// <param name="fieldName">The field name from the definition.</param>
        /// <param name="code">The problem code.</param>
        /// <param name="lineNumbers">The 1-based line numbers the problem concerns; empty when no line holds the field.</param>
        internal ExtractionProblem(string fieldName, string code, IReadOnlyList<int> lineNumbers)
        {
            FieldName = fieldName;
            Code = code;
            LineNumbers = lineNumbers;
        }

        /// <summary>
        /// The field name from the definition.
        /// </summary>
        public string FieldName { get; }

        /// <summary>
        /// The problem code: <c>missing-required</c>, <c>duplicate-label</c> or <c>invalid-value</c>.
        /// </summary>
        public string Code { get; }

        /// <summary>
        /// The 1-based line numbers the problem concerns, in document order. Empty for <c>missing-required</c>.
        /// </summary>
        public IReadOnlyList<int> LineNumbers { get; }
    }
}
