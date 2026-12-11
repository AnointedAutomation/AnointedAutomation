// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.DonationReceipts.Abstractions
{
    /// <summary>
    /// Assigns the next receipt number. The kit never generates an id itself, so a caller can keep its own sequence
    /// and make it gap-free or per-year as it needs.
    /// </summary>
    public interface IReceiptNumbering
    {
        /// <summary>The next receipt number.</summary>
        /// <returns>The number to print on the next acknowledgment.</returns>
        string Next();
    }
}
