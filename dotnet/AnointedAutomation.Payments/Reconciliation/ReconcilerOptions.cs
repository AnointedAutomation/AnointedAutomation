// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Payments.Reconciliation
{
    /// <summary>
    /// The required tunables of one <see cref="PendingTransactionReconciler"/>. There are no defaults; callers keep
    /// these in their runtime settings.
    /// </summary>
    public sealed class ReconcilerOptions
    {
        /// <summary>
        /// Creates the options and validates every bound.
        /// </summary>
        /// <param name="pageSize">How many records one store page holds; 1 to 500.</param>
        /// <param name="queryTimeout">How long one provider query may run; greater than zero and at most 5 minutes.</param>
        /// <param name="maxPagesPerRun">How many store pages one run reads at most; one or more.</param>
        /// <exception cref="ArgumentOutOfRangeException">Any value is outside its allowed range.</exception>
        public ReconcilerOptions(int pageSize, TimeSpan queryTimeout, int maxPagesPerRun)
        {
            if (pageSize < 1 || pageSize > 500)
            {
                throw new ArgumentOutOfRangeException(nameof(pageSize), pageSize, "The page size must be between 1 and 500.");
            }

            if (queryTimeout <= TimeSpan.Zero || queryTimeout > TimeSpan.FromMinutes(5))
            {
                throw new ArgumentOutOfRangeException(nameof(queryTimeout), queryTimeout, "The query timeout must be greater than zero and at most 5 minutes.");
            }

            if (maxPagesPerRun < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxPagesPerRun), maxPagesPerRun, "The maximum pages per run must be one or more.");
            }

            PageSize = pageSize;
            QueryTimeout = queryTimeout;
            MaxPagesPerRun = maxPagesPerRun;
        }

        /// <summary>
        /// Gets how many store pages one run reads at most.
        /// </summary>
        public int MaxPagesPerRun { get; }

        /// <summary>
        /// Gets how many records one store page holds.
        /// </summary>
        public int PageSize { get; }

        /// <summary>
        /// Gets how long one provider query may run.
        /// </summary>
        public TimeSpan QueryTimeout { get; }
    }
}
