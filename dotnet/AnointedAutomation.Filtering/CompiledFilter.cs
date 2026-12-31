// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Linq.Expressions;

namespace AnointedAutomation.Filtering
{
    /// <summary>
    /// A compiled filter with expression and predicate.
    /// </summary>
    public sealed class CompiledFilter<T>
    {
        /// <summary>
        /// Creates a new CompiledFilter.
        /// </summary>
        /// <param name="expression">The filter expression.</param>
        /// <param name="predicate">The compiled predicate.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="expression"/> or <paramref name="predicate"/> == null.</exception>
        public CompiledFilter(Expression<Func<T, bool>> expression, Func<T, bool> predicate)
        {
            if (expression == null)
            {
                throw new ArgumentNullException(nameof(expression));
            }

            if (predicate == null)
            {
                throw new ArgumentNullException(nameof(predicate));
            }

            Expression = expression;
            Predicate = predicate;
        }

        /// <summary>
        /// Gets the filter expression.
        /// </summary>
        public Expression<Func<T, bool>> Expression { get; }

        /// <summary>
        /// Gets the compiled predicate.
        /// </summary>
        public Func<T, bool> Predicate { get; }
    }
}