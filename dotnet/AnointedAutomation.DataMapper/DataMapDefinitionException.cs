// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace AnointedAutomation.DataMapper
{
    /// <summary>
    /// Exception thrown when a data map definition contains errors.
    /// </summary>
    public sealed class DataMapDefinitionException : Exception
    {

        /// <summary>
        /// Initializes a new instance of the <see cref="DataMapDefinitionException"/> class with the given problems.
        /// </summary>
        /// <param name="problems">The list of definition problems. Must not be null.</param>
        /// <exception cref="ArgumentNullException"><paramref name="problems"/> is null.</exception>
        public DataMapDefinitionException(IReadOnlyList<string> problems)
            : base(FormatMessage(problems))
        {
            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            Problems = problems;
        }
        /// <summary>
        /// Gets the list of definition problems.
        /// </summary>
        public IReadOnlyList<string> Problems
        {
            get;
        }

        /// <summary>Builds the exception message from the definition problems.</summary>
        /// <param name="problems">The problems found in the data map definition.</param>
        /// <returns>A single message that lists every problem.</returns>
        private static string FormatMessage(IReadOnlyList<string> problems)
        {
            if (problems.Count == 0)
            {
                return "The data map definition is invalid.";
            }

            return "The data map definition is invalid: " + string.Join("; ", problems);
        }
    }
}