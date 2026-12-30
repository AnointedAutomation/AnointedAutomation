// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Payments.Reconciliation
{
    /// <summary>
    /// What one <see cref="PendingTransactionReconciler.RunOnceAsync"/> pass did.
    /// </summary>
    public sealed class ReconcileRunReport
    {
        /// <summary>
        /// Gets how many attempts a provider acceptance moved from <c>Created</c> to <c>Pending</c>.
        /// </summary>
        public int Accepted { get; internal set; }

        /// <summary>
        /// Gets how many provider successes reported a different amount or currency than the record.
        /// </summary>
        public int AmountMismatches { get; internal set; }

        /// <summary>
        /// Gets how many records the run examined.
        /// </summary>
        public int Checked { get; internal set; }

        /// <summary>
        /// Gets how many replacements lost the optimistic concurrency check.
        /// </summary>
        public int Conflicts { get; internal set; }

        /// <summary>
        /// Gets how many provider queries failed or timed out.
        /// </summary>
        public int Errors { get; internal set; }

        /// <summary>
        /// Gets how many attempts the expiry check moved to <c>Expired</c>.
        /// </summary>
        public int Expired { get; internal set; }

        /// <summary>
        /// Gets how many attempts a provider failure moved to <c>Failed</c>.
        /// </summary>
        public int Failed { get; internal set; }

        /// <summary>
        /// Gets whether the run stopped at the page limit and more records may remain.
        /// </summary>
        public bool MoreRemaining { get; internal set; }

        /// <summary>
        /// Gets how many store pages the run read.
        /// </summary>
        public int PagesRead { get; internal set; }

        /// <summary>
        /// Gets how many records had no status source for their provider and were skipped.
        /// </summary>
        public int SkippedNoSource { get; internal set; }

        /// <summary>
        /// Gets how many attempts a provider success moved to <c>Succeeded</c>.
        /// </summary>
        public int Succeeded { get; internal set; }

        /// <summary>
        /// Gets how many attempts kept their state.
        /// </summary>
        public int Unchanged { get; internal set; }
    }
}
