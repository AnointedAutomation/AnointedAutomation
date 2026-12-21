// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Firecrawl
{
    /// <summary>Team balance and billing window.</summary>
    /// <param name="remainingCredits">The remaining credit balance.</param>
    /// <param name="planCredits">The plan credit allowance, when present.</param>
    /// <param name="billingPeriodStart">The billing period start, when present.</param>
    /// <param name="billingPeriodEnd">The billing period end, when present.</param>
    public sealed record FirecrawlCreditUsage(int remainingCredits, int? planCredits, DateTimeOffset? billingPeriodStart, DateTimeOffset? billingPeriodEnd);
}
