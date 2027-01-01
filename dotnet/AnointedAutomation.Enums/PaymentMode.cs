// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Enums
{
    /// <summary>
    /// Defines whether a payment provider credential set or request targets test or live funds.
    /// </summary>
    public enum PaymentMode
    {
        /// <summary>
        /// The mode has not been determined; not a valid credential or request mode.
        /// </summary>
        None = 0,
        /// <summary>
        /// Test or sandbox mode; no real money moves.
        /// </summary>
        Test = 1,
        /// <summary>
        /// Live mode; real money moves.
        /// </summary>
        Live = 2
    }
}
