// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Globalization;
using System.Threading;
using AnointedAutomation.Logging;


namespace AnointedAutomation.ETL
{

    /// <summary>
    /// Outcome counts for a bounded bulk operation. Counts are exact where the driver reports them and
    /// are never invented when the driver only aggregates.
    /// </summary>
    public sealed record BulkOperationOutcome(
        long Accepted,
        long Rejected,
        long Unprocessed,
        long Unknown)
    {
        /// <summary>No rows processed.</summary>
        public static BulkOperationOutcome Empty { get; } = new BulkOperationOutcome(0, 0, 0, 0);

        /// <summary>Total rows accounted for (accepted + rejected + unprocessed + unknown).</summary>
        public long Total => Accepted + Rejected + Unprocessed + Unknown;
    }

}
