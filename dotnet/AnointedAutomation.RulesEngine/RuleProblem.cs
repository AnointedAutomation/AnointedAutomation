// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.RulesEngine
{
    /// <summary>
    /// One problem found while evaluating: the expression that failed, the fact it read, why it failed and a message
    /// that names both. A problem is a finding about the caller's data, never an exception.
    /// </summary>
    public sealed class RuleProblem
    {
        /// <summary>
        /// Creates a problem.
        /// </summary>
        /// <param name="expressionId">The id of the expression that could not be decided.</param>
        /// <param name="factName">The fact the expression read.</param>
        /// <param name="code">The problem code: <c>missing-fact</c>, <c>null-fact</c> or <c>type-mismatch</c>.</param>
        /// <param name="message">A message that names the expression and the fact.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        internal RuleProblem(string expressionId, string factName, string code, string message)
        {
            if (expressionId == null)
            {
                throw new ArgumentNullException(nameof(expressionId));
            }

            if (factName == null)
            {
                throw new ArgumentNullException(nameof(factName));
            }

            if (code == null)
            {
                throw new ArgumentNullException(nameof(code));
            }

            if (message == null)
            {
                throw new ArgumentNullException(nameof(message));
            }

            ExpressionId = expressionId;
            FactName = factName;
            Code = code;
            Message = message;
        }

        /// <summary>
        /// Gets why the expression could not be decided: <c>missing-fact</c>, <c>null-fact</c> or <c>type-mismatch</c>.
        /// </summary>
        public string Code { get; }

        /// <summary>Gets the id of the expression that could not be decided.</summary>
        public string ExpressionId { get; }

        /// <summary>Gets the name of the fact the expression read.</summary>
        public string FactName { get; }

        /// <summary>Gets a message that names the expression, the fact and the problem.</summary>
        public string Message { get; }
    }
}
