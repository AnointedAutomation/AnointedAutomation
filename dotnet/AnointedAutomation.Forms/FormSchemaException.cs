// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Forms
{
    /// <summary>
    /// Thrown when a form schema cannot be created, with every problem reported.
    /// </summary>
    public sealed class FormSchemaException : Exception
    {
        /// <summary>
        /// Creates a schema exception.
        /// </summary>
        /// <param name="message">A human-readable summary of the problems.</param>
        /// <param name="problems">Every problem found while creating the schema.</param>
        public FormSchemaException(string message, IReadOnlyList<string> problems)
            : base(message)
        {
            Problems = problems;
        }

        /// <summary>
        /// Every problem found while creating the schema.
        /// </summary>
        public IReadOnlyList<string> Problems { get; }
    }
}
